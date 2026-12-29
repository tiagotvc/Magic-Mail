// Batalha (protótipo): fase de teste 9x7 jogada pelo Playground, com a zona de combate por cima (BattleArena).
// Não entra na campanha nem na contagem de fases. Pode rodar de novo.
using System;
using System.IO;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class BattleTools
    {
        const string Menu = "Royal Magic/Batalha/";
        public const string TestLayoutPath = "Assets/RoyalAves/Laboratory/Playground/BattleTestLayout.asset";
        const int TemplateLevel = 23;      // de onde vêm cores, fundo e pontuação
        const string GameScene = "Assets/SweetSugar/Scenes/game.unity";
        public const int Cols = 9, Rows = 7, Moves = 25;

        [MenuItem(Menu + "Preparar fase de teste")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Prepare a batalha fora do Play Mode.");
            var source = LoadingManager.LoadlLevel(TemplateLevel, "Levels/Level_");
            if (source == null) throw new InvalidOperationException("Fase modelo ausente: " + TemplateLevel);
            var data = Playground.Clone(source);
            data.fields = data.fields.Take(1).ToList();
            data.currentSublevelIndex = data.selectedTutorial = 0;
            var field = data.fields[0];
            var model = field.levelSquares.First(cell => cell != null);
            field.maxCols = Cols; field.maxRows = Rows;
            var cells = new SquareBlocks[Mathf.Max(81, Cols * Rows)];
            var none = new Vector2Int(-1, -1);
            for (var i = 0; i < cells.Length; i++)
            {
                int row = i / Cols, col = i % Cols;
                var cell = model.DeepCopy();
                cell.position = new Vector2Int(col, row);
                cell.blocks = new System.Collections.Generic.List<SquareTypeLayer> { new SquareTypeLayer { squareType = SquareTypes.EmptySquare } };
                cell.block = SquareTypes.EmptySquare; cell.blockLayer = 1;
                cell.obstacle = SquareTypes.NONE;
                cell.spawners = new System.Collections.Generic.List<SingleSpawn>();
                cell.item = new ItemForEditor();
                cell.direction = Vector2.down;
                cell.startWithoutItem = false;
                cell.separatorIndexes = new bool[4];
                cell.isEnterTeleport = false;
                cell.teleportCoordinatesLinked = cell.teleportCoordinatesLinkedBack = none;
                cell.enterSquare = row == 0;
                cells[i] = cell;
            }
            field.levelSquares = cells;
            field.frankingMachines.Clear();
            field.layers = 1;

            Directory.CreateDirectory(Path.GetDirectoryName(TestLayoutPath));
            var layout = AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(TestLayoutPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<PlaygroundLayout>();
                AssetDatabase.CreateAsset(layout, TestLayoutPath);
            }
            layout.levelData = data;
            layout.baseLevel = TemplateLevel;
            layout.moves = Moves;
            layout.noEnd = true;      // quem decide vitória e derrota é a batalha
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Batalha] Pronto: tabuleiro de teste em {TestLayoutPath}. Para ver: menu " + Menu + "Jogar fase de teste.");
        }

        [MenuItem(Menu + "Jogar fase de teste")]
        public static void PlayTestLevel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Saia do Play antes.");
            if (AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(TestLayoutPath) == null) Build();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Playground.OverrideLayoutKey, TestLayoutPath);
            SessionState.SetBool(Playground.EnabledKey, true);
            SessionState.SetBool(Playground.StartKey, true);
            SessionState.SetBool(BattleSetup.EnabledKey, true);
            Playground.tool = Playground.Tool.Jogar;
            EditorSceneManager.OpenScene(GameScene);
            EditorApplication.isPlaying = true;
        }

        // Teste dos atributos enquanto as coleções não existem: cada clique equipa a próxima varinha / o próximo familiar.
        [MenuItem(Menu + "Trocar varinha de teste")]
        public static void NextWand() { RoyalAves.Meta.PlayerStats.Wand = Next(RoyalAves.Meta.PlayerStats.Wands.Keys.ToArray(), RoyalAves.Meta.PlayerStats.Wand); Report(); }
        [MenuItem(Menu + "Trocar familiar de teste")]
        public static void NextPet() { RoyalAves.Meta.PlayerStats.Pet = Next(RoyalAves.Meta.PlayerStats.Pets.Keys.ToArray(), RoyalAves.Meta.PlayerStats.Pet); Report(); }
        static string Next(string[] ids, string current) { var i = Array.IndexOf(ids, current) + 1; return i >= ids.Length ? "" : ids[i]; }
        static void Report()
        {
            Debug.Log($"[Batalha] Varinha: '{RoyalAves.Meta.PlayerStats.Wand}', familiar: '{RoyalAves.Meta.PlayerStats.Pet}'. Dano +{RoyalAves.Meta.PlayerStats.Percent(RoyalAves.Meta.StatKind.Damage)}%, sorte +{RoyalAves.Meta.PlayerStats.Percent(RoyalAves.Meta.StatKind.Luck)}%, moedas +{RoyalAves.Meta.PlayerStats.Percent(RoyalAves.Meta.StatKind.Coins)}%.");
        }

        // Ao sair do Play a batalha desliga, para as outras fases e testes voltarem ao normal.
        [InitializeOnLoadMethod]
        static void Watch()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(BattleSetup.EnabledKey, false)) return;
                SessionState.SetBool(BattleSetup.EnabledKey, false);
                if (SessionState.GetString(Playground.OverrideLayoutKey, "") == TestLayoutPath) SessionState.SetString(Playground.OverrideLayoutKey, "");
            };
        }
    }
}
