// Relógio das vidas. No motor quem conta o tempo da próxima vida (e soma as vidas ganhas com o jogo fechado) é o
// LIFESAddCounter, que mora no HUD antigo do mapa e no HUD antigo do lobby; os dois ficam desligados nas telas novas,
// então o tempo nunca andava ("Próxima vida em 00:00") e as vidas não voltavam sozinhas. Este relógio faz a mesma conta
// sem depender de tela: roda o tempo todo e só fica parado se algum LIFESAddCounter estiver ligado (para não contar
// duas vezes).
using System;
using System.Globalization;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI;
using SweetSugar.Scripts.System;
using UnityEngine;

namespace RoyalAves.Meta
{
    public sealed class LifeClock : MonoBehaviour
    {
        /// false = volta a depender só do contador do motor.
        public static bool Enabled = true;

        static LifeClock instance;
        bool caughtUp;
        float lookAgain;
        bool engineCounting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (instance != null) return;
            var holder = new GameObject("Relógio das vidas") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<LifeClock>();
        }

        /// Segundos para ganhar uma vida (o mesmo ajuste do motor no InitScript).
        static float Period(InitScript game) =>
            Mathf.Max(1f, game.TotalTimeForRestLifeHours * 3600f + game.TotalTimeForRestLifeMin * 60f + game.TotalTimeForRestLifeSec);

        static bool ClockReady => ServerTime.THIS == null || ServerTime.THIS.dateReceived || ServerTime.THIS.noConnection;
        static DateTime Now => ServerTime.THIS != null && ServerTime.THIS.dateReceived ? ServerTime.THIS.serverTime : DateTime.UtcNow;

        void Update()
        {
            var game = InitScript.Instance;
            if (!Enabled || game == null) return;
            lookAgain -= Time.unscaledDeltaTime;
            if (lookAgain <= 0f)
            {
                lookAgain = 0.5f;
                engineCounting = false;
                foreach (var counter in FindObjectsByType<LIFESAddCounter>())
                    if (counter.isActiveAndEnabled) { engineCounting = true; break; }
            }
            if (engineCounting) { caughtUp = false; return; }      // o contador do motor está na tela e conta sozinho

            var period = Period(game);
            var cap = game.CapOfLife;
            if (!caughtUp)
            {
                if (!ClockReady) return;
                caughtUp = true;
                CatchUp(game, period, cap);
            }
            if (InitScript.lifes >= cap) { InitScript.RestLifeTimer = period; return; }      // cheio: a próxima perda começa do tempo inteiro

            if (InitScript.RestLifeTimer <= 0f || InitScript.RestLifeTimer > period) InitScript.RestLifeTimer = period;
            InitScript.RestLifeTimer -= Time.unscaledDeltaTime;
            if (InitScript.RestLifeTimer <= 0f)
            {
                game.AddLife(1);
                InitScript.RestLifeTimer += period;
            }
        }

        // Tempo que passou com o jogo fechado ou em segundo plano: soma as vidas ganhas nesse tempo.
        static void CatchUp(InitScript game, float period, int cap)
        {
            var saved = PlayerPrefs.GetString("DateOfExit", "");
            var rest = Mathf.Clamp(PlayerPrefs.GetFloat("RestLifeTimer", period), 0f, period);
            if (InitScript.lifes >= cap || string.IsNullOrEmpty(saved) || !TryParse(saved, out var exit))
            {
                InitScript.RestLifeTimer = rest > 0f ? rest : period;
                return;
            }
            var passed = Mathf.Max(0f, (float)(Now - exit).TotalSeconds);
            if (passed >= rest + period * (cap - InitScript.lifes - 1))
            {
                game.RestoreLifes();
                InitScript.RestLifeTimer = period;
                return;
            }
            if (passed < rest) { InitScript.RestLifeTimer = rest - passed; return; }
            passed -= rest;
            var gained = 1 + Mathf.FloorToInt(passed / period);
            game.AddLife(gained);
            InitScript.RestLifeTimer = period - (passed - (gained - 1) * period);
        }

        static bool TryParse(string text, out DateTime value) =>
            DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out value)
            || DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out value);

        void OnApplicationPause(bool paused)
        {
            if (!paused) caughtUp = false;      // voltou do segundo plano: soma o tempo que ficou fora
        }
    }
}
