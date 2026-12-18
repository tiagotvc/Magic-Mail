// Dados do ranking: o que é uma posição, de onde elas vêm, e quantas estrelas o jogador tem de verdade.
//
// O ranking é por estrelas acumuladas. Cuidado com a diferença:
//   MetaProgress.Stars      -> SALDO de estrelas; cai quando o jogador gasta em melhorias de área.
//   RankingPlayer.Stars     -> ACUMULADO; a soma do que cada nível já creditou, nunca diminui.
// É o acumulado que vale para ranking, senão quem gasta em melhorias "perde posições" sem jogar pior.
//
// A tela conversa com um IRankingSource, não com o servidor direto. Hoje existe só a LocalRankingSource
// (gera adversários no próprio aparelho, para a tela ter o que mostrar). Quando o ranking de verdade
// subir, é só escrever outra implementação e atribuir em RankingScreen.Source — a tela não muda.
using System;
using System.Collections.Generic;

namespace RoyalAves.Meta
{
    /// Uma posição do ranking.
    [Serializable]
    public struct RankingEntry
    {
        /// 1 = primeiro lugar.
        public int rank;
        public string playerId;
        public string playerName;
        /// Nome do time/guilda; vazio quando o jogador não tem time.
        public string guild;
        /// Estrelas acumuladas, o que ordena o ranking.
        public int stars;
        /// Índice do retrato (AvatarProfileArt.portraits).
        public int avatar;
        /// Índice da moldura (AvatarProfileArt.frames).
        public int frame;
        /// Estilo do nome (NameStyles.All); 0 = clássico.
        public int nameStyle;
        /// true só na linha de quem está com o app aberto: é a linha que aparece em verde.
        public bool isMe;
    }

    /// Resposta de uma consulta ao ranking.
    public class RankingResult
    {
        /// Posições em ordem, da 1ª à última. entries[i].rank == i + 1.
        public readonly List<RankingEntry> entries = new List<RankingEntry>();

        /// Posição do jogador local, 1-based; -1 quando ele não entrou na faixa consultada.
        public int myRank = -1;

        /// Mensagem de erro, ou null quando deu certo.
        public string error;

        public bool Ok => error == null && entries.Count > 0;

        /// Índice do jogador local dentro de "entries", ou -1.
        public int MyIndex => myRank >= 1 && myRank <= entries.Count ? myRank - 1 : -1;
    }

    /// De onde a tela de ranking tira as posições.
    public interface IRankingSource
    {
        /// Busca as "maxPositions" primeiras posições. O callback pode ser chamado na hora (fonte local)
        /// ou vários frames depois (rede); a tela aguenta os dois.
        void Load(int maxPositions, Action<RankingResult> done);
    }

    /// Os dados do próprio jogador que entram na linha verde.
    public static class RankingPlayer
    {
        public const string Id = "me";

        /// Estrelas ACUMULADAS: a soma do que cada nível já creditou. Ver o comentário no topo do arquivo.
        public static int Stars
        {
            get
            {
                var total = 0;
                var records = MetaProgress.Records;
                for (var i = 0; i < records.Count; i++)
                    if (records[i].awardedStars > 0) total += records[i].awardedStars;
                return total;
            }
        }

        public static string Name => MetaProgress.ProfileName;

        public static string Guild
        {
            get
            {
                var team = MetaProgress.CurrentTeam;
                return team == null || string.IsNullOrEmpty(team.name) ? string.Empty : team.name;
            }
        }

        public static int Avatar => MetaProgress.Avatar;
        public static int Frame => MetaProgress.AvatarFrame;
        public static int NameStyle => MetaProgress.NameStyle;

        /// A linha do jogador local, sem posição ainda (quem define o rank é a fonte).
        public static RankingEntry Entry() => new RankingEntry
        {
            rank = -1,
            playerId = Id,
            playerName = Name,
            guild = Guild,
            stars = Stars,
            avatar = Avatar,
            frame = Frame,
            nameStyle = NameStyle,
            isMe = true,
        };
    }
}
