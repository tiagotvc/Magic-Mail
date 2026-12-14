// Mantém o título de uma barra do topo visível em aparelhos com notch: a barra continua indo até a borda da tela,
// mas o desenho do título desce e, se precisar, diminui para caber entre o notch e a base da barra.
// Mexe só na malha desenhada, então não grava posição nem escala na cena. Sem notch, não faz nada.
using UnityEngine;
using UnityEngine.UI;
// Device.Screen devolve os dados do Simulator também fora do ciclo do jogo; Screen puro, no editor, pode devolver os da janela.
using Screen = UnityEngine.Device.Screen;

namespace RoyalAves.Meta
{
    [ExecuteAlways]
    [RequireComponent(typeof(Graphic))]
    [AddComponentMenu("Royal Aves/Título abaixo do notch")]
    public sealed class TitleBelowNotch : BaseMeshEffect
    {
        [Tooltip("Folga abaixo do notch, em unidades do canvas.")]
        [SerializeField] private float margin = 8f;
        [Tooltip("Faixa na base da barra que o título não invade (friso dourado), em fração da altura da barra.")]
        [SerializeField, Range(0f, 0.4f)] private float barBottom = 0.12f;

        // Limites usados no último desenho (zero = sem notch).
        Vector2 applied;

#if UNITY_EDITOR
        protected override void OnEnable()
        {
            base.OnEnable();
            UnityEditor.EditorApplication.update += Check;
        }

        protected override void OnDisable()
        {
            UnityEditor.EditorApplication.update -= Check;
            base.OnDisable();
        }
#endif

        void LateUpdate() => Check();

        // Redesenha sempre que o que foi desenhado não bate com o que a tela pede agora.
        void Check()
        {
            if (this == null || graphic == null || !IsActive()) return;
            if ((Measure() - applied).sqrMagnitude <= 0.25f) return;
            graphic.SetVerticesDirty();
#if UNITY_EDITOR
            // Parado, o editor não redesenha o canvas sozinho.
            if (!Application.isPlaying) UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        // x = topo livre abaixo do notch, y = base útil da barra, no espaço do título.
        Vector2 Measure()
        {
            var bar = transform.parent as RectTransform;
            var canvas = graphic.canvas;
            var area = Screen.safeArea;
            if (bar == null || canvas == null || Screen.height - area.yMax < 1f) return Vector2.zero;

            var rt = (RectTransform)transform;
            var camera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            Vector2 safe;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, new Vector2(area.center.x, area.yMax), camera, out safe)) return Vector2.zero;

            var floor = bar.rect.yMin + bar.rect.height * barBottom;
            return new Vector2(safe.y - margin, rt.InverseTransformPoint(bar.TransformPoint(new Vector3(0f, floor))).y);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            applied = Measure();
            if (applied == Vector2.zero) return;

            var vertex = new UIVertex();
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                min = Vector2.Min(min, vertex.position);
                max = Vector2.Max(max, vertex.position);
            }

            var top = applied.x;
            var bottom = applied.y;
            var height = max.y - min.y;
            if (max.y <= top || height <= 0f || top <= bottom) return;

            var scale = Mathf.Min(1f, (top - bottom) / height);
            var centre = (min + max) * 0.5f;
            var y = Mathf.Max(Mathf.Min(centre.y, top - height * scale * 0.5f), bottom + height * scale * 0.5f);
            for (var i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                var p = vertex.position;
                p.x = centre.x + (p.x - centre.x) * scale;
                p.y = y + (p.y - centre.y) * scale;
                vertex.position = p;
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
