// Vento passando na página da tela de carregamento: fitas claras e bem transparentes que atravessam o fundo
// da esquerda para a direita, ondulando de leve, com alguns grãos de poeira levados junto.
// É desenhado por malha, sem textura, e é função só do instante (Draw), como o resto da tela.
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Vento na página")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PageWindGraphic : MaskableGraphic
    {
        /// Opacidade das fitas no ponto mais forte.
        public static float Strength = 0.30f;
        /// Quantidade de fitas de vento.
        public static int Streaks = 9;
        /// Quantidade de grãos de poeira.
        public static int Specks = 16;
        /// Multiplica a velocidade do vento.
        public static float Speed = 1f;

        const int Steps = 22; // divisões ao longo da fita

        float time;

        /// Acha o vento da tela ou cria um logo acima do fundo.
        public static PageWindGraphic Ensure(Transform screen)
        {
            var wind = screen.GetComponentInChildren<PageWindGraphic>(true);
            if (wind != null) return wind;
            var go = new GameObject("Wind", typeof(RectTransform), typeof(CanvasRenderer)) { layer = screen.gameObject.layer };
            go.hideFlags = HideFlags.DontSave; // a prévia no editor não grava o vento dentro do prefab
            var rt = (RectTransform)go.transform;
            rt.SetParent(screen, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var background = screen.Find("Background");
            rt.SetSiblingIndex(background != null ? background.GetSiblingIndex() + 1 : 0);
            wind = go.AddComponent<PageWindGraphic>();
            wind.raycastTarget = false;
            return wind;
        }

        /// Desenha o instante `t` (segundos desde o começo).
        public void Draw(float t)
        {
            time = t * Speed;
            SetVerticesDirty();
        }

        static float Hash(float n)
        {
            var s = Mathf.Sin(n * 127.1f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            if (rect.width < 2f || rect.height < 2f) return;
            var w = rect.width; var h = rect.height;

            for (var i = 0; i < Streaks; i++)
            {
                var period = 4.2f + Hash(i + 0.3f) * 3.4f;
                var turn = time / period + Hash(i + 7.7f);
                var cycle = Mathf.Floor(turn);
                var u = turn - cycle;                                   // 0..1 ao longo da travessia
                var seed = i * 13.37f + cycle * 5.11f;
                var length = w * (0.38f + 0.34f * Hash(seed + 1f));
                var thick = h * (0.0035f + 0.0065f * Hash(seed + 2f));
                var baseY = rect.yMin + h * (0.06f + 0.88f * Hash(seed + 3f));
                var amp = h * (0.012f + 0.022f * Hash(seed + 4f));
                var k = (1.1f + 1.6f * Hash(seed + 5f)) * Mathf.PI * 2f / w;
                var phase = Hash(seed + 6f) * 6.283f;
                var fade = Mathf.SmoothStep(0f, 1f, u * 5f) * Mathf.SmoothStep(0f, 1f, (1f - u) * 5f);
                var headX = rect.xMin - w * 0.05f + u * (w * 1.1f + length);
                var a = Strength * fade * (0.55f + 0.45f * Hash(seed + 8f));

                var first = vh.currentVertCount;
                for (var s = 0; s <= Steps; s++)
                {
                    var p = s / (float)Steps;                           // 0 = cauda, 1 = ponta
                    var x = headX - (1f - p) * length;
                    var arg = x * k + phase - time * 0.6f;
                    var y = baseY + amp * Mathf.Sin(arg) + amp * 0.35f * Mathf.Sin(arg * 2.3f + 1.7f);
                    var slope = amp * k * (Mathf.Cos(arg) + 0.8f * Mathf.Cos(arg * 2.3f + 1.7f));
                    var normal = new Vector2(-slope, 1f).normalized;
                    var taper = Mathf.Pow(Mathf.Sin(Mathf.PI * p), 0.7f);
                    var along = Mathf.Pow(p, 1.4f) * Mathf.SmoothStep(0f, 1f, (1f - p) * 6f); // cauda some devagar
                    var half = thick * (0.25f + 0.75f * taper);
                    var c = new Color(1f, 1f, 1f, a * along) * color;
                    var edge = new Color(c.r, c.g, c.b, 0f);
                    var at = new Vector2(x, y);
                    vh.AddVert(at + normal * half, edge, Vector2.zero);
                    vh.AddVert(at, c, Vector2.zero);
                    vh.AddVert(at - normal * half, edge, Vector2.zero);
                    if (s == 0) continue;
                    var b = first + s * 3;
                    vh.AddTriangle(b - 3, b, b + 1); vh.AddTriangle(b - 3, b + 1, b - 2);
                    vh.AddTriangle(b - 2, b + 1, b + 2); vh.AddTriangle(b - 2, b + 2, b - 1);
                }
            }

            // Poeira: losangos pequenos levados pelo vento.
            for (var i = 0; i < Specks; i++)
            {
                var period = 5f + Hash(i + 40.3f) * 5f;
                var turn = time / period + Hash(i + 51.9f);
                var cycle = Mathf.Floor(turn);
                var u = turn - cycle;
                var seed = i * 9.71f + cycle * 3.33f + 100f;
                var x = rect.xMin - w * 0.05f + u * w * 1.1f;
                var y = rect.yMin + h * Hash(seed + 1f) + Mathf.Sin(u * 9f + Hash(seed + 2f) * 6.283f) * h * 0.02f;
                var size = h * (0.0018f + 0.0028f * Hash(seed + 3f));
                var a = Strength * 1.6f * Mathf.Sin(Mathf.PI * u) * (0.5f + 0.5f * Mathf.Sin(time * 3f + i));
                var c = new Color(1f, 1f, 1f, Mathf.Clamp01(a)) * color;
                var b = vh.currentVertCount;
                vh.AddVert(new Vector2(x - size * 1.8f, y), c, Vector2.zero);
                vh.AddVert(new Vector2(x, y + size), c, Vector2.zero);
                vh.AddVert(new Vector2(x + size * 1.8f, y), c, Vector2.zero);
                vh.AddVert(new Vector2(x, y - size), c, Vector2.zero);
                vh.AddTriangle(b, b + 1, b + 2); vh.AddTriangle(b, b + 2, b + 3);
            }
        }
    }
}
