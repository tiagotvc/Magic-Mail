// Pergaminho encantado e vela (tipo coluna). Por enquanto só existe neste preview: ainda não há tipo de bloco, prefab
// nem fase com ele.
//
// O pergaminho fica pendurado na coluna da esquerda: a vara dourada (parte de cima) no topo, o papel (pedaço do meio
// repetido, emenda sem costura) e a borda queimada no fim. A vela fica parada na parte de baixo da última casa, e a
// borda queimada divide essa casa com ela, logo acima da ponta da chama: entre o pergaminho e a vela nunca há vão.
// Cada golpe (match ao lado ou power-up; aqui: clique) deixa a chama mais rápida e azulada (fogo mágico; quase não
// cresce) e, enquanto ela está azul, o pergaminho INTEIRO desce uma casa entrando nela, como papel alimentando a chama:
// a borda queimada fica parada na ponta da chama, consumindo o papel que passa (chamuscado, brasa, cinzas e faíscas).
// Depois a chama volta ao laranja. A coluna encurta por cima: a casa do topo fica livre. Cada golpe solta uma folha de
// pergaminho (scroll-sheet) numa casa livre aleatória, no lugar da areia; o objetivo são as folhas (SandTotal). No último golpe a vara desce
// até a chama, some num sopro e a vela apaga.
//
// A vela não tem fogo na arte (apagado na cópia do projeto): a chama é efeito, feita aqui (gota laranja com miolo
// amarelo-claro, tremulando, com brasinhas subindo e halo quente; azul no golpe).
//
// "Fase escura": véu escuro por cima do tabuleiro com um círculo de luz quente na chama, que treme junto com ela (e
// pulsa azulado no golpe), e um brilho fraco ao longo do pergaminho encantado.
//
// Artes em Art/Obstacles/Column/Scroll: scroll-top / scroll-middle / scroll-bottom saem do "Pergaminho Encantado com
// Borda Incandescente" cortado em três (o meio emenda sem costura: cortes onde as duas bordas são retas e as últimas
// linhas misturadas com as de antes do corte), e candle.png é a "Vela Creme em Suporte Dourado" sem a chama. Os
// originais ficam em Scroll/Source~ (pasta que o Unity não importa). Escala sempre igual nos dois eixos.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        static readonly string[] ColumnKinds = { "Bambu", "Pergaminho" };
        const string ScrollArtFolder = "Assets/RoyalAves/Art/Obstacles/Column/Scroll/";
        const int ScrollCol = 0, CandleRow = Rows - 1;
        /// Medidas da arte (px): altura de cada pedaço (o do meio repete a cada 486 px).
        const float ScrollTilePx = 486f;
        /// Na escala 1 (486 px = 1 casa): onde acaba a vara no pedaço de cima (de cima), linhas vazias no topo dele, e o
        /// arco da borda queimada no pedaço de baixo (do topo do pedaço até o meio do arco e até as pontas).
        const float RodBottom = 0.58f, CapGap = 0.074f, EdgeMiddle = 0.677f, EdgeSides = 1.05f, ParchmentHalf = 0.485f;
        /// Pavio na arte da vela (fração: x da esquerda, y de cima).
        static readonly Vector2 WickTip = new Vector2(0.489f, 0.006f);

        // ---- ajustes (valem até a próxima recompilação)
        /// Golpes até acabar (= casas que o pergaminho ocupa acima da casa da vela) e folhas soltas no total (= objetivo).
        static int ScrollTiles = Rows - 1, SandTotal = 9;
        /// Escala do pergaminho (largura total da arte, com as pontas da vara = 1,35 casa x escala) e largura da vela
        /// (casas).
        static float ScrollScale = 0.71f, CandleFit = 0.88f;
        /// Onde fica o meio da borda queimada assentada: casas abaixo do topo da casa da vela.
        static float EdgeLift = 0.1f;
        /// Tempo de cada golpe (s: chama azul, linha de brasa subindo, borda assentando, pergaminho descendo), brasas por
        /// segundo, cinzas por golpe.
        static float BurnTime = 1.6f, EmberRate = 6f;
        static int AshPerHit = 16;
        /// Chama: altura (casas), quanto cresce a cada golpe (casas; quase nada), quanto treme e quanto acelera no golpe.
        static float FlameHeight = 0.28f, FlameGrow = 0.005f, Flicker = 0.6f, FlareSpeed = 2.5f;
        /// Quanto a luz da fase escura cresce a cada golpe (fração do raio).
        static float LightGrow = 0f;
        /// Partes do golpe (fração do tempo): a chama fica azul logo no começo; de "FeedStart" a "FeedEnd" o pergaminho
        /// desce entrando na chama (queimando sem parar); depois a chama volta ao laranja.
        const float FeedStart = 0.06f, FeedEnd = 0.9f;
        /// Fase escura: ligada, escuridão, raio da luz (casas), calor da luz.
        static bool DarkLevel = true;
        static float Darkness = 0.72f, LightRadius = 2.6f, Warmth = 0.55f;
        /// Fase escura: brilho próprio do pergaminho encantado (0 = some no escuro, 1 = tão claro quanto a vela).
        static float ScrollGlow = 0.55f;

        static readonly Color FireOrange = new Color(1f, 0.52f, 0.10f), FireYellow = new Color(1f, 0.86f, 0.38f), EmberColor = new Color(1f, 0.66f, 0.22f);
        static readonly Color MagicBlue = new Color(0.25f, 0.68f, 1f), MagicPale = new Color(0.8f, 0.96f, 1f);
        static readonly Color NightColor = new Color(0.05f, 0.03f, 0.11f);

        sealed class Spark { public Vector2 at, speed; public float age, life, size, spin, phase, gravity, blue; public bool ash, wisp; }

        int columnKind;
        Vector2 scrollPanelScroll;
        Sprite sTop, sMid, sBot, sCandle, sheetArt;      // sheetArt: folha de pergaminho que o golpe solta (o objetivo)
        [System.NonSerialized] Texture2D flameOuter, flameCore, flameOuterBlue, flameCoreBlue, ashArt, charArt;
        int sHits; float sSince = 10f, sGone = -1f, emberDue, candleEmberDue, ashDue, wispDue, flamePhase;
        [System.NonSerialized] Texture2D darkMask;
        [System.NonSerialized] Color32[] darkPixels;
        const int DarkMaskSize = 64;
        readonly SandField scrollSand = new SandField();
        readonly List<Spark> sparks = new List<Spark>();

        void LoadScrollArt()
        {
            sTop = LoadSpriteAt(ScrollArtFolder + "scroll-top.png");
            sMid = LoadSpriteAt(ScrollArtFolder + "scroll-middle.png");
            sBot = LoadSpriteAt(ScrollArtFolder + "scroll-bottom.png");
            sCandle = LoadSpriteAt(ScrollArtFolder + "candle.png");
            sheetArt = LoadSpriteAt(ScrollArtFolder + "scroll-sheet.png");
            scrollSand.art = sheetArt; scrollSand.paper = true;
            LoadSandArt();
            if (flameOuter == null) flameOuter = FlameTexture(false, false);
            if (flameCore == null) flameCore = FlameTexture(true, false);
            if (flameOuterBlue == null) flameOuterBlue = FlameTexture(false, true);
            if (flameCoreBlue == null) flameCoreBlue = FlameTexture(true, true);
            if (ashArt == null) ashArt = AshTexture();
            if (charArt == null) charArt = CharTexture();
            midSmall = null;      // relê o papel para o dissolve
        }

        void ResetScroll()
        {
            sHits = 0; sSince = 10f; sGone = -1f; emberDue = candleEmberDue = ashDue = wispDue = 0f;
            shots.Clear(); sparks.Clear(); leaves.Clear(); ClearSheetBurns(); lightUpAge = -1f;
            for (var c = 0; c < Cols; c++) for (var r = 0; r < Rows; r++) { scrollSand.has[c, r] = false; scrollSand.gone[c, r] = -1f; }
            goalLeft[SandGoal] = SandTotal; flyers.RemoveAll(f => f.kind == SandGoal);
        }

        /// Foto do preview: "hits" golpes já assentados (folhas no lugar); se "burnAt" >= 0, mais um golpe parado nessa
        /// fração do tempo do golpe (0,35 = chama azul com a linha de brasa no meio da casa).
        public void DemoScroll(int hits, float burnAt, bool dark)
        {
            DarkLevel = dark;
            Random.InitState(20261215);
            ResetScroll();
            for (var i = 0; i < hits; i++)
            {
                HitScroll();
                sSince = BurnTime;
                foreach (var shot in shots) shot.age = shot.life;
                TickScroll(0f);
            }
            for (var i = 0; i < 60; i++) { clock += 0.05f; TickScroll(0.05f); }
            for (var c = 0; c < Cols; c++) for (var r = 0; r < Rows; r++) scrollSand.born[c, r] -= 5f;
            leaves.Clear();
            if (burnAt < 0f) return;
            HitScroll();
            const float step = 1f / 60f;
            for (var t = 0f; t < burnAt * BurnTime; t += step) { clock += step; TickScroll(step); }
        }

        /// Foto do preview: "hits" golpes assentados e a primeira folha solta quebrando, "after" segundos depois do golpe.
        // ------------------------------------------------------------------ medidas (casas do tabuleiro, y para baixo)

        float ScrollX => ScrollCol + 0.5f;
        float ScrollWidth => (sTop != null ? sTop.texture.width : 656f) / ScrollTilePx * ScrollScale;
        float BottomHeight => (sBot != null ? sBot.texture.height : 518f) / ScrollTilePx * ScrollScale;
        /// Meio da borda queimada assentada (y): na parte de cima da casa da vela.
        float EdgeY => CandleRow + EdgeLift;
        /// Casa do topo do pergaminho depois de "hits" golpes (a coluna encurta por cima).
        int TopRowAt(int hits) => CandleRow - ScrollTiles + hits;
        /// Topo do pedaço de cima e fim da vara (y) com o topo do pergaminho em "top".
        float TopPieceY(float top) => top + 0.05f - CapGap * ScrollScale;
        float RodY(float top) => TopPieceY(top) + RodBottom * ScrollScale;
        /// Borda queimada (y) em "xn" (-1..1 na largura), com o meio do arco em "edge".
        float EdgeAt(float edge, float xn) => edge + (EdgeSides - EdgeMiddle) * ScrollScale * xn * xn;

        float CandleW => CandleFit;
        float CandleH => CandleFit * Tall(sCandle, 721f / 1145f);
        float CandleTop => CandleRow + 1f - 0.04f - CandleH;
        Vector2 Wick => new Vector2(ScrollX + (WickTip.x - 0.5f) * CandleW, CandleTop + WickTip.y * CandleH);

        /// 0 = vela acesa; 1 = apagada (depois que o pergaminho acaba).
        float CandleOut => sGone < 0f ? 0f : Mathf.Clamp01((sGone - 0.5f) / 0.4f);
        float CandleFade => sGone < 0f ? 1f : 1f - Mathf.Clamp01((sGone - 1.1f) / 0.4f);

        /// Tremulação da chama (1 = parada), igual para a chama e para a luz; no golpe ela acelera ("flamePhase").
        float FlameFlicker() => 1f + Flicker * 0.12f * (0.5f * Mathf.Sin(flamePhase * 13.1f) + 0.3f * Mathf.Sin(flamePhase * 7.3f + 1.7f) + 0.2f * Mathf.Sin(flamePhase * 23.7f + 0.4f));

        float BurnU => Mathf.Clamp01(sSince / Mathf.Max(0.05f, BurnTime));
        bool Burning => sHits > 0 && BurnU < 1f;
        bool LastHit => sHits >= ScrollTiles;
        /// Golpes já assentados (o que está queimando ainda não conta).
        int Settled => Burning ? sHits - 1 : sHits;

        /// Pergaminho entrando na chama (0..1): durante o golpe ele desce sem parar e a borda queimada fica parada na ponta
        /// da chama, consumindo o papel que passa por ela.
        bool Feeding => Burning && BurnU > FeedStart && BurnU < FeedEnd;
        float FeedU => !Burning ? 0f : Mathf.Clamp01((BurnU - FeedStart) / (FeedEnd - FeedStart));
        /// Topo do pergaminho quando só sobra a vara e ela chegou na chama.
        float LastTop => EdgeY + 0.03f - (RodBottom - CapGap) * ScrollScale - 0.05f;
        /// Topo do pergaminho agora (y, casas): desce uma casa por golpe; no último, até a vara encostar na chama.
        float ScrollTopNow()
        {
            if (LastHit && !Burning) return LastTop;
            float from = TopRowAt(Settled), to = LastHit ? LastTop : from + 1f;
            return Mathf.Lerp(from, to, FeedU);
        }

        /// Chama azul e rápida do golpe (0..1): acende logo, dura enquanto o pergaminho entra e volta ao laranja no fim.
        float Flare() => Burning ? Mathf.SmoothStep(0f, 1f, BurnU / (FeedStart + 0.04f)) * (1f - Mathf.SmoothStep(0f, 1f, (BurnU - FeedEnd) / (1f - FeedEnd))) : 0f;

        /// Altura da chama (casas): quase não cresce; no golpe estica um pouco até lamber a borda.
        float FlameSize() => (FlameHeight + FlameGrow * sHits) * (1f + 0.25f * Flare());

        /// Para onde as línguas de fogo sobem (y, casas): a borda queimada, logo acima da chama.
        float FireAim() => EdgeY + 0.05f;

        /// A casa (col, row) ainda tem pergaminho, vara ou vela?
        bool ScrollBlocks(int col, int row)
        {
            if (col != ScrollCol) return false;
            if (row == CandleRow) return CandleFade > 0.5f;
            if (sGone >= 0.35f) return false;
            return row >= (LastHit ? TopRowAt(ScrollTiles - 1) : TopRowAt(Settled));
        }

        // ------------------------------------------------------------------ golpes

        void HitScroll()
        {
            if (sHits >= ScrollTiles) return;
            if (Burning) { sSince = BurnTime; TickScroll(0f); }      // golpe no meio de uma queima: a anterior termina
            sHits++; sSince = 0f;
            Sfx(SndFlare, VolFlare); Sfx(SndBurn, VolBurn);
            var edge = new Vector2(ScrollX, EdgeY);
            for (var i = 0; i < 8; i++) SpawnEmber(edge.y, 1.4f, 1f);
            ShootSand(scrollSand, (c, r) => c == ScrollCol, edge, SandsForHit(sHits, ScrollTiles, SandTotal), BurnTime * 0.3f, SandGoal);
        }

        /// Brasa saindo de uma linha horizontal em "y" (casas) na largura do pergaminho; "blue" = do fogo mágico.
        void SpawnEmber(float y, float boost = 1f, float blue = 0f)
        {
            var xn = Random.Range(-0.95f, 0.95f);
            sparks.Add(new Spark
            {
                at = new Vector2(ScrollX + xn * ParchmentHalf * ScrollScale, y + Random.Range(-0.03f, 0.05f)),
                speed = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.3f, 0.5f)) * boost,
                gravity = Random.Range(0.4f, 1.1f), life = Random.Range(0.7f, 1.4f), size = Random.Range(0.04f, 0.07f), phase = Random.Range(0f, 10f),
                blue = blue,
            });
        }

        /// Floco de cinza saindo da frente de queima em "y" (casas): sobe no ar quente, enrolando, e esfria.
        void SpawnAsh(float y)
        {
            var xn = Random.Range(-0.9f, 0.9f);
            sparks.Add(new Spark
            {
                ash = true,
                at = new Vector2(ScrollX + xn * ParchmentHalf * ScrollScale, y + Random.Range(-0.04f, 0.04f)),
                speed = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-1.1f, -0.5f)),
                gravity = Random.Range(-0.1f, 0.25f), life = Random.Range(1.2f, 2f), size = Random.Range(0.04f, 0.08f),
                spin = Random.Range(-300f, 300f), phase = Random.Range(0f, 10f),
            });
        }

        void TickScroll(float dt)
        {
            sSince += dt;
            flamePhase += dt * (1f + FlareSpeed * Flare());
            if (LastHit && !Burning && sGone < 0f)
            {
                // a brasa chegou na vara: a vara some num sopro
                sGone = 0f;
                Sfx(SndRodPoof, VolRodPoof);
                var top = LastTop;
                Puff(ScrollCol, CandleRow, new Color(0.55f, 0.50f, 0.48f, 0.55f));
                for (var i = 0; i < 16; i++) SpawnEmber(RodY(top), 1.8f);
            }
            var flare = Flare();
            // no golpe, línguas de fogo azul sobem da chama até a borda que queima
            if (Burning && BurnU > 0.04f && BurnU < FeedEnd && CandleOut <= 0f)
            {
                wispDue -= dt * 14f;
                while (wispDue <= 0f)
                {
                    wispDue += 1f;
                    var from = Wick.y - FlameSize() * 0.6f; var travel = Mathf.Max(0.05f, from - FireAim());
                    var life = Mathf.Clamp(travel * 0.3f, 0.15f, 0.4f);
                    sparks.Add(new Spark
                    {
                        wisp = true, blue = 1f, at = new Vector2(Wick.x + Random.Range(-0.06f, 0.06f), from),
                        speed = new Vector2(Random.Range(-0.15f, 0.15f), -travel / life), life = life,
                        size = Random.Range(0.14f, 0.22f), phase = Random.Range(0f, 10f), spin = Random.Range(-14f, 14f),
                    });
                }
            }
            // papel entrando na chama: cinzas e faíscas saem da borda (parada)
            var feeding = Feeding && !(LastHit && RodY(ScrollTopNow()) > EdgeY - 0.05f);
            if (feeding)
            {
                ashDue -= dt * AshPerHit / Mathf.Max(0.1f, BurnTime * (FeedEnd - FeedStart));
                while (ashDue <= 0f) { SpawnAsh(EdgeY - 0.08f); SpawnEmber(EdgeY - 0.08f, 1.2f, 0.6f); ashDue += 1f; }
            }
            if (sGone >= 0f)
            {
                var before = CandleOut; sGone += dt;
                if (before <= 0f && CandleOut > 0f) { Puff(ScrollCol, CandleRow, new Color(0.62f, 0.60f, 0.62f, 0.5f)); Sfx(SndCandleOut, VolCandleOut); }      // a vela apaga
            }
            TickShots(scrollSand, dt);
            TickSheetBurns(dt);
            TickLightUp(dt);

            // brasas: caem da borda o tempo todo e sobem da chama da vela (mais no golpe, azuis)
            if (sGone < 0f && !(LastHit && Burning))
            {
                emberDue -= dt * EmberRate * 0.5f;
                while (emberDue <= 0f) { SpawnEmber(EdgeY - 0.06f); emberDue += 1f; }
            }
            if (CandleOut < 1f)
            {
                candleEmberDue -= dt * EmberRate * (0.5f + flare * 2f);
                while (candleEmberDue <= 0f)
                {
                    candleEmberDue += 1f;
                    sparks.Add(new Spark
                    {
                        at = Wick + new Vector2(Random.Range(-0.03f, 0.03f), -FlameSize() * 0.6f),
                        speed = new Vector2(Random.Range(-0.15f, 0.15f), -Random.Range(0.5f, 0.9f)),
                        gravity = -0.15f, life = Random.Range(0.5f, 0.9f), size = Random.Range(0.03f, 0.05f), phase = Random.Range(0f, 10f),
                        blue = flare,
                    });
                }
            }
            for (var i = sparks.Count - 1; i >= 0; i--)
            {
                var spark = sparks[i]; spark.age += dt;
                if (spark.age >= spark.life) { sparks.RemoveAt(i); continue; }
                spark.speed.y += spark.gravity * dt;
                if (spark.ash) spark.speed *= Mathf.Exp(-1.6f * dt);
                spark.at += spark.speed * dt;
                spark.at.x += Mathf.Sin(spark.age * (spark.ash ? 4f : 8f) + spark.phase) * (spark.ash ? 0.6f : 0.12f) * dt;      // cinza enrola no ar quente
            }
        }

        // ------------------------------------------------------------------ folha solta queimando

        /// Tempo da queima de uma folha solta (s) e resolução da textura de cada folha queimando (px de largura).
        static float SheetBurnTime = 0.6f;
        const int SheetBurnW = 64;

        sealed class SheetBurn { public int col, row; public float age, seed; public Vector2 origin; public Texture2D tex; public Color32[] pixels; public float dueAsh; }
        readonly List<SheetBurn> sheetBurns = new List<SheetBurn>();
        [System.NonSerialized] Color[] sheetSmall;
        [System.NonSerialized] int sheetSmallH;

        /// Lê um png do projeto (a textura importada não é legível) e reduz para "w" px de largura, com média; linha 0 =
        /// embaixo, como no png.
        static Color[] ReadPngSmall(string path, int w, out int h)
        {
            h = 0;
            if (!System.IO.File.Exists(path)) return null;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(System.IO.File.ReadAllBytes(path))) { DestroyImmediate(source); return null; }
            int sw = source.width, sh = source.height;
            h = Mathf.Max(8, Mathf.RoundToInt(w * sh / (float)sw));
            var pixels = source.GetPixels();
            DestroyImmediate(source);
            var result = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    int x0 = x * sw / w, x1 = Mathf.Max(x0 + 1, (x + 1) * sw / w), y0 = y * sh / h, y1 = Mathf.Max(y0 + 1, (y + 1) * sh / h);
                    Color sum = default; float alpha = 0f; var count = 0;
                    for (var sy = y0; sy < y1; sy++)
                        for (var sx = x0; sx < x1; sx++)
                        {
                            var c = pixels[sy * sw + sx];
                            sum.r += c.r * c.a; sum.g += c.g * c.a; sum.b += c.b * c.a; alpha += c.a; count++;
                        }
                    result[y * w + x] = alpha > 0f ? new Color(sum.r / alpha, sum.g / alpha, sum.b / alpha, alpha / count) : new Color(0f, 0f, 0f, 0f);
                }
            return result;
        }

        /// A folha solta da casa (col, row) começa a queimar a partir de um ponto aleatório da borda.
        void StartSheetBurn(int col, int row)
        {
            var side = Random.Range(0, 4); var along = Random.Range(0.15f, 0.85f);
            var origin = side == 0 ? new Vector2(along, 0f) : side == 1 ? new Vector2(along, 1f) : side == 2 ? new Vector2(0f, along) : new Vector2(1f, along);
            sheetBurns.Add(new SheetBurn { col = col, row = row, origin = origin, seed = Random.Range(0f, 100f) });
            Sfx(SndSheetBurn, VolSheetBurn);
        }

        /// Retângulo da folha na casa (casas do tabuleiro): mesma conta do desenho da areia.
        Rect SheetRectTiles(int col, int row)
        {
            var aspect = sheetArt != null ? (float)sheetArt.texture.width / Mathf.Max(1, sheetArt.texture.height) : 1f;
            return FitBox(new Vector2(col + 0.5f, row + 0.5f), SheetFit, aspect);
        }

        /// Raio da frente de queima (na folha, 0..1,5) com "k" = fração da queima.
        static float SheetFront(float k) => 0.05f + 1.4f * k;

        void TickSheetBurns(float dt)
        {
            for (var i = sheetBurns.Count - 1; i >= 0; i--)
            {
                var burn = sheetBurns[i]; burn.age += dt;
                var k = burn.age / Mathf.Max(0.1f, SheetBurnTime);
                if (k >= 1f)
                {
                    if (burn.tex != null) DestroyImmediate(burn.tex);      // textura de cada folha: solta no fim
                    Puff(burn.col, burn.row, new Color(0.5f, 0.46f, 0.45f, 0.4f));
                    sheetBurns.RemoveAt(i); continue;
                }
                // cinzas e faíscas saindo da frente de queima
                burn.dueAsh -= dt * 34f;
                var rect = SheetRectTiles(burn.col, burn.row);
                while (burn.dueAsh <= 0f)
                {
                    burn.dueAsh += 1f;
                    var angle = Random.Range(0f, Mathf.PI * 2f);
                    var uv = burn.origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SheetFront(k);
                    if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f) { uv = new Vector2(Random.value, Random.value); }
                    var at = new Vector2(rect.x + uv.x * rect.width, rect.y + uv.y * rect.height);
                    if (Random.value < 0.5f)
                        sparks.Add(new Spark
                        {
                            ash = true, at = at, speed = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-1.1f, -0.4f)),
                            gravity = Random.Range(-0.1f, 0.2f), life = Random.Range(0.8f, 1.4f), size = Random.Range(0.04f, 0.08f),
                            spin = Random.Range(-300f, 300f), phase = Random.Range(0f, 10f),
                        });
                    else
                        sparks.Add(new Spark
                        {
                            at = at, speed = new Vector2(Random.Range(-0.5f, 0.5f), -Random.Range(0.6f, 1.4f)),
                            gravity = Random.Range(0.1f, 0.6f), life = Random.Range(0.4f, 0.8f), size = Random.Range(0.03f, 0.06f), phase = Random.Range(0f, 10f),
                        });
                }
            }
        }

        /// Folhas soltas queimando (por baixo das peças, como a folha inteira): dissolve com ruído a partir da borda,
        /// com papel tostado, borda carbonizada e linha de brasa laranja-dourada.
        void DrawSheetBurns(Rect board, float cell)
        {
            if (sheetBurns.Count == 0) return;
            if (sheetSmall == null) sheetSmall = ReadPngSmall(ScrollArtFolder + "scroll-sheet.png", SheetBurnW, out sheetSmallH);
            if (sheetSmall == null) return;
            const int w = SheetBurnW; var h = sheetSmallH;
            var charColour = new Color(0.10f, 0.05f, 0.03f); var scorchDark = new Color(0.36f, 0.20f, 0.09f);
            Color emberDeep = new Color(0.85f, 0.18f, 0.02f), emberHot = new Color(1f, 0.66f, 0.14f), emberWhite = new Color(1f, 0.95f, 0.70f);
            var aspect = (float)h / w;      // a folha é um pouco mais alta que larga: frente redonda de verdade
            foreach (var burn in sheetBurns)
            {
                if (burn.tex == null)
                {
                    burn.tex = NewArt(w, h); burn.tex.wrapMode = TextureWrapMode.Clamp; burn.tex.filterMode = FilterMode.Bilinear;
                    burn.pixels = new Color32[w * h];
                }
                var k = Mathf.Clamp01(burn.age / Mathf.Max(0.1f, SheetBurnTime));
                var front = SheetFront(k);
                var flicker = flamePhase;
                for (var py = 0; py < h; py++)
                    for (var px = 0; px < w; px++)
                    {
                        var i = py * w + px;
                        var paper = sheetSmall[i];
                        if (paper.a <= 0.01f) { burn.pixels[i] = default; continue; }
                        float u = (px + 0.5f) / w, v = 1f - (py + 0.5f) / h;      // v: 0 em cima
                        var d = Vector2.Distance(new Vector2(u, v * aspect), new Vector2(burn.origin.x, burn.origin.y * aspect));
                        var n = BurnFbm(u * 4.5f + burn.seed, v * 4.5f) - 0.5f;
                        var t = (front - d) / 0.09f + n * 2.4f + 0.06f * Mathf.Sin(flicker * 9f + u * 21f);
                        Color colour; float alpha;
                        if (t >= 0.2f) { burn.pixels[i] = default; continue; }
                        if (t >= -0.06f)
                        {
                            var e = (t + 0.06f) / 0.26f;
                            colour = e < 0.5f ? Color.Lerp(emberDeep, emberHot, e * 2f) : Color.Lerp(emberHot, emberWhite, (e - 0.5f) * 2f);
                            alpha = 1f - Mathf.SmoothStep(0f, 1f, (e - 0.55f) / 0.45f);
                        }
                        else if (t >= -0.32f)
                        {
                            var e = (t + 0.32f) / 0.26f;
                            colour = Color.Lerp(Color.Lerp(scorchDark, charColour, Mathf.Clamp01(e * 2.5f)), emberDeep, Mathf.Pow(e, 3f) * 0.6f);
                            alpha = 1f;
                        }
                        else
                        {
                            var s = Mathf.Clamp01(1f + (t + 0.32f) / 2.2f); s *= s;
                            colour = new Color(paper.r, paper.g, paper.b) * Color.Lerp(Color.white, new Color(0.62f, 0.42f, 0.26f), s);
                            colour = Color.Lerp(colour, scorchDark, s * s * 0.6f);
                            alpha = 1f;
                        }
                        burn.pixels[i] = new Color32((byte)(Mathf.Clamp01(colour.r) * 255f), (byte)(Mathf.Clamp01(colour.g) * 255f), (byte)(Mathf.Clamp01(colour.b) * 255f), (byte)(Mathf.Clamp01(alpha * paper.a) * 255f));
                    }
                burn.tex.SetPixels32(burn.pixels); burn.tex.Apply(false);
                var rect = SheetRectTiles(burn.col, burn.row);
                GUI.DrawTexture(new Rect(board.x + rect.x * cell, board.y + rect.y * cell, rect.width * cell, rect.height * cell), burn.tex, ScaleMode.StretchToFill);
            }
        }

        /// Clarão da folha pegando fogo (por cima das peças): brilho quente e umas chaminhas na frente de queima.
        void DrawSheetFlames(Rect board, float cell)
        {
            foreach (var burn in sheetBurns)
            {
                var k = Mathf.Clamp01(burn.age / Mathf.Max(0.1f, SheetBurnTime));
                var flash = Mathf.Sin(Mathf.Clamp01(k * 1.3f) * Mathf.PI);
                var rect = SheetRectTiles(burn.col, burn.row);
                var centre = new Vector2(board.x + rect.center.x * cell, board.y + rect.center.y * cell);
                DrawGlowDot(centre, cell * 1.6f, new Color(1f, 0.6f, 0.2f, 0.45f * flash));
                for (var j = 0; j < 4; j++)
                {
                    var angle = burn.seed + j * 1.7f;
                    var uv = burn.origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SheetFront(k) * 0.9f;
                    if (uv.x < 0.05f || uv.x > 0.95f || uv.y < 0.05f || uv.y > 0.95f) continue;
                    var at = new Vector2(board.x + (rect.x + uv.x * rect.width) * cell, board.y + (rect.y + uv.y * rect.height) * cell);
                    DrawFlame(at, cell * 0.22f * flash * (0.8f + 0.3f * Mathf.Sin(flamePhase * 11f + j * 2.1f)), Mathf.Sin(flamePhase * 6f + j) * 10f, 0.9f);
                }
            }
        }

        void ClearSheetBurns()
        {
            foreach (var burn in sheetBurns) if (burn.tex != null) DestroyImmediate(burn.tex);
            sheetBurns.Clear();
        }

        // ------------------------------------------------------------------ fim da fase escura

        /// Tempo para o tabuleiro clarear depois que a última vela apaga (s).
        static float LightUpTime = 1.3f;
        float lightUpAge = -1f;

        /// Velas ainda acesas no tabuleiro. Hoje há uma vela por pergaminho e um pergaminho no preview; com mais velas,
        /// some cada uma aqui. O escuro só levanta quando esta conta chega a zero.
        int LitCandles()
        {
            var lit = 0;
            if (CandleOut < 1f) lit++;
            return lit;
        }

        /// O escuro levantando (0..1): uma onda dourada sai da vela e clareia o tabuleiro.
        float LightUp => lightUpAge < 0f ? 0f : Mathf.Clamp01(lightUpAge / Mathf.Max(0.1f, LightUpTime));

        void TickLightUp(float dt)
        {
            if (DarkLevel && lightUpAge < 0f && LitCandles() == 0) { lightUpAge = 0f; Sfx(SndLightChime, VolLightChime); }
            if (lightUpAge < 0f) return;
            lightUpAge += dt;
            if (LightUp >= 1f || !DarkLevel) return;
            // brilhinhos dourados na frente da onda
            var radius = LightWaveRadius(LightUp);
            for (var i = 0; i < 2; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f);
                var at = Wick + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (at.x < 0f || at.y < 0f || at.x > Cols || at.y > Rows) continue;
                sparks.Add(new Spark
                {
                    at = at, speed = new Vector2(Random.Range(-0.2f, 0.2f), -Random.Range(0.2f, 0.6f)),
                    gravity = -0.1f, life = Random.Range(0.5f, 0.9f), size = Random.Range(0.04f, 0.07f), phase = Random.Range(0f, 10f),
                });
            }
        }

        /// Raio da onda que clareia (casas a partir da vela): cobre o tabuleiro todo no fim.
        static float LightWaveRadius(float lift) => Mathf.SmoothStep(0f, 1f, lift) * 12f;

        /// Foto do preview: último golpe e o tabuleiro clareando ("lightAt" = fração da subida do escuro; > 1 = claro).
        public void DemoLightUp(float lightAt)
        {
            DemoScroll(ScrollTiles - 1, -1f, true);
            HitScroll();
            const float step = 1f / 60f;
            for (var t = 0f; t < 12f; t += step)
            {
                if (lightUpAge >= 0f && LightUp >= Mathf.Min(1f, lightAt) && (lightAt <= 1f || lightUpAge >= LightUpTime * lightAt)) break;
                clock += step; TickScroll(step);
            }
        }

        /// Foto do preview: "hits" golpes assentados e a primeira folha solta queimando, "after" segundos depois do golpe.
        public void DemoSheetBurn(int hits, float after)
        {
            DemoScroll(hits, -1f, false);
            var found = false;
            for (var r = 0; r < Rows && !found; r++)
                for (var c = 0; c < Cols && !found; c++)
                    if (scrollSand.has[c, r]) { SandHit(scrollSand, c, r, SandGoal); found = true; }
            const float step = 1f / 60f;
            for (var t = 0f; t < after; t += step)
            {
                clock += step; TickScroll(step);
                foreach (var flyer in flyers) flyer.age = Mathf.Min(flyer.age + step, flyer.life * 0.99f);
            }
        }

        // ------------------------------------------------------------------ texturas

        // Gota de chama (64x128): base redonda e ponta fina; "core" = miolo amarelo-claro, senão a camada laranja.
        static Texture2D FlameTexture(bool core, bool blue)
        {
            const int w = 64, h = 128;
            var texture = NewArt(w, h);
            var pixels = new Color[w * h];
            const float cx = 32f, by = 34f, radius = 28f, tip = 124f;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - cx), py = y + 0.5f, d;
                    if (py <= by) d = Mathf.Sqrt(dx * dx + (py - by) * (py - by)) - radius;
                    else
                    {
                        var k = Mathf.Clamp01((py - by) / (tip - by));
                        d = dx - radius * Mathf.Pow(1f - k, 1.35f) * (1f + 0.15f * Mathf.Sin(k * Mathf.PI));
                    }
                    var alpha = 1f - Mathf.SmoothStep(0f, 1f, (d + 2f) / 3.5f);
                    var inside = Mathf.Clamp01(-d / radius);
                    Color colour;
                    if (blue && core) colour = Color.Lerp(new Color(0.55f, 0.88f, 1f), new Color(0.95f, 1f, 1f), Mathf.Pow(inside, 0.6f));
                    else if (blue) colour = Color.Lerp(new Color(0.10f, 0.32f, 0.95f), new Color(0.30f, 0.78f, 1f), Mathf.Pow(inside, 0.7f));
                    else if (core) colour = Color.Lerp(new Color(1f, 0.82f, 0.30f), new Color(1f, 0.99f, 0.90f), Mathf.Pow(inside, 0.6f));
                    else colour = Color.Lerp(new Color(0.98f, 0.30f, 0.04f), new Color(1f, 0.66f, 0.14f), Mathf.Pow(inside, 0.7f));
                    colour.a = alpha;
                    pixels[y * w + x] = colour;
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        // Floco de cinza: contorno irregular, cinza escuro com a borda um pouco mais clara.
        static Texture2D AshTexture()
        {
            const int n = 32;
            var texture = NewArt(n, n);
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var r = Mathf.Sqrt(u * u + v * v); var angle = Mathf.Atan2(v, u);
                    var edge = 0.68f + 0.18f * Mathf.Sin(angle * 3f + 0.6f) + 0.1f * Mathf.Sin(angle * 7f + 2.1f);
                    var alpha = 1f - Mathf.SmoothStep(0f, 1f, (r - edge + 0.08f) / 0.1f);
                    var colour = Color.Lerp(new Color(0.20f, 0.17f, 0.17f), new Color(0.48f, 0.42f, 0.38f), Mathf.Clamp01((r / edge - 0.55f) / 0.45f));
                    colour.a = alpha * 0.95f;
                    pixels[y * n + x] = colour;
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        // Papel chamuscado logo acima da linha de brasa: marrom escuro embaixo sumindo para cima, macio dos lados.
        static Texture2D CharTexture()
        {
            const int w = 64, h = 64;
            var texture = NewArt(w, h);
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / w * 2f - 1f), v = 1f - (y + 0.5f) / h;      // v: 0 em cima, 1 embaixo
                    var ripple = 0.08f * Mathf.Sin(x * 0.55f) + 0.05f * Mathf.Sin(x * 1.3f + 1f);
                    var down = Mathf.Clamp01((v + ripple - 0.05f) / 0.95f);
                    var alpha = Mathf.Pow(down, 1.6f) * (1f - Mathf.SmoothStep(0f, 1f, (u - 0.86f) / 0.14f));
                    var colour = Color.Lerp(new Color(0.55f, 0.30f, 0.12f), new Color(0.12f, 0.06f, 0.04f), down);
                    colour.a = alpha * 0.95f;
                    pixels[y * w + x] = colour;
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        // ------------------------------------------------------------------ desenho

        static void DrawClipped(Texture texture, Rect rect, Rect clip)
        {
            if (texture == null || clip.width <= 0f || clip.height <= 0f) return;
            GUI.BeginClip(clip);
            GUI.DrawTexture(new Rect(rect.x - clip.x, rect.y - clip.y, rect.width, rect.height), texture, ScaleMode.StretchToFill);
            GUI.EndClip();
        }

        void DrawGlowDot(Vector2 at, float size, Color colour)
        {
            if (dustArt == null || colour.a <= 0.003f) return;
            var before = GUI.color; GUI.color = colour;
            var rect = new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size);
            if (glowClip.width > 0f) DrawClipped(dustArt, rect, glowClip);      // luz não vaza para fora do tabuleiro
            else GUI.DrawTexture(rect, dustArt, ScaleMode.StretchToFill);
            GUI.color = before;
        }

        Rect glowClip;

        // Fase escura (64x64 sobre o tabuleiro): escuro em tudo, menos no círculo da vela e num brilho fraco ao longo
        // do pergaminho (ele é encantado, então continua legível). "lift" (0..1): depois da última vela, o escuro
        // levanta numa onda dourada que sai da vela e clareia o tabuleiro todo.
        void DrawDarkness(Rect board, Vector2 centreTiles, float radiusTiles, float scrollTop, float scrollEdge, float lift)
        {
            const int n = DarkMaskSize;
            if (darkMask == null)
            {
                darkMask = NewArt(n, n); darkMask.wrapMode = TextureWrapMode.Clamp; darkMask.filterMode = FilterMode.Bilinear;
                darkPixels = new Color32[n * n];
            }
            var gold = new Color(1f, 0.80f, 0.42f);
            var wave = LightWaveRadius(lift);
            var fade = 1f - Mathf.SmoothStep(0f, 1f, (lift - 0.75f) / 0.25f);
            for (var py = 0; py < n; py++)
                for (var px = 0; px < n; px++)
                {
                    float x = (px + 0.5f) / n * Cols, y = (1f - (py + 0.5f) / n) * Rows;      // linha 0 da textura = embaixo
                    var d = Vector2.Distance(new Vector2(x, y), centreTiles) / Mathf.Max(0.1f, radiusTiles);
                    var light = 1f - Mathf.SmoothStep(0f, 1f, (d - 0.18f) / 0.82f);
                    if (scrollEdge > scrollTop)
                    {
                        var across = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(x - ScrollX) - 0.25f) / 0.45f);
                        var along = Mathf.SmoothStep(0f, 1f, (y - scrollTop + 0.3f) / 0.5f) * (1f - Mathf.SmoothStep(0f, 1f, (y - scrollEdge) / 0.5f));
                        light = Mathf.Max(light, ScrollGlow * across * along);
                    }
                    var colour = NightColor; var alpha = Darkness * Mathf.Clamp01(1f - light);
                    if (lift > 0f)
                    {
                        var behind = wave - Vector2.Distance(new Vector2(x, y), Wick);      // > 0: a onda já passou
                        alpha *= 1f - Mathf.SmoothStep(-0.3f, 0.9f, behind);
                        var band = Mathf.Exp(-(behind * behind) / 0.3f) * (1f - lift * 0.6f);
                        colour = Color.Lerp(colour, gold, Mathf.Clamp01(band * 1.4f));
                        alpha = Mathf.Max(alpha, 0.28f * band);
                        alpha *= fade;
                    }
                    darkPixels[py * n + px] = new Color32((byte)(colour.r * 255f), (byte)(colour.g * 255f), (byte)(colour.b * 255f), (byte)(255f * Mathf.Clamp01(alpha)));
                }
            darkMask.SetPixels32(darkPixels); darkMask.Apply(false);
            GUI.DrawTexture(board, darkMask, ScaleMode.StretchToFill);
        }

        // ------------------------------------------------------------------ dissolve da queima

        /// Faixa de queima (casas acima e abaixo da borda): o papel que chega na chama é desenhado aqui.
        const float BurnStripAbove = 0.75f, BurnStripBelow = 0.35f;
        /// Resolução da faixa (px de largura); a altura segue a proporção da faixa.
        const int BurnStripW = 112;
        /// Ajustes do dissolve: largura da frente (casas), força do ruído, buracos à frente, papel tostado à frente.
        static float BurnRagged = 1.8f, BurnHoles = 0.6f, BurnScorch = 0.35f;

        [System.NonSerialized] Texture2D burnTex;
        [System.NonSerialized] Color32[] burnPixels;
        [System.NonSerialized] Color[] midSmall;      // pedaço do meio reduzido para a largura da faixa (lido do png)
        [System.NonSerialized] int midSmallH;

        /// Meio da frente de queima (y, casas) em "xn" (-1..1): um pouco mais alta no meio, em cima da chama.
        float BurnFrontAt(float xn) => EdgeY - 0.04f - 0.07f * (1f - xn * xn);

        /// Lê o png do pedaço do meio (a textura importada não é legível) e reduz para a largura da faixa, com média.
        void LoadMidSmall() => midSmall = ReadPngSmall(ScrollArtFolder + "scroll-middle.png", BurnStripW, out midSmallH);

        static float BurnHash(int x, int y)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
            }
        }

        static float BurnNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            var a = Mathf.Lerp(BurnHash(ix, iy), BurnHash(ix + 1, iy), fx);
            var b = Mathf.Lerp(BurnHash(ix, iy + 1), BurnHash(ix + 1, iy + 1), fx);
            return Mathf.Lerp(a, b, fy);
        }

        static float BurnFbm(float x, float y) => 0.5f * BurnNoise(x, y) + 0.3f * BurnNoise(x * 2.03f + 17.1f, y * 2.03f + 3.7f) + 0.2f * BurnNoise(x * 4.1f + 5.3f, y * 4.1f + 29.9f);

        /// Compõe a faixa de queima: papel (que desce com o pergaminho) e, pela distância até a frente somada a um ruído
        /// preso ao papel, as faixas: tostado -> borda carbonizada -> linha de brasa -> transparente. "heat" = força da
        /// brasa (fraca entre golpes), "blue" = fogo mágico.
        bool BurnStrip(float topAt, float heat, float blue)
        {
            if (midSmall == null) LoadMidSmall();
            if (midSmall == null) return false;
            const int w = BurnStripW;
            var span = BurnStripAbove + BurnStripBelow;
            var h = Mathf.Max(8, Mathf.RoundToInt(w * span / ScrollWidth));
            if (burnTex == null || burnTex.width != w || burnTex.height != h)
            {
                if (burnTex != null) DestroyImmediate(burnTex);
                burnTex = NewArt(w, h); burnTex.wrapMode = TextureWrapMode.Clamp; burnTex.filterMode = FilterMode.Bilinear;
                burnPixels = new Color32[w * h];
            }
            var stripTop = EdgeY - BurnStripAbove;
            var rod = RodY(topAt);
            var paperStart = TopPieceY(topAt) + ScrollScale;      // onde começa o primeiro pedaço do meio
            var flick = flamePhase;
            var scorchDark = new Color(0.36f, 0.20f, 0.09f);
            var charColour = new Color(0.10f, 0.05f, 0.03f);
            var emberDeep = Color.Lerp(new Color(0.85f, 0.16f, 0.02f), new Color(0.15f, 0.25f, 0.95f), blue);
            var emberHot = Color.Lerp(new Color(1f, 0.62f, 0.12f), new Color(0.35f, 0.8f, 1f), blue);
            var emberWhite = Color.Lerp(new Color(1f, 0.95f, 0.72f), new Color(0.88f, 0.98f, 1f), blue);
            for (var py = 0; py < h; py++)
            {
                var y = stripTop + (1f - (py + 0.5f) / h) * span;      // linha 0 da textura = embaixo
                var paperY = y - topAt;                                // preso ao papel: desce junto com ele
                var v = Mathf.Repeat((y - paperStart) / ScrollScale, 1f);
                var row = Mathf.Clamp(Mathf.FloorToInt((1f - v) * midSmallH), 0, midSmallH - 1);
                for (var px = 0; px < w; px++)
                {
                    var i = py * w + px;
                    if (y < rod) { burnPixels[i] = default; continue; }
                    var paper = midSmall[row * w + px];
                    if (paper.a <= 0.01f) { burnPixels[i] = default; continue; }
                    var xt = (px + 0.5f) / w;                          // 0..1 na largura da arte
                    var xn = (xt - 0.5f) * ScrollWidth / (ParchmentHalf * ScrollScale);
                    var front = BurnFrontAt(Mathf.Clamp(xn, -1f, 1f));
                    var ahead = front - y;                             // > 0: papel ainda inteiro, acima da frente
                    // ruído preso ao papel (a frente fica irregular e muda enquanto o papel passa) e buracos logo à frente
                    var n = BurnFbm(xt * 5.5f, paperY * 5.5f) - 0.5f;
                    var hole = Mathf.Max(0f, BurnNoise(xt * 13f + 41f, paperY * 13f) - 0.7f) * 3.3f * Mathf.Clamp01(1f - ahead / 0.3f);
                    var t = -ahead / 0.16f + n * BurnRagged + hole * BurnHoles * 4f + 0.05f * Mathf.Sin(flick * 7f + xt * 23f);
                    Color colour; float alpha;
                    if (t >= 0.2f) { burnPixels[i] = default; continue; }      // já virou cinza
                    if (t >= -0.06f)
                    {
                        // linha de brasa: do vermelho escuro (lado do papel) ao amarelo-claro e some
                        var k = (t + 0.06f) / 0.26f;
                        var hot = heat * (0.85f + 0.15f * Mathf.Sin(flick * 13f + xt * 31f + paperY * 9f));
                        colour = k < 0.5f ? Color.Lerp(emberDeep, emberHot, k * 2f) : Color.Lerp(emberHot, emberWhite, (k - 0.5f) * 2f);
                        colour = Color.Lerp(charColour, colour, Mathf.Clamp01(0.3f + hot));      // entre golpes ainda brilha fraco
                        alpha = 1f - Mathf.SmoothStep(0f, 1f, (k - 0.55f) / 0.45f);
                    }
                    else if (t >= -0.32f)
                    {
                        // borda carbonizada, fina; perto da brasa ainda brilha um pouco
                        var k = (t + 0.32f) / 0.26f;
                        colour = Color.Lerp(Color.Lerp(scorchDark, charColour, Mathf.Clamp01(k * 2.5f)), emberDeep, Mathf.Pow(k, 3f) * heat * 0.6f);
                        alpha = 1f;
                    }
                    else
                    {
                        // papel tostando à frente da queima
                        var s = Mathf.Clamp01(1f + (t + 0.32f) / (BurnScorch / 0.16f));
                        s *= s;
                        colour = new Color(paper.r, paper.g, paper.b) * Color.Lerp(Color.white, new Color(0.62f, 0.42f, 0.26f), s);
                        colour = Color.Lerp(colour, scorchDark, s * s * 0.6f);
                        alpha = 1f;
                    }
                    burnPixels[i] = new Color32((byte)(Mathf.Clamp01(colour.r) * 255f), (byte)(Mathf.Clamp01(colour.g) * 255f), (byte)(Mathf.Clamp01(colour.b) * 255f), (byte)(Mathf.Clamp01(alpha * paper.a) * 255f));
                }
            }
            burnTex.SetPixels32(burnPixels); burnTex.Apply(false);
            return true;
        }

        // Chama: gota laranja, miolo claro por dentro; "size" = altura (px). Base em "at". "blue" (0..1) mistura com a
        // chama azul do fogo mágico.
        void DrawFlame(Vector2 at, float size, float sway, float alpha, float blue = 0f)
        {
            if (flameOuter == null || flameOuterBlue == null || size <= 0.5f) return;
            var before = GUI.color; var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(sway, at);
            float w = size * 0.5f, coreSize = size * 0.58f, coreW = coreSize * 0.5f;
            var outer = new Rect(at.x - w * 0.5f, at.y - size * 0.9f, w, size);
            var inner = new Rect(at.x - coreW * 0.5f, at.y - coreSize * 0.86f, coreW, coreSize);
            blue = Mathf.Clamp01(blue);
            if (blue < 1f)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha * (1f - blue));
                GUI.DrawTexture(outer, flameOuter, ScaleMode.StretchToFill);
                GUI.DrawTexture(inner, flameCore, ScaleMode.StretchToFill);
            }
            if (blue > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha * blue);
                GUI.DrawTexture(outer, flameOuterBlue, ScaleMode.StretchToFill);
                GUI.DrawTexture(inner, flameCoreBlue, ScaleMode.StretchToFill);
            }
            GUI.color = before; GUI.matrix = matrix;
        }

        void DrawScroll(Rect area)
        {
            var board = Layout(area, out var cell);
            Vector2 P(float x, float y) => new Vector2(board.x + x * cell, board.y + y * cell);
            DrawFloor(board, cell);
            glowClip = board;
            DrawSand(scrollSand, board, cell);
            DrawSheetBurns(board, cell);
            DrawPieces(board, cell, ScrollBlocks);

            var flare = Flare();
            var width = ScrollWidth * cell; var left = P(ScrollX, 0f).x - width * 0.5f;
            var flicker = FlameFlicker();
            var flame = Wick + new Vector2(0f, 0.02f);
            var flameOn = 1f - CandleOut;
            var flameSize = FlameSize();
            var top = ScrollTopNow();
            var feeding = Feeding && RodY(top) < EdgeY - 0.05f;
            var paperLeft = sGone < 0f && RodY(top) < EdgeY - 0.05f;
            Color Fire(Color warm, float alpha) { var c = Color.Lerp(warm, MagicBlue, flare); c.a = alpha; return c; }

            // halo atrás da vela (azulado no golpe)
            DrawGlowDot(P(flame.x, flame.y - flameSize * 0.4f), cell * (0.9f + flameSize * 2f) * flicker, Fire(new Color(1f, 0.55f, 0.2f), (0.22f + 0.15f * flare) * flameOn));

            // calor da frente de queima: forte enquanto o papel entra na chama, brasa fraca (fumegando) entre os golpes
            var burn = feeding ? Mathf.Clamp01(flare * 1.5f) : 0f;
            var heat = Mathf.Lerp(0.32f + 0.08f * Mathf.Sin(clock * 2.6f) + 0.05f * Mathf.Sin(clock * 7.1f + 1f), 1f, burn);

            // pergaminho com o topo em "topAt": vara e papel repetido (desce junto com a vara) até a faixa de queima; a
            // faixa (papel que chega na chama) é composta pixel a pixel com o dissolve (BurnStrip)
            void DrawScrollAt(float topAt, float alpha)
            {
                if (sMid == null || sTop == null || alpha <= 0f) return;
                var before = GUI.color;
                var rodY = P(0f, RodY(topAt)).y;
                var stripTop = P(0f, EdgeY - BurnStripAbove).y;
                var wide = new Rect(left - cell, 0f, width + cell * 2f, 0f);
                var topRect = new Rect(left, P(0f, TopPieceY(topAt)).y, width, ScrollScale * cell);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                for (var y = topRect.yMax; y < stripTop + 1f; y += ScrollScale * cell)
                    DrawClipped(sMid.texture, new Rect(left, y - 1f, width, ScrollScale * cell + 2f), new Rect(wide.x, rodY, wide.width, stripTop + 1f - rodY));      // 1 px de folga: sem fresta entre os pedaços
                // vara: o papel dela para na faixa de queima
                var capCut = Mathf.Min(topRect.yMax, Mathf.Max(rodY, stripTop + 1f));
                var leave = sGone < 0f ? 0f : Mathf.Clamp01(sGone / 0.35f);
                if (leave < 1f)
                {
                    var matrix = GUI.matrix;
                    var grow = 1f + 0.18f * Mathf.Sin(leave * Mathf.PI * 0.5f);
                    GUIUtility.ScaleAroundPivot(new Vector2(grow, grow), new Vector2(topRect.center.x, (topRect.y + rodY) * 0.5f));
                    GUI.color = new Color(1f, 1f, 1f, alpha * (1f - leave));
                    DrawClipped(sTop.texture, topRect, new Rect(wide.x, topRect.y - cell, wide.width, capCut - topRect.y + cell));
                    GUI.matrix = matrix;
                }
                // faixa de queima: papel chamuscado, borda carbonizada, linha de brasa e buracos (dissolve com ruído)
                if (sGone < 0f && BurnStrip(topAt, heat, flare))
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(new Rect(left, stripTop, width, (BurnStripAbove + BurnStripBelow) * cell), burnTex, ScaleMode.StretchToFill);
                }
                GUI.color = before;
            }

            DrawScrollAt(top, 1f);


            // vela (parada na parte de baixo da última casa)
            if (sCandle != null && CandleFade > 0f)
            {
                var rect = new Rect(P(ScrollX, 0f).x - CandleW * cell * 0.5f, P(0f, CandleTop).y, CandleW * cell, CandleH * cell);
                var before = GUI.color; GUI.color = new Color(1f, 1f, 1f, CandleFade);
                Shade(rect, sCandle);
                GUI.DrawTexture(rect, sCandle.texture, ScaleMode.StretchToFill);
                GUI.color = before;
            }

            // fase escura: véu com um círculo de luz na chama (treme junto e pulsa azulado no golpe) e um brilho fraco
            // ao longo do pergaminho
            if (DarkLevel && LightUp < 1f)
            {
                var centreTiles = new Vector2(flame.x, flame.y - flameSize * 0.45f);
                var centre = P(centreTiles.x, centreTiles.y);
                var pulse = 1f + 0.25f * flare * (0.5f + 0.5f * Mathf.Sin(flamePhase * 9f));
                var radiusTiles = LightRadius * (1f + LightGrow * sHits) * pulse * (1f + 0.06f * (flicker - 1f) / 0.12f) * Mathf.Lerp(0.35f, 1f, flameOn);
                var radius = radiusTiles * cell;
                DrawDarkness(board, centreTiles, radiusTiles, sGone < 0f ? top : 0f, sGone < 0f ? EdgeY : 0f, LightUp);
                DrawGlowDot(centre, radius * 1.5f, Fire(new Color(1f, 0.62f, 0.25f), Warmth * 0.32f * flameOn * flicker));
                DrawGlowDot(centre, radius * 0.7f, Fire(new Color(1f, 0.75f, 0.4f), Warmth * (0.22f + 0.15f * flare) * flameOn * flicker));
            }

            // luz da frente de queima (o desenho da frente está no dissolve): halo suave e, enquanto o papel entra na
            // chama, algumas chaminhas
            if (paperLeft)
            {
                for (var i = 0; i <= 4; i++)
                {
                    var xn = i / 2f - 1f;
                    var at = P(ScrollX + xn * ParchmentHalf * ScrollScale * 0.8f, BurnFrontAt(xn));
                    var glow = 0.75f + 0.25f * Mathf.Sin(clock * 5f + i * 1.7f);
                    DrawGlowDot(at, cell * Mathf.Lerp(0.3f, 0.42f, burn), Fire(new Color(1f, 0.5f, 0.15f), heat * glow * 0.4f));
                    if (burn > 0f && i % 2 == 1)
                    {
                        var lick = 0.12f * (0.8f + 0.3f * Mathf.Sin(flamePhase * 11f + i * 2.3f)) * cell;
                        DrawFlame(at + new Vector2(0f, cell * 0.03f), lick, Mathf.Sin(flamePhase * 5f + i) * 9f, 0.8f * burn, flare);
                    }
                }
            }

            // chama da vela (efeito; a arte não tem fogo): no golpe fica azul e mais rápida
            if (flameOn > 0f)
            {
                var at = P(flame.x, flame.y);
                var size = flameSize * cell * flicker * flameOn;
                DrawGlowDot(at + new Vector2(0f, -size * 0.45f), size * 2.4f, Fire(new Color(1f, 0.72f, 0.3f), (0.5f + 0.2f * flare) * flameOn));
                DrawFlame(at, size, Mathf.Sin(flamePhase * 2.3f) * 4f * Flicker + (flicker - 1f) * 25f, 1f, flare);
                DrawGlowDot(at + new Vector2(0f, -size * 0.3f), size * 0.7f, new Color(1f, 0.97f, 0.9f, 0.5f * flameOn));
            }

            DrawSheetFlames(board, cell);

            // línguas de fogo, brasas e cinzas
            foreach (var spark in sparks)
            {
                var k = spark.age / spark.life;
                var at = P(spark.at.x, spark.at.y);
                var size = spark.size * cell;
                if (spark.wisp)
                {
                    var grow = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                    DrawFlame(at, size * (0.5f + 0.5f * grow), spark.spin, 0.85f * grow, spark.blue);
                }
                else if (spark.ash)
                {
                    if (ashArt == null) continue;
                    if (k < 0.35f) DrawGlowDot(at, size * 1.8f, new Color(1f, 0.45f, 0.1f, (1f - k / 0.35f) * 0.75f));      // cinza ainda em brasa
                    var before = GUI.color; var matrix = GUI.matrix;
                    GUIUtility.RotateAroundPivot(spark.spin * spark.age, at);
                    GUI.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, (k - 0.5f) / 0.5f));
                    var tall = size * (0.35f + 0.65f * Mathf.Abs(Mathf.Cos(spark.age * 6f + spark.phase)));      // vira no ar
                    GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - tall * 0.5f, size, tall), ashArt, ScaleMode.StretchToFill);
                    GUI.color = before; GUI.matrix = matrix;
                }
                else
                {
                    var twinkle = 0.7f + 0.3f * Mathf.Sin(spark.age * 20f + spark.phase);
                    var alpha = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * twinkle;
                    var glow = Color.Lerp(new Color(1f, 0.5f, 0.1f), MagicBlue, spark.blue);
                    var body = Color.Lerp(EmberColor, MagicPale, spark.blue);
                    DrawGlowDot(at, size * 3f, new Color(glow.r, glow.g, glow.b, alpha * 0.4f));
                    DrawGlowDot(at, size, new Color(body.r, body.g, body.b, alpha));
                    DrawGlowDot(at, size * 0.5f, new Color(1f, 0.97f, 0.9f, alpha));
                }
            }

            glowClip = default;
            DrawShots(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(SandGoal, cell); DrawFlyers(SandGoal, board, cell);

            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            if (e.type != EventType.MouseDown || e.button != 0 || over.x < 0 || over.y < 0 || over.x >= Cols || over.y >= Rows) return;
            if (ScrollBlocks(over.x, over.y) && sGone < 0f) { HitScroll(); e.Use(); Repaint(); }
            else if (scrollSand.has[over.x, over.y]) { SandHit(scrollSand, over.x, over.y, SandGoal); e.Use(); Repaint(); }
        }

        // ------------------------------------------------------------------ painel

        void ScrollPanel()
        {
            EditorGUILayout.LabelField("Pergaminho e vela (Column)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Pendurado na vara no topo, com a borda queimada dividindo a última casa com a vela (sem vão entre eles). Cada golpe (match ao lado ou power-up) deixa a chama mais rápida e azul: o pergaminho inteiro desce uma casa entrando na chama, queimando sem parar na borda (papel chamuscado, brasa, cinzas), a casa do topo fica livre e a chama volta ao laranja. Cada golpe solta uma folha de pergaminho em casa livre aleatória (fica por baixo das peças e, com um golpe normal, queima e conta no objetivo). O objetivo são as folhas. Na fase escura, quando todas as velas apagam, o escuro levanta numa onda dourada e o tabuleiro fica claro (Recomeçar volta o escuro). No fim sobra só a vara, que some num sopro, e a vela apaga.\nClique no pergaminho ou na vela: golpe. Clique numa folha: golpe normal (quebra).", MessageType.None);
            EditorGUILayout.LabelField("Golpes", sHits + " de " + ScrollTiles);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Golpe")) HitScroll();
                if (GUILayout.Button("Recomeçar")) ResetScroll();
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Fase escura", EditorStyles.boldLabel);
            DarkLevel = EditorGUILayout.Toggle("Fase escura", DarkLevel);
            using (new EditorGUI.DisabledScope(!DarkLevel))
            {
                Darkness = EditorGUILayout.Slider("Escuridão", Darkness, 0f, 0.95f);
                LightRadius = EditorGUILayout.Slider("Raio da luz (casas)", LightRadius, 0.8f, 6f);
                Warmth = EditorGUILayout.Slider("Calor da luz", Warmth, 0f, 1f);
                ScrollGlow = EditorGUILayout.Slider("Brilho do pergaminho", ScrollGlow, 0f, 1f);
                LightUpTime = EditorGUILayout.Slider("Clarear no fim (s)", LightUpTime, 0.3f, 3f);
            }
            LightGrow = EditorGUILayout.Slider("Luz cresce por golpe", LightGrow, 0f, 0.4f);
            Flicker = EditorGUILayout.Slider("Tremulação da chama", Flicker, 0f, 2f);
            FlameHeight = EditorGUILayout.Slider("Chama (casas)", FlameHeight, 0.1f, 0.6f);
            FlareSpeed = EditorGUILayout.Slider("Chama acelera no golpe", FlareSpeed, 0f, 5f);
            FlameGrow = EditorGUILayout.Slider("Chama cresce por golpe (casas)", FlameGrow, 0f, 0.05f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Regra", EditorStyles.boldLabel);
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                ScrollTiles = EditorGUILayout.IntSlider("Golpes (casas acima da vela)", ScrollTiles, 2, Rows - 1);
                SandTotal = EditorGUILayout.IntSlider("Pergaminhos soltos (= objetivo)", SandTotal, 1, 30);
                SheetFit = EditorGUILayout.Slider("Pergaminho solto (tamanho na casa)", SheetFit, 0.6f, 1f);
                SheetBurnTime = EditorGUILayout.Slider("Pergaminho solto queimando (s)", SheetBurnTime, 0.3f, 1.5f);
                if (check.changed) ResetScroll();
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tamanho e queima", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Escala sempre proporcional. Na escala 0,71 a vara com as pontas ocupa 0,96 da casa (o papel, 0,69).", MessageType.None);
            ScrollScale = EditorGUILayout.Slider("Escala do pergaminho", ScrollScale, 0.4f, 0.74f);
            EdgeLift = EditorGUILayout.Slider("Borda na casa da vela (casas)", EdgeLift, 0f, 0.5f);
            CandleFit = EditorGUILayout.Slider("Vela (largura, casas)", CandleFit, 0.4f, 1f);
            BurnTime = EditorGUILayout.Slider("Tempo de cada golpe (s)", BurnTime, 0.3f, 3f);
            EmberRate = EditorGUILayout.Slider("Brasas por segundo", EmberRate, 0f, 30f);
            AshPerHit = EditorGUILayout.IntSlider("Cinzas por golpe", AshPerHit, 0, 30);
            BurnRagged = EditorGUILayout.Slider("Queima: frente irregular", BurnRagged, 0f, 4f);
            BurnHoles = EditorGUILayout.Slider("Queima: buracos à frente", BurnHoles, 0f, 1.5f);
            BurnScorch = EditorGUILayout.Slider("Queima: papel tostado (casas)", BurnScorch, 0.05f, 0.7f);
            EditorGUILayout.Space();
            SandSliders();
            EditorGUILayout.Space();
            ScrollSoundSliders();
            EditorGUILayout.Space();
            if (sTop == null || sMid == null || sBot == null || sCandle == null || sheetArt == null)
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + ScrollArtFolder + " ou " + SandArtPath + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            EditorGUILayout.HelpBox("Só no preview: o pergaminho, a vela e a folha solta ainda não existem no jogo (sem tipo de bloco, prefab nem fase de teste). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }
    }
}
