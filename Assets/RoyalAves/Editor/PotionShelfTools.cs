// Armário de poções: monta os prefabs dos blocos (Resources/Blocks/28 a 32, um por cor) e o tabuleiro de teste, jogado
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
    public static class PotionShelfTools
    {
        const string Menu = "Royal Aves/Elementos/Armário de poções/";
        public const string Art = "Assets/RoyalAves/Art/Obstacles/Color/PotionShelf/";
        public const string PrefabFolder = "Assets/RoyalAves/Resources/Blocks/";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/PotionShelfTestLayout.asset";
        static readonly string[] Files = { "red", "yellow", "green", "blue", "purple" };
        // Fase 8x8 de onde vêm cores, fundo e pontuação do teste.
        const int TemplateLevel = 23;
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";

        // R = armário vermelho, Y = amarelo, . = peça.
        static readonly string[] TestLayout =
        {
            "........",
            ".RR..YY.",
            ".RR..YY.",
            "........",
            "........",
            "...RR...",
            "...RR...",
            "........",
        };

        public static Sprite Cabinet => LoadSprite("cabinet.png");
        public static Sprite Potion(int kind) => LoadSprite("potion-" + Files[kind] + ".png");
        /// Poção de várias cores: o ícone do objetivo.
        public static Sprite Rainbow => LoadSprite("potion-rainbow.png");
        public static Sprite[] Potions => Enumerable.Range(0, Files.Length).Select(Potion).ToArray();

        static Sprite LoadSprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file);

        [MenuItem(Menu + "Preparar armário (prefabs e fase de teste)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare o armário fora do Play Mode.");
            foreach (var file in Directory.GetFiles(Art, "*.png")) AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceSynchronousImport);
            if (Cabinet == null || Potions.Any(p => p == null))
                throw new InvalidOperationException("Imagens do armário ausentes em " + Art);
            for (var kind = 0; kind < Files.Length; kind++) BuildPrefab(kind);
            BuildTestLayout();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Armário de poções] Pronto: prefabs 28 a 32 em {PrefabFolder} e tabuleiro de teste em {TestLayoutPath}. Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        static void BuildPrefab(int kind)
        {
            Directory.CreateDirectory(PrefabFolder);
            var type = PotionShelfLayer.TypeOf(kind);
            var path = PrefabFolder + (int)type + ".prefab";
            var root = new GameObject(((int)type).ToString()) { layer = 10 };
            try
            {
                // O sprite desta camada não é desenhado no jogo (o dono do bloco 2x2 desenha o móvel): serve para o editor
                // de fases mostrar o ícone da cor.
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = Potion(kind);
                renderer.sortingOrder = 6;
                var square = root.AddComponent<Square>();
                square.type = type;
                square.canMoveIn = false;
                square.canMoveOut = false;
                square.aboveItem = false;
                // O motor não remove esta camada: quem tira é o PotionShelfLayer, no terceiro par.
                square.cannotBeDestroy = true;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                root.AddComponent<BindLayer>().order = 6;
                var shelf = root.AddComponent<PotionShelfLayer>();
                shelf.Cabinet = Cabinet; shelf.Potions = Potions;
                shelf.SlotColors = Enumerable.Repeat(kind, PotionShelfLayer.Slots).ToArray();
                // Desligado de propósito: é por ele que o motor entrega o golpe, com a casa de onde veio.
                root.AddComponent<SortingSignalCell>().enabled = false;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // Tabuleiro de teste: mesmo formato do tabuleiro da janela do Playground, num asset separado (o da janela não é tocado).
        static void BuildTestLayout()
        {
            var source = LoadingManager.LoadlLevel(TemplateLevel, "Levels/Level_");
            if (source == null) throw new InvalidOperationException("Fase modelo ausente: " + TemplateLevel);
            var data = Playground.Clone(source);
            data.fields = data.fields.Take(1).ToList();
            data.currentSublevelIndex = data.selectedTutorial = 0;
            data.colorLimit = 4;   // roxo, verde, amarelo e vermelho: as cores dos dois armários entram
            var field = data.fields[0];
            int rows = TestLayout.Length, cols = TestLayout[0].Length;
            if (field.maxRows != rows || field.maxCols != cols)
                throw new InvalidOperationException($"A fase modelo precisa ser {cols}x{rows}.");

            for (var row = 0; row < rows; row++)
            for (var col = 0; col < cols; col++)
            {
                var cell = field.levelSquares[row * cols + col];
                var mark = TestLayout[row][col];
                var shelf = mark != '.';
                var type = PotionShelfLayer.TypeOf(mark == 'Y' ? 1 : 0);
                cell.position = new Vector2Int(col, row);
                cell.blocks.Clear();
                cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
                if (shelf) cell.blocks.Add(new SquareTypeLayer { squareType = type });
                cell.block = shelf ? type : SquareTypes.EmptySquare;
                cell.blockLayer = 1;
                cell.obstacle = SquareTypes.NONE;
                cell.spawners.Clear();
                cell.item = new ItemForEditor();
                // Entrada de peças: casa com peça cuja casa de cima não tem peça (mesma regra das fases da campanha).
                cell.enterSquare = !shelf && (row == 0 || TestLayout[row - 1][col] != '.');
            }
            field.frankingMachines.Clear();
            // Um foguete e uma dinamite já no tabuleiro, para testar power-up acertando o armário.
            Special(field, cols, 3, 2, ItemsTypes.VERTICAL_STRIPED);
            Special(field, cols, 5, 4, ItemsTypes.PACKAGE);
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
                throw new InvalidOperationException("Rode antes: " + Menu + "Preparar armário (prefabs e fase de teste).");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // O mesmo caminho do botão Jogar da janela do Playground, com o tabuleiro de teste no lugar do da janela.
            SessionState.SetString(Playground.OverrideLayoutKey, TestLayoutPath);
            SessionState.SetBool(Playground.EnabledKey, true);
            SessionState.SetBool(Playground.StartKey, true);
            Playground.tool = Playground.Tool.Jogar;
            EditorSceneManager.OpenScene(GameScene);
            EditorApplication.isPlaying = true;
        }
    }
}
