// Playground: entrega ao jogo o tabuleiro montado na janela (Royal Aves > Playground) e guarda a ferramenta escolhida
// para mexer no tabuleiro durante a partida (transformar peça em power-up, trocar cor, destruir).
// O tabuleiro entra pelo mesmo caminho das fases (LoadingManager.LoadForPlay), com as metas que os bloqueadores
// presentes precisam para funcionar (a franqueadora só solta cartas com a meta de cartas, por exemplo).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public static class Playground
    {
        public const string EnabledKey = "MagicMail.Playground";
        public const string StartKey = "MagicMail.Playground.Start";
        public const string LayoutPath = "Assets/RoyalAves/Laboratory/Playground/PlaygroundLayout.asset";

        public static bool IsActive { get; private set; }
        /// true = tabuleiro livre (playground, fase de teste), que não é uma fase da campanha.
        public static bool IsTestLevel { get; private set; }
        static bool noEnd;
        /// true = a partida não termina (sem vitória nem derrota).
        public static bool NoEnd => IsActive && (noEnd || ForceNoEnd);
        /// Editor de fases: enquanto o tabuleiro está em modo edição a partida nunca termina.
        public static bool ForceNoEnd;

        public enum Tool { Jogar, PowerUp, Cor, Destruir }
        public static Tool tool = Tool.Jogar;
        public static ItemsTypes toolType = ItemsTypes.MULTICOLOR;
        public static int toolColor;

        // Meta que cada bloqueador precisa para funcionar (e para a partida ter o que cumprir).
        static readonly Dictionary<SquareTypes, string> BlockGoals = new Dictionary<SquareTypes, string>
        {
            { SquareTypes.SugarSquare, "SugarSquare" }, { SquareTypes.SolidBlock, "SolidBlock" }, { SquareTypes.IceBlock, "IceBlock" },
            { SquareTypes.MailCubby, "MailCubby" }, { SquareTypes.FrankingMachine, "MachineLetters" }, { SquareTypes.RoutePotions, "RoutePotions" },
            { SquareTypes.BagOpenings, "BagOpenings" }, { SquareTypes.EnchantedStone, "EnchantedStone" }, { SquareTypes.Inkwell, "Inkwell" },
            { SquareTypes.Safe, "Safe" }, { SquareTypes.SortingSignals, "SortingSignals" }, { MossLayer.BlockType, "Moss" },
        };

        public static PlaygroundLayout Layout => AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(LayoutPath);

        /// Tabuleiro pronto de um teste (ex.: musgo) jogado no lugar do montado na janela, só nesta entrada no Play.
        /// Guarda o caminho do asset; vazio = usa o da janela. Quem liga é responsável por limpar ao sair do Play.
        public const string OverrideLayoutKey = "MagicMail.Playground.OverrideLayout";
        static PlaygroundLayout PlayLayout
        {
            get
            {
                var path = SessionState.GetString(OverrideLayoutKey, "");
                var layout = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<PlaygroundLayout>(path);
                return layout != null ? layout : Layout;
            }
        }

        /// Cópia profunda (as listas de camadas das casas também): mexer na cópia nunca altera a fase original.
        public static LevelData Clone(LevelData source)
        {
            var copy = new LevelData(false, source.levelNum);
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(source), copy);
            return copy;
        }

        public static bool TryLoad(int number, out LevelData data)
        {
            IsActive = false;
            data = null;
            if (!SessionState.GetBool(EnabledKey, false)) return false;
            var layout = PlayLayout;
            if (layout == null || layout.levelData == null || layout.levelData.fields == null || layout.levelData.fields.Count == 0) return false;
            var copy = Clone(layout.levelData);
            copy.levelNum = Mathf.Max(1, layout.baseLevel);
            data = copy.DeepCopyForPlay(copy.levelNum);
            data.limit = Mathf.Max(1, layout.moves);
            data.CheckLayers();
            data.LoadTargetObject();
            // Com useLevelTargets valem os objetivos da fase da campanha (o motor carrega pelo número da fase).
            data.InitTargetObjects(true, layout.useLevelTargets ? null : BuildTargets(data));
            noEnd = layout.noEnd;
            IsTestLevel = !layout.useLevelTargets;
            IsActive = true;
            tool = Tool.Jogar;
            if (Object.FindObjectOfType<PlaygroundClicker>() == null)
                new GameObject("Playground (ferramentas)").AddComponent<PlaygroundClicker>();
            if (SessionState.GetBool(LevelStudio.EnabledKey, false) && Object.FindObjectOfType<LevelStudio>() == null)
                new GameObject("Editor de fases (pintura)").AddComponent<LevelStudio>();
            return true;
        }

        /// Metas da partida: uma para cada tipo de bloqueador no tabuleiro (e os ovos mágicos). Sem nenhum, a meta de estrelas.
        static TargetLevel BuildTargets(LevelData data)
        {
            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            var targets = ScriptableObject.CreateInstance<TargetLevel>();
            targets.hideFlags = HideFlags.HideAndDontSave;
            void Ensure(string goal)
            {
                var index = config.targets.FindIndex(t => t.name == goal);
                if (index >= 0) targets.AddTargetType(index, config);
            }
            var cells = data.fields.SelectMany(f => f.levelSquares).Where(c => c != null).ToList();
            foreach (var pair in BlockGoals)
                if (cells.Any(c => c.blocks.Any(b => b.squareType == pair.Key) || c.block == pair.Key || c.obstacle == pair.Key)) Ensure(pair.Value);
            if (cells.Any(c => c.item != null && c.item.ItemType == ItemsTypes.FLYING_LETTER)) Ensure("FlyingLetters");
            if (targets.targets == null || targets.targets.Count == 0) Ensure("Stars");
            return targets;
        }

        /// Aplica a ferramenta escolhida na peça clicada.
        public static void Apply(Item item)
        {
            if (item == null || item.destroying || item.square == null || LevelManager.THIS == null) return;
            switch (tool)
            {
                case Tool.PowerUp:
                    item.SetType(toolType, null, false);
                    break;
                case Tool.Cor:
                    if (item.currentType == ItemsTypes.NONE) item.color = toolColor;
                    break;
                case Tool.Destruir:
                    item.DestroyItem(true);
                    LevelManager.THIS.StartCoroutine(LevelManager.THIS.FindMatchDelay(0.1f));
                    break;
            }
        }
    }
}
#endif
