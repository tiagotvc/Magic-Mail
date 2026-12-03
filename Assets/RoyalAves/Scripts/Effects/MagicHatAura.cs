using UnityEngine;

namespace RoyalAves.Effects
{
    // Magia que sai o tempo todo da boca do chapéu: um leque de luz que respira, fumaça rosa subindo e brilhos
    // piscando. Tudo é gerado em código (sem arte extra) e medido em larguras do chapéu.
    [AddComponentMenu("Royal Aves/Magic Hat Aura")]
    public sealed class MagicHatAura : MonoBehaviour
    {
        /// Chave geral do efeito contínuo.
        public static bool Enabled = true;
        /// Força do efeito (1 = padrão). Ajustável em tempo de jogo.
        public static float Intensity = 1f;
        /// Onde fica o centro da boca, em fração da altura do desenho a partir do centro.
        public const float MouthHeight = 0.27f;

        static readonly Color Magenta = new Color(1f, 0.32f, 0.93f), Pink = new Color(1f, 0.72f, 1f), Hot = new Color(1f, 0.93f, 1f), Gold = new Color(1f, 0.92f, 0.55f);
        static Texture2D blobTexture, starTexture, fanTexture;
        static Material blobMaterial, starMaterial, fanMaterial;
        static Sprite fanSprite, blobSprite;

        SpriteRenderer[] beams;
        SpriteRenderer glow;
        ParticleSystem wisps, sparkles;
        float phase, flash;

        public static MagicHatAura Attach(SpriteRenderer hat)
        {
            if (hat == null || hat.sprite == null) return null;
            var existing = hat.GetComponentInChildren<MagicHatAura>(true);
            if (existing != null) return existing;
            var bounds = hat.sprite.bounds;
            var node = new GameObject("MagicHatAura");
            node.layer = hat.gameObject.layer;
            node.transform.SetParent(hat.transform, false);
            node.transform.localPosition = bounds.center + Vector3.up * bounds.size.y * MouthHeight;
            // Uma unidade do efeito = a largura do chapéu.
            node.transform.localScale = Vector3.one * bounds.size.x;
            var aura = node.AddComponent<MagicHatAura>();
            aura.Build(hat);
            return aura;
        }

        /// Sopro mais forte quando o chapéu entrega um item.
        public void Burst()
        {
            if (!Enabled) return;
            flash = 1f;
            if (sparkles != null) sparkles.Emit(12);
            if (wisps != null) wisps.Emit(5);
        }

        void Build(SpriteRenderer hat)
        {
            Prepare();
            phase = Random.value * 10f;
            int layer = hat.sortingLayerID, order = hat.sortingOrder;

            beams = new SpriteRenderer[2];
            for (int i = 0; i < beams.Length; i++)
            {
                var beam = new GameObject("Beam" + i);
                beam.layer = gameObject.layer;
                beam.transform.SetParent(transform, false);
                beam.transform.localScale = new Vector3(i == 0 ? 0.96f : 0.62f, i == 0 ? 0.9f : 1.25f, 1f);
                var renderer = beam.AddComponent<SpriteRenderer>();
                renderer.sprite = fanSprite; renderer.sharedMaterial = fanMaterial;
                renderer.sortingLayerID = layer; renderer.sortingOrder = order + 1;
                beams[i] = renderer;
            }

            // clarão na boca do chapéu: é ele que destaca o efeito sobre o fundo rosa do tabuleiro
            var glowNode = new GameObject("Glow");
            glowNode.layer = gameObject.layer;
            glowNode.transform.SetParent(transform, false);
            glowNode.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            glow = glowNode.AddComponent<SpriteRenderer>();
            glow.sprite = blobSprite; glow.sharedMaterial = blobMaterial;
            glow.sortingLayerID = layer; glow.sortingOrder = order + 1;

            wisps = Particles("Wisps", blobMaterial, layer, order + 2);
            var main = wisps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(Magenta, Hot);
            main.maxParticles = 44;
            var emission = wisps.emission; emission.rateOverTime = 12f;
            Shape(wisps, 0.44f);
            Rise(wisps, 0.09f, 0.4f, 0.72f);
            Fade(wisps, 0.8f);
            var size = wisps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.5f)));
            var noise = wisps.noise; noise.enabled = true; noise.strength = 0.1f; noise.frequency = 0.9f; noise.scrollSpeed = 0.4f;

            sparkles = Particles("Sparkles", starMaterial, layer, order + 3);
            main = sparkles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.26f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, Gold);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 0.5f);
            main.maxParticles = 48;
            emission = sparkles.emission; emission.rateOverTime = 11f;
            Shape(sparkles, 0.7f);
            Rise(sparkles, 0.16f, 0.25f, 0.8f);
            Fade(sparkles, 1f);
            size = sparkles.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(0.55f, 0.45f), new Keyframe(0.75f, 0.95f), new Keyframe(1f, 0f)));

            wisps.Play(); sparkles.Play();
            Apply();
        }

        ParticleSystem Particles(string name, Material material, int layer, int order)
        {
            var node = new GameObject(name);
            node.layer = gameObject.layer;
            node.transform.SetParent(transform, false);
            var system = node.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = false;
            main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.sortingLayerID = layer; renderer.sortingOrder = order;
            return system;
        }

        // Nasce numa faixa deitada do tamanho da boca.
        static void Shape(ParticleSystem system, float width)
        {
            var shape = system.shape; shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, 0.05f, 0f);
        }

        static void Rise(ParticleSystem system, float sideways, float slow, float fast)
        {
            var velocity = system.velocityOverLifetime; velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-sideways, sideways);
            velocity.y = new ParticleSystem.MinMaxCurve(slow, fast);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        static void Fade(ParticleSystem system, float peak)
        {
            var color = system.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, 0.2f), new GradientAlphaKey(peak * 0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
        }

        void Update() => Apply();

        void Apply()
        {
            bool on = Enabled && Intensity > 0.01f;
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2.2f);
            if (beams != null)
                for (int i = 0; i < beams.Length; i++)
                {
                    var beam = beams[i]; if (beam == null) continue;
                    beam.enabled = on;
                    float wave = Mathf.Sin(Time.time * (i == 0 ? 2.1f : 1.4f) + phase + i * 1.7f);
                    var color = i == 0 ? Magenta : Hot;
                    color.a = Mathf.Clamp01(((i == 0 ? 0.82f : 0.6f) + 0.12f * wave + 0.35f * flash) * Intensity);
                    beam.color = color;
                    beam.transform.localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? 2.5f : -4f) * wave);
                }
            if (glow != null)
            {
                glow.enabled = on;
                float pulse = Mathf.Sin(Time.time * 2.6f + phase);
                var color = Hot; color.a = Mathf.Clamp01((0.7f + 0.15f * pulse + 0.3f * flash) * Intensity);
                glow.color = color;
                glow.transform.localScale = new Vector3(1.05f, 0.62f, 1f) * (1f + 0.07f * pulse + 0.25f * flash);
            }
            Toggle(wisps, on); Toggle(sparkles, on);
        }

        static void Toggle(ParticleSystem system, bool on)
        {
            if (system == null) return;
            var emission = system.emission;
            if (emission.enabled != on) emission.enabled = on;
        }

        static void Prepare()
        {
            if (blobTexture == null) blobTexture = Paint(48, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); float a = Mathf.Clamp01(1f - r); return a * a; });
            if (starTexture == null) starTexture = Paint(64, (x, y) =>
            {
                // Estrela de quatro pontas com um miolo macio.
                float arms = Mathf.Clamp01(1f - (Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y))));
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y) * 3.2f);
                return Mathf.Clamp01(Mathf.Pow(arms, 0.8f) * 1.6f + core * core);
            });
            if (fanTexture == null) fanTexture = Paint(96, (x, y) =>
            {
                // Leque: estreito embaixo (boca), abrindo e sumindo para cima, com raios suaves.
                float v = (y + 1f) * 0.5f;
                float edge = x / Mathf.Lerp(0.5f, 1f, v);
                float side = Mathf.Clamp01(1f - Mathf.Abs(edge));
                float rays = 0.72f + 0.28f * Mathf.Cos(edge * 11f);
                return Mathf.Pow(side, 1.25f) * Mathf.Pow(1f - v, 1.35f) * rays;
            });
            if (blobMaterial == null) blobMaterial = Plain(blobTexture);
            if (starMaterial == null) starMaterial = Plain(starTexture);
            if (fanMaterial == null) fanMaterial = Plain(fanTexture);
            if (blobSprite == null)
            {
                blobSprite = Sprite.Create(blobTexture, new Rect(0, 0, blobTexture.width, blobTexture.height), new Vector2(0.5f, 0.5f), blobTexture.width, 0, SpriteMeshType.FullRect);
                blobSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            if (fanSprite == null)
            {
                fanSprite = Sprite.Create(fanTexture, new Rect(0, 0, fanTexture.width, fanTexture.height), new Vector2(0.5f, 0f), fanTexture.width, 0, SpriteMeshType.FullRect);
                fanSprite.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        static Material Plain(Texture2D texture) =>
            new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = texture };

        // Branco puro com a forma só no alfa; x e y vão de -1 a 1.
        static Texture2D Paint(int size, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / size * 2f - 1f, y = (py + 0.5f) / size * 2f - 1f;
                    pixels[py * size + px] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255f));
                }
            texture.SetPixels32(pixels); texture.Apply(false, false);
            return texture;
        }
    }
}
