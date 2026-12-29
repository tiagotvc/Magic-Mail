// Light Ball V2 (esfera roxa com cinturão dourado e gemas; 48 quadros de giro no eixo Y em
// Royal Postman Art/Boosters/ColorBomb/V2, ligados em ItemMulticolor.SpinFrames):
//  - usada: acelera até girar muito rápido, com motion blur (cópias dos quadros que acabaram de passar, por cima, cada vez
//    mais fracas), luz interna (o próprio quadro desenhado de novo em modo aditivo, pulsando) e estica um pouco na altura.
//  - a chegada no tabuleiro (uma volta, passa um pouco e volta) é do PowerUpArrivalMotion (PresenceSettings.ballOvershoot).
// Só visual: não decide nada do jogo. Os valores ficam em PowerUpVfxPlayer > Light Ball V2 (giro).
using System;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class LightBallSpinSettings
        {
            [Header("Giro quando usada")]
            [Tooltip("Velocidade máxima, em voltas por segundo.")]
            [Min(0.5f)] public float turnsPerSecond = 2.5f;
            [Tooltip("Tempo para chegar na velocidade máxima.")]
            [Min(0.02f)] public float spinUpSeconds = 0.22f;
            [Header("Motion blur")]
            [Tooltip("Cópias dos quadros que acabaram de passar, desenhadas por cima (0 = sem borrão).")]
            [Range(0, 12)] public int blurCopies = 0;
            [Tooltip("Quanto do giro de um quadro de tela o borrão cobre (1 = tudo o que girou desde o quadro anterior).")]
            [Range(0f, 3f)] public float blurSpread = 1.3f;
            [Tooltip("Borrão mínimo, em voltas, mesmo quando o aparelho roda a muitos quadros por segundo.")]
            [Range(0f, 0.3f)] public float blurMinTurns = 0.09f;
            [Tooltip("Força das cópias do borrão (a mais recente; as outras vão ficando mais fracas).")]
            [Range(0f, 1f)] public float blurAlpha = 0.7f;
            [Header("Luz interna")]
            [Tooltip("O próprio desenho acende por dentro (cópia aditiva do quadro).")]
            [Range(0f, 1.5f)] public float innerLight = 0.75f;
            public Color innerColor = new Color(1f, 0.8f, 0.55f);
            [Tooltip("Tempo para a luz interna chegar no máximo.")]
            [Min(0.02f)] public float innerRiseSeconds = 0.3f;
            [Tooltip("Quanto a luz interna pulsa (0 = constante).")]
            [Range(0f, 1f)] public float innerPulse = 0.35f;
            [Min(0f)] public float innerPulseHz = 7f;
            [Header("Deformação na altura")]
            [Tooltip("Quanto a bola estica para cima enquanto gira (0,08 = 8%).")]
            [Range(0f, 0.3f)] public float stretch = 0.03f;
            [Tooltip("Quanto ela afina na largura ao esticar (fração do esticão).")]
            [Range(0f, 1f)] public float thinning = 0.5f;
            [Tooltip("Tremida do esticão enquanto gira.")]
            [Range(0f, 0.1f)] public float wobble = 0.025f;
            [Min(0f)] public float wobbleHz = 11f;
            [Tooltip("Achatada rápida no instante em que é tocada, antes de esticar.")]
            [Range(0f, 0.3f)] public float kickSquash = 0.1f;
            [Min(0.02f)] public float kickSeconds = 0.09f;
        }

        [Header("Light Ball V2 (giro)")]
        public LightBallSpinSettings lightBallSpin = new LightBallSpinSettings();

        /// Material aditivo próprio da textura (o mesmo que os efeitos usam).
        public Material AdditiveFor(Texture texture) => additive != null ? MaterialFor(texture) : null;
    }

    public sealed class LightBallSpin : MonoBehaviour
    {
        static PowerUpVfxPlayer.LightBallSpinSettings fallback;

        public static PowerUpVfxPlayer.LightBallSpinSettings Settings =>
            PowerUpVfx.IsAvailable ? PowerUpVfx.Player.lightBallSpin : fallback ?? (fallback = new PowerUpVfxPlayer.LightBallSpinSettings());

        /// Ligado pela união de duas light balls (LightBallDuo) enquanto elas orbitam: a bola fica com o desenho
        /// parado e nítido, sem os quadros de giro borrados, sem cópias de borrão, sem luz interna e sem esticão,
        /// para dar para ver as duas girando uma em volta da outra.
        public static bool Sharp;

        /// Voltas por segundo "age" segundos depois de tocada (acelera até o máximo).
        public static float Speed(float age)
        {
            var s = Settings;
            var k = Mathf.Clamp01(age / s.spinUpSeconds);
            return s.turnsPerSecond * Mathf.Lerp(0.3f, 1f, k * k * (3f - 2f * k));
        }

        /// Escala (x, y) da bola girando: achata no toque, depois estica na altura com uma tremida.
        public static Vector2 Pose(float age)
        {
            if (Sharp) return Vector2.one;
            var s = Settings;
            if (age < s.kickSeconds)
            {
                var squeeze = Mathf.Sin(Mathf.Clamp01(age / s.kickSeconds) * Mathf.PI) * s.kickSquash;
                return new Vector2(1f + 0.7f * squeeze, 1f - squeeze);
            }
            var rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - s.kickSeconds) / 0.14f));
            var tall = rise * (s.stretch + s.wobble * Mathf.Sin((age - s.kickSeconds) * s.wobbleHz * Mathf.PI * 2f));
            return new Vector2(1f - s.thinning * tall, 1f + tall);
        }

        public static Sprite Frame(Sprite[] frames, float phase) =>
            frames[Mathf.FloorToInt(Mathf.Repeat(phase, 1f) * frames.Length) % frames.Length];

        SpriteRenderer view, glow;
        Sprite rest;      // o desenho parado, guardado antes do primeiro quadro de giro
        SpriteRenderer[] copies = new SpriteRenderer[0];
        bool shown;

        /// O componente de giro do desenho (criado na primeira vez).
        public static LightBallSpin Get(SpriteRenderer view)
        {
            if (view == null) return null;
            var spin = view.GetComponent<LightBallSpin>();
            if (spin == null) spin = view.gameObject.AddComponent<LightBallSpin>();
            spin.view = view;
            if (!spin.shown) spin.rest = view.sprite;
            return spin;
        }

        // Mesma camada e ordem do desenho, um tiquinho mais perto da câmera: fica por cima dele e de nada mais
        // (na órbita da dupla as ordens das duas bolas são vizinhas, então ordem +1 empataria com a outra bola).
        SpriteRenderer Child(string name, int depth)
        {
            var go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.0004f * depth);
            return go.AddComponent<SpriteRenderer>();
        }

        static void Discard(Component component)
        {
            if (component == null) return;
            if (Application.isPlaying) Destroy(component.gameObject); else DestroyImmediate(component.gameObject);
        }

        /// Um passo do giro: mostra o quadro de "phase" no desenho e acerta o borrão e a luz interna.
        /// speed: voltas por segundo agora; age: tempo desde o toque; dt: tempo desde o passo anterior.
        /// additive / normal: materiais vindos de fora (a janela de preview); sem eles, os do jogo.
        public void Step(Sprite[] frames, float phase, float speed, float age, float dt, Func<Texture, Material> additive = null, Func<Sprite, Material> normal = null)
        {
            if (view == null || frames == null || frames.Length == 0) return;
            if (Sharp)
            {
                var twisting = LightBallDuo.TwistNow;      // na dupla: a torção de meia volta, nítida
                if (twisting != null) view.sprite = twisting; else if (rest != null) view.sprite = rest;
                if (shown) Hide();
                return;
            }
            var s = Settings;
            view.sprite = Frame(frames, phase);

            if (copies.Length != s.blurCopies)
            {
                foreach (var copy in copies) Discard(copy);
                copies = new SpriteRenderer[s.blurCopies];
                for (var i = 0; i < copies.Length; i++) copies[i] = Child("Light Ball (borrão " + (i + 1) + ")", copies.Length - i);
            }
            var spread = Mathf.Clamp(Mathf.Max(s.blurMinTurns, speed * dt * s.blurSpread), 0f, 0.5f);
            var fast = Mathf.Clamp01(speed / Mathf.Max(0.01f, s.turnsPerSecond));
            for (var i = 0; i < copies.Length; i++)
            {
                var k = (i + 1f) / copies.Length;
                copies[i].sprite = Frame(frames, phase - spread * k);
                if (normal != null) copies[i].sharedMaterial = normal(copies[i].sprite);
                copies[i].color = new Color(1f, 1f, 1f, s.blurAlpha * fast * (1f - 0.75f * k));
                copies[i].enabled = true;
            }

            if (glow == null) glow = Child("Light Ball (luz interna)", 14);
            var material = additive != null ? additive(view.sprite.texture) : PowerUpVfx.IsAvailable ? PowerUpVfx.Player.AdditiveFor(view.sprite.texture) : null;
            var light = s.innerLight * Mathf.Clamp01(age / s.innerRiseSeconds) * (1f - s.innerPulse * (0.5f + 0.5f * Mathf.Sin(age * s.innerPulseHz * Mathf.PI * 2f)));
            glow.enabled = material != null && light > 0.001f;
            if (glow.enabled)
            {
                glow.sharedMaterial = material;
                glow.sprite = view.sprite;
                glow.color = new Color(s.innerColor.r, s.innerColor.g, s.innerColor.b, Mathf.Clamp01(light));
            }
            shown = true;
            Sync();
        }

        /// Esconde o borrão e a luz (a bola parou).
        public void Hide()
        {
            shown = false;
            // sem desenho: se algo religar todos os SpriteRenderers da peça, as cópias não aparecem paradas por cima dela
            foreach (var copy in copies) if (copy != null) { copy.enabled = false; copy.sprite = null; }
            if (glow != null) { glow.enabled = false; glow.sprite = null; }
        }

        // as cópias ficam logo acima do desenho, na mesma camada, mesmo quando a ordem dele muda (órbita da dupla)
        void Sync()
        {
            if (view == null) return;
            for (var i = 0; i < copies.Length; i++)
            {
                copies[i].sortingLayerID = view.sortingLayerID;
                copies[i].sortingOrder = view.sortingOrder;
                copies[i].flipX = view.flipX;
            }
            if (glow != null) { glow.sortingLayerID = view.sortingLayerID; glow.sortingOrder = view.sortingOrder; }
        }

        void LateUpdate()
        {
            if (!shown) return;
            if (view == null || !view.enabled) { Hide(); return; }
            Sync();
        }

        void OnDisable() => Hide();
    }
}
