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
        float elapsed, seed;

        public static void Attach(Item item, Transform view)
        {
            if (item == null || view == null) return;
            var component = view.GetComponent<LineV2Orientation>();
            if (component == null) component = view.gameObject.AddComponent<LineV2Orientation>();
            component.item = item;
            component.elapsed = 0f;
            component.seed = Random.value * 100f;      // cada peça gira de vez em quando no seu próprio tempo
            component.baseRotation = Quaternion.identity;
            component.hasApplied = false;
            component.view = view.GetComponent<SpriteRenderer>();
            component.Apply();
        }

        void LateUpdate()
        {
            if (view == null || !LineV2Visual.Uses(item)) return;
            if (!item.destroying && !item.IsMulticolorReserved)
                elapsed += Time.deltaTime;      // gira na chegada e depois de vez em quando (CrimsonLine.Turns)
            Apply();
        }

        void Apply()
        {
            if (view == null || !LineV2Visual.Uses(item)) return;
            var lying = item.currentType == ItemsTypes.HORIZONTAL_STRIPED;
            if (LineV2Entry.Classic && CrimsonLine.Icon(lying) != null)
            {
                var frame = CrimsonLine.Frame(lying, elapsed, seed);
                if (view.sprite != frame) view.sprite = frame;
                // A arte já vem deitada ou em pé. O prefab VERTICAL_STRIPED do motor guarda o desenho girado 90° (a arte
                // antiga era uma só), e o Item.ResetAnimTransform devolve esse giro depois de match/queda: a peça
                // vertical aparecia deitada, mas estourava na vertical. Aqui o quarto de volta sai sempre.
                var z = transform.localEulerAngles.z;
                if (Mathf.Abs(Mathf.DeltaAngle(z, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(z, -90f)) < 1f)
                    transform.localRotation = Quaternion.identity;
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
