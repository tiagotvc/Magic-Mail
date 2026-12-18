// Regras e progresso da Recompensa Diária. Tudo no horário local do aparelho.
//
// SEMANA (os 7 cards): a semana vai de segunda a domingo. Cada dia em que o jogador entra ele pode resgatar o PRÓXIMO
// card (dia 1, depois o 2...). Dia sem login não volta: quem entra só no sábado e no domingo ganha os dias 1 e 2.
// Na segunda tudo recomeça do dia 1. Cards que já não dá mais tempo de alcançar nesta semana aparecem apagados.
//
// LOGIN DO MÊS (barra de cima): conta os dias do mês com pelo menos um login. Ao atingir a meta de cada baú
// (DailyRewardSettings.milestones) o baú fica pronto; tocar nele abre e sorteia moedas e power-ups pela raridade.
// O contador e os baús recomeçam no dia 1 de cada mês.
//
// Teste no editor: Royal Magic > Recompensa diária > Teste: avançar 1 dia (soma um dia ao relógio do jogo) / Zerar.
using System;
using System.Collections.Generic;
using System.Globalization;
using RoyalAves.Save;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI.Boost;
using UnityEngine;

namespace RoyalAves.Meta
{
    public static class DailyRewardState
    {
        public enum Slot { Claimed, Today, Upcoming, Missed }
        public enum Chest { Locked, Ready, Opened }

        /// Um prêmio já creditado (para a tela mostrar).
        public struct Grant
        {
            public bool coins;
            public BoostType type;
            public int amount;
            public int minutes;
        }

        const string WeekKey = "royal-daily-week";          // segunda-feira da semana atual (yyyy-MM-dd)
        const string ClaimedKey = "royal-daily-claimed";    // quantos cards já resgatados nesta semana (0..7)
        const string LastClaimKey = "royal-daily-last";     // dia do último resgate
        const string MonthKey = "royal-login-month";        // mês do contador (yyyy-MM)
        const string CountKey = "royal-login-count";        // dias com login neste mês
        const string LastLoginKey = "royal-login-last";     // último dia contado
        const string ChestsKey = "royal-login-chests";      // baús abertos neste mês (bits)
        const string DebugDaysKey = "royal-daily-debug-days"; // só editor/dev: dias somados ao relógio

        public const int DaysInWeek = 7;

        /// Algo mudou (resgate, baú aberto, virada do dia).
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSave() =>
            SaveGame.RegisterKeys(WeekKey, ClaimedKey, LastClaimKey, MonthKey, CountKey, LastLoginKey, ChestsKey);

        // ------------------------------------------------------------------------------------------ relógio

        public static DateTime Now
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return DateTime.Now.AddDays(PlayerPrefs.GetInt(DebugDaysKey, 0));
#else
                return DateTime.Now;
#endif
            }
        }

        public static DateTime Today => Now.Date;
        static string Stamp(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        /// Segunda-feira da semana atual (yyyy-MM-dd), para contadores semanais.
        public static string WeekStamp => Stamp(Monday(Today));
        static DateTime Monday(DateTime day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)).Date;

        /// Quanto falta para o dia acabar (meia-noite local).
        public static TimeSpan UntilTomorrow => Today.AddDays(1) - Now;

        /// Dias da semana que sobram DEPOIS de hoje (segunda = 6, domingo = 0).
        static int DaysLeftAfterToday => 6 - (((int)Today.DayOfWeek + 6) % 7);

        // ------------------------------------------------------------------------------------------ virada

        static string lastSynced;

        /// Acerta semana e mês e conta o login de hoje. Barato: pode ser chamado a cada quadro.
        public static void Sync()
        {
            var today = Stamp(Today);
            if (today == lastSynced) return;
            lastSynced = today;

            var week = Stamp(Monday(Today));
            if (PlayerPrefs.GetString(WeekKey, "") != week)
            {
                PlayerPrefs.SetString(WeekKey, week);
                PlayerPrefs.SetInt(ClaimedKey, 0);
            }
            var month = Today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            if (PlayerPrefs.GetString(MonthKey, "") != month)
            {
                PlayerPrefs.SetString(MonthKey, month);
                PlayerPrefs.SetInt(CountKey, 0);
                PlayerPrefs.SetInt(ChestsKey, 0);
            }
            if (PlayerPrefs.GetString(LastLoginKey, "") != today)
            {
                PlayerPrefs.SetString(LastLoginKey, today);
                PlayerPrefs.SetInt(CountKey, PlayerPrefs.GetInt(CountKey, 0) + 1);
            }
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------------------------------ semana

        public static int Claimed { get { Sync(); return Mathf.Clamp(PlayerPrefs.GetInt(ClaimedKey, 0), 0, DaysInWeek); } }

        public static bool ClaimedToday { get { Sync(); return PlayerPrefs.GetString(LastClaimKey, "") == Stamp(Today); } }

        public static bool CanClaimToday => !ClaimedToday && Claimed < DaysInWeek;

        public static Slot SlotAt(int index)
        {
            var claimed = Claimed;
            if (index < claimed) return Slot.Claimed;
            var canToday = CanClaimToday;
            if (index == claimed && canToday) return Slot.Today;
            var chances = DaysLeftAfterToday + (canToday ? 1 : 0);
            return index - claimed < chances ? Slot.Upcoming : Slot.Missed;
        }

        /// Resgata o card de hoje e credita os prêmios. Lista vazia se não havia o que resgatar.
        /// Resgata o card de hoje. multiplier 2 = "Dobrar" (depois do anúncio): 15 min viram 30, x1 vira x2.
        public static List<Grant> Claim(int multiplier = 1)
        {
            var grants = new List<Grant>();
            if (!CanClaimToday) return grants;
            var index = Claimed;
            multiplier = Mathf.Max(1, multiplier);
            foreach (var item in DailyRewardSettings.Instance.DayAt(index).items)
            {
                if (item == null) continue;
                if (item.Timed) { var m = item.minutes * multiplier; InfiniteBoosters.AddFor(item.type, m); grants.Add(new Grant { type = item.type, minutes = m, amount = 1 }); }
                else { var n = item.amount * multiplier; GiveBoost(item.type, n); grants.Add(new Grant { type = item.type, amount = n }); }
            }
            PlayerPrefs.SetInt(ClaimedKey, index + 1);
            PlayerPrefs.SetString(LastClaimKey, Stamp(Today));
            PlayerPrefs.Save();
            Changed?.Invoke();
            return grants;
        }

        // ------------------------------------------------------------------------------------------ mês

        public static int LoginsThisMonth { get { Sync(); return PlayerPrefs.GetInt(CountKey, 0); } }

        public static Chest ChestAt(int index)
        {
            var list = DailyRewardSettings.Instance.milestones;
            if (index < 0 || index >= list.Count) return Chest.Locked;
            if ((PlayerPrefs.GetInt(ChestsKey, 0) & (1 << index)) != 0) return Chest.Opened;
            return LoginsThisMonth >= list[index].Required(Today) ? Chest.Ready : Chest.Locked;
        }

        public static bool AnyChestReady
        {
            get
            {
                var count = DailyRewardSettings.Instance.milestones.Count;
                for (var i = 0; i < count; i++) if (ChestAt(i) == Chest.Ready) return true;
                return false;
            }
        }

        /// Abre o baú pronto: sorteia, credita e devolve o que saiu. Lista vazia se o baú não estava pronto.
        public static List<Grant> OpenChest(int index)
        {
            if (ChestAt(index) != Chest.Ready) return new List<Grant>();
            var m = DailyRewardSettings.Instance.milestones[index];
            var grants = Roll(m.coinsMin, m.coinsMax, m.powerUps, m.infiniteMinutes, m.pool);
            PlayerPrefs.SetInt(ChestsKey, PlayerPrefs.GetInt(ChestsKey, 0) | (1 << index));
            PlayerPrefs.Save();
            Changed?.Invoke();
            return grants;
        }

        /// Sorteia e credita os prêmios de um baú (login do mês e caixas da semana). Devolve o que saiu.
        internal static List<Grant> Roll(int coinsMin, int coinsMax, int powerUps, int infiniteMinutes, List<BoostType> pool)
        {
            var grants = new List<Grant>();
            var random = new System.Random();

            var coins = random.Next(Mathf.Min(coinsMin, coinsMax), Mathf.Max(coinsMin, coinsMax) + 1);
            if (coins > 0) { GiveCoins(coins); grants.Add(new Grant { coins = true, amount = coins }); }

            if (pool.Count > 0)
            {
                var counts = new Dictionary<BoostType, int>();
                for (var i = 0; i < powerUps; i++)
                {
                    var type = pool[random.Next(pool.Count)];
                    counts[type] = counts.TryGetValue(type, out var n) ? n + 1 : 1;
                }
                foreach (var pair in counts) { GiveBoost(pair.Key, pair.Value); grants.Add(new Grant { type = pair.Key, amount = pair.Value }); }
            }
            if (infiniteMinutes > 0)
            {
                var timed = new List<BoostType>();
                foreach (var type in pool) if (DailyRewardSettings.InfiniteCapable(type)) timed.Add(type);
                // o tempo ilimitado corre desde já: prefere um modificador que o jogador já possa usar
                var usable = timed.FindAll(type => PowerUpUnlocks.IsUnlocked(type, MetaProgress.NextLevel));
                if (usable.Count > 0) timed = usable;
                if (timed.Count == 0) timed.Add(BoostType.Stripes);
                var pick = timed[random.Next(timed.Count)];
                InfiniteBoosters.AddFor(pick, infiniteMinutes);
                grants.Add(new Grant { type = pick, amount = 1, minutes = infiniteMinutes });
            }
            return grants;
        }

        // ------------------------------------------------------------------------------------------ abertura sozinha

        /// Abre sozinha (uma vez por visita à tela inicial) enquanto o prêmio de hoje não foi resgatado.
        public static bool ShouldAutoOpen => CanClaimToday;

        // ------------------------------------------------------------------------------------------ créditos

        static void GiveBoost(BoostType type, int amount)
        {
            if (amount <= 0) return;
            if (InitScript.Instance != null) { InitScript.Instance.BuyBoost(type, 0, amount); return; }
            PlayerPrefs.SetInt(type.ToString(), PlayerPrefs.GetInt(type.ToString()) + amount);
            PlayerPrefs.Save();
        }

        static void GiveCoins(int amount)
        {
            if (InitScript.Instance != null) { InitScript.Instance.AddGems(amount); return; }
            InitScript.Gems = PlayerPrefs.GetInt("Gems") + amount;
            PlayerPrefs.SetInt("Gems", InitScript.Gems);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------------------------------ teste

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static void DebugAdvanceDay()
        {
            PlayerPrefs.SetInt(DebugDaysKey, PlayerPrefs.GetInt(DebugDaysKey, 0) + 1);
            PlayerPrefs.Save();
            lastSynced = null;
            Sync();
        }

        public static void DebugReset()
        {
            foreach (var key in new[] { WeekKey, ClaimedKey, LastClaimKey, MonthKey, CountKey, LastLoginKey, ChestsKey, DebugDaysKey })
                PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            lastSynced = null;
            Sync();
        }

        /// Soma logins ao mês (para testar os baús sem esperar).
        public static void DebugAddLogins(int count)
        {
            Sync();
            PlayerPrefs.SetInt(CountKey, PlayerPrefs.GetInt(CountKey, 0) + count);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
#endif
    }
}
