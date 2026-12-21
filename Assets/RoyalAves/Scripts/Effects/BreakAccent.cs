// Reforço comum das quebras: clarão curto, onda que abre, lascas grandes na cor do material e brilhos. Cada bloqueador
// continua com os cacos próprios; isto entra junto, para a quebra ser vista de longe. Só visual.
// Muitas quebras no mesmo instante (light ball, foguetes) reduzem sozinhas a quantidade de peças de cada uma.
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class BreakAccent
    {
        /// Força geral (0 desliga; 1 = padrão).
        public static float Strength = 1f;
        /// Lascas grandes e brilhos de uma quebra sozinha.
        public static int Chunks = 9, Glints = 5;

        static Texture2D ringTexture;
        static Sprite ringSprite;
        static float windowStart;
        static int inWindow;

        /// Quebra de um bloqueador. size = lado do bloqueador em casas (1, ou 2 nos 2x2); unit = lado da casa no mundo.
        /// tones = cores do material, a mais clara por último.
        public static void Play(FieldBoard field, Vector3 centre, float unit, int layer, Color[] tones, float size = 1f)
        {
            if (field == null || unit <= 0f || tones == null || tones.Length == 0 || Strength <= 0f) return;
            var crowd = Crowd();
            var bits = new List<BlockerBits.Bit>();
            var light = tones[tones.Length - 1];
            centre.z -= 0.05f;

            var flash = BlockerBits.New(field, BlockerBits.DustSprite, Color.Lerp(light, Color.white, 0.75f), centre, layer, 1);
            flash.life = 0.20f; flash.size = 1.35f * size; flash.grow = 0.25f; flash.soft = true;
            bits.Add(flash);
            Ring(field, bits, centre, layer, Color.Lerp(light, Color.white, 0.35f), 0.95f, size);

            var chunks = Mathf.RoundToInt(Chunks * Strength * Mathf.Lerp(1f, 1.6f, size - 1f) * crowd);
            for (var i = 0; i < chunks; i++)
            {
                // espalhadas em leque, para nenhum lado ficar vazio
                var angle = (i + Random.Range(0.15f, 0.85f)) / chunks * Mathf.PI * 2f;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var bit = BlockerBits.New(field, BlockerBits.CrumbSprite, tones[Random.Range(0, tones.Length)],
                    centre + (Vector3)(way * (0.22f * size * unit)), layer, 5);
                bit.speed = way * Random.Range(3.2f, 5.0f) + Vector2.up * 1.8f;
                bit.gravity = -13f; bit.life = Random.Range(0.55f, 0.85f); bit.size = Random.Range(0.17f, 0.28f);
                bit.turn = Random.Range(0f, 360f); bit.spin = Random.Range(-700f, 700f);
                bits.Add(bit);
            }
            AddGlints(field, bits, centre, layer, Mathf.RoundToInt(Glints * Strength * crowd), 0.55f * size * unit);
            BlockerBits.Fly(field, bits, unit);
        }

        /// Versão leve, para o que é tirado do chão (grama): onda fina e brilhos, sem clarão nem lascas.
        public static void Soft(FieldBoard field, Vector3 centre, float unit, int layer, Color tone)
        {
            if (field == null || unit <= 0f || Strength <= 0f) return;
            var crowd = Crowd();
            var bits = new List<BlockerBits.Bit>();
            centre.z -= 0.05f;
            Ring(field, bits, centre, layer, Color.Lerp(tone, Color.white, 0.4f), 0.6f, 0.85f);
            AddGlints(field, bits, centre, layer, Mathf.RoundToInt(3 * Strength * crowd), 0.4f * unit);
            BlockerBits.Fly(field, bits, unit);
        }

        static void Ring(FieldBoard field, List<BlockerBits.Bit> bits, Vector3 centre, int layer, Color color, float alpha, float size)
        {
            color.a = alpha;
            var ring = BlockerBits.New(field, RingSprite, color, centre, layer, 1);
            ring.life = 0.32f; ring.size = 0.7f * size; ring.grow = 0.75f; ring.soft = true;
            bits.Add(ring);
        }

        static void AddGlints(FieldBoard field, List<BlockerBits.Bit> bits, Vector3 centre, int layer, int count, float radius)
        {
            for (var i = 0; i < count; i++)
            {
                var glint = BlockerBits.New(field, PotionShatter.GlintSprite, Color.white, centre + (Vector3)(Random.insideUnitCircle * radius), layer, 6);
                glint.life = Random.Range(0.25f, 0.45f); glint.size = Random.Range(0.20f, 0.38f);
                glint.spin = Random.Range(-120f, 120f); glint.age = -Random.Range(0f, 0.15f);
                bits.Add(glint);
            }
        }

        /// Reforço a partir do desenho que está quebrando: acha o tabuleiro e a casa sozinho.
        public static void Play(SpriteRenderer source, Color[] tones, float size = 1f)
        {
            var field = source != null ? source.GetComponentInParent<FieldBoard>() : null;
            if (field != null) Play(field, source.bounds.center, Unit(field), source.gameObject.layer, tones, size);
        }

        public static void Soft(SpriteRenderer source, Color tone)
        {
            var field = source != null ? source.GetComponentInParent<FieldBoard>() : null;
            if (field != null) Soft(field, source.bounds.center, Unit(field), source.gameObject.layer, tone);
        }

        static float Unit(FieldBoard field) => field.squareWidth * Mathf.Abs(field.transform.lossyScale.x);

        // 1 com poucas quebras juntas; cai até 0,25 quando muitas acontecem no mesmo décimo de segundo.
        static float Crowd()
        {
            if (Time.time - windowStart > 0.12f || Time.time < windowStart) { windowStart = Time.time; inWindow = 0; }
            inWindow++;
            return inWindow <= 4 ? 1f : inWindow <= 9 ? 0.55f : 0.25f;
        }

        static Sprite RingSprite
        {
            get
            {
                if (ringSprite != null) return ringSprite;
                const int n = 128;
                ringTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[n * n];
                for (var y = 0; y < n; y++)
                    for (var x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        var r = Mathf.Sqrt(u * u + v * v);
                        // borda de fora firme, de dentro esfumada
                        var alpha = r > 0.86f ? Mathf.Clamp01((0.96f - r) / 0.10f) : Mathf.Pow(Mathf.Clamp01((r - 0.50f) / 0.36f), 2f);
                        pixels[y * n + x] = new Color(1f, 1f, 1f, alpha);
                    }
                ringTexture.SetPixels(pixels); ringTexture.Apply();
                ringSprite = Sprite.Create(ringTexture, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), n);
                ringSprite.hideFlags = HideFlags.HideAndDontSave;
                return ringSprite;
            }
        }
    }
}
