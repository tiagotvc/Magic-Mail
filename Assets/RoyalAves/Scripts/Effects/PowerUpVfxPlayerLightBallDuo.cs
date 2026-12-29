// União de duas light balls (a bola nova, CosmicOrb): as duas giram rápido uma em volta da outra numa órbita deitada
// (a que passa na frente fica maior, mais perto da tela), com riscos de energia amarelos vindo de fora para dentro o
// tempo todo, até o instante da explosão. Primeiro giram só com a energia; depois aparecem vários raios finos entre
// elas e um anel de energia em volta; então uma puxa a outra, elas se juntam e estouram num clarão amarelo com onda de
// choque. Sem escurecer a tela, sem vórtice e sem tremer a câmera.
// O jogo move as bolas com DoubleBallPlan.Pose e destrói cada peça em DoubleBallPlan.HitTime; aqui ficam as luzes.
// Tudo é desenhado em mistura normal com cor forte: soma de luz some no tabuleiro claro.
using System.Collections.Generic;
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Effects
{
    /// Ajustes da união de duas light balls (tempos em segundos, tamanhos em casas).
    public static class LightBallDuo
    {
        /// Desligado, volta a combinação antiga (vórtice violeta com a tela escura).
        public static bool Enabled = true;
        /// Durante a órbita cada bola faz a torção dela (meia volta e volta ao centro), em laço: segundos de cada ida e volta.
        public static float TwistSeconds = 0.55f;
        /// Os raios entre as duas aparecem desde o começo da órbita (false = só na segunda parte).
        public static bool RaysFromStart = true;
        /// Onde a torção está agora (em voltas do laço), para quem desenha a bola (LightBallSpin).
        public static float TwistPhase;
        public static Sprite TwistNow => LightGlobe.HasArt ? LightGlobe.TwistFrame(Mathf.Repeat(TwistPhase, 1f)) : null;
        /// Velocidade do giro e do puxão: 1 = os tempos abaixo como estão.
        public static float Speed = 1f;
        /// Tempo de UMA volta na primeira parte (só energia) e na segunda (com os raios), e o puxão final, antes de
        /// dividir por Speed.
        public static float Turn1 = 0.45f, Turn2 = 0.4f, Pull = 0.1f;
        /// Quantas voltas em cada parte. É aqui que se alonga ou encurta o giro sem deixar a rotação mais lenta.
        /// O som de energia da união (power-charge-duo, 1,2 s) foi cortado para estes valores; mudando a duração,
        /// recorte de novo (Tools/models3d/Light-Ball/scripts/c_cut.py).
        public static float Turns1 = 1f, Turns2 = 1.5f;
        /// Meia distância entre as bolas na primeira parte e na segunda (elas se afastam quando os raios aparecem).
        public static float Radius1 = 0.85f, Radius2 = 1.4f;
        /// Órbita deitada: quanto achata na vertical (0 = círculo) e quanto a da frente cresce / a de trás diminui.
        public static float Tilt = 0.5f, Depth = 0.2f;
        /// Tamanho das bolas durante a órbita (1 = normal) e quanto incham ao se juntar.
        public static float Scale = 1.12f, MergeSwell = 0.15f;
        /// Riscos de energia: alcance em relação ao da bola sozinha.
        public static float GatherReach = 1.35f;
        /// Raios entre as bolas: um feixe denso pelo meio, feito de troncos grossos e filamentos finos sobrepostos,
        /// cada um quebrado e redesenhado a cada BoltFrame (fora de fase), com ramificações curtas que morrem no ar.
        /// Trunks/Filaments/Branches: quantos de cada. Jag: quanto ziguezagueiam; Spread: quanto se afastam do eixo
        /// (frações da distância entre as bolas). Espessuras em casas.
        public static int Trunks = 3, Filaments = 9, Branches = 6;
        public static float BoltFrame = 0.045f, BoltJag = 0.13f, BoltSpread = 0.11f;
        public static float TrunkCore = 0.06f, TrunkEdge = 0.17f, FilamentWidth = 0.055f, BeamHalo = 1.1f;
        public static Color BoltWhite = new Color(0.97f, 0.99f, 1f), BoltBlue = new Color(0.05f, 0.55f, 1f), BoltPale = new Color(0.62f, 0.88f, 1f);
        /// Anel de energia em volta (raio) e a cor dele.
        public static float RingRadius = 2.2f;
        public static Color RingColor = new Color(1f, 0.60f, 0.05f);
        /// Luz dourada atrás das bolas.
        public static float BackGlow = 5.4f, BackAlpha = 0.55f;
        public static Color BackColor = new Color(1f, 0.80f, 0.25f);
        /// Explosão: tamanho e duração do clarão; tempo que a onda leva até a peça mais distante (é ela que limpa o
        /// tabuleiro), até onde a onda vai além disso, atraso e força da segunda onda, e número de faíscas.
        public static float FlashSize = 8.5f, FlashSeconds = 0.55f, WaveSeconds = 0.26f, WaveBeyond = 1.4f, Wave2Delay = 0.1f, Wave2Alpha = 0.5f;
        public static int Sparks = 14;
        public static Color FlashColor = new Color(1f, 0.80f, 0.12f), FlashCore = new Color(1f, 0.97f, 0.78f);
        /// Sons: a energia carregando (do começo até a explosão) e a explosão. 0 = sem som.
        public static float ChargeVolume = 0.9f, BurstVolume = 1f;

        static float Rate => Mathf.Max(0.1f, Speed);
        /// Duração da primeira parte (só energia), da segunda (com os raios) e do puxão.
        public static float Turn1Seconds => Turn1 * Mathf.Max(0.25f, Turns1) / Rate;
        public static float Turn2Seconds => Turn2 * Mathf.Max(0.25f, Turns2) / Rate;
        public static float PullSeconds => Pull / Rate;
        public static float ExplodeSeconds => Turn1Seconds + Turn2Seconds + PullSeconds;
        /// Duração do que se vê depois da explosão (clarão e ondas).
        public static float BlastSeconds => Mathf.Max(FlashSeconds, Wave2Delay + WaveSeconds * WaveBeyond / 0.85f);
        public static float TotalSeconds => ExplodeSeconds + BlastSeconds + 0.5f;      // folga para o som da explosão terminar

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// Posição e escala das duas bolas "t" segundos depois do início. homeA: onde a primeira bola estava.
        public static void Pose(float t, Vector3 center, Vector3 homeA, float cell, out Vector3 a, out Vector3 b, out float scaleA, out float scaleB, out bool aInFront)
        {
            float turn1 = Turn1Seconds, turn2 = Turn2Seconds;
            var arm = homeA - center; arm.z = 0f;
            float turns, radius, pull = 0f;
            if (t < turn1)
            {
                var p = Mathf.Clamp01(t / turn1);
                turns = Turns1 * p * (0.85f + 0.15f * p);      // arranca um pouco mais devagar
                radius = Mathf.Lerp(arm.magnitude, Radius1 * cell, Smooth(t / 0.15f));
            }
            else if (t < turn1 + turn2)
            {
                var p = (t - turn1) / turn2;
                turns = Turns1 + Turns2 * p;
                radius = Mathf.Lerp(Radius1, Radius2, Smooth((t - turn1) / 0.18f)) * cell;
            }
            else
            {
                pull = Mathf.Clamp01((t - turn1 - turn2) / Mathf.Max(0.01f, PullSeconds));
                turns = Turns1 + Turns2 + 0.04f * pull;
                radius = Radius2 * cell * (1f - pull * pull);      // uma puxa a outra: acelera para o centro
            }
            var angle = Mathf.Atan2(arm.y, arm.x) + Mathf.PI * 2f * turns;
            var lay = Smooth(t / 0.12f);      // sai das casas em círculo e deita aos poucos
            var sin = Mathf.Sin(angle);
            var offset = new Vector3(Mathf.Cos(angle), sin * (1f - Tilt * lay), 0f) * radius;
            a = center + offset; b = center - offset;
            var depth = Depth * lay * sin * Mathf.Clamp01(radius / Mathf.Max(0.001f, Radius1 * cell));      // em cima = longe
            aInFront = sin < 0f;
            var scale = (1f + (Scale - 1f) * Smooth(t / 0.15f)) * (1f + MergeSwell * pull * pull);
            scaleA = scale * (1f - depth); scaleB = scale * (1f + depth);
        }

        /// Segundos depois da explosão em que a onda chega a "distance" do centro.
        public static float HitTime(float distance, float maxRadius) => WaveSeconds * Mathf.Clamp01(distance / Mathf.Max(0.001f, maxRadius));
    }

    public sealed partial class PowerUpVfxPlayer
    {
        // Onda de choque: anel espesso de borda clara com o interior translúcido. O pico fica em ShockEdge do raio.
        const float ShockEdge = 0.84f;
        static Sprite duoShock;
        static Sprite DuoShock => duoShock != null ? duoShock : duoShock = Procedural(256, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 1f) return 0f;
            var inside = r < ShockEdge ? 0.10f + 0.22f * Mathf.Pow(r / ShockEdge, 3f) : 0f;      // interior translúcido, mais cheio perto da borda
            var edge = Gauss(r - ShockEdge, r < ShockEdge ? 0.10f : 0.045f);                    // borda grossa: macia por dentro, firme por fora
            return Mathf.Clamp01(Mathf.Max(inside, edge)) * Mathf.Clamp01((1f - r) / 0.03f);
        });

        sealed class LightBallDuoEffect : Effect
        {
            // cada raio: Segments trechos de ziguezague; cada ramificação: Twig trechos
            const int Segments = 16, Twig = 3;

            public DoubleBallPlan plan; public Transform ballA, ballB;
            float cell; Vector3 center;
            readonly Vector3[] last = new Vector3[2];
            readonly SpriteRenderer[] halo = new SpriteRenderer[2], contact = new SpriteRenderer[2];
            SpriteRenderer backGlow, backRays, ring, beamHalo, beamGlow, flashSoft, flashCore, wave, waveLine, wave2, raysFat, rays;
            SpriteRenderer[] gatherEdge, gatherCore, sparks, trunkEdge, trunkCore, filament, twig, midSpark;
            readonly Vector3[] path = new Vector3[Segments + 1], branch = new Vector3[Twig + 1];
            int trunks, filaments, branches;
            AudioSource charge, burst;
            bool charged, boomed;

            public override void Begin()
            {
                cell = plan.cell; center = plan.center;
                duration = plan.Total;
                LightBallSpin.Sharp = true;      // as duas bolas ficam nítidas na órbita (sem os quadros borrados do giro)
                // as bolas do jogo ficam em -1 (frente) e -2 (trás): o que é "atrás delas" vai de -6 a -3
                backGlow = Add(GlowDot, -6, false);
                backRays = Add(SeekerRaysGlow, -5, false);
                ring = Add(DottedRing, -4, false);
                var count = Mathf.Clamp(EnergyGather.Count, 0, 32);
                gatherEdge = new SpriteRenderer[count]; gatherCore = new SpriteRenderer[count];
                for (var i = 0; i < count; i++) gatherEdge[i] = Add(GlowDot, -4, false);
                for (var i = 0; i < count; i++) gatherCore[i] = Add(GlowDot, -3, false);
                for (var i = 0; i < 2; i++) { halo[i] = Add(GlowDot, -3, false); last[i] = (i == 0 ? ballA : ballB).position; }
                trunks = Mathf.Clamp(LightBallDuo.Trunks, 0, 4); filaments = Mathf.Clamp(LightBallDuo.Filaments, 0, 12);
                branches = trunks > 0 ? Mathf.Clamp(LightBallDuo.Branches, 0, 8) : 0;
                beamHalo = Add(GlowDot, 1, false);
                trunkEdge = new SpriteRenderer[trunks * Segments]; trunkCore = new SpriteRenderer[trunks * Segments];
                filament = new SpriteRenderer[filaments * Segments]; twig = new SpriteRenderer[branches * Twig];
                for (var i = 0; i < trunkEdge.Length; i++) trunkEdge[i] = Add(GlowDot, 2, false);
                for (var i = 0; i < filament.Length; i++) filament[i] = Add(GlowDot, 2, false);
                for (var i = 0; i < twig.Length; i++) twig[i] = Add(GlowDot, 2, false);
                beamGlow = Add(GlowDot, 3);      // soma de luz: o meio do feixe fica quase branco
                for (var i = 0; i < trunkCore.Length; i++) trunkCore[i] = Add(GlowDot, 4, false);
                midSpark = new SpriteRenderer[3];
                for (var i = 0; i < midSpark.Length; i++) midSpark[i] = Add(GlowDot, 4, false);
                for (var i = 0; i < 2; i++) contact[i] = Add(GlowDot, 4, false);
                wave2 = Add(DuoShock, 5, false);
                wave = Add(DuoShock, 6, false);
                waveLine = Add(BombRingLine, 7, false);
                raysFat = Add(SeekerRaysGlow, 7, false);
                rays = Add(SeekerRaysLine, 8, false);
                flashSoft = Add(GlowDot, 9, false);
                flashCore = Add(BombCoreWhite, 10);
                sparks = new SpriteRenderer[Mathf.Clamp(LightBallDuo.Sparks, 0, 24)];
                for (var i = 0; i < sparks.Length; i++) sparks[i] = Add(GlowDot, 10, false);
            }

            protected override void OnRelease()
            {
                LightBallLaserV2.StopSound(charge); LightBallLaserV2.StopSound(burst);
                charge = burst = null;
                LightBallSpin.Sharp = false;
            }

            // Um trecho de raio: de a até b, com a espessura dada, na cor dada (sprite macio: emenda sem degrau).
            static void Segment(SpriteRenderer sr, Vector3 a, Vector3 b, float width, Color color)
            {
                var delta = b - a; delta.z = 0f;
                Place(sr, (a + b) * 0.5f, delta.magnitude * 1.9f + width, width, color, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }

            // Ziguezague de a até b por deslocamento do ponto médio (cada divisão desloca o meio para o lado, com
            // metade da força da anterior), mais uma barriga para o lado ("bow") que separa um raio do outro.
            static void Jagged(Vector3[] points, int count, Vector3 a, Vector3 b, float amplitude, float bow, int seed)
            {
                points[0] = a; points[count] = b;
                var delta = b - a; delta.z = 0f;
                var side = delta.sqrMagnitude > 1e-10f ? new Vector3(-delta.y, delta.x, 0f).normalized : Vector3.up;
                for (var step = count; step > 1; step /= 2)
                {
                    for (var i = step / 2; i < count; i += step)
                        points[i] = (points[i - step / 2] + points[i + step / 2]) * 0.5f + side * ((Hash(seed, i * 31 + step) * 2f - 1f) * amplitude);
                    amplitude *= 0.55f;
                }
                for (var i = 1; i < count; i++) points[i] += side * (bow * Mathf.Sin(Mathf.PI * i / count));
            }

            static Vector3 Turned(Vector3 v, float radians)
            {
                float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
                return new Vector3(v.x * c - v.y * s, v.x * s + v.y * c, 0f);
            }

            static void Off(SpriteRenderer[] set, int from, int count) { for (var i = from; i < from + count; i++) set[i].color = A(Color.white, 0f); }

            public override void Evaluate(float t)
            {
                float turn1 = LightBallDuo.Turn1Seconds, turn2 = LightBallDuo.Turn2Seconds;
                var explodeAt = plan.ExplodeAt;
                var E = t - explodeAt;
                var exploded = E >= 0f;
                var second = LightBallDuo.RaysFromStart ? Smooth((t - 0.1f) / 0.12f) : Smooth((t - turn1) / 0.08f);      // os raios e o anel
                var pull = Mathf.Clamp01((t - turn1 - turn2) / Mathf.Max(0.01f, LightBallDuo.PullSeconds));
                var pre = exploded ? 0f : 1f;
                var rise = Smooth(t / 0.12f);

                // sons: a energia carregando até a explosão, e a explosão
                if (!charged && !exploded) { charged = true; charge = LightBallLaserV2.StartSound(LightBallLaserV2.DuoChargeCut, LightBallDuo.ChargeVolume); }
                if (exploded && !boomed)
                {
                    boomed = true;
                    LightBallSpin.Sharp = false;
                    LightBallLaserV2.StopSound(charge); charge = null;
                    burst = LightBallLaserV2.StartSound(LightBallLaserV2.BurstClip, LightBallDuo.BurstVolume);
                }

                for (var i = 0; i < 2; i++)
                {
                    var follow = i == 0 ? ballA : ballB;
                    if (!exploded && follow != null && follow.gameObject.activeInHierarchy) last[i] = follow.position;
                    // a torção da própria bola (meia volta e centro), nas duas, enquanto orbitam
                    if (!exploded && follow != null)
                    {
                        LightBallDuo.TwistPhase = t / Mathf.Max(0.1f, LightBallDuo.TwistSeconds);
                        var drawn = follow.GetComponent<SpriteRenderer>(); var frame = LightBallDuo.TwistNow;
                        if (drawn != null && frame != null) drawn.sprite = frame;
                    }
                }
                // centro de verdade das duas (o jogo pode ter um deslocamento próprio da peça)
                var middle = exploded ? center : (last[0] + last[1]) * 0.5f;
                middle.z = center.z;

                // luz dourada atrás: um brilho macio e um leque de raios girando devagar
                var breathe = 0.92f + 0.08f * Mathf.Sin(t * 11f);
                var back = LightBallDuo.BackGlow * cell * (0.7f + 0.3f * rise + 0.25f * second) * breathe;
                Place(backGlow, middle, back, back, A(LightBallDuo.BackColor, LightBallDuo.BackAlpha * rise * pre * (0.8f + 0.4f * second)));
                Place(backRays, middle, back * 1.2f, back * 1.2f, A(LightBallDuo.BackColor, 0.9f * LightBallDuo.BackAlpha * rise * pre * (0.6f + 0.4f * second)), t * 40f);

                // energia acumulando: riscos amarelos com miolo claro, de fora para dentro, sem parar até o estouro
                for (var i = 0; i < gatherEdge.Length; i++)
                {
                    EnergyGather.Streak(i, t, out var angle, out var distance, out var length, out var alpha);
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var at = middle + direction * ((distance * LightBallDuo.GatherReach + length * 0.5f) * cell);
                    var width = EnergyGather.Width * cell * (1f + 0.35f * second);
                    var a = alpha * rise * pre;
                    Place(gatherEdge[i], at, length * cell, width, A(EnergyGather.Tint, a), angle * Mathf.Rad2Deg);
                    Place(gatherCore[i], at, length * cell * 0.8f, width * EnergyGather.CoreWidth, A(EnergyGather.Core, a), angle * Mathf.Rad2Deg);
                }

                // cada bola com um halo dourado; mais forte quando os raios aparecem
                for (var i = 0; i < 2; i++)
                {
                    var size = cell * (1.8f + 0.5f * second) * (0.94f + 0.06f * Mathf.Sin(t * 23f + i * 2f));
                    Place(halo[i], last[i], size, size, A(LightBallDuo.BackColor, (0.4f + 0.4f * second) * rise * pre));
                }

                // segunda parte: anel de energia em volta (gira, pulsa e fecha no puxão)
                var ringOn = second * pre;
                var ringSize = 2f * LightBallDuo.RingRadius * cell / BombRing * (1.35f - 0.35f * second) * (1f - 0.6f * pull * pull) * (1f + 0.03f * Mathf.Sin(t * 19f));
                Place(ring, middle, ringSize, ringSize * (1f - 0.25f * LightBallDuo.Tilt), A(LightBallDuo.RingColor, 0.95f * ringOn), -t * 70f);

                // RAIOS entre as duas: um feixe denso pelo eixo. Troncos grossos (miolo branco, borda azul) e filamentos
                // finos, todos quebrados (deslocamento do ponto médio), cada um redesenhado no seu tempo; ramificações
                // curtas saem dos troncos e morrem no ar; halo azul em volta e clarões nos contatos e no meio.
                var bolt = second * pre;
                var span = last[1] - last[0]; span.z = 0f;
                var distanceAB = span.magnitude;
                if (bolt > 0.01f && distanceAB > 0.05f * cell)
                {
                    var along = span / distanceAB;
                    var across = new Vector3(-along.y, along.x, 0f);
                    var edge = Mathf.Min(0.3f * cell, distanceAB * 0.28f);      // sai da borda de cada bola, não do centro
                    var frameTime = Mathf.Max(0.02f, LightBallDuo.BoltFrame);
                    var power = bolt * (1f + 0.25f * pull);
                    var axis = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                    var pulse = 0.85f + 0.15f * Hash(Mathf.FloorToInt(t / frameTime), 7);
                    Place(beamHalo, middle, distanceAB + cell * 0.8f, LightBallDuo.BeamHalo * cell * pulse, A(LightBallDuo.BoltBlue, 0.5f * power), axis);
                    Place(beamGlow, middle, distanceAB * 0.95f, LightBallDuo.BeamHalo * cell * 0.5f * pulse, A(LightBallDuo.BoltPale, 0.6f * power), axis);
                    var total = trunks + filaments;
                    for (var k = 0; k < total; k++)
                    {
                        var isTrunk = k < trunks;
                        var set = isTrunk ? trunkEdge : filament;
                        var first = (isTrunk ? k : k - trunks) * Segments;
                        // cada raio vive pouco: o seu próprio ritmo, fora de fase com os outros
                        var frame = Mathf.FloorToInt(t / (frameTime * (0.75f + 0.6f * Hash(k, 11))) + Hash(k, 12));
                        var seed = 900 + frame * 17 + k * 101;
                        var shown = Hash(seed, 2) < (isTrunk ? 0.95f : 0.8f) ? power * (0.7f + 0.3f * Hash(seed, 3)) : 0f;
                        if (shown <= 0f)
                        {
                            Off(set, first, Segments);
                            if (isTrunk)
                            {
                                Off(trunkCore, first, Segments);
                                for (var j = k; j < branches; j += trunks) Off(twig, j * Twig, Twig);
                            }
                            continue;
                        }
                        var spread = LightBallDuo.BoltSpread * (isTrunk ? 0.6f : 1.5f);
                        float leanA = (Hash(seed, 4) - 0.5f) * 2f, leanB = (Hash(seed, 5) - 0.5f) * 2f;
                        Vector3 from = last[0] + Turned(along, leanA * 0.9f) * edge, to = last[1] - Turned(along, leanB * 0.9f) * edge;
                        from.z = to.z = center.z;
                        Jagged(path, Segments, from, to, LightBallDuo.BoltJag * distanceAB * (isTrunk ? 0.8f : 1.2f) * (0.6f + 0.8f * Hash(seed, 6)), (Hash(seed, 8) - 0.5f) * 2f * spread * distanceAB, seed);
                        var heavy = 0.7f + 0.6f * Hash(seed, 9);
                        for (var i = 0; i < Segments; i++)
                        {
                            var u = (i + 0.5f) / Segments;
                            var thick = (0.35f + 0.65f * Mathf.Sin(Mathf.PI * u)) * heavy * (0.8f + 0.4f * Hash(seed, 40 + i));      // afina nas pontas, irregular
                            if (isTrunk)
                            {
                                Segment(trunkEdge[first + i], path[i], path[i + 1], LightBallDuo.TrunkEdge * cell * thick, A(LightBallDuo.BoltBlue, shown));
                                Segment(trunkCore[first + i], path[i], path[i + 1], LightBallDuo.TrunkCore * cell * thick, A(LightBallDuo.BoltWhite, shown));
                            }
                            else Segment(filament[first + i], path[i], path[i + 1], LightBallDuo.FilamentWidth * cell * thick, A(Color.Lerp(LightBallDuo.BoltPale, LightBallDuo.BoltWhite, Hash(seed, 10)), shown));
                        }
                        if (!isTrunk) continue;
                        // ramificações deste tronco: saem de um ponto dele, abrem para o lado e morrem
                        for (var j = k; j < branches; j += trunks)
                        {
                            var start = 2 + (int)(Hash(seed, 60 + j) * (Segments - 4));
                            var tangent = path[start + 1] - path[start - 1]; tangent.z = 0f;
                            tangent = tangent.sqrMagnitude > 1e-10f ? tangent.normalized : along;
                            if (Hash(seed, 65 + j) < 0.5f) tangent = -tangent;
                            var way = Turned(tangent, (30f + 45f * Hash(seed, 70 + j)) * (Hash(seed, 75 + j) < 0.5f ? -1f : 1f) * Mathf.Deg2Rad);
                            var reachOut = distanceAB * (0.14f + 0.2f * Hash(seed, 80 + j));
                            Jagged(branch, 2, path[start], path[start] + way * reachOut, reachOut * 0.25f, 0f, seed + 211 * (j + 1));
                            var on = Hash(seed, 85 + j) < 0.75f ? shown : 0f;
                            // Jagged trabalha com potências de 2: usa 2 trechos e prolonga o último até a ponta
                            branch[3] = branch[2]; branch[2] = (branch[1] + branch[3]) * 0.5f + across * ((Hash(seed, 90 + j) - 0.5f) * reachOut * 0.2f);
                            for (var i = 0; i < Twig; i++)
                            {
                                var thin = 1f - (i + 0.5f) / Twig;
                                Segment(twig[j * Twig + i], branch[i], branch[i + 1], LightBallDuo.FilamentWidth * cell * (0.4f + 0.8f * thin), A(LightBallDuo.BoltPale, on * (0.4f + 0.6f * thin)));
                            }
                        }
                    }
                    // clarões onde o feixe toca cada bola e faíscas no meio dele
                    var spark = Mathf.FloorToInt(t / frameTime);
                    for (var i = 0; i < 2; i++)
                    {
                        var size = cell * (0.55f + 0.35f * Hash(spark, 120 + i)) * (1f + 0.4f * pull);
                        Place(contact[i], last[i] + (i == 0 ? along : -along) * edge, size, size, A(LightBallDuo.BoltWhite, 0.95f * power));
                    }
                    for (var i = 0; i < midSpark.Length; i++)
                    {
                        var at = Vector3.Lerp(last[0], last[1], 0.25f + 0.5f * Hash(spark, 130 + i)) + across * ((Hash(spark, 140 + i) - 0.5f) * 0.2f * distanceAB);
                        at.z = center.z;
                        var size = cell * (0.25f + 0.3f * Hash(spark, 150 + i));
                        Place(midSpark[i], at, size, size, A(LightBallDuo.BoltWhite, Hash(spark, 160 + i) < 0.7f ? power : 0f));
                    }
                }
                else
                {
                    Off(trunkEdge, 0, trunkEdge.Length); Off(trunkCore, 0, trunkCore.Length); Off(filament, 0, filament.Length); Off(twig, 0, twig.Length);
                    Off(contact, 0, 2); Off(midSpark, 0, midSpark.Length);
                    beamHalo.color = A(Color.white, 0f); beamGlow.color = A(Color.white, 0f);
                }

                // EXPLOSÃO: clarão amarelo forte, raios grossos e curtos, onda de choque larga que passa da borda do
                // tabuleiro e uma segunda onda mais fraca logo atrás.
                var flash = exploded ? Mathf.Clamp01(E / Mathf.Max(0.05f, LightBallDuo.FlashSeconds)) : 0f;
                var open = EaseOut(flash / 0.35f);
                var fade = exploded ? 1f - Smooth((flash - 0.15f) / 0.85f) : 0f;
                var flashSize = LightBallDuo.FlashSize * cell * (0.4f + 0.6f * open);
                Place(flashSoft, center, flashSize, flashSize, A(LightBallDuo.FlashColor, fade));
                Place(flashCore, center, flashSize * 0.6f, flashSize * 0.6f, A(LightBallDuo.FlashCore, exploded ? 1f - Smooth(flash / 0.6f) : 0f));
                var fat = cell * (3f + 3.5f * open);
                Place(raysFat, center, fat, fat, A(LightBallDuo.FlashCore, exploded ? 1f - Smooth(flash / 0.45f) : 0f), -15f);
                Place(rays, center, flashSize * 1.15f, flashSize * 1.15f, A(LightBallDuo.FlashColor, 0.9f * (exploded ? 1f - Smooth(flash / 0.75f) : 0f)), 20f);

                // a onda anda na mesma velocidade em que as peças somem (HitTime) e segue além da última
                var beyond = Mathf.Max(1f, LightBallDuo.WaveBeyond);
                var waveLife = Mathf.Max(0.05f, LightBallDuo.WaveSeconds) * beyond;
                var w = exploded ? Mathf.Clamp01(E / waveLife) : 0f;
                var radius = plan.maxRadius * beyond * w;
                var waveAlpha = exploded ? 1f - Smooth((w - 0.45f) / 0.55f) : 0f;
                Place(wave, center, 2f * radius / ShockEdge, 2f * radius / ShockEdge, A(LightBallDuo.FlashColor, waveAlpha));
                Place(waveLine, center, 2f * radius / BombRing, 2f * radius / BombRing, A(LightBallDuo.FlashCore, waveAlpha));
                var w2 = exploded ? Mathf.Clamp01((E - LightBallDuo.Wave2Delay) / (waveLife / 0.85f)) : 0f;
                var radius2 = plan.maxRadius * beyond * w2;
                Place(wave2, center, 2f * radius2 / ShockEdge, 2f * radius2 / ShockEdge, A(LightBallDuo.FlashColor, w2 > 0f ? LightBallDuo.Wave2Alpha * (1f - Smooth((w2 - 0.4f) / 0.6f)) : 0f));

                for (var i = 0; i < sparks.Length; i++)
                {
                    var angle = (i + Hash(i, 91)) / sparks.Length * Mathf.PI * 2f;
                    var life = 0.7f + 0.3f * Hash(i, 92);
                    var u = exploded ? Mathf.Clamp01(flash / life) : 0f;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var travelled = cell * (0.6f + (2.4f + 1.8f * Hash(i, 93)) * EaseOut(u));
                    Place(sparks[i], center + direction * travelled, cell * 0.55f * (1f - 0.6f * u), cell * 0.12f, A(LightBallDuo.FlashCore, exploded ? 1f - u * u : 0f), angle * Mathf.Rad2Deg);
                }
            }
        }
    }
}
