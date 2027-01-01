// Vento circular da chegada do barril TNT: fitas de vento dando voltas em torno dele, em alturas diferentes, no mesmo
// sentido do giro (a frente corre da esquerda para a direita). A metade de trás de cada volta passa por trás do barril.
// Parte do PowerUpVfxPlayer. Só visual.
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        /// Quantas fitas, voltas por segundo, raio e espessura (em casas), achatamento da volta (1 = círculo visto de cima) e força.
        public static int TntWindBands = 5;
        public static float TntWindTurns = 3.4f, TntWindRadius = 0.56f, TntWindWidth = 0.085f, TntWindFlatten = 0.3f, TntWindAlpha = 0.95f;
        /// Quanto o vento demora para sumir depois que o barril para (s).
        public static float TntWindFade = 0.2f;
        public static Color TntWindHead = Color.white, TntWindTail = new Color(0.78f, 0.93f, 1f);

        static Material tntWindMaterial;

        /// Vento em volta de "follow" durante o giro da chegada ("seconds") e um respiro depois.
        public void PlayTntWind(Transform follow, float seconds, float cell)
        {
            if (follow == null || seconds <= 0f || TntWindBands <= 0) return;
            if (tntWindMaterial == null)      // transparência comum: somando luz, o vento branco sumia no tabuleiro claro
                tntWindMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Vento do TNT", hideFlags = HideFlags.HideAndDontSave, mainTexture = RibbonProfile };
            Launch(new TntWindEffect { follow = follow, seconds = seconds, cell = cell });
        }

        sealed class TntWindEffect : Effect
        {
            public Transform follow;
            public float seconds, cell;
            Ribbon[] front, back;
            SpriteRenderer[] specks;
            Vector3 center;
            float endAt = -1f;

            public override void Begin()
            {
                duration = seconds + TntWindFade;
                center = follow.position;
                front = new Ribbon[TntWindBands]; back = new Ribbon[TntWindBands];
                var piece = follow.GetComponent<SpriteRenderer>();
                for (var i = 0; i < front.Length; i++)
                {
                    front[i] = player.MakeRibbon("Vento do TNT (frente)", 6, objects);
                    objects[objects.Count - 1].GetComponent<MeshRenderer>().sharedMaterial = tntWindMaterial;
                    back[i] = player.MakeRibbon("Vento do TNT (trás)", 0, objects);
                    var rear = objects[objects.Count - 1].GetComponent<MeshRenderer>();
                    rear.sharedMaterial = tntWindMaterial;
                    if (piece != null) { rear.sortingLayerID = piece.sortingLayerID; rear.sortingOrder = piece.sortingOrder - 1; }
                }
                specks = new SpriteRenderer[8];
                for (var i = 0; i < specks.Length; i++) specks[i] = Add(GlowDot, 6, false);
            }

            public override void Evaluate(float t)
            {
                if (follow != null && follow.gameObject.activeInHierarchy) center = follow.position;
                else if (endAt < 0f) { endAt = t; duration = Mathf.Min(duration, t + 0.1f); }      // barril usado no meio do giro
                var env = Smooth(t / 0.07f) * (1f - Smooth((t - seconds * 0.85f) / (seconds * 0.15f + TntWindFade)));
                if (endAt >= 0f) env *= 1f - Smooth((t - endAt) / 0.1f);
                var open = Mathf.Lerp(0.82f, 1.12f, EaseOut(t / Mathf.Max(0.05f, duration)));      // o vento abre enquanto gira
                var alpha = TntWindAlpha * env;

                for (var i = 0; i < front.Length; i++)
                {
                    var level = front.Length > 1 ? i / (float)(front.Length - 1) : 0.5f;             // 0 = pé do barril, 1 = boca
                    var bulge = 1f - 0.22f * Mathf.Abs(level * 2f - 1f) + 0.1f * (Hash(i, 911) - 0.5f);
                    var rx = TntWindRadius * cell * open * bulge;
                    var at = center + new Vector3(0f, Mathf.Lerp(-0.34f, 0.3f, level) * cell, 0f);
                    var head = (t * TntWindTurns * (0.9f + 0.25f * Hash(i, 912)) + Hash(i, 913)) * Mathf.PI * 2f;
                    var span = Mathf.Lerp(150f, 230f, Hash(i, 914)) * Mathf.Deg2Rad;
                    var width = TntWindWidth * cell * (0.65f + 0.6f * Hash(i, 915));
                    Band(front[i], at, rx, head, span, width, alpha, true);
                    Band(back[i], at, rx, head, span, width * 0.8f, alpha * 0.75f, false);
                }

                // pontinhos levados pela corrente, só no lado da frente
                for (var j = 0; j < specks.Length; j++)
                {
                    var clock = t * (2.6f + 1.2f * Hash(j, 921)) + Hash(j, 922);
                    var cycle = Mathf.FloorToInt(clock); var phase = clock - cycle;
                    var angle = Mathf.PI * (1f + phase);
                    var reach = TntWindRadius * cell * open * (1f + 0.25f * Hash(j, 923 + cycle));
                    var dot = cell * 0.07f * (0.6f + 0.8f * Hash(j, 924 + cycle));
                    Place(specks[j], center + new Vector3(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach * TntWindFlatten + Mathf.Lerp(-0.3f, 0.34f, Hash(j, 925 + cycle)) * cell, 0f), dot, dot,
                        A(TntWindHead, alpha * 0.9f * Mathf.Sin(Mathf.PI * phase)));
                }
            }

            // Uma volta de vento: cabeça cheia, cauda afinando. Cada malha desenha só a metade dela (frente ou trás).
            static void Band(Ribbon ribbon, Vector3 at, float rx, float head, float span, float width, float alpha, bool inFront)
            {
                var ry = rx * TntWindFlatten;
                for (var k = 0; k <= RibbonSegments; k++)
                {
                    var q = k / (float)RibbonSegments;
                    var a = head - q * span;
                    float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                    var point = at + new Vector3(cos * rx, sin * ry, 0f);
                    var tangent = new Vector3(-sin * rx, cos * ry, 0f).normalized;
                    var half = new Vector3(-tangent.y, tangent.x, 0f) * (width * 0.5f * Mathf.Pow(1f - q, 0.7f) * Smooth(q / 0.06f + 0.25f));
                    ribbon.v[2 * k] = point - half; ribbon.v[2 * k + 1] = point + half;
                    var side = Smooth(((inFront ? -sin : sin) + 0.06f) / 0.12f);
                    var col = Color.Lerp(TntWindHead, TntWindTail, q * 1.4f);
                    col.a = Mathf.Clamp01(alpha * Mathf.Pow(1f - q, 0.8f) * side);
                    ribbon.c[2 * k] = col; ribbon.c[2 * k + 1] = col;
                }
                ribbon.mesh.vertices = ribbon.v; ribbon.mesh.colors = ribbon.c;
            }
        }
    }
}
