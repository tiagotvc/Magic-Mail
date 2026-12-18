using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.UI
{
    /// Miolo das modais padrão (Modal Pequena e Modal Grande). A borda é sempre a mesma; aqui só mudam a cor e a textura.
    /// Camadas, de baixo para cima: cor lisa, textura (recortada no formato do miolo) e brilho (luz e sombra da arte).
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Modal Skin")]
    public sealed class ModalSkin : MonoBehaviour
    {
        [Tooltip("Cor do miolo.")]
        [SerializeField] Color color = new Color32(37, 95, 212, 255);
        [Tooltip("Estampa por cima da cor. Vazio = cor lisa.")]
        [SerializeField] Sprite texture;
        [Tooltip("Cor e opacidade da estampa.")]
        [SerializeField] Color textureColor = Color.white;
        [Tooltip("Repete a estampa em vez de esticar.")]
        [SerializeField] bool tileTexture;

        [Header("Peças")]
        [SerializeField] Image fill;
        [SerializeField] Image pattern;

        public void Set(Color newColor, Sprite newTexture = null)
        {
            color = newColor;
            texture = newTexture;
            Apply();
        }

        void Awake() => Apply();

#if UNITY_EDITOR
        void OnValidate() => Apply();
#endif

        void Apply()
        {
            if (fill != null)
            {
                fill.color = color;
                // a máscara só liga com textura: sem ela a modal não gasta desenho extra
                var mask = fill.GetComponent<Mask>();
                if (mask != null) mask.enabled = texture != null;
            }
            if (pattern == null) return;
            pattern.enabled = texture != null;
            pattern.sprite = texture;
            pattern.color = textureColor;
            pattern.type = tileTexture ? Image.Type.Tiled : Image.Type.Simple;
        }
    }
}
