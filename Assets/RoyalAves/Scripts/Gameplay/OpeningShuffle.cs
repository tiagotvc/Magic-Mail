// Fase que começa sem nenhuma jogada possível: o jogo ficava parado para sempre.
// Toda fase começa no estado "Tutorial" e só passa a "Playing" depois da primeira jogada; o embaralhar do motor
// (LevelManager.NoMatches) só age em "Playing". Sem jogada possível não há primeira jogada, então ele nunca embaralhava.
// Aqui: com o tabuleiro parado no começo da fase e nenhuma troca que forme combinação (nem power-up para tocar), a fase
// passa a "Playing" e o motor embaralha do jeito dele. Não mexe no motor: só chama o que ele já expõe.
using RoyalAves.Effects;
using RoyalAves.Meta;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public sealed class OpeningShuffle : MonoBehaviour
    {
        /// Quanto tempo o tabuleiro precisa ficar parado, sem jogada possível, antes de embaralhar.
        public static float CalmSeconds = 1.2f;
        const float Interval = 0.3f;

        static OpeningShuffle instance;
        float next, calmSince = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (instance != null) return;
            var holder = new GameObject("Embaralhar na abertura") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<OpeningShuffle>();
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Interval;
            if (!Stuck()) { calmSince = -1f; return; }
            if (calmSince < 0f) { calmSince = Time.unscaledTime; return; }
            if (Time.unscaledTime - calmSince < CalmSeconds) return;
            calmSince = -1f;
            var level = LevelManager.THIS;
            level.gameStatus = GameState.Playing;
            level.NoMatches();
        }

        // Começo da fase, tudo parado, nenhuma tela por cima, e nada que o jogador possa fazer no tabuleiro.
        static bool Stuck()
        {
            var level = LevelManager.THIS;
            if (level == null || level.gameStatus != GameState.Tutorial || level.field == null || level.levelData == null) return false;
            if (level.DragBlocked || level.findMatchesStarted || level.StopFall || Time.timeScale <= 0f) return false;
            if (BoosterIntroScreen.IsOpen || ObstacleHint.IsActive) return false;
            var any = false;
            foreach (var item in level.field.GetItems())
            {
                if (item == null) continue;
                if (item.falling || item.needFall || item.destroying) return false;
                any = true;
            }
            if (!any || AI.HasUsablePowerUp()) return false;
            return HintMoveFinder.FindAll().Count == 0;
        }
    }
}
