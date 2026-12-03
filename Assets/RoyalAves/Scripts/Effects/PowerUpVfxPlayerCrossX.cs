// Cross-X (o mecanismo que substituiu o line cleaner): brilho violeta atrás da peça, eletricidade saindo da engrenagem
// para o corpo dos mísseis e raios soltos em volta, enquanto ela está parada no tabuleiro. No uso, o disparo dos quatro
// mísseis usa o efeito de linha (cauda de fogo + cabeças) com raios por cima (ver LineEffect, "electric").
// Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais); o efeito parado fica fora do limite "maxActive".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class CrossXSettings
        {
            [Header("Mecanismo")]
            [Tooltip("De quanto em quanto tempo os mísseis giram 45° e trocam de modo (cruz ↔ X), em segundos.")]
            [Min(0.5f)] public float turnEvery = 5f;
            [Tooltip("Duração do giro de troca de modo.")]
            [Min(0.05f)] public float turnSeconds = 0.45f;
            [Tooltip("Giro constante da engrenagem, em graus por segundo.")]
            public float gearSpin = 110f;
            [Tooltip("Tamanho dos mísseis no modo cruz (+), em relação ao modo X. Em cruz as pontas apontam para os lados da casa, que são mais curtos que as diagonais; abaixo de 1 elas ficam dentro da casa.")]
            [Range(0.5f, 1f)] public float crossScale = 0.74f;

            [Header("Brilho atrás da peça")]
            [Range(0f, 1.5f)] public float glowAlpha = 0.55f;
            [Tooltip("Contorno de luz colado na peça (o mesmo tipo de brilho da flecha). É o que faz a peça parecer acesa.")]
            [Range(0f, 1.5f)] public float rimAlpha = 0.95f;
            [Tooltip("Raios curtos de luz girando devagar atrás da peça.")]
            [Range(0, 16)] public int rays = 10;
            [Range(0f, 1.5f)] public float rayAlpha = 0.6f;
            [Tooltip("Comprimento dos raios, em casas.")]
            [Min(0)] public float rayLength = 0.5f;
            [Tooltip("Giro dos raios, em graus por segundo.")]
            public float raySpin = 18f;
            public Color rayColorA = new Color(0.78f, 0.36f, 1f);
            public Color rayColorB = new Color(1f, 0.42f, 0.9f);
            [Tooltip("Pontos de luz orbitando a peça.")]
            [Range(0, 6)] public int motes = 3;
            [Tooltip("Tamanho do brilho, em casas.")]
            [Min(0)] public float glowSize = 1.2f;
            public Color glowColor = new Color(0.72f, 0.34f, 1f);
            public Color glowCore = new Color(0.95f, 0.8f, 1f);
            [Tooltip("Desenha o brilho atrás das peças do tabuleiro (camada e ordem abaixo). Desligado, fica por cima delas.")]
            public bool behindPieces = true;
            public string sortingLayer = "Default";
            public int sortingOrder = 1;
            [Tooltip("Brilhinhos mágicos piscando em volta da peça.")]
            [Range(0, 12)] public int sparkles = 8;
            [Tooltip("Tamanho dos brilhinhos, em casas.")]
            [Min(0)] public float sparkleSize = 0.16f;

            [Header("Eletricidade")]
            [Range(0f, 1.5f)] public float boltAlpha = 0.85f;
            [Tooltip("Espessura do raio, em relação aos raios do talismã (1 = igual).")]
            [Range(0.1f, 1.5f)] public float boltWidth = 0.34f;
            [Tooltip("Largura do brilho em volta do fio do raio (em espessuras do fio).")]
            [Range(1f, 5f)] public float boltGlow = 2.3f;
            [Tooltip("Quanto o raio ziguezagueia (1 = igual aos raios do talismã).")]
            [Range(0.2f, 1.5f)] public float boltJag = 0.6f;
            [Tooltip("Cor do fio (miolo) do raio.")]
            public Color boltCore = new Color(0.94f, 0.84f, 1f);
            [Tooltip("Cor do brilho em volta do raio.")]
            public Color boltColor = new Color(0.62f, 0.22f, 1f);
            [Tooltip("Onde o raio sai da engrenagem, em casas a partir do centro.")]
            [Min(0)] public float gearRadius = 0.11f;
            [Tooltip("Onde o raio chega no corpo do míssil, em casas a partir do centro.")]
            [Min(0)] public float bodyRadius = 0.3f;
            [Tooltip("Raios soltos em volta da peça.")]
            [Min(0)] public int sprigs = 2;
            [Tooltip("Até onde os raios soltos chegam, em casas.")]
            [Min(0)] public float sprigReach = 0.44f;

            /// Tamanho dos mísseis para um ângulo (em graus, 0 = X como na arte, 45 = cruz).
            public float RocketScale(float angle) => Mathf.Lerp(1f, crossScale, 0.5f - 0.5f * Mathf.Cos(angle * 4f * Mathf.Deg2Rad));
        }

        [Header("Cross-X: mecanismo, brilho e eletricidade")]
        public CrossXSettings crossX = new CrossXSettings();

        /// Liga o brilho e a eletricidade do Cross-X parado. follow: o desenho da peça; rockets: a camada dos mísseis
        /// (a eletricidade acompanha o ângulo dela). behind = false: brilho por cima das peças (preview).
        public IdleGlow PlayCrossXIdle(Transform follow, Transform rockets, float cell, bool behind = true)
        {
            if (follow == null) return null;
            var handle = new IdleGlow { Alive = true };
            var effect = new CrossXIdleEffect { player = this, follow = follow, rockets = rockets, cell = cell, handle = handle, behind = behind };
            effect.Begin();
            idleEffects.Add(effect);
            effect.Evaluate(0f);
            return handle;
        }

        /// Disparo do Cross-X: um míssil para cada ponta de "ends" (quatro, em cruz ou em X), com cauda de fogo e raios.
        /// cells: posição de cada casa atingida; colors: cor da peça de cada casa.
        public float PlayCrossX(Vector3 origin, IList<Vector3> ends, IList<Vector3> cells, IList<Color> colors, float cell, bool dimScreen = true)
        {
            if (lineCore == null || ends == null || ends.Count == 0) return 0f;
            var effect = new LineEffect { origin = origin, ends = ends, cells = cells, colors = colors, cell = cell, dimScreen = dimScreen, heads = true, electric = true };
            Launch(effect);
            return effect.duration;
        }

        sealed class CrossXIdleEffect : Effect
        {
            public Transform follow, rockets; public float cell; public IdleGlow handle; public bool behind;
            CrossXSettings s;
            SpriteRenderer source, halo, rim, rimTight, core;
            SpriteRenderer[] sparkles, rays, motes;
            BoltSet bolts;
            Vector3 center;
            float endAt = -1f;
            const float FadeOut = 0.2f;

            public override void Begin()
            {
                s = player.crossX;
                duration = float.MaxValue;
                center = follow.position;
                source = follow.GetComponent<SpriteRenderer>();
                rays = new SpriteRenderer[s.rays * 2];
                for (var i = 0; i < rays.Length; i++) rays[i] = Add(GlowDot, -6);
                halo = Add(GlowDot, -6);
                rim = Add(RimHaloWide, -5);
                rimTight = Add(RimHalo, -5);
                core = Add(GlowDot, -5);
                if (behind && s.behindPieces)
                    foreach (var sr in sprites) { sr.sortingLayerName = s.sortingLayer; sr.sortingOrder = s.sortingOrder; }
                sparkles = new SpriteRenderer[s.sparkles];
                for (var i = 0; i < sparkles.Length; i++) sparkles[i] = Add(CrossStar, 6);
                motes = new SpriteRenderer[s.motes * 2];
                for (var i = 0; i < motes.Length; i++) motes[i] = Add(GlowDot, 6);
                bolts = new BoltSet(player, objects, 6, (4 + s.sprigs) * 2);        // por cima da peça
                bolts.Style(s.boltWidth, s.boltGlow, s.boltJag, s.boltCore, s.boltColor);
            }

            protected override void OnRelease() { handle.Alive = false; }

            public override void Evaluate(float t)
            {
                var alive = follow != null && follow.gameObject.activeInHierarchy && (source == null || source.enabled);
                if (alive) center = follow.position;
                if ((!alive || handle.stopped) && endAt < 0f) endAt = t;
                if (endAt >= 0f && t - endAt >= FadeOut) { duration = age; handle.Alive = false; }

                var p = player;
                var I = Smooth((t - 0.2f) / 0.4f) * (endAt < 0f ? 1f : 1f - Smooth((t - endAt) / FadeOut));
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.2f);
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);

                // brilho violeta atrás, com miolo claro
                var size = s.glowSize * cell * (0.92f + 0.08f * pulse);
                Place(halo, center, size, size, A(s.glowColor, 0.6f * s.glowAlpha * I));
                // contorno emissivo colado na peça (como o da flecha): luz forte e clara na borda, halo violeta em volta
                var rimRadius = RoundRadius(source, cell * 0.4f);
                Place(rimTight, center, rimRadius * 4f, rimRadius * 4f, A(X(Color.Lerp(s.glowColor, Color.white, 0.4f), hdr), s.rimAlpha * I * (0.85f + 0.15f * pulse)));
                Place(rim, center, rimRadius * 4f, rimRadius * 4f, A(X(s.glowColor, warm), 0.9f * s.rimAlpha * I));

                // raios curtos girando devagar, alternando violeta e rosa, cada um pulsando no seu tempo
                var rayCount = rays.Length / 2;
                for (var j = 0; j < rayCount; j++)
                {
                    var rayAngle = (j + 0.5f) / rayCount * Mathf.PI * 2f + t * s.raySpin * Mathf.Deg2Rad;
                    var direction = new Vector3(Mathf.Cos(rayAngle), Mathf.Sin(rayAngle), 0f);
                    var beat = 0.7f + 0.3f * Mathf.Sin(t * 2.4f + j * 2.1f);
                    var tint = Color.Lerp(s.rayColorA, s.rayColorB, 0.5f + 0.5f * Mathf.Sin(t * 0.9f + j * 1.3f));
                    var length = s.rayLength * cell * (0.65f + 0.35f * Hash(j, 951)) * beat;
                    var width = 0.2f * cell * (0.7f + 0.6f * Hash(j, 952));
                    var at = center + direction * (rimRadius * 0.7f + length * 0.5f);
                    PlaceStreak(rays[2 * j], at, direction, length, width, A(tint, 0.6f * s.rayAlpha * I));
                    PlaceStreak(rays[2 * j + 1], at, direction, length * 0.8f, width * 0.28f, A(X(Color.Lerp(tint, Color.white, 0.6f), warm), 0.8f * s.rayAlpha * I * beat));
                }

                // pontos de luz orbitando a peça em elipses inclinadas, cada um com um rastro curto
                for (var j = 0; j < motes.Length / 2; j++)
                {
                    var tilt = (j * 62f - 30f) * Mathf.Deg2Rad;
                    var speed = (1.5f + 0.5f * j) * (j % 2 == 0 ? 1f : -1f);
                    for (var k = 0; k < 2; k++)
                    {
                        var orbit = t * speed + j * 2.1f - k * 0.22f * Mathf.Sign(speed);
                        var lx = Mathf.Cos(orbit) * 0.44f * cell; var ly = Mathf.Sin(orbit) * 0.17f * cell;
                        var at = center + new Vector3(lx * Mathf.Cos(tilt) - ly * Mathf.Sin(tilt), lx * Mathf.Sin(tilt) + ly * Mathf.Cos(tilt), 0f);
                        var moteSize = cell * (k == 0 ? 0.1f : 0.065f);
                        Place(motes[2 * j + k], at, moteSize, moteSize, A(X(Color.Lerp(s.glowCore, j % 2 == 0 ? s.rayColorB : s.glowColor, 0.4f), hdr), (k == 0 ? 0.9f : 0.45f) * I));
                    }
                }
                Place(core, center, size * 0.5f, size * 0.5f, A(s.glowCore, 0.4f * s.glowAlpha * I));

                // brilhinhos mágicos: nascem em volta da peça, sobem um pouco e piscam
                for (var i = 0; i < sparkles.Length; i++)
                {
                    var life = 1.1f + 0.9f * Hash(i, 940);
                    var clock = t / life + Hash(i, 941);
                    var round = Mathf.FloorToInt(clock); var u = clock - round;
                    var sparkAngle = Hash(i, 942 + round * 3) * Mathf.PI * 2f;
                    var radius = (0.26f + 0.2f * Hash(i, 943 + round * 3)) * cell;
                    var at = center + new Vector3(Mathf.Cos(sparkAngle) * radius, Mathf.Sin(sparkAngle) * radius + 0.1f * cell * u, 0f);
                    var twinkle = Mathf.Sin(Mathf.PI * u);
                    var starSize = s.sparkleSize * cell * (0.6f + 0.8f * Hash(i, 944 + round)) * (0.5f + 0.5f * twinkle);
                    Place(sparkles[i], at, starSize, starSize, A(X(Color.Lerp(s.glowCore, s.glowColor, 0.35f), hdr), twinkle * twinkle * I));
                }

                // eletricidade: da engrenagem para o corpo de cada míssil (os mísseis estão a 45° na arte) e raios soltos em volta
                var turn = (rockets != null ? rockets.eulerAngles.z : 0f) + 45f;
                var shrink = rockets != null ? s.RocketScale(rockets.localEulerAngles.z) : 1f;      // os mísseis encolhem no modo cruz
                bolts.Begin();
                for (var k = 0; k < 4; k++)
                {
                    var angle = (turn + k * 90f) * Mathf.Deg2Rad;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    bolts.Arc(center + direction * (s.gearRadius * cell), center + direction * (s.bodyRadius * shrink * cell), t, 900 + k, s.boltAlpha * I, cell,
                        0.14f * (k % 2 == 0 ? 1f : -1f), false, 0.55f);
                }
                for (var j = 0; j < s.sprigs; j++)
                {
                    var slot = Mathf.FloorToInt(t * 2.5f + j * 0.37f);
                    var angle = Hash(j, 910 + slot) * Mathf.PI * 2f;
                    var bend = (Hash(j, 930 + slot) - 0.5f) * 0.9f;
                    var from = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (0.2f * cell);
                    var to = center + new Vector3(Mathf.Cos(angle + bend), Mathf.Sin(angle + bend), 0f) * (s.sprigReach * cell);
                    bolts.Arc(from, to, t, 920 + j, 0.7f * s.boltAlpha * I, cell, 0.16f, true, 0.3f);
                }
                bolts.End();
            }
        }
    }
}
