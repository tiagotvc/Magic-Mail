// Vento de giro do seeker (o rotor dourado): arcos de vento correndo em volta dele no sentido do giro, um aro que
// abre e pontinhos lançados para fora. Usado no giro rápido de tempos em tempos (peça parada no tabuleiro) e,
// em laço, durante o voo. Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais).
using System;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class WhirlSettings
        {
            [Header("Giro do seeker parado no tabuleiro")]
            [Tooltip("Intervalo entre um giro e outro, em segundos (sorteado entre os dois valores).")]
            public Vector2 idleEvery = new Vector2(3.5f, 7f);
            [Min(0.1f)] public float idleSeconds = 0.7f;
            [Tooltip("Voltas em cada giro.")]
            [Min(1)] public int idleTurns = 2;
            [Tooltip("Força do vento no giro de tempos em tempos (1 = igual ao do voo). Mais baixo = mais suave.")]
            [Range(0f, 1f)] public float idleWind = 0.38f;
            [Tooltip("Força do vento quando o seeker chega no tabuleiro.")]
            [Range(0f, 1f)] public float arrivalWind = 0.55f;
            [Header("Giro durante o voo")]
            [Tooltip("Graus por segundo.")]
            public float flightSpin = 1080f;
            [Header("Vento em volta do rotor")]
            [Range(0f, 1.5f)] public float windAlpha = 0.8f;
            [Tooltip("Raio dos arcos de vento, em casas.")]
            [Min(0)] public float windRadius = 0.52f;
            [Tooltip("Espessura dos arcos, em casas.")]
            [Min(0)] public float windWidth = 0.1f;
            [Tooltip("Voltas por segundo dos arcos de vento.")]
            public float windSpeed = 2.6f;
            [Min(0)] public int arcs = 3;
            [Min(0)] public int specks = 9;
            public Color windColor = new Color(1f, 0.95f, 0.62f);
            public Color windTail = new Color(1f, 0.62f, 0.14f);
            [Header("Órbita em volta do pião")]
            [Tooltip("Achatamento da órbita (1 = círculo). O aro do pião é visto de cima e inclinado, então a órbita é uma elipse.")]
            [Range(0.1f, 1f)] public float flatten = 0.36f;
            [Tooltip("Inclinação da órbita em graus, igual à do aro dourado do pião.")]
            public float tilt = -26f;
            [Tooltip("De onde o giro nasce, em casas a partir do centro do pião. Negativo em Y = embaixo, perto da ponta em que ele gira.")]
            public Vector2 origin = new Vector2(-0.14f, -0.34f);
            [Header("Reforço dourado no voo")]
            [Tooltip("Multiplica o brilho e a espessura dos arcos durante o voo (1 = igual ao giro parado).")]
            [Range(1f, 3f)] public float flightBoost = 2.5f;
            [Tooltip("Arcos a mais durante o voo.")]
            [Min(0)] public int flightExtraArcs = 3;
            [Tooltip("Brilho dourado em volta do pião no voo.")]
            [Range(0f, 1f)] public float flightGlow = 0.5f;
            [Tooltip("Aros dourados que abrem em volta do pião no voo (só a metade da frente aparece, a de trás fica escondida pelo pião).")]
            [Min(0)] public int flightRings = 3;
            [Tooltip("Estrelinhas piscando em volta do pião no voo.")]
            [Min(0)] public int flightSparkles = 16;
        }

        [Header("Seeker: giro e vento")]
        public WhirlSettings whirl = new WhirlSettings();

        /// Vento de giro em volta de "follow". seconds &lt;= 0: em laço, até "follow" sumir (voo).
        /// strength: 1 = vento cheio (voo); abaixo disso fica mais suave (menos aro, menos pontinhos, arcos mais lentos e finos).
        public void PlaySeekerWhirl(Transform follow, float seconds, float cell, float strength = 1f)
        {
            if (follow == null) return;
            if (FireworkRocket.LanternArt) return;      // a lanterna não leva o vento de giro (nem na chegada, nem parada, nem no voo)
            Launch(new SeekerWhirlEffect { follow = follow, seconds = seconds, cell = cell, strength = Mathf.Clamp01(strength) });
        }

        /// Fita em arco de elipse inclinada que só aparece na metade da frente (a de baixo): a metade de trás fica
        /// escondida, como se passasse por trás do pião. Corre no sentido do giro (a frente vai da esquerda para a direita).
        static void FrontRibbon(Ribbon ribbon, Vector3 center, float rx, float ry, float tiltDegrees, float head, float span, float width, Color headColor, Color tailColor, float alpha)
        {
            var tilt = tiltDegrees * Mathf.Deg2Rad;
            var cosT = Mathf.Cos(tilt); var sinT = Mathf.Sin(tilt);
            for (var k = 0; k <= RibbonSegments; k++)
            {
                var q = k / (float)RibbonSegments;
                var a = head - q * span;
                var lx = Mathf.Cos(a) * rx; var ly = Mathf.Sin(a) * ry;
                var tx = -Mathf.Sin(a) * rx; var ty = Mathf.Cos(a) * ry;
                var point = center + new Vector3(lx * cosT - ly * sinT, lx * sinT + ly * cosT, 0f);
                var tangent = new Vector3(tx * cosT - ty * sinT, tx * sinT + ty * cosT, 0f).normalized;
                var front = Smooth((0.2f - Mathf.Sin(a)) / 0.45f);
                var half = new Vector3(-tangent.y, tangent.x, 0f) * (width * Mathf.Pow(1f - q, 0.7f) * Smooth(q / 0.03f + 0.4f) * 0.5f);
                ribbon.v[2 * k] = point - half; ribbon.v[2 * k + 1] = point + half;
                var col = Color.Lerp(headColor, tailColor, Mathf.Clamp01(q * 1.6f));
                col.a = Mathf.Clamp01(alpha * Mathf.Pow(1f - q, 0.6f) * front);
                ribbon.c[2 * k] = col; ribbon.c[2 * k + 1] = col;
            }
            ribbon.mesh.vertices = ribbon.v; ribbon.mesh.colors = ribbon.c;
        }

        /// Meio aro da frente (a metade de baixo da elipse inclinada), de espessura igual, sumindo nas duas pontas.
        static void FrontHalfRing(Ribbon ribbon, Vector3 center, float rx, float ry, float tiltDegrees, float width, Color color, float alpha)
        {
            var tilt = tiltDegrees * Mathf.Deg2Rad;
            var cosT = Mathf.Cos(tilt); var sinT = Mathf.Sin(tilt);
            for (var k = 0; k <= RibbonSegments; k++)
            {
                var a = Mathf.PI * (1f + k / (float)RibbonSegments);
                var lx = Mathf.Cos(a) * rx; var ly = Mathf.Sin(a) * ry;
                var tx = -Mathf.Sin(a) * rx; var ty = Mathf.Cos(a) * ry;
                var point = center + new Vector3(lx * cosT - ly * sinT, lx * sinT + ly * cosT, 0f);
                var tangent = new Vector3(tx * cosT - ty * sinT, tx * sinT + ty * cosT, 0f).normalized;
                var half = new Vector3(-tangent.y, tangent.x, 0f) * (width * 0.5f);
                ribbon.v[2 * k] = point - half; ribbon.v[2 * k + 1] = point + half;
                var col = color; col.a = Mathf.Clamp01(alpha * Mathf.Pow(Mathf.Max(0f, -Mathf.Sin(a)), 0.6f));
                ribbon.c[2 * k] = col; ribbon.c[2 * k + 1] = col;
            }
            ribbon.mesh.vertices = ribbon.v; ribbon.mesh.colors = ribbon.c;
        }

        sealed class SeekerWhirlEffect : Effect
        {
            public Transform follow; public float seconds, cell, strength = 1f;
            // junção de dois power-ups: o giro fica no meio dos dois (followB), com o reforço dourado do voo (boosted) e mais rápido
            public Transform followB; public bool boosted; public float speed = 1f;
            bool strong;

            // O giro nasce embaixo do pião (na ponta), não no meio dele; acompanha o tamanho do pião no voo.
            Vector3 Origin() => follow.position + (Vector3)(s.origin * (cell * Mathf.Abs(follow.localScale.x)));

            public void Cancel() { if (endAt < 0f) { endAt = age; duration = Mathf.Min(duration, age + 0.15f); } }
            WhirlSettings s;
            Ribbon[] arcs, rings;
            SpriteRenderer glow;
            SpriteRenderer[] sparkles;
            float boost = 1f;
            SpriteRenderer ring;
            SpriteRenderer[] specks;
            Vector3 center;
            bool loop;
            float endAt = -1f;

            public override void Begin()
            {
                s = player.whirl;
                loop = seconds <= 0f;
                strong = loop || boosted;
                duration = loop ? 30f : seconds + 0.2f;
                center = followB != null ? (follow.position + followB.position) * 0.5f : Origin();
                ring = Add(BombRingLine, 5);
                boost = strong ? s.flightBoost : 1f;
                if (strong && s.flightGlow > 0f) glow = Add(GlowDot, 4);
                rings = new Ribbon[strong ? s.flightRings : 0];
                for (var i = 0; i < rings.Length; i++) rings[i] = player.MakeRibbon("Aro do giro", 6, objects);
                sparkles = new SpriteRenderer[strong ? s.flightSparkles : 0];
                for (var i = 0; i < sparkles.Length; i++) sparkles[i] = Add(CrossStar, 7);
                arcs = new Ribbon[s.arcs + (strong ? s.flightExtraArcs : 0)];
                for (var i = 0; i < arcs.Length; i++) arcs[i] = player.MakeRibbon("Vento do giro", 6, objects);
                specks = new SpriteRenderer[s.specks * (strong ? 2 : 1)];
                for (var i = 0; i < specks.Length; i++) specks[i] = Add(GlowDot, 6);
            }

            public override void Evaluate(float t)
            {
                var alive = follow != null && follow.gameObject.activeInHierarchy;
                if (followB != null) { if (alive && followB.gameObject.activeInHierarchy) center = (follow.position + followB.position) * 0.5f; }   // some junto com a junção
                else if (alive) center = Origin();
                else if (endAt < 0f) { endAt = t; duration = Mathf.Min(duration, t + 0.15f); }
                var real = t; t *= speed;                                             // o desenho corre mais rápido; os tempos de entrada e saída não
                // envelope: sobe rápido, segura e some; em laço, fica aceso até o rotor sumir
                var bell = Mathf.Sin(Mathf.PI * Mathf.Clamp01(real / Mathf.Max(0.05f, seconds)));
                var env = loop ? Smooth(real / 0.15f) : boosted ? Smooth(real / 0.08f) * (1f - Smooth((real - seconds) / 0.16f)) : bell * bell;    // entra e sai bem devagar
                var soft = 1f - strength;                                             // 0 = vento cheio, 1 = o mais suave
                if (endAt >= 0f) env *= 1f - Smooth((real - endAt) / 0.15f);
                var I = s.windAlpha * env * strength;
                var radius = s.windRadius * cell;

                // arcos de vento correndo no sentido do giro (horário), em raios um pouco diferentes
                for (var i = 0; i < arcs.Length; i++)
                {
                    var lane = radius * (0.82f + (strong ? 0.14f : 0.2f) * i);
                    var head = (t * s.windSpeed * (1f - 0.45f * soft) * (1f + 0.25f * i) + i / (float)Mathf.Max(1, arcs.Length)) * Mathf.PI * 2f;
                    var span = (110f + 60f * soft + 50f * (1f - soft) * Mathf.Sin(t * 5f + i)) * Mathf.Deg2Rad;
                    FrontRibbon(arcs[i], center, lane, lane * s.flatten, s.tilt, head, span, s.windWidth * cell * Mathf.Max(0.4f, 1f - 0.18f * i) * (1f - 0.35f * soft) * Mathf.Sqrt(boost),
                        s.windColor, s.windTail, I * boost * Mathf.Max(0.4f, 0.95f - (strong ? 0.12f : 0.2f) * i));
                }

                // aro que abre a cada batida do giro
                var beat = Mathf.Repeat(t * 2.2f, 1f);
                var size = radius * 2f * (0.75f + 0.75f * beat) / BombRing;
                Place(ring, center, size, size * s.flatten, A(s.windTail, 0f), s.tilt);      // aro inteiro passaria por cima do pião: fica apagado

                // reforço do voo: brilho dourado em volta, aros que abrem (só a metade da frente) e estrelinhas piscando
                var tiltR = s.tilt * Mathf.Deg2Rad;
                if (glow != null) Place(glow, center, radius * 3.4f, radius * 3.4f * Mathf.Lerp(s.flatten, 1f, 0.55f), A(s.windTail, s.flightGlow * env * (0.85f + 0.15f * Mathf.Sin(t * 14f))), s.tilt);
                for (var r = 0; r < rings.Length; r++)
                {
                    var grow = Mathf.Repeat(t * 1.9f + r / (float)rings.Length, 1f);
                    var reach = radius * (0.7f + 1.05f * grow);
                    FrontHalfRing(rings[r], center, reach, reach * s.flatten, s.tilt, cell * 0.05f * (1f - 0.5f * grow), Color.Lerp(s.windColor, s.windTail, grow), I * boost * 0.8f * Mathf.Sin(Mathf.PI * Mathf.Pow(grow, 0.6f)));
                }
                for (var j = 0; j < sparkles.Length; j++)
                {
                    var clock = t * (2.4f + 1.4f * Hash(j, 811)) + Hash(j, 812);
                    var cycle = Mathf.FloorToInt(clock); var phase = clock - cycle;
                    var angle = Mathf.PI * (1f + Hash(j, 813 + cycle * 7)) + phase * 0.9f;
                    var reach = radius * (0.8f + 0.75f * Hash(j, 814 + cycle * 3));
                    var ex = Mathf.Cos(angle) * reach; var ey = Mathf.Sin(angle) * reach * s.flatten;
                    var twinkle = cell * 0.2f * (0.55f + 0.75f * Hash(j, 815 + cycle)) * Mathf.Sin(Mathf.PI * phase);
                    Place(sparkles[j], center + new Vector3(ex * Mathf.Cos(tiltR) - ey * Mathf.Sin(tiltR), ex * Mathf.Sin(tiltR) + ey * Mathf.Cos(tiltR), 0f), twinkle, twinkle,
                        A(Color.Lerp(Color.white, s.windColor, 0.6f), I * boost * Mathf.Sin(Mathf.PI * phase)), phase * 60f);
                }

                // pontinhos lançados para fora pela ponta das pás
                for (var j = 0; j < specks.Length; j++)
                {
                    var clock = t * (1.6f + 0.9f * Hash(j, 801)) + Hash(j, 802);
                    var cycle = Mathf.FloorToInt(clock); var phase = clock - cycle;
                    var angle = Hash(j, 803 + cycle * 5) * Mathf.PI * 2f - phase * 1.4f;
                    var reach = radius * (0.9f + 1.1f * phase);
                    var dot = cell * 0.07f * (0.6f + 0.8f * Hash(j, 804)) * (1f - 0.5f * phase);
                    var tiltRad = s.tilt * Mathf.Deg2Rad;
                    var ex = Mathf.Cos(angle) * reach; var ey = Mathf.Sin(angle) * reach * s.flatten;
                    Place(specks[j], center + new Vector3(ex * Mathf.Cos(tiltRad) - ey * Mathf.Sin(tiltRad), ex * Mathf.Sin(tiltRad) + ey * Mathf.Cos(tiltRad), 0f), dot, dot,
                        A(Color.Lerp(s.windColor, s.windTail, Hash(j, 805)), I * (1f - 0.6f * soft) * Mathf.Sin(Mathf.PI * phase)));
                }
            }
        }
    }
}
