// Pedacinhos que voam de um bloqueador (folhas, pétalas): sprites simples com arco, giro e sumiço, correndo no
// tabuleiro (continuam mesmo se o bloqueador for destruído). As texturas são desenhadas por código, em tons de cinza
// para a cor vir de quem solta. A janela Royal Magic/Blockers usa as mesmas texturas no preview.
using System.Collections;
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class BlockerBits
    {
        public sealed class Bit
        {
            public Transform at; public SpriteRenderer drawn; public Vector2 speed;
            /// age negativo = ainda não saiu; size em casas; aspect = altura / largura; grow > 0 = cresce (pó).
            public float age, life, size, turn, spin, grow, gravity, aspect = 1f, fade = 1f, flutter;
            /// Clarão e onda: abre rápido no começo e some a vida inteira (e não só no fim).
            public bool soft;
        }

        static Texture2D leafTexture, petalTexture, dustTexture, crumbTexture;
        static Sprite leafSprite, petalSprite, dustSprite, crumbSprite;

        /// Folha: amêndoa com ponta, nervura clara no meio, uma metade mais clara que a outra.
        public static Texture2D LeafTexture()
        {
            if (leafTexture != null) return leafTexture;
            const int w = 64, h = 40;
            leafTexture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h * 2f - 1f;
                    // meia largura: redonda atrás, pontuda na frente
                    var half = Mathf.Pow(Mathf.Sin(Mathf.Pow(u, 0.75f) * Mathf.PI), 0.85f) * 0.94f;
                    var alpha = Mathf.Clamp01((half - Mathf.Abs(v)) * h * 0.5f);
                    var shade = v > 0f ? 1f : 0.74f;
                    shade *= Mathf.Lerp(0.86f, 1.06f, u);
                    var rib = Mathf.Clamp01(1f - Mathf.Abs(v) * h * 0.22f);
                    shade += rib * 0.20f;
                    // veias em espinha
                    var vein = Mathf.Abs(Mathf.Sin((u * 5.5f - Mathf.Abs(v) * 1.6f) * Mathf.PI));
                    shade += (vein > 0.94f ? 0.07f : 0f) * (1f - rib);
                    pixels[y * w + x] = new Color(shade, shade, shade, alpha);
                }
            leafTexture.SetPixels(pixels); leafTexture.Apply();
            return leafTexture;
        }

        /// Pétala: gota arredondada, mais clara na borda de fora.
        public static Texture2D PetalTexture()
        {
            if (petalTexture != null) return petalTexture;
            const int n = 40;
            petalTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n * 2f - 1f;
                    var half = Mathf.Sin(Mathf.Pow(u, 1.4f) * Mathf.PI) * 0.92f;
                    var alpha = Mathf.Clamp01((half - Mathf.Abs(v)) * n * 0.5f);
                    var shade = Mathf.Lerp(0.78f, 1.08f, u) - Mathf.Abs(v) * 0.08f;
                    pixels[y * n + x] = new Color(shade, shade, shade, alpha);
                }
            petalTexture.SetPixels(pixels); petalTexture.Apply();
            return petalTexture;
        }

        /// Sopro: disco macio.
        public static Texture2D DustTexture()
        {
            if (dustTexture != null) return dustTexture;
            const int n = 48;
            dustTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var d = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                    pixels[y * n + x] = new Color(1f, 1f, 1f, d * d * (3f - 2f * d));
                }
            dustTexture.SetPixels(pixels); dustTexture.Apply();
            return dustTexture;
        }

        /// Caquinho: lasca triangular de cerâmica, com uma face clara e uma quina escura.
        public static Texture2D CrumbTexture()
        {
            if (crumbTexture != null) return crumbTexture;
            const int n = 32;
            crumbTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            Vector2 a = new Vector2(0.08f, 0.14f), b = new Vector2(0.94f, 0.30f), c = new Vector2(0.38f, 0.94f);
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var p = new Vector2((x + 0.5f) / n, (y + 0.5f) / n);
                    // distância (com sinal) até cada lado do triângulo: dentro, todas positivas
                    float d = Mathf.Min(Edge(a, b, p), Mathf.Min(Edge(b, c, p), Edge(c, a, p)));
                    var alpha = Mathf.Clamp01(d * n * 0.9f);
                    var shade = d < 0.07f ? 0.72f : Mathf.Lerp(0.90f, 1.08f, p.y);
                    pixels[y * n + x] = new Color(shade, shade, shade, alpha);
                }
            crumbTexture.SetPixels(pixels); crumbTexture.Apply();
            return crumbTexture;
        }

        static float Edge(Vector2 from, Vector2 to, Vector2 p)
        {
            var side = to - from;
            return (side.x * (p.y - from.y) - side.y * (p.x - from.x)) / side.magnitude;
        }

        public static Sprite CrumbSprite => crumbSprite != null ? crumbSprite : crumbSprite = Whole(CrumbTexture());
        public static Sprite DustSprite => dustSprite != null ? dustSprite : dustSprite = Whole(DustTexture());
        public static Sprite LeafSprite => leafSprite != null ? leafSprite : leafSprite = Whole(LeafTexture());
        public static Sprite PetalSprite => petalSprite != null ? petalSprite : petalSprite = Whole(PetalTexture());

        static Sprite Whole(Texture2D texture)
        {
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static readonly Color PetalPurple = new Color(0.78f, 0.30f, 0.86f), PetalCream = new Color(1f, 0.93f, 0.70f);

        /// Folhas (e pétalas) saindo de "centre" para todos os lados, com mais força para cima, caindo devagar e
        /// virando no ar. unit = lado da casa no mundo; radius = de quão longe do centro elas nascem (casas).
        public static void Leaves(FieldBoard field, Vector3 centre, float unit, float radius, int leaves, int petals, float force, int layer,
            Color dark, Color light, bool puff = false)
        {
            if (field == null || unit <= 0f) return;
            var bits = new List<Bit>();
            centre.z -= 0.05f;
            for (var i = 0; i < leaves + petals; i++)
            {
                var petal = i >= leaves;
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.2f, 3.6f) * force;
                var color = petal ? (Random.value < 0.5f ? PetalPurple : PetalCream) : Color.Lerp(dark, light, Random.value);
                var bit = New(field, petal ? PetalSprite : LeafSprite, color, centre + (Vector3)(Random.insideUnitCircle * radius * unit), layer);
                bit.speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.9f) * speed;
                bit.gravity = -6.5f; bit.flutter = Random.Range(0.4f, 1.1f);
                bit.life = Random.Range(0.6f, 1.1f); bit.size = petal ? Random.Range(0.12f, 0.17f) : Random.Range(0.18f, 0.34f);
                bit.aspect = petal ? 1f : 0.62f;
                bit.turn = Random.Range(0f, 360f); bit.spin = Random.Range(-420f, 420f);
                bit.age = -Random.Range(0f, 0.07f);
                bits.Add(bit);
            }
            for (var i = 0; puff && i < 8; i++)
            {
                var cloud = New(field, DustSprite, new Color(0.80f, 0.95f, 0.55f, 0.45f), centre + (Vector3)(Random.insideUnitCircle * radius * unit), layer, 1);
                cloud.speed = Random.insideUnitCircle * 0.9f; cloud.gravity = 0.3f; cloud.grow = Random.Range(0.5f, 0.9f);
                cloud.life = Random.Range(0.3f, 0.5f); cloud.size = Random.Range(0.35f, 0.55f);
                bits.Add(cloud);
            }
            Fly(field, bits, unit);
        }

        /// Caquinhos de cerâmica saltando de "centre" e um sopro de pó. colors = tons dos cacos.
        public static void Crumbs(FieldBoard field, Vector3 centre, float unit, float radius, int count, float force, int layer, Color[] colors, bool puff)
        {
            if (field == null || unit <= 0f) return;
            var bits = new List<Bit>();
            centre.z -= 0.06f;
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.5f, 4.2f) * force;
                var bit = New(field, CrumbSprite, colors[Random.Range(0, colors.Length)], centre + (Vector3)(Random.insideUnitCircle * radius * unit), layer, 4);
                bit.speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f + 1.1f) * speed;
                bit.gravity = -12f; bit.life = Random.Range(0.45f, 0.85f); bit.size = Random.Range(0.08f, 0.17f);
                bit.turn = Random.Range(0f, 360f); bit.spin = Random.Range(-900f, 900f);
                bit.age = -Random.Range(0f, 0.04f);
                bits.Add(bit);
            }
            for (var i = 0; puff && i < 6; i++)
            {
                var cloud = New(field, DustSprite, new Color(1f, 0.93f, 0.84f, 0.5f), centre + (Vector3)(Random.insideUnitCircle * radius * unit), layer, 1);
                cloud.speed = Random.insideUnitCircle * 1.0f; cloud.gravity = 0.3f; cloud.grow = Random.Range(0.6f, 1.0f);
                cloud.life = Random.Range(0.35f, 0.55f); cloud.size = Random.Range(0.4f, 0.6f);
                bits.Add(cloud);
            }
            Fly(field, bits, unit);
        }

        /// Cria um pedacinho parado em "at" (mundo), por cima do tabuleiro. Quem chama preenche o movimento e depois
        /// entrega a lista a Fly.
        public static Bit New(FieldBoard field, Sprite sprite, Color color, Vector3 at, int layer, int order = 2)
        {
            var holder = new GameObject("Pedacinho") { layer = layer };
            holder.transform.SetParent(field.transform, true);
            holder.transform.position = at;
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite; drawn.color = color;
            drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + order;
            drawn.enabled = false;
            return new Bit { at = holder.transform, drawn = drawn, fade = color.a };
        }

        /// Solta os pedacinhos. unit = lado da casa no mundo (velocidades e tamanhos são em casas; y para cima).
        public static void Fly(FieldBoard field, List<Bit> bits, float unit)
        {
            if (field != null && bits != null && bits.Count > 0) field.StartCoroutine(Run(bits, unit));
        }

        static IEnumerator Run(List<Bit> bits, float unit)
        {
            var alive = bits.Count;
            while (alive > 0)
            {
                var dt = Time.deltaTime; alive = 0;
                foreach (var bit in bits)
                {
                    if (bit.at == null) continue;
                    bit.age += dt;
                    if (bit.age < 0f) { alive++; continue; }
                    if (bit.age >= bit.life) { Object.Destroy(bit.at.gameObject); bit.at = null; continue; }
                    alive++;
                    bit.speed.y += bit.gravity * dt; bit.speed *= Mathf.Exp(-1.8f * dt);
                    // folha caindo: balança de lado enquanto desce
                    var sway = bit.flutter > 0f ? Mathf.Sin(bit.age * 9f + bit.turn) * bit.flutter : 0f;
                    bit.at.position += new Vector3(bit.speed.x + sway, bit.speed.y, 0f) * (dt * unit);
                    var k = bit.age / bit.life;
                    var size = bit.size * unit * (bit.grow > 0f ? 1f + bit.grow * (bit.soft ? k * (2f - k) : k) * 2f : 1f - 0.35f * k);
                    bit.at.localScale = Vector3.one;
                    var world = bit.at.lossyScale;
                    // a folha "vira" no ar: a altura abre e fecha
                    var flip = bit.flutter > 0f ? 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(bit.age * 7f + bit.turn)) : 1f;
                    bit.at.localScale = new Vector3(size / Mathf.Max(0.0001f, Mathf.Abs(world.x)), size * bit.aspect * flip / Mathf.Max(0.0001f, Mathf.Abs(world.y)), 1f);
                    bit.at.rotation = Quaternion.Euler(0f, 0f, bit.turn + bit.spin * bit.age);
                    var color = bit.drawn.color; color.a = bit.fade * (bit.soft ? (1f - k) * (1f - k * 0.5f) : 1f - Mathf.Clamp01((k - 0.6f) / 0.4f));
                    bit.drawn.color = color; bit.drawn.enabled = true;
                }
                yield return null;
            }
        }
    }
}
