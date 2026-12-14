// O eixo já está no render Crimson. Só as artes anteriores precisam girar o Transform.
// LateUpdate protege o desenho quando o Animator restaura o sprite do prefab.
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
        float elapsed;

        public static void Attach(Item item, Transform view)
        {
            if (item == null || view == null) return;
            var component = view.GetComponent<LineV2Orientation>();
            if (component == null) component = view.gameObject.AddComponent<LineV2Orientation>();
            component.item = item;
            component.elapsed = 0f;
            component.baseRotation = Quaternion.identity;
            component.hasApplied = false;
            component.view = view.GetComponent<SpriteRenderer>();
            component.Apply();
        }

        void LateUpdate()
        {
            if (view == null || !LineV2Visual.Uses(item)) return;
            if (!item.destroying && !item.IsMulticolorReserved)
                elapsed = Mathf.Repeat(elapsed + Time.deltaTime, CrimsonLine.Duration);
            Apply();
        }

        void Apply()
        {
            if (view == null || !LineV2Visual.Uses(item)) return;
            var lying = item.currentType == ItemsTypes.HORIZONTAL_STRIPED;
            if (LineV2Entry.Classic && CrimsonLine.Icon(lying) != null)
            {
                var frame = CrimsonLine.Frame(lying, elapsed);
                if (view.sprite != frame) view.sprite = frame;
                return;
            }

            LineV2Entry.Guard(view);
            var current = transform.localRotation;
            // alguém (Animator, reset da peça) escreveu a rotação desde o último quadro: ela vira a nova base
            if (!hasApplied || Quaternion.Angle(current, applied) > 0.01f) baseRotation = current;
            var want = lying ? baseRotation * Quaternion.Euler(0f, 0f, 90f) : baseRotation;
            transform.localRotation = want;
            applied = want; hasApplied = true;
        }
    }
}
