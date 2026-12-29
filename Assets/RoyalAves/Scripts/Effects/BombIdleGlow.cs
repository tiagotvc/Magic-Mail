// Liga e desliga a energia em volta da bomba (PowerUpVfxPlayer.PlayBombIdle) conforme o estado dela: acesa enquanto
// está parada no tabuleiro; apagada quando é usada ou destruída. Só visual: não decide nada do jogo.
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class BombIdleGlow : MonoBehaviour
    {
        ItemPackage bomb;
        SpriteRenderer view;
        PowerUpVfxPlayer.IdleGlow glow;

        public static void Attach(ItemPackage bomb)
        {
            if (bomb == null) return;
            var component = bomb.GetComponent<BombIdleGlow>();
            if (component == null) component = bomb.gameObject.AddComponent<BombIdleGlow>();
            component.bomb = bomb;
            if (TntBox.Barrel) { TntFuseFlame.Attach(bomb); TntBarrelShake.Attach(bomb); return; }      // barril: faíscas no pavio, sem os raios do vidro
            CosmicOrbLightning.AttachBomb(bomb.GetSpriteRenderer());      // raios avermelhados de energia no vidro da cápsula
        }

        void LateUpdate()
        {
            if (bomb == null) return;
            var show = !bomb.destroying && !bomb.IsAppearing && PowerUpVfx.IsAvailable;
            if (show)
            {
                if (glow != null && glow.Alive) return;
                if (view == null) view = bomb.GetSpriteRenderer();
                glow = view != null ? PowerUpVfx.PlayBombIdle(view.transform) : null;
            }
            else Stop();
        }

        void Stop()
        {
            if (glow != null) glow.Stop();
            glow = null;
        }

        void OnDisable() => Stop();
    }
}
