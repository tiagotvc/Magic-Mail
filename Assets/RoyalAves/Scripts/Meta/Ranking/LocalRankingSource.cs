// Jogadores de mentira ("bots") do ranking, gerados no próprio aparelho.
//
// Usos:
//   - LocalRankingSource.Load: ranking inteiro de bots + o jogador local (sem pacote online, ou offline).
//   - LocalRankingSource.Merge: completa o ranking online com bots, para a lista não parecer vazia enquanto
//     há pouca gente jogando. Os jogadores reais entram ordenados por estrelas no meio dos bots.
//
// É determinístico: a mesma semente dá sempre os mesmos adversários, então a lista não embaralha a cada vez
// que o jogador abre a aba. Para parecer gente jogando, cada bot ganha algumas estrelas por dia (BotDailyGain),
// contado a partir de BotEpoch, até o teto MaxStars.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Meta
{
    public class LocalRankingSource : IRankingSource
    {
        /// Teto de estrelas de um bot: 100 fases aprovadas x 3 estrelas. Subir quando liberar mais fases.
        const int MaxStars = 300;

        /// Estrelas do 1º bot no dia BotEpoch (a curva desce a partir daqui).
        const int StartTopStars = 180;

        /// Dia em que os bots "começaram a jogar". Mudar empurra as estrelas de todos.
        static readonly DateTime BotEpoch = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        /// Cada bot ativo ganha de 0 a BotDailyGain estrelas por dia (sorteado por bot e por dia).
        const int BotDailyGain = 2;

        /// Quantos bots no máximo. Poucos, para o ranking parecer um jogo novo e não um placar inflado.
        const int MaxBots = 150;

        /// Fixa os adversários: mudar a semente troca todos os nomes e pontuações.
        const int Seed = 20261120;

        /// Quantos retratos existem em AvatarProfileArt.portraits.
        const int PortraitCount = 4;

        static readonly string[] NameHead =
        {
            "Blu", "Cor", "Mel", "Zar", "Pip", "Lun", "Tav", "Gro",
            "Fen", "Mir", "Nix", "Oro", "Sab", "Tir", "Umb", "Vel",
            "Ana", "Bia", "Duda", "Leo", "Gabi", "Rafa", "Lia", "Teo",
        };

        static readonly string[] NameTail =
        {
            "cheez", "vante", "doria", "flix", "grim", "holo", "jito", "kane",
            "lume", "marsh", "nero", "pax", "quill", "roon", "stein", "thorn",
            "zinha", "inho", "star", "_br", "pop", "joy", "bee", "fox",
        };

        static readonly string[] GuildHead =
        {
            "Correio", "Selo", "Carta", "Pena", "Asa", "Pombo", "Lacre", "Postal",
        };

        static readonly string[] GuildTail =
        {
            "Real", "Dourado", "Perdido", "Veloz", "Antigo", "Secreto", "Azul", "Sem Fim",
        };

        public void Load(int maxPositions, Action<RankingResult> done)
        {
            if (done == null) return;
            done(Merge(null, Mathf.Max(1, maxPositions)));
        }

        /// Junta jogadores reais (pode ser null/vazio) com bots até "maxPositions", ordena por estrelas e numera.
        /// Se "real" não tiver a linha do jogador local (isMe), ela é acrescentada com os dados do aparelho.
        public static RankingResult Merge(List<RankingEntry> real, int maxPositions)
        {
            var result = new RankingResult();
            var all = new List<RankingEntry>(maxPositions);
            if (real != null) all.AddRange(real);

            var hasMe = false;
            for (var i = 0; i < all.Count; i++) if (all[i].isMe) { hasMe = true; break; }
            if (!hasMe) all.Add(RankingPlayer.Entry());

            var botCount = Mathf.Clamp(maxPositions - all.Count, 0, MaxBots);
            var day = DaysSinceEpoch();
            for (var i = 0; i < botCount; i++) all.Add(Bot(i, botCount, day));

            // Mais estrelas primeiro. Empate: o jogador local na frente, depois reais, depois bots.
            all.Sort((a, b) =>
            {
                var c = b.stars.CompareTo(a.stars);
                if (c != 0) return c;
                c = b.isMe.CompareTo(a.isMe);
                if (c != 0) return c;
                return IsBot(a).CompareTo(IsBot(b));
            });
            if (all.Count > maxPositions) all.RemoveRange(maxPositions, all.Count - maxPositions);

            for (var i = 0; i < all.Count; i++)
            {
                var entry = all[i];
                entry.rank = i + 1;
                result.entries.Add(entry);
                if (entry.isMe) result.myRank = entry.rank;
            }
            return result;
        }

        static bool IsBot(RankingEntry e) => e.playerId != null && e.playerId.StartsWith("bot", StringComparison.Ordinal);

        static int DaysSinceEpoch() => Mathf.Max(0, (int)(DateTime.UtcNow - BotEpoch).TotalDays);

        static RankingEntry Bot(int index, int count, int day)
        {
            var random = Hash(index);

            // Decrescente: o 1º perto de StartTopStars, o último perto de zero.
            var t = count <= 1 ? 0f : index / (float)(count - 1);
            var stars = Mathf.RoundToInt(StartTopStars * Mathf.Pow(1f - t, 2f));

            // Tranco de até 4 estrelas, só para a coluna não parecer uma régua.
            stars += (int)(random % 9) - 4;

            // Progresso diário: soma o ganho de cada dia desde BotEpoch (sorteado por bot e por dia).
            // Metade dos bots "parou de jogar" e não sobe mais.
            if (random % 2 != 0)
                for (var d = 0; d < day; d++) stars += (int)(Hash(index * 977 + d * 7919) % (BotDailyGain + 1));

            stars = Mathf.Clamp(stars, 0, MaxStars);

            var hasGuild = random % 5 != 0; // ~80% têm time
            return new RankingEntry
            {
                rank = index + 1,
                playerId = "bot" + index,
                playerName = NameHead[(int)((random >> 3) % (uint)NameHead.Length)]
                             + NameTail[(int)((random >> 8) % (uint)NameTail.Length)]
                             + (random % 3 == 0 ? string.Empty : (10 + (int)((random >> 13) % 90)).ToString()),
                guild = hasGuild
                    ? GuildHead[(int)((random >> 20) % (uint)GuildHead.Length)] + " " + GuildTail[(int)((random >> 24) % (uint)GuildTail.Length)]
                    : string.Empty,
                stars = stars,
                avatar = (int)((random >> 17) % PortraitCount),
                frame = (int)((random >> 11) % 2),
                nameStyle = random % 3 == 1 ? 1 + (int)((random >> 6) % (uint)(NameStyles.All.Length - 1)) : 0, // ~1/3 com nome estilizado
                isMe = false,
            };
        }

        /// Embaralhador determinístico (xorshift sobre índice + semente).
        static uint Hash(int index)
        {
            var x = (uint)(index * 2654435761u + Seed);
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            return x;
        }
    }
}
