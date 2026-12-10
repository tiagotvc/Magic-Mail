// Som de página virando quando uma janela aparece. As janelas do motor já tocam sozinhas (AnimationEventManager); este
// componente serve para as que não têm aquele script, como os tutoriais.
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Som de abertura de janela")]
    public sealed class ModalOpenSound : MonoBehaviour
    {
        void OnEnable() => SoundBase.PlayModalOpen();
    }
}
