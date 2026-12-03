// Ícones dos objetivos no HUD da fase (painel de cima): todos do mesmo tamanho e sem achatar.
// O painel do HUD é esticado (escala diferente em x e y) e cada figura tem uma margem transparente diferente no quadro,
// então, sem isto, a mesma caixa de 119 x 119 mostrava um pergaminho pequeno e uma caixa mais estreita que alta.
// Aqui a parte visível de cada figura (sem a margem transparente) é encaixada no mesmo quadrado da tela, na proporção
// certa e centrada no lugar que o ícone tinha. Só mexe no tamanho e na posição do ícone; a contagem não muda.
using System.Collections.Generic;
using SweetSugar.Scripts.GUI;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.UI
{
    [DefaultExecutionOrder(1000)]      // depois do TargetGUIGroup, que distribui os objetivos no LateUpdate
    public sealed class GoalIconFit : MonoBehaviour
    {
        /// Lado do quadrado em que a figura cabe, em relação ao tamanho que o ícone tem no prefab.
        public static float Fill = 1f;
        /// Espaço entre um objetivo e o outro, em fração do lado do quadrado do ícone.
        public static float Gap = 0.3f;
        /// Quanto da largura do painel os objetivos podem ocupar (acima disso todos encolhem juntos).
        public static float MaxWidth = 0.86f;
        /// Bordinha branca em volta de cada ícone de objetivo: largura em fração do lado do quadrado do ícone (0 = sem borda) e cor.
        public static float Border = 0.045f;
        public static Color BorderColor = Color.white;
        readonly Dictionary<Image, Image> borders = new Dictionary<Image, Image>();
        static Material silhouette;
        readonly List<Image> row = new List<Image>();
        readonly List<float> widths = new List<float>();

        struct Layout { public float side; public Vector2 position; }

        static readonly Dictionary<Sprite, Rect> opaque = new Dictionary<Sprite, Rect>();
        readonly Dictionary<TargetGUIGroup, Layout> layouts = new Dictionary<TargetGUIGroup, Layout>();
        TargetGUIGroup[] groups = new TargetGUIGroup[0];
        float nextSearch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Ajuste dos ícones de objetivo") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<GoalIconFit>();
        }

        static bool InHud(Transform t)
        {
            for (var parent = t.parent; parent != null; parent = parent.parent)
                if (parent.name == "TopPanel") return true;
            return false;
        }

        /// Parte visível do sprite dentro do quadro dele, em fração (0-1, origem embaixo à esquerda).
        static Rect OpaqueArea(Sprite sprite)
        {
            if (opaque.TryGetValue(sprite, out var area)) return area;
            area = new Rect(0f, 0f, 1f, 1f);
            var texture = sprite.texture;
            if (texture != null && !sprite.packed)
            {
                // a textura não é legível: passa por uma RenderTexture para ler os pixels
                var buffer = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
                var previous = RenderTexture.active;
                Graphics.Blit(texture, buffer);
                RenderTexture.active = buffer;
                var frame = sprite.rect;
                int w = Mathf.RoundToInt(frame.width), h = Mathf.RoundToInt(frame.height);
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(frame.x, frame.y, w, h), 0, 0);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(buffer);
                var pixels = copy.GetPixels32();
                Destroy(copy);
                int x0 = w, x1 = -1, y0 = h, y1 = -1;
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        if (pixels[y * w + x].a <= 20) continue;
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
                if (x1 >= x0 && y1 >= y0)
                {
                    area = new Rect(x0 / (float)w, y0 / (float)h, (x1 - x0 + 1) / (float)w, (y1 - y0 + 1) / (float)h);
                }
            }
            opaque[sprite] = area;
            return area;
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 0.5f;
                groups = FindObjectsByType<TargetGUIGroup>(FindObjectsInactive.Exclude);
            }
            foreach (var group in groups)
            {
                if (group == null || !group.isActiveAndEnabled || !InHud(group.transform)) continue;
                if (!layouts.TryGetValue(group, out var layout))
                {
                    // tamanho do prefab: o menor entre os ícones do grupo (algumas figuras já foram aumentadas por regra própria)
                    layout = new Layout { side = float.MaxValue };
                    foreach (var item in group.list)
                    {
                        if (item == null || item.image == null) continue;
                        var size = item.image.rectTransform.sizeDelta;
                        var side = Mathf.Max(size.x, size.y);
                        if (side > 1f && side < layout.side) { layout.side = side; layout.position = item.image.rectTransform.anchoredPosition; }
                    }
                    if (layout.side == float.MaxValue) continue;
                    layouts[group] = layout;
                }
                Arrange(group, layout);
            }
        }

        // Encaixa cada figura e distribui os objetivos lado a lado com o mesmo espaço entre as partes visíveis
        // (o grupo do motor usa uma casa de largura fixa, que deixava figuras largas encostadas).
        void Arrange(TargetGUIGroup group, Layout layout)
        {
            row.Clear(); widths.Clear();
            foreach (var item in group.list)
                if (item != null && item.isActiveAndEnabled && item.image != null && item.image.sprite != null && item.transform.parent != null) row.Add(item.image);
            if (row.Count == 0) return;
            var panel = row[0].transform.parent.parent as RectTransform;      // onde os objetivos ficam lado a lado
            if (panel == null) { foreach (var image in row) { Fit(image, layout, 1f); Outline(image, layout, 1f); } return; }
            var panelX = Mathf.Abs(panel.lossyScale.x);
            if (panelX < 1e-6f) return;
            // largura de cada parte visível e do espaço entre elas, nas unidades do painel
            float total = 0f, gap = 0f;
            foreach (var image in row)
            {
                var width = VisibleSize(image, layout, 1f, out var side).x / panelX;
                widths.Add(width); total += width;
                gap = Mathf.Max(gap, side * Gap / panelX);
            }
            total += gap * (row.Count - 1);
            var shrink = total > 0f ? Mathf.Min(1f, panel.rect.width * MaxWidth / total) : 1f;
            var x = -total * shrink * 0.5f;
            for (var i = 0; i < row.Count; i++)
            {
                Fit(row[i], layout, shrink);
                Outline(row[i], layout, shrink);
                var slot = (RectTransform)row[i].transform.parent;
                var width = widths[i] * shrink;
                // o centro da parte visível fica em layout.position dentro do objetivo
                var inside = layout.position.x * Mathf.Abs(slot.localScale.x);
                var position = new Vector2(x + width * 0.5f - inside, slot.anchoredPosition.y);
                if ((slot.anchoredPosition - position).sqrMagnitude > 0.01f) slot.anchoredPosition = position;
                x += width + gap * shrink;
            }
        }

        /// Tamanho da parte visível da figura na tela (unidades do mundo) e o lado do quadrado em que ela cabe.
        static Vector2 VisibleSize(Image image, Layout layout, float shrink, out float side)
        {
            side = 0f;
            var parent = image.rectTransform.parent;
            var scale = parent.lossyScale;
            var uniform = Mathf.Sqrt(Mathf.Abs(scale.x * scale.y));
            var sprite = image.sprite;
            var area = OpaqueArea(sprite);
            float visibleW = area.width * sprite.rect.width, visibleH = area.height * sprite.rect.height;
            side = layout.side * Fill * shrink * uniform;
            var perPixel = side / Mathf.Max(1f, Mathf.Max(visibleW, visibleH));
            return new Vector2(visibleW * perPixel, visibleH * perPixel);
        }

        static void Fit(Image image, Layout layout, float shrink)
        {
            var rect = image.rectTransform;
            var parent = rect.parent;
            if (parent == null) return;
            var sprite = image.sprite;
            var area = OpaqueArea(sprite);
            // escala do pai na tela, em x e em y (o painel é esticado); a figura usa a média das duas, igual nos dois eixos
            var scale = parent.lossyScale;
            float sx = Mathf.Abs(scale.x), sy = Mathf.Abs(scale.y);
            if (sx < 1e-6f || sy < 1e-6f) return;
            var uniform = Mathf.Sqrt(sx * sy);
            float frameW = sprite.rect.width, frameH = sprite.rect.height;
            float visibleW = area.width * frameW, visibleH = area.height * frameH;
            // unidades de tela por pixel do sprite: a maior medida da parte visível ocupa o lado do quadrado
            var perPixel = layout.side * Fill * shrink * uniform / Mathf.Max(1f, Mathf.Max(visibleW, visibleH));
            var size = new Vector2(frameW * perPixel / sx, frameH * perPixel / sy);
            // centro da parte visível no centro que o ícone tinha
            var shift = new Vector2((area.center.x - 0.5f) * size.x, (area.center.y - 0.5f) * size.y);
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            if ((rect.sizeDelta - size).sqrMagnitude > 0.01f) rect.sizeDelta = size;
            var position = layout.position - shift;
            if ((rect.anchoredPosition - position).sqrMagnitude > 0.01f) rect.anchoredPosition = position;
        }

        // Bordinha: uma cópia da figura logo atrás dela, pintada de uma cor só (silhueta) e repetida em volta.
        void Outline(Image image, Layout layout, float shrink)
        {
            if (Border <= 0f) { if (borders.TryGetValue(image, out var old) && old != null) old.gameObject.SetActive(false); return; }
            if (silhouette == null)
            {
                var shader = Resources.Load<Shader>("Shaders/UISilhouette");
                if (shader == null) return;
                silhouette = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            var rect = image.rectTransform;
            if (!borders.TryGetValue(image, out var border) || border == null)
            {
                var go = new GameObject("Borda", typeof(RectTransform));
                go.layer = image.gameObject.layer;
                go.transform.SetParent(rect.parent, false);
                border = go.AddComponent<Image>();
                border.material = silhouette; border.raycastTarget = false;
                go.AddComponent<GoalIconRing>();
                borders[image] = border;
            }
            var copy = border.rectTransform;
            // a borda fica logo antes do ícone na lista de filhos (desenhada atrás dele)
            if (copy.GetSiblingIndex() > rect.GetSiblingIndex()) copy.SetSiblingIndex(rect.GetSiblingIndex());
            else if (copy.GetSiblingIndex() < rect.GetSiblingIndex() - 1) copy.SetSiblingIndex(rect.GetSiblingIndex() - 1);
            copy.anchorMin = rect.anchorMin; copy.anchorMax = rect.anchorMax; copy.pivot = rect.pivot;
            copy.anchoredPosition = rect.anchoredPosition; copy.sizeDelta = rect.sizeDelta; copy.localScale = rect.localScale; copy.localRotation = rect.localRotation;
            border.sprite = image.sprite; border.type = Image.Type.Simple; border.preserveAspect = false;
            var color = BorderColor; color.a *= image.color.a; border.color = color;
            var visible = image.enabled && image.gameObject.activeSelf && image.sprite != null;
            if (border.gameObject.activeSelf != visible) border.gameObject.SetActive(visible);
            // largura igual nos dois eixos na tela (o painel é esticado)
            var scale = rect.parent.lossyScale;
            float sx = Mathf.Abs(scale.x), sy = Mathf.Abs(scale.y);
            if (sx < 1e-6f || sy < 1e-6f) return;
            var width = layout.side * Fill * shrink * Mathf.Sqrt(sx * sy) * Border;
            var ring = border.GetComponent<GoalIconRing>();
            var distance = new Vector2(width / sx / Mathf.Max(1e-6f, Mathf.Abs(rect.localScale.x)), width / sy / Mathf.Max(1e-6f, Mathf.Abs(rect.localScale.y)));
            if ((ring.distance - distance).sqrMagnitude > 1e-6f) { ring.distance = distance; border.SetVerticesDirty(); }
        }
    }

    /// Repete a figura em oito posições em volta dela mesma (a borda); a figura do centro fica por cima, no ícone de verdade.
    public sealed class GoalIconRing : BaseMeshEffect
    {
        public Vector2 distance;
        static readonly List<UIVertex> verts = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            verts.Clear();
            vh.GetUIVertexStream(verts);
            var count = verts.Count;
            for (var k = 0; k < 8; k++)
            {
                var angle = k * Mathf.PI / 4f;
                var offset = new Vector3(Mathf.Cos(angle) * distance.x, Mathf.Sin(angle) * distance.y, 0f);
                for (var i = 0; i < count; i++) { var v = verts[i]; v.position += offset; verts.Add(v); }
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }
}
