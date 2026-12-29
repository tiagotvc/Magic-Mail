// Guilda: os dados. Tudo aqui é serializável (JSON) para poder ir tanto para o save do aparelho quanto para um servidor.
// As regras ficam em GuildRules; quem aplica as regras é o "backend" (LocalGuildBackend hoje, um servidor depois).
using System;
using System.Collections.Generic;

namespace RoyalAves.Guilds
{
    public enum GuildRole { Member = 0, CoLeader = 1, Leader = 2 }

    /// Aberta: qualquer um com o nível mínimo entra na hora. Fechada: o pedido precisa ser aceito pelo líder ou por um colíder.
    public enum GuildAccess { Open = 0, Closed = 1 }

    public enum GuildMessageKind { Text = 0, System = 1, LifeRequest = 2 }

    public enum GuildRanking { WeeklyScore = 0, Power = 1, Reputation = 2 }

    /// Quem está agindo (o jogador deste aparelho, ou um jogador simulado nos testes).
    [Serializable]
    public class GuildPlayer
    {
        public string id;
        public string name;
        public int frame;      // moldura do avatar escolhida no perfil
        public int avatar;
        public int level;      // fases vencidas
        public int stars;
    }

    [Serializable]
    public class GuildMember
    {
        public string id;
        public string name;
        public int avatar;
        public int frame;
        public int level;
        public int stars;
        public GuildRole role;
        public long joinedAt;
        public long lastSeenAt;
        public int weeklyScore;     // fases vencidas nesta semana
        public int weeklyHelps;     // vidas doadas nesta semana
        public int totalHelps;
        public int power;           // calculado pelas regras (nível e estrelas)
        public long lastLifeRequestAt;
        public bool simulated;      // jogador de teste (GuildSimulation); nunca existe com um servidor de verdade
    }

    [Serializable]
    public class GuildJoinRequest
    {
        public string playerId;
        public string name;
        public int avatar;
        public int level;
        public long at;
    }

    [Serializable]
    public class GuildLifeRequest
    {
        public string id;
        public string requesterId;
        public long createdAt;
        public int needed;
        public List<string> donors = new List<string>();
        public int claimed;         // quantas das vidas doadas o dono do pedido já recolheu
        public List<string> rewarded = new List<string>();   // quem ajudou e já coletou a moeda da ajuda
        public bool Full => donors.Count >= needed;
    }

    [Serializable]
    public class GuildMessage
    {
        public string id;
        public string authorId;
        public string authorName;
        public GuildMessageKind kind;
        public string text;
        public string requestId;    // para LifeRequest: o pedido que a mensagem mostra
        public long at;
    }

    [Serializable]
    public class Guild
    {
        public string id;
        public string name;
        public string description;
        public int emblem;
        public GuildAccess access;
        public int minLevel;
        public int capacity;
        public int league;          // liga escolhida na criação (índice na lista de ligas da tela de equipes)
        public long createdAt;
        public List<GuildMember> members = new List<GuildMember>();
        public List<GuildJoinRequest> joinRequests = new List<GuildJoinRequest>();
        public List<string> removedIds = new List<string>();     // quem foi removido não pode voltar
        public List<GuildMessage> messages = new List<GuildMessage>();
        public List<GuildLifeRequest> lifeRequests = new List<GuildLifeRequest>();

        public int reputation;          // acumulada: cooperação (vidas doadas), fases vencidas e baús da guilda
        public string weekKey;          // semana a que os contadores semanais se referem
        public int weeklyScore;         // soma das fases vencidas pelos membros na semana
        public int lastWeekScore;
        public List<string> chestClaims = new List<string>();    // "membro|nível do baú" já recolhidos nesta semana
        public bool simulated;

        public GuildMember Member(string playerId) => members.Find(m => m.id == playerId);
        public GuildMember Leader => members.Find(m => m.role == GuildRole.Leader);
        public bool IsFull => members.Count >= capacity;
        public int Power { get { var sum = 0; foreach (var m in members) sum += m.power; return sum; } }
    }

    /// Resposta de qualquer operação da guilda.
    public class GuildResult
    {
        public bool ok;
        public string error;        // mensagem pronta para mostrar ao jogador quando ok = false
        public Guild guild;         // a guilda depois da operação, quando faz sentido
        public bool pending;        // entrou como pedido (guilda fechada), ainda não é membro
        public int amount;          // vidas recolhidas, moedas ganhas...

        public static GuildResult Ok(Guild guild = null, int amount = 0, bool pending = false) => new GuildResult { ok = true, guild = guild, amount = amount, pending = pending };
        public static GuildResult Fail(string error) => new GuildResult { ok = false, error = error };
    }

    /// Relógio da guilda (segundos UTC). Os testes podem adiantar o tempo sem mexer no relógio do aparelho.
    public static class GuildClock
    {
        public static long OffsetSeconds;
        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds() + OffsetSeconds;

        /// Identifica a semana (segunda a domingo, UTC): os contadores semanais zeram quando ela muda.
        public static string WeekKey(long unixSeconds)
        {
            var date = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime.Date;
            var monday = date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
            return monday.ToString("yyyy-MM-dd");
        }
    }
}
