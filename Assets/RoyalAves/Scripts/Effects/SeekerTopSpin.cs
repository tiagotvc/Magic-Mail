// Pião (o seeker novo, arte em Art/Specials/plane.png): o giro no próprio eixo.
// O desenho do pião fica sempre parado; por cima da cúpula entra uma camada só com a cúpula e as estrelas já giradas
// (Resources/Boosters/SeekerV2). São três jogos de quadros, feitos a partir da própria arte do pião:
//   spin_00..35  estrelas nítidas, uma volta inteira em passos de 10 graus (giro lento)
//   mid_00..11   estrelas borradas pelo movimento (giro médio)
//   fast_00..05  estrelas viram faixas (giro rápido)
// Qual jogo aparece depende da velocidade do giro naquele instante, então acelerar passa de nítido a faixas e frear
// faz o caminho de volta. Parado, a camada some e fica só a arte original.
//  - chegada no tabuleiro: entra girando e freia até parar (PlayEntry)
//  - parado: um giro curto de tempos em tempos (PlayBurst, chamado pelo SeekerIdleSpin)
//  - usado: acelera e segue girando o voo inteiro (detecta sozinho pelo MarmaladeFly)
// Só visual: não decide nada do jogo.
using System;
using System.Collections.Generic;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class TopSettings
        {
            [Header("Chegada no tabuleiro")]
            [Tooltip("Tempo do giro de chegada: entra girando e freia até parar.")]
            [Min(0.1f)] public float entrySeconds = 1.1f;
            [Tooltip("Voltas inteiras dadas na chegada (mais voltas = entra mais rápido).")]
            [Min(1)] public int entryTurns = 2;
            [Header("Ativação e voo")]
            [Tooltip("Velocidade do giro durante o voo, em voltas por segundo.")]
            [Min(0.5f)] public float flightTurnsPerSecond = 12f;
            [Tooltip("Tempo para sair de parado até a velocidade do voo.")]
            [Min(0.02f)] public float spinUpSeconds = 0.15f;
            [Tooltip("Quanto tempo fica girando no lugar antes de decolar (o seeker antigo espera 0,35 s).")]
            [Min(0f)] public float windUpSeconds = 0.12f;
            [Header("Borrão conforme a velocidade (voltas por segundo)")]
            [Tooltip("A partir desta velocidade as estrelas aparecem borradas.")]
            [Min(0.1f)] public float blurFrom = 1f;
            [Tooltip("A partir desta velocidade as estrelas viram faixas.")]
            [Min(0.2f)] public float streaksFrom = 2.2f;
            [Header("Voo até o alvo")]
            [Tooltip("Velocidade do voo, em unidades do mundo por segundo (o seeker antigo usa 5).")]
            [Min(1f)] public float flySpeed = 20f;
            [Tooltip("Tempo mínimo e máximo do voo, em segundos (alvo colado não é instantâneo, alvo longe não demora).")]
            public Vector2 flySeconds = new Vector2(0.2f, 0.48f);
            [Tooltip("Altura do arco do voo, como fração da distância até o alvo.")]
            [Range(0f, 0.6f)] public float flyArc = 0.22f;
            [Tooltip("Andamento do voo: fração do caminho (vertical) ao longo do tempo (horizontal). Padrão: já sai andando e acelera até bater no alvo.")]
            public AnimationCurve flyCurve = new AnimationCurve(new Keyframe(0f, 0f, 0.45f, 0.45f), new Keyframe(1f, 1f, 1.6f, 1.6f));
            [Header("Borrão de movimento no voo (vultos atrás do pião)")]
            [Tooltip("Quantos vultos do pião ficam para trás no voo (0 = nenhum).")]
            [Range(0, 8)] public int ghosts = 6;
            [Tooltip("Intervalo entre um vulto e o seguinte, em segundos (maior = borrão mais comprido).")]
            [Min(0.002f)] public float ghostSpacing = 0.014f;
            [Range(0f, 1f)] public float ghostAlpha = 0.5f;
        }

        [Header("Pião (seeker novo)")]
        public TopSettings top = new TopSettings();
    }

    public sealed class SeekerTopSpin : MonoBehaviour
    {
        const string LayerName = "Pião giro";
        // A camada é um recorte de 316x212 px do quadro de 432 px da arte do pião, começando em (78, 84); o pivô é o
        // centro do quadro, e a escala é a mesma da arte (128 px por unidade). Assim ela cai exatamente sobre a cúpula.
        static readonly Vector2 Pivot = new Vector2((216f - 78f) / 316f, (84f + 212f - 216f) / 212f);
        const float PixelsPerUnit = 128f;

        static Sprite[] slow, mid, fast;
        static bool loaded;
        static PowerUpVfxPlayer.TopSettings fallback;

        enum Mode { Rest, Entry, Burst, Flight }

        SpriteRenderer main, layer;
        MarmaladeFly fly;
        Func<Sprite, Material> materialFor;
        Func<float> clock;
        Mode mode;
        float startedAt, seconds, turns, phase, speed, lastTick;
        bool forcedFlight;
        SpriteRenderer[] ghosts;                                     // vultos do voo (soltos na cena, ficam para trás)
        readonly List<Vector4> path = new List<Vector4>();           // por onde passou: posição + instante

        static Sprite[] LoadSet(string prefix, int count)
        {
            var set = new Sprite[count];
            for (var i = 0; i < count; i++)
            {
                var texture = Resources.Load<Texture2D>("Boosters/SeekerV2/" + prefix + "_" + i.ToString("00"));
                if (texture == null) return null;
                texture.wrapMode = TextureWrapMode.Clamp;
                set[i] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Pivot, PixelsPerUnit);
                set[i].hideFlags = HideFlags.HideAndDontSave;
            }
            return set;
        }

        /// false = os quadros do giro não estão no projeto (aí o seeker se comporta como antes).
        public static bool HasArt
        {
            get
            {
                if (!loaded || slow == null || slow[0] == null)
                {
                    slow = LoadSet("spin", 36); mid = LoadSet("mid", 12); fast = LoadSet("fast", 6);
                    loaded = true;
                }
                return slow != null && mid != null && fast != null;
            }
        }

        static PowerUpVfxPlayer.TopSettings Settings =>
            PowerUpVfx.IsAvailable ? PowerUpVfx.Player.top : fallback ?? (fallback = new PowerUpVfxPlayer.TopSettings());

        /// Ajustes do pião (para o voo até o alvo, no MarmaladeFly).
        public static PowerUpVfxPlayer.TopSettings Tuning => Settings;

        /// O giro de um desenho de pião (cria na primeira vez). materialFor e clock: só para a janela de preview, que
        /// precisa de um material por textura e conta o próprio tempo (e chama Tick). No jogo ele anda sozinho.
        public static SeekerTopSpin Get(SpriteRenderer main, Func<Sprite, Material> materialFor = null, Func<float> clock = null)
        {
            if (main == null || !HasArt || SeekerHeli.HasArt) return null;
            var spin = main.GetComponent<SeekerTopSpin>();
            if (spin == null) spin = main.gameObject.AddComponent<SeekerTopSpin>();
            spin.main = main;
            if (materialFor != null) spin.materialFor = materialFor;
            if (clock != null) spin.clock = clock;
            return spin;
        }

        /// Liga o giro em todas as cópias do seeker de uma peça.
        public static void Attach(ItemMarmalade item)
        {
            if (item == null || item.marmalades == null) return;
            foreach (var copy in item.marmalades)
                if (copy != null) Get(copy.GetComponent<SpriteRenderer>());
        }

        public static bool On(Component owner) => owner != null && owner.GetComponent<SeekerTopSpin>() != null;

        float Now => clock != null ? clock() : Time.time;

        /// Chegada: entra girando rápido e freia até parar na pose da arte.
        public void PlayEntry()
        {
            var s = Settings;
            mode = Mode.Entry; startedAt = Now; seconds = s.entrySeconds; turns = Mathf.Max(1, s.entryTurns);
            Tick();
        }

        /// Giro curto com a peça parada: acelera, gira "turnCount" voltas e para de novo na pose da arte.
        public void PlayBurst(float duration, int turnCount)
        {
            if (mode == Mode.Flight || mode == Mode.Entry) return;
            mode = Mode.Burst; startedAt = Now; seconds = Mathf.Max(0.1f, duration); turns = Mathf.Max(1, turnCount);
            Tick();
        }

        /// Só para o preview: liga ou desliga o giro de voo (no jogo quem manda é o MarmaladeFly).
        public void SetFlight(bool flying)
        {
            forcedFlight = flying;
            Tick();
        }

        public bool IsSpinning => mode != Mode.Rest;

        public void Tick()
        {
            if (main == null) main = GetComponent<SpriteRenderer>();
            if (main == null || !HasArt) return;
            var s = Settings;
            var now = Now;
            if (fly == null) fly = GetComponent<MarmaladeFly>();
            var flying = forcedFlight || (fly != null && fly.IsFlying);
            if (flying && mode != Mode.Flight) { mode = Mode.Flight; lastTick = now; phase -= Mathf.Floor(phase); }
            else if (!flying && mode == Mode.Flight) mode = Mode.Rest;

            switch (mode)
            {
                case Mode.Entry:
                {
                    var u = Mathf.Clamp01((now - startedAt) / seconds);
                    phase = turns * (2f * u - u * u);                    // freia por igual até parar numa volta inteira
                    speed = turns * 2f * (1f - u) / seconds;
                    if (u >= 1f) mode = Mode.Rest;
                    break;
                }
                case Mode.Burst:
                {
                    var u = Mathf.Clamp01((now - startedAt) / seconds);
                    phase = turns * u * u * (3f - 2f * u);               // arranca e para suave
                    speed = turns * 6f * u * (1f - u) / seconds;
                    if (u >= 1f) mode = Mode.Rest;
                    break;
                }
                case Mode.Flight:
                {
                    var dt = Mathf.Clamp(now - lastTick, 0f, 0.1f); lastTick = now;
                    speed = Mathf.Min(s.flightTurnsPerSecond, speed + s.flightTurnsPerSecond / s.spinUpSeconds * dt);
                    phase += speed * dt;
                    break;
                }
            }
            if (mode == Mode.Rest) { phase = 0f; speed = 0f; }
            Show(s);
            Ghosts(s, now);
        }

        void Show(PowerUpVfxPlayer.TopSettings s)
        {
            if (mode == Mode.Rest)
            {
                if (layer != null) layer.enabled = false;
                return;
            }
            if (layer == null)
            {
                var existing = transform.Find(LayerName);          // cópia feita com Instantiate já traz a camada
                if (existing != null) layer = existing.GetComponent<SpriteRenderer>();
                if (layer == null)
                {
                    var go = new GameObject(LayerName);
                    go.transform.SetParent(transform, false);
                    layer = go.AddComponent<SpriteRenderer>();
                }
            }
            // com carga, quem aparece é a cópia do pião que gira em volta da carga: a camada acompanha essa cópia
            var target = main;
            if (!main.enabled)
            {
                var orbiting = transform.Find("Orbiting combo propeller");
                var copy = orbiting != null ? orbiting.GetComponent<SpriteRenderer>() : null;
                if (copy != null) target = copy;
            }
            var t = layer.transform;
            if (target != main) { t.localPosition = target.transform.localPosition; t.localRotation = target.transform.localRotation; t.localScale = target.transform.localScale; }
            else { t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one; }

            var set = speed >= s.streaksFrom ? fast : speed >= s.blurFrom ? mid : slow;
            var turn = phase - Mathf.Floor(phase);
            var sprite = set[Mathf.RoundToInt(turn * set.Length) % set.Length];
            if (layer.sprite != sprite)
            {
                layer.sprite = sprite;
                if (materialFor != null) layer.sharedMaterial = materialFor(sprite);
            }
            layer.enabled = target.enabled;
            layer.sortingLayerID = target.sortingLayerID;
            layer.sortingOrder = target.sortingOrder + 1;
            layer.color = target.color;
            layer.maskInteraction = target.maskInteraction;
        }

        Vector3 PathAt(float time)
        {
            for (var i = path.Count - 1; i >= 0; i--)
            {
                if (path[i].w > time) continue;
                if (i == path.Count - 1) return path[i];
                var a = path[i]; var b = path[i + 1];
                return Vector3.Lerp(a, b, Mathf.Clamp01((time - a.w) / Mathf.Max(1e-5f, b.w - a.w)));
            }
            return path.Count > 0 ? (Vector3)path[0] : transform.position;
        }

        void HideGhosts()
        {
            path.Clear();
            if (ghosts == null) return;
            foreach (var ghost in ghosts) if (ghost != null) ghost.enabled = false;
        }

        /// Borrão de movimento do voo: cópias do pião, cada vez mais apagadas, nos pontos por onde ele acabou de passar.
        void Ghosts(PowerUpVfxPlayer.TopSettings s, float now)
        {
            if (mode != Mode.Flight || materialFor != null || s.ghosts <= 0 || !main.enabled || !Application.isPlaying) { HideGhosts(); return; }
            var here = transform.position;
            path.Add(new Vector4(here.x, here.y, here.z, now));
            if (path.Count > 90) path.RemoveAt(0);
            if (ghosts == null || ghosts.Length != s.ghosts)
            {
                if (ghosts != null) foreach (var old in ghosts) if (old != null) Destroy(old.gameObject);
                ghosts = new SpriteRenderer[s.ghosts];
                for (var i = 0; i < ghosts.Length; i++) ghosts[i] = new GameObject("Pião vulto").AddComponent<SpriteRenderer>();
            }
            for (var i = 0; i < ghosts.Length; i++)
            {
                var ghost = ghosts[i]; if (ghost == null) continue;
                var at = PathAt(now - (i + 1) * s.ghostSpacing);
                var fade = 1f - i / (float)ghosts.Length;
                ghost.transform.SetPositionAndRotation(at, transform.rotation);
                ghost.transform.localScale = transform.lossyScale;
                ghost.sprite = main.sprite; ghost.sharedMaterial = main.sharedMaterial;
                ghost.sortingLayerID = main.sortingLayerID; ghost.sortingOrder = main.sortingOrder - 1;
                var color = main.color; color.a *= s.ghostAlpha * fade * fade * Mathf.Clamp01((at - here).magnitude / 0.02f);
                ghost.color = color; ghost.maskInteraction = main.maskInteraction;
                ghost.enabled = color.a > 0.01f;
            }
        }

        void OnDestroy()
        {
            if (ghosts == null) return;
            foreach (var ghost in ghosts) if (ghost != null) Destroy(ghost.gameObject);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || clock != null) return;
            if (mode == Mode.Rest && (fly == null || !fly.IsFlying)) { if (fly == null) fly = GetComponent<MarmaladeFly>(); if (layer != null && layer.enabled) layer.enabled = false; return; }
            Tick();
        }

        void OnDisable()
        {
            mode = Mode.Rest; phase = 0f; speed = 0f; forcedFlight = false;
            HideGhosts();
            if (layer != null) layer.enabled = false;
        }
    }
}
