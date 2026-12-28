// Ficha de equipe de exemplo para ver a tela sem jogar: abre a ficha (Solar ou Lunar) com dados e membros inventados.
// Só mexe na instância da cena aberta (nada vai para o prefab); se a cena for salva, o que ficou aberto vai junto.
using RoyalAves.Guilds;
using RoyalAves.Meta;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class TeamInfoMock
    {
        [MenuItem("Royal Magic/Tela de equipes/Ficha de exemplo (Solar)")]
        static void Solar() => Open(1);

        [MenuItem("Royal Magic/Tela de equipes/Ficha de exemplo (Lunar)")]
        static void Lunar() => Open(0);

        [MenuItem("Royal Magic/Tela de equipes/Conversa de exemplo (Lunar)")]
        static void ChatLunar() => OpenChat(0);

        [MenuItem("Royal Magic/Tela de equipes/Conversa de exemplo (Solar)")]
        static void ChatSolar() => OpenChat(1);

        static void OpenChat(int league)
        {
            var teams = Object.FindAnyObjectByType<TeamsScreen>(FindObjectsInactive.Include);
            if (teams == null) { Debug.LogWarning("Royal Magic: não achei a tela de equipes na cena aberta."); return; }
            var chat = new SerializedObject(teams).FindProperty("chat").objectReferenceValue as TeamChatScreen;
            if (chat == null) { Debug.LogWarning("Royal Magic: a tela de equipes não tem a conversa ligada (rode Criar no CanvasGlobal)."); return; }
            var now = GuildClock.Now;
            var guild = new Guild { id = "mock", name = "Azaleia", capacity = 50, emblem = 4, league = league, access = GuildAccess.Open };
            string[] who = { "Tiago", "Ane", "Sombra", "Crowler" };
            for (var i = 0; i < who.Length; i++) guild.members.Add(new GuildMember { id = "m" + i, name = who[i], avatar = i, level = 100 + i, role = i == 0 ? GuildRole.Leader : GuildRole.Member });
            GuildMessage Msg(GuildMessageKind kind, int author, string text, long ago, string request = null) =>
                new GuildMessage { id = "x" + guild.messages.Count, kind = kind, authorId = author >= 0 ? "m" + author : null, authorName = author >= 0 ? who[author] : null, text = text, requestId = request, at = now - ago };
            guild.messages.Add(Msg(GuildMessageKind.System, -1, "Ane entrou na guilda.", 3000));
            guild.messages.Add(Msg(GuildMessageKind.System, -1, "Sombra entrou na guilda.", 2900));
            guild.lifeRequests.Add(new GuildLifeRequest { id = "r1", requesterId = "m3", createdAt = now - 600, needed = 5, donors = { "m1" } });
            guild.messages.Add(Msg(GuildMessageKind.LifeRequest, 3, "pediu vidas.", 600, "r1"));
            guild.messages.Add(Msg(GuildMessageKind.Text, 2, "To na aréa galerinha medonha.", 14500));
            guild.messages.Add(Msg(GuildMessageKind.Text, 2, "To na aréa galerinha medonha. Exemplo de uso de duas linhas para escrever.", 1200));
            guild.messages.Add(Msg(GuildMessageKind.Text, 1, "Pessoal, lembrem de ajudar com as vidas hoje, quem terminar o nível 120 primeiro leva o baú da semana. Bora subir a pontuação da equipe e ficar no topo do ranking!", 300));
            teams.gameObject.SetActive(true);
            chat.Open(guild, league != 0);
        }

        static void Open(int league)
        {
            var teams = Object.FindAnyObjectByType<TeamsScreen>(FindObjectsInactive.Include);
            if (teams == null) { Debug.LogWarning("Royal Magic: não achei a tela de equipes na cena aberta."); return; }
            var guild = new Guild { id = "mock", name = "Alvez", capacity = 50, emblem = 4, league = league, minLevel = 0, reputation = 602, access = GuildAccess.Open };
            var names = new[] { "Tiago", "Marina", "Caio", "Bia", "Rafa", "Lia", "Duda", "Theo" };
            for (var i = 0; i < 30; i++)
                guild.members.Add(new GuildMember
                {
                    id = "m" + i, name = i < names.Length ? names[i] : "Jogador " + (i + 1), avatar = i % 8, level = 1388 - i * 40, stars = 100,
                    role = i == 0 ? GuildRole.Leader : GuildRole.Member, totalHelps = i == 0 ? 1 : 2 + i % 5, power = 1388 - i * 40,
                });
            teams.gameObject.SetActive(true);
            teams.OpenInfo(guild);
        }
    }
}
