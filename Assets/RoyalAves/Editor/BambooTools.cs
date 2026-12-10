// Bambu (tipo coluna): monta o prefab do bloco (Resources/Blocks/25) e o tabuleiro de teste, jogado pelo Playground (não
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
    public static class BambooTools
    {
        const string Menu = "Royal Aves/Elementos/Bambu/";
        public const string Art = "Assets/RoyalAves/Art/Obstacles/Column/Bamboo/";
        // O motor carrega o bloco por Resources "Blocks/<nome do tipo>"; o tipo do bambu ainda não tem nome (ver BambooLayer.BlockType).
        public const string PrefabPath = "Assets/RoyalAves/Resources/Blocks/25.prefab";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/BambooTestLayout.asset";
        // Fase 8x8 de onde vêm cores, fundo e pontuação do teste.
        const int TemplateLevel = 23;
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";

        // B = bambu, . = peça. O bambu vai sempre da primeira à última coluna; a casa mais à direita é a da máquina.
        static readonly string[] TestLayout =
        {
            "........",
            "........",
            "BBBBBBBB",
            "........",
            "........",
            "........",
            "BBBBBBBB",
            "........",
        };

        public static Sprite Front => LoadSprite("bamboo-front.png");
        public static Sprite Middle => LoadSprite("bamboo-middle.png");
        public static Sprite Long => LoadSprite("bamboo-long.png");
        public static Sprite Ring => LoadSprite("bamboo-ring.png");
        public static Sprite Machine => LoadSprite("bamboo-machine.png");
        public static Sprite Teeth => LoadSprite("bamboo-teeth.png");

        static Sprite LoadSprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file);

        [MenuItem(Menu + "Preparar bambu (prefab e fase de teste)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare o bambu fora do Play Mode.");
            foreach (var file in Directory.GetFiles(Art, "*.png")) AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceSynchronousImport);
            var parts = new[] { Front, Middle, Long, Ring, Machine, Teeth };
            if (parts.Any(s => s == null))
                throw new InvalidOperationException("Imagens do bambu ausentes em " + Art);
            BuildPrefab();
            BuildTestLayout();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Bambu] Pronto: prefab em {PrefabPath} e tabuleiro de teste em {TestLayoutPath}. Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        static GameObject BuildPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = new GameObject(Path.GetFileNameWithoutExtension(PrefabPath)) { layer = 10 };
            try
            {
                // O sprite desta camada não é desenhado no jogo (BambooLayer desliga e desenha a fileira inteira): serve para o
                // editor de fases mostrar o ícone.
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = Middle;
                renderer.sortingOrder = 6;
                var square = root.AddComponent<Square>();
                square.type = BambooLayer.BlockType;
                square.canMoveIn = false;
                square.canMoveOut = false;
                square.aboveItem = false;
                // O motor não remove esta camada sozinho: quem conta os golpes e remove é o BambooLayer.
                square.cannotBeDestroy = true;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                root.AddComponent<BindLayer>().order = 6;
                var bamboo = root.AddComponent<BambooLayer>();
                bamboo.Front = Front; bamboo.Middle = Middle; bamboo.Long = Long; bamboo.Ring = Ring; bamboo.Machine = Machine; bamboo.Teeth = Teeth;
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
                var bamboo = TestLayout[row][col] == 'B';
                cell.position = new Vector2Int(col, row);
                cell.blocks.Clear();
                cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
                if (bamboo) cell.blocks.Add(new SquareTypeLayer { squareType = BambooLayer.BlockType });
                cell.block = bamboo ? BambooLayer.BlockType : SquareTypes.EmptySquare;
                cell.blockLayer = 1;
                cell.obstacle = SquareTypes.NONE;
                cell.spawners.Clear();
                cell.item = new ItemForEditor();
                // Entrada de peças: casa com peça cuja casa de cima não tem peça (mesma regra das fases da campanha).
                cell.enterSquare = !bamboo && (row == 0 || TestLayout[row - 1][col] == 'B');
            }
            field.frankingMachines.Clear();
            // Um foguete e uma dinamite já no tabuleiro, para testar power-up acertando o bambu.
            Special(field, cols, 3, 0, ItemsTypes.VERTICAL_STRIPED);
            Special(field, cols, 6, 4, ItemsTypes.PACKAGE);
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
                throw new InvalidOperationException("Rode antes: " + Menu + "Preparar bambu (prefab e fase de teste).");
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
