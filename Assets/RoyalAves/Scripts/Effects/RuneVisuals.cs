// Runa (só power-up quebra): arte, brilho que pulsa dentro da letra, fumaça mágica que sai dela e os pedaços da quebra.
// O mesmo modelo é usado no jogo (RuneLayer) e no preview Royal Magic/Blockers, para os dois ficarem iguais.
using System.Collections;
using System.Collections.Generic;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class RuneArt
    {
        const string Folder = "Blockers/Rune/";

        /// Cor da magia (brilho e fumaça).
        public static Color Glow = new Color(0.56f, 0.14f, 1.00f);
        /// Cor do miolo da letra, o ponto mais quente.
        public static Color Hot = new Color(0.95f, 0.70f, 1.00f);
        /// Fumaça: o corpo (névoa) e os fios de luz que sobem junto.
        public static Color SmokeBody = new Color(0.50f, 0.16f, 0.92f), SmokeWisp = new Color(0.80f, 0.40f, 1.00f);
        /// Largura da runa em relação à casa.
        public static float Fit = 0.96f;
        /// Uma pulsação do brilho (segundos).
        public static float PulseSeconds = 2.2f;
        /// Brilho na letra e em volta dela: do mais fraco ao mais forte da pulsação.
        public static float CoreMin = 0.35f, CoreMax = 1.00f, HaloMin = 0.35f, HaloMax = 0.95f;
        /// Fumaça: baforadas por segundo, quanto sobem (casas), vida (segundos), tamanho (casas) e opacidade.
        public static float SmokeRate = 10f, SmokeRise = 0.62f, SmokeLife = 1.6f, SmokeSize = 0.33f, SmokeAlpha = 0.95f;
        /// Clarão ao tocar (segundos).
        public static float FlareSeconds = 0.45f;

        /// Pontos de dentro da letra, em fração da imagem (x para a direita, y para cima): de onde a fumaça sai.
        public static readonly Vector2[] LetterPoints =
        {
            new Vector2(0.263f, 0.606f), new Vector2(0.578f, 0.432f), new Vector2(0.577f, 0.650f), new Vector2(0.399f, 0.750f),
            new Vector2(0.305f, 0.473f), new Vector2(0.546f, 0.581f), new Vector2(0.380f, 0.639f), new Vector2(0.372f, 0.241f),
            new Vector2(0.617f, 0.569f), new Vector2(0.602f, 0.490f), new Vector2(0.327f, 0.172f), new Vector2(0.417f, 0.308f),
            new Vector2(0.327f, 0.649f), new Vector2(0.466f, 0.734f), new Vector2(0.661f, 0.483f), new Vector2(0.311f, 0.299f),
            new Vector2(0.371f, 0.516f), new Vector2(0.434f, 0.782f), new Vector2(0.372f, 0.151f), new Vector2(0.478f, 0.617f),
            new Vector2(0.501f, 0.795f), new Vector2(0.436f, 0.692f), new Vector2(0.487f, 0.336f), new Vector2(0.426f, 0.383f),
            new Vector2(0.476f, 0.393f), new Vector2(0.311f, 0.585f), new Vector2(0.461f, 0.554f), new Vector2(0.658f, 0.545f),
        };

        /// Cores das lascas de madeira.
        public static readonly Color[] Wood =
        {
            new Color(0.98f, 0.66f, 0.28f), new Color(0.88f, 0.50f, 0.18f), new Color(0.66f, 0.30f, 0.09f), new Color(1.00f, 0.78f, 0.42f),
        };

        static Sprite whole, core, halo;
        static Texture2D smoke;
        static Sprite smokeSprite;

        public static Sprite Whole => whole != null ? whole : whole = Resources.Load<Sprite>(Folder + "rune");
        public static Sprite Core => core != null ? core : core = Resources.Load<Sprite>(Folder + "rune-core");
        public static Sprite Halo => halo != null ? halo : halo = Resources.Load<Sprite>(Folder + "rune-halo");

        /// 0 (fraco) a 1 (forte).
        public static float Pulse(float time, float phase) =>
            0.5f + 0.5f * Mathf.Sin((time / Mathf.Max(0.2f, PulseSeconds) + phase) * Mathf.PI * 2f);

        /// Valores do material da letra (Shaders/RuneGlow): força, clarão, tempo e fase.
        public static Vector4 GlowValues(float pulse, float flare, float time, float phase) =>
            new Vector4(Mathf.Lerp(CoreMin, CoreMax, pulse), flare, time, phase);

        public static Material GlowMaterial() => new Material(Resources.Load<Shader>("Shaders/RuneGlow")) { hideFlags = HideFlags.HideAndDontSave };

        public static Color HaloColor(float pulse, float flare)
        {
            var color = Glow;
            color.a = Mathf.Clamp01(Mathf.Lerp(HaloMin, HaloMax, pulse) + flare * 0.6f);
            return color;
        }

        /// Baforada: mancha macia, torcida e com falhas, para parecer fumaça e não uma bola.
        const int SmokePixels = 96;
        public static Texture2D SmokeTexture()
        {
            if (smoke != null) return smoke;
            const int size = SmokePixels;
            smoke = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    float wx = Mathf.PerlinNoise(x * 0.045f + 3f, y * 0.045f + 7f) - 0.5f, wy = Mathf.PerlinNoise(x * 0.045f + 19f, y * 0.045f + 2f) - 0.5f;
                    float u = (x + 0.5f) / size * 2f - 1f + wx * 0.75f, v = (y + 0.5f) / size * 2f - 1f + wy * 0.75f;
                    var edge = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) * 1.12f);
                    var strands = 0.40f + 0.95f * Mathf.PerlinNoise(x * 0.11f + 11f + wx * 5f, y * 0.11f + 5f + wy * 5f);
                    var alpha = edge * edge * (3f - 2f * edge) * strands;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(alpha)));
                }
            smoke.SetPixels32(pixels); smoke.Apply();
            return smoke;
        }

        public static Sprite SmokeSprite => smokeSprite != null ? smokeSprite
            : smokeSprite = Sprite.Create(SmokeTexture(), new Rect(0, 0, SmokePixels, SmokePixels), new Vector2(0.5f, 0.5f), SmokePixels);

        /// Centelha: estrelinha de quatro pontas com miolo aceso.
        static Texture2D spark;
        static Sprite sparkSprite;
        public static Texture2D SparkTexture()
        {
            if (spark != null) return spark;
            const int size = 48;
            spark = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f), v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    var rays = Mathf.Exp(-u * 16f) * Mathf.Exp(-v * 3.2f) + Mathf.Exp(-v * 16f) * Mathf.Exp(-u * 3.2f);
                    var alpha = (rays + Mathf.Exp(-(u * u + v * v) * 22f)) * Mathf.Clamp01((1f - Mathf.Max(u, v)) * 4f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(alpha)));
                }
            spark.SetPixels32(pixels); spark.Apply();
            return spark;
        }

        public static Sprite SparkSprite => sparkSprite != null ? sparkSprite
            : sparkSprite = Sprite.Create(SparkTexture(), new Rect(0, 0, 48, 48), new Vector2(0.5f, 0.5f), 48f);

        public static Material LightMaterial() => new Material(Resources.Load<Shader>("Shaders/PortalLight")) { hideFlags = HideFlags.HideAndDontSave };

        // ---------------------------------------------------------------- pedaços da quebra

        /// Recortes em fração da imagem (x para a direita, y para cima).
        public static readonly Vector2[][] Pieces =
        {
            new[] { new Vector2(0.00f, 1.00f), new Vector2(0.46f, 1.00f), new Vector2(0.40f, 0.62f), new Vector2(0.00f, 0.70f) },
            new[] { new Vector2(0.46f, 1.00f), new Vector2(1.00f, 1.00f), new Vector2(1.00f, 0.60f), new Vector2(0.62f, 0.56f), new Vector2(0.40f, 0.62f) },
            new[] { new Vector2(0.00f, 0.70f), new Vector2(0.40f, 0.62f), new Vector2(0.34f, 0.34f), new Vector2(0.00f, 0.30f) },
            new[] { new Vector2(0.40f, 0.62f), new Vector2(0.62f, 0.56f), new Vector2(0.66f, 0.30f), new Vector2(0.34f, 0.34f) },
            new[] { new Vector2(0.62f, 0.56f), new Vector2(1.00f, 0.60f), new Vector2(1.00f, 0.24f), new Vector2(0.66f, 0.30f) },
            new[] { new Vector2(0.00f, 0.30f), new Vector2(0.34f, 0.34f), new Vector2(0.52f, 0.00f), new Vector2(0.00f, 0.00f) },
            new[] { new Vector2(0.34f, 0.34f), new Vector2(0.66f, 0.30f), new Vector2(1.00f, 0.24f), new Vector2(1.00f, 0.00f), new Vector2(0.52f, 0.00f) },
        };

        public static float Gravity = 13f, ShardLife = 0.85f;

        public static Vector2 Centre(int index)
        {
            var sum = Vector2.zero;
            foreach (var point in Pieces[index]) sum += point;
            return sum / Pieces[index].Length;
        }

        /// Lançamento do pedaço: velocidade (casas por segundo, y para cima), giro (graus por segundo) e atraso.
        public static void Throw(int index, out Vector2 speed, out float spin, out float delay)
        {
            var away = Centre(index) - new Vector2(0.5f, 0.45f);
            speed = away.normalized * Random.Range(1.8f, 3.2f) + new Vector2(0f, Random.Range(1.6f, 2.8f));
            spin = Random.Range(180f, 460f) * (away.x > 0f ? -1f : 1f);
            delay = Random.Range(0f, 0.04f);
        }
    }

    /// Fumaça de uma runa: névoa, fios de luz e centelhas saindo da letra. Posições em casas, a partir do meio da casa
    /// (y para cima).
    public sealed class RuneSmoke
    {
        /// kind: 0 névoa (corpo da fumaça), 1 fio de luz, 2 centelha.
        public struct Puff { public Vector2 start; public float age, life, size, sway, phase, turn, rise; public int kind; }

        public readonly List<Puff> Puffs = new List<Puff>();
        float owed;
        int count;

        public void Tick(float dt, float rate)
        {
            for (var i = Puffs.Count - 1; i >= 0; i--)
            {
                var puff = Puffs[i]; puff.age += dt;
                if (puff.age >= puff.life) Puffs.RemoveAt(i); else Puffs[i] = puff;
            }
            owed += dt * rate;
            while (owed >= 1f) { owed -= 1f; Add(1f); }
        }

        public void Add(float force)
        {
            // névoa, fio, névoa, fio, centelha...
            var kind = count % 5 == 4 ? 2 : count % 2;
            count++;
            var from = RuneArt.LetterPoints[Random.Range(0, RuneArt.LetterPoints.Length)];
            Puffs.Add(new Puff
            {
                kind = kind, start = (from - new Vector2(0.5f, 0.5f)) * RuneArt.Fit,
                life = RuneArt.SmokeLife * Random.Range(0.75f, 1.2f) * (kind == 2 ? 0.8f : 1f),
                size = kind == 2 ? Random.Range(0.10f, 0.17f) : RuneArt.SmokeSize * Random.Range(0.75f, 1.25f) * force * (kind == 1 ? 0.8f : 1f),
                sway = Random.Range(0.05f, 0.13f), phase = Random.Range(0f, 6.28f), turn = Random.Range(-70f, 70f),
                rise = RuneArt.SmokeRise * Random.Range(0.7f, 1.25f) * force * (kind == 2 ? 1.5f : kind == 1 ? 1.2f : 1f),
            });
        }

        /// size = largura e altura, em casas.
        public static void Pose(Puff puff, out Vector2 at, out Vector2 size, out float alpha, out float turn)
        {
            var u = Mathf.Clamp01(puff.age / puff.life);
            var climb = u * (1.6f - 0.6f * u);
            // enrola: o balanço cresce conforme sobe
            at = puff.start + new Vector2(Mathf.Sin(puff.phase + u * 6.5f) * puff.sway * (0.25f + 1.4f * u), puff.rise * climb);
            if (puff.kind == 2)
            {
                size = Vector2.one * (puff.size * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(puff.phase + puff.age * 14f))));
                alpha = Mathf.Clamp01(u * 10f) * (1f - u) * (0.55f + 0.45f * Mathf.Sin(puff.phase * 3f + puff.age * 18f));
                turn = puff.turn * puff.age * 2f;
                return;
            }
            var grow = 0.5f + 1.4f * u;
            var wisp = puff.kind == 1;
            // o fio de luz é fino e comprido, inclinado para onde está indo
            size = new Vector2(puff.size * grow * (wisp ? 0.55f : 1f), puff.size * grow * (wisp ? 1.3f : 1f));
            alpha = RuneArt.SmokeAlpha * (wisp ? 0.9f : 0.8f) * Mathf.Clamp01(u * 5f) * Mathf.Pow(1f - u, 1.3f);
            turn = wisp ? -Mathf.Cos(puff.phase + u * 6.5f) * 25f : puff.phase * 57f + puff.turn * puff.age;
        }

        public static Color Tint(int kind, float alpha)
        {
            var color = kind == 0 ? RuneArt.SmokeBody : kind == 1 ? RuneArt.SmokeWisp : Color.Lerp(RuneArt.SmokeWisp, Color.white, 0.6f);
            color.a = alpha;
            return color;
        }

        /// Fio de luz e centelha clareiam o que está atrás (luz); a névoa é pintada por cima.
        public static bool Lit(int kind) => kind != 0;

        public static Texture2D Texture(int kind) => kind == 2 ? RuneArt.SparkTexture() : RuneArt.SmokeTexture();
    }

    /// Quebra no jogo: clarão, pedaços da própria arte, lascas e a fumaça solta de uma vez.
    public static class RuneBurst
    {
        sealed class Shard { public Transform at; public Mesh mesh; public Color32[] colors; public Vector2 speed; public float spin, age; }

        public static void Play(FieldBoard field, SpriteRenderer source, float unit)
        {
            if (field == null || source == null || source.sprite == null || unit <= 0f) return;
            var layer = source.gameObject.layer;
            var centre = source.bounds.center;
            Shards(field, source, unit);
            BlockerBits.Crumbs(field, centre, unit, 0.32f, 14, 1.1f, layer, RuneArt.Wood, false);
            BreakAccent.Play(field, centre, unit, layer, RuneArt.Wood);
            var bits = new List<BlockerBits.Bit>();
            var flash = BlockerBits.New(field, RuneArt.SmokeSprite, Color.Lerp(RuneArt.Glow, Color.white, 0.5f), centre + Vector3.back * 0.08f, layer, 5);
            flash.life = 0.22f; flash.size = 1.1f; flash.grow = 0.5f;
            bits.Add(flash);
            for (var i = 0; i < 12; i++)
            {
                var puff = BlockerBits.New(field, RuneArt.SmokeSprite, RuneSmoke.Tint(0, 0.7f), centre + (Vector3)(Random.insideUnitCircle * (0.3f * unit)), layer, 3);
                puff.speed = Random.insideUnitCircle * 1.6f + new Vector2(0f, 0.5f); puff.gravity = 1.1f;
                puff.life = Random.Range(0.5f, 0.9f); puff.size = Random.Range(0.25f, 0.45f); puff.grow = Random.Range(0.4f, 0.8f);
                puff.turn = Random.Range(0f, 360f); puff.spin = Random.Range(-90f, 90f);
                bits.Add(puff);
            }
            BlockerBits.Fly(field, bits, unit);
        }

        static void Shards(FieldBoard field, SpriteRenderer source, float unit)
        {
            var art = source.sprite;
            var material = new Material(source.sharedMaterial) { mainTexture = art.texture };
            var rect = art.textureRect; var own = source.transform.lossyScale;
            var shards = new List<Shard>();
            for (var i = 0; i < RuneArt.Pieces.Length; i++)
            {
                var outline = RuneArt.Pieces[i]; var middle = RuneArt.Centre(i);
                var holder = new GameObject("Pedaço da runa") { layer = source.gameObject.layer };
                holder.transform.SetParent(field.transform, true);
                holder.transform.position = source.transform.TransformPoint(Local(art, middle)) + Vector3.back * 0.05f;
                holder.transform.localScale = Vector3.one;
                var parent = holder.transform.lossyScale;
                holder.transform.localScale = new Vector3(own.x / Mathf.Max(0.0001f, parent.x), own.y / Mathf.Max(0.0001f, parent.y), 1f);
                var vertices = new Vector3[outline.Length + 1]; var uv = new Vector2[vertices.Length]; var colors = new Color32[vertices.Length];
                var triangles = new int[outline.Length * 3];
                for (var v = 0; v < vertices.Length; v++)
                {
                    var point = v == 0 ? middle : outline[v - 1];
                    vertices[v] = Local(art, point) - Local(art, middle);
                    uv[v] = new Vector2((rect.x + point.x * rect.width) / art.texture.width, (rect.y + point.y * rect.height) / art.texture.height);
                    colors[v] = new Color32(255, 255, 255, 255);
                }
                for (var edge = 0; edge < outline.Length; edge++)
                {
                    triangles[edge * 3] = 0; triangles[edge * 3 + 1] = edge + 1; triangles[edge * 3 + 2] = (edge + 1) % outline.Length + 1;
                }
                var mesh = new Mesh { name = "Pedaço", vertices = vertices, uv = uv, triangles = triangles, colors32 = colors };
                mesh.RecalculateBounds();
                holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = holder.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = material;
                drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + 2;
                RuneArt.Throw(i, out var speed, out var spin, out var delay);
                shards.Add(new Shard { at = holder.transform, mesh = mesh, colors = colors, speed = speed, spin = spin, age = -delay });
            }
            field.StartCoroutine(Fly(shards, material, unit));
        }

        static Vector3 Local(Sprite sprite, Vector2 point) => new Vector3(
            (point.x * sprite.rect.width - sprite.pivot.x) / sprite.pixelsPerUnit,
            (point.y * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit);

        static IEnumerator Fly(List<Shard> shards, Material material, float unit)
        {
            var alive = shards.Count;
            while (alive > 0)
            {
                var dt = Time.deltaTime; alive = 0;
                foreach (var shard in shards)
                {
                    if (shard.at == null) continue;
                    shard.age += dt;
                    if (shard.age < 0f) { alive++; continue; }
                    if (shard.age >= RuneArt.ShardLife) { Object.Destroy(shard.mesh); Object.Destroy(shard.at.gameObject); shard.at = null; continue; }
                    alive++;
                    shard.speed.y -= RuneArt.Gravity * dt;
                    shard.at.position += (Vector3)(shard.speed * (dt * unit));
                    shard.at.Rotate(0f, 0f, shard.spin * dt);
                    var alpha = (byte)(255f * (1f - Mathf.Clamp01((shard.age / RuneArt.ShardLife - 0.65f) / 0.35f)));
                    for (var v = 0; v < shard.colors.Length; v++) shard.colors[v].a = alpha;
                    shard.mesh.colors32 = shard.colors;
                }
                yield return null;
            }
            if (material != null) Object.Destroy(material);
        }
    }
}
