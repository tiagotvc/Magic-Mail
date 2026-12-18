// Caixas da semana: cada fase vencida soma 1 na barra da modal de vitória. Ao completar a barra o jogador ganha a caixa
// e a próxima começa do zero (as caixas e as metas ficam em WeeklyWinsSettings). A semana vai de segunda a domingo, no
// horário do aparelho (o mesmo relógio da recompensa diária); na segunda tudo recomeça da primeira caixa.
using System.Collections.Generic;
using RoyalAves.Save;
using UnityEngine;

namespace RoyalAves.Meta
{
    public static class WeeklyWinsState
    {
        const string WeekKey = "royal-weekwins-week";     // segunda-feira da semana contada (yyyy-MM-dd)
        const string CountKey = "royal-weekwins-count";   // vitórias nesta semana

        /// Onde o jogador está na barra.
        public struct Progress
        {
            public int step, wins, goal;
            public ChestRarity rarity;
            /// Todas as caixas da semana já foram ganhas.
            public bool allDone;
        }

        /// O que uma vitória mudou: a barra antes, a mesma barra depois, a próxima e os prêmios (null = não completou).
        public struct Win
        {
            public Progress before, after, next;
            public List<DailyRewardState.Grant> grants;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSave()
        {
            SaveGame.RegisterKeys(WeekKey);
            SaveGame.RegisterIntKeys(CountKey);
        }

        static int Count
        {
            get
            {
                var week = DailyRewardState.WeekStamp;
                if (PlayerPrefs.GetString(WeekKey, "") != week)
                {
                    PlayerPrefs.SetString(WeekKey, week);
                    PlayerPrefs.SetInt(CountKey, 0);
                }
                return Mathf.Max(0, PlayerPrefs.GetInt(CountKey, 0));
            }
        }

        public static Progress Current => At(Count);

        public static Progress At(int wins)
        {
            var steps = WeeklyWinsSettings.Instance.steps;
            for (var i = 0; i < steps.Count; i++)
            {
                var goal = Mathf.Max(1, steps[i].wins);
                if (wins < goal) return new Progress { step = i, wins = wins, goal = goal, rarity = steps[i].rarity };
                wins -= goal;
            }
            var last = steps.Count - 1;
            var full = Mathf.Max(1, steps[last].wins);
            return new Progress { step = last, wins = full, goal = full, rarity = steps[last].rarity, allDone = true };
        }

        /// Uma fase vencida. Se a barra completou, o prêmio já sai creditado (a tela só mostra).
        public static Win AddWin()
        {
            var count = Count;
            var before = At(count);
            if (before.allDone) return new Win { before = before, after = before, next = before };
            PlayerPrefs.SetInt(CountKey, count + 1);
            PlayerPrefs.Save();
            var after = before;
            after.wins++;
            var win = new Win { before = before, after = after, next = At(count + 1) };
            if (after.wins >= after.goal)
            {
                var s = WeeklyWinsSettings.Instance.steps[before.step];
                win.grants = DailyRewardState.Roll(s.coinsMin, s.coinsMax, s.powerUps, s.infiniteMinutes, s.pool);
            }
            return win;
        }

        // ------------------------------------------------------------------------------------------ testes

        public static int DebugCount => Count;

        public static void DebugSet(int wins)
        {
            PlayerPrefs.SetString(WeekKey, DailyRewardState.WeekStamp);
            PlayerPrefs.SetInt(CountKey, Mathf.Max(0, wins));
            PlayerPrefs.Save();
        }
    }
}
