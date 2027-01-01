// Editor de fases (Royal Magic > Editor de fases): edita as fases da campanha vendo o tabuleiro DO JOGO.
//  - "Abrir no jogo" entra no Play direto na fase, em modo edição: as peças ficam paradas e o que se pinta (na paleta
//    + clique/arrasto no tabuleiro da janela Game, ou no mapa desta janela) aparece no tabuleiro de verdade, com
//    borda, grama, musgo e tema.
//  - "Jogar" solta a partida ali mesmo; "Parar" volta ao tabuleiro editado, sem sair do Play.
//  - "Salvar" grava na fase da campanha, com uma cópia da fase antiga em Backups/editor-fases-<data>/.
// As regras de pintura são as do Playground (PlaygroundWindow.Paint); o tabuleiro entra no jogo pelo mesmo caminho
// (Playground.TryLoad), com os objetivos da própria fase. O editor antigo (Sweet Sugar > Level editor) segue intacto e
// ainda é onde se editam objetivos, peças da fase e estrelas.
using System;
using System.IO;
using System.Linq;
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using RoyalAves.Meta;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Editor;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Kind = RoyalAves.EditorTools.PlaygroundWindow.Kind;

namespace RoyalAves.EditorTools
{
    [InitializeOnLoad]
    public sealed class LevelStudioWindow : EditorWindow
    {
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";
        const string LayoutPath = "Assets/RoyalAves/Laboratory/Playground/LevelStudioLayout.asset";
        const string TestPath = "Assets/RoyalAves/Laboratory/Playground/LevelStudioTestLayout.asset";
        const string GlossPath = "UI/Board/BoardBorderGloss";
        const string LastLevelKey = "MagicMail.LevelStudio.LastLevel";
        const string LevelsFolder = "Assets/SweetSugar/Resources/Levels/";
        const string LevelKey = "MagicMail.LevelStudio.Level";
        const string DirtyKey = "MagicMail.LevelStudio.Dirty";
        const float PaletteWidth = 348f, PanelWidth = 300f, BrushWidth = 162f;

        // Pincel: estático para o clique no tabuleiro do jogo funcionar mesmo com a janela sem foco.
        static Kind kind = Kind.Casa;
        static SquareTypes blocker = SquareTypes.SolidBlock;
        static ItemsTypes powerUp = ItemsTypes.MULTICOLOR;
        static int color;
        static bool rebuildPending;
        static double rebuildAt;
        static string notice;

        int subLevel, newCols, newRows;
        Vector2 paletteScroll;
        Vector2Int lastPainted = new Vector2Int(-1, -1);


        // Fase 0 é a fase de teste: área livre, guardada à parte, que nunca vai para a campanha.
        static int Level { get => Mathf.Max(0, EditorPrefs.GetInt(LevelKey, 1)); set => EditorPrefs.SetInt(LevelKey, Mathf.Max(0, value)); }
        static bool IsTest => Level == 0;
        static string ActivePath => IsTest ? TestPath : LayoutPath;
        static bool Dirty { get => !IsTest && SessionState.GetBool(DirtyKey, false); set => SessionState.SetBool(DirtyKey, value); }
        static bool InGame => EditorApplication.isPlaying && Playground.IsActive && SessionState.GetBool(LevelStudio.EnabledKey, false);

        [MenuItem("Royal Magic/Editor de fases")]
        public static void Open() => GetWindow<LevelStudioWindow>("Editor de fases").minSize = new Vector2(980, 560);

        static LevelStudioWindow()
        {
            LevelStudio.CellPainted -= OnCellPaintedInGame;
            LevelStudio.CellPainted += OnCellPaintedInGame;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Undo.undoRedoPerformed -= OnUndo;
            Undo.undoRedoPerformed += OnUndo;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(LevelStudio.EnabledKey, false);
            var active = SessionState.GetString(Playground.OverrideLayoutKey, "");
            if (active == LayoutPath || active == TestPath)
                SessionState.EraseString(Playground.OverrideLayoutKey);
            rebuildPending = false;
        }

        // ------------------------------------------------------------------ fase em edição

        static PlaygroundLayout Layout => AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(ActivePath);

        static bool LevelExists(int number) => number == 0 || File.Exists(LevelsFolder + "Level_" + number + ".asset");

        /// Copia a fase da campanha para a área de trabalho do editor.
        static PlaygroundLayout LoadLevel(int number)
        {
            if (number == 0) return LoadTest(0, false);
            if (!LevelExists(number)) return null;
            var layout = AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(LayoutPath);
            if (layout == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LayoutPath));
                layout = CreateInstance<PlaygroundLayout>();
                AssetDatabase.CreateAsset(layout, LayoutPath);
            }
            var source = LoadingManager.LoadlLevel(number, "Levels/Level_");
            var copy = Playground.Clone(source);
            foreach (var field in copy.fields)
                for (var r = 0; r < field.maxRows; r++)
                    for (var c = 0; c < field.maxCols; c++)
                        {
                            var cell = field.levelSquares[r * field.maxCols + c];
                            cell.position = new Vector2Int(c, r);
                            // casa tomada por bloqueador (caixa, pedra, cofre...) não guarda peça
                            if (cell.item != null && SquareUtils.OccupiesCell(cell)) cell.item = null;
                        }
            copy.currentSublevelIndex = 0;
            layout.levelData = copy;
            layout.baseLevel = number;
            layout.moves = Mathf.Max(1, copy.limit);
            layout.noEnd = false;
            layout.useLevelTargets = true;
            Level = number;
            EditorPrefs.SetInt(LastLevelKey, number);
            Dirty = false;
            Store(layout);
            return layout;
        }

        /// Uma ferramenta regravou fases da campanha por fora: se a fase aberta é uma delas, a cópia de trabalho ficou
        /// velha. Recarrega, senão o painel de objetivos regrava a contagem pelo tabuleiro antigo.
        internal static void CampaignChanged(System.Collections.Generic.IEnumerable<int> levels)
        {
            if (IsTest || !levels.Contains(Level)) return;
            LoadLevel(Level);
            foreach (var window in Resources.FindObjectsOfTypeAll<LevelStudioWindow>()) window.Repaint();
        }

        /// Fase de teste. Em branco (8x8) na primeira vez ou com reset; com copyFrom, começa igual à fase da campanha.
        static PlaygroundLayout LoadTest(int copyFrom, bool reset)
        {
            Level = 0;
            var layout = AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(TestPath);
            var ready = layout != null && layout.levelData != null && layout.levelData.fields != null && layout.levelData.fields.Count > 0;
            if (ready && copyFrom <= 0 && !reset) return layout;
            if (layout == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(TestPath));
                layout = CreateInstance<PlaygroundLayout>();
                AssetDatabase.CreateAsset(layout, TestPath);
            }
            var blank = copyFrom <= 0;
            var from = !blank && File.Exists(LevelsFolder + "Level_" + copyFrom + ".asset") ? copyFrom : 1;
            var copy = Playground.Clone(LoadingManager.LoadlLevel(from, "Levels/Level_"));
            if (blank && copy.fields.Count > 1) copy.fields.RemoveRange(1, copy.fields.Count - 1);
            foreach (var field in copy.fields)
            {
                for (var r = 0; r < field.maxRows; r++)
                    for (var c = 0; c < field.maxCols; c++)
                        field.levelSquares[r * field.maxCols + c].position = new Vector2Int(c, r);
                if (!blank) continue;
                PlaygroundWindow.Resize(field, 8, 8, false);
                for (var r = 0; r < field.maxRows; r++)
                    for (var c = 0; c < field.maxCols; c++)
                    {
                        PlaygroundWindow.Paint(field, c, r, Kind.Casa, SquareTypes.EmptySquare, ItemsTypes.NONE, 0);
                        var cell = PlaygroundWindow.At(field, c, r);
                        cell.item = null;
                        cell.startWithoutItem = false;
                    }
            }
            copy.currentSublevelIndex = 0;
            layout.levelData = copy;
            layout.baseLevel = from;
            layout.moves = blank ? 30 : Mathf.Max(1, copy.limit);
            layout.noEnd = true;
            layout.useLevelTargets = false;
            Store(layout);
            AssetDatabase.SaveAssetIfDirty(layout);
            return layout;
        }

        static PlaygroundLayout CurrentLayout()
        {
            var layout = Layout;
            var ready = layout != null && layout.levelData != null && layout.levelData.fields != null &&
                        layout.levelData.fields.Count > 0 && (IsTest || (layout.baseLevel == Level && layout.useLevelTargets));
            if (!ready) return LoadLevel(Level);
            // fase de teste guardada por uma versão anterior: acerta uma vez (direção de queda, entradas, grama dupla)
            if (IsTest && !testChecked) { testChecked = true; Store(layout); }
            return layout;
        }

        static bool testChecked;

        static void Store(PlaygroundLayout layout)
        {
            foreach (var field in layout.levelData.fields)
            {
                // casa tomada por bloqueador (caixa, pedra, cofre...) não guarda peça
                foreach (var cell in field.levelSquares)
                    if (cell != null && cell.item != null && SquareUtils.OccupiesCell(cell)) cell.item = null;
            }
            // O que o editor original garante ao salvar: toda casa tem direção de queda e, com a queda para baixo, a
            // linha de cima inteira é entrada de peças. Casas criadas ao aumentar o tabuleiro vinham sem os dois, e aí
            // o jogo empilhava peças e movia errado.
            foreach (var field in layout.levelData.fields)
            {
                var inside = new System.Collections.Generic.List<SquareBlocks>();
                for (var r = 0; r < field.maxRows; r++)
                    for (var c = 0; c < field.maxCols; c++)
                    {
                        var cell = field.levelSquares[r * field.maxCols + c];
                        if (cell == null) continue;
                        if (cell.direction == Vector2.zero) cell.direction = Vector2.down;
                        inside.Add(cell);
                    }
                if (inside.All(c => c.direction == Vector2.down))
                {
                    if (IsTest)
                    {
                        // Fase de teste: as entradas são recalculadas a cada mudança. Entra peça por toda casa que não
                        // tem de onde receber: a de cima de cada coluna e a que fica logo abaixo de um buraco (a peça
                        // não atravessa buraco; sem entrada ali a casa ficava vazia para sempre).
                        for (var r = 0; r < field.maxRows; r++)
                            for (var c = 0; c < field.maxCols; c++)
                            {
                                var cell = field.levelSquares[r * field.maxCols + c];
                                if (cell == null) continue;
                                var hole = PlaygroundWindow.IsHole(cell);
                                var open = r == 0 || PlaygroundWindow.IsHole(field.levelSquares[(r - 1) * field.maxCols + c]);
                                cell.enterSquare = !hole && open && cell.teleportCoordinatesLinkedBack == Vector2Int.one * -1;
                            }
                    }
                    else if (!inside.Any(c => c.enterSquare))
                    {
                        // Fase da campanha: como o editor original, só cria as entradas (linha de cima) se não houver nenhuma.
                        for (var c = 0; c < field.maxCols; c++)
                        {
                            var top = field.levelSquares[c];
                            if (top != null && top.teleportCoordinatesLinkedBack == Vector2Int.one * -1) top.enterSquare = true;
                        }
                    }
                }
                // a grama é sempre de duas camadas (a escura por cima da clara)
                var grassLayers = SquareUtils.GetLayersCount(SquareTypes.SugarSquare);
                foreach (var cell in inside)
                {
                    var index = cell.blocks.FindIndex(b => b.squareType == SquareTypes.SugarSquare);
                    if (index < 0) continue;
                    while (cell.blocks.Count(b => b.squareType == SquareTypes.SugarSquare) < grassLayers)
                        cell.blocks.Insert(index + 1, new SquareTypeLayer
                            { squareType = SquareTypes.SugarSquare, originalPos = cell.position, size = Vector2Int.one });
                }
            }
            foreach (var field in layout.levelData.fields)
                field.layers =Mathf.Max(1, field.levelSquares.Where(c => c != null).Select(c => c.blocks.Count).DefaultIfEmpty(1).Max());
            EditorUtility.SetDirty(layout);
        }

        /// Grava a área de trabalho na fase da campanha, depois de copiar a fase antiga para Backups/.
        static void SaveToCampaign(PlaygroundLayout layout)
        {
            if (IsTest)
            {
                Store(layout);
                AssetDatabase.SaveAssetIfDirty(layout);
                return;
            }
            var number = layout.baseLevel;
            var file = LevelsFolder + "Level_" + number + ".asset";
            if (!File.Exists(file)) { notice = "Fase " + number + " não existe na campanha."; return; }
            var folder = "Backups/editor-fases-" + DateTime.Now.ToString("yyyy-MM-dd");
            Directory.CreateDirectory(folder);
            File.Copy(file, folder + "/Level_" + number + "_" + DateTime.Now.ToString("HHmmss") + ".asset", true);

            Store(layout);
            var data = Playground.Clone(layout.levelData);
            data.levelNum = number;
            data.limit = layout.moves;
            var palette = ColorBlockerPalette.Ensure(data);
            if (palette != null) layout.levelData.pieceColors = data.pieceColors.ToList();
            layout.levelData.colorLimit = data.colorLimit;
            ScriptableLevelManager.SaveLevel(LevelsFolder, number, data);
            StoneFloorTools.SyncGoal(AssetDatabase.LoadAssetAtPath<TargetLevel>(TargetsFolder + "TargetLevel" + number + ".asset"), StoneFloorTools.HasBush(data));
            BookBlockerTools.SyncGoal(AssetDatabase.LoadAssetAtPath<TargetLevel>(TargetsFolder + "TargetLevel" + number + ".asset"), number);
            AssetDatabase.SaveAssetIfDirty(layout);
            Dirty = false;
            notice = "Fase " + number + " salva (cópia da antiga em " + folder + ")." + (palette != null ? " " + palette : "");
        }

        /// Pergunta o que fazer com mudanças não salvas. Devolve false se o usuário cancelou.
        static bool ConfirmLeave(PlaygroundLayout layout)
        {
            if (!Dirty || layout == null) return true;
            var answer = EditorUtility.DisplayDialogComplex("Editor de fases",
                "A fase " + layout.baseLevel + " tem mudanças que não foram salvas.", "Salvar", "Cancelar", "Descartar");
            if (answer == 1) return false;
            if (answer == 0) SaveToCampaign(layout);
            return true;
        }

        void GoTo(int number)
        {
            number = Mathf.Max(0, number);
            if (number == Level && Layout != null) return;
            if (IsTest && Layout != null) AssetDatabase.SaveAssetIfDirty(Layout);
            if (!LevelExists(number)) { ShowNotification(new GUIContent("Fase " + number + " não existe.")); return; }
            if (!ConfirmLeave(Layout)) return;
            LoadLevel(number);
            subLevel = 0;
            RequestRebuild(true);
            GUIUtility.ExitGUI();
        }

        // ------------------------------------------------------------------ pintura

        static FieldData Field(PlaygroundLayout layout, int index) =>
            layout.levelData.fields[Mathf.Clamp(index, 0, layout.levelData.fields.Count - 1)];

        static void PaintCell(PlaygroundLayout layout, FieldData field, int col, int row)
        {
            if (!PlaygroundWindow.Inside(field, col, row)) return;
            Undo.RecordObject(layout, "Editor de fases: pintar");
            // buraco ou casa limpa em cima de um portal desfaz o par
            if (kind == Kind.Buraco || kind == Kind.Casa) Unlink(field, col, row);
            var message = kind == Kind.Portal ? PortalClick(field, col, row)
                : kind == Kind.Bloqueador && blocker == BambooLayer.BlockType ? PaintBambooRow(field, row)
                : PlaygroundWindow.Paint(field, col, row, kind, blocker, powerUp, color);
            if (!string.IsNullOrEmpty(message)) notice = message;
            Store(layout);
            Dirty = true;
            RequestRebuild(false);
        }

        // O bambu é sempre a linha inteira (a máquina fica na última coluna): um clique põe ou tira a fileira toda.
        static string PaintBambooRow(FieldData field, int row)
        {
            var type = BambooLayer.BlockType;
            bool Has(int c) => PlaygroundWindow.At(field, c, row).blocks.Any(b => b.squareType == type);
            for (var c = 0; c < field.maxCols; c++)
                if (PlaygroundWindow.IsHole(PlaygroundWindow.At(field, c, row))) return "O bambu ocupa a linha inteira: esta linha tem buraco.";
            var full = Enumerable.Range(0, field.maxCols).All(Has);
            string error = null;
            for (var c = 0; c < field.maxCols && error == null; c++)
                if (full || !Has(c)) error = PlaygroundWindow.Paint(field, c, row, Kind.Bloqueador, type, ItemsTypes.NONE, 0);
            return error;
        }

        // ---- portais: o par é guardado do jeito do motor (a entrada aponta a saída, e a saída aponta de volta)

        static readonly Vector2Int None = new Vector2Int(-1, -1);
        static Vector2Int portalFrom = new Vector2Int(-1, -1);

        static string PortalClick(FieldData field, int col, int row)
        {
            var cell = PlaygroundWindow.At(field, col, row);
            if (PlaygroundWindow.IsHole(cell)) return "Portal precisa de uma casa (não de um buraco).";
            cell.position = new Vector2Int(col, row);
            if (portalFrom == None)
            {
                if (cell.teleportCoordinatesLinked != None || cell.teleportCoordinatesLinkedBack != None) { Unlink(field, col, row); return "Portal removido."; }
                portalFrom = cell.position;
                return "Entrada marcada. Agora clique na casa de saída.";
            }
            var from = PlaygroundWindow.Inside(field, portalFrom.x, portalFrom.y) ? PlaygroundWindow.At(field, portalFrom.x, portalFrom.y) : null;
            portalFrom = None;
            if (from == null || from == cell || PlaygroundWindow.IsHole(from)) return "Entrada cancelada.";
            if (cell.teleportCoordinatesLinkedBack != None) return "Essa casa já é saída de outro portal.";
            from.isEnterTeleport = true;
            from.teleportCoordinatesLinked = cell.position;
            cell.teleportCoordinatesLinkedBack = from.position;
            cell.enterSquare = false;      // a saída recebe pelo portal, não gera peça
            return "Portal criado.";
        }

        // Desfaz os pares em que a casa participa (como entrada ou como saída).
        static void Unlink(FieldData field, int col, int row)
        {
            var cell = PlaygroundWindow.At(field, col, row);
            var back = cell.teleportCoordinatesLinkedBack;
            var to = cell.teleportCoordinatesLinked;
            if (back != None && PlaygroundWindow.Inside(field, back.x, back.y)) Break(field, PlaygroundWindow.At(field, back.x, back.y), cell);
            if (to != None && PlaygroundWindow.Inside(field, to.x, to.y)) Break(field, cell, PlaygroundWindow.At(field, to.x, to.y));
        }

        static void Break(FieldData field, SquareBlocks from, SquareBlocks to)
        {
            from.isEnterTeleport = false;
            from.teleportCoordinatesLinked = None;
            to.teleportCoordinatesLinkedBack = None;
            // sem o portal, a casa volta a gerar peça se está no topo ou logo abaixo de um buraco
            var p = to.position;
            to.enterSquare = p.y == 0 || (PlaygroundWindow.Inside(field, p.x, p.y - 1) && PlaygroundWindow.IsHole(PlaygroundWindow.At(field, p.x, p.y - 1)));
        }

        static void DrawPortals(FieldData field, Rect area, float cellPixels)
        {
            Texture2D entry = PortalArt.Texture(true), exit = PortalArt.Texture(false);
            if (entry == null || exit == null) return;
            var number = 0;
            for (var r = 0; r < field.maxRows; r++)
                for (var c = 0; c < field.maxCols; c++)
                {
                    var cell = PlaygroundWindow.At(field, c, r);
                    var to = cell.teleportCoordinatesLinked;
                    if (to == None) continue;
                    number++;
                    float wide = cellPixels * 0.96f;
                    var a = new Rect(area.x + c * cellPixels + (cellPixels - wide) * 0.5f, area.y + (r + 1) * cellPixels - wide * entry.height / entry.width * 0.7f, wide, wide * entry.height / entry.width);
                    var b = new Rect(area.x + to.x * cellPixels + (cellPixels - wide) * 0.5f, area.y + to.y * cellPixels - wide * exit.height / exit.width * 0.3f, wide, wide * exit.height / exit.width);
                    GUI.DrawTexture(a, entry, ScaleMode.StretchToFill);
                    GUI.DrawTexture(b, exit, ScaleMode.StretchToFill);
                    GUI.Label(a, number.ToString(), CellLabel);
                    GUI.Label(b, number.ToString(), CellLabel);
                }
            if (kind == Kind.Portal && portalFrom != None)
                EditorGUI.DrawRect(new Rect(area.x + portalFrom.x * cellPixels, area.y + portalFrom.y * cellPixels, cellPixels, cellPixels), new Color(0.78f, 0.32f, 1f, 0.35f));
        }

        // Clique no tabuleiro de verdade (janela Game), em modo edição.
        static void OnCellPaintedInGame(int col, int row, bool dragging)
        {
            if (!InGame || !LevelStudio.Editing) return;
            // bloqueador e borracha só no clique (arrastar empilharia e tiraria camadas sem querer)
            if (dragging && (kind == Kind.Bloqueador || kind == Kind.Borracha || kind == Kind.Portal)) return;
            var layout = Layout;
            if (layout == null) return;
            // O jogo mostra o primeiro subnível; é ele que o clique pinta.
            PaintCell(layout, Field(layout, 0), col, row);
            foreach (var window in Resources.FindObjectsOfTypeAll<LevelStudioWindow>()) window.Repaint();
        }

        static void OnUndo()
        {
            if (Layout == null) return;
            Dirty = true;
            RequestRebuild(false);
            foreach (var window in Resources.FindObjectsOfTypeAll<LevelStudioWindow>()) window.Repaint();
        }

        // ------------------------------------------------------------------ tabuleiro do jogo

        /// Pede para o tabuleiro do jogo se refazer com a fase editada (junta várias pinturas seguidas numa só).
        static void RequestRebuild(bool immediate)
        {
            if (!InGame) return;
            rebuildPending = true;
            rebuildAt = EditorApplication.timeSinceStartup + (immediate ? 0.0 : 0.6);
        }

        static void Tick()
        {
            if (!rebuildPending || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < rebuildAt) return;
            // enquanto o botão do mouse está apertado no jogo, espera o fim do arrasto
            if (Input.GetMouseButton(0)) return;
            rebuildPending = false;
            RebuildNow();
        }

        static void RebuildNow()
        {
            var level = LevelManager.THIS;
            if (level == null || !InGame) return;
            // Fora do estado de jogo (vitória, derrota, janelas abertas) só a recarga da cena limpa tudo.
            // Sempre pela recarga da cena, que é o carregamento normal do jogo. A atualização rápida (refazer o tabuleiro
            // no lugar) deixava duas peças na mesma casa e o movimento errado.
            ReloadScene();
        }

        static void ReloadScene()
        {
            SessionState.SetBool(Playground.StartKey, true);
            Playground.tool = Playground.Tool.Jogar;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        static void EnterGame(PlaygroundLayout layout)
        {
            Store(layout);
            AssetDatabase.SaveAssetIfDirty(layout);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Playground.OverrideLayoutKey, ActivePath);
            SessionState.SetBool(Playground.EnabledKey, true);
            SessionState.SetBool(Playground.StartKey, true);
            SessionState.SetBool(LevelStudio.EnabledKey, true);
            // Entra jogando, pelo carregamento normal do jogo. Pintar dentro do jogo só se a pessoa pedir ("voltar a editar").
            LevelStudio.Editing = false;
            Playground.tool = Playground.Tool.Jogar;
            if (SceneManager.GetActiveScene().path != GameScene) EditorSceneManager.OpenScene(GameScene);
            EditorApplication.isPlaying = true;
        }

        static void SetEditing(bool editing)
        {
            LevelStudio.Editing = editing;
            // Ao soltar a partida ou voltar à edição o tabuleiro recomeça da fase editada.
            RequestRebuild(true);
        }

        // ------------------------------------------------------------------ interface

        void OnInspectorUpdate() { if (EditorApplication.isPlaying || !string.IsNullOrEmpty(notice)) Repaint(); }

        void OnGUI()
        {
            if (!string.IsNullOrEmpty(notice)) { ShowNotification(new GUIContent(notice)); notice = null; }
            var layout = CurrentLayout();
            if (layout == null)
            {
                EditorGUILayout.HelpBox("A fase " + Level + " não existe na campanha.", MessageType.Warning);
                if (GUILayout.Button("Ir para a fase 1", GUILayout.Width(160))) { Level = 1; }
                return;
            }
            subLevel = Mathf.Clamp(subLevel, 0, layout.levelData.fields.Count - 1);
            var field = Field(layout, subLevel);
            var sprites = PlaygroundWindow.PieceSprites(layout.baseLevel);

            DrawTopBar(layout);
            EditorGUILayout.BeginHorizontal();
            DrawPalette(layout, sprites);
            DrawBoard(layout, field);
            DrawPanel(layout, field, sprites);
            EditorGUILayout.EndHorizontal();
        }

        void DrawTopBar(PlaygroundLayout layout)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar, GUILayout.Height(30));
            if (GUILayout.Button("◀", EditorStyles.toolbarButton, GUILayout.Width(28))) GoTo(Level - 1);
            GUILayout.Label("Fase", GUILayout.Width(32));
            var typed = EditorGUILayout.DelayedIntField(Level, GUILayout.Width(52));
            if (typed != Level) GoTo(typed);
            if (GUILayout.Button("▶", EditorStyles.toolbarButton, GUILayout.Width(28))) GoTo(Level + 1);
            GUILayout.Space(6);
            var wantTest = GUILayout.Toggle(IsTest, new GUIContent("Fase de teste", "Área livre para testar. Nada daqui vai para a campanha."), EditorStyles.toolbarButton, GUILayout.Width(96));
            if (wantTest != IsTest) GoTo(wantTest ? 0 : Mathf.Max(1, EditorPrefs.GetInt(LastLevelKey, 1)));
            if (layout.levelData.fields.Count > 1)
            {
                GUILayout.Space(8);
                GUILayout.Label("Subnível", GUILayout.Width(56));
                subLevel = EditorGUILayout.IntPopup(subLevel, Enumerable.Range(1, layout.levelData.fields.Count).Select(i => i.ToString()).ToArray(),
                    Enumerable.Range(0, layout.levelData.fields.Count).ToArray(), EditorStyles.toolbarPopup, GUILayout.Width(44));
            }
            GUILayout.Space(10);
            if (IsTest)
            {
                if (GUILayout.Button("Limpar tudo", EditorStyles.toolbarButton, GUILayout.Width(84)) &&
                    EditorUtility.DisplayDialog("Editor de fases", "Apagar a fase de teste e começar de um tabuleiro 8x8 vazio?", "Limpar", "Cancelar"))
                {
                    LoadTest(0, true);
                    subLevel = 0; newCols = 0;
                    RequestRebuild(true);
                    GUIUtility.ExitGUI();
                }
            }
            else using (new EditorGUI.DisabledScope(!Dirty))
            {
                if (GUILayout.Button(Dirty ? "Salvar *" : "Salvo", EditorStyles.toolbarButton, GUILayout.Width(70))) SaveToCampaign(layout);
                if (GUILayout.Button("Descartar", EditorStyles.toolbarButton, GUILayout.Width(74)) &&
                    EditorUtility.DisplayDialog("Editor de fases", "Descartar as mudanças e recarregar a fase " + Level + " da campanha?", "Descartar", "Cancelar"))
                {
                    LoadLevel(Level);
                    RequestRebuild(true);
                    GUIUtility.ExitGUI();
                }
            }
            if (GUILayout.Button("Desfazer", EditorStyles.toolbarButton, GUILayout.Width(66))) Undo.PerformUndo();
            if (GUILayout.Button("Refazer", EditorStyles.toolbarButton, GUILayout.Width(60))) Undo.PerformRedo();
            GUILayout.FlexibleSpace();

            if (!EditorApplication.isPlaying)
            {
                if (GUILayout.Button("Abrir no jogo", EditorStyles.toolbarButton, GUILayout.Width(110))) { EnterGame(layout); GUIUtility.ExitGUI(); }
            }
            else if (!InGame)
            {
                GUILayout.Label("O Play atual não é do editor de fases.", EditorStyles.miniLabel);
                if (GUILayout.Button("Parar o Play", EditorStyles.toolbarButton, GUILayout.Width(90))) EditorApplication.isPlaying = false;
            }
            else
            {
                if (GUILayout.Button("Recarregar", EditorStyles.toolbarButton, GUILayout.Width(80))) ReloadScene();
                if (GUILayout.Button("Sair do jogo", EditorStyles.toolbarButton, GUILayout.Width(86))) EditorApplication.isPlaying = false;
            }
            EditorGUILayout.EndHorizontal();
        }

        // ---- esquerda: paleta em duas colunas, com os bloqueadores separados por mecânica

        static readonly (string title, SquareTypes[] types)[] BlockGroups =
        {
            ("Em camadas", new[] { SquareTypes.SolidBlock, BushLayer.BlockType, VaseLayer.BlockType }),
            ("Só power-up", new[] { RuneLayer.BlockType }),
            ("Coluna", new[] { BambooLayer.BlockType }),
            ("Gerador", new[] { HiveLayer.BlockType }),
            ("Armário de poções (2×2, pela cor)", new[] { PotionShelfLayer.TypeOf(0), PotionShelfLayer.TypeOf(1), PotionShelfLayer.TypeOf(2), PotionShelfLayer.TypeOf(3), PotionShelfLayer.TypeOf(4) }),
            ("Caixote colorido (pela cor)", new[] { ColorCrateLayer.TypeOf(0), ColorCrateLayer.TypeOf(1), ColorCrateLayer.TypeOf(2), ColorCrateLayer.TypeOf(3), ColorCrateLayer.TypeOf(4) }),
            ("Cobrem a peça", new[] { FoliageLayer.BlockType, MossLayer.BlockType }),
        };

        // Nome curto para o botão (o nome completo fica na dica ao passar o mouse): com texto longo o ícone some.
        static string ShortName(SquareTypes type)
        {
            string[] colors = { "Rosa", "Amarelo", "Verde", "Azul", "Roxo" };
            for (var i = 0; i < colors.Length; i++)
                if (type == PotionShelfLayer.TypeOf(i) || type == ColorCrateLayer.TypeOf(i)) return colors[i];
            if (type == SquareTypes.SolidBlock) return "Caixa de madeira";
            if (type == SquareTypes.SugarSquare) return "Pedra de chão";
            if (type == SquareTypes.Safe) return "Cofre (2×2)";
            if (type == BushLayer.BlockType) return "Arbusto (2×2)";
            if (type == RuneLayer.BlockType) return "Runa";
            if (type == VaseLayer.BlockType) return "Bússola";
            if (type == BambooLayer.BlockType) return "Bambu";
            if (type == HiveLayer.BlockType) return "Colmeia";
            if (type == FoliageLayer.BlockType) return "Folhagem";
            if (type == MossLayer.BlockType) return "Slime";
            return MagicMailEditorCatalog.BlockLabel(type);
        }

        static bool HasPrefab(SquareTypes type)
        {
            try { return SquareUtils.GetBlockPrefab(type).Any(p => p != null); }
            catch (Exception) { return false; }
        }

        static Texture IconOf(SquareTypes type)
        {
            if (type == SquareTypes.SugarSquare && RoyalAves.Effects.StoneFloorArt.Instance != null) return RoyalAves.Effects.StoneFloorArt.Instance.dark[0].texture;
            try { return PlaygroundWindow.BlockIcon(type); }
            catch (Exception) { return null; }
        }

        static int brushColumn;
        static GUIStyle brushStyle;
        static GUIStyle BrushStyle => brushStyle ?? (brushStyle = new GUIStyle("Button")
            { alignment = TextAnchor.MiddleLeft, imagePosition = ImagePosition.ImageLeft, fixedHeight = 28, fontSize = 11, clipping = TextClipping.Clip });

        static bool Brush(bool on, string label, Texture icon, string tip = null)
        {
            if (brushColumn == 0) EditorGUILayout.BeginHorizontal();
            var now = GUILayout.Toggle(on, new GUIContent(" " + label, icon, tip ?? label), BrushStyle, GUILayout.Height(28), GUILayout.Width(BrushWidth));
            if (++brushColumn == 2) { EditorGUILayout.EndHorizontal(); brushColumn = 0; }
            return now && !on;
        }

        static void Section(string title, bool minor = false)
        {
            if (brushColumn != 0) { EditorGUILayout.EndHorizontal(); brushColumn = 0; }
            if (title == null) return;
            GUILayout.Space(minor ? 2 : 7);
            GUILayout.Label(title, minor ? EditorStyles.miniBoldLabel : EditorStyles.boldLabel);
        }

        void BlockBrush(SquareTypes type)
        {
            if (!HasPrefab(type)) return;
            if (Brush(kind == Kind.Bloqueador && blocker == type, ShortName(type), IconOf(type), MagicMailEditorCatalog.BlockLabel(type))) { kind = Kind.Bloqueador; blocker = type; }
        }

        static string PowerUpLabel(ItemsTypes type) =>
            type == ItemsTypes.HORIZONTAL_STRIPED ? "Line cleaner (linha)" :
            type == ItemsTypes.VERTICAL_STRIPED ? "Line cleaner (coluna)" : MagicMailEditorCatalog.ItemLabel(type);

        void DrawPalette(PlaygroundLayout layout, Sprite[] sprites)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PaletteWidth));
            paletteScroll = EditorGUILayout.BeginScrollView(paletteScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none);
            var iconSize = EditorGUIUtility.GetIconSize();
            EditorGUIUtility.SetIconSize(new Vector2(22f, 22f));

            GUILayout.Label("Chão", EditorStyles.boldLabel);
            if (Brush(kind == Kind.Casa, "Casa (limpa)", null)) kind = Kind.Casa;
            if (Brush(kind == Kind.Buraco, "Buraco", null)) kind = Kind.Buraco;
            BlockBrush(SquareTypes.SugarSquare);
            if (Brush(kind == Kind.Borracha, "Borracha (tira a de cima)", null)) kind = Kind.Borracha;

            Section("Portais");
            if (Brush(kind == Kind.Portal, "Portal", PortalArt.Texture(true), "Portal: 1º clique na entrada, 2º na saída")) { kind = Kind.Portal; portalFrom = None; }
            if (kind == Kind.Portal) GUILayout.Label("1º clique: casa onde a peça entra. 2º: casa onde ela sai. Clicar num portal pronto remove.", EditorStyles.wordWrappedMiniLabel);

            Section("Bloqueadores");
            var grouped = BlockGroups.SelectMany(g => g.types).ToArray();
            foreach (var group in BlockGroups)
            {
                if (!group.types.Any(HasPrefab)) continue;
                Section(group.title, true);
                foreach (var type in group.types) BlockBrush(type);
            }
            var others = PlaygroundWindow.Blockers.Where(t => t != SquareTypes.SugarSquare && !grouped.Contains(t) && HasPrefab(t)).ToArray();
            if (others.Length > 0)
            {
                Section("Outros", true);
                foreach (var type in others) BlockBrush(type);
            }
            Section(null);
            GUILayout.Label("Clicar de novo empilha mais uma camada; no máximo, tira.", EditorStyles.wordWrappedMiniLabel);

            Section("Peças de largada");
            if (Brush(kind == Kind.Aleatoria, "Aleatória", null)) kind = Kind.Aleatoria;
            if (Brush(kind == Kind.SemPeca, "Sem peça", null)) kind = Kind.SemPeca;
            for (var c = 0; c < Mathf.Min(sprites.Length, layout.levelData.colorLimit); c++)
                if (Brush(kind == Kind.Peca && color == c, "Cor " + (c + 1), sprites[c] != null ? sprites[c].texture : null)) { kind = Kind.Peca; color = c; }

            Section("Power-ups");
            foreach (var type in PlaygroundWindow.PowerUps)
                if (Brush(kind == Kind.PowerUp && powerUp == type, PowerUpLabel(type), PowerUpIcon(type, layout.baseLevel))) { kind = Kind.PowerUp; powerUp = type; }
            Section(null);
            EditorGUIUtility.SetIconSize(iconSize);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        // O Playground e o Level Studio compartilham os dois ícones direcionais.
        static Texture PowerUpIcon(ItemsTypes type, int level)
        {
            var sprite = PlaygroundWindow.ItemSprite(type, 0, level);
            return sprite != null ? sprite.texture : null;
        }

        static void DrawItem(Rect rect, ItemsTypes type, int pieceColor, int level)
        {
            var sprite = PlaygroundWindow.ItemSprite(type, pieceColor, level);
            if (type == ItemsTypes.NONE && sprite != null) DrawShadow(rect, sprite);
            PlaygroundWindow.DrawSprite(rect, sprite);
        }

        // Sombra da peça comum, a mesma do jogo (RoyalAves.Effects.PieceShadow).
        static void DrawShadow(Rect rect, Sprite piece)
        {
            var shadow = RoyalAves.Effects.PieceShadow.ShadowOf(piece);
            if (shadow == null || RoyalAves.Effects.PieceShadow.Opacity <= 0f) return;
            // mesmo encaixe do DrawSprite: a peça cabe no retângulo mantendo a proporção
            var aspect = piece.rect.width / Mathf.Max(1f, piece.rect.height);
            var fit = aspect >= 1f ? new Vector2(rect.width, rect.width / aspect) : new Vector2(rect.height * aspect, rect.height);
            var perUnit = fit.y / piece.bounds.size.y;                       // pixels da janela por unidade do mundo
            var size = (Vector2)shadow.bounds.size * perUnit * RoyalAves.Effects.PieceShadow.Scale;
            var offset = RoyalAves.Effects.PieceShadow.Offset * fit.y;
            var centre = rect.center + new Vector2(offset.x, -offset.y);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, RoyalAves.Effects.PieceShadow.Opacity);
            GUI.DrawTexture(new Rect(centre - size * 0.5f, size), shadow.texture, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        // ---- centro: o tabuleiro, centralizado, com as casas e a borda do jogo

        void DrawBoard(PlaygroundLayout layout, FieldData field)
        {
            EditorGUILayout.BeginVertical();
            var hint = !EditorApplication.isPlaying
                ? "Pinte aqui. \"Abrir no jogo\" mostra a fase rodando (animações, musgo vivo, enfeites de tema)."
                : !InGame ? "O Play atual não é do editor de fases."
                                : "Jogando. Pintar aqui recarrega a fase do começo.";
            if (InGame && subLevel > 0) hint += "  A janela Game mostra só o subnível 1.";
            GUILayout.Label(hint, EditorStyles.centeredGreyMiniLabel);

            var space = GUILayoutUtility.GetRect(100f, 100f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            EditorGUILayout.EndVertical();
            var e = Event.current;
            if (e.type == EventType.Layout) return;

            // meia casa de folga em volta para a borda caber
            var cellPixels = Mathf.Floor(Mathf.Clamp(Mathf.Min(space.width / (field.maxCols + 1.2f), space.height / (field.maxRows + 1.2f)), 20f, 128f));
            var size = new Vector2(field.maxCols, field.maxRows) * cellPixels;
            var area = new Rect(Mathf.Round(space.center.x - size.x * 0.5f), Mathf.Round(space.center.y - size.y * 0.5f), size.x, size.y);

            if (e.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(space, new Color(0.17f, 0.15f, 0.21f));
                var kit = RoyalPostmanGameplayKit.Load();
                for (var r = 0; r < field.maxRows; r++)
                    for (var c = 0; c < field.maxCols; c++)
                        DrawFloor(field, c, r, new Rect(area.x + c * cellPixels, area.y + r * cellPixels, cellPixels, cellPixels), kit);
                // cunhas dos cantos internos da moldura: são piso, ficam embaixo das peças e do slime
                if (kit != null && kit.HasBorder) DrawBorder(field, area.position, cellPixels, kit, true);
                BoardBlockerArt.Begin(field);
                for (var r = 0; r < field.maxRows; r++)
                    for (var c = 0; c < field.maxCols; c++)
                        DrawCell(layout, field, c, r, new Rect(area.x + c * cellPixels, area.y + r * cellPixels, cellPixels, cellPixels), cellPixels);
                DrawSlime(field, area, cellPixels);
                BoardBlockerArt.DrawHidden(field, area, cellPixels);
                DrawPortals(field, area, cellPixels);
                if (kit != null && kit.HasBorder) DrawBorder(field, area.position, cellPixels, kit, false);
            }
            var editable = true;
            if (editable && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && area.Contains(e.mousePosition))
            {
                var c = Mathf.FloorToInt((e.mousePosition.x - area.x) / cellPixels);
                var r = Mathf.FloorToInt((e.mousePosition.y - area.y) / cellPixels);
                if (e.type == EventType.MouseDown) lastPainted = new Vector2Int(-1, -1);
                var here = new Vector2Int(c, r);
                var dragPaints = kind != Kind.Bloqueador && kind != Kind.Borracha && kind != Kind.Portal;
                if (PlaygroundWindow.Inside(field, c, r) && here != lastPainted && (e.type == EventType.MouseDown || dragPaints))
                {
                    PaintCell(layout, field, c, r);
                    lastPainted = here;
                    Repaint();
                }
                e.Use();
            }
        }

        static void SpriteAt(Rect rect, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            var tex = sprite.texture; var r = sprite.rect;
            GUI.DrawTextureWithTexCoords(rect, tex, new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height));
        }

        static Color UnderColor(RoyalPostmanGameplayKit kit) =>
            kit != null && kit.squareUnder != null ? (Color)BoardCellVisual.UnderFill(kit.squareUnder) : new Color(0.57f, 0.45f, 0.7f);

        // Casa como no jogo: fundo do kit e, por cima, a casa clara ou escura em xadrez.
        static void DrawFloor(FieldData field, int c, int r, Rect rect, RoyalPostmanGameplayKit kit)
        {
            if (PlaygroundWindow.IsHole(PlaygroundWindow.At(field, c, r))) return;
            EditorGUI.DrawRect(rect, UnderColor(kit));
            if (kit == null || kit.squareLight == null || kit.squareDark == null)
            {
                if ((c + r) % 2 == 1) EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.08f));
                return;
            }
            var inset = rect.width * (1f - kit.tileFill) * 0.5f;
            SpriteAt(new Rect(rect.x + inset, rect.y + inset, rect.width - inset * 2f, rect.height - inset * 2f), ((c + r) & 1) == 1 ? kit.squareDark : kit.squareLight);
        }

        static void DrawCell(PlaygroundLayout layout, FieldData field, int c, int r, Rect rect, float cellPixels)
        {
            var cell = PlaygroundWindow.At(field, c, r);
            if (PlaygroundWindow.IsHole(cell)) return;
            SquareTypes top = SquareTypes.EmptySquare;
            foreach (var layer in cell.blocks)
            {
                if (layer.squareType == SquareTypes.EmptySquare || layer.squareType == SquareTypes.NONE) continue;
                top = layer.squareType;
                if (layer.anotherSquare) continue;
                if (layer.squareType == MossLayer.BlockType) continue;   // slime: desenhado depois, como massa só (DrawSlime)
                // os bloqueadores novos saem com as medidas do jogo (tamanho, bloco 2x2, fileira de bambu com a máquina)
                if (BoardBlockerArt.Draw(field, c, r, cell, layer, rect, cellPixels)) continue;
                var icon = IconOf(layer.squareType);
                if (icon == null) continue;
                var size = new Vector2(Mathf.Max(1, layer.size.x), Mathf.Max(1, layer.size.y)) * cellPixels;
                if (layer.squareType == SquareTypes.SolidBlock)
                {
                    // fases com livro no lugar do caixote
                    var book = cell.blocks.Count(b => b.squareType == SquareTypes.SolidBlock) == 1 ? RoyalAves.Effects.BookBlockerArt.For(layout.levelData) : null;
                    if (book != null)
                    {
                        var place = new Rect(rect.position + size * 0.025f, size * 0.95f);
                        DrawShadow(place, book);
                        GUI.DrawTexture(place, book.texture, ScaleMode.ScaleToFit);
                        continue;
                    }
                    var crate = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RoyalAves/Art/Obstacles/CrateV2/caixote_2_inteiro.png");
                    if (crate != null) DrawShadow(new Rect(rect.position, size), crate);
                }
                if (layer.squareType == SquareTypes.SugarSquare)
                {
                    var stone = RoyalAves.Effects.StoneFloorArt.Instance;
                    if (stone != null && !StoneFloorTools.HasBush(layout.levelData))
                    {
                        // pedra de chão: a laje cheia na casa, a escura por cima (como no jogo)
                        var slabs = cell.blocks.Count(b => b.squareType == SquareTypes.SugarSquare) >= 2 ? stone.dark : stone.light;
                        EditorGUI.DrawRect(new Rect(rect.position, size), new Color(0.13f, 0.13f, 0.22f, 0.55f));
                        GUI.DrawTexture(new Rect(rect.position, size), slabs[RoyalAves.Effects.StoneFloorArt.Variant(layout.levelData.levelNum, c, r)].texture, ScaleMode.StretchToFill);
                        continue;
                    }
                    icon = PlaygroundWindow.BlockIcon(layer.squareType);
                    // fase com arbusto continua com grama: como no jogo, o miolo da arte tem o tamanho da casa e as pontas das folhas passam para as vizinhas
                    var grow = size * (0.5f / 0.88f - 0.5f);
                    // com as duas camadas, quem aparece é a escura (a de cima)
                    Texture grass = icon;
                    if (cell.blocks.Count(b => b.squareType == SquareTypes.SugarSquare) >= 2)
                    {
                        var dark = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RoyalAves/Art/Obstacles/grass.png");
                        if (dark != null) grass = dark;
                    }
                    GUI.DrawTexture(new Rect(rect.position - grow, size + grow * 2f), grass, ScaleMode.StretchToFill);
                    continue;
                }
                GUI.DrawTexture(new Rect(rect.position, size), icon, ScaleMode.ScaleToFit);
            }
            // bloqueador que toma a casa (caixa, pedra, cofre...) nunca tem peça; cobertura opaca esconde a que tem
            var taken = SquareUtils.OccupiesCell(cell);
            var hidden = top == MossLayer.BlockType || top == FoliageLayer.BlockType;
            var pad = cellPixels * 0.09f;
            var inner = new Rect(rect.x + pad, rect.y + pad, rect.width - pad * 2f, rect.height - pad * 2f);
            if (!taken && !hidden)
            {
                if (cell.startWithoutItem) GUI.Label(rect, "∅", CellLabel);
                else if (cell.item != null) DrawItem(inner, cell.item.ItemType, cell.item.Color, layout.baseLevel);
                else GUI.Label(rect, "?", CellLabel);
            }
            var stack = cell.blocks.Count(b => b.squareType != SquareTypes.EmptySquare && b.squareType != SquareTypes.NONE && !b.anotherSquare);
            if (stack > 1) GUI.Label(new Rect(rect.x + 3, rect.y + 2, 30, 14), "x" + stack, EditorStyles.whiteMiniLabel);
        }

        // ---- slime: a mesma massa contínua do jogo (máscara e shader do SlimeOverlay), refeita só quando as casas mudam.
        static Texture2D slimeMask;
        static Material slimeMaterial;
        static string slimeKey;

        static void DrawSlime(FieldData field, Rect area, float cellPixels)
        {
            int cols = field.maxCols + 2, rows = field.maxRows + 2;
            var occupied = new bool[cols, rows];
            var key = new System.Text.StringBuilder(cols + "x" + rows + ":");
            var any = false;
            for (var r = 0; r < field.maxRows; r++)
                for (var c = 0; c < field.maxCols; c++)
                {
                    var cell = PlaygroundWindow.At(field, c, r);
                    var slime = !PlaygroundWindow.IsHole(cell) && cell.blocks.Any(b => b.squareType == MossLayer.BlockType);
                    // as linhas da fase crescem para baixo; a máscara tem y para cima
                    occupied[c + 1, field.maxRows - r] = slime;
                    key.Append(slime ? '1' : '0');
                    any |= slime;
                }
            if (!any) return;
            if (slimeMaterial == null) slimeMaterial = RoyalAves.Effects.SlimeOverlay.NewMaterial();
            if (slimeMaterial == null) return;
            var origin = new Vector2(0f, -(field.maxRows - 1));
            if (slimeMask == null || slimeKey != key.ToString())
            {
                slimeMask = RoyalAves.Effects.SlimeOverlay.BuildMask(occupied, RoyalAves.Effects.SlimeOverlay.PixelsPerCell, slimeMask, origin);
                slimeKey = key.ToString();
            }
            slimeMaterial.SetTexture("_Mask", slimeMask);
            slimeMaterial.SetVector("_Grid", new Vector4(cols, rows, origin.x, origin.y));
            EditorGUI.DrawPreviewTexture(new Rect(area.x - cellPixels, area.y - cellPixels, cols * cellPixels, rows * cellPixels), slimeMask, slimeMaterial, ScaleMode.StretchToFill);
        }

        static GUIStyle cellLabel;
        static GUIStyle CellLabel => cellLabel ?? (cellLabel = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 16, normal = { textColor = new Color(1f, 1f, 1f, 0.45f) } });

        // ---- borda: mesma montagem do jogo (BoardBorderRenderer.EmitSpriteBorder), desenhada na janela.
        // Contas em casas, com y para cima como no jogo; só a conversão final vira pixel da janela.

        static readonly System.Collections.Generic.Dictionary<float, Texture2D> cornerFills = new System.Collections.Generic.Dictionary<float, Texture2D>();

        static void DrawBorder(FieldData field, Vector2 origin, float cellPixels, RoyalPostmanGameplayKit kit, bool fillsOnly)
        {
            bool Active(int r, int c) => r >= 0 && r < field.maxRows && c >= 0 && c < field.maxCols && !PlaygroundWindow.IsHole(PlaygroundWindow.At(field, c, r));
            var outgoing = new System.Collections.Generic.Dictionary<Vector2Int, System.Collections.Generic.List<Vector2Int>>();
            void AddEdge(Vector2Int from, Vector2Int to)
            {
                if (!outgoing.TryGetValue(from, out var list)) outgoing[from] = list = new System.Collections.Generic.List<Vector2Int>();
                list.Add(to);
            }
            for (var r = 0; r < field.maxRows; r++)
                for (var c = 0; c < field.maxCols; c++)
                {
                    if (!Active(r, c)) continue;
                    if (!Active(r - 1, c)) AddEdge(new Vector2Int(c, r), new Vector2Int(c + 1, r));
                    if (!Active(r, c + 1)) AddEdge(new Vector2Int(c + 1, r), new Vector2Int(c + 1, r + 1));
                    if (!Active(r + 1, c)) AddEdge(new Vector2Int(c + 1, r + 1), new Vector2Int(c, r + 1));
                    if (!Active(r, c - 1)) AddEdge(new Vector2Int(c, r + 1), new Vector2Int(c, r));
                }
            var used = new System.Collections.Generic.HashSet<(Vector2Int, Vector2Int)>();
            foreach (var from in outgoing.Keys.ToList())
                foreach (var to in outgoing[from].ToList())
                {
                    if (used.Contains((from, to))) continue;
                    var verts = new System.Collections.Generic.List<Vector2Int> { from, to };
                    used.Add((from, to));
                    var current = to;
                    var guard = 0;
                    while (current != from && guard++ < 10000)
                    {
                        if (!outgoing.TryGetValue(current, out var options)) break;
                        var next = options.Where(o => !used.Contains((current, o))).Cast<Vector2Int?>().FirstOrDefault();
                        if (next == null) break;
                        used.Add((current, next.Value));
                        verts.Add(next.Value);
                        current = next.Value;
                    }
                    if (verts[verts.Count - 1] == verts[0] && verts.Count - 1 >= 4) DrawLoop(verts, origin, cellPixels, kit, fillsOnly);
                }
        }

        static void DrawLoop(System.Collections.Generic.List<Vector2Int> verts, Vector2 origin, float cellPixels, RoyalPostmanGameplayKit kit, bool fillsOnly)
        {
            Vector2 Gui(Vector2 world) => origin + new Vector2(world.x, -world.y) * cellPixels;
            var n = verts.Count - 1;
            var points = new Vector2[n];
            for (var i = 0; i < n; i++) points[i] = new Vector2(verts[i].x, -verts[i].y);

            float thickness = kit.borderThickness;                       // em casas
            float offset = thickness * kit.borderOffset;
            float pixel = thickness / kit.straight.rect.width;           // casas por pixel da arte
            float half = kit.straight.rect.width * 0.5f;
            var under = UnderColor(kit);
            // Espessura em pixel inteiro e meio da faixa encaixado na grade de pixels: curva e reta caem na mesma linha.
            float band = Mathf.Max(2f, Mathf.Round(thickness * cellPixels));
            float scale = band / kit.straight.rect.width;                // pixels da janela por pixel da arte
            Vector2 Snap(Vector2 p) => new Vector2(Mathf.Round(p.x - band * 0.5f) + band * 0.5f, Mathf.Round(p.y - band * 0.5f) + band * 0.5f);
            var gloss = GlossMaterial();

            var turns = new System.Collections.Generic.List<(Vector2 position, Sprite sprite, Vector2 stubs, bool inner)>();
            for (var i = 0; i < n; i++)
            {
                var incoming = (points[i] - points[(i - 1 + n) % n]).normalized;
                var leaving = (points[(i + 1) % n] - points[i]).normalized;
                if (Vector2.Dot(incoming, leaving) > 0.999f) continue;
                var position = points[i] + (new Vector2(-incoming.y, incoming.x) + new Vector2(-leaving.y, leaving.x)) * offset;
                var toPrevious = -incoming;
                bool right = toPrevious.x > 0.5f || leaving.x > 0.5f, left = toPrevious.x < -0.5f || leaving.x < -0.5f;
                bool up = toPrevious.y > 0.5f || leaving.y > 0.5f, down = toPrevious.y < -0.5f || leaving.y < -0.5f;
                Sprite sprite;
                if (down && right) sprite = kit.cornerUpLeft;
                else if (down && left) sprite = kit.cornerUpRight;
                else if (up && right) sprite = kit.cornerDownLeft;
                else if (up && left) sprite = kit.cornerDownRight;
                else continue;
                turns.Add((Snap(Gui(position)), sprite, new Vector2(right ? 1f : -1f, up ? 1f : -1f), incoming.x * leaving.y - incoming.y * leaving.x > 0f));

                // canto interno: preenche a cunha entre as casas e o arco com a cor do fundo
                if (fillsOnly && incoming.x * leaving.y - incoming.y * leaving.x > 0f)
                {
                    float middle = Mathf.Max(1f, kit.cornerArcRadius - half);
                    float side = offset / pixel + middle;
                    var a = Gui(points[i]);
                    var b = Gui(points[i] + (toPrevious + leaving) * side * pixel);
                    var rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                    var uv = new Rect(b.x > a.x ? 0f : 1f, b.y < a.y ? 0f : 1f, b.x > a.x ? 1f : -1f, b.y < a.y ? 1f : -1f);
                    var old = GUI.color;
                    GUI.color = under;
                    GUI.DrawTextureWithTexCoords(rect, CornerFill(middle / side), uv);
                    GUI.color = old;
                }
            }
            if (fillsOnly || turns.Count < 4) return;

            for (var i = 0; i < turns.Count; i++)
            {
                var a = turns[i];
                var b = turns[(i + 1) % turns.Count];
                var along = b.position - a.position;
                var horizontal = Mathf.Abs(along.x) > Mathf.Abs(along.y);
                float reachA = ((horizontal ? a.sprite.rect.width : a.sprite.rect.height) - half) * scale;
                float reachB = ((horizontal ? b.sprite.rect.width : b.sprite.rect.height) - half) * scale;
                float length = along.magnitude - reachA - reachB;
                if (length <= 0.01f) continue;
                var from = a.position + along.normalized * (reachA - 0.5f);
                var to = b.position - along.normalized * (reachB - 0.5f);
                // Sem GUI.matrix: girar o desenho faz o recorte da janela comer as pontas da faixa deitada.
                // lado de fora do tabuleiro (à esquerda de quem anda pelo contorno), para o fio de luz do material
                if (gloss != null)
                {
                    gloss.SetVector("_Shape", new Vector4(0f, 1f, 1f, 0f));
                    gloss.SetVector("_Across", horizontal ? (along.x > 0f ? new Vector4(0f, 1f, 0f, 0f) : new Vector4(0f, -1f, 1f, 0f))
                                                          : (along.y < 0f ? new Vector4(-1f, 0f, 1f, 0f) : new Vector4(1f, 0f, 0f, 0f)));
                }
                if (horizontal)
                    BorderPiece(Rect.MinMaxRect(Mathf.Min(from.x, to.x), from.y - band * 0.5f, Mathf.Max(from.x, to.x), from.y + band * 0.5f), Turned(kit.straight, along.x > 0f), gloss);
                else
                    BorderPiece(Rect.MinMaxRect(from.x - band * 0.5f, Mathf.Min(from.y, to.y), from.x + band * 0.5f, Mathf.Max(from.y, to.y)), kit.straight.texture, gloss);
            }
            foreach (var (position, sprite, stubs, inner) in turns)
            {
                if (gloss != null)
                    gloss.SetVector("_Shape", new Vector4(1f,
                        sprite == kit.cornerUpLeft || sprite == kit.cornerDownLeft ? 1f : -1f,
                        sprite == kit.cornerUpLeft || sprite == kit.cornerUpRight ? 1f : -1f, inner ? 1f : 0f));
                var size = sprite.rect.size * scale;
                var centre = position + new Vector2(stubs.x * (size.x * 0.5f - band * 0.5f), -stubs.y * (size.y * 0.5f - band * 0.5f));
                BorderPiece(new Rect(centre.x - size.x * 0.5f, centre.y - size.y * 0.5f, size.x, size.y), sprite.texture, gloss);
            }
        }

        static void BorderPiece(Rect rect, Texture texture, Material gloss)
        {
            if (gloss != null) EditorGUI.DrawPreviewTexture(rect, texture, gloss, ScaleMode.StretchToFill);
            else GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill);
        }

        static Material glossCopy;
        static Material glossSource;

        /// Material glossy da borda (o mesmo do jogo), sem o brilho que corre: na janela a posição é em pixels.
        static Material GlossMaterial()
        {
            var source = Resources.Load<Material>(GlossPath);
            if (source == null) return null;
            if (glossCopy == null || glossSource != source) { glossCopy = new Material(source) { hideFlags = HideFlags.HideAndDontSave }; glossSource = source; }
            glossCopy.CopyPropertiesFromMaterial(source);
            glossCopy.SetFloat("_SheenStrength", 0f);
            glossCopy.SetFloat("_VertexTint", 0f);
            return glossCopy;
        }

        static readonly System.Collections.Generic.Dictionary<(Sprite, bool), Texture2D> turned = new System.Collections.Generic.Dictionary<(Sprite, bool), Texture2D>();

        /// Cópia do sprite girada 90° (horária ou anti-horária), para desenhar a faixa deitada sem girar a tela.
        static Texture2D Turned(Sprite sprite, bool clockwise)
        {
            if (turned.TryGetValue((sprite, clockwise), out var made) && made != null) return made;
            var source = sprite.texture;
            var buffer = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, buffer);
            var previous = RenderTexture.active;
            RenderTexture.active = buffer;
            int w = (int)sprite.rect.width, h = (int)sprite.rect.height;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(sprite.rect.x, sprite.rect.y, w, h), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(buffer);
            var from = copy.GetPixels32();
            DestroyImmediate(copy);
            var to = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    to[clockwise ? (w - 1 - x) * h + y : x * h + (h - 1 - y)] = from[y * w + x];
            made = new Texture2D(h, w, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            made.SetPixels32(to);
            made.Apply();
            return turned[(sprite, clockwise)] = made;
        }

        // Branco fora do círculo do arco (o canto oposto à ponta é o centro do arco); a cor entra pelo GUI.color.
        static Texture2D CornerFill(float ratio)
        {
            var key = Mathf.Round(ratio * 1000f) / 1000f;
            if (cornerFills.TryGetValue(key, out var texture) && texture != null) return texture;
            const int size = 64;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var distance = new Vector2(x + 0.5f - size, y + 0.5f - size).magnitude;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(distance - size * key + 0.5f) * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return cornerFills[key] = texture;
        }

        // ---- direita: dados da fase (sem rolagem: tudo cabe na largura do painel)

        void DrawPanel(PlaygroundLayout layout, FieldData field, Sprite[] sprites)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PanelWidth));
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(PanelWidth - 14f));
            var data = layout.levelData;
            var labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 104f;

            GUILayout.Label(IsTest ? "Fase de teste" : "Fase " + layout.baseLevel, EditorStyles.boldLabel);
            if (IsTest) GUILayout.Label("Área livre: nada daqui vai para a campanha. Fica guardada sozinha.", EditorStyles.wordWrappedMiniLabel);
            EditorGUI.BeginChangeCheck();
            var moves = EditorGUILayout.IntField("Jogadas", layout.moves);
            var colors = EditorGUILayout.IntSlider("Cores de peça", data.colorLimit, 2, Mathf.Max(2, sprites.Length));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(layout, "Editor de fases: opções");
                layout.moves = Mathf.Max(1, moves);
                if (colors != data.colorLimit) { data.colorLimit = colors; data.pieceColors?.Clear(); }
                Store(layout);
                Dirty = true;
                RequestRebuild(false);
            }

            GUILayout.Space(10);
            GUILayout.Label($"Tabuleiro ({field.maxCols} x {field.maxRows})", EditorStyles.boldLabel);
            if (newCols == 0) { newCols = field.maxCols; newRows = field.maxRows; }
            newCols = EditorGUILayout.IntSlider("Colunas", newCols, 3, 12);
            newRows = EditorGUILayout.IntSlider("Linhas", newRows, 3, 12);
            using (new EditorGUI.DisabledScope(newCols == field.maxCols && newRows == field.maxRows))
                if (GUILayout.Button("Aplicar tamanho"))
                {
                    Undo.RecordObject(layout, "Editor de fases: tamanho");
                    PlaygroundWindow.Resize(field, newCols, newRows, false);
                    Store(layout);
                    Dirty = true;
                    RequestRebuild(false);
                }
            GUILayout.Label("Mantém o que couber no tamanho novo.", EditorStyles.wordWrappedMiniLabel);

            GUILayout.Space(10);
            GUILayout.Label("Objetivos da fase", EditorStyles.boldLabel);
            if (IsTest) DrawTestOptions(layout); else DrawTargets(layout);

            GUILayout.Space(10);
            GUILayout.Label("Tema da borda", EditorStyles.boldLabel);
            var border = Resources.Load<BoardBorderRenderer>(BoardBorderRenderer.ResourcePath);
            if (border == null) GUILayout.Label("Aparência da borda não encontrada.", EditorStyles.miniLabel);
            else
            {
                EditorGUI.BeginChangeCheck();
                var theme = (BoardBorderTheme)EditorGUILayout.EnumPopup("Tema", border.theme);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(border, "Editor de fases: tema da borda");
                    border.theme = theme;
                    EditorUtility.SetDirty(border);
                    if (EditorApplication.isPlaying) BoardBorderRenderer.Refresh();
                }
                GUILayout.Label("Vale para o jogo inteiro. Os enfeites do tema (guirlanda, neve) aparecem no \"Abrir no jogo\".", EditorStyles.wordWrappedMiniLabel);
            }

            GUILayout.Space(10);
            GUILayout.Label("No jogo", EditorStyles.boldLabel);
            GUILayout.Label("O jogo abre pelo carregamento normal. Pintar com o jogo aberto recarrega a fase do começo.", EditorStyles.wordWrappedMiniLabel);
            var level = LevelManager.THIS;
            if (InGame && level != null && level.levelData != null)
            {
                GUILayout.Label("Estado: " + level.gameStatus + "  ·  jogadas: " + level.levelData.limit, EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(LevelStudio.Editing))
                {
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("+10 jogadas")) level.levelData.limit += 10;
                    if (GUILayout.Button("Embaralhar") && level.gameStatus == GameState.Playing) level.ShuffleBoard();
                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUIUtility.labelWidth = labelWidth;
            EditorGUILayout.EndVertical();
            GUILayout.Space(8);
            EditorGUILayout.EndHorizontal();
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndVertical();
        }

        int copyFromLevel = 1;

        void DrawTestOptions(PlaygroundLayout layout)
        {
            GUILayout.Label("Valem os bloqueadores que estiverem no tabuleiro.", EditorStyles.wordWrappedMiniLabel);
            EditorGUI.BeginChangeCheck();
            var endless = EditorGUILayout.ToggleLeft("Partida sem fim (não ganha nem perde)", layout.noEnd);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(layout, "Editor de fases: partida sem fim");
                layout.noEnd = endless;
                EditorUtility.SetDirty(layout);
                RequestRebuild(true);
            }
            GUILayout.Space(10);
            GUILayout.Label("Começar de uma fase pronta", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            copyFromLevel = Mathf.Max(1, EditorGUILayout.IntField("Fase", copyFromLevel));
            if (GUILayout.Button("Copiar", GUILayout.Width(70)))
            {
                if (!File.Exists(LevelsFolder + "Level_" + copyFromLevel + ".asset")) ShowNotification(new GUIContent("Fase " + copyFromLevel + " não existe."));
                else if (EditorUtility.DisplayDialog("Editor de fases", "Trocar a fase de teste por uma cópia da fase " + copyFromLevel + "? A fase da campanha não muda.", "Copiar", "Cancelar"))
                {
                    LoadTest(copyFromLevel, true);
                    subLevel = 0; newCols = 0;
                    RequestRebuild(true);
                    GUIUtility.ExitGUI();
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        // ---- objetivos da fase: mesmos dados do editor antigo (Resources/Levels/Targets/TargetLevelN.asset)

        const string TargetsFolder = "Assets/SweetSugar/Resources/Levels/Targets/";

        static string TargetName(string name) =>
            name == "Vases" ? "Bússolas" : name == "Bushes" ? "Arbustos" : name == "Bamboo" ? "Bambu" : name == "Bees" ? "Abelhas" :
            name == "Potions" ? "Poções" : name == "ColorCrates" ? "Caixotes coloridos" : name == "Runes" ? "Runas" :
            name == "SugarSquare" ? "Pedra de chão / grama do arbusto" : name == "Moss" ? "Slime" : name == "Foliage" ? "Folhagem" : name == "EnchantedStone" ? "Pedra rúnica" :
            name == "Inkwell" ? "Tinteiro" : name == "Safe" ? "Cofre" : name == "SortingSignals" ? "Sinalizadores" :
            SweetSugar.Scripts.TargetScripts.TargetEditor.Editor.TargetEditorUtils.DisplayName(name);

        void DrawTargets(PlaygroundLayout layout)
        {
            var number = layout.baseLevel;
            var path = TargetsFolder + "TargetLevel" + number + ".asset";
            var targets = AssetDatabase.LoadAssetAtPath<TargetLevel>(path);
            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            if (targets == null || config == null)
            {
                GUILayout.Label("Arquivo de objetivos desta fase não encontrado.", EditorStyles.wordWrappedMiniLabel);
                return;
            }
            if (targets.targets == null) targets.targets = new TargetList();
            bool Known(int type) => type >= 0 && type < config.targets.Count;
            bool Stars(int type) => Known(type) && config.targets[type].name == "Stars";
            var groups = targets.targets.GroupBy(t => t.targetType.type).Where(g => Known(g.Key) && !Stars(g.Key)).ToArray();
            Action edit = null;

            if (groups.Length == 0) GUILayout.Label("Nenhum objetivo: a fase vale pela pontuação.", EditorStyles.wordWrappedMiniLabel);
            foreach (var group in groups)
            {
                var type = group.Key;
                var definition = config.targets[type];
                EditorGUILayout.BeginHorizontal();
                var first = group.First();
                var groupIcon = first.sprites?.FirstOrDefault(s => s.uiSprite)?.icon ?? first.sprites?.FirstOrDefault()?.icon;
                if (groupIcon != null) GUILayout.Label(groupIcon.texture, GUILayout.Width(20), GUILayout.Height(20));
                GUILayout.Label(TargetName(definition.name), EditorStyles.label);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("✕", "Tirar este objetivo"), GUILayout.Width(24)))
                    edit = () => ChangeTargets(layout, targets, config, path, "Tirar objetivo", () => targets.RemoveTargetType(type));
                EditorGUILayout.EndHorizontal();
                if (definition.setCount == SetCount.Manually)
                {
                    foreach (var entry in group)
                    {
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(24);
                        var icon = entry.sprites?.FirstOrDefault(s => s.uiSprite)?.icon ?? entry.sprites?.FirstOrDefault()?.icon;
                        if (icon != null && group.Count() > 1) GUILayout.Label(icon.texture, GUILayout.Width(20), GUILayout.Height(20));
                        if (BlockerGoals.CountsFromBoard(definition.name))
                        {
                            // a quantidade é a do tabuleiro: grava sozinha quando o tabuleiro muda
                            var onBoard = BlockerGoals.Count(layout.levelData, definition.name);
                            GUILayout.Label("Quantidade: " + onBoard + " (pelo tabuleiro)", EditorStyles.miniLabel);
                            if (entry.CountDrawer.count != onBoard && Event.current.type == EventType.Repaint)
                            {
                                var counted = entry;
                                edit = () => ChangeTargets(layout, targets, config, path, "Quantidade do objetivo", () => counted.CountDrawer.count = onBoard);
                            }
                            EditorGUILayout.EndHorizontal();
                            continue;
                        }
                        GUILayout.Label("Quantidade", GUILayout.Width(74));
                        EditorGUI.BeginChangeCheck();
                        var count = Mathf.Max(0, EditorGUILayout.DelayedIntField(entry.CountDrawer.count, GUILayout.Width(60)));
                        if (EditorGUI.EndChangeCheck())
                        {
                            var target = entry;
                            edit = () => ChangeTargets(layout, targets, config, path, "Quantidade do objetivo", () => target.CountDrawer.count = count);
                        }
                        EditorGUILayout.EndHorizontal();
                    }
                }
                else
                {
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(24);
                    GUILayout.Label("Quantidade: o que estiver no tabuleiro", EditorStyles.miniLabel);
                    EditorGUILayout.EndHorizontal();
                }
                GUILayout.Space(3);
            }

            if (GUILayout.Button("+ Adicionar objetivo"))
            {
                var menu = new GenericMenu();
                for (var type = 0; type < config.targets.Count; type++)
                {
                    var selected = type;
                    var definition = config.targets[type];
                    if (!MagicMailEditorCatalog.IsTarget(definition.name) || definition.name == "Stars" || targets.targets.Any(t => t.targetType.type == type)) continue;
                    menu.AddItem(new GUIContent(TargetName(definition.name)), false,
                        () => ChangeTargets(layout, targets, config, path, "Adicionar objetivo", () => targets.AddTargetType(selected, config)));
                }
                if (menu.GetItemCount() == 0) menu.AddDisabledItem(new GUIContent("Todos os objetivos já estão na fase"));
                menu.ShowAsContext();
            }
            GUILayout.Label("Objetivo grava na hora (cópia do antigo em Backups/). Peças da fase e estrelas ainda ficam no editor antigo:", EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("Abrir editor antigo")) EditorApplication.ExecuteMenuItem("Sweet Sugar/Level editor");
            if (edit != null) { edit(); GUIUtility.ExitGUI(); }
        }

        /// Muda os objetivos da fase: guarda uma cópia do arquivo antigo (uma vez por sessão e por fase), aplica e grava.
        void ChangeTargets(PlaygroundLayout layout, TargetLevel targets, TargetEditorScriptable config, string path, string undoName, Action change)
        {
            var backupKey = "MagicMail.LevelStudio.TargetsBackup." + layout.baseLevel;
            if (!SessionState.GetBool(backupKey, false) && File.Exists(path))
            {
                var folder = "Backups/editor-fases-" + DateTime.Now.ToString("yyyy-MM-dd");
                Directory.CreateDirectory(folder);
                File.Copy(path, folder + "/TargetLevel" + layout.baseLevel + "_" + DateTime.Now.ToString("HHmmss") + ".asset", true);
                SessionState.SetBool(backupKey, true);
            }
            Undo.RecordObject(targets, "Editor de fases: " + undoName);
            change();
            StoneFloorTools.SyncGoal(targets, StoneFloorTools.HasBush(layout.levelData));
            BookBlockerTools.SyncGoal(targets, layout.baseLevel);
            // Fase sem nenhum objetivo quebra o jogo: sem bloqueador para contar, vale a meta de estrelas.
            var stars = config.targets.FindIndex(t => t.name == "Stars");
            if (targets.targets.Count == 0 && stars >= 0) targets.AddTargetType(stars, config);
            // A fase guarda qual é o objetivo principal; vai junto no próximo Salvar.
            var primary = targets.targets.FirstOrDefault(t => config.targets[t.targetType.type].name != "Stars") ?? targets.targets.FirstOrDefault();
            if (primary != null)
            {
                try
                {
                    Undo.RecordObject(layout, "Editor de fases: " + undoName);
                    layout.levelData.SetTarget(primary.targetType.type);
                    Store(layout);
                    Dirty = true;
                }
                catch (Exception error) { Debug.LogWarning("[Editor de fases] Objetivo principal não atualizado: " + error.Message); }
            }
            EditorUtility.SetDirty(targets);
            AssetDatabase.SaveAssetIfDirty(targets);
            if (InGame) ReloadScene();
            Repaint();
        }
    }
}
