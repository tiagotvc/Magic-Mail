// Layout da tela de equipes bloqueada (antes da fase 51), feito para preencher qualquer aparelho: o header fica no
// topo, o menu de baixo tem a altura reservada e a arte dos heróis cresce para ocupar o espaço que sobra no meio,
// com o aviso e as linhas de recompensa logo abaixo dela. Tudo é medido em "pixels do mock" (largura 1080) e
// escalado pela largura real, então o visual é o mesmo em qualquer proporção de tela.
using UnityEngine;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Locked Teams Layout")]
    [ExecuteAlways]
    public class LockedTeamsLayout : MonoBehaviour
    {
        const float MockW = 1080f;

        [Header("Peças")]
        [SerializeField] RectTransform header;
        [SerializeField] RectTransform title;
        [SerializeField] RectTransform art;
        [SerializeField] RectTransform vs;
        [SerializeField] RectTransform message;
        [SerializeField] RectTransform[] lines = new RectTransform[0];

        [Header("Medidas (pixels do mock, largura 1080)")]
        [SerializeField] float headerHeight = 240f;
        [Tooltip("Distância do centro do título até a base do header.")]
        [SerializeField] float titleFromBottom = 95f;
        [SerializeField] Vector2 titleSize = new Vector2(279f, 77f);
        [Tooltip("Altura reservada para o menu de baixo do HomeScreen.")]
        [SerializeField] float footerHeight = 290f;
        [SerializeField] float artAspect = 955f / 1233f;
        [Tooltip("Largura máxima da arte, em fração da largura da tela.")]
        [Range(0.5f, 1f)] [SerializeField] float artMaxWidth = 0.92f;
        [SerializeField] Vector2 vsSize = new Vector2(260f, 165f);
        [Tooltip("Quanto o VS sobe em relação ao centro da arte, em fração da altura da arte.")]
        [SerializeField] float vsUp = 0.06f;
        [SerializeField] float gapArtToMessage = 50f;
        [SerializeField] float messageHeight = 100f;
        [SerializeField] float gapMessageToLines = 20f;
        [SerializeField] float lineHeight = 80f;
        [SerializeField] float lineGap = 6f;
        [Tooltip("Folga mínima acima e abaixo do bloco (arte + textos).")]
        [SerializeField] float margin = 30f;

        Vector2 lastSize;

        void OnEnable() { lastSize = Vector2.zero; Apply(); }
        void OnRectTransformDimensionsChange() => Apply();
        void LateUpdate()
        {
            var size = ((RectTransform)transform).rect.size;
            if (size != lastSize) Apply();
        }

        public void Apply()
        {
            var rt = (RectTransform)transform;
            var size = rt.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            lastSize = size;
            var s = size.x / MockW;                 // 1 px do mock em unidades do canvas
            var w = size.x;
            var h = size.y;

            Top(header, w, headerHeight * s, 0f);
            if (title != null) Place(title, 0f, -(headerHeight - titleFromBottom) * s, titleSize * s);

            // Bloco do meio: arte + aviso + linhas, centrado entre o header e o menu de baixo.
            var textBlock = (gapArtToMessage + messageHeight + gapMessageToLines) * s + lines.Length * (lineHeight + lineGap) * s;
            var available = h - headerHeight * s - footerHeight * s - 2f * margin * s;
            var artH = Mathf.Min(available - textBlock, w * artMaxWidth / artAspect);
            if (artH < 100f) artH = 100f;
            var artW = artH * artAspect;
            var block = artH + textBlock;
            var top = -(headerHeight * s + margin * s + (available - block) / 2f);   // y do topo do bloco (negativo: para baixo)

            if (art != null) Place(art, 0f, top - artH / 2f, new Vector2(artW, artH));
            if (vs != null) Place(vs, 0f, top - artH / 2f + artH * vsUp, vsSize * s);
            var y = top - artH - gapArtToMessage * s;
            if (message != null) Place(message, 0f, y - messageHeight * s / 2f, new Vector2(w * 0.95f, messageHeight * s));
            y -= messageHeight * s + gapMessageToLines * s;
            foreach (var line in lines)
            {
                if (line != null) Place(line, 0f, y - lineHeight * s / 2f, new Vector2(w * 0.85f, lineHeight * s));
                y -= (lineHeight + lineGap) * s;
            }
        }

        static void Top(RectTransform rt, float width, float height, float yOffset)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(0f, height);
        }

        /// Posiciona pelo centro, em unidades do canvas a partir do topo-centro do painel.
        static void Place(RectTransform rt, float cx, float cy, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, cy);
            rt.sizeDelta = size;
        }
    }
}
