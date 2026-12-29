// ATUALIZAÇÃO (29/12/2026): a arte é a light ball nova de duas metades (roxa, gemas coloridas com aro prata, cinturão
// dourado com o medalhão do raio), render de Tools/models3d/Light-Ball (scripts b_look/b_spin/b_contra/b_sheets,
// visual look_l.json). Os arquivos e o formato são os mesmos: orb.png parada; twist.png com as metades contra-girando
// de 0 até a MEIA VOLTA (cima para a esquerda, baixo para a direita); spin.png com uma volta contra-girando e borrão.
// Parada, a cada RestBurst segundos passam alguns raios azulados pela superfície (CosmicOrbLightning).
// Texto antigo:
// Orbe cósmico (color bomb): bola roxa com joias de vidro e faixa de luz no meio, render do modelo Meshy em
// Tools/models3d/Jeweled-Cosmic-Orb-Model-5cores (LightBall_Cristal.blend, câmera "previa"). A arte fica em
// Resources/Boosters/CosmicOrb:
//  - orb.png: parada, 512 px (a bola ocupa perto de 84% do quadro)
//  - twist.png: 25 quadros da chegada, o topo gira para a direita e a base para a esquerda, até 90° (o jogo vai e volta)
//  - spin.png: 24 quadros de uma volta inteira com motion blur, a ativação
// Os quadros entram pelo mesmo caminho da estrela antiga: LightGlobe (folhas), PowerUpArrivalMotion (chegada),
// ItemMulticolor.SpinCor + LightBallSpin (giro, esticão) e o estilo "Raios" do PowerUpVfxPlayer (raios até as peças).
// Parada (e girando, mais forte), a bola tem raios de "gaiola de Tesla" roxos cruzando de um lado ao outro
// (CosmicOrbLightning, abaixo). Só visual: não decide nada do jogo.
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class CosmicOrb
    {
        public const string Folder = "Boosters/CosmicOrb/";
        /// Desligar volta a peça multicor para a arte anterior (poção ou estrela), para as peças criadas depois.
        public static bool Enabled = true;
        /// Chegada pela torção das duas metades (twist.png: cima para a esquerda, baixo para a direita, até a meia volta,
        /// e volta). Desligado = a chegada antiga, a bola inteira girando pelos quadros do giro até frear de frente.
        public static bool TwistArrival = true;
        /// Tamanho da bola no tabuleiro em relação à arte que ela substitui (1,15 = 15% maior). Os quadros do giro e da
        /// chegada e os raios acompanham, porque são medidos pela arte parada.
        public static float BoardScale = 1.15f;
        /// Raio da bola na arte parada, em fração do lado do quadro (os raios nascem e morrem nessa borda).
        public static float Radius = 0.42f;
        /// Quanto sobra da decoração dourada/arco-íris do efeito de uso (clarões, fitas, órbitas, poeira) quando a bola é
        /// o orbe: 0 = só a bola girando, os raios roxos e os estouros nas peças; 1 = o efeito da estrela inteiro.
        public static float CastDecor = 0f;
        /// Quanto sobra dos brilhos e clarões nas peças marcadas pelo orbe (1 = como na estrela).
        public static float CastTargetGlow = 0.55f;

        static Texture2D restTexture;
        static Sprite restSprite, iconSprite, filledSprite;
        static float restSide, filledFill;
        static bool loaded;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            restTexture = Resources.Load<Texture2D>(Folder + "orb");
            if (restTexture != null) restTexture.wrapMode = TextureWrapMode.Clamp;
        }

        /// true = a arte do orbe está no projeto.
        public static bool HasArt { get { Load(); return restTexture != null; } }

        /// Está ligado e com arte: as folhas de quadros do LightGlobe vêm daqui.
        public static bool Active => Enabled && HasArt;

        /// O sprite é a arte parada do orbe?
        public static bool IsRest(Sprite sprite) => sprite != null && HasArt && sprite.texture == restTexture;

        /// O desenho é o orbe (a arte parada ou um quadro do giro)?
        public static bool Uses(SpriteRenderer view) =>
            view != null && view.sprite != null && (IsRest(view.sprite) || (Active && LightGlobe.IsFrame(view.sprite)));

        /// Troca a arte da peça pela bola, no tamanho da arte que ela substitui, e liga os raios. false = sem o orbe.
        public static bool Apply(ItemMulticolor ball)
        {
            if (!Active || ball == null) return false;
            // o som de uso antigo (tocado pelo motor) fica mudo: a bola nova só tem a energia carregando e a explosão
            ball.CastSound = LightBallLaserV2.Silence;
            var view = ball.GetSpriteRenderer();
            if (view == null) view = ball.GetComponentInChildren<SpriteRenderer>(true);
            if (view == null) return false;
            if (!IsRest(view.sprite) && !LightGlobe.IsFrame(view.sprite))
            {
                var old = view.sprite;
                var side = (old != null ? Mathf.Max(old.bounds.size.x, old.bounds.size.y) : 1.9f) * BoardScale;
                var art = Rest(side);
                if (art == null) return false;
                view.sprite = art;
            }
            view.enabled = true;          // peça reaproveitada: o desenho pode ter sumido no estouro
            CosmicOrbLightning.Attach(view);
            return true;
        }

        /// Ícone para a UI (modais, loja, introduções): a arte parada recortada na borda da bola, para encher o
        /// quadro do ícone como a poção enchia. null sem a arte.
        public static Sprite Icon
        {
            get
            {
                Load();
                if (restTexture == null) return null;
                if (iconSprite != null) return iconSprite;
                var margin = Mathf.RoundToInt(restTexture.width * (0.5f - Radius) * 0.9f);
                var rect = new Rect(margin, margin, restTexture.width - 2 * margin, restTexture.height - 2 * margin);
                iconSprite = Sprite.Create(restTexture, rect, new Vector2(0.5f, 0.5f), rect.width, 0, SpriteMeshType.FullRect);
                iconSprite.name = "orb icon";
                iconSprite.hideFlags = HideFlags.HideAndDontSave;
                return iconSprite;
            }
        }

        /// Ícone com folga: a bola ocupa "fill" (0..1) do lado do sprite, centrada, o resto transparente. Para quadros
        /// onde a bola não pode encher tudo (cartas da loja) sem mexer na escala do objeto. Uma textura por fill.
        public static Sprite IconFilled(float fill)
        {
            Load();
            if (restTexture == null) return null;
            fill = Mathf.Clamp(fill, 0.2f, 1f);
            if (filledSprite != null && Mathf.Abs(filledFill - fill) < 1e-3f) return filledSprite;
            var ballPx = 2f * Radius * restTexture.width;
            var size = Mathf.Clamp(Mathf.RoundToInt(ballPx / fill), 16, 2048);
            // Blit com a origem encolhida e centrada; fora da bola as UVs saem de 0..1 e o Clamp da textura repete a
            // borda (transparente)
            var scale = (float)size / restTexture.width;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            Graphics.Blit(restTexture, rt, new Vector2(scale, scale), new Vector2(0.5f - 0.5f * scale, 0.5f - 0.5f * scale));
            RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "orb icon padded", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            tex.Apply(false, true);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            if (filledSprite != null) { Object.DestroyImmediate(filledSprite.texture); Object.DestroyImmediate(filledSprite); }
            filledSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            filledSprite.name = "orb icon";
            filledSprite.hideFlags = HideFlags.HideAndDontSave;
            filledFill = fill;
            return filledSprite;
        }

        /// A arte parada com "side" unidades de lado (uma só, reaproveitada pelas peças).
        public static Sprite Rest(float side)
        {
            Load();
            if (restTexture == null) return null;
            if (restSprite != null && Mathf.Abs(restSide - side) < 1e-4f) return restSprite;
            restSprite = Sprite.Create(restTexture, new Rect(0, 0, restTexture.width, restTexture.height), new Vector2(0.5f, 0.5f),
                restTexture.width / Mathf.Max(0.01f, side), 0, SpriteMeshType.FullRect);
            restSprite.name = "orb";      // o LightGlobe reconhece a arte parada pelo nome
            restSprite.hideFlags = HideFlags.HideAndDontSave;
            restSide = side;
            return restSprite;
        }
    }

    /// Raios de gaiola de Tesla por cima do orbe: arcos roxos emissivos que nascem num ponto da esfera, cruzam para o
    /// outro lado seguindo a curva dela (um grande círculo da frente, projetado) e somem; o traçado treme a cada
    /// poucos milissegundos. Desenhados com LineRenderers (miolo claro + luz larga) no espaço do desenho da peça,
    /// então acompanham a queda, o esticão do giro e a máscara do tabuleiro.
    [AddComponentMenu("Royal Aves/Cosmic Orb Lightning")]
    public sealed class CosmicOrbLightning : MonoBehaviour
    {
        /// Força geral dos raios (0 = desligados).
        public static float Strength = 1f;
        /// Arcos vivos ao mesmo tempo: parada e girando (ativação).
        public static int Arcs = 2, SpinArcs = 6;
        /// Vida de cada arco (s, mínimo e máximo) e de quanto em quanto tempo o traçado treme (s).
        public static Vector2 Life = new Vector2(0.10f, 0.28f);
        public static float Flicker = 0.04f;
        /// Largura do miolo e da luz em volta e tremor do traçado, em fração do lado da arte.
        public static float CoreWidth = 0.020f, GlowWidth = 0.095f, Jitter = 0.05f;
        // 29/12/2026: azulados (antes roxos 0.95/0.85/1 e 0.70/0.32/1), para aparecerem em cima do corpo roxo da bola nova
        public static Color Core = new Color(0.90f, 0.97f, 1f), Glow = new Color(0.30f, 0.58f, 1f);
        public static float CoreAlpha = 1f, GlowAlpha = 0.9f;
        /// Girando: quanto os arcos ficam mais rápidos e mais fortes.
        public static float SpinBoost = 2f;
        /// Parada: pausa (s, mínimo e máximo) entre um raio e o próximo na mesma vaga. Girando não há pausa.
        public static Vector2 Rest = new Vector2(2.0f, 5.0f);
        /// Parada: no máximo quantos raios ao mesmo tempo (os modificadores só soltam um raio de vez em quando).
        public static int IdleMax = 1;
        /// Só o orbe, parado: de quanto em quanto tempo (s) passa uma leva de raios, quantos raios por leva (cada um num
        /// lugar da superfície) e quanto cada um dura (s, mínimo e máximo).
        public static float RestBurst = 5f;
        public static int BurstArcs = 3;
        public static Vector2 BurstLife = new Vector2(0.16f, 0.40f);

        const int Segments = 16, MaxArcs = 6;
        const string ShaderName = "RoyalAves/CosmicArc", ShaderResource = "Shaders/CosmicArc";

        sealed class Arc
        {
            public bool alive;
            public Vector3 p0, p1;                  // pontos da esfera (unitários, z > 0: lado da frente)
            public float born, life, rolled, bright;
            public readonly float[] wobble = new float[Segments + 1];
            public LineRenderer glow, core;
        }

        static Material glowMaterial, coreMaterial, glowAlphaMaterial, coreAlphaMaterial;
        static AnimationCurve taper;
        static bool materialsMade;
        const string AlphaShaderName = "RoyalAves/CosmicArcAlpha", AlphaShaderResource = "Shaders/CosmicArcAlpha";

        /// Variante dos raios para outra peça (sem estilo = o orbe, com os valores estáticos acima).
        public sealed class Style
        {
            public Color core, glow;
            public int arcs = 2, spinArcs = 4;
            public Vector2 life = new Vector2(0.10f, 0.28f);
            public float strength = 1f, jitter = 0.05f, coreWidth = 0.020f, glowWidth = 0.095f;
            /// Tubo de vidro (line cleaner) em vez de esfera: os arcos vão de uma tampa à outra, cruzando em diagonal pela
            /// frente do vidro, sempre com arcos vivos (contínuos). Medidas em fração do lado da arte.
            public bool tube, line, rocket, bomb;
            /// Tubo com luz somada (como o orbe) em vez de por alfa: o dourado aparece por cima do dourado da arte.
            public bool additive;
            public float tubeHalfLength = 0.105f, tubeHalfWidth = 0.245f;
            /// Tubo inclinado (foguete, bomba): direção do eixo em graus (NaN = vertical/horizontal pelo "across"), centro
            /// do tubo em fração do lado a partir do pivô, e quanto a largura afina na ponta u = +1 (1 = cilindro).
            public float axisAngle = float.NaN, narrowEnd = 1f;
            public Vector2 centre;
            public System.Func<SpriteRenderer, bool> uses, across;
            /// A peça está sendo usada (raios mais fortes e rápidos, como o orbe girando).
            public System.Func<CosmicOrbLightning, bool> active;
        }

        /// Raios do line cleaner: os mesmos arcos, em azul mágico, contínuos dentro do vidro do núcleo.
        public static Color LineCore = new Color(0.80f, 0.96f, 1f), LineGlow = new Color(0.18f, 0.52f, 1f);
        public static float LineStrength = 1.3f;
        /// Raios do foguete: dourados, correndo pelo corpo do bico até a base.
        public static Color RocketCore = new Color(1f, 0.95f, 0.70f), RocketGlow = new Color(1f, 0.72f, 0.15f);
        public static float RocketStrength = 0.9f;
        /// Raios da bomba rubi: avermelhados, dentro do vidro da cápsula.
        public static Color BombCore = new Color(1f, 0.85f, 0.80f), BombGlow = new Color(1f, 0.18f, 0.12f);
        public static float BombStrength = 1.0f;

        SpriteRenderer view;
        ItemMulticolor ball;
        Item item;
        Transform root;
        Style style;
        readonly Arc[] arcs = new Arc[MaxArcs];
        readonly Vector3[] points = new Vector3[Segments + 1];

        /// O componente dos raios no desenho (criado na primeira vez).
        public static CosmicOrbLightning Attach(SpriteRenderer view)
        {
            if (view == null) return null;
            var arcs = view.GetComponent<CosmicOrbLightning>();
            if (arcs == null) arcs = view.gameObject.AddComponent<CosmicOrbLightning>();
            arcs.view = view;
            arcs.ball = view.GetComponentInParent<ItemMulticolor>();
            arcs.item = view.GetComponentInParent<Item>();
            return arcs;
        }

        // Usada: a peça entrou na destruição (a bomba carregando, o foguete voando com carga).
        static bool InUse(CosmicOrbLightning arcs) => arcs.item != null && arcs.item.destroying;

        /// Os raios dourados do foguete (FireworkRocket): arcos que correm pelo corpo no comprimento, inclinados como a
        /// arte (bico em cima à esquerda), afinando para o bico. Ligam sozinhos quando a arte parada está no desenho.
        public static CosmicOrbLightning AttachRocket(SpriteRenderer view)
        {
            var arcs = Attach(view);
            if (arcs == null) return null;
            arcs.style = new Style
            {
                rocket = true, tube = true, additive = true, arcs = 2, spinArcs = 4, life = new Vector2(0.30f, 0.6f),
                jitter = 0.03f, coreWidth = 0.020f, glowWidth = 0.110f,
                axisAngle = FireworkRocket.AxisAngle, centre = new Vector2(-0.075f, 0.07f),
                tubeHalfLength = 0.27f, tubeHalfWidth = 0.20f, narrowEnd = 0.5f,
                uses = v => FireworkRocket.IsRest(v.sprite) && !FireworkRocket.LanternArt, active = InUse,      // a lanterna não leva os raios do foguete
            };
            return arcs;
        }

        /// Os raios avermelhados da bomba rubi (TntBox): arcos de uma borda à outra do vidro da cápsula, no eixo
        /// inclinado da arte. Ligam sozinhos quando a arte da bomba está no desenho.
        public static CosmicOrbLightning AttachBomb(SpriteRenderer view)
        {
            var arcs = Attach(view);
            if (arcs == null) return null;
            arcs.style = new Style
            {
                bomb = true, tube = true, additive = true, arcs = 2, spinArcs = 4, life = new Vector2(0.30f, 0.6f),
                jitter = 0.03f, coreWidth = 0.020f, glowWidth = 0.100f,
                axisAngle = 69f, centre = new Vector2(0.01f, -0.06f),
                tubeHalfLength = 0.12f, tubeHalfWidth = 0.28f,
                uses = v => TntBox.IsRest(v.sprite), active = InUse,
            };
            return arcs;
        }

        /// Os raios azuis do line cleaner (núcleo Crimson): ligam sozinhos quando a arte do núcleo está no desenho.
        public static CosmicOrbLightning AttachLine(SpriteRenderer view)
        {
            var arcs = Attach(view);
            if (arcs == null) return null;
            arcs.style = new Style
            {
                line = true, tube = true, arcs = 2, spinArcs = 2, life = new Vector2(0.35f, 0.7f),
                jitter = 0.03f, coreWidth = 0.016f, glowWidth = 0.085f,
                uses = v => CrimsonLine.IsArt(v.sprite), across = v => CrimsonLine.IsHorizontal(v.sprite),
            };
            return arcs;
        }

        static void MakeMaterials()
        {
            if (materialsMade) return;
            materialsMade = true;
            var shader = Shader.Find(ShaderName);
            if (shader == null) shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null) { Debug.LogWarning("CosmicOrb: shader " + ShaderName + " não encontrado; sem raios."); return; }
            glowMaterial = new Material(shader) { name = "Cosmic arc glow", hideFlags = HideFlags.HideAndDontSave, mainTexture = Profile(2.2f) };
            coreMaterial = new Material(shader) { name = "Cosmic arc core", hideFlags = HideFlags.HideAndDontSave, mainTexture = Profile(0.7f) };
            taper = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.12f, 1f), new Keyframe(0.88f, 1f), new Keyframe(1f, 0.35f));
            // variante por alfa (line cleaner: azul por cima do vidro vermelho, sem somar)
            var alphaShader = Shader.Find(AlphaShaderName);
            if (alphaShader == null) alphaShader = Resources.Load<Shader>(AlphaShaderResource);
            if (alphaShader == null) alphaShader = shader;
            glowAlphaMaterial = new Material(alphaShader) { name = "Cosmic arc glow (alfa)", hideFlags = HideFlags.HideAndDontSave, mainTexture = glowMaterial.mainTexture };
            coreAlphaMaterial = new Material(alphaShader) { name = "Cosmic arc core (alfa)", hideFlags = HideFlags.HideAndDontSave, mainTexture = coreMaterial.mainTexture };
        }

        // Perfil da largura: alfa cheio no meio, caindo para as bordas (expoente alto = luz macia).
        static Texture2D Profile(float power)
        {
            const int n = 64;
            var texture = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[n];
            for (var i = 0; i < n; i++)
            {
                var v = 1f - Mathf.Abs((i + 0.5f) / n * 2f - 1f);
                pixels[i] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(v), power));
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        LineRenderer Line(string name, Material material, int depth)
        {
            if (root == null)
            {
                var go = new GameObject("Cosmic arcs") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                // um tiquinho mais perto da câmera que o desenho, na mesma ordem (como o borrão do LightBallSpin)
                go.transform.localPosition = new Vector3(0f, 0f, -0.0064f);
                root = go.transform;
            }
            var child = new GameObject(name) { hideFlags = HideFlags.DontSave };
            child.transform.SetParent(root, false);
            child.transform.localPosition = new Vector3(0f, 0f, -0.0001f * depth);
            var line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.alignment = LineAlignment.TransformZ;
            line.textureMode = LineTextureMode.Stretch;
            line.numCornerVertices = 2;
            line.numCapVertices = 3;
            line.widthCurve = taper;
            line.sharedMaterial = material;
            line.positionCount = Segments + 1;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        // Ponto da frente da esfera: em volta (theta) e do centro para a borda (phi).
        static Vector3 Surface(float theta, float phi) =>
            new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Sin(phi) * Mathf.Sin(theta), Mathf.Cos(phi));

        void Spawn(Arc arc, float now, float boost, bool spinning = true)
        {
            arc.alive = true;
            arc.born = now;
            arc.rolled = -1f;
            var life = style != null ? style.life : spinning ? Life : BurstLife;
            arc.life = Random.Range(life.x, life.y) / boost;
            if (style != null && style.tube)
            {
                // de uma tampa do vidro à outra, cruzando em diagonal pela frente do tubo (x = ângulo em volta, y = eixo)
                var a0 = Random.Range(-1.0f, 1.0f);
                var a1 = Mathf.Clamp(a0 + Random.Range(0.8f, 1.8f) * (a0 > 0f ? -1f : 1f), -1.05f, 1.05f);
                arc.p0 = new Vector3(a0, -1f, 0f);
                arc.p1 = new Vector3(a1, 1f, 0f);
                if (Random.value < 0.5f) { var swap = arc.p0; arc.p0 = arc.p1; arc.p1 = swap; }
                return;
            }
            var theta = Random.Range(0f, Mathf.PI * 2f);
            var shortArc = Random.value < 0.3f;
            // sai perto da borda e cruza para o outro lado (ou, às vezes, um arco curto)
            arc.p0 = Surface(theta, Random.Range(0.9f, 1.45f));
            arc.p1 = Surface(theta + (shortArc ? Random.Range(1.0f, 1.8f) : Mathf.PI + Random.Range(-0.8f, 0.8f)) * (Random.value < 0.5f ? 1f : -1f), Random.Range(0.5f, 1.45f));
        }

        void Roll(Arc arc)
        {
            var w = arc.wobble;
            w[0] = 0f; w[Segments] = 0f;
            Displace(w, 0, Segments, 1f);
            arc.bright = Random.Range(0.55f, 1f);
        }

        // Deslocamento do ponto do meio: relâmpago fractal (cada nível treme pela metade do anterior).
        static void Displace(float[] w, int lo, int hi, float amp)
        {
            var mid = (lo + hi) / 2;
            if (mid == lo || mid == hi) return;
            w[mid] = 0.5f * (w[lo] + w[hi]) + Random.Range(-amp, amp);
            Displace(w, lo, mid, amp * 0.55f);
            Displace(w, mid, hi, amp * 0.55f);
        }

        void LateUpdate()
        {
            if (manual) return;
            var spinning = ball != null ? ball.IsSpinning : style != null && style.active != null && style.active(this);
            Step(Time.time, spinning);
        }

        bool manual;
        float idleUntil = -1f;      // parada: próximo raio só depois desta hora

        /// Um passo fora do jogo (janela de preview ou render de teste, que não rodam LateUpdate).
        public void ManualStep(float now, bool spinning) { manual = true; Step(now, spinning); }

        void Step(float now, bool spinning)
        {
            if (view == null) return;
            var st = style;
            if (st != null && st.line) { st.core = LineCore; st.glow = LineGlow; st.strength = LineStrength; }
            if (st != null && st.rocket) { st.core = RocketCore; st.glow = RocketGlow; st.strength = RocketStrength; }
            if (st != null && st.bomb) { st.core = BombCore; st.glow = BombGlow; st.strength = BombStrength; }
            // light ball parada com outro desenho (a estrela do prefab, devolvida pelo Animator ou pelo reuso da peça): volta ao orbe
            if (st == null && ball != null && CosmicOrb.Active && !spinning && !ball.destroying && ball.Phase == ItemMulticolor.SequencePhase.Idle
                && view.sprite != null && !CosmicOrb.IsRest(view.sprite) && !LightGlobe.IsFrame(view.sprite))
            {
                var old = view.sprite;
                var rest = CosmicOrb.Rest(Mathf.Max(old.bounds.size.x, old.bounds.size.y) * CosmicOrb.BoardScale);
                if (rest != null) view.sprite = rest;
            }
            var strength = Strength * (st != null ? st.strength : 1f);
            var on = strength > 0.001f && view.enabled && view.sprite != null && (st != null ? st.uses(view) : CosmicOrb.Uses(view));
            if (!on) { Hide(); return; }
            MakeMaterials();
            if (glowMaterial == null) return;

            var boost = spinning ? Mathf.Max(1f, SpinBoost) : 1f;
            // o orbe parado solta uma leva de BurstArcs raios a cada RestBurst segundos; as outras peças seguem com Rest/IdleMax
            var orbIdle = st == null && !spinning;
            var want = Mathf.Clamp(spinning ? (st != null ? st.spinArcs : SpinArcs) : orbIdle ? BurstArcs : Mathf.Min(IdleMax, st != null ? st.arcs : Arcs), 0, MaxArcs);
            var side = Mathf.Max(0.01f, Mathf.Max(view.sprite.bounds.size.x, view.sprite.bounds.size.y));
            var radius = CosmicOrb.Radius * side;
            var jitter = st != null ? st.jitter : Jitter;
            var coreWidth = st != null ? st.coreWidth : CoreWidth;
            var glowWidth = st != null ? st.glowWidth : GlowWidth;
            var coreColor = st != null ? st.core : Core;
            var glowColor = st != null ? st.glow : Glow;
            var tube = st != null && st.tube;
            var across = tube && st.across != null && st.across(view);

            if (idleUntil < 0f) idleUntil = now + Random.Range(0.3f, orbIdle ? RestBurst : Rest.y);      // cada peça começa num tempo diferente
            var alive = 0;
            for (var i = 0; i < arcs.Length; i++)
            {
                var arc = arcs[i] ?? (arcs[i] = new Arc());
                if (arc.alive && now - arc.born > arc.life) { arc.alive = false; if (!spinning) idleUntil = Mathf.Max(idleUntil, now + (orbIdle ? RestBurst : Random.Range(Rest.x, Rest.y))); }
                if (arc.alive) alive++;
            }
            for (var i = 0; i < arcs.Length && alive < want; i++)
                if (!arcs[i].alive && (spinning || now >= idleUntil)) { Spawn(arcs[i], now, boost, spinning); alive++; }

            for (var i = 0; i < arcs.Length; i++)
            {
                var arc = arcs[i];
                if (!arc.alive)
                {
                    if (arc.glow != null) { arc.glow.enabled = false; arc.core.enabled = false; }
                    continue;
                }
                if (arc.glow == null)
                {
                    arc.glow = Line("Arco " + (i + 1) + " (luz)", tube && !st.additive ? glowAlphaMaterial : glowMaterial, 1);
                    arc.core = Line("Arco " + (i + 1) + " (miolo)", tube && !st.additive ? coreAlphaMaterial : coreMaterial, 2);
                }
                if (now - arc.rolled >= Flicker / boost) { Roll(arc); arc.rolled = now; }

                var age = now - arc.born;
                var envelope = Mathf.Min(1f, age / 0.035f) * Mathf.Clamp01((arc.life - age) / 0.06f);
                var k = strength * arc.bright * envelope * (spinning ? 1.25f : 1f);

                if (tube)
                {
                    // tubo: posição no eixo linear de uma tampa à outra, ângulo em volta do vidro interpolado (diagonal
                    // na frente do cilindro); o tremor é atravessado ao eixo
                    var axis = across ? Vector3.right : Vector3.up;
                    var wide = across ? Vector3.up : Vector3.right;
                    if (!float.IsNaN(st.axisAngle))
                    {
                        var rad = st.axisAngle * Mathf.Deg2Rad;
                        axis = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
                        wide = new Vector3(axis.y, -axis.x, 0f);
                    }
                    var centre = new Vector3(st.centre.x * side, st.centre.y * side, 0f);
                    for (var j = 0; j <= Segments; j++)
                    {
                        var t = j / (float)Segments;
                        var a = Mathf.Lerp(arc.p0.x, arc.p1.x, t);
                        var u = Mathf.Lerp(arc.p0.y, arc.p1.y, t);
                        var lift = Mathf.Sin(t * Mathf.PI);
                        var halfWidth = st.tubeHalfWidth * Mathf.Lerp(1f, st.narrowEnd, Mathf.Clamp01(u));
                        points[j] = centre + axis * (u * st.tubeHalfLength * side) + wide * (Mathf.Sin(a) * halfWidth * side + jitter * side * arc.wobble[j] * (0.35f + 0.65f * lift));
                    }
                }
                else
                {
                    // grande círculo entre os dois pontos, projetado na frente; o tremor é de lado, preso nas pontas
                    var omega = Mathf.Acos(Mathf.Clamp(Vector3.Dot(arc.p0, arc.p1), -1f, 1f));
                    var sinOmega = Mathf.Sin(omega);
                    var chord = new Vector3(arc.p1.x - arc.p0.x, arc.p1.y - arc.p0.y, 0f);
                    var sideways = chord.sqrMagnitude > 1e-6f ? new Vector3(-chord.y, chord.x, 0f).normalized : Vector3.up;
                    for (var j = 0; j <= Segments; j++)
                    {
                        var t = j / (float)Segments;
                        var s = sinOmega > 1e-4f ? (Mathf.Sin((1f - t) * omega) * arc.p0 + Mathf.Sin(t * omega) * arc.p1) / sinOmega : arc.p0;
                        var lift = Mathf.Sin(t * Mathf.PI);
                        points[j] = new Vector3(s.x * radius, s.y * radius, 0f) + sideways * (jitter * side * arc.wobble[j] * (0.35f + 0.65f * lift));
                    }
                }
                Draw(arc.glow, glowWidth * side * (0.8f + 0.2f * arc.bright), glowColor, GlowAlpha * k);
                Draw(arc.core, coreWidth * side * (0.7f + 0.3f * arc.bright), coreColor, CoreAlpha * k);
            }
        }

        void Draw(LineRenderer line, float width, Color color, float alpha)
        {
            line.SetPositions(points);
            line.widthMultiplier = width;
            color.a = Mathf.Clamp01(alpha);
            line.startColor = color; line.endColor = color;
            line.sortingLayerID = view.sortingLayerID;
            line.sortingOrder = view.sortingOrder;
            line.maskInteraction = view.maskInteraction;
            line.enabled = true;
        }

        /// Apaga os arcos (a bola sumiu ou não é mais o orbe).
        public void Hide()
        {
            foreach (var arc in arcs)
            {
                if (arc == null) continue;
                arc.alive = false;
                if (arc.glow != null) { arc.glow.enabled = false; arc.core.enabled = false; }
            }
        }

        void OnDisable() => Hide();

        void OnDestroy()
        {
            if (root == null) return;
            if (Application.isPlaying) Destroy(root.gameObject); else DestroyImmediate(root.gameObject);
        }
    }
}
