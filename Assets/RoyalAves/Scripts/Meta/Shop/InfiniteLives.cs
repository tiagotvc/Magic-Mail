// Vidas ilimitadas por tempo (vendidas na loja): enquanto durar, as vidas voltam ao máximo assim que o motor
// gasta uma.
using System;
using System.Globalization;
using RoyalAves.Save;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class InfiniteLives : MonoBehaviour
    {
        const string Key = "royal-shop-lives-until"; // instante UTC (ticks) em que o tempo acaba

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
            var host = new GameObject("InfiniteLives");
            DontDestroyOnLoad(host);
            host.AddComponent<InfiniteLives>();
        }

        void LateUpdate()
        {
            var init = InitScript.Instance;
            if (init == null || InitScript.lifes >= init.CapOfLife || Remaining <= TimeSpan.Zero) return;
            init.RestoreLifes();
        }
    }
}
