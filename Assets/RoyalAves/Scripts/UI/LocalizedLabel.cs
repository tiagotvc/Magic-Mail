// Texto curto em português ou inglês conforme o idioma do jogo (o mesmo que o LocalizedImage usa).
// Para títulos que são texto de verdade, como "Objetivos" e "Jogadas" no topo da fase.
using RoyalAves.Meta;
using TMPro;
using UnityEngine;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Texto por idioma")]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedLabel : MonoBehaviour
    {
        [SerializeField] private string portuguese = "";
        [Tooltip("Usado em qualquer idioma que não seja português.")]
        [SerializeField] private string english = "";

        TMP_Text label;
        GameLanguage? shown;

        void OnEnable() { shown = null; Refresh(); }

        void Update() { Refresh(); }

        void Refresh()
        {
            var language = LocalizedImage.Current;
            if (shown == language) return;
            shown = language;
            if (label == null) label = GetComponent<TMP_Text>();
            label.text = language == GameLanguage.Portuguese ? portuguese : english;
        }
    }
}
