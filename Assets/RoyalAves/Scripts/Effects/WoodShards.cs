// Quebra de madeira do caixote, recortando a própria arte: a tábua pregada que sai parte-se em duas com uma rachadura
// dentada, e no último golpe o caixote desmonta nas madeiras que ele tem (as quatro vigas da moldura, cada uma partida,
// e as três ripas do meio). Junto vão farpas e pó de serragem. A janela Royal Magic/Blockers usa os mesmos recortes e o
// mesmo lançamento.
using System.Collections.Generic;
using RoyalAves.Gameplay;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class WoodShards
    {
        /// Queda (casas por segundo ao quadrado), vida de cada pedaço (segundos), quando começa a sumir (fração) e força.
        public static float Gravity = 12f, Life = 0.85f, FadeFrom = 0.65f, Force = 1f;
        /// Farpas quando uma tábua parte e quando o caixote desmonta.
        public static int PlankSplinters = 14, CrateSplinters = 30;
        /// Quanto a sombra de cada pedaço fica abaixo dele (casas).
        public static float ShadowDrop = 0.08f;
        public static readonly Color WoodDark = new Color(0.62f, 0.24f, 0.02f), WoodLight = new Color(1f, 0.68f, 0.20f), WoodCore = new Color(1f, 0.84f, 0.50f);

        // Ponto na arte do caixote (546 x 536 px, medido a partir do topo) em fração da imagem, y para cima.
        static Vector2 P(float x, float y) => new Vector2(x / 546f, 1f - y / 536f);

        /// Caixote inteiro: 0 a 7 = vigas da moldura (cima, baixo, esquerda, direita, cada uma em duas); 8 a 13 = ripas.
        public static readonly Vector2[][] Crate =
        {
            new[] { P(38, 24), P(62, 2), P(250, 2), P(232, 45), P(262, 70), P(240, 110), P(118, 110) },
            new[] { P(250, 2), P(484, 2), P(508, 24), P(425, 110), P(240, 110), P(262, 70), P(232, 45) },
            new[] { P(118, 422), P(322, 422), P(296, 462), P(330, 490), P(305, 534), P(62, 534), P(38, 512) },
            new[] { P(322, 422), P(425, 422), P(508, 512), P(484, 534), P(305, 534), P(330, 490), P(296, 462) },
            new[] { P(14, 48), P(38, 24), P(118, 110), P(118, 300), P(75, 275), P(48, 312), P(14, 292) },
            new[] { P(14, 292), P(48, 312), P(75, 275), P(118, 300), P(118, 422), P(38, 512), P(14, 486) },
            new[] { P(508, 24), P(532, 48), P(532, 222), P(497, 246), P(470, 212), P(425, 232), P(425, 110) },
            new[] { P(425, 232), P(470, 212), P(497, 246), P(532, 222), P(532, 486), P(508, 512), P(425, 422) },
            new[] { P(118, 110), P(300, 110), P(272, 140), P(305, 165), P(282, 204), P(118, 204) },
            new[] { P(300, 110), P(425, 110), P(425, 204), P(282, 204), P(305, 165), P(272, 140) },
            new[] { P(118, 204), P(230, 204), P(262, 240), P(226, 275), P(250, 328), P(118, 328) },
            new[] { P(230, 204), P(425, 204), P(425, 328), P(250, 328), P(226, 275), P(262, 240) },
            new[] { P(118, 328), P(320, 328), P(290, 355), P(325, 385), P(300, 422), P(118, 422) },
            new[] { P(320, 328), P(425, 328), P(425, 422), P(300, 422), P(325, 385), P(290, 355) },
        };

        /// Tábua pregada, partida em duas (fração da arte da tábua).
        public static readonly Vector2[][] Plank =
        {
            new[] { new Vector2(0f, 0f), new Vector2(0.54f, 0f), new Vector2(0.45f, 0.30f), new Vector2(0.57f, 0.52f), new Vector2(0.44f, 0.74f), new Vector2(0.50f, 1f), new Vector2(0f, 1f) },
            new[] { new Vector2(0.54f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0.50f, 1f), new Vector2(0.44f, 0.74f), new Vector2(0.57f, 0.52f), new Vector2(0.45f, 0.30f) },
        };

        public static Vector2 Centre(Vector2[] outline)
        {
            var sum = Vector2.zero;
            foreach (var point in outline) sum += point;
            return sum / outline.Length;
        }

        /// Lançamento de um pedaço: velocidade (casas/s, y para cima) e giro (graus/s).
        public static void Throw(bool plank, int index, out Vector2 speed, out float spin)
        {
            if (plank)
            {
                var side = index == 0 ? -1f : 1f;
                speed = new Vector2(side * Random.Range(1.3f, 2.2f), Random.Range(2.4f, 3.4f)) * Force;
                spin = -side * Random.Range(180f, 340f);
                return;
            }
            var away = Centre(Crate[index]) - new Vector2(0.5f, 0.5f);
            var beam = index < 8;
            speed = (away.normalized * Random.Range(beam ? 2.0f : 1.0f, beam ? 3.4f : 2.4f) + new Vector2(0f, Random.Range(1.4f, beam ? 2.6f : 3.6f))) * Force;
            spin = Random.Range(160f, beam ? 380f : 520f) * (Random.value < 0.5f ? -1f : 1f);
        }

        static Sprite splinter, dust;
        public static Sprite SplinterSprite => splinter != null ? splinter : splinter = Whole(BambooLayer.ChipTexture());
        static Sprite DustPuff => dust != null ? dust : dust = Whole(BambooLayer.DustTexture());

        static Sprite Whole(Texture2D texture)
        {
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// Uma tábua pregada parte ao meio. centre e size (largura, altura) no mundo.
        public static void BreakPlank(SpriteRenderer source, Sprite art, Vector3 centre, Vector2 size, float cell, Color[] tones = null)
        {
            if (source == null || art == null) return;
            var runner = Runner.Create(source, art, cell);
            runner.tones = tones;
            for (var i = 0; i < Plank.Length; i++) { Throw(true, i, out var speed, out var spin); runner.Piece(Plank[i], centre, size, speed, spin, 0f); }
            runner.Splinters(centre, new Vector2(0.10f, 0.16f), PlankSplinters, 0.9f);
            runner.Dust(centre, 0.30f, 4);
        }

        /// O caixote desmonta. "source" ainda precisa estar com a arte dele.
        public static void BreakCrate(SpriteRenderer source, Color[] tones = null)
        {
            if (source == null || source.sprite == null) return;
            var size = (Vector2)source.bounds.size; var centre = source.bounds.center; var cell = size.x;
            var runner = Runner.Create(source, source.sprite, cell);
            runner.tones = tones;
            for (var i = 0; i < Crate.Length; i++)
            {
                Throw(false, i, out var speed, out var spin);
                runner.Piece(Crate[i], centre, size, speed, spin, i < 8 ? 0f : Random.Range(0.02f, 0.06f));
            }
            runner.Splinters(centre, new Vector2(0.40f, 0.40f), CrateSplinters, 1.15f);
            runner.Dust(centre, 0.40f, 9);
        }

        /// Só farpas (golpe nos ferros, toque).
        public static void Chips(SpriteRenderer source, Vector3 at, float cell, int count, float force, Color[] tones = null)
        {
            if (source == null || source.sprite == null || count <= 0) return;
            var runner = Runner.Create(source, source.sprite, cell);
            runner.tones = tones;
            runner.Splinters(at, new Vector2(0.08f, 0.08f), count, force);
        }

        sealed class Runner : MonoBehaviour
        {
            sealed class Bit
            {
                public Transform at; public Mesh mesh; public Color32[] colors; public SpriteRenderer drawn;
                public Vector2 speed; public Vector3 scale; public Color color; public float spin, age, life, gravity, grow, pop; public float shade = 1f;
            }

            readonly List<Bit> bits = new List<Bit>();
            Material material;
            /// Tons das farpas e do pó (escuro, claro, miolo); nulo = a madeira laranja.
            public Color[] tones;
            Sprite art;
            float cell;
            int order, layer;

            public static Runner Create(SpriteRenderer source, Sprite art, float cell)
            {
                var root = new GameObject("Madeira quebrando") { layer = source.gameObject.layer };
                // junto do tabuleiro: trocar de fase leva os pedaços junto
                if (source.transform.parent != null) root.transform.SetParent(source.transform.parent.parent, true);
                var runner = root.AddComponent<Runner>();
                runner.art = art; runner.cell = cell; runner.layer = source.gameObject.layer;
                runner.material = new Material(source.sharedMaterial) { mainTexture = art.texture };
                return runner;
            }

            GameObject Holder(string label, Vector3 at)
            {
                var holder = new GameObject(label) { layer = layer };
                holder.transform.SetParent(transform, true);
                holder.transform.position = at;
                return holder;
            }

            // Escala no mundo, desfazendo a do tabuleiro.
            Vector3 World(float x, float y)
            {
                var parent = transform.lossyScale;
                return new Vector3(x / Mathf.Max(0.0001f, Mathf.Abs(parent.x)), y / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
            }

            public void Piece(Vector2[] outline, Vector3 centre, Vector2 size, Vector2 speed, float spin, float delay)
            {
                var middle = Centre(outline);
                var holder = Holder("Pedaço", centre + new Vector3((middle.x - 0.5f) * size.x, (middle.y - 0.5f) * size.y, -0.05f));
                holder.transform.localScale = World(1f, 1f);
                var rect = art.textureRect;
                var vertices = new Vector3[outline.Length + 1]; var uv = new Vector2[vertices.Length]; var colors = new Color32[vertices.Length];
                var triangles = new int[outline.Length * 3];
                for (var v = 0; v < vertices.Length; v++)
                {
                    var point = v == 0 ? middle : outline[v - 1];
                    vertices[v] = Vector2.Scale(point - middle, size);
                    uv[v] = new Vector2((rect.x + point.x * rect.width) / art.texture.width, (rect.y + point.y * rect.height) / art.texture.height);
                    colors[v] = new Color32(255, 255, 255, 255);
                }
                for (var edge = 0; edge < outline.Length; edge++)
                {
                    triangles[edge * 3] = 0; triangles[edge * 3 + 1] = edge + 1; triangles[edge * 3 + 2] = (edge + 1) % outline.Length + 1;
                }
                var mesh = new Mesh { name = "Madeira", vertices = vertices, uv = uv, triangles = triangles, colors32 = colors };
                mesh.RecalculateBounds();
                holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = holder.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = material;
                drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + 1 + order++;
                var piece = new Bit { at = holder.transform, mesh = mesh, colors = colors, speed = speed, spin = spin, age = -delay, life = Life, gravity = Gravity, pop = 0.12f, scale = holder.transform.localScale };
                bits.Add(piece);
                // sombra: o mesmo recorte em preto, um pouco abaixo, por baixo de todos os pedaços
                var cast = Holder("Sombra", holder.transform.position + Vector3.down * (ShadowDrop * cell));
                cast.transform.localScale = piece.scale;
                var dark = new Color32[colors.Length];
                for (var v = 0; v < dark.Length; v++) dark[v] = new Color32(0, 0, 0, (byte)(255f * SoftShadow.Opacity));
                var flat = new Mesh { name = "Sombra da madeira", vertices = vertices, uv = uv, triangles = triangles, colors32 = dark };
                flat.RecalculateBounds();
                cast.AddComponent<MeshFilter>().sharedMesh = flat;
                var under = cast.AddComponent<MeshRenderer>();
                under.sharedMaterial = material;
                under.sortingLayerName = PowerUpEffectOrder.SortingLayer; under.sortingOrder = PowerUpEffectOrder.Value;
                bits.Add(new Bit { at = cast.transform, mesh = flat, colors = dark, speed = speed, spin = spin, age = -delay, life = Life, gravity = Gravity, pop = 0.12f, scale = piece.scale, shade = SoftShadow.Opacity });
            }

            SpriteRenderer Sprite(Sprite sprite, Vector3 at, Color color, int sorting)
            {
                var drawn = Holder("Farpa", at).AddComponent<SpriteRenderer>();
                drawn.sprite = sprite; drawn.color = color;
                drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + sorting;
                return drawn;
            }

            public void Splinters(Vector3 centre, Vector2 spread, int count, float force)
            {
                for (var i = 0; i < count; i++)
                {
                    var offset = new Vector2(Random.Range(-spread.x, spread.x), Random.Range(-spread.y, spread.y));
                    var angle = Random.Range(0f, Mathf.PI * 2f);
                    var color = i % 4 == 0 ? (tones != null ? tones[2] : WoodCore)
                        : Color.Lerp(tones != null ? tones[0] : WoodDark, tones != null ? tones[1] : WoodLight, Random.value);
                    var drawn = Sprite(SplinterSprite, centre + (Vector3)(offset * cell), color, 30);
                    var size = cell * Random.Range(0.16f, 0.40f);
                    drawn.transform.localScale = World(size, size);
                    drawn.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                    bits.Add(new Bit
                    {
                        at = drawn.transform, drawn = drawn, color = color, scale = drawn.transform.localScale,
                        speed = (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.4f, 4.2f) + Vector2.up * 1.4f) * force,
                        spin = Random.Range(-720f, 720f), life = Random.Range(0.4f, 0.8f), gravity = Gravity,
                    });
                }
            }

            public void Dust(Vector3 centre, float radius, int count)
            {
                for (var i = 0; i < count; i++)
                {
                    var color = tones != null ? Color.Lerp(tones[2], Color.white, 0.3f) : new Color(1f, 0.82f, 0.55f);
                    color.a = 0.45f;
                    var drawn = Sprite(DustPuff, centre + (Vector3)(Random.insideUnitCircle * radius * cell), color, 0);
                    var size = cell * Random.Range(0.4f, 0.7f);
                    drawn.transform.localScale = World(size, size);
                    bits.Add(new Bit
                    {
                        at = drawn.transform, drawn = drawn, color = color, scale = drawn.transform.localScale,
                        speed = Random.insideUnitCircle * 1.1f, life = Random.Range(0.3f, 0.55f), gravity = -0.4f, grow = Random.Range(0.8f, 1.4f),
                    });
                }
            }

            void Update()
            {
                var dt = Time.deltaTime; var alive = false;
                foreach (var bit in bits)
                {
                    if (bit.at == null) continue;
                    alive = true;
                    bit.age += dt;
                    if (bit.age < 0f) continue;
                    if (bit.age >= bit.life) { if (bit.mesh != null) Destroy(bit.mesh); Destroy(bit.at.gameObject); bit.at = null; continue; }
                    var k = bit.age / bit.life;
                    bit.speed.y -= bit.gravity * dt;
                    bit.at.position += (Vector3)(bit.speed * (dt * cell));
                    bit.at.Rotate(0f, 0f, bit.spin * dt);
                    var scale = 1f + bit.grow * k + bit.pop * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k / 0.3f));
                    bit.at.localScale = bit.scale * scale;
                    var fade = 1f - Mathf.Clamp01((k - FadeFrom) / Mathf.Max(0.01f, 1f - FadeFrom));
                    if (bit.mesh != null)
                    {
                        var alpha = (byte)(255f * fade * bit.shade);
                        for (var v = 0; v < bit.colors.Length; v++) bit.colors[v].a = alpha;
                        bit.mesh.colors32 = bit.colors;
                    }
                    else { var color = bit.color; color.a *= bit.grow > 0f ? 1f - k : fade; bit.drawn.color = color; }
                }
                if (!alive) Destroy(gameObject);
            }

            void OnDestroy()
            {
                foreach (var bit in bits) if (bit.mesh != null) Destroy(bit.mesh);
                if (material != null) Destroy(material);
            }
        }
    }
}
