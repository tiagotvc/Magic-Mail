// Guilda: a porta de entrada para as telas. Sabe quem é o jogador deste aparelho, guarda a guilda atual, avisa quando
// algo muda (Changed) e liga a guilda ao resto do jogo: moedas para criar, vidas doadas, moedas do baú e a
// pontuação de cada fase vencida. As regras em si ficam no backend (ver IGuildBackend).
// Uso típico numa tela:  var result = await GuildService.Join(id);  if (!result.ok) Mostrar(result.error);
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RoyalAves.Meta;
using RoyalAves.Save;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Guilds
{
    public static class GuildService
    {
        const string PlayerIdKey = "magic-mail-guild-player-id";

        /// Disparado depois de qualquer operação que muda a guilda atual (ou a falta dela).
        public static event Action Changed;

        static IGuildBackend backend;
        public static IGuildBackend Backend
        {
            get => backend ??= new LocalGuildBackend();
            set { backend = value; Current = null; }
        }

        public static GuildRules Rules => GuildRules.Instance;

        /// A guilda do jogador, como veio da última consulta (null = sem guilda). Atualize com RefreshAsync.
        public static Guild Current { get; private set; }

        /// O jogador deste aparelho, com o nível e as estrelas de agora.
        public static GuildPlayer Me
        {
            get
            {
                var id = PlayerPrefs.GetString(PlayerIdKey, "");
                if (string.IsNullOrEmpty(id))
                {
                    id = "player-" + Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(PlayerIdKey, id);
                    PlayerPrefs.Save();
                }
                return new GuildPlayer { id = id, name = MetaProgress.ProfileName, avatar = MetaProgress.Avatar, frame = MetaProgress.AvatarFrame, level = MetaProgress.LevelsWon, stars = MetaProgress.Stars };
            }
        }

        public static bool Unlocked => MetaProgress.LevelsWon >= Rules.unlockLevel;
        public static GuildMember MyMember => Current?.Member(Me.id);
        public static GuildRole MyRole => MyMember != null ? MyMember.role : GuildRole.Member;

        /// O título da guilda (pela reputação) e o próximo a conquistar.
        public static GuildRules.Title TitleOf(Guild guild) => guild != null ? Rules.TitleFor(guild.reputation) : null;
        public static GuildRules.Title NextTitleOf(Guild guild) => guild != null ? Rules.NextTitle(guild.reputation) : null;

        /// Vidas que os colegas já doaram e o jogador ainda não recolheu.
        public static int LivesWaiting
        {
            get
            {
                if (Current == null) return 0;
                var id = Me.id; var total = 0;
                foreach (var request in Current.lifeRequests)
                    if (request.requesterId == id) total += Mathf.Max(0, request.donors.Count - request.claimed);
                return total;
            }
        }

        /// Segundos até poder pedir vidas de novo (0 = já pode).
        public static long LifeRequestWait
        {
            get
            {
                var member = MyMember;
                if (member == null || member.lastLifeRequestAt <= 0) return 0;
                return Math.Max(0, member.lastLifeRequestAt + Rules.lifeRequestCooldownMinutes * 60L - GuildClock.Now);
            }
        }

        /// Moedas do baú semanal que o jogador pode recolher agora.
        public static int ChestCoinsWaiting
        {
            get
            {
                if (Current == null) return 0;
                var id = Me.id; var coins = 0;
                for (var i = 0; i < Rules.chestTiers.Count; i++)
                    if (Current.weeklyScore >= Rules.chestTiers[i].weeklyScore && !Current.chestClaims.Contains(id + "|" + i)) coins += Rules.chestTiers[i].coins;
                return coins;
            }
        }

        // ------------------------------------------------------------------------------------------ ligação com o jogo

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            SaveGame.RegisterKeys(LocalGuildBackend.SaveKey, PlayerIdKey);     // a guilda e a identidade do jogador vão no save da nuvem
            Current = null;
            LevelManager.OnWin -= OnLevelWon;
            LevelManager.OnWin += OnLevelWon;
        }

        static async void OnLevelWon()
        {
            try { Apply(await Backend.ReportLevelWonAsync(Me)); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// O save da nuvem foi aplicado no aparelho: descarta o que estava em memória.
        public static void InvalidateCache()
        {
            if (backend is LocalGuildBackend local) local.Reload();
            Current = null;
            Changed?.Invoke();
        }

        static int Coins => InitScript.Gems;

        static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            if (InitScript.Instance != null) InitScript.Instance.AddGems(amount);
            else Debug.Log($"Guilda: {amount} moedas ficariam com o jogador (fora do jogo, nada foi creditado).");
        }

        static GuildResult Apply(GuildResult result)
        {
            if (result == null || !result.ok) return result;
            var id = Me.id;
            if (result.guild != null && result.guild.Member(id) != null) Current = result.guild;
            else if (result.guild == null && !result.pending) { /* consulta sem guilda: mantém a atual */ }
            Changed?.Invoke();
            return result;
        }

        // ------------------------------------------------------------------------------------------ consulta

        public static async Task<Guild> RefreshAsync()
        {
            Current = await Backend.GetMineAsync(Me);
            Changed?.Invoke();
            return Current;
        }

        public static Task<List<Guild>> Search(string query) => Backend.SearchAsync(Me, query);
        public static Task<List<Guild>> Ranking(GuildRanking ranking, int count = 50) => Backend.RankingAsync(ranking, count);
        public static Task<Guild> Get(string guildId) => Backend.GetAsync(guildId);

        // ------------------------------------------------------------------------------------------ entrar e sair

        public static Task<GuildResult> Create(string name, string description, int emblem, GuildAccess access, int minLevel) =>
            Create(name, description, emblem, access, minLevel, 0);

        public static async Task<GuildResult> Create(string name, string description, int emblem, GuildAccess access, int minLevel, int league)
        {
            var cost = Rules.createCost;
            if (Coins < cost) return GuildResult.Fail($"Você precisa de {CoinFormat.Short(cost)} moedas para criar uma guilda.");
            var result = await Backend.CreateAsync(Me, name, description, emblem, access, minLevel, league);
            if (result.ok && cost > 0 && InitScript.Instance != null) InitScript.Instance.SpendGems(cost);
            return Apply(result);
        }

        public static async Task<GuildResult> Join(string guildId) => Apply(await Backend.JoinAsync(Me, guildId));
        public static async Task<GuildResult> CancelJoinRequest(string guildId) => Apply(await Backend.CancelJoinRequestAsync(Me, guildId));
        public static async Task<GuildResult> AnswerJoinRequest(string playerId, bool accept) => Apply(await Backend.AnswerJoinRequestAsync(Me, playerId, accept));

        public static async Task<GuildResult> Leave()
        {
            var result = await Backend.LeaveAsync(Me);
            if (result.ok) { Current = null; Changed?.Invoke(); }
            return result;
        }

        // ------------------------------------------------------------------------------------------ gestão

        public static async Task<GuildResult> Kick(string playerId) => Apply(await Backend.KickAsync(Me, playerId));
        public static async Task<GuildResult> SetRole(string playerId, GuildRole role) => Apply(await Backend.SetRoleAsync(Me, playerId, role));
        public static async Task<GuildResult> TransferLeadership(string playerId) => Apply(await Backend.TransferLeadershipAsync(Me, playerId));
        public static async Task<GuildResult> Edit(string name, string description, int emblem, GuildAccess access, int minLevel) =>
            Apply(await Backend.EditAsync(Me, name, description, emblem, access, minLevel));

        /// O que o jogador pode fazer com outro membro, para as telas mostrarem só os botões que valem.
        public static bool CanKick(GuildMember target) => target != null && MyMember != null && target != MyMember && MyRole >= GuildRole.CoLeader && MyRole > target.role;
        public static bool CanChangeRole(GuildMember target) => target != null && MyMember != null && target.id != Me.id && MyRole == GuildRole.Leader;
        public static bool CanManage => MyMember != null && MyRole >= GuildRole.CoLeader;

        // ------------------------------------------------------------------------------------------ conversa e vidas

        public static async Task<GuildResult> SendMessage(string text) => Apply(await Backend.SendMessageAsync(Me, text));
        public static async Task<GuildResult> RequestLives() => Apply(await Backend.RequestLivesAsync(Me));

        public static async Task<GuildResult> DonateLife(string requestId)
        {
            return Apply(await Backend.DonateLifeAsync(Me, requestId));
        }

        /// Coleta a moeda de ter ajudado. Devolve em amount quantas moedas entraram.
        public static async Task<GuildResult> ClaimHelpReward(string requestId)
        {
            var result = Apply(await Backend.ClaimHelpRewardAsync(Me, requestId));
            if (result.ok) AddCoins(result.amount);
            return result;
        }

        /// Recolhe as vidas doadas até encher as vidas do jogador; o que não couber continua guardado na guilda.
        public static async Task<GuildResult> ClaimLives()
        {
            var room = InitScript.Instance != null ? Mathf.Max(0, InitScript.Instance.CapOfLife - InitScript.lifes) : Rules.livesPerRequest;
            if (room <= 0) return GuildResult.Fail("Suas vidas já estão cheias.");
            var result = Apply(await Backend.ClaimLivesAsync(Me, room));
            if (result.ok && result.amount > 0 && InitScript.Instance != null) InitScript.Instance.AddLife(result.amount);
            return result;
        }

        public static async Task<GuildResult> ClaimChest()
        {
            var result = Apply(await Backend.ClaimChestAsync(Me));
            if (result.ok) AddCoins(result.amount);
            return result;
        }
    }
}
