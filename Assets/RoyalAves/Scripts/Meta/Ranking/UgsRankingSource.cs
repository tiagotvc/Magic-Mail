// Ranking de verdade: Unity Leaderboards (Unity Gaming Services). Só compila com o pacote
// com.unity.services.leaderboards instalado (o símbolo ROYAL_LEADERBOARDS é ligado sozinho pelo PostImporting).
//
// O placar fica no painel da Unity (cloud.unity.com > Leaderboards), com o id LeaderboardId abaixo:
// ordem decrescente, atualização "manter o maior". A pontuação é RankingPlayer.Stars (estrelas ACUMULADAS).
// Nome, avatar e time vão junto como metadata, porque o nome do Unity Authentication ganha um "#1234" no fim.
//
// Envio da pontuação: ao abrir o ranking (antes de buscar) e depois de cada vitória que dá estrela nova
// (RankingSync.Push, chamado por MetaProgress.RecordWin).
#if ROYAL_LEADERBOARDS
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RoyalAves.Save;
using Unity.Services.Leaderboards;
using UnityEngine;

namespace RoyalAves.Meta
{
    public class UgsRankingSource : IRankingSource
    {
        /// Id do placar criado no painel da Unity. Mudar aqui exige criar outro placar com o mesmo id lá.
        public const string LeaderboardId = "Estrelas"; // maiúsculo, igual ao painel (o id diferencia maiúsculas)

        /// Quantas posições por pedido ao servidor.
        const int PageSize = 100;

        [Serializable]
        class Meta
        {
            public string n;   // nome
            public int a;      // retrato
            public int f;      // moldura
            public string g;   // time
            public int s;      // estilo do nome
        }

        public async void Load(int maxPositions, Action<RankingResult> done)
        {
            if (done == null) return;
            done(await LoadAsync(Mathf.Max(1, maxPositions)));
        }

        /// Busca os jogadores reais e completa com bots (LocalRankingSource.Merge) até maxPositions.
        /// Sem internet ou sem login, mostra só bots + o jogador local, para a tela nunca ficar vazia.
        static async Task<RankingResult> LoadAsync(int maxPositions)
        {
            var real = new List<RankingEntry>();
            try
            {
                if (!await UgsSession.EnsureSignedInAsync())
                {
                    Debug.LogWarning("Royal Aves: ranking online sem login (offline ou projeto não ligado ao Unity Cloud); mostrando o local.");
                    return LocalRankingSource.Merge(null, maxPositions);
                }
                await SubmitAsync();

                var myId = UgsSession.PlayerId;
                for (var offset = 0; offset < maxPositions; offset += PageSize)
                {
                    var page = await LeaderboardsService.Instance.GetScoresAsync(LeaderboardId,
                        new GetScoresOptions { Offset = offset, Limit = Mathf.Min(PageSize, maxPositions - offset), IncludeMetadata = true });
                    if (page?.Results == null || page.Results.Count == 0) break;
                    foreach (var e in page.Results) real.Add(ToEntry(e, myId));
                    if (page.Results.Count < PageSize || real.Count >= page.Total) break;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Royal Aves: ranking online falhou (" + e.GetType().Name + "): " + e.Message + "; mostrando o local.");
                return LocalRankingSource.Merge(null, maxPositions);
            }
            return LocalRankingSource.Merge(real, maxPositions);
        }

        static RankingEntry ToEntry(Unity.Services.Leaderboards.Models.LeaderboardEntry e, string myId)
        {
            var isMe = e.PlayerId == myId;
            Meta meta = null;
            if (!string.IsNullOrEmpty(e.Metadata))
            {
                try { meta = JsonUtility.FromJson<Meta>(e.Metadata); } catch { meta = null; }
            }
            // A linha do próprio jogador usa os dados do aparelho (nome/avatar recém-trocados aparecem na hora).
            return new RankingEntry
            {
                rank = e.Rank + 1,
                playerId = isMe ? RankingPlayer.Id : e.PlayerId,
                playerName = isMe ? RankingPlayer.Name : meta != null && !string.IsNullOrEmpty(meta.n) ? meta.n : StripTag(e.PlayerName),
                guild = isMe ? RankingPlayer.Guild : meta != null && meta.g != null ? meta.g : string.Empty,
                stars = isMe ? Mathf.Max(RankingPlayer.Stars, (int)e.Score) : (int)e.Score,
                avatar = isMe ? RankingPlayer.Avatar : meta != null ? meta.a : 0,
                frame = isMe ? RankingPlayer.Frame : meta != null ? meta.f : 0,
                nameStyle = isMe ? RankingPlayer.NameStyle : meta != null ? meta.s : 0,
                isMe = isMe,
            };
        }

        /// "Nome#1234" -> "Nome".
        static string StripTag(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Mensageiro";
            var hash = name.LastIndexOf('#');
            return hash > 0 ? name.Substring(0, hash) : name;
        }

        /// Envia as estrelas acumuladas e o perfil. Sem login, tenta entrar; se não der, desiste calado.
        public static async Task SubmitAsync()
        {
            if (!await UgsSession.EnsureSignedInAsync()) return;
            var meta = new Meta { n = RankingPlayer.Name, a = RankingPlayer.Avatar, f = RankingPlayer.Frame, g = RankingPlayer.Guild, s = RankingPlayer.NameStyle };
            await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, RankingPlayer.Stars,
                new AddPlayerScoreOptions { Metadata = meta });
        }
    }
}
#endif
