// Ranking de mentira, gerado no próprio aparelho, para a tela ter 1000 posições para mostrar enquanto não
// existe servidor. É determinístico: a mesma semente dá sempre os mesmos adversários, então a lista não
// embaralha a cada vez que o jogador abre a aba — só a posição DELE muda, conforme ganha estrelas.
//
// A curva de estrelas vai de MaxStars (1º lugar) até quase zero (último), com um tranco pequeno para os
// números não parecerem uma régua. O jogador local é encaixado por quantidade de estrelas, então a linha
// verde sobe sozinha quando ele joga.
//
// Para trocar pelo ranking de verdade, escreva outra IRankingSource e atribua em RankingScreen.Source.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Meta
{
    public class LocalRankingSource : IRankingSource
    {
        /// Teto de estrelas de um adversário. São 201 níveis a 3 estrelas, então 603 é o máximo possível.
        const int MaxStars = 600;

        /// Fixa os adversários: mudar a semente troca todos os nomes e pontuações.
        const int Seed = 20261120;

        static readonly string[] NameHead =
        {
            "Blu", "Cor", "Mel", "Zar", "Pip", "Lun", "Tav", "Gro",
            "Fen", "Mir", "Nix", "Oro", "Sab", "Tir", "Umb", "Vel",
        };

        static readonly string[] NameTail =
        {
            "cheez", "vante", "doria", "flix", "grim", "holo", "jito", "kane",
            "lume", "marsh", "nero", "pax", "quill", "roon", "stein", "thorn",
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
            done(Build(Mathf.Max(1, maxPositions)));
        }

        static RankingResult Build(int maxPositions)
        {
            var result = new RankingResult();

            // Um lugar fica reservado para o jogador local.
            var rivalCount = maxPositions - 1;
            var rivals = new List<RankingEntry>(rivalCount);
            for (var i = 0; i < rivalCount; i++) rivals.Add(Rival(i, rivalCount));

            // A curva já sai decrescente, mas o tranco pode inverter vizinhos; ordena para garantir.
            rivals.Sort((a, b) => b.stars.CompareTo(a.stars));

            // Encaixa o jogador local por estrelas: ele fica na frente do primeiro adversário que tiver menos.
            var me = RankingPlayer.Entry();
            var myIndex = rivalCount;
            for (var i = 0; i < rivals.Count; i++)
                if (rivals[i].stars < me.stars) { myIndex = i; break; }

            for (var i = 0; i < rivals.Count; i++)
            {
                if (i == myIndex) result.entries.Add(me);
                result.entries.Add(rivals[i]);
            }
            if (myIndex >= rivals.Count) result.entries.Add(me);

            // Numera as posições e devolve onde o jogador caiu.
            for (var i = 0; i < result.entries.Count; i++)
            {
                var entry = result.entries[i];
                entry.rank = i + 1;
                result.entries[i] = entry;
                if (entry.isMe) result.myRank = entry.rank;
            }

            return result;
        }

        static RankingEntry Rival(int index, int count)
        {
            var random = Hash(index);

            // Decrescente: o 1º perto de MaxStars, o último perto de zero.
            var t = count <= 1 ? 0f : index / (float)(count - 1);
            var stars = Mathf.RoundToInt(MaxStars * Mathf.Pow(1f - t, 2f));

            // Tranco de até 4 estrelas, só para a coluna não parecer uma régua.
            stars = Mathf.Clamp(stars + (int)(random % 9) - 4, 0, MaxStars);

            var hasGuild = random % 5 != 0; // ~80% têm time
            return new RankingEntry
            {
                rank = index + 1,
                playerId = "bot" + index,
                playerName = NameHead[(int)(random >> 3) % NameHead.Length]
                             + NameTail[(int)(random >> 8) % NameTail.Length]
                             + (10 + (int)(random >> 13) % 90),
                guild = hasGuild
                    ? GuildHead[(int)(random >> 20) % GuildHead.Length] + " " + GuildTail[(int)(random >> 24) % GuildTail.Length]
                    : string.Empty,
                stars = stars,
                avatar = (int)(random >> 17) % 8,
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
