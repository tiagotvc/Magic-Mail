// Guilda: colegas de mentira, SÓ para testar a lógica sem servidor (GuildRules.simulateOtherPlayers).
// Cria algumas guildas para a busca e o ranking, põe colegas na guilda do jogador e faz com que eles doem vidas,
// peçam vidas, conversem e pontuem com o passar do tempo. Tudo é determinístico (depende só do relógio), então o
// mesmo teste dá o mesmo resultado. Com um servidor de verdade nada disto é usado.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RoyalAves.Guilds
{
    public static class GuildSimulation
    {
        static readonly string[] PlayerNames =
        {
            "Aurora", "Bento", "Cecília", "Dário", "Elisa", "Faísca", "Gaspar", "Helena", "Ícaro", "Jade", "Kauê", "Lívia", "Mago Tico", "Nina",
            "Otto", "Pérola", "Quim", "Rosa", "Sol", "Téo", "Úrsula", "Vico", "Wanda", "Xavi", "Yara", "Zeca",
        };

        static readonly string[] GuildNames =
        {
            "Corujas do Selo", "Carteiros Arcanos", "Torre das Cartas", "Pena Dourada", "Lacre Real", "Vento Mensageiro", "Ordem do Envelope", "Asas de Tinta",
        };

        static readonly string[] Lines =
        {
            "Bom jogo, pessoal!", "Alguém precisa de vida?", "Passei da fase, finalmente.", "Vamos abrir o baú esta semana!", "Obrigado pelas vidas!", "Essa fase está difícil.",
        };

        // Hash estável (o GetHashCode de string muda entre execuções).
        static float Hash(string text)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (var c in text) { h ^= c; h *= 16777619; }
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        static GuildMember Bot(LocalGuildBackend backend, string guildId, int index, GuildRole role)
        {
            var seed = guildId + "#" + index;
            var member = new GuildMember
            {
                id = "sim-" + seed, name = PlayerNames[(index + Mathf.FloorToInt(Hash(seed) * 97)) % PlayerNames.Length], avatar = Mathf.FloorToInt(Hash(seed + "a") * 8),
                level = 25 + Mathf.FloorToInt(Hash(seed + "l") * 400), stars = Mathf.FloorToInt(Hash(seed + "s") * 300), role = role,
                joinedAt = GuildClock.Now - 86400L * (1 + Mathf.FloorToInt(Hash(seed + "j") * 60)), lastSeenAt = GuildClock.Now, simulated = true,
            };
            member.power = GuildRules.Instance.PowerOf(member);
            return member;
        }

        /// Guildas de mentira para a busca e o ranking (uma vez só).
        public static void SeedDirectory(LocalGuildBackend backend)
        {
            if (backend.Guilds.Exists(g => g.simulated)) return;
            for (var i = 0; i < GuildNames.Length; i++)
            {
                var id = "sim-guild-" + i;
                var guild = new Guild
                {
                    id = id, name = GuildNames[i], description = "Guilda de teste (jogadores simulados).", emblem = i, league = i % 2, access = i % 3 == 2 ? GuildAccess.Closed : GuildAccess.Open,
                    minLevel = i % 2 == 0 ? 0 : 30, capacity = GuildRules.Instance.capacity, createdAt = GuildClock.Now - 86400L * (10 + i * 7),
                    weekKey = GuildClock.WeekKey(GuildClock.Now), reputation = Mathf.FloorToInt(Hash(id + "r") * 6000), simulated = true,
                };
                var count = 8 + Mathf.FloorToInt(Hash(id + "c") * 40);
                for (var m = 0; m < count; m++) guild.members.Add(Bot(backend, id, m, m == 0 ? GuildRole.Leader : m < 3 ? GuildRole.CoLeader : GuildRole.Member));
                backend.Guilds.Add(guild);
            }
            backend.Commit();
        }

        /// Faz os colegas de mentira agirem conforme o relógio. Chamado a cada consulta da guilda do jogador.
        public static void Tick(LocalGuildBackend backend, GuildPlayer actor)
        {
            SeedDirectory(backend);
            var guild = backend.Guilds.Find(g => g.Member(actor.id) != null);
            if (guild == null) return;
            var rules = GuildRules.Instance;
            var now = GuildClock.Now;

            // uma guilda criada pelo jogador ganha alguns colegas, para haver com quem cooperar
            var bots = guild.members.Where(m => m.simulated).ToList();
            for (var i = bots.Count; i < 9 && !guild.IsFull; i++)
            {
                var bot = Bot(backend, guild.id, i, GuildRole.Member);
                bot.joinedAt = now;
                guild.members.Add(bot);
                bots.Add(bot);
                backend.Post(guild, GuildMessageKind.System, null, null, $"{bot.name} entrou na guilda.");
            }

            var weekStart = now - now % 604800L;
            foreach (var bot in bots)
            {
                bot.lastSeenAt = now;

                // ajuda nos pedidos de vida dos outros, um tempo depois de o pedido aparecer
                foreach (var request in guild.lifeRequests)
                {
                    if (request.requesterId == bot.id || request.Full || request.donors.Contains(bot.id)) continue;
                    var delay = 15 + Hash(bot.id + request.id) * 900f;
                    if (Hash(bot.id + request.id + "w") < 0.75f && now >= request.createdAt + (long)delay)
                    {
                        request.donors.Add(bot.id);
                        bot.weeklyHelps++; bot.totalHelps++;
                        guild.reputation += rules.reputationPerDonation;
                    }
                }

                // pede vidas de vez em quando, para o jogador poder ajudar
                var window = now / 21600L;
                if (Hash(bot.id + "req" + window) < 0.18f && !guild.lifeRequests.Exists(r => r.requesterId == bot.id))
                {
                    var request = new GuildLifeRequest { id = "sim-life-" + bot.id + "-" + window, requesterId = bot.id, createdAt = now, needed = rules.livesPerRequest };
                    guild.lifeRequests.Add(request);
                    backend.Post(guild, GuildMessageKind.LifeRequest, bot.id, bot.name, "pediu vidas.", request.id);
                }

                // vence fases ao longo da semana
                var expected = Mathf.FloorToInt((now - weekStart) / 3600f * (0.15f + 0.6f * Hash(bot.id + "rate")));
                if (expected > bot.weeklyScore)
                {
                    var gained = expected - bot.weeklyScore;
                    bot.weeklyScore = expected; bot.level += gained;
                    guild.weeklyScore += gained;
                    guild.reputation += gained * rules.reputationPerLevelWon;
                }
                bot.power = rules.PowerOf(bot);

                // e conversa um pouco
                var chat = now / 10800L;
                var messageId = "sim-msg-" + bot.id + "-" + chat;
                if (Hash(bot.id + "chat" + chat) < 0.12f && !guild.messages.Exists(m => m.id == messageId))
                {
                    backend.Post(guild, GuildMessageKind.Text, bot.id, bot.name, Lines[Mathf.FloorToInt(Hash(messageId) * Lines.Length) % Lines.Length]);
                    guild.messages[guild.messages.Count - 1].id = messageId;
                }
            }
            // pedidos de colegas já atendidos por inteiro saem da lista
            guild.lifeRequests.RemoveAll(r => r.Full && bots.Exists(b => b.id == r.requesterId));
            backend.Commit();
        }
    }
}
