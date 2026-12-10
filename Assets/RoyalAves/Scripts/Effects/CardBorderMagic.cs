// Brilho passando devagar pela borda de um card (loja): um reflexo de luz contínuo, que nasce fraco, fica forte no meio
// e some na outra ponta, dando a volta no retângulo arredondado. Desenhado por malha, com uma textura de brilho gerada
// aqui mesmo, então não depende de arte. Só visual.
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Brilho na borda do card")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardBorderMagic : MaskableGraphic
    {
        [Header("Contorno (em unidades do canvas)")]
        [Tooltip("Recuo da borda visível em relação ao retângulo: x esquerda, y direita, z cima, w baixo.")]
        [SerializeField] private Vector4 inset = new Vector4(9f, 9f, 9f, 28f);
        [Tooltip("Raio dos cantos.")]
        [SerializeField] private float corner = 68f;

        [Header("Brilho")]
        [Tooltip("Quantos brilhos, espalhados por igual na volta.")]
        [SerializeField] private int shines = 2;
        [Tooltip("Segundos para dar uma volta.")]
        [SerializeField] private float secondsPerLap = 11f;
        [Tooltip("Ponto de partida (0 a 1), para os cards não andarem iguais.")]
        [SerializeField] private float phase;
        [Tooltip("Comprimento de cada brilho, em fração da volta.")]
        [SerializeField] private float shineLength = 0.3f;
        [Tooltip("Largura do risco de luz.")]
        [SerializeField] private float lineWidth = 7f;
        [Tooltip("Largura do halo em volta do risco.")]
        [SerializeField] private float haloWidth = 30f;
        [Tooltip("Opacidade geral.")]
        [SerializeField] private float intensity = 0.5f;
        [Tooltip("Reflexo em estrela no ponto mais forte (0 = sem).")]
        [SerializeField] private float glintSize = 0f;

        [Header("Cores")]
        [SerializeField] private Color middle = new Color(1f, 0.97f, 0.84f, 1f);
        [SerializeField] private Color halo = new Color(1f, 0.74f, 0.30f, 1f);
        [SerializeField] private Color edges = new Color(0.96f, 0.46f, 1f, 1f);

        static Texture2D glow;
        static readonly Vector2 Solid = new Vector2(0.5f, 0.5f); // miolo da textura: branco cheio

        public override Texture mainTexture => Glow;

        static Texture2D Glow
        {
            get
            {
                if (glow != null) return glow;
                const int size = 65; // ímpar, para o centro cair num pixel inteiro
                glow = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[size * size];
                for (var y = 0; y < size; y++)
                    for (var x = 0; x < size; x++)
                    {
                        var dx = x / (size - 1f) * 2f - 1f;
                        var dy = y / (size - 1f) * 2f - 1f;
                        var d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(d * d * 255f));
                    }
                glow.SetPixels32(pixels);
                glow.Apply();
                return glow;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        void Update()
        {
            if (Application.isPlaying && !canvasRenderer.cull) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            var box = Rect.MinMaxRect(rect.xMin + inset.x, rect.yMin + inset.w, rect.xMax - inset.y, rect.yMax - inset.z);
            if (box.width <= 1f || box.height <= 1f) return;

            var radius = Mathf.Clamp(corner, 0f, Mathf.Min(box.width, box.height) * 0.5f);
            var length = 2f * (box.width + box.height - 4f * radius) + 2f * Mathf.PI * radius;
            var time = Application.isPlaying ? Time.unscaledTime : 0f;
            var turn = time / Mathf.Max(0.5f, secondsPerLap) + phase;
            var alpha = intensity * color.a;
            var count = Mathf.Clamp(shines, 1, 4);
            var span = Mathf.Clamp(shineLength, 0.03f, 1f / count) * length;

            for (var c = 0; c < count; c++)
            {
                var at = Mathf.Repeat(turn + c / (float)count, 1f) * length; // meio do brilho
                Ribbon(vh, box, radius, length, at, span, haloWidth, halo, alpha * 0.35f);
                Ribbon(vh, box, radius, length, at, span * 0.85f, lineWidth, middle, alpha);

                if (glintSize <= 0f) continue;
                var pulse = 0.75f + 0.25f * Mathf.Sin(time * 2.2f + c * 2.6f);
                var peak = Point(box, radius, length, at);
                Quad(vh, peak, haloWidth * 1.7f, haloWidth * 1.7f, halo, alpha * 0.35f * pulse);
                Quad(vh, peak, glintSize * pulse, lineWidth * 0.9f, middle, alpha * pulse);
                Quad(vh, peak, lineWidth * 0.9f, glintSize * pulse, middle, alpha * pulse);
            }
        }

        // Faixa de luz acompanhando o contorno: forte no meio da largura e do comprimento, some nas pontas e nas laterais.
        void Ribbon(VertexHelper vh, Rect box, float radius, float length, float at, float span, float width, Color tone, float alpha)
        {
            var steps = Mathf.Clamp(Mathf.CeilToInt(span / 12f), 16, 110);
            var first = vh.currentVertCount;
            for (var k = 0; k <= steps; k++)
            {
                var u = k / (float)steps;
                var d = at + (u - 0.5f) * span;
                var point = Point(box, radius, length, d);
                var along = (Point(box, radius, length, d + 2f) - Point(box, radius, length, d - 2f)).normalized;
                var side = new Vector2(-along.y, along.x);

                var strength = Mathf.Sin(u * Mathf.PI);
                strength *= strength;
                var tint = Color.Lerp(edges, tone, strength);
                var half = width * 0.5f * (0.35f + 0.65f * strength);

                var core = tint; core.a = Mathf.Clamp01(alpha * strength);
                var rim = tint; rim.a = 0f;
                vh.AddVert(point + side * half, rim, Solid);
                vh.AddVert(point, core, Solid);
                vh.AddVert(point - side * half, rim, Solid);
            }
            for (var k = 0; k < steps; k++)
            {
                var v = first + k * 3;
                vh.AddTriangle(v, v + 3, v + 4);
                vh.AddTriangle(v, v + 4, v + 1);
                vh.AddTriangle(v + 1, v + 4, v + 5);
                vh.AddTriangle(v + 1, v + 5, v + 2);
            }
        }

        // Ponto do contorno a "distance" unidades do começo da reta de cima, no sentido horário.
        static Vector2 Point(Rect box, float r, float length, float distance)
        {
            var d = Mathf.Repeat(distance, length);
            var wide = box.width - 2f * r;
            var high = box.height - 2f * r;
            var arc = Mathf.PI * 0.5f * r;

            if (d < wide) return new Vector2(box.xMin + r + d, box.yMax);
            d -= wide;
            if (d < arc) return Arc(box.xMax - r, box.yMax - r, r, 90f, d / arc);
            d -= arc;
            if (d < high) return new Vector2(box.xMax, box.yMax - r - d);
            d -= high;
            if (d < arc) return Arc(box.xMax - r, box.yMin + r, r, 0f, d / arc);
            d -= arc;
            if (d < wide) return new Vector2(box.xMax - r - d, box.yMin);
            d -= wide;
            if (d < arc) return Arc(box.xMin + r, box.yMin + r, r, 270f, d / arc);
            d -= arc;
            if (d < high) return new Vector2(box.xMin, box.yMin + r + d);
            d -= high;
            return Arc(box.xMin + r, box.yMax - r, r, 180f, Mathf.Clamp01(d / Mathf.Max(0.001f, arc)));
        }

        static Vector2 Arc(float x, float y, float r, float fromDegrees, float t)
        {
            var a = (fromDegrees - 90f * t) * Mathf.Deg2Rad;
            return new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r);
        }

        static void Quad(VertexHelper vh, Vector2 center, float width, float height, Color tint, float alpha)
        {
            if (alpha <= 0.004f) return;
            tint.a = Mathf.Clamp01(alpha);
            Color32 c = tint;
            var half = new Vector2(width, height) * 0.5f;
            var i = vh.currentVertCount;
            vh.AddVert(center + new Vector2(-half.x, -half.y), c, new Vector2(0f, 0f));
            vh.AddVert(center + new Vector2(-half.x, half.y), c, new Vector2(0f, 1f));
            vh.AddVert(center + new Vector2(half.x, half.y), c, new Vector2(1f, 1f));
            vh.AddVert(center + new Vector2(half.x, -half.y), c, new Vector2(1f, 0f));
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
