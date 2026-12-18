// Peças da modal "Acabaram as jogadas" (prefab Resources/UI/OutOfMovesModal). Só guarda as referências e ajusta o tamanho à
// tela; quem liga ao jogo e anima é o OutOfMovesModal.
// O prefab é montado por Royal Magic > Modal acabaram as jogadas > Montar prefab (OutOfMovesModalBuilder).
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class OutOfMovesView : MonoBehaviour
    {
        public const string ResourcePath = "UI/OutOfMovesModal";
        /// Arte da borda (894x841), a moldura dourada dentro dela e quanto a faixa passa do topo.
        public const float PanelWidth = 894f, PanelHeight = 841f, FrameWidth = 876f, RibbonAbove = 125f;

        public RectTransform panel;
        public Image dim;
        public TMP_Text title, question, message;
        [Tooltip("A bola roxa com o +5.")] public RectTransform ball;
        public TMP_Text ballText;
        [Tooltip("Botão verde: compra as jogadas com moedas.")] public Button buy;
        public TMP_Text buyLabel;
        [Tooltip("Botão azul: as jogadas por um anúncio. Some quando não há anúncio pronto.")] public Button watch;
        public TMP_Text watchLabel;
        [Tooltip("O X: desiste e vai para a modal de missão falha.")] public Button close;

        public void Fit()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (panel == null || canvas == null) return;
            var screen = (RectTransform)canvas.rootCanvas.transform;
            var area = RoyalAves.UI.ModalFit.SafeArea(screen);
            if (area.width <= 0f || area.height <= 0f) return;
            var scale = RoyalAves.UI.ModalFit.Scale(area, FrameWidth, PanelHeight + RibbonAbove);
            var parent = panel.parent;
            var inherited = Mathf.Abs(parent.lossyScale.x) > 0.0001f ? Mathf.Abs(screen.lossyScale.x / parent.lossyScale.x) : 1f;
            panel.localScale = new Vector3(scale * inherited, scale * inherited, 1f);
            var centre = screen.TransformPoint((Vector3)RoyalAves.UI.ModalFit.Centre(area) + Vector3.down * (RibbonAbove * 0.5f * scale));
            panel.position = new Vector3(centre.x, centre.y, panel.position.z);
        }
    }
}
