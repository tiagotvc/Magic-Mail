// Título da modal de vitória com o número da fase: "Fase 19 concluída!" / "Level 19 complete!".
// Substitui o selo redondo com o número solto, que não dizia o que era.
using RoyalAves.Meta;
using SweetSugar.Scripts.Core;
using TMPro;
using UnityEngine;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Título de fase concluída")]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LevelCompleteTitle : MonoBehaviour
    {
        [Tooltip("Texto em português; {0} é o número da fase.")]
        [SerializeField] private string portuguese = "Fase {0} concluída!";
        [Tooltip("Texto em qualquer outro idioma; {0} é o número da fase.")]
        [SerializeField] private string english = "Level {0} complete!";

        TMP_Text label;
        string shown;

        void OnEnable() { shown = null; Refresh(); }

        void Update() { Refresh(); }

        void Refresh()
        {
            var level = LevelManager.THIS != null ? LevelManager.THIS.currentLevel : 1;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var text = string.Format(pt ? portuguese : english, level);
            if (text == shown) return;
            shown = text;
            if (label == null) label = GetComponent<TMP_Text>();
            label.text = text;
        }
    }
}
