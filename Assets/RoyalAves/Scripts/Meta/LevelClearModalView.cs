// Modal de fase concluída (estrelas, pontuação, recompensas, "x2" e "Continuar"). Este componente fica no prefab
// Resources/UI/LevelClearModal e só guarda as referências das peças; quem liga tudo ao jogo é o LevelClearModal.
// O prefab é montado por Royal Aves > Modal de vitória > Montar prefab (LevelClearModalBuilder).
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [ExecuteAlways] // com o jogo parado a janela também se ajusta à tela
    [AddComponentMenu("Royal Aves/Modal de vitória (peças)")]
    public sealed class LevelClearModalView : MonoBehaviour
    {
        public const string ResourcePath = "UI/LevelClearModal", FailedResourcePath = "UI/LevelFailedModal";
        /// Largura e altura da arte da janela (panel_clear.png) e a largura da moldura dourada dentro dela.
        public const float PanelWidth = 894f, PanelHeight = 1275f, FrameWidth = 876f;

        [Tooltip("A janela inteira (arte de 894x1275). O tamanho na tela é ajustado pela escala dela.")]
        public RectTransform panel;
        public TMP_Text title, scoreLabel, score, rewardsLabel;

        [Header("Estrelas atrás da faixa")]
        [Tooltip("Raios mágicos atrás das estrelas (StarRaysGraphic).")] public Graphic rays;
        [Tooltip("As três estrelas douradas (esquerda, meio, direita); cada uma fica sobre a cinza e entra com um pulo.")]
        public RectTransform[] goldStars = new RectTransform[0];

        [Header("Recompensas")]
        public RectTransform starsItem;
        public TMP_Text starsAmount;
        public RectTransform coinsItem;
        public TMP_Text coinsAmount;

        [Header("Caixa da semana (20 vitórias)")]
        [Tooltip("Preenchimento da barra: imagem em 9 fatias, presa à esquerda. A largura muda e as pontas ficam sempre redondas.")] public RectTransform weekFill;
        [Tooltip("O 3/20 no meio da barra.")] public TMP_Text weekCount;
        public TMP_Text weekLabel;
        [Tooltip("O baú na ponta da barra.")] public Image weekChest;
        [Tooltip("Largura do preenchimento com a barra cheia.")] public float weekFillWidth = 663f;

        [Header("Botões")]
        [Tooltip("Assistir anúncio para dobrar as moedas.")] public Button doubleButton;
        public TMP_Text doubleLabel;
        public Button continueButton;
        public TMP_Text continueLabel;

        [Tooltip("Ícone de vídeo dentro do botão azul (some na modal de derrota, onde o botão azul é \"Início\").")] public GameObject doubleIcon;

        [Header("Fogos")]
        public VictoryFireworks fireworks;

        [Header("Derrota (mesma janela, com caveiras no lugar das estrelas)")]
        [Tooltip("Ligado no prefab da derrota: sem estrelas, fogos e recompensas; com caveiras e uma mensagem no quadro.")]
        public bool failed;
        [Tooltip("Mensagem dentro do quadro (\"Acabaram os movimentos\").")] public TMP_Text message;

        [Header("Tamanho na tela")]
        [Tooltip("Fração da largura da tela que a moldura da janela ocupa.")] [Range(0.5f, 1f)] public float widthOnScreen = 0.86f;
        [Tooltip("Fração máxima da altura da tela (com as estrelas).")] [Range(0.5f, 1f)] public float heightOnScreen = 0.84f;
        [Tooltip("Quanto as estrelas passam do topo da janela (arte).")] public float above = 340f;

        void OnEnable() => Fit();
        void LateUpdate() => Fit();

        public void Fit()
        {
            if (panel == null) return;
            // O tamanho vem da tela inteira (o canvas raiz), não do pai, que tem tamanho e escala próprios.
            var canvas = GetComponentInParent<Canvas>();
            var screen = canvas != null ? (RectTransform)canvas.rootCanvas.transform : (RectTransform)transform;
            var area = screen.rect;
            if (area.width <= 0f || area.height <= 0f) return;
            var scale = Mathf.Min(area.width * widthOnScreen / FrameWidth, area.height * heightOnScreen / (PanelHeight + above));
            var parent = panel.parent;
            var inherited = parent != null && Mathf.Abs(parent.lossyScale.x) > 0.0001f ? Mathf.Abs(screen.lossyScale.x / parent.lossyScale.x) : 1f;
            panel.localScale = new Vector3(scale * inherited, scale * inherited, 1f);
            var centre = screen.TransformPoint((Vector3)RoyalAves.UI.ModalFit.Centre(area) + Vector3.down * (above * 0.5f * scale));
            panel.position = new Vector3(centre.x, centre.y, panel.position.z);
        }
    }
}
