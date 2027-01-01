// Quebra do livro: a capa e a lombada se rasgam em pedaços grossos de couro, recortados da própria arte, que tombam em
// 3D e caem; o miolo solta as páginas, que sobem, giram e descem planando. Junto vão lascas de couro e poeira. Só visual.
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class BookBreakEffect : MonoBehaviour
    {
        /// Queda da capa (casas/s²), vida dos pedaços e das páginas (s), quantidade de páginas e grossura da capa (casas).
        public static float Gravity = 12f, CoverLife = 0.9f, PageLife = 1.15f, Thickness = 0.06f;
        public static int Pages = 14, Chips = 14;

        public static readonly Color Dark = new Color(0.45f, 0.17f, 0.04f), Light = new Color(0.87f, 0.42f, 0.11f), Paper = new Color(0.99f, 0.94f, 0.82f);
        public static readonly Color[] Tones = { Dark, Light, Paper };

        // Ponto na arte do livro (377 x 416 px, a partir do topo) em fração da imagem, y para cima.
        static Vector2 P(float x, float y) => new Vector2(x / 377f, 1f - y / 416f);
        static readonly Vector2[][] Cover =
        {
            new[] { P(82, 3), P(215, 3), P(200, 90), P(235, 150), P(140, 165), P(78, 150) },                                // capa
            new[] { P(215, 3), P(374, 3), P(374, 165), P(300, 130), P(235, 150), P(200, 90) },
            new[] { P(78, 150), P(140, 165), P(235, 150), P(195, 210), P(210, 314), P(78, 305) },
            new[] { P(235, 150), P(300, 130), P(374, 165), P(374, 314), P(210, 314), P(195, 210) },
            new[] { P(82, 3), P(78, 150), P(70, 190), P(40, 175), P(2, 200), P(2, 30), P(40, 3) },                          // lombada
            new[] { P(2, 200), P(40, 175), P(70, 190), P(78, 305), P(62, 345), P(72, 375), P(40, 412), P(2, 392) },
            new[] { P(72, 375), P(190, 373), P(175, 392), P(190, 414), P(40, 414) },                                        // capa de trás
            new[] { P(190, 373), P(340, 373), P(366, 330), P(372, 395), P(350, 414), P(190, 414), P(175, 392) },
            new[] { P(68, 322), P(336, 322), P(330, 371), P(76, 371) },                                                     // miolo
        };
        const int Block = 8;
        static readonly Vector2 LeatherSpot = P(40, 120), PaperSpot = P(200, 335);

        sealed class Bit
        {
            public Transform at; public MeshRenderer view; public Mesh mesh; public Color32[] colors; public int[] front, back;
            public bool facing; public int shown = 255;
            public Vector3 axis; public Quaternion rest; public Vector2 speed; public float spin, turn, age, life, gravity, drag, sway, phase, grow; public Vector3 scale; public float alpha = 1f;
        }

        static Material bookMaterial, pageMaterial, chipMaterial, dustMaterial;
        static Texture2D pageTexture;
        readonly List<Bit> bits = new List<Bit>();
        float cell; int order;

        public static void Play(SpriteRenderer source)
        {
            if (source == null || source.sprite == null) return;
            var root = new GameObject("Livro quebrando") { layer = source.gameObject.layer };
            root.transform.position = source.bounds.center;
            // junto do tabuleiro: trocar de fase leva os pedaços junto (a escala dele é desfeita: aqui 1 = 1 no mundo)
            if (source.transform.parent != null) root.transform.SetParent(source.transform.parent.parent, true);
            root.AddComponent<BookBreakEffect>().Build(source);
        }

        static Material Share(ref Material material, Material like, Texture texture)
        {
            if (material == null) material = new Material(like) { hideFlags = HideFlags.HideAndDontSave };
            material.SetTexture("_MainTex", texture);
            return material;
        }

        // Folha: papel creme com linhas de texto apagadas e a borda um pouco mais escura.
        static Texture2D Page()
        {
            if (pageTexture != null) return pageTexture;
            const int w = 48, h = 64;
            pageTexture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Folha do livro", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    var color = Color.Lerp(new Color(0.86f, 0.74f, 0.55f), Paper, Mathf.Clamp01(edge / 4f));
                    var line = (h - y) % 7 < 2 && y > 9 && y < h - 9 && x > 7 && x < (((h - y) / 7) % 3 == 2 ? 30 : w - 8);
                    if (line) color = Color.Lerp(color, new Color(0.55f, 0.40f, 0.28f), 0.5f);
                    color.a = edge < 1 ? 0f : 1f;
                    pixels[y * w + x] = color;
                }
            pageTexture.SetPixels(pixels); pageTexture.Apply(false, true);
            return pageTexture;
        }

        void Build(SpriteRenderer source)
        {
            var size = (Vector2)source.bounds.size; cell = size.y / 0.93f;
            var like = source.sharedMaterial;
            Share(ref bookMaterial, like, source.sprite.texture); Share(ref pageMaterial, like, Page());
            Share(ref chipMaterial, like, WoodShards.SplinterSprite.texture); Share(ref dustMaterial, like, RoyalAves.Gameplay.BambooLayer.DustTexture());

            for (var i = 0; i < 6; i++)
            {
                var color = Color.Lerp(Paper, Light, 0.15f); color.a = 0.5f;
                var puff = Flat(dustMaterial, Random.insideUnitCircle * 0.3f, Vector2.one * Random.Range(0.45f, 0.75f), color, color);
                puff.speed = Random.insideUnitCircle * 0.9f; puff.life = Random.Range(0.35f, 0.6f); puff.gravity = -0.4f; puff.grow = 1.1f;
            }
            for (var i = 0; i < Pages; i++)
            {
                var tall = Random.Range(0.30f, 0.44f); var tint = Color.Lerp(Color.white, new Color(0.93f, 0.86f, 0.74f), Random.value);
                var page = Flat(pageMaterial, new Vector2(Random.Range(-0.28f, 0.28f), Random.Range(-0.32f, 0.12f)), new Vector2(tall * 0.75f, tall), tint, tint * new Color(0.95f, 0.92f, 0.88f, 1f));
                // leque para cima; o ar freia e a folha desce planando
                var angle = Mathf.Lerp(160f, 20f, (i + Random.Range(0.2f, 0.8f)) / Pages) * Mathf.Deg2Rad;
                page.speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(3.2f, 5.6f);
                page.drag = 2.6f; page.gravity = 6.5f; page.sway = Random.Range(0.5f, 1.1f); page.phase = Random.Range(0f, 6.28f);
                page.axis = new Vector3(Random.Range(-1f, 1f), Random.Range(0.3f, 1f), Random.Range(-0.3f, 0.3f)).normalized;
                page.spin = Random.Range(260f, 560f) * (Random.value < 0.5f ? -1f : 1f); page.life = PageLife * Random.Range(0.8f, 1.1f); page.age = -Random.Range(0f, 0.07f);
                page.rest = Quaternion.Euler(0f, 0f, Random.Range(-50f, 50f));
            }
            for (var i = 0; i < Cover.Length; i++) Shard(i, size, source.sprite);
            for (var i = 0; i < Chips; i++)
            {
                var side = Random.Range(0.12f, 0.28f); var color = Color.Lerp(Dark, Light, Random.value);
                var chip = Flat(chipMaterial, Random.insideUnitCircle * 0.35f, Vector2.one * side, color, color * new Color(0.7f, 0.7f, 0.7f, 1f));
                var angle = Random.Range(0f, 6.28f);
                chip.speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.4f, 4f) + Vector2.up * 1.4f;
                chip.gravity = Gravity; chip.life = Random.Range(0.4f, 0.75f); chip.spin = Random.Range(-700f, 700f);
                chip.axis = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.6f, 0.6f), 1f).normalized;
            }
            foreach (var bit in bits) Show(bit);
        }

        Bit Add(Material material, Vector2 at, Mesh mesh, Color32[] colors, int[] front, int[] back)
        {
            var holder = new GameObject("Pedaço") { layer = gameObject.layer };
            holder.transform.SetParent(transform, false);
            var parent = transform.lossyScale;
            var scale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(parent.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
            holder.transform.position = transform.position + (Vector3)(at * cell);
            holder.transform.localScale = scale;
            mesh.hideFlags = HideFlags.HideAndDontSave; mesh.MarkDynamic();
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = holder.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.sortingLayerName = PowerUpEffectOrder.SortingLayer; view.sortingOrder = PowerUpEffectOrder.Value + 1 + order++;
            var bit = new Bit { at = holder.transform, view = view, mesh = mesh, colors = colors, front = front, back = back, facing = true, scale = scale, rest = Quaternion.identity, axis = Vector3.forward };
            bits.Add(bit);
            return bit;
        }

        /// Quadrado de duas faces (folha, lasca, poeira).
        Bit Flat(Material material, Vector2 at, Vector2 size, Color front, Color back)
        {
            float x = size.x * cell * 0.5f, y = size.y * cell * 0.5f;
            var corners = new[] { new Vector3(-x, -y), new Vector3(-x, y), new Vector3(x, y), new Vector3(x, -y) };
            var uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            var vertices = new Vector3[8]; var uvs = new Vector2[8]; var colors = new Color32[8];
            for (var i = 0; i < 8; i++) { vertices[i] = corners[i % 4]; uvs[i] = uv[i % 4]; colors[i] = i < 4 ? front : back; }
            int[] near = { 0, 1, 2, 0, 2, 3 }, far = { 4, 6, 5, 4, 7, 6 };
            var mesh = new Mesh { name = "Folha", vertices = vertices, uv = uvs, colors32 = colors, triangles = near };
            mesh.RecalculateBounds();
            var bit = Add(material, at, mesh, colors, near, far);
            bit.alpha = front.a;
            return bit;
        }

        /// Pedaço da capa com grossura: frente com a arte, lados e verso de couro.
        void Shard(int index, Vector2 size, Sprite art)
        {
            var outline = Cover[index]; var n = outline.Length; var middle = WoodShards.Centre(outline);
            var rect = art.textureRect; var texture = art.texture;
            Vector2 Uv(Vector2 p) => new Vector2((rect.x + p.x * rect.width) / texture.width, (rect.y + p.y * rect.height) / texture.height);
            var block = index == Block; var plain = Uv(block ? PaperSpot : LeatherSpot);
            var half = Thickness * cell * (block ? 1.6f : 0.5f);
            // frente (centro + contorno), verso (centro + contorno), lados (contorno de frente e de trás)
            var vertices = new Vector3[(n + 1) * 2 + n * 2]; var uv = new Vector2[vertices.Length]; var colors = new Color32[vertices.Length];
            int back = n + 1, side = (n + 1) * 2;
            for (var i = 0; i <= n; i++)
            {
                var p = i == 0 ? middle : outline[i - 1]; var at = Vector2.Scale(p - middle, size);
                vertices[i] = new Vector3(at.x, at.y, -half); uv[i] = Uv(p); colors[i] = Color.white;
                vertices[back + i] = new Vector3(at.x, at.y, half); uv[back + i] = plain; colors[back + i] = block ? new Color(0.9f, 0.87f, 0.82f) : new Color(0.66f, 0.58f, 0.54f);
                if (i == 0) continue;
                vertices[side + i - 1] = vertices[i]; vertices[side + n + i - 1] = vertices[back + i];
                uv[side + i - 1] = uv[side + n + i - 1] = plain;
                colors[side + i - 1] = colors[side + n + i - 1] = block ? new Color(0.96f, 0.93f, 0.88f) : new Color(0.8f, 0.72f, 0.66f);
            }
            var faceNear = new List<int>(); var faceFar = new List<int>(); var walls = new List<int>();
            for (var i = 0; i < n; i++)
            {
                var j = (i + 1) % n;
                faceNear.AddRange(new[] { 0, i + 1, j + 1 }); faceFar.AddRange(new[] { back, back + j + 1, back + i + 1 });
                walls.AddRange(new[] { side + i, side + n + i, side + n + j, side + i, side + n + j, side + j });
            }
            // sem profundidade: desenha primeiro a face de longe, depois os lados e por fim a face virada para a câmera
            var front = new List<int>(faceFar); front.AddRange(walls); front.AddRange(faceNear);
            var flipped = new List<int>(faceNear); flipped.AddRange(walls); flipped.AddRange(faceFar);
            var mesh = new Mesh { name = "Capa", vertices = vertices, uv = uv, colors32 = colors, triangles = front.ToArray() };
            mesh.RecalculateBounds();
            var away = middle - new Vector2(0.5f, 0.5f);
            var bit = Add(bookMaterial, new Vector2(away.x * size.x, away.y * size.y) / cell, mesh, colors, front.ToArray(), flipped.ToArray());
            bit.gravity = Gravity; bit.life = CoverLife * Random.Range(0.85f, 1.05f);
            if (block) { bit.speed = new Vector2(Random.Range(-0.5f, 0.5f), 1.8f); bit.axis = new Vector3(1f, 0f, 0.5f).normalized; bit.spin = Random.Range(120f, 220f); bit.life = 0.7f; return; }
            bit.speed = away.normalized * Random.Range(1.9f, 3.2f) + Vector2.up * Random.Range(1.8f, 3.2f);
            // tomba para o lado em que voa
            bit.axis = new Vector3(-away.y + Random.Range(-0.4f, 0.4f), away.x + Random.Range(-0.4f, 0.4f), Random.Range(-0.5f, 0.5f)).normalized;
            bit.spin = Random.Range(230f, 430f);
        }

        void Show(Bit bit)
        {
            if (bit.age < 0f) { bit.view.enabled = false; return; }
            bit.view.enabled = true;
            bit.at.rotation = Quaternion.AngleAxis(bit.turn, bit.axis) * bit.rest;
            var k = bit.age / bit.life;
            bit.at.localScale = bit.scale * (1f + bit.grow * k + (bit.grow > 0f ? 0f : 0.10f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k / 0.35f))));
            var facing = (bit.at.rotation * Vector3.forward).z >= 0f;
            if (facing != bit.facing) { bit.facing = facing; bit.mesh.triangles = facing ? bit.front : bit.back; }
            var fade = bit.grow > 0f ? 1f - k : 1f - Mathf.Clamp01((k - 0.7f) / 0.3f);
            var alpha = Mathf.RoundToInt(255f * fade * bit.alpha);
            if (alpha == bit.shown) return;
            bit.shown = alpha;
            for (var i = 0; i < bit.colors.Length; i++) bit.colors[i].a = (byte)alpha;
            bit.mesh.colors32 = bit.colors;
        }

        void Update()
        {
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (var i = bits.Count - 1; i >= 0; i--)
            {
                var bit = bits[i];
                bit.age += dt;
                if (bit.age >= bit.life) { Destroy(bit.mesh); Destroy(bit.at.gameObject); bits.RemoveAt(i); continue; }
                if (bit.age >= 0f)
                {
                    bit.speed.y -= bit.gravity * dt;
                    bit.speed *= Mathf.Exp(-bit.drag * dt);
                    var drift = bit.sway > 0f ? Mathf.Sin(bit.age * 7f + bit.phase) * bit.sway : 0f;
                    bit.at.position += new Vector3(bit.speed.x + drift, bit.speed.y, 0f) * (dt * cell);
                    bit.turn += bit.spin * dt;
                }
                Show(bit);
            }
            if (bits.Count == 0) Destroy(gameObject);
        }

        void OnDestroy() { foreach (var bit in bits) if (bit.mesh != null) Destroy(bit.mesh); }
    }
}
