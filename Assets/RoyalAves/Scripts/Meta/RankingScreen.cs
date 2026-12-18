// Tela de ranking (aba "Ranking" do menu inferior), dentro de CanvasGlobal/Home/Content.
//
// O que ela mostra:
//   - Pódio: 1º, 2º e 3º lugares, por estrelas acumuladas (ver RankingPlayer.Stars).
//   - Lista: da 4ª posição até a milésima.
//   - Linha verde: a posição de quem está com o app aberto, em qualquer lugar da lista. No pódio não há
//     linha verde: lá o card de ouro/prata/bronze já é o destaque. Não existe cópia presa no rodapé —
//     tinha uma, e atrapalhava a rolagem.
//
// A PÁGINA TODA ROLA: o pódio e a fita ficam dentro do "Header", que é a primeira coisa dentro do Content
// do ScrollRect. Então rolar sobe o pódio junto e a lista ganha a tela inteira — em vez de a lista rolar
// sozinha numa faixa de duas linhas e meia, que é o que cabia com o pódio parado. Só o fundo e a barra do
// título ficam fixos, e o conteúdo passa por baixo dela.
//
// Como as 1000 linhas cabem: elas NÃO existem todas. Só umas poucas (o que cabe na tela + 2) são criadas,
// e são reposicionadas e reescritas conforme a rolagem — a altura do Content é que finge as mil. Com
// VerticalLayoutGroup e mil objetos a tela travaria no celular.
//
// Os dados vêm de um IRankingSource (hoje LocalRankingSource, gerado no aparelho). Para plugar o ranking
// de verdade, atribua RankingScreen.Source antes da tela abrir; nada mais muda.
//
// Quem liga e desliga a tela é a HomeScreen: o campo "screen" da aba Ranking aponta para este objeto.
//
// Montagem: menu Royal Aves > Tela de ranking > Criar no CanvasGlobal (RankingScreenBuilder).
using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Ranking Screen")]
    public class RankingScreen : MonoBehaviour
    {
        public const string ObjectName = "Ranking";

        /// Quantos lugares o pódio mostra. A lista começa no seguinte (4º).
        public const int PodiumSize = 3;
        const int NameCharacterLimit = 15;

        /// Uma posição do pódio (1º, 2º, 3º).
        [Serializable]
        public class PodiumPlace
        {
            public TMP_Text nameText;
            public TMP_Text scoreText;
            [Tooltip("Opcional: avatar do jogador.")]
            public Image avatar;
        }

        /// Os pedaços de uma linha da lista, achados pelos nomes que o builder deu.
        class Row
        {
            public RectTransform root;
            public Image background;
            public TMP_Text positionText;
            public TMP_Text nameText;
            public TMP_Text guildText;
            public TMP_Text scoreText;
            public Image avatar;
            /// Qual posição da lista esta linha está mostrando, para não reescrever texto à toa.
            public int index = -1;
        }

        [Header("Fita")]
        [SerializeField] TMP_Text ribbonText;
        [SerializeField] string ribbonPt = "Top 3 jogadores";
        [SerializeField] string ribbonEn = "Top 3 players";

        [Header("Pódio (1º, 2º, 3º)")]
        [SerializeField] PodiumPlace[] podium = new PodiumPlace[0];

        [Header("Lista")]
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform topBar;
        [SerializeField] RectTransform bottomBar;
        [Tooltip("O que rola dentro do ScrollRect; é ele que ganha a altura das mil posições.")]
        [SerializeField] RectTransform content;
        [Tooltip("Bloco do pódio e da fita, no topo do Content. Rola junto; a primeira linha vem abaixo dele.")]
        [SerializeField] RectTransform header;
        [Tooltip("Linha modelo: toda linha da lista é uma cópia dela. Fica desligada quando o jogo roda.")]
        [SerializeField] RectTransform rowTemplate;
        [SerializeField] float rowSpacing = 6f;
        [Tooltip("Até que posição a lista vai.")]
        [SerializeField] int maxPositions = 1000;
        [Tooltip("Fundo bege das linhas dos outros jogadores.")]
        [SerializeField] Sprite rowOtherSprite;
        [Tooltip("Fundo verde da linha do próprio jogador.")]
        [SerializeField] Sprite rowMineSprite;
        [Tooltip("Avatares por índice. Vazio deixa o avatar que a arte da linha já traz.")]
        [SerializeField] Sprite[] avatarSprites = new Sprite[0];

        static IRankingSource source;

        /// Fonte dos dados: online (Unity Leaderboards) com o pacote instalado, senão a local de mentira. Ver RankingSync.
        public static IRankingSource Source
        {
            get => source ?? (source = RankingSync.CreateDefaultSource());
            set => source = value;
        }

        readonly List<Row> pool = new List<Row>();
        RankingResult data;
        float rowAspect = 1004f / 199f;
        float rowHeight, step;
        float measuredWidth = -1f;
        float measuredViewportHeight = -1f;
        int firstShown = -1;
        bool loading;
        GameLanguage shownLanguage;
        bool textsApplied;

        public bool IsOpen => gameObject.activeSelf;

        /// Quantas linhas a lista tem (o pódio come as três primeiras posições).
        int RowCount => data == null ? 0 : Mathf.Max(0, data.entries.Count - PodiumSize);

        float HeaderHeight => header != null ? header.rect.height : 0f;

        /// Largura de uma linha. Pode ser menor que a do Content: o pódio ocupa a tela inteira, as linhas
        /// têm margem dos dois lados, e é a largura DA LINHA que define a altura dela pelo AspectRatioFitter.
        float RowWidth
        {
            get
            {
                if (content == null || rowTemplate == null) return 0f;
                var fraction = Mathf.Clamp(rowTemplate.anchorMax.x - rowTemplate.anchorMin.x, 0.01f, 1f);
                return content.rect.width * fraction;
            }
        }

        float ViewportHeight
        {
            get
            {
                if (scroll == null) return 0f;
                var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
                return viewport.rect.height;
            }
        }

        void Awake()
        {
            if (rowTemplate != null)
            {
                var fitter = rowTemplate.GetComponent<AspectRatioFitter>();
                if (fitter != null && fitter.aspectRatio > 0f) rowAspect = fitter.aspectRatio;
                rowTemplate.gameObject.SetActive(false);
            }
        }

        void OnEnable()
        {
            ApplyTexts();
            MetaProgress.Changed += Reload;
            Reload();
        }

        void OnDisable()
        {
            MetaProgress.Changed -= Reload;
        }

        void LateUpdate()
        {
            if (!textsApplied || LocalizedImage.Current != shownLanguage) ApplyTexts();
            HomeScrollViewport.Fit(scroll, topBar, bottomBar);
            if (data == null || content == null) return;

            // A largura muda ao girar o aparelho (e vem zerada no frame em que a tela acabou de abrir).
            var width = content.rect.width;
            if (width > 1f && (!Mathf.Approximately(width, measuredWidth)
                || !Mathf.Approximately(ViewportHeight, measuredViewportHeight)))
            {
                Measure(width);
                Refresh(true);
                return;
            }
            Refresh(false);
        }

        /// Reaplica os textos fixos no idioma atual.
        public void ApplyTexts()
        {
            textsApplied = true;
            shownLanguage = LocalizedImage.Current;
            var pt = shownLanguage == GameLanguage.Portuguese;
            if (ribbonText != null) ribbonText.text = pt ? ribbonPt : ribbonEn;
        }

        /// Busca as posições de novo. Chamado ao abrir a aba e sempre que o progresso muda.
        public void Reload()
        {
            if (loading || !gameObject.activeInHierarchy) return;
            loading = true;
            Source.Load(Mathf.Max(PodiumSize + 1, maxPositions), OnLoaded);
        }

        void OnLoaded(RankingResult result)
        {
            loading = false;
            if (result == null || !result.Ok)
            {
                if (result != null && !string.IsNullOrEmpty(result.error))
                    Debug.LogWarning("Royal Aves: ranking não carregou: " + result.error);
                return;
            }

            data = result;
            ApplyPodium();

            var width = content != null ? content.rect.width : 0f;
            if (width > 1f) Measure(width);
            Refresh(true);
        }

        void ApplyPodium()
        {
            for (var place = 0; place < podium.Length; place++)
            {
                var slot = podium[place];
                if (slot == null) continue;
                if (place >= data.entries.Count) continue;
                var entry = data.entries[place];
                SetDisplayName(slot.nameText, entry.playerName);
                ApplyNameStyle(slot.nameText, entry.nameStyle);
                if (slot.scoreText != null) slot.scoreText.text = entry.stars.ToString();
                ApplyAvatar(slot.avatar, entry.avatar, entry.frame);
            }
        }

        /// Recalcula a altura de uma linha (vem da largura, pelo AspectRatioFitter), a altura total do
        /// Content e quantas linhas precisam existir de verdade.
        void Measure(float width)
        {
            if (rowTemplate == null) return;
            measuredWidth = width;
            measuredViewportHeight = ViewportHeight;
            rowHeight = rowAspect > 0f ? RowWidth / rowAspect : 0f;
            step = rowHeight + rowSpacing;
            if (step <= 0f) return;

            // O Content tem que ser alto o bastante para o pódio MAIS as mil linhas.
            content.sizeDelta = new Vector2(content.sizeDelta.x,
                HeaderHeight + Mathf.Max(0f, RowCount * step - rowSpacing));

            var needed = Mathf.Min(RowCount, Mathf.CeilToInt(ViewportHeight / step) + 2);
            while (pool.Count < needed) pool.Add(NewRow(content, "Row " + (pool.Count + 1)));
            for (var i = needed; i < pool.Count; i++) pool[i].root.gameObject.SetActive(false);

            firstShown = -1;
        }

        /// Coloca as linhas do pool nas posições visíveis e escreve os dados de cada uma.
        void Refresh(bool force)
        {
            if (data == null || content == null || step <= 0f) return;

            // Quanto já rolou, descontado o pódio: enquanto ele está à vista isso é negativo, e a primeira
            // linha visível é a 4ª colocada.
            var scrolled = content.anchoredPosition.y - HeaderHeight;
            var first = Mathf.Clamp(Mathf.FloorToInt(scrolled / step), 0, Mathf.Max(0, RowCount - 1));
            if (!force && first == firstShown) return;
            firstShown = first;

            for (var k = 0; k < pool.Count; k++)
            {
                var row = pool[k];
                var index = first + k;
                if (index >= RowCount) { row.root.gameObject.SetActive(false); row.index = -1; continue; }
                row.root.gameObject.SetActive(true);
                row.root.anchoredPosition = new Vector2(0f, -(HeaderHeight + index * step));
                if (row.index != index) { Apply(row, data.entries[index + PodiumSize]); row.index = index; }
            }
        }

        void Apply(Row row, RankingEntry entry)
        {
            if (row.positionText != null) row.positionText.text = entry.rank + "º";
            SetDisplayName(row.nameText, entry.playerName);
            ApplyNameStyle(row.nameText, entry.nameStyle);
            SetDisplayName(row.guildText, entry.guild);
            if (row.scoreText != null) row.scoreText.text = entry.stars.ToString();
            if (row.background != null)
            {
                var sprite = entry.isMe ? rowMineSprite : rowOtherSprite;
                if (sprite != null) row.background.sprite = sprite;
            }
            ApplyAvatar(row.avatar, entry.avatar, entry.frame);
        }

        static void SetDisplayName(TMP_Text label, string value)
        {
            if (label == null) return;
            value = (value ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ');
            if (value.Length > NameCharacterLimit)
            {
                var characters = new StringInfo(value);
                if (characters.LengthInTextElements > NameCharacterLimit)
                    value = characters.SubstringByTextElements(0, NameCharacterLimit);
            }
            label.text = value;
        }

        /// Estilo do nome escolhido no perfil (Ouro, Rosa...). 0 volta ao visual original do texto.
        static void ApplyNameStyle(TMP_Text label, int style)
        {
            if (label == null) return;
            var styled = label.GetComponent<StyledName>();
            if (styled == null) { if (style == 0) return; styled = label.gameObject.AddComponent<StyledName>(); }
            styled.Apply(style);
        }

        /// Mesma arte do perfil (retratos e molduras), em Resources/UI/AvatarProfileArt.asset.
        const string AvatarProfileArtPath = "UI/AvatarProfileArt";
        static AvatarProfileArt profileArt;
        static bool profileArtLooked;

        /// Igual ao perfil: a imagem "Avatar" vira a MOLDURA do jogador e o RETRATO fica dentro dela (10% a 90%).
        /// Sem a arte do perfil, cai na lista avatarSprites desta tela.
        void ApplyAvatar(Image image, int portrait, int frame)
        {
            if (image == null) return;
            if (!profileArtLooked) { profileArtLooked = true; profileArt = Resources.Load<AvatarProfileArt>(AvatarProfileArtPath); }
            var art = profileArt;
            if (art != null && art.frames != null && art.frames.Length > 0 && art.portraits != null && art.portraits.Length > 0)
            {
                var frameSprite = art.frames[Mathf.Clamp(frame, 0, art.frames.Length - 1)];
                if (frameSprite != null) image.sprite = frameSprite;
                var inside = image.transform.Find("Retrato") as RectTransform;
                if (inside == null)
                {
                    var go = new GameObject("Retrato", typeof(RectTransform), typeof(Image)) { layer = image.gameObject.layer };
                    inside = (RectTransform)go.transform;
                    inside.SetParent(image.transform, false);
                    inside.SetAsFirstSibling();
                    inside.anchorMin = new Vector2(0.1f, 0.1f); inside.anchorMax = new Vector2(0.9f, 0.9f);
                    inside.offsetMin = inside.offsetMax = Vector2.zero;
                    var img = go.GetComponent<Image>(); img.preserveAspect = true; img.raycastTarget = false;
                }
                inside.GetComponent<Image>().sprite = art.portraits[Mathf.Clamp(portrait, 0, art.portraits.Length - 1)];
                return;
            }
            if (avatarSprites.Length == 0) return;
            var sprite = avatarSprites[Mathf.Clamp(portrait, 0, avatarSprites.Length - 1)];
            if (sprite != null) image.sprite = sprite;
        }

        /// Rola até a posição do jogador. Não é usado pela tela; fica à mão para um botão "me encontre".
        public void ScrollToMe()
        {
            if (data == null || data.myRank < 1 || content == null || step <= 0f) return;
            var myIndex = data.myRank - 1 - PodiumSize;
            if (myIndex < 0) { SetScroll(0f); return; }
            SetScroll(HeaderHeight + myIndex * step - (ViewportHeight - rowHeight) * 0.5f);
        }

        void SetScroll(float y)
        {
            var max = Mathf.Max(0f, content.rect.height - ViewportHeight);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(y, 0f, max));
            if (scroll != null) scroll.velocity = Vector2.zero;
            Refresh(true);
        }

        Row NewRow(RectTransform parent, string name)
        {
            var instance = Instantiate(rowTemplate, parent, false);
            instance.name = name;
            instance.gameObject.SetActive(true);
            // Ancorada no topo do Content; a largura em X é a da linha modelo (ela tem margem dos lados,
            // o pódio não) e a altura vem do AspectRatioFitter.
            instance.anchorMin = new Vector2(rowTemplate.anchorMin.x, 1f);
            instance.anchorMax = new Vector2(rowTemplate.anchorMax.x, 1f);
            instance.pivot = new Vector2(0.5f, 1f);
            instance.sizeDelta = new Vector2(0f, instance.sizeDelta.y);
            return Read(instance);
        }

        /// Lê os pedaços de uma linha pelos nomes que o builder criou.
        static Row Read(RectTransform root) => new Row
        {
            root = root,
            background = root.GetComponent<Image>(),
            positionText = Find<TMP_Text>(root, "Position"),
            nameText = Find<TMP_Text>(root, "Name"),
            guildText = Find<TMP_Text>(root, "Guild"),
            scoreText = Find<TMP_Text>(root, "Score"),
            avatar = Find<Image>(root, "Avatar"),
        };

        static T Find<T>(Transform root, string name) where T : Component
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.GetComponent<T>();
            return null;
        }
    }
}
