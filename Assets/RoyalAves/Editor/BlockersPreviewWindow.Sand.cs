// Areia (camada de fundo) e o que é comum aos bloqueadores que soltam areia. Por enquanto só existe neste preview:
// ainda não há tipo de bloco, prefab nem fase com ela.
//
// Areia: fica atrás de tudo (por baixo da peça, como a grama), uma camada só, sai com um golpe normal (combinação em
// cima). Na aba Lower Layer ela aparece sozinha; o pergaminho (Column) solta areias pelo tabuleiro a cada golpe e elas
// são o objetivo da fase.
//
// Aqui também ficam as ferramentas de foto do preview (abrir numa aba, congelar o relógio e gravar a pintura).
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int SandGoal = 10, SandLowerGoal = 11;
        static readonly string[] LowerKinds = { "Grama", "Areia", "Pedra" };
        const string SandArtPath = "Assets/RoyalAves/Art/Obstacles/Sand/sand.png";
        static readonly string[] SandShape = { "........", "........", "..SSSS..", ".SSSSSS.", ".SSSSSS.", "..SSSS..", "........", "........" };

        // ---- ajustes da areia (valem até a próxima recompilação)
        /// Voo até a casa (s), tamanho na casa, tempo para aparecer e para sumir (s), grãos ao quebrar.
        static float SandFly = 0.6f, SandFit = 1.02f, SandPop = 0.28f, SandBreak = 0.25f;
        static int SandGrains = 16;
        static readonly Color SandGold = new Color(1f, 0.80f, 0.40f), SandLight = new Color(1f, 0.94f, 0.68f), SandDark = new Color(0.86f, 0.62f, 0.28f);

        sealed class SandField { public readonly bool[,] has = new bool[Cols, Rows]; public readonly float[,] born = new float[Cols, Rows], gone = new float[Cols, Rows]; public Sprite art; public bool paper; }      // "art"/"paper": folha de pergaminho no lugar da areia (Scroll.cs)
        sealed class SandShot { public Vector2 from, to, bend; public int col, row; public float age, life, spin; public Sprite art; public bool paper; }

        int lowerKind;
        Sprite sandArt;
        readonly SandField lowerSand = new SandField();
        readonly List<SandShot> shots = new List<SandShot>();

        // ---- foto do preview (ferramenta: abre numa aba, monta um estado e congela o relógio)
        [System.NonSerialized] bool frozen;

        /// Abre a janela na aba "tab" (ex.: "Column") com o tipo "kind" daquela aba.
        public static BlockersPreviewWindow OpenAt(string tab, int kind)
        {
            var window = GetWindow<BlockersPreviewWindow>("Blockers");
            window.frozen = false;
            window.type = Mathf.Max(0, System.Array.IndexOf(Types, tab));
            if (tab == "Column") window.columnKind = kind; else if (tab == "Layered") window.layeredKind = kind; else if (tab == "Lower Layer") window.lowerKind = kind; else if (tab == "Generator") window.generatorKind = kind; else if (tab == "Special") window.specialKind = kind; else if (tab == "Only Boosters") window.boosterKind = kind; else if (tab == "Upper Layer") window.upperKind = kind;
            window.Repaint();
            return window;
        }

        public void Freeze(bool on) { frozen = on; Repaint(); }

        [System.NonSerialized] string captureTo;
        /// Grava a próxima pintura da janela (o que ela mesma desenhou, mesmo atrás de outras janelas) em "path" (png).
        public void CaptureNext(string path) { captureTo = path; Repaint(); }

        void CaptureIfAsked()
        {
            if (string.IsNullOrEmpty(captureTo) || Event.current.type != EventType.Repaint) return;
            var path = captureTo; captureTo = null;
            var scale = EditorGUIUtility.pixelsPerPoint;
            int w = Mathf.RoundToInt(position.width * scale), h = Mathf.RoundToInt(position.height * scale);
            var shot = new Texture2D(w, h, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
            shot.Apply();
            System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());
            DestroyImmediate(shot);
            frozen = false;      // a foto já saiu: a janela volta a andar (senão a animação fica parada para quem usa o preview)
        }

        static Sprite LoadSpriteAt(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            return sprite != null ? sprite : AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        static float Tall(Sprite sprite, float fallback) => sprite != null && sprite.texture != null ? (float)sprite.texture.height / Mathf.Max(1, sprite.texture.width) : fallback;

        void LoadSandArt() => sandArt = LoadSpriteAt(SandArtPath);

        void ResetLowerSand()
        {
            leaves.Clear(); flyers.RemoveAll(f => f.kind == SandLowerGoal); goalLeft[SandLowerGoal] = 0;
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    var has = SandShape[r][c] == 'S';
                    lowerSand.has[c, r] = has; lowerSand.born[c, r] = -10f; lowerSand.gone[c, r] = -1f;
                    if (has) goalLeft[SandLowerGoal]++;
                }
        }

        /// Areias que o golpe "hit" (1..hits) solta: "total" repartido por igual entre os golpes.
        static int SandsForHit(int hit, int hits, int total)
        {
            hits = Mathf.Max(1, hits);
            return Mathf.FloorToInt((float)hit * total / hits + 0.0001f) - Mathf.FloorToInt((float)(hit - 1) * total / hits + 0.0001f);
        }

        // Casa livre: sem areia, sem areia a caminho e fora do bloqueador ("blocked").
        bool TryFreeCell(SandField field, System.Func<int, int, bool> blocked, out Vector2Int cell)
        {
            var free = new List<Vector2Int>();
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    if (field.has[c, r] || blocked(c, r)) continue;
                    if (shots.Any(s => s.col == c && s.row == r)) continue;
                    free.Add(new Vector2Int(c, r));
                }
            cell = free.Count > 0 ? free[Random.Range(0, free.Count)] : new Vector2Int(-1, -1);
            return free.Count > 0;
        }

        /// Solta "count" areias de "from" (casas) para casas livres; sem casa livre, a areia conta direto no objetivo.
        void ShootSand(SandField field, System.Func<int, int, bool> blocked, Vector2 from, int count, float delay, int goal, float step = 0.12f)
        {
            for (var i = 0; i < count; i++)
            {
                var wait = delay + i * step;
                if (TryFreeCell(field, blocked, out var target))
                {
                    var to = new Vector2(target.x + 0.5f, target.y + 0.5f);
                    shots.Add(new SandShot
                    {
                        from = from, to = to, col = target.x, row = target.y,
                        bend = Vector2.Lerp(from, to, 0.5f) + new Vector2(0f, -1.6f - Random.value),
                        age = -wait, life = Mathf.Max(0.15f, SandFly), spin = field.paper ? Random.Range(-200f, 200f) : Random.Range(-540f, 540f),
                        art = field.art, paper = field.paper,
                    });
                }
                else Launch(goal, from, wait);
            }
        }

        void TickShots(SandField field, float dt)
        {
            for (var i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i]; shot.age += dt;
                if (shot.age < shot.life) continue;
                // chegou: a areia assenta na casa
                field.has[shot.col, shot.row] = true; field.born[shot.col, shot.row] = clock; field.gone[shot.col, shot.row] = -1f;
                if (field.paper) PaperBurst(shot.to, 3, 0.45f); else SandBurst(shot.to, 6, 0.45f);
                shots.RemoveAt(i);
            }
        }

        void SandHit(SandField field, int col, int row, int goal)
        {
            if (!field.has[col, row]) return;
            field.has[col, row] = false;
            var centre = new Vector2(col + 0.5f, row + 0.5f);
            if (field.paper)
            {
                // folha de pergaminho: queima inteira (dissolve, Scroll.cs) e só depois o ícone voa
                field.gone[col, row] = -1f;
                StartSheetBurn(col, row);
                Launch(goal, centre, SheetBurnTime * 0.8f);
                return;
            }
            field.gone[col, row] = clock;
            SandBreakSound();
            SandBurst(centre, SandGrains, 1f);
            Puff(col, row, new Color(SandLight.r, SandLight.g, SandLight.b, 0.5f));
            Launch(goal, centre, 0.05f);
        }

        // Grãos de areia que saltam e caem (em casas do tabuleiro).
        void SandBurst(Vector2 at, int count, float force)
        {
            for (var i = 0; i < count; i++)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = 9f, aspect = 1f,
                    at = at + Random.insideUnitCircle * 0.28f,
                    speed = new Vector2(Random.Range(-1.6f, 1.6f), -Random.Range(1.2f, 3.2f)) * force,
                    life = Random.Range(0.4f, 0.75f), size = Random.Range(0.06f, 0.12f), turn = 0f, age = -Random.Range(0f, 0.05f),
                    color = Color.Lerp(SandDark, SandLight, Random.value),
                });
        }

        // ------------------------------------------------------------------ desenho

        void DrawFloor(Rect board, float cell)
        {
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
        }

        // Areia por cima do piso e por baixo das peças (como a grama): nasce com um pulinho e sai encolhendo e sumindo.
        void DrawSand(SandField field, Rect board, float cell)
        {
            var art = field.art != null ? field.art : sandArt;
            if (art == null) return;
            var aspect = (float)art.texture.width / Mathf.Max(1, art.texture.height);
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    float size = cell * (field.paper ? SheetFit : SandFit), alpha = 1f;
                    if (field.has[c, r])
                    {
                        var grow = Mathf.Clamp01((clock - field.born[c, r]) / Mathf.Max(0.05f, SandPop));
                        // sobe um pouco além e assenta
                        const float back = 1.9f; var g = grow - 1f;
                        size *= grow >= 1f ? 1f : Mathf.Max(0f, 1f + g * g * ((back + 1f) * g + back));
                        alpha = Mathf.Clamp01(grow * 3f);
                    }
                    else
                    {
                        if (field.gone[c, r] < 0f) continue;
                        var u = (clock - field.gone[c, r]) / Mathf.Max(0.05f, SandBreak);
                        if (u >= 1f) { field.gone[c, r] = -1f; continue; }
                        size *= 1f - u * 0.15f; alpha = 1f - Mathf.SmoothStep(0f, 1f, u);
                    }
                    var centre = new Vector2(board.x + (c + 0.5f) * cell, board.y + (r + 0.5f) * cell);
                    var before = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
                    var box = FitBox(centre, size, aspect);      // mesma proporção da arte, dentro da casa
                    if (field.paper) Shade(box, art);
                    GUI.DrawTexture(box, art.texture, ScaleMode.StretchToFill);
                    GUI.color = before;
                }
        }

        /// Retângulo com a proporção "aspect" (largura / altura) que cabe num quadrado de lado "size" centrado em "centre".
        static Rect FitBox(Vector2 centre, float size, float aspect)
        {
            float w = size, h = size;
            if (aspect >= 1f) h = size / aspect; else w = size * aspect;
            return new Rect(centre.x - w * 0.5f, centre.y - h * 0.5f, w, h);
        }

        /// Folha de pergaminho (Scroll.cs) no lugar da areia: tamanho na casa (o lado maior).
        static float SheetFit = 0.9f;
        [System.NonSerialized] Texture2D scrapArt;

        // Pedacinhos de papel dourado que saltam virando e caem, e brilhos dourados subindo (a folha que quebrou).
        void PaperBurst(Vector2 at, int count, float force)
        {
            if (scrapArt == null) scrapArt = ScrapTexture();
            for (var i = 0; i < count; i++)
                leaves.Add(new Leaf
                {
                    art = scrapArt, gravity = 5.5f, aspect = Random.Range(0.6f, 1f), flutter = 1f,
                    at = at + Random.insideUnitCircle * 0.3f,
                    speed = new Vector2(Random.Range(-1.5f, 1.5f), -Random.Range(1.2f, 2.8f)) * force,
                    life = Random.Range(0.55f, 0.95f), size = Random.Range(0.1f, 0.17f), turn = Random.Range(-400f, 400f), age = -Random.Range(0f, 0.05f),
                    color = Color.Lerp(new Color(1f, 0.86f, 0.55f), Color.white, Random.value * 0.5f),
                });
            for (var i = 0; i < count / 2 + 1; i++)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = -0.6f, aspect = 1f,
                    at = at + Random.insideUnitCircle * 0.35f,
                    speed = new Vector2(Random.Range(-0.6f, 0.6f), -Random.Range(0.4f, 1.3f)) * force,
                    life = Random.Range(0.4f, 0.8f), size = Random.Range(0.05f, 0.1f), grow = 0f, age = -Random.Range(0f, 0.1f),
                    color = Color.Lerp(new Color(1f, 0.85f, 0.35f), new Color(1f, 0.98f, 0.8f), Random.value),
                });
        }

        // Pedaço de papel rasgado (32x32): contorno irregular, cor de pergaminho com a borda um pouco mais escura.
        static Texture2D ScrapTexture()
        {
            const int n = 32;
            var texture = NewArt(n, n);
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var r = Mathf.Max(Mathf.Abs(u) * 1.05f, Mathf.Abs(v)); var angle = Mathf.Atan2(v, u);
                    var edge = 0.78f + 0.1f * Mathf.Sin(angle * 5f + 0.7f) + 0.07f * Mathf.Sin(angle * 11f + 2.3f);
                    var alpha = 1f - Mathf.SmoothStep(0f, 1f, (r - edge + 0.06f) / 0.08f);
                    var colour = Color.Lerp(new Color(1f, 0.90f, 0.62f), new Color(0.86f, 0.62f, 0.26f), Mathf.Clamp01((r / edge - 0.7f) / 0.3f));
                    colour.a = alpha;
                    pixels[y * n + x] = colour;
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        void DrawPieces(Rect board, float cell, System.Func<int, int, bool> skip)
        {
            if (dustArt == null) return;
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    if (skip != null && skip(c, r)) continue;
                    var before = GUI.color; GUI.color = PieceColors[pieceColor[c, r]];
                    var inner = new Rect(board.x + (c + 0.14f) * cell, board.y + (r + 0.14f) * cell, cell * 0.72f, cell * 0.72f);
                    GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill); GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill);
                    GUI.color = before;
                }
        }

        void DrawShots(Rect board, float cell)
        {
            foreach (var shot in shots)
            {
                if (shot.age < 0f) continue;
                var u = Mathf.Clamp01(shot.age / shot.life);
                // rastro de grãos atrás do punhado de areia
                for (var j = 7; j >= 0; j--)
                {
                    var t = u - j * 0.035f;
                    if (t < 0f) continue;
                    var e = t * t * (3f - 2f * t);
                    var p = Vector2.Lerp(Vector2.Lerp(shot.from, shot.bend, e), Vector2.Lerp(shot.bend, shot.to, e), e);
                    var at = new Vector2(board.x + p.x * cell, board.y + p.y * cell);
                    var before = GUI.color;
                    var art = shot.art != null ? shot.art : sandArt;
                    if (j == 0 && art != null)
                    {
                        // a folha voa girando devagar e chega quase no tamanho da casa; a areia é um punhado pequeno
                        var size = shot.paper ? cell * SheetFit * (0.45f + 0.4f * e) : cell * 0.42f * (0.7f + 0.3f * Mathf.Sin(u * Mathf.PI));
                        var matrix = GUI.matrix;
                        GUIUtility.RotateAroundPivot(shot.spin * u * (shot.paper ? 1f - u : 1f), at);
                        GUI.DrawTexture(FitBox(at, size, (float)art.texture.width / Mathf.Max(1, art.texture.height)), art.texture, ScaleMode.StretchToFill);
                        GUI.matrix = matrix;
                    }
                    else if (dustArt != null)
                    {
                        var size = cell * (0.16f - j * 0.012f);
                        GUI.color = new Color(SandGold.r, SandGold.g, SandGold.b, 0.85f * (1f - j / 8f));
                        GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), dustArt, ScaleMode.StretchToFill);
                    }
                    GUI.color = before;
                }
            }
        }

        void DrawLowerSand(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            DrawSand(lowerSand, board, cell);
            DrawPieces(board, cell, null);
            DrawLeaves(board, cell);
            DrawGoal(SandLowerGoal, cell); DrawFlyers(SandLowerGoal, board, cell);
            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            if (e.type == EventType.MouseDown && e.button == 0 && over.x >= 0 && over.y >= 0 && over.x < Cols && over.y < Rows && lowerSand.has[over.x, over.y])
            { SandHit(lowerSand, over.x, over.y, SandLowerGoal); e.Use(); Repaint(); }
        }

        // ------------------------------------------------------------------ painéis

        void SandSliders()
        {
            EditorGUILayout.LabelField("Areia", EditorStyles.boldLabel);
            SandFit = EditorGUILayout.Slider("Tamanho na casa", SandFit, 0.7f, 1.3f);
            SandFly = EditorGUILayout.Slider("Voo até a casa (s)", SandFly, 0.2f, 1.5f);
            SandPop = EditorGUILayout.Slider("Aparecer (s)", SandPop, 0.05f, 0.8f);
            SandBreak = EditorGUILayout.Slider("Sumir (s)", SandBreak, 0.05f, 0.8f);
            SandGrains = EditorGUILayout.IntSlider("Grãos ao quebrar", SandGrains, 0, 40);
            VolSandBreak = SfxSlider("Som da areia quebrando", VolSandBreak, SndSandBreak);
        }

        void SandLowerPanel()
        {
            EditorGUILayout.LabelField("Areia", EditorStyles.miniBoldLabel);
            EditorGUILayout.HelpBox("Fica atrás de tudo (por baixo da peça, como a grama). Uma camada só: uma combinação na casa (ou power-up) tira a areia.\nClique numa casa com areia: golpe.", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetLowerSand();
            EditorGUILayout.Space();
            SandSliders();
            if (sandArt == null)
            {
                EditorGUILayout.HelpBox("Arte não encontrada em " + SandArtPath + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
        }
    }
}
