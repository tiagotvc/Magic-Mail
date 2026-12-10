// Folhagem (cobertura de cima): monta o prefab do bloco (Resources/Blocks/22) e o tabuleiro de teste, jogado pelo
// Playground (não entra na campanha nem na contagem de fases). Pode rodar de novo: só regrava o prefab e o tabuleiro.
// O objetivo "Foliage" (remover a folhagem) reconhece a casa pela imagem foliage.png, que continua a mesma.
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
    public static class FoliageTools
    {
        const string Menu = "Royal Aves/Elementos/Folhagem/";
        public const string ArtPath = RoyalAvesAssetImporter.FoliageAsset;
        // O motor carrega o bloco por Resources "Blocks/<nome do tipo>"; o tipo da folhagem ainda não tem nome (ver FoliageLayer.BlockType).
        public const string PrefabPath = "Assets/RoyalAves/Resources/Blocks/22.prefab";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/FoliageTestLayout.asset";
        // Fase 8x8 de onde vêm cores, fundo e pontuação do teste.
        const int TemplateLevel = 23;
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";

        // F = folhagem (com peça embaixo), . = peça à vista.
        static readonly string[] TestLayout =
        {
            "........",
            "..FFFF..",
            ".FFFFFF.",
            ".FFFFFF.",
            ".FFFFFF.",
            "..FFFF..",
            "........",
            "F......F",
        };

        public static Sprite Art => AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);

        [MenuItem(Menu + "Preparar folhagem (prefab e fase de teste)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare a folhagem fora do Play Mode.");
            AssetDatabase.ImportAsset(ArtPath, ImportAssetOptions.ForceSynchronousImport);
            if (Art == null) throw new InvalidOperationException("Imagem da folhagem ausente: " + ArtPath);
            BuildPrefab();
            BuildTestLayout();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Folhagem] Pronto: prefab em {PrefabPath} e tabuleiro de teste em {TestLayoutPath}. Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        static GameObject BuildPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = new GameObject(Path.GetFileNameWithoutExtension(PrefabPath)) { layer = 10 };
            try
            {
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = Art;
                // Por cima das peças (esconde a peça da casa) e abaixo do slime (8).
                renderer.sortingOrder = 7;
                var square = root.AddComponent<Square>();
                square.type = FoliageLayer.BlockType;
                // A peça de baixo continua no jogo: entra, sai e combina por trás da folhagem.
                square.canMoveIn = true;
                square.canMoveOut = true;
                square.aboveItem = true;
                // O motor não remove esta camada sozinho: quem percebe o golpe e remove é o FoliageLayer.
                square.cannotBeDestroy = true;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                // abaixo do slime (7) na pilha de camadas da casa
                root.AddComponent<BindLayer>().order = 6;
                root.AddComponent<FoliageLayer>();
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
                var foliage = TestLayout[row][col] == 'F';
                cell.position = new Vector2Int(col, row);
                cell.blocks.Clear();
                cell.blocks.Add(new SquareTypeLayer { squareType = SquareTypes.EmptySquare });
                if (foliage) cell.blocks.Add(new SquareTypeLayer { squareType = FoliageLayer.BlockType });
                cell.block = foliage ? FoliageLayer.BlockType : SquareTypes.EmptySquare;
                cell.blockLayer = 1;
                cell.obstacle = SquareTypes.NONE;
                cell.spawners.Clear();
                cell.item = new ItemForEditor();
                // A folhagem não tapa a casa: as peças entram só pela linha de cima.
                cell.enterSquare = row == 0;
            }
            field.frankingMachines.Clear();
            // Um foguete e uma dinamite já no tabuleiro, para testar power-up acertando a folhagem.
            Special(field, cols, 0, 3, ItemsTypes.HORIZONTAL_STRIPED);
            Special(field, cols, 4, 6, ItemsTypes.PACKAGE);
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
                throw new InvalidOperationException("Rode antes: " + Menu + "Preparar folhagem (prefab e fase de teste).");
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
