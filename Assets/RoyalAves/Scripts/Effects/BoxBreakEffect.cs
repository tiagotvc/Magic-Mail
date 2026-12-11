// Efeitos da caixa de madeira (o bloqueador de até 3 camadas: duas tábuas e a caixa): a tábua que sai a cada batida voa girando e some, com lascas
// de madeira e rebites; na quebra final a caixa estoura em lascas com um clarão.
// Só visual. Vale para as camadas cujo desenho é um dos "box_state_N" (ver BoxBlockerTools no editor).
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class BoxBreakEffect
    {
        // Onde cada tábua fica no desenho da caixa, em fração da altura (0 = centro, positivo = para cima), e quanto
        // do tamanho do desenho ela ocupa. Vêm da montagem dos estados com a arte de duas tábuas (tela de 544 px; tábua de
        // 462 x 192 px, centros em y = 172 / 372 a partir do topo).
        const float Canvas = 544f;
        const float TopPlankY = (272f - 172f) / Canvas, BottomPlankY = (272f - 372f) / Canvas;
        const float PlankWidth = 462f / Canvas;

        // lascas na cor da madeira da caixa; uma em cada quatro é um rebite prateado
        static readonly Color Purple = new Color(0.96f, 0.56f, 0.09f), PurpleDark = new Color(0.72f, 0.31f, 0.05f), Gold = new Color(0.82f, 0.84f, 0.95f);
        static Sprite plank, chip, glow;
        static bool loaded;

        public static bool Handles(SpriteRenderer source) =>
            source != null && source.sprite != null && source.sprite.texture != null && (source.sprite.texture.name.StartsWith("box_state") || IsCrateV2(source));

        /// Caixote novo de 5 estados (desenhos "caixote_N_...").
        public static bool IsCrateV2(SpriteRenderer source) =>
            source != null && source.sprite != null && source.sprite.texture != null && source.sprite.texture.name.StartsWith("caixote_");

        // Caixote laranja: posições na tela de montagem de 546 x 536 px (tábuas de 488 x 182 px com centros em
        // y = 150 / 356 a partir do topo; ferros de 139 px colados nas laterais, na altura das tábuas).
        const float V2PlankWidth = 0.894f, V2IronWidth = 0.255f, V2IronX = 0.329f;
        const float V2TopY = 0.22f, V2BottomY = -0.165f;
        static Sprite v2Plank, v2IronLeft, v2IronRight;

        static Sprite Load(string name)
        {
            var texture = Resources.Load<Texture2D>(name.Contains("/") ? name : "Blockers/Box/" + name);
            if (texture == null) return null;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static Sprite Procedural(int width, int height, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                    pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / width * 2f - 1f, (y + 0.5f) / height * 2f - 1f)));
            texture.SetPixels(pixels); texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static void Ensure()
        {
            if (loaded && chip != null && glow != null) return;
            plank = Load("plank_h");
            v2Plank = Load("Blockers/CrateV2/tabua");
            v2IronLeft = Load("Blockers/CrateV2/ferro_esquerdo");
            v2IronRight = Load("Blockers/CrateV2/ferro_direito");
            // lasca: retângulo de cantos arredondados; clarão: disco macio
            chip = Procedural(16, 32, (x, y) => (1f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y) * 1.0f)) * 6f);
            glow = Procedural(64, 64, (x, y) => { var d = 1f - Mathf.Sqrt(x * x + y * y); return d * d; });
            loaded = true;
        }

        /// Uma tábua sai. oldState: camadas antes da batida (3 = sai a de cima, 2 = a de baixo).
        public static void Plank(SpriteRenderer source, int oldState)
        {
            if (source == null) return;
            Ensure();
            var size = source.bounds.size;
            var center = source.bounds.center;
            var runner = BoxDebris.Create(source);
            if (IsCrateV2(source)) { CrateV2Hit(runner, source, oldState, center, size); return; }
            var sprite = plank;
            var at = center + Vector3.up * ((oldState >= 3 ? TopPlankY : BottomPlankY) * size.y);
            if (sprite != null)
            {
                var scale = PlankWidth * size.x / sprite.bounds.size.x;
                var side = Random.value < 0.5f ? -1f : 1f;
                runner.Add(sprite, source.sharedMaterial, at, Vector3.one * scale, Color.white,
                    new Vector2(side * Random.Range(0.6f, 1.3f), Random.Range(2.2f, 3f)) * size.x, side * Random.Range(160f, 300f), 0.6f, 8f * size.x, 1.14f);
            }
            Splinters(runner, at, size.x, new Vector2(0.42f, 0.12f), 9, 0.42f);
            runner.Flash(glow, at, size.x * 1.3f, new Color(1f, 0.93f, 0.8f, 0.7f), 0.16f);
        }

        /// Largura da tábua pregada em relação ao caixote e a altura do centro dela (3 camadas = a de cima, 2 = a de baixo).
        public const float PlankWidthOnCrate = V2PlankWidth;
        public static float PlankHeight(int layers) => layers >= 3 ? V2TopY : V2BottomY;

        /// Os quatro ferros saltam (com o som deles). Também usado pelo caixote colorido.
        public static void Irons(SpriteRenderer source)
        {
            if (source == null) return;
            Ensure();
            var size = source.bounds.size;
            var center = source.bounds.center;
            var runner = BoxDebris.Create(source);
            BlockerSounds.Play(BlockerSounds.CrateIron, 1f, 0.03f);
            foreach (var side in new[] { -1f, 1f })
                foreach (var y in new[] { V2TopY, V2BottomY })
                {
                    var sprite = side < 0f ? v2IronLeft : v2IronRight;
                    if (sprite == null) continue;
                    var at = center + new Vector3(side * V2IronX * size.x, y * size.y, 0f);
                    var scale = V2IronWidth * size.x / sprite.bounds.size.x;
                    var velocity = new Vector2(side * Random.Range(1.3f, 2.2f), Random.Range(1.8f, 3f)) * size.x;
                    var spin = side * Random.Range(-420f, -200f);
                    // a sombra vai junto, um pouco abaixo (adicionada antes para ficar por baixo)
                    runner.Add(sprite, source.sharedMaterial, at + Vector3.down * (WoodShards.ShadowDrop * size.x), Vector3.one * scale, new Color(0f, 0f, 0f, SoftShadow.Opacity),
                        velocity, spin, 0.62f, 9f * size.x, 1.18f);
                    runner.Add(sprite, source.sharedMaterial, at, Vector3.one * scale, Color.white, velocity, spin, 0.62f, 9f * size.x, 1.18f);
                }
        }

        // Caixote novo. oldState: 4 = saem os quatro ferros, 3 = a tábua de cima, 2 = a de baixo.
        static void CrateV2Hit(BoxDebris runner, SpriteRenderer source, int oldState, Vector3 center, Vector3 size)
        {
            if (oldState >= 4)
            {
                Irons(source);
                WoodShards.Chips(source, center, size.x, 8, 0.8f);
                return;
            }
            // a tábua pregada parte ao meio, com farpas e serragem
            BlockerSounds.Play(BlockerSounds.CratePlank, 1f, 0.03f);
            var place = center + Vector3.up * ((oldState >= 3 ? V2TopY : V2BottomY) * size.y);
            if (v2Plank == null) return;
            var width = V2PlankWidth * size.x;
            WoodShards.BreakPlank(source, v2Plank, place, new Vector2(width, width * v2Plank.bounds.size.y / v2Plank.bounds.size.x), size.x);
        }

        /// Quebra final: a caixa estoura em lascas, com um clarão.
        public static void Burst(SpriteRenderer source)
        {
            if (source == null) return;
            Ensure();
            var size = source.bounds.size;
            var center = source.bounds.center;
            var runner = BoxDebris.Create(source);
            Splinters(runner, center, size.x, new Vector2(0.34f, 0.34f), 18, 0.55f);
            runner.Flash(glow, center, size.x * 2.1f, new Color(1f, 0.93f, 0.8f, 0.9f), 0.22f);
        }

        /// Toque sem dano: saltam duas ou três lasquinhas pequenas do ponto tocado.
        public static void Chips(SpriteRenderer source, Vector3 at)
        {
            if (source == null) return;
            if (IsCrateV2(source))
            {
                BlockerSounds.Play(BlockerSounds.CrateTouch, 0.8f, 0.12f);
                WoodShards.Chips(source, at, source.bounds.size.x, 4, 0.5f);
                return;
            }
            Ensure();
            var cell = source.bounds.size.x;
            var runner = BoxDebris.Create(source);
            var count = Random.Range(2, 4);
            for (var i = 0; i < count; i++)
            {
                var direction = new Vector2(Random.Range(-1f, 1f), Random.Range(0.4f, 1f)).normalized;
                var scale = cell * Random.Range(0.22f, 0.38f);
                runner.Add(chip, null, at + (Vector3)(Random.insideUnitCircle * 0.08f * cell), new Vector3(scale * 0.55f, scale, 1f), Color.Lerp(PurpleDark, Purple, Random.value),
                    direction * (Random.Range(1.1f, 1.9f) * cell), Random.Range(-420f, 420f), Random.Range(0.3f, 0.42f), 8f * cell, 1f);
            }
        }

        static void Splinters(BoxDebris runner, Vector3 at, float cell, Vector2 spread, int count, float life)
        {
            for (var i = 0; i < count; i++)
            {
                var offset = new Vector3(Random.Range(-spread.x, spread.x), Random.Range(-spread.y, spread.y), 0f) * cell;
                var direction = (offset.sqrMagnitude > 1e-6f ? (Vector2)offset.normalized : Random.insideUnitCircle.normalized) + Random.insideUnitCircle * 0.5f;
                var gold = i % 4 == 3;
                var tone = gold ? Gold : Color.Lerp(PurpleDark, Purple, Random.value);
                var scale = cell * (gold ? Random.Range(0.3f, 0.45f) : Random.Range(0.45f, 0.95f));
                runner.Add(gold ? glow : chip, null, at + offset, new Vector3(gold ? scale * 0.4f : scale * 0.55f, gold ? scale * 0.4f : scale, 1f), tone,
                    direction * (Random.Range(1.6f, 3.4f) * cell) + Vector2.up * (1.2f * cell), Random.Range(-540f, 540f), life * Random.Range(0.75f, 1.2f), 9f * cell, 1f);
            }
        }
    }

    /// Peças soltas de um efeito da caixa: voam, giram, caem e somem. Destrói a si mesmo quando todas acabam.
    public sealed class BoxDebris : MonoBehaviour
    {
        sealed class Piece
        {
            public Transform transform; public SpriteRenderer renderer; public Vector3 scale; public Vector2 velocity; public Color color;
            public float spin, life, age, gravity, pop; public bool flash;
        }

        readonly List<Piece> pieces = new List<Piece>();
        static Material plain;
        int order;

        public static BoxDebris Create(SpriteRenderer source)
        {
            var root = new GameObject("BoxDebris");
            if (source.transform.parent != null) root.transform.SetParent(source.transform.parent.parent, true);
            var runner = root.AddComponent<BoxDebris>();
            if (plain == null) plain = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            return runner;
        }

        SpriteRenderer Make(Sprite sprite, Material material, Vector3 at, Vector3 scale, Color color)
        {
            var go = new GameObject("piece");
            go.transform.SetParent(transform, true);
            go.transform.position = at;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material != null ? material : plain;
            sr.color = color;
            sr.sortingLayerName = PowerUpEffectOrder.SortingLayer;
            sr.sortingOrder = PowerUpEffectOrder.Value + order++;
            return sr;
        }

        public void Add(Sprite sprite, Material material, Vector3 at, Vector3 scale, Color color, Vector2 velocity, float spin, float life, float gravity, float pop)
        {
            if (sprite == null) return;
            var sr = Make(sprite, material, at, scale, color);
            pieces.Add(new Piece { transform = sr.transform, renderer = sr, scale = scale, velocity = velocity, color = color, spin = spin, life = life, gravity = gravity, pop = pop });
        }

        public void Flash(Sprite sprite, Vector3 at, float size, Color color, float life)
        {
            if (sprite == null) return;
            var scale = Vector3.one * (size / sprite.bounds.size.x);
            var sr = Make(sprite, null, at, scale, color);
            pieces.Add(new Piece { transform = sr.transform, renderer = sr, scale = scale, color = color, life = life, flash = true });
        }

        void Update()
        {
            var dt = Time.deltaTime;
            for (var i = pieces.Count - 1; i >= 0; i--)
            {
                var piece = pieces[i];
                piece.age += dt;
                var u = Mathf.Clamp01(piece.age / piece.life);
                if (u >= 1f) { Destroy(piece.transform.gameObject); pieces.RemoveAt(i); continue; }
                var color = piece.color;
                if (piece.flash)
                {
                    piece.transform.localScale = piece.scale * (0.5f + 0.8f * (1f - (1f - u) * (1f - u)));
                    color.a *= 1f - u;
                }
                else
                {
                    piece.velocity += Vector2.down * (piece.gravity * dt);
                    piece.transform.position += (Vector3)(piece.velocity * dt);
                    piece.transform.Rotate(0f, 0f, piece.spin * dt);
                    // a tábua dá um salto para a frente ao soltar; depois tudo encolhe um pouco e some no fim
                    var pop = 1f + (piece.pop - 1f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 0.3f));
                    piece.transform.localScale = piece.scale * (pop * (1f - 0.25f * u));
                    color.a *= 1f - Mathf.Clamp01((u - 0.6f) / 0.4f);
                }
                piece.renderer.color = color;
            }
            if (pieces.Count == 0) Destroy(gameObject);
        }
    }
}
