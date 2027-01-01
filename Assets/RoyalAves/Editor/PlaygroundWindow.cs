// Playground (Royal Aves > Playground): monta um tabuleiro à mão e joga na cena de jogo de verdade.
//  - formato do mapa: casa ou buraco, em qualquer tamanho até 12 x 12;
//  - bloqueadores: os mesmos do editor de fases, pintados do mesmo jeito (cofre, poções e escaninho ocupam 2x2; clicar de
//    novo num bloqueador de camadas empilha mais uma camada, até o máximo, e depois tira);
//  - peças de largada: cor fixa, power-up, aleatória ou casa sem peça;
//  - durante a partida: transformar qualquer peça em power-up, trocar a cor, destruir, embaralhar, dar mais jogadas e
//    reiniciar com o tabuleiro editado. Sem vitória nem derrota, se quiser.
// O tabuleiro é carregado pelo mesmo caminho das fases (LoadingManager -> Playground.TryLoad), então o jogo desenha tudo
// exatamente como numa fase da campanha. As metas que os bloqueadores precisam entram sozinhas.
using System.IO;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Editor;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Items._Interfaces;
using SweetSugar.Scripts.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoyalAves.EditorTools
{
    public sealed class PlaygroundWindow : EditorWindow
    {
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";
        const float CellPixels = 46f;
        const int MaxSize = 12;

        internal enum Kind { Casa, Buraco, Borracha, Bloqueador, Peca, PowerUp, Aleatoria, SemPeca, Portal }

        internal static readonly ItemsTypes[] PowerUps =
        {
            ItemsTypes.HORIZONTAL_STRIPED, ItemsTypes.VERTICAL_STRIPED, ItemsTypes.PACKAGE, ItemsTypes.MARMALADE, ItemsTypes.MULTICOLOR,
        };
        internal static readonly SquareTypes[] Blockers = MagicMailEditorCatalog.Blocks.Where(b => b != SquareTypes.EmptySquare).ToArray();

        Kind kind = Kind.Casa;
        SquareTypes blocker = SquareTypes.SolidBlock;
        ItemsTypes powerUp = ItemsTypes.MULTICOLOR;
        int color;
        int loadLevel = 1, newCols = 8, newRows = 9;
        Vector2 scroll;
        Vector2Int lastPainted = new Vector2Int(-1, -1);

        [MenuItem("Royal Aves/Playground")]
        public static void Open() => GetWindow<PlaygroundWindow>("Playground");

        [InitializeOnLoadMethod]
        static void Initialize()
        {
            EditorApplication.update -= Poll; EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged -= OnPlayMode; EditorApplication.playModeStateChanged += OnPlayMode;
        }

        // fora do Play, o playground desliga: o Play normal volta a abrir o mapa da campanha
        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(Playground.EnabledKey, false);
            SessionState.SetBool(Playground.StartKey, false);
        }

        // a cena de jogo abre no mapa: daqui a partida começa direto, sem a tela de pré-jogo
        static void Poll()
        {
            if (!EditorApplication.isPlaying || !SessionState.GetBool(Playground.EnabledKey, false)) return;
            var level = LevelManager.THIS;
            if (level == null) return;
            if (Playground.IsActive && level.gameStatus == GameState.Tutorial) level.gameStatus = GameState.Playing;
            if (SessionState.GetBool(Playground.StartKey, false) && AI.THIS != null && level.gameStatus == GameState.Map)
            {
                SessionState.SetBool(Playground.StartKey, false);
                level.BoostPackage = level.BoostColorfullBomb = level.BoostStriped = 0;
                level.gameStatus = GameState.PrepareGame;
            }
        }

        void OnInspectorUpdate() { if (EditorApplication.isPlaying) Repaint(); }

        // ------------------------------------------------------------------ layout salvo

        static PlaygroundLayout GetLayout()
        {
            var layout = Playground.Layout;
            if (layout != null && layout.levelData != null && layout.levelData.fields != null && layout.levelData.fields.Count > 0) return layout;
            if (layout == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Playground.LayoutPath));
                layout = CreateInstance<PlaygroundLayout>();
                AssetDatabase.CreateAsset(layout, Playground.LayoutPath);
            }
            CopyLevel(layout, 1);
            return layout;
        }

        static void CopyLevel(PlaygroundLayout layout, int number)
        {
            var source = LoadingManager.LoadlLevel(number, "Levels/Level_");
            if (source == null) return;
            var copy = Playground.Clone(source);
            if (copy.fields.Count > 1) copy.fields = copy.fields.Take(1).ToList();
            copy.currentSublevelIndex = 0;
            layout.levelData = copy;
            layout.baseLevel = number;
            var field = copy.fields[0];
            for (var r = 0; r < field.maxRows; r++)
                for (var c = 0; c < field.maxCols; c++)
                    field.levelSquares[r * field.maxCols + c].position = new Vector2Int(c, r);
            Save(layout);
        }

        static void Save(PlaygroundLayout layout)
        {
            foreach (var field in layout.levelData.fields)
                field.layers = Mathf.Max(1, field.levelSquares.Where(c => c != null).Select(c => c.blocks.Count).DefaultIfEmpty(1).Max());
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssetIfDirty(layout);
        }

        static SquareBlocks NewCell(int col, int row, SquareTypes type)
        {
            // direção de queda para baixo, como o editor original grava (sem ela a casa não recebe nem solta peça direito)
            var cell = new SquareBlocks { block = type, position = new Vector2Int(col, row), direction = Vector2.down };
            cell.blocks.Add(new SquareTypeLayer { squareType = type });
            return cell;
        }

        internal static void Resize(FieldData field, int cols, int rows, bool clear)
        {
            var old = field.levelSquares; int oldCols = field.maxCols, oldRows = field.maxRows;
            var cells = new SquareBlocks[Mathf.Max(81, cols * rows)];
            for (var i = 0; i < cells.Length; i++) cells[i] = NewCell(i % Mathf.Max(1, cols), i / Mathf.Max(1, cols), SquareTypes.NONE);
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    var keep = !clear && r < oldRows && c < oldCols && r * oldCols + c < old.Length;
                    var cell = keep ? old[r * oldCols + c] : NewCell(c, r, SquareTypes.EmptySquare);
                    cell.position = new Vector2Int(c, r);
                    cells[r * cols + c] = cell;
                }
            field.maxCols = cols; field.maxRows = rows; field.levelSquares = cells;
        }

        // ------------------------------------------------------------------ pintura (as mesmas regras do editor de fases)

        internal static bool Inside(FieldData f, int c, int r) => c >= 0 && r >= 0 && c < f.maxCols && r < f.maxRows;
        internal static SquareBlocks At(FieldData f, int c, int r) => f.levelSquares[r * f.maxCols + c];
        internal static bool IsHole(SquareBlocks cell) => cell.block == SquareTypes.NONE || cell.blocks.Any(b => b.squareType == SquareTypes.NONE);

        void Paint(FieldData f, int c, int r)
        {
            var message = Paint(f, c, r, kind, blocker, powerUp, color);
            if (!string.IsNullOrEmpty(message)) ShowNotification(new GUIContent(message));
        }

        /// Pinta uma casa com o pincel dado (regras do editor de fases). Devolve o aviso para mostrar, ou null.
        /// Também usado pelo Editor de fases (LevelStudioWindow).
        internal static string Paint(FieldData f, int c, int r, Kind kind, SquareTypes blocker, ItemsTypes powerUp, int color)
        {
            var cell = At(f, c, r);
            cell.position = new Vector2Int(c, r);
            switch (kind)
            {
                case Kind.Casa: SetFloor(f, c, r, SquareTypes.EmptySquare); break;
                case Kind.Buraco: SetFloor(f, c, r, SquareTypes.NONE); cell.item = null; cell.startWithoutItem = false; break;
                case Kind.Borracha: EraseTop(f, c, r); break;
                case Kind.Bloqueador: return PaintBlocker(f, c, r, blocker);
                case Kind.Peca: return PaintItem(cell, ItemsTypes.NONE, color);
                case Kind.PowerUp: return PaintItem(cell, powerUp, color);
                case Kind.Aleatoria:
                    if (!IsHole(cell)) { cell.item = null; cell.startWithoutItem = false; }
                    break;
                case Kind.SemPeca:
                    if (!IsHole(cell)) { cell.item = null; cell.startWithoutItem = true; }
                    break;
            }
            return null;
        }

        static void SetFloor(FieldData f, int c, int r, SquareTypes type)
        {
            RemoveFootprints(f, c, r);
            var cell = At(f, c, r);
            cell.blocks.Clear();
            cell.blocks.Add(new SquareTypeLayer { squareType = type });
            cell.block = type; cell.blockLayer = 1;
            cell.obstacle = SquareTypes.NONE; cell.obstacleLayer = 1;
        }

        // bloqueadores de várias casas saem inteiros, de qualquer casa que se clique
        static void RemoveFootprints(FieldData f, int c, int r)
        {
            if (SafeFootprint.Has(f, c, r)) SafeFootprint.Erase(f, c, r);
            if (PotionFootprint.Has(f, c, r)) PotionFootprint.Erase(f, c, r);
            var cell = At(f, c, r);
            if (PostalTapeAuthoring.Has(cell)) PostalTapeAuthoring.Erase(cell);
            RemoveCubby(f, c, r);
            foreach (var layer in cell.blocks.Where(b => b.size.x > 1 || b.size.y > 1).ToArray())
                RemoveLayerGroup(f, layer);
        }

        static void RemoveLayerGroup(FieldData f, SquareTypeLayer layer)
        {
            for (var x = layer.originalPos.x; x < layer.originalPos.x + Mathf.Max(1, layer.size.x); x++)
                for (var y = layer.originalPos.y; y < layer.originalPos.y + Mathf.Max(1, layer.size.y); y++)
                {
                    if (!Inside(f, x, y)) continue;
                    var cell = At(f, x, y);
                    var index = cell.blocks.FindLastIndex(b => b.squareType == layer.squareType && b.originalPos == layer.originalPos);
                    if (index >= 0) cell.blocks.RemoveAt(index);
                    Tidy(cell);
                }
        }

        static void Tidy(SquareBlocks cell)
        {
            if (cell.blocks.Count == 0) cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
            else if (cell.blocks.Count > 1) cell.MergeEmptySquares();
            cell.block = cell.blocks[0].squareType;
            cell.obstacle = SquareTypes.NONE;
        }

        static bool HasCubby(FieldData f, int c, int r) => Inside(f, c, r) && At(f, c, r).blocks.Any(b => b.squareType == SquareTypes.MailCubby);

        static void RemoveCubby(FieldData f, int c, int r)
        {
            if (!HasCubby(f, c, r)) return;
            for (var oy = 0; oy < 2; oy++)
                for (var ox = 0; ox < 2; ox++)
                {
                    int x0 = c - ox, y0 = r - oy;
                    if (!(HasCubby(f, x0, y0) && HasCubby(f, x0 + 1, y0) && HasCubby(f, x0, y0 + 1) && HasCubby(f, x0 + 1, y0 + 1))) continue;
                    for (var y = 0; y < 2; y++)
                        for (var x = 0; x < 2; x++)
                        {
                            var cell = At(f, x0 + x, y0 + y);
                            cell.blocks.RemoveAll(b => b.squareType == SquareTypes.MailCubby);
                            Tidy(cell);
                        }
                    return;
                }
            var lone = At(f, c, r);
            lone.blocks.RemoveAll(b => b.squareType == SquareTypes.MailCubby);
            Tidy(lone);
        }

        static void EraseTop(FieldData f, int c, int r)
        {
            var cell = At(f, c, r);
            if (IsHole(cell)) return;
            var top = cell.blocks.FindLastIndex(b => b.squareType != SquareTypes.EmptySquare && b.squareType != SquareTypes.NONE);
            if (top < 0) { cell.item = null; cell.startWithoutItem = false; return; }
            var layer = cell.blocks[top];
            var type = layer.squareType;
            if (type == SquareTypes.Safe || type == SquareTypes.RoutePotions || type == SquareTypes.PostalTape || type == SquareTypes.MailCubby || layer.size.x > 1 || layer.size.y > 1)
                RemoveFootprints(f, c, r);
            else { cell.blocks.RemoveAt(top); Tidy(cell); }
        }

        static string PaintBlocker(FieldData f, int c, int r, SquareTypes blocker)
        {
            var cell = At(f, c, r);
            if (IsHole(cell)) return "Buraco: pinte uma casa antes.";
            string error = null;
            switch (blocker)
            {
                case SquareTypes.RoutePotions:
                    if (PotionFootprint.Has(f, c, r)) PotionFootprint.Erase(f, c, r);
                    else PotionFootprint.TryPaint(f, c, r, out error);
                    break;
                case SquareTypes.PostalTape:
                    if (PostalTapeAuthoring.Has(cell)) PostalTapeAuthoring.Erase(cell);
                    else PostalTapeAuthoring.TryPaint(cell, out error);
                    break;
                case SquareTypes.Safe:
                    if (SafeFootprint.Has(f, c, r)) SafeFootprint.Erase(f, c, r);
                    else SafeFootprint.TryPaint(f, c, r, out error);
                    break;
                case SquareTypes.MailCubby:
                    if (HasCubby(f, c, r)) RemoveCubby(f, c, r);
                    else error = StampCubby(f, c, r);
                    break;
                default:
                {
                    var stacked = cell.blocks.Count(b => b.squareType == blocker);
                    // clicar de novo empilha mais uma camada (gelo duplo, caixas em pilha); passou do máximo, tira todas
                    if (stacked >= SquareUtils.GetLayersCount(blocker))
                    {
                        foreach (var layer in cell.blocks.Where(b => b.squareType == blocker).ToArray())
                        {
                            if (layer.size.x > 1 || layer.size.y > 1) RemoveLayerGroup(f, layer);
                            else { cell.blocks.Remove(layer); Tidy(cell); }
                        }
                    }
                    else
                    {
                        error = AddLayer(f, cell, blocker);
                        // a grama é sempre de duas camadas (a escura por cima da clara): um clique põe as duas
                        if (blocker == SquareTypes.SugarSquare)
                            while (error == null && cell.blocks.Count(b => b.squareType == blocker) < SquareUtils.GetLayersCount(blocker))
                                error = AddLayer(f, cell, blocker);
                    }
                    break;
                }
            }
            // casa tomada pelo bloqueador (caixa, pedra, cofre...) não começa com peça
            for (var y = 0; y < f.maxRows; y++)
                for (var x = 0; x < f.maxCols; x++)
                {
                    var each = At(f, x, y);
                    if (each.item != null && SquareUtils.OccupiesCell(each)) each.item = null;
                }
            return error;
        }

        // como o AddBlock do editor de fases: a camada nova entra por cima, em todas as casas que o bloqueador cobre
        static string AddLayer(FieldData f, SquareBlocks origin, SquareTypes type)
        {
            var prefab = SquareUtils.GetBlockPrefab(type).LastOrDefault();
            var prototype = prefab != null ? prefab.GetComponent<Square>() : null;
            if (prototype == null) return "Bloqueador sem prefab: " + type;
            int w = Mathf.Max(1, prototype.sizeInSquares.x), h = Mathf.Max(1, prototype.sizeInSquares.y);
            var cells = new System.Collections.Generic.List<SquareBlocks>();
            for (var x = 0; x < w; x++)
                for (var y = 0; y < h; y++)
                {
                    int cx = origin.position.x + x, cy = origin.position.y + y;
                    if (!Inside(f, cx, cy)) return "Não cabe aqui: ocupa " + w + "x" + h + ".";
                    var cell = At(f, cx, cy);
                    if (IsHole(cell)) return "Não pode cobrir um buraco.";
                    cells.Add(cell);
                }
            var top = cells.Max(cell => cell.blocks.Count);
            foreach (var cell in cells)
            {
                while (cell.blocks.Count < top) cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
                cell.blocks.Insert(top, new SquareTypeLayer
                {
                    squareType = type, anotherSquare = cell != origin, originalPos = origin.position, size = new Vector2Int(w, h),
                });
            }
            return null;
        }

        static string StampCubby(FieldData f, int c, int r)
        {
            for (var y = 0; y < 2; y++)
                for (var x = 0; x < 2; x++)
                {
                    if (!Inside(f, c + x, r + y)) return "O escaninho ocupa 2x2 e não cabe nesta borda.";
                    if (HasCubby(f, c + x, r + y)) return "Já existe um escaninho encostado aqui.";
                    if (IsHole(At(f, c + x, r + y))) return "O escaninho não pode cobrir um buraco.";
                }
            for (var y = 0; y < 2; y++)
                for (var x = 0; x < 2; x++)
                {
                    var cell = At(f, c + x, r + y);
                    cell.obstacle = SquareTypes.MailCubby; cell.obstacleLayer = 1;
                    var error = AddLayer(f, cell, SquareTypes.MailCubby);
                    if (error != null) return error;
                }
            return null;
        }

        static string PaintItem(SquareBlocks cell, ItemsTypes type, int color)
        {
            if (IsHole(cell)) return null;
            if (SquareUtils.OccupiesCell(cell)) return "Esta casa está tomada por um bloqueador.";
            if (PostalTapeAuthoring.Has(cell) && !PostalTapeAuthoring.CompatibleItem(type)) return "A fita só aceita peça comum ou power-up de linha.";
            var prefab = Resources.Load<GameObject>("Items/" + (type == ItemsTypes.NONE ? "Item" : type.ToString()));
            if (prefab == null) return "Peça sem prefab: " + type;
            cell.item = new ItemForEditor { Item = prefab, ItemType = type, Color = color };
            cell.startWithoutItem = false;
            return null;
        }

        // ------------------------------------------------------------------ desenho

        internal static Sprite[] PieceSprites(int level)
        {
            var prefab = Resources.Load<GameObject>("Items/Item");
            var colors = prefab != null ? prefab.GetComponent<IColorableComponent>() : null;
            return colors != null ? colors.GetSprites(level) : new Sprite[0];
        }

        internal static Sprite ItemSprite(ItemsTypes type, int pieceColor, int level)
        {
            if (type == ItemsTypes.NONE)
            {
                var sprites = PieceSprites(level);
                return sprites.Length > 0 ? sprites[Mathf.Clamp(pieceColor, 0, sprites.Length - 1)] : null;
            }
            if (type == ItemsTypes.HORIZONTAL_STRIPED || type == ItemsTypes.VERTICAL_STRIPED)
            {
                var capsule = RoyalAves.Effects.CrimsonLine.Icon(type == ItemsTypes.HORIZONTAL_STRIPED);
                if (capsule != null) return capsule;
            }
            // os desenhos novos: o prefab ainda guarda o escaravelho e a estrela
            if (type == ItemsTypes.MARMALADE && RoyalAves.Effects.FireworkRocket.RestSprite != null) return RoyalAves.Effects.FireworkRocket.RestSprite;
            if (type == ItemsTypes.MULTICOLOR && RoyalAves.Effects.CosmicOrb.Active) return RoyalAves.Effects.CosmicOrb.Rest(RoyalAves.Effects.CosmicOrb.BoardSide);
            if (type == ItemsTypes.MULTICOLOR && RoyalAves.Effects.ColorPotion.RestSprite != null) return RoyalAves.Effects.ColorPotion.RestSprite;
            var prefab = Resources.Load<GameObject>("Items/" + type);
            var item = prefab != null ? prefab.GetComponent<Item>() : null;
            var sprite = item != null && item.sprRenderer != null ? item.sprRenderer.FirstOrDefault()?.sprite : null;
            if (sprite == null && prefab != null) sprite = prefab.GetComponentInChildren<SpriteRenderer>()?.sprite;
            return sprite;
        }

        internal static void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            var tex = sprite.texture; var tr = sprite.textureRect;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            var aspect = tr.width / Mathf.Max(1f, tr.height);
            var fit = aspect >= 1f ? new Vector2(rect.width, rect.width / aspect) : new Vector2(rect.height * aspect, rect.height);
            GUI.DrawTextureWithTexCoords(new Rect(rect.center - fit * 0.5f, fit), tex, uv);
        }

        internal static Texture BlockIcon(SquareTypes type) => SquareUtils.GetSquareTexture(type).Texture2D;

        bool Choice(bool on, string label, Texture icon, float width = 118f)
        {
            var now = GUILayout.Toggle(on, new GUIContent(" " + label, icon), "Button", GUILayout.Width(width), GUILayout.Height(30));
            return now && !on;
        }

        void OnGUI()
        {
            var layout = GetLayout();
            if (layout == null || layout.levelData == null) { EditorGUILayout.HelpBox("Não foi possível criar o layout do playground.", MessageType.Error); return; }
            var data = layout.levelData;
            var field = data.fields[0];
            scroll = EditorGUILayout.BeginScrollView(scroll);

            EditorGUILayout.LabelField("Playground", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Monte o tabuleiro abaixo e clique em Jogar: ele abre a cena de jogo de verdade com este tabuleiro. " +
                                    "Durante a partida, edite e use \"Reiniciar com o layout\".", MessageType.None);

            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                EditorGUILayout.BeginHorizontal();
                loadLevel = EditorGUILayout.IntField("Copiar da fase", loadLevel, GUILayout.Width(220));
                if (GUILayout.Button("Copiar", GUILayout.Width(80)))
                {
                    Undo.RecordObject(layout, "Playground: copiar fase");
                    CopyLevel(layout, Mathf.Max(1, loadLevel));
                    GUIUtility.ExitGUI();
                }
                GUILayout.Label("(tabuleiro, cores e fundo; agora vale a fase " + layout.baseLevel + ")", EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Tamanho", GUILayout.Width(60));
            newCols = EditorGUILayout.IntSlider(newCols, 3, MaxSize, GUILayout.Width(170));
            GUILayout.Label("x", GUILayout.Width(10));
            newRows = EditorGUILayout.IntSlider(newRows, 3, MaxSize, GUILayout.Width(170));
            if (GUILayout.Button("Redimensionar", GUILayout.Width(110))) { Undo.RecordObject(layout, "Playground: tamanho"); Resize(field, newCols, newRows, false); Save(layout); }
            if (GUILayout.Button("Tabuleiro vazio", GUILayout.Width(110))) { Undo.RecordObject(layout, "Playground: vazio"); Resize(field, newCols, newRows, true); Save(layout); }
            EditorGUILayout.EndHorizontal();
            GUILayout.Label($"Atual: {field.maxCols} colunas x {field.maxRows} linhas", EditorStyles.miniLabel);

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            var moves = EditorGUILayout.IntField("Jogadas", layout.moves, GUILayout.Width(220));
            var noEnd = EditorGUILayout.ToggleLeft("Sem vitória nem derrota", layout.noEnd, GUILayout.Width(180));
            var sprites = PieceSprites(layout.baseLevel);
            var colors = EditorGUILayout.IntSlider("Cores de peça", data.colorLimit, 2, Mathf.Max(2, sprites.Length), GUILayout.Width(300));
            EditorGUILayout.EndHorizontal();
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(layout, "Playground: opções");
                layout.moves = Mathf.Max(1, moves); layout.noEnd = noEnd;
                if (colors != data.colorLimit) { data.colorLimit = colors; data.pieceColors?.Clear(); }
                Save(layout);
            }

            DrawBrushes(layout, sprites);
            GUILayout.Space(6);
            DrawGrid(layout, field);
            GUILayout.Space(8);
            DrawPlay(layout, sprites);
            EditorGUILayout.EndScrollView();
        }

        void DrawBrushes(PlaygroundLayout layout, Sprite[] sprites)
        {
            EditorGUILayout.LabelField("Pincel", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (Choice(kind == Kind.Casa, "Casa", null, 90)) kind = Kind.Casa;
            if (Choice(kind == Kind.Buraco, "Buraco", null, 90)) kind = Kind.Buraco;
            if (Choice(kind == Kind.Borracha, "Borracha", null, 90)) kind = Kind.Borracha;
            if (Choice(kind == Kind.Aleatoria, "Peça aleatória", null, 120)) kind = Kind.Aleatoria;
            if (Choice(kind == Kind.SemPeca, "Sem peça", null, 90)) kind = Kind.SemPeca;
            EditorGUILayout.EndHorizontal();

            GUILayout.Label("Bloqueadores (clique de novo para mais uma camada; no máximo, tira)", EditorStyles.miniLabel);
            for (var i = 0; i < Blockers.Length; i += 5)
            {
                EditorGUILayout.BeginHorizontal();
                foreach (var type in Blockers.Skip(i).Take(5))
                    if (Choice(kind == Kind.Bloqueador && blocker == type, MagicMailEditorCatalog.BlockLabel(type), BlockIcon(type), 150)) { kind = Kind.Bloqueador; blocker = type; }
                EditorGUILayout.EndHorizontal();
            }

            GUILayout.Label("Peças (a cor escolhida vale também para os power-ups)", EditorStyles.miniLabel);
            EditorGUILayout.BeginHorizontal();
            for (var c = 0; c < Mathf.Min(sprites.Length, layout.levelData.colorLimit); c++)
                if (Choice(kind == Kind.Peca && color == c, "Cor " + (c + 1), sprites[c].texture, 80)) { kind = Kind.Peca; color = c; }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            foreach (var type in PowerUps)
            {
                var sprite = ItemSprite(type, color, layout.baseLevel);
                if (Choice(kind == Kind.PowerUp && powerUp == type, MagicMailEditorCatalog.ItemLabel(type).Replace(" (legado)", ""), sprite != null ? sprite.texture : null, 130)) { kind = Kind.PowerUp; powerUp = type; }
            }
            EditorGUILayout.EndHorizontal();
        }

        void DrawGrid(PlaygroundLayout layout, FieldData field)
        {
            var area = GUILayoutUtility.GetRect(field.maxCols * CellPixels, field.maxRows * CellPixels, GUILayout.ExpandWidth(false));
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                for (var r = 0; r < field.maxRows; r++)
                    for (var c = 0; c < field.maxCols; c++)
                    {
                        var cell = At(field, c, r);
                        var rect = new Rect(area.x + c * CellPixels, area.y + r * CellPixels, CellPixels - 2, CellPixels - 2);
                        var hole = IsHole(cell);
                        EditorGUI.DrawRect(rect, hole ? new Color(0.13f, 0.12f, 0.16f) : new Color(0.62f, 0.5f, 0.74f));
                        if (hole) continue;
                        foreach (var layer in cell.blocks)
                        {
                            if (layer.squareType == SquareTypes.EmptySquare || layer.squareType == SquareTypes.NONE || layer.anotherSquare) continue;
                            var icon = BlockIcon(layer.squareType);
                            if (icon == null) continue;
                            var size = new Vector2(Mathf.Max(1, layer.size.x), Mathf.Max(1, layer.size.y)) * CellPixels - Vector2.one * 2f;
                            GUI.DrawTexture(new Rect(rect.position, size), icon, ScaleMode.ScaleToFit);
                        }
                        var inner = new Rect(rect.x + 7, rect.y + 7, rect.width - 14, rect.height - 14);
                        if (cell.startWithoutItem) GUI.Label(rect, "∅", CenteredLabel);
                        else if (cell.item != null) DrawSprite(inner, ItemSprite(cell.item.ItemType, cell.item.Color, layout.baseLevel));
                        else if (!SquareUtils.OccupiesCell(cell)) GUI.Label(rect, "?", CenteredLabel);
                        var stack = cell.blocks.Count(b => b.squareType != SquareTypes.EmptySquare && b.squareType != SquareTypes.NONE && !b.anotherSquare);
                        if (stack > 1) GUI.Label(new Rect(rect.x + 2, rect.y + 1, 30, 14), "x" + stack, EditorStyles.whiteMiniLabel);
                    }
            }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && area.Contains(e.mousePosition))
            {
                var c = Mathf.FloorToInt((e.mousePosition.x - area.x) / CellPixels);
                var r = Mathf.FloorToInt((e.mousePosition.y - area.y) / CellPixels);
                if (e.type == EventType.MouseDown) lastPainted = new Vector2Int(-1, -1);
                var here = new Vector2Int(c, r);
                // bloqueador e borracha só no clique (arrastar empilharia e tiraria camadas sem querer)
                var dragPaints = kind != Kind.Bloqueador && kind != Kind.Borracha;
                if (Inside(field, c, r) && here != lastPainted && (e.type == EventType.MouseDown || dragPaints))
                {
                    Undo.RecordObject(layout, "Playground: pintar");
                    Paint(field, c, r);
                    lastPainted = here;
                    Save(layout);
                    Repaint();
                }
                e.Use();
            }
        }

        static GUIStyle centered;
        static GUIStyle CenteredLabel => centered ?? (centered = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 16, normal = { textColor = new Color(1f, 1f, 1f, 0.75f) } });

        void DrawPlay(PlaygroundLayout layout, Sprite[] sprites)
        {
            EditorGUILayout.LabelField("Partida", EditorStyles.boldLabel);
            if (!EditorApplication.isPlaying)
            {
                if (GUILayout.Button("▶  Jogar este tabuleiro", GUILayout.Height(36))) Play(layout);
                return;
            }
            if (!Playground.IsActive)
            {
                EditorGUILayout.HelpBox("O Play atual não é do playground. Pare o Play e clique em Jogar.", MessageType.Info);
                if (GUILayout.Button("Parar o Play")) EditorApplication.isPlaying = false;
                return;
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("↻  Reiniciar com o layout", GUILayout.Height(30))) Restart(layout);
            if (GUILayout.Button("■  Parar", GUILayout.Height(30), GUILayout.Width(100))) EditorApplication.isPlaying = false;
            EditorGUILayout.EndHorizontal();

            var level = LevelManager.THIS;
            if (level != null && level.levelData != null)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Jogadas: " + level.levelData.limit, GUILayout.Width(110));
                if (GUILayout.Button("+10 jogadas", GUILayout.Width(100))) level.levelData.limit += 10;
                if (GUILayout.Button("Embaralhar", GUILayout.Width(100)) && level.gameStatus == GameState.Playing) level.ShuffleBoard();
                GUILayout.Label("Estado: " + level.gameStatus, EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
            }

            GUILayout.Label("Ferramenta no tabuleiro (clique numa peça na janela Game)", EditorStyles.miniLabel);
            var before = Playground.tool;
            Playground.tool = (Playground.Tool)GUILayout.Toolbar((int)Playground.tool, new[] { "Jogar (mover peças)", "Virar power-up", "Trocar cor", "Destruir peça" }, GUILayout.Height(26));
            if (before != Playground.tool && Playground.tool == Playground.Tool.Jogar && level != null) level.dragBlocked = false;
            if (Playground.tool == Playground.Tool.PowerUp)
            {
                EditorGUILayout.BeginHorizontal();
                foreach (var type in PowerUps)
                {
                    var sprite = ItemSprite(type, 0, layout.baseLevel);
                    if (Choice(Playground.toolType == type, MagicMailEditorCatalog.ItemLabel(type).Replace(" (legado)", ""), sprite != null ? sprite.texture : null, 130)) Playground.toolType = type;
                }
                EditorGUILayout.EndHorizontal();
            }
            else if (Playground.tool == Playground.Tool.Cor)
            {
                EditorGUILayout.BeginHorizontal();
                for (var c = 0; c < Mathf.Min(sprites.Length, layout.levelData.colorLimit); c++)
                    if (Choice(Playground.toolColor == c, "Cor " + (c + 1), sprites[c].texture, 80)) Playground.toolColor = c;
                EditorGUILayout.EndHorizontal();
            }
        }

        static void Play(PlaygroundLayout layout)
        {
            Save(layout);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetBool(Playground.EnabledKey, true);
            SessionState.SetBool(Playground.StartKey, true);
            Playground.tool = Playground.Tool.Jogar;
            EditorSceneManager.OpenScene(GameScene);
            EditorApplication.isPlaying = true;
        }

        static void Restart(PlaygroundLayout layout)
        {
            Save(layout);
            SessionState.SetBool(Playground.StartKey, true);
            Playground.tool = Playground.Tool.Jogar;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
