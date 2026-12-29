// Ficha de uma equipe (tela "Info da Equipe"): card grande com emblema, nome, membros e os dados da equipe, o botão
// Entrar e a lista de membros em rolagem (TeamMemberRow). Tem duas versões de arte e cor, trocadas pela liga da
// equipe: Lunar (roxa com prata) e Solar (dourada).
//
// Abre de dois jeitos (TeamsScreen):
// - closable: por cima da aba Procurar, com fundo preto a 80%, botão de fechar e sem o menu de baixo.
// - fixa: quando o jogador já está em uma equipe, a aba Teams mostra direto a ficha dela (sem fechar, menu visível).
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RoyalAves.Guilds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Team Info Screen")]
    public class TeamInfoScreen : MonoBehaviour
    {
        [Serializable]
        public class Skin
        {
            [Header("Card grande")]
            public Sprite card;
            public Sprite emblemFrame;
            public Sprite membersBox;
            public Sprite buttonBorder;
            [Tooltip("Cor do texto 'Membros'.")] public Color membersLabel = Color.white;
            [Tooltip("Textos principais: branco com a sombra da liga (nome, rótulos, 30/50).")] public Material mainMaterial;
            [Tooltip("Cor dos valores (602, 0, Aberta...).")] public Color valueColor = Color.white;

            [Header("Linhas de membro")]
            public Sprite memberCard;
            public Sprite memberLeft;
            public Sprite pattern;
            public Sprite avatarBox;
            public Sprite helpsBox;
            public Color memberName = Color.white;
            public Color leader = Color.white;
            [Tooltip("Cor de 'Nível' e do valor de ajudas (sombra preta).")] public Color levelLabel = Color.white;
            public Color helpsValue = Color.white;
            [Tooltip("Sombra preta: 'Nível', valor de ajudas e número da medalha.")] public Material darkShadowMaterial;
            [Tooltip("Branco com sombra da liga: valor do nível e 'Ajudas'.")] public Material memberShadowMaterial;
        }

        [Header("Moldura")]
        [SerializeField] GameObject overlay;
        [SerializeField] Button closeButton;
        [SerializeField] ScrollRect scroll;

        [Header("Card grande")]
        [SerializeField] Image card;
        [SerializeField] Image emblemFrame;
        [SerializeField] Image emblem;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text membersLabel;
        [SerializeField] Image membersBox;
        [SerializeField] TMP_Text membersText;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text helpsText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text accessText;
        [SerializeField] Button joinButton;
        [SerializeField] Image joinBorder;
        [Tooltip("Miolo vermelho do botão Sair (quando a ficha é da própria equipe).")]
        [SerializeField] Sprite leaveCenter;
        [SerializeField] TMP_Text joinText;
        [SerializeField] TMP_Text statusText;

        [Header("Membros")]
        [SerializeField] TeamMemberRow rowTemplate;
        [SerializeField] RectTransform rowsParent;

        [Header("Ligas")]
        [Tooltip("Índice da liga Lunar em Guild.league; as outras usam a arte Solar.")]
        [Min(0)] [SerializeField] int lunarLeague = 0;
        [SerializeField] Skin lunar;
        [SerializeField] Skin solar;
        [Tooltip("Emblemas por índice. Vazio = lista teamEmblems de Resources/" + LobbyFeaturesConfig.ResourcePath + ".")]
        [SerializeField] Sprite[] emblems = new Sprite[0];

        /// Retratos dos avatares, os mesmos do perfil e do ranking.
        const string AvatarProfileArtPath = "UI/AvatarProfileArt";
        static AvatarProfileArt profileArt;
        static bool profileArtLooked;

        readonly List<TeamMemberRow> rows = new List<TeamMemberRow>();
        bool wired, busy;
        GameLanguage shownLanguage;

        public Guild Guild { get; private set; }
        public bool Closable { get; private set; }
        public bool IsOpen => gameObject.activeSelf && Guild != null;
        public event Action Closed;

        bool Pt => shownLanguage == GameLanguage.Portuguese;
        Sprite[] Emblems => emblems != null && emblems.Length > 0 ? emblems
            : LobbyFeaturesConfig.Instance != null ? LobbyFeaturesConfig.Instance.teamEmblems.ToArray() : new Sprite[0];

        void Awake() => Wire();

        void Wire()
        {
            if (wired) return;
            wired = true;
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (joinButton != null) joinButton.onClick.AddListener(() => _ = IsMine ? LeaveAsync() : JoinAsync());
        }

        void OnEnable() => GuildService.Changed += OnGuildChanged;
        void OnDisable() => GuildService.Changed -= OnGuildChanged;

        void LateUpdate()
        {
            if (Guild != null && LocalizedImage.Current != shownLanguage) Refresh();
            KeepRowsBelowCard();
        }

        /// O card grande fica fixo no alto: a lista de membros começa logo abaixo dele e rola por trás.
        void KeepRowsBelowCard()
        {
            if (card == null || rowsParent == null || card.transform.parent == rowsParent) return;
            var layout = rowsParent.GetComponent<VerticalLayoutGroup>();
            if (layout == null) return;
            var gap = 20f * ((RectTransform)transform).rect.width / 1080f;
            var top = Mathf.RoundToInt(card.rectTransform.rect.height + gap);
            if (layout.padding.top == top) return;
            layout.padding.top = top;
            LayoutRebuilder.MarkLayoutForRebuild(rowsParent);
        }

        public void Open(Guild guild, bool closable)
        {
            Wire();
            Guild = guild;
            Closable = closable;
            gameObject.SetActive(true);
            if (overlay != null) overlay.SetActive(closable);
            if (closeButton != null) closeButton.gameObject.SetActive(closable);
            SetStatus("");
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            Refresh();
        }

        public void Close()
        {
            Guild = null;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        /// Troca a equipe mostrada sem fechar (ex.: a ficha da própria equipe depois de uma mudança).
        public void Show(Guild guild)
        {
            Guild = guild;
            Refresh();
        }

        async void OnGuildChanged()
        {
            if (Guild == null) return;
            var mine = GuildService.Current;
            if (mine != null && mine.id == Guild.id) { Guild = mine; Refresh(); return; }
            try
            {
                var fresh = await GuildService.Get(Guild.id);
                if (this != null && Guild != null && fresh != null && fresh.id == Guild.id) { Guild = fresh; Refresh(); }
            }
            catch (Exception e) { Debug.LogException(e, this); }
        }

        // ---------- conteúdo ----------

        void Refresh()
        {
            shownLanguage = LocalizedImage.Current;
            var guild = Guild;
            if (guild == null) return;
            var pt = Pt;
            var skin = guild.league == lunarLeague ? lunar : solar;
            if (skin == null) skin = solar ?? lunar;

            if (skin != null)
            {
                Sprite(card, skin.card);
                Sprite(emblemFrame, skin.emblemFrame);
                Sprite(membersBox, skin.membersBox);
                Sprite(joinBorder, skin.buttonBorder);
                Style(nameText, Color.white, skin.mainMaterial);
                Style(membersLabel, skin.membersLabel, skin.mainMaterial);
                Style(membersText, Color.white, skin.mainMaterial);
                Style(scoreText, Color.white, skin.mainMaterial);
                Style(helpsText, Color.white, skin.mainMaterial);
                Style(levelText, Color.white, skin.mainMaterial);
                Style(accessText, Color.white, skin.mainMaterial);
            }
            if (emblem != null)
            {
                emblem.sprite = EmblemCatalog.Get(guild.emblem, guild.league != lunarLeague);
                emblem.enabled = emblem.sprite != null;
                EmblemCatalog.UseInFrame(emblem, emblemFrame, emblem.enabled);
            }
            var value = skin != null ? ColorUtility.ToHtmlStringRGB(skin.valueColor) : "FFFFFF";
            if (nameText != null) nameText.text = guild.name;
            if (membersLabel != null) membersLabel.text = pt ? "Membros" : "Members";
            if (membersText != null) membersText.text = $"{guild.members.Count}/{guild.capacity}";
            var helps = 0;
            foreach (var m in guild.members) helps += m.totalHelps;
            if (scoreText != null) scoreText.text = (pt ? "Pontuação: " : "Score: ") + $"<color=#{value}>{guild.reputation}</color>";
            if (helpsText != null) helpsText.text = (pt ? "Ajudas: " : "Helps: ") + $"<color=#{value}>{helps}</color>";
            if (levelText != null) levelText.text = (pt ? "Nível exigido: " : "Level required: ") + $"<color=#{value}>{guild.minLevel}</color>";
            if (accessText != null)
                accessText.text = (pt ? "Tipo de equipe: " : "Team type: ") +
                                  $"<color=#{value}>{(guild.access == GuildAccess.Open ? (pt ? "Aberta" : "Open") : (pt ? "Fechada" : "Closed"))}</color>";

            RefreshJoin();
            RefreshRows(skin);
        }

        bool IsMine => Guild != null && GuildService.Current != null && GuildService.Current.id == Guild.id;

        Image joinCenter;
        Sprite joinCenterDefault;

        void SetJoinCenter(bool leave)
        {
            if (joinCenter == null && joinText != null) joinCenter = joinText.transform.parent.GetComponent<Image>();
            if (joinCenter == null) return;
            if (joinCenterDefault == null) joinCenterDefault = joinCenter.sprite;
            if (leave && leaveCenter != null) joinCenter.sprite = leaveCenter;
            else if (joinCenterDefault != null) joinCenter.sprite = joinCenterDefault;
        }

        void RefreshJoin()
        {
            var guild = Guild;
            if (joinButton == null || guild == null) return;
            var pt = Pt;
            var mine = GuildService.Current;
            var isMine = mine != null && mine.id == guild.id;
            joinButton.gameObject.SetActive(true);
            SetJoinCenter(isMine);
            if (isMine)
            {
                if (joinText != null) joinText.text = pt ? "Sair" : "Leave";
                joinButton.interactable = !busy;
                return;
            }
            var requested = guild.joinRequests.Exists(r => r.playerId == GuildService.Me.id);
            if (joinText != null) joinText.text = requested ? (pt ? "Pedido enviado" : "Request sent") : (pt ? "Entrar" : "Join");
            var can = !busy && mine == null && !requested && !guild.IsFull && MetaProgress.LevelsWon >= guild.minLevel;
            joinButton.interactable = can;
            if (busy) return;
            if (mine != null) SetStatus(pt ? "Você já está em uma equipe." : "You are already in a team.");
            else if (guild.IsFull) SetStatus(pt ? "Equipe cheia." : "Team is full.");
            else if (MetaProgress.LevelsWon < guild.minLevel) SetStatus(pt ? $"Precisa da fase {guild.minLevel}." : $"Requires level {guild.minLevel}.");
        }

        void RefreshRows(Skin skin)
        {
            var guild = Guild;
            var pt = Pt;
            var members = new List<GuildMember>(guild.members);
            members.Sort((a, b) =>
            {
                if (a.role != b.role) return b.role.CompareTo(a.role);
                if (a.level != b.level) return b.level.CompareTo(a.level);
                return b.power.CompareTo(a.power);
            });
            for (var i = 0; i < members.Count; i++)
            {
                var row = RowAt(i);
                if (row == null) break;
                row.gameObject.SetActive(true);
                row.transform.SetAsLastSibling();
                row.Show(members[i], i + 1, skin, Portrait(members[i].avatar), pt);
            }
            for (var i = members.Count; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        }

        TeamMemberRow RowAt(int index)
        {
            if (index < rows.Count) return rows[index];
            if (rowTemplate == null) return null;
            var parent = rowsParent != null ? rowsParent : rowTemplate.transform.parent as RectTransform;
            var row = Instantiate(rowTemplate, parent);
            row.name = "Member " + (index + 1);
            rows.Add(row);
            return row;
        }

        static Sprite Portrait(int index)
        {
            if (!profileArtLooked) { profileArtLooked = true; profileArt = Resources.Load<AvatarProfileArt>(AvatarProfileArtPath); }
            var art = profileArt;
            if (art == null || art.portraits == null || art.portraits.Length == 0) return null;
            return art.portraits[Mathf.Clamp(index, 0, art.portraits.Length - 1)];
        }

        // ---------- entrar ----------

        async Task LeaveAsync()
        {
            if (busy || Guild == null) return;
            var pt = Pt;
            busy = true;
            RefreshJoin();
            SetStatus(pt ? "Saindo..." : "Leaving...");
            GuildResult result;
            try { result = await GuildService.Leave(); }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                result = GuildResult.Fail(pt ? "Não deu para sair agora." : "Could not leave right now.");
            }
            busy = false;
            if (this == null) return;
            if (result.ok)
            {
                // Saiu de fato: fecha a ficha e a tela de Equipes volta para as abas.
                if (closeButton != null && closeButton.gameObject.activeSelf) Close();
                else if (Guild != null) Refresh();
            }
            else
            {
                if (Guild != null) Refresh();
                SetStatus(result.error);
            }
        }

        async Task JoinAsync()
        {
            if (busy || Guild == null) return;
            var pt = Pt;
            busy = true;
            RefreshJoin();
            SetStatus(pt ? "Entrando..." : "Joining...");
            GuildResult result;
            try { result = await GuildService.Join(Guild.id); }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                result = GuildResult.Fail(pt ? "Não deu para entrar agora." : "Could not join right now.");
            }
            busy = false;
            if (this == null || Guild == null) return;
            if (result.ok)
            {
                if (result.guild != null) Guild = result.guild;
                SetStatus(Guild.access == GuildAccess.Open || (GuildService.Current != null && GuildService.Current.id == Guild.id)
                    ? (pt ? "Você entrou na equipe!" : "You joined the team!")
                    : (pt ? "Pedido enviado ao líder." : "Request sent to the leader."));
                Refresh();
                // Entrou de fato: fecha a ficha e a tela de Equipes abre o chat da equipe.
                if (GuildService.Current != null && GuildService.Current.id == Guild.id && closeButton != null && closeButton.gameObject.activeSelf)
                    Close();
            }
            else
            {
                Refresh();
                SetStatus(result.error);
            }
        }

        void SetStatus(string message)
        {
            if (statusText == null) return;
            statusText.text = message ?? "";
        }

        static void Sprite(Image image, Sprite sprite) { if (image != null && sprite != null) image.sprite = sprite; }

        static void Style(TMP_Text text, Color color, Material material)
        {
            if (text == null) return;
            text.color = color;
            if (material != null) text.fontSharedMaterial = material;
        }
    }
}
