// Redemoinho de vento e fogo em volta da dupla que voa girando (Giro + Line, Giro + Bomba).
// Faixas de vento claras rodando numa órbita achatada, duas línguas de fogo rodando mais rápido, clarão quente no
// meio e brasas/estrelas ficando para trás no caminho. Segue um Transform; quando ele some (ou em End) apaga sozinho.
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Combo Whirl")]
    public sealed class ComboWhirl : MonoBehaviour
    {
        /// Voltas por segundo do vento (o fogo roda FireRate vezes isso).
        public static float RevsPerSecond = 2.7f, FireRate = 1.45f;
        /// Raios em casas e achatamento da órbita (vista meio de cima).
        public static float WindRadius = 0.78f, FireRadius = 0.58f, Flatten = 0.44f;
        public static int WindArcs = 3, ArcDots = 22, FlameDots = 12;
        public static float WindSize = 0.34f, FlameSize = 0.40f, HaloSize = 2.3f;
        /// Intervalo entre brasas/estrelas soltas, em segundos.
        public static float ShedEvery = 0.011f;
        public static float FadeIn = 0.16f, FadeOut = 0.22f;

        sealed class Bit
        {
            public SpriteRenderer drawn; public Vector2 position, velocity; public Color color, colorTo;
            public float gravity, drag, angle, spin, age, life, sizeFrom, sizeTo, stretch = 1f, seed; public bool twinkle, align;
        }
        readonly List<Bit> bits = new List<Bit>();

        Transform follow;
        SpriteRenderer[][] wind, flames; SpriteRenderer[] flameGlow; SpriteRenderer halo;
        int layerId, order;
        bool manual, ending;
        float manualDt, clock, power, shedTimer, unit;
        Vector2 centre;

        /// follow: quem o redemoinho acompanha; cell: tamanho de uma casa; a camada e a ordem são as do desenho que voa.
        public static ComboWhirl Begin(Transform follow, float cell, int sortingLayerId, int sortingOrder, bool manual = false)
        {
            if (follow == null || !FireworkRocket.HasArt) return null;
            var holder = new GameObject("Redemoinho de vento e fogo") { hideFlags = HideFlags.DontSave };
            holder.transform.SetParent(follow.parent, false);
            holder.layer = follow.gameObject.layer;
            var whirl = holder.AddComponent<ComboWhirl>();
            whirl.follow = follow; whirl.layerId = sortingLayerId; whirl.order = sortingOrder; whirl.manual = manual;
            whirl.unit = cell / Mathf.Max(0.0001f, Mathf.Abs(holder.transform.lossyScale.x));
            whirl.centre = holder.transform.InverseTransformPoint(follow.position);
            whirl.Build();
            return whirl;
        }

        public void ManualStep(float dt) { manualDt = dt; LateUpdate(); }

        /// Para de soltar brasas e apaga (as que já saíram terminam de cair).
        public void End() { ending = true; }

        public bool Finished => ending && power <= 0f && bits.Count == 0;

        SpriteRenderer Light(string label, Sprite sprite, bool add, int orderOffset)
        {
            var made = new GameObject(label) { hideFlags = HideFlags.DontSave };
            made.transform.SetParent(transform, false);
            made.layer = gameObject.layer;
            var drawn = made.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite; drawn.sharedMaterial = FireworkRocket.LightMaterial(sprite, add);
            drawn.sortingLayerID = layerId; drawn.sortingOrder = order + orderOffset;
            drawn.enabled = false;      // só aparece depois de receber tamanho e cor
            return drawn;
        }

        void Build()
        {
            halo = Light("Clarão", FireworkRocket.DiscArt, true, -4);
            wind = new SpriteRenderer[WindArcs][];
            for (var a = 0; a < wind.Length; a++)
            {
                wind[a] = new SpriteRenderer[ArcDots];
                for (var i = 0; i < ArcDots; i++) wind[a][i] = Light("Vento", FireworkRocket.BlobArt, false, 3);
            }
            flames = new SpriteRenderer[2][]; flameGlow = new SpriteRenderer[2];
            for (var h = 0; h < 2; h++)
            {
                flames[h] = new SpriteRenderer[FlameDots];
                for (var i = 0; i < FlameDots; i++) flames[h][i] = Light("Fogo", FireworkRocket.BlobArt, false, 4);
                flameGlow[h] = Light("Brilho do fogo", FireworkRocket.DiscArt, true, 5);
            }
        }

        Vector2 Orbit(float angle, float radius, float lift, out float depth)
        {
            depth = Mathf.Sin(angle);
            return centre + new Vector2(Mathf.Cos(angle) * radius, -depth * radius * Flatten + lift) * unit;
        }

        static void Place(SpriteRenderer drawn, Vector2 at, float size, Color color, float z)
        {
            drawn.transform.localPosition = new Vector3(at.x, at.y, z);
            drawn.transform.localScale = Vector3.one * size;
            FireworkRocket.Tint(drawn, color);
            drawn.enabled = color.a > 0.004f;
        }

        void LateUpdate()
        {
            var dt = manual ? manualDt : Time.deltaTime; manualDt = 0f;
            clock += dt;
            if (follow == null) ending = true;
            else centre = transform.InverseTransformPoint(follow.position);
            power = ending ? Mathf.Max(0f, power - dt / FadeOut) : Mathf.Min(1f, power + dt / FadeIn);
            var turn = clock * Mathf.PI * 2f * RevsPerSecond;
            var open = 0.55f + 0.45f * power;      // abre ao nascer, fecha ao apagar

            var flicker = 0.8f + 0.2f * Mathf.Sin(clock * 47f) * Mathf.Sin(clock * 29f + 0.9f);
            Place(halo, centre, HaloSize * unit * (0.85f + 0.15f * flicker), new Color(1f, 0.55f, 0.16f, 0.42f * power * flicker), 0.002f);

            // vento: faixas claras, cada uma numa altura, afinando para trás
            for (var a = 0; a < wind.Length; a++)
            {
                var lift = (a - (wind.Length - 1) * 0.5f) * 0.24f;
                var radius = WindRadius * open * (1f - 0.12f * Mathf.Abs(a - (wind.Length - 1) * 0.5f));
                var head = turn * (1f + 0.13f * a) + a * Mathf.PI * 2f / wind.Length;
                for (var i = 0; i < wind[a].Length; i++)
                {
                    var k = i / (float)(wind[a].Length - 1);
                    var at = Orbit(head - i * 0.115f, radius, lift + 0.05f * Mathf.Sin(head * 0.5f - i * 0.2f), out var depth);
                    var drawn = wind[a][i];
                    drawn.sortingOrder = order + (depth >= 0f ? 3 : -3);
                    var alpha = 0.95f * (1f - k) * power * (depth >= 0f ? 1f : 0.55f);
                    Place(drawn, at, WindSize * unit * (1f - 0.78f * k), new Color(Mathf.Lerp(0.92f, 0.36f, k), Mathf.Lerp(0.99f, 0.78f, k), 1f, alpha), -0.001f);
                }
            }

            // fogo: duas línguas opostas, mais rápidas que o vento, do amarelo ao vermelho
            Vector2 flameHead = centre, flameTangent = Vector2.right;
            for (var h = 0; h < 2; h++)
            {
                var head = -turn * FireRate + h * Mathf.PI;      // contra o vento: os dois se cruzam
                for (var i = 0; i < flames[h].Length; i++)
                {
                    var k = i / (float)(flames[h].Length - 1);
                    var at = Orbit(head + i * 0.15f, FireRadius * open, 0.10f * Mathf.Sin(head * 0.7f + h * 2f), out var depth);
                    var drawn = flames[h][i];
                    drawn.sortingOrder = order + (depth >= 0f ? 4 : -2);
                    var color = k < 0.22f ? Color.Lerp(new Color(1f, 0.90f, 0.42f), new Color(1f, 0.50f, 0.06f), k / 0.22f)
                        : Color.Lerp(new Color(1f, 0.50f, 0.06f), new Color(0.93f, 0.10f, 0.04f), (k - 0.22f) / 0.78f);
                    color.a = (1f - k * k) * 0.95f * power * (depth >= 0f ? 1f : 0.6f);
                    Place(drawn, at, FlameSize * unit * (1f - 0.72f * k) * (0.9f + 0.1f * flicker), color, -0.0012f);
                    if (i != 0) continue;
                    flameGlow[h].sortingOrder = order + (depth >= 0f ? 5 : -2);
                    Place(flameGlow[h], at, FlameSize * 1.9f * unit, new Color(1f, 0.55f, 0.14f, 0.45f * power * flicker), -0.0014f);
                    if (h == 0 || Random.value < 0.5f) { flameHead = at; flameTangent = new Vector2(Mathf.Sin(head), Mathf.Cos(head) * Flatten); }
                }
            }

            // brasas e estrelas ficando para trás no caminho
            if (!ending)
            {
                shedTimer += dt;
                while (shedTimer >= ShedEvery)
                {
                    shedTimer -= ShedEvery;
                    var coal = Add(FireworkRocket.BlobArt, false, flameHead + Random.insideUnitCircle * 0.06f * unit, new Color(1f, Random.Range(0.45f, 0.75f), 0.10f, 1f),
                        Random.Range(0.20f, 0.34f) * unit, 0.03f * unit, Random.Range(0.26f, 0.46f), -2);
                    coal.colorTo = new Color(0.92f, 0.14f, 0.05f);
                    coal.velocity = (flameTangent * Random.Range(0.6f, 1.8f) + Random.insideUnitCircle * 0.5f) * unit; coal.drag = 3f; coal.gravity = -0.9f * unit;
                    var star = Add(FireworkRocket.StarArt, true, centre + Random.insideUnitCircle * WindRadius * 0.8f * unit, Color.Lerp(FireworkRocket.MagicColor(Random.value), Color.white, 0.4f),
                        Random.Range(0.32f, 0.60f) * unit, 0.04f * unit, Random.Range(0.35f, 0.65f), 2);
                    star.velocity = Random.insideUnitCircle * 0.7f * unit; star.drag = 2f; star.spin = Random.Range(-300f, 300f); star.twinkle = true;
                    if (Random.value < 0.45f)
                    {
                        // fiapo de vento que escapa da órbita
                        var escape = Random.value * Mathf.PI * 2f;
                        var from = Orbit(escape, WindRadius * 1.05f, Random.Range(-0.25f, 0.25f), out _);
                        var wisp = Add(FireworkRocket.BlobArt, false, from, new Color(0.86f, 0.97f, 1f, 0.55f), Random.Range(0.10f, 0.16f) * unit, 0.02f * unit, Random.Range(0.18f, 0.30f), 1);
                        wisp.velocity = new Vector2(-Mathf.Sin(escape), -Mathf.Cos(escape) * Flatten) * Random.Range(2.5f, 4.5f) * unit; wisp.drag = 3f; wisp.align = true; wisp.stretch = 4f;
                    }
                }
            }
            StepBits(dt);
            if (Finished && Application.isPlaying) Destroy(gameObject);
        }

        Bit Add(Sprite sprite, bool add, Vector2 position, Color color, float sizeFrom, float sizeTo, float life, int orderOffset)
        {
            var bit = new Bit { drawn = Light("Luz", sprite, add, orderOffset), position = position, color = color, colorTo = color, sizeFrom = sizeFrom, sizeTo = sizeTo, life = life, seed = Random.value * 40f };
            bits.Add(bit);
            return bit;
        }

        void StepBits(float dt)
        {
            for (var i = bits.Count - 1; i >= 0; i--)
            {
                var bit = bits[i];
                if (bit.drawn == null) { bits.RemoveAt(i); continue; }
                bit.age += dt;
                var t = Mathf.Clamp01(bit.age / bit.life);
                if (t >= 1f)
                {
                    if (Application.isPlaying) Destroy(bit.drawn.gameObject); else DestroyImmediate(bit.drawn.gameObject);
                    bits.RemoveAt(i); continue;
                }
                bit.velocity *= Mathf.Exp(-bit.drag * dt);
                bit.velocity.y -= bit.gravity * dt;
                bit.position += bit.velocity * dt;
                if (bit.align && bit.velocity.sqrMagnitude > 1e-6f) bit.angle = Mathf.Atan2(bit.velocity.y, bit.velocity.x) * Mathf.Rad2Deg;
                else bit.angle += bit.spin * dt;
                var size = Mathf.Lerp(bit.sizeFrom, bit.sizeTo, 1f - (1f - t) * (1f - t));
                if (bit.twinkle) size *= 0.65f + 0.35f * Mathf.Sin(bit.age * 38f + bit.seed);
                bit.drawn.transform.localPosition = new Vector3(bit.position.x, bit.position.y, -0.001f);
                bit.drawn.transform.localRotation = Quaternion.Euler(0f, 0f, bit.angle);
                bit.drawn.transform.localScale = new Vector3(size * bit.stretch, size, 1f);
                var color = Color.Lerp(bit.color, bit.colorTo, t);
                color.a *= 1f - Mathf.InverseLerp(0.4f, 1f, t);
                FireworkRocket.Tint(bit.drawn, color);
                if (!bit.drawn.enabled) bit.drawn.enabled = true;
            }
        }
    }
}
