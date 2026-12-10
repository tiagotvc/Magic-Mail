// Boosters ilimitados por tempo (vendidos na loja): enquanto durar, toda fase começa com foguetes, bombas e bola de luz
// no tabuleiro, sem gastar o estoque do jogador. Usa os mesmos campos que a tela de pré-fase do motor preenche.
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
        static readonly BoostType[] Types = { BoostType.Stripes, BoostType.Packages, BoostType.MulticolorCandy };

        readonly int[] stock = new int[3]; // estoque antes de a fase gastar
        readonly bool[] pending = new bool[3];

        public static TimeSpan Remaining
        {
            get
            {
                long.TryParse(PlayerPrefs.GetString(Key, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks);
                var left = ticks - DateTime.UtcNow.Ticks;
                return left > 0 ? TimeSpan.FromTicks(left) : TimeSpan.Zero;
            }
        }

        /// Soma minutos ao tempo que ainda resta.
        public static void Add(int minutes)
        {
            if (minutes <= 0) return;
            var until = DateTime.UtcNow + Remaining + TimeSpan.FromMinutes(minutes);
            PlayerPrefs.SetString(Key, until.Ticks.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SaveGame.RegisterKeys(Key);
            var host = new GameObject("InfiniteBoosters");
            DontDestroyOnLoad(host);
            host.AddComponent<InfiniteBoosters>();
        }

        void OnEnable() => LevelManager.OnEnterGame += OnEnterGame;
        void OnDisable() => LevelManager.OnEnterGame -= OnEnterGame;

        void OnEnterGame()
        {
            var level = LevelManager.THIS;
            if (level == null || Remaining <= TimeSpan.Zero) return;
            level.BoostStriped = 2;
            level.BoostPackage = 2;
            level.BoostColorfullBomb = 1;
            for (var i = 0; i < Types.Length; i++)
            {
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
                var waiting = i == 0 ? level.BoostStriped : i == 1 ? level.BoostPackage : level.BoostColorfullBomb;
                if (PlayerPrefs.GetInt(Types[i].ToString()) < stock[i])
                {
                    PlayerPrefs.SetInt(Types[i].ToString(), stock[i]);
                    PlayerPrefs.Save();
                    pending[i] = false;
                }
                else if (waiting == 0 || level.gameStatus == GameState.Map) pending[i] = false;
            }
        }
    }
}
