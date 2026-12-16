// Line cleaner deitado: mantém a cápsula girada 90° quando a peça limpa a LINHA (HORIZONTAL_STRIPED).
// O giro era aplicado uma vez só, ao nascer, e o Animator da peça (e o ResetAnimTransform depois de cada troca) gravava
// a rotação de volta por cima, então a cápsula aparecia sempre em pé. Aqui o giro é reaplicado depois do Animator, a
// cada quadro, em cima da rotação que ele deixou (o que o Animator anima continua valendo).
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class LineV2Orientation : MonoBehaviour
    {
        Item item;
        Quaternion baseRotation = Quaternion.identity, applied;
        bool hasApplied;
        SpriteRenderer view;

        public static void Attach(Item item, Transform view)
        {
            if (item == null || view == null) return;
            var component = view.GetComponent<LineV2Orientation>();
            if (component == null) component = view.gameObject.AddComponent<LineV2Orientation>();
            component.item = item;
            component.baseRotation = Quaternion.identity;
            component.hasApplied = false;
            component.view = view.GetComponent<SpriteRenderer>();
            component.Apply();
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            if (item == null) return;
            // a peça listrada tem que mostrar a cápsula, nunca o desenho do prefab (o X)
            if (view != null && LineV2Visual.Uses(item)) LineV2Entry.Guard(view);
            var current = transform.localRotation;
            // alguém (Animator, reset da peça) escreveu a rotação desde o último quadro: ela vira a nova base
            if (!hasApplied || Quaternion.Angle(current, applied) > 0.01f) baseRotation = current;
            var lying = item.currentType == ItemsTypes.HORIZONTAL_STRIPED;
            var want = lying ? baseRotation * Quaternion.Euler(0f, 0f, 90f) : baseRotation;
            transform.localRotation = want;
            applied = want; hasApplied = true;
        }
    }
}
