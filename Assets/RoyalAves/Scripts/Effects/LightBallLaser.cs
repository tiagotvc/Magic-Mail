// Light ball (orbe cósmico) no uso, no padrão de mercado (~3 s no total):
//  1. carga: a bola gira pelos quadros 3D (eixo vertical, com motion blur), acelerando, fica cada vez mais branca
//     (energizando) e dá quicadas leves;
//  2. raios roxos, um de cada vez, da bola até cada peça escolhida: traçado serrilhado que salta a cada poucos
//     milissegundos, com galhos, miolo branco fino e luz roxa em volta; a peça acertada fica acesa;
//  3. depois do último, a pausa (Gather): os raios acabam de sumir, as peças continuam acesas e a luz da bola se
//     recolhe; aí vem o clarão branco (LightBallBurst) e todas as peças explodem juntas (quem destrói é o ItemMulticolor).
// O ritmo é fixo: um raio a cada "Interval" segundos, então mais peças = uso mais longo.
// Os raios de Tesla na bola (CosmicOrbLightning) continuam; não há estrelinhas, fitas nem anéis.
// Roda no jogo (LateUpdate) e na janela de preview (ManualStep). Só visual: não decide nada do jogo.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    [AddComponentMenu("Royal Aves/Light Ball Laser")]
    public sealed class LightBallLaser : MonoBehaviour
    {
        /// Desligado = o uso antigo (Raios/Rajada do PowerUpVfxPlayer).
        public static bool Enabled = true;

        [Header("Ritmo")]
        /// Carga antes do primeiro laser (s).
        public static float Windup = 0.25f;
        /// Intervalo entre um laser e o próximo (s), igual para qualquer quantidade de peças.
        public static float Interval = 0.047f;
        /// Tempo do laser ir da bola até a peça (s).
        public static float Reach = 0.04f;
        /// Depois de chegar, o laser fica aceso "Stay" s e some em "Fade" s (a peça continua acesa até o estouro).
        public static float Stay = 0.12f, Fade = 0.14f;
        /// Pausa depois do último raio, antes da explosão (s): os raios somem e, nos últimos "GatherTail" s, a luz da
        /// bola se recolhe ("GatherShrink" = quanto a aura encolhe) e a bola fica branca.
        public static float Hold = 0.42f, GatherTail = 0.14f, GatherShrink = 0.55f;
        /// Estalos elétricos enquanto os raios saem: não é um por raio, é um ritmo fixo de dois intervalos alternados (s).
        public static Vector2 ZapGaps = new Vector2(0.15f, 0.105f);

        [Header("Raio")]
        /// Quanto o traçado foge da reta (fração da casa, para um raio de ~3 casas; raios longos fogem mais), de quanto em
        /// quanto tempo ele salta para um traçado novo (s) e quanto do traçado anterior sobra em cada salto (0 = muda tudo).
        public static float Jag = 0.32f, Flicker = 0.045f, Keep = 0.3f;
        /// Forma: o raio é feito de trechos retos com quinas vivas. "Rough" é o tamanho das quinas menores em relação às
        /// maiores (0.5 = poucas dobras largas, 0.8 = muitas quinas do mesmo tamanho) e "Fine" o tremido dentro de cada trecho.
        public static float Rough = 0.72f, Fine = 0.1f;
        /// Galhos que saem do raio: quantos, comprimento (casas, mínimo e máximo) e abertura (graus, mínimo e máximo).
        public static int Forks = 2;
        public static Vector2 ForkLength = new Vector2(0.6f, 1.4f), ForkAngle = new Vector2(22f, 52f);

        /// Giro: voltas por segundo no começo e no máximo, e tempo para chegar no máximo.
        public static Vector2 Turns = new Vector2(3f, 11f);
        public static float SpinUp = 0.35f;
        /// Branco por cima da bola: máximo e tempo para chegar nele.
        public static float WhiteMax = 0.55f, WhiteRise = 1.1f;
        /// Quicadas: altura (fração da casa), por segundo, e quanto achata ao tocar o chão. Altura 0 = a bola fica no
        /// lugar, só girando e brilhando.
        public static float HopHeight = 0f, HopHz = 4f, Squash = 0.12f;
        /// Deformação da energia no giro máximo (como um disco): quanto alarga e quanto baixa.
        public static float Widen = 0.45f, Flatten = 0.33f;
        /// Brilho de energia atrás da bola no máximo (fração da casa).
        public static float AuraSize = 1.9f;
        /// Quanto a peça tocada pelo laser acende (branco por cima da arte).
        public static float LitAlpha = 0.38f;

        /// Raio fino em três camadas: halo roxo largo e esfumado (some aos poucos para fora, sem borda), fio roxo vivo e
        /// miolo quase branco, que é o que mais aparece. O tabuleiro é azul-claro: ali luz somada desbota para o branco,
        /// então halo e fio são por transparência e só o miolo soma luz.
        /// Largura do fio em fração da casa (o halo passa disso).
        public static Color Outer = new Color(0.6f, 0.22f, 1f), Mid = new Color(0.67f, 0.27f, 1f), Core = new Color(1f, 0.94f, 1f);
        public static Color Glow = new Color(0.62f, 0.2f, 1f);
        public static float Width = 0.15f;
        /// Largura de cada camada em relação ao fio: halo, fio e miolo.
        public static float HaloWide = 3.6f, BodyWide = 0.85f, CoreWide = 0.5f;
        /// Força de cada camada.
        public static float OuterAlpha = 0.4f, MidAlpha = 0.92f, CoreAlpha = 1f;
        /// Brilho no ponto onde o laser toca a peça e na saída da bola (fração da casa).
        public static float ImpactSize = 0.5f, MuzzleSize = 0.9f;
        /// Clarão na peça no instante em que o laser chega (fração da casa).
        public static float FlareSize = 1.15f;
        /// Estrela de luz (quatro pontas) que estoura na peça quando o laser acerta, e a cabeça de luz que corre até ela.
        public static float StarSize = 1.5f, HeadSize = 0.6f;

        /// Sons (Resources/Audio/LightBall, gerados por Tools/audio/gen_light_ball_sfx.py): a ignição no toque, os
        /// estalos elétricos em ritmo fixo enquanto os raios saem (cinco variações, para não soar repetido; ver ZapTime)
        /// e o estouro. Na pausa antes do estouro não toca nada.
        public const int LaserClips = 5;
        public static AudioClip ChargeClip => Clip(0, "charge");
        public static AudioClip LaserClip(int index) => Clip(1 + ((index % LaserClips) + LaserClips) % LaserClips, "laser-" + (1 + ((index % LaserClips) + LaserClips) % LaserClips));
        public static AudioClip BurstClip => Clip(1 + LaserClips, "burst");
        static readonly AudioClip[] clips = new AudioClip[2 + LaserClips];
        static AudioClip Clip(int slot, string name)
        {
            if (clips[slot] == null) clips[slot] = Resources.Load<AudioClip>("Audio/LightBall/" + name);
            return clips[slot];
        }

        public static bool Wants(SpriteRenderer view) =>
            Enabled && view != null && CosmicOrb.Uses(view) && LightGlobe.SpinFrames(view.sprite) != null;

        /// Intervalo entre um laser e o próximo para "count" peças (fixo: não depende da quantidade).
        public static float StepFor(int count) => count <= 0 ? 0f : Interval;

        /// Instante do estalo número "index" (0 = junto com o primeiro raio), em segundos depois do primeiro raio.
        public static float ZapTime(int index) => (index / 2) * (ZapGaps.x + ZapGaps.y) + (index % 2 == 1 ? ZapGaps.x : 0f);

        sealed class Beam
        {
            public Transform target;
            public Vector3 end;
            public float born;
            public Strip outer, mid, core;
            public SpriteRenderer impact, lit, star, head;
            public SpriteRenderer piece;
            // traçado do raio: desvio de lado em cada ponto (0 nas pontas), sorteado de novo a cada salto
            public readonly float[] jag = new float[MainSegments + 1];
            public float rollAt = -1f, flick = 1f;
            public Fork[] forks;
        }

        sealed class Fork
        {
            public Strip strip;
            public float at, angle, length;      // onde nasce no raio (0..1), abertura (graus, com sinal) e comprimento (casas)
            public readonly float[] jag = new float[ForkSegments + 1];
        }

        // potências de 2 (o sorteio do traçado divide o trecho ao meio a cada passo); "Kink" = pontos por trecho reto
        const int MainSegments = 32, ForkSegments = 8, MainKink = 4, ForkKink = 2;
        static readonly float[] rollScratch = new float[MainSegments + 1];
        readonly Vector3[] mainPoints = new Vector3[MainSegments + 1], forkPoints = new Vector3[ForkSegments + 1];
        float gatherAt = -1f;

        // Traçado de raio: deslocamento do ponto médio com as pontas presas em zero, até sobrar uma quina a cada "kink"
        // pontos; entre duas quinas o trecho é reto, com um tremido leve. "keep" mistura com o traçado anterior.
        static void Roll(float[] a, float keep, int kink)
        {
            var n = a.Length - 1;
            var tmp = rollScratch;
            tmp[0] = 0f; tmp[n] = 0f;
            var amp = 1f;
            for (var step = n; step > kink; step >>= 1, amp *= Rough)
            {
                var h = step >> 1;
                for (var i = h; i < n; i += step) tmp[i] = 0.5f * (tmp[i - h] + tmp[i + h]) + UnityEngine.Random.Range(-amp, amp);
            }
            for (var i = 0; i < n; i += kink)
                for (var k = 1; k < kink; k++)
                    tmp[i + k] = Mathf.Lerp(tmp[i], tmp[i + kink], k / (float)kink) + UnityEngine.Random.Range(-Fine, Fine);
            for (var i = 0; i <= n; i++) a[i] = Mathf.Lerp(tmp[i], a[i], keep);
        }

        SpriteRenderer view, white, muzzle;
        Sprite[] frames;
        Sprite rest;
        Vector3 restScale, restPosition;
        Quaternion restRotation;
        int restOrder;
        float cell, age, phase;
        bool manual, running;
        Transform root;
        readonly List<Beam> beams = new List<Beam>();
        Func<Sprite, Material> previewMaterial;

        // Faixa de luz (malha com cor por vértice, somada): o mesmo desenho das fitas da coluna do cajado.
        sealed class Strip
        {
            readonly int Segments;
            readonly GameObject go;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            readonly Vector3[] v;
            readonly Color[] col;

            public Strip(Transform parent, string name, int order, int layer, Material material = null, int segments = MainSegments)
            {
                Segments = segments;
                v = new Vector3[2 * (Segments + 1)];
                col = new Color[2 * (Segments + 1)];
                go = new GameObject(name) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(parent, false);
                mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                var uv = new Vector2[v.Length];
                var tri = new int[Segments * 6];
                for (var k = 0; k <= Segments; k++) { uv[2 * k] = new Vector2(k / (float)Segments, 0f); uv[2 * k + 1] = new Vector2(k / (float)Segments, 1f); }
                for (var k = 0; k < Segments; k++)
                {
                    var i = 2 * k;
                    tri[6 * k] = i; tri[6 * k + 1] = i + 2; tri[6 * k + 2] = i + 1;
                    tri[6 * k + 3] = i + 1; tri[6 * k + 4] = i + 2; tri[6 * k + 5] = i + 3;
                }
                mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material != null ? material : beamMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sortingLayerID = layer;
                renderer.sortingOrder = order;
                renderer.enabled = false;
            }

            /// Faixa pelos pontos "pts" (um por segmento + 1, no mundo): "half(q)" é a meia largura e "tint(q)" a cor
            /// (q: 0 no começo, 1 no fim). A largura acompanha cada dobra do traçado.
            public void Draw(Vector3[] pts, float z, Func<float, float> half, Func<float, Color> tint)
            {
                var whole = pts[Segments] - pts[0]; whole.z = 0f;
                if (whole.sqrMagnitude < 1e-6f) { renderer.enabled = false; return; }
                var t = go.transform;
                for (var k = 0; k <= Segments; k++)
                {
                    var q = k / (float)Segments;
                    var along = pts[Mathf.Min(Segments, k + 1)] - pts[Mathf.Max(0, k - 1)]; along.z = 0f;
                    if (along.sqrMagnitude < 1e-12f) along = whole;
                    var side = new Vector3(-along.y, along.x, 0f).normalized;
                    var p = pts[k]; p.z = z;
                    var w = half(q);
                    v[2 * k] = t.InverseTransformPoint(p + side * w);
                    v[2 * k + 1] = t.InverseTransformPoint(p - side * w);
                    var c = tint(q); col[2 * k] = c; col[2 * k + 1] = c;
                }
                mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
                renderer.enabled = true;
            }

            public void Hide() { renderer.enabled = false; }

            public void Kill()
            {
                if (Application.isPlaying) { UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(mesh); }
                else { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(mesh); }
            }
        }

        static Material beamMaterial, haloMaterial, whiteMaterial, dotMaterial, coreMaterial, starMaterial, glowAddMaterial;
        static Sprite starSprite;
        static Texture2D profile, haloProfile;
        static Sprite dot;
        const int LaserOrder = 400;

        /// Começa a carga na bola. "cell" = lado de uma casa em unidades do mundo.
        public static LightBallLaser Begin(SpriteRenderer view, float cell, bool manual = false, Func<Sprite, Material> materialFor = null)
        {
            if (view == null) return null;
            var cast = view.GetComponent<LightBallLaser>();
            if (cast == null) cast = view.gameObject.AddComponent<LightBallLaser>();
            cast.Launch(view, cell, manual, materialFor);
            return cast;
        }

        public bool Running => running;

        void Launch(SpriteRenderer target, float side, bool byHand, Func<Sprite, Material> materialFor)
        {
            if (running) Finish();
            view = target; cell = Mathf.Max(0.01f, side); manual = byHand; previewMaterial = materialFor;
            frames = LightGlobe.SpinFrames(view.sprite);
            rest = view.sprite;
            restScale = view.transform.localScale;
            restPosition = view.transform.localPosition;
            restRotation = view.transform.localRotation;
            restOrder = view.sortingOrder;
            age = 0f; phase = 0f; running = true; gatherAt = -1f;
            MakeShared();
            if (root == null)
            {
                var go = new GameObject("Light ball lasers") { hideFlags = HideFlags.DontSave };
                // irmão da bola (no preview precisa estar na cena da janela); pontos em coordenadas do mundo
                go.transform.SetParent(view.transform.parent != null ? view.transform.parent : view.transform, false);
                root = go.transform;
            }
            view.sortingOrder = LaserOrder + 3;      // a bola fica por cima dos lasers que saem dela
            white = MakeSprite("Branco", LaserOrder + 4, whiteMaterial, view.transform);
            white.transform.localPosition = new Vector3(0f, 0f, -0.001f);
            muzzle = MakeSprite("Saída", LaserOrder + 2, dotMaterial, root);
            muzzle.sprite = dot;
            Step(0f);
        }

        /// Pausa antes do estouro: os raios acabam de sumir e, no fim, a luz da bola se recolhe e ela fica branca.
        /// Chamar depois do último Fire, "Hold" segundos antes do estouro.
        public void Gather() { if (running && gatherAt < 0f) gatherAt = age; }

        /// Dispara um raio até a peça (o raio some logo; a peça fica acesa até Finish).
        public void Fire(Transform target)
        {
            if (!running || target == null) return;
            var beam = new Beam { target = target, end = target.position, born = age };
            beam.outer = new Strip(root, "Raio (halo)", LaserOrder, view.sortingLayerID, haloMaterial);
            beam.mid = new Strip(root, "Raio (corpo)", LaserOrder + 1, view.sortingLayerID);
            beam.core = new Strip(root, "Raio (miolo)", LaserOrder + 1, view.sortingLayerID, coreMaterial);
            beam.forks = new Fork[Mathf.Clamp(Forks, 0, 4)];
            for (var i = 0; i < beam.forks.Length; i++)
                beam.forks[i] = new Fork { strip = new Strip(root, "Raio (galho)", LaserOrder + 1, view.sortingLayerID, null, ForkSegments) };
            beam.impact = MakeSprite("Toque", LaserOrder + 2, dotMaterial, root);
            beam.impact.sprite = dot;
            beam.star = MakeSprite("Estrela do acerto", LaserOrder + 3, starMaterial, root);
            beam.star.sprite = starSprite;
            beam.head = MakeSprite("Cabeça do laser", LaserOrder + 3, glowAddMaterial, root);
            beam.head.sprite = dot;
            // a peça tocada acende (cópia branca da arte dela por cima, pulsando)
            SpriteRenderer top = null;
            foreach (var sr in target.GetComponentsInChildren<SpriteRenderer>())
                if (sr.enabled && sr.sprite != null && (top == null || sr.sortingOrder > top.sortingOrder)) top = sr;
            if (top != null)
            {
                beam.piece = top;
                beam.lit = MakeSprite("Peça acesa", top.sortingOrder + 1, whiteMaterial, top.transform);
                beam.lit.transform.localPosition = new Vector3(0f, 0f, -0.001f);
            }
            beams.Add(beam);
            Step(0f);
        }

        /// Apaga os lasers e devolve a bola à pose parada (antes da explosão).
        public void Finish()
        {
            running = false;
            foreach (var beam in beams)
            {
                beam.outer.Kill(); beam.mid.Kill(); beam.core.Kill(); Kill(beam.impact); Kill(beam.lit); Kill(beam.star); Kill(beam.head);
                if (beam.forks != null) foreach (var fork in beam.forks) fork.strip.Kill();
            }
            beams.Clear();
            Kill(white); white = null;
            Kill(muzzle); muzzle = null;
            if (view != null)
            {
                if (rest != null) view.sprite = rest;
                view.transform.localScale = restScale;
                view.transform.localPosition = restPosition;
                view.transform.localRotation = restRotation;
                view.sortingOrder = restOrder;
                if (previewMaterial != null) view.sharedMaterial = previewMaterial(view.sprite);
            }
        }

        void OnDisable() { if (running) Finish(); }

        void OnDestroy()
        {
            if (running) Finish();
            if (root != null) Kill(root.gameObject);
        }

        void LateUpdate() { if (!manual && running) Step(Time.deltaTime); }

        public void ManualStep(float dt) { if (manual && running) Step(dt); }

        void Step(float dt)
        {
            if (view == null) { running = false; return; }
            age += dt;
            // giro pelos quadros 3D, acelerando
            var k = Mathf.Clamp01(age / Mathf.Max(0.05f, SpinUp));
            var turns = Mathf.Lerp(Turns.x, Turns.y, k * k * (3f - 2f * k));
            phase += dt * turns;
            if (frames != null && frames.Length > 0)
            {
                view.sprite = frames[Mathf.FloorToInt(phase * frames.Length) % frames.Length];
                if (previewMaterial != null) view.sharedMaterial = previewMaterial(view.sprite);
            }
            view.transform.localRotation = restRotation;      // nunca gira no plano

            // quicadas leves: sobe e desce, achata um pouco no chão
            var hop = Mathf.Abs(Mathf.Sin(age * Mathf.PI * HopHz));
            var settle = Mathf.SmoothStep(0f, 1f, age / 0.25f);
            var parentY = view.transform.parent != null ? Mathf.Abs(view.transform.parent.lossyScale.y) : 1f;
            view.transform.localPosition = restPosition + Vector3.up * (HopHeight * cell * hop * settle / Mathf.Max(0.001f, parentY));
            var ground = HopHeight > 0f ? Mathf.Pow(1f - hop, 6f) * settle : 0f;
            // cheia de energia: quanto mais rápido gira, mais vira um disco (larga e baixa), tremendo um pouco
            var energy = k * k * (3f - 2f * k);
            var tremble = 1f + 0.03f * energy * Mathf.Sin(age * 41f);
            view.transform.localScale = Vector3.Scale(restScale, new Vector3((1f + Widen * energy + Squash * ground) * tremble,
                (1f - Flatten * energy - Squash * ground) / tremble, 1f));

            // energizando: a bola vai ficando branca, com um tremor de luz
            // pausa antes do estouro: "gather" vai de 0 a 1 nos últimos GatherTail segundos dela (a luz se recolhe)
            var gather = gatherAt >= 0f ? Mathf.SmoothStep(0f, 1f, (age - gatherAt - (Hold - GatherTail)) / Mathf.Max(0.01f, GatherTail)) : 0f;
            var w = WhiteMax * Mathf.SmoothStep(0f, 1f, age / Mathf.Max(0.05f, WhiteRise)) * (0.9f + 0.1f * Mathf.Sin(age * 47f));
            w = Mathf.Lerp(w, 1f, gather);
            if (white != null)
            {
                white.sprite = view.sprite;
                white.sharedMaterial = WhiteFor(view.sprite != null ? view.sprite.texture : null);
                white.enabled = view.enabled && w > 0.01f;
                white.color = new Color(1f, 1f, 1f, Mathf.Clamp01(w));
                white.sortingLayerID = view.sortingLayerID;
            }

            var origin = view.transform.position;
            foreach (var beam in beams)
            {
                if (beam.target != null && beam.target.gameObject.activeInHierarchy) beam.end = beam.target.position;
                var t = age - beam.born;
                var reach = Mathf.Clamp01(t / Mathf.Max(0.01f, Reach));
                var tip = Vector3.Lerp(origin, beam.end, 1f - (1f - reach) * (1f - reach));
                // clarão quando acaba de chegar; logo antes do estouro a peça clareia de novo
                var hit = reach >= 1f ? Mathf.Exp(-(t - Reach) * 9f) : 0f;
                if (reach >= 1f) hit = Mathf.Max(hit, 0.6f * gather);
                // vida do raio: acende, fica um instante e some (a peça continua acesa)
                var life = 1f - Mathf.Clamp01((t - Reach - Stay) / Mathf.Max(0.01f, Fade));
                var shimmer = 0.88f + 0.12f * Mathf.Sin(age * 61f + beam.born * 13f);
                // o traçado salta para outro a cada poucos milissegundos, piscando de força
                if (age >= beam.rollAt)
                {
                    Roll(beam.jag, beam.rollAt < 0f ? 0f : Keep, MainKink);
                    beam.flick = UnityEngine.Random.Range(0.7f, 1f);
                    foreach (var fork in beam.forks)
                    {
                        Roll(fork.jag, 0f, ForkKink);
                        fork.at = UnityEngine.Random.Range(0.18f, 0.85f);
                        fork.angle = UnityEngine.Random.Range(ForkAngle.x, ForkAngle.y) * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
                        fork.length = UnityEngine.Random.Range(ForkLength.x, ForkLength.y);
                    }
                    beam.rollAt = age + Flicker * UnityEngine.Random.Range(0.7f, 1.3f);
                }
                // abre num estalo ao chegar
                var open = 0.45f + 0.55f * Mathf.Clamp01(t / 0.12f);
                var half = 0.5f * Width * cell * open * (1f + 0.35f * hit);
                var along = tip - origin; along.z = 0f;
                var length = Mathf.Max(0.001f, along.magnitude);
                var aside = new Vector3(-along.y, along.x, 0f) / length;
                var pulse = Mathf.Sin(age * Mathf.PI * 2f * 9f + beam.born * 7f);
                var a = age; var c = cell;
                var glow = life * beam.flick;
                // raio longo foge mais da reta que raio curto
                var jagSize = Jag * cell * Mathf.Clamp(length / (3f * cell), 0.3f, 1.5f);
                for (var p = 0; p <= MainSegments; p++)
                    mainPoints[p] = origin + along * (p / (float)MainSegments) + aside * (beam.jag[p] * jagSize);
                // nasce fino na bola, engorda e fecha em ponta na peça
                Func<float, float> shape = q => Mathf.Min(1f, 0.3f + q * length / (0.35f * c)) * Mathf.Min(1f, 0.35f + (1f - q) * length / (0.35f * c));
                var z = view.transform.position.z - 0.01f;
                beam.outer.Draw(mainPoints, z, q => half * HaloWide * shape(q) * (1f + 0.12f * Mathf.Sin(q * 18f - a * 22f)), q => A(Outer, OuterAlpha * glow));
                beam.mid.Draw(mainPoints, z, q => half * BodyWide * shape(q) * (1f + 0.1f * Mathf.Sin(q * 26f - a * 34f)),
                    q => A(Color.Lerp(Mid, Core, 0.12f + 0.12f * Mathf.Sin(q * 9f - a * 12f)), MidAlpha * glow));
                beam.core.Draw(mainPoints, z, q => half * CoreWide * shape(q) * (0.85f + 0.3f * pulse), q => A(Core, CoreAlpha * glow));
                // galhos: saem de um ponto do raio, abrem para um lado e afinam até sumir
                var forkTint = Color.Lerp(Mid, Core, 0.35f);
                foreach (var fork in beam.forks)
                {
                    var from = Mathf.Clamp(Mathf.RoundToInt(fork.at * MainSegments), 1, MainSegments - 1);
                    var start = mainPoints[from];
                    var forkLength = Mathf.Min(fork.length * cell, 0.45f * length);
                    var dir = Quaternion.Euler(0f, 0f, fork.angle) * (along / length);
                    var forkSide = new Vector3(-dir.y, dir.x, 0f);
                    for (var p = 0; p <= ForkSegments; p++)
                        forkPoints[p] = start + dir * (forkLength * p / ForkSegments) + forkSide * (fork.jag[p] * Jag * cell * 0.45f);
                    var body = half * 0.6f * shape(fork.at);
                    fork.strip.Draw(forkPoints, z, q => body * Mathf.Pow(1f - q, 0.7f), q => A(forkTint, MidAlpha * glow * (1f - 0.5f * q)));
                }
                if (life <= 0f)
                {
                    beam.outer.Hide(); beam.mid.Hide(); beam.core.Hide();
                    foreach (var fork in beam.forks) fork.strip.Hide();
                }
                // clarão branco quando chega, que baixa para um brilho pequeno enquanto a peça espera o estouro
                var impact = reach >= 1f ? cell * Mathf.Lerp(ImpactSize, FlareSize, hit) * shimmer : 0f;
                Place(beam.impact, beam.end, impact, Color.Lerp(new Color(1f, 0.8f, 1f), Color.white, hit), reach >= 1f ? 0.45f + 0.55f * hit : 0f);
                // cabeça de luz correndo até a peça e estrela de quatro pontas no acerto, girando um pouco
                Place(beam.head, tip, HeadSize * cell, new Color(1f, 0.85f, 1f), reach < 1f ? 0.9f : 0f);
                var starT = reach >= 1f ? (t - Reach) / 0.22f : -1f;
                var starK = starT >= 0f && starT < 1f ? Mathf.Sin(Mathf.PI * Mathf.Pow(starT, 0.5f)) : 0f;
                Place(beam.star, beam.end, StarSize * cell * (0.5f + 0.5f * starK), new Color(1f, 0.8f, 1f), starK);
                if (beam.star != null && beam.star.enabled) beam.star.transform.rotation = Quaternion.Euler(0f, 0f, 20f + 40f * starT);
                if (beam.lit != null && beam.piece != null)
                {
                    beam.lit.sprite = beam.piece.sprite;
                    beam.lit.sharedMaterial = WhiteFor(beam.piece.sprite != null ? beam.piece.sprite.texture : null);
                    beam.lit.sortingLayerID = beam.piece.sortingLayerID;
                    beam.lit.color = new Color(1f, 1f, 1f, reach >= 1f ? LitAlpha * (0.8f + 0.2f * shimmer) + 0.35f * hit : 0f);
                    beam.lit.enabled = beam.piece.enabled && reach >= 1f;
                }
            }
            // aura de energia atrás da bola, crescendo com o giro; logo antes do estouro ela se recolhe para dentro da bola
            Place(muzzle, origin, Mathf.Lerp(MuzzleSize, AuraSize, energy) * (1f - GatherShrink * gather) * cell * (0.92f + 0.08f * Mathf.Sin(age * 53f)),
                Color.Lerp(new Color(1f, 0.75f, 1f), Color.white, Mathf.Max(0.4f + 0.4f * energy, gather)), Mathf.Clamp01(0.35f + 0.55f * energy + 0.3f * gather));
        }

        static Color A(Color c, float alpha) { c.a = alpha; return c; }

        void Place(SpriteRenderer sr, Vector3 at, float size, Color color, float alpha)
        {
            if (sr == null) return;
            sr.enabled = size > 0.001f && alpha > 0.001f;
            if (!sr.enabled) return;
            at.z = view.transform.position.z - 0.012f;
            sr.transform.position = at;
            var parent = sr.transform.parent != null ? sr.transform.parent.lossyScale : Vector3.one;
            var side = size / Mathf.Max(0.001f, dot.bounds.size.x);
            sr.transform.localScale = new Vector3(side / Mathf.Max(0.001f, Mathf.Abs(parent.x)), side / Mathf.Max(0.001f, Mathf.Abs(parent.y)), 1f);
            color.a = alpha;
            sr.color = color;
            sr.sortingLayerID = view.sortingLayerID;
        }

        SpriteRenderer MakeSprite(string name, int order, Material material, Transform parent)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = material;
            sr.sortingLayerID = view.sortingLayerID;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        // um material por textura: a janela de preview junta sprites do mesmo material e desenha com a textura do primeiro
        static readonly Dictionary<Texture, Material> whiteByTexture = new Dictionary<Texture, Material>();
        static Material WhiteFor(Texture texture)
        {
            if (texture == null) return whiteMaterial;
            if (whiteByTexture.TryGetValue(texture, out var m) && m != null) return m;
            m = new Material(whiteMaterial) { hideFlags = HideFlags.HideAndDontSave, mainTexture = texture };
            whiteByTexture[texture] = m;
            return m;
        }

        static void Kill(Component c) { if (c != null) Kill(c.gameObject); }
        static void Kill(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }

        static void MakeShared()
        {
            if (beamMaterial != null && haloMaterial != null && whiteMaterial != null && dotMaterial != null && coreMaterial != null && starMaterial != null) return;
            // halo, fio e galhos por transparência (não somam luz): em fundo claro o roxo continua roxo; só o miolo
            // usa o material de luz somada (coreMaterial)
            var arc = Shader.Find("RoyalAves/CosmicArcAlpha");
            if (arc == null) arc = Resources.Load<Shader>("Shaders/CosmicArcAlpha");
            if (arc == null) arc = Shader.Find("Sprites/Default");
            if (profile == null)
            {
                // perfil da largura: cheio no meio, caindo macio para as bordas
                const int n = 64;
                profile = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[n];
                for (var i = 0; i < n; i++) { var v = 1f - Mathf.Abs((i + 0.5f) / n * 2f - 1f); px[i] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(v), 1.6f)); }
                profile.SetPixels(px); profile.Apply();
            }
            beamMaterial = new Material(arc) { name = "Light ball laser", hideFlags = HideFlags.HideAndDontSave, mainTexture = profile };
            if (haloProfile == null)
            {
                // perfil do halo: bem mais macio que o do fio, para esfumar até sumir sem deixar borda
                const int n = 64;
                haloProfile = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[n];
                for (var i = 0; i < n; i++) { var v = 1f - Mathf.Abs((i + 0.5f) / n * 2f - 1f); px[i] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(v), 2.8f)); }
                haloProfile.SetPixels(px); haloProfile.Apply();
            }
            haloMaterial = new Material(arc) { name = "Light ball halo", hideFlags = HideFlags.HideAndDontSave, mainTexture = haloProfile };
            if (dot == null)
            {
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[s * s];
                for (var y = 0; y < s; y++)
                    for (var x = 0; x < s; x++)
                    {
                        var d = new Vector2(x + 0.5f - s * 0.5f, y + 0.5f - s * 0.5f).magnitude / (s * 0.5f);
                        px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f));
                    }
                tex.SetPixels(px); tex.Apply();
                dot = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
                dot.hideFlags = HideFlags.HideAndDontSave;
            }
            // miolo do laser somando luz (brilha mesmo em fundo claro; é fino, então não estoura o resto)
            var add = Shader.Find("RoyalAves/CosmicArc");
            if (add == null) add = Resources.Load<Shader>("Shaders/CosmicArc");
            coreMaterial = new Material(add != null ? add : arc) { name = "Light ball laser core", hideFlags = HideFlags.HideAndDontSave, mainTexture = profile };
            // estrela de quatro pontas (raios finos em cruz + miolo), somando luz
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[s * s];
                for (var y = 0; y < s; y++)
                    for (var x = 0; x < s; x++)
                    {
                        float dx = Mathf.Abs((x + 0.5f) / s * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / s * 2f - 1f);
                        var r = Mathf.Sqrt(dx * dx + dy * dy);
                        var rays = Mathf.Pow(Mathf.Clamp01(1f - dx), 3f) * Mathf.Exp(-dy * dy * 900f) + Mathf.Pow(Mathf.Clamp01(1f - dy), 3f) * Mathf.Exp(-dx * dx * 900f);
                        var core = Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 2f);
                        px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(rays + core));
                    }
                tex.SetPixels(px); tex.Apply();
                starSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
                starSprite.hideFlags = HideFlags.HideAndDontSave;
                starMaterial = new Material(add != null ? add : arc) { name = "Light ball star", hideFlags = HideFlags.HideAndDontSave, mainTexture = tex };
            }
            // brilho redondo: material com a textura dele (o perfil do laser é outra textura)
            dotMaterial = new Material(arc) { name = "Light ball glow", hideFlags = HideFlags.HideAndDontSave, mainTexture = dot.texture };
            glowAddMaterial = new Material(add != null ? add : arc) { name = "Light ball head", hideFlags = HideFlags.HideAndDontSave, mainTexture = dot.texture };
            // silhueta branca chapada da própria bola (o mesmo shader do destaque das peças marcadas)
            var neon = Shader.Find("RoyalAves/NeonSilhouette");
            if (neon == null) neon = Resources.Load<Shader>("Shaders/NeonSilhouette");
            whiteMaterial = new Material(neon != null ? neon : Shader.Find("Sprites/Default")) { name = "Light ball white", hideFlags = HideFlags.HideAndDontSave };
            if (whiteMaterial.HasProperty("_NeonColor")) whiteMaterial.SetColor("_NeonColor", Color.white);
        }
    }
}
