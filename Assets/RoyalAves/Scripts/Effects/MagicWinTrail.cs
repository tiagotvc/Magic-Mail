// Bônus do fim da fase no nosso estilo. Quando os objetivos são concluídos, o motor transforma cada jogada que sobrou
// num power-up: um projétil sai do contador de jogadas até uma peça, e ela vira um Limpa-linha (depois todos disparam).
// O projétil era o "winTrail" do pacote original (um míssil branco). Aqui ele vira um cometa mágico: miolo dourado,
// halo violeta, rastro de faíscas rosa, violeta e douradas, e um estouro de estrelas na chegada.
// A regra não muda: quem move o projétil, escolhe a peça e faz a troca continua sendo o motor (TrailEffect e
// LevelManager.PreWinLoop). Só o desenho é trocado, e só enquanto o jogo roda (a cena e o prefab não mudam).
// Tudo é desenhado por código, sem arte nova.
using System.Collections.Generic;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Effects;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class MagicWinTrail : MonoBehaviour
    {
        /// Desligar devolve o projétil do pacote (vale a partir da próxima fase carregada).
        public static bool Enabled = true;
        public static Color Core = new Color(1f, 0.96f, 0.74f), Halo = new Color(0.72f, 0.36f, 1f), Pink = new Color(1f, 0.36f, 0.82f), Gold = new Color(1f, 0.80f, 0.28f);
        /// Tamanhos em casas do tabuleiro.
        public static float CoreSize = 0.42f, HaloSize = 1.05f, SparkSize = 0.34f;
        /// Faíscas do rastro por segundo e quanto cada uma dura.
        public static float SparksPerSecond = 70f, SparkLife = 0.5f;

        static GameObject template, burstTemplate;
        static int sortingLayer, sortingOrder = 200;
        static Sprite disc, star, ring;

        [System.NonSerialized] bool isTemplate;
        bool built, arrived;
        float age, emit, still, cell = 1.2f;
        Vector3 last;
        SpriteRenderer core, halo, glint;
        Transform holder;
        readonly List<Spark> sparks = new List<Spark>();

        sealed class Spark { public SpriteRenderer drawn; public float age, life, size, spin; public Vector3 drift; public Color color; }

        // Vigia: a cada fase carregada, o projétil do motor passa a ser o cometa.
        sealed class Watcher : MonoBehaviour
        {
            void Update()
            {
                if (!Enabled) return;
                var game = LevelManager.THIS;
                if (game == null || game.winTrail == null || game.winTrail == template) return;
                // mesma camada de desenho do projétil original, para ficar por cima das peças como ele ficava
                foreach (var drawn in game.winTrail.GetComponentsInChildren<Renderer>(true))
                    if (drawn.sortingOrder >= sortingOrder || sortingLayer == 0) { sortingLayer = drawn.sortingLayerID; sortingOrder = Mathf.Max(sortingOrder, drawn.sortingOrder); }
                game.winTrail = Template();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            var go = new GameObject("Cometa do bônus final (vigia)") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        // O motor faz Instantiate(winTrail): o modelo precisa estar ligado (as cópias rodam uma corrotina logo ao nascer),
        // então ele fica ligado, longe da tela, e não desenha nada.
        static GameObject Template()
        {
            if (template != null) return template;
            burstTemplate = new GameObject("Estouro do cometa (modelo)") { hideFlags = HideFlags.HideInHierarchy };
            burstTemplate.transform.position = new Vector3(0f, -10000f, 0f);
            DontDestroyOnLoad(burstTemplate);
            burstTemplate.AddComponent<MagicWinBurst>().isTemplate = true;

            template = new GameObject("Cometa do bônus final (modelo)") { hideFlags = HideFlags.HideInHierarchy };
            template.transform.position = new Vector3(0f, -10000f, 0f);
            DontDestroyOnLoad(template);
            template.AddComponent<TrailEffect>().explosion = burstTemplate;
            template.AddComponent<MagicWinTrail>().isTemplate = true;
            return template;
        }

        internal static Sprite Disc => disc != null ? disc : disc = Draw(64, (x, y) => { var a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return a * a; });
        internal static Sprite Star => star != null ? star : star = Draw(64, (x, y) =>
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            var rays = Mathf.Exp(-(ax * 5f + ay * 40f)) + Mathf.Exp(-(ax * 40f + ay * 5f));
            return Mathf.Clamp01((rays + Mathf.Exp(-(x * x + y * y) * 50f)) * Mathf.Clamp01(1.15f - Mathf.Sqrt(x * x + y * y)));
        });
        internal static Sprite Ring => ring != null ? ring : ring = Draw(128, (x, y) => { var d = (Mathf.Sqrt(x * x + y * y) - 0.80f) / 0.09f; return Mathf.Exp(-d * d); });

        // Textura branca com o alfa dado por shape(x, y), x e y de -1 a 1; o sprite mede 1 unidade de lado.
        static Sprite Draw(int size, System.Func<float, float, float> shape)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (var j = 0; j < size; j++)
                for (var i = 0; i < size; i++)
                {
                    var a = Mathf.Clamp01(shape((i + 0.5f) / size * 2f - 1f, (j + 0.5f) / size * 2f - 1f));
                    pixels[j * size + i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        internal static SpriteRenderer Layer(Transform parent, string name, Sprite sprite, int above)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var drawn = go.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            drawn.sortingLayerID = sortingLayer; drawn.sortingOrder = sortingOrder + above;
            return drawn;
        }

        internal static float Cell => LevelManager.THIS != null && LevelManager.THIS.squareWidth > 0.01f ? LevelManager.THIS.squareWidth : 1.2f;

        void Build()
        {
            built = true;
            cell = Cell;
            last = transform.position;
            halo = Layer(transform, "Halo", Disc, 0);
            core = Layer(transform, "Miolo", Disc, 2);
            glint = Layer(transform, "Brilho", Star, 3);
            holder = new GameObject("Rastro do cometa").transform;      // solto no mundo: as faíscas ficam para trás
            Destroy(gameObject, 6f);      // se o bônus for pulado, o motor não remove o projétil
        }

        void Update()
        {
            if (isTemplate) return;
            if (!built) Build();
            var dt = Time.deltaTime;
            age += dt;
            var moved = (transform.position - last).magnitude;
            last = transform.position;
            if (!arrived)
            {
                still = moved < 0.0005f ? still + dt : 0f;
                if (age > 0.2f && still > 0.05f) arrived = true;      // o motor parou o projétil na peça
            }

            var pulse = 1f + 0.12f * Mathf.Sin(age * 38f);
            var grow = Mathf.SmoothStep(0f, 1f, age / 0.08f);
            var show = arrived ? 0f : grow;
            halo.enabled = core.enabled = glint.enabled = show > 0.001f;
            halo.transform.localScale = Vector3.one * (HaloSize * cell * pulse * show);
            halo.color = new Color(Halo.r, Halo.g, Halo.b, 0.55f);
            core.transform.localScale = Vector3.one * (CoreSize * cell * show);
            core.color = new Color(Core.r, Core.g, Core.b, 1f);
            glint.transform.localScale = Vector3.one * (CoreSize * 2.4f * cell * pulse * show);
            glint.transform.localRotation = Quaternion.Euler(0f, 0f, age * 240f);
            glint.color = Color.white;

            if (!arrived)
            {
                emit += dt * SparksPerSecond;
                while (emit >= 1f) { emit -= 1f; Emit(); }
            }
            for (var i = sparks.Count - 1; i >= 0; i--)
            {
                var spark = sparks[i];
                spark.age += dt;
                if (spark.age >= spark.life) { Destroy(spark.drawn.gameObject); sparks.RemoveAt(i); continue; }
                var k = spark.age / spark.life;
                spark.drawn.transform.position += spark.drift * dt;
                spark.drawn.transform.localRotation = Quaternion.Euler(0f, 0f, spark.spin * spark.age);
                spark.drawn.transform.localScale = Vector3.one * (spark.size * (1f - k * 0.7f));
                spark.drawn.color = new Color(spark.color.r, spark.color.g, spark.color.b, (1f - k) * (1f - k));
            }
        }

        void Emit()
        {
            var pick = Random.value;
            var color = pick < 0.4f ? Halo : pick < 0.75f ? Pink : Gold;
            var drawn = Layer(holder, "Faísca", Random.value < 0.55f ? Star : Disc, 1);
            drawn.transform.position = transform.position + (Vector3)(Random.insideUnitCircle * (0.16f * cell));
            sparks.Add(new Spark
            {
                drawn = drawn, color = color, life = SparkLife * Random.Range(0.6f, 1.2f), size = SparkSize * cell * Random.Range(0.5f, 1.2f),
                spin = Random.Range(-260f, 260f), drift = (Vector3)(Random.insideUnitCircle * (0.35f * cell)) + Vector3.down * (0.25f * cell)
            });
        }

        void OnDestroy()
        {
            if (holder != null) Destroy(holder.gameObject);
        }
    }

    /// Estouro na chegada do cometa: clarão, anel violeta e estrelas saindo. Some sozinho.
    public sealed class MagicWinBurst : MonoBehaviour
    {
        public static float Seconds = 0.55f;
        public static int Stars = 9;

        [System.NonSerialized] internal bool isTemplate;
        bool built;
        float age, cell = 1.2f;
        SpriteRenderer flash, ring;
        SpriteRenderer[] stars;
        Vector2[] directions;
        float[] reach;

        void Build()
        {
            built = true;
            cell = MagicWinTrail.Cell;
            flash = MagicWinTrail.Layer(transform, "Clarão", MagicWinTrail.Disc, 2);
            ring = MagicWinTrail.Layer(transform, "Anel", MagicWinTrail.Ring, 1);
            stars = new SpriteRenderer[Stars]; directions = new Vector2[Stars]; reach = new float[Stars];
            for (var i = 0; i < Stars; i++)
            {
                stars[i] = MagicWinTrail.Layer(transform, "Estrela", MagicWinTrail.Star, 3);
                var angle = (i + Random.Range(-0.3f, 0.3f)) / Stars * Mathf.PI * 2f;
                directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                reach[i] = Random.Range(0.55f, 1.05f);
            }
        }

        void Update()
        {
            if (isTemplate) return;
            if (!built) Build();
            age += Time.deltaTime;
            var k = Mathf.Clamp01(age / Seconds);
            if (k >= 1f) { Destroy(gameObject); return; }
            var ease = 1f - (1f - k) * (1f - k);
            flash.transform.localScale = Vector3.one * (cell * Mathf.Lerp(0.6f, 1.5f, ease));
            flash.color = new Color(MagicWinTrail.Core.r, MagicWinTrail.Core.g, MagicWinTrail.Core.b, Mathf.Clamp01(1f - k * 2.2f));
            ring.transform.localScale = Vector3.one * (cell * Mathf.Lerp(0.5f, 1.9f, ease));
            ring.color = new Color(MagicWinTrail.Halo.r, MagicWinTrail.Halo.g, MagicWinTrail.Halo.b, (1f - k) * 0.9f);
            for (var i = 0; i < stars.Length; i++)
            {
                var color = i % 3 == 0 ? MagicWinTrail.Gold : i % 3 == 1 ? MagicWinTrail.Pink : MagicWinTrail.Halo;
                stars[i].transform.localPosition = directions[i] * (cell * reach[i] * ease);
                stars[i].transform.localRotation = Quaternion.Euler(0f, 0f, age * 300f + i * 40f);
                stars[i].transform.localScale = Vector3.one * (cell * 0.5f * (1f - k * 0.6f));
                stars[i].color = new Color(color.r, color.g, color.b, 1f - k * k);
            }
        }
    }
}
