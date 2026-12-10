// Slime mágico (o visual do antigo musgo): todas as casas cobertas viram uma massa só de gel, sem divisão entre casas
// vizinhas. Só desenha: quem manda na ocupação, no dano e no objetivo é o MossLayer.
//
// Como funciona: a cada mudança do tabuleiro (nunca a cada quadro) é feita uma máscara pequena com o formato da massa
// (cantos arredondados, borda levemente ondulada) e a "altura" do gel; o shader RoyalAves/Slime desenha o volume, os
// reflexos e as bolhas a partir dela, num único retângulo.
// Ao tirar uma casa saltam algumas gotas (sprites reaproveitados). A casa nova que nasce (crescimento) entra com um pulso.
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SlimeOverlay : MonoBehaviour
    {
        public const string ShaderName = "RoyalAves/Slime";
        const string BubblePath = "Slime/Slime_Bubble", DropletPath = "Slime/Slime_Droplet";

        /// Pixels da máscara por casa. Mais = contorno mais fiel e montagem mais cara.
        public static int PixelsPerCell = 32;
        /// Arredondamento dos cantos e largura da parede inflada (onde ficam os brilhos), em fração da casa.
        public static float Bevel = 0.40f, Wall = 0.34f;
        // Nível do borrão onde fica a borda. Abaixo de 0,5 a massa passa um pouco da casa e encosta na moldura e nas
        // vizinhas, sem deixar o piso aparecer (quem separa as casas em diagonal é o entalhe do BuildMask).
        const float Cut = 0.44f;
        // Raio do entalhe no canto onde duas casas só se tocam na diagonal, em fração da casa.
        const float DiagonalNotch = 0.24f;
        /// Ondulação da borda, em fração da casa.
        public static float Wobble = 0.022f;
        /// Gotas ao remover uma casa.
        public static int DropletsMin = 5, DropletsMax = 8;

        sealed class Droplet
        {
            public Transform transform; public SpriteRenderer renderer;
            public Vector3 velocity; public float age, life, scale;
        }

        ConnectedOverlayData data;
        FieldBoard field;
        Mesh mesh;
        Material material;
        Texture2D mask;
        MeshRenderer meshRenderer;
        bool dirty;
        float pulse = 1f;
        static Sprite dropletSprite;

        readonly Dictionary<Vector2Int, Vector3> cells = new Dictionary<Vector2Int, Vector3>();
        readonly List<Droplet> droplets = new List<Droplet>();
        readonly Stack<Droplet> idle = new Stack<Droplet>();

        public int Count => cells.Count;

        /// O slime deste tabuleiro; cria na primeira vez. "data" dá a ordem de desenho.
        public static SlimeOverlay For(FieldBoard field, ConnectedOverlayData data)
        {
            if (field == null) return null;
            foreach (Transform child in field.transform)
            {
                var existing = child.GetComponent<SlimeOverlay>();
                if (existing != null) return existing;
            }
            var holder = new GameObject("Slime") { layer = field.gameObject.layer };
            holder.transform.SetParent(field.transform, false);
            var overlay = holder.AddComponent<SlimeOverlay>();
            overlay.Setup(field, data);
            return overlay;
        }

        void Setup(FieldBoard board, ConnectedOverlayData look)
        {
            field = board;
            data = look;
            mesh = new Mesh { name = "Slime" };
            GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = GetComponent<MeshRenderer>();
            material = NewMaterial();
            if (material == null) { Debug.LogError("Shader " + ShaderName + " não encontrado (Assets/RoyalAves/Resources/Shaders).", this); return; }
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingLayerName = look != null ? look.sortingLayer : "Default";
            meshRenderer.sortingOrder = look != null ? look.sortingOrder : 8;
            meshRenderer.enabled = false;
        }

        /// Material do slime, com a textura da bolha. Também usado pelas prévias do editor.
        public static Material NewMaterial()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null) shader = Resources.Load<Shader>("Shaders/Slime");
            if (shader == null) return null;
            var made = new Material(shader) { name = "Slime", hideFlags = HideFlags.HideAndDontSave };
            made.SetTexture("_BubbleTex", Resources.Load<Texture2D>(BubblePath));
            return made;
        }

        public bool Has(int col, int row) => cells.ContainsKey(new Vector2Int(col, row));

        /// Cobre a casa. worldCenter é o centro da casa no mundo. Com animate, a massa dá um pulso (casa nova que cresceu).
        public void Add(int col, int row, Vector3 worldCenter, bool animate = false)
        {
            var local = transform.InverseTransformPoint(worldCenter);
            local.z = 0f;
            cells[new Vector2Int(col, row)] = local;
            if (animate && isActiveAndEnabled) pulse = 0f;
            dirty = true;
        }

        /// Descobre a casa. Com animate, saltam gotas do centro dela.
        public void Remove(int col, int row, bool animate)
        {
            var key = new Vector2Int(col, row);
            if (!cells.TryGetValue(key, out var center)) return;
            cells.Remove(key);
            dirty = true;
            if (animate && isActiveAndEnabled) Burst(center);
        }

        void LateUpdate()
        {
            if (dirty) Rebuild();
            if (pulse < 1f && material != null)
            {
                // casa nova: a massa aparece de uma vez, com um brilho rápido de opacidade
                pulse = Mathf.Min(1f, pulse + Time.deltaTime / 0.25f);
                material.SetFloat("_Alpha", 0.55f + 0.45f * pulse);
            }
            if (droplets.Count > 0) MoveDroplets();
        }

        void Rebuild()
        {
            dirty = false;
            if (mesh == null || material == null || field == null) return;
            if (cells.Count == 0) { meshRenderer.enabled = false; return; }

            // grade que contém as casas cobertas, com uma casa de folga em volta
            int minCol = int.MaxValue, maxCol = int.MinValue, minRow = int.MaxValue, maxRow = int.MinValue;
            foreach (var key in cells.Keys)
            {
                minCol = Mathf.Min(minCol, key.x); maxCol = Mathf.Max(maxCol, key.x);
                minRow = Mathf.Min(minRow, key.y); maxRow = Mathf.Max(maxRow, key.y);
            }
            int cols = maxCol - minCol + 3, rows = maxRow - minRow + 3;
            var occupied = new bool[cols, rows];
            Vector3 anchor = default; var anchorKey = default(Vector2Int);
            foreach (var entry in cells)
            {
                // as linhas do tabuleiro crescem para baixo; a máscara tem y para cima
                occupied[entry.Key.x - minCol + 1, maxRow - entry.Key.y + 1] = true;
                anchor = entry.Value; anchorKey = entry.Key;
            }
            mask = BuildMask(occupied, PixelsPerCell, mask, new Vector2(minCol, -maxRow));

            // retângulo da grade inteira, no espaço do tabuleiro (a partir de uma casa conhecida)
            float cellW = field.squareWidth, cellH = field.squareHeight;
            float left = anchor.x - (anchorKey.x - minCol + 1.5f) * cellW;
            float bottom = anchor.y - (maxRow - anchorKey.y + 1.5f) * cellH;
            float right = left + cols * cellW, top = bottom + rows * cellH;
            mesh.Clear();
            mesh.vertices = new[] { new Vector3(left, bottom), new Vector3(right, bottom), new Vector3(right, top), new Vector3(left, top) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            material.SetTexture("_Mask", mask);
            // posição em casas do tabuleiro (e não da grade), para as bolhas não mudarem de lugar quando a grade muda
            material.SetVector("_Grid", new Vector4(cols, rows, minCol, -maxRow));
            meshRenderer.enabled = true;
        }

        // ------------------------------------------------------------------ máscara

        /// Máscara da massa para a grade dada (true = casa coberta; deixe uma casa vazia de folga em volta).
        /// R e G = altura do gel (0,25 na borda, 1 no miolo, reta com a distância); o shader corta o contorno nela. Reaproveita "reuse" se couber. "origin" (em casas) mantém a ondulação presa ao tabuleiro.
        public static Texture2D BuildMask(bool[,] occupied, int pixelsPerCell, Texture2D reuse = null, Vector2 origin = default)
        {
            int cols = occupied.GetLength(0), rows = occupied.GetLength(1);
            int p = Mathf.Clamp(pixelsPerCell, 12, 96);
            int w = cols * p, h = rows * p, n = w * h;
            var a = new float[n]; var b = new float[n];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    a[x + y * w] = occupied[x / p, y / p] ? 1f : 0f;

            // casas que só se tocam na diagonal não podem se ligar: tira um pedaço redondo do canto em comum
            int notch = Mathf.CeilToInt(p * DiagonalNotch);
            for (var gy = 1; gy < rows; gy++)
                for (var gx = 1; gx < cols; gx++)
                {
                    bool bl = occupied[gx - 1, gy - 1], br = occupied[gx, gy - 1], tl = occupied[gx - 1, gy], tr = occupied[gx, gy];
                    if (!((bl && tr && !br && !tl) || (br && tl && !bl && !tr))) continue;
                    int cx = gx * p, cy = gy * p;
                    for (var y = cy - notch; y < cy + notch; y++)
                        for (var x = cx - notch; x < cx + notch; x++)
                        {
                            float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                            if (dx * dx + dy * dy < notch * notch) a[x + y * w] = 0f;
                        }
                }

            // altura do gel: três médias seguidas dão um borrão quase gaussiano, que arredonda os cantos (de fora e de
            // dentro) e faz a parede larga e lisa, sem degraus
            int bevel = Mathf.Max(1, Mathf.RoundToInt(p * Bevel / 3f));
            for (var pass = 0; pass < 3; pass++) { Blur(a, b, w, h, bevel, true); Blur(b, a, w, h, bevel, false); }

            // borda viva: a altura é lida um pouco deslocada, com ondas largas (nada de serrilhado)
            var shape = new float[n];
            float amp = p * Wobble;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float u = origin.x + x / (float)p, v = origin.y + y / (float)p;
                    float fx = x + amp * (Mathf.Sin(v * 2.9f + u * 0.7f) + 0.45f * Mathf.Sin(v * 5.7f + 1.7f));
                    float fy = y + amp * (Mathf.Sin(u * 3.1f - v * 0.6f + 2.3f) + 0.45f * Mathf.Sin(u * 5.3f + 0.6f));
                    shape[x + y * w] = Sample(a, w, h, fx, fy);
                }

            // o borrão sobe em "S" a partir da borda; aqui ele vira distância até a borda (reta), para a parede ter
            // largura certa e os brilhos não ficarem espremidos no contorno. 0,25 = borda, 1 = miolo.
            float sigma = bevel / (float)p, range = Wall / sigma;
            float zero = 0.59f * Mathf.Log(Cut / (1f - Cut));
            var pixels = new Color[n];
            for (var i = 0; i < n; i++)
            {
                float g = Mathf.Clamp(shape[i], 1e-5f, 1f - 1e-5f);
                float height = Mathf.Clamp01(0.25f + 0.75f * (0.59f * Mathf.Log(g / (1f - g)) - zero) / range);
                pixels[i] = new Color(height, height, 0f, 1f);
            }
            if (reuse == null || reuse.width != w || reuse.height != h)
            {
                if (reuse != null) { if (Application.isPlaying) Destroy(reuse); else DestroyImmediate(reuse); }
                // meia precisão: com 8 bits a altura fazia degraus e os reflexos saíam serrilhados
                reuse = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true)
                    { name = "Slime mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            }
            reuse.SetPixels(pixels);
            reuse.Apply(false, false);
            return reuse;
        }

        static float Sample(float[] from, int w, int h, float x, float y)
        {
            x = Mathf.Clamp(x, 0f, w - 1.001f); y = Mathf.Clamp(y, 0f, h - 1.001f);
            int ix = (int)x, iy = (int)y; float tx = x - ix, ty = y - iy;
            int i = ix + iy * w;
            return Mathf.Lerp(Mathf.Lerp(from[i], from[i + 1], tx), Mathf.Lerp(from[i + w], from[i + w + 1], tx), ty);
        }

        // Média móvel num eixo, com soma corrente (custo igual para qualquer raio).
        static void Blur(float[] from, float[] to, int w, int h, int radius, bool horizontal)
        {
            var window = radius * 2 + 1;
            int lines = horizontal ? h : w, length = horizontal ? w : h, step = horizontal ? 1 : w;
            for (var line = 0; line < lines; line++)
            {
                var start = horizontal ? line * w : line;
                var sum = 0f;
                for (var i = -radius; i <= radius; i++) sum += from[start + Mathf.Clamp(i, 0, length - 1) * step];
                for (var i = 0; i < length; i++)
                {
                    to[start + i * step] = sum / window;
                    sum += from[start + Mathf.Min(length - 1, i + radius + 1) * step] - from[start + Mathf.Max(0, i - radius) * step];
                }
            }
        }

        // ------------------------------------------------------------------ gotas

        void Burst(Vector3 center)
        {
            if (dropletSprite == null) dropletSprite = Resources.Load<Sprite>(DropletPath);
            if (dropletSprite == null || DropletsMax <= 0) return;
            var count = Random.Range(Mathf.Min(DropletsMin, DropletsMax), DropletsMax + 1);
            var cellSize = field.squareWidth;
            for (var i = 0; i < count; i++)
            {
                var drop = idle.Count > 0 ? idle.Pop() : NewDroplet();
                var angle = (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / count;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                drop.transform.localPosition = center + direction * (cellSize * Random.Range(0.08f, 0.22f)) + new Vector3(0f, 0f, -0.01f);
                drop.velocity = direction * (cellSize * Random.Range(1.6f, 3.0f));
                drop.scale = cellSize * Random.Range(0.08f, 0.22f) / Mathf.Max(0.01f, dropletSprite.bounds.size.x);
                drop.life = Random.Range(0.2f, 0.35f);
                drop.age = 0f;
                drop.renderer.color = Color.white;
                drop.transform.localScale = Vector3.one * drop.scale;
                drop.transform.gameObject.SetActive(true);
                droplets.Add(drop);
            }
        }

        Droplet NewDroplet()
        {
            var holder = new GameObject("Gota") { layer = gameObject.layer };
            holder.transform.SetParent(transform, false);
            var spriteRenderer = holder.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = dropletSprite;
            spriteRenderer.sortingLayerID = meshRenderer.sortingLayerID;
            spriteRenderer.sortingOrder = meshRenderer.sortingOrder + 1;
            return new Droplet { transform = holder.transform, renderer = spriteRenderer };
        }

        void MoveDroplets()
        {
            var delta = Time.deltaTime;
            for (var i = droplets.Count - 1; i >= 0; i--)
            {
                var drop = droplets[i];
                drop.age += delta;
                var k = drop.age / drop.life;
                if (k >= 1f)
                {
                    drop.transform.gameObject.SetActive(false);
                    idle.Push(drop);
                    droplets.RemoveAt(i);
                    continue;
                }
                // movimento curto para fora, freando; some no fim
                drop.velocity *= Mathf.Exp(-5f * delta);
                drop.transform.localPosition += drop.velocity * delta;
                drop.transform.localScale = Vector3.one * (drop.scale * (1f - 0.5f * k));
                drop.renderer.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((k - 0.45f) / 0.55f));
            }
        }

        void OnDisable()
        {
            foreach (var drop in droplets)
            {
                if (drop.transform != null) drop.transform.gameObject.SetActive(false);
                idle.Push(drop);
            }
            droplets.Clear();
            pulse = 1f;
            if (material != null) material.SetFloat("_Alpha", 1f);
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (mask != null) Destroy(mask);
        }
    }
}
