// Raios de luz mágicos atrás das estrelas da tela de vitória: um leque parado de raios rosa e violeta, bem
// transparente, com pulsos de luz que correm da base para as pontas, como energia fluindo.
// Só aparece enquanto o alvo (a primeira estrela conquistada) está ligado.
// É desenhado por malha, sem textura, então não depende de arte.
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Raios atrás da estrela")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StarRaysGraphic : MaskableGraphic
    {
        [Tooltip("Os raios só aparecem quando este objeto está ligado (a primeira estrela conquistada).")]
        [SerializeField] private RectTransform target;
        [SerializeField] private Color pink = new Color(1f, 0.30f, 0.80f, 1f);
        [SerializeField] private Color violet = new Color(0.72f, 0.36f, 1f, 1f);
        [Tooltip("Cor do clarão no centro.")]
        [SerializeField] private Color core = new Color(1f, 0.86f, 1f, 1f);
        [Tooltip("Quantidade de raios.")]
        [SerializeField] private int rays = 12;
        [Tooltip("Largura de cada raio em relação ao espaço dele (0 a 1).")]
        [SerializeField] private float width = 0.5f;
        [Tooltip("Opacidade geral do efeito.")]
        [SerializeField] private float strength = 0.45f;
        [Tooltip("Luz que o raio mantém entre um pulso e outro (0 a 1).")]
        [SerializeField] private float rest = 0.35f;
        [Tooltip("Pulsos por segundo saindo da base.")]
        [SerializeField] private float flowSpeed = 0.55f;
        [Tooltip("Quantos pulsos cabem ao longo do raio ao mesmo tempo.")]
        [SerializeField] private float waves = 1.15f;
        [Tooltip("Quão fino é cada pulso (maior = mais fino).")]
        [SerializeField] private float sharpness = 2.5f;
        [Tooltip("Segundos para aparecer quando a estrela liga.")]
        [SerializeField] private float fadeSeconds = 0.45f;

        const int Steps = 12; // divisões ao longo do raio, para o pulso andar suave

        float visible;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            visible = 0f;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            var on = target == null || target.gameObject.activeInHierarchy;
            visible = Mathf.MoveTowards(visible, on ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var show = Application.isPlaying ? visible : 1f;
            if (show <= 0.001f) return;

            var rect = rectTransform.rect;
            var center = rect.center;
            var radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            var time = Application.isPlaying ? Time.unscaledTime : 0f;
            var alpha = show * strength * color.a;

            // Clarão suave no centro.
            const int segments = 28;
            var glowRadius = radius * 0.34f;
            var start = vh.currentVertCount;
            vh.AddVert(center, Tint(core, alpha * 0.7f), Vector2.zero);
            for (var i = 0; i <= segments; i++)
            {
                var a = i * Mathf.PI * 2f / segments;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * glowRadius, Tint(pink, 0f), Vector2.zero);
            }
            for (var i = 0; i < segments; i++) vh.AddTriangle(start, start + 1 + i, start + 2 + i);

            // Raios parados; o que anda é o pulso de luz, da base para a ponta.
            var count = Mathf.Max(3, rays);
            var step = Mathf.PI * 2f / count;
            var half = step * 0.5f * Mathf.Clamp01(width);
            for (var i = 0; i < count; i++)
            {
                var angle = Mathf.PI * 0.5f + i * step; // um raio sempre aponta para cima
                var tint = i % 2 == 0 ? pink : violet;
                var left = new Vector2(Mathf.Cos(angle - half), Mathf.Sin(angle - half));
                var right = new Vector2(Mathf.Cos(angle + half), Mathf.Sin(angle + half));

                var index = vh.currentVertCount;
                for (var k = 0; k <= Steps; k++)
                {
                    var u = k / (float)Steps;
                    var wave = 0.5f + 0.5f * Mathf.Sin((u * waves - time * flowSpeed) * Mathf.PI * 2f);
                    wave = Mathf.Pow(wave, Mathf.Max(1f, sharpness));
                    var envelope = Mathf.Pow(1f - u, 1.3f);
                    var a = alpha * envelope * (rest + (1f - rest) * wave);
                    var shade = Tint(Color.Lerp(tint, core, 0.55f * wave), a);
                    vh.AddVert(center + left * (radius * u), shade, Vector2.zero);
                    vh.AddVert(center + right * (radius * u), shade, Vector2.zero);
                }
                for (var k = 0; k < Steps; k++)
                {
                    var v = index + k * 2;
                    vh.AddTriangle(v, v + 2, v + 3);
                    vh.AddTriangle(v, v + 3, v + 1);
                }
            }
        }

        static Color32 Tint(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
    }
}
