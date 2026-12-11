// Slime mágico (o visual do antigo musgo): todas as casas cobertas viram uma massa só de gel, sem divisão entre casas
// vizinhas. Só desenha: quem manda na ocupação, no dano e no objetivo é o MossLayer.
//
// Como funciona: a cada mudança do tabuleiro (nunca a cada quadro) é feita uma máscara pequena com o formato da massa
// (cantos arredondados, borda levemente ondulada) e a "altura" do gel; o shader RoyalAves/Slime desenha o volume, os
// reflexos e as bolhas a partir dela, num único retângulo.
// Ao tirar uma casa ela estoura (SlimeBurst). A casa nova que nasce (crescimento) entra com um pulso.
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SlimeOverlay : MonoBehaviour
    {
        public const string ShaderName = "RoyalAves/Slime";
        const string BubblePath = "Slime/Slime_Bubble";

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
        /// Onda que atravessa o pedaço de slime ligado à casa destruída (pedaços separados não mexem): velocidade (casas por segundo), comprimento de
        /// cada ondulação (casas), quanto ela empurra o gel (fração da casa), brilho da crista (0 a 1,5) e duração (segundos).
        public static float WaveSpeed = 6.5f, WaveLength = 1.5f, WavePush = 0.040f, WaveShine = 0.55f, WaveSeconds = 1.5f;
        const int MaxWaves = 4;
        static readonly int WavesId = Shader.PropertyToID("_Waves"), WaveParamsId = Shader.PropertyToID("_WaveParams");
        static readonly int WaveReachId = Shader.PropertyToID("_WaveReach");
        int[,] groups;          // grupo de cada casa da máscara (-1 = vazia)
        Vector2 groupOrigin;    // casa do tabuleiro onde a máscara começa
        readonly Vector4[] waves = new Vector4[MaxWaves];      // x, y = origem em casas; z = idade; w = força
        readonly float[] waveAge = { -1f, -1f, -1f, -1f };     // negativo = vaga livre
        readonly float[] waveGain = new float[MaxWaves];
        bool waving;
        /// Onda ao passar o mouse (ou arrastar o dedo) por cima: força em relação à onda de uma casa destruída, e o
        /// intervalo mínimo entre duas ondas enquanto o ponteiro continua em cima (segundos). Força 0 = desligado.
        public static float HoverWave = 0.40f, HoverEvery = 0.32f;
        Vector2Int hoverCell = new Vector2Int(int.MinValue, 0); float hoverAt = -10f; Vector2 hoverFrom; Camera view;

        /// Solta uma onda a partir da casa (col, row). Se já há quatro, a mais velha dá lugar.
        public void Wave(int col, int row) => Wave(new Vector2(col + 1.5f, 1.5f - row), 1f);

        // origin: posição em casas do tabuleiro, y para cima (a mesma conta do shader).
        void Wave(Vector2 origin, float gain)
        {
            if (material == null || !isActiveAndEnabled) return;
            var slot = 0;
            for (var i = 0; i < MaxWaves; i++)
            {
                if (waveAge[i] < 0f) { slot = i; break; }
                if (waveAge[i] > waveAge[slot]) slot = i;
            }
            waves[slot] = new Vector4(origin.x, origin.y, 0f, 0f);
            waveAge[slot] = 0f; waveGain[slot] = gain;
            waving = true;
        }

        void StepWaves(float dt)
        {
            waving = false;
            var life = Mathf.Max(0.1f, WaveSeconds);
            for (var i = 0; i < MaxWaves; i++)
            {
                if (waveAge[i] < 0f) { waves[i].w = 0f; continue; }
                waveAge[i] += dt;
                var k = waveAge[i] / life;
                if (k >= 1f) { waveAge[i] = -1f; waves[i].w = 0f; continue; }
                waving = true;
                waves[i].z = waveAge[i];
                waves[i].w = Mathf.Clamp01(waveAge[i] / 0.06f) * Mathf.Pow(1f - k, 0.8f) * waveGain[i];
            }
            material.SetVector(WaveParamsId, new Vector4(WaveSpeed, WaveLength, WavePush, WaveShine));
            material.SetVectorArray(WavesId, waves);
            var reach = Vector4.zero;
            for (var i = 0; i < MaxWaves; i++)
                if (waveAge[i] >= 0f) reach[i] = Reach(groups, new Vector2(waves[i].x, waves[i].y) - groupOrigin);
            material.SetVector(WaveReachId, reach);
        }

        /// Casas ligadas pelos lados formam um grupo (a diagonal não liga). Devolve o grupo de cada casa, -1 nas vazias.
        public static int[,] Groups(bool[,] occupied)
        {
            const int Last = 22;                    // cada grupo é um bit num float; do 23º em diante dividem o último
            int cols = occupied.GetLength(0), rows = occupied.GetLength(1), next = 0;
            var found = new int[cols, rows];
            for (var x = 0; x < cols; x++)
                for (var y = 0; y < rows; y++) found[x, y] = -1;
            var open = new Stack<Vector2Int>();
            for (var x = 0; x < cols; x++)
                for (var y = 0; y < rows; y++)
                {
                    if (!occupied[x, y] || found[x, y] >= 0) continue;
                    var id = Mathf.Min(next++, Last);
                    found[x, y] = id; open.Push(new Vector2Int(x, y));
                    while (open.Count > 0)
                    {
                        var at = open.Pop();
                        for (var side = 0; side < 4; side++)
                        {
                            int nx = at.x + (side == 0 ? 1 : side == 1 ? -1 : 0), ny = at.y + (side == 2 ? 1 : side == 3 ? -1 : 0);
                            if (nx < 0 || ny < 0 || nx >= cols || ny >= rows || !occupied[nx, ny] || found[nx, ny] >= 0) continue;
                            found[nx, ny] = id; open.Push(new Vector2Int(nx, ny));
                        }
                    }
                }
            return found;
        }

        /// Grupos que uma onda nascida em "at" (casas da máscara) alcança, um bit por grupo: o da casa e os das vizinhas
        /// de lado (a casa destruída já está vazia, mas quem encostava nela ainda sente).
        public static float Reach(int[,] groups, Vector2 at)
        {
            if (groups == null) return 0f;
            int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y), bits = 0;
            for (var side = 0; side < 5; side++)
            {
                int nx = x + (side == 0 ? 1 : side == 1 ? -1 : 0), ny = y + (side == 2 ? 1 : side == 3 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= groups.GetLength(0) || ny >= groups.GetLength(1) || groups[nx, ny] < 0) continue;
                bits |= 1 << groups[nx, ny];
            }
            return bits;
        }

        // Grupo do ponto da máscara: o da casa, ou o da casa coberta mais perto (a beirada do gel passa um pouco da casa).
        static int NearestGroup(int[,] groups, float x, float y)
        {
            int cx = (int)x, cy = (int)y, best = 0;
            var near = float.MaxValue;
            for (var nx = cx - 1; nx <= cx + 1; nx++)
                for (var ny = cy - 1; ny <= cy + 1; ny++)
                {
                    if (nx < 0 || ny < 0 || nx >= groups.GetLength(0) || ny >= groups.GetLength(1) || groups[nx, ny] < 0) continue;
                    float dx = Mathf.Max(0f, Mathf.Max(nx - x, x - nx - 1f)), dy = Mathf.Max(0f, Mathf.Max(ny - y, y - ny - 1f));
                    if (dx * dx + dy * dy >= near) continue;
                    near = dx * dx + dy * dy; best = groups[nx, ny];
                }
            return best;
        }

        // Ponteiro em cima da massa: uma onda menor sai de onde ele está, ao entrar numa casa coberta e de tempos em
        // tempos enquanto continua em cima. No celular vale enquanto o dedo está na tela.
        void StepHover()
        {
            if (HoverWave <= 0f || field == null || cells.Count == 0) return;
            Vector3 screen;
            if (Input.touchCount > 0) screen = Input.GetTouch(0).position;
            else if (Input.mousePresent) screen = Input.mousePosition;
            else { hoverCell.x = int.MinValue; return; }
            if (view == null) view = Camera.main;
            if (view == null) return;
            if (screen.x < 0f || screen.y < 0f || screen.x > Screen.width || screen.y > Screen.height) { hoverCell.x = int.MinValue; return; }
            screen.z = Mathf.Abs(view.transform.position.z - transform.position.z);
            var local = transform.InverseTransformPoint(view.ScreenToWorldPoint(screen));
            float cellW = field.squareWidth, cellH = field.squareHeight;
            foreach (var entry in cells)
            {
                float dx = (local.x - entry.Value.x) / cellW, dy = (local.y - entry.Value.y) / cellH;
                if (Mathf.Abs(dx) > 0.5f || Mathf.Abs(dy) > 0.5f) continue;
                // ponteiro parado em cima não fica soltando onda: só ao entrar na casa ou ao se mexer dentro dela
                var moved = ((Vector2)local - hoverFrom).magnitude > 0.2f * cellW;
                if (entry.Key != hoverCell || (moved && Time.unscaledTime - hoverAt >= Mathf.Max(0.08f, HoverEvery)))
                {
                    hoverCell = entry.Key; hoverAt = Time.unscaledTime; hoverFrom = local;
                    Wave(new Vector2(entry.Key.x + 1.5f + dx, 1.5f - entry.Key.y + dy), HoverWave);
                }
                return;
            }
            hoverCell.x = int.MinValue;      // saiu de cima
        }

        ConnectedOverlayData data;
        FieldBoard field;
        Mesh mesh;
        Material material;
        Texture2D mask;
        MeshRenderer meshRenderer;
        bool dirty;
        float pulse = 1f;

        readonly Dictionary<Vector2Int, Vector3> cells = new Dictionary<Vector2Int, Vector3>();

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
            made.SetVectorArray(WavesId, new Vector4[MaxWaves]);      // sem onda (o tamanho da lista fica fixo aqui)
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

        /// Descobre a casa. Com animate, ela estoura (com som) e a onda corre pelo resto.
        public void Remove(int col, int row, bool animate)
        {
            var key = new Vector2Int(col, row);
            if (!cells.TryGetValue(key, out var center)) return;
            cells.Remove(key);
            dirty = true;
            if (animate && isActiveAndEnabled)
            {
                SlimeBurstView.Play(transform, center, col, row, field.squareWidth, meshRenderer.sortingLayerID, meshRenderer.sortingOrder);
                BlockerSounds.Play(BlockerSounds.SlimePop);
                Wave(col, row);
            }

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
            if (Application.isPlaying && material != null) StepHover();
            if (waving && material != null) StepWaves(Time.deltaTime);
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
            groups = Groups(occupied);
            groupOrigin = new Vector2(minCol, -maxRow);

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
        /// R e G = altura do gel (0,25 na borda, 1 no miolo, reta com a distância); o shader corta o contorno nela. B = grupo (ver Groups). Reaproveita "reuse" se couber. "origin" (em casas) mantém a ondulação presa ao tabuleiro.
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
            var grouped = Groups(occupied);
            for (var i = 0; i < n; i++)
            {
                float g = Mathf.Clamp(shape[i], 1e-5f, 1f - 1e-5f);
                float height = Mathf.Clamp01(0.25f + 0.75f * (0.59f * Mathf.Log(g / (1f - g)) - zero) / range);
                pixels[i] = new Color(height, height, NearestGroup(grouped, (i % w + 0.5f) / p, (i / w + 0.5f) / p), 1f);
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

        void OnDisable()
        {
            for (var i = 0; i < MaxWaves; i++) { waveAge[i] = -1f; waves[i] = Vector4.zero; }
            waving = false;
            if (material != null) material.SetVectorArray(WavesId, waves);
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
