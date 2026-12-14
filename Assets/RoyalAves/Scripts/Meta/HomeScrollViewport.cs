using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    internal static class HomeScrollViewport
    {
        internal static void Fit(ScrollRect scroll, RectTransform topBar, RectTransform bottomBar)
        {
            if (scroll == null || topBar == null || bottomBar == null) return;
            var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            var parent = (RectTransform)viewport.parent;
            var bounds = parent.rect;
            var top = parent.InverseTransformPoint(topBar.TransformPoint(new Vector3(0f, topBar.rect.yMin))).y;
            var bottom = parent.InverseTransformPoint(bottomBar.TransformPoint(new Vector3(0f, bottomBar.rect.yMax))).y;
            bottom = Mathf.Clamp(bottom, bounds.yMin, bounds.yMax);
            top = Mathf.Clamp(top, bottom, bounds.yMax);
            var min = new Vector2(0f, bottom - bounds.yMin);
            var max = new Vector2(0f, top - bounds.yMax);
            if (viewport.offsetMin != min) viewport.offsetMin = min;
            if (viewport.offsetMax != max) viewport.offsetMax = max;
        }
    }
}
