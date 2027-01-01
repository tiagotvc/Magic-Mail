// Caixote colorido: monta os prefabs dos blocos (Resources/Blocks/33 a 37, um por cor) e o tabuleiro de teste, jogado
// pelo Playground (não entra na campanha nem na contagem de fases). Pode rodar de novo.
using System;
using System.IO;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class ColorCrateTools
    {
        const string Menu = "Royal Aves/Elementos/Caixote colorido/";
        public const string Art = "Assets/RoyalAves/Art/Obstacles/Color/Crates/";
        public const string PrefabFolder = "Assets/RoyalAves/Resources/Blocks/";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/ColorCrateTestLayout.asset";
        static readonly string[] Files = { "red", "yellow", "green", "blue", "purple" };
        // Fase 8x8 de onde vêm cores, fundo e pontuação do teste.
        const int TemplateLevel = 23;
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";

        // Casas do teste: coluna, linha, cor (0 rosa, 1 amarelo, 2 verde) e camadas.
        static readonly (int col, int row, int kind, int layers)[] Crates =
        {
            (1, 2, 0, 4), (2, 2, 0, 3), (5, 2, 1, 3), (6, 2, 1, 4),
            (1, 5, 0, 1), (3, 5, 2, 2), (4, 5, 2, 2), (6, 5, 1, 1),
        };

        public static Sprite State(int kind, int layers) => LoadSprite("crate-" + Files[kind] + "-" + layers + ".png");
        public static Sprite[] States(int kind) => Enumerable.Range(1, ColorCrateLayer.MaxLayers).Select(i => State(kind, i)).ToArray();
        public static Sprite Plank(int kind) => LoadSprite("plank-" + Files[kind] + ".png");
        /// Caixote de várias cores: só o ícone do objetivo.
        public static Sprite Rainbow => LoadSprite("crate-multi.png");

        static Sprite LoadSprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file);

        [MenuItem(Menu + "Preparar caixotes (prefabs e fase de teste)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare os caixotes fora do Play Mode.");
            foreach (var file in Directory.GetFiles(Art, "*.png")) AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceSynchronousImport);
            if (Rainbow == null || Enumerable.Range(0, Files.Length).Any(k => Plank(k) == null || States(k).Any(s => s == null)))
                throw new InvalidOperationException("Imagens dos caixotes coloridos ausentes em " + Art);
            for (var kind = 0; kind < Files.Length; kind++) BuildPrefab(kind);
            BuildTestLayout();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Caixote colorido] Pronto: prefabs 33 a 37 em {PrefabFolder} e tabuleiro de teste em {TestLayoutPath}. Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        static void BuildPrefab(int kind)
        {
            Directory.CreateDirectory(PrefabFolder);
            var type = ColorCrateLayer.TypeOf(kind);
            var path = PrefabFolder + (int)type + ".prefab";
            var root = new GameObject(((int)type).ToString()) { layer = 10 };
            try
            {
                // No jogo o ColorCrateLayer desenha num filho do tamanho da casa; este sprite é o ícone no editor de fases.
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = State(kind, 1);
                renderer.sortingOrder = 6;
                var square = root.AddComponent<Square>();
                square.type = type;
                square.canMoveIn = false;
                square.canMoveOut = false;
                square.aboveItem = false;
                // O motor não remove esta camada: quem tira é o ColorCrateLayer, quando a cor bate.
                square.cannotBeDestroy = true;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                root.AddComponent<BindLayer>().order = 6;
                var crate = root.AddComponent<ColorCrateLayer>();
                crate.Kind = kind; crate.States = States(kind); crate.PlankArt = Plank(kind);
                // Desligado de propósito: é por ele que o motor entrega o golpe, com a casa de onde veio.
                root.AddComponent<SortingSignalCell>().enabled = false;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // Tabuleiro de teste: mesmo formato do tabuleiro da janela do Playground, num asset separado.
        static void BuildTestLayout()
        {
            var source = LoadingManager.LoadlLevel(TemplateLevel, "Levels/Level_");
            if (source == null) throw new InvalidOperationException("Fase modelo ausente: " + TemplateLevel);
            var data = Playground.Clone(source);
            data.fields = data.fields.Take(1).ToList();
            data.currentSublevelIndex = data.selectedTutorial = 0;
            data.colorLimit = 5;   // as cinco peças: o caixote verde precisa da poção verde
            var field = data.fields[0];
            int rows = field.maxRows, cols = field.maxCols;
            if (rows != 8 || cols != 8) throw new InvalidOperationException("A fase modelo precisa ser 8x8.");

            bool Taken(int c, int r) => Crates.Any(x => x.col == c && x.row == r);
            for (var row = 0; row < rows; row++)
            for (var col = 0; col < cols; col++)
            {
                var cell = field.levelSquares[row * cols + col];
                var crate = Crates.FirstOrDefault(x => x.col == col && x.row == row);
                cell.position = new Vector2Int(col, row);
                cell.blocks.Clear();
                cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
                for (var i = 0; i < crate.layers; i++) cell.blocks.Add(new SquareTypeLayer { squareType = ColorCrateLayer.TypeOf(crate.kind) });
                cell.block = crate.layers > 0 ? ColorCrateLayer.TypeOf(crate.kind) : SquareTypes.EmptySquare;
                cell.blockLayer = Mathf.Max(1, crate.layers);
                cell.obstacle = SquareTypes.NONE;
                cell.spawners.Clear();
                cell.item = new ItemForEditor();
                // Entrada de peças: casa com peça cuja casa de cima não tem peça.
                cell.enterSquare = crate.layers == 0 && (row == 0 || Taken(col, row - 1));
            }
            field.frankingMachines.Clear();
            // Um foguete e uma dinamite já no tabuleiro, para testar power-up nos caixotes.
            Special(field, cols, 3, 2, ItemsTypes.VERTICAL_STRIPED);
            Special(field, cols, 2, 5, ItemsTypes.PACKAGE);
            field.layers = field.levelSquares.Where(cell => cell != null).Max(cell => cell.blocks.Count);

            Directory.CreateDirectory(Path.GetDirectoryName(TestLayoutPath));
            var layout = AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(TestLayoutPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<PlaygroundLayout>();
                AssetDatabase.CreateAsset(layout, TestLayoutPath);
            }
            layout.levelData = data;
            layout.baseLevel = TemplateLevel;
            layout.moves = 60;
            layout.noEnd = true;
            EditorUtility.SetDirty(layout);
        }

        static void Special(FieldData field, int cols, int col, int row, ItemsTypes type) =>
            field.levelSquares[row * cols + col].item = new ItemForEditor
                { Item = Resources.Load<GameObject>("Items/" + type), ItemType = type, Color = 0 };

        [MenuItem(Menu + "Jogar fase de teste")]
        public static void PlayTestLevel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Saia do Play antes.");
            if (AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(TestLayoutPath) == null)
                throw new InvalidOperationException("Rode antes: " + Menu + "Preparar caixotes (prefabs e fase de teste).");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Playground.OverrideLayoutKey, TestLayoutPath);
            SessionState.SetBool(Playground.EnabledKey, true);
            SessionState.SetBool(Playground.StartKey, true);
            Playground.tool = Playground.Tool.Jogar;
            EditorSceneManager.OpenScene(GameScene);
            EditorApplication.isPlaying = true;
        }
    }
}
