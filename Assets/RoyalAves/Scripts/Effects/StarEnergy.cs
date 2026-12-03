// Energia mágica correndo no miolo colorido da estrela (color bomb): um desenho por cima do sprite da peça, com o
// shader RoyalAves/StarEnergy, só onde a máscara do miolo deixa (a moldura de bronze fica como está).
// As máscaras ficam ao lado das artes, com o mesmo enquadramento: "<textura>-mask" em Resources/Boosters/LightGlobe
// (orb-mask para a arte parada, twist-mask e spin-mask para as folhas de quadros).
// Só visual: não decide nada do jogo.
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Star Energy")]
    public sealed class StarEnergy : MonoBehaviour
    {
        /// Força geral do efeito (0 = desligado, só a arte).
        public static float Strength = 1f;
        /// Duração de um ciclo da energia, em segundos.
        public static float Period = 2.6f;
        /// Quanto as cores escorrem (giro de matiz, em radianos para cada lado).
        public static float HueSwing = 1.5f;
        /// Força das fitas claras de luz.
        public static float Ribbons = 0.3f;

        const string Folder = "Boosters/LightGlobe/";
        public const string OverlayName = "Energia da estrela";
        static readonly int RectId = Shader.PropertyToID("_Rect"), PhaseId = Shader.PropertyToID("_Phase"), ParamsId = Shader.PropertyToID("_Params");
        static readonly Dictionary<Texture, Material> materials = new Dictionary<Texture, Material>();
        static Shader shader;
        static Texture2D noise;

        SpriteRenderer view, overlay;
        MaterialPropertyBlock block;
        bool manual;
        float clock;

        /// Liga a energia no desenho da peça (uma vez só por desenho).
        public static StarEnergy Ensure(SpriteRenderer view)
        {
            if (view == null || view.name == OverlayName) return null;
            var energy = view.GetComponent<StarEnergy>();
            if (energy == null) energy = view.gameObject.AddComponent<StarEnergy>();
            energy.view = view;
            return energy;
        }

        /// Um passo fora do jogo (janela de preview, que não roda LateUpdate).
        public void ManualStep(float dt) { manual = true; clock += dt; Step(); }

        void LateUpdate()
        {
            if (manual) return;
            clock += Time.deltaTime; Step();
        }

        void OnDisable() { if (overlay != null) overlay.enabled = false; }

        void OnDestroy()
        {
            if (overlay == null) return;
            if (Application.isPlaying) Destroy(overlay.gameObject); else DestroyImmediate(overlay.gameObject);
        }

        // Ruído que se repete nas bordas: R e G com 5 oitavas (sementes diferentes), B com 2 (fitas largas).
        static Texture2D Noise
        {
            get
            {
                if (noise != null) return noise;
                const int n = 256;
                var random = new System.Random(7);
                var channels = new[] { Layer(n, 5, random), Layer(n, 5, random), Layer(n, 2, random) };
                var pixels = new Color[n * n];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color(channels[0][i], channels[1][i], channels[2][i], 1f);
                noise = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                noise.SetPixels(pixels); noise.Apply();
                return noise;
            }
        }

        static float[] Layer(int n, int octaves, System.Random random)
        {
            var result = new float[n * n];
            float amplitude = 1f, total = 0f;
            for (var o = 0; o < octaves; o++)
            {
                var cells = 4 << o;
                var grid = new float[cells * cells];
                for (var i = 0; i < grid.Length; i++) grid[i] = (float)random.NextDouble();
                for (var y = 0; y < n; y++)
                {
                    var ty = (y + 0.5f) / n * cells; var y0 = (int)ty % cells; var y1 = (y0 + 1) % cells; var fy = ty - Mathf.Floor(ty); fy = fy * fy * (3f - 2f * fy);
                    for (var x = 0; x < n; x++)
                    {
                        var tx = (x + 0.5f) / n * cells; var x0 = (int)tx % cells; var x1 = (x0 + 1) % cells; var fx = tx - Mathf.Floor(tx); fx = fx * fx * (3f - 2f * fx);
                        var top = Mathf.Lerp(grid[y0 * cells + x0], grid[y0 * cells + x1], fx);
                        var bottom = Mathf.Lerp(grid[y1 * cells + x0], grid[y1 * cells + x1], fx);
                        result[y * n + x] += amplitude * Mathf.Lerp(top, bottom, fy);
                    }
                }
                total += amplitude; amplitude *= 0.5f;
            }
            for (var i = 0; i < result.Length; i++) result[i] /= total;
            return result;
        }

        // Material da energia para a textura do sprite, ou null se ela não é da estrela ou falta a máscara.
        static Material MaterialFor(Sprite sprite)
        {
            var texture = sprite.texture;
            if (texture == null) return null;
            if (materials.TryGetValue(texture, out var material) && (material != null || !Application.isEditor)) return material;
            material = null;
            if (LightGlobe.IsRest(sprite) || LightGlobe.IsFrame(sprite))
            {
                if (shader == null) shader = Resources.Load<Shader>(Folder + "StarEnergy");
                var mask = Resources.Load<Texture2D>(Folder + texture.name + "-mask");
                if (shader != null && mask != null)
                {
                    mask.wrapMode = TextureWrapMode.Clamp;
                    material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    material.SetTexture("_MaskTex", mask); material.SetTexture("_NoiseTex", Noise);
                }
            }
            materials[texture] = material;
            return material;
        }

        void Step()
        {
            var sprite = view != null ? view.sprite : null;
            var material = sprite != null && Strength > 0f && view.enabled && view.gameObject.activeInHierarchy ? MaterialFor(sprite) : null;
            if (material == null) { if (overlay != null) overlay.enabled = false; return; }
            if (overlay == null)
            {
                var go = new GameObject(OverlayName) { hideFlags = HideFlags.DontSave };
                go.layer = view.gameObject.layer;
                go.transform.SetParent(view.transform, false);
                overlay = go.AddComponent<SpriteRenderer>();
                block = new MaterialPropertyBlock();
            }
            overlay.sprite = sprite; overlay.sharedMaterial = material;
            overlay.flipX = view.flipX; overlay.flipY = view.flipY; overlay.color = view.color;
            overlay.sortingLayerID = view.sortingLayerID; overlay.sortingOrder = view.sortingOrder + 1;
            overlay.maskInteraction = view.maskInteraction;
            overlay.enabled = true;
            var texture = sprite.texture; var rect = sprite.rect;
            overlay.GetPropertyBlock(block);
            block.SetVector(RectId, new Vector4(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height));
            block.SetFloat(PhaseId, Mathf.Repeat(clock / Mathf.Max(0.2f, Period), 1f));
            block.SetVector(ParamsId, new Vector4(HueSwing, Ribbons, Mathf.Clamp01(Strength), 0f));
            overlay.SetPropertyBlock(block);
        }
    }
}
