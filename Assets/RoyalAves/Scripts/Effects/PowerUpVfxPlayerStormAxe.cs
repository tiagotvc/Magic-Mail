// Rompe Tormenta (machado de luz): power-up de uso que limpa uma linha. Substitui a Flecha Postal.
//  1. o machado aparece à esquerda da linha já girando, envolto em energia que pulsa;
//  2. recua um instante e dispara: atravessa a linha girando, com rastro de energia, e cada peça estoura quando ele passa;
//  3. no fim da linha surge um alvo; o machado crava nele (clarão, onda, faíscas);
//  4. os dois caem juntos e somem.
// Arte: Resources/Boosters/StormAxe/axe e target. Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class StormAxeSettings
        {
            [Header("Tempos (segundos)")]
            [Min(0.05f)] public float appearSeconds = 0.2f;
            [Tooltip("Recuo antes do disparo.")]
            [Min(0f)] public float windupSeconds = 0.16f;
            [Tooltip("Velocidade do voo, em casas por segundo.")]
            [Min(2f)] public float speed = 15f;
            [Tooltip("Limites do tempo de voo (mínimo, máximo).")]
            public Vector2 flySeconds = new Vector2(0.32f, 0.8f);
            [Tooltip("Tempo cravado no alvo antes de os dois caírem.")]
            [Min(0f)] public float stuckSeconds = 0.22f;
            [Min(0.1f)] public float fallSeconds = 0.55f;
            [Header("Machado e alvo")]
            [Tooltip("Altura do machado, em casas.")]
            [Min(0.3f)] public float axeSize = 1.4f;
            [Tooltip("Giro, em graus por segundo.")]
            public float spin = 1100f;
            [Tooltip("Altura do alvo, em casas.")]
            [Min(0.3f)] public float targetSize = 1.15f;
            [Tooltip("Distância do alvo depois da última casa, em casas.")]
            public float targetGap = 0.95f;
            [Range(0f, 1f)] public float dimAlpha = 0.4f;
            [Header("Energia pulsante")]
            [Tooltip("Pulsos por segundo.")]
            [Min(0.5f)] public float pulseHz = 6f;
            [Range(0f, 2f)] public float energyAlpha = 1f;
            public Color energyColor = new Color(0.3f, 0.82f, 1f);
            public Color energyOuter = new Color(0.58f, 0.34f, 1f);
            [Tooltip("Cópias de luz do machado atrás do giro (o borrão do giro).")]
            [Range(0, 5)] public int ghosts = 3;
            [Range(0, 8)] public int arcs = 4;
            [Tooltip("Lâminas de energia girando em volta do machado (o redemoinho).")]
            [Range(0, 4)] public int blades = 3;
            [Range(0f, 1.5f)] public float bladeAlpha = 1f;
            [Tooltip("Chamas de energia da aura: sobem em volta dele parado e correm para trás no voo.")]
            [Range(0, 40)] public int flames = 26;
            [Range(0f, 1.5f)] public float flameAlpha = 0.85f;
            [Tooltip("Ondas de energia que saem dele a cada pulso.")]
            [Range(0, 4)] public int pulseRings = 3;
            [Header("Rastro")]
            [Tooltip("Comprimento do rastro, em casas.")]
            [Min(0f)] public float trailCells = 4.4f;
            [Min(0f)] public float trailWidth = 1f;
            [Range(0, 60)] public int motes = 44;
            [Header("Impacto no alvo")]
            [Min(0)] public float flashSize = 1.8f;
            [Range(0, 24)] public int sparkCount = 12;
        }

        [Header("Rompe Tormenta (machado de luz: power-up de uso que limpa a linha)")]
        public StormAxeSettings stormAxe = new StormAxeSettings();

        static Sprite stormAxeSprite, stormTargetSprite; static bool stormLoaded;

        /// Aura do machado: azul de fora, azul das línguas e miolo; raios: miolo e halo roxo. Tamanho da aura em alturas do machado.
        public static Color StormAuraDeep = new Color(0.04f, 0.14f, 0.95f), StormAuraMid = new Color(0.08f, 0.40f, 1f), StormAuraHot = new Color(0.50f, 0.82f, 1f);
        public static Color StormBoltCore = new Color(0.80f, 0.50f, 1f), StormBoltPurple = new Color(0.50f, 0.08f, 1f);
        public static float StormAuraSize = 2.9f, StormAuraPower = 1.15f;
        /// Fios de eletricidade no machado: quantos podem aparecer, quanto dura cada um e a chance de cada um estar aceso.
        public static int StormBolts = 6;
        public static float StormBoltSeconds = 0.12f, StormBoltChance = 0.55f;

        static Material stormAuraMaterial; static bool stormAuraLoaded;
        static readonly int StormT = Shader.PropertyToID("_T"), StormPower = Shader.PropertyToID("_Power"),
            StormDeep = Shader.PropertyToID("_Deep"), StormMid = Shader.PropertyToID("_Mid"), StormHot = Shader.PropertyToID("_Hot");

        /// Material da aura de labaredas azuis (shader RoyalAves/StormAura). null = shader ausente (fica só o brilho redondo).
        static Material StormAuraMaterial
        {
            get
            {
                if (stormAuraMaterial != null || stormAuraLoaded) return stormAuraMaterial;
                stormAuraLoaded = true;
                var shader = Shader.Find("RoyalAves/StormAura");
                if (shader == null) shader = Resources.Load<Shader>("Shaders/StormAura");
                if (shader != null && shader.isSupported) stormAuraMaterial = new Material(shader) { name = "Storm aura", hideFlags = HideFlags.HideAndDontSave };
                return stormAuraMaterial;
            }
        }

        static Sprite StormArt(string name)
        {
            var texture = Resources.Load<Texture2D>("Boosters/StormAxe/" + name);
            if (texture == null) return null;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.height, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// false = a arte do machado ou do alvo não está no projeto.
        public static bool HasStormAxe
        {
            get
            {
                if (!stormLoaded || stormAxeSprite == null || stormTargetSprite == null)
                {
                    stormAxeSprite = StormArt("axe"); stormTargetSprite = StormArt("target");
                    stormLoaded = true;
                }
                return stormAxeSprite != null && stormTargetSprite != null;
            }
        }

        /// positions: centro de cada casa da linha, da esquerda para a direita. onHit(i): chamado uma vez por casa, quando o
        /// machado passa por ela. Devolve o tempo até a última casa ser atingida (0 = arte ausente; nada toca).
        public float PlayStormAxe(IList<Vector3> positions, IList<Color> colors, float cell, Action<int> onHit, bool dimScreen = true)
        {
            if (positions == null || positions.Count == 0 || !HasStormAxe) return 0f;
            // sons: a aura acendendo agora, o voo cortando o vento quando ele dispara (no efeito), uma quebra em cada peça e a
            // batida quando crava no alvo (no efeito)
            BoosterSounds.Play(BoosterSounds.AxeAura, 0.9f);
            var axeHit = onHit;
            onHit = index => { BoosterSounds.Play(BoosterSounds.AxeHit, 0.75f, 0.05f); axeHit?.Invoke(index); };
            var effect = new StormAxeEffect { cells = new List<Vector3>(positions), colors = colors, cell = cell, onHit = onHit, dimScreen = dimScreen };
            Launch(effect);
            return effect.lastHitAt;
        }

        sealed class StormAxeEffect : Effect
        {
            public List<Vector3> cells; public IList<Color> colors; public float cell; public Action<int> onHit; public bool dimScreen;
            public float lastHitAt;
            StormAxeSettings s;
            SpriteRenderer dim, aura, auraHot, storm, ring, axe, lit, target, flash, star, wave, waveOuter;
            SpriteRenderer[] ghosts, motes, sparks, cellFlash, cellRing, cellStar, flames, pulseRings;
            Ribbon trailGlow, trailCore;
            Ribbon[] bladeGlow, bladeCore;
            BoltSet arcs;
            bool[] hitDone; float[] hitAt; bool swingPlayed, impactPlayed;
            float startX, endX, targetX, y, z, flyStart, flySeconds, impactAt, fallAt;
            const float Ease = 1.5f;        // o voo arranca e vai acelerando até cravar

            public override void Begin()
            {
                s = player.stormAxe;
                y = cells[0].y; z = cells[0].z;
                var first = cells[0].x; var last = cells[cells.Count - 1].x;
                startX = first - 1.05f * cell;
                targetX = last + s.targetGap * cell;
                var cam = player.ViewCam;
                if (cam != null) targetX = Mathf.Min(targetX, cam.transform.position.x + cam.orthographicSize * cam.aspect - 0.5f * s.targetSize * cell);
                targetX = Mathf.Max(targetX, last + 0.4f * cell);
                endX = targetX - 0.34f * s.targetSize * cell;                 // o machado para com a lâmina dentro do alvo
                flyStart = s.appearSeconds + s.windupSeconds;
                flySeconds = Mathf.Clamp((endX - startX) / Mathf.Max(0.1f, s.speed * cell), Mathf.Min(s.flySeconds.x, s.flySeconds.y), Mathf.Max(s.flySeconds.x, s.flySeconds.y));
                impactAt = flyStart + flySeconds;
                fallAt = impactAt + s.stuckSeconds;
                duration = fallAt + s.fallSeconds;
                hitDone = new bool[cells.Count]; hitAt = new float[cells.Count];
                for (var i = 0; i < cells.Count; i++)
                    hitAt[i] = flyStart + flySeconds * Mathf.Pow(Mathf.Clamp01((cells[i].x - startX) / Mathf.Max(0.01f, endX - startX)), 1f / Ease);
                lastHitAt = hitAt[cells.Count - 1];

                dim = Add(Solid, -2, false);
                var bursts = Mathf.Min(cells.Count, 14);
                cellFlash = new SpriteRenderer[bursts]; cellRing = new SpriteRenderer[bursts]; cellStar = new SpriteRenderer[bursts];
                for (var i = 0; i < bursts; i++) { cellFlash[i] = Add(GlowDot, 6); cellRing[i] = Add(CrossStar, 7); cellStar[i] = Add(CrossStar, 8); }
                trailGlow = player.MakeRibbon("Rastro de energia (halo)", 9, objects);
                trailCore = player.MakeRibbon("Rastro de energia", 10, objects);
                motes = new SpriteRenderer[s.motes];
                for (var i = 0; i < motes.Length; i++) motes[i] = Add(GlowDot, 11);
                target = Add(stormTargetSprite, 12, false);
                aura = Add(GlowDot, 13);
                // labaredas azuis em volta (o mesmo desenho da aura da poção); sem o shader, valem as chamas antigas
                var stormMaterial = StormAuraMaterial;
                if (stormMaterial != null) { storm = Add(Solid, 13, false); storm.sharedMaterial = stormMaterial; }
                flames = new SpriteRenderer[storm != null ? 0 : s.flames];
                for (var i = 0; i < flames.Length; i++) flames[i] = Add(GlowDot, 13);
                auraHot = Add(GlowDot, 13);
                pulseRings = new SpriteRenderer[s.pulseRings];
                for (var i = 0; i < pulseRings.Length; i++) pulseRings[i] = Add(i % 2 == 0 ? BombRingLine : BombRingMagenta, 14);
                ring = Add(BombRingLine, 14);
                bladeGlow = new Ribbon[s.blades]; bladeCore = new Ribbon[s.blades];
                for (var i = 0; i < s.blades; i++) { bladeGlow[i] = player.MakeRibbon("Lâmina de energia (halo)", 14, objects); bladeCore[i] = player.MakeRibbon("Lâmina de energia", 15, objects); }
                ghosts = new SpriteRenderer[s.ghosts];
                for (var i = 0; i < ghosts.Length; i++) ghosts[i] = Add(stormAxeSprite, 15);
                axe = Add(stormAxeSprite, 16, false);
                lit = Add(GlowDot, 17);
                arcs = new BoltSet(player, objects, 18, Mathf.Max(2, (s.arcs + StormBolts) * 2));
                arcs.Style(0.55f, 3.0f, 0.8f, StormBoltCore, StormBoltPurple);      // eletricidade roxa: fina, quebrada, com halo
                waveOuter = Add(BombRingMagenta, 19);
                wave = Add(BombRingLine, 20);
                flash = Add(BombCoreWhite, 21);
                star = Add(CrossStar, 21);
                sparks = new SpriteRenderer[s.sparkCount];
                for (var i = 0; i < sparks.Length; i++) sparks[i] = Add(GlowDot, 21);
            }

            /// Onde o machado está (x) no instante "time".
            float XAt(float time)
            {
                if (time <= s.appearSeconds) return startX;
                if (time < flyStart) return startX - 0.3f * cell * Mathf.Sin(Mathf.PI * 0.5f * (time - s.appearSeconds) / Mathf.Max(0.01f, s.windupSeconds));
                var f = Mathf.Clamp01((time - flyStart) / flySeconds);
                return Mathf.Lerp(startX - 0.3f * cell * (1f - Smooth(f / 0.15f)), endX, Mathf.Pow(f, Ease));
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var off = A(Color.white, 0f);
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);
                var appear = Mathf.Clamp01(t / s.appearSeconds);
                var flying = t >= flyStart && t < impactAt;
                var after = t - impactAt;                 // segundos depois de cravar (negativo antes)
                var falling = t - fallAt;                 // segundos caindo (negativo antes)
                var fallFade = falling <= 0f ? 1f : 1f - Smooth((falling - s.fallSeconds * 0.35f) / (s.fallSeconds * 0.65f));
                var drop = falling <= 0f ? 0f : 0.5f * 24f * cell * falling * falling;
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f * s.pulseHz);
                var beat = pulse * pulse;                 // batida mais seca que um seno

                PlaceDim(dim, p.ViewCam, z, (dimScreen ? s.dimAlpha : 0f) * Smooth(t / 0.15f) * (1f - Smooth((after - 0.1f) / 0.35f)));

                if (!swingPlayed && t >= flyStart) { swingPlayed = true; BoosterSounds.Play(BoosterSounds.AxeSwing); }
                if (!impactPlayed && after >= 0f) { impactPlayed = true; BoosterSounds.Play(BoosterSounds.AxeImpact); }

                // ---------- as peças estouram quando o machado passa
                var x = XAt(t);
                for (var i = 0; i < cells.Count; i++)
                    if (!hitDone[i] && t >= hitAt[i]) { hitDone[i] = true; onHit?.Invoke(i); }
                for (var i = 0; i < cellFlash.Length; i++)
                {
                    var age = t - hitAt[i];
                    if (!hitDone[i] || age > 0.34f) { cellFlash[i].color = cellRing[i].color = cellStar[i].color = off; continue; }
                    var u = age / 0.34f;
                    var tint = colors != null && i < colors.Count && colors[i].a > 0.5f ? Color.Lerp(colors[i], s.energyColor, 0.45f) : s.energyColor;
                    Place(cellFlash[i], cells[i], cell * (0.9f + 0.7f * u), cell * (0.9f + 0.7f * u), A(tint, 0.75f * (1f - u)));
                    Place(cellRing[i], cells[i], cell * 0.55f * (1f - 0.5f * u), cell * (1.1f + 1.5f * EaseOut(u)), A(X(Color.Lerp(tint, Color.white, 0.5f), warm), (1f - u) * (1f - u)));
                    // o corte: um risco de luz inclinado
                    Place(cellStar[i], cells[i], cell * 1.5f * (0.5f + 0.5f * EaseOut(u)), cell * 0.5f, A(X(Color.white, hdr), (1f - u) * (1f - u)), 32f);
                }

                // ---------- MACHADO: gira o tempo todo; quando crava, para apontando para o alvo e treme
                var angle = -s.spin * Mathf.Max(0f, t - s.appearSeconds * 0.3f);
                var size = s.axeSize * cell * (0.3f + 0.7f * EaseOutBack(appear));
                var at = new Vector3(x, y, z);
                if (after >= 0f)
                {
                    angle = -90f + 14f * Mathf.Exp(-after * 14f) * Mathf.Cos(after * 46f);        // cravado: cabo para trás, tremendo e parando
                    at.x = endX + 0.06f * cell * Mathf.Exp(-after * 16f);
                    at.y -= drop;
                    if (falling > 0f) angle -= 150f * falling;
                }
                var shown = Smooth(t / 0.06f) * fallFade;
                Place(axe, at, size, size, A(Color.white, shown), angle);
                var energy = s.energyAlpha * shown * (after < 0f ? 1f : 1f - Smooth(after / 0.3f));
                var spinning = after < 0f ? 1f : 0f;

                // ENERGIA PULSANTE: aura que bate, aro de luz, o próprio machado aceso e cópias de luz atrás do giro
                var swell = 1f + 0.22f * beat;
                var blue = storm != null;
                Place(aura, at, size * 2.7f * swell, size * 2.7f * swell, A(blue ? StormAuraDeep : s.energyOuter, (blue ? 0.3f : 0.85f) * energy * (0.65f + 0.35f * beat)));
                Place(auraHot, at, size * 1.6f * swell, size * 1.6f * swell, A(X(Color.Lerp(blue ? StormAuraMid : s.energyColor, Color.white, 0.35f), warm), (blue ? 0.22f : 0.85f) * energy * (0.55f + 0.45f * beat)));
                if (blue)
                {
                    // parado as labaredas sobem; no voo o quadro deita e elas correm para trás
                    var lean = 90f * Smooth((t - flyStart) / 0.14f) * spinning;
                    var wide = size * StormAuraSize * (1f + 0.10f * beat);
                    var rise = Quaternion.Euler(0f, 0f, lean) * Vector3.up;
                    Place(storm, at + rise * (wide * 0.08f), wide, wide, A(Color.white, Mathf.Clamp01(energy)), lean);
                    var material = storm.sharedMaterial;
                    material.SetFloat(StormT, t); material.SetFloat(StormPower, StormAuraPower * (0.85f + 0.3f * beat));
                    material.SetColor(StormDeep, StormAuraDeep); material.SetColor(StormMid, StormAuraMid); material.SetColor(StormHot, StormAuraHot);
                }

                // CHAMAS da aura: línguas de energia. Com ele parado sobem em volta (aura de RPG); no voo são varridas para trás.
                for (var i = 0; i < flames.Length; i++)
                {
                    var life = 0.24f + 0.2f * Hash(i, 931);
                    var clock = t / life + Hash(i, 932);
                    var u = clock - Mathf.Floor(clock);
                    var born = t - u * life;
                    if (born < 0.04f || born > impactAt) { flames[i].color = off; continue; }
                    var round = Mathf.FloorToInt(clock);
                    var around = Hash(i, 933 + round) * Mathf.PI * 2f;
                    var swept = Smooth((born - flyStart) / 0.12f);
                    var flow = Vector3.Lerp(Vector3.up, new Vector3(-1f, 0.3f * Mathf.Sin(around), 0f), swept).normalized;
                    var root = new Vector3(XAt(born), y, z) + new Vector3(Mathf.Cos(around), Mathf.Sin(around) * (1f - 0.4f * (1f - swept)) - 0.25f * (1f - swept), 0f) * (size * (0.3f + 0.28f * Hash(i, 934)));
                    var where = root + flow * (size * (0.15f + (0.8f + 0.5f * Hash(i, 935)) * u)) + new Vector3(Mathf.Sin(u * 9f + i) * 0.05f * size * (1f - swept), 0f, 0f);
                    var tongue = size * (0.5f + 0.4f * Hash(i, 936)) * (1f - 0.45f * u) * (1f + 0.25f * beat);
                    var flameColor = u < 0.35f ? Color.Lerp(Color.white, s.energyColor, u / 0.35f) : Color.Lerp(s.energyColor, s.energyOuter, (u - 0.35f) / 0.65f);
                    PlaceStreak(flames[i], where, flow, tongue, size * 0.2f * (1f - 0.5f * u), A(X(flameColor, warm), s.flameAlpha * energy * Smooth(u / 0.12f) * (1f - u)));
                }

                // ONDAS: a cada pulso sai um aro que abre e some
                for (var i = 0; i < pulseRings.Length; i++)
                {
                    var clock = t * s.pulseHz / pulseRings.Length + i / (float)pulseRings.Length;
                    var u = clock - Mathf.Floor(clock);
                    var wide = size * (0.8f + 1.5f * EaseOut(u)) / BombRing;
                    Place(pulseRings[i], at, wide, wide, A(X(i % 2 == 0 ? Color.Lerp(blue ? StormAuraMid : s.energyColor, Color.white, 0.4f) : blue ? StormAuraDeep : s.energyOuter, warm), (blue ? 0.45f : 0.7f) * energy * spinning * (1f - u) * (1f - u)));
                }

                // REDEMOINHO: lâminas de energia em meia-lua girando junto com o machado (cabeça clara, cauda que afina)
                for (var b = 0; b < bladeCore.Length; b++)
                {
                    var head = (angle + b * 360f / bladeCore.Length) * Mathf.Deg2Rad;
                    var radius = size * (0.66f + 0.07f * beat + 0.05f * b);
                    var bladeOn = s.bladeAlpha * energy * spinning * Smooth(appear);
                    for (var k = 0; k <= RibbonSegments; k++)
                    {
                        var q = k / (float)RibbonSegments;
                        var a = head + q * 2.3f;                  // o giro é horário: a cauda fica para trás, no sentido anti-horário
                        var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        var point = at + radial * (radius * (1f - 0.12f * q));
                        var w = size * 0.2f * Mathf.Min(1f, q * 10f) * Mathf.Pow(1f - q, 1.3f) * (1f + 0.3f * beat);
                        bladeCore[b].v[2 * k] = point - radial * (w * 0.4f); bladeCore[b].v[2 * k + 1] = point + radial * (w * 0.4f);
                        bladeGlow[b].v[2 * k] = point - radial * (w * 1.3f); bladeGlow[b].v[2 * k + 1] = point + radial * (w * 1.3f);
                        var bladeColor = X(Color.Lerp(Color.white, s.energyColor, Mathf.Clamp01(q * 2f)), hdr); bladeColor.a = Mathf.Clamp01(bladeOn * (1f - q));
                        bladeCore[b].c[2 * k] = bladeColor; bladeCore[b].c[2 * k + 1] = bladeColor;
                        bladeColor = Color.Lerp(s.energyColor, blue ? StormAuraDeep : s.energyOuter, Mathf.Clamp01(q * 1.5f)); bladeColor.a = Mathf.Clamp01(0.75f * bladeOn * (1f - q));
                        bladeGlow[b].c[2 * k] = bladeColor; bladeGlow[b].c[2 * k + 1] = bladeColor;
                    }
                    bladeCore[b].mesh.vertices = bladeCore[b].v; bladeCore[b].mesh.colors = bladeCore[b].c;
                    bladeGlow[b].mesh.vertices = bladeGlow[b].v; bladeGlow[b].mesh.colors = bladeGlow[b].c;
                }
                var aro = size * (1.05f + 0.25f * beat) / BombRing;
                Place(ring, at, aro, aro, A(X(Color.Lerp(s.energyColor, Color.white, 0.5f), hdr), 0.25f * energy * spinning * beat));
                p.PlaceLit(lit, axe, Color.Lerp(s.energyColor, Color.white, 0.55f), shown * (after < 0f ? 0.3f + 0.45f * beat : 0.8f * (1f - Smooth(after / 0.22f))));
                for (var k = 0; k < ghosts.Length; k++)
                {
                    var back = (k + 1f) / (ghosts.Length + 1f);
                    var ghostAt = new Vector3(XAt(t - 0.022f * (k + 1)), y, z);
                    Place(ghosts[k], ghostAt, size, size, A(X(Color.Lerp(s.energyColor, blue ? StormAuraDeep : s.energyOuter, back), warm), 0.42f * energy * spinning * (1f - back)), angle + 26f * (k + 1));
                }
                arcs.Begin();
                if (energy > 0.02f && !blue)
                    for (var i = 0; i < s.arcs; i++)
                    {
                        var a0 = i / (float)Mathf.Max(1, s.arcs) * Mathf.PI * 2f + t * 5f;
                        var a1 = a0 + 1.2f + 0.6f * Mathf.Sin(t * 4f + i * 1.9f);
                        arcs.Arc(at + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * (size * 0.4f), at + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * (size * 0.58f), t, 900 + i, energy, cell, 0.3f, true, 0.6f);
                    }
                // eletricidade da arma: fios roxos bem finos que aparecem de vez em quando numa parte do machado e correm de um
                // lado para o outro, presos ao desenho (giram junto com ele)
                if (energy > 0.02f)
                {
                    var turn = Quaternion.Euler(0f, 0f, angle);
                    for (var i = 0; i < StormBolts; i++)
                    {
                        var window = t / StormBoltSeconds + i * 0.37f;
                        var strike = Mathf.FloorToInt(window);
                        if (Hash(i, 965 + strike) > StormBoltChance) continue;      // na maior parte do tempo este fio está apagado
                        var u = window - strike;
                        // dois pontos do machado, em lados opostos; o fio desliza enquanto dura
                        var a0 = Hash(i, 960 + strike) * Mathf.PI * 2f;
                        var a1 = a0 + Mathf.PI + (Hash(i, 961 + strike) - 0.5f) * 1.6f;
                        var slide = (Hash(i, 963 + strike) - 0.5f) * 1.4f * u;
                        var from = new Vector3(Mathf.Cos(a0 + slide), Mathf.Sin(a0 + slide), 0f) * (size * (0.16f + 0.26f * Hash(i, 962 + strike)));
                        var to = new Vector3(Mathf.Cos(a1 + slide), Mathf.Sin(a1 + slide), 0f) * (size * (0.16f + 0.26f * Hash(i, 964 + strike)));
                        var fade = Mathf.Sin(Mathf.PI * u);
                        arcs.Arc(at + turn * from, at + turn * to, t, 940 + i, energy * fade * 1.8f, cell, 0.18f * (Hash(i, 966 + strike) - 0.5f), false, 0.85f);
                    }
                }
                arcs.End();

                // ---------- RASTRO de energia: fita reta atrás dele, que engrossa e afina no pulso
                var flown = Mathf.Max(0f, x - startX);
                var tail = Mathf.Min(s.trailCells * cell, flown);
                var trailOn = (flying ? 1f : after >= 0f ? 1f - Smooth(after / 0.18f) : 0f) * Smooth(flown / (0.6f * cell));
                for (var k = 0; k <= RibbonSegments; k++)
                {
                    var q = k / (float)RibbonSegments;
                    var point = new Vector3(x - q * tail, y, z);
                    var throb = 0.8f + 0.3f * Mathf.Sin(q * 16f - t * 34f);
                    var width = s.trailWidth * cell * Mathf.Pow(1f - q, 0.75f) * throb;
                    trailCore.v[2 * k] = point + Vector3.down * (width * 0.22f); trailCore.v[2 * k + 1] = point + Vector3.up * (width * 0.22f);
                    trailGlow.v[2 * k] = point + Vector3.down * (width * 0.9f); trailGlow.v[2 * k + 1] = point + Vector3.up * (width * 0.9f);
                    var col = X(Color.Lerp(Color.white, s.energyColor, Mathf.Clamp01(q * 1.6f)), hdr); col.a = Mathf.Clamp01(1.3f * trailOn * (1f - q));
                    trailCore.c[2 * k] = col; trailCore.c[2 * k + 1] = col;
                    col = Color.Lerp(s.energyColor, s.energyOuter, Mathf.Clamp01(q * 1.3f)); col.a = Mathf.Clamp01(0.9f * trailOn * Mathf.Pow(1f - q, 0.8f));
                    trailGlow.c[2 * k] = col; trailGlow.c[2 * k + 1] = col;
                }
                trailCore.mesh.vertices = trailCore.v; trailCore.mesh.colors = trailCore.c;
                trailGlow.mesh.vertices = trailGlow.v; trailGlow.mesh.colors = trailGlow.c;

                // grãos de energia soltos pelo caminho
                for (var i = 0; i < motes.Length; i++)
                {
                    var life = 0.32f + 0.3f * Hash(i, 911);
                    var clock = t / life + Hash(i, 912);
                    var u = clock - Mathf.Floor(clock);
                    var born = t - u * life;
                    if (born < flyStart || born > impactAt) { motes[i].color = off; continue; }
                    var round = Mathf.FloorToInt(clock);
                    var side = Hash(i, 913 + round) * 2f - 1f;
                    var where = new Vector3(XAt(born) - 0.2f * cell * u, y + side * cell * (0.18f + 0.5f * u), z);
                    var grain = cell * 0.13f * (0.5f + 0.9f * Hash(i, 914)) * (1f - 0.6f * u);
                    Place(motes[i], where, grain, grain, A(X(i % 3 == 0 ? Color.white : i % 3 == 1 ? s.energyColor : s.energyOuter, warm), (1f - u) * Smooth(u / 0.08f)));
                }

                // ---------- ALVO: surge no fim da linha quando o machado dispara; leva o golpe, cai junto
                var pop = Mathf.Clamp01((t - flyStart) / 0.2f);
                if (t < flyStart) target.color = off;
                else
                {
                    var knock = after >= 0f ? Mathf.Exp(-after * 12f) : 0f;
                    var targetSize = s.targetSize * cell * (0.2f + 0.8f * EaseOutBack(pop));
                    var targetAt = new Vector3(targetX + 0.12f * cell * knock, y - drop, z);
                    Place(target, targetAt, targetSize * (1f - 0.12f * knock), targetSize * (1f + 0.1f * knock), A(Color.white, Smooth(pop / 0.3f) * fallFade), falling > 0f ? 70f * falling : 0f);
                    // a arte olha para a direita: espelha para ficar de frente para o machado, que vem da esquerda
                    target.transform.rotation = Quaternion.Euler(0f, 180f, falling > 0f ? -70f * falling : 0f);
                }

                // ---------- IMPACTO no alvo
                if (after < 0f)
                {
                    flash.color = star.color = wave.color = waveOuter.color = off;
                    for (var i = 0; i < sparks.Length; i++) sparks[i].color = off;
                    return;
                }
                var hitPoint = new Vector3(targetX - 0.1f * cell, y, z);
                var burst = EaseOut(Mathf.Clamp01(after / 0.14f));
                var flashSize = s.flashSize * cell * (0.5f + 0.6f * burst);
                Place(flash, hitPoint, flashSize, flashSize, A(Color.white, 1f - Smooth(after / 0.2f)));
                Place(star, hitPoint, flashSize * 1.6f, flashSize * 1.6f, A(X(Color.Lerp(s.energyColor, Color.white, 0.6f), hdr), 0.9f * (1f - Smooth(after / 0.26f))), 20f + after * 50f);
                var open = 1.7f * cell * (0.25f + 0.75f * EaseOut(Mathf.Clamp01(after / 0.3f))) / BombRing;
                Place(wave, hitPoint, open, open, A(X(Color.Lerp(s.energyColor, Color.white, 0.5f), hdr), 1f - Smooth(after / 0.32f)));
                var openOuter = 2.2f * cell * (0.2f + 0.8f * EaseOut(Mathf.Clamp01(after / 0.42f))) / BombRing;
                Place(waveOuter, hitPoint, openOuter, openOuter, A(s.energyOuter, 0.8f * (1f - Smooth(after / 0.45f))));
                for (var i = 0; i < sparks.Length; i++)
                {
                    var life = 0.26f + 0.22f * Hash(i, 921);
                    var u = after / life;
                    if (u >= 1f) { sparks[i].color = off; continue; }
                    var direction = Mathf.PI * (0.5f + (i + Hash(i, 922)) / sparks.Length);      // para trás, de onde ele veio
                    var dir = new Vector3(Mathf.Cos(direction), Mathf.Sin(direction), 0f);
                    var where = hitPoint + dir * (cell * (0.2f + (0.9f + 0.8f * Hash(i, 923)) * EaseOut(u)));
                    PlaceStreak(sparks[i], where, dir, cell * 0.42f * (1f - 0.6f * u), cell * 0.09f, A(X(i % 3 == 0 ? Color.white : i % 3 == 1 ? s.energyColor : s.energyOuter, hdr), 1f - u * u));
                }
            }
        }
    }
}
