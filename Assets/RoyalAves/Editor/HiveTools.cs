// Colmeia (gerador): monta o prefab do bloco (Resources/Blocks/27) e o tabuleiro de teste, jogado pelo Playground (não
// entra na campanha nem na contagem de fases). Pode rodar de novo: só regrava o prefab e o tabuleiro de teste.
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
    public static class HiveTools
    {
        const string Menu = "Royal Aves/Elementos/Colmeia/";
        public const string Art = "Assets/RoyalAves/Art/Obstacles/Generator/Hive/";
        // O motor carrega o bloco por Resources "Blocks/<nome do tipo>"; o tipo da colmeia ainda não tem nome (ver HiveLayer.BlockType).
        public const string PrefabPath = "Assets/RoyalAves/Resources/Blocks/27.prefab";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/HiveTestLayout.asset";
        // Fase 8x8 de onde vêm cores, fundo e pontuação do teste.
        const int TemplateLevel = 23;
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";

        // B = colmeia, . = peça.
        static readonly string[] TestLayout =
        {
            "........",
            "........",
            "..B..B..",
            "........",
            "........",
            "...BB...",
            "........",
            "B......B",
        };

        public static Sprite Hive => LoadSprite("hive.png");
        public static Sprite BeeBody => LoadSprite("bee-body.png");
        public static Sprite BeeBackWing => LoadSprite("bee-wing-back.png");
        public static Sprite BeeFrontWing => LoadSprite("bee-wing-front.png");

        static Sprite LoadSprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file);

        [MenuItem(Menu + "Preparar colmeia (prefab e fase de teste)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare a colmeia fora do Play Mode.");
            foreach (var file in Directory.GetFiles(Art, "*.png")) AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceSynchronousImport);
            if (Hive == null || BeeBody == null || BeeBackWing == null || BeeFrontWing == null)
                throw new InvalidOperationException("Imagens da colmeia ausentes em " + Art);
            BuildPrefab();
            BuildTestLayout();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Colmeia] Pronto: prefab em {PrefabPath} e tabuleiro de teste em {TestLayoutPath}. Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        static GameObject BuildPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = new GameObject(Path.GetFileNameWithoutExtension(PrefabPath)) { layer = 10 };
            try
            {
                // O sprite desta camada não é desenhado no jogo (HiveLayer desliga e desenha a colmeia presa pelo pé): serve
                // para o editor de fases mostrar o ícone.
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = Hive;
                renderer.sortingOrder = 6;
                var square = root.AddComponent<Square>();
                square.type = HiveLayer.BlockType;
                square.canMoveIn = false;
                square.canMoveOut = false;
                square.aboveItem = false;
                // O motor não remove esta camada: a colmeia fica no tabuleiro e o HiveLayer solta uma abelha a cada golpe.
                square.cannotBeDestroy = true;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                root.AddComponent<BindLayer>().order = 6;
                var hive = root.AddComponent<HiveLayer>();
                hive.Hive = Hive; hive.BeeBody = BeeBody; hive.BeeBackWing = BeeBackWing; hive.BeeFrontWing = BeeFrontWing;
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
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
            var field = data.fields[0];
            int rows = TestLayout.Length, cols = TestLayout[0].Length;
            if (field.maxRows != rows || field.maxCols != cols)
                throw new InvalidOperationException($"A fase modelo precisa ser {cols}x{rows}.");

            for (var row = 0; row < rows; row++)
            for (var col = 0; col < cols; col++)
            {
                var cell = field.levelSquares[row * cols + col];
                var hive = TestLayout[row][col] == 'B';
                cell.position = new Vector2Int(col, row);
                cell.blocks.Clear();
                cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
                if (hive) cell.blocks.Add(new SquareTypeLayer { squareType = HiveLayer.BlockType });
                cell.block = hive ? HiveLayer.BlockType : SquareTypes.EmptySquare;
                cell.blockLayer = 1;
                cell.obstacle = SquareTypes.NONE;
                cell.spawners.Clear();
                cell.item = new ItemForEditor();
                // Entrada de peças: casa com peça cuja casa de cima não tem peça (mesma regra das fases da campanha).
                cell.enterSquare = !hive && (row == 0 || TestLayout[row - 1][col] == 'B');
            }
            field.frankingMachines.Clear();
            // Um foguete e uma dinamite já no tabuleiro, para testar power-up acertando a colmeia.
            Special(field, cols, 3, 1, ItemsTypes.VERTICAL_STRIPED);
            Special(field, cols, 6, 6, ItemsTypes.PACKAGE);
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
                throw new InvalidOperationException("Rode antes: " + Menu + "Preparar colmeia (prefab e fase de teste).");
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
