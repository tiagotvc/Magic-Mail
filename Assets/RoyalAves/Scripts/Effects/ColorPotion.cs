// Poção de cores (color potion): o frasco inclinado com o líquido mágico se mexendo por dentro.
// A arte parada (rest) já traz o frasco inteiro, com rolha e um líquido pintado; este componente desenha por cima
// o líquido vivo (shader RoyalAves/PotionLiquid, recortado pela máscara) e os reflexos do vidro, e por trás a aura.
// Uso, em três passos:
//   Charge: cresce um pouco, ferve (bolhas rápidas, cor saturada) e a aura acende na cor da peça escolhida;
//   Burst:  a rolha salta e o frasco some num clarão com anel e respingos de luz;
//   Shoot:  um projétil mágico por peça, em arco, na cor dela; avisa (onHit) quando chega.
// As artes ficam em Royal Postman Art/Resources/Boosters/ColorPotion (rest, liquid-mask, shine, cork).
// Só visual: não decide nada do jogo.
using System.Collections.Generic;
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class ColorPotion : MonoBehaviour
    {
        const string Folder = "Boosters/ColorPotion/";

        /// Inclinação do frasco na arte parada (graus, anti-horário): as camadas vivas giram junto.
        public static float Tilt = 18f;
        /// Lado do quadro do líquido e quanto o centro dele fica abaixo do centro da arte (ao longo do frasco),
        /// em fração do lado da arte parada. Saem da montagem da arte: frasco a 40% num quadro de 640 px.
        public static float LiquidSide = 0.78375f, LiquidDrop = 0.071875f;
        /// Rolha: largura e posição do centro (para o lado, para cima ao longo do frasco), em fração do lado da arte.
        public static float CorkWidth = 0.2591f;
        public static Vector2 CorkCentre = new Vector2(0.0044f, 0.27125f);
        /// Velocidade do líquido (1 = normal).
        public static float Speed = 1f;
        /// Aura: tamanho (em lados da arte; 1 = não sai da casa), força parada, quanto ela pulsa e força no fim da carga.
        public static float AuraSize = 1.0f, AuraIdle = 1.25f, AuraPulse = 0.12f, AuraCharged = 1.6f;
        /// Brilho que gira no alto da rolha: de quanto em quanto tempo, quanto dura (s), tamanho e posição (em lados da arte,
        /// no quadro do frasco).
        public static float GlintEvery = 2.8f, GlintSeconds = 0.65f, GlintSize = 0.36f;
        public static Vector2 GlintAt = new Vector2(-0.055f, 0.335f);
        /// Brilho que passa no vidro: de quanto em quanto tempo e quanto dura (s).
        public static float SweepEvery = 3.4f, SweepSeconds = 0.60f;
        /// Faíscas que sobem em volta: quantas, tamanho e quanto sobem (em lados da arte).
        public static int SparkCount = 7;
        public static float SparkSize = 0.15f, SparkRise = 0.24f;
        /// Carga: quanto a poção cresce, quantas vezes as bolhas aceleram e o tremor (graus) no fim dela.
        public static float ChargeGrow = 0.16f, BoilRush = 7f, ChargeShake = 3.5f;
        /// Junção de duas poções (Overheat): cor da brasa, quanto a poção unida cresce e o tamanho da luz que ela solta (em vezes a arte).
        public static Color HotColor = new Color(1f, 0.22f, 0.06f);
        public static float HotGrow = 0.38f, HotLight = 2.6f;
        /// Rolha no estouro: velocidade (casas por segundo) e por quanto tempo ela voa (o bastante para sair da tela).
        public static float CorkSpeed = 13f, CorkSeconds = 1.0f;
        /// Tamanho da rolha voando, em vezes o tamanho dela no frasco (no início, no fim).
        public static Vector2 CorkGrow = new Vector2(1.5f, 2.4f);
        /// Pressão antes do estouro: quanto o frasco achata e em que parte final da carga isso acontece.
        public static float PressAmount = 0.20f, PressPortion = 0.40f;
        /// Projétil: tamanho da cabeça (em casas), quantos pontos tem a cauda, em que ponto do caminho fica o alto do arco
        /// (fração da distância) e quanto ele sobe antes de cair (em casas, mínimo e máximo).
        public static float ShotSize = 0.42f, ShotArc = 0.35f;
        public static Vector2 ShotRise = new Vector2(2.2f, 3.6f);
        public static int ShotTrail = 14;
        /// Serpenteio do projétil (em casas) e de quanto em quanto tempo ele larga poeira de estrelas (s).
        public static float ShotWave = 0.16f, ShotDustEvery = 0.03f;

        static Sprite restSprite, maskSprite, shineSprite, corkSprite, discSprite, blobSprite, starSprite, ringSprite;
        static Material liquidMaterial, auraMaterial;
        static Shader glowShader;
        static readonly Dictionary<Texture, Material> glowByTexture = new Dictionary<Texture, Material>(), lightByTexture = new Dictionary<Texture, Material>();
        static readonly int BlendId = Shader.PropertyToID("_Dst");
        static bool loaded;
        static float time;
        static int timeFrame = -1;
        static MaterialPropertyBlock paint;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int TimeId = Shader.PropertyToID("_T"), BubbleTimeId = Shader.PropertyToID("_BT"), BoilId = Shader.PropertyToID("_Boil"),
            HotId = Shader.PropertyToID("_Hot"), DuoId = Shader.PropertyToID("_Duo"), DuoAId = Shader.PropertyToID("_DuoA"), DuoBId = Shader.PropertyToID("_DuoB"), PowerId = Shader.PropertyToID("_Power"), TintId = Shader.PropertyToID("_Tint"), SweepId = Shader.PropertyToID("_Sweep");

        SpriteRenderer view, liquid, shine, aura, glint;
        SpriteRenderer[] sparks;
        Vector2[] sparkFrom;
        float[] sparkAge, sparkLife;
        float idle, idleOffset;
        Transform root, fxRoot;
        Material material, auraOwn;
        bool shown, manual, charging, hot, duo;
        Color duoA = Color.white, duoB = Color.white;
        SpriteRenderer hotHalo, hotCore;
        float manualDt, bubbleTime, chargeElapsed, chargeDuration;
        Color chargeColor = Color.white;
        Vector3 baseScale, basePosition;
        Quaternion baseRotation;
        System.Func<Sprite, Material> materialFor;

        // um pedaço solto do efeito: luz, estrela ou a rolha
        sealed class Bit
        {
            public SpriteRenderer drawn; public Vector2 position, velocity; public Color color;
            public float gravity, drag, angle, spin, age, life, sizeFrom, sizeTo, fadeFrom, unit, shedTimer, stretch = 1f; public bool light, shed; public Color shedColor;
        }
        // um projétil: cabeça, miolo claro e cauda, num arco até a peça
        sealed class Shot
        {
            public Vector2 from, bend, to; public Color color; public float age, life, unit;
            public SpriteRenderer halo, head, core, star, orbitA, orbitB; public SpriteRenderer[] trail; public float phase, shed; public System.Action onHit;
        }
        readonly List<Bit> bits = new List<Bit>();
        readonly List<Shot> shots = new List<Shot>();

        public static bool HasArt { get { Load(); return restSprite != null && maskSprite != null && liquidMaterial != null; } }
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

        /// Liga o líquido vivo num desenho que mostra a poção parada (no jogo: anda sozinho a cada quadro).
        public static ColorPotion Attach(SpriteRenderer view)
        {
            if (view == null) return null;
            var potion = view.GetComponent<ColorPotion>();
            if (potion == null) potion = view.gameObject.AddComponent<ColorPotion>();
            potion.view = view;
            return potion;
        }

        /// Para a janela de preview: quem chama ManualTime(dt) uma vez e ManualStep(dt) em cada poção é a janela.
        /// materialFor: o material que a janela usa por textura.
        public static ColorPotion Preview(SpriteRenderer view, System.Func<Sprite, Material> materialFor)
        {
            var potion = Attach(view);
            if (potion == null) return null;
            potion.manual = true; potion.materialFor = materialFor;
            return potion;
        }

        /// O tempo do líquido é um só para todas as poções.
        public static void ManualTime(float dt) { time += dt * Speed; }

        public void ManualStep(float dt) { manualDt = dt; LateUpdate(); }

        /// Começa a ferver: em "seconds" a poção cresce um pouco, as bolhas disparam, a cor satura e a aura acende.
        public static void Charge(Transform visual, float seconds) => Charge(visual, seconds, Color.white, false);

        /// O mesmo, com a aura puxando para a cor da peça escolhida.
        public static void Charge(Transform visual, float seconds, Color color) => Charge(visual, seconds, color, true);

        static void Charge(Transform visual, float seconds, Color color, bool tinted)
        {
            var potion = Of(visual);
            if (potion == null) return;
            if (!potion.charging)
            {
                potion.charging = true; potion.chargeElapsed = 0f;
                Sound(BoilClip, 0.9f, 0.1f);
                potion.baseScale = potion.view.transform.localScale; potion.baseRotation = potion.view.transform.localRotation;
                potion.basePosition = potion.view.transform.localPosition;
            }
            potion.chargeDuration = Mathf.Max(0.05f, seconds);
            potion.chargeColor = tinted ? new Color(color.r, color.g, color.b, 1f) : new Color(1f, 1f, 1f, 0f);
        }

        /// Combinação com outro power-up: ferve como no uso normal, mas o líquido e a aura ficam nas duas cores do parceiro.
        public static void Charge(Transform visual, float seconds, Color a, Color b)
        {
            Charge(visual, seconds, a, true);
            var potion = Of(visual);
            if (potion == null) return;
            potion.duo = true; potion.duoA = new Color(a.r, a.g, a.b, 1f); potion.duoB = new Color(b.r, b.g, b.b, 1f);
        }

        /// Junção de duas poções: a poção unida superaquece em "seconds" (cresce mais, o líquido vira brasa vermelha e ela solta
        /// uma luz forte). Depois é só chamar Burst.
        public static void Overheat(Transform visual, float seconds)
        {
            Charge(visual, seconds, HotColor, true);
            var potion = Of(visual);
            if (potion != null) potion.hot = true;
        }

        /// Estoura: a rolha salta e o frasco some num clarão. "color": a cor da peça escolhida; "cell": o tamanho de uma casa.
        /// "silent": sem o som da poção (a junção de duas usa os sons que a combinação dupla já tinha).
        public static void Burst(Transform visual, Color color, float cell = 1f, bool silent = false)
        {
            var potion = Of(visual);
            if (potion == null || potion.view == null || !potion.view.enabled) return;
            potion.SpawnBurst(color, cell, silent);
            potion.EndCharge();
            potion.view.enabled = false;
        }

        /// Solta um projétil da poção até "target" (posição no mundo), na cor "color". Sai depois de "delay" segundos,
        /// voa "seconds" e chama onHit ao chegar. Pode ser chamado depois do Burst (a poção já sumiu).
        public static void Shoot(Transform visual, Vector3 target, Color color, float delay, float seconds, float cell = 1f, System.Action onHit = null)
        {
            if (visual == null) return;
            var potion = visual.GetComponent<ColorPotion>();
            if (potion == null) potion = Of(visual);
            if (potion == null) { onHit?.Invoke(); return; }
            potion.SpawnShot(target, color, delay, seconds, cell, onHit);
        }

        static ColorPotion Of(Transform visual)
        {
            if (visual == null) return null;
            var potion = visual.GetComponent<ColorPotion>();
            if (potion != null && potion.view != null) return potion;
            var drawn = visual.GetComponent<SpriteRenderer>();
            return drawn != null && IsRest(drawn.sprite) ? Attach(drawn) : null;
        }

        // ---- artes e materiais

        static void Load()
        {
            if (loaded && restSprite != null) return;
            loaded = true;
            restSprite = Make(Resources.Load<Texture2D>(Folder + "rest"));
            maskSprite = Make(Resources.Load<Texture2D>(Folder + "liquid-mask"));
            shineSprite = Make(Resources.Load<Texture2D>(Folder + "shine"));
            corkSprite = Make(Resources.Load<Texture2D>(Folder + "cork"));
            var shader = FindShader("RoyalAves/PotionLiquid", "Shaders/PotionLiquid");
            if (shader != null && maskSprite != null)
                liquidMaterial = new Material(shader) { name = "Potion liquid", hideFlags = HideFlags.HideAndDontSave, mainTexture = maskSprite.texture };
            shader = FindShader("RoyalAves/PotionAura", "Shaders/PotionAura");
            if (shader != null) auraMaterial = new Material(shader) { name = "Potion aura", hideFlags = HideFlags.HideAndDontSave };
            glowShader = FindShader("RoyalAves/PotionGlow", "Shaders/PotionGlow");

            // luzes desenhadas em código: disco macio, estrela de quatro pontas e anel
            discSprite = Draw(64, (x, y) => { var a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return a * a; });
            // gota encorpada: cheia no meio, borda macia
            blobSprite = Draw(64, (x, y) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.40f, 1f, Mathf.Sqrt(x * x + y * y))));
            starSprite = Draw(64, (x, y) =>
            {
                float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                var rays = Mathf.Exp(-(ax * 5f + ay * 42f)) + Mathf.Exp(-(ax * 42f + ay * 5f));
                return Mathf.Clamp01((rays + Mathf.Exp(-(x * x + y * y) * 60f)) * Mathf.Clamp01(1.15f - Mathf.Sqrt(x * x + y * y)));
            });
            ringSprite = Draw(128, (x, y) => { var d = (Mathf.Sqrt(x * x + y * y) - 0.80f) / 0.075f; return Mathf.Exp(-d * d); });
        }

        static Shader FindShader(string shaderName, string resource)
        {
            var shader = Shader.Find(shaderName);
            return shader != null ? shader : Resources.Load<Shader>(resource);
        }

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

        // Material das luzes do efeito, um por textura.
        // add: soma luz (halo emissivo); senão, cor por cima.
        static Material Glow(Sprite sprite, bool add = false)
        {
            if (sprite == null || glowShader == null) return null;
            var byTexture = add ? lightByTexture : glowByTexture;
            if (byTexture.TryGetValue(sprite.texture, out var made) && made != null) return made;
            made = new Material(glowShader) { name = add ? "Potion light" : "Potion glow", hideFlags = HideFlags.HideAndDontSave, mainTexture = sprite.texture };
            made.SetFloat(BlendId, add ? 1f : 10f);
            byTexture[sprite.texture] = made;
            return made;
        }

        SpriteRenderer Layer(Transform parent, string layerName, Sprite sprite, Material own, int orderOffset)
        {
            var holder = new GameObject(layerName) { hideFlags = HideFlags.DontSave };
            holder.transform.SetParent(parent, false);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            if (own != null) drawn.sharedMaterial = own;
            else if (materialFor != null && sprite != null) drawn.sharedMaterial = materialFor(sprite);
            if (view != null) { drawn.sortingLayerID = view.sortingLayerID; drawn.sortingOrder = view.sortingOrder + orderOffset; drawn.maskInteraction = view.maskInteraction; }
            return drawn;
        }

        void Build()
        {
            root = new GameObject("Poção (líquido)") { hideFlags = HideFlags.DontSave }.transform;
            root.SetParent(view.transform, false);
            material = new Material(liquidMaterial) { hideFlags = HideFlags.HideAndDontSave };
            if (auraMaterial != null)
            {
                auraOwn = new Material(auraMaterial) { hideFlags = HideFlags.HideAndDontSave };
                aura = Layer(root, "Aura", discSprite, auraOwn, 0);
            }
            liquid = Layer(root, "Líquido", maskSprite, material, 1);
            shine = Layer(root, "Reflexos", shineSprite, null, 1);
            glint = Layer(root, "Brilho da rolha", starSprite, Glow(starSprite, true), 1);
            glint.enabled = false;
            idleOffset = Random.Range(0f, 3f);
            // faíscas: num suporte de pé, para subirem na vertical mesmo com o frasco inclinado
            var holder = new GameObject("Faíscas") { hideFlags = HideFlags.DontSave }.transform;
            holder.SetParent(root, false);
            holder.localRotation = Quaternion.Euler(0f, 0f, -Tilt);
            sparks = new SpriteRenderer[Mathf.Max(0, SparkCount)];
            sparkFrom = new Vector2[sparks.Length]; sparkAge = new float[sparks.Length]; sparkLife = new float[sparks.Length];
            for (var i = 0; i < sparks.Length; i++)
            {
                sparks[i] = Layer(holder, "Faísca", starSprite, Glow(starSprite, true), 1);
                sparks[i].enabled = false;
                sparkLife[i] = 1f; sparkAge[i] = 2f;      // já vencida: nasce de novo no primeiro passo
            }
        }

        void Hide()
        {
            if (!shown) return;
            shown = false;
            if (root != null) root.gameObject.SetActive(false);
        }

        void EndCharge()
        {
            if (!charging) return;
            charging = false; hot = false; duo = false;
            if (hotHalo != null) hotHalo.enabled = false;
            if (hotCore != null) hotCore.enabled = false;
            if (view != null) { view.transform.localScale = baseScale; view.transform.localRotation = baseRotation; view.transform.localPosition = basePosition; }
        }

        // ---- estouro e projéteis: soltos no lugar onde a poção está, no espaço do pai dela

        void EnsureFx()
        {
            if (fxRoot != null) return;
            fxRoot = new GameObject("Poção (efeito)") { hideFlags = HideFlags.DontSave }.transform;
            fxRoot.SetParent(view != null ? view.transform.parent : transform.parent, false);
        }

        // Centro do corpo do frasco e o tamanho de uma casa, no espaço do efeito.
        Vector2 BodyCentre()
        {
            var sprite = view.sprite;
            var side = sprite.rect.width / sprite.pixelsPerUnit;
            Vector3 centre = (sprite.rect.size * 0.5f - sprite.pivot) / sprite.pixelsPerUnit;
            var local = centre + Quaternion.Euler(0f, 0f, Tilt) * new Vector3(0f, -LiquidDrop * side, 0f);
            return fxRoot.InverseTransformPoint(view.transform.TransformPoint(local));
        }

        float Unit(float cell) => cell / Mathf.Max(0.0001f, Mathf.Abs(fxRoot.lossyScale.x));

        Bit Add(string label, Sprite sprite, bool light, Vector2 position, Color color, float sizeFrom, float sizeTo, float life, int depth, bool add = false)
        {
            var drawn = Layer(fxRoot, label, sprite, light ? Glow(sprite, add) : null, 2);
            drawn.transform.localPosition = new Vector3(position.x, position.y, -0.002f - 0.0002f * depth);
            drawn.enabled = false; // só aparece depois do primeiro passo, já com tamanho e cor (senão pisca um disco branco)
            var bit = new Bit { drawn = drawn, light = light, position = position, color = color, sizeFrom = sizeFrom, sizeTo = sizeTo, life = life, fadeFrom = 0.35f };
            bits.Add(bit);
            return bit;
        }

        // Cor de um desenho. As luzes recebem a cor direto no material (a cor do SpriteRenderer não chega ao shader delas).
        static void Paint(SpriteRenderer drawn, Color color, bool light)
        {
            if (!light) { drawn.color = color; return; }
            if (paint == null) paint = new MaterialPropertyBlock();
            drawn.GetPropertyBlock(paint);
            paint.SetColor(ColorId, color);
            drawn.SetPropertyBlock(paint);
        }

        static Color Bright(Color color, float white) { var c = Color.Lerp(color, Color.white, white); c.a = 1f; return c; }

        void SpawnBurst(Color color, float cell, bool silent = false)
        {
            Load();
            EnsureFx();
            var unit = Unit(cell);
            var centre = BodyCentre();
            var sprite = view.sprite;
            var side = sprite.rect.width / sprite.pixelsPerUnit * Mathf.Abs(view.transform.lossyScale.x) / Mathf.Max(0.0001f, Mathf.Abs(fxRoot.lossyScale.x));

            // clarão curto e anel que abre, na cor da peça
            var flash = Add("Clarão", discSprite, true, centre, Bright(color, 0.35f), 0.8f * unit, 2.3f * unit, 0.22f, 0, true);
            flash.fadeFrom = 0f;
            var ring = Add("Anel", ringSprite, true, centre, Bright(color, 0.10f), 0.5f * unit, 2.1f * unit, 0.28f, 1);
            ring.fadeFrom = 0.2f;

            // respingos do líquido: gotas de luz que saem para todos os lados e freiam
            const int drops = 16;
            for (var i = 0; i < drops; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, 360f * (i + Random.value) / drops) * Vector3.right);
                var drop = Add("Gota", blobSprite, true, centre + direction * 0.12f * unit, Bright(color, Random.Range(0f, 0.30f)),
                    Random.Range(0.20f, 0.34f) * unit, 0.04f * unit, Random.Range(0.26f, 0.40f), 2);
                drop.velocity = direction * Random.Range(3.2f, 6.4f) * unit; drop.drag = 6.5f; drop.gravity = 2.2f * unit;
            }
            // brilhos do vidro
            for (var i = 0; i < 7; i++)
            {
                var direction = Random.insideUnitCircle.normalized;
                var star = Add("Brilho", starSprite, true, centre + direction * 0.2f * unit, Color.white, Random.Range(0.30f, 0.50f) * unit, 0.06f * unit, Random.Range(0.30f, 0.46f), 3);
                star.velocity = direction * Random.Range(1.4f, 3.4f) * unit; star.drag = 4f; star.spin = Random.Range(-240f, 240f);
            }
            // a rolha salta na direção do gargalo
            if (corkSprite != null)
            {
                var turn = view.transform.rotation * Quaternion.Euler(0f, 0f, Tilt);
                Vector2 up = fxRoot.InverseTransformDirection(turn * Vector3.up).normalized, across = fxRoot.InverseTransformDirection(turn * Vector3.right).normalized;
                var start = (Vector2)fxRoot.InverseTransformPoint(view.transform.TransformPoint((Vector3)((sprite.rect.size * 0.5f - sprite.pivot) / sprite.pixelsPerUnit)))
                    + (across * CorkCentre.x + up * CorkCentre.y) * side;
                // ela dispara para fora da tela, crescendo um pouco, e deixa rastro mágico e vento (ShedCork)
                var cork = Add("Rolha", corkSprite, false, start, Color.white, CorkWidth * side * CorkGrow.x, CorkWidth * side * CorkGrow.y, CorkSeconds, 6);
                cork.drawn.sortingOrder += 1; // a rolha fica por cima das luzes do rastro, senão vira um borrão branco
                cork.velocity = (up * CorkSpeed + across * Random.Range(-1f, 1f)) * unit; cork.gravity = 2.5f * unit;
                cork.shed = true; cork.shedColor = color; cork.unit = unit;
                cork.angle = Tilt; cork.spin = Random.Range(240f, 380f) * (Random.value < 0.5f ? -1f : 1f); cork.fadeFrom = 0.93f;
            }
            if (!silent) Sound(BurstClip, 1f, 0.1f);
            StepFx(0f);
        }

        void SpawnShot(Vector3 target, Color color, float delay, float seconds, float cell, System.Action onHit)
        {
            Load();
            EnsureFx();
            var unit = Unit(cell);
            // sai pela boca do frasco, sobe como um esguicho e cai em arco sobre a peça
            var from = (Vector2)fxRoot.InverseTransformPoint(transform.position);
            Vector2 mouth = Vector2.up;
            if (view != null && view.sprite != null)
            {
                var sprite = view.sprite;
                var side = sprite.rect.width / sprite.pixelsPerUnit;
                Vector3 centre = (sprite.rect.size * 0.5f - sprite.pivot) / sprite.pixelsPerUnit;
                var turn = Quaternion.Euler(0f, 0f, Tilt);
                from = fxRoot.InverseTransformPoint(view.transform.TransformPoint(centre + turn * new Vector3(CorkCentre.x, CorkCentre.y - 0.06f, 0f) * side));
                mouth = ((Vector2)fxRoot.InverseTransformDirection(view.transform.rotation * turn * Vector3.up)).normalized;
            }
            var to = (Vector2)fxRoot.InverseTransformPoint(target);
            var rise = (mouth * 0.75f + Vector2.up * 0.25f).normalized * Random.Range(ShotRise.x, ShotRise.y) * unit;
            var shot = new Shot
            {
                from = from, to = to, bend = Vector2.Lerp(from, to, ShotArc) + rise + Vector2.right * Random.Range(-0.35f, 0.35f) * unit,
                color = color, age = -Mathf.Max(0f, delay), life = Mathf.Max(0.05f, seconds), unit = unit, onHit = onHit,
                trail = new SpriteRenderer[Mathf.Max(0, ShotTrail)],
            };
            shot.halo = Layer(fxRoot, "Projétil (halo)", discSprite, Glow(discSprite, true), 2);
            for (var i = shot.trail.Length - 1; i >= 0; i--) shot.trail[i] = Layer(fxRoot, "Cauda", blobSprite, Glow(blobSprite), 2);
            shot.head = Layer(fxRoot, "Projétil", blobSprite, Glow(blobSprite), 2);
            shot.core = Layer(fxRoot, "Projétil (miolo)", discSprite, Glow(discSprite), 2);
            shot.star = Layer(fxRoot, "Projétil (estrela)", starSprite, Glow(starSprite, true), 2);
            shot.orbitA = Layer(fxRoot, "Centelha", blobSprite, Glow(blobSprite), 2);
            shot.orbitB = Layer(fxRoot, "Centelha", blobSprite, Glow(blobSprite), 2);
            shot.phase = Random.Range(0f, 6.28f);
            shots.Add(shot);
            PlaceShot(shot);
        }

        static Vector2 Arc(Shot shot, float u) { var v = 1f - u; return shot.from * (v * v) + shot.bend * (2f * v * u) + shot.to * (u * u); }

        // O caminho de verdade: o arco com um serpenteio de lado, que some na saída e na chegada.
        static Vector2 Path(Shot shot, float u)
        {
            u = Mathf.Clamp01(u);
            var v = 1f - u;
            var tangent = (shot.bend - shot.from) * (2f * v) + (shot.to - shot.bend) * (2f * u);
            var normal = new Vector2(-tangent.y, tangent.x).normalized;
            return Arc(shot, u) + normal * (Mathf.Sin(u * Mathf.PI * 3f + shot.phase) * ShotWave * shot.unit * Mathf.Sin(u * Mathf.PI));
        }

        static float Progress(Shot shot)
        {
            var u = Mathf.Clamp01(shot.age / shot.life);
            return 0.6f * u + 0.4f * u * u;      // esguicha de uma vez e acelera na descida
        }

        void PlaceShot(Shot shot)
        {
            var flying = shot.age >= 0f;
            var u = Progress(shot);
            void Put(SpriteRenderer drawn, float at, float size, Color color, float depth, Vector2 offset = default)
            {
                if (drawn == null) return;
                drawn.enabled = flying && color.a > 0.003f;
                var p = Path(shot, at) + offset;
                drawn.transform.localPosition = new Vector3(p.x, p.y, -0.003f - depth);
                drawn.transform.localScale = new Vector3(size, size, 1f);
                Paint(drawn, color, true);
            }
            var head = ShotSize * shot.unit;
            for (var i = 0; i < shot.trail.Length; i++)
            {
                var k = (i + 1f) / shot.trail.Length;
                // a cauda nasce quase branca junto da cabeça e ganha a cor da peça ao se afastar
                var color = Bright(shot.color, 0.55f * (1f - k) * (1f - k)); color.a = 1f - k * k;
                Put(shot.trail[i], u - 0.018f * (i + 1) * Mathf.Clamp01(u * 5f), head * Mathf.Lerp(0.92f, 0.14f, k), color, 0f);
            }
            var glow = Bright(shot.color, 0.15f); glow.a = 0.8f;
            Put(shot.halo, u, head * 3.1f, glow, -0.0002f);
            Put(shot.head, u, head, Bright(shot.color, 0.04f), 0.0002f);
            Put(shot.core, u, head * 0.62f, new Color(1f, 1f, 1f, 0.9f), 0.0004f);
            // estrela girando na cabeça e duas centelhas em órbita em volta dela
            var pulse = 0.82f + 0.18f * Mathf.Sin(shot.age * 34f + shot.phase);
            Put(shot.star, u, head * 2.3f * pulse, new Color(1f, 1f, 1f, 0.95f), 0.0006f);
            if (shot.star != null) shot.star.transform.localRotation = Quaternion.Euler(0f, 0f, shot.age * 460f + shot.phase * 57f);
            var turn = shot.age * 30f + shot.phase;
            var orbit = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn) * 0.55f) * (0.30f * shot.unit);
            var spark = Bright(shot.color, 0.65f);
            Put(shot.orbitA, u - 0.01f, head * (0.30f + 0.10f * Mathf.Sin(turn)), spark, 0.0005f, orbit);
            Put(shot.orbitB, u - 0.01f, head * (0.30f - 0.10f * Mathf.Sin(turn)), spark, 0.0005f, -orbit);
        }

        // Poeira de estrelas que o projétil vai largando pelo caminho.
        void Shed(Shot shot, float dt)
        {
            if (shot.age < 0f) return;
            shot.shed += dt;
            while (shot.shed >= ShotDustEvery)
            {
                shot.shed -= ShotDustEvery;
                var at = Path(shot, Progress(shot)) + Random.insideUnitCircle * 0.10f * shot.unit;
                var dust = Add("Poeira", starSprite, true, at, Bright(shot.color, Random.Range(0.25f, 0.7f)), Random.Range(0.20f, 0.34f) * shot.unit, 0.03f * shot.unit, Random.Range(0.26f, 0.46f), 1, true);
                dust.velocity = Random.insideUnitCircle * 0.5f * shot.unit; dust.gravity = 0.8f * shot.unit; dust.spin = Random.Range(-260f, 260f); dust.fadeFrom = 0.15f;
            }
        }

        void Impact(Shot shot)
        {
            var unit = shot.unit;
            var flash = Add("Impacto", discSprite, true, shot.to, Bright(shot.color, 0.30f), 0.6f * unit, 1.7f * unit, 0.22f, 0, true);
            flash.fadeFrom = 0f;
            var ring = Add("Impacto (anel)", ringSprite, true, shot.to, Bright(shot.color, 0.15f), 0.35f * unit, 1.35f * unit, 0.24f, 1);
            ring.fadeFrom = 0.2f;
            for (var i = 0; i < 6; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, 60f * i + Random.Range(-20f, 20f)) * Vector3.right);
                var drop = Add("Gota", blobSprite, true, shot.to, Bright(shot.color, Random.Range(0.1f, 0.5f)), Random.Range(0.14f, 0.22f) * unit, 0.03f * unit, Random.Range(0.22f, 0.32f), 2);
                drop.velocity = direction * Random.Range(1.8f, 3.6f) * unit; drop.drag = 6f;
                var dust = Add("Poeira", starSprite, true, shot.to, Bright(shot.color, 0.6f), Random.Range(0.22f, 0.34f) * unit, 0.04f * unit, Random.Range(0.30f, 0.50f), 3, true);
                dust.velocity = direction * Random.Range(0.9f, 2.2f) * unit; dust.drag = 4f; dust.spin = Random.Range(-300f, 300f);
            }
            var star = Add("Brilho", starSprite, true, shot.to, Color.white, 0.9f * unit, 0.15f * unit, 0.28f, 4, true);
            star.spin = Random.Range(-220f, 220f);
            Sound(HitClip, 0.8f, 0.05f);
        }

        // O que a rolha vai largando enquanto voa: rastro mágico na cor da peça, poeira de estrelas e riscos de vento.
        void ShedCork(Bit cork)
        {
            var unit = cork.unit;
            var direction = cork.velocity.sqrMagnitude > 0.0001f ? cork.velocity.normalized : Vector2.up;
            var across = new Vector2(-direction.y, direction.x);
            var behind = cork.position - direction * 0.30f * unit; // tudo nasce atrás da rolha, nunca em cima dela
            var trail = Add("Rastro", blobSprite, true, behind + Random.insideUnitCircle * 0.06f * unit, Bright(cork.shedColor, Random.Range(0f, 0.45f)),
                Random.Range(0.22f, 0.32f) * unit, 0.04f * unit, Random.Range(0.26f, 0.38f), 1);
            trail.velocity = -direction * 0.6f * unit;
            var dust = Add("Poeira", starSprite, true, behind - direction * Random.Range(0f, 0.25f) * unit + Random.insideUnitCircle * 0.16f * unit, Bright(cork.shedColor, Random.Range(0.3f, 0.8f)),
                Random.Range(0.24f, 0.40f) * unit, 0.04f * unit, Random.Range(0.34f, 0.56f), 2, true);
            dust.velocity = Random.insideUnitCircle * 0.9f * unit; dust.spin = Random.Range(-300f, 300f); dust.fadeFrom = 0.15f;
            // vento: riscos claros e finos ao lado da rolha, deitados na direção do movimento, que ficam para trás
            var wind = Add("Vento", discSprite, true, cork.position + across * Random.Range(-0.34f, 0.34f) * unit - direction * Random.Range(0.1f, 0.5f) * unit,
                new Color(1f, 1f, 1f, 0.6f), 0.11f * unit, 0.05f * unit, Random.Range(0.14f, 0.22f), 0);
            wind.stretch = Random.Range(8f, 14f); wind.angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            wind.velocity = -direction * 2.5f * unit; wind.fadeFrom = 0f;
        }

        // ---- sons (um para o estouro com a saída dos projéteis, outro para a chegada deles)

        const string AudioFolder = "Audio/Potion/";
        public const string BurstClip = "potion_burst", HitClip = "potion_hit";
        // junção de duas poções: vento das duas girando até se unirem, e a onda explosiva
        public const string MergeClip = "potion_merge", WaveClip = "potion_wave";
        // borbulhando antes de estourar (toca quando a carga começa)
        public const string BoilClip = "potion_boil";
        /// Som do giro da junção de duas poções (vento). Chamar quando elas começam a girar.
        public static void MergeSound() => Sound(MergeClip, 1f, 0.1f);
        /// Som da onda explosiva da junção. Chamar no instante da explosão.
        public static void WaveSound() => Sound(WaveClip, 1f, 0.1f);
        /// Fora do jogo (janela de preview) não há a fonte de som do jogo: quem toca é quem preencher isto.
        public static System.Action<AudioClip, float> PreviewSound;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        // gap: tempo mínimo entre dois toques do mesmo som (vários projéteis chegando juntos são um som só).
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

        void StepFx(float dt)
        {
            if (fxRoot == null) return;
            for (var i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                shot.age += dt;
                if (shot.age < shot.life) { PlaceShot(shot); Shed(shot, dt); continue; }
                shots.RemoveAt(i);
                Remove(shot.halo); Remove(shot.head); Remove(shot.core); Remove(shot.star); Remove(shot.orbitA); Remove(shot.orbitB);
                foreach (var dot in shot.trail) Remove(dot);
                Impact(shot);
                shot.onHit?.Invoke();
            }
            for (var i = bits.Count - 1; i >= 0; i--)
            {
                var bit = bits[i];
                bit.age += dt;
                var t = Mathf.Clamp01(bit.age / bit.life);
                if (t >= 1f || bit.drawn == null) { Remove(bit.drawn); bits.RemoveAt(i); continue; }
                bit.velocity *= Mathf.Exp(-bit.drag * dt);
                bit.velocity.y -= bit.gravity * dt;
                bit.position += bit.velocity * dt;
                bit.angle += bit.spin * dt;
                var depth = bit.drawn.transform.localPosition.z;
                bit.drawn.transform.localPosition = new Vector3(bit.position.x, bit.position.y, depth);
                bit.drawn.transform.localRotation = Quaternion.Euler(0f, 0f, bit.angle);
                var size = Mathf.Lerp(bit.sizeFrom, bit.sizeTo, 1f - (1f - t) * (1f - t));
                bit.drawn.transform.localScale = new Vector3(size * bit.stretch, size, 1f);
                if (!bit.drawn.enabled) bit.drawn.enabled = true;
                if (bit.shed)
                {
                    bit.shedTimer += dt;
                    while (bit.shedTimer >= 0.014f) { bit.shedTimer -= 0.014f; ShedCork(bit); }
                }
                var color = bit.color;
                // a rolha fica inteira até o fim do voo; as luzes vão apagando desde o começo
                color.a *= bit.shed ? 1f - Mathf.InverseLerp(0.85f, 1f, t) : 1f - Mathf.SmoothStep(bit.fadeFrom, 1f, t);
                Paint(bit.drawn, color, bit.light);
            }
            if (shots.Count == 0 && bits.Count == 0) ClearFx();
        }

        static void Remove(SpriteRenderer drawn)
        {
            if (drawn == null) return;
            if (Application.isPlaying) Destroy(drawn.gameObject); else DestroyImmediate(drawn.gameObject);
        }

        void ClearFx()
        {
            bits.Clear(); shots.Clear();
            if (fxRoot == null) return;
            if (Application.isPlaying) Destroy(fxRoot.gameObject); else DestroyImmediate(fxRoot.gameObject);
            fxRoot = null;
        }

        void LateUpdate()
        {
            var dt = manual ? manualDt : Time.deltaTime; manualDt = 0f;
            StepFx(dt);
            Load();
            if (view == null) view = GetComponent<SpriteRenderer>();
            if (view == null || !view.enabled || !view.gameObject.activeInHierarchy || !IsRest(view.sprite) || liquidMaterial == null) { Hide(); return; }
            if (root == null) Build();
            if (!shown) { root.gameObject.SetActive(true); shown = true; }

            // o tempo do líquido é um só para todas as poções: no jogo anda uma vez por quadro
            if (!manual && timeFrame != Time.frameCount) { timeFrame = Time.frameCount; time += dt * Speed; }

            // carga: cresce um pouco, treme e ferve
            var boil = 0f; var heat = 0f;
            if (charging)
            {
                chargeElapsed += dt;
                var p = Mathf.Clamp01(chargeElapsed / chargeDuration);
                boil = Mathf.SmoothStep(0f, 1f, p);
                var grow = 1f + (hot ? HotGrow : ChargeGrow) * (1f - (1f - p) * (1f - p));
                if (hot) heat = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.4f));
                // no fim da carga a pressão puxa o gargalo para baixo: o frasco achata (a base não sai do lugar) e alarga
                var press = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f - PressPortion, 1f, p));
                view.transform.localScale = Vector3.Scale(baseScale, new Vector3(grow * (1f + PressAmount * 0.6f * press), grow * (1f - PressAmount * press), 1f));
                var tall = view.sprite.rect.height / view.sprite.pixelsPerUnit * baseScale.y * 0.62f;
                view.transform.localPosition = basePosition + baseRotation * Vector3.down * (tall * 0.5f * PressAmount * press);
                view.transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(chargeElapsed * 62f) * ChargeShake * p);
            }
            bubbleTime += dt * Speed * (1f + BoilRush * boil);
            material.SetFloat(TimeId, time);
            material.SetFloat(BubbleTimeId, bubbleTime);
            material.SetFloat(BoilId, boil);
            material.SetFloat(HotId, heat);
            material.SetFloat(DuoId, duo && charging ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(chargeElapsed / (chargeDuration * 0.45f))) : 0f);
            if (duo) { material.SetColor(DuoAId, duoA); material.SetColor(DuoBId, duoB); }

            // as camadas ficam no quadro do frasco: mesmo centro da arte, giradas com ele
            var sprite = view.sprite;
            var side = sprite.rect.width / sprite.pixelsPerUnit;
            var centre = (sprite.rect.size * 0.5f - sprite.pivot) / sprite.pixelsPerUnit;
            root.localPosition = new Vector3(centre.x, centre.y, 0f);
            root.localRotation = Quaternion.Euler(0f, 0f, Tilt);

            var alpha = view.color.a;
            void Place(SpriteRenderer drawn, float size, float depth, int orderOffset)
            {
                if (drawn == null || drawn.sprite == null) return;
                drawn.enabled = true;
                drawn.transform.localPosition = new Vector3(0f, -LiquidDrop * side, depth);
                drawn.transform.localScale = new Vector3(size * side, size * side, 1f);
                drawn.color = new Color(1f, 1f, 1f, alpha);
                drawn.sortingLayerID = view.sortingLayerID; drawn.sortingOrder = view.sortingOrder + orderOffset;
                drawn.maskInteraction = view.maskInteraction;
            }
            Place(liquid, LiquidSide, -0.0010f, 1);
            Place(shine, LiquidSide, -0.0015f, 1);

            idle += dt;
            // brilho passando no vidro, de tempos em tempos
            var sweep = Mathf.Repeat(idle + idleOffset, SweepEvery) / SweepSeconds;
            material.SetFloat(SweepId, sweep < 1f && !charging ? Mathf.Lerp(-0.25f, 1.65f, sweep) : 10f);

            // brilho que gira no alto da rolha, de tempos em tempos
            if (glint != null)
            {
                var g = Mathf.Repeat(idle + idleOffset * 0.6f + 1.3f, GlintEvery) / GlintSeconds;
                glint.enabled = g < 1f && !charging;
                if (glint.enabled)
                {
                    var open = Mathf.Sin(g * Mathf.PI);
                    glint.transform.localPosition = new Vector3(GlintAt.x * side, GlintAt.y * side, -0.0020f);
                    glint.transform.localRotation = Quaternion.Euler(0f, 0f, -Tilt - 170f * g);
                    glint.transform.localScale = Vector3.one * (GlintSize * side * open);
                    glint.sortingLayerID = view.sortingLayerID; glint.sortingOrder = view.sortingOrder + 1;
                    Paint(glint, new Color(1f, 1f, 1f, alpha * Mathf.Clamp01(open * 1.4f)), true);
                }
            }

            // faíscas subindo em lugares sorteados em volta do frasco
            for (var i = 0; sparks != null && i < sparks.Length; i++)
            {
                var spark = sparks[i];
                if (spark == null) continue;
                sparkAge[i] += dt;
                if (sparkAge[i] >= sparkLife[i])
                {
                    sparkFrom[i] = new Vector2(Random.Range(-0.40f, 0.40f), Random.Range(-0.38f, 0.18f)) * side;
                    sparkLife[i] = Random.Range(0.8f, 1.4f); sparkAge[i] = -Random.Range(0f, 0.9f);
                }
                var t = sparkAge[i] / sparkLife[i];
                spark.enabled = t > 0f;
                if (!spark.enabled) continue;
                var twinkle = Mathf.Sin(t * Mathf.PI);
                spark.transform.localPosition = new Vector3(sparkFrom[i].x + Mathf.Sin(t * 5f + i) * 0.012f * side, sparkFrom[i].y + SparkRise * side * t, -0.0022f);
                spark.transform.localScale = Vector3.one * (SparkSize * side * (0.45f + 0.55f * twinkle));
                spark.transform.localRotation = Quaternion.Euler(0f, 0f, 60f * t);
                spark.sortingLayerID = view.sortingLayerID; spark.sortingOrder = view.sortingOrder + 1;
                Paint(spark, new Color(1f, 1f, 1f, alpha * twinkle), true);
            }

            // aura: atrás do frasco, no meio da arte e na mesma inclinação dele
            if (aura != null)
            {
                Place(aura, AuraSize * (1f + 0.18f * boil), 0.002f, 0);
                aura.transform.localPosition = new Vector3(0f, 0f, 0.002f);
                aura.transform.localRotation = Quaternion.identity;
                auraOwn.SetFloat(TimeId, time + bubbleTime * 0.15f);
                auraOwn.SetFloat(PowerId, Mathf.Lerp(AuraIdle + AuraPulse * Mathf.Sin(time * 2.4f), AuraCharged * (hot ? 1.35f : 1f), boil));
                var auraTint = duo ? Color.Lerp(duoA, duoB, 0.5f + 0.5f * Mathf.Sin(chargeElapsed * 16f)) : chargeColor;      // com parceiro: a aura alterna entre as duas cores dele
                auraOwn.SetColor(TintId, new Color(auraTint.r, auraTint.g, auraTint.b, chargeColor.a * boil * 0.85f));
            }

            // superaquecida: luz quente em volta e um miolo quase branco que toma o frasco no fim
            if (hot && charging)
            {
                if (hotHalo == null)
                {
                    hotHalo = Layer(root, "Luz quente", discSprite, Glow(discSprite, false), 2);      // por cima, não somada: somada no tabuleiro claro vira rosa
                    hotCore = Layer(root, "Clarão quente", discSprite, Glow(discSprite, true), 2);
                }
                var p = Mathf.Clamp01(chargeElapsed / chargeDuration);
                var flicker = 0.88f + 0.12f * Mathf.Sin(chargeElapsed * 55f);
                foreach (var light in new[] { hotHalo, hotCore })
                {
                    light.enabled = true;
                    light.sortingLayerID = view.sortingLayerID; light.sortingOrder = view.sortingOrder + (light == hotHalo ? 0 : 2);      // a luz fica atrás do frasco, o miolo por cima
                }
                hotHalo.transform.localPosition = new Vector3(0f, -LiquidDrop * side, 0.0015f);
                hotHalo.transform.localScale = Vector3.one * (side * HotLight * (0.45f + 0.55f * p));
                Paint(hotHalo, new Color(HotColor.r, HotColor.g, HotColor.b, alpha * 0.85f * p * flicker), true);
                hotCore.transform.localPosition = new Vector3(0f, -LiquidDrop * side, -0.0032f);
                hotCore.transform.localScale = Vector3.one * (side * (0.45f + 0.75f * p * p));
                Paint(hotCore, new Color(1f, 0.55f, 0.20f, alpha * 0.75f * p * p * p * flicker), true);
            }
        }

        void OnDisable() { Hide(); EndCharge(); ClearFx(); }

        void OnDestroy()
        {
            ClearFx();
            foreach (var own in new[] { material, auraOwn })
                if (own != null) { if (Application.isPlaying) Destroy(own); else DestroyImmediate(own); }
            if (root == null) return;
            if (Application.isPlaying) Destroy(root.gameObject); else DestroyImmediate(root.gameObject);
        }
    }
}
