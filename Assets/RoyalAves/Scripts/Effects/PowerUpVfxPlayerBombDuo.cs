// Barril TNT + barril TNT. Efeito rápido (menos de 1 s até o estouro), sem giro de junção:
//   1. as duas se unem direto: a segunda desliza para cima da primeira;
//   2. o barril único DEFORMA: é redesenhado numa grade cuja barriga estufa para fora, pulsando cada vez mais forte,
//      com estica-e-achata nervoso, tremendo e tombando de um lado para o outro;
//   3. ZOOM: cresce até umas três casas;
//   4. LUZES: fachos amarelos escapam de dentro, por cima dele (primeiro para cima, depois para baixo, depois para todos
//      os lados), o corpo fica amarelo quente por dentro e um leque de raios gira atrás;
//   5. estouro grande: clarão, duas ondas e raios.
// SUBSTITUI o giro de junção comum, a carga magenta antiga e a explosão dupla rosa/violeta quando as duas peças são o
// barril. Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais). Só visual: a regra e o alcance são do jogo.
// A luz usa mistura normal (amarelo com alfa) além da somada: no tabuleiro claro a luz só somada some.
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public partial class PowerUpVfxPlayer
    {
        /// Liga o efeito novo das duas bombas (desligado, voltam o giro comum, a carga magenta e a explosão dupla antigos).
        public static bool BombDuoEnabled = true;

        // ---- união
        /// Tempo, em segundos, da segunda bomba deslizando para cima da primeira.
        public static float BombDuoJoinSeconds = 0.15f;
        /// Achatada do barril na batida da união (fração) e quanto tempo ela leva para passar.
        public static float BombDuoJoinSquash = 0.3f;
        public static float BombDuoJoinSettle = 0.09f;

        // ---- zoom (o tempo total da carga vem de presence.doubleChargeSeconds)
        /// Tamanho final do barril (1 = tamanho normal), quanto depois da união o zoom começa e quanto dura, em segundos.
        public static float BombDuoZoom = 1.3f;
        public static float BombDuoZoomDelay = 0.06f;
        public static float BombDuoZoomSeconds = 0.34f;

        // ---- deformação
        /// Barriga: quanto o meio do barril estufa para os lados no fim (fração da largura) e quanto pulsa.
        public static float BombDuoBulge = 0.34f;
        public static float BombDuoBulgePulse = 0.1f;
        /// Estica-e-achata nervoso (fração), batidas por segundo no começo e no fim da carga.
        public static float BombDuoSquash = 0.09f;
        public static float BombDuoPulseSlow = 7f;
        public static float BombDuoPulseFast = 17f;
        /// Gelatina (o corpo ondula de lado), tremor (fração da largura) e o tombo: graus para cada lado e idas e voltas por segundo.
        public static float BombDuoJelly = 0.05f;
        public static float BombDuoTremor = 0.025f;
        public static float BombDuoRock = 22f;
        public static float BombDuoRockSpeed = 2.4f;

        // ---- luzes
        /// Amarelo quente tomando o corpo do barril (0-1,5) e a cor.
        public static float BombDuoHeat = 0.95f;
        public static Color BombDuoHeatColor = new Color(1f, 0.78f, 0.2f);
        /// Fachos escapando: comprimento e largura (1 = meia largura do barril) e as cores (borda quente, miolo claro).
        public static float BombDuoBeamLength = 2.3f;
        public static float BombDuoBeamWidth = 0.95f;
        /// De onde cada facho nasce: distância do centro e desvio de lado (1 = meia largura do barril), para saírem das
        /// frestas da madeira espalhadas pelo corpo em vez de um ponto só no meio.
        public static float BombDuoBeamFrom = 0.42f, BombDuoBeamSide = 0.3f;
        public static Color BombDuoBeamColor = new Color(1f, 0.8f, 0.18f);
        public static Color BombDuoBeamCore = new Color(1f, 0.99f, 0.84f);
        /// Direção de cada facho (graus, 90 = para cima) e quando aparece (0-1 do tempo depois da união): cima, baixo, todos.
        public static float[] BombDuoBeamAngles = { 90f, 68f, 114f, 270f, 247f, 295f, 0f, 180f, 36f, 144f, 216f, 324f };
        public static float[] BombDuoBeamStarts = { 0.14f, 0.21f, 0.28f, 0.38f, 0.45f, 0.52f, 0.62f, 0.66f, 0.71f, 0.76f, 0.81f, 0.86f };
        /// Leque de raios atrás do barril: tamanho (1 = a largura do barril naquele momento), força e cores.
        public static float BombDuoShineSize = 1.9f;
        public static float BombDuoShineAlpha = 0.85f;
        public static Color BombDuoShineColor = new Color(1f, 0.84f, 0.26f);
        public static Color BombDuoShineCore = new Color(1f, 0.97f, 0.72f);

        // ---- estouro
        public static float BombDuoBurstSeconds = 0.6f;
        public static float BombDuoBurstFlash = 0.95f;
        public static float BombDuoBurstWave = 0.9f;
        public static int BombDuoBurstRays = 16;

        static bool IsTntBarrel(Transform t)
        {
            if (t == null || !TntBox.Barrel) return false;
            var view = t.GetComponent<SpriteRenderer>();
            return view != null && (TntBox.IsRest(view.sprite) || TntBox.IsFrame(view.sprite));
        }

        static Vector3 bombDuoPartnerAt;
        static int bombDuoPartnerFrame = -100;

        /// Bomba + bomba com o barril: o giro de junção comum não toca (PowerUpMerge sai na hora). Guarda de onde a
        /// segunda bomba vem, para a carga desenhar ela deslizando para cima da primeira.
        public static bool BombDuoReplaces(Item first, Item second)
        {
            if (!BombDuoEnabled || first == null || second == null) return false;
            if (first.currentType != ItemsTypes.PACKAGE || second.currentType != ItemsTypes.PACKAGE) return false;
            var a = first.GetSpriteRenderer(); var b = second.GetSpriteRenderer();
            if (a == null || b == null || !IsTntBarrel(a.transform) || !IsTntBarrel(b.transform)) return false;
            bombDuoPartnerAt = b.transform.position; bombDuoPartnerFrame = Time.frameCount;
            return true;
        }

        /// União, deformação, zoom e luzes das duas bombas em cima do barril "barrel"; a segunda vem de "partnerFrom".
        public void PlayBombDuoCharge(Transform barrel, Vector3 partnerFrom, float seconds, float cell)
        {
            if (barrel == null) return;
            Launch(new BombDuoChargeEffect { target = barrel, partnerFrom = partnerFrom, hasPartner = true, cell = cell, seconds = seconds });
        }

        // chamada do jogo (PlayDoubleBombCharge): a posição da segunda bomba foi anotada por BombDuoReplaces
        void PlayBombDuoChargeFromGame(Transform barrel, float seconds, float cell)
        {
            // no jogo a troca do jogador já une as duas: a segunda deslizando para cima da primeira é só do preview
            Launch(new BombDuoChargeEffect { target = barrel, hasPartner = false, cell = cell, seconds = seconds });
        }

        /// Só a deformação do barril (estufa, pulsa, treme, tomba), sem leque, fachos nem calor: line cleaner + bomba.
        public void PlayBarrelSwell(Transform barrel, float seconds, float cell, float zoom)
        {
            if (barrel == null) return;
            Launch(new BombDuoChargeEffect { target = barrel, hasPartner = false, plain = true, zoomTo = zoom, cell = cell, seconds = seconds });
        }

        float PlayBombDuoBurst(Vector3 center, float radiusCells, float cell)
        {
            var effect = new BombDuoBurstEffect { center = center, radius = Mathf.Max(1f, radiusCells), cell = cell };
            Launch(effect);
            return effect.duration;
        }

        // ------------------------------------------------------------------------------------------ desenhos

        static Sprite bombDuoShine, bombDuoBeam;

        /// Leque de 12 raios largos (6 longos, 6 curtos) com o meio cheio: o brilho atrás do barril.
        static Sprite BombDuoShine => bombDuoShine != null ? bombDuoShine : bombDuoShine = Procedural(256, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 1f) return 0f;
            const float step = Mathf.PI * 2f / 12f;
            var theta = Mathf.Atan2(y, x);
            var k = Mathf.RoundToInt(theta / step);
            var delta = Mathf.Abs(theta - k * step);
            var reach = ((k % 2) + 2) % 2 == 0 ? 0.98f : 0.72f;
            var ray = 0f;
            if (r < reach)
            {
                var half = step * 0.27f;
                ray = (1f - Smooth((delta - half * 0.55f) / (half * 0.45f))) * Mathf.Pow(1f - r / reach, 0.85f);
            }
            return Mathf.Clamp01(ray + 0.75f * Gauss(r, 0.2f));
        });

        /// Facho de luz saindo de uma fresta: nasce fino na esquerda, abre e apaga para a direita.
        static Sprite BombDuoBeam => bombDuoBeam != null ? bombDuoBeam : bombDuoBeam = Procedural(128, (x, y) =>
        {
            var q = (x + 1f) * 0.5f;
            var width = 0.42f + 0.5f * q;      // já nasce largo, como luz vazando por uma fresta
            return Gauss(y, width * 0.7f) * Mathf.Pow(1f - q, 1.15f) * Smooth(q / 0.05f) * Mathf.Clamp01((1f - Mathf.Abs(y)) * 6f);
        });

        // ------------------------------------------------------------------------------------------ união + deformação + zoom + luzes

        sealed class BombDuoChargeEffect : Effect
        {
            const int Grid = 8;                                 // casas da grade em cada direção
            const int Verts = (Grid + 1) * (Grid + 1);

            public Transform target; public Vector3 partnerFrom; public bool hasPartner, plain; public float cell, seconds, zoomTo = 1f;
            SpriteRenderer source, partner, shineGlow, shineA, shineB, shineHot, core, popRing;
            SpriteRenderer[] beams, beamCores, beamHot;
            // o barril redesenhado numa grade (corpo) e a mesma grade por cima, somada, em amarelo (calor)
            Transform body;
            Mesh bodyMesh, heatMesh;
            readonly Vector3[] v = new Vector3[Verts];
            readonly Color[] bodyColors = new Color[Verts], heatColors = new Color[Verts];
            Vector3 middle, extents;                            // centro e meio-tamanho do desenho, no espaço do barril
            bool hidden;

            public override void Begin()
            {
                duration = seconds + 0.3f;                      // segura o desenho original escondido até o jogo tirar a peça
                source = target.GetComponent<SpriteRenderer>();
                shineGlow = Add(GlowDot, -6, false);
                shineA = Add(BombDuoShine, -5, false);
                shineB = Add(BombDuoShine, -4, false);
                shineHot = Add(GlowDot, -3);
                partner = Add(source != null ? source.sprite : null, -2, false);
                core = Add(GlowDot, 2, false);
                popRing = Add(BombRingLine, 2, false);
                var count = Mathf.Min(BombDuoBeamAngles.Length, BombDuoBeamStarts.Length);
                beams = new SpriteRenderer[count]; beamCores = new SpriteRenderer[count]; beamHot = new SpriteRenderer[count];
                for (var i = 0; i < count; i++) { beams[i] = Add(BombDuoBeam, 3, false); beamCores[i] = Add(BombDuoBeam, 4, false); beamHot[i] = Add(BombDuoBeam, 5); }
                BuildBody();
            }

            void BuildBody()
            {
                if (source == null || source.sprite == null) return;
                var sprite = source.sprite; var texture = sprite.texture;
                middle = sprite.bounds.center; extents = sprite.bounds.extents;
                var rect = sprite.textureRect;
                var uv = new Vector2[Verts];
                for (var j = 0; j <= Grid; j++)
                    for (var i = 0; i <= Grid; i++)
                    {
                        var fx = i / (float)Grid; var fy = j / (float)Grid;
                        if (source.flipX) fx = 1f - fx;
                        if (source.flipY) fy = 1f - fy;
                        uv[j * (Grid + 1) + i] = new Vector2((rect.x + rect.width * fx) / texture.width, (rect.y + rect.height * fy) / texture.height);
                    }
                var tris = new int[Grid * Grid * 6];
                for (var j = 0; j < Grid; j++)
                    for (var i = 0; i < Grid; i++)
                    {
                        var a = j * (Grid + 1) + i; var k = (j * Grid + i) * 6;
                        tris[k] = a; tris[k + 1] = a + Grid + 1; tris[k + 2] = a + 1;
                        tris[k + 3] = a + 1; tris[k + 4] = a + Grid + 1; tris[k + 5] = a + Grid + 2;
                    }
                var root = new GameObject("Barril estufando");
                body = root.transform;
                body.SetParent(target, false);
                bodyMesh = MakeLayer(root, source.sharedMaterial, texture, player.MergeFrontOrder, uv, tris);
                var heat = new GameObject("Calor");
                heat.transform.SetParent(body, false);
                objects.Add(heat); objects.Add(root);      // o filho primeiro: cada um solta a própria malha
                heatMesh = MakeLayer(heat, player.MaterialFor(texture), texture, player.sortingBase, uv, tris);
                source.forceRenderingOff = true; hidden = true;      // o desenho original some; quem aparece é a grade
            }

            Mesh MakeLayer(GameObject go, Material material, Texture texture, int order, Vector2[] uv, int[] tris)
            {
                var filter = go.AddComponent<MeshFilter>();
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.sortingLayerName = player.sortingLayer;
                renderer.sortingOrder = order;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var block = new MaterialPropertyBlock();
                block.SetTexture("_MainTex", texture);
                renderer.SetPropertyBlock(block);
                var mesh = new Mesh { name = "BarrilEstufando" };
                mesh.MarkDynamic();
                mesh.vertices = v; mesh.uv = uv; mesh.colors = bodyColors; mesh.triangles = tris;
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
                filter.sharedMesh = mesh;
                return mesh;
            }

            protected override void OnRelease()
            {
                if (source != null && hidden) source.forceRenderingOff = false;
                hidden = false;
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var off = A(Color.white, 0f);
                var alive = target != null && target.gameObject.activeInHierarchy && source != null && source.enabled && body != null;
                var join = hasPartner ? Mathf.Max(0.01f, BombDuoJoinSeconds) : 0f;
                var after = t - join;                                              // tempo desde a união
                var span = Mathf.Max(0.1f, seconds - join);
                var w = Mathf.Clamp01(after / span);                               // 0-1 da união até o estouro
                var gone = t >= seconds;                                           // o jogo já estourou: nada mais aparece
                var fade = gone ? 0f : 1f;

                // ---- ZOOM, ESTICA-E-ACHATA, TOMBO, TREMOR
                var hit = after < 0f ? 0f : Mathf.Exp(-after / Mathf.Max(0.01f, BombDuoJoinSettle));          // batida da união
                var zoomU = Mathf.Clamp01((after - BombDuoZoomDelay) / Mathf.Max(0.05f, BombDuoZoomSeconds));
                var zoom = Mathf.Lerp(1f, plain ? zoomTo : BombDuoZoom, 1f - Mathf.Pow(1f - zoomU, 3f));
                var beat = after <= 0f ? 0f : Mathf.PI * 2f * (BombDuoPulseSlow * after + (BombDuoPulseFast - BombDuoPulseSlow) * after * after / (2f * span));
                var nervous = BombDuoSquash * (0.35f + 0.65f * w) * Smooth(after / 0.06f);
                var sx = zoom * (1f + BombDuoJoinSquash * hit + nervous * Mathf.Sin(beat));
                var sy = zoom * (1f - 0.75f * BombDuoJoinSquash * hit - nervous * Mathf.Sin(beat + 0.9f));
                var lean = after <= 0f ? 0f : BombDuoRock * Smooth(after / 0.1f) * Mathf.Sin(after * BombDuoRockSpeed * Mathf.PI * 2f);
                var shakeBy = 2f * extents.x * BombDuoTremor * w * w;
                var bulge = after <= 0f ? 0f : BombDuoBulge * (0.3f * Smooth(after / 0.12f) + 0.7f * w * w) + BombDuoBulgePulse * (0.3f + 0.7f * w) * Mathf.Sin(beat + 1.6f);
                var jelly = BombDuoJelly * w;
                var heat = Mathf.Pow(w, 1.4f);

                if (alive)
                {
                    body.localPosition = middle + new Vector3(Mathf.Sin(t * 83f), Mathf.Sin(t * 67f + 1f), 0f) * shakeBy;
                    body.localRotation = Quaternion.Euler(0f, 0f, lean);
                    body.localScale = new Vector3(sx, sy, 1f);
                    // a barriga: o meio da altura é empurrado para os lados (e um pouco o meio da largura para cima e para baixo)
                    var tint = source.color; if (gone) tint.a = 0f;
                    for (var j = 0; j <= Grid; j++)
                        for (var i = 0; i <= Grid; i++)
                        {
                            var nx = i / (float)Grid * 2f - 1f; var ny = j / (float)Grid * 2f - 1f;
                            var belly = 1f - ny * ny;
                            var x = nx * (1f + bulge * belly) + jelly * Mathf.Sin(ny * 2.4f + t * 52f) * belly;
                            var y = ny * (1f + 0.3f * bulge * (1f - nx * nx));
                            var k = j * (Grid + 1) + i;
                            v[k] = new Vector3(x * extents.x, y * extents.y, 0f);
                            bodyColors[k] = tint;
                            // calor: nasce no miolo e toma o corpo inteiro
                            var inside = Mathf.Clamp01(1.15f - 0.75f * (nx * nx + ny * ny) * (1f - 0.7f * heat));
                            heatColors[k] = A(BombDuoHeatColor, gone || plain ? 0f : BombDuoHeat * Mathf.Max(0.45f * hit, heat) * inside);
                        }
                    bodyMesh.vertices = v; bodyMesh.colors = bodyColors;
                    heatMesh.vertices = v; heatMesh.colors = heatColors;
                }
                else if (body != null && body.gameObject.activeSelf && (target == null || source == null || !source.enabled)) body.gameObject.SetActive(false);

                var at = target != null ? target.TransformPoint(middle) : Vector3.zero;
                var half = target != null && extents.x > 0f ? extents.x * Mathf.Abs(target.lossyScale.x) * zoom : cell * 0.5f * zoom;   // meia largura na tela
                if (!alive || plain) fade = 0f;      // plain: só o barril deformando, nenhuma luz

                // ---- UNIÃO: a segunda bomba desliza para cima da primeira e some na batida
                if (hasPartner && t < join && source != null && source.sprite != null)
                {
                    var k = t / join;
                    partner.transform.position = Vector3.Lerp(partnerFrom, target.position, k * k);
                    partner.transform.rotation = target.rotation;
                    partner.transform.localScale = target.lossyScale * (1f + 0.08f * Mathf.Sin(Mathf.PI * k));
                    partner.color = source.color;
                }
                else partner.color = off;

                // ---- LEQUE ATRÁS: abre com um salto na batida e vai girando
                var pop = after <= 0f ? 0f : EaseOutBack(after / 0.16f);
                var shine = 2f * half * BombDuoShineSize * (0.5f + 0.5f * pop) * (1f + 0.03f * Mathf.Sin(beat));
                var shown = BombDuoShineAlpha * fade * Smooth(after / 0.05f);
                Place(shineGlow, at, shine * 0.95f, shine * 0.95f, A(BombDuoShineColor, 0.7f * shown));
                Place(shineA, at, shine, shine, A(BombDuoShineColor, shown * (0.7f + 0.3f * w)), after * 60f);
                Place(shineB, at, shine * 0.72f, shine * 0.72f, A(BombDuoShineCore, shown), 15f - after * 44f);
                Place(shineHot, at, shine * 0.5f, shine * 0.5f, A(X(BombDuoShineCore, p.Hdr), 0.6f * shown));

                // ---- clarão e aro da batida; depois o miolo de luz crescendo dentro do barril
                var ringSize = 2f * cell * (0.4f + 1.8f * EaseOut(after / 0.2f)) / BombRing;
                Place(popRing, at, ringSize, ringSize, A(Color.white, after <= 0f ? 0f : 0.9f * (1f - Smooth(after / 0.2f)) * fade));
                var coreSize = half * (1.2f + 0.9f * heat) * (1f + 0.5f * hit);
                Place(core, at, coreSize * (1f + bulge), coreSize, A(BombDuoShineCore, after <= 0f ? 0f : Mathf.Max(0.75f * hit, 0.6f * heat) * fade), lean);

                // ---- FACHOS ESCAPANDO de dentro, por cima do barril: cada um na sua hora (cima, baixo, todos) e tremulando
                for (var i = 0; i < beams.Length; i++)
                {
                    var local = after - BombDuoBeamStarts[i] * span;
                    if (local <= 0f || fade <= 0f) { beams[i].color = off; beamCores[i].color = off; beamHot[i].color = off; continue; }
                    var grow = EaseOut(local / 0.1f);
                    var flick = 0.85f + 0.15f * Mathf.Sin(t * 37f + i * 1.7f);
                    var angle = (BombDuoBeamAngles[i] + lean + 4f * Mathf.Sin(t * 11f + i * 2.3f)) * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var length = half * BombDuoBeamLength * (0.8f + 0.5f * Hash(i, 7)) * grow * flick * (1f + 0.4f * w);
                    var width = half * BombDuoBeamWidth * (0.8f + 0.4f * Hash(i, 8)) * (0.7f + 0.3f * flick);
                    var side = new Vector3(-dir.y, dir.x, 0f);
                    var origin = at + dir * (half * BombDuoBeamFrom * (0.75f + 0.5f * Hash(i, 9))) + side * (half * BombDuoBeamSide * (Hash(i, 10) * 2f - 1f));
                    var alpha = Smooth(local / 0.04f) * fade;
                    PlaceStreak(beams[i], origin + dir * (length * 0.5f), dir, length, width, A(BombDuoBeamColor, 0.9f * alpha));
                    PlaceStreak(beamCores[i], origin + dir * (length * 0.36f), dir, length * 0.72f, width * 0.45f, A(BombDuoBeamCore, alpha));
                    PlaceStreak(beamHot[i], origin + dir * (length * 0.4f), dir, length * 0.8f, width * 0.7f, A(X(BombDuoBeamCore, p.Hdr), 0.7f * alpha));
                }
            }
        }

        // ------------------------------------------------------------------------------------------ estouro

        /// Estouro das duas bombas (por cima da explosão normal da bomba): clarão grande, duas ondas grossas abrindo até
        /// passar da borda da área e raios de luz. Tudo claro e curto: nada escuro fica na tela.
        sealed class BombDuoBurstEffect : Effect
        {
            public Vector3 center; public float radius, cell;
            SpriteRenderer flash, flashHot, shine;
            readonly SpriteRenderer[] wave = new SpriteRenderer[2], waveLine = new SpriteRenderer[2];
            SpriteRenderer[] rays;

            public override void Begin()
            {
                duration = Mathf.Max(0.3f, BombDuoBurstSeconds);
                for (var i = 0; i < 2; i++) { wave[i] = Add(BombRingMagenta, 11, false); waveLine[i] = Add(BombRingLine, 12, false); }
                rays = new SpriteRenderer[Mathf.Clamp(BombDuoBurstRays, 0, 32)];
                for (var i = 0; i < rays.Length; i++) rays[i] = Add(BombDuoBeam, 12, false);
                shine = Add(BombDuoShine, 13, false);
                flash = Add(GlowDot, 14, false);
                flashHot = Add(GlowDot, 15);
            }

            public override void Evaluate(float t)
            {
                var R = Mathf.Min(radius, 5.5f) * cell;
                var full = (radius + 0.5f) * cell;
                var end = 1f - Smooth((t - duration * 0.75f) / (duration * 0.25f));

                // clarão: enche a área num instante e apaga rápido
                var hot = Smooth(t / 0.025f) * (1f - Smooth((t - 0.05f) / 0.24f));
                var flashSize = full * 2.5f * (0.55f + 0.45f * EaseOut(t / 0.1f));
                Place(flash, center, flashSize, flashSize, A(BombDuoShineCore, BombDuoBurstFlash * hot));
                Place(flashHot, center, flashSize * 0.8f, flashSize * 0.8f, A(X(Color.white, player.Hdr), BombDuoBurstFlash * hot));
                var shineSize = full * 2.6f * (0.4f + 0.6f * EaseOut(t / 0.16f));
                Place(shine, center, shineSize, shineSize, A(BombDuoShineColor, 0.85f * BombDuoBurstFlash * Smooth(t / 0.03f) * (1f - Smooth((t - 0.08f) / 0.3f))), 20f + t * 60f);

                // ondas: dois aros grossos, um atrás do outro, até passar da borda da área
                for (var i = 0; i < 2; i++)
                {
                    var a = Mathf.Clamp01((t - 0.07f * i) / (duration - 0.1f - 0.07f * i));
                    var radiusNow = Mathf.Lerp(R * 0.15f, full * (1.15f + 0.1f * i), EaseOut(a));
                    var size = 2f * radiusNow / BombRing;
                    var alpha = a <= 0f ? 0f : BombDuoBurstWave * Mathf.Pow(1f - a, 1.2f) * end;
                    Place(wave[i], center, size, size, A(i == 0 ? BombDuoBeamColor : BombDuoShineColor, 0.9f * alpha));
                    Place(waveLine[i], center, size, size, A(Color.white, alpha));
                }

                // raios de luz jogados para fora
                for (var i = 0; i < rays.Length; i++)
                {
                    var a = Mathf.Clamp01((t - 0.008f * (i % 4)) / (0.3f + 0.15f * Hash(i, 91)));
                    var angle = (i + 0.5f * Hash(i, 92)) / rays.Length * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var length = R * (0.7f + 0.6f * Hash(i, 93)) * (0.35f + 0.65f * EaseOut(a));
                    var dist = R * (0.1f + 0.7f * EaseOut(a));
                    PlaceStreak(rays[i], center + dir * (dist + length * 0.5f), dir, length, cell * (0.5f + 0.4f * Hash(i, 94)),
                        A(i % 2 == 0 ? BombDuoBeamCore : BombDuoBeamColor, (a <= 0f ? 0f : Mathf.Pow(1f - a, 1.1f)) * BombDuoBurstFlash));
                }
            }
        }
    }
}
