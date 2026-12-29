// Boosters ilimitados por tempo (vendidos na loja, para os quatro, ou ganhos um a um na recompensa diária): enquanto durar, o jogador escolhe na pré-fase quais entram (foguete de
// fogos, dinamites, poção de cor) sem gastar o estoque. O limpa-linhas não tem botão na pré-fase e entra sempre.
// Usa os mesmos campos que a tela de pré-fase do motor preenche.
using System;
using System.Globalization;
using RoyalAves.Save;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI.Boost;
using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class InfiniteBoosters : MonoBehaviour
    {
        const string Key = "royal-shop-boosters-until"; // instante UTC (ticks) em que o tempo acaba
        static readonly BoostType[] Types = { BoostType.Stripes, BoostType.Packages, BoostType.MulticolorCandy, BoostType.Marmalade };

        readonly int[] stock = new int[4]; // estoque antes de a fase gastar
        readonly bool[] pending = new bool[4];
        static readonly System.Collections.Generic.HashSet<BoostType> chosen = new(); // vale até fechar o jogo

        public static bool IsChosen(BoostType type) => chosen.Contains(type);
        public static void Toggle(BoostType type) { if (!chosen.Remove(type)) chosen.Add(type); }

        /// Tempo do ilimitado da loja (vale para os quatro modificadores).
        public static TimeSpan Remaining => Left(Key);

        /// Tempo ilimitado de UM modificador: o maior entre o da loja e o próprio (ganho na recompensa diária, por exemplo).
        public static TimeSpan RemainingFor(BoostType type)
        {
            var own = Left(TypeKey(type));
            var shop = Remaining;
            return own > shop ? own : shop;
        }

        /// Algum dos quatro modificadores está ilimitado agora?
        public static bool AnyActive
        {
            get
            {
                foreach (var type in Types) if (RemainingFor(type) > TimeSpan.Zero) return true;
                return false;
            }
        }

        static string TypeKey(BoostType type) => "royal-infinite-" + type + "-until";

        static TimeSpan Left(string key)
        {
            long.TryParse(PlayerPrefs.GetString(key, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks);
            var left = ticks - DateTime.UtcNow.Ticks;
            return left > 0 ? TimeSpan.FromTicks(left) : TimeSpan.Zero;
        }

        static void Extend(string key, int minutes)
        {
            if (minutes <= 0) return;
            var until = DateTime.UtcNow + Left(key) + TimeSpan.FromMinutes(minutes);
            PlayerPrefs.SetString(key, until.Ticks.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        /// Soma minutos ao tempo que ainda resta (os quatro modificadores, como a loja vende).
        public static void Add(int minutes) => Extend(Key, minutes);

        /// Soma minutos ao ilimitado de UM modificador. Ele já fica escolhido para entrar na próxima fase.
        public static void AddFor(BoostType type, int minutes)
        {
            Extend(TypeKey(type), minutes);
            chosen.Add(type);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SaveGame.RegisterKeys(Key);
            foreach (var type in Types) SaveGame.RegisterKeys(TypeKey(type));
            var host = new GameObject("InfiniteBoosters");
            DontDestroyOnLoad(host);
            host.AddComponent<InfiniteBoosters>();
        }

        void OnEnable() => LevelManager.OnEnterGame += OnEnterGame;
        void OnDisable() => LevelManager.OnEnterGame -= OnEnterGame;

        void OnEnterGame()
        {
            var level = LevelManager.THIS;
            if (level == null) return;
            RetryBoosters.Apply(level);      // escolhidos na modal de missão falha
            if (!AnyActive) return;
            // Cada modificador só é forçado se o ilimitado DELE vale; os outros seguem a escolha normal do pré-nível.
            // Modificador ainda não apresentado não entra, mesmo ilimitado.
            bool On(BoostType type) => RemainingFor(type) > TimeSpan.Zero && PowerUpUnlocks.IsUnlocked(type);
            if (On(BoostType.Stripes)) level.BoostStriped = IsChosen(BoostType.Stripes) ? 2 : 0;      // agora ele é escolhido na modal, como os outros
            if (On(BoostType.Packages)) level.BoostPackage = IsChosen(BoostType.Packages) ? 2 : 0;
            if (On(BoostType.MulticolorCandy)) level.BoostColorfullBomb = IsChosen(BoostType.MulticolorCandy) ? 1 : 0;
            if (On(BoostType.Marmalade)) level.BoostMarmalade = IsChosen(BoostType.Marmalade) ? 1 : 0;
            for (var i = 0; i < Types.Length; i++)
            {
                if (!On(Types[i])) continue;
                if (!IsChosen(Types[i])) continue;
                if (!pending[i]) stock[i] = PlayerPrefs.GetInt(Types[i].ToString());
                pending[i] = true;
            }
        }

        // O motor desconta 1 de cada tipo ao colocar no tabuleiro; devolve assim que isso acontece.
        void LateUpdate()
        {
            for (var i = 0; i < Types.Length; i++)
            {
                if (!pending[i]) continue;
                var level = LevelManager.THIS;
                if (level == null) { pending[i] = false; continue; }
                // O motor nunca zera BoostMarmalade; como coloca tudo de uma vez, o foguete segue o contador da dinamite.
                var waiting = i == 0 ? level.BoostStriped : i == 2 ? level.BoostColorfullBomb : level.BoostPackage;
                if (PlayerPrefs.GetInt(Types[i].ToString()) < stock[i])
                {
                    PlayerPrefs.SetInt(Types[i].ToString(), stock[i]);
                    PlayerPrefs.Save();
                    pending[i] = false;
                }
                else if (waiting == 0 || level.gameStatus == GameState.Map) pending[i] = false;
                // Sem zerar, as subfases seguintes colocariam outro foguete, gastando o estoque do jogador.
                if (!pending[i] && Types[i] == BoostType.Marmalade) level.BoostMarmalade = 0;
            }
        }
    }
}
