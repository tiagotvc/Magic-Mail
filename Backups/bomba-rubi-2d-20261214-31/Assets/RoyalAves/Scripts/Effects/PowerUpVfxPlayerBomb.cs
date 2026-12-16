// Bomba (barril): energia radiante pequena em volta dela enquanto está parada no tabuleiro, e o "armar" no instante do
// uso (o contorno acende, a tampa clica e solta um aro de luz). A explosão em si é o BombEffect (PowerUpVfxPlayer.cs).
// Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais); o efeito parado fica fora do limite "maxActive".
using System;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class BombIdleSettings
        {
            [Tooltip("Força geral da energia em volta da bomba parada (0 = desligado).")]
            [Range(0f, 1.5f)] public float strength = 1.1f;
            [Tooltip("Contorno de luz com o formato da própria bomba (segue a silhueta dela, não é um círculo).")]
            [Range(0f, 1.5f)] public float outlineAlpha = 0.8f;
            [Tooltip("Até onde o contorno passa da borda da bomba, em fração do tamanho dela.")]
            [Range(0f, 0.4f)] public float outlineWidth = 0.15f;
            [Tooltip("Camadas do contorno (mais camadas = borda mais suave).")]
            [Range(1, 6)] public int outlineLayers = 4;
            [Tooltip("Clarão redondo bem fraco atrás da bomba, em casas. Tem que caber dentro da casa.")]
            [Min(0)] public float glowSize = 0.95f;
            [Range(0f, 1f)] public float glowAlpha = 0.2f;
            public Color glowColor = new Color(1f, 0.6f, 0.14f);
            public Color glowCore = new Color(1f, 0.9f, 0.5f);
            [Tooltip("Raios curtos girando devagar atrás da bomba (0 = sem raios).")]
            [Range(0, 16)] public int rays = 0;
            [Range(0f, 1.5f)] public float rayAlpha = 0.55f;
            [Tooltip("Comprimento dos raios, em casas.")]
            [Min(0)] public float rayLength = 0.34f;
            [Tooltip("Giro dos raios, em graus por segundo.")]
            public float raySpin = 16f;
            [Tooltip("Fagulhas subindo em volta da bomba.")]
            [Range(0, 12)] public int embers = 5;
            [Min(0)] public float emberSize = 0.1f;
            [Tooltip("Desenha o brilho atrás das peças do tabuleiro (camada e ordem abaixo). Desligado, fica por cima delas.")]
            public bool behindPieces = true;
            public string sortingLayer = "Default";
            public int sortingOrder = 1;
            [Header("Emissivo e batida (a bomba pulsa como quem vai explodir)")]
            [Tooltip("Quanto o contorno estoura em luz (1 = como era).")]
            [Range(0.5f, 4f)] public float emissive = 1.3f;
            [Tooltip("Tempo entre uma batida e outra, em segundos (0 = sem batida).")]
            [Min(0f)] public float beatEvery = 1.15f;
            [Tooltip("Quanto o contorno cresce e acende em cada batida.")]
            [Range(0f, 2f)] public float beatStrength = 1f;
            [Tooltip("Aro de luz que sai da bomba em cada batida (0 = sem aro).")]
            [Range(0f, 1.5f)] public float beatRing = 0f;
            [Tooltip("Até onde o aro vai, em casas.")]
            [Min(0f)] public float beatRingSize = 1.35f;
            [Tooltip("Quanto a própria joia acende em cada batida.")]
            [Range(0f, 1f)] public float beatLit = 0.4f;
            public Color beatColor = new Color(1f, 0.42f, 0.85f);
            [Header("Brilho emissivo na silhueta (como o contorno da flecha: luz que vaza da borda e vai apagando)")]
            [Tooltip("Força do brilho emissivo (0 = desligado; volta o contorno chapado de antes).")]
            [Range(0f, 2f)] public float rimAlpha = 1f;
            [Tooltip("Até onde a luz vaza, em fração do tamanho da arte.")]
            [Range(0.02f, 0.14f)] public float rimRadius = 0.075f;
            [Tooltip("Quanto a luz estoura junto da borda.")]
            [Range(0.5f, 6f)] public float rimIntensity = 1f;
            [Tooltip("Maior = luz mais colada na borda; menor = mais espalhada.")]
            [Range(0.5f, 4f)] public float rimFalloff = 1.4f;
            public Color rimColor = new Color(1f, 0.55f, 0.16f);
            public Color rimCore = new Color(1f, 0.97f, 0.8f);
            [Tooltip("Quanto do contorno chapado antigo continua por baixo do brilho emissivo.")]
            [Range(0f, 1f)] public float rimKeepOutline = 0.25f;
        }

        [Header("Bomba parada: energia radiante pequena")]
        public BombIdleSettings bombIdle = new BombIdleSettings();

        const float RimScale = 1.3f;       // a cópia do brilho é este tanto maior que a peça: é a folga para a luz vazar
        static Material rimGlowMaterial; static bool rimGlowLoaded;
        static Material RimGlowMaterial
        {
            get
            {
                if (rimGlowMaterial != null || rimGlowLoaded) return rimGlowMaterial;
                rimGlowLoaded = true;
                var shader = Resources.Load<Shader>("Shaders/SilhouetteGlow");
                if (shader != null && shader.isSupported) rimGlowMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                return rimGlowMaterial;
            }
        }
        static readonly int RimCoreId = Shader.PropertyToID("_Core"), RimPivotId = Shader.PropertyToID("_Pivot"), RimScaleId = Shader.PropertyToID("_Scale"),
            RimRadiusId = Shader.PropertyToID("_Radius"), RimIntensityId = Shader.PropertyToID("_Intensity"), RimFalloffId = Shader.PropertyToID("_Falloff");

        /// Liga a energia em volta da bomba parada. behind = false: brilho por cima das peças (preview).
        public IdleGlow PlayBombIdle(Transform follow, float cell, bool behind = true)
        {
            if (follow == null) return null;
            var handle = new IdleGlow { Alive = true };
            var effect = new BombIdleEffect { player = this, follow = follow, cell = cell, handle = handle, behind = behind };
            effect.Begin();
            idleEffects.Add(effect);
            effect.Evaluate(0f);
            return handle;
        }

        /// A bomba armando: dura "seconds" (o tempo da animação antes da explosão) e segue o desenho da bomba.
        /// clickAt: fração do tempo em que a tampa clica.
        public void PlayBombArm(Transform follow, float seconds, float clickAt, float cell)
        {
            if (follow == null) return;
            Launch(new BombArmEffect { follow = follow, seconds = seconds, clickAt = clickAt, cell = cell });
        }

        /// Uma cópia do desenho de "source" (mesma posição e giro), aumentada por "scale" e somada como luz: é o que dá
        /// um brilho com o formato da peça.
        void PlaceCopy(SpriteRenderer copy, SpriteRenderer source, float scale, Color color, bool behindSource = false)
        {
            if (source == null || source.sprite == null || !source.enabled || color.a <= 0.001f) { copy.color = A(Color.white, 0f); return; }
            if (copy.sprite != source.sprite) { copy.sprite = source.sprite; copy.sharedMaterial = MaterialFor(source.sprite.texture); }
            copy.flipX = source.flipX; copy.flipY = source.flipY;
            copy.transform.position = source.transform.position;
            copy.transform.rotation = source.transform.rotation;
            copy.transform.localScale = source.transform.lossyScale * scale;
            copy.color = color;
            // contorno: sempre logo atrás do desenho de origem (senão a cópia somada por cima "lava" a peça)
            if (behindSource) { copy.sortingLayerID = source.sortingLayerID; copy.sortingOrder = source.sortingOrder - 1; }
        }

        sealed class BombIdleEffect : Effect
        {
            public Transform follow; public float cell; public IdleGlow handle; public bool behind;
            BombIdleSettings s;
            SpriteRenderer source, halo, beatRing, beatGlow, lit, rim;
            MaterialPropertyBlock rimBlock;
            SpriteRenderer[] rays, embers, outline;
            Vector3 center;
            float endAt = -1f;
            const float FadeOut = 0.15f;

            public override void Begin()
            {
                s = player.bombIdle;
                duration = float.MaxValue;
                center = follow.position;
                source = follow.GetComponent<SpriteRenderer>();
                rays = new SpriteRenderer[s.rays * 2];
                for (var i = 0; i < rays.Length; i++) rays[i] = Add(GlowDot, -6);
                halo = Add(GlowDot, -6);
                rim = Add(GlowDot, -5);
                outline = new SpriteRenderer[s.outlineLayers];
                for (var i = 0; i < outline.Length; i++) outline[i] = Add(GlowDot, -5);
                if (behind && s.behindPieces)
                    foreach (var sr in sprites) { sr.sortingLayerName = s.sortingLayer; sr.sortingOrder = s.sortingOrder; }
                embers = new SpriteRenderer[s.embers];
                for (var i = 0; i < embers.Length; i++) embers[i] = Add(GlowDot, 6);
                beatGlow = Add(BombRingMagenta, 7); beatRing = Add(BombRingLine, 7); lit = Add(GlowDot, 8);
            }

            protected override void OnRelease() { handle.Alive = false; if (rim != null) rim.SetPropertyBlock(null); }

            public override void Evaluate(float t)
            {
                var alive = follow != null && follow.gameObject.activeInHierarchy && (source == null || source.enabled);
                if (alive) center = follow.position;
                if ((!alive || handle.stopped) && endAt < 0f) endAt = t;
                if (endAt >= 0f && t - endAt >= FadeOut) { duration = age; handle.Alive = false; }

                var p = player;
                var I = s.strength * Smooth((t - 0.2f) / 0.4f) * (endAt < 0f ? 1f : 1f - Smooth((t - endAt) / FadeOut));
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.6f);
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);
                // batida dupla (tum-tum): o contorno estufa e acende, a joia pisca e sai um aro de luz
                var beatU = s.beatEvery > 0.01f ? Mathf.Repeat(t, s.beatEvery) : 99f;
                var thump = s.beatEvery > 0.01f ? Mathf.Exp(-beatU * 9f) + (beatU > 0.17f ? 0.65f * Mathf.Exp(-(beatU - 0.17f) * 10f) : 0f) : 0f;
                var kick = thump * s.beatStrength;

                // BRILHO EMISSIVO: uma cópia maior da peça, atrás dela, desenhada com o shader que faz a luz vazar da silhueta
                // (quadro de uma folha de animação, como o giro da caixa TNT: o shader leria os quadros vizinhos e sairia um quadrado claro)
                var sheetFrame = source != null && source.sprite != null && source.sprite.texture != null && (source.sprite.rect.width < source.sprite.texture.width - 0.5f || source.sprite.rect.height < source.sprite.texture.height - 0.5f);
                var rimMaterial = s.rimAlpha > 0f && source != null && source.sprite != null && source.enabled && !sheetFrame ? RimGlowMaterial : null;
                var outlineKeep = rimMaterial != null ? s.rimKeepOutline : 1f;
                if (rimMaterial == null) rim.color = A(Color.white, 0f);
                else
                {
                    var sprite = source.sprite; var texture = sprite.texture;
                    rim.sprite = sprite; rim.sharedMaterial = rimMaterial;
                    rim.flipX = source.flipX; rim.flipY = source.flipY;
                    rim.transform.position = source.transform.position; rim.transform.rotation = source.transform.rotation;
                    rim.transform.localScale = source.transform.lossyScale * RimScale;
                    rim.sortingLayerID = source.sortingLayerID; rim.sortingOrder = source.sortingOrder - 1;
                    rim.color = A(Color.Lerp(s.rimColor, s.beatColor, 0.3f * Mathf.Clamp01(kick)), Mathf.Clamp01(s.rimAlpha * I));
                    if (rimBlock == null) rimBlock = new MaterialPropertyBlock();
                    rim.GetPropertyBlock(rimBlock);
                    rimBlock.SetColor(RimCoreId, s.rimCore);
                    rimBlock.SetVector(RimPivotId, new Vector4((sprite.rect.x + sprite.pivot.x) / texture.width, (sprite.rect.y + sprite.pivot.y) / texture.height, 0f, 0f));
                    rimBlock.SetFloat(RimScaleId, RimScale);
                    rimBlock.SetFloat(RimRadiusId, s.rimRadius * (1f + 0.06f * pulse + 0.3f * kick));
                    rimBlock.SetFloat(RimIntensityId, s.rimIntensity * s.emissive / 1.8f * (0.9f + 0.1f * pulse + 0.6f * kick));
                    rimBlock.SetFloat(RimFalloffId, s.rimFalloff);
                    rim.SetPropertyBlock(rimBlock);
                }

                // CONTORNO com o formato da bomba: cópias do próprio desenho, um pouco maiores, atrás dela; a mais colada é a
                // mais forte e clara, as de fora vão apagando (a borda fica suave e segue a silhueta)
                for (var i = 0; i < outline.Length; i++)
                {
                    var step = (i + 1f) / outline.Length;
                    var grow = 1f + s.outlineWidth * step * (0.9f + 0.1f * pulse + 0.55f * kick);
                    var tint = X(Color.Lerp(Color.Lerp(s.glowCore, s.glowColor, step), s.beatColor, 0.35f * Mathf.Clamp01(kick) * step), (i == 0 ? hdr : warm) * s.emissive);
                    p.PlaceCopy(outline[i], source, grow, A(tint, Mathf.Clamp01(outlineKeep * s.outlineAlpha * I * (1f - 0.72f * step) * (0.85f + 0.15f * pulse + 0.7f * kick))), true);
                }
                // clarão redondo bem fraco, só para a bomba não ficar "chapada" na casa
                var size = s.glowSize * cell * (0.95f + 0.05f * pulse);
                Place(halo, center, size * (1f + 0.12f * kick), size * (1f + 0.12f * kick), A(X(s.glowColor, 1f + 0.5f * (s.emissive - 1f)), Mathf.Clamp01(s.glowAlpha * I * (1f + 0.8f * kick))));
                var rimRadius = RoundRadius(source, cell * 0.42f);
                p.PlaceCopy(lit, source, 1f, A(Color.Lerp(s.glowCore, Color.white, 0.5f), Mathf.Clamp01(s.beatLit * I * kick)));
                var ringU = Mathf.Clamp01(beatU / 0.5f);
                var ringRadius = Mathf.Lerp(rimRadius * 0.9f, s.beatRingSize * cell * 0.5f, EaseOut(ringU));
                var ringSize = 2f * ringRadius / BombRing;
                var ringAlpha = s.beatRing * I * (1f - ringU) * (1f - ringU) * Smooth(ringU / 0.08f);
                Place(beatGlow, center, ringSize, ringSize, A(X(s.beatColor, warm), Mathf.Clamp01(0.6f * ringAlpha)));
                Place(beatRing, center, ringSize, ringSize, A(X(Color.Lerp(s.glowCore, Color.white, 0.5f), hdr), Mathf.Clamp01(ringAlpha)));

                // raios curtos girando devagar, laranja e amarelo, cada um pulsando no seu tempo
                var count = rays.Length / 2;
                for (var j = 0; j < count; j++)
                {
                    var angle = (j + 0.5f) / count * Mathf.PI * 2f + t * s.raySpin * Mathf.Deg2Rad;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var beat = 0.65f + 0.35f * Mathf.Sin(t * 3f + j * 2.3f);
                    var tint = Color.Lerp(s.glowColor, s.glowCore, 0.5f + 0.5f * Mathf.Sin(j * 1.9f));
                    var length = s.rayLength * cell * (0.6f + 0.4f * Hash(j, 961)) * beat;
                    var width = 0.2f * cell * (0.7f + 0.6f * Hash(j, 962));
                    var at = center + direction * (rimRadius * 0.85f + length * 0.5f);
                    PlaceStreak(rays[2 * j], at, direction, length, width, A(tint, 0.6f * s.rayAlpha * I));
                    PlaceStreak(rays[2 * j + 1], at, direction, length * 0.8f, width * 0.28f, A(X(Color.Lerp(tint, Color.white, 0.6f), warm), 0.8f * s.rayAlpha * I * beat));
                }

                // fagulhas: nascem na borda da bomba, sobem balançando e apagam
                for (var i = 0; i < embers.Length; i++)
                {
                    var life = 0.9f + 0.8f * Hash(i, 970);
                    var clock = t / life + Hash(i, 971);
                    var round = Mathf.FloorToInt(clock); var u = clock - round;
                    var x = (Hash(i, 972 + round * 3) - 0.5f) * 0.62f * cell + Mathf.Sin(t * 5f + i) * 0.02f * cell;
                    var y = (-0.15f + 0.5f * u) * cell;
                    var emberSize = s.emberSize * cell * (0.6f + 0.8f * Hash(i, 973 + round)) * (1f - 0.5f * u);
                    Place(embers[i], center + new Vector3(x, y, 0f), emberSize, emberSize,
                        A(X(Color.Lerp(s.glowCore, s.glowColor, u), hdr), Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.6f)) * I));
                }
            }
        }

        sealed class BombArmEffect : Effect
        {
            public Transform follow; public float seconds, clickAt, cell;
            BombIdleSettings s;
            SpriteRenderer source, halo, ring, star, hot, lit;
            readonly SpriteRenderer[] outline = new SpriteRenderer[3];
            Vector3 center;

            public override void Begin()
            {
                s = player.bombIdle;
                duration = seconds + 0.05f;
                center = follow.position;
                source = follow.GetComponent<SpriteRenderer>();
                halo = Add(GlowDot, 0);
                for (var i = 0; i < outline.Length; i++) outline[i] = Add(GlowDot, 1);
                lit = Add(GlowDot, 11);
                hot = Add(GlowDot, 12);
                ring = Add(BombRingLine, 12);
                star = Add(CrossStar, 13);
            }

            public override void Evaluate(float t)
            {
                if (follow != null && follow.gameObject.activeInHierarchy) center = follow.position;
                var p = player;
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);
                var f = Mathf.Clamp01(t / Mathf.Max(0.01f, seconds));
                var scale = follow != null ? Mathf.Abs(follow.lossyScale.y) : 1f;
                var radius = RoundRadius(source, cell * 0.42f);

                // o contorno e o clarão acendem cada vez mais forte até a explosão
                var charge = f * f;
                for (var i = 0; i < outline.Length; i++)
                {
                    var step = (i + 1f) / outline.Length;
                    p.PlaceCopy(outline[i], source, 1f + (0.1f + 0.14f * charge) * step, A(X(Color.Lerp(s.glowCore, s.glowColor, step), hdr), (0.5f + 0.7f * charge) * (1f - 0.6f * step)), true);
                }
                p.PlaceCopy(lit, source, 1f, A(Color.Lerp(s.glowCore, Color.white, 0.4f), 0.55f * charge));      // a própria bomba acende
                var size = cell * (1f + 0.9f * charge);
                Place(halo, center, size, size, A(s.glowColor, 0.25f + 0.45f * charge));
                var heat = Mathf.Clamp01((f - 0.7f) / 0.3f);
                Place(hot, center, cell * (0.5f + 0.9f * heat), cell * (0.5f + 0.9f * heat), A(Color.Lerp(s.glowCore, Color.white, 0.5f), 0.85f * heat * heat));

                // o clique: aro de luz e estrela saindo da tampa
                var since = t - clickAt * seconds;
                var top = center + Vector3.up * (radius * 0.95f);
                if (since < 0f) { ring.color = star.color = A(Color.white, 0f); return; }
                var k = Mathf.Clamp01(since / 0.16f);
                var ringSize = cell * (0.25f + 0.75f * EaseOut(k)) / BombRing;
                Place(ring, top, ringSize, ringSize * 0.55f, A(X(Color.Lerp(s.glowCore, Color.white, 0.4f), warm), 1f - Smooth(k)));
                var starSize = cell * (0.9f - 0.3f * k);
                Place(star, top, starSize, starSize, A(X(Color.white, warm), 1f - Smooth(k)), 45f * k);
            }
        }
    }
}
