// Light Ball nova (esfera arcana; arte parada em Art/Specials/orb.png, 48 quadros de giro em
// Resources/Boosters/LightBall/frame_00..47): a energia dos núcleos, das fissuras e do raio da frente, o giro em
// quadros e a esfera de energia da ativação.
// A pintura da esfera não muda; quem acende a energia é o shader RoyalAves/LightBall
// (Royal Postman Art/Resources/Shaders), que acha núcleos e fissuras pela cor, em qualquer quadro do giro.
//  - chegada: uma volta freando até parar de frente (PowerUpArrivalMotion, com os quadros daqui)
//  - parada: quadro da frente, núcleos pulsando cada um na sua fase, fissuras acesas e um pulso no raio de tempos em tempos
//  - usada (ItemMulticolor.IsSpinning): gira acelerando até a velocidade máxima (SpriteTurntable), a emissão sobe e a
//    esfera de energia cobre a bola até ela explodir
// Também guarda os sprites que os outros efeitos usam (fragmento roxo, onda arco-íris) e o estouro em fragmentos.
// Sem o shader ou os quadros, a bola aparece como um desenho comum e nada quebra.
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
        public sealed class ArcaneSettings
        {
            [Tooltip("Liga o visual da esfera 3D antiga (48 quadros + shader). Desligado, a color bomb é o desenho comum (o talismã de joias).")]
            public bool sphere = false;
            [Header("Emissão (shader)")]
            [Tooltip("CoreEmissionIntensity: brilho dos núcleos coloridos (1 = como pintado).")]
            [Range(0f, 3f)] public float coreEmission = 1.15f;
            [Tooltip("CrackEmissionIntensity: brilho das fissuras entre os gomos.")]
            [Range(0f, 3f)] public float crackEmission = 1.1f;
            [Tooltip("SymbolEmissionIntensity: brilho do raio da frente.")]
            [Range(0f, 3f)] public float symbolEmission = 1.2f;
            [Tooltip("PulseSpeed: rapidez da pulsação, em radianos por segundo (2,6 dá um ciclo a cada ~2,4 s).")]
            public float pulseSpeed = 2.6f;
            [Tooltip("PulseAmplitude: quanto os núcleos sobem e descem de brilho. Cada núcleo pulsa em fase diferente.")]
            [Range(0f, 1f)] public float pulseAmplitude = 0.22f;
            [Tooltip("GlowIntensity: quanto a luz dos núcleos e das fissuras vaza para o roxo em volta.")]
            [Range(0f, 2f)] public float glowIntensity = 0.5f;
            [Tooltip("GlowRadius: alcance desse brilho, em pixels da textura.")]
            [Range(0f, 16f)] public float glowRadius = 5f;
            [Tooltip("ColorSaturation: saturação da cor dos núcleos (1 = como pintado).")]
            [Range(0.5f, 2f)] public float colorSaturation = 1.15f;
            [Header("Parada")]
            [Tooltip("De quanto em quanto tempo o raio da frente dá um pulso, em segundos.")]
            [Min(0.5f)] public float flareEvery = 3f;
            [Tooltip("Quanto do ciclo o pulso dura.")]
            [Range(0.1f, 0.9f)] public float flareWindow = 0.35f;
            [Tooltip("Força do pulso do raio (0 = sem pulso).")]
            [Range(0f, 1.5f)] public float flareStrength = 1f;
            [Tooltip("Raios coloridos atrás da bola parada (herdados do talismã antigo). 0 = sem raios.")]
            [Range(0f, 1f)] public float idleRays = 0f;
            [Tooltip("Cor e força do clarão atrás da bola parada.")]
            public Color idleHalo = new Color(0.78f, 0.36f, 1f);
            [Range(0f, 1.5f)] public float idleHaloStrength = 0.4f;
            [Tooltip("Labaredas de energia na borda durante o pulso (0 = nenhuma).")]
            [Range(0, 8)] public int wisps = 0;
            [Min(0)] public float wispWidth = 0.1f;
            public Color wispColor = new Color(1f, 0.9f, 0.58f);
            public Color wispPink = new Color(1f, 0.55f, 0.95f);
            [Range(0f, 1.5f)] public float wispAlpha = 0.9f;
            [Tooltip("Estrelinhas piscando sobre a bola durante o pulso (0 = nenhuma).")]
            [Range(0, 8)] public int sparkles = 0;
            [Header("Usada: giro e esfera de energia")]
            [Tooltip("RotationSpeed: velocidade máxima do giro, em voltas por segundo.")]
            [Min(0.5f)] public float spinTurns = 6.5f;
            [Tooltip("Tempo para chegar na velocidade máxima.")]
            [Min(0.05f)] public float spinUpSeconds = 0.3f;
            [Tooltip("ActivationIntensity: quanto a emissão sobe durante o uso.")]
            [Range(0f, 1f)] public float activation = 1f;
            [Tooltip("Tempo para a energia cobrir a bola inteira (EnergyCoverage de 0 a 1).")]
            [Min(0.05f)] public float chargeSeconds = 0.55f;
            [Tooltip("Como a energia cobre a bola ao longo desse tempo.")]
            public AnimationCurve chargeCurve = new AnimationCurve(new Keyframe(0f, 0f, 0.4f, 0.4f), new Keyframe(1f, 1f, 0f, 0f));
            [Tooltip("Cobertura máxima (1 = esconde os gomos por completo).")]
            [Range(0f, 1f)] public float coverage = 1f;
            [Tooltip("Velocidade das faixas de energia, em voltas por segundo.")]
            public float energyTurns = 3.2f;
            [Tooltip("Inclinação do eixo das faixas para a frente, em graus. Com 0 as faixas saem retas; inclinado, elas fazem curva em volta da bola.")]
            [Range(0f, 70f)] public float energyPitch = 0f;
            [Tooltip("Inclinação do eixo das faixas para o lado, em graus.")]
            [Range(-60f, 60f)] public float energyRoll = 0f;
            [Tooltip("Densidade das faixas de energia (mais alto = mais faixas, mais finas).")]
            [Range(0.5f, 6f)] public float bands = 2f;
            [Tooltip("Motion blur do giro: quanto as cores arrastam em volta do eixo (0 = sem borrão).")]
            [Range(0f, 2f)] public float motionBlur = 1f;
            [Tooltip("Riscos brancos finos de velocidade correndo em volta da bola.")]
            [Range(0f, 1f)] public float spinLines = 0.45f;
            [Tooltip("Brilho da bola durante o uso (borda acesa e bola mais clara).")]
            [Range(0f, 2f)] public float activationGlow = 1f;
            [Header("Raios até as peças (estilo Conexões)")]
            [Tooltip("Ligado: a bola solta um raio em ziguezague até cada peça da cor, com miolo branco e brilho colorido. Desligado: o feixe liso antigo.")]
            public bool lightningRays = true;
            [Tooltip("Espessura do raio, em relação aos raios finos dos outros efeitos.")]
            [Range(0.5f, 6f)] public float rayWidth = 2.6f;
            [Tooltip("Largura do brilho colorido em volta do raio.")]
            [Range(1f, 8f)] public float rayGlow = 3.2f;
            [Range(0f, 2f)] public float rayAlpha = 1.2f;
            [Tooltip("Quanto do feixe liso antigo continua por baixo do raio (0 = só o raio).")]
            [Range(0f, 1f)] public float raySmooth = 0.2f;
            public Color rayGold = new Color(1f, 0.86f, 0.42f);
            public Color rayMagenta = new Color(1f, 0.5f, 1f);
            public Color rayIce = new Color(0.62f, 0.86f, 1f);
            [Header("Explosão: fragmentos roxos")]
            [Range(0, 16)] public int burstShards = 9;
            [Min(0.1f)] public float burstSeconds = 0.55f;
            [Tooltip("Até onde os fragmentos voam, em casas.")]
            [Min(0)] public float burstReach = 1.5f;
            [Tooltip("Tamanho dos fragmentos, em casas.")]
            [Min(0)] public float shardSize = 0.3f;
            [Tooltip("Tamanho do fragmento na ponta de cada projétil, em relação ao brilho da cabeça (só nos estilos com projétil).")]
            [Range(0f, 2f)] public float projectileShard = 0.95f;
            [Header("Combinação de duas Light Balls")]
            [Tooltip("Força da onda arco-íris desenhada em cada onda de choque (0 = só as ondas antigas, de uma cor).")]
            [Range(0f, 1.5f)] public float rainbowWaves = 1f;
            [Tooltip("Giro das cores em volta da onda, em graus por segundo.")]
            public float rainbowWaveSpin = 40f;
        }

        [Header("Light Ball nova (esfera arcana)")]
        public ArcaneSettings arcane = new ArcaneSettings();

        /// Estouro da bola: os fragmentos roxos voam para fora girando, cada um com um brilho colorido atrás.
        public void PlayArcaneBurst(Vector3 center, float cell)
        {
            if (!ArcaneStone.Ready || ArcaneStone.Shard == null || arcane.burstShards <= 0) return;
            Launch(new ArcaneBurstEffect { center = center, cell = cell });
        }

        sealed class ArcaneBurstEffect : Effect
        {
            public Vector3 center; public float cell;
            ArcaneSettings s;
            SpriteRenderer[] shards, glows;

            public override void Begin()
            {
                s = player.arcane;
                duration = s.burstSeconds;
                shards = new SpriteRenderer[s.burstShards]; glows = new SpriteRenderer[s.burstShards];
                for (var i = 0; i < shards.Length; i++) { glows[i] = Add(GlowDot, 7); shards[i] = Add(ArcaneStone.Shard, 8, false); }
            }

            public override void Evaluate(float t)
            {
                var u = Mathf.Clamp01(t / duration);
                var fly = 1f - (1f - u) * (1f - u) * (1f - u);
                var fade = 1f - Smooth((u - 0.5f) / 0.5f);
                for (var i = 0; i < shards.Length; i++)
                {
                    var angle = (i + 0.7f * Hash(i, 901)) / shards.Length * Mathf.PI * 2f;
                    var reach = cell * s.burstReach * (0.5f + 0.7f * Hash(i, 902)) * fly;
                    var at = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * reach;
                    var size = cell * s.shardSize * (0.6f + 0.7f * Hash(i, 903)) * (1f - 0.45f * u);
                    var turn = 360f * Hash(i, 904) + t * (260f + 520f * Hash(i, 905)) * (i % 2 == 0 ? 1f : -1f);
                    Place(glows[i], at, size * 2.6f, size * 2.6f, A(Color.HSVToRGB(Mathf.Repeat(i / (float)shards.Length + 0.1f, 1f), 0.75f, 1f), 0.7f * fade));
                    Place(shards[i], at, size, size * ArcaneStone.ShardAspect, new Color(1f, 1f, 1f, fade), turn);
                }
            }
        }
    }

    public sealed class ArcaneStone : MonoBehaviour
    {
        const string SpriteName = "orb";                         // a arte parada (Art/Specials/orb.png)
        const int MaxFrames = 96, MinFrames = 8;
        // Os quadros têm 384 px (se forem gerados em outro tamanho, a escala acompanha); a arte parada é o quadro 0 ampliado 1,396x num quadro de 512 px a 128 px por unidade.
        // Com esta escala e o pivô no centro, um quadro cai exatamente em cima da arte parada.
        const float FramePixelsPerUnit = 128f / (497f / 356f);
        // A esfera dentro da textura (centro x, centro y, raio, em fração da textura): nos quadros e na arte parada.
        static readonly Vector4 FrameSphere = new Vector4(0.4987f, 0.5013f, 0.4635f, 0f);
        static readonly Vector4 RestSphere = new Vector4(0.4986f, 0.5014f, 0.4853f, 0f);
        /// Pontos sobre a bola para as estrelinhas do pulso, em fração do meio quadro a partir do centro.
        public static readonly Vector2[] Junctions =
        {
            new Vector2(0f, 0f), new Vector2(-0.42f, 0.5f), new Vector2(0.42f, 0.5f), new Vector2(-0.62f, 0f), new Vector2(0.62f, 0f),
            new Vector2(-0.38f, -0.52f), new Vector2(0.38f, -0.52f),
        };

        static Material material;
        static Texture2D noise;
        static Sprite[] frames;
        static readonly Dictionary<Sprite, int> frameIndex = new Dictionary<Sprite, int>();
        static Sprite shard, rainbowRing;
        static bool tried;
        static PowerUpVfxPlayer.ArcaneSettings fallback;

        static readonly int ClockId = Shader.PropertyToID("_Clock"), CoreEmissionId = Shader.PropertyToID("_CoreEmission"), CrackEmissionId = Shader.PropertyToID("_CrackEmission"),
            SymbolEmissionId = Shader.PropertyToID("_SymbolEmission"), SymbolOnId = Shader.PropertyToID("_SymbolOn"), SymbolPulseId = Shader.PropertyToID("_SymbolPulse"),
            PulseSpeedId = Shader.PropertyToID("_PulseSpeed"), PulseAmplitudeId = Shader.PropertyToID("_PulseAmplitude"), GlowIntensityId = Shader.PropertyToID("_GlowIntensity"),
            GlowRadiusId = Shader.PropertyToID("_GlowRadius"), SaturationId = Shader.PropertyToID("_Saturation"), ActivationId = Shader.PropertyToID("_Activation"),
            ChargeId = Shader.PropertyToID("_Charge"), SpinId = Shader.PropertyToID("_Spin"), BandsId = Shader.PropertyToID("_Bands"),
            BlurId = Shader.PropertyToID("_Blur"), LinesId = Shader.PropertyToID("_Lines"), GlowId = Shader.PropertyToID("_Glow"), SphereId = Shader.PropertyToID("_Sphere"), EnergyAxisId = Shader.PropertyToID("_EnergyAxis");

        ItemMulticolor ball;
        SpriteRenderer view;
        Material original;
        MaterialPropertyBlock block;
        readonly SpriteTurntable table = new SpriteTurntable();
        bool applied, wasSpinning, manual;
        Sprite manualRest;
        float activeAge, charge, energySpin, flareOffset = -1f;

        /// Pulso do raio da frente com a bola parada: 0 = calmo, 1 = no auge. FlarePhase: andamento dentro do pulso (1 = acabou).
        public float Flare { get; private set; }
        public float FlarePhase { get; private set; } = 1f;
        /// Número do pulso atual (muda a cada pulso).
        public int FlareIndex { get; private set; }

        static PowerUpVfxPlayer.ArcaneSettings Settings =>
            PowerUpVfx.IsAvailable ? PowerUpVfx.Player.arcane : fallback ?? (fallback = new PowerUpVfxPlayer.ArcaneSettings());

        static float Lattice(int x, int y, int seed)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static float Value(float x, float y, int period, int seed)
        {
            var xi = Mathf.FloorToInt(x); var yi = Mathf.FloorToInt(y);
            var fx = x - xi; var fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int W(int v) => ((v % period) + period) % period;
            return Mathf.Lerp(Mathf.Lerp(Lattice(W(xi), W(yi), seed), Lattice(W(xi + 1), W(yi), seed), fx),
                Mathf.Lerp(Lattice(W(xi), W(yi + 1), seed), Lattice(W(xi + 1), W(yi + 1), seed), fx), fy);
        }

        /// Ruído que repete nos dois sentidos (R e G diferentes): o shader estica ele em volta da esfera para fazer as faixas.
        static Texture2D Noise()
        {
            const int n = 128;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var u = x / (float)n; var v = y / (float)n;
                    var a = 0.65f * Value(u * 8f, v * 8f, 8, 11) + 0.35f * Value(u * 16f, v * 16f, 16, 12);
                    var b = 0.65f * Value(u * 8f, v * 8f, 8, 21) + 0.35f * Value(u * 16f, v * 16f, 16, 22);
                    pixels[y * n + x] = new Color(a, b, 0f, 1f);
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        /// O shader e os quadros estão no projeto e o aparelho roda o shader?
        public static bool Ready
        {
            get
            {
                if (!Settings.sphere) return false;
                if (tried) return material != null;
                tried = true;
                var shader = Resources.Load<Shader>("Shaders/LightBall");
                if (shader == null || !shader.isSupported) return false;
                noise = Noise();
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                material.SetTexture("_NoiseTex", noise);
                return true;
            }
        }

        /// Os quadros do giro, quantos houver em sequência (48 por padrão; null se não houver). O quadro 0 é a bola de frente.
        public static Sprite[] Frames
        {
            get
            {
                if (frames != null && frames.Length > 0 && frames[0] != null) return frames;
                frameIndex.Clear();
                var set = new List<Sprite>();
                for (var i = 0; i < MaxFrames; i++)
                {
                    var texture = Resources.Load<Texture2D>("Boosters/LightBall/frame_" + i.ToString("00"));
                    if (texture == null) break;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), FramePixelsPerUnit * texture.width / 384f, 0, SpriteMeshType.FullRect);
                    sprite.hideFlags = HideFlags.HideAndDontSave;
                    frameIndex[sprite] = i;
                    set.Add(sprite);
                }
                if (set.Count < MinFrames) { frameIndex.Clear(); frames = null; return null; }
                frames = set.ToArray();
                return frames;
            }
        }

        /// Quadros de giro para a chegada da bola no tabuleiro (null se o desenho não for a Light Ball nova).
        public static Sprite[] ArrivalFrames(SpriteRenderer view) => Ready && IsStone(view) ? Frames : null;

        /// Fragmento roxo, para a explosão e para a ponta dos projéteis.
        public static Sprite Shard
        {
            get
            {
                if (shard != null) return shard;
                var texture = Resources.Load<Texture2D>("Boosters/ArcaneStone/fragment");
                if (texture == null) return null;
                shard = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width, 0, SpriteMeshType.FullRect);
                shard.hideFlags = HideFlags.HideAndDontSave;
                return shard;
            }
        }

        public static float ShardAspect => Shard != null ? Shard.texture.height / (float)Shard.texture.width : 1f;

        /// Fração do sprite em que fica o raio da onda arco-íris (para acertar o tamanho ao desenhar).
        public const float RainbowRingRadius = 0.8f;

        /// Onda de choque arco-íris: aro com as cores distribuídas em volta, miolo branco fino, faixa colorida mais larga
        /// por dentro e a borda um pouco irregular. Dentro e fora ficam transparentes.
        public static Sprite RainbowRing
        {
            get
            {
                if (rainbowRing != null) return rainbowRing;
                const int n = 512;
                var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color[n * n];
                for (var y = 0; y < n; y++)
                    for (var x = 0; x < n; x++)
                    {
                        var px = (x + 0.5f) / n * 2f - 1f; var py = (y + 0.5f) / n * 2f - 1f;
                        var angle = Mathf.Atan2(py, px);
                        var wobble = 0.012f * Mathf.Sin(angle * 7f + 1.3f) + 0.008f * Mathf.Sin(angle * 13f + 4.1f) + 0.006f * Mathf.Sin(angle * 23f);
                        var d = Mathf.Sqrt(px * px + py * py) - (RainbowRingRadius + wobble);
                        var core = Mathf.Exp(-d * d / (2f * 0.008f * 0.008f));
                        var band = d < 0f ? Mathf.Exp(-d * d / (2f * 0.07f * 0.07f)) : Mathf.Exp(-d * d / (2f * 0.02f * 0.02f));
                        var flicker = 0.8f + 0.2f * Mathf.Sin(angle * 31f + 2f) * Mathf.Sin(angle * 5f);
                        var hue = Color.HSVToRGB(Mathf.Repeat(angle / (Mathf.PI * 2f) + 1f, 1f), 0.85f, 1f);
                        var color = Color.Lerp(hue, Color.white, core);
                        color.a = Mathf.Clamp01(core + 0.6f * band * flicker);
                        pixels[y * n + x] = color;
                    }
                texture.SetPixels(pixels);
                texture.Apply();
                rainbowRing = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
                rainbowRing.hideFlags = HideFlags.HideAndDontSave;
                return rainbowRing;
            }
        }

        /// O desenho é a Light Ball nova (a arte parada ou um dos quadros do giro)?
        public static bool IsStone(SpriteRenderer view)
        {
            if (view == null || view.sprite == null) return false;
            return view.sprite.name == SpriteName || frameIndex.ContainsKey(view.sprite);
        }

        public static void Attach(ItemMulticolor ball)
        {
            if (ball == null) return;
            // orbe cósmico primeiro; senão a poção (sem a pedra e sem o globo); senão a estrela
            if (!CosmicOrb.Apply(ball) && ColorPotionBoard.Apply(ball)) return;
            LightGlobe.Attach(ball);      // orbe ou estrela: quadros do giro rápido (com motion blur) ao ser usada
            var component = ball.GetComponent<ArcaneStone>();
            if (component == null) component = ball.gameObject.AddComponent<ArcaneStone>();
            component.ball = ball;
        }

        /// A peça está sendo desenhada como Light Ball nova, com o shader ligado? (aí ela não roda no plano ao ser usada)
        public static bool On(Component item)
        {
            var stone = item != null ? item.GetComponent<ArcaneStone>() : null;
            return (stone != null && stone.applied) || ColorPotionBoard.On(item);      // a poção também não roda no plano
        }

        void Release()
        {
            if (applied && view != null && view.sharedMaterial == material && original != null) view.sharedMaterial = original;
            applied = false; wasSpinning = false; charge = 0f; activeAge = 0f;
            table.Rest();
        }

        /// Para as janelas de preview, que não têm a peça do jogo: liga o shader e o giro num desenho solto.
        /// Quem chama ManualStep a cada quadro é a janela (em modo de edição o LateUpdate não roda).
        public static ArcaneStone Preview(SpriteRenderer view)
        {
            if (view == null || !Ready || !IsStone(view)) return null;
            var component = view.GetComponent<ArcaneStone>();
            if (component == null) component = view.gameObject.AddComponent<ArcaneStone>();
            component.view = view; component.manual = true;
            return component;
        }

        public void ManualStep(bool spinning, float dt, float now)
        {
            if (manual) Step(spinning, dt, now);
        }

        void LateUpdate()
        {
            if (manual || ball == null) return;
            if (view == null) view = ball.GetSpriteRenderer();
            Step(ball.IsSpinning, Time.deltaTime, Time.time);
        }

        void Step(bool spinning, float dt, float now)
        {
            if (view == null || !Ready || !IsStone(view)) { Release(); return; }
            if (view.sharedMaterial != material)
            {
                original = view.sharedMaterial;
                view.sharedMaterial = material;
            }
            applied = true;

            var s = Settings;

            // giro em quadros: só enquanto a bola está sendo usada (a chegada é do PowerUpArrivalMotion; parada, fica de frente)
            var set = Frames;
            if (set != null)
            {
                if (spinning)
                {
                    if (!wasSpinning)
                    {
                        if (manual) manualRest = view.sprite;
                        table.sprites = set; table.restFrame = 0;
                        table.Rest();
                        table.acceleration = s.spinTurns * 360f / Mathf.Max(0.05f, s.spinUpSeconds);
                        table.Spin(s.spinTurns * 360f);
                    }
                    table.Tick(dt);
                    var sprite = table.Sprite;
                    if (sprite != null && view.sprite != sprite) view.sprite = sprite;
                }
                else if (wasSpinning)
                {
                    table.Rest();              // no jogo, quem devolve a arte parada é o ItemMulticolor (EndSpin)
                    if (manual && manualRest != null) view.sprite = manualRest;
                }
            }
            wasSpinning = spinning;

            if (spinning)
            {
                activeAge += dt;
                charge = Mathf.Clamp01(s.chargeCurve.Evaluate(Mathf.Clamp01(activeAge / s.chargeSeconds))) * s.coverage;
            }
            else
            {
                activeAge = 0f;
                charge = Mathf.MoveTowards(charge, 0f, dt * 5f);
            }
            var lit = Mathf.Clamp01(activeAge / 0.25f) * s.activation;
            if (charge > 0f || spinning) energySpin += dt * s.energyTurns * Mathf.Lerp(0.25f, 1f, charge);
            if (energySpin > 64f) energySpin -= 64f;

            // pulso do raio da frente de tempos em tempos (cada bola no seu compasso); some quando ela é usada
            if (flareOffset < 0f) flareOffset = UnityEngine.Random.value;
            var beat = now / Mathf.Max(0.5f, s.flareEvery) + flareOffset;
            FlareIndex = Mathf.FloorToInt(beat);
            FlarePhase = spinning ? 1f : Mathf.Clamp01((beat - FlareIndex) / s.flareWindow);
            var rise = Mathf.Clamp01(FlarePhase / 0.2f); var fall = Mathf.Clamp01((FlarePhase - 0.25f) / 0.75f);
            Flare = FlarePhase >= 1f ? 0f : rise * rise * (3f - 2f * rise) * (1f - fall * fall * (3f - 2f * fall));

            // o raio só existe na face da frente: conta como raio só perto do quadro 0
            var front = 1f;
            var isFrame = frameIndex.TryGetValue(view.sprite, out var index);
            if (isFrame)
            {
                var count = frames != null ? frames.Length : 48;
                var away = Mathf.Min(index, count - index) * 360f / count;      // graus fora da frente
                front = Mathf.Clamp01(1f - (away - 15f) / 22.5f);
            }

            if (block == null) block = new MaterialPropertyBlock();
            view.GetPropertyBlock(block);
            block.SetFloat(ClockId, Mathf.Repeat(now, 3600f));
            block.SetFloat(CoreEmissionId, s.coreEmission);
            block.SetFloat(CrackEmissionId, s.crackEmission);
            block.SetFloat(SymbolEmissionId, s.symbolEmission);
            block.SetFloat(SymbolOnId, front);
            block.SetFloat(SymbolPulseId, Mathf.Clamp01(Flare * s.flareStrength));
            block.SetFloat(PulseSpeedId, s.pulseSpeed);
            block.SetFloat(PulseAmplitudeId, s.pulseAmplitude);
            block.SetFloat(GlowIntensityId, s.glowIntensity);
            block.SetFloat(GlowRadiusId, s.glowRadius * (isFrame ? 1f : 1.396f));
            block.SetFloat(SaturationId, s.colorSaturation);
            block.SetFloat(ActivationId, lit);
            block.SetFloat(ChargeId, charge);
            block.SetFloat(SpinId, energySpin);
            block.SetFloat(BandsId, s.bands);
            block.SetFloat(BlurId, s.motionBlur);
            block.SetFloat(LinesId, s.spinLines);
            block.SetFloat(GlowId, s.activationGlow);
            block.SetVector(SphereId, isFrame ? FrameSphere : RestSphere);
            var roll = s.energyRoll * Mathf.Deg2Rad; var pitch = s.energyPitch * Mathf.Deg2Rad;
            block.SetVector(EnergyAxisId, new Vector4(Mathf.Cos(roll), Mathf.Sin(roll), Mathf.Cos(pitch), Mathf.Sin(pitch)));
            view.SetPropertyBlock(block);
        }

        void OnDisable() => Release();
    }
}
