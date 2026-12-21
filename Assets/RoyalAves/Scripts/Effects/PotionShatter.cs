// Quebra das poções e do armário: a própria arte é recortada em pedaços que voam girando. A poção estoura com a tampa
// saltando, cacos de vidro, um espirro do líquido na cor dela, um clarão e brilhos; o móvel se desmonta em ripas e
// farpas. Tudo corre no tabuleiro. A janela Royal Magic/Blockers usa os mesmos recortes e o mesmo lançamento.
using System.Collections;
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class PotionShatter
    {
        /// Cor do líquido, na ordem das poções (vermelha, amarela, verde, azul, roxa).
        public static readonly Color[] Liquid =
        {
            new Color(0.95f, 0.07f, 0.09f), new Color(1.00f, 0.77f, 0.04f), new Color(0.20f, 0.80f, 0.04f),
            new Color(0.04f, 0.45f, 0.98f), new Color(0.66f, 0.10f, 0.92f),
        };
        public static readonly Color[] Glass = { new Color(0.92f, 0.97f, 1f, 0.95f), new Color(0.78f, 0.90f, 1f, 0.85f), new Color(1f, 1f, 1f, 0.9f) };
        public static readonly Color[] Wood = { new Color(0.96f, 0.54f, 0.07f), new Color(0.78f, 0.36f, 0.04f), new Color(1f, 0.72f, 0.28f) };

        /// Recortes em fração da imagem (x para a direita, y para cima). Poção: 0 tampa, 1 gargalo, 2 a 7 vidro.
        public static readonly Vector2[][] Bottle =
        {
            new[] { P(0.22f, 0.79f), P(0.78f, 0.79f), P(0.78f, 1.00f), P(0.22f, 1.00f) },
            new[] { P(0.18f, 0.62f), P(0.82f, 0.62f), P(0.78f, 0.79f), P(0.22f, 0.79f) },
            new[] { P(0.00f, 0.38f), P(0.34f, 0.40f), P(0.50f, 0.62f), P(0.18f, 0.62f), P(0.00f, 0.55f) },
            new[] { P(0.34f, 0.40f), P(0.68f, 0.37f), P(0.82f, 0.62f), P(0.50f, 0.62f) },
            new[] { P(0.68f, 0.37f), P(1.00f, 0.36f), P(1.00f, 0.55f), P(0.82f, 0.62f) },
            new[] { P(0.00f, 0.38f), P(0.00f, 0.10f), P(0.18f, 0.00f), P(0.42f, 0.00f), P(0.34f, 0.40f) },
            new[] { P(0.34f, 0.40f), P(0.42f, 0.00f), P(0.72f, 0.00f), P(0.68f, 0.37f) },
            new[] { P(0.68f, 0.37f), P(0.72f, 0.00f), P(0.84f, 0.00f), P(1.00f, 0.10f), P(1.00f, 0.36f) },
        };

        /// Móvel: moldura em oito ripas, a prateleira em duas e o fundo em quatro.
        public static readonly Vector2[][] Furniture =
        {
            new[] { P(0.00f, 0.50f), P(0.13f, 0.53f), P(0.13f, 0.87f), P(0.00f, 1.00f) },
            new[] { P(0.00f, 0.00f), P(0.13f, 0.13f), P(0.13f, 0.53f), P(0.00f, 0.50f) },
            new[] { P(0.87f, 0.53f), P(1.00f, 0.50f), P(1.00f, 1.00f), P(0.87f, 0.87f) },
            new[] { P(0.87f, 0.13f), P(1.00f, 0.00f), P(1.00f, 0.50f), P(0.87f, 0.53f) },
            new[] { P(0.00f, 1.00f), P(0.13f, 0.87f), P(0.46f, 0.87f), P(0.54f, 1.00f) },
            new[] { P(0.54f, 1.00f), P(0.46f, 0.87f), P(0.87f, 0.87f), P(1.00f, 1.00f) },
            new[] { P(0.00f, 0.00f), P(0.46f, 0.00f), P(0.54f, 0.13f), P(0.13f, 0.13f) },
            new[] { P(0.46f, 0.00f), P(1.00f, 0.00f), P(0.87f, 0.13f), P(0.54f, 0.13f) },
            new[] { P(0.13f, 0.40f), P(0.52f, 0.40f), P(0.46f, 0.53f), P(0.13f, 0.53f) },
            new[] { P(0.52f, 0.40f), P(0.87f, 0.40f), P(0.87f, 0.53f), P(0.46f, 0.53f) },
            new[] { P(0.13f, 0.53f), P(0.46f, 0.53f), P(0.54f, 0.87f), P(0.13f, 0.87f) },
            new[] { P(0.46f, 0.53f), P(0.87f, 0.53f), P(0.87f, 0.87f), P(0.54f, 0.87f) },
            new[] { P(0.13f, 0.13f), P(0.54f, 0.13f), P(0.52f, 0.40f), P(0.13f, 0.40f) },
            new[] { P(0.54f, 0.13f), P(0.87f, 0.13f), P(0.87f, 0.40f), P(0.52f, 0.40f) },
        };

        static Vector2 P(float x, float y) => new Vector2(x, y);

        public static float Gravity = 12f, BottleLife = 0.75f, FurnitureLife = 0.85f, FadeFrom = 0.65f;
        public static int Drops = 16, Glints = 5;

        public static Vector2 Centre(Vector2[] outline)
        {
            var sum = Vector2.zero;
            foreach (var point in outline) sum += point;
            return sum / outline.Length;
        }

        /// Lançamento do pedaço: velocidade (casas por segundo, y para cima), giro (graus por segundo) e atraso.
        public static void Throw(bool furniture, int index, out Vector2 speed, out float spin, out float delay)
        {
            var outline = furniture ? Furniture[index] : Bottle[index];
            var away = Centre(outline) - new Vector2(0.5f, furniture ? 0.5f : 0.34f);
            var turn = Random.value < 0.5f ? -1f : 1f;
            if (!furniture && index == 0)
            {
                // a tampa salta alto
                speed = new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(4.8f, 5.8f));
                spin = Random.Range(380f, 640f) * turn; delay = 0f;
                return;
            }
            var out2 = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
            speed = out2 * Random.Range(1.6f, furniture ? 3.4f : 3.0f) + new Vector2(0f, Random.Range(1.2f, 2.6f));
            spin = Random.Range(120f, furniture ? 360f : 520f) * turn;
            delay = Random.Range(0f, furniture ? 0.06f : 0.03f);
        }

        static Texture2D dropTexture, glintTexture;
        static Sprite dropSprite, glintSprite;

        /// Gota: bolinha cheia com um ponto de luz.
        public static Texture2D DropTexture()
        {
            if (dropTexture != null) return dropTexture;
            const int n = 32;
            dropTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var d = Mathf.Sqrt(u * u + v * v);
                    var light = Mathf.Clamp01(1f - Mathf.Sqrt((u + 0.32f) * (u + 0.32f) + (v - 0.32f) * (v - 0.32f)) * 2.6f);
                    var shade = Mathf.Lerp(0.86f, 0.72f, Mathf.Clamp01(d)) + light * 0.5f;
                    pixels[y * n + x] = new Color(shade, shade, shade, Mathf.Clamp01((0.94f - d) * n * 0.45f));
                }
            dropTexture.SetPixels(pixels); dropTexture.Apply();
            return dropTexture;
        }

        /// Brilho: estrela de quatro pontas.
        public static Texture2D GlintTexture()
        {
            if (glintTexture != null) return glintTexture;
            const int n = 48;
            glintTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / n * 2f - 1f), v = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                    var star = Mathf.Clamp01((1f - (Mathf.Pow(u, 0.55f) + Mathf.Pow(v, 0.55f))) * 3f);
                    var core = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) * 3f);
                    pixels[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(star + core * core));
                }
            glintTexture.SetPixels(pixels); glintTexture.Apply();
            return glintTexture;
        }

        public static Sprite DropSprite => dropSprite != null ? dropSprite : dropSprite = Whole(DropTexture());
        public static Sprite GlintSprite => glintSprite != null ? glintSprite : glintSprite = Whole(GlintTexture());

        static Sprite Whole(Texture2D texture)
        {
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// Estouro de uma poção. unit = lado da casa no mundo.
        public static void Burst(FieldBoard field, SpriteRenderer source, int kind, float unit)
        {
            if (field == null || source == null || source.sprite == null) return;
            var layer = source.gameObject.layer;
            var centre = source.bounds.center + Vector3.back * 0.05f;
            var color = Liquid[Mathf.Clamp(kind, 0, Liquid.Length - 1)];
            Break(field, source, Bottle, false, BottleLife, unit);

            var bits = new List<BlockerBits.Bit>();
            // clarão na cor do líquido
            var flash = BlockerBits.New(field, BlockerBits.DustSprite, new Color(color.r, color.g, color.b, 0.75f), centre, layer, 1);
            flash.life = 0.3f; flash.size = 0.55f; flash.grow = 0.8f;
            bits.Add(flash);
            for (var i = 0; i < Drops; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.4f, 4.4f);
                var tone = Color.Lerp(color, Color.white, Random.Range(0f, 0.3f));
                var drop = BlockerBits.New(field, DropSprite, tone, centre + (Vector3)(Random.insideUnitCircle * 0.15f * unit), layer, 4);
                drop.speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f + 0.9f) * speed;
                drop.gravity = -12f; drop.life = Random.Range(0.4f, 0.75f); drop.size = Random.Range(0.06f, 0.15f);
                drop.age = -Random.Range(0f, 0.03f);
                bits.Add(drop);
            }
            for (var i = 0; i < Glints; i++)
            {
                var glint = BlockerBits.New(field, GlintSprite, Color.white, centre + (Vector3)(Random.insideUnitCircle * 0.4f * unit), layer, 6);
                glint.life = Random.Range(0.25f, 0.45f); glint.size = Random.Range(0.16f, 0.32f);
                glint.spin = Random.Range(-120f, 120f); glint.age = -Random.Range(0f, 0.18f);
                bits.Add(glint);
            }
            BlockerBits.Fly(field, bits, unit);
            BlockerBits.Crumbs(field, centre, unit, 0.15f, 7, 0.9f, layer, Glass, false);
            BreakAccent.Play(field, centre, unit, layer, new[] { color, Color.Lerp(color, Color.white, 0.5f), Glass[0] }, 0.8f);
        }

        /// O móvel se desmonta em ripas e farpas.
        public static void Cabinet(FieldBoard field, SpriteRenderer source, float unit)
        {
            if (field == null || source == null || source.sprite == null) return;
            Break(field, source, Furniture, true, FurnitureLife, unit);
            BlockerBits.Crumbs(field, source.bounds.center, unit, 0.8f, 22, 1.2f, source.gameObject.layer, Wood, true);
        }

        /// Bolhinhas da cor da poção subindo (toque).
        public static void Bubbles(FieldBoard field, Vector3 top, float unit, int kind, int layer)
        {
            if (field == null) return;
            var color = Color.Lerp(Liquid[Mathf.Clamp(kind, 0, Liquid.Length - 1)], Color.white, 0.25f);
            var bits = new List<BlockerBits.Bit>();
            for (var i = 0; i < 2; i++)
            {
                var bubble = BlockerBits.New(field, DropSprite, color, top + (Vector3)(Random.insideUnitCircle * 0.08f * unit), layer, 3);
                bubble.speed = new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(0.5f, 1.0f));
                bubble.gravity = 0.8f; bubble.life = Random.Range(0.45f, 0.75f); bubble.size = Random.Range(0.05f, 0.1f);
                bubble.age = -Random.Range(0f, 0.2f);
                bits.Add(bubble);
            }
            BlockerBits.Fly(field, bits, unit);
        }

        sealed class Piece { public Transform at; public Mesh mesh; public Color32[] colors; public Vector2 speed; public float spin, age; }

        static void Break(FieldBoard field, SpriteRenderer source, Vector2[][] outlines, bool furniture, float life, float unit)
        {
            var art = source.sprite;
            var material = new Material(source.sharedMaterial) { mainTexture = art.texture };
            var rect = art.textureRect; var own = source.transform.lossyScale;
            var pieces = new List<Piece>();
            for (var i = 0; i < outlines.Length; i++)
            {
                var outline = outlines[i]; var middle = Centre(outline);
                var holder = new GameObject("Caco") { layer = source.gameObject.layer };
                holder.transform.SetParent(field.transform, true);
                holder.transform.position = source.transform.TransformPoint(Local(art, middle)) + Vector3.back * 0.05f;
                holder.transform.rotation = source.transform.rotation;
                holder.transform.localScale = Vector3.one;
                var parent = holder.transform.lossyScale;
                holder.transform.localScale = new Vector3(own.x / Mathf.Max(0.0001f, parent.x), own.y / Mathf.Max(0.0001f, parent.y), 1f);
                var vertices = new Vector3[outline.Length + 1]; var uv = new Vector2[vertices.Length]; var colors = new Color32[vertices.Length];
                var triangles = new int[outline.Length * 3];
                for (var v = 0; v < vertices.Length; v++)
                {
                    var point = v == 0 ? middle : outline[v - 1];
                    vertices[v] = Local(art, point) - Local(art, middle);
                    uv[v] = new Vector2((rect.x + point.x * rect.width) / art.texture.width, (rect.y + point.y * rect.height) / art.texture.height);
                    colors[v] = new Color32(255, 255, 255, 255);
                }
                for (var edge = 0; edge < outline.Length; edge++)
                {
                    triangles[edge * 3] = 0; triangles[edge * 3 + 1] = edge + 1; triangles[edge * 3 + 2] = (edge + 1) % outline.Length + 1;
                }
                var mesh = new Mesh { name = "Caco", vertices = vertices, uv = uv, triangles = triangles, colors32 = colors };
                mesh.RecalculateBounds();
                holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = holder.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = material;
                drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + (furniture ? 2 : 5);
                Throw(furniture, i, out var speed, out var spin, out var delay);
                pieces.Add(new Piece { at = holder.transform, mesh = mesh, colors = colors, speed = speed, spin = spin, age = -delay });
            }
            field.StartCoroutine(Fly(pieces, material, life, unit));
        }

        static Vector3 Local(Sprite sprite, Vector2 point) => new Vector3(
            (point.x * sprite.rect.width - sprite.pivot.x) / sprite.pixelsPerUnit,
            (point.y * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit);

        static IEnumerator Fly(List<Piece> pieces, Material material, float life, float unit)
        {
            var alive = pieces.Count;
            while (alive > 0)
            {
                var dt = Time.deltaTime; alive = 0;
                foreach (var piece in pieces)
                {
                    if (piece.at == null) continue;
                    piece.age += dt;
                    if (piece.age < 0f) { alive++; continue; }
                    if (piece.age >= life) { Object.Destroy(piece.mesh); Object.Destroy(piece.at.gameObject); piece.at = null; continue; }
                    alive++;
                    piece.speed.y -= Gravity * dt;
                    piece.at.position += (Vector3)(piece.speed * (dt * unit));
                    piece.at.Rotate(0f, 0f, piece.spin * dt);
                    var k = piece.age / life;
                    var alpha = (byte)(255f * (1f - Mathf.Clamp01((k - FadeFrom) / Mathf.Max(0.01f, 1f - FadeFrom))));
                    for (var v = 0; v < piece.colors.Length; v++) piece.colors[v].a = alpha;
                    piece.mesh.colors32 = piece.colors;
                }
                yield return null;
            }
            if (material != null) Object.Destroy(material);
        }
    }
}
