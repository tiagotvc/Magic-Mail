// Menu Royal Aves > Guilda > Painel de teste. Exercita toda a lógica da guilda sem tela nem arte: criar, buscar,
// entrar, sair, cargos, conversa, pedido e doação de vidas, baú semanal, ranking, e adiantar o relógio para ver
// prazos e a virada da semana. Funciona fora do Play (moedas e vidas só são creditadas de verdade dentro do jogo).
using System;
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Guilds;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed class GuildTestPanel : EditorWindow
    {
        string guildName = "Corujas do Selo", description = "Guilda de teste", query = "", chat = "Olá, guilda!", log = "";
        int minLevel; GuildAccess access = GuildAccess.Open;
        Vector2 scroll;
        List<Guild> found = new List<Guild>();

        [MenuItem("Royal Aves/Guilda/Painel de teste")]
        static void Open() => GetWindow<GuildTestPanel>("Guilda (teste)");

        void OnEnable() => Refresh();

        void Refresh() => GuildService.RefreshAsync().GetAwaiter().GetResult();

        void Run(string label, Func<System.Threading.Tasks.Task<GuildResult>> action)
        {
            try
            {
                var result = action().GetAwaiter().GetResult();
                log = label + ": " + (result.ok ? "ok" + (result.pending ? " (pedido enviado)" : "") + (result.amount > 0 ? $" (+{result.amount})" : "") : "FALHOU — " + result.error);
            }
            catch (Exception e) { log = label + ": erro — " + e.Message; Debug.LogException(e); }
            Refresh();
        }

        void OnGUI()
        {
            var rules = GuildService.Rules;
            var me = GuildService.Me;
            var guild = GuildService.Current;
            scroll = EditorGUILayout.BeginScrollView(scroll);

            EditorGUILayout.LabelField("Jogador", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{me.name} · fase {me.level} · {me.stars} estrelas · guildas abrem na fase {rules.unlockLevel} ({(GuildService.Unlocked ? "liberado" : "bloqueado")})");
            using (new EditorGUILayout.HorizontalScope())
            {
                rules.simulateOtherPlayers = EditorGUILayout.ToggleLeft("Simular outros jogadores (só teste)", rules.simulateOtherPlayers);
                if (GUILayout.Button("+1 hora")) { GuildClock.OffsetSeconds += 3600; Refresh(); }
                if (GUILayout.Button("+1 dia")) { GuildClock.OffsetSeconds += 86400; Refresh(); }
                if (GUILayout.Button("+1 semana")) { GuildClock.OffsetSeconds += 604800; Refresh(); }
                if (GUILayout.Button("Relógio real")) { GuildClock.OffsetSeconds = 0; Refresh(); }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Apagar todas as guildas deste aparelho") && GuildService.Backend is LocalGuildBackend local) { local.Wipe(); found.Clear(); Refresh(); log = "Guildas apagadas."; }
                if (GUILayout.Button("Atualizar")) Refresh();
            }
            if (!string.IsNullOrEmpty(log)) EditorGUILayout.HelpBox(log, log.Contains("FALHOU") || log.Contains("erro") ? MessageType.Warning : MessageType.Info);

            EditorGUILayout.Space();
            if (guild == null) DrawWithoutGuild(rules);
            else DrawGuild(guild, me, rules);
            EditorGUILayout.EndScrollView();
        }

        void DrawWithoutGuild(GuildRules rules)
        {
            EditorGUILayout.LabelField($"Criar guilda ({rules.createCost} moedas)", EditorStyles.boldLabel);
            guildName = EditorGUILayout.TextField("Nome", guildName);
            description = EditorGUILayout.TextField("Descrição", description);
            access = (GuildAccess)EditorGUILayout.EnumPopup("Acesso", access);
            minLevel = EditorGUILayout.IntField("Nível mínimo", minLevel);
            if (GUILayout.Button("Criar")) Run("Criar", () => GuildService.Create(guildName, description, 0, access, minLevel));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Buscar guildas (vazio = sugestões)", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                query = EditorGUILayout.TextField(query);
                if (GUILayout.Button("Buscar", GUILayout.Width(80))) found = GuildService.Search(query).GetAwaiter().GetResult();
            }
            foreach (var item in found)
                using (new EditorGUILayout.HorizontalScope())
                {
                    var title = rules.TitleFor(item.reputation);
                    EditorGUILayout.LabelField($"{item.name} · {item.members.Count}/{item.capacity} · {(item.access == GuildAccess.Open ? "aberta" : "fechada")} · fase {item.minLevel}+ · poder {item.Power} · {title?.name}");
                    if (GUILayout.Button(item.access == GuildAccess.Open ? "Entrar" : "Pedir", GUILayout.Width(70))) Run("Entrar", () => GuildService.Join(item.id));
                }
        }

        void DrawGuild(Guild guild, GuildPlayer me, GuildRules rules)
        {
            var title = rules.TitleFor(guild.reputation); var next = rules.NextTitle(guild.reputation);
            EditorGUILayout.LabelField(guild.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Título: {title?.name}" + (next != null ? $"  (próximo: {next.name} com {next.reputation} de reputação)" : "  (título máximo)"));
            EditorGUILayout.LabelField($"Reputação {guild.reputation} · Poder {guild.Power} · Semana {guild.weeklyScore} (anterior {guild.lastWeekScore}) · {guild.members.Count}/{guild.capacity} membros · {(guild.access == GuildAccess.Open ? "aberta" : "fechada")}");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Venci uma fase")) Run("Fase vencida", () => GuildService.Backend.ReportLevelWonAsync(me));
                if (GUILayout.Button($"Recolher baú ({GuildService.ChestCoinsWaiting} moedas)")) Run("Baú", GuildService.ClaimChest);
                if (GUILayout.Button("Sair da guilda")) Run("Sair", GuildService.Leave);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                var wait = GuildService.LifeRequestWait;
                if (GUILayout.Button(wait > 0 ? $"Pedir vidas (em {LocalGuildBackend.FormatWait(wait)})" : "Pedir vidas")) Run("Pedir vidas", GuildService.RequestLives);
                if (GUILayout.Button($"Recolher vidas ({GuildService.LivesWaiting})")) Run("Recolher vidas", GuildService.ClaimLives);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Membros", EditorStyles.boldLabel);
            foreach (var member in guild.members.OrderByDescending(m => m.role).ThenByDescending(m => m.power).ToList())
                using (new EditorGUILayout.HorizontalScope())
                {
                    var role = member.role == GuildRole.Leader ? "Líder" : member.role == GuildRole.CoLeader ? "Colíder" : "Membro";
                    EditorGUILayout.LabelField($"{(member.id == me.id ? "► " : "")}{member.name} · {role} · fase {member.level} · poder {member.power} · semana {member.weeklyScore} · ajudas {member.weeklyHelps}");
                    if (GuildService.CanChangeRole(member))
                    {
                        if (GUILayout.Button(member.role == GuildRole.CoLeader ? "Rebaixar" : "Colíder", GUILayout.Width(70)))
                            Run("Cargo", () => GuildService.SetRole(member.id, member.role == GuildRole.CoLeader ? GuildRole.Member : GuildRole.CoLeader));
                        if (GUILayout.Button("Líder", GUILayout.Width(50))) Run("Transferir", () => GuildService.TransferLeadership(member.id));
                    }
                    if (GuildService.CanKick(member) && GUILayout.Button("Remover", GUILayout.Width(70))) Run("Remover", () => GuildService.Kick(member.id));
                }

            if (guild.joinRequests.Count > 0)
            {
                EditorGUILayout.LabelField("Pedidos para entrar", EditorStyles.boldLabel);
                foreach (var request in guild.joinRequests.ToList())
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"{request.name} · fase {request.level}");
                        if (GUILayout.Button("Aceitar", GUILayout.Width(70))) Run("Aceitar", () => GuildService.AnswerJoinRequest(request.playerId, true));
                        if (GUILayout.Button("Recusar", GUILayout.Width(70))) Run("Recusar", () => GuildService.AnswerJoinRequest(request.playerId, false));
                    }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Pedidos de vida", EditorStyles.boldLabel);
            foreach (var request in guild.lifeRequests.ToList())
                using (new EditorGUILayout.HorizontalScope())
                {
                    var owner = guild.Member(request.requesterId);
                    EditorGUILayout.LabelField($"{owner?.name ?? "?"} · {request.donors.Count}/{request.needed}");
                    if (request.requesterId != me.id && !request.Full && !request.donors.Contains(me.id) && GUILayout.Button("Ajudar", GUILayout.Width(70)))
                        Run("Ajudar", () => GuildService.DonateLife(request.id));
                }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Conversa (últimas 12)", EditorStyles.boldLabel);
            foreach (var message in guild.messages.Skip(Mathf.Max(0, guild.messages.Count - 12)))
                EditorGUILayout.LabelField(message.kind == GuildMessageKind.System ? "· " + message.text : message.authorName + ": " + message.text, EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                chat = EditorGUILayout.TextField(chat);
                if (GUILayout.Button("Enviar", GUILayout.Width(70))) Run("Mensagem", () => GuildService.SendMessage(chat));
            }
        }
    }
}
