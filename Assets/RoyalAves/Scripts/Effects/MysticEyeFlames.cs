// Fogo místico roxo saindo dos olhos das caveiras da fase difícil (botão de Play da home).
// Cada olho tem um brilho que pulsa e chamas pequenas que sobem, balançam, encolhem e somem.
// Tudo em UI (Image), sem partículas nem arte nova: a textura da chama é gerada uma vez em código.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Mystic Eye Flames")]
    public sealed class MysticEyeFlames : MonoBehaviour
    {
        /// Olhos visíveis na arte hard_skulls (fração da imagem, origem embaixo à esquerda).
        public static Vector2[] Eyes =
        {
            new Vector2(0.197f, 0.390f), new Vector2(0.371f, 0.422f),
            new Vector2(0.570f, 0.422f), new Vector2(0.799f, 0.372f),
        };
        /// Tamanho do olho em fração da largura da arte.
        public static float EyeSize = 0.10f;
        /// Chamas vivas por olho, duração de cada uma (s) e quanto sobem (em tamanhos de olho).
        public static int FlamesPerEye = 6;
        public static float FlameLife = 0.95f, Rise = 2.4f, Sway = 0.35f;
        public static Color Core = new Color(1f, 0.82f, 1f, 0.95f);
        public static Color Mid = new Color(0.78f, 0.32f, 1f, 0.85f);
        public static Color Edge = new Color(0.45f, 0.12f, 0.85f, 0f);

        static Sprite flameSprite, glowSprite;

        sealed class Flame { public RectTransform rt; public Image image; public float age, life, seed; public int eye; }
        readonly List<Flame> flames = new List<Flame>();
        readonly List<Image> glows = new List<Image>();
        RectTransform rect;

        void OnEnable()
        {
            rect = (RectTransform)transform;
            if (flames.Count == 0) Build();
        }

        void Build()
        {
            if (flameSprite == null) flameSprite = MakeSprite(true);
            if (glowSprite == null) glowSprite = MakeSprite(false);
            for (var e = 0; e < Eyes.Length; e++)
            {
                var glow = NewImage("Brilho" + e, glowSprite);
                glows.Add(glow);
                for (var i = 0; i < FlamesPerEye; i++)
                {
                    var f = new Flame { image = NewImage("Chama" + e + "_" + i, flameSprite), eye = e, seed = Random.value * 10f };
                    f.rt = f.image.rectTransform;
                    f.life = FlameLife * Random.Range(0.75f, 1.2f);
                    f.age = f.life * i / FlamesPerEye;   // já começam espalhadas, sem "rajada" inicial
                    flames.Add(f);
                }
            }
        }

        Image NewImage(string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)) { layer = gameObject.layer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.15f);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false;
            return image;
        }

        void Update()
        {
            // Área em que a arte aparece de fato (Image com preserveAspect fica centrada dentro do retângulo).
            var size = rect.rect.size;
            var origin = Vector2.zero;
            var art = GetComponent<Image>();
            if (art != null && art.preserveAspect && art.sprite != null && size.y > 0f)
            {
                var aspect = art.sprite.rect.width / art.sprite.rect.height;
                var drawn = size.x / size.y > aspect ? new Vector2(size.y * aspect, size.y) : new Vector2(size.x, size.x / aspect);
                origin = (size - drawn) * 0.5f;
                size = drawn;
            }
            var eye = EyeSize * size.x;
            var t = Time.unscaledTime;
            for (var e = 0; e < glows.Count; e++)
            {
                var g = glows[e].rectTransform;
                g.pivot = new Vector2(0.5f, 0.5f);
                g.anchoredPosition = origin + Vector2.Scale(Eyes[e], size);
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.1f + e * 1.7f);
                g.sizeDelta = Vector2.one * eye * (1.9f + 0.35f * pulse);
                var c = Mid; c.a = 0.45f + 0.25f * pulse;
                glows[e].color = c;
            }
            var dt = Time.unscaledDeltaTime;
            foreach (var f in flames)
            {
                f.age += dt;
                if (f.age >= f.life) { f.age -= f.life; f.life = FlameLife * Random.Range(0.75f, 1.2f); f.seed = Random.value * 10f; }
                var k = f.age / f.life;                                  // 0 nasce no olho, 1 some lá em cima
                var basePos = origin + Vector2.Scale(Eyes[f.eye], size);
                var sway = Mathf.Sin(t * 5f + f.seed) * Sway * eye * k;
                f.rt.anchoredPosition = basePos + new Vector2(sway, Rise * eye * Mathf.Pow(k, 0.8f) - eye * 0.15f);
                var s = Mathf.Lerp(1.05f, 0.35f, k) * (0.9f + 0.2f * Mathf.Sin(t * 13f + f.seed));
                f.rt.sizeDelta = new Vector2(eye * 0.85f * s, eye * 1.35f * s);
                f.rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 4f + f.seed) * 12f * k);
                var col = k < 0.35f ? Color.Lerp(Core, Mid, k / 0.35f) : Color.Lerp(Mid, Edge, (k - 0.35f) / 0.65f);
                col.a *= Mathf.SmoothStep(0f, 1f, k / 0.12f);           // entra suave
                f.image.color = col;
            }
        }

        // Chama = gota com ponta para cima e borda macia; brilho = círculo macio.
        static Sprite MakeSprite(bool flame)
        {
            const int W = 64, H = 96;
            int w = W, h = flame ? H : W;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = flame ? "MysticFlame" : "MysticGlow" };
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float a;
                    var u = (x + 0.5f) / w * 2f - 1f;
                    if (flame)
                    {
                        var v = (y + 0.5f) / h;                          // 0 embaixo, 1 na ponta
                        var half = Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((v - 0.3f) / 0.3f, 2f))) * (v < 0.3f ? 1f : 0f)
                                 + (v >= 0.3f ? Mathf.Pow(1f - (v - 0.3f) / 0.7f, 1.4f) : 0f);
                        a = half <= 0f ? 0f : Mathf.Clamp01(1f - Mathf.Abs(u) / half);
                        a = Mathf.SmoothStep(0f, 1f, a);
                    }
                    else
                    {
                        var vv = (y + 0.5f) / h * 2f - 1f;
                        var r = Mathf.Sqrt(u * u + vv * vv);
                        a = Mathf.Clamp01(1f - r); a *= a;
                    }
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.15f), 100f);
        }
    }
}
