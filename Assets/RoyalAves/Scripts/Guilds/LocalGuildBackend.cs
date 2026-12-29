// Guilda: o "servidor" que roda dentro do aparelho. Guarda as guildas no PlayerPrefs e aplica todas as regras
// (permissões, limites, prazos), exatamente como um servidor faria. Enquanto não houver servidor, só o jogador deste
// aparelho existe de verdade; os colegas só aparecem com GuildRules.simulateOtherPlayers ligado (teste).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace RoyalAves.Guilds
{
    public sealed class LocalGuildBackend : IGuildBackend
    {
        public const string SaveKey = "magic-mail-guild-v1";

        [Serializable]
        class Store
        {
            public List<Guild> guilds = new List<Guild>();
            public int nextId = 1;
        }

        Store store;
        Store Data => store ??= Load();
        static GuildRules R => GuildRules.Instance;

        static Store Load()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            Store loaded = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { loaded = JsonUtility.FromJson<Store>(json); }
                catch (Exception e) { Debug.LogWarning("Guilda: save ilegível, começando do zero. " + e.Message); }
            }
            return loaded ?? new Store();
        }

        void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        /// O save da nuvem foi aplicado no aparelho: relê na próxima consulta.
        public void Reload() => store = null;

        /// Apaga todas as guildas deste aparelho (testes).
        public void Wipe() { store = new Store(); Save(); }

        internal List<Guild> Guilds => Data.guilds;
        internal void Commit() => Save();
        internal string NewId(string prefix) => prefix + "-" + GuildClock.Now + "-" + Data.nextId++;

        // ------------------------------------------------------------------------------------------ apoio

        Guild Of(string playerId) => Data.guilds.Find(g => g.Member(playerId) != null);

        /// Vira a semana se for o caso e recalcula o poder dos membros.
        void Roll(Guild guild)
        {
            var week = GuildClock.WeekKey(GuildClock.Now);
            if (guild.weekKey != week)
            {
                if (!string.IsNullOrEmpty(guild.weekKey)) guild.lastWeekScore = guild.weeklyScore;
                guild.weekKey = week;
                guild.weeklyScore = 0;
                guild.chestClaims.Clear();
                foreach (var member in guild.members) { member.weeklyScore = 0; member.weeklyHelps = 0; }
            }
            foreach (var member in guild.members) member.power = R.PowerOf(member);
        }

        static void Refresh(GuildMember member, GuildPlayer actor)
        {
            member.name = actor.name; member.avatar = actor.avatar; member.frame = actor.frame;
            member.level = actor.level; member.stars = actor.stars;
            member.lastSeenAt = GuildClock.Now;
        }

        GuildMember NewMember(string id, string name, int avatar, int level, int stars, GuildRole role)
        {
            var member = new GuildMember { id = id, name = name, avatar = avatar, level = level, stars = stars, role = role, joinedAt = GuildClock.Now, lastSeenAt = GuildClock.Now };
            member.power = R.PowerOf(member);
            return member;
        }

        internal void Post(Guild guild, GuildMessageKind kind, string authorId, string authorName, string text, string requestId = null)
        {
            guild.messages.Add(new GuildMessage { id = NewId("msg"), authorId = authorId, authorName = authorName, kind = kind, text = text, requestId = requestId, at = GuildClock.Now });
            var extra = guild.messages.Count - R.messageHistory;
            if (extra > 0) guild.messages.RemoveRange(0, extra);
        }

        string CheckName(string name, Guild except)
        {
            if (name.Length < R.nameMinLength) return $"Use um nome com pelo menos {R.nameMinLength} letras.";
            if (name.Length > R.nameMaxLength) return $"Use um nome com até {R.nameMaxLength} letras.";
            if (Data.guilds.Exists(g => g != except && string.Equals(g.name, name, StringComparison.OrdinalIgnoreCase))) return "Já existe uma guilda com esse nome.";
            return null;
        }

        static string Clip(string text, int max)
        {
            text = (text ?? "").Trim();
            return text.Length > max ? text.Substring(0, max) : text;
        }

        static Task<GuildResult> Done(GuildResult result) => Task.FromResult(result);
        static Task<GuildResult> Fail(string error) => Task.FromResult(GuildResult.Fail(error));

        /// A guilda do jogador e o registro dele nela, já com a semana em dia.
        bool Mine(GuildPlayer actor, out Guild guild, out GuildMember member)
        {
            guild = actor != null ? Of(actor.id) : null;
            member = guild?.Member(actor.id);
            if (guild == null) return false;
            Roll(guild);
            Refresh(member, actor);
            return true;
        }

        // ------------------------------------------------------------------------------------------ consulta

        public Task<Guild> GetMineAsync(GuildPlayer actor)
        {
            if (Simulate) GuildSimulation.Tick(this, actor);
            if (!Mine(actor, out var guild, out _)) return Task.FromResult<Guild>(null);
            Save();
            return Task.FromResult(guild);
        }

        public Task<Guild> GetAsync(string guildId)
        {
            var guild = Data.guilds.Find(g => g.id == guildId);
            if (guild != null) Roll(guild);
            return Task.FromResult(guild);
        }

        /// Colegas e guildas de mentira: ligados no editor (para ver as telas sem servidor) ou pela opção das regras; nunca em build de loja.
        bool Simulate => R.simulateOtherPlayers || Application.isEditor;

        public Task<List<Guild>> SearchAsync(GuildPlayer actor, string query)
        {
            if (Simulate) GuildSimulation.SeedDirectory(this);
            query = (query ?? "").Trim();
            IEnumerable<Guild> found = Data.guilds;
            foreach (var guild in Data.guilds) Roll(guild);
            if (query.Length > 0) found = found.Where(g => g.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
            else found = found.Where(g => !g.IsFull && g.minLevel <= actor.level && !g.removedIds.Contains(actor.id));   // sugestões
            return Task.FromResult(found.OrderBy(g => g.access).ThenByDescending(g => g.members.Count).ThenByDescending(g => g.Power).Take(30).ToList());
        }

        public Task<List<Guild>> RankingAsync(GuildRanking ranking, int count)
        {
            foreach (var guild in Data.guilds) Roll(guild);
            Func<Guild, int> key = ranking == GuildRanking.Power ? g => g.Power : ranking == GuildRanking.Reputation ? (Func<Guild, int>)(g => g.reputation) : g => g.weeklyScore;
            return Task.FromResult(Data.guilds.OrderByDescending(key).ThenBy(g => g.createdAt).Take(Mathf.Max(1, count)).ToList());
        }

        // ------------------------------------------------------------------------------------------ entrar e sair

        public Task<GuildResult> CreateAsync(GuildPlayer actor, string name, string description, int emblem, GuildAccess access, int minLevel, int league = 0)
        {
            if (actor.level < R.unlockLevel) return Fail($"As guildas abrem na fase {R.unlockLevel}.");
            if (Of(actor.id) != null) return Fail("Saia da sua guilda antes de criar outra.");
            name = (name ?? "").Trim();
            var problem = CheckName(name, null);
            if (problem != null) return Fail(problem);
            if (minLevel < 0 || minLevel > actor.level) return Fail("Escolha um nível mínimo até o seu nível atual.");
            var guild = new Guild
            {
                id = NewId("guild"), name = name, description = Clip(description, R.descriptionMaxLength), emblem = Mathf.Max(0, emblem),
                access = access, minLevel = minLevel, league = Mathf.Max(0, league), capacity = R.capacity, createdAt = GuildClock.Now, weekKey = GuildClock.WeekKey(GuildClock.Now),
            };
            guild.members.Add(NewMember(actor.id, actor.name, actor.avatar, actor.level, actor.stars, GuildRole.Leader));
            foreach (var other in Data.guilds) other.joinRequests.RemoveAll(r => r.playerId == actor.id);
            Data.guilds.Add(guild);
            Post(guild, GuildMessageKind.System, null, null, $"{actor.name} fundou a guilda.");
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> JoinAsync(GuildPlayer actor, string guildId)
        {
            if (actor.level < R.unlockLevel) return Fail($"As guildas abrem na fase {R.unlockLevel}.");
            if (Of(actor.id) != null) return Fail("Você já está em uma guilda.");
            var guild = Data.guilds.Find(g => g.id == guildId);
            if (guild == null) return Fail("Guilda não encontrada.");
            Roll(guild);
            if (guild.removedIds.Contains(actor.id)) return Fail("Você foi removido desta guilda e não pode voltar.");
            if (guild.IsFull) return Fail("Esta guilda está cheia.");
            if (actor.level < guild.minLevel) return Fail($"Esta guilda pede a fase {guild.minLevel}.");
            if (guild.access == GuildAccess.Closed)
            {
                if (!guild.joinRequests.Exists(r => r.playerId == actor.id))
                {
                    if (guild.joinRequests.Count >= 30) return Fail("Esta guilda tem pedidos demais esperando resposta.");
                    guild.joinRequests.Add(new GuildJoinRequest { playerId = actor.id, name = actor.name, avatar = actor.avatar, level = actor.level, at = GuildClock.Now });
                }
                Save();
                return Done(GuildResult.Ok(guild, 0, true));
            }
            guild.members.Add(NewMember(actor.id, actor.name, actor.avatar, actor.level, actor.stars, GuildRole.Member));
            foreach (var other in Data.guilds) other.joinRequests.RemoveAll(r => r.playerId == actor.id);
            Post(guild, GuildMessageKind.System, null, null, $"{actor.name} entrou na guilda.");
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> CancelJoinRequestAsync(GuildPlayer actor, string guildId)
        {
            var guild = Data.guilds.Find(g => g.id == guildId);
            if (guild == null) return Fail("Guilda não encontrada.");
            guild.joinRequests.RemoveAll(r => r.playerId == actor.id);
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> AnswerJoinRequestAsync(GuildPlayer actor, string playerId, bool accept)
        {
            if (!Mine(actor, out var guild, out var me)) return Fail("Você não está em uma guilda.");
            if (me.role < GuildRole.CoLeader) return Fail("Só o líder e os colíderes respondem pedidos.");
            var request = guild.joinRequests.Find(r => r.playerId == playerId);
            if (request == null) return Fail("Este pedido não existe mais.");
            guild.joinRequests.Remove(request);
            if (accept)
            {
                if (guild.IsFull) { Save(); return Fail("A guilda está cheia."); }
                if (Of(playerId) != null) { Save(); return Fail("Este jogador já entrou em outra guilda."); }
                guild.members.Add(NewMember(request.playerId, request.name, request.avatar, request.level, 0, GuildRole.Member));
                foreach (var other in Data.guilds) other.joinRequests.RemoveAll(r => r.playerId == playerId);
                Post(guild, GuildMessageKind.System, null, null, $"{request.name} entrou na guilda.");
            }
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> LeaveAsync(GuildPlayer actor)
        {
            if (!Mine(actor, out var guild, out var me)) return Fail("Você não está em uma guilda.");
            guild.members.Remove(me);
            guild.lifeRequests.RemoveAll(r => r.requesterId == actor.id);
            if (guild.members.Count == 0) Data.guilds.Remove(guild);
            else
            {
                if (me.role == GuildRole.Leader)
                {
                    // a liderança passa para o colíder mais antigo; sem colíder, para o membro mais antigo
                    var heir = guild.members.OrderByDescending(m => m.role).ThenBy(m => m.joinedAt).First();
                    heir.role = GuildRole.Leader;
                    Post(guild, GuildMessageKind.System, null, null, $"{heir.name} agora lidera a guilda.");
                }
                Post(guild, GuildMessageKind.System, null, null, $"{actor.name} saiu da guilda.");
            }
            Save();
            return Done(GuildResult.Ok());
        }

        // ------------------------------------------------------------------------------------------ gestão

        public Task<GuildResult> KickAsync(GuildPlayer actor, string playerId)
        {
            if (!Mine(actor, out var guild, out var me)) return Fail("Você não está em uma guilda.");
            var target = guild.Member(playerId);
            if (target == null) return Fail("Este jogador não está na guilda.");
            if (target == me) return Fail("Para sair, use a opção de sair da guilda.");
            if (me.role < GuildRole.CoLeader || me.role <= target.role) return Fail("Você não tem permissão para remover este jogador.");
            guild.members.Remove(target);
            guild.lifeRequests.RemoveAll(r => r.requesterId == playerId);
            if (!guild.removedIds.Contains(playerId)) guild.removedIds.Add(playerId);
            Post(guild, GuildMessageKind.System, null, null, $"{target.name} foi removido da guilda.");
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> SetRoleAsync(GuildPlayer actor, string playerId, GuildRole role)
        {
            if (!Mine(actor, out var guild, out var me)) return Fail("Você não está em uma guilda.");
            if (me.role != GuildRole.Leader) return Fail("Só o líder muda os cargos.");
            var target = guild.Member(playerId);
            if (target == null || target == me) return Fail("Escolha outro membro da guilda.");
            if (role == GuildRole.Leader) return Fail("Para passar a liderança, use a opção de transferir.");
            if (role == GuildRole.CoLeader && target.role != GuildRole.CoLeader && guild.members.Count(m => m.role == GuildRole.CoLeader) >= R.maxCoLeaders)
                return Fail($"A guilda já tem {R.maxCoLeaders} colíderes.");
            if (target.role != role)
            {
                target.role = role;
                Post(guild, GuildMessageKind.System, null, null, role == GuildRole.CoLeader ? $"{target.name} agora é colíder." : $"{target.name} voltou a ser membro.");
            }
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> TransferLeadershipAsync(GuildPlayer actor, string playerId)
        {
            if (!Mine(actor, out var guild, out var me)) return Fail("Você não está em uma guilda.");
            if (me.role != GuildRole.Leader) return Fail("Só o líder passa a liderança.");
            var target = guild.Member(playerId);
            if (target == null || target == me) return Fail("Escolha outro membro da guilda.");
            target.role = GuildRole.Leader;
            me.role = GuildRole.CoLeader;
            Post(guild, GuildMessageKind.System, null, null, $"{target.name} agora lidera a guilda.");
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> EditAsync(GuildPlayer actor, string name, string description, int emblem, GuildAccess access, int minLevel)
        {
            if (!Mine(actor, out var guild, out var me)) return Fail("Você não está em uma guilda.");
            if (me.role < GuildRole.CoLeader) return Fail("Só o líder e os colíderes editam a guilda.");
            name = (name ?? "").Trim();
            var problem = CheckName(name, guild);
            if (problem != null) return Fail(problem);
            if (minLevel < 0) return Fail("O nível mínimo não pode ser negativo.");
            guild.name = name; guild.description = Clip(description, R.descriptionMaxLength); guild.emblem = Mathf.Max(0, emblem);
            guild.access = access; guild.minLevel = minLevel;
            Save();
            return Done(GuildResult.Ok(guild));
        }

        // ------------------------------------------------------------------------------------------ conversa e vidas

        public Task<GuildResult> SendMessageAsync(GuildPlayer actor, string text)
        {
            if (!Mine(actor, out var guild, out _)) return Fail("Você não está em uma guilda.");
            text = Clip(text, R.messageMaxLength);
            if (text.Length == 0) return Fail("Escreva uma mensagem.");
            Post(guild, GuildMessageKind.Text, actor.id, actor.name, text);
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> RequestLivesAsync(GuildPlayer actor)
        {
            if (!Mine(actor, out var guild, out var me)) return Fail("Você não está em uma guilda.");
            var now = GuildClock.Now;
            if (guild.lifeRequests.Exists(r => r.requesterId == actor.id && !(r.Full && r.claimed >= r.donors.Count))) return Fail("Você já tem um pedido de vidas aberto.");
            var wait = me.lastLifeRequestAt + R.lifeRequestCooldownMinutes * 60L - now;
            if (me.lastLifeRequestAt > 0 && wait > 0) return Fail($"Você pode pedir vidas de novo em {FormatWait(wait)}.");
            guild.lifeRequests.RemoveAll(r => r.requesterId == actor.id);        // o pedido anterior já foi todo recolhido
            var request = new GuildLifeRequest { id = NewId("life"), requesterId = actor.id, createdAt = now, needed = R.livesPerRequest };
            guild.lifeRequests.Add(request);
            me.lastLifeRequestAt = now;
            Post(guild, GuildMessageKind.LifeRequest, actor.id, actor.name, "pediu vidas.", request.id);
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public static string FormatWait(long seconds)
        {
            seconds = Math.Max(0, seconds);
            if (seconds >= 3600) return $"{seconds / 3600} h {seconds % 3600 / 60} min";
            return seconds >= 60 ? $"{seconds / 60} min" : $"{seconds} s";
        }

        public Task<GuildResult> DonateLifeAsync(GuildPlayer actor, string requestId)
        {
            if (!Mine(actor, out var guild, out var me)) return Fail("Você não está em uma guilda.");
            var request = guild.lifeRequests.Find(r => r.id == requestId);
            if (request == null) return Fail("Este pedido não existe mais.");
            if (request.requesterId == actor.id) return Fail("Você não pode ajudar o seu próprio pedido.");
            if (request.donors.Contains(actor.id)) return Fail("Você já ajudou neste pedido.");
            if (request.Full) return Fail("Este pedido já recebeu todas as vidas.");
            request.donors.Add(actor.id);
            me.weeklyHelps++; me.totalHelps++;
            me.power = R.PowerOf(me);
            guild.reputation += R.reputationPerDonation;
            Save();
            return Done(GuildResult.Ok(guild));   // a moeda vem depois, ao tocar no botão (ClaimHelpRewardAsync)
        }

        public Task<GuildResult> ClaimHelpRewardAsync(GuildPlayer actor, string requestId)
        {
            if (!Mine(actor, out var guild, out _)) return Fail("Você não está em uma guilda.");
            var request = guild.lifeRequests.Find(r => r.id == requestId);
            if (request == null || !request.donors.Contains(actor.id)) return Fail("Você não ajudou neste pedido.");
            if (request.rewarded.Contains(actor.id)) return Fail("Você já coletou esta moeda.");
            request.rewarded.Add(actor.id);
            Save();
            return Done(GuildResult.Ok(guild, R.coinsPerDonation));
        }

        public Task<GuildResult> ClaimLivesAsync(GuildPlayer actor, int max)
        {
            if (!Mine(actor, out var guild, out _)) return Fail("Você não está em uma guilda.");
            var lives = 0;
            foreach (var request in guild.lifeRequests.Where(r => r.requesterId == actor.id))
            {
                var take = Mathf.Min(Mathf.Max(0, max - lives), Mathf.Max(0, request.donors.Count - request.claimed));
                lives += take;
                request.claimed += take;
            }
            Save();
            return Done(GuildResult.Ok(guild, lives));
        }

        // ------------------------------------------------------------------------------------------ progresso

        public Task<GuildResult> ReportLevelWonAsync(GuildPlayer actor)
        {
            if (!Mine(actor, out var guild, out var me)) return Done(GuildResult.Ok());       // sem guilda: nada a registrar
            me.weeklyScore++;
            me.power = R.PowerOf(me);
            var before = guild.weeklyScore;
            guild.weeklyScore++;
            guild.reputation += R.reputationPerLevelWon;
            for (var i = 0; i < R.chestTiers.Count; i++)
            {
                var tier = R.chestTiers[i];
                if (before < tier.weeklyScore && guild.weeklyScore >= tier.weeklyScore)
                {
                    guild.reputation += tier.reputation;
                    Post(guild, GuildMessageKind.System, null, null, $"O baú da guilda abriu o nível {i + 1}!");
                }
            }
            Save();
            return Done(GuildResult.Ok(guild));
        }

        public Task<GuildResult> ClaimChestAsync(GuildPlayer actor)
        {
            if (!Mine(actor, out var guild, out _)) return Fail("Você não está em uma guilda.");
            var coins = 0;
            for (var i = 0; i < R.chestTiers.Count; i++)
            {
                var claim = actor.id + "|" + i;
                if (guild.weeklyScore < R.chestTiers[i].weeklyScore || guild.chestClaims.Contains(claim)) continue;
                guild.chestClaims.Add(claim);
                coins += R.chestTiers[i].coins;
            }
            if (coins == 0) return Fail("Não há prêmio do baú para recolher agora.");
            Save();
            return Done(GuildResult.Ok(guild, coins));
        }
    }
}
