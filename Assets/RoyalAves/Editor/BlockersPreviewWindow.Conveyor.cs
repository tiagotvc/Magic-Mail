// Royal Magic/Blockers, aba Special > Esteira reta: esteira mágica em linha reta que sempre vai de uma borda à outra do
// tabuleiro (a linha ou a coluna inteira), no mesmo estilo da esteira circular (Plate.cs). Por enquanto só existe neste preview: ainda não há tipo de casa, prefab nem fase.
//
// A esteira fica por baixo das peças (como um piso). A cada rodada (o mesmo botão "Rodada" e o automático da circular) todas
// as peças em cima dela andam uma casa no sentido das setas, deslizando, e a esteira rola exatamente uma casa junto (as
// lâminas e as setas andam). A peça da ponta dá a volta sem efeito nenhum: desliza para fora da borda do fim, recortada
// pela borda do tabuleiro (como se passasse por baixo), e ao mesmo tempo sai de baixo da borda do começo, no mesmo passo.
// As setas ciano brilham (brilho pulsando devagar, mais forte enquanto anda).
//
// Artes em Art/Obstacles/Special/Conveyor, feitas a partir da do usuário (original em Source~): conveyor-belt (um trecho de
// 2 casas que emenda sem costura, uma seta por trecho, na divisa entre duas casas para não ficar escondida embaixo das peças), conveyor-tile-a / -b (o mesmo trecho cortado em duas casas, para
// desenhar casa a casa no jogo), conveyor-arrows (só as setas, máscara pela cor ciano) e conveyor-arrows-glow (a máscara
// borrada). A arte da esteira é um pouco mais alta que larga por trecho: com 2 casas de comprimento ela fica com ~1,1 casa
// de altura (os trilhos passam um tiquinho da casa). Gira de 90 em 90 graus, escala sempre igual nos dois eixos.
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const string BeltArtFolder = "Assets/RoyalAves/Art/Obstacles/Special/Conveyor/";
        static readonly string[] BeltDirs = { "→", "←", "↑", "↓" };
        static readonly Vector2Int[] BeltStep = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, -1), new Vector2Int(0, 1) };

        // ---- ajustes (valem até a próxima recompilação)
        /// Casas da esteira (= o tamanho do tabuleiro, de borda a borda), deslizar (s), brilho das setas parado e andando.
        static int BeltLength => Cols;
        static float BeltSlide = 0.45f, ArrowGlowIdle = 0.5f, ArrowGlowMove = 1.2f;

        Sprite beltArt, beltArrows, beltGlow;
        int beltDir;                       // índice em BeltDirs
        int beltLine = 6;                  // linha (esteira deitada) ou coluna (em pé) do tabuleiro
        int[] beltPiece = new int[6];      // cor da peça em cada casa da esteira (da primeira à última, no sentido das setas); -1 = vazia
        float beltTurnAt = -100f, beltScroll;      // rolagem já feita (em casas), antes do giro atual
        bool beltEmpty;

        void LoadBeltArt()
        {
            beltArt = LoadSpriteAt(BeltArtFolder + "conveyor-belt.png");
            beltArrows = LoadSpriteAt(BeltArtFolder + "conveyor-arrows.png");
            beltGlow = LoadSpriteAt(BeltArtFolder + "conveyor-arrows-glow.png");
        }

        /// Casa "i" da esteira (0 = primeira, no começo das setas).
        Vector2Int BeltCell(int i)
        {
            var step = BeltStep[beltDir];
            var horizontal = step.y == 0;
            var first = horizontal ? new Vector2Int(step.x > 0 ? 0 : Cols - 1, beltLine) : new Vector2Int(beltLine, step.y > 0 ? 0 : Rows - 1);
            return first + step * i;
        }

        bool OnBelt(int c, int r)
        {
            for (var i = 0; i < BeltLength; i++) if (BeltCell(i) == new Vector2Int(c, r)) return true;
            return false;
        }

        void ResetBelt()
        {
            beltPiece = new int[BeltLength];
            for (var i = 0; i < BeltLength; i++) { var cell = BeltCell(i); beltPiece[i] = pieceColor[cell.x, cell.y]; }
            if (beltEmpty) beltPiece[1] = -1;
            beltTurnAt = -100f; beltScroll = 0f;
        }

        /// Uma rodada para as duas esteiras (circular e reta).
        void SpecialTurn()
        {
            PlateTurn();
            if (Types[type] == "Special" && specialKind == 2) BeltTurn();
            // um som de cada tipo por rodada (não um por placa), num tom um pouquinho diferente a cada rodada
            var pitch = Random.Range(0.94f, 1.06f);
            if (plates.Count > 0) Sfx(SndPlateTurn, VolPlateTurn, pitch);
            if (Types[type] == "Special" && specialKind == 2) Sfx(SndBeltMove, VolBeltMove, pitch);
        }

        void BeltTurn()
        {
            if (beltTurnAt > -50f) { beltScroll += 1f; beltTurnAt = -100f; }
            beltTurnAt = clock;
            var last = beltPiece[BeltLength - 1];
            for (var i = BeltLength - 1; i > 0; i--) beltPiece[i] = beltPiece[i - 1];
            beltPiece[0] = last;
        }

        float BeltEase()
        {
            if (beltTurnAt < -50f) return 0f;
            var u = Mathf.Clamp01((clock - beltTurnAt) / Mathf.Max(0.05f, BeltSlide));
            return u < 0.5f ? 4f * u * u * u : 1f - Mathf.Pow(-2f * u + 2f, 3f) * 0.5f;
        }

        void TickBelt(float dt)
        {
            if (beltTurnAt > -50f && clock - beltTurnAt >= BeltSlide + PlateSettle) { beltScroll += 1f; beltTurnAt = -100f; }
            var u = beltTurnAt > -50f ? (clock - beltTurnAt) / Mathf.Max(0.05f, BeltSlide) : 1f;
            if (!PlateTrails || u >= 1f) return;
            for (var i = 0; i < BeltLength; i++)
            {
                if (beltPiece[i] < 0 || i == 0 || Random.value > dt * 40f) continue;
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = -0.3f, aspect = 1f,
                    at = BeltPieceAt(i) + Random.insideUnitCircle * 0.12f, speed = Random.insideUnitCircle * 0.2f,
                    life = Random.Range(0.3f, 0.5f), size = Random.Range(0.06f, 0.12f),
                    color = Color.Lerp(new Color(0.35f, 0.9f, 1f), Color.white, Random.value * 0.5f),
                });
            }
        }

        /// Centro (em casas) da peça que está agora na casa "i" da esteira, deslizando. A da casa 0 (a que deu a volta) entra
        /// de fora da borda do começo; a cópia dela saindo pela borda do fim é desenhada em DrawBelt.
        Vector2 BeltPieceAt(int i)
        {
            var e = BeltEase();
            var cell = BeltCell(i); var at = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            if (beltTurnAt < -50f) return at;
            return at - (Vector2)BeltStep[beltDir] * (1f - e);
        }

        void BeltPanel()
        {
            EditorGUILayout.LabelField("Esteira reta (Special)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Esteira em linha reta por baixo das peças. Uma vez por rodada, todas as peças em cima dela andam uma casa no sentido das setas, e a esteira rola junto.\nVai sempre de uma borda à outra (a linha ou a coluna inteira). A peça da última casa some deslizando por baixo da borda do fim e volta saindo de baixo da borda do começo, no mesmo passo.\nA esteira circular fica no mesmo tabuleiro e gira na mesma rodada.", MessageType.None);
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                beltDir = GUILayout.SelectionGrid(beltDir, BeltDirs, 4);
                beltLine = EditorGUILayout.IntSlider(BeltStep[beltDir].y == 0 ? "Linha" : "Coluna", beltLine, 0, (BeltStep[beltDir].y == 0 ? Rows : Cols) - 1);
                beltEmpty = EditorGUILayout.Toggle("Uma casa vazia", beltEmpty);
                if (check.changed) ResetBelt();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rodada")) SpecialTurn();
                if (GUILayout.Button("Recomeçar")) { ResetBelt(); ResetPlate(); }
            }
            plateAuto = EditorGUILayout.Toggle("Rodada automática", plateAuto);
            PlateEvery = EditorGUILayout.Slider("A cada (s)", PlateEvery, 0.8f, 5f);
            EditorGUILayout.Space();
            BeltSlide = EditorGUILayout.Slider("Deslizar (s)", BeltSlide, 0.2f, 1.2f);
            PlateSettle = EditorGUILayout.Slider("Quiquezinho no fim (s)", PlateSettle, 0f, 0.6f);
            ArrowGlowIdle = EditorGUILayout.Slider("Brilho das setas parado", ArrowGlowIdle, 0f, 1f);
            ArrowGlowMove = EditorGUILayout.Slider("Brilho das setas andando", ArrowGlowMove, 0f, 2f);
            PlateTrails = EditorGUILayout.Toggle("Rastro de brilhinhos", PlateTrails);
            ConveyorSoundSliders(true);
            if (beltArt == null || beltArrows == null || beltGlow == null)
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + BeltArtFolder + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            EditorGUILayout.HelpBox("Só no preview: a esteira ainda não existe no jogo (sem tipo de casa, prefab nem fase de teste). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        void DrawBelts(Rect area)
        {
            var board = Layout(area, out var cell);
            if (plates.Count == 0) ResetPlate();
            if (beltPiece.Length != BeltLength) ResetBelt();
            DrawFloor(board, cell);
            // a circular só aparece junto se não cruzar a reta
            var plateFree = plates.TrueForAll(p => !OnBelt(p.cell.x, p.cell.y) && !OnBelt(p.cell.x + 1, p.cell.y) && !OnBelt(p.cell.x, p.cell.y + 1) && !OnBelt(p.cell.x + 1, p.cell.y + 1));
            DrawPieces(board, cell, (c, r) => (plateFree && plates.Exists(p => p.Covers(c, r))) || OnBelt(c, r));
            DrawBelt(board, cell);
            if (plateFree) foreach (var plate in plates) DrawPlate(board, cell, plate);
            DrawLeaves(board, cell);

            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && board.Contains(ev.mousePosition)) { SpecialTurn(); ev.Use(); Repaint(); }
        }

        void DrawBelt(Rect board, float cell)
        {
            var e = BeltEase();
            var moving = beltTurnAt > -50f && e < 1f;
            var first = BeltCell(0); var last = BeltCell(BeltLength - 1);
            var centre = board.position + (new Vector2(first.x + last.x, first.y + last.y) * 0.5f + Vector2.one * 0.5f) * cell;
            var matrix = GUI.matrix; var before = GUI.color;
            float angle = beltDir == 0 ? 0f : beltDir == 1 ? 180f : beltDir == 2 ? -90f : 90f;

            // a esteira desenhada deitada (setas para a direita) e girada para o sentido escolhido
            var tex = beltArt != null ? beltArt.texture : null;
            var height = tex != null ? 2f * cell * tex.height / tex.width : cell;      // um trecho = 2 casas de comprimento
            var rect = new Rect(centre.x - BeltLength * cell * 0.5f, centre.y - height * 0.5f, BeltLength * cell, height);
            var scroll = (beltScroll + e) * 0.5f;      // em trechos (2 casas por trecho)
            var uv = new Rect(-scroll, 0f, BeltLength * 0.5f, 1f);
            GUIUtility.RotateAroundPivot(angle, centre);
            if (tex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTextureWithTexCoords(rect, tex, uv);
            }
            var glow = Mathf.Lerp(ArrowGlowIdle * (0.75f + 0.25f * Mathf.Sin(clock * 2.2f)), ArrowGlowMove, moving ? Mathf.Sin(e * Mathf.PI) : 0f);
            if (beltGlow != null && glow > 0f)
            {
                for (var pass = 0f; pass < glow; pass += 1f)
                {
                    GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(glow - pass));
                    GUI.DrawTextureWithTexCoords(rect, beltGlow.texture, uv);
                }
            }
            if (beltArrows != null)
            {
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.8f + glow * 0.3f));
                GUI.DrawTextureWithTexCoords(rect, beltArrows.texture, uv);
            }
            GUI.matrix = matrix;

            // peças em cima da esteira, deslizando; no fim, o quiquezinho. Tudo recortado na borda do tabuleiro: a peça da ponta
            // some deslizando por baixo da borda do fim e, ao mesmo tempo, a mesma peça sai deslizando de baixo da borda do começo.
            var settle = beltTurnAt > -50f ? (clock - beltTurnAt - BeltSlide) / Mathf.Max(0.01f, PlateSettle) : 1f;
            var bounce = settle >= 0f && settle < 1f ? Mathf.Sin(settle * Mathf.PI * 2f) * (1f - settle) : 0f;
            GUI.BeginClip(board);
            for (var i = 0; i < BeltLength; i++)
            {
                if (beltPiece[i] < 0) continue;
                DrawBeltPiece(BeltPieceAt(i) * cell, cell, bounce, beltPiece[i]);
                if (i == 0 && moving)
                {
                    var end = BeltCell(BeltLength - 1);
                    DrawBeltPiece((new Vector2(end.x + 0.5f, end.y + 0.5f) + (Vector2)BeltStep[beltDir] * e) * cell, cell, bounce, beltPiece[i]);
                }
            }
            GUI.EndClip();
            GUI.color = before;
        }

        /// Uma peça da esteira com centro "at" (já relativo ao tabuleiro, dentro do recorte).
        void DrawBeltPiece(Vector2 at, float cell, float bounce, int color)
        {
            float sx = 1f + 0.1f * bounce, sy = 1f - 0.1f * bounce;
            var inner = new Rect(at.x - cell * 0.36f * sx, at.y - cell * 0.36f * sy, cell * 0.72f * sx, cell * 0.72f * sy);
            GUI.color = PieceColors[color];
            if (dustArt != null) { GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill); GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill); }
        }

        // ------------------------------------------------------------------ fotos do preview

        /// Foto da esteira reta (com a circular no mesmo tabuleiro): "t" segundos depois de uma rodada (t &lt; 0: parada).
        public void DemoBelt(int dir, float t, int line = 6)
        {
            Random.InitState(20261215);
            leaves.Clear(); plateAuto = false; beltDir = dir; beltLine = line;
            ResetPlate(); ResetBelt();
            if (t < 0f) return;
            SpecialTurn();
            const float step = 1f / 60f;
            for (var s = 0f; s < t; s += step)
            {
                clock += step; TickPlate(step); TickBelt(step);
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
