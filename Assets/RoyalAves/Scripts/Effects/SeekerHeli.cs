// Seeker com hélice (render 3D inclinado para a direita e para a frente; arte parada em Art/Specials/plane.png e
// camadas em Royal Postman Art/Resources/Boosters/SeekerHeli, todas renderizadas do mesmo .blend):
//   body.png   o corpo sem a hélice (512 px)
//   sharp.png  hélice nítida, 24 quadros em 90 graus (4 pás: 90 graus fecham o ciclo), 8 x 3 de 256 px
//   mid.png    hélice com motion blur médio do Cycles, 12 quadros
//   fast.png   hélice com motion blur forte (vira disco), 8 quadros
// Parado, a peça é o desenho inteiro. Quando a hélice gira, o desenho troca para o corpo e a hélice entra por cima,
// com o jogo de quadros escolhido pela velocidade (acelerar passa de nítido a disco; frear faz o caminho de volta).
//  - chegada: a hélice dá uma girada, passa um pouco e volta até parar
//  - parado: uma girada curta de tempos em tempos (SeekerIdleSpin)
//  - usado: a hélice acelera no lugar, a peça decola (o MarmaladeFly cresce ela) e voa num arco suave, inclinando
//    para o lado do movimento como um helicóptero, com um balanço leve de quem paira; brilho e ondas de ar sob o rotor
// Só visual: não decide nada do jogo. Ajustes em PowerUpVfxPlayer > Seeker com hélice.
using System;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class HeliSettings
        {
            [Header("Chegada no tabuleiro: a hélice gira, passa um pouco e volta")]
            [Min(0.1f)] public float entrySeconds = 0.9f;
            [Tooltip("Voltas da hélice na chegada.")]
            [Min(0.25f)] public float entryTurns = 1.25f;
            [Tooltip("Quanto passa antes de voltar, em voltas.")]
            [Range(0f, 0.3f)] public float entryOvershoot = 0.08f;
            [Tooltip("Parte do tempo usada para voltar da passada.")]
            [Range(0.1f, 0.6f)] public float entrySettle = 0.3f;
            [Header("Parado: girada curta de tempos em tempos")]
            [Min(0.1f)] public float idleSeconds = 0.7f;
            [Min(0.25f)] public float idleTurns = 1f;
            [Header("Ativação: a hélice acelera no lugar e decola")]
            [Tooltip("Velocidade da hélice no voo, em voltas por segundo.")]
            [Min(0.5f)] public float flightTurnsPerSecond = 10f;
            [Tooltip("Tempo para a hélice sair de parada até a velocidade do voo.")]
            [Min(0.02f)] public float spinUpSeconds = 0.3f;
            [Tooltip("Tempo girando no lugar antes de decolar.")]
            [Min(0f)] public float windUpSeconds = 0.3f;
            [Header("Borrão da hélice conforme a velocidade (voltas por segundo)")]
            [Min(0.1f)] public float blurFrom = 1.2f;
            [Min(0.2f)] public float discFrom = 3.5f;
            [Header("Voo até o alvo")]
            [Tooltip("Velocidade média, em unidades do mundo por segundo.")]
            [Min(0.5f)] public float flySpeed = 4.5f;
            [Tooltip("Tempo mínimo e máximo do voo, em segundos.")]
            public Vector2 flySeconds = new Vector2(0.5f, 0.95f);
            [Tooltip("Altura do arco, como fração da distância até o alvo.")]
            [Range(0f, 0.6f)] public float flyArc = 0.22f;
            [Header("Inclinação no voo (como helicóptero)")]
            [Tooltip("Inclinação máxima para o lado do movimento, em graus.")]
            [Range(0f, 40f)] public float maxBank = 16f;
            [Tooltip("Graus de inclinação por unidade de velocidade lateral.")]
            [Min(0f)] public float bankPerSpeed = 4f;
            [Tooltip("Rapidez com que a inclinação acompanha o movimento (mais alto = mais seco).")]
            [Min(0.5f)] public float bankResponse = 7f;
            [Tooltip("Balanço de quem paira, em graus.")]
            [Range(0f, 8f)] public float hoverSway = 2.5f;
            [Min(0f)] public float hoverHz = 2.2f;
            [Header("Efeitos do rotor")]
            [Tooltip("Brilho dourado sob o rotor quando ele gira rápido.")]
            [Range(0f, 1.5f)] public float rotorGlow = 0.55f;
            public Color rotorColor = new Color(1f, 0.82f, 0.45f);
            [Tooltip("Ondas de ar saindo do rotor (0 = nenhuma).")]
            [Range(0, 4)] public int washRings = 2;
            [Range(0f, 1.5f)] public float washAlpha = 0.6f;
            [Tooltip("Ondas por segundo.")]
            [Min(0.1f)] public float washRate = 3.5f;
            [Tooltip("Tamanho máximo de cada onda, em larguras do rotor.")]
            [Min(0.5f)] public float washReach = 1.6f;
        }

        [Header("Seeker com hélice")]
        public HeliSettings heli = new HeliSettings();

        public static Sprite SoftDot => GlowDot;
        public static Sprite SoftRing => HollowGlow;
    }

    public sealed class SeekerHeli : MonoBehaviour
    {
        const string Folder = "Boosters/SeekerHeli/";
        const float CanvasUnits = 512f / 217.3f;          // o mesmo quadro da arte parada (plane.png)
        const int Cell = 256, Columns = 8;
        // Centro do rotor e o disco dele no desenho (fração do quadro a partir do canto de baixo à esquerda; inclinação e achatamento do disco)
        static readonly Vector2 Hub = new Vector2(0.543f, 0.643f);
        const float RotorWidth = 0.78f, RotorTilt = -18f, RotorFlat = 0.72f;

        static Sprite body;
        static Sprite[] sharp, mid, fast;
        static bool loaded;
        static PowerUpVfxPlayer.HeliSettings fallback;

        enum Mode { Rest, Entry, Burst, Flight }

        SpriteRenderer main, layer, glow;
        SpriteRenderer[] rings = new SpriteRenderer[0];
        Sprite rest;
        MarmaladeFly fly;
        Func<Sprite, Material> materialFor;
        Func<float> clock;
        Mode mode;
        float startedAt, seconds, turns, phase, lastPhase, speed, lastTick, bank, flightAge;
        bool forcedFlight, banking;
        Vector3 lastPosition;
        Quaternion restRotation;

        static Sprite Make(Texture2D texture, Rect rect)
        {
            texture.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), rect.width / CanvasUnits, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static Sprite[] Sheet(string name, int count)
        {
            var texture = Resources.Load<Texture2D>(Folder + name);
            if (texture == null) return null;
            var set = new Sprite[count];
            for (var i = 0; i < count; i++)
                set[i] = Make(texture, new Rect((i % Columns) * Cell, texture.height - (i / Columns + 1) * Cell, Cell, Cell));
            return set;
        }

        /// false = as camadas da hélice não estão no projeto (aí o seeker se comporta como antes).
        /// Chave geral do seeker com hélice. false = o jogo usa o seeker da V3 (escaravelho), mesmo com a arte da hélice no projeto.
        public static bool Enabled = false;

        public static bool HasArt
        {
            get
            {
                if (!Enabled) return false;
                if (!loaded || body == null)
                {
                    var texture = Resources.Load<Texture2D>(Folder + "body");
                    body = texture != null ? Make(texture, new Rect(0, 0, texture.width, texture.height)) : null;
                    sharp = Sheet("sharp", 24); mid = Sheet("mid", 12); fast = Sheet("fast", 8);
                    loaded = true;
                }
                return body != null && sharp != null && mid != null && fast != null;
            }
        }

        static PowerUpVfxPlayer.HeliSettings Settings =>
            PowerUpVfx.IsAvailable ? PowerUpVfx.Player.heli : fallback ?? (fallback = new PowerUpVfxPlayer.HeliSettings());

        /// Ajustes do seeker com hélice (para o voo, no MarmaladeFly).
        public static PowerUpVfxPlayer.HeliSettings Tuning => Settings;

        /// A hélice de um desenho de seeker (cria na primeira vez). materialFor e clock: só para a janela de preview.
        public static SeekerHeli Get(SpriteRenderer main, Func<Sprite, Material> materialFor = null, Func<float> clock = null)
        {
            if (main == null || !HasArt) return null;
            var heli = main.GetComponent<SeekerHeli>();
            if (heli == null) heli = main.gameObject.AddComponent<SeekerHeli>();
            heli.main = main;
            if (heli.rest == null && main.sprite != null && main.sprite != body) heli.rest = main.sprite;
            if (materialFor != null) heli.materialFor = materialFor;
            if (clock != null) heli.clock = clock;
            return heli;
        }

        /// Liga a hélice em todas as cópias do seeker de uma peça.
        public static void Attach(ItemMarmalade item)
        {
            if (item == null || item.marmalades == null) return;
            foreach (var copy in item.marmalades)
                if (copy != null) Get(copy.GetComponent<SpriteRenderer>());
        }

        public static bool On(Component owner) => owner != null && owner.GetComponent<SeekerHeli>() != null;

        float Now => clock != null ? clock() : Time.time;

        /// Chegada: a hélice gira, passa um pouco da volta e volta até parar.
        public void PlayEntry()
        {
            var s = Settings;
            mode = Mode.Entry; startedAt = Now; seconds = s.entrySeconds; turns = s.entryTurns; lastPhase = phase = 0f; lastTick = Now;
            Tick();
        }

        /// Girada curta com a peça parada.
        public void PlayBurst()
        {
            if (mode == Mode.Flight || mode == Mode.Entry) return;
            var s = Settings;
            mode = Mode.Burst; startedAt = Now; seconds = s.idleSeconds; turns = s.idleTurns; lastPhase = phase = 0f; lastTick = Now;
            Tick();
        }

        public float IdleSeconds => Settings.idleSeconds;

        /// Só para o preview: liga ou desliga o giro de voo (no jogo quem manda é o MarmaladeFly).
        public void SetFlight(bool flying) { forcedFlight = flying; Tick(); }

        public bool IsSpinning => mode != Mode.Rest;

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        public void Tick()
        {
            if (main == null) main = GetComponent<SpriteRenderer>();
            if (main == null || !HasArt) return;
            var s = Settings;
            var now = Now;
            var dt = Mathf.Clamp(now - lastTick, 0f, 0.1f); lastTick = now;
            if (fly == null) fly = GetComponent<MarmaladeFly>();
            var flying = forcedFlight || (fly != null && fly.IsFlying);
            if (flying && mode != Mode.Flight) { mode = Mode.Flight; phase -= Mathf.Floor(phase); speed = 0f; flightAge = 0f; }
            else if (!flying && mode == Mode.Flight) mode = Mode.Rest;

            switch (mode)
            {
                case Mode.Entry:
                {
                    var u = Mathf.Clamp01((now - startedAt) / seconds);
                    var turnEnd = 1f - s.entrySettle;
                    if (u < turnEnd) { var k = u / turnEnd; phase = (turns + s.entryOvershoot) * (1f - (1f - k) * (1f - k) * (1f - k)); }
                    else phase = turns + s.entryOvershoot * (1f - Smooth((u - turnEnd) / s.entrySettle));
                    speed = dt > 0f ? Mathf.Abs(phase - lastPhase) / dt : speed;
                    if (u >= 1f) mode = Mode.Rest;
                    break;
                }
                case Mode.Burst:
                {
                    var u = Mathf.Clamp01((now - startedAt) / seconds);
                    phase = turns * Smooth(u);
                    speed = dt > 0f ? Mathf.Abs(phase - lastPhase) / dt : speed;
                    if (u >= 1f) mode = Mode.Rest;
                    break;
                }
                case Mode.Flight:
                    flightAge += dt;
                    speed = Mathf.Min(s.flightTurnsPerSecond, speed + s.flightTurnsPerSecond / s.spinUpSeconds * dt);
                    phase += speed * dt;
                    break;
            }
            lastPhase = phase;
            if (mode == Mode.Rest) { phase = 0f; speed = 0f; }
            Show(s);
            Rotor(s, now);
        }

        void Show(PowerUpVfxPlayer.HeliSettings s)
        {
            if (mode == Mode.Rest)
            {
                if (layer != null) layer.enabled = false;
                if (main.sprite == body && rest != null) SetSprite(main, rest);
                return;
            }
            if (layer == null)
            {
                var existing = transform.Find("Hélice");          // cópia feita com Instantiate já traz a camada
                if (existing != null) layer = existing.GetComponent<SpriteRenderer>();
                if (layer == null)
                {
                    var go = new GameObject("Hélice");
                    go.transform.SetParent(transform, false);
                    layer = go.AddComponent<SpriteRenderer>();
                }
            }
            if (main.sprite != body && main.sprite != null) { rest = main.sprite; SetSprite(main, body); }
            // com carga, quem aparece é a cópia que gira em volta da carga: a camada acompanha essa cópia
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

            var set = speed >= s.discFrom ? fast : speed >= s.blurFrom ? mid : sharp;
            var cycle = phase * 4f;                                 // 4 pás: um quarto de volta fecha o ciclo dos quadros
            SetSprite(layer, set[Mathf.FloorToInt((cycle - Mathf.Floor(cycle)) * set.Length) % set.Length]);
            layer.enabled = target.enabled;
            layer.sortingLayerID = target.sortingLayerID;
            layer.sortingOrder = target.sortingOrder + 1;
            layer.color = target.color;
            layer.maskInteraction = target.maskInteraction;
        }

        void SetSprite(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer.sprite == sprite) return;
            renderer.sprite = sprite;
            if (materialFor != null) renderer.sharedMaterial = materialFor(sprite);
        }

        SpriteRenderer Effect(string name)
        {
            var go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            return sr;
        }

        void Additive(SpriteRenderer sr)
        {
            if (sr.sprite == null || !PowerUpVfx.IsAvailable) return;
            var material = PowerUpVfx.Player.AdditiveFor(sr.sprite.texture);
            if (material != null && sr.sharedMaterial != material) sr.sharedMaterial = material;
        }

        /// Brilho sob o rotor e ondas de ar saindo dele, conforme a velocidade da hélice.
        void Rotor(PowerUpVfxPlayer.HeliSettings s, float now)
        {
            var fastness = Mathf.Clamp01((speed - s.blurFrom) / Mathf.Max(0.1f, s.discFrom - s.blurFrom));
            var on = mode != Mode.Rest && main.enabled && fastness > 0.01f;
            if (!on)
            {
                if (glow != null) glow.enabled = false;
                foreach (var ring in rings) if (ring != null) ring.enabled = false;
                return;
            }
            var hub = new Vector3((Hub.x - 0.5f) * CanvasUnits, (Hub.y - 0.5f) * CanvasUnits, -0.001f);
            var width = RotorWidth * CanvasUnits;
            if (glow == null) { glow = Effect("Rotor (brilho)"); glow.sprite = PowerUpVfxPlayer.SoftDot; }
            Additive(glow);
            glow.transform.localPosition = hub;
            glow.transform.localRotation = Quaternion.Euler(0f, 0f, RotorTilt);
            glow.transform.localScale = new Vector3(width * 1.25f, width * 1.25f * RotorFlat, 1f);
            glow.color = new Color(s.rotorColor.r, s.rotorColor.g, s.rotorColor.b, Mathf.Clamp01(s.rotorGlow * fastness * (0.85f + 0.15f * Mathf.Sin(now * 31f))));
            glow.sortingLayerID = main.sortingLayerID; glow.sortingOrder = main.sortingOrder; glow.maskInteraction = main.maskInteraction;
            glow.enabled = true;

            if (rings.Length != s.washRings)
            {
                foreach (var ring in rings) if (ring != null) { if (Application.isPlaying) Destroy(ring.gameObject); else DestroyImmediate(ring.gameObject); }
                rings = new SpriteRenderer[s.washRings];
                for (var i = 0; i < rings.Length; i++) { rings[i] = Effect("Rotor (onda de ar)"); rings[i].sprite = PowerUpVfxPlayer.SoftRing; }
            }
            for (var i = 0; i < rings.Length; i++)
            {
                var ring = rings[i];
                Additive(ring);
                var u = Mathf.Repeat(now * s.washRate + i / (float)rings.Length, 1f);
                var size = width * Mathf.Lerp(0.8f, s.washReach, u);
                ring.transform.localPosition = hub + new Vector3(0f, 0f, -0.0005f);
                ring.transform.localRotation = Quaternion.Euler(0f, 0f, RotorTilt);
                ring.transform.localScale = new Vector3(size, size * RotorFlat, 1f);
                ring.color = new Color(1f, 0.95f, 0.85f, Mathf.Clamp01(s.washAlpha * fastness * (1f - u) * Mathf.Clamp01(u * 5f)));
                ring.sortingLayerID = main.sortingLayerID; ring.sortingOrder = main.sortingOrder + 2; ring.maskInteraction = main.maskInteraction;
                ring.enabled = true;
            }
        }

        /// Inclinação de helicóptero: tomba para o lado em que está indo e balança de leve enquanto paira.
        void Bank(PowerUpVfxPlayer.HeliSettings s)
        {
            var flying = mode == Mode.Flight && clock == null && Application.isPlaying;
            var here = transform.position;
            if (!flying)
            {
                if (banking) { transform.localRotation = restRotation; banking = false; }
                lastPosition = here;
                return;
            }
            var dt = Time.deltaTime;
            if (!banking) { banking = true; restRotation = transform.localRotation; bank = 0f; lastPosition = here; }
            var velocity = dt > 1e-5f ? (here - lastPosition) / dt : Vector3.zero;
            lastPosition = here;
            var wanted = Mathf.Clamp(-velocity.x * s.bankPerSpeed, -s.maxBank, s.maxBank);
            bank = Mathf.Lerp(bank, wanted, 1f - Mathf.Exp(-s.bankResponse * dt));
            var sway = s.hoverSway * Mathf.Sin(flightAge * s.hoverHz * Mathf.PI * 2f) * Mathf.Clamp01(flightAge / 0.3f);
            transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, bank + sway);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || clock != null) return;
            if (fly == null) fly = GetComponent<MarmaladeFly>();
            if (mode == Mode.Rest && (fly == null || !fly.IsFlying))
            {
                if (layer != null && layer.enabled) layer.enabled = false;
                if (main != null && main.sprite == body && rest != null) SetSprite(main, rest);
                if (glow != null && glow.enabled) Rotor(Settings, Now);
                Bank(Settings);
                return;
            }
            Tick();
            Bank(Settings);
        }

        void OnDisable()
        {
            mode = Mode.Rest; phase = 0f; speed = 0f; forcedFlight = false;
            if (banking) { transform.localRotation = restRotation; banking = false; }
            if (layer != null) layer.enabled = false;
            if (glow != null) glow.enabled = false;
            foreach (var ring in rings) if (ring != null) ring.enabled = false;
            if (main != null && main.sprite == body && rest != null) main.sprite = rest;
        }
    }
}
