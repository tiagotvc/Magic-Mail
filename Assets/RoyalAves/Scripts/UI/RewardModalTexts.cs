// Textos PT/EN da modal de recompensa (Reward) no visual das modais do jogo.
// O motor continua escrevendo a frase dele num texto escondido ("source"); aqui ela é lida para saber o prêmio.
using RoyalAves.Meta;
using TMPro;
using UnityEngine;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Textos da modal de recompensa")]
    public sealed class RewardModalTexts : MonoBehaviour
    {
        [Tooltip("Texto escondido em que o motor escreve a frase do prêmio.")]
        [SerializeField] private TMP_Text source;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private TMP_Text okLabel;

        void LateUpdate()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            Set(title, pt ? "Parabéns!" : "Well done!");
            Set(okLabel, pt ? "OBRIGADO!" : "THANKS!");

            var engine = source != null ? source.text.ToLowerInvariant() : "";
            if (engine.Contains("life")) Set(message, pt ? "Você ganhou vida!" : "You got a life!");
            else if (engine.Contains("coin")) Set(message, pt ? "Você ganhou moedas!" : "You got coins!");
            else Set(message, pt ? "Você ganhou um poder!" : "You got a power-up!");
        }

        static void Set(TMP_Text text, string value)
        {
            if (text != null && text.text != value) text.text = value;
        }
    }
}
