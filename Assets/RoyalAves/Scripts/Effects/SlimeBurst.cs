// Estouro do slime ao destruir uma casa: o gel daquela casa incha (mesmo material da massa), estoura em clarão, anel de
// respingo, gotas que voam e caem, bolhas que sobem, e deixa uma poça que encolhe e some.
// A conta é uma só (SlimeBurst, em casas do tabuleiro, y para cima): o jogo desenha com SlimeBurstView e a janela
// Royal Magic/Blockers desenha a mesma coisa na tela do editor.
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class SlimeBurst
    {
        /// Quanto tempo o gel incha antes de estourar (segundos) e até onde ele incha.
        public static float Swell = 0.12f, SwellScale = 1.24f;
        /// Força com que os pedaços saem, e quantos são.
        public static float Force = 1f;
        public static int Globs = 8, Drops = 12, Bubbles = 4;

        public enum Kind { Splat, Ring, Glob, Drop, Bubble, Flash }

        public sealed class Bit
        {
            public Kind kind;
            public Vector2 at, speed;                       // casas, casas por segundo
            public float age, life, size, spin, gravity;
            // calculado a cada passo
            public Vector2 scale;                           // largura e altura em casas
            public float turn;                              // graus, sentido anti-horário
            public Color color;
            public bool Visible => age >= 0f && age < life;
        }

        public readonly List<Bit> Bits = new List<Bit>();   // na ordem de desenho
        float age;

        public SlimeBurst(Vector2 centre)
        {
            var wait = -Mathf.Max(0f, Swell);
            Bits.Add(new Bit { kind = Kind.Splat, at = centre, age = wait, life = 0.34f, size = 1.30f, turn = Random.Range(0f, 360f) });
            Bits.Add(new Bit { kind = Kind.Ring, at = centre, age = wait, life = 0.34f, size = 2.15f, turn = Random.Range(0f, 360f) });
            for (var i = 0; i < Globs + Drops; i++)
            {
                var big = i < Globs;
                var angle = (i + Random.Range(-0.4f, 0.4f)) * Mathf.PI * 2f / Mathf.Max(1, big ? Globs : Drops);
                var out_ = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var speed = (big ? Random.Range(2.0f, 3.8f) : Random.Range(3.0f, 5.4f)) * Force;
                Bits.Add(new Bit
                {
                    kind = big ? Kind.Glob : Kind.Drop, at = centre + out_ * Random.Range(0.08f, 0.28f),
                    speed = out_ * speed + Vector2.up * (big ? 1.8f : 1.2f) * Force, gravity = -11f, age = wait,
                    life = big ? Random.Range(0.45f, 0.70f) : Random.Range(0.28f, 0.52f), size = big ? Random.Range(0.22f, 0.36f) : Random.Range(0.08f, 0.14f),
                });
            }
            for (var i = 0; i < Bubbles; i++)
                Bits.Add(new Bit
                {
                    kind = Kind.Bubble, at = centre + Random.insideUnitCircle * 0.35f, speed = new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 1.1f)),
                    gravity = 1.2f, age = wait - Random.Range(0f, 0.08f), life = Random.Range(0.45f, 0.80f), size = Random.Range(0.14f, 0.28f),
                });
            Bits.Add(new Bit { kind = Kind.Flash, at = centre, age = wait, life = 0.16f, size = 1.65f });
        }

        /// Anda o tempo; false quando já acabou tudo.
        public bool Step(float dt)
        {
            age += dt;
            var alive = age < Swell * 1.4f;
            foreach (var bit in Bits)
            {
                bit.age += dt;
                if (bit.age < bit.life) alive = true;
                if (!bit.Visible) continue;
                var k = bit.age / bit.life;
                var open = 1f - (1f - k) * (1f - k) * (1f - k);          // abre depressa e freia
                var fade = 1f - Mathf.Clamp01((k - 0.55f) / 0.45f);
                var color = Color.white;
                switch (bit.kind)
                {
                    case Kind.Splat:
                    {
                        // espalha num instante, fica um pouco e encolhe
                        var size = bit.size * Mathf.Lerp(0.55f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(k * 4f), 3f)) * (1f - 0.35f * Mathf.Clamp01((k - 0.5f) / 0.5f));
                        bit.scale = new Vector2(size, size);
                        color.a = 0.75f * (1f - Mathf.Clamp01((k - 0.3f) / 0.7f));
                        break;
                    }
                    case Kind.Ring:
                        bit.scale = Vector2.one * Mathf.Lerp(0.55f, bit.size, open);
                        color.a = 1f - k * k;
                        break;
                    case Kind.Flash:
                        bit.scale = Vector2.one * bit.size * (0.6f + 0.4f * open);
                        color = new Color(0.80f, 1f, 0.55f, 0.90f * (1f - k));
                        break;
                    case Kind.Bubble:
                    {
                        bit.speed.y += bit.gravity * dt;
                        bit.at += bit.speed * dt;
                        // cresce um pouco e no fim estoura (estufa e some)
                        var pop = Mathf.Clamp01((k - 0.8f) / 0.2f);
                        bit.scale = Vector2.one * bit.size * (0.7f + 0.3f * open + 0.5f * pop);
                        color.a = 1f - pop;
                        break;
                    }
                    default:
                    {
                        bit.speed.y += bit.gravity * dt;
                        bit.speed *= Mathf.Exp(-1.6f * dt);
                        bit.at += bit.speed * dt;
                        // a gota estica no sentido do voo, com a ponta para trás
                        var fast = bit.speed.magnitude;
                        var stretch = 1f + Mathf.Clamp(fast * 0.11f, 0f, 0.65f);
                        var size = bit.size * (1f - 0.45f * k);
                        bit.scale = new Vector2(size / Mathf.Sqrt(stretch), size * stretch);
                        if (fast > 0.01f) bit.turn = Mathf.Atan2(-bit.speed.y, -bit.speed.x) * Mathf.Rad2Deg - 90f;
                        color.a = fade;
                        break;
                    }
                }
                bit.color = color;
            }
            return alive;
        }

        /// O gel inchando: tamanho em relação à casa e opacidade (0 = já estourou).
        public Vector2 Blob(out float alpha)
        {
            var u = age / Mathf.Max(0.01f, Swell);
            var grow = Mathf.Lerp(1f, SwellScale, Mathf.SmoothStep(0f, 1f, u)) + 0.18f * Mathf.Clamp01(u - 1f);
            var jelly = 0.09f * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI * 2.5f);
            alpha = Swell <= 0f ? 0f : 1f - Mathf.Clamp01((u - 1f) / 0.4f);
            return new Vector2(grow * (1f + jelly), grow * (1f - jelly));
        }

        // ------------------------------------------------------------------ artes

        static Texture2D blobMask, splat, ring, glob, bubble;

        /// Máscara de uma casa só (3 x 3, com a folga), para o gel inchando sair igual ao da massa.
        public static Texture2D BlobMask()
        {
            if (blobMask != null) return blobMask;
            var occupied = new bool[3, 3];
            occupied[1, 1] = true;
            return blobMask = SlimeOverlay.BuildMask(occupied, SlimeOverlay.PixelsPerCell);
        }

        public static Texture2D Texture(Kind kind)
        {
            switch (kind)
            {
                case Kind.Splat: return splat != null ? splat : splat = Paint(128, SplatPixel);
                case Kind.Ring: return ring != null ? ring : ring = Paint(128, RingPixel);
                case Kind.Bubble: return bubble != null ? bubble : bubble = Resources.Load<Texture2D>("Slime/Slime_Bubble");
                case Kind.Flash: return BlockerBits.DustTexture();
                default: return glob != null ? glob : glob = Resources.Load<Texture2D>("Slime/Slime_Droplet");
            }
        }

        static Texture2D Paint(int n, System.Func<float, float, float, Color> pixel)
        {
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                    pixels[y * n + x] = pixel((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f, 2f / n);
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        static readonly Color Body = new Color(0.17f, 0.78f, 0.06f), Deep = new Color(0.05f, 0.47f, 0.03f), Light = new Color(0.66f, 0.98f, 0.32f);

        // Poça: miolo com a borda em gomos irregulares e uns pingos soltos em volta.
        static Color SplatPixel(float u, float v, float px)
        {
            var r = Mathf.Sqrt(u * u + v * v);
            var a = Mathf.Atan2(v, u);
            var edge = 0.54f + 0.13f * Mathf.Sin(5f * a + 1.3f) + 0.09f * Mathf.Sin(9f * a + 4f) + 0.04f * Mathf.Sin(13f * a);
            var inside = edge - r;
            for (var i = 0; i < 7; i++)
            {
                var at = i * Mathf.PI * 2f / 7f + 0.35f * Mathf.Sin(i * 7.3f);
                var far = 0.78f + 0.12f * Mathf.Sin(i * 3.7f);
                var size = 0.055f + 0.035f * Mathf.Abs(Mathf.Sin(i * 5.1f));
                inside = Mathf.Max(inside, size - Vector2.Distance(new Vector2(u, v), new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * far));
            }
            var color = Color.Lerp(Deep, Body, Mathf.Clamp01(inside / 0.10f));
            color = Color.Lerp(color, Light, Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(-0.18f, 0.20f)) / 0.26f));
            color.a = Mathf.Clamp01(inside / px + 0.5f);
            return color;
        }

        // Anel de respingo: faixa ondulada, clara por dentro.
        static Color RingPixel(float u, float v, float px)
        {
            var r = Mathf.Sqrt(u * u + v * v);
            var a = Mathf.Atan2(v, u);
            var middle = 0.80f + 0.045f * Mathf.Sin(7f * a) + 0.025f * Mathf.Sin(12f * a + 2f);
            var half = 0.075f + 0.045f * Mathf.Sin(5f * a + 1f);
            var inside = half - Mathf.Abs(r - middle);
            var color = Color.Lerp(Body, Light, Mathf.Clamp01((middle - r) / half + 0.4f));
            color.a = Mathf.Clamp01(inside / px + 0.5f);
            return color;
        }
    }

    /// O estouro no jogo, filho do SlimeOverlay (posições no espaço do tabuleiro).
    public sealed class SlimeBurstView : MonoBehaviour
    {
        SlimeBurst model;
        float cell;
        Vector2 origin;
        Transform blob;
        Material blobMaterial;
        Mesh blobMesh;
        SpriteRenderer[] drawn;
        static readonly Dictionary<Texture2D, Sprite> sprites = new Dictionary<Texture2D, Sprite>();

        public static void Play(Transform parent, Vector3 centre, int col, int row, float cell, int sortingLayer, int order)
        {
            var holder = new GameObject("Estouro do slime") { layer = parent.gameObject.layer };
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = centre;
            holder.AddComponent<SlimeBurstView>().Build(col, row, cell, sortingLayer, order);
        }

        void Build(int col, int row, float size, int sortingLayer, int order)
        {
            cell = size;
            model = new SlimeBurst(Vector2.zero);

            blobMaterial = SlimeOverlay.NewMaterial();
            if (blobMaterial != null)
            {
                var gel = new GameObject("Gel inchando") { layer = gameObject.layer };
                gel.transform.SetParent(transform, false);
                blob = gel.transform;
                var half = cell * 1.5f;
                blobMesh = new Mesh { name = "Gel inchando" };
                blobMesh.vertices = new[] { new Vector3(-half, -half), new Vector3(half, -half), new Vector3(half, half), new Vector3(-half, half) };
                blobMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                blobMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                gel.AddComponent<MeshFilter>().sharedMesh = blobMesh;
                var renderer = gel.AddComponent<MeshRenderer>();
                blobMaterial.SetTexture("_Mask", SlimeBurst.BlobMask());
                blobMaterial.SetVector("_Grid", new Vector4(3f, 3f, col, -row));
                renderer.sharedMaterial = blobMaterial;
                renderer.sortingLayerID = sortingLayer; renderer.sortingOrder = order + 2;
            }

            drawn = new SpriteRenderer[model.Bits.Count];
            for (var i = 0; i < drawn.Length; i++)
            {
                var kind = model.Bits[i].kind;
                var holder = new GameObject(kind.ToString()) { layer = gameObject.layer };
                holder.transform.SetParent(transform, false);
                var renderer = holder.AddComponent<SpriteRenderer>();
                renderer.sprite = Whole(SlimeBurst.Texture(kind));
                renderer.sortingLayerID = sortingLayer;
                // poça e anel embaixo do gel inchando; gotas, bolhas e clarão por cima
                renderer.sortingOrder = order + (kind == SlimeBurst.Kind.Splat || kind == SlimeBurst.Kind.Ring ? 1 : kind == SlimeBurst.Kind.Flash ? 5 : 4);
                renderer.enabled = false;
                drawn[i] = renderer;
            }
            Draw();
        }

        // sprite de 1 unidade de largura
        static Sprite Whole(Texture2D texture)
        {
            if (texture == null) return null;
            if (sprites.TryGetValue(texture, out var sprite) && sprite != null) return sprite;
            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprites[texture] = sprite;
        }

        void Update()
        {
            if (!model.Step(Time.deltaTime)) { Destroy(gameObject); return; }
            Draw();
        }

        void Draw()
        {
            if (blob != null)
            {
                var scale = model.Blob(out var alpha);
                blob.gameObject.SetActive(alpha > 0f);
                blob.localScale = new Vector3(scale.x, scale.y, 1f);
                blobMaterial.SetFloat("_Alpha", alpha);
            }
            for (var i = 0; i < drawn.Length; i++)
            {
                var bit = model.Bits[i];
                var renderer = drawn[i];
                renderer.enabled = bit.Visible;
                if (!bit.Visible) continue;
                renderer.color = bit.color;
                var at = renderer.transform;
                at.localPosition = new Vector3(bit.at.x * cell, bit.at.y * cell, -0.01f);
                at.localRotation = Quaternion.Euler(0f, 0f, bit.turn);
                at.localScale = new Vector3(bit.scale.x * cell, bit.scale.y * cell, 1f);
            }
        }

        void OnDestroy()
        {
            if (blobMaterial != null) Destroy(blobMaterial);
            if (blobMesh != null) Destroy(blobMesh);
        }
    }
}
