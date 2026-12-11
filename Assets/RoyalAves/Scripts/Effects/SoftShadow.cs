// Sombra bem leve embaixo de um bloqueador (vaso, colmeia, bambu e a máquina dele), no mesmo jeito da sombra das peças
// base (PieceShadow: silhueta borrada da própria arte, um pouco abaixo). Fica num objeto irmão do desenho e o acompanha
// a cada quadro (balanço, troca de arte, sumiço). Os previews usam a mesma opacidade.
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Sombra suave")]
    public sealed class SoftShadow : MonoBehaviour
    {
        /// Escuro da sombra (0 = sem sombra). Mais leve que a das peças base.
        public static float Opacity = 0.22f;

        SpriteRenderer source, drawn;

        /// Cria a sombra de "source". order = ordem de desenho da sombra (menor que a do desenho).
        public static SoftShadow Under(SpriteRenderer source, int order)
        {
            if (source == null) return null;
            var holder = new GameObject("Sombra") { layer = source.gameObject.layer };
            holder.transform.SetParent(source.transform.parent, false);
            var shadow = holder.AddComponent<SoftShadow>();
            shadow.source = source;
            shadow.drawn = holder.AddComponent<SpriteRenderer>();
            shadow.drawn.sortingLayerID = source.sortingLayerID;
            shadow.drawn.sortingOrder = order;
            shadow.drawn.maskInteraction = source.maskInteraction;
            shadow.Follow();
            return shadow;
        }

        void LateUpdate() => Follow();

        void Follow()
        {
            var art = source != null && source.enabled && source.sprite != null && source.gameObject.activeInHierarchy && Opacity > 0f
                ? PieceShadow.ShadowOf(source.sprite) : null;
            drawn.enabled = art != null;
            if (art == null) return;
            drawn.sprite = art;
            drawn.color = new Color(0f, 0f, 0f, Opacity * source.color.a);
            var height = source.sprite.bounds.size.y;
            var from = source.transform;
            transform.SetPositionAndRotation(from.TransformPoint(new Vector3(PieceShadow.Offset.x * height, PieceShadow.Offset.y * height, 0f)), from.rotation);
            transform.localScale = from.localScale * PieceShadow.Scale;
        }
    }
}
