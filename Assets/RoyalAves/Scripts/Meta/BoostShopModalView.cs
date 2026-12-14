// Modal de compra de power-up (a janela roxa "nome / figura / descrição / comprar / assistir vídeo"). Este componente
// fica no prefab Resources/UI/BoostShopModal e só guarda as referências das peças; quem liga tudo ao jogo é o
// BoostShopModal. O prefab é montado por Royal Aves > Modal de compra de power-up > Montar prefab novo
// (BoostShopModalBuilder).
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [ExecuteAlways] // com o jogo parado a janela também se ajusta à tela
    [AddComponentMenu("Royal Aves/Modal de compra de power-up (peças)")]
    public sealed class BoostShopModalView : MonoBehaviour
    {
        public const string ResourcePath = "UI/BoostShopModal";
        /// Largura e altura da arte da janela (panel.png) e a largura da moldura dourada dentro dela.
        public const float PanelWidth = 894f, PanelHeight = 1275f, FrameWidth = 876f;

        [Tooltip("A janela inteira (arte de 894x1275). O tamanho na tela é ajustado pela escala dela.")]
        public RectTransform panel;
        [Tooltip("Fundo escuro atrás da janela. Tocar nele fecha a modal.")] public Button dim;
        [Tooltip("O X padrão das modais, sobre a ponta direita da faixa.")] public Button close;
        public TMP_Text title;
        [Tooltip("Figura do power-up, dentro do quadro escuro.")] public Image icon;
        [Tooltip("Raios girando atrás da figura, recortados no formato do quadro.")] public Image rays;
        [Tooltip("Quantidade que vem na compra (\"x3\"), no canto do quadro.")] public TMP_Text count;
        public TMP_Text description;

        [Header("Comprar")]
        public Button buy;
        public TMP_Text price;

        [Header("Assistir vídeo")]
        public Button watch;
        [Tooltip("Texto do botão: \"Assistir\" ou, enquanto bloqueado, o tempo que falta.")] public TMP_Text watchLabel;
        [Tooltip("Miolo azul e ícone de filme: ficam apagados enquanto o vídeo está bloqueado.")] public Image watchCenter, watchIcon;

        [Header("Tamanho na tela")]
        [Tooltip("Fração da largura da tela que a moldura da janela ocupa.")] [Range(0.5f, 1f)] public float widthOnScreen = 0.86f;
        [Tooltip("Fração máxima da altura da tela (com a faixa do título).")] [Range(0.5f, 1f)] public float heightOnScreen = 0.82f;

        // A faixa do título passa do topo da janela: a altura total conta com ela.
        const float TotalHeight = 1400f, RibbonAbove = 125f;

        void OnEnable() => Fit();
        void LateUpdate() => Fit();

        public void Fit()
        {
            if (panel == null) return;
            // O tamanho vem da tela inteira (o canvas raiz), não do pai, que pode ter tamanho e escala próprios.
            var canvas = GetComponentInParent<Canvas>();
            var screen = canvas != null ? (RectTransform)canvas.rootCanvas.transform : (RectTransform)transform;
            var area = screen.rect;
            if (area.width <= 0f || area.height <= 0f) return;
            var scale = Mathf.Min(area.width * widthOnScreen / FrameWidth, area.height * heightOnScreen / TotalHeight);
            var parent = panel.parent;
            var inherited = parent != null && Mathf.Abs(parent.lossyScale.x) > 0.0001f ? Mathf.Abs(screen.lossyScale.x / parent.lossyScale.x) : 1f;
            panel.localScale = new Vector3(scale * inherited, scale * inherited, 1f);
            var centre = screen.TransformPoint((Vector3)area.center + Vector3.down * (RibbonAbove * 0.5f * scale));
            panel.position = new Vector3(centre.x, centre.y, panel.position.z);
        }
    }
}
