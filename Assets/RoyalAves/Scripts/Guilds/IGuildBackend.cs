// Guilda: o contrato de quem guarda as guildas e aplica as regras. Hoje é o LocalGuildBackend (só neste aparelho);
// com um servidor, basta escrever outra classe com estes métodos e atribuir em GuildService.Backend.
// "actor" é sempre quem está pedindo a operação: o servidor confere as permissões a partir dele.
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RoyalAves.Guilds
{
    public interface IGuildBackend
    {
        /// A guilda do jogador (com os contadores da semana em dia), ou null se ele não está em nenhuma.
        Task<Guild> GetMineAsync(GuildPlayer actor);
        Task<Guild> GetAsync(string guildId);
        /// Busca por nome (vazio = sugestões: abertas, com vaga, no nível do jogador).
        Task<List<Guild>> SearchAsync(GuildPlayer actor, string query);
        Task<List<Guild>> RankingAsync(GuildRanking ranking, int count);

        Task<GuildResult> CreateAsync(GuildPlayer actor, string name, string description, int emblem, GuildAccess access, int minLevel, int league = 0);
        /// Guilda aberta: entra na hora. Fechada: vira pedido (result.pending).
        Task<GuildResult> JoinAsync(GuildPlayer actor, string guildId);
        Task<GuildResult> CancelJoinRequestAsync(GuildPlayer actor, string guildId);
        Task<GuildResult> AnswerJoinRequestAsync(GuildPlayer actor, string playerId, bool accept);
        Task<GuildResult> LeaveAsync(GuildPlayer actor);
        Task<GuildResult> KickAsync(GuildPlayer actor, string playerId);
        Task<GuildResult> SetRoleAsync(GuildPlayer actor, string playerId, GuildRole role);
        Task<GuildResult> TransferLeadershipAsync(GuildPlayer actor, string playerId);
        Task<GuildResult> EditAsync(GuildPlayer actor, string name, string description, int emblem, GuildAccess access, int minLevel);

        Task<GuildResult> SendMessageAsync(GuildPlayer actor, string text);
        Task<GuildResult> RequestLivesAsync(GuildPlayer actor);
        Task<GuildResult> DonateLifeAsync(GuildPlayer actor, string requestId);
        /// Recolhe até "max" vidas já doadas nos pedidos do jogador (result.amount); o que não couber fica guardado.
        Task<GuildResult> ClaimLivesAsync(GuildPlayer actor, int max);
        /// Moedas de quem ajudou (uma vez por pedido): o botão vira "moeda + valor" e o toque coleta.
        Task<GuildResult> ClaimHelpRewardAsync(GuildPlayer actor, string requestId);

        /// O jogador venceu uma fase: atualiza nível, estrelas, pontuação da semana e reputação.
        Task<GuildResult> ReportLevelWonAsync(GuildPlayer actor);
        /// Recolhe os níveis do baú semanal já abertos e ainda não recolhidos (result.amount = moedas).
        Task<GuildResult> ClaimChestAsync(GuildPlayer actor);
    }
}
