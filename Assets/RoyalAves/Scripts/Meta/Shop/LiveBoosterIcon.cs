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

        void OnEnable()
        {
            var sprite = Art();
            if (sprite != null) GetComponent<Image>().sprite = sprite;
        }

        Sprite Art()
        {
            if (booster == Booster.FireworkRocket) return FireworkRocket.HasArt ? FireworkRocket.RestSprite : null;
            if (booster == Booster.ColorPotion) return ColorPotion.HasArt ? ColorPotion.RestSprite : null;
            return LineV2Entry.TryGetArt(out var frames, out _) ? frames[0] : null;
        }
    }
}
