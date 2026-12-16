// Royal Magic/Blockers, aba Layered > Sarcófago: sarcófago de arenito 2x3 (duas colunas, três linhas), seis golpes. Por enquanto só existe
// neste preview: ainda não há tipo de bloco, prefab nem fase com ele.
//
// Cada golpe (match ao lado ou power-up; em qualquer uma das seis casas; aqui: clique) tira uma camada, com um pulinho
// (achata e volta, base parada):
//   golpe 1: quebra a corrente de cima;  golpe 2: a de baixo;  golpe 3: a do meio
//            (o cadeado pula e cai, os elos se espalham, faíscas roxas e um clarão de metal);
//   golpe 4: a tampa sobe e voa para longe com poeira, mostrando o gato múmia deitado na base;
//   golpe 5: o gato múmia sobe flutuando com um sopro mágico (brilhinhos roxos e dourados) e some;
//   golpe 6: a base se desfaz em pedaços de arenito e poeira, e as seis casas ficam livres.
// O objetivo é o sarcófago (1 por sarcófago, ícone = o sarcófago fechado): conta no 6º golpe.
//
// Artes em Art/Obstacles/Layered/Sarcophagus, copiadas da pasta "Sarcofago" do usuário: sarcophagus-lid (sarcofago full),
// sarcophagus-base (base do sarcofago), sarcophagus-mummy (mumia, recortada e reduzida), sarcophagus-chain (as três
// correntes do usuário são o mesmo arquivo: uma arte só, usada três vezes, reta, cada uma na largura da silhueta inteira do
// sarcófago na sua altura) e sarcophagus-padlock (o cadeado recortado da corrente, para pular quando ela quebra). Escala
// sempre igual nos dois eixos.
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int SarcGoal = 14;
        const string SarcArtFolder = "Assets/RoyalAves/Art/Obstacles/Layered/Sarcophagus/";
        static readonly Vector2Int SarcCell = new Vector2Int(3, 2);      // casa de cima à esquerda; ocupa 2 colunas x 3 linhas
        const int SarcCols = 2, SarcRows = 3;
        static bool InSarc(int c, int r) => c >= SarcCell.x && c < SarcCell.x + SarcCols && r >= SarcCell.y && r < SarcCell.y + SarcRows;
        const int SarcHits = 6;
        // correntes, de cima para baixo: altura na arte (0 = topo, 1 = pé) e em que golpe quebra; retas, o cadeado no centro
        static readonly float[] ChainY = { 0.32f, 0.56f, 0.8f };
        static readonly int[] ChainBreakHit = { 1, 3, 2 };
        /// Largura da silhueta inteira do sarcófago (tampa e base juntas, com a moldura de pedra), em fração da largura da
        /// tampa, a cada 5% da altura de 15% a 85% (medida no alfa de sarcophagus-lid.png e sarcophagus-base.png).
        static readonly float[] SarcWidths = { 0.821f, 0.910f, 0.972f, 1.000f, 1.000f, 0.972f, 0.929f, 0.892f, 0.854f, 0.816f, 0.778f, 0.741f, 0.698f, 0.660f, 0.627f };
        static float SilhouetteAt(float y)
        {
            var i = Mathf.Clamp((y - 0.15f) / 0.05f, 0f, SarcWidths.Length - 1.001f);
            var lo = (int)i;
            return Mathf.Lerp(SarcWidths[lo], SarcWidths[lo + 1], i - lo);
        }
        /// Largura da corrente "k" (px): a da silhueta inteira do sarcófago na altura das pontas da corrente (a arte faz um U,
        /// as pontas ficam mais altas que o centro), vezes SarcChainW e o ajuste de cada corrente (ChainBoost).
        float ChainWidth(int k, float w, float h)
        {
            var aspect = sarcChain != null ? (float)sarcChain.texture.height / sarcChain.texture.width : 0.39f;
            var cw = w * SilhouetteAt(ChainY[k]);
            for (var i = 0; i < 3; i++) cw = w * SilhouetteAt(ChainY[k] - cw * aspect * ChainEndRise / h);
            return cw * SarcChainW * ChainBoost[k];
        }
        /// Altura das pontas da corrente acima do centro dela (fração da altura da arte da corrente).
        static float ChainEndRise = 0.3f;
        /// Ajuste fino de cada corrente (cima, meio, baixo), conferido na foto contra a borda de fora do sarcófago.
        static readonly float[] ChainBoost = { 1f, 1.05f, 1.2f };
        /// Ajuste em pixels do usuário (sarcófago com ~182 px de largura), em fração da largura do sarcófago: quanto cada
        /// corrente cresce no total (cima +4 px, meio +8 px, baixo -5 px) e quanto anda para o lado (baixo: 0,5 px à esquerda).
        static readonly float[] ChainExtra = { 4f / 182f, 8f / 182f, -5f / 182f }, ChainShift = { 0f, 0f, -0.5f / 182f };

        /// Centro (em casas) da corrente "k" de um sarcófago centrado em "centre".
        Vector2 ChainCentre(Vector2 centre, int k) => new Vector2(centre.x, centre.y - SarcHeight * 0.5f + SarcHeight * ChainY[k]);

        // ---- ajustes (valem até a próxima recompilação)
        /// Altura do sarcófago (fração das 3 linhas; a largura sai da proporção da arte), largura da corrente (x silhueta),
        /// pulinho do golpe (s), corrente se partindo (s), tampa voando (s), gato subindo (s), base se desfazendo (s).
        static float SarcFill = 0.95f, SarcChainW = 1.04f, SarcPop = 0.28f, SarcChainBreak = 0.35f, SarcLidTime = 0.8f, SarcCatTime = 1.1f, SarcCrumble = 0.35f;
        /// Elos e faíscas por corrente, pedaços de arenito na quebra final.
        static int SarcLinks = 8, SarcSparks = 12, SarcChunks = 36;

        static readonly Color ChainPurple = new Color(0.72f, 0.38f, 0.95f), Sandstone = new Color(0.93f, 0.62f, 0.32f), SandstoneDark = new Color(0.72f, 0.42f, 0.20f);

        Sprite sarcLid, sarcBase, sarcMummy, sarcChain, sarcPadlock;
        [System.NonSerialized] Texture2D linkArt;
        int sarcHits; readonly float[] sHitAt = new float[SarcHits];
        float sFlashAt = -10f; Vector2 sFlashPos;
        bool sarcShowStates;      // foto: estados depois dos golpes 0, 3, 4 e 5 lado a lado

        void LoadSarcophagusArt()
        {
            sarcLid = LoadSpriteAt(SarcArtFolder + "sarcophagus-lid.png");
            sarcBase = LoadSpriteAt(SarcArtFolder + "sarcophagus-base.png");
            sarcMummy = LoadSpriteAt(SarcArtFolder + "sarcophagus-mummy.png");
            sarcChain = LoadSpriteAt(SarcArtFolder + "sarcophagus-chain.png");
            sarcPadlock = LoadSpriteAt(SarcArtFolder + "sarcophagus-padlock.png");
        }

        void ResetSarcophagus()
        {
            sarcHits = 0; sFlashAt = -10f; sarcShowStates = false;
            for (var i = 0; i < SarcHits; i++) sHitAt[i] = -100f;
            goalLeft[SarcGoal] = 1; flyers.RemoveAll(f => f.kind == SarcGoal);
        }

        bool SarcGone => sarcHits >= SarcHits && clock - sHitAt[SarcHits - 1] >= SarcCrumble;
        Vector2 SarcCentre => new Vector2(SarcCell.x + SarcCols * 0.5f, SarcCell.y + SarcRows * 0.5f);
        float SarcHeight => SarcFill * SarcRows;      // em casas
        float SarcWidth => SarcHeight * (sarcLid != null ? (float)sarcLid.texture.width / sarcLid.texture.height : 0.69f);      // em casas


        void SarcHit()
        {
            if (sarcHits >= SarcHits) return;
            sHitAt[sarcHits] = clock; sarcHits++;
            var centre = SarcCentre;
            switch (sarcHits)
            {
                case 1: case 2: case 3:
                    var k = System.Array.IndexOf(ChainBreakHit, sarcHits);
                    BreakChain(ChainCentre(centre, k));
                    Sfx(SndChain, VolChain);
                    break;
                case 4:
                    // a tampa solta: poeira de arenito em volta e umas lasquinhas
                    sFlashAt = clock; sFlashPos = centre + new Vector2(0f, -SarcHeight * 0.3f);
                    Sfx(SndLid, VolLid);
                    for (var i = 0; i < 10; i++)
                        leaves.Add(new Leaf
                        {
                            art = dustArt, gravity = -0.4f, aspect = 1f, grow = 0.8f,
                            at = centre + new Vector2(Random.Range(-0.5f, 0.5f) * SarcWidth, Random.Range(-SarcHeight * 0.5f, SarcHeight * 0.5f)),
                            speed = new Vector2(Random.Range(-1f, 1f), Random.Range(-0.6f, 0.2f)),
                            life = Random.Range(0.5f, 0.9f), size = Random.Range(0.3f, 0.5f), age = -Random.Range(0f, 0.1f),
                            color = new Color(SandDust.r, SandDust.g, SandDust.b, 0.55f),
                        });
                    SandstoneChips(centre, 6, 0.8f, 0.6f);
                    break;
                case 5:
                    // sopro mágico: nuvem lilás e brilhinhos subindo junto com o gato
                    Sfx(SndCat, VolCat);
                    for (var i = 0; i < 6; i++)
                        leaves.Add(new Leaf
                        {
                            art = dustArt, gravity = -0.6f, aspect = 1f, grow = 0.9f,
                            at = centre + Random.insideUnitCircle * 0.35f, speed = Random.insideUnitCircle * 0.7f + new Vector2(0f, -0.4f),
                            life = Random.Range(0.5f, 0.8f), size = Random.Range(0.35f, 0.55f),
                            color = new Color(0.85f, 0.7f, 1f, 0.45f),
                        });
                    break;
                case 6:
                    Sfx(SndCrumble, VolCrumble);
                    SandstoneChips(centre, SarcChunks, 1.3f, SarcHeight * 0.45f);
                    for (var i = 0; i < 10; i++)
                        leaves.Add(new Leaf
                        {
                            art = dustArt, gravity = -0.3f, aspect = 1f, grow = 0.9f,
                            at = centre + new Vector2(Random.Range(-0.45f, 0.45f) * SarcWidth, Random.Range(-SarcHeight * 0.45f, SarcHeight * 0.45f)),
                            speed = Random.insideUnitCircle * 1.1f, life = Random.Range(0.5f, 0.9f), size = Random.Range(0.35f, 0.6f), age = -Random.Range(0f, 0.08f),
                            color = new Color(SandDust.r, SandDust.g, SandDust.b, 0.6f),
                        });
                    for (var c = 0; c < SarcCols; c++)
                        for (var r = 0; r < SarcRows; r++) Puff(SarcCell.x + c, SarcCell.y + r, new Color(SandLight.r, SandLight.g, SandLight.b, 0.5f));
                    Launch(SarcGoal, centre, 0.12f);
                    break;
            }
        }

        /// Corrente quebrando: o cadeado pula e cai girando, elos voam, faíscas roxas e um clarão de metal.
        void BreakChain(Vector2 at)
        {
            sFlashAt = clock; sFlashPos = at;
            if (sarcPadlock != null)
                leaves.Add(new Leaf
                {
                    art = sarcPadlock.texture, gravity = 9f, aspect = (float)sarcPadlock.texture.height / sarcPadlock.texture.width,
                    at = at + new Vector2(0f, 0.08f), speed = new Vector2(Random.Range(-1.2f, 1.2f), -3.2f),
                    life = 0.9f, size = 0.3f * SarcWidth, turn = Random.value < 0.5f ? 420f : -420f, color = Color.white,
                });
            if (linkArt == null) linkArt = LinkTexture();
            for (var i = 0; i < SarcLinks; i++)
            {
                var side = i % 2 == 0 ? -1f : 1f;
                leaves.Add(new Leaf
                {
                    art = linkArt, gravity = 8f, aspect = 0.7f,
                    at = at + new Vector2(side * Random.Range(0.1f, 0.5f) * SarcWidth, Random.Range(-0.08f, 0.08f)),
                    speed = new Vector2(side * Random.Range(1.2f, 3f), -Random.Range(1.2f, 3f)),
                    life = Random.Range(0.5f, 0.8f), size = Random.Range(0.11f, 0.16f), turn = Random.Range(-700f, 700f), age = -Random.Range(0f, 0.03f),
                    color = Color.white,
                });
            }
            for (var i = 0; i < SarcSparks; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f);
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = 2f, aspect = 1f,
                    at = at + Random.insideUnitCircle * 0.1f, speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(2f, 4f),
                    life = Random.Range(0.25f, 0.45f), size = Random.Range(0.06f, 0.12f),
                    color = Color.Lerp(ChainPurple, Color.white, Random.Range(0.2f, 0.6f)),
                });
            }
        }

        void SandstoneChips(Vector2 centre, int count, float force, float spreadY)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f);
                leaves.Add(new Leaf
                {
                    art = chipArt, gravity = 9f, aspect = Random.Range(0.6f, 1f),
                    at = centre + new Vector2(Random.Range(-0.4f, 0.4f) * SarcWidth, Random.Range(-spreadY, spreadY)),
                    speed = new Vector2(Mathf.Cos(angle), -(Mathf.Abs(Mathf.Sin(angle)) * 0.9f + 0.4f)) * Random.Range(1.4f, 3.2f) * force,
                    life = Random.Range(0.45f, 0.8f), size = Random.Range(0.1f, 0.22f), turn = Random.Range(-500f, 500f), age = -Random.Range(0f, 0.05f),
                    color = Color.Lerp(SandstoneDark, Sandstone, Random.value),
                });
            }
        }

        /// Elo solto da corrente: anel roxo com brilho em cima (desenhado aqui, sem arte).
        static Texture2D LinkTexture()
        {
            const int w = 40, h = 28;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f - w * 0.5f) / (w * 0.5f), ny = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    var outer = Mathf.Sqrt(nx * nx + ny * ny);
                    var inner = Mathf.Sqrt(nx * nx / 0.36f + ny * ny / 0.2f);
                    var a = Mathf.Clamp01((1f - outer) * 12f) * Mathf.Clamp01((inner - 1f) * 6f);
                    var light = Mathf.Clamp01(0.55f + 0.45f * ny);      // y de baixo para cima: em cima mais claro
                    var c = Color.Lerp(new Color(0.25f, 0.08f, 0.38f), new Color(0.82f, 0.55f, 1f), light);
                    c.a = a; pixels[y * w + x] = c;
                }
            tex.SetPixels(pixels); tex.Apply();
            return tex;
        }

        void SarcophagusPanel()
        {
            EditorGUILayout.LabelField("Sarcófago (Layered)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("2x3 (duas colunas, três linhas), 6 golpes (match ao lado ou power-up que encoste em qualquer uma das seis casas): 1) quebra a corrente de cima, 2) a de baixo, 3) a do meio, 4) a tampa voa e mostra o gato múmia, 5) o gato sobe e some, 6) a base se desfaz e as seis casas ficam livres.\nObjetivo: o sarcófago (1 por sarcófago, ícone = o sarcófago fechado), conta no 6º golpe.\nClique no sarcófago: golpe.", MessageType.None);
            EditorGUILayout.LabelField("Golpes", sarcHits + " de " + SarcHits);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Golpe")) SarcHit();
                if (GUILayout.Button("Recomeçar")) ResetSarcophagus();
            }
            EditorGUILayout.Space();
            SarcFill = EditorGUILayout.Slider("Altura (x 3 linhas)", SarcFill, 0.75f, 1f);
            SarcChainW = EditorGUILayout.Slider("Corrente (x silhueta)", SarcChainW, 0.85f, 1.3f);
            SarcChainBreak = EditorGUILayout.Slider("Corrente se partindo (s)", SarcChainBreak, 0.1f, 1f);
            SarcLinks = EditorGUILayout.IntSlider("Elos por corrente", SarcLinks, 0, 20);
            SarcPop = EditorGUILayout.Slider("Pulinho do golpe (s)", SarcPop, 0.1f, 0.6f);
            SarcLidTime = EditorGUILayout.Slider("Tampa voando (s)", SarcLidTime, 0.3f, 1.5f);
            SarcCatTime = EditorGUILayout.Slider("Gato subindo (s)", SarcCatTime, 0.4f, 2f);
            SarcCrumble = EditorGUILayout.Slider("Base se desfazendo (s)", SarcCrumble, 0.1f, 1f);
            SarcSparks = EditorGUILayout.IntSlider("Faíscas por corrente", SarcSparks, 0, 30);
            SarcChunks = EditorGUILayout.IntSlider("Pedaços na quebra final", SarcChunks, 0, 80);
            EditorGUILayout.Space();
            SarcophagusSoundSliders();
            if (sarcLid == null || sarcBase == null || sarcMummy == null || sarcChain == null)
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + SarcArtFolder + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            EditorGUILayout.HelpBox("Só no preview: o sarcófago ainda não existe no jogo (sem tipo de bloco, prefab nem fase de teste). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        void DrawSarcophagus(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            DrawPieces(board, cell, (c, r) => sarcShowStates ? r >= SarcCell.y && r < SarcCell.y + SarcRows : InSarc(c, r) && !SarcGone);

            if (sarcShowStates)
            {
                // depois dos golpes 0, 3, 4 e 5, parados
                int[] states = { 0, 3, 4, 5 };
                var past = new float[SarcHits];
                for (var i = 0; i < SarcHits; i++) past[i] = -100f;
                for (var i = 0; i < states.Length; i++)
                    DrawSarcState(board, cell, new Vector2(Cols * (i + 0.5f) / states.Length, SarcCell.y + SarcRows * 0.5f), states[i], past);
            }
            else if (!SarcGone) DrawSarcState(board, cell, SarcCentre, sarcHits, sHitAt);

            // clarão de metal (corrente) ou de poeira (tampa) no ponto do golpe
            var flash = (clock - sFlashAt) / 0.2f;
            if (flash >= 0f && flash < 1f)
            {
                var at = board.position + sFlashPos * cell;
                DrawGlowDot(at, cell * (0.6f + 0.6f * flash), new Color(0.9f, 0.75f, 1f, 0.85f * (1f - flash)));
                DrawGlowDot(at, cell * 0.2f, new Color(1f, 1f, 1f, 1f - flash));
            }

            DrawLeaves(board, cell);
            DrawGoal(SarcGoal, cell);
            DrawFlyers(SarcGoal, board, cell);

            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            if (e.type != EventType.MouseDown || e.button != 0 || sarcShowStates) return;
            if (InSarc(over.x, over.y) && sarcHits < SarcHits) { SarcHit(); e.Use(); Repaint(); }
        }

        /// Desenha o sarcófago centrado em "centreTiles" depois de "hits" golpes; "at" = instante de cada golpe (clock).
        void DrawSarcState(Rect board, float cell, Vector2 centreTiles, int hits, float[] at)
        {
            float Ago(int hit) => clock - at[hit - 1];      // segundos desde o golpe "hit" (1..6)
            var centre = board.position + centreTiles * cell;
            float w = SarcWidth * cell, h = SarcHeight * cell;
            var bottom = centre.y + h * 0.5f;

            // pulinho do último golpe: achata e volta, com o pé parado
            var matrix = GUI.matrix;
            if (hits > 0)
            {
                var u = Ago(hits) / Mathf.Max(0.05f, SarcPop);
                var pop = u >= 0f && u < 1f ? Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 1.5f) : 0f;
                if (hits == SarcHits) pop = Mathf.Clamp01(Ago(hits) / Mathf.Max(0.05f, SarcCrumble)) * 0.6f;      // a base se abre antes de sumir
                if (pop > 0f) GUIUtility.ScaleAroundPivot(new Vector2(1f + 0.08f * pop, 1f - 0.08f * pop), new Vector2(centre.x, bottom));
            }
            var before = GUI.color;

            // base (fica até o 6º golpe, então treme, abre e some)
            if (sarcBase != null)
            {
                var alpha = hits < SarcHits ? 1f : 1f - Mathf.Clamp01(Ago(SarcHits) / Mathf.Max(0.05f, SarcCrumble));
                if (alpha > 0f)
                {
                    var bw = h * sarcBase.texture.width / sarcBase.texture.height;
                    var shake = hits == SarcHits ? Mathf.Sin(clock * 90f) * cell * 0.03f : 0f;
                    var rect = new Rect(centre.x - bw * 0.5f + shake, bottom - h, bw, h);
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    Shade(rect, sarcBase);
                    GUI.DrawTexture(rect, sarcBase.texture, ScaleMode.StretchToFill);
                }
            }

            // gato múmia deitado na base (aparece com a tampa aberta; no 5º golpe sobe flutuando e some)
            if (sarcMummy != null && hits >= 4)
            {
                float rise = 0f, grow = 1f, alpha = 1f;
                if (hits >= 5)
                {
                    var u = Mathf.Clamp01(Ago(5) / Mathf.Max(0.1f, SarcCatTime));
                    var e = 1f - (1f - u) * (1f - u);
                    rise = e * 1.1f; grow = 1f + 0.15f * u; alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u));
                    if (u < 1f) DrawGlowDot(centre - new Vector2(0f, rise * cell), cell * 1.4f, new Color(0.8f, 0.55f, 1f, 0.45f * alpha));
                    if (u < 1f && !sarcShowStates && Random.value < 0.5f)
                        leaves.Add(new Leaf
                        {
                            art = dustArt, gravity = -1f, aspect = 1f,
                            at = centreTiles - new Vector2(0f, rise) + Random.insideUnitCircle * 0.4f, speed = new Vector2(0f, -0.5f),
                            life = Random.Range(0.3f, 0.55f), size = Random.Range(0.05f, 0.1f),
                            color = Random.value < 0.5f ? new Color(1f, 0.85f, 0.35f) : new Color(0.85f, 0.6f, 1f),
                        });
                }
                if (alpha > 0f)
                {
                    var mh = h * 0.8f * grow; var mw = mh * sarcMummy.texture.width / sarcMummy.texture.height;
                    var rect = new Rect(centre.x - mw * 0.5f, centre.y - mh * 0.5f - h * 0.02f - rise * cell, mw, mh);
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(rect, sarcMummy.texture, ScaleMode.StretchToFill);
                }
            }

            // tampa (até o 4º golpe; então sobe um pouco, balança e voa para cima e para o lado)
            if (sarcLid != null)
            {
                float u = hits >= 4 ? Mathf.Clamp01(Ago(4) / Mathf.Max(0.1f, SarcLidTime)) : 0f;
                if (u < 1f)
                {
                    var lift = Mathf.Clamp01(u / 0.25f); var fly = Mathf.Clamp01((u - 0.25f) / 0.75f); var e = fly * fly;
                    var offset = new Vector2(0.9f * e, -0.12f * lift - 1.5f * e) * cell;
                    var angle = (hits >= 4 ? Mathf.Sin(lift * Mathf.PI * 2f) * 4f : 0f) + 30f * e;
                    var rect = new Rect(centre.x - w * 0.5f + offset.x, bottom - h + offset.y, w, h);
                    var m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(angle, rect.center);
                    GUI.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, u)));
                    if (hits < 4) Shade(rect, sarcLid);
                    GUI.DrawTexture(rect, sarcLid.texture, ScaleMode.StretchToFill);
                    GUI.matrix = m;
                }
            }

            // correntes retas abraçando o sarcófago de borda a borda; ao quebrar, as duas metades se abrem e caem
            if (sarcChain != null)
                for (var k = 0; k < ChainY.Length; k++)
                {
                    var breakHit = ChainBreakHit[k];
                    var cw = ChainWidth(k, w, h) + w * ChainExtra[k]; var ch = cw * sarcChain.texture.height / sarcChain.texture.width;
                    var c = board.position + ChainCentre(centreTiles, k) * cell + new Vector2(w * ChainShift[k], 0f);
                    if (hits < breakHit)
                    {
                        GUI.color = Color.white;
                        GUI.DrawTexture(new Rect(c.x - cw * 0.5f, c.y - ch * 0.5f, cw, ch), sarcChain.texture, ScaleMode.StretchToFill);
                        continue;
                    }
                    var b = Ago(breakHit) / Mathf.Max(0.05f, SarcChainBreak);
                    if (b < 0f || b >= 1f) continue;
                    var e = 1f - (1f - b) * (1f - b);
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var m = GUI.matrix;
                        var half = new Rect(side < 0 ? c.x - cw * 0.5f : c.x, c.y - ch * 0.5f, cw * 0.5f, ch);
                        half.position += new Vector2(side * 0.35f * e, 0.5f * b * b) * cell;
                        GUIUtility.RotateAroundPivot(side * 35f * e, new Vector2(side < 0 ? half.xMax : half.x, half.center.y));
                        GUI.color = new Color(1f, 1f, 1f, 1f - b);
                        GUI.DrawTextureWithTexCoords(half, sarcChain.texture, new Rect(side < 0 ? 0f : 0.5f, 0f, 0.5f, 1f));
                        GUI.matrix = m;
                    }
                }

            GUI.color = before;
            GUI.matrix = matrix;
        }

        // ------------------------------------------------------------------ fotos do preview

        /// Foto: "mode" 0 = estados depois dos golpes 0, 3, 4 e 5 lado a lado; 1 = golpe "hit" parado em "t" segundos.
        public void DemoSarcophagus(int mode, int hit, float t)
        {
            Random.InitState(20261215);
            ResetSarcophagus(); leaves.Clear();
            if (mode == 0) { sarcShowStates = true; return; }
            const float step = 1f / 60f;
            for (var i = 0; i < hit; i++)
            {
                SarcHit();
                StepSarcophagus(i == hit - 1 ? t : 1.5f, step);
            }
        }

        void StepSarcophagus(float seconds, float step)
        {
            for (var s = 0f; s < seconds; s += step)
            {
                clock += step;
                foreach (var flyer in flyers) flyer.age = Mathf.Min(flyer.age + step, flyer.life * 0.99f);
                for (var i = leaves.Count - 1; i >= 0; i--)
                {
                    var leaf = leaves[i]; leaf.age += step;
                    if (leaf.age < 0f) continue;
                    if (leaf.age >= leaf.life) { leaves.RemoveAt(i); continue; }
                    leaf.speed.y += leaf.gravity * step;
                    leaf.speed *= Mathf.Exp(-1.8f * step);
                    leaf.at += leaf.speed * step;
                }
            }
        }
    }
}