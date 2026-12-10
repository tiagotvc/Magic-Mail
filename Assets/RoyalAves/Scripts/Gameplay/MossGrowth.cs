// Crescimento do musgo: no fim de cada jogada em que o jogador NÃO tirou nenhum musgo, um musgo do tabuleiro cresce
// para uma casa vizinha (em cruz) e engole a peça que estava lá. Tirar pelo menos um musgo na jogada segura o
// crescimento naquela jogada. O objetivo de musgo sobe junto (cada casa nova conta).
//
// Em quais fases o musgo cresce: Assets/RoyalAves/Resources/RoyalAvesMoss.asset (MossGrowthConfig). Sem o asset, o
// musgo fica parado em todas as fases.
using System.Collections.Generic;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public static class MossGrowth
    {
#if UNITY_EDITOR
        /// Só no editor: força o crescimento ligado ("on") ou desligado ("off") nesta entrada no Play, para o teste.
        public const string EditorOverrideKey = "MagicMail.Moss.Growth";
#endif

        static readonly List<MossLayer> active = new List<MossLayer>();
        static MossGrowthConfig config;
        static bool configLoaded, clearedThisMove;
        static int quietMoves;

        /// true enquanto uma casa nova está sendo criada pelo crescimento (o musgo novo nasce animado).
        public static bool IsGrowing { get; private set; }

        public static void Register(MossLayer moss) { if (!active.Contains(moss)) active.Add(moss); }
        public static void Unregister(MossLayer moss) => active.Remove(moss);
        /// O jogador tirou um musgo nesta jogada: ele não cresce no fim dela.
        public static void NotifyCleared() => clearedThisMove = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            active.Clear();
            config = null;
            configLoaded = clearedThisMove = IsGrowing = false;
            quietMoves = 0;
            LevelManager.OnTurnEnd -= OnTurnEnd;
            LevelManager.OnTurnEnd += OnTurnEnd;
            LevelManager.OnEnterGame -= OnEnterGame;
            LevelManager.OnEnterGame += OnEnterGame;
        }

        static void OnEnterGame()
        {
            clearedThisMove = false;
            quietMoves = 0;
        }

        static bool GrowsIn(int level)
        {
#if UNITY_EDITOR
            var forced = UnityEditor.SessionState.GetString(EditorOverrideKey, "");
            if (forced == "on") return true;
            if (forced == "off") return false;
#endif
            if (!configLoaded)
            {
                config = Resources.Load<MossGrowthConfig>(MossGrowthConfig.ResourcePath);
                configLoaded = true;
            }
            return config != null && config.GrowsIn(level);
        }

        static void OnTurnEnd()
        {
            var cleared = clearedThisMove;
            clearedThisMove = false;
            var manager = LevelManager.THIS;
            if (manager == null || manager.gameStatus != GameState.Playing || active.Count == 0) return;
            if (!GrowsIn(manager.currentLevel)) return;
            if (cleared) { quietMoves = 0; return; }
            quietMoves++;
            if (quietMoves < (config != null ? config.movesPerGrowth : 1)) return;
            quietMoves = 0;

            // Todas as casas vizinhas de algum musgo que podem ser tomadas; sorteia uma.
            var targets = new List<Square>();
            foreach (var moss in active)
            {
                if (moss == null || !moss.IsOnBoard(manager.field)) continue;
                foreach (var neighbour in moss.Cell.GetAllNeghborsCross())
                    if (CanTake(neighbour) && !targets.Contains(neighbour)) targets.Add(neighbour);
            }
            if (targets.Count == 0) return;
            Take(targets[Random.Range(0, targets.Count)], manager);
        }

        // O musgo só toma casa com peça comum parada (com ou sem grama embaixo). Não toma power-up, caixa nem buraco.
        static bool CanTake(Square cell)
        {
            if (cell == null || !cell.CanGoInto()) return false;
            if (cell.type != SquareTypes.EmptySquare && cell.type != SquareTypes.SugarSquare) return false;
            var item = cell.Item;
            return item != null && item.currentType == ItemsTypes.NONE && !item.falling && !item.destroying;
        }

        // O mesmo caminho do bloco que cresce do motor (ThrivingBlock): cria o obstáculo na casa e tira a peça.
        static void Take(Square cell, LevelManager manager)
        {
            var item = cell.Item;
            IsGrowing = true;
            try { cell.CreateObstacle(MossLayer.BlockType, 1); }
            finally { IsGrowing = false; }
            if (item != null) Object.Destroy(item.gameObject);
            if (AI.THIS != null) manager.StartCoroutine(AI.THIS.CheckPossibleCombines());
        }
    }
}
