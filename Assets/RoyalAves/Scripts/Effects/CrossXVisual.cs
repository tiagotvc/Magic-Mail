// Cross-X no tabuleiro: monta a peça em camadas (base, mísseis, engrenagem), gira a engrenagem o tempo todo e, a cada
// "turnEvery" segundos, gira os mísseis 45° trocando o modo (cruz ↔ X). Também liga o brilho e a eletricidade
// (PowerUpVfxPlayer.PlayCrossXIdle). O modo em que a peça está quando é usada decide o que ela limpa.
// As camadas vêm de Resources/Boosters/CrossX (base, rockets, gear), todas no mesmo quadro e na mesma escala.
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class CrossXVisual : MonoBehaviour
    {
        const float PixelsPerUnit = 250f;      // igual ao do ícone composto (capsule-horizontal.png)

        static Sprite baseSprite, rocketsSprite, gearSprite;
        static bool artLoaded;

        Item item;
        SpriteRenderer main, rockets, gear;
        Sprite icon;                           // o ícone composto do prefab (usado onde a peça aparece inteira, parada)
        PowerUpVfxPlayer.IdleGlow glow;
        int step;                              // passos de 45° já dados; par = mísseis em X (como na arte), ímpar = em cruz
        float sinceTurn, turnAge = -1f, gearAngle;

        /// true = a peça está no modo X (limpa as duas diagonais); false = modo cruz (limpa a linha e a coluna).
        public bool Diagonal => step % 2 == 0;

        static Sprite Load(string name)
        {
            var texture = Resources.Load<Texture2D>("Boosters/CrossX/" + name);
            if (texture == null) return null;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), PixelsPerUnit * texture.width / 432f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static bool EnsureArt()
        {
            if (!artLoaded || baseSprite == null || rocketsSprite == null || gearSprite == null)
            {
                baseSprite = Load("base"); rocketsSprite = Load("rockets"); gearSprite = Load("gear");
                artLoaded = true;
            }
            return baseSprite != null && rocketsSprite != null && gearSprite != null;
        }

        /// As três camadas da arte (para quem monta a peça fora do jogo, como a janela de preview). false = arte ausente.
        public static bool TryGetArt(out Sprite body, out Sprite missiles, out Sprite cog)
        {
            var ready = EnsureArt();
            body = baseSprite; missiles = rocketsSprite; cog = gearSprite;
            return ready;
        }

        /// Liga o visual em camadas numa peça recém-criada (ou reaproveitada). Sem a arte, a peça fica com o ícone parado.
        public static void Attach(Item item)
        {
            if (item == null || !EnsureArt()) return;
            var visual = item.GetComponent<CrossXVisual>();
            if (visual == null) visual = item.gameObject.AddComponent<CrossXVisual>();
            visual.Begin(item);
        }

        public static CrossXVisual Of(Item item) => item != null ? item.GetComponent<CrossXVisual>() : null;

        /// O desenho inteiro da peça (para quem mostra uma cópia dela, como a carga do seeker).
        public static Sprite IconOf(Item item)
        {
            var visual = Of(item);
            if (visual != null && visual.icon != null) return visual.icon;
            var renderer = item != null ? item.GetSpriteRenderer() : null;
            return renderer != null ? renderer.sprite : null;
        }

        /// O modo atual da peça; sem o visual (arte ausente), o tipo decide: horizontal = cruz, vertical = X.
        public static bool IsDiagonal(Item item)
        {
            var visual = Of(item);
            if (visual != null && visual.main != null) return visual.Diagonal;
            return true;      // sem o visual, vale o modo X (o da arte parada)
        }

        void Begin(Item owner)
        {
            item = owner;
            main = item.GetSpriteRenderer();
            if (main == null) return;
            if (icon == null) icon = main.sprite;
            main.sprite = baseSprite;
            if (rockets == null) rockets = Layer("Cross-X mísseis", rocketsSprite);
            if (gear == null) gear = Layer("Cross-X engrenagem", gearSprite);
            // começa no modo X, como na arte; depois alterna sozinho
            step = 0;
            sinceTurn = 0f; turnAge = -1f;
            Pose();
            Sync();
        }

        SpriteRenderer Layer(string label, Sprite sprite)
        {
            var go = new GameObject(label);
            go.transform.SetParent(main.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            return sr;
        }

        void Pose()
        {
            var s = PowerUpVfx.CrossX;
            var angle = step * 45f;
            if (turnAge >= 0f)
            {
                var u = Mathf.Clamp01(turnAge / Mathf.Max(0.05f, s.turnSeconds));
                var eased = u * u * (3f - 2f * u);
                // um pouco além e volta, como um mecanismo engatando
                angle = (step - 1) * 45f + 45f * (eased + 0.12f * Mathf.Sin(Mathf.PI * u) * (1f - u));
            }
            if (rockets != null)
            {
                rockets.transform.localRotation = Quaternion.Euler(0f, 0f, -angle);
                var scale = s.RocketScale(angle);          // em cruz as pontas apontam para os lados da casa: encolhe para caber
                rockets.transform.localScale = new Vector3(scale, scale, 1f);
            }
            if (gear != null) gear.transform.localRotation = Quaternion.Euler(0f, 0f, gearAngle);
        }

        // As camadas acompanham o desenho principal: mesma camada, ordem logo acima, mesma cor, máscara e visibilidade.
        void Sync()
        {
            if (main == null) return;
            Follow(rockets, 1); Follow(gear, 2);
        }

        void Follow(SpriteRenderer layer, int order)
        {
            if (layer == null) return;
            layer.enabled = main.enabled;
            layer.sortingLayerID = main.sortingLayerID;
            layer.sortingOrder = main.sortingOrder + order;
            layer.color = main.color;
            layer.maskInteraction = main.maskInteraction;
            layer.sharedMaterial = main.sharedMaterial;
        }

        void LateUpdate()
        {
            if (item == null || main == null) return;
            var s = PowerUpVfx.CrossX;
            gearAngle -= s.gearSpin * Time.deltaTime;
            var resting = !item.destroying && main.enabled;
            if (resting)
            {
                if (turnAge >= 0f)
                {
                    turnAge += Time.deltaTime;
                    if (turnAge >= s.turnSeconds) turnAge = -1f;
                }
                else
                {
                    sinceTurn += Time.deltaTime;
                    if (sinceTurn >= s.turnEvery) { sinceTurn = 0f; step++; turnAge = 0f; }     // o modo troca no começo do giro
                }
            }
            Pose();
            Sync();

            var show = resting && PowerUpVfx.IsAvailable;
            if (show && (glow == null || !glow.Alive)) glow = PowerUpVfx.PlayCrossXIdle(main.transform, rockets != null ? rockets.transform : null);
            else if (!show) StopGlow();
        }

        void StopGlow()
        {
            if (glow != null) glow.Stop();
            glow = null;
        }

        void OnDisable() => StopGlow();
    }
}
