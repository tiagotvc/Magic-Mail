// Guilda: as regras e os números, todos ajustáveis no Inspector.
// Crie o asset em Resources/Settings/GuildRules (menu Create > Royal Aves > Guild Rules) para mudar os valores;
// sem o asset, valem os padrões abaixo (os mesmos dos times do Royal Match onde a regra é conhecida).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Guilds
{
    [CreateAssetMenu(menuName = "Royal Aves/Guild Rules", fileName = "GuildRules")]
    public class GuildRules : ScriptableObject
    {
        [Serializable]
        public class Title
        {
            public string name;
            [Tooltip("Reputação necessária para a guilda receber este título.")]
            public int reputation;
        }

        [Serializable]
        public class ChestTier
        {
            [Tooltip("Pontuação semanal da guilda (fases vencidas pelos membros) para abrir este nível do baú.")]
            public int weeklyScore;
            [Tooltip("Moedas que cada membro recolhe.")]
            public int coins;
            [Tooltip("Reputação que a guilda ganha ao abrir este nível.")]
            public int reputation;
        }

        [Header("Acesso")]
        [Tooltip("Fases vencidas para poder entrar ou criar uma guilda (Royal Match: 21; aqui a tela de equipes abre na 51).")]
        [Min(0)] public int unlockLevel = 51;
        [Tooltip("Moedas para criar uma guilda (Royal Match: 100).")]
        [Min(0)] public int createCost = 100;
        [Min(2)] public int capacity = 50;
        [Min(0)] public int maxCoLeaders = 5;
        [Min(1)] public int nameMinLength = 3;
        [Min(3)] public int nameMaxLength = 20;
        [Min(0)] public int descriptionMaxLength = 120;

        [Header("Conversa")]
        [Min(1)] public int messageMaxLength = 200;
        [Tooltip("Quantas mensagens a guilda guarda.")]
        [Min(10)] public int messageHistory = 100;

        [Header("Pedido de vidas")]
        [Tooltip("Vidas pedidas de cada vez (uma por colega que ajuda).")]
        [Min(1)] public int livesPerRequest = 5;
        [Tooltip("Espera entre um pedido e outro, em minutos.")]
        [Min(0)] public int lifeRequestCooldownMinutes = 240;
        [Tooltip("Moedas que quem ajuda recebe por vida doada (coletadas ao tocar no botão depois de ajudar; 0 = só a reputação e a contagem de ajudas).")]
        [Min(0)] public int coinsPerDonation = 5;

        [Header("Poder (soma do poder dos membros)")]
        [Min(0)] public int powerPerLevel = 10;
        [Min(0)] public int powerPerStar = 2;
        [Tooltip("Poder extra por ajuda dada na semana: premia quem coopera.")]
        [Min(0)] public int powerPerWeeklyHelp = 5;

        [Header("Reputação (acumulada, não zera)")]
        [Min(0)] public int reputationPerLevelWon = 1;
        [Min(0)] public int reputationPerDonation = 2;

        [Header("Títulos da guilda, pela reputação")]
        public List<Title> titles = new List<Title>
        {
            new Title { name = "Aprendizes do Selo", reputation = 0 },
            new Title { name = "Mensageiros Encantados", reputation = 150 },
            new Title { name = "Arautos da Coruja", reputation = 600 },
            new Title { name = "Guardiões do Correio", reputation = 1800 },
            new Title { name = "Ordem Arcana", reputation = 5000 },
            new Title { name = "Lendas do Correio Mágico", reputation = 12000 },
        };

        [Header("Baú semanal da guilda")]
        public List<ChestTier> chestTiers = new List<ChestTier>
        {
            new ChestTier { weeklyScore = 50, coins = 100, reputation = 20 },
            new ChestTier { weeklyScore = 150, coins = 250, reputation = 50 },
            new ChestTier { weeklyScore = 350, coins = 600, reputation = 120 },
        };

        [Header("Testes sem servidor")]
        [Tooltip("Cria guildas e colegas de mentira neste aparelho (eles doam vidas, conversam e pontuam). Só para testar a lógica: desligue antes de publicar.")]
        public bool simulateOtherPlayers;

        static GuildRules instance;
        public static GuildRules Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<GuildRules>("Settings/GuildRules");
                if (instance == null) { instance = CreateInstance<GuildRules>(); instance.hideFlags = HideFlags.HideAndDontSave; }
                return instance;
            }
        }

        public int PowerOf(GuildMember member) =>
            Mathf.Max(0, member.level) * powerPerLevel + Mathf.Max(0, member.stars) * powerPerStar + Mathf.Max(0, member.weeklyHelps) * powerPerWeeklyHelp;

        /// O título da guilda para uma reputação (o mais alto já alcançado).
        public Title TitleFor(int reputation)
        {
            Title best = null;
            foreach (var title in titles)
                if (title != null && reputation >= title.reputation && (best == null || title.reputation >= best.reputation)) best = title;
            return best;
        }

        /// O próximo título a conquistar, ou null se a guilda já tem o mais alto.
        public Title NextTitle(int reputation)
        {
            Title next = null;
            foreach (var title in titles)
                if (title != null && title.reputation > reputation && (next == null || title.reputation < next.reputation)) next = title;
            return next;
        }
    }
}
