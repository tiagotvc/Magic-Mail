// Arbusto: monta o prefab do bloco (Resources/Blocks/24) e o tabuleiro de teste, jogado pelo Playground (não entra na
// campanha nem na contagem de fases). O arbusto não tem objetivo próprio: o objetivo dele é a grama que ele espalha.
// Pode rodar de novo: só regrava o prefab e o tabuleiro de teste.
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
    public static class BushTools
    {
        const string Menu = "Royal Aves/Elementos/Arbusto/";
        public const string Art = "Assets/RoyalAves/Art/Obstacles/Bush/";
        // O motor carrega o bloco por Resources "Blocks/<nome do tipo>"; o tipo do arbusto ainda não tem nome (ver BushLayer.BlockType).
        public const string PrefabPath = "Assets/RoyalAves/Resources/Blocks/24.prefab";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/BushTestLayout.asset";
        // Fase 8x8 de onde vêm cores, fundo e pontuação do teste.
        const int TemplateLevel = 23;
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";

        // B = arbusto, . = peça. Um 2x2 no meio (com espaço para a grama 4x4) e outro encostado no canto.
        static readonly string[] TestLayout =
        {
            "........",
            "........",
            "........",
            "...BB...",
            "...BB...",
            "........",
            "BB......",
            "BB......",
        };

        public static Sprite Stage(int index) => LoadSprite("bush-stage-" + index + ".png");
        public static Sprite Niche => LoadSprite("bush-niche.png");

        static Sprite LoadSprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file);

        [MenuItem(Menu + "Preparar arbusto (prefab e fase de teste)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare o arbusto fora do Play Mode.");
            foreach (var file in Directory.GetFiles(Art, "*.png")) AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceSynchronousImport);
            var stages = Enumerable.Range(1, BushLayer.Hits).Select(Stage).ToArray();
            var niche = Niche;
            if (niche == null || stages.Any(s => s == null))
                throw new InvalidOperationException("Imagens do arbusto ausentes em " + Art);
            BuildPrefab(stages, niche);
            BuildTestLayout();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Arbusto] Pronto: prefab em {PrefabPath} e tabuleiro de teste em {TestLayoutPath}. Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        static GameObject BuildPrefab(Sprite[] stages, Sprite niche)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = new GameObject(Path.GetFileNameWithoutExtension(PrefabPath)) { layer = 10 };
            try
            {
                // O sprite desta camada não é desenhado no jogo (BushLayer desliga e desenha o bloco inteiro): serve para o
                // editor de fases mostrar o ícone.
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = stages[stages.Length - 1];
                renderer.sortingOrder = 6;
                var square = root.AddComponent<Square>();
                square.type = BushLayer.BlockType;
                square.canMoveIn = false;
                square.canMoveOut = false;
                square.aboveItem = false;
                // O motor não remove esta camada sozinho: quem conta os golpes e remove é o BushLayer.
                square.cannotBeDestroy = true;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                root.AddComponent<BindLayer>().order = 6;
                var bush = root.AddComponent<BushLayer>();
                bush.Stages = stages; bush.Niche = niche;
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
                var bush = TestLayout[row][col] == 'B';
                cell.position = new Vector2Int(col, row);
                cell.blocks.Clear();
                cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
                if (bush) cell.blocks.Add(new SquareTypeLayer { squareType = BushLayer.BlockType });
                cell.block = bush ? BushLayer.BlockType : SquareTypes.EmptySquare;
                cell.blockLayer = 1;
                cell.obstacle = SquareTypes.NONE;
                cell.spawners.Clear();
                cell.item = new ItemForEditor();
                // Entrada de peças: casa com peça cuja casa de cima não tem peça (mesma regra das fases da campanha).
                cell.enterSquare = !bush && (row == 0 || TestLayout[row - 1][col] == 'B');
            }
            field.frankingMachines.Clear();
            // Um foguete e uma dinamite já no tabuleiro, para testar power-up acertando o arbusto.
            Special(field, cols, 3, 1, ItemsTypes.VERTICAL_STRIPED);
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
                throw new InvalidOperationException("Rode antes: " + Menu + "Preparar arbusto (prefab e fase de teste).");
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
