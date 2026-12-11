// Cajado Arcano: power-up de uso que destrói uma coluna. Substitui o canhão.
//  1. o cajado surge embaixo da coluna, inclinado, e carrega: energia converge para o orbe, que acende e solta arcos;
//  2. ele se apruma, dá uma estocada para cima e dispara: uma coluna de magia sobe atravessando o tabuleiro, e cada
//     peça estoura quando a frente da magia passa por ela;
//  3. a coluna fica viva um instante (miolo que pulsa, duas fitas douradas em espiral, anéis subindo, centelhas);
//  4. ela afina até virar um fio e some numa chuva de centelhas; o cajado some junto.
// Arte: Resources/Boosters/ArcaneStaff/staff. Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class ArcaneStaffSettings
        {
            [Header("Tempos (segundos)")]
            [Min(0.05f)] public float appearSeconds = 0.22f;
            [Tooltip("Carga do orbe antes do disparo.")]
            [Min(0.05f)] public float chargeSeconds = 0.42f;
            [Tooltip("Tempo que a frente da magia leva para atravessar a coluna.")]
            [Min(0.03f)] public float riseSeconds = 0.2f;
            [Tooltip("Tempo com a coluna de magia cheia.")]
            [Min(0f)] public float holdSeconds = 0.42f;
            [Tooltip("Tempo para a coluna afinar e sumir.")]
            [Min(0.05f)] public float fadeSeconds = 0.34f;
            [Header("Cajado")]
            [Tooltip("Altura do cajado, em casas.")]
            [Min(0.3f)] public float staffSize = 1.9f;
            [Tooltip("Folga entre a casa de baixo e o orbe, em casas (o cajado fica abaixo da coluna).")]
            public float orbGap = 0.55f;
            [Tooltip("Posição do orbe na arte: do centro do sprite, em fração do tamanho.")]
            public Vector2 orbOffset = new Vector2(0.081f, 0.326f);
            [Tooltip("Giro que deixa o cajado em pé (a arte vem inclinada), em graus.")]
            public float uprightAngle = 19.5f;
            [Tooltip("Estocada para cima no disparo, em casas.")]
            public float thrust = 0.3f;
            [Range(0f, 1f)] public float dimAlpha = 0.5f;
            [Header("Coluna de magia")]
            [Tooltip("Largura da coluna, em casas.")]
            [Min(0.2f)] public float beamWidth = 1.05f;
            [Tooltip("Quanto a coluna passa da casa de cima, em casas.")]
            [Min(0f)] public float overshoot = 2.2f;
            [Range(0f, 2f)] public float beamAlpha = 1f;
            [Tooltip("Pulsos por segundo da coluna.")]
            [Min(0.5f)] public float pulseHz = 9f;
            public Color outer = new Color(0.5f, 0.22f, 1f);
            public Color mid = new Color(1f, 0.42f, 0.95f);
            public Color gold = new Color(1f, 0.84f, 0.38f);
            public Color core = new Color(1f, 0.97f, 0.88f);
            public Color orbColor = new Color(0.3f, 0.7f, 1f);
            [Header("Espirais, anéis e centelhas")]
            [Tooltip("Voltas das fitas douradas em torno da coluna.")]
            [Min(0f)] public float spiralTurns = 3.2f;
            [Tooltip("Velocidade com que as espirais sobem.")]
            public float spiralSpeed = 9f;
            [Range(0f, 1.5f)] public float spiralAlpha = 0.95f;
            [Tooltip("Anéis de energia que sobem pela coluna.")]
            [Range(0, 8)] public int rings = 4;
            [Range(0, 80)] public int sparkles = 46;
            [Tooltip("Grãos que convergem para o orbe na carga.")]
            [Range(0, 30)] public int chargeMotes = 16;
            [Range(0, 8)] public int arcs = 4;
            [Tooltip("Fragmentos que saltam de cada peça.")]
            [Range(0, 6)] public int fragments = 4;
        }

        [Header("Cajado Arcano (power-up de uso que destrói a coluna)")]
        public ArcaneStaffSettings arcaneStaff = new ArcaneStaffSettings();

        static Sprite arcaneStaffSprite; static bool arcaneLoaded;

        /// false = a arte do cajado não está no projeto.
        public static bool HasArcaneStaff
        {
            get
            {
                if (!arcaneLoaded || arcaneStaffSprite == null)
                {
                    var texture = Resources.Load<Texture2D>("Boosters/ArcaneStaff/staff");
                    if (texture != null)
                    {
                        arcaneStaffSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.height, 0, SpriteMeshType.FullRect);
                        arcaneStaffSprite.hideFlags = HideFlags.HideAndDontSave;
                    }
                    arcaneLoaded = true;
                }
                return arcaneStaffSprite != null;
            }
        }

        /// positions: centro de cada casa da coluna, de baixo para cima. onHit(i): chamado uma vez por casa, quando a frente
        /// da magia passa por ela. Devolve o tempo até o tabuleiro poder seguir (0 = arte ausente; nada toca).
        public float PlayArcaneStaff(IList<Vector3> positions, IList<Color> colors, float cell, Action<int> onHit, bool dimScreen = true)
        {
            if (positions == null || positions.Count == 0 || !HasArcaneStaff) return 0f;
            // som: só o raio, quando ele dispara (no efeito); sem som de aparecer nem por peça
            var effect = new ArcaneStaffEffect { cells = new List<Vector3>(positions), colors = colors, cell = cell, onHit = onHit, dimScreen = dimScreen };
            Launch(effect);
            return effect.settleAt;
        }

        sealed class ArcaneStaffEffect : Effect
        {
            public List<Vector3> cells; public IList<Color> colors; public float cell; public Action<int> onHit; public bool dimScreen;
            public float settleAt;
            ArcaneStaffSettings s;
            SpriteRenderer dim, staff, lit, orbGlow, orbHot, orbRing, orbStar, flash, baseWave, baseWaveOuter, tipGlow, tipStar;
            SpriteRenderer[] chargeMotes, rings, sparkles, cellFlash, cellRing, cellStar, fragments;
            Ribbon beamOuter, beamMid, beamCore, spiralA, spiralB;
            BoltSet arcs; bool beamPlayed, chargePlayed;
            bool[] hitDone; float[] hitAt;
            Vector3 restAt;              // centro do cajado em pé, antes da estocada
            float x, z, orbY, topY, fireAt, fullAt, fadeAt; int perCell;

            public override void Begin()
            {
                s = player.arcaneStaff;
                x = cells[0].x; z = cells[0].z;
                var bottom = cells[0].y; var top = cells[cells.Count - 1].y;
                var size = s.staffSize * cell;
                // em pé, o orbe fica acima do centro do sprite: gira o deslocamento da arte pelo ângulo que apruma o cajado
                var up = Rotate(s.orbOffset, s.uprightAngle) * size;
                orbY = bottom - (0.5f + s.orbGap) * cell;
                var cam = player.ViewCam;
                if (cam != null)
                {
                    // o cajado inteiro tem que caber na tela: se faltar espaço embaixo, sobe (e fica por cima das casas de baixo)
                    var floor = cam.transform.position.y - cam.orthographicSize + 0.5f * size + 0.05f * cell;
                    orbY = Mathf.Max(orbY, floor + up.y);
                }
                restAt = new Vector3(x - up.x, orbY - up.y, z);
                topY = top + (0.5f + s.overshoot) * cell;
                if (cam != null) topY = Mathf.Max(topY, cam.transform.position.y + cam.orthographicSize + 0.5f * cell);

                fireAt = s.appearSeconds + s.chargeSeconds;
                fullAt = fireAt + s.riseSeconds;
                fadeAt = fullAt + s.holdSeconds;
                duration = fadeAt + s.fadeSeconds + 0.25f;
                settleAt = fullAt + s.holdSeconds * 0.55f;
                hitDone = new bool[cells.Count]; hitAt = new float[cells.Count];
                for (var i = 0; i < cells.Count; i++)
                    hitAt[i] = fireAt + s.riseSeconds * Mathf.Clamp01((cells[i].y - orbY) / Mathf.Max(0.01f, topY - orbY));

                dim = Add(Solid, -2, false);
                var bursts = Mathf.Min(cells.Count, 14);
                cellFlash = new SpriteRenderer[bursts]; cellRing = new SpriteRenderer[bursts]; cellStar = new SpriteRenderer[bursts];
                for (var i = 0; i < bursts; i++) { cellFlash[i] = Add(GlowDot, 6); cellRing[i] = Add(BombRingLine, 7); cellStar[i] = Add(CrossStar, 8); }
                beamOuter = player.MakeRibbon("Coluna de magia (halo)", 9, objects);
                beamMid = player.MakeRibbon("Coluna de magia (corpo)", 10, objects);
                rings = new SpriteRenderer[s.rings];
                for (var i = 0; i < rings.Length; i++) rings[i] = Add(BombRingMagenta, 11);
                spiralA = player.MakeRibbon("Espiral dourada A", 12, objects);
                beamCore = player.MakeRibbon("Coluna de magia (miolo)", 13, objects);
                spiralB = player.MakeRibbon("Espiral dourada B", 14, objects);
                sparkles = new SpriteRenderer[s.sparkles];
                for (var i = 0; i < sparkles.Length; i++) sparkles[i] = Add(i % 4 == 0 ? CrossStar : GlowDot, 15);
                perCell = s.fragments; fragments = new SpriteRenderer[bursts * perCell];
                for (var i = 0; i < fragments.Length; i++) fragments[i] = Add(i % 2 == 0 ? CrossStar : GlowDot, 16);
                tipGlow = Add(GlowDot, 16); tipStar = Add(CrossStar, 17);
                baseWaveOuter = Add(BombRingMagenta, 17); baseWave = Add(BombRingLine, 18);
                orbGlow = Add(GlowDot, 19);
                staff = Add(arcaneStaffSprite, 20, false);
                lit = Add(GlowDot, 21);
                orbHot = Add(GlowDot, 22); orbRing = Add(BombRingLine, 22); orbStar = Add(CrossStar, 23);
                chargeMotes = new SpriteRenderer[s.chargeMotes];
                for (var i = 0; i < chargeMotes.Length; i++) chargeMotes[i] = Add(GlowDot, 23);
                arcs = new BoltSet(player, objects, 24, Mathf.Max(2, StormBolts * 2));
                arcs.Style(0.55f, 3.0f, 0.8f, StormBoltCore, StormBoltPurple);      // os mesmos fios roxos finos do Rompe Tormenta
                flash = Add(BombCoreWhite, 25);
            }

            static Vector2 Rotate(Vector2 v, float degrees)
            {
                var r = degrees * Mathf.Deg2Rad; var c = Mathf.Cos(r); var n = Mathf.Sin(r);
                return new Vector2(v.x * c - v.y * n, v.x * n + v.y * c);
            }

            /// Uma fita vertical de y0 a y1, centrada em "centre(q)", com meia largura "half(q)" e cor "tint(q)" (q: 0 embaixo, 1 em cima).
            void Column(Ribbon ribbon, float y0, float y1, Func<float, float> centre, Func<float, float> half, Func<float, Color> tint)
            {
                for (var k = 0; k <= RibbonSegments; k++)
                {
                    var q = k / (float)RibbonSegments;
                    var point = new Vector3(centre(q), Mathf.Lerp(y0, y1, q), z);
                    var w = half(q);
                    ribbon.v[2 * k] = point + Vector3.left * w; ribbon.v[2 * k + 1] = point + Vector3.right * w;
                    var col = tint(q);
                    ribbon.c[2 * k] = col; ribbon.c[2 * k + 1] = col;
                }
                ribbon.mesh.vertices = ribbon.v; ribbon.mesh.colors = ribbon.c;
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var off = A(Color.white, 0f);
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);
                var appear = Mathf.Clamp01(t / s.appearSeconds);
                var charge = Mathf.Clamp01((t - s.appearSeconds) / s.chargeSeconds);        // 0..1 durante a carga
                var fired = t - fireAt;                                                     // segundos desde o disparo (negativo antes)
                // a energia concentrando: o som dura 0,64 s e termina no instante do disparo
                if (!chargePlayed && fired >= -0.64f) { chargePlayed = true; if (fired < -0.2f) BoosterSounds.Play(BoosterSounds.StaffCharge, 0.8f); }
                if (!beamPlayed && fired >= 0f) { beamPlayed = true; BoosterSounds.Play(BoosterSounds.StaffBeam); }
                var rise = Mathf.Clamp01(fired / s.riseSeconds);
                var fade = Mathf.Clamp01((t - fadeAt) / s.fadeSeconds);                     // 0..1 enquanto a coluna some
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f * s.pulseHz);
                var size = s.staffSize * cell;

                PlaceDim(dim, p.ViewCam, z, (dimScreen ? s.dimAlpha : 0f) * Smooth(t / 0.18f) * (1f - Smooth((t - fadeAt) / s.fadeSeconds)));

                // ---------- CAJADO: surge inclinado, apruma-se durante a carga, recua e dá a estocada no disparo
                var upright = Smooth(charge / 0.75f);
                var angle = s.uprightAngle * upright + 5f * Mathf.Sin(t * 9f) * (1f - upright) * appear;
                var lift = fired < 0f
                    ? -0.16f * cell * Smooth((charge - 0.6f) / 0.4f)                                                        // recuo
                    : s.thrust * cell * (EaseOutBack(Mathf.Clamp01(fired / 0.1f)) - 0.55f * Smooth((fired - 0.12f) / 0.3f)); // estocada e volta
                var shake = fired >= 0f && fade <= 0f ? 0.025f * cell * Mathf.Sin(t * 70f) : charge > 0.5f && fired < 0f ? 0.02f * cell * charge * Mathf.Sin(t * 85f) : 0f;
                var staffAt = restAt + new Vector3(shake, lift - 0.5f * cell * (1f - EaseOutBack(appear)), 0f);
                var staffScale = size * (0.35f + 0.65f * EaseOutBack(appear));
                var leave = Smooth((t - fadeAt - s.fadeSeconds * 0.5f) / (s.fadeSeconds * 0.5f + 0.2f));
                var shown = Smooth(t / 0.07f) * (1f - leave);
                Place(staff, staffAt, staffScale, staffScale, A(Color.white, shown), angle);
                var orb = staffAt + (Vector3)(Rotate(s.orbOffset, angle) * staffScale);
                orb.z = z;

                // ---------- ORBE: acende na carga, estoura no disparo, fica aceso enquanto a coluna vive
                var power = fired < 0f ? charge * charge : 1f - 0.75f * fade;
                var live = shown * power;
                var throb = 1f + 0.18f * pulse;
                Place(orbGlow, orb, cell * (1.3f + 1.5f * power) * throb, cell * (1.3f + 1.5f * power) * throb, A(Color.Lerp(s.orbColor, s.outer, Mathf.Clamp01(fired * 6f)), 0.7f * live));
                Place(orbHot, orb, cell * (0.5f + 0.5f * power) * throb, cell * (0.5f + 0.5f * power) * throb, A(X(Color.Lerp(s.orbColor, Color.white, 0.6f), warm), 0.9f * live));
                var halo = cell * (fired < 0f ? 1.5f - 0.8f * charge : 0.8f + 0.25f * pulse) / BombRing;
                Place(orbRing, orb, halo, halo, A(X(Color.Lerp(s.mid, Color.white, 0.4f), hdr), live * (fired < 0f ? charge : 0.7f)));
                Place(orbStar, orb, cell * (0.9f + 1.3f * power) * throb, cell * (0.9f + 1.3f * power) * throb, A(X(Color.white, hdr), 0.85f * live), t * 60f);
                p.PlaceLit(lit, staff, Color.Lerp(s.mid, Color.white, 0.5f), shown * (fired < 0f ? 0.5f * charge : (0.35f + 0.25f * pulse) * (1f - fade)));

                // grãos que convergem para o orbe na carga
                for (var i = 0; i < chargeMotes.Length; i++)
                {
                    var life = 0.22f + 0.16f * Hash(i, 941);
                    var clock = (t - s.appearSeconds) / life + Hash(i, 942);
                    var u = clock - Mathf.Floor(clock);
                    if (t < s.appearSeconds || fired >= 0f) { chargeMotes[i].color = off; continue; }
                    var round = Mathf.FloorToInt(clock);
                    var from = Hash(i, 943 + round) * Mathf.PI * 2f + u * 2.2f;      // entram em curva
                    var far = cell * (1.3f + 0.7f * Hash(i, 944)) * (1f - u) * (1f - u);
                    var grain = cell * 0.13f * (0.5f + 0.8f * Hash(i, 945)) * (0.5f + 0.5f * u);
                    Place(chargeMotes[i], orb + new Vector3(Mathf.Cos(from), Mathf.Sin(from), 0f) * far, grain, grain,
                        A(X(i % 3 == 0 ? Color.white : i % 3 == 1 ? s.mid : s.gold, warm), Smooth(u / 0.15f) * (0.4f + 0.6f * charge)));
                }

                arcs.Begin();
                // eletricidade da arma: fios roxos bem finos que aparecem de vez em quando num trecho do cajado (do cabo ao orbe),
                // atravessam de um lado para o outro e sobem um pouco enquanto duram; presos ao desenho, inclinam junto com ele
                var arcPower = shown * (fade < 1f ? 1f : 0f);
                if (arcPower > 0.02f)
                    for (var i = 0; i < StormBolts; i++)
                    {
                        var window = t / StormBoltSeconds + i * 0.37f;
                        var strike = Mathf.FloorToInt(window);
                        if (Hash(i, 975 + strike) > StormBoltChance) continue;
                        var u = window - strike;
                        var along = Mathf.Lerp(-0.42f, 0.40f, Hash(i, 970 + strike)) + 0.10f * u;
                        var span = (0.14f + 0.16f * Hash(i, 971 + strike)) * (Hash(i, 972 + strike) > 0.5f ? 1f : -1f);
                        var side = (Hash(i, 973 + strike) > 0.5f ? 1f : -1f) * 0.07f;
                        var from = (Vector3)(Rotate(new Vector2(side, along), angle) * staffScale);
                        var to = (Vector3)(Rotate(new Vector2(-side, along + span), angle) * staffScale);
                        arcs.Arc(staffAt + from, staffAt + to, t, 950 + i, arcPower * Mathf.Sin(Mathf.PI * u) * 1.8f, cell, 0.2f * (Hash(i, 974 + strike) - 0.5f), false, 0.85f);
                    }
                arcs.End();

                // ---------- as peças estouram quando a frente da magia passa
                for (var i = 0; i < cells.Count; i++)
                    if (!hitDone[i] && t >= hitAt[i]) { hitDone[i] = true; onHit?.Invoke(i); }
                for (var i = 0; i < cellFlash.Length; i++)
                {
                    var age = t - hitAt[i];
                    var tint = colors != null && i < colors.Count && colors[i].a > 0.5f ? Color.Lerp(colors[i], s.mid, 0.35f) : s.mid;
                    if (!hitDone[i] || age > 0.4f) cellFlash[i].color = cellRing[i].color = cellStar[i].color = off;
                    else
                    {
                        var u = age / 0.4f;
                        Place(cellFlash[i], cells[i], cell * (1f + 0.9f * u), cell * (1f + 0.9f * u), A(tint, 0.8f * (1f - u)));
                        // onda que abre para os lados (achatada): a coluna "empurra" a peça para fora
                        var wide = cell * (0.6f + 1.9f * EaseOut(u)) / BombRing;
                        Place(cellRing[i], cells[i], wide, wide * 0.42f, A(X(Color.Lerp(tint, Color.white, 0.5f), warm), 1f - u));
                        Place(cellStar[i], cells[i], cell * 1.7f * (0.4f + 0.6f * EaseOut(u)), cell * 1.7f * (0.4f + 0.6f * EaseOut(u)), A(X(Color.white, hdr), (1f - u) * (1f - u)), 45f * u);
                    }
                    // fragmentos: saltam para os lados e para cima, levados pela magia
                    for (var k = 0; k < perCell; k++)
                    {
                        var index = i * perCell + k;
                        var life = 0.45f + 0.25f * Hash(index, 961);
                        var u = age / life;
                        if (!hitDone[i] || u >= 1f) { fragments[index].color = off; continue; }
                        var sideways = (k % 2 == 0 ? 1f : -1f) * (0.5f + 0.9f * Hash(index, 962));
                        var where = cells[i] + new Vector3(sideways * cell * EaseOut(u), cell * ((0.5f + 1.1f * Hash(index, 963)) * u - 0.7f * u * u), 0f);
                        var bit = cell * 0.3f * (0.6f + 0.6f * Hash(index, 964)) * (1f - 0.5f * u);
                        Place(fragments[index], where, bit, bit, A(X(Color.Lerp(tint, Color.white, 0.35f), warm), 1f - u * u), 420f * u * sideways);
                    }
                }

                // ---------- COLUNA DE MAGIA
                var beamOn = fired < 0f ? 0f : s.beamAlpha * (1f - Smooth(fade));
                var front = Mathf.Lerp(orb.y, topY, EaseOut(rise));
                // largura: abre num estalo, pulsa enquanto vive e afina até virar um fio
                var girth = fired < 0f ? 0f : (0.35f + 0.65f * EaseOutBack(Mathf.Clamp01(fired / 0.16f))) * (1f + 0.1f * pulse) * (1f - 0.9f * Smooth(fade));
                var half = 0.5f * s.beamWidth * cell * girth;
                var length = Mathf.Max(0.01f, front - orb.y);
                // forma ao longo da coluna: nasce estreita no orbe, engorda e fecha em ponta na frente
                Func<float, float> shape = q => Mathf.Min(1f, 0.25f + q * length / (0.5f * cell)) * Mathf.Clamp01((1f - q) * length / (0.9f * cell));
                Func<float, float> straight = q => orb.x + 0.02f * cell * Mathf.Sin(q * 14f - t * 30f);
                Column(beamOuter, orb.y, front, straight, q => half * 1.9f * shape(q) * (1f + 0.12f * Mathf.Sin(q * 18f - t * 22f)),
                    q => A(s.outer, 0.6f * beamOn));
                Column(beamMid, orb.y, front, straight, q => half * 1.05f * shape(q) * (1f + 0.16f * Mathf.Sin(q * 26f - t * 34f)),
                    q => A(X(Color.Lerp(s.mid, s.outer, 0.5f + 0.5f * Mathf.Sin(q * 9f - t * 12f)), warm), 0.85f * beamOn));
                Column(beamCore, orb.y, front, straight, q => half * 0.42f * shape(q) * (0.85f + 0.3f * pulse),
                    q => A(X(Color.Lerp(s.core, Color.white, 0.5f), hdr), beamOn));

                // fitas douradas em espiral: quando passam "pela frente" ficam largas e claras, "por trás" afinam e apagam
                for (var strand = 0; strand < 2; strand++)
                {
                    var phase = strand * Mathf.PI;
                    Func<float, float> turn = q => q * s.spiralTurns * Mathf.PI * 2f * (length / Mathf.Max(0.01f, topY - orbY)) - t * s.spiralSpeed + phase;
                    Column(strand == 0 ? spiralA : spiralB, orb.y, front,
                        q => orb.x + Mathf.Sin(turn(q)) * half * 1.25f * shape(q),
                        q => cell * 0.085f * girth * shape(q) * (0.45f + 0.55f * (0.5f + 0.5f * Mathf.Cos(turn(q)))),
                        q => A(X(Color.Lerp(s.gold, Color.white, 0.35f * (0.5f + 0.5f * Mathf.Cos(turn(q)))), hdr), s.spiralAlpha * beamOn * (0.25f + 0.75f * (0.5f + 0.5f * Mathf.Cos(turn(q))))));
                }

                // anéis de energia subindo pela coluna
                for (var i = 0; i < rings.Length; i++)
                {
                    var clock = fired / 0.34f + i / (float)Mathf.Max(1, rings.Length);
                    var u = clock - Mathf.Floor(clock);
                    var ringY = Mathf.Lerp(orb.y, topY, u);
                    if (fired < 0f || ringY > front) { rings[i].color = off; continue; }
                    var wide = half * (2.6f + 1.4f * u) / BombRing;
                    Place(rings[i], new Vector3(orb.x, ringY, z), wide, wide * 0.3f, A(X(Color.Lerp(s.mid, s.gold, i % 2), warm), 0.7f * beamOn * Mathf.Sin(u * Mathf.PI)));
                }

                // centelhas: sobem pela coluna enquanto ela vive; quando ela some, soltam-se e caem devagar
                for (var i = 0; i < sparkles.Length; i++)
                {
                    var life = 0.4f + 0.45f * Hash(i, 971);
                    var clock = fired / life + Hash(i, 972);
                    var u = clock - Mathf.Floor(clock);
                    var born = fireAt + (Mathf.Floor(clock) - Hash(i, 972)) * life;
                    if (fired < 0f || born < fireAt - life || born > fadeAt + s.fadeSeconds * 0.4f) { sparkles[i].color = off; continue; }
                    var round = Mathf.FloorToInt(clock);
                    var startY = Mathf.Lerp(orb.y, topY, Hash(i, 973 + round));
                    if (startY > front) { sparkles[i].color = off; continue; }
                    var side = Hash(i, 974 + round) * 2f - 1f;
                    var loose = Smooth(fade);                                         // soltas: param de subir e abrem para os lados
                    var where = new Vector3(orb.x + side * (0.5f * s.beamWidth * cell) * (0.5f + 0.9f * u + 0.8f * loose),
                        startY + cell * (2.4f * u * (1f - loose) - 0.5f * loose * u), z);
                    var grain = cell * (i % 4 == 0 ? 0.34f : 0.13f) * (0.5f + 0.8f * Hash(i, 975)) * (1f - 0.5f * u);
                    var twinkle = 0.55f + 0.45f * Mathf.Sin(t * 38f + i * 1.7f);
                    Place(sparkles[i], where, grain, grain, A(X(i % 3 == 0 ? Color.white : i % 3 == 1 ? s.gold : s.mid, hdr), Smooth(u / 0.1f) * (1f - u) * twinkle), t * 120f + i * 31f);
                }

                // a frente da magia: uma ponta acesa enquanto sobe
                var tipOn = fired < 0f ? 0f : 1f - Smooth((fired - s.riseSeconds) / 0.12f);
                Place(tipGlow, new Vector3(orb.x, front, z), cell * 1.7f, cell * 1.7f, A(s.mid, 0.8f * tipOn));
                Place(tipStar, new Vector3(orb.x, front, z), cell * 2.2f, cell * 2.2f, A(X(Color.white, hdr), tipOn), t * 200f);

                // ---------- DISPARO: clarão no orbe e ondas que abrem para os lados
                if (fired < 0f) { flash.color = baseWave.color = baseWaveOuter.color = off; return; }
                var burst = EaseOut(Mathf.Clamp01(fired / 0.14f));
                Place(flash, orb, cell * (1.2f + 1.6f * burst), cell * (1.2f + 1.6f * burst), A(Color.white, 1f - Smooth(fired / 0.22f)));
                var open = cell * (0.5f + 2.6f * EaseOut(Mathf.Clamp01(fired / 0.34f))) / BombRing;
                Place(baseWave, orb, open, open * 0.45f, A(X(Color.Lerp(s.gold, Color.white, 0.5f), hdr), 1f - Smooth(fired / 0.36f)));
                var openOuter = cell * (0.4f + 3.6f * EaseOut(Mathf.Clamp01(fired / 0.5f))) / BombRing;
                Place(baseWaveOuter, orb, openOuter, openOuter * 0.45f, A(s.outer, 0.85f * (1f - Smooth(fired / 0.52f))));
            }
        }
    }
}
