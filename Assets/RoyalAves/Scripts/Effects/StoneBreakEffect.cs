// Quebra da laje: racha no lugar por um instante, depois dez blocos 3D saltam, tombam e caem, com cascalho e poeira.
// As mesmas contas da janela Royal Magic/Blockers (aba Pedra). Só visual: a conclusão (meta e próxima jogada) segue os
// tempos do corte da grama (GrassDefoliateEffect.LayerDuration / FinalDuration).
using System;
using System.Collections;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RoyalAves.Effects
{
    public sealed class StoneBreakEffect : MonoBehaviour
    {
        const float Crack = 0.07f, Gravity = 15f, BitCell = 0.52f, UnderExtra = 0.05f;
        const int Frames = 24, Rows = 14, Big = 10, Gravel = 16, Dust = 6;
        /// Centro de cada bloco na laje, em casas (a partir do meio, y para baixo).
        static readonly Vector2[] BitAt =
        {
            new Vector2(-0.345f, -0.308f), new Vector2(-0.039f, -0.371f), new Vector2(0.312f, -0.334f), new Vector2(-0.363f, 0.049f), new Vector2(-0.110f, -0.045f),
            new Vector2(0.141f, -0.108f), new Vector2(0.375f, 0f), new Vector2(-0.257f, 0.332f), new Vector2(0.051f, 0.279f), new Vector2(0.321f, 0.333f)
        };

        struct Bit { public Vector2 off, speed; public float start, life, rise, size, spin, frame; public int row; }

        static Material darkMaterial, lightMaterial, dustMaterial;
        readonly Bit[] bits = new Bit[Big + Gravel], puffs = new Bit[Dust];
        Quads chunks, clouds;
        Color dustColor;
        LevelManager manager;
        AnimateItems barrier;
        Action onComplete;
        float duration;
        bool raised;

        /// Uma malha de quadrados que muda a cada quadro.
        sealed class Quads
        {
            public readonly Mesh mesh; public readonly MeshRenderer view;
            readonly Vector3[] points; readonly Vector2[] uv; readonly Color32[] colors;
            public Quads(string name, Transform parent, int count, Material material)
            {
                points = new Vector3[count * 4]; uv = new Vector2[count * 4]; colors = new Color32[count * 4];
                var triangles = new int[count * 6];
                for (var i = 0; i < count; i++)
                {
                    int v = i * 4, t = i * 6;
                    triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                    triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                }
                mesh = new Mesh { name = name, vertices = points, uv = uv, colors32 = colors, triangles = triangles };
                mesh.MarkDynamic();
                var go = new GameObject(name);
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                view = go.AddComponent<MeshRenderer>();
                view.sharedMaterial = material;
            }
            public void Hide(int i) { for (var k = 0; k < 4; k++) points[i * 4 + k] = Vector3.zero; }
            /// at em casas, y para baixo; part em coordenadas da folha.
            public void Set(int i, Vector2 at, float size, float degrees, Rect part, Color color)
            {
                float a = -degrees * Mathf.Deg2Rad, sin = Mathf.Sin(a) * size * 0.5f, cos = Mathf.Cos(a) * size * 0.5f;
                var v = i * 4;
                points[v] = new Vector3(at.x - cos + sin, -at.y - sin - cos);
                points[v + 1] = new Vector3(at.x - cos - sin, -at.y - sin + cos);
                points[v + 2] = new Vector3(at.x + cos - sin, -at.y + sin + cos);
                points[v + 3] = new Vector3(at.x + cos + sin, -at.y + sin - cos);
                uv[v] = new Vector2(part.xMin, part.yMin); uv[v + 1] = new Vector2(part.xMin, part.yMax);
                uv[v + 2] = new Vector2(part.xMax, part.yMax); uv[v + 3] = new Vector2(part.xMax, part.yMin);
                Color32 c = color;
                colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;
            }
            public void Apply()
            {
                mesh.vertices = points; mesh.uv = uv; mesh.colors32 = colors; mesh.RecalculateBounds();
            }
        }

        public static void Play(SpriteRenderer source, LevelManager owner, bool dark, Action onComplete = null)
        {
            var cell = source.transform.parent.GetComponent<SweetSugar.Scripts.Blocks.Square>();
            var go = new GameObject("StoneBreakFX");
            go.layer = source.gameObject.layer;
            go.transform.SetParent(source.transform.parent, false);
            if (cell != null && cell.field != null)
            {
                var outer = cell.transform.localScale;
                go.transform.localScale = new Vector3(cell.field.squareWidth / outer.x, cell.field.squareHeight / outer.y, 1f);
            }
            go.AddComponent<StoneBreakEffect>().Initialize(source, owner, dark, onComplete);
        }

        static Material Share(ref Material material, SpriteRenderer source, Texture2D texture)
        {
            if (material == null) { material = new Material(source.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave }; material.SetTexture("_MainTex", texture); material.SetColor("_Color", Color.white); }
            return material;
        }

        void Initialize(SpriteRenderer source, LevelManager owner, bool dark, Action callback)
        {
            manager = owner; onComplete = callback;
            duration = dark ? GrassDefoliateEffect.LayerDuration : GrassDefoliateEffect.FinalDuration;
            barrier = gameObject.AddComponent<AnimateItems>();
            barrier.target = true;
            barrier.linkObjectHash = source.transform.parent.gameObject.GetHashCode();
            manager.animateItems.Add(barrier);

            var art = StoneFloorArt.Instance;
            art.PlayBreak(dark);
            dustColor = dark ? new Color(0.62f, 0.62f, 0.70f) : new Color(0.90f, 0.91f, 0.95f);
            clouds = new Quads("Dust", transform, Dust, Share(ref dustMaterial, source, art.dust));
            chunks = new Quads("Chunks", transform, bits.Length, dark ? Share(ref darkMaterial, source, art.bitsDark) : Share(ref lightMaterial, source, art.bitsLight));
            // rachando, os blocos ficam por baixo da peça, no lugar da laje; depois saltam por cima de tudo
            chunks.view.sortingLayerID = source.sortingLayerID;
            chunks.view.sortingOrder = source.sortingOrder;
            chunks.view.transform.localPosition = new Vector3(0f, 0f, -0.03f);
            clouds.view.sortingLayerName = PowerUpEffectOrder.SortingLayer;
            clouds.view.sortingOrder = PowerUpEffectOrder.Value + 1;
            Scatter();
            Draw(0f);
            StartCoroutine(Animate());
        }

        void Scatter()
        {
            // ponto da pancada: um pouco fora do meio, para a pedra não abrir igual todas as vezes
            var blow = Random.insideUnitCircle * 0.15f;
            for (var i = 0; i < Dust; i++)
            {
                var way = Random.insideUnitCircle;
                puffs[i] = new Bit
                {
                    off = way * 0.3f, speed = way * 0.55f + new Vector2(0f, -0.12f), start = Crack * 0.6f,
                    life = Random.Range(0.55f, 0.9f), size = Random.Range(0.75f, 1.15f), row = Random.Range(0, 4), spin = Random.Range(-35f, 35f)
                };
            }
            for (var i = 0; i < Big; i++)
            {
                var way = BitAt[i] - blow;
                bits[i] = new Bit
                {
                    row = i, off = BitAt[i], size = 1f,
                    speed = way * Random.Range(2.6f, 4.2f) + new Vector2(Random.Range(-0.35f, 0.35f), -Random.Range(1.6f, 3f)),
                    rise = Random.Range(1.6f, 3.2f), spin = Random.Range(14f, 30f) * (Random.value < 0.5f ? 1f : -1f), life = Random.Range(0.75f, 0.95f)
                };
            }
            for (var i = Big; i < bits.Length; i++)
            {
                var way = Random.insideUnitCircle;
                bits[i] = new Bit
                {
                    row = Random.Range(Big, Rows), off = way * 0.42f, size = Random.Range(0.45f, 1.1f), start = Crack * Random.Range(0.9f, 1.4f),
                    speed = way * Random.Range(1.5f, 3.6f) + new Vector2(0f, -Random.Range(1f, 3.6f)),
                    rise = Random.Range(1f, 3.5f), spin = Random.Range(-55f, 55f), frame = Random.Range(0, Frames), life = Random.Range(0.5f, 0.85f)
                };
            }
        }

        void Draw(float clock)
        {
            if (!raised && clock >= Crack + UnderExtra)
            {
                raised = true;
                chunks.view.sortingLayerName = PowerUpEffectOrder.SortingLayer;
                chunks.view.sortingOrder = PowerUpEffectOrder.Value + 2;
            }
            for (var i = 0; i < bits.Length; i++)
            {
                var bit = bits[i];
                var age = clock - bit.start;
                if (age < 0f || age >= bit.life) { chunks.Hide(i); continue; }
                var open = Mathf.Clamp01(age / Crack); var t = Mathf.Max(0f, age - Crack);
                var at = bit.off * (1f + 0.09f * open) + bit.speed * t + new Vector2(0f, Gravity * 0.5f * t * t);
                var height = Mathf.Max(0f, bit.rise * t - 5f * t * t);      // salta na direção da câmera
                var end = Mathf.Clamp01((age / bit.life - 0.72f) / 0.28f);
                var size = BitCell * bit.size * (1f + height * 0.55f) * (1f - 0.45f * end);
                var frame = Mathf.FloorToInt(Mathf.Repeat(bit.frame + bit.spin * t, Frames)) % Frames;
                chunks.Set(i, at, size, 0f, new Rect((float)frame / Frames, 1f - (bit.row + 1f) / Rows, 1f / Frames, 1f / Rows), new Color(1f, 1f, 1f, 1f - end * end));
            }
            chunks.Apply();
            for (var i = 0; i < puffs.Length; i++)
            {
                var puff = puffs[i];
                var age = clock - puff.start;
                if (age < 0f || age >= puff.life) { clouds.Hide(i); continue; }
                var u = age / puff.life; var ease = 1f - (1f - u) * (1f - u) * (1f - u);
                var tint = dustColor; tint.a = 0.8f * Mathf.Clamp01(u * 10f) * (1f - u) * (1f - u);
                clouds.Set(i, puff.off + puff.speed * ease, puff.size * Mathf.Lerp(0.5f, 1.25f, ease), puff.spin * ease, new Rect(puff.row * 0.25f, 0f, 0.25f, 1f), tint);
            }
            clouds.Apply();
        }

        IEnumerator Animate()
        {
            var clock = 0f;
            while (clock < 1.05f)
            {
                yield return null;
                clock += Time.deltaTime;
                if (barrier != null && clock >= duration)
                {
                    try { onComplete?.Invoke(); }
                    finally { onComplete = null; ReleaseBarrier(); }
                }
                Draw(clock);
            }
            Destroy(gameObject);
        }

        void ReleaseBarrier()
        {
            if (manager != null && barrier != null) manager.animateItems.Remove(barrier);
            barrier = null;
        }

        void OnDestroy()
        {
            // sair ou recomeçar a fase cancela a conclusão: a pedra da partida antiga não conta na nova
            onComplete = null;
            ReleaseBarrier();
            if (chunks != null) Destroy(chunks.mesh);
            if (clouds != null) Destroy(clouds.mesh);
        }
    }
}
