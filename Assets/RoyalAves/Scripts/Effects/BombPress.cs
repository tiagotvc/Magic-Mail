// O clique da bomba, como o de uma granada de mão: durante a ativação, o desenho da bomba é trocado por duas camadas
// (corpo e tampa, cortadas da mesma arte, em Resources/Boosters/Bomba); a tampa afunda num estalo e em seguida salta
// fora girando, como a alavanca da granada quando solta. Ao terminar (End), volta o desenho inteiro.
// Sem as camadas, Begin devolve null e a bomba só não mostra a tampa descendo.
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class BombPress
    {
        /// Desligado: a bomba TNT não tem tampa (as camadas de Resources/Boosters/Bomba foram cortadas do barril antigo).
        public static bool Enabled = false;

        const float Drop = 0.055f;             // quanto a tampa desce, em relação à altura do desenho

        static Texture2D bodyTexture, capTexture;
        static Sprite bodySprite, capSprite, builtFor;
        static bool loaded;

        SpriteRenderer main, cap;
        Sprite icon;
        Material material;
        float height;

        /// materialFor: só para quem desenha com um material por textura (a janela de preview); no jogo fica null.
        public static BombPress Begin(SpriteRenderer main, System.Func<Sprite, Material> materialFor = null)
        {
            if (!Enabled || main == null || main.sprite == null) return null;
            if (!loaded)
            {
                bodyTexture = Resources.Load<Texture2D>("Boosters/Bomba/body");
                capTexture = Resources.Load<Texture2D>("Boosters/Bomba/cap");
                loaded = true;
            }
            if (bodyTexture == null || capTexture == null) return null;
            var icon = main.sprite;
            if (builtFor != icon || bodySprite == null || capSprite == null)
            {
                // mesmo quadro, mesmo pivô e mesmo tamanho na tela que o desenho inteiro
                var pivot = new Vector2(icon.pivot.x / icon.rect.width, icon.pivot.y / icon.rect.height);
                var ppu = icon.pixelsPerUnit * bodyTexture.width / icon.rect.width;
                bodySprite = Sprite.Create(bodyTexture, new Rect(0, 0, bodyTexture.width, bodyTexture.height), pivot, ppu);
                capSprite = Sprite.Create(capTexture, new Rect(0, 0, capTexture.width, capTexture.height), pivot, ppu);
                bodySprite.hideFlags = capSprite.hideFlags = HideFlags.HideAndDontSave;
                builtFor = icon;
            }
            var press = new BombPress { main = main, icon = icon, height = icon.bounds.size.y };
            var go = new GameObject("Bomba (tampa)");
            go.layer = main.gameObject.layer;
            go.transform.SetParent(main.transform, false);
            press.cap = go.AddComponent<SpriteRenderer>();
            press.cap.sprite = capSprite;
            press.cap.sortingLayerID = main.sortingLayerID;
            press.cap.sortingOrder = main.sortingOrder + 1;
            press.material = main.sharedMaterial;
            press.cap.sharedMaterial = materialFor != null ? materialFor(capSprite) : main.sharedMaterial;
            if (materialFor != null) main.sharedMaterial = materialFor(bodySprite);
            press.cap.maskInteraction = main.maskInteraction;
            press.cap.color = main.color;
            main.sprite = bodySprite;
            return press;
        }

        const float PressPart = 0.3f;          // parte do tempo em que a tampa afunda; no resto ela salta fora

        /// amount: 0 = tampa no lugar; até PressPart ela afunda (o clique); de lá até 1 ela salta fora girando.
        public void Set(float amount)
        {
            if (cap == null || main == null) return;
            amount = Mathf.Clamp01(amount);
            if (amount <= PressPart)
            {
                var down = amount / PressPart;
                cap.transform.localPosition = new Vector3(0f, -Drop * height * (1f - (1f - down) * (1f - down)), 0f);
                cap.transform.localRotation = Quaternion.identity;
            }
            else
            {
                // salta para cima e para o lado, girando (o centro do giro é o meio da tampa, que fica no alto do desenho)
                var k = (amount - PressPart) / (1f - PressPart);
                var rise = 1f - (1f - k) * (1f - k);
                var turn = -420f * k;
                var pivotToCap = new Vector3(0f, 0.4f * height, 0f);                        // do pivô do desenho até a tampa
                var capAt = pivotToCap + new Vector3(0.34f * height * k, (-Drop + 0.62f * rise - 0.2f * k * k) * height, 0f);
                var rotation = Quaternion.Euler(0f, 0f, turn);
                cap.transform.localRotation = rotation;
                cap.transform.localPosition = capAt - rotation * pivotToCap;
            }
            cap.enabled = main.enabled;
            cap.sortingLayerID = main.sortingLayerID;
            cap.sortingOrder = main.sortingOrder + 1;
        }

        public void End()
        {
            if (cap != null) { if (Application.isPlaying) Object.Destroy(cap.gameObject); else Object.DestroyImmediate(cap.gameObject); }
            cap = null;
            if (main != null && icon != null) { main.sprite = icon; main.sharedMaterial = material; }
            main = null;
        }
    }
}
