// Configuração da Recompensa Diária (modal "Daily Reward"): o que cada um dos 7 dias da semana dá e os baús de login
// do mês (bronze, prata e ouro) com o que pode sair de cada um. Edite pelo Inspector do asset
// Resources/DailyReward/DailyRewardSettings (menu Royal Aves > Recompensa diária > Selecionar configuração).
// Sem o asset, o jogo usa os valores de Default().
using System;
using System.Collections.Generic;
using SweetSugar.Scripts.GUI.Boost;
using UnityEngine;

namespace RoyalAves.Meta
{
    public enum ChestRarity { Bronze, Silver, Gold }

    [CreateAssetMenu(fileName = "DailyRewardSettings", menuName = "Royal Aves/Configuração da recompensa diária")]
    public sealed class DailyRewardSettings : ScriptableObject
    {
        public const string ResourcePath = "DailyReward/DailyRewardSettings";

        [Serializable]
        public class Item
        {
            public BoostType type = BoostType.Stripes;
            [Tooltip("Quantidade (quando Minutes = 0).")] [Min(1)] public int amount = 1;
            [Tooltip("Minutos de ilimitado. Só vale para os modificadores da pré-fase (line cleaner, bomba, light ball e foguete). 0 = dá a quantidade.")]
            [Min(0)] public int minutes;

            public Item() { }
            public Item(BoostType type, int amount, int minutes) { this.type = type; this.amount = amount; this.minutes = minutes; }
            public bool Timed => minutes > 0 && InfiniteCapable(type);
        }

        [Serializable]
        public class Day
        {
            public List<Item> items = new List<Item>();
        }

        [Serializable]
        public class Milestone
        {
            [Tooltip("Dias com login no mês para liberar o baú.")] [Min(1)] public int logins = 7;
            public ChestRarity rarity = ChestRarity.Bronze;
            [Header("Prêmio (sorteado ao abrir)")]
            [Min(0)] public int coinsMin = 50;
            [Min(0)] public int coinsMax = 100;
            [Tooltip("Quantos power-ups são sorteados da lista abaixo (podem repetir: viram x2, x3).")]
            [Min(0)] public int powerUps = 1;
            [Tooltip("Minutos de ilimitado sorteados para UM modificador da pré-fase (0 = nenhum).")]
            [Min(0)] public int infiniteMinutes;
            public List<BoostType> pool = new List<BoostType>();
        }

        [Header("Semana (dia 1 a 7)")]
        public List<Day> days = new List<Day>();

        [Header("Baús de login do mês (em ordem)")]
        public List<Milestone> milestones = new List<Milestone>();

        [Header("Ícone na tela inicial (provisório)")]
        [Tooltip("Posição do botão em relação ao canto de baixo à esquerda do TopHud (px do canvas).")]
        public Vector2 homeIconOffset = new Vector2(30f, -40f);
        [Min(60f)] public float homeIconSize = 210f;

        /// Modificadores que o InfiniteBoosters sabe deixar ilimitados.
        public static bool InfiniteCapable(BoostType type) =>
            type == BoostType.Stripes || type == BoostType.Packages || type == BoostType.MulticolorCandy || type == BoostType.Marmalade;

        static DailyRewardSettings instance;
        public static DailyRewardSettings Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<DailyRewardSettings>(ResourcePath);
                if (instance == null) { instance = CreateInstance<DailyRewardSettings>(); instance.FillDefaults(); }
                return instance;
            }
        }

        public Day DayAt(int index) => index >= 0 && index < days.Count ? days[index] : new Day();

        /// Valores iniciais: dia 1 line cleaner, 2 embaralhar, 3 bomba, 4 machado, 5 light ball, 6 martelo e
        /// 7 line cleaner + bomba + light ball. Os modificadores da pré-fase vêm em 15 minutos de ilimitado.
        public void FillDefaults()
        {
            days = new List<Day>
            {
                new Day { items = { new Item(BoostType.Stripes, 1, 15) } },
                new Day { items = { new Item(BoostType.Cap, 1, 0) } },
                new Day { items = { new Item(BoostType.Packages, 1, 15) } },
                new Day { items = { new Item(BoostType.Arrow, 1, 0) } },
                new Day { items = { new Item(BoostType.MulticolorCandy, 1, 15) } },
                new Day { items = { new Item(BoostType.Hammer, 1, 0) } },
                new Day { items = { new Item(BoostType.Stripes, 1, 15), new Item(BoostType.Packages, 1, 15), new Item(BoostType.MulticolorCandy, 1, 15) } },
            };
            var common = new List<BoostType> { BoostType.Arrow, BoostType.Hammer, BoostType.Cap, BoostType.Packages, BoostType.MulticolorCandy, BoostType.Marmalade };
            milestones = new List<Milestone>
            {
                new Milestone { logins = 7, rarity = ChestRarity.Bronze, coinsMin = 50, coinsMax = 100, powerUps = 1, infiniteMinutes = 0, pool = new List<BoostType>(common) },
                new Milestone { logins = 15, rarity = ChestRarity.Silver, coinsMin = 150, coinsMax = 250, powerUps = 2, infiniteMinutes = 15, pool = new List<BoostType>(common) },
                new Milestone { logins = 25, rarity = ChestRarity.Gold, coinsMin = 400, coinsMax = 600, powerUps = 3, infiniteMinutes = 30, pool = new List<BoostType>(common) { BoostType.Cannon } },
            };
        }
    }
}
