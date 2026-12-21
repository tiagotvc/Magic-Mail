using System;
using System.Collections;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.System;
using UnityEngine;

namespace RoyalAves.Effects
{
    // Corte da grama: um risco claro passa pela casa e, atrás dele, lâminas recortadas da própria arte da grama
    // saltam, giram e caem. Tudo numa malha só. Só visual: os tempos de conclusão (LayerDuration/FinalDuration) não mudam.
    public sealed class GrassDefoliateEffect : MonoBehaviour
    {
        public const float LayerDuration = 0.46f;
        public const float FinalDuration = 0.62f;
        // Lâmina de grama: base cortada reta, corpo largo embaixo e ponta fina em cima.
        static readonly Vector2[] Outline =
        {
            new Vector2(0.50f, 0f), new Vector2(0.20f, 0.03f), new Vector2(0.06f, 0.34f),
            new Vector2(0.22f, 0.74f), new Vector2(0.50f, 1f), new Vector2(0.78f, 0.74f),
            new Vector2(0.94f, 0.34f), new Vector2(0.80f, 0.03f)
        };
        /// Quanto o risco do corte leva para atravessar a casa, em segundos.
        public const float SlashSweep = 0.10f;
        const float SlashAngle = 16f, SlashLife = 0.24f;
        static Sprite slashSprite;
        SpriteRenderer slash;
        float slashLength;
        const int VerticesPerLeaf = 9;
        Leaf[] leaves;
        Mesh mesh;
        Material material;
        Vector3[] vertices;
        Color32[] colors;
        SpriteRenderer grass;
        Mesh fadingMesh;
        Material fadingMaterial;
        LevelManager manager;
        AnimateItems barrier;
        Action onComplete;
        Color sourceColor;
        float duration;
        const float LeafDuration = 0.8f;
        float trajectoryDuration;

        sealed class Leaf
        {
            public Vector3 origin;
            public Vector3[] shape;
            public Vector3 direction;
            public float lift, spin, delay, phase, tilt;
        }

        public static void Play(SpriteRenderer source, LevelManager owner, bool finalLayer, Action onComplete = null)
        {
            var root = new GameObject("GrassDefoliateFX");
            root.transform.SetParent(source.transform.parent, false);
            root.transform.localPosition = source.transform.localPosition;
            root.transform.localRotation = source.transform.localRotation;
            root.transform.localScale = source.transform.localScale;
            root.AddComponent<GrassDefoliateEffect>().Initialize(source, owner, finalLayer, onComplete);
        }

        void Initialize(SpriteRenderer source, LevelManager owner, bool finalLayer, Action callback)
        {
            manager = owner;
            onComplete = callback;
            duration = finalLayer ? FinalDuration : LayerDuration;
            trajectoryDuration = duration + 0.55f;
            sourceColor = source.color;
            // Keep the original completion timing; decorative leaves continue falling afterward.
            barrier = gameObject.AddComponent<AnimateItems>();
            barrier.target = true;
            barrier.linkObjectHash = source.transform.parent.gameObject.GetHashCode();
            manager.animateItems.Add(barrier);

            var fadingGrass = new GameObject("FadingGrass");
            fadingGrass.transform.SetParent(transform, false);
            grass = fadingGrass.AddComponent<SpriteRenderer>();
            grass.sprite = source.sprite;
            grass.sharedMaterial = source.sharedMaterial;
            grass.color = sourceColor;
            grass.sortingLayerID = source.sortingLayerID;
            grass.sortingOrder = source.sortingOrder;
            grass.flipX = source.flipX;
            grass.flipY = source.flipY;
            var organicBorder = source.GetComponent<GrassOrganicBorder>();
            if (organicBorder != null && organicBorder.CopyForFade(fadingGrass, out fadingMesh, out fadingMaterial) != null)
                grass.enabled = false;

            BuildLeaves(source, finalLayer);
            BuildSlash(source);
            if (finalLayer) BreakAccent.Soft(source, new Color(0.62f, 0.92f, 0.22f));
            StartCoroutine(Animate());
        }

        void BuildLeaves(SpriteRenderer source, bool finalLayer)
        {
            var random = new System.Random(barrier.linkObjectHash ^ (finalLayer ? 371 : 197));
            int count = finalLayer ? 18 : 12;
            leaves = new Leaf[count];
            vertices = new Vector3[count * VerticesPerLeaf];
            colors = new Color32[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[count * Outline.Length * 3];
            var sprite = source.sprite;
            var textureRect = sprite.textureRect;
            for (int i = 0; i < count; i++)
            {
                float width = Range(random, 0.11f, 0.15f);
                float height = Range(random, 0.20f, 0.28f);
                // Amostra a folhagem dentro da silhueta, não na margem transparente.
                float x = 0.12f + (i % 4) * 0.19f + Range(random, 0f, 0.05f);
                float y = 0.10f + (i / 4 % 4) * 0.17f + Range(random, 0f, 0.06f);
                var region = new Rect(x, y, width, height);
                var center = MapPosition(sprite, region.center);
                if (source.flipX) center.x = -center.x;
                if (source.flipY) center.y = -center.y;
                float side = Range(random, 0.35f, 1.3f) * (random.NextDouble() < 0.5 ? -1f : 1f);
                var leaf = new Leaf
                {
                    origin = center, shape = new Vector3[VerticesPerLeaf],
                    direction = new Vector3(side, 0f),
                    lift = Range(random, 1.5f, 2.6f), spin = Range(random, 220f, 520f) * (side > 0f ? -1f : 1f),
                    // a lâmina só salta quando o risco passa por ela (da esquerda para a direita)
                    delay = region.center.x * SlashSweep + Range(random, 0f, 0.03f), phase = Range(random, 0f, Mathf.PI * 2f),
                    tilt = Range(random, -35f, 35f)
                };
                leaves[i] = leaf;
                int start = i * VerticesPerLeaf;
                for (int v = 0; v < VerticesPerLeaf; v++)
                {
                    var normalized = v == 0 ? new Vector2(0.47f, 0.48f) : Outline[v - 1];
                    var point = region.min + Vector2.Scale(normalized, region.size);
                    var position = MapPosition(sprite, point);
                    if (source.flipX) position.x = -position.x;
                    if (source.flipY) position.y = -position.y;
                    leaf.shape[v] = (position - center) * 1.45f;
                    vertices[start + v] = center + leaf.shape[v];
                    uv[start + v] = new Vector2((textureRect.x + point.x * textureRect.width) / sprite.texture.width,
                        (textureRect.y + point.y * textureRect.height) / sprite.texture.height);
                    colors[start + v] = new Color(sourceColor.r, sourceColor.g, sourceColor.b, 0f);
                }
                for (int edge = 0; edge < Outline.Length; edge++)
                {
                    int index = (i * Outline.Length + edge) * 3;
                    triangles[index] = start;
                    triangles[index + 1] = start + edge + 1;
                    triangles[index + 2] = start + (edge + 1) % Outline.Length + 1;
                }
            }
            mesh = new Mesh { name = "GrassFlyingBlades", vertices = vertices, uv = uv, triangles = triangles, colors32 = colors };
            mesh.MarkDynamic();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            material = new Material(source.sharedMaterial);
            material.SetTexture("_MainTex", sprite.texture);
            var flyingLeaves = new GameObject("FlyingLeaves");
            flyingLeaves.transform.SetParent(transform, false);
            flyingLeaves.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = flyingLeaves.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = PowerUpEffectOrder.SortingLayer;
            renderer.sortingOrder = PowerUpEffectOrder.Value + 2;
        }

        IEnumerator Animate()
        {
            float elapsed = 0f;
            bool completed = false;
            while (elapsed < LeafDuration)
            {
                elapsed += Time.deltaTime * GrassFeedbackSettings.Speed;
                if (!completed && elapsed >= duration)
                {
                    completed = true;
                    try { onComplete?.Invoke(); }
                    finally { onComplete = null; ReleaseBarrier(); }
                }
                float fade = Mathf.Clamp01(elapsed / 0.20f);
                grass.color = new Color(sourceColor.r, sourceColor.g, sourceColor.b,
                    sourceColor.a * (1f - Mathf.SmoothStep(0f, 1f, fade)));
                if (fadingMaterial != null) fadingMaterial.SetColor("_Color", grass.color);
                grass.transform.localScale = Vector3.one * (1f - fade * 0.08f);
                for (int i = 0; i < leaves.Length; i++)
                {
                    var leaf = leaves[i];
                    // Compress the original trajectory into 0.8 s without shortening its travel.
                    float age = elapsed * trajectoryDuration / LeafDuration - leaf.delay;
                    float t = Mathf.Clamp01(age / (trajectoryDuration - leaf.delay));
                    float fallTime = Mathf.Max(0f, age);
                    float travel = 1f - Mathf.Exp(-3f * fallTime);
                    float flutter = Mathf.Sin(t * Mathf.PI * 3f + leaf.phase) * 0.045f * Mathf.Sin(t * Mathf.PI);
                    var offset = (leaf.direction * travel + Vector3.up * (leaf.lift * 2f * fallTime - 5.5f * fallTime * fallTime)
                        + Vector3.right * flutter) * GrassFeedbackSettings.Dispersion;
                    float rotation = (leaf.tilt + leaf.spin * t) * Mathf.Deg2Rad;
                    float sin = Mathf.Sin(rotation), cos = Mathf.Cos(rotation);
                    float scale = 1f - t * 0.15f;
                    float turn = 0.20f + 0.80f * Mathf.Abs(Mathf.Cos(t * Mathf.PI * 2f));
                    float alpha = age < 0f ? 0f : Mathf.Clamp01(age / 0.035f) *
                        (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.72f) / 0.28f)));
                    int start = i * VerticesPerLeaf;
                    for (int v = 0; v < VerticesPerLeaf; v++)
                    {
                        var point = leaf.shape[v];
                        float x = point.x * turn * scale, y = point.y * scale;
                        vertices[start + v] = leaf.origin + offset + new Vector3(x * cos - y * sin, x * sin + y * cos);
                        colors[start + v].a = (byte)(255f * sourceColor.a * alpha);
                    }
                }
                mesh.vertices = vertices;
                mesh.colors32 = colors;
                mesh.RecalculateBounds();
                AnimateSlash(elapsed);
                yield return null;
            }
            Destroy(gameObject);
        }

        // Risco do corte: um traço claro, fino nas pontas, que cresce atravessando a casa e some.
        void BuildSlash(SpriteRenderer source)
        {
            if (slashSprite == null)
            {
                const int w = 96, h = 16;
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[w * h];
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        float u = (x + 0.5f) / w, v = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                        var taper = Mathf.Sin(u * Mathf.PI);                    // fino nas duas pontas
                        pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((taper - v) * 3f));
                    }
                texture.SetPixels(pixels); texture.Apply();
                slashSprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), w);
                slashSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            slashLength = source.sprite.bounds.size.x * 1.25f;
            var go = new GameObject("Slash");
            go.transform.SetParent(transform, false);
            var direction = Quaternion.Euler(0f, 0f, SlashAngle) * Vector3.right;
            go.transform.localPosition = source.sprite.bounds.center - direction * (slashLength * 0.5f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, SlashAngle);
            go.transform.localScale = new Vector3(0f, slashLength * 0.55f, 1f);
            slash = go.AddComponent<SpriteRenderer>();
            slash.sprite = slashSprite;
            slash.color = new Color(1f, 1f, 0.9f, 0f);
            slash.sortingLayerName = PowerUpEffectOrder.SortingLayer;
            slash.sortingOrder = PowerUpEffectOrder.Value + 3;
        }

        void AnimateSlash(float elapsed)
        {
            if (slash == null) return;
            if (elapsed >= SlashLife) { slash.enabled = false; return; }
            var grow = Mathf.Clamp01(elapsed / SlashSweep);
            var fade = 1f - Mathf.Clamp01((elapsed - SlashSweep) / (SlashLife - SlashSweep));
            slash.transform.localScale = new Vector3(slashLength * (1f - (1f - grow) * (1f - grow)), slashLength * 0.55f * (0.35f + 0.65f * fade), 1f);
            slash.color = new Color(1f, 1f, 0.9f, 0.9f * fade * sourceColor.a);
        }

        static float Range(System.Random random, float min, float max) => min + (max - min) * (float)random.NextDouble();
        static Vector3 MapPosition(Sprite sprite, Vector2 point) => new Vector3(
            (point.x * sprite.rect.width - sprite.pivot.x) / sprite.pixelsPerUnit,
            (point.y * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit);

        void ReleaseBarrier()
        {
            if (manager != null && barrier != null) manager.animateItems.Remove(barrier);
            barrier = null;
        }

        void OnDestroy()
        {
            // Leaving/restarting the field cancels its callback instead of collecting old grass.
            onComplete = null;
            ReleaseBarrier();
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (fadingMesh != null) Destroy(fadingMesh);
            if (fadingMaterial != null) Destroy(fadingMaterial);
        }
    }
}
