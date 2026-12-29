using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    /// Fundo que repete para baixo sem esticar: cada filho "Tile" (RawImage) entra na largura do retângulo, com a altura vinda
    /// da proporção da arte, empilhado a partir do topo. Os filhos de índice ímpar ficam espelhados para a emenda não aparecer.
    /// As últimas linhas da arte (sombra translúcida do menu) ficam de fora, senão formam uma faixa escura na emenda.
    [ExecuteAlways]
    [AddComponentMenu("Royal Aves/Tiled Background")]
    [RequireComponent(typeof(RectTransform))]
    public class TiledBackground : MonoBehaviour
    {
        [Tooltip("Largura e altura da arte, em pixels.")]
        [SerializeField] Vector2 artSize = new Vector2(1080f, 1980f);
        [Tooltip("Linhas de baixo da arte que não entram (sombra translúcida).")]
        [SerializeField] float cropBottom = 44f;

        float lastWidth = -1f;

        /// Troca a arte (tamanho e linhas de baixo a cortar) e refaz o posicionamento.
        public void SetArt(Vector2 size, float crop)
        {
            artSize = size; cropBottom = crop;
            lastWidth = -1f;
            Layout();
        }

        void OnEnable() { lastWidth = -1f; Layout(); }
        void OnRectTransformDimensionsChange() => Layout();
        void LateUpdate() => Layout();

        void Layout()
        {
            var rect = (RectTransform)transform;
            var width = rect.rect.width;
            if (width <= 0f || Mathf.Approximately(width, lastWidth)) return;
            lastWidth = width;
            var visible = artSize.y - cropBottom;
            var tileHeight = width * visible / artSize.x;
            var v0 = cropBottom / artSize.y;   // a coordenada v cresce de baixo para cima
            for (var i = 0; i < transform.childCount; i++)
            {
                var tile = transform.GetChild(i) as RectTransform;
                if (tile == null) continue;
                tile.anchorMin = new Vector2(0f, 1f); tile.anchorMax = new Vector2(1f, 1f);
                tile.pivot = new Vector2(0.5f, 0.5f);
                tile.sizeDelta = new Vector2(0f, tileHeight);
                tile.anchoredPosition = new Vector2(0f, -(i + 0.5f) * tileHeight);
                tile.localScale = Vector3.one;
                var raw = tile.GetComponent<RawImage>();
                if (raw != null) raw.uvRect = i % 2 == 1 ? new Rect(0f, 1f, 1f, -(1f - v0)) : new Rect(0f, v0, 1f, 1f - v0);
            }
        }
    }
}
