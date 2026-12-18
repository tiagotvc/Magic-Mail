// Estouro da light ball: no lugar da bola, um clarão branco redondo que cresce num estalo e abre num anel, com um
// brilho roxo por trás. Vive sozinho (a bola some junto com o estouro) e se apaga ao terminar.
// Roda no jogo (Update) e na janela de preview (ManualStep). Só visual.
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("")]
    public sealed class LightBallBurst : MonoBehaviour
    {
        /// Duração total (s).
        public static float Seconds = 0.38f;
        /// Diâmetros em casas: clarão (começo e fim), anel (começo e fim) e brilho roxo.
        public static Vector2 FlashSize = new Vector2(0.9f, 2.3f), RingSize = new Vector2(1.2f, 3.1f);
        public static float GlowSize = 3.4f;
        public static Color Glow = new Color(0.62f, 0.2f, 1f);

        const int Order = 405;      // por cima dos raios e da bola (LightBallLaser usa 400 a 404)
        static Material flashMaterial, ringMaterial, glowMaterial;
        static Sprite flashSprite, ringSprite, glowSprite;

        SpriteRenderer flash, ring, glow;
        float age, cell;
        bool manual, running;

        public bool Running => running;

        /// "cell" = lado de uma casa em unidades do mundo. "parent" só é preciso no preview (cena da janela).
        public static LightBallBurst Play(Vector3 at, float cell, int sortingLayer, Transform parent = null, bool manual = false)
        {
            MakeShared();
            var go = new GameObject("Light ball burst") { hideFlags = HideFlags.DontSave };
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = at;
            var burst = go.AddComponent<LightBallBurst>();
            burst.cell = Mathf.Max(0.01f, cell);
            burst.manual = manual;
            burst.running = true;
            burst.glow = burst.Make("Brilho", glowMaterial, glowSprite, sortingLayer, Order);
            burst.ring = burst.Make("Anel", ringMaterial, ringSprite, sortingLayer, Order + 1);
            burst.flash = burst.Make("Clarão", flashMaterial, flashSprite, sortingLayer, Order + 2);
            burst.Step(0f);
            return burst;
        }

        public void ManualStep(float dt) { if (manual && running) Step(dt); }

        public void Stop()
        {
            running = false;
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }

        void Update() { if (!manual && running) Step(Time.deltaTime); }

        void Step(float dt)
        {
            age += dt;
            var u = age / Mathf.Max(0.01f, Seconds);
            if (u >= 1f) { Stop(); return; }
            var grow = 1f - (1f - u) * (1f - u) * (1f - u);      // abre num estalo e desacelera
            // clarão: branco cheio no começo, some enquanto o anel abre
            Set(flash, Mathf.Lerp(FlashSize.x, FlashSize.y, grow), Color.white, 1f - Mathf.SmoothStep(0.22f, 0.6f, u));
            Set(ring, Mathf.Lerp(RingSize.x, RingSize.y, grow), Color.white, Mathf.SmoothStep(0f, 0.15f, u) * (1f - Mathf.SmoothStep(0.45f, 1f, u)));
            Set(glow, GlowSize * (0.6f + 0.4f * grow), Glow, 0.7f * (1f - u) * (1f - u));
        }

        void Set(SpriteRenderer sr, float size, Color color, float alpha)
        {
            sr.enabled = alpha > 0.001f;
            if (!sr.enabled) return;
            var parent = transform.lossyScale;
            var side = size * cell / Mathf.Max(0.001f, sr.sprite.bounds.size.x);
            sr.transform.localScale = new Vector3(side / Mathf.Max(0.001f, Mathf.Abs(parent.x)), side / Mathf.Max(0.001f, Mathf.Abs(parent.y)), 1f);
            color.a = alpha;
            sr.color = color;
        }

        SpriteRenderer Make(string name, Material material, Sprite sprite, int layer, int order)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.sortingLayerID = layer;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        static void MakeShared()
        {
            if (flashMaterial != null && ringMaterial != null && glowMaterial != null && flashSprite != null && ringSprite != null && glowSprite != null) return;
            var alpha = Shader.Find("RoyalAves/CosmicArcAlpha");
            if (alpha == null) alpha = Resources.Load<Shader>("Shaders/CosmicArcAlpha");
            if (alpha == null) alpha = Shader.Find("Sprites/Default");
            var add = Shader.Find("RoyalAves/CosmicArc");
            if (add == null) add = Resources.Load<Shader>("Shaders/CosmicArc");
            if (add == null) add = alpha;
            // clarão: disco cheio com a borda macia; anel: faixa fina perto da borda, mais macia por dentro; brilho: esfumado
            flashSprite = Circle(d => Mathf.Clamp01((1f - d) / 0.22f));
            ringSprite = Circle(d => d > 0.9f ? Mathf.Clamp01((1f - d) / 0.1f) : Mathf.Pow(Mathf.Clamp01((d - 0.55f) / 0.35f), 2.4f));
            glowSprite = Circle(d => Mathf.Pow(1f - d, 2.2f));
            // um material por textura (o preview desenha os sprites do mesmo material com a textura do primeiro)
            flashMaterial = new Material(alpha) { name = "Light ball burst flash", hideFlags = HideFlags.HideAndDontSave, mainTexture = flashSprite.texture };
            ringMaterial = new Material(alpha) { name = "Light ball burst ring", hideFlags = HideFlags.HideAndDontSave, mainTexture = ringSprite.texture };
            glowMaterial = new Material(add) { name = "Light ball burst glow", hideFlags = HideFlags.HideAndDontSave, mainTexture = glowSprite.texture };
        }

        // textura redonda: "shape" recebe a distância ao centro (0 no meio, 1 na borda) e devolve o alfa
        static Sprite Circle(System.Func<float, float> shape)
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color[s * s];
            for (var y = 0; y < s; y++)
                for (var x = 0; x < s; x++)
                {
                    var d = new Vector2(x + 0.5f - s * 0.5f, y + 0.5f - s * 0.5f).magnitude / (s * 0.5f);
                    px[y * s + x] = new Color(1f, 1f, 1f, d >= 1f ? 0f : Mathf.Clamp01(shape(d)));
                }
            tex.SetPixels(px); tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
