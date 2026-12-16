// Raios de energia da vitrine de power-up (UIPowerUpShowcase): descargas finas e quebradas (deslocamento de ponto médio),
// com miolo fino quase branco e luz suave em volta, no mesmo espírito dos raios do Rompe Tormenta. Num Graphic de UI.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Effects
{
    /// Raios desenhados como faixas de borda suave (alfa 0 nas bordas) num Graphic, com o material aditivo da tela.
    public sealed class UIPowerUpArcs : MaskableGraphic
    {
        public Color core = Color.white, glow = Color.white;
        public UIPowerUpShowcase.Kind shape;
        /// Line cleaner deitado (o corpo é mais largo que alto).
        public bool across = true;

        struct Bolt { public float u; public int seed, jitter; }
        readonly List<Bolt> live = new List<Bolt>();
        readonly List<Vector2> pts = new List<Vector2>(), fork = new List<Vector2>();
        float strength;

        static float Hash(int a, int b)
        {
            unchecked
            {
                var x = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ 0x9E3779B9u;
                x ^= x >> 13; x *= 0x5bd1e995u; x ^= x >> 15;
                return (x & 0xFFFFFF) / 16777216f;
            }
        }

        /// Contorno aproximado de cada power-up (elipse em fração do retângulo do ícone).
        Vector2 Body
        {
            get
            {
                switch (shape)
                {
                    case UIPowerUpShowcase.Kind.Rocket: return new Vector2(0.24f, 0.34f);
                    case UIPowerUpShowcase.Kind.Line: return across ? new Vector2(0.40f, 0.20f) : new Vector2(0.20f, 0.40f);
                    case UIPowerUpShowcase.Kind.Bomb: return new Vector2(0.30f, 0.32f);
                    default: return new Vector2(0.37f, 0.37f);
                }
            }
        }

        public void Step(float t, float appear)
        {
            strength = appear;
            // cada vaga acende por pouco tempo e às vezes falha (como os raios do machado); tudo determinístico no tempo
            live.Clear();
            var jitter = Mathf.FloorToInt(t / Mathf.Max(0.01f, UIPowerUpShowcase.ArcFlicker));
            for (var slot = 0; slot < UIPowerUpShowcase.Arcs; slot++)
            {
                var period = UIPowerUpShowcase.ArcLife.y + 0.06f + 0.1f * Hash(slot, 1);
                var phase = t / period + Hash(slot, 2);
                var cycle = Mathf.FloorToInt(phase);
                var seed = slot * 1009 + cycle;
                if (Hash(seed, 9) > UIPowerUpShowcase.ArcChance) continue;
                var life = Mathf.Lerp(UIPowerUpShowcase.ArcLife.x, UIPowerUpShowcase.ArcLife.y, Hash(seed, 3));
                var age = (phase - cycle) * period;
                if (age > life) continue;
                live.Add(new Bolt { u = age / life, seed = seed, jitter = jitter });
            }
            SetVerticesDirty();
        }

        void Crack(List<Vector2> list, Vector2 a, Vector2 b, int depth, float rough, int seed, ref int salt)
        {
            if (depth == 0) { list.Add(b); return; }
            var mid = (a + b) * 0.5f;
            var d = b - a;
            var n = new Vector2(-d.y, d.x);
            mid += n * ((Hash(seed, salt++) - 0.5f) * rough);
            Crack(list, a, mid, depth - 1, rough * 0.55f, seed, ref salt);
            Crack(list, mid, b, depth - 1, rough * 0.55f, seed, ref salt);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (strength <= 0f || live.Count == 0) return;
            var r = rectTransform.rect;
            var side = Mathf.Min(r.width, r.height);
            var body = Body;
            var px = side / 520f;
            foreach (var bolt in live)
            {
                var a0 = Hash(bolt.seed, 4) * Mathf.PI * 2f;
                var a1 = a0 + Mathf.Lerp(0.7f, 1.9f, Hash(bolt.seed, 5)) * (Hash(bolt.seed, 6) < 0.5f ? 1f : -1f);
                // pontos de apoio pela borda do corpo (o raio corre rente a ele), ligados por trechos quebrados
                const int anchors = 4;
                pts.Clear();
                var salt = bolt.jitter * 131;
                Vector2 Rim(float a, float push) => new Vector2(Mathf.Cos(a) * body.x, Mathf.Sin(a) * body.y) * push;
                var prev = Rim(a0, 0.96f);
                pts.Add(prev);
                for (var k = 1; k <= anchors; k++)
                {
                    var s = k / (float)anchors;
                    var push = k == anchors ? 0.96f : 1.0f + 0.08f * Mathf.Sin(Mathf.PI * s) + 0.05f * (Hash(bolt.seed * 7 + k, bolt.jitter) - 0.5f);
                    var next = Rim(Mathf.Lerp(a0, a1, s), push);
                    Crack(pts, prev, next, 3, UIPowerUpShowcase.ArcJitter * 3.2f, bolt.seed, ref salt);
                    prev = next;
                }
                // pisca: acende forte, treme, apaga
                var u = bolt.u;
                var flash = Mathf.Clamp01(u / 0.12f) * (1f - Mathf.Clamp01((u - 0.55f) / 0.45f));
                flash *= 0.7f + 0.3f * Hash(bolt.seed, bolt.jitter + 77);
                var fade = flash * strength;
                Draw(vh, pts, r, px, fade, 1f);

                // galho curto saindo do meio
                if (Hash(bolt.seed, 11) < 0.6f && pts.Count > 6)
                {
                    var from = pts[Mathf.Clamp(Mathf.RoundToInt(pts.Count * Mathf.Lerp(0.25f, 0.75f, Hash(bolt.seed, 12))), 1, pts.Count - 2)];
                    var outward = new Vector2(from.x / Mathf.Max(0.01f, body.x * body.x), from.y / Mathf.Max(0.01f, body.y * body.y)).normalized;
                    var ang = (Hash(bolt.seed, 13) - 0.5f) * 1.6f;
                    var dir = new Vector2(outward.x * Mathf.Cos(ang) - outward.y * Mathf.Sin(ang), outward.x * Mathf.Sin(ang) + outward.y * Mathf.Cos(ang));
                    var to = from + dir * Mathf.Lerp(0.06f, 0.14f, Hash(bolt.seed, 14));
                    fork.Clear(); fork.Add(from);
                    Crack(fork, from, to, 3, UIPowerUpShowcase.ArcJitter * 1.6f, bolt.seed + 5, ref salt);
                    Draw(vh, fork, r, px, fade * 0.75f, 0.6f);
                }
            }
        }

        void Draw(VertexHelper vh, List<Vector2> line, Rect r, float px, float fade, float thick)
        {
            Strip(vh, line, r, px * UIPowerUpShowcase.ArcHaze * thick, glow, 0.22f * fade);
            Strip(vh, line, r, px * UIPowerUpShowcase.ArcGlow * thick, glow, 0.75f * fade);
            Strip(vh, line, r, px * UIPowerUpShowcase.ArcCore * thick, core, 1f * fade);
        }

        /// Faixa contínua com três vias (borda, centro, borda): alfa só no centro, então a luz sai macia dos lados.
        void Strip(VertexHelper vh, List<Vector2> line, Rect r, float width, Color color, float alpha)
        {
            if (line.Count < 2 || alpha <= 0.002f) return;
            var lit = color; lit.a = Mathf.Clamp01(alpha);
            var dark = color; dark.a = 0f;
            var start = vh.currentVertCount;
            for (var i = 0; i < line.Count; i++)
            {
                var p = new Vector2(r.center.x + line[i].x * r.width, r.center.y + line[i].y * r.height);
                var a = line[Mathf.Max(0, i - 1)]; var b = line[Mathf.Min(line.Count - 1, i + 1)];
                var d = new Vector2((b.x - a.x) * r.width, (b.y - a.y) * r.height).normalized;
                var nrm = new Vector2(-d.y, d.x);
                // pontas afinam
                var s = i / (float)(line.Count - 1);
                var taper = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Mathf.Min(s, 1f - s) * 6f));
                var w = nrm * width * 0.5f * taper;
                vh.AddVert(p - w, dark, new Vector2(0, 0));
                vh.AddVert(p, lit, new Vector2(0.5f, 0.5f));
                vh.AddVert(p + w, dark, new Vector2(1, 1));
                if (i == 0) continue;
                var v = start + i * 3; var u = v - 3;
                vh.AddTriangle(u, u + 1, v + 1); vh.AddTriangle(u, v + 1, v);
                vh.AddTriangle(u + 1, u + 2, v + 2); vh.AddTriangle(u + 1, v + 2, v + 1);
            }
        }
    }
}
