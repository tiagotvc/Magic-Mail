// Partículas de UI que saem de trás das estrelas conquistadas na tela de vitória.
// Com um sprite, solta miniaturas dele (mini estrelas); sem sprite, solta faíscas redondas e macias.
// Cada fonte só emite enquanto está ligada, e dá uma rajada no instante em que liga.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Faíscas das estrelas")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StarSparkleGraphic : MaskableGraphic
    {
        [Tooltip("Estrelas de onde as partículas saem (só emitem enquanto ligadas).")]
        [SerializeField] private RectTransform[] sources = new RectTransform[0];
        [Tooltip("Figura de cada partícula. Vazio = faísca redonda e macia.")]
        [SerializeField] private Sprite sprite;
        [Tooltip("Cores sorteadas para cada partícula.")]
        [SerializeField] private Color[] palette = { new Color(1f, 0.45f, 0.82f), new Color(0.72f, 0.45f, 1f), new Color(1f, 0.95f, 0.75f) };
        [Tooltip("Partículas por segundo, por estrela.")]
        [SerializeField] private float rate = 7f;
        [Tooltip("Partículas soltas de uma vez quando a estrela aparece.")]
        [SerializeField] private int burst = 12;
        [SerializeField] private Vector2 life = new Vector2(0.9f, 1.7f);
        [SerializeField] private Vector2 speed = new Vector2(140f, 420f);
        [SerializeField] private Vector2 size = new Vector2(16f, 40f);
        [Tooltip("Queda em unidades por segundo ao quadrado (negativo cai).")]
        [SerializeField] private float gravity = -150f;
        [Tooltip("Giro máximo em graus por segundo.")]
        [SerializeField] private float turn = 160f;
        [Tooltip("Quanto a partícula pisca (0 = não pisca).")]
        [SerializeField] private float twinkle = 0.35f;
        [SerializeField] private int maxParticles = 140;

        struct Particle
        {
            public Vector2 position, velocity;
            public float age, life, size, angle, turn, seed;
            public Color color;
        }

        readonly List<Particle> particles = new List<Particle>();
        bool[] wasOn = new bool[0];
        float[] debt = new float[0];
        static Texture2D dot;

        public override Texture mainTexture => sprite != null ? sprite.texture : Dot();

        static Texture2D Dot()
        {
            if (dot != null) return dot;
            const int n = 48;
            dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Faísca macia", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                var a = Mathf.Clamp01(1f - d);
                pixels[y * n + x] = new Color(1f, 1f, 1f, a * a);
            }
            dot.SetPixels32(pixels);
            dot.Apply();
            return dot;
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            particles.Clear();
            wasOn = new bool[sources.Length];
            debt = new float[sources.Length];
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            for (var i = 0; i < sources.Length; i++)
            {
                var source = sources[i];
                var on = source != null && source.gameObject.activeInHierarchy;
                if (on && !wasOn[i]) for (var b = 0; b < burst; b++) Emit(source, 1.35f);
                wasOn[i] = on;
                if (!on) { debt[i] = 0f; continue; }
                debt[i] += rate * dt;
                while (debt[i] >= 1f) { debt[i] -= 1f; Emit(source, 1f); }
            }

            for (var i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.age += dt;
                if (p.age >= p.life) { particles.RemoveAt(i); continue; }
                p.velocity.y += gravity * dt;
                p.velocity *= 1f - 0.9f * dt; // perde fôlego aos poucos
                p.position += p.velocity * dt;
                p.angle += p.turn * dt;
                particles[i] = p;
            }
            SetVerticesDirty();
        }

        void Emit(RectTransform source, float boost)
        {
            if (particles.Count >= maxParticles) return;
            Vector2 origin = rectTransform.InverseTransformPoint(source.position);
            // A maioria sobe em leque; algumas saem para os lados e para baixo.
            var angle = (Random.value < 0.8f ? Random.Range(15f, 165f) : Random.Range(0f, 360f)) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var reach = Mathf.Min(source.rect.width, source.rect.height) * 0.28f;
            particles.Add(new Particle
            {
                position = origin + direction * Random.Range(0f, reach),
                velocity = direction * Random.Range(speed.x, speed.y) * boost,
                life = Random.Range(life.x, life.y),
                size = Random.Range(size.x, size.y),
                angle = Random.Range(0f, 360f),
                turn = Random.Range(-turn, turn),
                seed = Random.Range(0f, 10f),
                color = palette != null && palette.Length > 0 ? palette[Random.Range(0, palette.Length)] : Color.white,
            });
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (particles.Count == 0) return;
            var uv = sprite != null ? DataUtility.GetOuterUV(sprite) : new Vector4(0f, 0f, 1f, 1f);
            var aspect = sprite != null ? sprite.rect.height / sprite.rect.width : 1f;
            var time = Time.unscaledTime;

            foreach (var p in particles)
            {
                var k = p.age / p.life;
                var fade = Mathf.Clamp01(k / 0.12f) * Mathf.Clamp01((1f - k) / 0.45f);
                var blink = 1f - twinkle * (0.5f + 0.5f * Mathf.Sin(time * 14f + p.seed * 7f));
                var tint = p.color; tint.a = fade * blink * color.a;
                var half = p.size * 0.5f * (0.55f + 0.45f * Mathf.Clamp01(k / 0.15f)) * (1f - 0.35f * k);

                var rad = p.angle * Mathf.Deg2Rad;
                var right = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * half;
                var up = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad)) * half * aspect;
                var index = vh.currentVertCount;
                Color32 c = tint;
                vh.AddVert(p.position - right - up, c, new Vector2(uv.x, uv.y));
                vh.AddVert(p.position - right + up, c, new Vector2(uv.x, uv.w));
                vh.AddVert(p.position + right + up, c, new Vector2(uv.z, uv.w));
                vh.AddVert(p.position + right - up, c, new Vector2(uv.z, uv.y));
                vh.AddTriangle(index, index + 1, index + 2);
                vh.AddTriangle(index, index + 2, index + 3);
            }
        }
    }
}
