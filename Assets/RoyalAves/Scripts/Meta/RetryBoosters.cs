// Modificadores escolhidos na modal de missão falha. "De novo" recarrega a cena inteira, então a escolha fica guardada
// aqui e entra quando a fase reabre (InfiniteBoosters.OnEnterGame, antes do baú que entrega as peças).
using System.Collections.Generic;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI.Boost;
using UnityEngine;

namespace RoyalAves.Meta
{
    public static class RetryBoosters
    {
        static readonly List<BoostType> waiting = new List<BoostType>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => waiting.Clear();

        public static void Keep(IEnumerable<BoostType> types) { waiting.Clear(); waiting.AddRange(types); }

        /// Passa a escolha para a fase que abriu, com as mesmas quantidades do pré-jogo do motor. Só o que há no estoque.
        public static void Apply(LevelManager level)
        {
            foreach (var type in waiting)
            {
                if (PlayerPrefs.GetInt(type.ToString()) <= 0 || !PowerUpUnlocks.IsUnlocked(type)) continue;
                if (type == BoostType.Marmalade) level.BoostMarmalade = 1;
                else if (type == BoostType.Stripes) level.BoostStriped = 2;
                else if (type == BoostType.Packages) level.BoostPackage = 2;
                else if (type == BoostType.MulticolorCandy) level.BoostColorfullBomb = 1;
            }
            waiting.Clear();
        }
    }
}
