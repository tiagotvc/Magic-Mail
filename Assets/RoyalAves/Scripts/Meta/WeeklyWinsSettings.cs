// Configuração das caixas da semana (barra da modal de vitória): quantas vitórias cada caixa pede, qual baú aparece e o
// que pode sair dela. Edite pelo Inspector do asset Resources/WeeklyWins/WeeklyWinsSettings
// (menu Royal Magic > Caixas da semana > Selecionar configuração). Sem o asset valem os valores de FillDefaults().
using System;
using System.Collections.Generic;
using SweetSugar.Scripts.GUI.Boost;
using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class WeeklyWinsSettings : ScriptableObject
    {
        public const string ResourcePath = "WeeklyWins/WeeklyWinsSettings";

        [Serializable]
        public class Step
        {
            [Tooltip("Qual baú aparece na barra.")] public ChestRarity rarity = ChestRarity.Silver;
            [Tooltip("Quantas vitórias esta caixa pede (contadas a partir da caixa anterior).")] [Min(1)] public int wins = 20;
            [Header("Prêmio (sorteado ao completar)")]
            [Min(0)] public int coinsMin = 100;
            [Min(0)] public int coinsMax = 200;
            [Tooltip("Quantos power-ups são sorteados da lista abaixo (podem repetir: viram x2, x3).")] [Min(0)] public int powerUps = 2;
            [Tooltip("Minutos de ilimitado sorteados para UM modificador da pré-fase (0 = nenhum).")] [Min(0)] public int infiniteMinutes;
            public List<BoostType> pool = new List<BoostType>();
        }

        [Tooltip("As caixas da semana, na ordem em que aparecem.")]
        public List<Step> steps = new List<Step>();

        static WeeklyWinsSettings instance;
        public static WeeklyWinsSettings Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<WeeklyWinsSettings>(ResourcePath);
                if (instance == null || instance.steps.Count == 0) { instance = CreateInstance<WeeklyWinsSettings>(); instance.FillDefaults(); }
                return instance;
            }
        }

        /// Valores iniciais: prata, depois bronze, depois ouro, 20 vitórias cada; o prêmio cresce a cada caixa.
        public void FillDefaults()
        {
            List<BoostType> Pool() => new List<BoostType> { BoostType.Arrow, BoostType.Hammer, BoostType.Cap, BoostType.Packages, BoostType.MulticolorCandy, BoostType.Marmalade };
            steps = new List<Step>
            {
                new Step { rarity = ChestRarity.Silver, coinsMin = 100, coinsMax = 200, powerUps = 2, infiniteMinutes = 0, pool = Pool() },
                new Step { rarity = ChestRarity.Bronze, coinsMin = 200, coinsMax = 350, powerUps = 2, infiniteMinutes = 15, pool = Pool() },
                new Step { rarity = ChestRarity.Gold, coinsMin = 400, coinsMax = 600, powerUps = 3, infiniteMinutes = 30, pool = new List<BoostType>(Pool()) { BoostType.Cannon } },
            };
        }
    }
}
