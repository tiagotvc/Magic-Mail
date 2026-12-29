// Jogo mais dinâmico, sem mexer no motor:
//  - QueuedSwipe: o motor ignora o toque feito enquanto as peças caem ou estouram. Aqui o arrasto feito nesse intervalo
//    fica guardado e é executado no instante em que o tabuleiro libera, então não é preciso repetir o gesto.
//  - FallSpeed: as peças caem mais rápido (a curva de queda da cena começava devagar e demorava 1 s para acelerar).
// A jogada guardada passa pelo mesmo caminho do arrasto normal (Item.SwitchDirection), com as mesmas travas.
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public sealed class QueuedSwipe : MonoBehaviour
    {
        /// Liga e desliga a fila de jogada.
        public static bool Enabled = true;
        /// Quanto o dedo precisa andar para valer como arrasto, em fração da casa.
        public static float SwipeDistance = 0.3f;
        /// Por quanto tempo depois de soltar o dedo a jogada guardada ainda vale, em segundos.
        public static float KeepSeconds = 0.8f;

        static QueuedSwipe instance;
        Item item;
        Vector2 downAt, delta;
        bool held, decided;
        float releasedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (instance != null) return;
            var holder = new GameObject("Jogada guardada") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<QueuedSwipe>();
            InputHandler.OnDown += instance.Down;
            InputHandler.OnUp += instance.Up;
        }

        void OnDestroy()
        {
            InputHandler.OnDown -= Down;
            InputHandler.OnUp -= Up;
        }

        static bool Busy(LevelManager level) => level.DragBlocked || level.findMatchesStarted;

        void Clear() { item = null; held = decided = false; }

        void Down(Vector2 pos)
        {
            Clear();
            var level = LevelManager.THIS;
            if (!Enabled || level == null || level.gameStatus != GameState.Playing) return;
            // Só guarda o toque que o motor vai ignorar (tabuleiro ocupado). Com reforço de toque armado, nada de fila.
            if (!Busy(level) || level.activatedBoost != null) return;
            var hit = Physics2D.OverlapPoint(pos, 1 << LayerMask.NameToLayer("Item"));
            item = hit != null ? hit.GetComponent<Item>() : null;
            if (item == null) return;
            downAt = pos;
            held = true;
        }

        void Up(Vector2 pos)
        {
            if (item == null) return;
            held = false;
            releasedAt = Time.unscaledTime;
            if (!decided) Clear();       // soltou sem arrastar: era só um toque
        }

        void Update()
        {
            if (item == null) return;
            var level = LevelManager.THIS;
            if (level == null || level.gameStatus != GameState.Playing || level.field == null || !Enabled) { Clear(); return; }
            if (held && !decided)
            {
                var cam = Camera.main;
                if (cam == null) { Clear(); return; }
                // mesmo sinal do motor: de onde o dedo estava para onde foi (InputHandler.GetMouseDelta)
                var moved = downAt - (Vector2)cam.ScreenToWorldPoint(Input.mousePosition);
                if (moved.magnitude >= SwipeDistance * level.field.squareWidth) { delta = moved; decided = true; }
            }
            if (!decided) return;
            if (!held && Time.unscaledTime - releasedAt > KeepSeconds) { Clear(); return; }
            if (Busy(level)) return;

            var piece = item;
            Clear();
            if (piece == null || !piece.isActiveAndEnabled || piece.square == null || piece.falling || piece.destroying) return;
            if (!piece.square.GetSubSquare().CanGoOut()) return;
            (Item.usedItem, Item.usedItemSecond) = piece.SwitchDirection(delta);
        }
    }

    public static class FallSpeed
    {
        /// Velocidade da peça no começo da queda e a máxima, e em quantos segundos ela chega na máxima.
        /// (A cena tinha 1 no começo e 9,8 depois de 1 s.)
        public static float Start = 3f, Max = 8.5f, RampSeconds = 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            LevelManager.OnLevelLoaded -= Apply;
            LevelManager.OnLevelLoaded += Apply;
            Apply();
        }

        public static void Apply()
        {
            var level = LevelManager.THIS;
            if (level == null) return;
            // Depois do último ponto a curva mantém a velocidade máxima.
            level.fallingCurve = AnimationCurve.EaseInOut(0f, Start, Mathf.Max(0.01f, RampSeconds), Max);      // acelera macio, sem tranco
        }
    }
}
