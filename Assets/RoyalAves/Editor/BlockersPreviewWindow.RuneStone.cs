// Royal Magic/Blockers, aba Only Boosters > Pedra rúnica: bloco de pedra lilás 1x1 com uma runa ciano que brilha.
// Só power-up quebra (2 golpes); combinação ao lado não faz nada, só um brilho rápido na runa e um "toc" de pedra.
// Golpe 1: pancada seca, poeira e grãos saindo do ponto do golpe, umas pedrinhas lascando, tremidinha, e a rachadura
// se espalhando a partir do ponto do golpe (~0,1 s); a runa fica piscando, instável, e vaza luz pelas rachaduras.
// Golpe 2: a luz enche as rachaduras (~0,2 s, feixes saindo por elas), clarão curto, e a pedra se parte em pedaços de
// verdade (cortados da arte rachada seguindo as rachaduras, com a face da quebra mais escura): uns grandes, vários
// médios e muitas pedrinhas, voando com gravidade, giro conforme o tamanho e quique logo abaixo da casa; nuvens de
// poeira lilás-acinzentada e lascas da runa ainda acesas. Por enquanto só existe neste preview: sem tipo de casa,
// prefab nem fase.
//
// Arte: Art/Obstacles/OnlyBoosters/RuneStone (recortada da imagem do usuário, original em Source~). As máscaras
// rune-stone-glyph*.png (a runa, pela cor ciano) e rune-stone-cracks*.png (diferença entre a pedra intacta e a rachada)
// fazem o brilho. Sons gravados (CC0): ver Resources/Audio/Blockers/CREDITS.txt.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int RuneStoneGoal = 16;
        const string RsArtFolder = "Assets/RoyalAves/Art/Obstacles/OnlyBoosters/RuneStone/";
        static readonly string[] BoosterKinds = { "Runa (jogo)", "Pedra rúnica", "Cofre de livros" };
        static readonly Vector2Int[] RsCells = { new Vector2Int(2, 2), new Vector2Int(5, 2), new Vector2Int(2, 5), new Vector2Int(5, 5) };
        public const string SndRsImmune = "Audio/Blockers/rune_stone_immune", SndRsCrack = "Audio/Blockers/rune_stone_crack", SndRsBurst = "Audio/Blockers/rune_stone_burst";

        // ---- ajustes (valem até a próxima recompilação)
        static float RsFit = 0.95f, RsPulse = 2.2f, RsGlowMin = 0.45f, RsGlowMax = 0.85f, RsCrackLeak = 0.45f;
        static float RsCharge = 0.2f, RsChunkSpeed = 4.2f, RsChunkLife = 0.9f, RsFlicker = 0.7f, RsCrackSpread = 0.1f;
        static float RsDustAmount = 1f, RsGravity = 18f, RsBounce = 0.35f;
        static Color RsCyan = new Color(0.35f, 0.95f, 1f), RsDust = new Color(0.62f, 0.58f, 0.70f), RsStone = new Color(0.58f, 0.55f, 0.78f);
        static float VolRsImmune = 0.6f, VolRsCrack = 0.8f, VolRsBurst = 0.8f;

        sealed class RuneStone { public Vector2Int cell; public int hits; public float hitAt = -10f, immuneAt = -10f, breakAt = -10f; public bool burst; }
        sealed class RsChunk { public int piece; public Vector2 at, speed; public float angle, spin, age, ground; public int bounces; }

        int boosterKind;
        Vector2 rsScroll;
        readonly List<RuneStone> rsStones = new List<RuneStone>();
        readonly List<RsChunk> rsChunks = new List<RsChunk>();
        readonly List<SmokePuff> rsPuffs = new List<SmokePuff>();
        [System.NonSerialized] Texture2D rsIntact, rsCracked, rsGlyph, rsGlyphCracked, rsGlyphGlow, rsCracks, rsCracksGlow, rsCrackLines;
        [System.NonSerialized] Texture2D[] rsDustArt;
        [System.NonSerialized] Sprite rsIcon;
        [System.NonSerialized] Texture2D[] rsPieces;
        [System.NonSerialized] Vector2[] rsPieceCentre;      // centro de cada pedaço (0..1, y para baixo)
        [System.NonSerialized] float[] rsPieceSize;          // tamanho (0..1, raiz da fração da área)
        [System.NonSerialized] bool[] rsPieceRune;           // pedaço com um pedaço da runa (continua aceso um pouco)
        [System.NonSerialized] Vector2[] rsCrackPoints;      // pontos ao longo das rachaduras (0..1, y para baixo), de onde sai a luz
        [System.NonSerialized] Vector2 rsImpact = new Vector2(0.45f, 0.6f);      // onde o golpe 1 acerta (encontro das rachaduras)

        void LoadRuneStoneArt()
        {
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(RsArtFolder + "rune-stone-" + n + ".png");
            rsIntact = T("intact"); rsCracked = T("cracked"); rsGlyph = T("glyph"); rsGlyphCracked = T("glyph-cracked");
            rsGlyphGlow = T("glyph-glow"); rsCracks = T("cracks"); rsCracksGlow = T("cracks-glow");
            rsIcon = LoadSpriteAt(RsArtFolder + "rune-stone-icon.png");
            if (rsDustArt == null || rsDustArt.Length != 3 || rsDustArt[0] == null) rsDustArt = new[] { DustCloud(0), DustCloud(1), DustCloud(2) };
            CutRuneStone();
        }

        void ResetRuneStone()
        {
            rsStones.Clear(); rsChunks.Clear(); rsPuffs.Clear(); flyers.RemoveAll(f => f.kind == RuneStoneGoal);
            foreach (var c in RsCells) rsStones.Add(new RuneStone { cell = c });
            goalLeft[RuneStoneGoal] = rsStones.Count;
        }

        RuneStone RsAt(int col, int row) => rsStones.Find(s => s.cell.x == col && s.cell.y == row && !s.burst);
        bool RsCovers(int col, int row) => RsAt(col, row) != null;
        Vector2 RsCentre(RuneStone s) => new Vector2(s.cell.x + 0.5f, s.cell.y + 0.5f);
        Vector2 RsLocal(RuneStone s, Vector2 uv) => RsCentre(s) + (uv - new Vector2(0.5f, 0.5f)) * RsFit;      // ponto da arte (0..1) em casas

        // ------------------------------------------------------------------ regras

        /// Golpe de power-up: o 1º racha, o 2º enche as rachaduras de luz e explode.
        void RsPowerHit(RuneStone stone)
        {
            if (stone == null || stone.burst || stone.hits >= 2) return;
            stone.hits++; stone.hitAt = clock;
            if (stone.hits == 1)
            {
                Sfx(SndRsCrack, VolRsCrack, Random.Range(0.95f, 1.05f));
                var at = RsLocal(stone, rsImpact);
                // grãos e pedrinhas lascando do ponto do golpe
                for (var i = 0; i < 10; i++)
                {
                    var angle = Random.Range(-160f, -20f) * Mathf.Deg2Rad; var speed = Random.Range(1.2f, 3.2f);
                    leaves.Add(new Leaf
                    {
                        art = crumbArt, gravity = RsGravity, aspect = 1f, at = at + Random.insideUnitCircle * 0.06f,
                        speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, life = Random.Range(0.35f, 0.6f),
                        size = i < 4 ? Random.Range(0.07f, 0.11f) : Random.Range(0.025f, 0.05f), turn = Random.Range(-900f, 900f),
                        color = Color.Lerp(RsStone, new Color(0.35f, 0.32f, 0.5f), Random.value * 0.6f),
                    });
                }
                for (var i = 0; i < 4; i++) RsPuff(at, Random.insideUnitCircle.normalized * Random.Range(0.3f, 0.7f) + new Vector2(0f, -0.3f), Random.Range(0.45f, 0.7f), Random.Range(0.6f, 0.9f), 0.8f, i % 2 == 0);
            }
            else
            {
                stone.breakAt = clock;
                Sfx(SndRsBurst, VolRsBurst);
            }
        }

        /// Combinação ao lado: a pedra não sente nada (só um brilho rápido na runa).
        void RsMatchBeside(RuneStone stone)
        {
            if (stone == null || stone.burst || stone.hits >= 2) return;
            stone.immuneAt = clock;
            Sfx(SndRsImmune, VolRsImmune, Random.Range(0.92f, 1.06f));
        }

        void RsMatchNextTo(int col, int row)
        {
            Puff(col, row, PieceColors[(col * 3 + row) % PieceColors.Length]);
            foreach (var s in rsStones)
                if (!s.burst && Mathf.Abs(s.cell.x - col) + Mathf.Abs(s.cell.y - row) == 1) RsMatchBeside(s);
        }

        void TickRuneStone(float dt)
        {
            foreach (var stone in rsStones)
            {
                if (stone.burst || stone.hits < 2 || clock - stone.breakAt < RsCharge) continue;
                stone.burst = true; RsExplode(stone);
            }
            for (var i = rsChunks.Count - 1; i >= 0; i--)
            {
                var chunk = rsChunks[i]; chunk.age += dt;
                if (chunk.age >= RsChunkLife) { rsChunks.RemoveAt(i); continue; }
                chunk.speed.y += RsGravity * dt; chunk.at += chunk.speed * dt; chunk.angle += chunk.spin * dt;
                // chão logo abaixo da casa: quica uma vez ou duas e depois escorrega freando
                if (chunk.at.y > chunk.ground && chunk.speed.y > 0f)
                {
                    chunk.at.y = chunk.ground; chunk.bounces++;
                    chunk.speed.y = chunk.bounces <= 2 ? -chunk.speed.y * RsBounce : 0f;
                    chunk.speed.x *= 0.55f; chunk.spin *= 0.45f;
                }
                if (chunk.bounces > 2) { chunk.speed.x *= Mathf.Exp(-6f * dt); chunk.spin *= Mathf.Exp(-6f * dt); }
            }
            for (var i = rsPuffs.Count - 1; i >= 0; i--)
            {
                var puff = rsPuffs[i]; puff.age += dt;
                if (puff.age >= puff.life) { rsPuffs.RemoveAt(i); continue; }
                puff.at += puff.speed * dt;
                puff.speed *= Mathf.Exp(-puff.brake * dt);
                puff.speed.y += 0.35f * dt;      // poeira assenta: desce devagar
                puff.at.x += Mathf.Sin(puff.age * 2.3f + puff.phase) * 0.12f * dt;      // turbulência
                puff.at.y += Mathf.Cos(puff.age * 1.7f + puff.phase * 1.3f) * 0.06f * dt;
            }
        }

        void RsExplode(RuneStone stone)
        {
            var centre = RsCentre(stone);
            var ground = stone.cell.y + 1.25f;
            if (rsPieces != null)
                for (var i = 0; i < rsPieces.Length; i++)
                {
                    var middle = rsPieceCentre[i] - new Vector2(0.5f, 0.5f);
                    var away = middle.sqrMagnitude > 0.0004f ? middle.normalized : Random.insideUnitCircle.normalized;
                    away = (away + Random.insideUnitCircle * 0.3f).normalized;
                    var small = 1f - rsPieceSize[i];      // pedrinha voa mais rápido e gira mais
                    rsChunks.Add(new RsChunk
                    {
                        piece = i, at = centre + middle * RsFit, ground = ground + Random.Range(-0.08f, 0.12f),
                        speed = away * RsChunkSpeed * Mathf.Lerp(0.55f, 1.35f, small) * Random.Range(0.85f, 1.15f) + new Vector2(0f, -2.4f),
                        spin = Random.Range(0.5f, 1f) * (Random.value < 0.5f ? -1f : 1f) * Mathf.Lerp(120f, 900f, small),
                    });
                }
            // pedrinhas soltas (muitas, pequenas)
            for (var i = 0; i < 18; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(2.5f, 6f);
                leaves.Add(new Leaf
                {
                    art = crumbArt, gravity = RsGravity, aspect = 1f, at = centre + Random.insideUnitCircle * 0.3f,
                    speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f - 0.9f) * speed, life = Random.Range(0.5f, 0.85f),
                    size = Random.Range(0.03f, 0.075f), turn = Random.Range(-1200f, 1200f),
                    color = Color.Lerp(RsStone, new Color(0.3f, 0.28f, 0.45f), Random.value * 0.7f),
                });
            }
            // poeira: nuvens grandes abrindo, umas por trás dos pedaços e outras na frente
            var count = Mathf.RoundToInt(12 * RsDustAmount);
            for (var i = 0; i < count; i++)
            {
                var dir = Random.insideUnitCircle.normalized; dir.y = dir.y * 0.7f + 0.25f;
                RsPuff(centre + Random.insideUnitCircle * 0.3f, dir * Random.Range(0.9f, 2f), Random.Range(1.0f, 1.8f), Random.Range(0.9f, 1.3f), Random.Range(0.8f, 1f), i % 3 != 0);
            }
            Launch(RuneStoneGoal, centre, 0.2f, rsIcon);
        }

        void RsPuff(Vector2 at, Vector2 speed, float size, float life, float strength, bool back)
        {
            var a = Random.Range(0, 3);
            rsPuffs.Add(new SmokePuff
            {
                at = at, speed = speed, size = size, life = life, brake = 3.2f, strength = strength, back = back,
                spin = Random.Range(-35f, 35f), phase = Random.Range(0f, 10f), a = a, b = (a + 1 + Random.Range(0, 2)) % 3,
            });
        }

        // ------------------------------------------------------------------ desenho

        void DrawRuneStoneBoard(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            DrawPieces(board, cell, RsCovers);
            if (rsIntact == null || rsCracked == null || rsGlyphGlow == null)
            {
                Note(area, "Arte não encontrada em " + RsArtFolder + ".");
                return;
            }
            foreach (var stone in rsStones) if (!stone.burst) DrawRuneStone(board, cell, stone);
            DrawRsPuffs(board, cell, true);
            DrawRsChunks(board, cell);
            foreach (var stone in rsStones) if (stone.burst) DrawRsBurst(board, cell, stone);
            DrawLeaves(board, cell);
            DrawRsPuffs(board, cell, false);
            DrawGoal(RuneStoneGoal, cell);
            DrawFlyers(RuneStoneGoal, board, cell);

            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !board.Contains(e.mousePosition)) return;
            var at = (e.mousePosition - board.position) / cell; int col = (int)at.x, row = (int)at.y;
            var hit = RsAt(col, row);
            if (hit != null) RsPowerHit(hit); else RsMatchNextTo(col, row);
            e.Use(); Repaint();
        }

        void DrawRuneStone(Rect board, float cell, RuneStone stone)
        {
            var since = clock - stone.hitAt;
            var charge = stone.hits >= 2 ? Mathf.Clamp01((clock - stone.breakAt) / Mathf.Max(0.05f, RsCharge)) : 0f;
            // tremidinha curta do golpe 1 e tremor crescente enquanto a luz enche as rachaduras
            var shake = Vector2.zero;
            if (stone.hits == 1 && since < 0.18f) shake = new Vector2(Mathf.Sin(since * 130f), Mathf.Cos(since * 101f)) * cell * 0.035f * (1f - since / 0.18f);
            if (charge > 0f) shake = new Vector2(Mathf.Sin(clock * 140f), Mathf.Cos(clock * 121f)) * cell * 0.02f * charge;
            var side = cell * RsFit;
            var centre = board.position + RsCentre(stone) * cell + shake;
            var rect = new Rect(centre.x - side * 0.5f, centre.y - side * 0.5f, side, side);
            // a rachadura se espalha a partir do golpe; só depois a arte inteira vira a rachada
            var spread = stone.hits == 1 ? Mathf.Clamp01(since / Mathf.Max(0.02f, RsCrackSpread)) : 1f;
            var cracked = stone.hits >= 2 || (stone.hits == 1 && spread >= 1f);

            var before = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(rect, cracked ? rsCracked : rsIntact, ScaleMode.StretchToFill);
            if (stone.hits == 1 && !cracked && rsCrackLines != null)
            {
                var reach = side * (0.08f + 0.95f * spread);
                var hit = rect.position + rsImpact * side;
                DrawClipped(rsCrackLines, rect, Rect.MinMaxRect(hit.x - reach, hit.y - reach, hit.x + reach, hit.y + reach));
            }

            // runa emissiva: pulsa devagar; rachada, ela gagueja (forte logo depois do golpe, depois só uns tropeços)
            var pulse = Mathf.Lerp(RsGlowMin, RsGlowMax, 0.5f + 0.5f * Mathf.Sin(clock * Mathf.PI * 2f / Mathf.Max(0.2f, RsPulse)));
            var flicker = 1f;
            if (stone.hits >= 1)
            {
                var n = Mathf.PerlinNoise(clock * 23f, stone.cell.x * 7.3f + stone.cell.y);
                var strong = Mathf.Clamp01(1f - since / Mathf.Max(0.05f, RsFlicker));
                var stutter = Mathf.PerlinNoise(clock * 6f, 3.1f + stone.cell.x) > 0.68f ? 0.45f : 1f;
                flicker = Mathf.Lerp(stutter, n > 0.5f ? 1.2f : 0.15f, strong);
            }
            var immune = Mathf.Clamp01(1f - (clock - stone.immuneAt) / 0.35f);
            var glow = pulse * flicker + immune * 0.6f + charge * 1.2f;
            var hot = Color.Lerp(RsCyan, Color.white, Mathf.Clamp01(immune * 0.4f + charge));
            GUI.color = new Color(hot.r, hot.g, hot.b, Mathf.Clamp01(glow * 0.9f));
            var glowRect = new Rect(rect.center.x - rect.width * 0.6f, rect.center.y - rect.height * 0.6f, rect.width * 1.2f, rect.height * 1.2f);
            GUI.DrawTexture(glowRect, rsGlyphGlow, ScaleMode.StretchToFill);
            GUI.color = new Color(Mathf.Lerp(0.75f, 1f, charge), 1f, 1f, Mathf.Clamp01(glow * 0.45f + immune * 0.3f));
            GUI.DrawTexture(rect, cracked ? rsGlyphCracked : rsGlyph, ScaleMode.StretchToFill);

            // luz vazando pelas rachaduras (no golpe 1 ela acompanha a rachadura se espalhando)
            if (stone.hits >= 1 && rsCracksGlow != null)
            {
                var leak = (RsCrackLeak * Mathf.Lerp(1f, flicker, 0.6f) + charge * 2.2f) * spread;
                var c = Color.Lerp(RsCyan, Color.white, charge);
                GUI.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(leak));
                GUI.DrawTexture(rect, rsCracksGlow, ScaleMode.StretchToFill);
                if (charge > 0f) GUI.DrawTexture(rect, rsCracksGlow, ScaleMode.StretchToFill);
                GUI.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(leak * 0.6f + charge));
                GUI.DrawTexture(rect, rsCracks, ScaleMode.StretchToFill);
            }
            GUI.color = before;

            // a luz carregando: brilho por dentro e feixes saindo pelas rachaduras
            if (charge > 0f)
            {
                DrawGlowDot(centre, cell * (0.9f + 0.6f * charge), new Color(0.6f, 1f, 1f, 0.45f * charge));
                if (rsCrackPoints != null)
                    for (var i = 0; i < rsCrackPoints.Length; i++)
                    {
                        var p = rect.position + rsCrackPoints[i] * rect.width;
                        var dir = (p - centre).sqrMagnitude > 1f ? (p - centre).normalized : Vector2.up;
                        var grow = Mathf.Clamp01(charge * 1.6f - i * 0.08f);
                        RsBeam(p, dir, cell * (0.15f + 0.6f * grow), cell * 0.06f, new Color(0.8f, 1f, 1f, 0.8f * grow));
                    }
            }
        }

        // estouro: clarão curto e forte e uns feixes saindo pelas rachaduras (sem anel nem estrelas)
        void DrawRsBurst(Rect board, float cell, RuneStone stone)
        {
            var t = clock - stone.breakAt - RsCharge;
            if (t < 0f || t > 0.3f) return;
            var centre = board.position + RsCentre(stone) * cell;
            var k = t / 0.3f;
            var fade = (1f - k) * (1f - k);
            DrawGlowDot(centre, cell * (1.8f + 1.4f * k), new Color(0.55f, 0.95f, 1f, 0.75f * fade));
            DrawGlowDot(centre, cell * (0.8f + 0.5f * k), new Color(1f, 1f, 1f, Mathf.Clamp01(1f - k * 3f)));
            if (rsCrackPoints == null || k > 0.6f) return;
            var side = cell * RsFit; var origin = centre - new Vector2(side, side) * 0.5f;
            for (var i = 0; i < rsCrackPoints.Length; i++)
            {
                var p = origin + rsCrackPoints[i] * side;
                var dir = (p - centre).sqrMagnitude > 1f ? (p - centre).normalized : Vector2.up;
                RsBeam(p, dir, cell * (0.6f + 1.2f * k), cell * 0.09f * (1f - k / 0.6f), new Color(0.85f, 1f, 1f, Mathf.Clamp01(1f - k / 0.6f)));
            }
        }

        void DrawRsChunks(Rect board, float cell)
        {
            if (rsPieces == null) return;
            var before = GUI.color;
            foreach (var chunk in rsChunks)
            {
                var tex = rsPieces[chunk.piece]; if (tex == null) continue;
                var k = chunk.age / RsChunkLife;
                var alpha = 1f - Mathf.SmoothStep(0f, 1f, (k - 0.7f) / 0.3f);      // só some no fim
                var side = cell * RsFit;
                var at = board.position + chunk.at * cell;
                var rect = new Rect(at - rsPieceCentre[chunk.piece] * side, new Vector2(side, side));
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(chunk.angle, at);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill);
                // aceso por dentro no começo; os pedaços da runa seguem acesos mais um pouco
                var lit = Mathf.Clamp01(1f - chunk.age / 0.12f) * 0.6f;
                if (rsPieceRune[chunk.piece]) lit = Mathf.Max(lit, 0.55f * Mathf.Clamp01(1f - chunk.age / 0.6f) * (0.75f + 0.25f * Mathf.Sin(chunk.age * 40f)));
                if (lit > 0.01f) { GUI.color = new Color(0.55f, 1f, 1f, lit * alpha); GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill); }
                GUI.matrix = matrix;
                if (rsPieceRune[chunk.piece] && lit > 0.05f) DrawGlowDot(at, side * 0.5f * rsPieceSize[chunk.piece] + cell * 0.15f, new Color(RsCyan.r, RsCyan.g, RsCyan.b, lit * 0.6f));
            }
            GUI.color = before;
        }

        void DrawRsPuffs(Rect board, float cell, bool back)
        {
            if (rsDustArt == null) return;
            var before = GUI.color;
            foreach (var puff in rsPuffs)
            {
                if (puff.back != back) continue;
                var k = puff.age / puff.life;
                var alpha = Mathf.SmoothStep(0f, 1f, k / 0.08f) * (1f - Mathf.SmoothStep(0f, 1f, (k - 0.3f) / 0.7f)) * puff.strength;
                if (alpha <= 0.002f) continue;
                var grow = 0.4f + 0.6f * (1f - (1f - k) * (1f - k) * (1f - k));      // abre rápido e continua inchando
                var size = puff.size * grow * cell;
                var at = board.position + puff.at * cell;
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(puff.spin * puff.age + puff.phase * 30f, at);
                GUI.color = new Color(RsDust.r, RsDust.g, RsDust.b, alpha * 0.8f);
                GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.45f, size, size * 0.9f), rsDustArt[puff.a], ScaleMode.StretchToFill);
                GUI.matrix = matrix;
                GUIUtility.RotateAroundPivot(-puff.spin * 0.7f * puff.age - puff.phase * 20f, at);
                var inner = size * 0.75f;
                GUI.color = new Color(RsDust.r * 1.1f, RsDust.g * 1.1f, RsDust.b * 1.1f, alpha * 0.6f);
                GUI.DrawTexture(new Rect(at.x - inner * 0.5f, at.y - inner * 0.5f, inner, inner), rsDustArt[puff.b], ScaleMode.StretchToFill);
                GUI.matrix = matrix;
            }
            GUI.color = before;
        }

        // feixe de luz: mancha macia esticada na direção "dir"
        void RsBeam(Vector2 from, Vector2 dir, float length, float width, Color color)
        {
            if (dustArt == null || color.a <= 0.003f || length <= 0f) return;
            var matrix = GUI.matrix; var before = GUI.color;
            var mid = from + dir * length * 0.5f;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, mid);
            GUI.color = color;
            GUI.DrawTexture(new Rect(mid.x - length * 0.5f, mid.y - width * 0.5f, length, width), dustArt, ScaleMode.StretchToFill);
            GUI.color = new Color(1f, 1f, 1f, color.a * 0.8f);
            GUI.DrawTexture(new Rect(mid.x - length * 0.4f, mid.y - width * 0.18f, length * 0.8f, width * 0.36f), dustArt, ScaleMode.StretchToFill);
            GUI.color = before; GUI.matrix = matrix;
        }

        // nuvem de poeira: igual à fumaça da urna (Urn.cs), mas branca (o tom vem na hora de desenhar), mais granulada
        static Texture2D DustCloud(int seed)
        {
            const int n = 128;
            var texture = NewArt(n, n);
            var pixels = new Color[n * n];
            var s = seed * 5.17f + 3.3f;
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var r = Mathf.Sqrt(u * u + v * v); var angle = Mathf.Atan2(v, u);
                    var edge = 0.6f + 0.32f * Fbm(Mathf.Cos(angle) * 1.4f + s, Mathf.Sin(angle) * 1.4f + s);
                    var body = 1f - Mathf.SmoothStep(0f, 1f, (r - edge * 0.4f) / Mathf.Max(0.05f, edge * 0.6f));
                    var breakup = 0.35f + 0.8f * Fbm(u * 3.4f + s * 2f, v * 3.4f - s);
                    var density = Mathf.Clamp01(body * breakup);
                    var shade = 0.82f + 0.18f * Fbm(u * 6f - s, v * 6f + s);      // um pouco de volume por dentro
                    pixels[y * n + x] = new Color(shade, shade, shade, density * density * (3f - 2f * density));
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        // ------------------------------------------------------------------ pedaços (cortados da arte rachada pelas rachaduras)

        void CutRuneStone()
        {
            rsPieces = null; rsPieceCentre = null; rsPieceSize = null; rsPieceRune = null; rsCrackPoints = null;
            var art = Read(RsArtFolder + "rune-stone-cracked.png", out var w, out var h);
            var mask = Read(RsArtFolder + "rune-stone-cracks.png", out var mw, out var mh);
            var glyph = Read(RsArtFolder + "rune-stone-glyph-cracked.png", out var gw, out var gh);
            if (art == null || mask == null || mw != w || mh != h || gw != w || gh != h) return;
            const int n = 128; var step = w / n;
            var rnd = new System.Random(11);
            float R() => (float)rnd.NextDouble();

            // pontos ao longo das rachaduras (feixes de luz e sementes das pedrinhas)
            var points = new List<Vector2>();
            for (var y = 4; y < h; y += 9)
                for (var x = 4; x < w; x += 9)
                    if (mask[y * w + x].a > 0.6f) points.Add(new Vector2((float)x / w, 1f - (float)y / h));
            var crackPoints = new List<Vector2>(points);
            var chosen = new List<Vector2>();
            for (var i = 0; i < 9 && points.Count > 0; i++) { var k = rnd.Next(points.Count); chosen.Add(points[k]); points.RemoveAt(k); }
            rsCrackPoints = chosen.ToArray();
            // golpe 1: no ponto da rachadura mais perto do meio
            var best = float.MaxValue;
            foreach (var p in crackPoints) { var d = (p - new Vector2(0.48f, 0.55f)).sqrMagnitude; if (d < best) { best = d; rsImpact = p; } }

            // sementes (y para baixo): 3 grandes longe das rachaduras, médias no meio do caminho e muitas pequenas
            // coladas nas rachaduras e no miolo; cada uma cresce até bater numa rachadura ou noutra
            var seeds = new List<Vector2> { new Vector2(0.1f, 0.35f), new Vector2(0.78f, 0.18f), new Vector2(0.82f, 0.86f) };
            seeds.AddRange(new[] { new Vector2(0.15f, 0.85f), new Vector2(0.45f, 0.12f), new Vector2(0.93f, 0.5f), new Vector2(0.52f, 0.9f), new Vector2(0.3f, 0.6f), new Vector2(0.62f, 0.45f) });
            for (var i = 0; i < 16 && crackPoints.Count > 0; i++)
            {
                var p = crackPoints[rnd.Next(crackPoints.Count)];
                seeds.Add(p + new Vector2(R() - 0.5f, R() - 0.5f) * 0.09f);
            }
            for (var i = 0; i < 4; i++) seeds.Add(new Vector2(0.38f + R() * 0.24f, 0.4f + R() * 0.3f));

            var label = new int[n * n]; var solid = new bool[n * n]; var wall = new bool[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var i = (y * step + step / 2) * w + x * step + step / 2;
                    solid[y * n + x] = art[i].a > 0.4f;
                    var crack = false;
                    for (var dy = 0; dy < step && !crack; dy++) for (var dx = 0; dx < step && !crack; dx++) crack = mask[(y * step + dy) * w + x * step + dx].a > 0.3f;
                    wall[y * n + x] = crack; label[y * n + x] = -1;
                }
            var queue = new Queue<int>();
            for (var s = 0; s < seeds.Count; s++)
            {
                int sx = Mathf.Clamp((int)(seeds[s].x * n), 0, n - 1), sy = Mathf.Clamp((int)((1f - seeds[s].y) * n), 0, n - 1);      // textura: y para cima
                var i = sy * n + sx; if (!solid[i] || wall[i] || label[i] >= 0) continue;
                label[i] = s; queue.Enqueue(i);
            }
            Flood(queue, label, i => solid[i] && !wall[i], n);
            for (var i = 0; i < n * n; i++) if (label[i] >= 0) queue.Enqueue(i);
            Flood(queue, label, i => solid[i], n);

            // face da quebra: escurece perto de onde o pedaço encosta noutro (não na borda de fora da pedra)
            var edge = new int[n * n];
            for (var i = 0; i < n * n; i++) edge[i] = 99;
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var i = y * n + x; if (label[i] < 0) continue;
                    for (var d = 0; d < 4; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= n || ny >= n) continue;
                        var j = ny * n + nx;
                        if (label[j] >= 0 && label[j] != label[i]) { edge[i] = 0; queue.Enqueue(i); break; }
                    }
                }
            while (queue.Count > 0)
            {
                var i = queue.Dequeue(); int x = i % n, y = i / n; if (edge[i] >= 3) continue;
                for (var d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= n || ny >= n) continue;
                    var j = ny * n + nx; if (label[j] != label[i] || edge[j] <= edge[i] + 1) continue;
                    edge[j] = edge[i] + 1; queue.Enqueue(j);
                }
            }

            var pieces = new List<Texture2D>(); var centres = new List<Vector2>(); var sizes = new List<float>(); var runes = new List<bool>();
            double total = 0; foreach (var c in art) if (c.a > 0.5f) total++;
            var fracture = new Color(0.30f, 0.26f, 0.42f);
            for (var s = 0; s < seeds.Count; s++)
            {
                var px = new Color[w * h]; double cx = 0, cy = 0, cn = 0, glyphN = 0;
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        var li = Mathf.Min(n - 1, y / step) * n + Mathf.Min(n - 1, x / step);
                        if (label[li] != s) continue;
                        var c = art[y * w + x];
                        if (edge[li] < 3) { var dark = 1f - edge[li] / 3f; c = new Color(Mathf.Lerp(c.r, fracture.r, 0.6f * dark), Mathf.Lerp(c.g, fracture.g, 0.6f * dark), Mathf.Lerp(c.b, fracture.b, 0.6f * dark), c.a); }
                        px[y * w + x] = c;
                        if (c.a > 0.5f) { cx += x; cy += y; cn++; if (glyph[y * w + x].a > 0.5f) glyphN++; }
                    }
                if (cn < 60) continue;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tex.SetPixels(px); tex.Apply();
                pieces.Add(tex); centres.Add(new Vector2((float)(cx / cn) / w, 1f - (float)(cy / cn) / h));
                sizes.Add(Mathf.Clamp01(Mathf.Sqrt((float)(cn / total)) * 1.8f)); runes.Add(glyphN / cn > 0.18);
            }
            rsPieces = pieces.ToArray(); rsPieceCentre = centres.ToArray(); rsPieceSize = sizes.ToArray(); rsPieceRune = runes.ToArray();

            // linhas da rachadura (pedaço da arte rachada só onde racha), para espalhar no golpe 1
            var lines = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var m = 0f;
                    for (var dy = -3; dy <= 3; dy += 3) for (var dx = -3; dx <= 3; dx += 3) { int xx = x + dx, yy = y + dy; if (xx >= 0 && yy >= 0 && xx < w && yy < h) m = Mathf.Max(m, mask[yy * w + xx].a); }
                    var c = art[y * w + x]; c.a *= m; lines[y * w + x] = c;
                }
            if (rsCrackLines == null) rsCrackLines = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            rsCrackLines.SetPixels(lines); rsCrackLines.Apply();
        }

        static void Flood(Queue<int> queue, int[] label, System.Func<int, bool> open, int n)
        {
            while (queue.Count > 0)
            {
                var i = queue.Dequeue(); int x = i % n, y = i / n;
                for (var d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= n || ny >= n) continue;
                    var j = ny * n + nx; if (label[j] >= 0 || !open(j)) continue;
                    label[j] = label[i]; queue.Enqueue(j);
                }
            }
        }

        /// Lê o png direto do disco (o importado não é legível).
        static Color[] Read(string path, out int w, out int h)
        {
            w = h = 0;
            if (!System.IO.File.Exists(path)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(path))) { DestroyImmediate(tex); return null; }
            w = tex.width; h = tex.height; var px = tex.GetPixels(); DestroyImmediate(tex);
            return px;
        }

        // ------------------------------------------------------------------ painel

        void RuneStonePanel()
        {
            EditorGUILayout.LabelField("Pedra rúnica (só power-up quebra)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("1x1, 2 golpes de power-up. Combinação ao lado não faz nada (só um brilho rápido na runa e um \"toc\").\nClique na pedra: golpe de power-up. Clique numa casa ao lado: combinação ali.\n1º golpe: racha (a runa fica piscando). 2º golpe: a luz enche as rachaduras, explode e a pedra se parte.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Golpe de power-up")) foreach (var s in rsStones.ToArray()) RsPowerHit(s);
                if (GUILayout.Button("Match ao lado")) foreach (var s in rsStones) RsMatchBeside(s);
            }
            if (GUILayout.Button("Recomeçar")) ResetRuneStone();
            EditorGUILayout.Space();
            RsFit = EditorGUILayout.Slider("Tamanho na casa", RsFit, 0.8f, 1.05f);
            RsCyan = EditorGUILayout.ColorField("Cor da runa", RsCyan);
            RsPulse = EditorGUILayout.Slider("Pulsação (s)", RsPulse, 0.6f, 5f);
            RsGlowMin = EditorGUILayout.Slider("Brilho: mínimo", RsGlowMin, 0f, 1.2f);
            RsGlowMax = EditorGUILayout.Slider("Brilho: máximo", RsGlowMax, 0f, 1.5f);
            RsCrackLeak = EditorGUILayout.Slider("Luz nas rachaduras", RsCrackLeak, 0f, 1f);
            RsFlicker = EditorGUILayout.Slider("Runa instável depois do golpe (s)", RsFlicker, 0.1f, 2f);
            RsCrackSpread = EditorGUILayout.Slider("Rachadura se espalhando (s)", RsCrackSpread, 0.02f, 0.4f);
            EditorGUILayout.Space();
            RsCharge = EditorGUILayout.Slider("Luz enchendo antes de explodir (s)", RsCharge, 0.1f, 0.4f);
            RsChunkSpeed = EditorGUILayout.Slider("Pedaços: velocidade", RsChunkSpeed, 1.5f, 8f);
            RsChunkLife = EditorGUILayout.Slider("Pedaços: duração (s)", RsChunkLife, 0.4f, 1.5f);
            RsGravity = EditorGUILayout.Slider("Pedaços: gravidade", RsGravity, 4f, 40f);
            RsBounce = EditorGUILayout.Slider("Pedaços: quique", RsBounce, 0f, 0.7f);
            RsDustAmount = EditorGUILayout.Slider("Poeira: quantidade", RsDustAmount, 0f, 2f);
            RsDust = EditorGUILayout.ColorField("Poeira: cor", RsDust);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sons (gravados, CC0)", EditorStyles.boldLabel);
            VolRsImmune = SfxSlider("Imune (toc de pedra)", VolRsImmune, SndRsImmune);
            VolRsCrack = SfxSlider("Golpe 1 (pancada e racha)", VolRsCrack, SndRsCrack);
            VolRsBurst = SfxSlider("Golpe 2 (quebra e brilho)", VolRsBurst, SndRsBurst);
            if (rsIntact == null && GUILayout.Button("Recarregar artes")) LoadArt();
            EditorGUILayout.HelpBox("Só no preview: a pedra rúnica ainda não existe no jogo (sem tipo de casa, prefab nem fase). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        // ------------------------------------------------------------------ fotos

        /// Monta a cena para foto: stage 0 = intacta e rachada lado a lado; 1 = golpe 1 aos "t" s; 2 = golpe 2 aos "t" s.
        public void DemoRuneStone(int stage, float t)
        {
            Random.InitState(20261215);
            LoadRuneStoneArt();
            leaves.Clear(); ResetRuneStone();
            if (stage == 0) { RsPowerHit(rsStones[1]); RsPowerHit(rsStones[2]); StepRuneStone(1.2f); return; }
            if (stage == 2) { foreach (var s in rsStones) RsPowerHit(s); StepRuneStone(1.2f); }
            foreach (var s in rsStones) RsPowerHit(s);
            StepRuneStone(t);
        }

        void StepRuneStone(float seconds)
        {
            const float step = 1f / 120f;
            for (var s = 0f; s < seconds; s += step)
            {
                clock += step; TickRuneStone(step);
                for (var i = leaves.Count - 1; i >= 0; i--)
                {
                    var leaf = leaves[i]; leaf.age += step;
                    if (leaf.age < 0f) continue;
                    if (leaf.age >= leaf.life) { leaves.RemoveAt(i); continue; }
                    leaf.speed.y += leaf.gravity * step; leaf.speed *= Mathf.Exp(-1.8f * step); leaf.at += leaf.speed * step;
                }
            }
        }
    }
}
