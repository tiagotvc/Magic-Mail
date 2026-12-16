// Royal Magic/Blockers, aba Special > Ampulheta: ampulheta de areias coloridas, 1x2 em pé. Por enquanto só existe neste
// preview: ainda não há tipo de bloco, prefab nem fase com ela.
//
// No bulbo de cima, 5 camadas de areia, uma por cor de peça (ordem do guia do usuário, de cima para baixo: amarelo,
// vermelho, verde, roxo, azul; ou sorteada no painel). Um match de uma cor encostado na ampulheta faz a camada dessa cor
// descer: ela escorre pelo gargalo num fio de grãos da cor, as camadas de cima assentam no lugar e embaixo cresce uma
// listra dessa cor (embaixo as listras ficam na ordem em que as cores desceram). Cor que já desceu não faz nada; match de
// outra cor durante uma descida entra na fila. Quando as 5 descem: brilho dourado e a ampulheta
// some numa explosão de grãos e brilhinhos e libera as duas casas. Objetivo: a ampulheta (1).
// Power-ups ainda não fazem nada nela (só match de cor), a decidir.
//
// A areia é o shader RoyalAves/HourglassSand (Resources/Shaders), desenhado com um material por cima do vidro e por baixo
// da moldura e do reflexo; as alturas das camadas são calculadas aqui pelo volume de cada bulbo (lido da máscara).
// Artes em Art/Obstacles/Special/Hourglass, recortadas das imagens do usuário (originais em Source~): hourglass-glass,
// hourglass-frame (ouro e roxo), hourglass-reflection (o reflexo da direita da imagem, encaixado no vidro),
// hourglass-mask (R = bulbo de cima, G = de baixo, tirada da silhueta do próprio vidro, porque a máscara enviada tem
// outra proporção), sand-neutral (a textura cinza, tileável) e sand-grain-0..3 (os grãos). Escala sempre igual nos dois
// eixos (só o reflexo tem um ajuste fino de largura, para encaixar no vidro).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int HourglassGoal = 15;
        const string HgArtFolder = "Assets/RoyalAves/Art/Obstacles/Special/Hourglass/";
        static readonly Vector2Int HgCell = new Vector2Int(3, 3);      // casa de cima; ocupa (3,3) e (3,4)
        /// Cores de PieceColors (0 vermelho, 1 azul, 2 amarelo, 3 verde, 4 roxo) de baixo para cima no bulbo, como no guia.
        static readonly int[] HgGuideOrder = { 1, 4, 3, 0, 2 };
        static readonly string[] ColorNames = { "vermelho", "azul", "amarelo", "verde", "roxo" };

        // ---- ajustes (valem até a próxima recompilação)
        /// Largura na casa, quanto do bulbo de cima a areia enche, descida de uma cor (s), brilho no fim (s), brilhinhos,
        /// ondinha das divisas, monte embaixo, funil em cima, largura do fio, repetições da areia.
        static float HgWidth = 1.02f, HgFill = 0.72f, HgDrain = 1.1f, HgShine = 0.6f, HgSparkle = 1f, HgWave = 0.012f, HgMound = 0.03f, HgDip = 0.035f, HgStreamW = 0.022f, HgTiling = 5f;
        static int HgBurstGrains = 40;
        /// Reflexo: largura (x a do vidro, só na horizontal, centrado). Ajuste fino de encaixe: o desenho do reflexo é um pouco
        /// mais estreito que o vidro depois de encaixado pelos contornos.
        static float HgReflW = 1.035f;

        Texture2D hgGlass, hgFrame, hgReflection, hgMask, hgSand; Texture2D[] hgGrains; Sprite hgIcon;
        [System.NonSerialized] Material hgMaterial;
        // perfil dos bulbos lido da máscara (linhas de baixo para cima, v = (linha + 0,5) / altura)
        [System.NonSerialized] float[] hgTopCum, hgBotCum; [System.NonSerialized] int hgNeckRow, hgBotRow, hgRows; [System.NonSerialized] float hgCenterU = 0.5f;

        int[] hgOrder = (int[])HgGuideOrder.Clone();      // cor de cada camada, de baixo (gargalo) para cima
        float[] hgLeft = new float[5];                      // quanto resta de cada camada (1 cheia, 0 descida)
        readonly List<int> hgDown = new List<int>();        // cores já descidas (ou descendo), na ordem
        readonly List<int> hgQueue = new List<int>();       // matches esperando a descida atual
        int hgDraining = -1; float hgDrainAt = -10f, hgDoneAt = -1f, hgGoneAt = -1f;
        Vector2 hgScroll;

        void LoadHourglassArt()
        {
            hgGlass = AssetDatabase.LoadAssetAtPath<Texture2D>(HgArtFolder + "hourglass-glass.png");
            hgFrame = AssetDatabase.LoadAssetAtPath<Texture2D>(HgArtFolder + "hourglass-frame.png");
            hgReflection = AssetDatabase.LoadAssetAtPath<Texture2D>(HgArtFolder + "hourglass-reflection.png");
            hgMask = AssetDatabase.LoadAssetAtPath<Texture2D>(HgArtFolder + "hourglass-mask.png");
            hgSand = AssetDatabase.LoadAssetAtPath<Texture2D>(HgArtFolder + "sand-neutral.png");
            hgIcon = LoadSpriteAt(HgArtFolder + "hourglass-icon.png");
            hgGrains = new Texture2D[4];
            for (var i = 0; i < 4; i++) hgGrains[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(HgArtFolder + "sand-grain-" + i + ".png");
            ReadHourglassProfile();
        }

        /// Lê a máscara do png (a importada não é legível) e monta o volume acumulado de cada bulbo, linha a linha.
        void ReadHourglassProfile()
        {
            hgTopCum = hgBotCum = null;
            var path = HgArtFolder + "hourglass-mask.png";
            if (!System.IO.File.Exists(path)) return;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(path))) { DestroyImmediate(tex); return; }
            int w = tex.width, h = tex.height; var px = tex.GetPixels32(); DestroyImmediate(tex);
            var top = new float[h]; var bot = new float[h]; double cx = 0, cn = 0;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    top[y] += c.r / 255f; bot[y] += c.g / 255f;
                    if (c.r + c.g > 0) { cx += x + 0.5; cn++; }
                }
            hgRows = h; hgCenterU = cn > 0 ? (float)(cx / cn / w) : 0.5f;
            hgNeckRow = 0; while (hgNeckRow < h - 1 && !(top[hgNeckRow] > 0f)) hgNeckRow++;      // primeira linha do bulbo de cima
            hgBotRow = 0; while (hgBotRow < h - 1 && !(bot[hgBotRow] > 0f)) hgBotRow++;
            hgTopCum = new float[h + 1]; hgBotCum = new float[h + 1];
            for (var y = 0; y < h; y++) { hgTopCum[y + 1] = hgTopCum[y] + (y >= hgNeckRow ? top[y] : 0f); hgBotCum[y + 1] = hgBotCum[y] + (y >= hgBotRow ? bot[y] : 0f); }
        }

        /// Altura v onde o volume acumulado chega a "vol" (cum = acumulado por linha, de baixo para cima).
        float HgHeight(float[] cum, float vol)
        {
            if (cum == null) return 0f;
            var n = cum.Length - 1;
            if (vol <= 0f) { for (var y = 0; y < n; y++) if (cum[y + 1] > 0f) return (float)y / n; return 0f; }
            for (var y = 0; y < n; y++)
                if (cum[y + 1] >= vol) return (y + Mathf.InverseLerp(cum[y], cum[y + 1], vol)) / n;
            return 1f;
        }

        float HgUnit => hgTopCum != null ? hgTopCum[hgTopCum.Length - 1] * HgFill / 5f : 0f;      // volume de uma cor

        void ResetHourglass()
        {
            for (var i = 0; i < 5; i++) hgLeft[i] = 1f;
            hgDown.Clear(); hgQueue.Clear(); hgDraining = -1; hgDrainAt = -10f; hgDoneAt = -1f; hgGoneAt = -1f;
            goalLeft[HourglassGoal] = 1; flyers.RemoveAll(f => f.kind == HourglassGoal);
        }

        bool HgStanding => hgGoneAt < 0f || clock - hgGoneAt < 0.2f;
        bool HgCovers(int c, int r) => c == HgCell.x && (r == HgCell.y || r == HgCell.y + 1);
        float HgDrainU => hgDraining < 0 ? 0f : Mathf.Clamp01((clock - hgDrainAt) / Mathf.Max(0.1f, HgDrain));

        /// Match de uma cor encostado na ampulheta (aqui: botão do painel).
        void HourglassMatch(int color)
        {
            if (hgDoneAt >= 0f) return;
            // o match acontece numa casa vizinha: sopro da cor e brilhinhos voando para a ampulheta
            var side = Random.value < 0.5f ? -1 : 1; var row = HgCell.y + Random.Range(0, 2);
            Puff(HgCell.x + side, row, new Color(PieceColors[color].r, PieceColors[color].g, PieceColors[color].b, 0.6f));
            var slot = System.Array.IndexOf(hgOrder, color);
            if (slot < 0 || hgLeft[slot] <= 0f || hgDown.Contains(color) || hgQueue.Contains(color)) return;      // cor já descida: nada
            for (var i = 0; i < 6; i++)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = 0f, aspect = 1f,
                    at = new Vector2(HgCell.x + side + 0.5f, row + 0.5f) + Random.insideUnitCircle * 0.2f, speed = new Vector2(-side * Random.Range(1.2f, 2f), Random.Range(-0.6f, 0.6f)),
                    life = Random.Range(0.3f, 0.45f), size = Random.Range(0.08f, 0.14f), color = Color.Lerp(PieceColors[color], Color.white, 0.4f),
                });
            if (hgDraining < 0) StartHgDrain(color); else hgQueue.Add(color);
        }

        void StartHgDrain(int color)
        {
            hgDraining = color; hgDrainAt = clock; hgDown.Add(color);
            Sfx(SndHgDrain, VolHgDrain, HgDrainPitch[color]);      // areia escorrendo, cada cor num tom
        }

        void TickHourglass(float dt)
        {
            if (hgDraining >= 0)
            {
                var slot = System.Array.IndexOf(hgOrder, hgDraining);
                hgLeft[slot] = 1f - HgEase(HgDrainU);
                // grãos pulando onde o fio bate no monte de baixo
                if (HgDrainU < 0.95f && Random.value < dt * 25f && hgGrains != null)
                {
                    var hit = HgToTiles(new Vector2(hgCenterU, HgStreamTo()));
                    leaves.Add(new Leaf
                    {
                        art = hgGrains[Random.Range(0, 4)] ?? dustArt, gravity = 4f, aspect = 1f,
                        at = hit, speed = new Vector2(Random.Range(-0.7f, 0.7f), -Random.Range(0.5f, 1f)),
                        life = Random.Range(0.2f, 0.35f), size = Random.Range(0.03f, 0.05f), turn = Random.Range(-400f, 400f), color = PieceColors[hgDraining],
                    });
                }
                if (HgDrainU >= 1f)
                {
                    hgLeft[slot] = 0f; hgDraining = -1;
                    if (hgQueue.Count > 0) { var next = hgQueue[0]; hgQueue.RemoveAt(0); StartHgDrain(next); }
                    else if (hgDown.Count >= 5) { hgDoneAt = clock; Sfx(SndHgChime, VolHgChime); }
                }
            }
            if (hgDoneAt >= 0f && hgGoneAt < 0f)
            {
                // brilho dourado; brilhinhos dourados subindo
                if (Random.value < dt * 30f)
                    leaves.Add(new Leaf
                    {
                        art = dustArt, gravity = -0.8f, aspect = 1f,
                        at = HgCentre + new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(-0.8f, 0.8f)), speed = new Vector2(0f, -0.4f),
                        life = Random.Range(0.35f, 0.6f), size = Random.Range(0.05f, 0.1f), color = Color.Lerp(new Color(1f, 0.85f, 0.35f), Color.white, Random.value * 0.6f),
                    });
                if (clock - hgDoneAt >= HgShine) HgBurst();
            }
        }

        static float HgEase(float u) => u * u * (3f - 2f * u);

        /// Fim: some numa explosão de grãos das 5 cores e brilhinhos dourados, libera as casas e conta no objetivo.
        void HgBurst()
        {
            hgGoneAt = clock;
            Sfx(SndHgBurst, VolHgBurst);
            var centre = HgCentre;
            for (var i = 0; i < HgBurstGrains; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f);
                leaves.Add(new Leaf
                {
                    art = hgGrains != null && hgGrains[i % 4] != null ? hgGrains[i % 4] : dustArt, gravity = 5f, aspect = 1f,
                    at = centre + new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.7f, 0.7f)),
                    speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) - 0.6f) * Random.Range(1.5f, 3.5f),
                    life = Random.Range(0.5f, 0.9f), size = Random.Range(0.04f, 0.09f), turn = Random.Range(-500f, 500f), age = -Random.Range(0f, 0.05f),
                    color = PieceColors[i % 5],
                });
            }
            for (var i = 0; i < 16; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f);
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = 0.5f, aspect = 1f,
                    at = centre + Random.insideUnitCircle * 0.3f, speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.5f, 3f),
                    life = Random.Range(0.35f, 0.6f), size = Random.Range(0.08f, 0.16f), color = Color.Lerp(new Color(1f, 0.85f, 0.35f), Color.white, Random.value * 0.5f),
                });
            }
            Puff(HgCell.x, HgCell.y, new Color(1f, 0.9f, 0.6f, 0.5f)); Puff(HgCell.x, HgCell.y + 1, new Color(1f, 0.9f, 0.6f, 0.5f));
            Launch(HourglassGoal, centre, 0.12f);
        }

        Vector2 HgCentre => new Vector2(HgCell.x + 0.5f, HgCell.y + 1f);
        float HgAspect => hgFrame != null ? (float)hgFrame.height / hgFrame.width : 1.58f;
        /// Retângulo da ampulheta em casas.
        Rect HgRectTiles => new Rect(HgCentre.x - HgWidth * 0.5f, HgCentre.y - HgWidth * HgAspect * 0.5f, HgWidth, HgWidth * HgAspect);
        Vector2 HgToTiles(Vector2 uv) { var r = HgRectTiles; return new Vector2(r.x + uv.x * r.width, r.y + (1f - uv.y) * r.height); }

        /// Topo do monte de baixo (v), onde o fio termina.
        float HgStreamTo()
        {
            var vol = 0f; foreach (var c in hgDown) vol += HgUnit * (1f - hgLeft[System.Array.IndexOf(hgOrder, c)]);
            return HgHeight(hgBotCum, vol) + HgMound * 0.5f;
        }

        void HourglassPanel()
        {
            EditorGUILayout.LabelField("Ampulheta de areias coloridas (Special)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("1x2 em pé. Em cima, 5 camadas de areia, uma por cor de peça. Um match de uma cor encostado na ampulheta faz a camada dessa cor descer pelo gargalo; as de cima assentam e embaixo cresce uma listra da cor (na ordem em que desceram). Cor que já desceu não faz nada. Match de outra cor durante uma descida entra na fila.\nQuando as 5 descem: brilho dourado e some numa explosão de grãos; as duas casas ficam livres. Objetivo: a ampulheta (1).\nPower-ups: por enquanto não fazem nada nela (só match de cor). A decidir.", MessageType.None);
            var remaining = new List<string>();
            foreach (var c in hgOrder) if (!hgDown.Contains(c)) remaining.Add(ColorNames[c]);
            EditorGUILayout.LabelField("Faltam", remaining.Count == 0 ? "nenhuma" : string.Join(", ", remaining));
            using (new EditorGUILayout.HorizontalScope())
                for (var c = 0; c < 5; c++)
                {
                    var before = GUI.backgroundColor; GUI.backgroundColor = PieceColors[c];
                    using (new EditorGUI.DisabledScope(hgDown.Contains(c) || hgQueue.Contains(c)))
                        if (GUILayout.Button(ColorNames[c])) HourglassMatch(c);
                    GUI.backgroundColor = before;
                }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Recomeçar")) ResetHourglass();
                if (GUILayout.Button("Ordem do guia")) { hgOrder = (int[])HgGuideOrder.Clone(); ResetHourglass(); }
                if (GUILayout.Button("Ordem sorteada")) { hgOrder = Shuffle(HgGuideOrder); ResetHourglass(); }
            }
            EditorGUILayout.Space();
            HgWidth = EditorGUILayout.Slider("Largura na casa", HgWidth, 0.7f, 1.2f);
            HgReflW = EditorGUILayout.Slider("Reflexo: largura", HgReflW, 0.9f, 1.1f);
            HgFill = EditorGUILayout.Slider("Areia (x bulbo de cima)", HgFill, 0.4f, 1f);
            HgDrain = EditorGUILayout.Slider("Descida de uma cor (s)", HgDrain, 0.3f, 3f);
            HgShine = EditorGUILayout.Slider("Brilho no fim (s)", HgShine, 0.2f, 2f);
            HgStreamW = EditorGUILayout.Slider("Largura do fio", HgStreamW, 0.005f, 0.05f);
            HgDip = EditorGUILayout.Slider("Funil em cima", HgDip, 0f, 0.08f);
            HgMound = EditorGUILayout.Slider("Monte embaixo", HgMound, 0f, 0.08f);
            HgWave = EditorGUILayout.Slider("Ondinha das camadas", HgWave, 0f, 0.03f);
            HgSparkle = EditorGUILayout.Slider("Brilhinhos da areia", HgSparkle, 0f, 2f);
            HgTiling = EditorGUILayout.Slider("Grão (repetições)", HgTiling, 1f, 12f);
            HgBurstGrains = EditorGUILayout.IntSlider("Grãos na explosão", HgBurstGrains, 0, 100);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sons", EditorStyles.boldLabel);
            VolHgDrain = SfxSlider("Areia escorrendo (uma cor)", VolHgDrain, SndHgDrain);
            VolHgChime = SfxSlider("Sino no brilho dourado", VolHgChime, SndHgChime);
            VolHgBurst = SfxSlider("Areia estourando (sumindo)", VolHgBurst, SndHgBurst);
            if (hgGlass == null || hgFrame == null || hgMask == null || hgSand == null)
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + HgArtFolder + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (Shader.Find("RoyalAves/HourglassSand") == null) EditorGUILayout.HelpBox("Shader RoyalAves/HourglassSand não encontrado.", MessageType.Warning);
            EditorGUILayout.HelpBox("Só no preview: a ampulheta ainda não existe no jogo (sem tipo de bloco, prefab nem fase de teste). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        static int[] Shuffle(int[] source)
        {
            var list = (int[])source.Clone();
            for (var i = list.Length - 1; i > 0; i--) { var j = Random.Range(0, i + 1); (list[i], list[j]) = (list[j], list[i]); }
            return list;
        }

        void DrawHourglassBoard(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            DrawPieces(board, cell, (c, r) => HgCovers(c, r) && HgStanding);
            if (HgStanding) DrawHourglass(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(HourglassGoal, cell);
            DrawFlyers(HourglassGoal, board, cell);
        }

        void DrawHourglass(Rect board, float cell)
        {
            var tiles = HgRectTiles;
            var rect = new Rect(board.x + tiles.x * cell, board.y + tiles.y * cell, tiles.width * cell, tiles.height * cell);
            var alpha = hgGoneAt >= 0f ? Mathf.Clamp01(1f - (clock - hgGoneAt) / 0.2f) : 1f;
            var gold = 0f;
            if (hgDoneAt >= 0f)
            {
                // brilho dourado subindo até a explosão
                var u = Mathf.Clamp01((clock - hgDoneAt) / Mathf.Max(0.1f, HgShine));
                gold = Mathf.SmoothStep(0f, 1f, u);
                DrawGlowDot(rect.center, cell * (1.6f + 0.6f * gold), new Color(1f, 0.85f, 0.35f, 0.5f * gold));
            }
            var before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (hgGlass != null) GUI.DrawTexture(rect, hgGlass, ScaleMode.StretchToFill);
            if (Event.current.type == EventType.Repaint) DrawHgSand(rect, alpha, gold);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (hgFrame != null) GUI.DrawTexture(rect, hgFrame, ScaleMode.StretchToFill);
            if (hgReflection != null) { GUI.color = new Color(1f, 1f, 1f, alpha * 0.8f); var rw = rect.width * HgReflW; GUI.DrawTexture(new Rect(rect.center.x - rw * 0.5f, rect.y, rw, rect.height), hgReflection, ScaleMode.StretchToFill); }
            GUI.color = before;
        }

        readonly float[] hgTopEdge = new float[6], hgBotEdge = new float[6];
        readonly Color[] hgTopColor = new Color[5], hgBotColor = new Color[5];

        void DrawHgSand(Rect rect, float alpha, float gold)
        {
            if (hgMask == null || hgTopCum == null) return;
            if (hgMaterial == null)
            {
                var shader = Shader.Find("RoyalAves/HourglassSand");
                if (shader == null) return;
                hgMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            // em cima: as camadas que restam, de baixo para cima, pelo volume
            var unit = HgUnit; var vol = 0f;
            hgTopEdge[0] = HgHeight(hgTopCum, 0f);
            for (var i = 0; i < 5; i++)
            {
                vol += unit * hgLeft[i];
                hgTopEdge[i + 1] = HgHeight(hgTopCum, vol);
                hgTopColor[i] = Linear(PieceColors[hgOrder[i]]);
            }
            // embaixo: as listras na ordem em que desceram
            vol = 0f; hgBotEdge[0] = HgHeight(hgBotCum, 0f) - 0.01f;
            for (var i = 0; i < 5; i++)
            {
                var amount = i < hgDown.Count ? 1f - hgLeft[System.Array.IndexOf(hgOrder, hgDown[i])] : 0f;
                vol += unit * amount;
                hgBotEdge[i + 1] = amount > 0f ? HgHeight(hgBotCum, vol) : hgBotEdge[i];
                hgBotColor[i] = i < hgDown.Count ? Linear(PieceColors[hgDown[i]]) : Color.black;
            }
            var m = hgMaterial;
            m.SetTexture("_SandTex", hgSand);
            m.SetFloat("_Tiling", HgTiling); m.SetFloat("_Aspect", HgAspect); m.SetFloat("_CenterU", hgCenterU);
            m.SetFloat("_Neck", (hgNeckRow + 0.5f) / Mathf.Max(1, hgRows)); m.SetFloat("_T", clock); m.SetFloat("_Alpha", alpha);
            m.SetFloat("_Wave", HgWave); m.SetFloat("_Mound", HgMound); m.SetFloat("_Sparkle", HgSparkle); m.SetFloat("_Gold", gold);
            var draining = hgDraining >= 0;
            var u = HgDrainU;
            m.SetFloat("_Dip", draining ? HgDip * Mathf.Sin(Mathf.Clamp01(u * 1.2f) * Mathf.PI) : 0f);
            m.SetFloat("_Stream", draining ? Mathf.Clamp01(u / 0.08f) * Mathf.Clamp01((1f - u) / 0.12f) : 0f);
            m.SetColor("_StreamColor", draining ? Linear(PieceColors[hgDraining]) : Color.white);
            m.SetFloat("_StreamWidth", HgStreamW); m.SetFloat("_StreamTo", HgStreamTo());
            m.SetFloatArray("_TopEdge", hgTopEdge); m.SetFloatArray("_BotEdge", hgBotEdge);
            m.SetColorArray("_TopColor", hgTopColor); m.SetColorArray("_BotColor", hgBotColor);
            EditorGUI.DrawPreviewTexture(rect, hgMask, m, ScaleMode.StretchToFill);
        }

        /// Cor para o shader: no projeto em espaço linear, o material recebe a cor já convertida.
        static Color Linear(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

        // ------------------------------------------------------------------ fotos do preview

        /// Foto da ampulheta: "drained" cores já descidas (ordem: verde, azul, amarelo, roxo, vermelho); a última delas ainda
        /// descendo há "t" segundos (t &lt; 0: todas assentadas). Com 5 e t grande, passa da descida para o brilho e a explosão.
        public void DemoHourglass(int drained, float t)
        {
            Random.InitState(20261215);
            LoadHourglassArt();
            leaves.Clear(); hgOrder = (int[])HgGuideOrder.Clone(); ResetHourglass();
            int[] order = { 3, 1, 2, 4, 0 };
            for (var i = 0; i < drained; i++)
            {
                var last = i == drained - 1;
                StartHgDrain(order[i]);
                if (last && t >= 0f) { hgDrainAt = clock; StepHourglass(t); return; }
                hgLeft[System.Array.IndexOf(hgOrder, order[i])] = 0f; hgDraining = -1;
            }
        }

        void StepHourglass(float seconds)
        {
            const float step = 1f / 60f;
            for (var s = 0f; s < seconds; s += step)
            {
                clock += step; TickHourglass(step);
                for (var i = leaves.Count - 1; i >= 0; i--)
                {
                    var leaf = leaves[i]; leaf.age += step;
                    if (leaf.age < 0f) continue;
                    if (leaf.age >= leaf.life) { leaves.RemoveAt(i); continue; }
                    leaf.speed.y += leaf.gravity * step; leaf.speed *= Mathf.Exp(-1.8f * step); leaf.at += leaf.speed * step;
                }
            }
        }
    }
}
