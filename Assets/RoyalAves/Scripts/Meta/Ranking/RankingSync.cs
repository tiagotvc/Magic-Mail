// Manda a pontuação para o ranking online quando o jogador ganha estrelas novas. Sem o pacote de
// Leaderboards (símbolo ROYAL_LEADERBOARDS), não faz nada.
using UnityEngine;

namespace RoyalAves.Meta
{
    public static class RankingSync
    {
        /// Fonte usada pela tela de ranking: a online quando o pacote está instalado, senão a local (mock).
        public static IRankingSource CreateDefaultSource()
        {
#if ROYAL_LEADERBOARDS
            return new UgsRankingSource();
#else
            return new LocalRankingSource();
#endif
        }

        /// Envia em segundo plano; erro (sem internet etc.) só vira aviso no log.
        public static async void Push()
        {
#if ROYAL_LEADERBOARDS
            try { await UgsRankingSource.SubmitAsync(); }
            catch (System.Exception e) { Debug.LogWarning("Royal Aves: não enviou a pontuação do ranking: " + e.Message); }
#else
            await System.Threading.Tasks.Task.CompletedTask;
#endif
        }
    }
}
