// Brilho de joia dos power-ups parados no tabuleiro. Cada power-up ganha:
//  - um feixe de luz que atravessa o desenho de tempos em tempos (shader JewelSheen, recortado pela silhueta);
//  - um glow emissivo em volta, com uma cor por tipo, para diferenciar das joias comuns (shader SilhouetteGlow; a bomba
//    já tem o dela no BombIdleEffect e fica de fora);
//  - line cleaner e X cleaner: faíscas afiadas piscando nas pontas;
//  - talismã (color bomb): fumaça mágica subindo em volta, no lugar dos raios de antes.
// Tudo são desenhos filhos do próprio desenho da peça, então acompanham posição, giro e tamanho dela.
// Só visual: não decide nada do jogo.
using System;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public enum JewelShineKind { Bomb, Talisman, Seeker, Line, Cross }

    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class JewelShineSettings
        {
            [Header("Feixe de luz passando pelo desenho")]
            [Tooltip("Força do feixe (0 = desligado).")]
            [Range(0f, 2f)] public float sheenAlpha = 0.5f;
            [Tooltip("Tempo entre um feixe e outro, em segundos.")]
            [Min(0.3f)] public float sheenEvery = 2.8f;
            [Tooltip("Tempo que o feixe leva para atravessar a peça.")]
            [Min(0.1f)] public float sheenSeconds = 0.6f;
            [Tooltip("Largura do feixe, em fração do desenho.")]
            [Range(0.03f, 0.4f)] public float sheenWidth = 0.13f;
            [Tooltip("Inclinação do feixe.")]
            [Range(-1.5f, 1.5f)] public float sheenSlant = 0.6f;
            public Color sheenColor = new Color(1f, 0.98f, 0.92f);

            [Header("Glow emissivo em volta (cor por power-up)")]
            [Range(0f, 2f)] public float glowAlpha = 0.6f;
            [Tooltip("Até onde a luz vaza, em fração do tamanho da arte.")]
            [Range(0.02f, 0.26f)] public float glowRadius = 0.075f;
            [Range(0.5f, 6f)] public float glowIntensity = 1.05f;
            [Range(0.5f, 4f)] public float glowFalloff = 1.9f;
            [Tooltip("Quanto a aura ondula como energia viva (0 = contorno parado).")]
            [Range(0f, 1f)] public float glowFlow = 0.4f;
            [Tooltip("Força da aura do escaravelho em relação às outras (ele é pequeno e cheio de pontas; com a força inteira fica exagerado).")]
            [Range(0f, 1.5f)] public float seekerGlowStrength = 0f;
            [Tooltip("Força do glow em volta da color bomb (1 = igual ao dos outros power-ups).")]
            [Range(0f, 1.5f)] public float talismanGlowStrength = 0.35f;
            [Tooltip("Fogo mágico do talismã: línguas de luz subindo da borda dele (0 = sem).")]
            [Range(0f, 2.5f)] public float talismanFlame = 0f;
            [Tooltip("Giro do talismã parado no tabuleiro, em graus por segundo (0 = não gira).")]
            public float talismanSpin = 0f;
            [Tooltip("Arco-íris girando na aura do talismã (0 = só a cor dele).")]
            [Range(0f, 1f)] public float talismanRainbow = 0.2f;
            [Header("Superfície mágica (shader por cima do desenho)")]
            [Tooltip("Ondas de arco-íris correndo pelas facetas claras.")]
            [Range(0f, 2f)] public float irisAlpha = 0.08f;
            [Tooltip("Estrelinhas que acendem e apagam nas partes claras do desenho.")]
            [Range(0f, 3f)] public float glintAlpha = 0.55f;
            [Tooltip("Luz na cor do power-up por dentro do contorno.")]
            [Range(0f, 2f)] public float edgeAlpha = 0.07f;
            [Tooltip("Quanto o glow respira (0 = parado).")]
            [Range(0f, 1f)] public float glowPulse = 0.25f;
            public Color talismanGlow = new Color(0.72f, 0.36f, 1f);
            public Color seekerGlow = new Color(0.3f, 0.85f, 1f);
            public Color lineGlow = new Color(1f, 0.4f, 0.82f);
            public Color crossGlow = new Color(1f, 0.7f, 0.25f);
            public Color glowCore = new Color(1f, 0.97f, 0.88f);

            [Header("Faíscas afiadas nas pontas (line cleaner e X cleaner)")]
            [Range(0f, 2f)] public float tipAlpha = 1f;
            [Tooltip("Tamanho da faísca, em fração da altura do desenho.")]
            [Range(0f, 1f)] public float tipSize = 0.34f;
            [Tooltip("Tempo entre as piscadas de cada ponta.")]
            [Min(0.2f)] public float tipEvery = 1.6f;
            [Tooltip("Onde ficam as pontas do line cleaner, em fração da metade do desenho (a arte tem margem).")]
            [Range(0.3f, 1.1f)] public float lineTipReach = 0.8f;
            [Tooltip("Onde ficam as pontas do X cleaner, em fração da metade do desenho.")]
            [Range(0.3f, 1.1f)] public float crossTipReach = 0.7f;
            public Color tipColor = new Color(1f, 0.98f, 0.9f);

            [Header("Fumaça mística do talismã (volutas desenhadas que sobem enrolando, mais poeira de estrelas)")]
            [Tooltip("Quantas volutas de fumaça.")]
            [Range(0, 12)] public int smokePuffs = 0;      // volutas desenhadas: desligadas (0); a névoa abaixo é o padrão
            [Range(0f, 1f)] public float smokeAlpha = 0.75f;
            [Tooltip("Tamanho das volutas, em fração da altura do desenho.")]
            [Range(0.2f, 2f)] public float smokeSize = 0.7f;
            [Tooltip("Tempo de vida de cada voluta, em segundos.")]
            [Min(0.5f)] public float smokeSeconds = 3.2f;
            [Tooltip("Quanto a voluta gira (enrola) enquanto sobe, em graus.")]
            [Range(0f, 360f)] public float smokeCurl = 140f;
            public Color smokeA = new Color(0.56f, 0.26f, 0.98f);
            public Color smokeB = new Color(0.95f, 0.36f, 0.86f);
            public Color smokeC = new Color(0.3f, 0.78f, 1f);
            [Tooltip("Névoa macia atrás do talismã: três nuvens coloridas girando devagar (0 = sem névoa).")]
            [Range(0f, 1f)] public float hazeAlpha = 0f;
            [Tooltip("Tamanho da névoa, em fração da altura do desenho.")]
            [Range(0.8f, 2.5f)] public float hazeSize = 1.55f;
            [Tooltip("Giro da névoa, em graus por segundo.")]
            public float hazeSpin = 14f;
            [Tooltip("Estrelinhas que orbitam o talismã piscando.")]
            [Range(0, 12)] public int smokeMotes = 7;
            [Range(0f, 1f)] public float moteSize = 0.16f;
            [Header("Poeira de arco-íris do talismã (grãos que saem da borda em espiral e sobem piscando)")]
            [Range(0, 40)] public int prismDust = 8;
            [Tooltip("Tamanho de cada grão, em fração da altura do desenho.")]
            [Range(0.01f, 0.3f)] public float prismDustSize = 0.13f;
            [Tooltip("Tempo de vida de cada grão, em segundos.")]
            [Min(0.3f)] public float prismDustSeconds = 1.5f;
            [Range(0f, 1.5f)] public float prismDustAlpha = 1f;
            [Header("Onda de arco-íris (um aro colorido que sai do talismã de tempos em tempos)")]
            [Range(0f, 1.5f)] public float prismRingAlpha = 0f;
            [Tooltip("Tempo entre uma onda e outra, em segundos.")]
            [Min(0.4f)] public float prismRingEvery = 1.7f;
            [Tooltip("Até onde a onda vai, em fração da altura do desenho.")]
            [Range(1f, 2.5f)] public float prismRingSize = 1.55f;
            [Tooltip("Aura violeta bem fraca atrás do talismã.")]
            [Range(0f, 1f)] public float smokeAura = 0f;
        }

        [Header("Brilho de joia dos power-ups parados")]
        public JewelShineSettings jewelShine = new JewelShineSettings();

        internal static Sprite JewelSmoke => SmokePuff;
        internal static Sprite JewelStar => CrossStar;
        internal static Sprite JewelDot => GlowDot;
        internal static Sprite JewelRing => BombRingLine;
        internal const float JewelRingRadius = BombRing;
    }

    public sealed class PowerUpJewelShine : MonoBehaviour
    {
        const float RimScale = 1.7f;
        static Material sheenMaterial, rimMaterial; static bool loaded; static int seeds;
        static PowerUpVfxPlayer.JewelShineSettings fallback;
        static readonly int RectId = Shader.PropertyToID("_Rect"), PhaseId = Shader.PropertyToID("_Phase"), WidthId = Shader.PropertyToID("_Width"),
            SlantId = Shader.PropertyToID("_Slant"), IntensityId = Shader.PropertyToID("_Intensity"), FlatId = Shader.PropertyToID("_Flat"),
            CoreId = Shader.PropertyToID("_Core"), PivotId = Shader.PropertyToID("_Pivot"), ScaleId = Shader.PropertyToID("_Scale"),
            RadiusId = Shader.PropertyToID("_Radius"), FalloffId = Shader.PropertyToID("_Falloff"), ClockId = Shader.PropertyToID("_Clock"),
            IrisId = Shader.PropertyToID("_Iris"), GlintId = Shader.PropertyToID("_Glint"), EdgeId = Shader.PropertyToID("_Edge"), EdgeColorId = Shader.PropertyToID("_EdgeColor"),
            FlowId = Shader.PropertyToID("_Flow"), RainbowId = Shader.PropertyToID("_Rainbow"), FlameId = Shader.PropertyToID("_Flame"), UpId = Shader.PropertyToID("_Up");

        static Sprite wispSprite;
        static Sprite Wisp
        {
            get
            {
                if (wispSprite != null) return wispSprite;
                const int n = 128; const int steps = 90;
                var px = new float[steps]; var py = new float[steps]; var pw = new float[steps];
                for (var k = 0; k < steps; k++)
                {
                    var a = k / (float)(steps - 1);                       // 0 = cauda larga embaixo, 1 = ponta enrolada
                    var angle = -1.9f + a * 8.2f;                          // uma volta e um terço
                    var radius = 0.78f * Mathf.Pow(1f - a, 0.85f) + 0.04f;
                    px[k] = Mathf.Cos(angle) * radius + 0.08f; py[k] = Mathf.Sin(angle) * radius;
                    pw[k] = 0.15f * Mathf.Sin(Mathf.PI * Mathf.Pow(a, 0.55f)) * (1f - 0.55f * a) + 0.012f;
                }
                var pixels = new Color32[n * n];
                for (var y = 0; y < n; y++)
                    for (var x = 0; x < n; x++)
                    {
                        var fx = (x + 0.5f) / n * 2f - 1f; var fy = (y + 0.5f) / n * 2f - 1f;
                        var best = 0f;
                        for (var k = 0; k < steps; k++)
                        {
                            var dx = fx - px[k]; var dy = fy - py[k];
                            var v = 1f - Mathf.Sqrt(dx * dx + dy * dy) / pw[k];
                            if (v > best) best = v;
                        }
                        var body = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(best / 0.3f));     // borda firme, mas sem serrilhado
                        var core = Mathf.Clamp01((best - 0.35f) / 0.65f);                    // miolo mais claro
                        var light = (byte)Mathf.RoundToInt(255f * (0.72f + 0.28f * core));
                        pixels[y * n + x] = new Color32(light, light, light, (byte)Mathf.RoundToInt(255f * body));
                    }
                var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                texture.SetPixels32(pixels); texture.Apply(false, true);
                wispSprite = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
                wispSprite.hideFlags = HideFlags.HideAndDontSave;
                return wispSprite;
            }
        }

        JewelShineKind kind;
        SpriteRenderer target;
        Transform root; string childName;      // X cleaner: o desenho visível é uma camada filha, criada depois
        Func<bool> busy;
        MarmaladeFly fly;
        SpriteRenderer sheen, rim;
        SpriteRenderer[] tips = new SpriteRenderer[0], tipGlows = new SpriteRenderer[0], smoke = new SpriteRenderer[0], motes = new SpriteRenderer[0];
        SpriteRenderer aura;
        readonly SpriteRenderer[] haze = new SpriteRenderer[3];
        SpriteRenderer[] prismDust = new SpriteRenderer[0];
        SpriteRenderer prismRing, prismRingGlow;
        MaterialPropertyBlock block;
        bool manual; float manualNow; float seed; float lastStep = -1f;

        static PowerUpVfxPlayer.JewelShineSettings Settings =>
            PowerUpVfx.IsAvailable ? PowerUpVfx.Player.jewelShine : fallback ?? (fallback = new PowerUpVfxPlayer.JewelShineSettings());

        static void LoadMaterials()
        {
            if (loaded && (sheenMaterial != null || rimMaterial != null)) return;
            loaded = true;
            var sheenShader = Resources.Load<Shader>("Shaders/JewelSheen");
            if (sheenShader != null && sheenShader.isSupported) sheenMaterial = new Material(sheenShader) { hideFlags = HideFlags.HideAndDontSave };
            var rimShader = Resources.Load<Shader>("Shaders/MagicAura");
            if (rimShader != null && rimShader.isSupported) rimMaterial = new Material(rimShader) { hideFlags = HideFlags.HideAndDontSave };
        }

        /// Liga o brilho no desenho principal de uma peça.
        public static void Attach(Item item, JewelShineKind kind)
        {
            if (item == null) return;
            if (ColorPotionBoard.On(item)) return;      // a poção não leva o feixe de luz da joia
            if (kind == JewelShineKind.Bomb && TntBox.Barrel) return;      // o barril de madeira também não
            if (kind == JewelShineKind.Seeker && FireworkRocket.LanternArt) return;      // nem a lanterna (seeker)
            // o orbe cósmico não leva o brilho do talismã (halo e estrelinhas em volta): fica só com os raios dele
            if (kind == JewelShineKind.Talisman && CosmicOrb.Active)
            {
                var view = item.GetSpriteRenderer();
                var old = view != null ? view.GetComponent<PowerUpJewelShine>() : null;
                if (old != null) { if (Application.isPlaying) Destroy(old); else DestroyImmediate(old); }      // peça reaproveitada do pool
                return;
            }
            var shine = AttachTo(item.GetSpriteRenderer(), kind);
            if (shine != null) shine.busy = () => item == null || item.destroying;
        }

        /// Liga o brilho numa camada filha da peça (o X cleaner é montado em camadas; a visível tem este nome).
        public static void AttachChild(Item item, string layerName, JewelShineKind kind)
        {
            if (item == null) return;
            var shine = item.GetComponent<PowerUpJewelShine>();
            if (shine == null) shine = item.gameObject.AddComponent<PowerUpJewelShine>();
            shine.kind = kind; shine.root = item.transform; shine.childName = layerName; shine.target = null;
            shine.busy = () => item == null || item.destroying;
            shine.seed = (++seeds % 97) * 0.137f;
        }

        public static PowerUpJewelShine AttachTo(SpriteRenderer target, JewelShineKind kind)
        {
            if (target == null) return null;
            var shine = target.GetComponent<PowerUpJewelShine>();
            // a light ball (orbe) não leva o brilho do talismã: nem o feixe de luz passando, nem as estrelinhas e a
            // fumaça em volta. Vale também para a janela de preview, que liga o brilho por aqui.
            if ((kind == JewelShineKind.Talisman && CosmicOrb.Uses(target)) || (kind == JewelShineKind.Bomb && TntBox.Barrel) || (kind == JewelShineKind.Seeker && FireworkRocket.LanternArt))
            {
                if (shine != null) { if (Application.isPlaying) Destroy(shine); else DestroyImmediate(shine); }
                return null;
            }
            if (shine == null) shine = target.gameObject.AddComponent<PowerUpJewelShine>();
            shine.kind = kind; shine.target = target; shine.root = null; shine.childName = null;
            shine.seed = (++seeds % 97) * 0.137f;
            return shine;
        }

        /// Para as janelas de preview (modo de edição): quem chama ManualStep a cada quadro é a janela.
        public static PowerUpJewelShine Preview(SpriteRenderer target, JewelShineKind kind)
        {
            var shine = AttachTo(target, kind);
            if (shine != null) shine.manual = true;
            return shine;
        }

        public void ManualStep(float now)
        {
            if (!manual) return;
            manualNow = now;
            Step(now, false);
        }

        void LateUpdate()
        {
            if (manual || !Application.isPlaying) return;
            if (target != null && fly == null && kind == JewelShineKind.Seeker) fly = target.GetComponent<MarmaladeFly>();
            Step(Time.time, (busy != null && busy()) || (fly != null && fly.IsFlying));
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
            }
        }

        SpriteRenderer Child(string label)
        {
            var existing = target.transform.Find(label);       // cópia feita com Instantiate já traz os filhos
            var sr = existing != null ? existing.GetComponent<SpriteRenderer>() : null;
            if (sr != null) return sr;
            var go = new GameObject(label);
            go.layer = target.gameObject.layer;
            go.transform.SetParent(target.transform, false);
            return go.AddComponent<SpriteRenderer>();
        }

        SpriteRenderer[] Children(string label, int count)
        {
            var list = new SpriteRenderer[count];
            for (var i = 0; i < count; i++) list[i] = Child(label + " " + (i + 1));
            return list;
        }

        void Hide()
        {
            if (sheen != null) sheen.enabled = false;
            if (rim != null) rim.enabled = false;
            foreach (var sr in tips) if (sr != null) sr.enabled = false;
            foreach (var sr in tipGlows) if (sr != null) sr.enabled = false;
            foreach (var sr in smoke) if (sr != null) sr.enabled = false;
            foreach (var sr in motes) if (sr != null) sr.enabled = false;
            if (aura != null) aura.enabled = false;
            foreach (var sr in haze) if (sr != null) sr.enabled = false;
            foreach (var sr in prismDust) if (sr != null) sr.enabled = false;
            if (prismRing != null) prismRing.enabled = false;
            if (prismRingGlow != null) prismRingGlow.enabled = false;
        }

        void Flat(SpriteRenderer sr, Sprite sprite, Vector2 at, float size, float degrees, Color color, float alpha, int order, Material material = null, bool flipX = false)
        {
            if (alpha <= 0.004f || sprite == null) { sr.enabled = false; return; }
            sr.enabled = true;
            sr.sprite = sprite; sr.sharedMaterial = material != null ? material : sheenMaterial; sr.flipX = flipX;
            var t = sr.transform;
            t.localPosition = new Vector3(at.x, at.y, 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, degrees);
            var scale = size / Mathf.Max(0.0001f, sprite.bounds.size.y);
            t.localScale = new Vector3(scale, scale, 1f);
            sr.sortingLayerID = target.sortingLayerID; sr.sortingOrder = target.sortingOrder + order;
            sr.maskInteraction = target.maskInteraction;
            color.a = Mathf.Clamp01(alpha); sr.color = color;
            sr.GetPropertyBlock(block);
            block.SetFloat(FlatId, 1f); block.SetFloat(IntensityId, Mathf.Max(1f, alpha));
            sr.SetPropertyBlock(block);
        }

        void Step(float now, bool hidden)
        {
            if (target == null && root != null)
                foreach (var candidate in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (candidate.gameObject.name == childName) { target = candidate; break; }
            if (target == null) return;
            LoadMaterials();
            var sprite = target.sprite;
            if (hidden || sprite == null || sprite.texture == null || !target.enabled || !target.gameObject.activeInHierarchy || sheenMaterial == null) { Hide(); return; }
            // O contorno da cápsula é fixo. Use o PNG isolado para o brilho não ler células vizinhas.
            bool crimson = kind == JewelShineKind.Line && CrimsonLine.IsArt(sprite);
            bool across = crimson && CrimsonLine.IsHorizontal(sprite);
            if (crimson) sprite = CrimsonLine.Icon(across);
            // quadro de uma folha de animação: o glow leria os quadros vizinhos (quadrado claro em volta da peça)
            // Exceção: o foguete (seeker) é sempre quadro de folha; nele fica só o feixe de luz, que respeita o quadro.
            var sheet = sprite.rect.width < sprite.texture.width - 0.5f || sprite.rect.height < sprite.texture.height - 0.5f;
            if (sheet && kind != JewelShineKind.Seeker) { Hide(); return; }
            var s = Settings;
            if (block == null) block = new MaterialPropertyBlock();
            // talismã: gira devagar o tempo todo enquanto está parado (quando é usado, o giro próprio dele assume)
            var stepDt = lastStep >= 0f ? Mathf.Clamp(now - lastStep, 0f, 0.1f) : 0f; lastStep = now;
            if (kind == JewelShineKind.Talisman && s.talismanSpin != 0f) target.transform.Rotate(0f, 0f, -s.talismanSpin * stepDt);
            var time = now + seed * 7f;
            var extents = sprite.bounds.extents; var height = extents.y * 2f;
            var texture = sprite.texture; var rect = sprite.textureRect;

            // FEIXE DE LUZ: cópia do desenho por cima, só com a faixa acesa
            if (sheen == null) sheen = Child("Brilho de joia");
            if (s.sheenAlpha <= 0f || crimson) sheen.enabled = false;      // o rolo de doce não tem a luz passando: só as faíscas das pontas
            else
            {
                sheen.enabled = true;
                sheen.sprite = sprite; sheen.sharedMaterial = sheenMaterial;
                sheen.flipX = target.flipX; sheen.flipY = target.flipY;
                sheen.transform.localPosition = Vector3.zero; sheen.transform.localRotation = Quaternion.identity; sheen.transform.localScale = Vector3.one;
                sheen.sortingLayerID = target.sortingLayerID; sheen.sortingOrder = target.sortingOrder + 3;
                sheen.maskInteraction = target.maskInteraction;
                var c = s.sheenColor; c.a = target.color.a; sheen.color = c;
                var u = Mathf.Repeat(time, s.sheenEvery) / Mathf.Max(0.1f, s.sheenSeconds);      // 0..1 enquanto atravessa; depois espera fora
                sheen.GetPropertyBlock(block);
                block.SetVector(RectId, new Vector4(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height));
                block.SetFloat(PhaseId, u <= 1f ? Mathf.Lerp(-0.6f, 1.6f, u) : -9f);
                block.SetFloat(WidthId, s.sheenWidth); block.SetFloat(SlantId, s.sheenSlant);
                block.SetFloat(IntensityId, s.sheenAlpha); block.SetFloat(FlatId, 0f);
                var kindTint = kind == JewelShineKind.Talisman ? s.talismanGlow : kind == JewelShineKind.Seeker ? s.seekerGlow : kind == JewelShineKind.Line ? s.lineGlow : kind == JewelShineKind.Cross ? s.crossGlow : new Color(1f, 0.6f, 0.2f);
                block.SetFloat(ClockId, time); block.SetFloat(IrisId, s.irisAlpha); block.SetFloat(GlintId, s.glintAlpha);
                block.SetFloat(EdgeId, s.edgeAlpha); block.SetColor(EdgeColorId, kindTint);
                sheen.SetPropertyBlock(block);
            }

            // GLOW EMISSIVO em volta, na cor do power-up (a bomba tem o dela)
            if (kind != JewelShineKind.Bomb && rimMaterial != null && s.glowAlpha > 0f && !sheet)
            {
                if (rim == null) rim = Child("Glow de joia");
                rim.enabled = true;
                rim.sprite = sprite; rim.sharedMaterial = rimMaterial;
                rim.flipX = target.flipX; rim.flipY = target.flipY;
                rim.transform.localPosition = Vector3.zero; rim.transform.localRotation = Quaternion.identity;
                rim.transform.localScale = new Vector3(RimScale, RimScale, 1f);
                rim.sortingLayerID = target.sortingLayerID; rim.sortingOrder = target.sortingOrder - 1;
                rim.maskInteraction = target.maskInteraction;
                var tint = kind == JewelShineKind.Talisman ? s.talismanGlow : kind == JewelShineKind.Seeker ? s.seekerGlow : kind == JewelShineKind.Line ? s.lineGlow : s.crossGlow;
                tint.a = Mathf.Clamp01(s.glowAlpha * target.color.a); rim.color = tint;
                var breath = 1f + s.glowPulse * (0.5f + 0.5f * Mathf.Sin(time * 2.4f) - 0.5f);
                rim.GetPropertyBlock(block);
                block.SetColor(CoreId, s.glowCore);
                block.SetVector(PivotId, new Vector4((sprite.rect.x + sprite.pivot.x) / texture.width, (sprite.rect.y + sprite.pivot.y) / texture.height, 0f, 0f));
                block.SetFloat(ScaleId, RimScale);
                block.SetFloat(RadiusId, s.glowRadius * breath);
                block.SetFloat(IntensityId, s.glowIntensity * breath * (kind == JewelShineKind.Seeker ? s.seekerGlowStrength : kind == JewelShineKind.Talisman ? s.talismanGlowStrength : 1f));
                block.SetFloat(FlameId, kind == JewelShineKind.Talisman ? s.talismanFlame : 0f);
                // "para cima da tela" no espaço do sprite: o fogo sobe reto mesmo com a peça girando
                var turned = target.transform.eulerAngles.z * Mathf.Deg2Rad;
                block.SetVector(UpId, new Vector4(Mathf.Sin(turned) * (target.flipX ? -1f : 1f), Mathf.Cos(turned), 0f, 0f));
                block.SetFloat(FalloffId, s.glowFalloff);
                block.SetFloat(ClockId, time); block.SetFloat(FlowId, s.glowFlow);
                block.SetFloat(RainbowId, kind == JewelShineKind.Talisman ? s.talismanRainbow : 0f);
                rim.SetPropertyBlock(block);
            }
            else if (rim != null) rim.enabled = false;

            // FAÍSCAS AFIADAS nas pontas: line (em cima e embaixo do desenho) e X (nas quatro pontas)
            var tipCount = s.tipAlpha <= 0f ? 0 : kind == JewelShineKind.Line ? 2 : kind == JewelShineKind.Cross ? 4 : 0;
            if (tips.Length != tipCount)
            {
                foreach (var sr in tips) if (sr != null) sr.enabled = false;
                foreach (var sr in tipGlows) if (sr != null) sr.enabled = false;
                tips = Children("Faísca da ponta", tipCount); tipGlows = Children("Luz da ponta", tipCount);
            }
            for (var i = 0; i < tipCount; i++)
            {
                Vector2 at;
                if (kind == JewelShineKind.Line)
                {
                    var reach = (i == 0 ? 1f : -1f) * extents.y * s.lineTipReach;
                    if (crimson) reach *= CrimsonLine.VisibleLength;
                    at = (across ? Vector2.right : Vector2.up) * reach;
                }
                else at = new Vector2((i % 2 == 0 ? 1f : -1f) * extents.x, (i < 2 ? 1f : -1f) * extents.y) * s.crossTipReach;
                var u = Mathf.Repeat(time / s.tipEvery + i / (float)tipCount, 1f) / 0.38f;       // pisca em 38% do tempo, uma ponta de cada vez
                var flash = u < 1f ? Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.5f) : 0f;
                var size = s.tipSize * height * (0.35f + 0.65f * flash);
                Flat(tips[i], PowerUpVfxPlayer.JewelStar, at, size, 20f * flash + i * 11f, s.tipColor, s.tipAlpha * flash, 4);
                Flat(tipGlows[i], PowerUpVfxPlayer.JewelDot, at, size * 0.7f, 0f, s.tipColor, 0.5f * s.tipAlpha * flash, 4);
            }

            // FUMAÇA MÍSTICA do talismã: volutas desenhadas (espirais) que nascem embaixo, sobem enrolando atrás dele e somem;
            // por cima, estrelinhas orbitando e piscando. Nada passa por cima do talismã além das estrelinhas.
            var mystic = kind == JewelShineKind.Talisman;
            var puffs = mystic && s.smokeAlpha > 0f ? s.smokePuffs : 0;
            if (smoke.Length != puffs)
            {
                foreach (var sr in smoke) if (sr != null) sr.enabled = false;
                smoke = Children("Voluta", puffs);
            }
            for (var i = 0; i < puffs; i++)
            {
                var life = s.smokeSeconds * (0.8f + 0.4f * Hash(i, 11));
                var clock = time / life + i / (float)puffs + 0.37f * Hash(i, 12);
                var round = Mathf.FloorToInt(clock); var u = clock - round;
                var left = (i + round) % 2 == 0;
                var spread = 0.55f + 0.45f * Hash(i, 13 + round * 5);
                var sway = Mathf.Sin(u * Mathf.PI * 2f + i * 1.7f) * 0.14f;
                // nasce na base, abre para o lado e sobe passando do topo
                var at = new Vector2(((left ? -1f : 1f) * spread * (0.5f + 0.55f * Mathf.Sqrt(u)) + sway) * extents.x, (-0.7f + 1.9f * u) * extents.y);
                var size = s.smokeSize * height * (0.45f + 0.75f * Mathf.Sqrt(u)) * (0.8f + 0.4f * Hash(i, 14 + round));
                var pick = Hash(i, 15 + round);
                var tint = Color.Lerp(pick < 0.4f ? s.smokeA : pick < 0.75f ? s.smokeB : s.smokeC, Color.white, 0.12f);
                var alpha = s.smokeAlpha * Mathf.Clamp01(u / 0.18f) * Mathf.Pow(1f - u, 1.2f) * target.color.a;
                var curl = (left ? 1f : -1f) * (Hash(i, 16 + round) * 60f - 30f + s.smokeCurl * u);
                Flat(smoke[i], Wisp, at, size, curl, tint, alpha, -3, target.sharedMaterial, !left);
            }
            // NÉVOA: três nuvens macias (violeta, rosa, ciano) atrás do talismã, cada uma girando para um lado e respirando
            for (var i = 0; i < haze.Length; i++)
            {
                if (!mystic || s.hazeAlpha <= 0f) { if (haze[i] != null) haze[i].enabled = false; continue; }
                if (haze[i] == null) haze[i] = Child("Névoa " + (i + 1));
                var drift = time * 0.5f + i * 2.094f;
                var at = new Vector2(Mathf.Cos(drift) * extents.x * 0.16f, Mathf.Sin(drift * 1.3f) * extents.y * 0.14f);
                var breath = 1f + 0.07f * Mathf.Sin(time * 1.4f + i * 1.9f);
                var tint = i == 0 ? s.smokeA : i == 1 ? s.smokeB : s.smokeC;
                Flat(haze[i], PowerUpVfxPlayer.JewelSmoke, at, s.hazeSize * height * breath * (1f - 0.12f * i), time * s.hazeSpin * (i % 2 == 0 ? 1f : -1f) + i * 120f, tint,
                    s.hazeAlpha * (0.75f + 0.25f * Mathf.Sin(time * 1.1f + i * 2.4f)) * target.color.a, -3);
            }
            // POEIRA DE ARCO-ÍRIS: grãos redondos que nascem na borda do talismã, saem em espiral, sobem um pouco e apagam
            var grains = mystic && s.prismDustAlpha > 0f ? s.prismDust : 0;
            if (prismDust.Length != grains)
            {
                foreach (var sr in prismDust) if (sr != null) sr.enabled = false;
                prismDust = Children("Poeira", grains);
            }
            for (var i = 0; i < grains; i++)
            {
                var life = s.prismDustSeconds * (0.6f + 0.8f * Hash(i, 31));
                var clock = time / life + Hash(i, 32);
                var round = Mathf.FloorToInt(clock); var u = clock - round;
                var angle = Hash(i, 33 + round * 3) * Mathf.PI * 2f + u * 1.6f * (i % 2 == 0 ? 1f : -1f);      // sai girando
                var reach = 0.82f + 0.75f * Mathf.Sqrt(u);
                var at = new Vector2(Mathf.Cos(angle) * extents.x * reach, Mathf.Sin(angle) * extents.y * reach + 0.35f * extents.y * u * u);
                var twinkle = 0.6f + 0.4f * Mathf.Sin(time * 20f + i * 1.9f);
                var grain = s.prismDustSize * height * (0.5f + 0.9f * Hash(i, 34)) * (1f - 0.5f * u);
                var tint = Color.Lerp(Color.HSVToRGB(Mathf.Repeat(Hash(i, 35 + round) + time * 0.08f, 1f), 0.75f, 1f), Color.white, 0.25f);
                Flat(prismDust[i], PowerUpVfxPlayer.JewelDot, at, grain, 0f, tint, s.prismDustAlpha * twinkle * Mathf.Clamp01(u / 0.1f) * (1f - u) * target.color.a, 4);
            }
            // ONDA DE ARCO-ÍRIS: um aro fino que sai da borda e abre, trocando de cor a cada onda
            if (mystic && s.prismRingAlpha > 0f)
            {
                if (prismRing == null) { prismRing = Child("Onda de arco-íris"); prismRingGlow = Child("Onda de arco-íris (luz)"); }
                var wave = time / s.prismRingEvery; var waveIndex = Mathf.FloorToInt(wave); var w = Mathf.Clamp01((wave - waveIndex) / 0.55f);
                var radius = height * 0.5f * Mathf.Lerp(0.9f, s.prismRingSize, 1f - (1f - w) * (1f - w));
                var ringSize = 2f * radius / PowerUpVfxPlayer.JewelRingRadius;
                var ringTint = Color.HSVToRGB(Mathf.Repeat(waveIndex * 0.19f, 1f), 0.7f, 1f);
                var ringAlpha = s.prismRingAlpha * (1f - w) * (1f - w) * Mathf.Clamp01(w / 0.08f) * target.color.a;
                Flat(prismRing, PowerUpVfxPlayer.JewelRing, Vector2.zero, ringSize, 0f, Color.Lerp(ringTint, Color.white, 0.4f), ringAlpha, -2);
                Flat(prismRingGlow, PowerUpVfxPlayer.JewelDot, Vector2.zero, radius * 2.5f, 0f, ringTint, 0.3f * ringAlpha, -3);
            }
            else if (prismRing != null) { prismRing.enabled = false; prismRingGlow.enabled = false; }
            var moteCount = mystic && s.moteSize > 0f ? s.smokeMotes : 0;
            if (motes.Length != moteCount)
            {
                foreach (var sr in motes) if (sr != null) sr.enabled = false;
                motes = Children("Estrelinha", moteCount);
            }
            for (var i = 0; i < moteCount; i++)
            {
                var turn = time * (0.35f + 0.25f * Hash(i, 21)) * (i % 2 == 0 ? 1f : -1f) + Hash(i, 22) * Mathf.PI * 2f;
                var orbit = 0.95f + 0.3f * Hash(i, 23);
                var at = new Vector2(Mathf.Cos(turn) * extents.x * orbit, Mathf.Sin(turn) * extents.y * orbit * 0.85f + Mathf.Sin(time * 1.1f + i) * 0.06f * extents.y);
                var twinkle = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * (2.2f + 1.6f * Hash(i, 24)) + i * 2.3f), 3f);
                var tint = Color.Lerp(i % 3 == 0 ? s.smokeC : i % 3 == 1 ? s.smokeB : s.smokeA, Color.white, 0.55f);
                Flat(motes[i], PowerUpVfxPlayer.JewelStar, at, s.moteSize * height * (0.4f + 0.6f * twinkle), time * 30f + i * 25f, tint, 0.9f * twinkle * target.color.a, 4);
            }
            if (mystic && s.smokeAura > 0f)
            {
                if (aura == null) aura = Child("Aura mística");
                Flat(aura, PowerUpVfxPlayer.JewelDot, Vector2.zero, height * (1.5f + 0.08f * Mathf.Sin(time * 1.7f)), 0f, s.smokeA, s.smokeAura * target.color.a, -4);
            }
            else if (aura != null) aura.enabled = false;
        }

        void OnDisable() => Hide();
    }
}
