// Visão da equipe em que o jogador já está: card da equipe fixo no alto, conversa que rola por trás dele, e os botões
// Pedir Vidas / Mensagem fixos embaixo. As mensagens vêm da guilda (GuildService.Current.messages); o chat é "em tempo real"
// porque a tela consulta a guilda a cada poucos segundos (com um servidor, o backend devolve as mensagens novas).
// Balões: o desenho muda conforme o tamanho do texto (1 linha, 2 a 3, 4 a 6, 7 a 10). Pedido de vidas: cada jogador ajuda uma vez.
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using RoyalAves.Guilds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Team Chat Screen")]
    public class TeamChatScreen : MonoBehaviour
    {
        public event Action<Guild> InfoRequested;

        [Header("Card de cima")]
        [SerializeField] Image topCard;
        [SerializeField] Image emblem;
        [SerializeField] TMP_Text nameText;
        [SerializeField] Button infoButton;
        [SerializeField] TMP_Text infoText;
        [SerializeField] Sprite goldCard;
        [SerializeField] Sprite silverCard;
        [SerializeField] Color goldName = new Color32(0xae, 0x5a, 0x09, 255);
        [SerializeField] Color silverName = new Color32(57, 21, 83, 255);

        [Header("Botões de baixo")]
        [SerializeField] Button requestButton;
        [SerializeField] TMP_Text requestText;
        [SerializeField] Button messageButton;
        [SerializeField] TMP_Text messageText;
        [Tooltip("Bordas dos três botões: dourada na liga Solar, prateada na Lunar.")]
        [SerializeField] Image[] borders = new Image[0];
        [SerializeField] Sprite goldBorder;
        [SerializeField] Sprite silverBorder;
        [Tooltip("Anéis (borda dourada v3) dos botões redondos de baixo; na liga Lunar usam o anel prateado.")]
        [SerializeField] Image[] rings = new Image[0];
        [SerializeField] Sprite goldRing;
        [SerializeField] Sprite silverRing;
        [SerializeField] TMP_Text toastText;
        [Tooltip("Grupo dos botões, do aviso e da barra de escrever: fica sempre logo acima do menu de baixo, qualquer que seja a altura do aparelho.")]
        [SerializeField] RectTransform bottomBar;
        [Tooltip("Menu de baixo do HomeScreen (a conversa termina onde ele começa).")]
        [SerializeField] RectTransform footer;

        [Header("Conversa")]
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform content;
        [SerializeField] TMP_FontAsset font;
        [Tooltip("Sombra escura dos textos brancos (a mesma do formulário de criar).")]
        [SerializeField] Material shadowMaterial;
        [Tooltip("Fonte sem sombra nem contorno, para os avisos e o texto das mensagens.")]
        [SerializeField] Material plainMaterial;
        [Tooltip("Balões por tamanho do texto: 1 linha, 2 a 3, 4 a 6 e 7 a 10 linhas.")]
        [SerializeField] Sprite[] bubbles = new Sprite[4];
        [SerializeField] Sprite lifeBase;
        [SerializeField] Sprite notice;
        [Header("Liga Solar (dourada)")]
        [Tooltip("Balões da liga Solar, na mesma ordem de bubbles.")]
        [SerializeField] Sprite[] solarBubbles = new Sprite[4];
        [SerializeField] Sprite solarLifeBase;
        [SerializeField] Sprite solarNotice;
        [Tooltip("Blocos (RawImage) do fundo repetido e a textura de cada liga.")]
        [SerializeField] RawImage[] backgroundTiles = new RawImage[0];
        [SerializeField] Texture lunarBackground;
        [SerializeField] Texture solarBackground;
        [SerializeField] Sprite avatarBox;
        [SerializeField] Sprite heart;
        [SerializeField] Sprite barBox;
        [SerializeField] Sprite barFill;
        [SerializeField] Sprite helpBox;
        [SerializeField] Sprite helpGreen;
        [Tooltip("Moeda do botão de ajuda e das moedinhas que sobem. Vazio = o ícone de moedas da HUD.")]
        [SerializeField] Sprite coinIcon;
        [Tooltip("Espaço (em unidades do mock) entre o fim do header e a primeira mensagem, e entre a última e o fim da página.")]
        [SerializeField] float topPad = 219f;
        [SerializeField] float bottomPad = 540f;
        [Tooltip("Segundos entre as consultas à guilda enquanto a tela está aberta.")]
        [Min(1f)] [SerializeField] float pollSeconds = 2.5f;

        [Header("Escrever")]
        [SerializeField] RectTransform composer;
        [SerializeField] TMP_InputField input;
        [SerializeField] TMP_Text inputPlaceholder;
        [SerializeField] Button sendButton;
        [SerializeField] TMP_Text sendText;
        [SerializeField] Button closeComposerButton;

        // medidas do mock (1080 de largura)
        const float MockW = 1080f;
        const float BubbleLeft = 216f, BubbleW = 729f;
        static readonly float[] BubbleH = { 180f, 249f, 324f, 466f };
        static readonly float[] BoxBottom = { 149f, 215f, 292f, 421f };
        static readonly float[] TailY = { 127f, 193f, 255f, 255f };
        const float BoxTop = 92f, RowGap = 22f, BodyFont = 28f;

        Guild guild;
        bool golden, busy;
        string signature = "";
        float nextPoll, toastUntil, lastScale;
        TMP_Text measure;
        GameLanguage shownLanguage;
        readonly List<GameObject> rows = new List<GameObject>();
        static bool profileArtLooked; static AvatarProfileArt profileArt;

        bool Pt => LocalizedImage.Current == GameLanguage.Portuguese;
        float Scale => Mathf.Max(0.2f, ((RectTransform)transform).rect.width / MockW);

        void Awake()
        {
            if (infoButton != null) infoButton.onClick.AddListener(() => { if (guild != null) InfoRequested?.Invoke(guild); });
            if (requestButton != null) requestButton.onClick.AddListener(() => _ = RequestLivesAsync());
            if (messageButton != null) messageButton.onClick.AddListener(OpenComposer);
            if (sendButton != null) sendButton.onClick.AddListener(() => _ = SendAsync());
            if (closeComposerButton != null) closeComposerButton.onClick.AddListener(CloseComposer);
            if (input != null)
            {
                input.onSubmit.AddListener(submitted => _ = SendAsync());
                input.characterLimit = GuildRules.Instance.messageMaxLength;
            }
            if (composer != null) composer.gameObject.SetActive(false);
            if (toastText != null) toastText.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            GuildService.Changed += OnGuildChanged;
            nextPoll = Time.unscaledTime + pollSeconds;
            ApplyTexts();
        }

        void OnDisable()
        {
            GuildService.Changed -= OnGuildChanged;
            CloseComposer();
        }

        /// Abre a conversa da equipe (a tela de equipes chama quando o jogador está em uma).
        public void Open(Guild guild, bool golden)
        {
            gameObject.SetActive(true);
            signature = "";
            Show(guild, golden, true);
        }

        public void Close()
        {
            CloseComposer();
            gameObject.SetActive(false);
        }

        public void Show(Guild guild, bool golden, bool toBottom = false)
        {
            this.guild = guild;
            if (this.golden != golden) signature = "";   // outra liga: refaz os balões com a arte dela
            this.golden = golden;
            ApplySkin();
            PositionBottom();   // antes de montar: a área de rolagem já tem a altura final ao ir para o fim
            Rebuild(toBottom);
        }

        void OnGuildChanged()
        {
            if (GuildService.Current != null && isActiveAndEnabled) Show(GuildService.Current, golden);
        }

        void Update()
        {
            if (Time.unscaledTime >= nextPoll)
            {
                nextPoll = Time.unscaledTime + pollSeconds;
                if (!busy) _ = GuildService.RefreshAsync();
            }
            if (toastText != null && toastText.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastText.gameObject.SetActive(false);
            if (Mathf.Abs(Scale - lastScale) > 0.01f && guild != null) Rebuild(false, true);
            if (LocalizedImage.Current != shownLanguage) { ApplyTexts(); signature = ""; if (guild != null) Rebuild(false); }
            PositionBottom();
            PollNativeKeyboard();
            if (composer != null && composer.gameObject.activeSelf) FollowKeyboard();
        }

        const float ButtonsBottomDesign = 1606f, FooterGap = 12f, FooterDefaultHeight = 247f;

        /// Põe os botões logo acima do menu de baixo e estica a área de rolagem até eles (as mensagens passam por trás).
        void PositionBottom()
        {
            if (bottomBar == null) return;
            var root = (RectTransform)transform;
            var scale = Scale;
            var corners = new Vector3[4];
            float footerTop, footerBase;
            if (footer != null && footer.gameObject.activeInHierarchy)
            {
                footer.GetWorldCorners(corners);
                footerTop = root.InverseTransformPoint(corners[1]).y;
                footerBase = footerTop;
                // a aba selecionada sobressai do menu: os botoes ficam acima do ponto mais alto dele
                for (var i = 0; i < footer.childCount; i++)
                {
                    var child = footer.GetChild(i) as RectTransform;
                    if (child == null || !child.gameObject.activeInHierarchy) continue;
                    child.GetWorldCorners(corners);
                    footerTop = Mathf.Max(footerTop, root.InverseTransformPoint(corners[1]).y);
                }
            }
            else
            {
                // sem o menu de baixo à vista: reserva o tamanho dele a partir do pé da tela
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                var canvasRect = (RectTransform)canvas.rootCanvas.transform;
                canvasRect.GetWorldCorners(corners);
                footerTop = footerBase = root.InverseTransformPoint(corners[0]).y + FooterDefaultHeight * scale;
            }
            var designBottom = root.rect.yMax - ButtonsBottomDesign * scale;
            var wantedBottom = footerTop + FooterGap * scale;
            bottomBar.anchoredPosition = new Vector2(0f, wantedBottom - designBottom);
            if (scroll != null)
            {
                var area = (RectTransform)scroll.transform;
                area.offsetMin = new Vector2(0f, footerBase - root.rect.yMin);   // a conversa desce ate o menu, passando atras dos botoes
            }
        }

        // ---------- aparência ----------

        void ApplySkin()
        {
            if (guild == null) return;
            var wall = golden && solarBackground != null ? solarBackground : lunarBackground;
            if (wall != null && backgroundTiles != null) foreach (var tile in backgroundTiles) if (tile != null) tile.texture = wall;
            if (wall != null && backgroundTiles != null && backgroundTiles.Length > 0 && backgroundTiles[0] != null)
            {
                var tiled = backgroundTiles[0].GetComponentInParent<TiledBackground>();
                if (tiled != null) tiled.SetArt(new Vector2(wall.width, wall.height), golden ? 0f : 44f);   // só a arte Lunar traz sombra translúcida embaixo
            }
            if (topCard != null) { var sprite = golden ? goldCard : silverCard; if (sprite != null) topCard.sprite = sprite; }
            if (nameText != null) { nameText.text = guild.name; nameText.color = golden ? goldName : silverName; }
            if (emblem != null)
            {
                emblem.sprite = EmblemCatalog.Get(guild.emblem, golden);
                emblem.enabled = emblem.sprite != null;
            }
            var border = golden ? goldBorder : silverBorder;
            if (border != null && borders != null) foreach (var image in borders) if (image != null) image.sprite = border;
            var ring = golden ? goldRing : silverRing;
            if (ring != null && rings != null) foreach (var image in rings) if (image != null) image.sprite = ring;
        }

        void ApplyTexts()
        {
            shownLanguage = LocalizedImage.Current;
            var pt = Pt;
            if (infoText != null) infoText.text = pt ? "Info da Equipe" : "Team Info";
            if (requestText != null) requestText.text = pt ? "Pedir Vidas" : "Ask Lives";
            if (messageText != null) messageText.text = pt ? "Mensagem" : "Message";
            if (sendText != null) sendText.text = pt ? "Enviar" : "Send";
            if (inputPlaceholder != null) inputPlaceholder.text = pt ? "Escreva uma mensagem..." : "Write a message...";
        }

        // ---------- conversa ----------

        void Rebuild(bool toBottom, bool force = false)
        {
            if (guild == null || content == null) return;
            var now = GuildClock.Now;
            var sb = new StringBuilder();
            var me = GuildService.Me.id;
            foreach (var message in guild.messages)
            {
                sb.Append(message.id).Append(message.kind == GuildMessageKind.Text ? "" : "|");
                if (message.kind == GuildMessageKind.LifeRequest)
                {
                    var request = guild.lifeRequests.Find(r => r.id == message.requestId);
                    if (request != null) sb.Append(request.donors.Count).Append('/').Append(request.claimed).Append(request.donors.Contains(me) ? "h" : "");
                    if (request != null && request.rewarded.Contains(me)) sb.Append("r");
                }
            }
            sb.Append(Pt ? "pt" : "en");
            var minute = now / 60;
            var next = sb.ToString() + minute;      // o minuto entra para o "há quanto tempo" andar
            if (!force && next == signature) return;
            var wasAtBottom = scroll == null || scroll.verticalNormalizedPosition <= 0.05f || content.rect.height < ((RectTransform)scroll.transform).rect.height;
            signature = next;

            var scale = Scale; lastScale = scale;
            for (var i = content.childCount - 1; i >= 0; i--)
            {
                var row = content.GetChild(i).gameObject;
                row.SetActive(false);   // o layout ignora já; o Destroy só vale no fim do quadro
                if (Application.isPlaying) Destroy(row); else DestroyImmediate(row);   // fora do jogo (exemplo no editor)
            }
            rows.Clear();
            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
                layout.padding = new RectOffset(0, 0, Mathf.RoundToInt(topPad * scale), Mathf.RoundToInt(bottomPad * scale));

            foreach (var message in guild.messages)
            {
                switch (message.kind)
                {
                    case GuildMessageKind.System: AddNotice(message, scale); break;
                    case GuildMessageKind.LifeRequest: AddLifeRequest(message, scale, now); break;
                    default: AddBubble(message, scale, now); break;
                }
            }
            if (toBottom || wasAtBottom) ScrollToBottom();
        }

        void ScrollToBottom()
        {
            if (scroll == null) return;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.verticalNormalizedPosition = 0f;
        }

        RectTransform NewRow(float heightMock, float scale)
        {
            var row = new GameObject("Row", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(content, false);
            var element = row.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = heightMock * scale;
            rows.Add(row.gameObject);
            return row;
        }

        static void PlaceMock(RectTransform rt, float cx, float cy, float w, float h, float pw, float ph)
        {
            rt.anchorMin = new Vector2((cx - w / 2f) / pw, 1f - (cy + h / 2f) / ph);
            rt.anchorMax = new Vector2((cx + w / 2f) / pw, 1f - (cy - h / 2f) / ph);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Image AddImage(RectTransform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = false;
            image.raycastTarget = false;
            return image;
        }

        TMP_Text AddText(RectTransform parent, string name, string value, float fontMock, float scale, TextAlignmentOptions align, Color color, bool shadow = false, bool plain = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            if (shadow && shadowMaterial != null) text.fontSharedMaterial = shadowMaterial;
            if (plain && plainMaterial != null) text.fontSharedMaterial = plainMaterial;
            text.text = value;
            text.fontSize = fontMock * scale;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        Material tintedShadow;

        /// Texto branco com a sombra na cor dada (instância própria do material, o compartilhado não muda).
        void TintShadow(TMP_Text text, Color shadow)
        {
            if (text == null || shadowMaterial == null) return;
            shadow.a = shadowMaterial.GetColor(ShaderUtilities.ID_UnderlayColor).a;   // mantém a opacidade da sombra original
            if (tintedShadow == null || tintedShadow.GetColor(ShaderUtilities.ID_UnderlayColor) != shadow)
            {
                tintedShadow = new Material(shadowMaterial) { name = shadowMaterial.name + " (Solar)", hideFlags = HideFlags.DontSave };
                tintedShadow.SetColor(ShaderUtilities.ID_UnderlayColor, shadow);
            }
            text.fontSharedMaterial = tintedShadow;
        }

        // ---------- tipos de linha ----------

        static readonly Color Ink = new Color32(70, 24, 120, 255);
        static readonly Color NoticeInk = new Color32(59, 8, 94, 255);
        static readonly Color HeaderName = new Color32(222, 176, 255, 255);
        static readonly Color SolarInk = new Color32(0x3f, 0x29, 0x08, 255);
        static readonly Color SolarNoticeInk = new Color32(0x62, 0x20, 0x05, 255);
        static readonly Color SolarHeaderName = new Color32(122, 74, 28, 255);
        static readonly Color SolarRequest = new Color32(0xc8, 0x97, 0x50, 255);
        static readonly Color SolarMuted = new Color32(184, 147, 90, 255);

        void AddNotice(GuildMessage message, float scale)
        {
            var row = NewRow(97f + 14f, scale);
            const float H = 97f + 14f;
            var back = AddImage(row, "Notice", golden && solarNotice != null ? solarNotice : notice);
            PlaceMock(back.rectTransform, 540f, H / 2f, 934f, 97f, MockW, H);
            var text = AddText(back.rectTransform, "Text", Plain(message.text), 34f, scale, TextAlignmentOptions.Center, golden ? SolarNoticeInk : NoticeInk, false, true);
            text.rectTransform.anchorMin = new Vector2(0.03f, 0.05f); text.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        }

        void AddBubble(GuildMessage message, float scale, long now)
        {
            var body = message.text ?? "";
            var variant = PickVariant(body, scale);
            var h = BubbleH[variant];
            var rowH = h + RowGap;
            var row = NewRow(rowH, scale);
            var back = AddImage(row, "Bubble", golden && solarBubbles != null && variant < solarBubbles.Length && solarBubbles[variant] != null ? solarBubbles[variant] : bubbles[variant]);
            PlaceMock(back.rectTransform, BubbleLeft + BubbleW / 2f, h / 2f + 4f, BubbleW, h, MockW, rowH);
            AddAvatar(row, message.authorId, rowH, 4f + TailY[variant], scale);

            var name = AddText(back.rectTransform, "Name", message.authorName ?? "", 36f, scale, TextAlignmentOptions.MidlineLeft, golden ? SolarHeaderName : HeaderName, false, golden);
            PlaceMock(name.rectTransform, 70f + 190f, 31f, 380f, 56f, BubbleW, h);
            var time = AddText(back.rectTransform, "Time", Ago(now - message.at), 26f, scale, TextAlignmentOptions.MidlineRight, golden ? SolarMuted : Color.white, false, golden);
            PlaceMock(time.rectTransform, 700f - 120f, 31f, 240f, 56f, BubbleW, h);

            var text = AddText(back.rectTransform, "Text", body, BodyFont, scale, TextAlignmentOptions.MidlineLeft, golden ? SolarInk : Ink, false, true);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.richText = false;
            text.enableAutoSizing = true; text.fontSizeMax = BodyFont * scale; text.fontSizeMin = 16f * scale;
            var top = BoxTop + 6f; var bottom = BoxBottom[variant] - 6f;
            PlaceMock(text.rectTransform, 85f + 300f, (top + bottom) / 2f, 600f, bottom - top, BubbleW, h);
        }

        int PickVariant(string body, float scale)
        {
            if (measure == null)
            {
                var go = new GameObject("Measure", typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(transform, false);
                measure = go.GetComponent<TextMeshProUGUI>();
                measure.raycastTarget = false;
                measure.gameObject.SetActive(false);
                if (font != null) measure.font = font;
                measure.textWrappingMode = TextWrappingModes.Normal;
                measure.richText = false;
            }
            measure.enableAutoSizing = false;
            measure.fontSize = BodyFont * scale;
            var height = measure.GetPreferredValues(body, 600f * scale, 0f).y;
            for (var i = 0; i < BubbleH.Length; i++)
                if ((BoxBottom[i] - BoxTop - 14f) * scale >= height) return i;
            return BubbleH.Length - 1;
        }

        void AddAvatar(RectTransform row, string authorId, float rowH, float cy, float scale)
        {
            var member = guild.Member(authorId);
            var box = AddImage(row, "Avatar", null);   // contêiner; o retrato fica atrás e a moldura escolhida pelo jogador por cima
            box.enabled = false;
            PlaceMock(box.rectTransform, 102f, cy, 150f, 144f, MockW, rowH);
            var frameSprite = Frame(member != null ? member.frame : 0) ?? avatarBox;
            var frame = AddImage(box.rectTransform, "Frame", frameSprite);
            frame.rectTransform.anchorMin = Vector2.zero; frame.rectTransform.anchorMax = Vector2.one;
            frame.rectTransform.offsetMin = frame.rectTransform.offsetMax = Vector2.zero;
            var portrait = Portrait(member != null ? member.avatar : 0);
            var face = AddImage(box.rectTransform, "Face", portrait);
            face.preserveAspect = true;
            face.enabled = portrait != null;
            face.rectTransform.anchorMin = new Vector2(0.075f, 0.075f); face.rectTransform.anchorMax = new Vector2(0.925f, 0.925f);
            face.rectTransform.offsetMin = face.rectTransform.offsetMax = Vector2.zero;
        }

        readonly Dictionary<string, Sprite> fillPieces = new Dictionary<string, Sprite>();

        /// Um pedaço da arte do preenchimento (x e largura em pixels da arte), para cortar a ponta direita e colar no fim.
        Sprite FillPiece(float x, float width)
        {
            if (barFill == null) return null;
            var key = x + "|" + width;
            if (fillPieces.TryGetValue(key, out var piece) && piece != null) return piece;
            var rect = barFill.rect;
            piece = Sprite.Create(barFill.texture, new Rect(rect.x + x, rect.y, Mathf.Max(1f, width), rect.height), new Vector2(0.5f, 0.5f), barFill.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            fillPieces[key] = piece;
            return piece;
        }

        static Sprite Frame(int index)
        {
            if (!profileArtLooked) { profileArtLooked = true; profileArt = Resources.Load<AvatarProfileArt>("UI/AvatarProfileArt"); }
            if (profileArt == null || profileArt.frames == null || profileArt.frames.Length == 0) return null;
            return profileArt.frames[index >= 0 && index < profileArt.frames.Length ? index : 0];
        }

        static Sprite Portrait(int index)
        {
            if (!profileArtLooked) { profileArtLooked = true; profileArt = Resources.Load<AvatarProfileArt>("UI/AvatarProfileArt"); }
            if (profileArt == null || profileArt.portraits == null || profileArt.portraits.Length == 0) return null;
            return profileArt.portraits[Mathf.Clamp(index, 0, profileArt.portraits.Length - 1)];
        }

        void AddLifeRequest(GuildMessage message, float scale, long now)
        {
            var request = guild.lifeRequests.Find(r => r.id == message.requestId);
            var pt = Pt;
            const float H = 280f, RowH = H + RowGap;
            var row = NewRow(RowH, scale);
            var back = AddImage(row, "Request", golden && solarLifeBase != null ? solarLifeBase : lifeBase);
            PlaceMock(back.rectTransform, BubbleLeft + 373.5f, H / 2f + 4f, 747f, H, MockW, RowH);
            AddAvatar(row, message.authorId, RowH, 4f + 222f, scale);

            var name = AddText(back.rectTransform, "Name", message.authorName ?? "", 38f, scale, TextAlignmentOptions.MidlineLeft, Color.white, true);
            if (golden) TintShadow(name, SolarHeaderName);
            PlaceMock(name.rectTransform, 70f + 180f, 62f, 360f, 70f, 747f, H);
            var subtitle = AddText(back.rectTransform, "Subtitle", pt ? "Solicitação de vidas!" : "Life request!", 25f, scale, TextAlignmentOptions.MidlineRight, golden ? SolarRequest : HeaderName, false, golden);
            PlaceMock(subtitle.rectTransform, 700f - 150f, 62f, 300f, 60f, 747f, H);

            var needed = request != null ? Mathf.Max(1, request.needed) : 1;
            var donors = request != null ? request.donors.Count : 0;
            var barBack = AddImage(back.rectTransform, "Bar", barBox);
            PlaceMock(barBack.rectTransform, 335f, 190f, 339f, 66f, 747f, H);
            var fill = AddImage(barBack.rectTransform, "Fill", barFill);
            // Preenchimento sempre com as duas pontas redondas: corta a ponta direita da arte e cola no fim do que está cheio.
            var amount = Mathf.Clamp01(donors / (float)needed);
            fill.enabled = amount > 0f;
            var fillW = amount >= 1f ? 335f : Mathf.Max(40f, Mathf.Round(335f * amount));
            const float Tip = 18f;
            if (fillW >= 335f)
            {
                PlaceMock(fill.rectTransform, 2f + 335f / 2f, 31f, 335f, 64f, 339f, 66f);   // 2 px acima do centro
            }
            else
            {
                fill.sprite = FillPiece(0f, fillW - Tip);
                PlaceMock(fill.rectTransform, 2f + (fillW - Tip) / 2f, 31f, fillW - Tip, 64f, 339f, 66f);
                var tip = AddImage(barBack.rectTransform, "Tip", FillPiece(335f - Tip, Tip));
                tip.enabled = amount > 0f;
                PlaceMock(tip.rectTransform, 2f + fillW - Tip / 2f, 31f, Tip, 64f, 339f, 66f);
            }
            var count = AddText(barBack.rectTransform, "Count", donors + "/" + needed, 40f, scale, TextAlignmentOptions.Center, Color.white, true);
            PlaceMock(count.rectTransform, 339f / 2f + 20f, 33f, 240f, 60f, 339f, 66f);
            var heartImage = AddImage(back.rectTransform, "Heart", heart);
            heartImage.preserveAspect = true;
            PlaceMock(heartImage.rectTransform, 182f, 185f, 112f, 95f, 747f, H);   // o comeco da barra fica escondido atras do coracao

            var boxImage = AddImage(back.rectTransform, "HelpBox", helpBox);
            PlaceMock(boxImage.rectTransform, 623f, 190f, 207f, 92f, 747f, H);
            var buttonImage = AddImage(boxImage.rectTransform, "Help", helpGreen);
            buttonImage.raycastTarget = true;
            PlaceMock(buttonImage.rectTransform, 103.5f, 46f, 205f, 90f, 207f, 92f);   // 1 px de folga até a borda do container
            var label = AddText(buttonImage.rectTransform, "Label", "", 38f, scale, TextAlignmentOptions.Center, Color.white, true);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.enableAutoSizing = true; label.fontSizeMax = 38f * scale; label.fontSizeMin = 18f * scale;

            var me = GuildService.Me.id;
            var button = buttonImage.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = buttonImage;
            var mine = request != null && request.requesterId == me;
            bool active;
            if (request == null) { label.text = pt ? "Fechado" : "Closed"; active = false; }
            else if (mine)
            {
                var waiting = Mathf.Max(0, request.donors.Count - request.claimed);
                label.text = pt ? "Coletar" : "Collect";
                active = waiting > 0;
                button.onClick.AddListener(() => _ = ClaimAsync());
            }
            else if (request.donors.Contains(me) && !request.rewarded.Contains(me) && GuildService.Rules.coinsPerDonation > 0)
            {
                // ajudou: o botão vira "moeda + valor" e o toque coleta as moedas
                var coinAmount = GuildService.Rules.coinsPerDonation;
                label.text = coinAmount.ToString(); active = true;
                label.rectTransform.anchorMin = new Vector2(0.6f, 0f); label.rectTransform.anchorMax = new Vector2(0.8f, 1f);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                var coin = AddImage(buttonImage.rectTransform, "Coin", CoinArt());
                coin.preserveAspect = true;
                coin.rectTransform.anchorMin = new Vector2(0.305f, 0.2f); coin.rectTransform.anchorMax = new Vector2(0.568f, 0.8f);
                var coinShadow = coin.gameObject.AddComponent<Shadow>();
                coinShadow.effectColor = new Color(0f, 0f, 0f, 0.45f); coinShadow.effectDistance = new Vector2(0f, -4f * scale);
                coin.rectTransform.offsetMin = coin.rectTransform.offsetMax = Vector2.zero;
                var id = request.id;
                button.onClick.AddListener(() => _ = ClaimHelpAsync(id, buttonImage.transform.position, coinAmount));
            }
            else if (request.donors.Contains(me)) { label.text = pt ? "Ajudado" : "Helped"; active = false; }
            else if (request.Full) { label.text = pt ? "Completo" : "Full"; active = false; }
            else
            {
                label.text = pt ? "Ajudar" : "Help"; active = true;
                var id = request.id;
                button.onClick.AddListener(() => _ = DonateAsync(id));
            }
            button.interactable = active;
            buttonImage.color = active ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
            label.color = active ? Color.white : new Color(0.85f, 0.85f, 0.85f, 1f);
        }

        // ---------- ações ----------

        async Task DonateAsync(string requestId)
        {
            if (busy) return;
            busy = true;
            try
            {
                var result = await GuildService.DonateLife(requestId);
                if (!result.ok) Toast(result.error);
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { busy = false; }
        }

        Sprite CoinArt()
        {
            if (coinIcon != null) return coinIcon;
            var target = CoinFlight.HudTarget();
            var image = target != null ? target.GetComponent<Image>() : null;
            return image != null ? image.sprite : null;
        }

        async Task ClaimHelpAsync(string requestId, Vector3 from, int amount)
        {
            if (busy) return;
            busy = true;
            try
            {
                var result = await GuildService.ClaimHelpReward(requestId);
                if (!result.ok) { Toast(result.error); return; }
                var layer = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
                var target = CoinFlight.HudTarget();
                if (target != null) CoinFlight.Play(this, from, layer, target, CoinArt(), Mathf.Clamp(result.amount > 0 ? result.amount : amount, 3, 10));
                signature = ""; Show(GuildService.Current ?? guild, golden);
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { busy = false; }
        }

        async Task ClaimAsync()
        {
            if (busy) return;
            busy = true;
            try
            {
                var result = await GuildService.ClaimLives();
                Toast(!result.ok ? result.error : result.amount > 0 ? (Pt ? $"+{result.amount} vidas!" : $"+{result.amount} lives!") : (Pt ? "Nenhuma vida para coletar." : "No lives to collect."));
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { busy = false; }
        }

        async Task RequestLivesAsync()
        {
            if (busy) return;
            busy = true;
            try
            {
                var result = await GuildService.RequestLives();
                if (!result.ok) Toast(result.error);
                else if (guild != null) { signature = ""; Show(GuildService.Current ?? guild, golden, true); }
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { busy = false; }
        }

        async Task SendAsync(string nativeText = null)
        {
            if (busy) return;
            var fromNative = nativeText != null;
            if (!fromNative && input == null) return;
            var text = ((fromNative ? nativeText : input.text) ?? "").Trim();
            if (text.Length == 0) return;
            busy = true;
            try
            {
                var result = await GuildService.SendMessage(text);
                if (!result.ok) { Toast(result.error); return; }
                signature = "";
                Show(GuildService.Current ?? guild, golden, true);
                if (!fromNative)
                {
                    input.text = "";
                    input.ActivateInputField();
                }
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { busy = false; }
        }

        void Toast(string message)
        {
            if (toastText == null || string.IsNullOrEmpty(message)) return;
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + 3f;
        }

        // ---------- escrever ----------

        // No celular o texto e digitado direto no campo do teclado do aparelho (como no Villain Match), sem barra propria.
        TouchScreenKeyboard nativeKeyboard;

        static bool UseNativeKeyboard => !Application.isEditor && TouchScreenKeyboard.isSupported;

        void PollNativeKeyboard()
        {
            if (nativeKeyboard == null) return;
            var status = nativeKeyboard.status;
            if (status == TouchScreenKeyboard.Status.Visible) return;
            var text = status == TouchScreenKeyboard.Status.Done ? nativeKeyboard.text : null;
            nativeKeyboard = null;
            if (!string.IsNullOrWhiteSpace(text)) _ = SendAsync(text);
        }

        void OpenComposer()
        {
            if (UseNativeKeyboard)
            {
                var pt = LocalizedImage.Current == GameLanguage.Portuguese;
                nativeKeyboard = TouchScreenKeyboard.Open("", TouchScreenKeyboardType.Default, true, true, false, false,
                    pt ? "Escreva uma mensagem..." : "Write a message...", GuildRules.Instance.messageMaxLength);
                return;
            }
            if (composer == null) return;
            composer.gameObject.SetActive(true);
            SetBottomButtons(false);
            if (input != null) input.ActivateInputField();   // no celular abre o teclado do aparelho (com emojis)
        }

        void CloseComposer()
        {
            if (nativeKeyboard != null) { nativeKeyboard.active = false; nativeKeyboard = null; }
            if (composer != null) { composer.anchoredPosition = Vector2.zero; composer.gameObject.SetActive(false); }
            if (input != null) input.DeactivateInputField();
            SetBottomButtons(true);
        }

        void SetBottomButtons(bool visible)
        {
            if (requestButton != null) requestButton.gameObject.SetActive(visible);
            if (messageButton != null) messageButton.gameObject.SetActive(visible);
        }

        /// Sobe a barra de escrever junto com o teclado do celular.
        void FollowKeyboard()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            var keyboard = TouchScreenKeyboard.visible ? TouchScreenKeyboard.area.height : 0f;
            if (keyboard <= 0f || Screen.height <= 0) { composer.anchoredPosition = Vector2.zero; return; }
            var canvasRect = (RectTransform)canvas.transform;
            var wanted = keyboard / Screen.height * canvasRect.rect.height;      // altura do teclado em unidades do canvas
            composer.anchoredPosition = Vector2.zero;
            var corners = new Vector3[4];
            composer.GetWorldCorners(corners);
            var bottomLocal = canvasRect.InverseTransformPoint(corners[0]).y - canvasRect.rect.yMin;
            composer.anchoredPosition = new Vector2(0f, Mathf.Max(0f, wanted - bottomLocal + 8f));
        }

        // ---------- textos ----------

        string Plain(string text) => (text ?? "").Replace("guilda", "equipe");

        string Ago(long seconds)
        {
            seconds = Math.Max(0, seconds);
            var pt = Pt;
            if (seconds < 60) return pt ? "agora" : "now";
            var minutes = seconds / 60;
            if (minutes < 60) return minutes + "min";
            var hours = minutes / 60;
            if (hours < 24) return hours + "h " + minutes % 60 + "min";
            return hours / 24 + "d " + hours % 24 + "h";
        }
    }
}
