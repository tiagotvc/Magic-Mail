// Põe num ícone de UI a arte atual de um modificador que o jogo gera em tempo de execução (foguete de fogos
// e poção de cor). Roda também com o editor parado, para a tela aparecer certa na cena.
using RoyalAves.Effects;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("Royal Aves/Ícone atual do modificador")]
    public sealed class LiveBoosterIcon : MonoBehaviour
    {
        public enum Booster { FireworkRocket, ColorPotion, LineCleaner }

        [SerializeField] private Booster booster;
        [Tooltip("Fração do quadro que a bola do orbe cósmico ocupa (a bola encheria o quadro inteiro; a poção era mais estreita). " +
                 "Encolhe só a arte, dentro do sprite: o transform e os filhos (o ∞) ficam como autorados.")]
        [SerializeField, Range(0.3f, 1f)] private float orbFill = 0.74f;

        void OnEnable()
        {
            var sprite = Art();
            if (sprite != null) GetComponent<Image>().sprite = sprite;
        }

        Sprite Art()
        {
            if (booster == Booster.FireworkRocket) return FireworkRocket.HasArt ? FireworkRocket.RestSprite : null;
            if (booster == Booster.ColorPotion) return CosmicOrb.Active ? CosmicOrb.IconFilled(orbFill) : ColorPotion.HasArt ? ColorPotion.RestSprite : null;      // color bomb: o orbe cósmico, ou a poção antiga
            return LineV2Entry.TryGetArt(out var frames, out _) ? frames[0] : null;
        }
    }
}
