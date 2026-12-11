// Martelo do Trovão (power-up de uso: destrói uma peça escolhida). Substitui o martelo de quadros (HammerSmashEffect).
//  1. o martelo aparece embaixo, ao lado da peça, com eletricidade em volta;
//  2. carrega: levanta e inclina para trás;
//  3. golpeia a casa e, no mesmo instante, um RAIO cai do céu direto na peça (o raio NÃO passa pelo martelo):
//     canal em ziguezague de dobras secas, miolo branco, halo azul e roxo, ramos que se abrem pelo caminho,
//     e dois repiques de luz no mesmo canal, como raio de verdade;
//  4. a casa RACHA: fendas partem do centro até a borda, acesas por dentro, soltando fachos e grãos de luz para cima;
//     esfriam de branco para azul e roxo e apagam. A peça é destruída no instante do impacto (onImpact).
// Arte: Resources/Boosters/ThorHammer/hammer. Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais).
using System;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class ThorSettings
        {
            [Header("Tempos (segundos)")]
            [Min(0.05f)] public float appearSeconds = 0.2f;
            [Tooltip("Tempo carregando, antes do golpe.")]
            [Min(0.05f)] public float chargeSeconds = 0.36f;
            [Tooltip("Tempo do golpe (do alto até bater na casa).")]
            [Min(0.03f)] public float strikeSeconds = 0.09f;
            [Tooltip("Tempo depois do impacto (rachadura apagando, martelo sumindo).")]
            [Min(0.2f)] public float afterSeconds = 0.85f;
            [Header("Martelo")]
            [Tooltip("Altura do martelo, em casas.")]
            [Min(0.3f)] public float hammerSize = 1.55f;
            [Tooltip("Quanto ele fica acima da peça, em casas.")]
            public float hoverCells = 0.55f;
            [Tooltip("Quanto ele fica para o lado da peça, em casas (negativo = à esquerda).")]
            public float sideCells = -1f;
            [Range(0f, 1f)] public float dimAlpha = 0.5f;
            [Header("Eletricidade em volta do martelo")]
            [Range(0f, 2f)] public float electricAlpha = 0.8f;
            [Range(0, 10)] public int arcs = 6;
            [Tooltip("Grossura das faíscas em volta do martelo (1 = fio fino).")]
            [Range(0.3f, 4f)] public float arcWidth = 1f;
            [Tooltip("Quantas vezes por segundo cada faísca muda de lugar.")]
            [Min(2f)] public float arcRate = 17f;
            public Color electricColor = new Color(0.4f, 0.72f, 1f);
            public Color auraColor = new Color(0.56f, 0.32f, 1f);
            [Header("Raio que cai do céu")]
            [Tooltip("Grossura do raio (1 = padrão).")]
            [Range(0.3f, 4f)] public float boltWidth = 1f;
            [Tooltip("Halo em volta do raio (1 = padrão).")]
            [Range(0f, 3f)] public float boltGlow = 1f;
            [Tooltip("Quanto o canal do raio serpenteia, em casas.")]
            [Range(0f, 1.5f)] public float boltJag = 0.5f;
            [Tooltip("Quanto o raio vem inclinado: desvio do topo, em casas.")]
            [Range(0f, 4f)] public float boltLean = 1.6f;
            [Tooltip("Tempo que o raio leva para descer do céu até a peça.")]
            [Min(0.01f)] public float leaderSeconds = 0.06f;
            [Tooltip("Tempo total do raio aceso (com os repiques).")]
            [Min(0.1f)] public float boltSeconds = 0.42f;
            [Tooltip("Ramos que se abrem do canal principal.")]
            [Range(0, 6)] public int branches = 5;
            public Color boltColor = new Color(0.42f, 0.66f, 1f);
            public Color boltOuter = new Color(0.55f, 0.28f, 1f);
            [Header("Rachadura acesa na casa")]
            [Range(3, 10)] public int crackCount = 7;
            [Tooltip("Até onde as fendas vão (1 = até a borda da casa).")]
            [Range(0.4f, 1.4f)] public float crackReach = 1f;
            [Range(0.2f, 3f)] public float crackWidth = 1f;
            [Tooltip("Tempo que a rachadura fica acesa.")]
            [Min(0.1f)] public float crackSeconds = 0.8f;
            public Color crackColor = new Color(0.5f, 0.82f, 1f);
            [Tooltip("Fachos de luz que sobem das fendas.")]
            [Range(0, 12)] public int lightShafts = 8;
            [Range(0f, 1.5f)] public float shaftAlpha = 0.6f;
            [Tooltip("Grãos de luz que sobem das fendas.")]
            [Range(0, 24)] public int lightMotes = 14;
            [Header("Impacto")]
            [Min(0)] public float flashSize = 1.9f;
            [Min(0)] public float ringSize = 1.9f;
            [Range(0, 24)] public int shardCount = 10;
            [Range(0, 24)] public int sparkCount = 14;
        }

        [Header("Martelo do Trovão (power-up de uso)")]
        public ThorSettings thor = new ThorSettings();

        static Sprite thorSprite; static bool thorLoaded;

        /// A arte do martelo, com 1 unidade de altura. null = arte ausente.
        static Sprite ThorSprite
        {
            get
            {
                if (thorSprite != null || thorLoaded) return thorSprite;
                thorLoaded = true;
                var texture = Resources.Load<Texture2D>("Boosters/ThorHammer/hammer");
                if (texture == null) return null;
                thorSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.height, 0, SpriteMeshType.FullRect);
                thorSprite.hideFlags = HideFlags.HideAndDontSave;
                return thorSprite;
            }
        }

        /// Martelo do Trovão na peça em "target". onImpact é chamado uma vez, no instante em que o raio acerta.
        /// Devolve a duração total (0 = arte ausente; aí nada toca e onImpact não é chamado).
        public float PlayThor(Vector3 target, Color pieceColor, float cell, Action onImpact, bool dimScreen = true)
        {
            if (ThorSprite == null) return 0f;
            // sons: a carga agora e o trovão no golpe
            BoosterSounds.Play(BoosterSounds.ThorCharge);
            var thorImpact = onImpact;
            onImpact = () => { BoosterSounds.Play(BoosterSounds.ThorStrike); thorImpact?.Invoke(); };
            var effect = new ThorEffect { target = target, pieceColor = Normalize(pieceColor), cell = cell, onImpact = onImpact, dimScreen = dimScreen };
            Launch(effect);
            return effect.duration;
        }

        sealed class ThorEffect : Effect
        {
            public Vector3 target; public Color pieceColor; public float cell; public Action onImpact; public bool dimScreen;
            ThorSettings s;
            SpriteRenderer dim, aura, auraHot, hammer, lit, skyGlow, cellGlow, flash, hot, ring, ringOuter, star;
            SpriteRenderer[] sparks, shafts, motes;
            Shard[] shards = new Shard[0];
            Ribbon[] sparkGlow, sparkCore;
            Ribbon boltHalo, boltGlow, boltCore;
            Ribbon[] branches, crackGlow, crackCore;
            Vector3 sky;
            float strikeAt, impactAt, boltStart;
            int cracks;
            bool hit;
            static readonly Vector3[] tracePoints = new Vector3[RibbonSegments + 1];

            public override void Begin()
            {
                s = player.thor;
                strikeAt = s.appearSeconds + s.chargeSeconds;
                impactAt = strikeAt + s.strikeSeconds;
                boltStart = impactAt - s.leaderSeconds;
                duration = impactAt + Mathf.Max(s.afterSeconds, s.crackSeconds + 0.05f);
                var cam = player.ViewCam;
                var top = cam != null ? cam.transform.position.y + cam.orthographicSize + cell : target.y + 9f * cell;
                var seed = Mathf.RoundToInt(target.x * 31f + target.y * 17f);
                sky = new Vector3(target.x + (Hash(seed, 869) - 0.5f) * 2f * s.boltLean * cell, top, target.z);

                dim = Add(Solid, -2, false);
                cellGlow = Add(CellGlow, 5);
                cracks = s.crackCount;
                crackGlow = new Ribbon[cracks]; crackCore = new Ribbon[cracks];
                for (var i = 0; i < cracks; i++) crackGlow[i] = player.MakeRibbon("Rachadura (luz)", 6, objects);
                for (var i = 0; i < cracks; i++) crackCore[i] = player.MakeRibbon("Rachadura", 7, objects);
                shafts = new SpriteRenderer[s.lightShafts];
                for (var i = 0; i < shafts.Length; i++) shafts[i] = Add(GlowDot, 8);
                motes = new SpriteRenderer[s.lightMotes];
                for (var i = 0; i < motes.Length; i++) motes[i] = Add(i % 3 == 0 ? CrossStar : GlowDot, 8);
                skyGlow = Add(GlowDot, 8);
                boltHalo = player.MakeRibbon("Raio (halo roxo)", 9, objects);
                branches = new Ribbon[s.branches];
                for (var i = 0; i < branches.Length; i++) branches[i] = player.MakeRibbon("Raio (ramo)", 10, objects);
                boltGlow = player.MakeRibbon("Raio (halo azul)", 10, objects);
                boltCore = player.MakeRibbon("Raio (miolo)", 11, objects);
                hot = Add(GlowDot, 11);
                ringOuter = Add(BombRingMagenta, 11);
                ring = Add(BombRingLine, 12);
                flash = Add(BombCoreWhite, 13);
                star = Add(CrossStar, 13);
                sparks = new SpriteRenderer[s.sparkCount];
                for (var i = 0; i < sparks.Length; i++) sparks[i] = Add(GlowDot, 13);
                if (player.Fragment(0) != null)
                {
                    shards = new Shard[s.shardCount];
                    for (var i = 0; i < shards.Length; i++)
                    {
                        var angle = (i + Hash(i, 801)) / shards.Length * Mathf.PI * 2f;
                        shards[i] = new Shard
                        {
                            sr = Add(player.Fragment(i), 14, false), origin = target,
                            velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) + 0.5f) * (2.2f + 2.6f * Hash(i, 802)),
                            spin = (Hash(i, 803) - 0.5f) * 800f, size = 0.14f * (0.6f + 0.9f * Hash(i, 804)),
                            life = 0.5f * (0.75f + 0.5f * Hash(i, 805)), delay = impactAt + 0.01f,
                            color = Hash(i, 806) < 0.3f ? Color.Lerp(s.crackColor, Color.white, 0.5f) : Color.Lerp(pieceColor, Color.white, 0.2f),
                        };
                    }
                }
                aura = Add(GlowDot, 15);
                auraHot = Add(GlowDot, 15);
                hammer = Add(ThorSprite, 16, false);
                lit = Add(GlowDot, 17);
                sparkGlow = new Ribbon[s.arcs]; sparkCore = new Ribbon[s.arcs];
                for (var i = 0; i < s.arcs; i++) { sparkGlow[i] = player.MakeRibbon("Faísca do martelo (halo)", 18, objects); sparkCore[i] = player.MakeRibbon("Faísca do martelo", 19, objects); }
            }

            // Ziguezague: pontos sorteados ligados por RETAS (dobras secas, como o canal de um raio), em quatro escalas.
            static float Zig(float x, int seed)
            {
                var i = Mathf.FloorToInt(x);
                return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), x - i) * 2f - 1f;
            }

            internal static float Wander(float q, int seed) => Zig(q * 3.3f, seed) + 0.5f * Zig(q * 9f, seed + 1) + 0.26f * Zig(q * 21f, seed + 2) + 0.12f * Zig(q * 40f, seed + 3);

            /// Ponto do caminho de a até b, serpenteando para os lados. pinStart: preso na saída (ramo, fenda); senão, preso na chegada (raio).
            static Vector3 Jagged(Vector3 a, Vector3 b, float q, int seed, float amp, bool pinStart)
            {
                var d = b - a;
                var n = new Vector3(-d.y, d.x, 0f).normalized;
                var hold = pinStart ? Mathf.Min(1f, q * 5f) : Mathf.Min(1f, (1f - q) * 6f);
                return Vector3.Lerp(a, b, q) + n * (amp * hold * Wander(q, seed));
            }

            /// Desenha a fita ao longo de "path", com meia largura e cor por ponto (q: 0 no começo, 1 no fim).
            internal static void Trace(Ribbon ribbon, Func<float, Vector3> path, Func<float, float> half, Func<float, Color> tint)
            {
                for (var k = 0; k <= RibbonSegments; k++) tracePoints[k] = path(k / (float)RibbonSegments);
                for (var k = 0; k <= RibbonSegments; k++)
                {
                    var q = k / (float)RibbonSegments;
                    var along = tracePoints[Mathf.Min(k + 1, RibbonSegments)] - tracePoints[Mathf.Max(k - 1, 0)];
                    var n = new Vector3(-along.y, along.x, 0f).normalized * half(q);
                    ribbon.v[2 * k] = tracePoints[k] - n; ribbon.v[2 * k + 1] = tracePoints[k] + n;
                    var col = tint(q); col.a = Mathf.Clamp01(col.a);
                    ribbon.c[2 * k] = col; ribbon.c[2 * k + 1] = col;
                }
                ribbon.mesh.vertices = ribbon.v; ribbon.mesh.colors = ribbon.c;
            }

            Vector3 Channel(float q) => Jagged(sky, target, q, 870, s.boltJag * cell, false);

            /// Luz do raio: fraca enquanto desce; no impacto estoura e decai, com dois repiques no mesmo canal.
            float Stroke(float since)
            {
                if (since < 0f) return 0f;
                var landed = since - s.leaderSeconds;
                if (landed < 0f) return 0.5f;
                var v = Mathf.Exp(-landed * 11f);
                if (landed > 0.11f) v = Mathf.Max(v, 0.8f * Mathf.Exp(-(landed - 0.11f) * 14f));
                if (landed > 0.19f) v = Mathf.Max(v, 0.6f * Mathf.Exp(-(landed - 0.19f) * 16f));
                return v * (1f - Smooth((since - s.boltSeconds * 0.7f) / (s.boltSeconds * 0.3f)));
            }

            /// Fenda "i": do centro da casa até a borda (a casa é quadrada: o alcance muda com a direção).
            Vector3 Crack(int i, float q)
            {
                var direction = (i + 0.6f * Hash(i, 841)) / cracks * Mathf.PI * 2f + 0.4f;
                var c = Mathf.Cos(direction); var n = Mathf.Sin(direction);
                var edge = 0.5f / Mathf.Max(Mathf.Abs(c), Mathf.Abs(n));
                var reach = edge * s.crackReach * cell * (0.72f + 0.28f * Hash(i, 842));
                return Jagged(target, target + new Vector3(c * reach, n * reach, 0f), q, 850 + i * 5, 0.1f * cell, true);
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var off = A(Color.white, 0f);
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);
                var appear = Mathf.Clamp01(t / s.appearSeconds);
                var charge = Mathf.Clamp01((t - s.appearSeconds) / s.chargeSeconds);
                var strike = Mathf.Clamp01((t - strikeAt) / s.strikeSeconds);
                var after = t - impactAt;                                    // segundos depois do impacto (negativo antes)
                var leave = Smooth((after - 0.2f) / 0.3f);                   // o martelo some depois do golpe
                var shown = Smooth(t / 0.08f) * (1f - leave);

                PlaceDim(dim, p.ViewCam, target.z, (dimScreen ? s.dimAlpha : 0f) * Smooth(t / 0.15f) * (1f - Smooth((after - 0.25f) / 0.45f)));

                // ---------- MARTELO: embaixo, ao lado da peça. Levanta e inclina para trás carregando; golpeia a casa.
                var size = s.hammerSize * cell * (0.25f + 0.75f * EaseOutBack(appear));
                var swing = strike * strike;
                var angle = Mathf.Lerp(0f, 34f, Smooth(charge));
                angle = Mathf.Lerp(angle, -62f, swing);
                if (after > 0f) angle = -62f + 16f * Smooth(after / 0.16f);                       // quica de volta
                var hover = target + new Vector3(s.sideCells * cell, s.hoverCells * cell, 0f);
                hover += new Vector3(-0.12f, 0.34f, 0f) * (cell * Smooth(charge) * (1f - swing));  // sobe pegando impulso
                hover += new Vector3(0.36f, -0.3f, 0f) * (cell * swing);                           // desce na casa
                hover += new Vector3(0.02f * Mathf.Sin(t * 80f), 0f, 0f) * (cell * charge * (1f - strike));
                Place(hammer, hover, size, size, A(Color.white, shown), angle);
                var stroke = Stroke(t - boltStart);
                p.PlaceLit(lit, hammer, Color.Lerp(s.electricColor, Color.white, 0.6f), shown * Mathf.Max(0.22f * charge, 0.75f * stroke));
                var energy = (0.3f + 0.7f * charge) * shown * (1f - 0.6f * Smooth(after / 0.2f));
                var breathe = 1f + 0.08f * Mathf.Sin(t * 11f);
                Place(aura, hover, size * 1.7f * breathe, size * 1.7f * breathe, A(s.auraColor, 0.3f * energy));
                Place(auraHot, hover, size * 1.1f * breathe, size * 1.1f * breathe, A(X(Color.Lerp(s.electricColor, Color.white, 0.3f), warm), 0.25f * energy * (0.6f + 0.4f * Mathf.Sin(t * 23f))));
                // FAÍSCAS: fios finos de eletricidade que saltam pela superfície do martelo. Cada um nasce num lugar, dura um
                // instante e reaparece em outro (como estática de verdade), em vez de arcos grossos girando em volta.
                for (var i = 0; i < sparkCore.Length; i++)
                {
                    var beat = t * s.arcRate * (0.8f + 0.4f * Hash(i, 811)) + i * 0.37f;
                    var slot = Mathf.FloorToInt(beat); var age = beat - slot;
                    var glowing = energy > 0.02f && Hash(i, slot * 3 + 5) < 0.35f + 0.45f * charge ? s.electricAlpha * energy * (1f - 0.75f * age) : 0f;
                    var a0 = Hash(i, slot * 3 + 1) * Mathf.PI * 2f;
                    var a1 = a0 + (0.45f + 0.8f * Hash(i, slot * 3 + 2)) * (i % 2 == 0 ? 1f : -1f);
                    var r0 = size * (0.2f + 0.2f * Hash(i, slot * 3 + 3)); var r1 = size * (0.3f + 0.24f * Hash(i, slot * 3 + 4));
                    var from = hover + new Vector3(Mathf.Cos(a0) * r0 * 0.8f, Mathf.Sin(a0) * r0, 0f);
                    var to = hover + new Vector3(Mathf.Cos(a1) * r1 * 0.8f, Mathf.Sin(a1) * r1, 0f);
                    var gap = to - from; var across = new Vector3(-gap.y, gap.x, 0f) * 0.2f;
                    var seed = 820 + i * 11 + slot * 7;
                    Func<float, Vector3> path = q => Vector3.Lerp(from, to, q) + across * (Mathf.Min(1f, Mathf.Min(q, 1f - q) * 5f) * Wander(q, seed));
                    Trace(sparkGlow[i], path, q => 0.03f * cell * s.arcWidth * Mathf.Sin(Mathf.PI * q), q => A(Color.Lerp(s.electricColor, s.auraColor, 0.3f), 0.7f * glowing));
                    Trace(sparkCore[i], path, q => 0.01f * cell * s.arcWidth * (0.35f + 0.65f * Mathf.Sin(Mathf.PI * q)), q => A(X(Color.Lerp(Color.white, s.electricColor, 0.15f), hdr), glowing));
                }

                // ---------- RAIO DO CÉU: desce direto na peça. Canal fixo (o mesmo desenho do começo ao fim), luz que estoura e repica.
                var since = t - boltStart;
                var front = Mathf.Clamp01(since / s.leaderSeconds);          // até onde o raio já desceu
                var thick = s.boltWidth * cell * (0.6f + 0.4f * stroke);
                Func<float, float> reveal = q => since < 0f ? 0f : Mathf.Clamp01((front - q) * 30f + 1f);
                Trace(boltHalo, Channel, q => 0.42f * thick * s.boltGlow * (0.8f + 0.2f * Mathf.Sin(q * 30f + t * 40f)), q => A(s.boltOuter, 0.6f * stroke * reveal(q)));
                Trace(boltGlow, Channel, q => 0.15f * thick * s.boltGlow, q => A(X(Color.Lerp(s.boltColor, s.boltOuter, 0.25f + 0.25f * Mathf.Sin(q * 12f)), warm), 0.95f * stroke * reveal(q)));
                Trace(boltCore, Channel, q => 0.05f * thick, q => A(X(Color.Lerp(Color.white, s.boltColor, 0.12f), hdr), Mathf.Min(1f, 1.7f * stroke) * reveal(q)));
                // ramos: abrem do canal quando a frente passa; só acendem na descida e no primeiro clarão
                var branchLight = since < 0f ? 0f : since < s.leaderSeconds ? 0.7f : Mathf.Exp(-(since - s.leaderSeconds) * 9f);
                var down = (target - sky).normalized;
                for (var i = 0; i < branches.Length; i++)
                {
                    var from = 0.12f + 0.66f * (i + Hash(i, 881)) / branches.Length;
                    var start = Channel(from);
                    var turn = (i % 2 == 0 ? 1f : -1f) * (24f + 34f * Hash(i, 882)) * Mathf.Deg2Rad;
                    var dir = new Vector3(down.x * Mathf.Cos(turn) - down.y * Mathf.Sin(turn), down.x * Mathf.Sin(turn) + down.y * Mathf.Cos(turn), 0f);
                    var end = start + dir * (cell * (1.1f + 1.7f * Hash(i, 883)));
                    var grown = Mathf.Clamp01((front - from) / 0.3f);
                    var seedOf = 885 + i * 5;
                    Trace(branches[i], q => Jagged(start, end, q, seedOf, 0.2f * cell, true), q => 0.07f * thick * (1f - 0.8f * q),
                        q => A(X(Color.Lerp(Color.white, s.boltColor, 0.3f + 0.5f * q), warm), branchLight * (1f - q) * (q <= grown ? 1f : 0f)));
                }
                // clarão do ar em volta do canal
                var middle = (sky + target) * 0.5f; var span = sky - target;
                Place(skyGlow, middle, cell * 3.2f * s.boltGlow, span.magnitude * 1.15f, A(Color.Lerp(s.boltOuter, s.boltColor, 0.35f), 0.3f * stroke * front),
                    Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg - 90f);

                // ---------- IMPACTO
                if (after < 0f)
                {
                    cellGlow.color = flash.color = hot.color = ring.color = ringOuter.color = star.color = off;
                    for (var i = 0; i < sparks.Length; i++) sparks[i].color = off;
                    for (var i = 0; i < shafts.Length; i++) shafts[i].color = off;
                    for (var i = 0; i < motes.Length; i++) motes[i].color = off;
                    for (var i = 0; i < shards.Length; i++) shards[i].sr.color = off;
                    for (var i = 0; i < cracks; i++) { Trace(crackGlow[i], q => target, q => 0f, q => off); Trace(crackCore[i], q => target, q => 0f, q => off); }
                    return;
                }
                if (!hit) { hit = true; var call = onImpact; onImpact = null; call?.Invoke(); }

                var burst = EaseOut(Mathf.Clamp01(after / 0.14f));
                var flashSize = s.flashSize * cell * (0.55f + 0.6f * burst);
                Place(flash, target, flashSize, flashSize, A(Color.white, 1f - Smooth(after / 0.2f)));
                Place(star, target, flashSize * 1.6f, flashSize * 1.6f, A(X(Color.Lerp(s.boltColor, Color.white, 0.6f), hdr), 0.9f * (1f - Smooth(after / 0.26f))), 22f + after * 60f);
                Place(hot, target, cell * 3f, cell * 3f, A(Color.Lerp(s.boltColor, s.boltOuter, 0.5f), 0.4f * (1f - Smooth(after / 0.5f)) + 0.35f * stroke));
                var wave = s.ringSize * cell * (0.25f + 0.75f * EaseOut(Mathf.Clamp01(after / 0.3f))) / BombRing;
                Place(ring, target, wave, wave, A(X(Color.Lerp(s.boltColor, Color.white, 0.5f), hdr), 1f - Smooth(after / 0.32f)));
                var waveOuter = s.ringSize * 1.3f * cell * (0.2f + 0.8f * EaseOut(Mathf.Clamp01(after / 0.42f))) / BombRing;
                Place(ringOuter, target, waveOuter, waveOuter, A(s.boltOuter, 0.8f * (1f - Smooth(after / 0.45f))));

                // RACHADURA ACESA: fendas do centro à borda da casa. Abrem num estalo, brancas de quentes; esfriam para azul e roxo.
                // Repicam junto com o raio e apagam devagar. A casa brilha por baixo e a luz escapa para cima pelas fendas.
                var open = EaseOut(Mathf.Clamp01(after / 0.08f));
                var heat = 1f - Smooth(after / Mathf.Max(0.15f, s.crackSeconds));               // 1 = recém-aberta
                var lightUp = Mathf.Clamp01(heat * (0.78f + 0.22f * Mathf.Sin(after * 24f)) + 0.5f * stroke * heat);
                var hotColor = heat > 0.5f ? Color.Lerp(s.crackColor, Color.white, (heat - 0.5f) * 2f) : Color.Lerp(s.boltOuter, s.crackColor, heat * 2f);
                Place(cellGlow, target, cell * 1.1f, cell * 1.1f, A(Color.Lerp(s.crackColor, s.boltOuter, 0.4f), 0.85f * lightUp));
                for (var i = 0; i < cracks; i++)
                {
                    var index = i;
                    var widthHere = s.crackWidth * cell * (0.75f + 0.5f * Hash(i, 844));
                    Func<float, Vector3> path = q => Crack(index, q * open);
                    Trace(crackGlow[i], path, q => 0.11f * widthHere * Mathf.Pow(1f - q, 0.6f), q => A(Color.Lerp(s.crackColor, s.boltOuter, 0.3f + 0.5f * (1f - heat)), 0.8f * lightUp));
                    Trace(crackCore[i], path, q => 0.034f * widthHere * Mathf.Pow(1f - q, 0.8f), q => A(X(hotColor, hdr), lightUp));
                }
                // fachos de luz subindo das fendas
                for (var i = 0; i < shafts.Length; i++)
                {
                    var root = Crack(i % cracks, 0.2f + 0.7f * Hash(i, 846));
                    var grow = EaseOut(Mathf.Clamp01((after - 0.02f * i) / 0.16f));
                    var tall = cell * (0.55f + 0.85f * Hash(i, 847)) * grow * (0.6f + 0.4f * heat);
                    var flicker = 0.7f + 0.3f * Mathf.Sin(after * 31f + i * 2.1f);
                    PlaceStreak(shafts[i], root + Vector3.up * (tall * 0.45f), Vector3.up, tall, cell * 0.2f, A(X(Color.Lerp(s.crackColor, Color.white, 0.4f * heat), warm), s.shaftAlpha * lightUp * flicker));
                }
                // grãos de luz que escapam e sobem
                for (var i = 0; i < motes.Length; i++)
                {
                    var life = 0.4f + 0.35f * Hash(i, 851);
                    var clock = after / life + Hash(i, 852);
                    var u = clock - Mathf.Floor(clock);
                    var round = Mathf.FloorToInt(clock);
                    var born = after - u * life;
                    if (born < 0f || born > s.crackSeconds * 0.75f) { motes[i].color = off; continue; }
                    var root = Crack((i + round) % cracks, 0.15f + 0.8f * Hash(i, 853 + round));
                    var where = root + new Vector3(0.12f * cell * Mathf.Sin(u * 7f + i), cell * 1.15f * u, 0f);
                    var grain = cell * (i % 3 == 0 ? 0.26f : 0.11f) * (0.6f + 0.7f * Hash(i, 854)) * (1f - 0.5f * u);
                    Place(motes[i], where, grain, grain, A(X(i % 2 == 0 ? Color.white : s.crackColor, warm), Smooth(u / 0.12f) * (1f - u)), after * 140f + i * 40f);
                }

                // faíscas elétricas saltando da casa
                for (var i = 0; i < sparks.Length; i++)
                {
                    var life = 0.28f + 0.22f * Hash(i, 861);
                    var u = after / life;
                    if (u >= 1f) { sparks[i].color = off; continue; }
                    var direction = (i + Hash(i, 862)) / sparks.Length * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(direction), Mathf.Sin(direction), 0f);
                    var at = target + dir * (cell * (0.25f + (0.9f + 0.7f * Hash(i, 863)) * EaseOut(u)));
                    PlaceStreak(sparks[i], at, dir, cell * 0.4f * (1f - 0.6f * u), cell * 0.09f, A(X(i % 3 == 0 ? Color.white : i % 3 == 1 ? s.boltColor : s.boltOuter, hdr), 1f - u * u));
                }
                for (var i = 0; i < shards.Length; i++) UpdateShard(shards[i], t, cell, 6f);
            }
        }
    }
}
