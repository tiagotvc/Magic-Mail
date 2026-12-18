// Coloque na janela (a moldura) de uma modal que não tem ajuste próprio: ela é escalada por igual para ocupar a
// fração de largura comum das modais (ModalFit), sem passar da altura máxima. A escala é relativa ao canvas raiz, então
// não depende da escala do pai. Quem anima a abertura pode multiplicar por "Pop" (1 = tamanho ajustado).
using UnityEngine;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Modal Fit To Screen")]
    [DisallowMultipleComponent]
    public sealed class ModalFitToScreen : MonoBehaviour
    {
        [Tooltip("Tamanho da janela (moldura visível x altura total) em unidades do rect. Zero = usa o rect da janela.")]
        [SerializeField] private Vector2 contentSize;

        /// Multiplicador de animação (abrir/fechar). 1 = tamanho ajustado.
        public float Pop { get; set; } = 1f;
        /// Escala ajustada (sem o Pop), relativa ao canvas raiz.
        public float FittedScale { get; private set; } = 1f;

        public Vector2 ContentSize { get => contentSize; set => contentSize = value; }

        void OnEnable() => Fit();
        void LateUpdate() => Fit();

        public void Fit()
        {
            var rt = transform as RectTransform;
            if (rt == null) return;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var screen = (RectTransform)canvas.rootCanvas.transform;
            var area = ModalFit.SafeArea(screen);
            if (area.width <= 0f || area.height <= 0f) return;
            var size = contentSize.x > 0f && contentSize.y > 0f ? contentSize : rt.rect.size;
            FittedScale = ModalFit.Scale(area, size.x, size.y);
            var parent = rt.parent;
            var inherited = parent != null && Mathf.Abs(parent.lossyScale.x) > 0.0001f ? Mathf.Abs(screen.lossyScale.x / parent.lossyScale.x) : 1f;
            var k = FittedScale * inherited * Pop;
            rt.localScale = new Vector3(k, k, 1f);
        }
    }
}
