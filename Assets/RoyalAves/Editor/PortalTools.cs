// Portais: tabuleiro de teste, jogado pelo Playground (não entra na campanha nem na contagem de fases). A lógica é a do
// motor e o visual é do PortalVisuals, então não há prefab de bloco. Pode rodar de novo.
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
    public static class PortalTools
    {
        const string Menu = "Royal Aves/Elementos/Portais/";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/PortalTestLayout.asset";
        // Fase 8x8 de onde vêm cores, fundo e pontuação do teste.
        const int TemplateLevel = 23;
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";

        // # = buraco. À esquerda, um vão de linha: a parte de baixo só recebe pelos portais. À direita, as colunas 5 e 6
        // descem até o fim e mandam as peças para a ilha das colunas 7 e 8.
        public static readonly string[] Shape =
        {
            "...#..##",
            "...#..##",
            "...#....",
            "####....",
            "...#....",
            "...#....",
            "...#....",
            "...#....",
        };
        /// Pares: casa de entrada e casa de saída (coluna, linha).
        public static readonly (Vector2Int from, Vector2Int to)[] Links =
        {
            (new Vector2Int(0, 2), new Vector2Int(0, 4)), (new Vector2Int(1, 2), new Vector2Int(1, 4)), (new Vector2Int(2, 2), new Vector2Int(2, 4)),
            (new Vector2Int(4, 7), new Vector2Int(6, 2)), (new Vector2Int(5, 7), new Vector2Int(7, 2)),
        };

        [MenuItem(Menu + "Preparar fase de teste")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare os portais fora do Play Mode.");
            foreach (var name in new[] { "portal-entry", "portal-exit" })
                AssetDatabase.ImportAsset("Assets/RoyalAves/Resources/Blockers/Portal/" + name + ".png", ImportAssetOptions.ForceSynchronousImport);
            BuildTestLayout();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Portais] Pronto: tabuleiro de teste em {TestLayoutPath}. Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        // Tabuleiro de teste: mesmo formato do tabuleiro da janela do Playground, num asset separado.
        static void BuildTestLayout()
        {
            var source = LoadingManager.LoadlLevel(TemplateLevel, "Levels/Level_");
            if (source == null) throw new InvalidOperationException("Fase modelo ausente: " + TemplateLevel);
            var data = Playground.Clone(source);
            data.fields = data.fields.Take(1).ToList();
            data.currentSublevelIndex = data.selectedTutorial = 0;
            data.colorLimit = 4;
            var field = data.fields[0];
            int rows = field.maxRows, cols = field.maxCols;
            if (rows != 8 || cols != 8) throw new InvalidOperationException("A fase modelo precisa ser 8x8.");

            var none = new Vector2Int(-1, -1);
            for (var row = 0; row < rows; row++)
            for (var col = 0; col < cols; col++)
            {
                var cell = field.levelSquares[row * cols + col];
                var hole = Shape[row][col] == '#';
                var type = hole ? SquareTypes.NONE : SquareTypes.EmptySquare;
                cell.position = new Vector2Int(col, row);
                cell.blocks.Clear();
                cell.blocks.Add(new SquareTypeLayer { squareType = type });
                cell.block = type;
                cell.blockLayer = 1;
                cell.obstacle = SquareTypes.NONE;
                cell.spawners.Clear();
                cell.item = new ItemForEditor();
                cell.direction = Vector2.down;
                cell.isEnterTeleport = false;
                cell.teleportCoordinatesLinked = cell.teleportCoordinatesLinkedBack = none;
                cell.enterSquare = !hole && (row == 0 || Shape[row - 1][col] == '#');
            }
            foreach (var (from, to) in Links)
            {
                var a = field.levelSquares[from.y * cols + from.x];
                var b = field.levelSquares[to.y * cols + to.x];
                a.isEnterTeleport = true; a.teleportCoordinatesLinked = to;
                b.teleportCoordinatesLinkedBack = from; b.enterSquare = false;
            }
            field.frankingMachines.Clear();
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

        [MenuItem(Menu + "Jogar fase de teste")]
        public static void PlayTestLevel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Saia do Play antes.");
            if (AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(TestLayoutPath) == null)
                throw new InvalidOperationException("Rode antes: " + Menu + "Preparar fase de teste.");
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
