// Presença dos power-ups no tabuleiro: a chegada (giro, pulso, luz), a junção de dois (brilho atrás, giro no próprio eixo,
// giro de um em volta do outro) e a combinação de duas bombas (carga lado a lado e explosão dupla).
// Só visual: quem move as peças é o jogo, seguindo os roteiros daqui (ArrivalPose, MergePlan).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public enum PowerUpKind { Bomb, Ball, Seeker, Line }

    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class PresenceSettings
        {
            [Header("Chegada no tabuleiro (\"olha, cheguei\")")]
            [Tooltip("Tempo do salto de entrada (cresce, passa um pouco do tamanho e assenta).")]
            [Min(0.05f)] public float popSeconds = 0.26f;
            [Min(1f)] public float popOvershoot = 1.14f;
            [Tooltip("Bomba: quica quando chega (não gira: a arte não tem quadros de giro).")]
            [Min(0.1f)] public float bombSeconds = 0.6f;
            [Min(1)] public int bombBounces = 2;
            [Range(0f, 0.6f)] public float bombBounce = 0.2f;
            [Tooltip("Bomba TNT: voltas rápidas no próprio eixo (de pé) ao chegar, freando até parar de frente. 0 = só o quique.")]
            [Range(0, 8)] public int bombSpinTurns = 3;
            [Tooltip("Largura da bomba quando está de lado no giro (0,15 = bem fina).")]
            [Range(0.05f, 1f)] public float bombSpinThin = 0.18f;
            [Tooltip("Color bomb: gira como um medalhão (ou troca os quadros de giro, se houver) e para.")]
            [Min(0.1f)] public float ballSeconds = 0.8f;
            [Min(0)] public int ballTurns = 1;
            [Tooltip("Light Ball: quanto passa da volta antes de voltar e parar de frente, em voltas (0,12 = 43 graus). 0 = para direto.")]
            [Range(0f, 0.4f)] public float ballOvershoot = 0.12f;
            [Tooltip("Parte do tempo da chegada usada para voltar da passada até a frente.")]
            [Range(0.1f, 0.6f)] public float ballSettle = 0.32f;
            [Tooltip("Girocóptero: a hélice gira e vai parando devagar, como se tivesse pousado.")]
            [Min(0.1f)] public float seekerSeconds = 1.15f;
            [Min(0)] public int seekerTurns = 4;
            [Tooltip("Line cleaner: pulsos de tamanho quando chega.")]
            [Min(0.1f)] public float lineSeconds = 0.6f;
            [Min(1)] public int linePulses = 2;
            [Range(0f, 0.6f)] public float linePulse = 0.22f;
            [Tooltip("Luz que acende em cima da peça na chegada.")]
            [Range(0f, 1.5f)] public float arrivalGlow = 0.85f;
            [Tooltip("Tamanho do brilho e do anel da chegada, em casas.")]
            [Min(0)] public float arrivalSize = 2.1f;
            [Tooltip("Fitas de luz girando em volta (disfarçam a falta de quadros de giro).")]
            [Range(0f, 1.5f)] public float swirlAlpha = 0.9f;
            [Min(0)] public int sparkleCount = 6;

            [Header("Globo ativo (girando)")]
            [Tooltip("Giro do medalhão enquanto está ativo, em graus por segundo (usado quando não há quadros de giro).")]
            public float ballSpin = 300f;
            [Tooltip("Quanto o globo encolhe e volta enquanto gira.")]
            [Range(0f, 0.3f)] public float ballBreath = 0.07f;
            [Tooltip("Pulsos de tamanho por segundo.")]
            [Min(0)] public float ballBreathFrequency = 2.4f;
            [Tooltip("Quanto o próprio desenho do globo acende.")]
            [Range(0f, 1.5f)] public float ballLight = 0.45f;

            [Header("Junção de dois power-ups")]
            [Tooltip("Primeiro os dois acendem, parados, só um instante.")]
            [Min(0f)] public float mergeSpinSeconds = 0.04f;
            [Tooltip("Depois giram rápido um em volta do outro, dentro do redemoinho de vento.")]
            [Min(0.05f)] public float mergeOrbitSeconds = 0.38f;
            [Tooltip("Voltas de um em volta do outro.")]
            [Min(1)] public int mergeOrbitTurns = 2;
            [Tooltip("Órbita deitada: 0 = círculo de frente, 1 = vista de lado.")]
            [Range(0f, 1f)] public float mergeTilt = 0.2f;
            [Tooltip("Quanto os dois se aproximam do meio enquanto giram lado a lado (0 = mantêm a distância, 1 = encostam).")]
            [Range(0f, 0.9f)] public float mergeTight = 0.3f;
            [Header("Junção: giro mágico dourado (reto, só das junções)")]
            [Tooltip("Ligado: fitas douradas girando em círculo reto em volta dos dois, aros dourados abrindo, faíscas e estrelinhas douradas. Desligado: a nuvem de vento lilás antiga.")]
            public bool mergeGoldWhirl = true;
            public Color mergeGoldColor = new Color(1f, 0.95f, 0.62f);
            public Color mergeGoldTail = new Color(1f, 0.62f, 0.14f);
            [Tooltip("Aros dourados que abrem do meio para fora durante o giro.")]
            [Range(0, 4)] public int mergeGoldRings = 2;
            [Tooltip("Força das fitas e dos aros dourados.")]
            [Range(0f, 2f)] public float mergeGoldAlpha = 1.2f;
            [Header("Junção: nuvem de vento cartoon (cores chapadas, como o fogo do Cross-X)")]
            [Tooltip("Quantidade de pinceladas de vento girando. São opacas: quanto mais, menos os power-ups aparecem.")]
            [Range(0, 40)] public int mergePuffs = 24;
            [Tooltip("Comprimento de cada pincelada, em casas.")]
            [Min(0)] public float mergePuffSize = 0.72f;
            [Tooltip("Raio da nuvem, em casas. Tem que cobrir os dois power-ups, que giram lado a lado.")]
            [Min(0)] public float mergeCloudRadius = 0.95f;
            public Color mergeCloudOuter = new Color(0.56f, 0.44f, 0.98f);
            public Color mergeCloudMid = new Color(0.84f, 0.78f, 1f);
            public Color mergeCloudInner = Color.white;
            [Header("Junção: redemoinho de vento por cima dos dois")]
            [Tooltip("Força do vento. Com ele forte, os dois power-ups ficam meio escondidos enquanto giram.")]
            [Range(0f, 1.5f)] public float mergeWind = 1f;
            [Tooltip("Voltas do vento por segundo.")]
            public float mergeWindSpeed = 3.6f;
            [Tooltip("Raio do redemoinho, em casas.")]
            [Min(0)] public float mergeWindRadius = 1.1f;
            [Tooltip("Largura das faixas de vento, em casas.")]
            [Min(0)] public float mergeWindWidth = 0.13f;
            [Tooltip("Névoa clara no meio do redemoinho (é ela que esconde parte dos dois).")]
            [Range(0f, 1f)] public float mergeHaze = 0.4f;
            [Tooltip("Clarão e aro de luz no fim do giro, na hora em que a combinação dispara.")]
            [Range(0f, 1.5f)] public float mergeFlash = 1f;
            [Tooltip("Faíscas coloridas jogadas para fora pelo giro.")]
            [Range(0, 24)] public int mergeSparks = 14;
            public Color mergeWindColor = Color.white;
            public Color mergeWindTail = new Color(0.82f, 0.9f, 1f);
            [Tooltip("O que passa na frente cresce, o de trás diminui.")]
            [Range(0f, 0.6f)] public float mergeDepth = 0.2f;
            [Tooltip("Tamanho dos dois no meio do giro (abaixo de 1 eles encolhem e ficam mais escondidos no vento).")]
            [Range(0.4f, 1.5f)] public float mergeScale = 1f;
            [Tooltip("Brilho forte atrás de cada um (como o da flecha).")]
            [Range(0f, 1.5f)] public float mergeGlow = 0.95f;
            [Min(0)] public float mergeGlowSize = 1.7f;

            [Header("Duas bombas")]
            [Tooltip("Tempo total da carga: as duas se unem no meio, a bomba cresce acesa e explode.")]
            [Min(0.1f)] public float doubleChargeSeconds = 0.55f;
            [Tooltip("Parte da carga usada para as duas se unirem numa só.")]
            [Range(0.05f, 0.9f)] public float doubleJoin = 0.3f;
            [Tooltip("Tamanho da bomba unida no fim da carga.")]
            [Min(1f)] public float doubleChargeScale = 1.8f;
            [Tooltip("Quanto o próprio desenho da bomba acende enquanto cresce (emissivo).")]
            [Range(0f, 2f)] public float doubleEmissive = 1.2f;
            [Tooltip("Tremor das bombas no fim da carga, em casas.")]
            [Min(0)] public float doubleShake = 0.035f;
            [Range(0f, 1.5f)] public float doubleChargeGlow = 0.9f;
            [Header("Duas bombas: explosão dupla")]
            [Min(0.2f)] public float doubleBurstSeconds = 1.35f;
            [Range(0f, 1.5f)] public float doubleFlash = 1f;
            [Range(0f, 1.5f)] public float doubleRingAlpha = 0.9f;
            [Tooltip("Miolo de luz no centro, em casas (pequeno: a explosão não é um disco branco).")]
            [Min(0f)] public float doubleCoreCells = 1.6f;
            [Tooltip("Relâmpagos arcanos que saem do centro.")]
            [Range(0, 16)] public int doubleTendrils = 11;
            [Range(0f, 1.5f)] public float doubleTendrilAlpha = 1f;
            [Tooltip("Estrelas que correm sobre os dois círculos mágicos.")]
            [Range(0, 24)] public int doubleRuneStars = 14;
            [Tooltip("Névoa de luz (rosa, violeta, ciano) atrás de tudo.")]
            [Range(0f, 1f)] public float doubleNebula = 0.42f;
            [Tooltip("Fitas magenta que cruzam a explosão.")]
            [Range(0f, 1.5f)] public float doubleSwirlAlpha = 0.85f;
            [Min(0)] public int doubleRays = 16;
            [Tooltip("Brilhos que ficam em roda enquanto a explosão se dissipa.")]
            [Min(0)] public int doubleLingerSparkles = 22;

            public float ArrivalSeconds(PowerUpKind kind) =>
                kind == PowerUpKind.Bomb ? bombSeconds : kind == PowerUpKind.Ball ? ballSeconds : kind == PowerUpKind.Seeker ? seekerSeconds : lineSeconds;

            float Pop(float seconds)
            {
                var u = Mathf.Clamp01(seconds / Mathf.Max(0.01f, popSeconds));
                return u < 0.62f ? Mathf.Lerp(0.14f, popOvershoot, 1f - Mathf.Pow(1f - u / 0.62f, 3f)) : Mathf.Lerp(popOvershoot, 1f, Smooth((u - 0.62f) / 0.38f));
            }

            /// Pose da peça que acabou de chegar, "seconds" depois. scale multiplica a escala de repouso (x e y);
            /// phase são as voltas já dadas (quem tem quadros de giro mostra o quadro phase * quadros).
            /// spin = false: só o salto de entrada (peça que já foi reservada por outra combinação).
            public void ArrivalPose(PowerUpKind kind, float seconds, out Vector2 scale, out float phase, bool spin = true)
            {
                var u = Mathf.Clamp01(seconds / Mathf.Max(0.01f, ArrivalSeconds(kind)));
                var e = 1f - (1f - u) * (1f - u) * (1f - u);
                var pop = Pop(seconds);
                scale = new Vector2(pop, pop); phase = 0f;
                if (!spin) return;
                switch (kind)
                {
                    case PowerUpKind.Bomb when bombSpinTurns > 0:
                        // giro rápido de pé (como um barril rodando no eixo dele): a largura vai e volta e ele para de frente
                        var face = Mathf.Abs(Mathf.Cos(bombSpinTurns * e * Mathf.PI * 2f));
                        scale = new Vector2(pop * Mathf.Lerp(bombSpinThin, 1f, face), pop * (1f + 0.05f * (1f - face)));
                        break;
                    case PowerUpKind.Bomb:
                        // quica: estica para cima e achata, cada vez menos
                        var hop = u * Mathf.Max(1, bombBounces);
                        var bounce = bombBounce * Mathf.Sin(Mathf.PI * (hop - Mathf.Floor(hop))) * (1f - 0.55f * u) * Smooth(u / 0.1f);
                        scale = new Vector2(pop * (1f - 0.5f * bounce), pop * (1f + bounce));
                        break;
                    case PowerUpKind.Ball:
                        // uma volta inteira, passa um pouquinho e volta até parar de frente
                        var turnEnd = 1f - ballSettle;
                        if (ballOvershoot <= 0f) phase = ballTurns * e;
                        else if (u < turnEnd) { var k = u / turnEnd; phase = (ballTurns + ballOvershoot) * (1f - (1f - k) * (1f - k) * (1f - k)); }
                        else phase = ballTurns + ballOvershoot * (1f - Smooth((u - turnEnd) / ballSettle));
                        break;
                    case PowerUpKind.Seeker:
                        phase = seekerTurns * e;
                        var settle = Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.78f) / 0.22f));     // assenta no fim, como quem pousou
                        scale = new Vector2(pop * (1f + 0.05f * settle), pop * (1f - 0.07f * settle));
                        break;
                    default:
                        var beat = u * Mathf.Max(1, linePulses);
                        var pulse = linePulse * Mathf.Sin(Mathf.PI * (beat - Mathf.Floor(beat))) * (1f - 0.45f * u) * Smooth(u / 0.12f);
                        scale *= 1f + pulse;
                        break;
                }
            }
        }

        public PresenceSettings presence = new PresenceSettings();

        /// Camada e ordem de desenho para os dois power-ups durante a junção (o brilho fica atrás deles).
        public int MergeFrontOrder => sortingBase - 1;
        public int MergeBackOrder => sortingBase - 2;

        /// Roteiro da junção: os dois acendem e depois giram um em volta do outro, voltando para as casas de origem
        /// (a animação de cada combinação continua dali).
        public sealed class MergePlan
        {
            internal PresenceSettings s;
            internal Vector3 homeA, homeB, focus;
            internal bool hasFocus;            // o giro vai para o centro de uma casa (a da combinação) em vez de ficar entre as duas
            internal Action cancel;

            public float Seconds => s.mergeSpinSeconds + s.mergeOrbitSeconds;

            public void Pose(float seconds, out Vector3 a, out Vector3 b, out Vector2 scaleA, out Vector2 scaleB, out bool aInFront)
            {
                var u = Mathf.Clamp01(seconds / Mathf.Max(0.01f, Seconds));
                var p = Mathf.Clamp01((seconds - s.mergeSpinSeconds) / Mathf.Max(0.01f, s.mergeOrbitSeconds));
                // os dois giram lado a lado, um em volta do outro. O giro começa no meio das duas casas e vai logo para o centro
                // da casa da combinação, onde eles terminam juntos (é dali que o efeito sai).
                var middle = (homeA + homeB) * 0.5f;
                var center = hasFocus ? Vector3.Lerp(middle, focus, Smooth(p / 0.3f)) : middle;
                var arm = homeA - middle; arm.z = 0f;
                var angle = Mathf.Atan2(arm.y, arm.x) + Mathf.PI * 2f * s.mergeOrbitTurns * Smooth(p);
                var lay = hasFocus && p > 0.5f ? 1f : Mathf.Sin(Mathf.PI * p);   // começa nas casas; com casa de destino, termina junto nela
                var sin = Mathf.Sin(angle);
                var offset = new Vector3(Mathf.Cos(angle), sin * (1f - s.mergeTilt * lay), 0f) * (arm.magnitude * (1f - s.mergeTight * lay));
                a = center + offset; b = center - offset;
                a.z = homeA.z; b.z = homeB.z;
                var depth = s.mergeDepth * lay * sin;                    // em cima = longe
                var grow = 1f + (s.mergeScale - 1f) * Mathf.Sin(Mathf.PI * u);
                scaleA = Vector2.one * (grow * (1f - depth));          // sem giro no próprio eixo: só o globo e a hélice têm quadros de giro
                scaleB = Vector2.one * (grow * (1f + depth));
                aInFront = sin < 0f;
            }

            public void Cancel() => cancel?.Invoke();
        }

        /// Chegada de um power-up: luz em cima da peça, anel, fitas girando e brilhos. Acompanha "follow".
        public float PlayArrival(Transform follow, PowerUpKind kind, float cell)
        {
            if (follow == null) return 0f;
            if (kind == PowerUpKind.Seeker && FireworkRocket.LanternArt) return 0f;      // a lanterna chega sem o anel, o redemoinho e as estrelinhas
            var effect = new ArrivalEffect { follow = follow, kind = kind, cell = cell };
            Launch(effect);
            return effect.duration;
        }

        /// Junção de dois power-ups: brilho forte atrás de cada um e fitas girando em volta. Devolve o roteiro do movimento.
        public MergePlan PlayMerge(Transform a, Transform b, float cell, Vector3? focus = null)
        {
            if (a == null || b == null) return null;
            var plan = new MergePlan { s = presence, homeA = a.position, homeB = b.position, hasFocus = focus.HasValue, focus = focus ?? Vector3.zero };
            var effect = new MergeAuraEffect { a = a, b = b, cell = cell, seconds = plan.Seconds, center = focus ?? (a.position + b.position) * 0.5f };
            plan.cancel = () => effect.Cancel();
            Launch(effect);
            return plan;
        }

        /// Duas bombas, carga: anel magenta girando em volta das duas, luz crescendo entre elas e faíscas sendo puxadas.
        public void PlayDoubleBombCharge(Transform a, Transform b, float seconds, float cell)
        {
            if (a == null || b == null) return;
            if (BombDuoEnabled && IsTntBarrel(a)) { PlayBombDuoChargeFromGame(a, seconds, cell); return; }      // barril: efeito novo no lugar (PowerUpVfxPlayerBombDuo.cs)
            Launch(new DoubleBombChargeEffect { a = a, b = b, cell = cell, seconds = seconds });
        }

        /// Duas bombas, explosão dupla: por cima da explosão normal, clarão, anéis em sequência, fitas magenta cruzando,
        /// raios e brilhos que ficam em roda na dissipação.
        public float PlayDoubleBombBurst(Vector3 center, float radiusCells, float cell)
        {
            if (BombDuoEnabled && TntBox.Barrel) return PlayBombDuoBurst(center, radiusCells, cell);      // barril: estouro novo no lugar
            var effect = new DoubleBombBurstEffect { center = center, radius = Mathf.Max(1f, radiusCells), cell = cell };
            Launch(effect);
            return effect.duration;
        }

        /// Cópia do próprio desenho, somada por cima dele: faz a peça acender.
        void PlaceLit(SpriteRenderer lit, SpriteRenderer source, Color tint, float alpha)
        {
            if (source == null || source.sprite == null || !source.enabled || alpha <= 0.001f) { lit.color = A(Color.white, 0f); return; }
            if (lit.sprite != source.sprite) { lit.sprite = source.sprite; lit.sharedMaterial = MaterialFor(source.sprite.texture); }
            lit.flipX = source.flipX; lit.flipY = source.flipY;
            lit.transform.position = source.transform.position;
            lit.transform.rotation = source.transform.rotation;
            lit.transform.localScale = source.transform.lossyScale;
            lit.color = A(tint, alpha);
        }

        static Color KindHot(PowerUpVfxPlayer p, PowerUpKind kind) =>
            kind == PowerUpKind.Bomb ? Color.Lerp(p.prismGold, new Color(1f, 0.55f, 0.2f), 0.35f) : kind == PowerUpKind.Ball ? Color.Lerp(p.prismPink, Color.white, 0.25f)
            : kind == PowerUpKind.Seeker ? Color.Lerp(p.prismCyan, Color.white, 0.25f) : p.prismGold;

        static Color KindCool(PowerUpVfxPlayer p, PowerUpKind kind) =>
            kind == PowerUpKind.Bomb ? p.prismMagenta : kind == PowerUpKind.Ball ? p.prismViolet : kind == PowerUpKind.Seeker ? p.prismViolet : p.prismPink;

        // ------------------------------------------------------------------------------------------ CHEGADA

        sealed class ArrivalEffect : Effect
        {
            public Transform follow; public PowerUpKind kind; public float cell;
            PresenceSettings s;
            SpriteRenderer source, lit, glow, ring, ringLine, ring2, star;
            SpriteRenderer[] sparkles;
            Ribbon[] swirls;
            Vector3 center;
            int seed;
            bool bare;      // light ball (orbe): chega só girando, sem fitas, anel nem estrelinhas

            public override void Begin()
            {
                s = player.presence;
                duration = s.ArrivalSeconds(kind) + 0.12f;
                center = follow.position;
                seed = Mathf.RoundToInt(center.x * 37f) + Mathf.RoundToInt(center.y * 91f);
                source = follow.GetComponent<SpriteRenderer>();
                bare = kind == PowerUpKind.Ball && (CosmicOrb.Uses(source) || CosmicOrb.Active);      // com o orbe ligado, toda light ball chega só girando
                glow = Add(GlowDot, 0);
                ring = Add(BombRingMagenta, 1);
                ring2 = Add(BombRingMagenta, 1);
                ringLine = Add(BombRingLine, 2);
                lit = Add(GlowDot, 3);
                star = Add(CrossStar, 4);
                sparkles = new SpriteRenderer[bare ? 0 : s.sparkleCount];
                for (var i = 0; i < sparkles.Length; i++) sparkles[i] = Add(CrossStar, 5);
                swirls = new Ribbon[bare || kind == PowerUpKind.Line || kind == PowerUpKind.Bomb || ColorPotion.IsRest(source != null ? source.sprite : null) ? 0 : 2];      // a bomba não gira ao chegar: sem as fitas de giro
                for (var i = 0; i < swirls.Length; i++) swirls[i] = player.MakeRibbon("Giro da chegada", 4, objects);
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var alive = follow != null && follow.gameObject.activeInHierarchy;
                if (alive) center = follow.position;
                var total = s.ArrivalSeconds(kind);
                var u = Mathf.Clamp01(t / total);
                var fade = (alive ? 1f : 0f) * (1f - Smooth((t - total) / 0.12f));
                if (bare) fade = 0f;
                var hot = KindHot(p, kind); var cool = KindCool(p, kind);
                var hdr = p.Hdr;
                s.ArrivalPose(kind, t, out _, out var phase);

                // luz: clarão atrás e o próprio desenho aceso, forte no começo
                var burst = Mathf.Pow(1f - u, 1.6f);
                var size = cell * s.arrivalSize * (0.55f + 0.45f * EaseOut(u * 2.2f));
                Place(glow, center, size, size, A(Color.Lerp(cool, hot, 0.45f), 0.55f * s.arrivalGlow * burst * fade));
                p.PlaceLit(lit, source, Color.Lerp(hot, Color.white, 0.5f), 0.75f * s.arrivalGlow * Mathf.Pow(1f - u, 1.2f) * fade);
                var flash = 1f - Smooth(t / 0.22f);
                var starSize = cell * 1.5f * (0.5f + 0.5f * EaseOut(t / 0.22f));
                Place(star, center, starSize, starSize, A(X(Color.Lerp(Color.white, hot, 0.3f), hdr), flash * s.arrivalGlow * fade), 45f * Hash(seed, 3));

                // anel que abre; o line cleaner solta um anel a cada pulso
                var beats = kind == PowerUpKind.Line ? Mathf.Max(1, s.linePulses) : 1;
                for (var i = 0; i < 2; i++)
                {
                    var sr = i == 0 ? ring : ring2;
                    if (i >= beats) { sr.color = A(Color.white, 0f); continue; }
                    var a = Mathf.Clamp01((t - i * total / beats) / (kind == PowerUpKind.Line ? total / beats : 0.45f));
                    var diameter = cell * s.arrivalSize * (0.35f + 0.6f * EaseOut(a)) / BombRing;
                    var alpha = (a <= 0f ? 0f : 1f - a) * 0.85f * s.arrivalGlow * fade;
                    Place(sr, center, diameter, diameter, A(cool, alpha));
                    if (i == 0) Place(ringLine, center, diameter, diameter, A(X(Color.Lerp(hot, Color.white, 0.5f), hdr), alpha));
                }

                // fitas girando em volta, no ritmo do giro da peça, e parando com ela
                for (var i = 0; i < swirls.Length; i++)
                {
                    // o seeker agora é um rotor inteiro (antes era só a hélice em cima do corpo): fitas centradas nele
                    var flat = 0.42f;
                    var lift = 0f;
                    var rx = cell * 0.6f * (0.85f + 0.15f * EaseOut(u * 2f));
                    var head = phase * Mathf.PI * 2f + i * Mathf.PI;
                    var speed = 1f - u;                                       // mais curta conforme desacelera
                    OrbitRibbon(swirls[i], center + Vector3.up * lift, rx, rx * flat, i == 0 ? -10f : 10f, head, (60f + 170f * speed) * Mathf.Deg2Rad, 1f, cell * 0.13f,
                        X(Color.Lerp(hot, Color.white, 0.55f), hdr), cool, s.swirlAlpha * Mathf.Pow(1f - u, 0.7f) * fade);
                }

                for (var k = 0; k < sparkles.Length; k++)
                {
                    var a = Mathf.Clamp01((t - 0.03f * k) / (total * 0.8f));
                    var angle = (k + Hash(seed + k, 5)) / sparkles.Length * Mathf.PI * 2f + phase * 0.6f;
                    var dist = cell * (0.3f + 0.55f * EaseOut(a)) * (0.8f + 0.4f * Hash(seed + k, 6));
                    var env = a <= 0f ? 0f : Mathf.Sin(Mathf.PI * Mathf.Pow(a, 0.6f));
                    var sparkle = cell * 0.24f * (0.5f + Hash(seed + k, 7)) * (0.5f + 0.5f * env);
                    Place(sparkles[k], center + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f), sparkle, sparkle,
                        A(k % 2 == 0 ? Color.Lerp(hot, Color.white, 0.5f) : cool, env * fade), 45f * Hash(seed + k, 8));
                }
            }
        }

        // ------------------------------------------------------------------------------------------ JUNÇÃO

        sealed class MergeAuraEffect : Effect
        {
            public Transform a, b; public float cell, seconds; public Vector3 center;
            PresenceSettings s;
            SpriteRenderer[] puffs;
            readonly SpriteRenderer[] source = new SpriteRenderer[2], wide = new SpriteRenderer[2], hot = new SpriteRenderer[2], lit = new SpriteRenderer[2];
            Ribbon[] swirls;
            bool gold;                                   // giro dourado reto no lugar da nuvem lilás
            SpriteRenderer[] goldRings;
            SpriteRenderer[] sparkles;
            SpriteRenderer haze, flash, flashRing;
            SpriteRenderer[] sparks;
            readonly Vector3[] at = new Vector3[2];
            float cancelledAt = -1f;

            public void Cancel() { if (cancelledAt < 0f) { cancelledAt = age; duration = Mathf.Min(duration, age + 0.14f); } }

            public override void Begin()
            {
                s = player.presence;
                gold = s.mergeGoldWhirl;
                duration = seconds + 0.16f;
                for (var i = 0; i < 2; i++)
                {
                    var t = i == 0 ? a : b;
                    at[i] = t.position;
                    source[i] = t.GetComponent<SpriteRenderer>();
                    wide[i] = Add(GlowDot, -4);
                    hot[i] = Add(GlowDot, -3);
                    lit[i] = Add(GlowDot, 0);
                }
                haze = Add(GlowDot, 1);
                puffs = new SpriteRenderer[gold ? 0 : s.mergePuffs * 3];
                for (var i = 0; i < puffs.Length; i++) puffs[i] = Add(FlameBlob, 1 + i % 3, false);
                flash = Add(GlowDot, 5);
                flashRing = Add(BombRingLine, 5);
                sparks = new SpriteRenderer[s.mergeSparks];
                for (var i = 0; i < sparks.Length; i++) sparks[i] = Add(GlowDot, 3);
                swirls = new Ribbon[gold ? 9 : 7];
                goldRings = new SpriteRenderer[gold ? s.mergeGoldRings : 0];
                for (var i = 0; i < goldRings.Length; i++) goldRings[i] = Add(BombRingLine, 4);
                for (var i = 0; i < swirls.Length; i++) swirls[i] = player.MakeRibbon("Vento da junção", 4, objects);
                sparkles = new SpriteRenderer[gold ? 14 : 8];
                for (var i = 0; i < sparkles.Length; i++) sparkles[i] = Add(CrossStar, 2);
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var hdr = p.Hdr;
                var u = Mathf.Clamp01(t / seconds);
                var fade = Smooth(t / 0.1f) * (cancelledAt < 0f ? 1f - Smooth((t - seconds) / 0.16f) : 1f - Smooth((t - cancelledAt) / 0.14f));
                var kick = 1f + 0.8f * (1f - Smooth(t / 0.3f));
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * 14f);
                var turns = 2f * Smooth(u);
                for (var i = 0; i < 2; i++)
                {
                    var follow = i == 0 ? a : b;
                    var alive = follow != null && follow.gameObject.activeInHierarchy;
                    if (alive) at[i] = follow.position;
                    var live = alive ? fade : 0f;
                    var cool = i == 0 ? p.prismMagenta : p.prismViolet;
                    var warm = i == 0 ? p.prismGold : Color.Lerp(p.prismGold, p.prismPink, 0.4f);
                    var size = cell * s.mergeGlowSize * (0.92f + 0.08f * pulse);
                    Place(wide[i], at[i], size, size, A(cool, 0.7f * s.mergeGlow * live * kick));
                    Place(hot[i], at[i], size * 0.6f, size * 0.6f, A(X(Color.Lerp(warm, Color.white, 0.4f), hdr), 0.8f * s.mergeGlow * live * kick));
                    p.PlaceLit(lit[i], source[i], Color.Lerp(warm, Color.white, 0.5f), 0.3f * s.mergeGlow * live * (0.6f + 0.4f * pulse));
                }

                // REDEMOINHO DE VENTO por cima dos dois: faixas brancas girando rápido em volta do meio, em raios diferentes,
                // e uma névoa clara no centro; os power-ups ficam meio escondidos enquanto giram lá dentro
                var middle = center;
                var wind = s.mergeWind * fade * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.8f + 0.1f));
                var rush = 1f + 0.9f * u * u;                            // o vento acelera e acende conforme o giro fecha

                // NUVEM DE VENTO CARTOON: pinceladas opacas girando em volta do centro, com três tons chapados (lilás por
                // fora, lilás claro no meio, branco no miolo), como as labaredas do Cross-X. É ela que esconde os dois.
                var cloud = Mathf.Clamp01(s.mergeWind * fade * 1.4f);
                var puffCount = puffs.Length / 3;
                for (var j = 0; j < puffCount; j++)
                {
                    var lane = Hash(j, 51);
                    var around = (t * s.mergeWindSpeed * (0.8f + 0.5f * Hash(j, 52)) * (1f + 0.45f * u) + j / (float)puffCount) * Mathf.PI * 2f;
                    var reach = cell * s.mergeCloudRadius * (0.04f + 0.96f * lane) * (0.9f + 0.1f * Mathf.Sin(t * 11f + j));
                    var at2 = middle + new Vector3(Mathf.Cos(around), Mathf.Sin(around) * 0.85f, 0f) * reach;
                    var turn = around * Mathf.Rad2Deg + 90f;
                    var length = cell * s.mergePuffSize * (0.75f + 0.5f * Hash(j, 53)) * (0.35f + 0.65f * cloud);
                    var shown = Mathf.Clamp01(cloud * 4f);
                    var lead = new Vector3(-Mathf.Sin(around), Mathf.Cos(around) * 0.85f, 0f) * (0.07f * length);
                    Place(puffs[3 * j], at2, length, length * 0.46f, A(s.mergeCloudOuter, shown), turn);
                    Place(puffs[3 * j + 1], at2 + lead, length * 0.74f, length * 0.3f, A(s.mergeCloudMid, shown), turn);
                    Place(puffs[3 * j + 2], at2 + lead * 2f, length * 0.44f, length * 0.15f, A(s.mergeCloudInner, shown), turn);
                }

                // faíscas douradas, rosa e ciano em espiral, jogadas para fora
                for (var k = 0; k < sparks.Length; k++)
                {
                    var phase = Mathf.Repeat(t * (2.6f + 1.4f * Hash(k, 41)) + Hash(k, 42), 1f);
                    var around = (Hash(k, 43) + t * 2.4f * rush + phase * 0.6f) * Mathf.PI * 2f;
                    var out_ = cell * s.mergeWindRadius * (0.25f + 1.05f * phase);
                    var direction = new Vector3(Mathf.Cos(around), Mathf.Sin(around) * 0.85f, 0f);
                    var tone = gold ? (k % 3 == 0 ? Color.Lerp(s.mergeGoldColor, Color.white, 0.5f) : k % 3 == 1 ? s.mergeGoldColor : s.mergeGoldTail)
                        : k % 3 == 0 ? p.prismCyan : k % 3 == 1 ? Color.Lerp(p.prismGold, Color.white, 0.4f) : p.prismPink;
                    PlaceStreak(sparks[k], middle + direction * out_, new Vector3(-direction.y, direction.x, 0f), cell * 0.3f * (1f - 0.5f * phase), cell * 0.07f,
                        A(X(tone, hdr), wind * Mathf.Sin(Mathf.PI * Mathf.Pow(phase, 0.6f))));
                }

                // fecho: clarão no meio e aro abrindo, na hora em que a combinação dispara
                var close = t < seconds ? Smooth((t - 0.72f * seconds) / (0.28f * seconds)) : 1f - Smooth((t - seconds) / 0.16f);
                var flashSize = cell * (1.2f + 1.6f * close);
                Place(flash, middle, flashSize, flashSize, A(X(Color.Lerp(p.prismGold, Color.white, 0.7f), hdr), 0.85f * s.mergeFlash * close));
                var open = Mathf.Clamp01((t - 0.85f * seconds) / (0.15f * seconds + 0.16f));
                var ringSize = cell * (0.5f + 2.6f * EaseOut(open)) / BombRing;
                Place(flashRing, middle, ringSize, ringSize, A(X(Color.Lerp(p.prismGold, Color.white, 0.5f), hdr), s.mergeFlash * (t > 0.85f * seconds ? 1f - Smooth(open) : 0f)));
                var hazeSize = cell * s.mergeWindRadius * 2.1f * (0.9f + 0.1f * pulse);
                Place(haze, middle, hazeSize, hazeSize * 0.8f, A(gold ? s.mergeGoldTail : Color.Lerp(s.mergeWindTail, Color.white, 0.5f), (gold ? 0.55f : 1f) * s.mergeHaze * wind));
                // aros dourados abrindo do meio para fora, redondos e retos
                for (var r = 0; r < goldRings.Length; r++)
                {
                    var grow = Mathf.Repeat(t * 2.8f + r / (float)goldRings.Length, 1f);
                    var across = cell * s.mergeWindRadius * 2f * (0.3f + 0.9f * grow) / BombRing;
                    Place(goldRings[r], middle, across, across, A(X(Color.Lerp(s.mergeGoldColor, s.mergeGoldTail, grow), hdr), 0.7f * s.mergeGoldAlpha * wind * Smooth(grow / 0.15f) * (1f - grow)));
                }
                for (var j = 0; j < swirls.Length; j++)
                {
                    var lane = (j + 0.5f) / swirls.Length;
                    var rx = cell * s.mergeWindRadius * (0.38f + 0.62f * lane) * (0.9f + 0.1f * Mathf.Sin(t * 9f + j));
                    var speed = s.mergeWindSpeed * (1.25f - 0.5f * lane);
                    var head = (t * speed * (1f + 0.45f * u) + Hash(j, 31)) * Mathf.PI * 2f;
                    if (gold)                    // círculo reto: sem inclinação, sem achatar
                        OrbitRibbon(swirls[j], middle, rx, rx, 0f, head, (130f + 110f * Hash(j, 32)) * Mathf.Deg2Rad, 1f,
                            cell * s.mergeWindWidth * (0.8f + 0.7f * Hash(j, 33)), X(j % 3 == 0 ? Color.Lerp(s.mergeGoldColor, Color.white, 0.5f) : s.mergeGoldColor, hdr), s.mergeGoldTail, 0.85f * s.mergeGoldAlpha * wind);
                    else
                    OrbitRibbon(swirls[j], middle, rx, rx * (0.8f - 0.12f * (j % 3)), -8f + 9f * (j % 3), head, (110f + 90f * Hash(j, 32)) * Mathf.Deg2Rad, 1f,
                        cell * s.mergeWindWidth * (0.7f + 0.6f * Hash(j, 33)), X(s.mergeWindColor, hdr), s.mergeWindTail, 0.85f * wind);
                }
                for (var k = 0; k < sparkles.Length; k++)
                {
                    // riscos de vento e brilhos jogados para fora pelo giro
                    var i = k % 2;
                    var angle = t * (9f + 3f * Hash(k, 21)) + k * 0.9f;
                    var dist = cell * s.mergeWindRadius * (0.5f + 0.6f * Mathf.Repeat(t * 2.2f + Hash(k, 24), 1f));
                    var twinkle = 0.5f + 0.5f * Mathf.Sin(t * 18f + k * 2.1f);
                    var sparkle = cell * 0.2f * (0.6f + 0.6f * Hash(k, 22));
                    Place(sparkles[k], center + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist * (gold ? 1f : 0.8f), 0f), sparkle, sparkle,
                        A(gold ? (k % 3 == 0 ? Color.white : s.mergeGoldColor) : k % 3 == 0 ? p.prismCyan : Color.Lerp(p.prismGold, Color.white, 0.5f), twinkle * fade), 45f * Hash(k, 23));
                }
            }
        }

        // ------------------------------------------------------------------------------------------ DUAS BOMBAS: CARGA

        sealed class DoubleBombChargeEffect : Effect
        {
            public Transform a, b; public float cell, seconds;
            PresenceSettings s;
            readonly SpriteRenderer[] back = new SpriteRenderer[2];
            SpriteRenderer aura, ringHalo, ringLine, between, betweenHot, spark;
            SpriteRenderer[] motes;
            readonly Ribbon[] comets = new Ribbon[3];
            readonly Vector3[] at = new Vector3[2];

            public override void Begin()
            {
                s = player.presence;
                duration = seconds + 0.08f;
                aura = Add(GlowDot, -4);
                for (var i = 0; i < 2; i++)
                {
                    var t = i == 0 ? a : b;
                    at[i] = t.position;
                    back[i] = Add(GlowDot, -3);
                }
                ringHalo = Add(BombRingMagenta, 1);
                ringLine = Add(BombRingLine, 2);
                between = Add(GlowDot, 2);
                betweenHot = Add(BombCoreWhite, 3);
                spark = Add(CrossStar, 4);
                motes = new SpriteRenderer[14];
                for (var i = 0; i < motes.Length; i++) motes[i] = Add(GlowDot, 3);
                for (var i = 0; i < comets.Length; i++) comets[i] = player.MakeRibbon("Carga das duas bombas", 2, objects);
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var hdr = p.Hdr;
                var u = Mathf.Clamp01(t / seconds);
                var fade = Smooth(t / 0.08f) * (1f - Smooth((t - seconds) / 0.08f));
                var build = Smooth(u);
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * (10f + 16f * u));
                for (var i = 0; i < 2; i++)
                {
                    var follow = i == 0 ? a : b;
                    if (follow != null && follow.gameObject.activeInHierarchy) at[i] = follow.position;
                }
                var center = (at[0] + at[1]) * 0.5f;
                var reach = Mathf.Max(cell * 0.5f, (at[0] - at[1]).magnitude * 0.5f) + cell * (0.55f + 0.35f * build);
                var G = s.doubleChargeGlow;

                Place(aura, center, reach * 3.4f, reach * 3.4f, A(p.prismViolet, 0.55f * G * fade * (0.6f + 0.4f * build)));
                for (var i = 0; i < 2; i++)
                {
                    var size = cell * (1.9f + 0.7f * build) * (0.94f + 0.06f * pulse);
                    Place(back[i], at[i], size, size, A(Color.Lerp(p.prismMagenta, p.prismGold, 0.25f + 0.3f * build), 0.75f * G * fade));
                }
                var ringSize = 2f * reach / BombRing;
                Place(ringHalo, center, ringSize, ringSize, A(X(p.prismMagenta, 1f + 0.5f * (hdr - 1f)), 0.85f * G * fade * (0.5f + 0.5f * build)));
                Place(ringLine, center, ringSize, ringSize, A(X(Color.Lerp(p.prismPink, Color.white, 0.6f), hdr), 0.9f * G * fade * (0.4f + 0.6f * build)));
                for (var i = 0; i < comets.Length; i++)
                {
                    var head = (t * (1.6f + 2.4f * u) + i / (float)comets.Length) * Mathf.PI * 2f;
                    OrbitRibbon(comets[i], center, reach, reach * (0.86f + 0.1f * Mathf.Sin(t * 3f + i)), i * 40f, head, 150f * Mathf.Deg2Rad, 1f, cell * (0.14f + 0.08f * build),
                        X(Color.Lerp(p.prismPink, Color.white, 0.6f), hdr), p.prismViolet, 0.95f * G * fade);
                }
                // luz crescendo entre as duas
                var light = cell * (0.5f + 1.5f * build) * (0.9f + 0.1f * pulse);
                Place(between, center, light * 1.8f, light * 1.8f, A(Color.Lerp(p.prismGold, p.prismPink, 0.3f), 0.8f * G * fade * build));
                Place(betweenHot, center, light * 0.7f, light * 0.7f, A(X(Color.white, hdr), 0.95f * G * fade * build));
                Place(spark, center, light * 2.2f, light * 2.2f, A(X(Color.Lerp(Color.white, p.prismGold, 0.3f), hdr), 0.85f * G * fade * build * (0.6f + 0.4f * pulse)), t * 80f);
                // faíscas puxadas para o meio
                for (var k = 0; k < motes.Length; k++)
                {
                    var cycle = t * (1.3f + 0.9f * Hash(k, 31)) + Hash(k, 32);
                    var f = cycle - Mathf.Floor(cycle);
                    var angle = Hash(k + (int)Mathf.Floor(cycle) * 7, 33) * Mathf.PI * 2f + f * 1.6f;
                    var dist = reach * 1.25f * (1f - f * f);
                    var size = cell * 0.11f * (0.6f + 0.8f * Hash(k, 34));
                    Place(motes[k], center + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f), size, size,
                        A(k % 3 == 0 ? p.prismCyan : k % 3 == 1 ? p.prismPink : Color.Lerp(p.prismGold, Color.white, 0.5f), Mathf.Sin(Mathf.PI * f) * G * fade));
                }
            }
        }

        // ------------------------------------------------------------------------------------------ DUAS BOMBAS: EXPLOSÃO DUPLA

        sealed class DoubleBombBurstEffect : Effect
        {
            public Vector3 center; public float radius, cell;
            PresenceSettings s;
            SpriteRenderer flash, flashCore, bloomPink, bloomViolet, bloomCyan, star, starSlow;
            readonly SpriteRenderer[] ringHalo = new SpriteRenderer[3], ringLine = new SpriteRenderer[3], circle = new SpriteRenderer[2], circleGlow = new SpriteRenderer[2];
            SpriteRenderer[] rays, linger, runeStars;
            readonly Ribbon[] swirls = new Ribbon[4];
            Ribbon[] tendrilGlow, tendrilCore;

            public override void Begin()
            {
                s = player.presence;
                duration = s.doubleBurstSeconds;
                bloomViolet = Add(GlowDot, 1);
                bloomCyan = Add(GlowDot, 1);
                bloomPink = Add(GlowDot, 2);
                for (var i = 0; i < 3; i++) { ringHalo[i] = Add(BombRingMagenta, 3); ringLine[i] = Add(BombRingLine, 4); }
                for (var i = 0; i < 2; i++) { circleGlow[i] = Add(BombRingMagenta, 4); circle[i] = Add(BombRingLine, 5); }
                for (var i = 0; i < swirls.Length; i++) swirls[i] = player.MakeRibbon("Explosão dupla", 5, objects);
                rays = new SpriteRenderer[s.doubleRays];
                for (var i = 0; i < rays.Length; i++) rays[i] = Add(GlowDot, 6);
                tendrilGlow = new Ribbon[s.doubleTendrils]; tendrilCore = new Ribbon[s.doubleTendrils];
                for (var i = 0; i < tendrilGlow.Length; i++) tendrilGlow[i] = player.MakeRibbon("Relâmpago arcano (cor)", 6, objects);
                for (var i = 0; i < tendrilCore.Length; i++) tendrilCore[i] = player.MakeRibbon("Relâmpago arcano", 7, objects);
                runeStars = new SpriteRenderer[s.doubleRuneStars];
                for (var i = 0; i < runeStars.Length; i++) runeStars[i] = Add(CrossStar, 7);
                starSlow = Add(CrossStar, 7);
                star = Add(CrossStar, 8);
                flash = Add(GlowDot, 8);
                flashCore = Add(BombCoreWhite, 9);
                linger = new SpriteRenderer[s.doubleLingerSparkles];
                for (var i = 0; i < linger.Length; i++) linger[i] = Add(CrossStar, 10);
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);
                var off = A(Color.white, 0f);
                var R = Mathf.Min(radius, 5.5f) * cell;                       // tamanho "visual" da explosão (a área pode ser o tabuleiro todo)
                var full = (radius + 0.5f) * cell;

                // MIOLO: pequeno e rápido. A luz da explosão vem das cores (rosa, violeta, ciano), não de um disco branco.
                var hot = Smooth(t / 0.03f) * (1f - Smooth((t - 0.06f) / 0.22f));
                var coreSize = s.doubleCoreCells * cell * (0.7f + 0.6f * EaseOut(t / 0.15f));
                Place(flash, center, coreSize * 2.6f, coreSize * 2.6f, A(X(Color.Lerp(p.prismPink, Color.white, 0.35f), warm), 0.85f * s.doubleFlash * hot));
                Place(flashCore, center, coreSize, coreSize, A(X(Color.white, hdr), s.doubleFlash * hot));

                // NÉVOA de luz: três nuvens (rosa, violeta, ciano) que abrem e ficam respirando enquanto a magia se desfaz
                var cloud = Smooth(t / 0.05f) * (1f - Smooth((t - 0.3f) / (duration * 0.65f)));
                var breathe = 1f + 0.05f * Mathf.Sin(t * 9f);
                var cloudSize = R * 2f * (0.55f + 0.5f * EaseOut(t / 0.35f)) * breathe;
                var drift = new Vector3(Mathf.Cos(t * 1.7f), Mathf.Sin(t * 1.3f), 0f) * (0.25f * R);
                Place(bloomPink, center + drift * 0.6f, cloudSize * 1.05f, cloudSize * 1.05f, A(p.prismPink, s.doubleNebula * cloud));
                Place(bloomViolet, center, cloudSize * 1.8f, cloudSize * 1.8f, A(p.prismViolet, 1.1f * s.doubleNebula * cloud));
                Place(bloomCyan, center - drift, cloudSize * 0.95f, cloudSize * 0.95f, A(p.prismCyan, 0.6f * s.doubleNebula * cloud));

                // estrela de quatro pontas: uma rápida e clara, outra grande e lenta, girando ao contrário
                var starSize = R * 2.2f * (0.5f + 0.5f * EaseOut(t / 0.16f));
                Place(star, center, starSize, starSize, A(X(Color.Lerp(p.prismPink, Color.white, 0.6f), hdr), 0.9f * s.doubleFlash * (1f - Smooth((t - 0.05f) / 0.3f)) * Smooth(t / 0.03f)), 45f + t * 40f);
                Place(starSlow, center, starSize * 1.5f, starSize * 1.5f, A(X(p.prismViolet, warm), 0.7f * s.doubleFlash * Smooth(t / 0.05f) * (1f - Smooth((t - 0.15f) / 0.6f))), -t * 55f);

                // três anéis em sequência (magenta, ciano, violeta) abrindo até a borda da área
                for (var i = 0; i < 3; i++)
                {
                    var a = Mathf.Clamp01((t - 0.09f * i) / (0.55f + 0.1f * i));
                    var radiusNow = Mathf.Lerp(R * 0.2f, Mathf.Lerp(R, full, 0.5f) * (1f + 0.12f * i), EaseOut(a));
                    var size = 2f * radiusNow / BombRing;
                    var alpha = a <= 0f ? 0f : s.doubleRingAlpha * Mathf.Pow(1f - a, 1.3f);
                    var tint = i == 0 ? p.prismMagenta : i == 1 ? p.prismCyan : p.prismViolet;
                    Place(ringHalo[i], center, size, size, A(X(tint, warm), 0.8f * alpha));
                    Place(ringLine[i], center, size, size, A(X(Color.Lerp(tint, Color.white, 0.5f), hdr), alpha));
                }

                // CÍRCULOS MÁGICOS: dois aros que abrem com um salto e ficam acesos, com estrelas correndo sobre eles (um para cada lado)
                var held = 1f - Smooth((t - duration * 0.4f) / (duration * 0.45f));
                for (var i = 0; i < 2; i++)
                {
                    var open = EaseOutBack((t - 0.05f * i) / 0.3f);
                    var around = R * (0.5f + 0.4f * i) * open * (1f + 0.03f * Mathf.Sin(t * 14f + i * 2f));
                    var size = 2f * around / BombRing;
                    var tint = i == 0 ? p.prismCyan : p.prismMagenta;
                    Place(circleGlow[i], center, size, size, A(X(tint, warm), 0.55f * s.doubleRingAlpha * held * Mathf.Clamp01(open)));
                    Place(circle[i], center, size, size, A(X(Color.Lerp(tint, Color.white, 0.55f), hdr), 0.8f * s.doubleRingAlpha * held * Mathf.Clamp01(open)));
                }
                for (var k = 0; k < runeStars.Length; k++)
                {
                    var on = k % 2;
                    var open = Mathf.Clamp01(EaseOutBack((t - 0.05f * on) / 0.3f));
                    var around = R * (0.5f + 0.4f * on) * open;
                    var angle = k / (float)runeStars.Length * Mathf.PI * 2f + (on == 0 ? 2.6f : -1.9f) * t;
                    var twinkle = 0.55f + 0.45f * Mathf.Sin(t * 19f + k * 1.9f);
                    var size = cell * 0.62f * twinkle * (0.7f + 0.5f * Hash(k, 61));
                    Place(runeStars[k], center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * around, size, size,
                        A(X(Color.Lerp(on == 0 ? p.prismCyan : p.prismPink, Color.white, 0.6f), hdr), held * open * twinkle), t * 120f * (on == 0 ? 1f : -1f));
                }

                // RELÂMPAGOS ARCANOS: saem do centro em ziguezague até a borda, nas três cores; ficam estalando e apagam
                var reachOut = EaseOut(Mathf.Clamp01(t / 0.16f));
                var alive = Smooth(t / 0.02f) * (1f - Smooth((t - 0.22f) / 0.5f));
                for (var i = 0; i < tendrilCore.Length; i++)
                {
                    var angle = (i + 0.6f * Hash(i, 71)) / tendrilCore.Length * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var side = new Vector3(-dir.y, dir.x, 0f);
                    var length = R * (0.75f + 0.45f * Hash(i, 72)) * reachOut;
                    var seed = 1400 + i * 7;
                    var tint = i % 3 == 0 ? p.prismMagenta : i % 3 == 1 ? p.prismCyan : p.prismViolet;
                    var crackle = 0.6f + 0.4f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 38f + i * 2.3f), 4f);
                    var lightUp = s.doubleTendrilAlpha * alive * crackle;
                    Func<float, Vector3> path = q => center + dir * (0.35f * cell + length * q) + side * (0.42f * cell * Mathf.Min(1f, q * 5f) * ThorEffect.Wander(q, seed));
                    ThorEffect.Trace(tendrilGlow[i], path, q => cell * 0.17f * (1f - 0.6f * q), q => A(X(tint, warm), 0.9f * lightUp * (1f - 0.5f * q)));
                    ThorEffect.Trace(tendrilCore[i], path, q => cell * 0.05f * (1f - 0.7f * q), q => A(X(Color.Lerp(tint, Color.white, 0.75f), hdr), lightUp * (1f - 0.4f * q)));
                }

                // fitas cruzando a explosão (duas elipses inclinadas, cada uma com duas pontas)
                var sweep = EaseOut(Mathf.Clamp01(t / 0.7f));
                var swirlFade = Smooth(t / 0.05f) * (1f - Smooth((t - 0.35f) / (duration * 0.55f)));
                for (var i = 0; i < swirls.Length; i++)
                {
                    var second = i >= 2;
                    var rx = R * (0.5f + 0.75f * sweep) * (second ? 1.12f : 1f);
                    var head = (0.15f + 1.1f * sweep) * Mathf.PI * 2f * (second ? -1f : 1f) + (i % 2) * Mathf.PI;
                    OrbitRibbon(swirls[i], center, rx, rx * 0.36f, second ? -24f : 20f, head, 230f * Mathf.Deg2Rad, second ? -1f : 1f, cell * (0.5f - 0.2f * sweep),
                        X(Color.Lerp(second ? p.prismCyan : p.prismPink, Color.white, 0.55f), hdr), second ? p.prismViolet : p.prismMagenta, s.doubleSwirlAlpha * swirlFade);
                }

                // raios de luz finos saindo do centro (rosa, ciano e violeta: sem dourado nem branco puro)
                for (var i = 0; i < rays.Length; i++)
                {
                    var a = Mathf.Clamp01((t - 0.01f * (i % 5)) / (0.4f + 0.2f * Hash(i, 41)));
                    var angle = (i + 0.5f * Hash(i, 42)) / rays.Length * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var length = R * (0.5f + 0.8f * Hash(i, 43)) * (0.4f + 0.6f * EaseOut(a));
                    var dist = R * (0.15f + 0.95f * EaseOut(a)) * (0.7f + 0.3f * Hash(i, 44));
                    var tint = i % 3 == 0 ? p.prismPink : i % 3 == 1 ? p.prismCyan : p.prismViolet;
                    PlaceStreak(rays[i], center + dir * dist, dir, length, cell * (0.07f + 0.07f * Hash(i, 45)),
                        A(X(Color.Lerp(tint, Color.white, 0.35f), hdr), (a <= 0f ? 0f : 0.8f * Mathf.Pow(1f - a, 1.2f)) * s.doubleFlash));
                }

                // dissipação: brilhos em roda que piscam, sobem devagar e somem
                for (var k = 0; k < linger.Length; k++)
                {
                    var a = Mathf.Clamp01((t - 0.28f - 0.3f * Hash(k, 51)) / (duration - 0.6f));
                    var angle = (k + Hash(k, 52)) / linger.Length * Mathf.PI * 2f + 0.5f * t;
                    var dist = R * (0.35f + 0.8f * Hash(k, 53)) * (0.9f + 0.1f * a);
                    var twinkle = 0.5f + 0.5f * Mathf.Sin(t * 16f + k * 1.7f);
                    var size = cell * 0.34f * (0.5f + Hash(k, 54)) * (0.6f + 0.4f * twinkle);
                    Place(linger[k], center + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist + 0.6f * cell * a, 0f), size, size,
                        A(X(k % 3 == 0 ? p.prismCyan : k % 3 == 1 ? Color.Lerp(p.prismPink, Color.white, 0.4f) : Color.Lerp(p.prismViolet, Color.white, 0.5f), warm),
                            (a <= 0f ? 0f : Mathf.Sin(Mathf.PI * Mathf.Pow(a, 0.5f))) * (0.4f + 0.6f * twinkle)), 45f * Hash(k, 55) + t * 60f);
                }
            }
        }
    }
}
