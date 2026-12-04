// Desenha um lote de quadrados coloridos (estrelas, brilhos) num único objeto de UI, com a textura escolhida.
// Quem usa limpa a lista, adiciona os quadrados do instante e chama Apply.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Lote de partículas de UI")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MagicQuadsGraphic : MaskableGraphic
    {
        [SerializeField] private Texture2D texture;

        struct Quad
        {
            public Vector2 center;
            public float size, angle;
            public Color color;
        }

        readonly List<Quad> quads = new List<Quad>();

        public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

        public void Clear() => quads.Clear();

        /// center e size em unidades do próprio RectTransform; angle em graus.
        public void Add(Vector2 center, float size, float angle, Color color)
        {
            if (size > 0.1f && color.a > 0.004f) quads.Add(new Quad { center = center, size = size, angle = angle, color = color });
        }

        public void Apply() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var q in quads)
            {
                var rotation = Quaternion.Euler(0f, 0f, q.angle);
                Vector2 x = rotation * new Vector3(q.size * 0.5f, 0f, 0f);
                Vector2 y = rotation * new Vector3(0f, q.size * 0.5f, 0f);
                var c = q.color * color;
                var n = vh.currentVertCount;
                vh.AddVert(q.center - x - y, c, new Vector2(0f, 0f));
                vh.AddVert(q.center - x + y, c, new Vector2(0f, 1f));
                vh.AddVert(q.center + x + y, c, new Vector2(1f, 1f));
                vh.AddVert(q.center + x - y, c, new Vector2(1f, 0f));
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
