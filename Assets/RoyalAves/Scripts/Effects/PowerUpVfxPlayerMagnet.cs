// Ferradura Magnética: power-up de embaralhar. Substitui o redemoinho do Chapéu de Mago.
//  1. a ferradura surge no meio do tabuleiro e liga: linhas de campo saltam de um polo ao outro, as peças tremem;
//  2. ATRAI: as peças são puxadas, cada vez mais rápido, e grudam num enxame que gira em volta dela (ondas se fechando
//     para o centro, riscos de arrasto atrás de cada peça, arcos elétricos dos polos às peças);
//  3. INVERTE: clarão, a ferradura dá um tranco e o campo vira; as peças são arremessadas para os novos lugares e
//     encaixam com um pequeno excesso (ondas abrindo, poeira para fora, brilho em cada peça que chega).
// O jogo move as peças pelo mesmo roteiro do chapéu (HatShufflePlan.Pose); aqui ficam a ferradura e as luzes.
// Arte: Resources/Boosters/Magnet/horseshoe. Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class MagnetSettings
        {
            [Header("Tempos (segundos)")]
            [Tooltip("A ferradura surge e liga; as peças só tremem.")]
            [Min(0.05f)] public float appearSeconds = 0.3f;
            [Tooltip("As peças são puxadas até o enxame.")]
            [Min(0.1f)] public float pullSeconds = 0.55f;
            [Tooltip("Tempo com todas as peças grudadas, girando.")]
            [Min(0f)] public float holdSeconds = 0.28f;
            [Tooltip("As peças são arremessadas para os novos lugares.")]
            [Min(0.1f)] public float flingSeconds = 0.48f;
            [Header("Movimento das peças")]
            [Tooltip("As peças de longe começam a ser puxadas um pouco depois (fração do tempo de puxar).")]
            [Range(0f, 0.6f)] public float pullStagger = 0.25f;
            [Tooltip("Raio do enxame em volta da ferradura, em casas (de, até).")]
            public Vector2 clusterRadius = new Vector2(1.15f, 2.1f);
            [Tooltip("Voltas que o enxame dá até a inversão.")]
            public float turns = 1.1f;
            [Tooltip("Tamanho das peças no enxame.")]
            [Range(0.3f, 1f)] public float clusterScale = 0.7f;
            [Tooltip("Quanto as peças passam do lugar ao encaixar (0 = nada).")]
            [Range(0f, 1f)] public float overshoot = 0.4f;
            [Tooltip("Tremor das peças enquanto a ferradura liga, em casas.")]
            [Range(0f, 0.15f)] public float tremble = 0.04f;
            [Header("Ferradura")]
            [Tooltip("Tamanho da ferradura, em casas.")]
            [Min(0.3f)] public float size = 2.6f;
            [Tooltip("Onde ficam os polos na arte: do centro do sprite, em fração do tamanho (x para cada lado, y para cima).")]
            public Vector2 poleOffset = new Vector2(0.23f, 0.4f);
            [Range(0f, 1f)] public float dimAlpha = 0.72f;
            public Color north = new Color(0.36f, 0.8f, 1f);
            public Color south = new Color(0.86f, 0.36f, 1f);
            public Color field = new Color(0.6f, 0.42f, 1f);
            [Header("Campo magnético")]
            [Tooltip("Linhas de campo entre os polos.")]
            [Range(0, 8)] public int fieldLines = 6;
            [Range(0f, 1.5f)] public float fieldAlpha = 0.9f;
            [Min(0f)] public float fieldWidth = 0.09f;
            [Tooltip("Ondas que se fecham para o centro (atrai) e abrem (repele).")]
            [Range(0, 5)] public int waves = 3;
            [Range(0, 8)] public int arcs = 6;
            [Tooltip("Até onde a linha de campo mais alta chega, em fração do tabuleiro.")]
            [Range(0.2f, 1.2f)] public float fieldReach = 0.8f;
            [Tooltip("Bola de energia que carrega entre os polos, em casas.")]
            [Min(0f)] public float chargeSize = 1.5f;
            [Tooltip("Riscos de luz sugados para a ferradura enquanto ela atrai.")]
            [Range(0, 40)] public int speedLines = 22;
            [Tooltip("Raios de luz que explodem do centro na inversão.")]
            [Range(0, 40)] public int burstRays = 24;
            [Tooltip("Clarão que cobre o tabuleiro na inversão.")]
            [Range(0f, 1f)] public float whiteout = 0.55f;
            [Range(0, 80)] public int dust = 48;
            [Range(0f, 1f)] public float pieceGlowAlpha = 0.6f;
            [Tooltip("Risco de arrasto atrás de cada peça em movimento.")]
            [Range(0f, 1f)] public float dragAlpha = 0.7f;
        }

        [Header("Ferradura Magnética (power-up de embaralhar)")]
        public MagnetSettings magnet = new MagnetSettings();

        static Sprite magnetSprite; static bool magnetLoaded;

        /// false = a arte da ferradura não está no projeto (aí o embaralhar usa o chapéu).
        public static bool HasMagnet
        {
            get
            {
                if (!magnetLoaded || magnetSprite == null)
                {
                    var texture = Resources.Load<Texture2D>("Boosters/Magnet/horseshoe");
                    if (texture != null)
                    {
                        magnetSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.height, 0, SpriteMeshType.FullRect);
                        magnetSprite.hideFlags = HideFlags.HideAndDontSave;
                    }
                    magnetLoaded = true;
                }
                return magnetSprite != null;
            }
        }

        public sealed partial class HatShufflePlan
        {
            /// true = embaralhar da Ferradura Magnética (sem o cajado de troca de cores no final).
            public bool IsMagnet => m != null;
            internal MagnetSettings m;        // preenchido = o embaralhar é o da ferradura

            float MagnetSeconds => m.appearSeconds + m.pullSeconds + m.holdSeconds + m.flingSeconds;

            /// Giro acumulado do enxame (radianos) no instante "seconds": começa devagar e acelera até a inversão.
            internal float MagnetSpin(float seconds)
            {
                var x = Mathf.Clamp01((seconds - m.appearSeconds) / Mathf.Max(0.05f, m.pullSeconds + m.holdSeconds));
                return Mathf.PI * 2f * m.turns * x * x;
            }

            Vector3 MagnetPose(Vector3 start, Vector3 target, float seconds, out float scale)
            {
                var from = start - center; from.z = 0f;
                var r0 = from.magnitude; var a0 = Mathf.Atan2(from.y, from.x);
                var seed = Mathf.RoundToInt(start.x * 37.3f + start.y * 91.7f);
                var orbit = cell * Mathf.Lerp(m.clusterRadius.x, m.clusterRadius.y, Hash(seed, 991));
                var gathered = m.appearSeconds + m.pullSeconds;
                var release = gathered + m.holdSeconds;
                if (seconds < release)
                {
                    var pullStart = m.appearSeconds + m.pullStagger * m.pullSeconds * Mathf.Clamp01(r0 / Mathf.Max(0.001f, maxDistance));
                    var pull = Mathf.Clamp01((seconds - pullStart) / Mathf.Max(0.05f, gathered - pullStart));
                    var e = Mathf.Pow(pull, 2.2f);                              // atração: arranca devagar e chega de estalo
                    var radius = Mathf.Lerp(r0, orbit, e) * (1f + 0.05f * pull * Mathf.Sin(seconds * 31f + seed));
                    var angle = a0 + MagnetSpin(seconds) * Smooth(pull * 1.5f);
                    var shake = m.tremble * cell * Mathf.Clamp01(seconds / Mathf.Max(0.05f, m.appearSeconds)) * (1f - e);
                    scale = Mathf.Lerp(1f, m.clusterScale, e);
                    return new Vector3(center.x + Mathf.Cos(angle) * radius + shake * Mathf.Sin(seconds * 71f + seed),
                        center.y + Mathf.Sin(angle) * radius + shake * Mathf.Cos(seconds * 83f + seed * 1.7f), start.z);
                }
                var u = Mathf.Clamp01((seconds - release) / Mathf.Max(0.05f, m.flingSeconds));
                if (u >= 1f) { scale = 1f; return target; }
                var held = a0 + MagnetSpin(release);
                var grip = new Vector3(center.x + Mathf.Cos(held) * orbit, center.y + Mathf.Sin(held) * orbit, start.z);
                var k = Mathf.Lerp(EaseOut(u), EaseOutBack(u), m.overshoot);   // arremesso: sai com tudo e encaixa passando um pouco
                scale = Mathf.Lerp(m.clusterScale, 1f, Smooth(u)) + 0.22f * Mathf.Sin(Mathf.PI * u);
                return Vector3.LerpUnclamped(grip, target, k);
            }
        }

        sealed class MagnetShuffleEffect : Effect
        {
            public HatShufflePlan plan; public IList<Transform> pieces; public IList<Color> colors;
            MagnetSettings s;
            float cell, radius, gathered, release, lastTime = -1f;
            Vector3 center;
            SpriteRenderer dim, shoe, lit, halo, glow, northGlow, southGlow, northStar, southStar, flash, star;
            SpriteRenderer[] glows, drags, lands, dust, waves, burst, speedLines, rays;
            SpriteRenderer chargeGlow, chargeHot, chargeStar, chargeRing, whiteout, burstLate;
            BoltSet bridge;
            Vector3[] last;
            Ribbon[] lines;
            BoltSet arcs;
            const float SettleSeconds = 0.3f;

            public override void Begin()
            {
                s = player.magnet; cell = plan.cell; center = plan.center; radius = plan.maxDistance * 1.05f;
                gathered = s.appearSeconds + s.pullSeconds;
                release = gathered + s.holdSeconds;
                duration = release + s.flingSeconds + SettleSeconds;
                dim = Add(Solid, -2, false);
                waves = new SpriteRenderer[s.waves];
                for (var i = 0; i < waves.Length; i++) waves[i] = Add(i % 2 == 0 ? BombRingLine : BombRingMagenta, 0);
                var count = Mathf.Min(pieces.Count, 90);
                drags = new SpriteRenderer[count]; glows = new SpriteRenderer[count]; lands = new SpriteRenderer[count]; last = new Vector3[count];
                for (var i = 0; i < count; i++) drags[i] = Add(GlowDot, 1);
                for (var i = 0; i < count; i++) glows[i] = Add(GlowDot, 1);
                speedLines = new SpriteRenderer[s.speedLines];
                for (var i = 0; i < speedLines.Length; i++) speedLines[i] = Add(GlowDot, 2);
                dust = new SpriteRenderer[player.Budget(s.dust, player.prism.dustDensity)];
                for (var i = 0; i < dust.Length; i++) dust[i] = Add(GlowDot, 2);
                for (var i = 0; i < count; i++) lands[i] = Add(CrossStar, 3);
                burst = new SpriteRenderer[2];
                burst[0] = Add(BombRingMagenta, 3); burst[1] = Add(BombRingLine, 4);
                burstLate = Add(BombRingLine, 4);
                whiteout = Add(GlowDot, 4);
                rays = new SpriteRenderer[s.burstRays];
                for (var i = 0; i < rays.Length; i++) rays[i] = Add(GlowDot, 4);
                lines = new Ribbon[s.fieldLines];
                for (var i = 0; i < lines.Length; i++) lines[i] = player.MakeRibbon("Linha de campo", 5, objects);
                if (s.arcs > 0)
                {
                    arcs = new BoltSet(player, objects, 6, s.arcs * 2);
                    arcs.Style(1.1f, 2.4f, 1f, Color.white, s.north);
                }
                halo = Add(HollowGlow, 7);
                glow = Add(GlowDot, 7);
                shoe = Add(magnetSprite, 12, false);
                lit = Add(GlowDot, 13);
                southGlow = Add(GlowDot, 14); northGlow = Add(GlowDot, 14);
                southStar = Add(CrossStar, 15); northStar = Add(CrossStar, 15);
                bridge = new BoltSet(player, objects, 15, 6);
                bridge.Style(1.9f, 2.8f, 0.9f, Color.white, s.field);
                chargeGlow = Add(GlowDot, 15); chargeRing = Add(BombRingLine, 15); chargeHot = Add(BombCoreWhite, 16); chargeStar = Add(CrossStar, 16);
                flash = Add(BombCoreWhite, 16); star = Add(CrossStar, 16);
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var off = A(Color.white, 0f);
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);
                var appear = Mathf.Clamp01(t / s.appearSeconds);
                var pull = Mathf.Clamp01((t - s.appearSeconds) / s.pullSeconds);         // 0..1 enquanto puxa
                var fired = t - release;                                                 // segundos desde a inversão (negativo antes)
                var fling = Mathf.Clamp01(fired / s.flingSeconds);
                var settle = Mathf.Clamp01((t - release - s.flingSeconds) / SettleSeconds);
                var power = fired < 0f ? Smooth(appear) * (0.45f + 0.55f * pull) : 1f - Smooth(fling / 0.7f);    // força do campo
                var hum = 0.5f + 0.5f * Mathf.Sin(t * 46f);

                PlaceDim(dim, p.ViewCam, center.z, s.dimAlpha * Smooth(t / 0.2f) * (1f - Smooth((fired - s.flingSeconds * 0.6f) / (s.flingSeconds * 0.4f + SettleSeconds))));

                // ---------- FERRADURA: surge com um quique, vibra cada vez mais, gira com o enxame; dá um tranco na inversão e some
                var holding = Mathf.Clamp01((t - gathered) / Mathf.Max(0.05f, s.holdSeconds));     // 0..1 com o enxame grudado
                var loaded = fired < 0f ? Mathf.Clamp01(0.75f * pull * pull + 0.25f * holding) : 0f;    // carga acumulada (0..1)
                var spinDegrees = fired < 0f ? 3.5f * Mathf.Sin(t * 37f) * pull : 0f;                 // só treme: não gira
                var gone = Smooth((fired - 0.12f) / (s.flingSeconds * 0.6f));
                var punch = fired < 0f ? 0f : Mathf.Exp(-fired * 9f);
                var size = s.size * cell * EaseOutBack(appear) * (1f + 0.05f * hum * pull * (fired < 0f ? 1f : 0f) + 0.16f * loaded + 0.4f * punch) * (1f - 0.5f * gone);
                var buzz = fired < 0f ? cell * (0.03f * pull + 0.05f * holding) : 0f;
                var at = center + new Vector3(buzz * Mathf.Sin(t * 97f), buzz * Mathf.Cos(t * 113f), 0f);
                var shown = Smooth(t / 0.08f) * (1f - gone);
                Place(shoe, at, size, size, A(Color.white, shown), spinDegrees);
                p.PlaceLit(lit, shoe, Color.Lerp(s.field, Color.white, 0.5f), shown * Mathf.Max(0.3f * power * hum, punch));
                Place(glow, at, size * 1.7f, size * 1.7f, A(s.field, 0.6f * shown * power));
                Place(halo, at, size * 2.6f, size * 2.6f, A(X(Color.Lerp(s.south, s.north, 0.5f + 0.5f * Mathf.Sin(t * 5f)), warm), 0.8f * shown * power));
                // polos: um ciano, um magenta; trocam de cor na inversão
                var turn = spinDegrees * Mathf.Deg2Rad;
                var right = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f); var up = new Vector3(-Mathf.Sin(turn), Mathf.Cos(turn), 0f);
                var poleA = at - right * (s.poleOffset.x * size) + up * (s.poleOffset.y * size);
                var poleB = at + right * (s.poleOffset.x * size) + up * (s.poleOffset.y * size);
                var colorA = fired < 0f ? s.north : s.south; var colorB = fired < 0f ? s.south : s.north;
                var spark = cell * (0.7f + 0.5f * power + 0.25f * hum) * shown;
                Place(northGlow, poleA, spark * 1.5f, spark * 1.5f, A(X(colorA, warm), 0.9f * power));
                Place(southGlow, poleB, spark * 1.5f, spark * 1.5f, A(X(colorB, warm), 0.9f * power));
                Place(northStar, poleA, spark * 1.3f, spark * 1.3f, A(X(Color.Lerp(colorA, Color.white, 0.6f), hdr), power * (0.6f + 0.4f * hum)), t * 150f);
                Place(southStar, poleB, spark * 1.3f, spark * 1.3f, A(X(Color.Lerp(colorB, Color.white, 0.6f), hdr), power * (0.6f + 0.4f * hum)), -t * 150f);

                // ---------- LINHAS DE CAMPO: arcos de um polo ao outro, cada um mais alto e mais aberto; a luz corre por eles
                // (do polo ciano para o magenta; na inversão corre ao contrário e os arcos estufam)
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    var order = (i + 1f) / lines.Length;
                    var swell = 1f + 0.9f * punch + 0.06f * Mathf.Sin(t * 9f + i);
                    var height = Mathf.Lerp(size * 0.22f, Mathf.Max(size * 1.4f, radius * s.fieldReach), order * order) * swell * (0.75f + 0.25f * loaded + 0.3f * punch);
                    var spread = 1f + (2f + 2.2f * radius / Mathf.Max(0.01f, size)) * order * order;
                    var flowSpeed = fired < 0f ? 9f + 8f * pull : -22f;
                    for (var k = 0; k <= RibbonSegments; k++)
                    {
                        var q = k / (float)RibbonSegments;
                        var angle = Mathf.PI * q;
                        var point = at + right * (-Mathf.Cos(angle) * s.poleOffset.x * size * Mathf.Lerp(1f, spread, Mathf.Sin(angle)))
                                       + up * (s.poleOffset.y * size + Mathf.Sin(angle) * height);
                        var next = Mathf.PI * Mathf.Min(1f, q + 0.02f);
                        var ahead = at + right * (-Mathf.Cos(next) * s.poleOffset.x * size * Mathf.Lerp(1f, spread, Mathf.Sin(next)))
                                       + up * (s.poleOffset.y * size + Mathf.Sin(next) * height);
                        var tangent = ahead - point; tangent = tangent.sqrMagnitude > 1e-12f ? tangent.normalized : right;
                        var half = new Vector3(-tangent.y, tangent.x, 0f) * (s.fieldWidth * cell * (0.6f + 0.6f * Mathf.Sin(angle)));
                        line.v[2 * k] = point - half; line.v[2 * k + 1] = point + half;
                        var dash = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(q * 22f - t * flowSpeed + i * 1.3f), 2f);
                        var col = X(Color.Lerp(colorA, colorB, q), warm);
                        col.a = Mathf.Clamp01(s.fieldAlpha * shown * power * dash * (1f - 0.55f * order) * Mathf.Sin(angle * 0.92f + 0.12f));
                        line.c[2 * k] = col; line.c[2 * k + 1] = col;
                    }
                    line.mesh.vertices = line.v; line.mesh.colors = line.c;
                }

                // ---------- CARGA: um arco grosso liga os dois polos e uma bola de energia cresce entre eles até a inversão
                var above = at + up * ((s.poleOffset.y + 0.2f) * size);
                bridge.Begin();
                if (fired < 0f && loaded > 0.03f)
                {
                    bridge.Arc(poleA, above, t, 1200, 0.6f + 0.8f * loaded, cell, -0.22f, false, 1.01f);
                    bridge.Arc(above, poleB, t, 1201, 0.6f + 0.8f * loaded, cell, -0.22f, false, 1.01f);
                    bridge.Arc(poleA, poleB, t, 1202, loaded, cell, -0.5f, true, 0.7f);
                }
                bridge.End();
                var ball = s.chargeSize * cell * (fired < 0f ? loaded * (1f + 0.12f * hum) : (1f + 2.5f * EaseOut(Mathf.Clamp01(fired / 0.12f))) * (1f - Smooth(fired / 0.16f)));
                var ballOn = fired < 0f ? Smooth(loaded * 3f) : 1f - Smooth(fired / 0.16f);
                Place(chargeGlow, above, ball * 2.4f, ball * 2.4f, A(X(Color.Lerp(s.north, s.south, 0.5f + 0.5f * Mathf.Sin(t * 13f)), warm), 0.85f * ballOn));
                Place(chargeHot, above, ball * 0.75f, ball * 0.75f, A(X(Color.white, hdr), ballOn));
                Place(chargeStar, above, ball * 2.8f, ball * 2.8f, A(X(Color.Lerp(s.field, Color.white, 0.7f), hdr), 0.9f * ballOn), t * 170f);
                var gulp = Mathf.Repeat(t * 3.2f, 1f);                       // aros se fechando na bola: ela engole energia
                Place(chargeRing, above, ball * (3.4f - 2.4f * gulp) / BombRing, ball * (3.4f - 2.4f * gulp) / BombRing, A(X(s.north, hdr), fired < 0f ? 0.8f * ballOn * gulp : 0f));

                // riscos de luz sugados de todo o tabuleiro para a ferradura
                for (var i = 0; i < speedLines.Length; i++)
                {
                    var life = 0.26f + 0.2f * Hash(i, 1011);
                    var clock = (t - s.appearSeconds * 0.6f) / life + Hash(i, 1012);
                    var u = clock - Mathf.Floor(clock);
                    if (fired >= 0f || t < s.appearSeconds * 0.6f) { speedLines[i].color = off; continue; }
                    var angle = Hash(i, 1013 + Mathf.FloorToInt(clock)) * Mathf.PI * 2f;
                    var inward = new Vector3(-Mathf.Cos(angle), -Mathf.Sin(angle), 0f);
                    var far = radius * (1.15f - 0.95f * u * u) + 0.8f * cell;
                    PlaceStreak(speedLines[i], center - inward * far, inward, cell * (0.9f + 1.6f * u), cell * 0.1f,
                        A(X(i % 3 == 0 ? Color.white : i % 3 == 1 ? s.north : s.south, warm), 0.75f * Mathf.Sin(Mathf.PI * u) * (0.3f + 0.7f * pull)));
                }

                // ---------- ONDAS: fecham para o centro enquanto atrai
                for (var i = 0; i < waves.Length; i++)
                {
                    var clock = (t - s.appearSeconds * 0.5f) * 1.9f + i / (float)waves.Length;
                    var u = clock - Mathf.Floor(clock);
                    if (fired >= 0f || t < s.appearSeconds * 0.5f) { waves[i].color = off; continue; }
                    var wide = radius * 2f * (1f - 0.85f * u * u) / BombRing;
                    Place(waves[i], center, wide, wide, A(X(i % 2 == 0 ? s.north : s.south, warm), 0.55f * Mathf.Sin(Mathf.PI * u) * (0.4f + 0.6f * pull)));
                }

                // ---------- PEÇAS: brilho na própria cor, risco de arrasto atrás de quem se move, estrela quando encaixa
                var dt = lastTime < 0f ? 0f : t - lastTime;
                for (var i = 0; i < glows.Length; i++)
                {
                    var piece = pieces[i];
                    if (piece == null || !piece.gameObject.activeInHierarchy) { glows[i].color = drags[i].color = lands[i].color = off; continue; }
                    var here = piece.position;
                    var moving = fired < 0f ? pull : 1f - fling;
                    Place(glows[i], here, cell * 1.3f, cell * 1.3f, A(colors[i], s.pieceGlowAlpha * Mathf.Max(0.35f * appear, moving) * (1f - settle)));
                    var step = here - last[i]; step.z = 0f;
                    var speed = dt > 1e-4f && dt < 0.1f ? step.magnitude / dt : 0f;
                    if (speed > 2f * cell)
                    {
                        var dir = step.normalized;
                        var length = Mathf.Min(2.4f * cell, speed * 0.05f);
                        PlaceStreak(drags[i], here - dir * (length * 0.5f), dir, length, cell * 0.42f,
                            A(Color.Lerp(colors[i], fired < 0f ? s.north : s.south, 0.4f), s.dragAlpha * Mathf.Clamp01(speed / (14f * cell))));
                    }
                    else drags[i].color = off;
                    last[i] = here;
                    // encaixe: cada peça pisca quando chega no lugar novo
                    var landed = (fired - s.flingSeconds * (0.72f + 0.2f * Hash(i, 995))) / 0.24f;
                    if (landed <= 0f || landed >= 1f) lands[i].color = off;
                    else
                    {
                        var e = Mathf.Sin(Mathf.PI * landed);
                        Place(lands[i], here, cell * 1.1f * e, cell * 1.1f * e, A(X(Color.Lerp(colors[i], Color.white, 0.6f), hdr), 0.85f * e), 45f * landed);
                    }
                }
                lastTime = t;

                // ---------- ARCOS elétricos dos polos às peças do enxame
                if (arcs != null)
                {
                    arcs.Begin();
                    var crackle = fired < 0f ? Smooth((pull - 0.45f) / 0.4f) : 1f - Smooth(fired / 0.15f);
                    if (crackle > 0.02f && glows.Length > 0)
                    {
                        var slot = Mathf.FloorToInt(t * 14f);
                        for (var j = 0; j < s.arcs; j++)
                        {
                            var piece = pieces[Mathf.FloorToInt(Hash(j, slot + 31) * glows.Length) % glows.Length];
                            if (piece == null) continue;
                            arcs.Arc(j % 2 == 0 ? poleA : poleB, piece.position, t, 1100 + j, crackle, cell, 0.18f * (j % 2 == 0 ? 1f : -1f), true, 0.75f);
                        }
                    }
                    arcs.End();
                }

                // ---------- POEIRA: é sugada em espiral enquanto atrai; na inversão é soprada para fora
                for (var j = 0; j < dust.Length; j++)
                {
                    var grain = cell * 0.11f * (0.5f + Hash(j, 1004));
                    if (fired < 0f)
                    {
                        var phase = Mathf.Repeat((t - s.appearSeconds * 0.4f) * (1.1f + 0.7f * Hash(j, 1001)) + Hash(j, 1002), 1f);
                        var r = radius * Mathf.Pow(1f - phase, 1.6f) + 0.5f * cell;
                        var angle = Hash(j, 1003) * Mathf.PI * 2f + phase * 4f + plan.MagnetSpin(t);
                        Place(dust[j], center + new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f), grain, grain,
                            A(X(j % 2 == 0 ? s.north : s.south, warm), Smooth(appear) * Mathf.Sin(Mathf.PI * phase) * (0.4f + 0.6f * pull)));
                    }
                    else
                    {
                        var life = 0.45f + 0.4f * Hash(j, 1005);
                        var u = fired / life;
                        if (u >= 1f) { dust[j].color = off; continue; }
                        var angle = (j + Hash(j, 1006)) / dust.Length * Mathf.PI * 2f;
                        var r = cell + radius * (0.5f + 0.7f * Hash(j, 1007)) * EaseOut(u);
                        Place(dust[j], center + new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f), grain * 1.4f, grain * 1.4f,
                            A(X(j % 3 == 0 ? Color.white : j % 3 == 1 ? s.south : s.north, warm), 1f - u * u));
                    }
                }

                // ---------- INVERSÃO: clarão no centro e duas ondas que varrem o tabuleiro
                if (fired < 0f)
                {
                    flash.color = star.color = burst[0].color = burst[1].color = burstLate.color = whiteout.color = off;
                    for (var i = 0; i < rays.Length; i++) rays[i].color = off;
                    return;
                }
                Place(whiteout, center, radius * 4.2f, radius * 4.2f, A(Color.Lerp(s.field, Color.white, 0.6f), s.whiteout * (1f - Smooth(fired / 0.3f))));
                for (var i = 0; i < rays.Length; i++)
                {
                    var life = 0.3f + 0.25f * Hash(i, 1021);
                    var u = fired / life;
                    if (u >= 1f) { rays[i].color = off; continue; }
                    var angle = (i + 0.8f * Hash(i, 1022)) / rays.Length * Mathf.PI * 2f;
                    var outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var reach = radius * (0.9f + 0.6f * Hash(i, 1023)) * EaseOut(u);
                    var longness = radius * (0.35f + 0.5f * Hash(i, 1024)) * (1f - 0.5f * u);
                    PlaceStreak(rays[i], center + outward * (0.6f * cell + reach), outward, longness, cell * (0.12f + 0.16f * Hash(i, 1025)),
                        A(X(i % 3 == 0 ? Color.white : i % 3 == 1 ? s.south : s.north, hdr), (1f - u) * (1f - u)));
                }
                var late = EaseOut(Mathf.Clamp01((fired - 0.12f) / (s.flingSeconds * 0.9f)));
                Place(burstLate, center, radius * 2.6f * (0.1f + 0.9f * late) / BombRing, radius * 2.6f * (0.1f + 0.9f * late) / BombRing, A(X(Color.white, hdr), fired < 0.12f ? 0f : 0.7f * (1f - late)));
                var pop = EaseOut(Mathf.Clamp01(fired / 0.14f));
                Place(flash, center, cell * (2f + 2.4f * pop), cell * (2f + 2.4f * pop), A(Color.white, 1f - Smooth(fired / 0.22f)));
                Place(star, center, cell * (3f + 3f * pop), cell * (3f + 3f * pop), A(X(Color.Lerp(s.field, Color.white, 0.6f), hdr), 0.9f * (1f - Smooth(fired / 0.3f))), 20f + fired * 70f);
                var sweep = EaseOut(Mathf.Clamp01(fired / (s.flingSeconds * 0.9f)));
                var ring = radius * 2.3f * (0.12f + 0.88f * sweep) / BombRing;
                Place(burst[0], center, ring, ring, A(X(s.south, warm), 0.85f * (1f - sweep)));
                Place(burst[1], center, ring * 0.9f, ring * 0.9f, A(X(Color.Lerp(s.north, Color.white, 0.4f), hdr), 0.9f * (1f - sweep)));
            }
        }
    }
}
