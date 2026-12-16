// Saldo e regras do Coin Bank (ver CoinBankSettings). Guarda tudo em PlayerPrefs (vai para a nuvem pelo SaveGame).
//   AddWin()  -> chamada na vitória (modal de fim de fase): põe as moedas da fase no cofre.
//   Redeem()  -> chamada pela loja quando a compra do Coin Bank é confirmada: entrega as moedas e esvazia.
using System;
using System.Globalization;
using RoyalAves.Save;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Meta
{
    public static class CoinBankState
    {
        const string BalanceKey = "royal-coinbank-balance";
        const string StartedKey = "royal-coinbank-started";   // 1 = o cofre já recebeu as moedas iniciais
        const string ShownKey = "royal-coinbank-shown";       // dia (yyyy-MM-dd) em que a modal abriu sozinha

        /// Saldo, cheio, compra liberada... mudou.
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            Changed = null;
            SaveGame.RegisterIntKeys(BalanceKey, StartedKey);
            SaveGame.RegisterKeys(ShownKey);
        }

        static CoinBankSettings S => CoinBankSettings.Instance;

        public static int Balance
        {
            get
            {
                if (PlayerPrefs.GetInt(StartedKey, 0) == 0)
                {
                    PlayerPrefs.SetInt(StartedKey, 1);
                    PlayerPrefs.SetInt(BalanceKey, Mathf.Min(S.startCoins, S.capacity));
                }
                return Mathf.Clamp(PlayerPrefs.GetInt(BalanceKey, 0), 0, S.capacity);
            }
        }

        public static int Capacity => S.capacity;
        public static bool IsFull => Balance >= S.capacity;
        public static bool CanBuy => Balance >= Mathf.Max(1, S.minToBuy);
        public static string ProductId => S.productId;

        /// Preço da loja (ou o de reserva enquanto ela não responde).
        public static string Price => RoyalShop.Store?.PriceOf(S.productId) ?? S.fallbackPrice;

        /// Vitória: põe as moedas da fase no cofre. Devolve quantas entraram (0 se já estava cheio).
        public static int AddWin()
        {
            var before = Balance;
            var after = Mathf.Min(S.capacity, before + S.coinsPerWin);
            if (after == before) return 0;
            PlayerPrefs.SetInt(BalanceKey, after);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return after - before;
        }

        /// Compra confirmada pela loja: o jogador recebe todas as moedas do cofre e ele volta ao começo.
        public static int Redeem()
        {
            var coins = Balance;
            if (coins > 0 && InitScript.Instance != null) InitScript.Instance.AddGems(coins);
            PlayerPrefs.SetInt(BalanceKey, Mathf.Min(S.startCoins, S.capacity));
            PlayerPrefs.Save();
            Changed?.Invoke();
            Redeemed?.Invoke(coins);
            return coins;
        }

        /// Moedas entregues por uma compra (para a modal animar).
        public static event Action<int> Redeemed;

        // ------------------------------------------------------------------------------------------ modal automática

        static string TodayStamp => DailyRewardState.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// Abre sozinha uma vez por dia, no primeiro login (depois da recompensa diária).
        public static bool ShouldAutoOpen => PlayerPrefs.GetString(ShownKey, "") != TodayStamp;

        public static void MarkAutoOpened() { PlayerPrefs.SetString(ShownKey, TodayStamp); PlayerPrefs.Save(); }

        // ------------------------------------------------------------------------------------------ texto

        /// 4000 -> "4.000" (pt) / "4,000" (en).
        public static string Format(int coins)
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            return coins.ToString("#,0", CultureInfo.GetCultureInfo(pt ? "pt-BR" : "en-US"));
        }

        // ------------------------------------------------------------------------------------------ testes

        public static void DebugSet(int coins)
        {
            PlayerPrefs.SetInt(StartedKey, 1);
            PlayerPrefs.SetInt(BalanceKey, Mathf.Clamp(coins, 0, S.capacity));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void DebugReset()
        {
            PlayerPrefs.DeleteKey(BalanceKey); PlayerPrefs.DeleteKey(StartedKey); PlayerPrefs.DeleteKey(ShownKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
