// Quebra de obstáculo em cacos da própria arte: o desenho que estava no tabuleiro é recortado em pedaços irregulares
// (a imagem inteira, sem sobras), que saltam para fora girando, caem e somem, com um clarão curto no centro.
// Serve para qualquer obstáculo desenhado por SpriteRenderer (caixote, vaso...). Só visual: não decide nada do jogo.
using System.Collections.Generic;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class SpriteShatterEffect : MonoBehaviour
    {
        /// Divisões por lado (5 = cerca de 35 cacos).
        public static int Grid = 5;
        /// Força do estouro (1 = os cacos voam perto de duas casas).
        public static float Force = 1f;
        /// Segundos até o último caco sumir.
        public static float Life = 1.05f;

        sealed class Shard
        {
            public Transform transform;
            public Vector3 start, velocity;
            public float spin, life;
            public Mesh mesh;
            public Color32[] colors;
        }

        readonly List<Shard> shards = new List<Shard>();
        Material material;
        SpriteRenderer flash;
        float elapsed, gravity, cell;
        static Sprite glow;

        public static void Play(SpriteRenderer source) => Play(source, Grid, Force);

        public static void Play(SpriteRenderer source, int grid, float force)
        {
            if (source == null || source.sprite == null || source.sprite.texture == null) return;
            var root = new GameObject("SpriteShatter");
            // Os cacos pertencem ao tabuleiro: esconder ou destruir o obstáculo não pode levá-los junto.
            var item = source.GetComponentInParent<Item>();
            var field = item != null ? item.field : source.GetComponentInParent<FieldBoard>();
            var parent = field != null ? field.transform : source.transform.parent;
            root.transform.SetParent(parent, false);
            root.transform.position = source.transform.position;
            root.transform.rotation = source.transform.rotation;
            var parentScale = parent != null ? parent.lossyScale : Vector3.one;
            var scale = source.transform.lossyScale;
            root.transform.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, scale.z / parentScale.z);
            root.AddComponent<SpriteShatterEffect>().Build(source, Mathf.Clamp(grid, 2, 8), Mathf.Max(0.2f, force));
        }

        void Build(SpriteRenderer source, int n, float force)
        {
            var sprite = source.sprite;
            var texture = sprite.texture;
            material = new Material(source.sharedMaterial);
            material.SetTexture("_MainTex", texture);
            cell = Mathf.Max(0.01f, source.bounds.size.x);
            gravity = 11f * cell;
            var center = source.bounds.center;

            // Grade com os cruzamentos de dentro deslocados: nenhum caco sai quadrado.
            var points = new Vector2[n + 1, n + 1];
            for (var y = 0; y <= n; y++)
                for (var x = 0; x <= n; x++)
                {
                    var p = new Vector2(x / (float)n, y / (float)n);
                    if (x > 0 && x < n) p.x += Random.Range(-0.3f, 0.3f) / n;
                    if (y > 0 && y < n) p.y += Random.Range(-0.3f, 0.3f) / n;
                    points[x, y] = p;
                }

            var readable = texture.isReadable;
            var rect = sprite.textureRect;
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    Vector2 a = points[x, y], b = points[x + 1, y], c = points[x + 1, y + 1], d = points[x, y + 1];
                    var roll = Random.value;
                    if (roll < 0.3f) { Add(source, readable, rect, center, force, a, b, c); Add(source, readable, rect, center, force, a, c, d); }
                    else if (roll < 0.6f) { Add(source, readable, rect, center, force, a, b, d); Add(source, readable, rect, center, force, b, c, d); }
                    else Add(source, readable, rect, center, force, a, b, c, d);
                }

            flash = new GameObject("Flash").AddComponent<SpriteRenderer>();
            flash.transform.SetParent(transform, false);
            flash.transform.position = center;
            flash.sprite = Glow();
            flash.sortingLayerName = PowerUpEffectOrder.SortingLayer;
            flash.sortingOrder = PowerUpEffectOrder.Value + 3;
            flash.color = new Color(1f, 0.96f, 0.86f, 0.9f);
        }

        void Add(SpriteRenderer source, bool readable, Rect textureRect, Vector3 center, float force, params Vector2[] corners)
        {
            var sprite = source.sprite;
            var texture = sprite.texture;
            var middle = Vector2.zero;
            foreach (var corner in corners) middle += corner;
            middle /= corners.Length;
            // Pedaço que cai só no vazio da imagem (cantos transparentes) não vira caco.
            if (readable)
            {
                var u = (textureRect.x + middle.x * textureRect.width) / texture.width;
                var v = (textureRect.y + middle.y * textureRect.height) / texture.height;
                if (texture.GetPixelBilinear(u, v).a < 0.08f) return;
            }

            var origin = Local(sprite, middle);
            var vertices = new Vector3[corners.Length];
            var uv = new Vector2[corners.Length];
            var colors = new Color32[corners.Length];
            Color32 tint = source.color;
            for (var i = 0; i < corners.Length; i++)
            {
                vertices[i] = Local(sprite, corners[i]) - origin;
                uv[i] = new Vector2((textureRect.x + corners[i].x * textureRect.width) / texture.width,
                    (textureRect.y + corners[i].y * textureRect.height) / texture.height);
                colors[i] = tint;
            }
            var triangles = corners.Length == 3 ? new[] { 0, 2, 1 } : new[] { 0, 2, 1, 0, 3, 2 };
            var mesh = new Mesh { name = "Shard", vertices = vertices, uv = uv, colors32 = colors, triangles = triangles };
            mesh.RecalculateBounds();

            var node = new GameObject("Shard");
            node.transform.SetParent(transform, false);
            node.transform.localPosition = origin;
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = PowerUpEffectOrder.SortingLayer;
            renderer.sortingOrder = PowerUpEffectOrder.Value + 2;

            var start = node.transform.position;
            var away = (Vector2)(start - center);
            var direction = (away.sqrMagnitude > 1e-6f ? away.normalized : Random.insideUnitCircle.normalized) + Random.insideUnitCircle * 0.45f;
            shards.Add(new Shard
            {
                transform = node.transform,
                start = start,
                velocity = (Vector3)(direction * (Random.Range(1.5f, 3.6f) * cell * force)) + Vector3.up * (Random.Range(1.6f, 3.2f) * cell * force),
                spin = Random.Range(180f, 620f) * (Random.value < 0.5f ? -1f : 1f),
                life = Life * Random.Range(0.72f, 1f),
                mesh = mesh,
                colors = colors,
            });
        }

        static Vector3 Local(Sprite sprite, Vector2 point) =>
            new Vector3((point.x * sprite.rect.width - sprite.pivot.x) / sprite.pixelsPerUnit,
                (point.y * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit);

        static Sprite Glow()
        {
            if (glow != null) return glow;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f) / size * 2f - 1f;
                    var dy = (y + 0.5f) / size * 2f - 1f;
                    var d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(d * d * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            glow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            glow.hideFlags = HideFlags.HideAndDontSave;
            return glow;
        }

        void Update()
        {
            elapsed += Time.deltaTime * ParcelFeedbackSettings.Speed;

            if (flash != null)
            {
                var t = elapsed / 0.2f;
                if (t >= 1f) { Destroy(flash.gameObject); flash = null; }
                else
                {
                    // a escala da raiz acompanha o obstáculo; o clarão é medido em casas do tabuleiro
                    var world = cell * Mathf.Lerp(0.9f, 2.4f, 1f - (1f - t) * (1f - t));
                    var lossy = transform.lossyScale;
                    flash.transform.localScale = new Vector3(world / Mathf.Max(1e-4f, lossy.x), world / Mathf.Max(1e-4f, lossy.y), 1f);
                    var tone = flash.color; tone.a = 0.9f * (1f - t); flash.color = tone;
                }
            }

            var alive = false;
            foreach (var shard in shards)
            {
                if (shard.transform == null) continue;
                if (elapsed >= shard.life) { shard.transform.gameObject.SetActive(false); continue; }
                alive = true;
                shard.transform.position = shard.start + shard.velocity * elapsed - Vector3.up * (gravity * elapsed * elapsed * 0.5f);
                shard.transform.localRotation = Quaternion.Euler(0f, 0f, shard.spin * elapsed);
                var left = 1f - elapsed / shard.life;
                if (left < 0.3f)
                {
                    var alpha = (byte)(255f * Mathf.Clamp01(left / 0.3f));
                    for (var i = 0; i < shard.colors.Length; i++) shard.colors[i].a = alpha;
                    shard.mesh.colors32 = shard.colors;
                    shard.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, left / 0.3f);
                }
            }
            if (!alive) Destroy(gameObject);
        }

        void OnDestroy()
        {
            foreach (var shard in shards) if (shard.mesh != null) Destroy(shard.mesh);
            if (material != null) Destroy(material);
        }
    }
}
