// Fogo de artifício (o seeker novo): o foguete roxo e dourado com turbina (antes, o vermelho com pavio de corda).
// Parado: turbina apagada (FuseLit = false); com FuseLit, a brasa e as faíscas do foguete antigo saem da boca da turbina.
// Uso (Launch): acende, sobe em linha reta como um rojão, com cauda de fogo e de magia, some por cima do tabuleiro,
// volta pelo lado na altura do alvo e estoura nele como fogo de artifício; avisa (onHit) na chegada.
// A arte fica em Royal Postman Art/Resources/Boosters/Firework (rest). As luzes usam o shader RoyalAves/PotionGlow.
// Só visual: não decide nada do jogo.
using System.Collections.Generic;
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class FireworkRocket : MonoBehaviour
    {
        const string Folder = "Boosters/Firework/";

        /// Para onde o bico aponta na arte parada (graus a partir do eixo x, anti-horário).
        /// Foguete roxo e dourado (render do Meshy "Starlight Rocket", inclinado 22° para a esquerda, com a chama da turbina
        /// já na arte): bico em cima à esquerda, turbina embaixo à direita.
        public static float AxisAngle = 112f;
        /// Pontos da arte, em fração do lado dela a partir do centro: bico, boca da turbina (de onde sai o fogo) e ponta da
        /// chama (de onde saem as faíscas paradas; era a ponta do pavio no foguete antigo).
        public static Vector2 Nose = new Vector2(-0.248f, 0.478f), Tail = new Vector2(0.102f, -0.39f), Fuse = new Vector2(0.102f, -0.39f);
        /// Parado, a turbina fica apagada (sem brasa nem faíscas): o fogo só aparece no uso.
        public static bool FuseLit = false;
        public static float Speed = 1f;
        /// Tempos do voo: acender, subir, sumido lá em cima, voltar pelo lado.
        public static float IgniteSeconds = 0.18f, RiseSeconds = 0.44f, AwaySeconds = 0.14f, ReturnSeconds = 0.42f;
        /// Quanto ele passa da borda do tabuleiro ao sair e ao voltar, e de quão acima do alvo ele entra (em casas).
        public static float ExitMargin = 3f, EntryRise = 1.0f;
        /// Pavio parado: uma faísca a cada tantos segundos, e o tamanho delas (em vezes a arte).
        public static float FuseSparkEvery = 0.04f, FuseSparkSize = 0.20f, FuseGlow = 0.22f;
        /// Cauda: tamanho do fogo (em casas), pontos da fita mágica e intervalo das faíscas soltas.
        public static float FlameLength = 1.7f, FlameWidth = 0.56f, TailEvery = 0.009f;
        public static int RibbonDots = 40;
        public static float RibbonStep = 0.0075f, RibbonSize = 0.46f;
        /// Estouro: quantos raios e o alcance deles (em casas por segundo).
        public static int BurstRays = 22;
        public static Vector2 BurstSpeed = new Vector2(7f, 11f);
        /// Giro + Giro: tempo crescendo com a aura azul antes de subir, e o tamanho que ele atinge.
        public static float SuperChargeSeconds = 0.62f, SuperScale = 1.5f;
        public static Color SuperBlue = new Color(0.20f, 0.58f, 1f);

        static bool loaded;
        static Sprite restSprite, discSprite, blobSprite, starSprite, ringSprite;
        static Shader glowShader;
        static readonly Dictionary<Texture, Material> glowByTexture = new Dictionary<Texture, Material>(), lightByTexture = new Dictionary<Texture, Material>();
        static readonly int ColorId = Shader.PropertyToID("_Color"), BlendId = Shader.PropertyToID("_Dst");
        static MaterialPropertyBlock paint;

        sealed class Bit
        {
            public SpriteRenderer drawn; public bool light, align, twinkle;
            public Vector2 position, velocity; public Color color, colorTo;
            public float gravity, drag, angle, spin, age, life, sizeFrom, sizeTo, stretch = 1f, fadeFrom = 0.4f, seed, shedEvery, shedTimer;
            public bool pop; public Color shedColor = Color.white;
        }
        readonly List<Bit> bits = new List<Bit>();

        SpriteRenderer view;
        System.Func<Sprite, Material> materialFor;
        Transform fxRoot;
        SpriteRenderer ember, emberStar, flameOuter, flameInner, flameHalo, auraBack, auraLight, auraStar, auraFront;
        bool super, returnOnly; float grown = 1f, auraTimer;
        SpriteRenderer[] ribbon;
        readonly List<Vector3> history = new List<Vector3>();      // x, y = posição do fundo do foguete; z = instante
        bool manual, flying, arrived, lifted;
        float manualDt, clock, sparkTimer, tailTimer, flightAge, unit;
        Vector3 basePosition, baseScale; Quaternion baseRotation;
        Vector2 from, target, entry; float topY;
        Color flightColor = Color.white;
        System.Action onHit;

        public static bool HasArt { get { Load(); return restSprite != null && glowShader != null; } }
        public static Sprite RestSprite { get { Load(); return restSprite; } }
        public static bool IsRest(Sprite sprite) => sprite != null && (sprite == restSprite || sprite == boardSprite);

        /// A mesma arte com outra largura (em unidades do desenho), para a peça do jogo: lá quem manda no tamanho é o
        /// sprite, não a escala. Vale como arte parada (IsRest).
        public static Sprite BoardSprite(float unitsWide)
        {
            Load();
            if (restSprite == null) return null;
            if (boardSprite != null && Mathf.Abs(boardWide - unitsWide) < 0.001f) return boardSprite;
            var texture = restSprite.texture;
            boardSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width / Mathf.Max(0.01f, unitsWide), 0, SpriteMeshType.FullRect);
            boardSprite.name = texture.name + " (peça)"; boardSprite.hideFlags = HideFlags.HideAndDontSave;
            boardWide = unitsWide;
            return boardSprite;
        }
        static Sprite boardSprite; static float boardWide;

        /// Duração do voo inteiro (acende, sobe, some, volta e estoura), em segundos.
        public static float FlightSeconds => (IgniteSeconds + RiseSeconds + AwaySeconds + ReturnSeconds) / Mathf.Max(0.01f, Speed);

        /// Liga o pavio aceso num desenho que mostra o foguete parado (no jogo: anda sozinho a cada quadro).
        public static FireworkRocket Attach(SpriteRenderer view)
        {
            if (view == null) return null;
            var rocket = view.GetComponent<FireworkRocket>();
            if (rocket == null) rocket = view.gameObject.AddComponent<FireworkRocket>();
            rocket.view = view;
            return rocket;
        }

        /// Para a janela de preview: a janela chama ManualStep(dt) em cada foguete. materialFor: o material que ela usa por textura.
        public static FireworkRocket Preview(SpriteRenderer view, System.Func<Sprite, Material> materialFor)
        {
            var rocket = Attach(view);
            if (rocket == null) return null;
            rocket.manual = true; rocket.materialFor = materialFor;
            return rocket;
        }

        public void ManualStep(float dt) { manualDt = dt; LateUpdate(); }

        /// O voo terminou (bateu no alvo) e as luzes já apagaram.
        public bool Finished => arrived && bits.Count == 0;

        /// Dispara: "visual" é o desenho do foguete (ele mesmo voa), "target" o alvo no mundo, "color" a cor da peça atingida,
        /// "cell" o tamanho de uma casa e "board" o retângulo do tabuleiro no mundo (ele sai por cima e volta pelo lado dele).
        public static void Launch(Transform visual, Vector3 target, Color color, float cell, Rect board, System.Action onHit = null) =>
            Launch(visual, target, color, cell, board, onHit, 0f);

        /// seconds maior que zero: o voo inteiro dura esse tempo (no jogo, o tempo do voo que o motor calculou).
        public static void Launch(Transform visual, Vector3 target, Color color, float cell, Rect board, System.Action onHit, float seconds)
        {
            if (visual == null) return;
            var drawn = visual.GetComponent<SpriteRenderer>();
            var rocket = visual.GetComponent<FireworkRocket>();
            if (rocket == null || rocket.view == null) rocket = drawn != null && IsRest(drawn.sprite) ? Attach(drawn) : null;
            if (rocket == null || rocket.flying) return;
            rocket.Begin(target, color, cell, board, onHit, 0, 0f);
            if (seconds > 0f) rocket.returnSeconds = Mathf.Max(0.2f, seconds * Mathf.Max(0.01f, Speed) - IgniteSeconds - RiseSeconds - AwaySeconds);
        }

        /// Giro + Giro, ida: cresce com uma aura azul forte, sobe reto deixando um rastro grosso e some por cima.
        /// onGone é chamado quando ele some (é a hora de soltar os pequenos com Return).
        public static void LaunchSuper(Transform visual, float cell, Rect board, System.Action onGone = null)
        {
            if (visual == null) return;
            var drawn = visual.GetComponent<SpriteRenderer>();
            var rocket = visual.GetComponent<FireworkRocket>();
            if (rocket == null || rocket.view == null) rocket = drawn != null && IsRest(drawn.sprite) ? Attach(drawn) : null;
            if (rocket == null || rocket.flying) return;
            rocket.Begin(visual.position, Color.white, cell, board, onGone, 1, 0f);
        }

        /// Giro + Giro, volta: um foguete pequeno (o tamanho é o do desenho) que só faz a volta pelo lado e estoura no alvo.
        /// delay: espera antes de aparecer, em segundos. cell menor que a casa deixa o fogo e o estouro proporcionais.
        public static void Return(Transform visual, Vector3 target, Color color, float cell, Rect board, System.Action onHit = null, float delay = 0f, float seconds = 0f)
        {
            if (visual == null) return;
            var drawn = visual.GetComponent<SpriteRenderer>();
            var rocket = visual.GetComponent<FireworkRocket>();
            if (rocket == null || rocket.view == null) rocket = drawn != null && IsRest(drawn.sprite) ? Attach(drawn) : null;
            if (rocket == null || rocket.flying) return;
            rocket.Begin(target, color, cell, board, onHit, 2, delay);
            if (seconds > 0f) rocket.returnSeconds = Mathf.Max(0.2f, seconds * Mathf.Max(0.01f, Speed));
        }

        // ---- para o jogo: o foguete voa num objeto próprio, e quem decide alvo e hora do impacto é o voo do motor

        float returnSeconds; bool autoDestroy;

        /// Some sozinho (objeto e luzes) quando o voo e o estouro terminarem.
        public void DestroyWhenDone() { autoDestroy = true; }
        public bool IsFlying => flying;

        /// O alvo mudou de lugar, ou o jogo trocou de alvo no meio do voo.
        public void Aim(Vector3 worldTarget)
        {
            if (!flying || super || fxRoot == null) return;
            target = fxRoot.InverseTransformPoint(worldTarget);
            if (flightAge < IgniteSeconds + RiseSeconds + AwaySeconds) entry.y = target.y + EntryRise * unit;
        }

        /// O jogo já acertou o alvo: estoura agora, onde o alvo está.
        public void FinishNow()
        {
            if (!flying) return;
            if (super) Gone(); else Arrive();
        }

        void Begin(Vector3 worldTarget, Color color, float cell, Rect board, System.Action hit, int mode, float delay)
        {
            Load();
            EnsureFx();
            flying = true; arrived = false; lifted = false; flightAge = 0f; tailTimer = 0f; history.Clear();
            basePosition = view.transform.localPosition; baseScale = view.transform.localScale; baseRotation = view.transform.localRotation;
            unit = cell / Mathf.Max(0.0001f, Mathf.Abs(fxRoot.lossyScale.x));
            from = basePosition;
            target = fxRoot.InverseTransformPoint(worldTarget);
            Vector2 low = fxRoot.InverseTransformPoint(new Vector3(board.xMin, board.yMin, worldTarget.z)), high = fxRoot.InverseTransformPoint(new Vector3(board.xMax, board.yMax, worldTarget.z));
            topY = Mathf.Max(low.y, high.y) + ExitMargin * unit;
            // volta pelo lado mais distante do alvo: a travessia fica mais longa e dá para ver
            var middle = (low.x + high.x) * 0.5f;
            var side = target.x > middle ? Mathf.Min(low.x, high.x) - ExitMargin * unit : Mathf.Max(low.x, high.x) + ExitMargin * unit;
            entry = new Vector2(side, target.y + EntryRise * unit);
            flightColor = new Color(color.r, color.g, color.b, 1f);
            onHit = hit;
            super = mode == 1; returnOnly = mode == 2; grown = super ? SuperScale : 1f; auraTimer = 0f; returnSeconds = ReturnSeconds;
            if (returnOnly) { flightAge = IgniteSeconds + RiseSeconds + AwaySeconds - Mathf.Max(0f, delay); lifted = true; view.enabled = false; }
            else Sound(super ? ChargeClip : LaunchClip, 1f, 0.08f);
        }

        // ---- sons (largada e estouro)

        const string AudioFolder = "Audio/Firework/";
        public const string LaunchClip = "firework_launch", BurstClip = "firework_burst", ChargeClip = "firework_charge";
        /// Fora do jogo (janela de preview) não há a fonte de som do jogo: quem toca é quem preencher isto.
        public static System.Action<AudioClip, float> PreviewSound;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        // gap: tempo mínimo entre dois toques do mesmo som (vários foguetes juntos são um som só).
        static void Sound(string clip, float volume, float gap)
        {
            var now = Time.realtimeSinceStartup;
            if (lastPlayed.TryGetValue(clip, out var last) && now - last >= 0f && now - last < gap) return;
            if (!clips.TryGetValue(clip, out var audio) || audio == null) clips[clip] = audio = Resources.Load<AudioClip>(AudioFolder + clip);
            if (audio == null) return;
            lastPlayed[clip] = now;
            if (!Application.isPlaying) { PreviewSound?.Invoke(audio, volume); return; }
            var sound = SoundBase.Instance;
            var source = sound != null ? sound.GetComponent<AudioSource>() : null;
            if (source != null) source.PlayOneShot(audio, volume * Mathf.Clamp01(ParcelSoundEffects.Volume));
        }

        // ---- artes e materiais

        static void Load()
        {
            if (loaded && restSprite != null) return;
            loaded = true;
            restSprite = Make(Resources.Load<Texture2D>(Folder + "rest"));
            var shader = Shader.Find("RoyalAves/PotionGlow");
            glowShader = shader != null ? shader : Resources.Load<Shader>("Shaders/PotionGlow");
            discSprite = Draw(64, (x, y) => { var a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return a * a; });
            blobSprite = Draw(64, (x, y) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.40f, 1f, Mathf.Sqrt(x * x + y * y))));
            starSprite = Draw(64, (x, y) =>
            {
                float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                var rays = Mathf.Exp(-(ax * 5f + ay * 42f)) + Mathf.Exp(-(ax * 42f + ay * 5f));
                return Mathf.Clamp01((rays + Mathf.Exp(-(x * x + y * y) * 60f)) * Mathf.Clamp01(1.15f - Mathf.Sqrt(x * x + y * y)));
            });
            ringSprite = Draw(128, (x, y) => { var d = (Mathf.Sqrt(x * x + y * y) - 0.80f) / 0.075f; return Mathf.Exp(-d * d); });
        }

        // As mesmas luzes para outros efeitos da família (ComboWhirl: o giro com vento e fogo).
        internal static Sprite DiscArt { get { Load(); return discSprite; } }
        internal static Sprite BlobArt { get { Load(); return blobSprite; } }
        internal static Sprite StarArt { get { Load(); return starSprite; } }
        internal static Material LightMaterial(Sprite sprite, bool add) { Load(); return Glow(sprite, add); }
        internal static void Tint(SpriteRenderer drawn, Color color) => Paint(drawn, color);
        internal static Color MagicColor(float h) => Magic(h);

        // Sprite com 1 unidade de largura, para o tamanho sair direto da escala.
        static Sprite Make(Texture2D texture)
        {
            if (texture == null) return null;
            texture.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width, 0, SpriteMeshType.FullRect);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Textura branca com o alfa dado por shape(x, y), x e y de -1 a 1.
        static Sprite Draw(int size, System.Func<float, float, float> shape)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(shape((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f)));
            texture.SetPixels(pixels); texture.Apply();
            return Make(texture);
        }

        // Material das luzes, um por textura. add: soma luz; senão, cor por cima.
        static Material Glow(Sprite sprite, bool add)
        {
            if (sprite == null || glowShader == null) return null;
            var byTexture = add ? lightByTexture : glowByTexture;
            if (byTexture.TryGetValue(sprite.texture, out var made) && made != null) return made;
            made = new Material(glowShader) { name = add ? "Firework light" : "Firework glow", hideFlags = HideFlags.HideAndDontSave, mainTexture = sprite.texture };
            made.SetFloat(BlendId, add ? 1f : 10f);
            byTexture[sprite.texture] = made;
            return made;
        }

        // A cor das luzes vai direto no material (a cor do SpriteRenderer não chega ao shader delas).
        static void Paint(SpriteRenderer drawn, Color color)
        {
            if (paint == null) paint = new MaterialPropertyBlock();
            drawn.GetPropertyBlock(paint);
            paint.SetColor(ColorId, color);
            drawn.SetPropertyBlock(paint);
        }

        static Color Bright(Color color, float white) { var c = Color.Lerp(color, Color.white, white); c.a = 1f; return c; }

        void EnsureFx()
        {
            if (fxRoot != null) return;
            fxRoot = new GameObject("Fogo de artifício (efeito)") { hideFlags = HideFlags.DontSave }.transform;
            fxRoot.SetParent(view != null ? view.transform.parent : transform.parent, false);
        }

        SpriteRenderer Light(string label, Sprite sprite, bool add, int orderOffset)
        {
            var holder = new GameObject(label) { hideFlags = HideFlags.DontSave };
            holder.transform.SetParent(fxRoot, false);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            drawn.sharedMaterial = Glow(sprite, add);
            drawn.sortingLayerID = view.sortingLayerID; drawn.sortingOrder = view.sortingOrder + orderOffset; drawn.maskInteraction = view.maskInteraction;
            drawn.enabled = false;      // só aparece depois de receber tamanho e cor
            return drawn;
        }

        Bit Add(Sprite sprite, bool add, Vector2 position, Color color, float sizeFrom, float sizeTo, float life, int orderOffset)
        {
            var drawn = Light("Luz", sprite, add, orderOffset);
            var bit = new Bit { drawn = drawn, position = position, color = color, colorTo = color, sizeFrom = sizeFrom, sizeTo = sizeTo, life = life, seed = Random.value * 40f };
            bits.Add(bit);
            return bit;
        }

        // Ponto da arte (fração do lado, a partir do centro) no espaço do efeito.
        Vector2 Point(Vector2 art)
        {
            var sprite = view.sprite;
            var side = sprite.rect.width / sprite.pixelsPerUnit;
            Vector3 centre = (sprite.rect.size * 0.5f - sprite.pivot) / sprite.pixelsPerUnit;
            return fxRoot.InverseTransformPoint(view.transform.TransformPoint(centre + (Vector3)(art * side)));
        }

        // Lado da arte no espaço do efeito.
        float Side()
        {
            var sprite = view.sprite;
            return sprite.rect.width / sprite.pixelsPerUnit * Mathf.Abs(view.transform.lossyScale.x) / Mathf.Max(0.0001f, Mathf.Abs(fxRoot.lossyScale.x));
        }

        static readonly Color Gold = new Color(1f, 0.74f, 0.10f), Orange = new Color(1f, 0.48f, 0.08f), Pink = new Color(1f, 0.22f, 0.62f),
            Cyan = new Color(0.12f, 0.80f, 1f), Violet = new Color(0.58f, 0.30f, 1f);

        static Color Magic(float h)
        {
            h = Mathf.Repeat(h, 1f) * 4f;
            var k = (int)h; var f = h - k;
            var a = k == 0 ? Gold : k == 1 ? Pink : k == 2 ? Violet : Cyan;
            var b = k == 0 ? Pink : k == 1 ? Violet : k == 2 ? Cyan : Gold;
            return Color.Lerp(a, b, f);
        }

        // ---- parado: pavio aceso

        void StepIdle(float dt)
        {
            if (!FuseLit)
            {
                if (ember != null) { ember.enabled = false; emberStar.enabled = false; }
                return;
            }
            var side = Side();
            var tip = Point(Fuse);
            var flicker = 0.75f + 0.25f * Mathf.Sin(clock * 37f) * Mathf.Sin(clock * 23f + 1.3f);
            if (ember == null) { ember = Light("Brasa do pavio", discSprite, true, 1); emberStar = Light("Brilho do pavio", starSprite, true, 1); }
            ember.enabled = emberStar.enabled = true;
            ember.transform.localPosition = new Vector3(tip.x, tip.y, -0.002f);
            ember.transform.localScale = Vector3.one * (FuseGlow * side * (0.8f + 0.3f * flicker));
            Paint(ember, new Color(1f, 0.62f, 0.16f, 0.85f * flicker * view.color.a));
            emberStar.transform.localPosition = new Vector3(tip.x, tip.y, -0.0022f);
            emberStar.transform.localRotation = Quaternion.Euler(0f, 0f, clock * 140f);
            emberStar.transform.localScale = Vector3.one * (FuseGlow * 1.25f * side * (0.55f + 0.45f * flicker));
            Paint(emberStar, new Color(1f, 0.95f, 0.75f, flicker * view.color.a));

            sparkTimer += dt;
            while (sparkTimer >= FuseSparkEvery)
            {
                sparkTimer -= FuseSparkEvery;
                // saem para o lado de fora do pavio (contra o bico), em leque, e caem
                var away = Quaternion.Euler(0f, 0f, AxisAngle + 180f + Random.Range(-70f, 70f)) * Vector3.right;
                var direction = (Vector2)(view.transform.rotation * away);
                var star = Random.value < 0.55f;
                var spark = Add(star ? starSprite : blobSprite, star, tip + Random.insideUnitCircle * 0.02f * side,
                    Random.value < 0.5f ? Bright(Gold, 0.5f) : Bright(Orange, 0.2f), FuseSparkSize * side * Random.Range(0.6f, 1.2f) * (star ? 1.5f : 0.5f), 0.01f * side, Random.Range(0.28f, 0.52f), 1);
                spark.colorTo = Orange;
                spark.velocity = direction * Random.Range(0.5f, 1.5f) * side; spark.gravity = 2.2f * side; spark.drag = 1.5f;
                spark.spin = Random.Range(-360f, 360f); spark.twinkle = star;
            }
        }

        void HideIdle()
        {
            if (ember != null) ember.enabled = false;
            if (emberStar != null) emberStar.enabled = false;
        }

        // ---- voo

        Vector2 ReturnPoint(float e)
        {
            // entra pelo lado um pouco acima do alvo e desce de leve até ele
            var bend = new Vector2(Mathf.Lerp(entry.x, target.x, 0.6f), target.y + EntryRise * unit * 0.15f);
            return (1f - e) * (1f - e) * entry + 2f * (1f - e) * e * bend + e * e * target;
        }

        void StepFlight(float dt)
        {
            flightAge += dt;
            HideIdle();
            float ignite = IgniteSeconds, rise = RiseSeconds, away = AwaySeconds, back = returnSeconds > 0f ? returnSeconds : ReturnSeconds;
            var t = flightAge;
            if (super)
            {
                if (t < SuperChargeSeconds) { StepCharge(t / SuperChargeSeconds, dt); return; }
                t -= SuperChargeSeconds;
            }
            Vector2 position; Vector2 direction; float scale; var visible = true; var power = 1f;
            if (returnOnly && t < ignite + rise + away)
            {
                position = entry; direction = Vector2.right; scale = 1f; visible = false;
                history.Clear();
            }
            else if (t < ignite)
            {
                // acende: vira o bico para cima, agacha um pouco e o fogo cresce
                var u = t / ignite;
                var dip = Mathf.Sin(u * Mathf.PI);
                position = from + Vector2.down * (0.10f * unit * dip);
                var turned = Mathf.Lerp(AxisAngle, 90f, Mathf.SmoothStep(0f, 1f, u));
                direction = new Vector2(Mathf.Cos(turned * Mathf.Deg2Rad), Mathf.Sin(turned * Mathf.Deg2Rad));
                scale = 1f + 0.10f * dip;
                power = 0.35f + 0.65f * u;
            }
            else if (t < ignite + rise)
            {
                // sobe em linha reta, acelerando, até sumir por cima do tabuleiro
                if (!lifted) { lifted = true; LiftOff(); if (super) Sound(LaunchClip, 1f, 0.08f); }
                var u = (t - ignite) / rise;
                position = new Vector2(from.x, Mathf.Lerp(from.y, topY, u * u * (0.35f + 0.65f * u)));
                direction = Vector2.up;
                scale = 1f + 0.12f * u;
            }
            else if (t < ignite + rise + away)
            {
                if (super) { Gone(); return; }
                position = new Vector2(from.x, topY); direction = Vector2.up; scale = 1f; visible = false;
                history.Clear();
            }
            else if (t < ignite + rise + away + back)
            {
                // volta pelo lado, na altura do alvo
                var u = (t - ignite - rise - away) / back;
                var e = Mathf.Pow(u, 0.9f);
                position = ReturnPoint(e);
                var ahead = ReturnPoint(Mathf.Min(1f, e + 0.02f)) - ReturnPoint(Mathf.Max(0f, e - 0.02f));
                direction = ahead.sqrMagnitude > 1e-8f ? ahead.normalized : Vector2.right;
                scale = 1.12f - 0.12f * u;
            }
            else
            {
                Arrive();
                return;
            }

            view.enabled = visible;
            view.transform.localPosition = new Vector3(position.x, position.y, basePosition.z);
            view.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - AxisAngle);
            view.transform.localScale = baseScale * (scale * grown);
            StepTail(dt, visible, direction, power * (super ? 1.3f : 1f));
            if (super || returnOnly) StepAura(dt, visible ? (super ? 1f : 0.7f) : 0f);
        }

        // Fogo colado no fundo do foguete, fita mágica atrás dele e faíscas soltas.
        void StepTail(float dt, bool visible, Vector2 direction, float power)
        {
            if (flameOuter == null)
            {
                flameHalo = Light("Clarão do fogo", discSprite, true, -1);
                flameOuter = Light("Fogo", blobSprite, false, -1);
                flameInner = Light("Miolo do fogo", blobSprite, false, -1);
                ribbon = new SpriteRenderer[RibbonDots];
                for (var i = 0; i < ribbon.Length; i++) ribbon[i] = Light("Fita mágica", blobSprite, false, -2);
            }
            flameHalo.enabled = flameOuter.enabled = flameInner.enabled = visible;
            if (!visible) { foreach (var dot in ribbon) dot.enabled = false; return; }

            var tail = Point(Tail);
            var back = -direction;
            var angle = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
            var flicker = 0.85f + 0.15f * Mathf.Sin(clock * 61f) * Mathf.Sin(clock * 37f + 0.7f);
            var length = FlameLength * unit * power * flicker;
            void Flame(SpriteRenderer drawn, float longK, float wideK, Color color, float depth)
            {
                drawn.transform.localPosition = (Vector3)(tail + back * (length * longK * 0.36f)) + new Vector3(0f, 0f, depth);
                drawn.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                drawn.transform.localScale = new Vector3(length * longK, FlameWidth * unit * wideK * (0.9f + 0.1f * flicker), 1f);
                Paint(drawn, color);
            }
            var blue = super || returnOnly;
            Flame(flameOuter, 1f, 1f, blue ? new Color(0.14f, 0.46f, 1f, 0.95f) : new Color(1f, 0.42f, 0.06f, 0.95f), 0.0012f);
            Flame(flameInner, 0.62f, 0.55f, blue ? new Color(0.84f, 0.97f, 1f, 1f) : new Color(1f, 0.93f, 0.55f, 1f), 0.0010f);
            flameHalo.transform.localPosition = (Vector3)(tail + back * (length * 0.2f)) + new Vector3(0f, 0f, 0.0014f);
            flameHalo.transform.localScale = Vector3.one * (unit * 1.5f * power);
            Paint(flameHalo, blue ? new Color(0.30f, 0.66f, 1f, 0.7f * flicker) : new Color(1f, 0.55f, 0.15f, 0.55f * flicker));

            // fita mágica: pontos pelo caminho já percorrido, afinando e mudando de cor
            history.Add(new Vector3(tail.x, tail.y, clock));
            var step = RibbonStep * (super ? 2.2f : 1f); var thick = super ? 2.2f : 1f;      // Giro + Giro: rastro mais comprido e grosso
            while (history.Count > 2 && clock - history[1].z > RibbonDots * step + 0.05f) history.RemoveAt(0);
            for (var i = 0; i < ribbon.Length; i++)
            {
                var dot = ribbon[i];
                var when = clock - (i + 1) * step;
                if (history.Count < 2 || when < history[0].z) { dot.enabled = false; continue; }
                var at = Sample(when);
                var k = i / (float)(ribbon.Length - 1);
                dot.enabled = true;
                dot.transform.localPosition = new Vector3(at.x, at.y, 0.0016f + 0.00002f * i);
                dot.transform.localScale = Vector3.one * (RibbonSize * thick * unit * (1f - 0.85f * k) * (0.6f + 0.4f * power));
                var color = blue ? Color.Lerp(new Color(0.88f, 0.98f, 1f), Color.Lerp(Cyan, Violet, 0.5f + 0.5f * Mathf.Sin(k * 5f - clock * 7f)), Mathf.Clamp01(k * 2.6f))
                    : Color.Lerp(Bright(Gold, 0.35f), Magic(k * 0.75f + clock * 0.9f), Mathf.Clamp01(k * 2.2f));
                color.a = (1f - k) * 0.9f;
                Paint(dot, color);
            }

            // faíscas soltas: brasas do fogo e estrelas de magia
            tailTimer += dt;
            while (tailTimer >= TailEvery)
            {
                tailTimer -= TailEvery;
                var across = new Vector2(-back.y, back.x);
                var coal = Add(blobSprite, false, tail + back * Random.Range(0f, 0.3f) * unit + across * Random.Range(-0.10f, 0.10f) * unit,
                    blue ? Bright(Cyan, Random.Range(0.2f, 0.7f)) : Bright(Orange, Random.Range(0.1f, 0.5f)), Random.Range(0.20f, 0.34f) * unit, 0.03f * unit, Random.Range(0.22f, 0.40f), -1);
                coal.colorTo = blue ? Violet : new Color(0.95f, 0.16f, 0.06f);
                coal.velocity = (back * Random.Range(0.8f, 2.4f) + across * Random.Range(-0.7f, 0.7f)) * unit; coal.drag = 2.5f; coal.gravity = 1.2f * unit;
                var star = Add(starSprite, true, tail + back * Random.Range(0f, 0.25f) * unit + across * Random.Range(-0.16f, 0.16f) * unit,
                    blue ? Bright(Random.value < 0.6f ? Cyan : Violet, Random.Range(0.3f, 0.8f)) : Bright(Magic(Random.value), 0.35f), Random.Range(0.34f, 0.62f) * unit, 0.04f * unit, Random.Range(0.40f, 0.75f), 0);
                star.velocity = (back * Random.Range(0.2f, 1.0f) + across * Random.Range(-0.9f, 0.9f)) * unit; star.drag = 2f; star.gravity = 0.6f * unit;
                star.spin = Random.Range(-300f, 300f); star.twinkle = true; star.fadeFrom = 0.2f;
                if (!super) continue;
                // coluna de magia que fica no ar depois que ele passa
                var mist = Add(blobSprite, false, tail + across * Random.Range(-0.12f, 0.12f) * unit, Color.Lerp(Cyan, Color.white, Random.Range(0.2f, 0.6f)), Random.Range(0.50f, 0.78f) * unit, 0.06f * unit, Random.Range(0.50f, 0.80f), -2);
                mist.colorTo = Violet; mist.velocity = across * Random.Range(-0.35f, 0.35f) * unit; mist.fadeFrom = 0.15f;
                var glint = Add(starSprite, true, tail + across * Random.Range(-0.4f, 0.4f) * unit, Bright(Cyan, 0.7f), Random.Range(0.45f, 0.85f) * unit, 0.05f * unit, Random.Range(0.55f, 0.95f), 0);
                glint.velocity = across * Random.Range(-0.8f, 0.8f) * unit; glint.drag = 2f; glint.spin = Random.Range(-240f, 240f); glint.twinkle = true; glint.fadeFrom = 0.3f;
            }
        }

        // ---- Giro + Giro: aura azul e carga

        static float OutBack(float u) { const float s = 1.9f; u -= 1f; return 1f + u * u * ((s + 1f) * u + s); }

        // Cresce no lugar, tremendo de leve no fim, com a aura azul acendendo e estrelas sendo puxadas para ele.
        void StepCharge(float u, float dt)
        {
            var shake = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u)) * 0.035f * unit;
            var jitter = new Vector2(Mathf.Sin(clock * 91f), Mathf.Sin(clock * 73f + 1.1f)) * shake;
            view.enabled = true;
            view.transform.localPosition = new Vector3(from.x + jitter.x, from.y + jitter.y, basePosition.z);
            view.transform.localRotation = baseRotation;
            view.transform.localScale = baseScale * Mathf.LerpUnclamped(1f, SuperScale, OutBack(Mathf.Clamp01(u / 0.8f)));
            StepAura(dt, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.6f)));
            if (u < 0.85f && Random.value < dt / 0.012f)
            {
                var angle = Random.value * Mathf.PI * 2f; var far = Random.Range(1.0f, 1.6f) * unit;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var pulled = Add(starSprite, true, from + outward * far, Bright(Random.value < 0.6f ? Cyan : Violet, 0.6f), 0.5f * unit, 0.12f * unit, 0.26f, 2);
                pulled.velocity = -outward * (far / 0.26f) * 1.6f + new Vector2(-outward.y, outward.x) * 1.5f * unit; pulled.drag = 2.4f; pulled.twinkle = true; pulled.fadeFrom = 0.7f;
            }
        }

        void StepAura(float dt, float strength)
        {
            if (auraBack == null)
            {
                auraLight = Light("Aura (luz)", discSprite, true, -1);
                auraStar = Light("Aura (estrela)", starSprite, true, -1);
                auraBack = Light("Aura", discSprite, false, -1);
                auraFront = Light("Aura (miolo)", blobSprite, false, -1);
            }
            var on = strength > 0.01f && view.enabled;
            auraBack.enabled = auraLight.enabled = auraStar.enabled = auraFront.enabled = on;
            if (!on) return;
            var side = Side();
            Vector3 centre = Point(Vector2.zero);
            var pulse = 0.82f + 0.18f * Mathf.Sin(clock * 21f);
            void Put(SpriteRenderer drawn, float size, Color color, float depth)
            {
                drawn.transform.localPosition = centre + new Vector3(0f, 0f, depth);
                drawn.transform.localScale = Vector3.one * (size * side);
                color.a *= strength; Paint(drawn, color);
            }
            Put(auraLight, 3.3f * pulse, new Color(0.30f, 0.66f, 1f, 0.75f), 0.0022f);
            Put(auraBack, 2.8f * (0.94f + 0.06f * pulse), new Color(SuperBlue.r, SuperBlue.g, SuperBlue.b, 0.95f), 0.0020f);
            Put(auraStar, 3.6f * pulse, new Color(0.72f, 0.92f, 1f, 0.85f), 0.0018f);
            auraStar.transform.localRotation = Quaternion.Euler(0f, 0f, clock * 95f);
            Put(auraFront, 1.75f * (0.95f + 0.05f * pulse), new Color(0.10f, 0.42f, 1f, 0.55f), 0.0019f);
            auraTimer += dt;
            while (auraTimer >= 0.022f)
            {
                auraTimer -= 0.022f;
                var around = Random.insideUnitCircle.normalized;
                var spark = Add(starSprite, true, (Vector2)centre + around * Random.Range(0.3f, 0.75f) * side, Bright(Random.value < 0.7f ? Cyan : Violet, Random.Range(0.4f, 0.9f)),
                    Random.Range(0.28f, 0.50f) * side, 0.04f * side, Random.Range(0.30f, 0.55f), 2);
                spark.velocity = (around * Random.Range(0.3f, 1.0f) + Vector2.up * Random.Range(0.4f, 1.2f)) * side; spark.drag = 2f; spark.spin = Random.Range(-300f, 300f); spark.twinkle = true; spark.color.a = strength;
            }
        }

        void HideAura()
        {
            if (auraBack != null) auraBack.enabled = auraLight.enabled = auraStar.enabled = auraFront.enabled = false;
        }

        // O foguete grande sumiu por cima: avisa quem lançou (os pequenos voltam em seguida) e apaga as luzes dele.
        void Gone()
        {
            flying = false; arrived = true;
            view.enabled = false;
            view.transform.localPosition = basePosition; view.transform.localRotation = baseRotation; view.transform.localScale = baseScale;
            if (flameOuter != null)
            {
                flameHalo.enabled = flameOuter.enabled = flameInner.enabled = false;
                foreach (var dot in ribbon) dot.enabled = false;
            }
            HideAura();
            var gone = onHit; onHit = null;
            gone?.Invoke();
        }

        // Largada: clarão no chão, anel achatado e um chafariz de faíscas para os lados e para baixo, como rojão saindo.
        void LiftOff()
        {
            var ground = from + Vector2.down * 0.30f * unit;
            var flash = Add(discSprite, true, ground, Bright(Gold, 0.6f), 0.6f * unit, 2.6f * unit, 0.24f, 2);
            flash.fadeFrom = 0f;
            var ring = Add(ringSprite, false, ground, Bright(Gold, 0.2f), 0.3f * unit, 2.2f * unit, 0.34f, -1);
            ring.fadeFrom = 0.1f;
            var puff = Add(ringSprite, true, ground, Bright(Orange, 0.3f), 0.2f * unit, 1.5f * unit, 0.26f, -1);
            puff.fadeFrom = 0.1f;
            for (var i = 0; i < 26; i++)
            {
                // leque aberto para os dois lados, com um pouco para cima
                var angle = (i % 2 == 0 ? Random.Range(-35f, 40f) : Random.Range(140f, 215f));
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector3.right);
                var tint = i % 3 == 0 ? Magic(Random.value) : i % 3 == 1 ? Gold : Orange;
                var streak = Add(blobSprite, false, ground + direction * 0.1f * unit, Bright(tint, 0.1f), Random.Range(0.16f, 0.28f) * unit, 0.03f * unit, Random.Range(0.35f, 0.65f), 1);
                streak.velocity = direction * Random.Range(2.5f, 6.5f) * unit; streak.drag = 4f; streak.gravity = 3f * unit; streak.align = true; streak.stretch = 3f; streak.fadeFrom = 0.4f;
                var star = Add(starSprite, true, ground + direction * 0.1f * unit, Bright(tint, 0.6f), Random.Range(0.30f, 0.55f) * unit, 0.05f * unit, streak.life, 2);
                star.velocity = streak.velocity; star.drag = streak.drag; star.gravity = streak.gravity; star.spin = Random.Range(-240f, 240f); star.twinkle = true; star.fadeFrom = 0.5f;
            }
        }

        Vector2 Sample(float when)
        {
            for (var i = history.Count - 1; i > 0; i--)
            {
                if (history[i - 1].z > when) continue;
                var span = history[i].z - history[i - 1].z;
                return Vector2.Lerp(history[i - 1], history[i], span > 1e-6f ? (when - history[i - 1].z) / span : 0f);
            }
            return history[0];
        }

        void Arrive()
        {
            flying = false; arrived = true;
            view.enabled = false;
            view.transform.localPosition = basePosition; view.transform.localRotation = baseRotation; view.transform.localScale = baseScale;
            if (flameOuter != null)
            {
                flameHalo.enabled = flameOuter.enabled = flameInner.enabled = false;
                foreach (var dot in ribbon) dot.enabled = false;
            }
            HideAura();
            Burst(target, flightColor);
            Sound(BurstClip, 1f, 0.06f);
            var hit = onHit; onHit = null;
            hit?.Invoke();
        }

        // Estouro de fogo de artifício, em camadas: clarão e estrela de luz no centro, véu de cor, anéis, uma coroa de raios
        // finos que largam purpurina e terminam num estalo, uma coroa menor por dentro, uma segunda flor atrasada e a
        // purpurina que fica caindo.
        void Burst(Vector2 centre, Color color)
        {
            var flash = Add(discSprite, true, centre, Bright(color, 0.55f), 1.0f * unit, 3.8f * unit, 0.22f, 2);
            flash.fadeFrom = 0f;
            var veil = Add(discSprite, false, centre, new Color(color.r, color.g, color.b, 0.55f), 1.4f * unit, 3.4f * unit, 0.55f, 0);
            veil.fadeFrom = 0.1f;
            // estrela de luz: duas cruzes, uma girando para cada lado
            var flare = Add(starSprite, true, centre, Bright(Gold, 0.75f), 1.4f * unit, 5.2f * unit, 0.36f, 3);
            flare.spin = 70f; flare.fadeFrom = 0.15f;
            var cross = Add(starSprite, true, centre, Bright(color, 0.5f), 1.0f * unit, 3.6f * unit, 0.42f, 3);
            cross.angle = 45f; cross.spin = -90f; cross.fadeFrom = 0.15f;
            var ring = Add(ringSprite, false, centre, Bright(color, 0.2f), 0.5f * unit, 3.8f * unit, 0.42f, 1);
            ring.fadeFrom = 0.15f;
            var gold = Add(ringSprite, true, centre, Bright(Gold, 0.3f), 0.3f * unit, 2.6f * unit, 0.30f, 1);
            gold.fadeFrom = 0.1f;

            var second = Magic(Random.value);
            // coroa de fora: raios finos e compridos, com cabeça de luz, purpurina pelo caminho e estalo no fim
            for (var i = 0; i < BurstRays; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, 360f * (i + Random.Range(-0.25f, 0.25f)) / BurstRays) * Vector3.right);
                var tint = i % 2 == 0 ? color : Gold;
                var speed = Random.Range(BurstSpeed.x, BurstSpeed.y) * unit;
                var ray = Add(blobSprite, false, centre + direction * 0.15f * unit, Bright(tint, 0f), Random.Range(0.12f, 0.16f) * unit, 0.04f * unit, Random.Range(0.60f, 0.90f), 1);
                ray.colorTo = Bright(tint, 0.35f);
                ray.velocity = direction * speed; ray.drag = 4.4f; ray.gravity = 2.4f * unit; ray.align = true; ray.stretch = 7f; ray.fadeFrom = 0.55f;
                var head = Add(starSprite, true, ray.position, Bright(tint, 0.65f), Random.Range(0.40f, 0.56f) * unit, 0.10f * unit, ray.life, 2);
                head.velocity = ray.velocity; head.drag = ray.drag; head.gravity = ray.gravity; head.spin = Random.Range(-240f, 240f); head.twinkle = true; head.fadeFrom = 0.6f;
                head.shedEvery = 0.05f; head.shedTimer = Random.value * 0.05f; head.pop = true; head.shedColor = tint;
            }
            // coroa de dentro: mais curta, em outra cor
            var inner = Mathf.Max(8, BurstRays / 2);
            for (var i = 0; i < inner; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, 360f * (i + 0.5f + Random.Range(-0.2f, 0.2f)) / inner) * Vector3.right);
                var speed = Random.Range(BurstSpeed.x, BurstSpeed.y) * 0.5f * unit;
                var ray = Add(blobSprite, false, centre + direction * 0.1f * unit, Bright(second, 0f), Random.Range(0.10f, 0.14f) * unit, 0.03f * unit, Random.Range(0.45f, 0.70f), 1);
                ray.velocity = direction * speed; ray.drag = 4.4f; ray.gravity = 2.0f * unit; ray.align = true; ray.stretch = 6f; ray.fadeFrom = 0.5f;
                var head = Add(starSprite, true, ray.position, Bright(second, 0.6f), Random.Range(0.30f, 0.42f) * unit, 0.06f * unit, ray.life, 2);
                head.velocity = ray.velocity; head.drag = ray.drag; head.gravity = ray.gravity; head.spin = Random.Range(-240f, 240f); head.twinkle = true; head.fadeFrom = 0.55f;
            }
            // segunda flor, um instante depois: estrelas que abrem devagar
            for (var i = 0; i < 12; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, 30f * i + 15f) * Vector3.right);
                var bloom = Add(starSprite, true, centre + direction * 0.5f * unit, Bright(i % 2 == 0 ? Pink : Cyan, 0.45f), 0.75f * unit, 0.10f * unit, Random.Range(0.45f, 0.60f), 2);
                bloom.age = -0.16f; bloom.velocity = direction * Random.Range(2.4f, 3.2f) * unit; bloom.drag = 3.5f; bloom.gravity = 1.0f * unit;
                bloom.spin = Random.Range(-160f, 160f); bloom.twinkle = true; bloom.fadeFrom = 0.3f;
            }
            // purpurina que fica caindo
            for (var i = 0; i < 26; i++)
            {
                var dust = Add(starSprite, true, centre + Random.insideUnitCircle * 2.1f * unit, Bright(i % 3 == 0 ? color : i % 3 == 1 ? Gold : second, 0.6f),
                    Random.Range(0.22f, 0.44f) * unit, 0.03f * unit, Random.Range(0.55f, 1.0f), 2);
                dust.age = -Random.Range(0.12f, 0.50f); dust.velocity = Vector2.down * Random.Range(0.2f, 0.7f) * unit; dust.gravity = 0.9f * unit;
                dust.spin = Random.Range(-200f, 200f); dust.twinkle = true; dust.fadeFrom = 0.2f;
            }
        }

        // Purpurina que a cabeça de um raio larga pelo caminho.
        void Glitter(Bit from)
        {
            var dust = Add(starSprite, true, from.position + Random.insideUnitCircle * 0.05f * unit, Bright(from.shedColor, Random.Range(0.4f, 0.8f)),
                Random.Range(0.16f, 0.30f) * unit, 0.02f * unit, Random.Range(0.35f, 0.65f), 1);
            dust.velocity = from.velocity * 0.12f + Random.insideUnitCircle * 0.3f * unit; dust.gravity = 1.1f * unit;
            dust.spin = Random.Range(-240f, 240f); dust.twinkle = true; dust.fadeFrom = 0.2f;
        }

        // Estalo no fim de um raio.
        void Pop(Bit from)
        {
            var pop = Add(starSprite, true, from.position, Bright(from.shedColor, 0.7f), 0.20f * unit, 0.75f * unit, 0.20f, 2);
            pop.spin = Random.Range(-120f, 120f); pop.fadeFrom = 0.2f;
        }

        // ---- passo

        void StepBits(float dt)
        {
            for (var i = bits.Count - 1; i >= 0; i--)
            {
                var bit = bits[i];
                if (bit.drawn == null) { bits.RemoveAt(i); continue; }
                bit.age += dt;
                if (bit.age < 0f) continue;      // ainda não acendeu
                var t = Mathf.Clamp01(bit.age / bit.life);
                if (t >= 1f) { if (bit.pop) Pop(bit); Remove(bit.drawn); bits.RemoveAt(i); continue; }
                bit.velocity *= Mathf.Exp(-bit.drag * dt);
                bit.velocity.y -= bit.gravity * dt;
                bit.position += bit.velocity * dt;
                if (bit.shedEvery > 0f && t < 0.75f)
                {
                    bit.shedTimer += dt;
                    while (bit.shedTimer >= bit.shedEvery) { bit.shedTimer -= bit.shedEvery; Glitter(bit); }
                }
                if (bit.align && bit.velocity.sqrMagnitude > 1e-6f) bit.angle = Mathf.Atan2(bit.velocity.y, bit.velocity.x) * Mathf.Rad2Deg;
                else bit.angle += bit.spin * dt;
                var depth = bit.drawn.transform.localPosition.z;
                bit.drawn.transform.localPosition = new Vector3(bit.position.x, bit.position.y, depth);
                bit.drawn.transform.localRotation = Quaternion.Euler(0f, 0f, bit.angle);
                var size = Mathf.Lerp(bit.sizeFrom, bit.sizeTo, 1f - (1f - t) * (1f - t));
                if (bit.twinkle) size *= 0.65f + 0.35f * Mathf.Sin(bit.age * 38f + bit.seed);
                bit.drawn.transform.localScale = new Vector3(size * bit.stretch, size, 1f);
                var color = Color.Lerp(bit.color, bit.colorTo, t);
                color.a *= 1f - Mathf.InverseLerp(bit.fadeFrom, 1f, t);
                Paint(bit.drawn, color);
                if (!bit.drawn.enabled) bit.drawn.enabled = true;
            }
        }

        static void Remove(SpriteRenderer drawn)
        {
            if (drawn == null) return;
            if (Application.isPlaying) Destroy(drawn.gameObject); else DestroyImmediate(drawn.gameObject);
        }

        void LateUpdate()
        {
            var dt = (manual ? manualDt : Time.deltaTime) * Speed; manualDt = 0f;
            clock += dt;
            if (fxRoot != null) StepBits(dt);
            Load();
            if (view == null) view = GetComponent<SpriteRenderer>();
            if (view == null) return;
            if (flying) { StepFlight(dt); return; }
            if (autoDestroy && Finished && Application.isPlaying) { Destroy(gameObject); return; }
            if (!view.enabled || !view.gameObject.activeInHierarchy || !IsRest(view.sprite) || glowShader == null) { HideIdle(); return; }
            EnsureFx();
            StepIdle(dt);
        }

        void ClearFx()
        {
            bits.Clear();
            ember = emberStar = flameOuter = flameInner = flameHalo = auraBack = auraLight = auraStar = auraFront = null; ribbon = null;
            if (fxRoot == null) return;
            if (Application.isPlaying) Destroy(fxRoot.gameObject); else DestroyImmediate(fxRoot.gameObject);
            fxRoot = null;
        }

        void OnDisable()
        {
            if (flying && view != null) { view.transform.localPosition = basePosition; view.transform.localRotation = baseRotation; view.transform.localScale = baseScale; }
            flying = false;
            ClearFx();
        }

        void OnDestroy() { ClearFx(); }
    }
}
