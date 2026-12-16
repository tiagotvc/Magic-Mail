// Royal Magic/Blockers, aba Upper Layer > Cera: cera de vela por cima de tudo (mesma camada do slime). Casas vizinhas
// viram uma placa só (máscara borrada + shader RoyalAves/WaxSurface, a mesma ideia da massa do slime). 2 golpes por casa:
// o 1º racha só aquela casa, o 2º quebra em lascas de cera e a placa se refaz em volta das casas que sobraram.
// Vela geradora (a vela do pergaminho): 3 golpes, cada um derrete um pouco (fica mais baixa, as gotas crescem, a chama
// dá um susto); no 3º ela derrete e vira 4 blocos de cera num 2x2 livre sorteado (se não houver, um L; se não, 4 casas
// livres quaisquer). Variante avançada: a chama tem a cor de uma peça e só combinação daquela cor ao lado conta.
// Por enquanto só existe neste preview: sem tipo de casa, prefab nem fase.
//
// Arte: Art/Obstacles/UpperLayer/Wax (pacote do usuário, original em Source~). Sons: wax_crack e wax_break são do
// Kenney "Impact Sounds" (CC0); a vela reaproveita scroll_flare, candle_out e ChestWhoosh.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int WaxGoal = 17;
        const string WaxArtFolder = "Assets/RoyalAves/Art/Obstacles/UpperLayer/Wax/";
        public const string SndWaxCrack = "Audio/Blockers/wax_crack", SndWaxBreak = "Audio/Blockers/wax_break";
        static readonly string[] WaxPresets = { "Exemplo", "Uma casa", "L", "Bloco grande", "Vazio" };
        static readonly string[][] WaxShapes =
        {
            new[] { "........", ".W....W.", ".WW.....", "........", "....WWW.", "...WWWW.", "....WW..", "........" },
            new[] { "........", "........", "........", "...W....", "........", "........", "........", "........" },
            new[] { "........", "........", "..W.....", "..W.....", "..WW....", "........", "........", "........" },
            new[] { "........", "........", ".WWWWW..", ".WWWWW..", ".WWW.WW.", "..WWWW..", "........", "........" },
            new[] { "........", "........", "........", "........", "........", "........", "........", "........" },
        };
        static readonly Vector2Int CandleCell = new Vector2Int(1, 6);

        // ---- ajustes (valem até a próxima recompilação)
        static float WaxRound = 0.3f, WaxLight = 1f, WaxShade = 0.8f, WaxCrackScale = 0.95f, WaxWobble = 1f, WaxGlow = 1f;
        // os 9 do pedido (kit de shader da cera)
        static float WaxHeight = 1f, WaveScale = 3.2f, DripDensity = 0.9f, DripLength = 1f, EdgeThickness = 0.3f, NormalStrength = 1f, HighlightStrength = 1.2f, Smoothness = 0.75f, CrackDepth = 0.6f;
        static float WaxBitLife = 0.42f, CandleSink = 0.17f;
        static Color WaxAmber = new Color(0.86f, 0.55f, 0.2f);
        static float VolWaxCrack = 0.7f, VolWaxBreak = 0.7f, VolCandleTick = 0.55f, VolCandleMelt = 0.6f;

        sealed class WaxBit { public int art; public Vector2 at, speed; public float angle, spin, age, size; }
        sealed class WaxFlight { public Vector2 from; public Vector2Int to; public float age; }

        int waxPreset;
        bool waxBrush, waxCandleOn = true, candleAdvanced;
        Vector2 waxScroll;
        readonly int[,] waxHp = new int[Cols, Rows];
        readonly float[,] waxCrackAt = new float[Cols, Rows], waxFlashAt = new float[Cols, Rows];
        readonly List<WaxBit> waxBits = new List<WaxBit>();
        readonly List<WaxFlight> waxFlights = new List<WaxFlight>();
        readonly float[] waxCrackArr = new float[64], waxFlashArr = new float[64];
        int candleHits, candleColor = 1; float candleHitAt = -10f, candleDudAt = -10f, candleMeltAt = -10f; bool candleGone;
        [System.NonSerialized] bool waxDirty = true;
        [System.NonSerialized] Texture2D waxMask, waxSurface, waxCrackArt, waxDrips, flameWhite, flameWhiteCore;
        [System.NonSerialized] Texture2D waxAlbedo, waxHeightMap, waxNormalMap, waxOcclusion, waxSmoothMap, waxMatcap;
        [System.NonSerialized] RenderTexture waxRT;
        [System.NonSerialized] Texture2D[] waxFragments;
        [System.NonSerialized] Material waxMaterial;
        [System.NonSerialized] Sprite waxIcon;

        void LoadWaxArt()
        {
            waxSurface = AssetDatabase.LoadAssetAtPath<Texture2D>(WaxArtFolder + "wax-surface.png");
            waxAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(WaxArtFolder + "wax-albedo.png");
            waxHeightMap = AssetDatabase.LoadAssetAtPath<Texture2D>(WaxArtFolder + "wax-height.png");
            waxNormalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(WaxArtFolder + "wax-normal.png");
            waxOcclusion = AssetDatabase.LoadAssetAtPath<Texture2D>(WaxArtFolder + "wax-occlusion.png");
            waxSmoothMap = AssetDatabase.LoadAssetAtPath<Texture2D>(WaxArtFolder + "wax-smoothness.png");
            waxCrackArt = AssetDatabase.LoadAssetAtPath<Texture2D>(WaxArtFolder + "wax-crack.png");
            waxFragments = new Texture2D[5];
            for (var i = 0; i < 5; i++) waxFragments[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(WaxArtFolder + "wax-fragment-" + (i + 1) + ".png");
            waxIcon = LoadSpriteAt(WaxArtFolder + "wax-icon.png");
            if (waxMatcap == null) waxMatcap = WaxMatcap();
            if (waxDrips == null) waxDrips = DripTexture();
            if (flameWhite == null) flameWhite = WhiteFlame(false);
            if (flameWhiteCore == null) flameWhiteCore = WhiteFlame(true);
            waxDirty = true;
        }

        void ReleaseWax()
        {
            if (waxMaterial != null) DestroyImmediate(waxMaterial);
            if (waxMask != null) DestroyImmediate(waxMask);
            if (waxRT != null) DestroyImmediate(waxRT);
        }

        void ResetWax()
        {
            waxBits.Clear(); waxFlights.Clear(); flyers.RemoveAll(f => f.kind == WaxGoal);
            var shape = WaxShapes[Mathf.Clamp(waxPreset, 0, WaxShapes.Length - 1)];
            var count = 0;
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    waxHp[c, r] = shape[r][c] == 'W' ? 2 : 0; waxCrackAt[c, r] = waxFlashAt[c, r] = -10f;
                    if (waxHp[c, r] > 0) count++;
                }
            goalLeft[WaxGoal] = count;
            candleHits = 0; candleHitAt = candleDudAt = candleMeltAt = -10f; candleGone = false;
            waxDirty = true;
        }

        bool CandleHere(int col, int row) => waxCandleOn && !candleGone && col == CandleCell.x && row == CandleCell.y;

        // ------------------------------------------------------------------ regras

        void WaxHit(int col, int row)
        {
            if (waxHp[col, row] <= 0) return;
            var centre = new Vector2(col + 0.5f, row + 0.5f);
            waxFlashAt[col, row] = clock;
            if (waxHp[col, row] == 2)
            {
                waxHp[col, row] = 1; waxCrackAt[col, row] = clock;
                Sfx(SndWaxCrack, VolWaxCrack, Random.Range(0.95f, 1.08f));
                for (var i = 0; i < 5; i++)
                {
                    var angle = Random.Range(-160f, -20f) * Mathf.Deg2Rad;
                    leaves.Add(new Leaf
                    {
                        art = crumbArt, gravity = 12f, aspect = 1f, at = centre + Random.insideUnitCircle * 0.2f,
                        speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1f, 2.2f), life = Random.Range(0.3f, 0.5f),
                        size = Random.Range(0.04f, 0.08f), turn = Random.Range(-700f, 700f), color = new Color(0.98f, 0.85f, 0.55f),
                    });
                }
                return;
            }
            waxHp[col, row] = 0; waxDirty = true;
            Sfx(SndWaxBreak, VolWaxBreak, Random.Range(0.95f, 1.08f));
            Sfx(SndCrumble, VolWaxBreak * 0.35f, 1.45f);
            var n = Random.Range(6, 9);
            for (var i = 0; i < n; i++)
            {
                var angle = (i / (float)n + Random.Range(-0.06f, 0.06f)) * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                waxBits.Add(new WaxBit
                {
                    art = i % 5, at = centre + dir * 0.18f, speed = dir * Random.Range(1.6f, 2.8f) + new Vector2(0f, -1.2f),
                    angle = Random.Range(0f, 360f), spin = Random.Range(-420f, 420f), size = Random.Range(0.3f, 0.45f),
                });
            }
            for (var i = 0; i < 8; i++)
                leaves.Add(new Leaf
                {
                    art = crumbArt, gravity = 12f, aspect = 1f, at = centre + Random.insideUnitCircle * 0.3f,
                    speed = Random.insideUnitCircle * 2.4f + new Vector2(0f, -1f), life = Random.Range(0.3f, 0.5f),
                    size = Random.Range(0.03f, 0.06f), turn = Random.Range(-700f, 700f), color = new Color(0.98f, 0.86f, 0.58f),
                });
            Launch(WaxGoal, centre, 0.1f, waxIcon);
        }

        /// Combinação ao lado da vela (cor -1 = qualquer). Na variante avançada só a cor da chama conta.
        void CandleMatch(int color)
        {
            if (!waxCandleOn || candleGone || candleHits >= 3) return;
            var side = new Vector2Int(CandleCell.x + 1, CandleCell.y);
            Puff(side.x, side.y, PieceColors[color < 0 ? candleColor : color]);
            if (candleAdvanced && color >= 0 && color != candleColor) { candleDudAt = clock; return; }
            candleHits++; candleHitAt = clock;
            Sfx(SndFlare, VolCandleTick, Random.Range(1.05f, 1.2f));
            if (candleHits >= 3)
            {
                candleMeltAt = clock + 0.25f;
                Sfx(SndLid, VolCandleMelt, 0.8f);
            }
        }

        // 4 casas livres para a cera nova: 2x2 sorteado; senão um L; senão quaisquer 4
        List<Vector2Int> WaxSpawnCells()
        {
            bool Free(int c, int r) => c >= 0 && r >= 0 && c < Cols && r < Rows && waxHp[c, r] == 0 && !(c == CandleCell.x && r == CandleCell.y) && !waxFlights.Exists(f => f.to.x == c && f.to.y == r);
            var options = new List<List<Vector2Int>>();
            for (var c = 0; c < Cols - 1; c++)
                for (var r = 0; r < Rows - 1; r++)
                    if (Free(c, r) && Free(c + 1, r) && Free(c, r + 1) && Free(c + 1, r + 1))
                        options.Add(new List<Vector2Int> { new Vector2Int(c, r), new Vector2Int(c + 1, r), new Vector2Int(c, r + 1), new Vector2Int(c + 1, r + 1) });
            if (options.Count == 0)
                for (var c = 0; c < Cols - 1; c++)
                    for (var r = 0; r < Rows - 2; r++)
                        if (Free(c, r) && Free(c, r + 1) && Free(c, r + 2) && Free(c + 1, r + 2))
                            options.Add(new List<Vector2Int> { new Vector2Int(c, r), new Vector2Int(c, r + 1), new Vector2Int(c, r + 2), new Vector2Int(c + 1, r + 2) });
            if (options.Count > 0) return options[Random.Range(0, options.Count)];
            var any = new List<Vector2Int>();
            for (var c = 0; c < Cols; c++) for (var r = 0; r < Rows; r++) if (Free(c, r)) any.Add(new Vector2Int(c, r));
            for (var i = any.Count - 1; i > 0; i--) { var j = Random.Range(0, i + 1); var t = any[i]; any[i] = any[j]; any[j] = t; }
            return any.GetRange(0, Mathf.Min(4, any.Count));
        }

        void TickWax(float dt)
        {
            if (waxCandleOn && !candleGone && candleMeltAt > -5f && clock - candleMeltAt >= 0.5f)
            {
                candleGone = true;
                Sfx(SndCandleOut, VolCandleMelt * 0.7f);
                var from = new Vector2(CandleCell.x + 0.5f, CandleCell.y + 0.45f);
                var cells = WaxSpawnCells();
                for (var i = 0; i < cells.Count; i++) waxFlights.Add(new WaxFlight { from = from, to = cells[i], age = -0.08f * i });
            }
            for (var i = waxFlights.Count - 1; i >= 0; i--)
            {
                var f = waxFlights[i]; f.age += dt;
                if (f.age < 0.45f) continue;
                waxFlights.RemoveAt(i);
                waxHp[f.to.x, f.to.y] = 2; waxFlashAt[f.to.x, f.to.y] = clock; waxDirty = true; goalLeft[WaxGoal]++;
                Sfx(SndWaxCrack, VolWaxCrack * 0.4f, 1.35f);
                Puff(f.to.x, f.to.y, new Color(1f, 0.85f, 0.5f, 0.6f));
            }
            for (var i = waxBits.Count - 1; i >= 0; i--)
            {
                var b = waxBits[i]; b.age += dt;
                if (b.age >= WaxBitLife) { waxBits.RemoveAt(i); continue; }
                b.speed.y += 9f * dt; b.speed *= Mathf.Exp(-2.5f * dt); b.at += b.speed * dt; b.angle += b.spin * dt;
            }
        }

        // ------------------------------------------------------------------ desenho

        void DrawWaxBoard(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            DrawPieces(board, cell, CandleHere);
            if (waxCandleOn && !candleGone) DrawCandle(board, cell);
            if (Event.current.type == EventType.Repaint) DrawWaxLayer(board, cell);
            DrawWaxFlights(board, cell);
            DrawWaxBits(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(WaxGoal, cell);
            DrawFlyers(WaxGoal, board, cell);

            var e = Event.current;
            if (e.type != EventType.MouseDown || !board.Contains(e.mousePosition)) return;
            var at = (e.mousePosition - board.position) / cell; int col = (int)at.x, row = (int)at.y;
            if (CandleHere(col, row)) CandleMatch(candleAdvanced ? candleColor : -1);
            else if (waxBrush || waxHp[col, row] == 0)
            {
                // pincel: põe ou tira cera (sem golpe)
                if (waxHp[col, row] > 0) { waxHp[col, row] = 0; goalLeft[WaxGoal] = Mathf.Max(0, goalLeft[WaxGoal] - 1); }
                else { waxHp[col, row] = 2; goalLeft[WaxGoal]++; }
                waxDirty = true;
            }
            else WaxHit(col, row);
            e.Use(); Repaint();
        }

        void DrawWaxLayer(Rect board, float cell)
        {
            if (waxMaterial == null)
            {
                var shader = Shader.Find("RoyalAves/WaxSurface");
                if (shader == null) return;
                waxMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (waxDirty || waxMask == null) { waxDirty = false; waxMask = BuildWaxMask(waxMask); }
            var any = false;
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    var i = c + r * 8;
                    waxCrackArr[i] = waxHp[c, r] == 1 ? Mathf.Clamp01((clock - waxCrackAt[c, r]) / 0.12f) : 0f;
                    waxFlashArr[i] = waxHp[c, r] > 0 ? Mathf.Clamp01(1f - (clock - waxFlashAt[c, r]) / 0.15f) : 0f;
                    any |= waxHp[c, r] > 0;
                }
            if (!any) return;
            var m = waxMaterial;
            m.SetTexture("_Crack", waxCrackArt);
            m.SetTexture("_Albedo", waxAlbedo); m.SetTexture("_HeightMap", waxHeightMap); m.SetTexture("_NormalMap", waxNormalMap);
            if (waxMatcap == null) waxMatcap = WaxMatcap();
            m.SetTexture("_Matcap", waxMatcap);
            m.SetVector("_Grid", new Vector4(Cols + 2, Rows + 2, Rows, Cols));
            m.SetFloat("_Light", WaxLight); m.SetFloat("_Shade", WaxShade); m.SetFloat("_CrackScale", WaxCrackScale); m.SetFloat("_Alpha", 1f);
            m.SetFloat("_Wobble", WaxWobble); m.SetFloat("_Glow", WaxGlow);
            m.SetFloat("_WaxHeight", WaxHeight); m.SetFloat("_WaveScale", WaveScale); m.SetFloat("_EdgeThickness", EdgeThickness);
            m.SetFloat("_NormalStrength", NormalStrength); m.SetFloat("_HighlightStrength", HighlightStrength);
            m.SetFloat("_Smoothness", Smoothness); m.SetFloat("_CrackDepth", CrackDepth);
            m.SetFloatArray("_CrackA", waxCrackArr); m.SetFloatArray("_Flash", waxFlashArr);
            // desenha numa RenderTexture (Blit) e depois na janela: pelo DrawPreviewTexture o IMGUI não ligava as texturas
            // novas do material (dobras/oclusão vinham com o valor padrão). Saída com alpha direto para o GUI.DrawTexture.
            var rect = new Rect(board.x - cell, board.y - cell, (Cols + 2) * cell, (Rows + 2) * cell);
            int pw = Mathf.Max(8, Mathf.RoundToInt(rect.width * EditorGUIUtility.pixelsPerPoint)), ph = Mathf.Max(8, Mathf.RoundToInt(rect.height * EditorGUIUtility.pixelsPerPoint));
            if (waxRT == null || waxRT.width != pw || waxRT.height != ph)
            {
                if (waxRT != null) DestroyImmediate(waxRT);
                waxRT = new RenderTexture(pw, ph, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { name = "Wax layer", hideFlags = HideFlags.HideAndDontSave };
            }
            m.SetFloat("_Straight", 1f);
            var prevRT = RenderTexture.active;
            RenderTexture.active = waxRT; GL.Clear(false, true, Color.clear);
            Graphics.Blit(waxMask, waxRT, m);
            RenderTexture.active = prevRT;
            GUI.DrawTexture(rect, waxRT, ScaleMode.StretchToFill, true);
        }

        // máscara da cera (y para cima, uma casa de folga em volta), 48 px por casa:
        //   R = distância com sinal até o contorno (0,5 = contorno; ±1 casa = 0/1), de uma ocupação de cantos arredondados;
        //   B = relevo dos escorridos (carimbos do kit), colocados por casa e por borda livre, sempre descendo.
        Texture2D BuildWaxMask(Texture2D reuse)
        {
            const int p = 48; int cols = Cols + 2, rows = Rows + 2, w = cols * p, h = rows * p, n = w * h;
            var occupied = new bool[cols, rows];
            for (var c = 0; c < Cols; c++) for (var r = 0; r < Rows; r++) occupied[c + 1, Rows - r] = waxHp[c, r] > 0;
            var a = new float[n]; var b = new float[n];
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) a[x + y * w] = occupied[x / p, y / p] ? 1f : 0f;
            // casas que só se tocam na diagonal não se ligam
            var notch = Mathf.CeilToInt(p * 0.3f);
            for (var gy = 1; gy < rows; gy++)
                for (var gx = 1; gx < cols; gx++)
                {
                    bool bl = occupied[gx - 1, gy - 1], br = occupied[gx, gy - 1], tl = occupied[gx - 1, gy], tr = occupied[gx, gy];
                    if (!((bl && tr && !br && !tl) || (br && tl && !bl && !tr))) continue;
                    int cx = gx * p, cy = gy * p;
                    for (var y = cy - notch; y < cy + notch; y++)
                        for (var x = cx - notch; x < cx + notch; x++)
                        {
                            float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                            if (dx * dx + dy * dy < notch * notch) a[x + y * w] = 0f;
                        }
                }
            // cantos arredondados: borra e corta no meio; depois vira distância (chamfer 1 / raiz 2)
            var radius = Mathf.Max(1, Mathf.RoundToInt(p * WaxRound / 3f));
            for (var pass = 0; pass < 3; pass++) { WaxBlur(a, b, w, h, radius, true); WaxBlur(b, a, w, h, radius, false); }
            var inside = new bool[n];
            for (var i = 0; i < n; i++) inside[i] = a[i] > 0.5f;
            var dIn = WaxChamfer(inside, w, h, true); var dOut = WaxChamfer(inside, w, h, false);
            // escorridos (v9): línguas de cera em relevo POR CIMA da placa (canal B), sem nada passando do contorno
            var drip = new float[n];
            if (DripDensity > 0f)
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++)
                        if (waxHp[c, r] > 0) AddWaxDrips(drip, w, h, p, c, r);
            // v11: a distância chamfer tem vincos retos (octógono) que a inflação deixava à mostra; alisa antes de gravar
            var sdf = new float[n];
            for (var i = 0; i < n; i++) sdf[i] = inside[i] ? dIn[i] - 0.5f : -(dOut[i] - 0.5f);
            var sdRadius = Mathf.Max(1, p / 10);
            for (var pass = 0; pass < 3; pass++) { WaxBlur(sdf, b, w, h, sdRadius, true); WaxBlur(b, sdf, w, h, sdRadius, false); }
            var pixels = new Color[n];
            for (var i = 0; i < n; i++)
                pixels[i] = new Color(Mathf.Clamp01(0.5f + sdf[i] / (2f * p)), 0f, drip[i], 1f);
            if (reuse == null || reuse.width != w || reuse.height != h)
            {
                if (reuse != null) DestroyImmediate(reuse);
                reuse = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true) { name = "Wax mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            }
            reuse.SetPixels(pixels); reuse.Apply(false, false);
            return reuse;
        }

        // distância (px) até o pixel mais perto do outro lado (dentro: até fora; fora: até dentro)
        static float[] WaxChamfer(bool[] inside, int w, int h, bool measureInside)
        {
            const float D1 = 1f, D2 = 1.41421f, Big = 1e6f;
            var d = new float[w * h];
            for (var i = 0; i < d.Length; i++) d[i] = inside[i] == measureInside ? Big : 0f;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var i = x + y * w; var v = d[i]; if (v == 0f) continue;
                    if (x > 0) v = Mathf.Min(v, d[i - 1] + D1);
                    if (y > 0) { v = Mathf.Min(v, d[i - w] + D1); if (x > 0) v = Mathf.Min(v, d[i - w - 1] + D2); if (x < w - 1) v = Mathf.Min(v, d[i - w + 1] + D2); }
                    d[i] = v;
                }
            for (var y = h - 1; y >= 0; y--)
                for (var x = w - 1; x >= 0; x--)
                {
                    var i = x + y * w; var v = d[i]; if (v == 0f) continue;
                    if (x < w - 1) v = Mathf.Min(v, d[i + 1] + D1);
                    if (y < h - 1) { v = Mathf.Min(v, d[i + w] + D1); if (x < w - 1) v = Mathf.Min(v, d[i + w + 1] + D2); if (x > 0) v = Mathf.Min(v, d[i + w - 1] + D2); }
                    d[i] = v;
                }
            return d;
        }

        static float WaxHash(int c, int r, int k) { var s = Mathf.Sin(c * 127.1f + r * 311.7f + k * 74.7f) * 43758.5453f; return s - Mathf.Floor(s); }

        bool WaxAt(int c, int r) => c >= 0 && r >= 0 && c < Cols && r < Rows && waxHp[c, r] > 0;

        // Escorridos v9 (como cobertura de bolo): a cera transborda da borda de cima (da placa e dos furos, que também
        // são "casa vazia em cima") e desce pela face como uma língua gorda em relevo, terminando numa gota um pouco
        // maior. Alguns descem junto das laterais. Ficam no campo de altura (B), então ganham a mesma luz e o mesmo
        // brilho da cera, e fazem sombra âmbar embaixo. Raiz ~30% da casa, comprimento 30-60%. Semente = posição da casa.
        void AddWaxDrips(float[] d, int w, int h, int p, int c, int r)
        {
            float x0 = (c + 1) * p, y0 = (Rows - r) * p, yTop = y0 + p;     // y para cima
            bool below = WaxAt(c, r + 1), above = WaxAt(c, r - 1), left = WaxAt(c - 1, r), right = WaxAt(c + 1, r);
            var budget = (above ? 1 : 0) + (below ? 1 : 0) + (left ? 1 : 0) + (right ? 1 : 0) >= 2 ? 3 : 1;
            // furo (casa vazia com cera do outro lado): só um escorrido na borda dele, para não virar pente
            var underHole = !above && (WaxAt(c, r - 2) || (WaxAt(c - 1, r - 1) && WaxAt(c + 1, r - 1)));
            if (underHole) budget = 1;
            var len = DripLength;
            if (!above)
                for (var j = 0; j < 2 && budget > 0; j++)
                {
                    if (WaxHash(c, r, 40 + j * 5) >= DripDensity * (j == 0 ? 0.95f : 0.5f)) continue;
                    budget--;
                    var x = x0 + p * (j == 0 ? 0.22f + 0.2f * WaxHash(c, r, 41) : 0.62f + 0.18f * WaxHash(c, r, 46));
                    if (!left && x < x0 + p * 0.3f) x = x0 + p * 0.3f;
                    if (!right && x > x0 + p * 0.7f) x = x0 + p * 0.7f;
                    var l = p * (0.3f + 0.65f * WaxHash(c, r, 42 + j * 5) * WaxHash(c, r, 47 + j)) * len;
                    var drift = p * 0.05f * (WaxHash(c, r, 43 + j) - 0.5f);
                    WaxRivulet(d, w, h, x, yTop - p * 0.2f, x + drift, yTop - p * 0.2f - l, p * (0.24f + 0.06f * WaxHash(c, r, 48 + j)), p * 0.16f, p * 0.185f);
                }
            for (var side = 0; side < 2 && budget > 0; side++)
            {
                if (side == 0 ? left : right) continue;
                if (WaxHash(c, r, 30 + side * 3) >= DripDensity * 0.3f) continue;
                budget--;
                var sgn = side == 0 ? 1f : -1f; var xe = side == 0 ? x0 : x0 + p;     // sgn aponta para dentro
                var ys = y0 + p * (0.75f + 0.15f * WaxHash(c, r, 31 + side * 3));
                var l = p * (0.3f + 0.25f * WaxHash(c, r, 32 + side * 3)) * len;
                WaxRivulet(d, w, h, xe + sgn * p * 0.17f, ys, xe + sgn * p * 0.19f, ys - l, p * 0.2f, p * 0.15f, p * 0.17f);
            }
        }

        // língua em relevo (0..1) de A até B, raio r0 → r1, terminando numa gota de raio rb (forma única, rolo sem degrau)
        static void WaxRivulet(float[] d, int w, int h, float ax, float ay, float bx, float by, float r0, float r1, float rb)
        {
            var m = Mathf.Max(Mathf.Max(r0, r1), rb) + 1;
            int xa = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, bx) - m)), xb = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(ax, bx) + m));
            int ya = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, by) - m)), yb = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(ay, by) + m));
            float vx = bx - ax, vy = by - ay, vv = Mathf.Max(1e-4f, vx * vx + vy * vy);
            for (var y = ya; y <= yb; y++)
                for (var x = xa; x <= xb; x++)
                {
                    float px = x + 0.5f - ax, py = y + 0.5f - ay;
                    var t = Mathf.Clamp01((px * vx + py * vy) / vv);
                    float qx = px - vx * t, qy = py - vy * t;
                    // cápsula afinando + gota unidas na distância (máximo suave) e só depois viram altura: sem vinco
                    var wv = 1f + 0.08f * Mathf.Sin(t * 9f + ax * 0.37f);      // largura irregular ao longo do escorrido
                    var sd = Mathf.Lerp(r0, r1, t) * wv - Mathf.Sqrt(qx * qx + qy * qy);
                    float ex = x + 0.5f - bx, ey = y + 0.5f - by;
                    var sb = rb - Mathf.Sqrt(ex * ex + ey * ey);
                    var kk = rb * 0.6f; var hm = Mathf.Clamp01(0.5f + 0.5f * (sb - sd) / kk);
                    sd = Mathf.Lerp(sd, sb, hm) + kk * hm * (1 - hm);
                    if (sd <= 0) continue;
                    // v11: distância normalizada (linear); o shader infla com raiz (tubo gordo, ponta redonda)
                    var v = Mathf.Clamp01(sd / Mathf.Max(r0, rb));
                    var i = x + y * w;
                    if (v > d[i]) d[i] = v;
                }
        }

        static void WaxBlur(float[] from, float[] to, int w, int h, int radius, bool horizontal)
        {
            var window = radius * 2 + 1;
            int lines = horizontal ? h : w, length = horizontal ? w : h, step = horizontal ? 1 : w;
            for (var line = 0; line < lines; line++)
            {
                var start = horizontal ? line * w : line;
                var sum = 0f;
                for (var i = -radius; i <= radius; i++) sum += from[start + Mathf.Clamp(i, 0, length - 1) * step];
                for (var i = 0; i < length; i++)
                {
                    to[start + i * step] = sum / window;
                    sum += from[start + Mathf.Min(length - 1, i + radius + 1) * step] - from[start + Mathf.Max(0, i - radius) * step];
                }
            }
        }

        void DrawWaxBits(Rect board, float cell)
        {
            if (waxFragments == null) return;
            var before = GUI.color;
            foreach (var b in waxBits)
            {
                var tex = waxFragments[b.art]; if (tex == null) continue;
                var k = b.age / WaxBitLife;
                var at = board.position + b.at * cell;
                var size = cell * b.size * (1f + 0.15f * Mathf.Sin(Mathf.Clamp01(k * 4f) * Mathf.PI));
                var tall = size * tex.height / Mathf.Max(1f, tex.width);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(b.angle, at);
                GUI.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, (k - 0.55f) / 0.45f));
                GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - tall * 0.5f, size, tall), tex, ScaleMode.StretchToFill);
                GUI.matrix = matrix;
            }
            GUI.color = before;
        }

        // cera nova voando da vela até a casa, com brilho quente
        void DrawWaxFlights(Rect board, float cell)
        {
            if (waxIcon == null) return;
            var before = GUI.color;
            foreach (var f in waxFlights)
            {
                if (f.age < 0f) continue;
                var u = Mathf.Clamp01(f.age / 0.45f); var e = u * u * (3f - 2f * u);
                var to = new Vector2(f.to.x + 0.5f, f.to.y + 0.5f);
                var bend = (f.from + to) * 0.5f + new Vector2(0f, -1.2f - 0.15f * Vector2.Distance(f.from, to));
                var at = Vector2.Lerp(Vector2.Lerp(f.from, bend, e), Vector2.Lerp(bend, to, e), e);
                var p = board.position + at * cell;
                var size = cell * Mathf.Lerp(0.35f, 0.95f, e);
                DrawGlowDot(p, size * 1.9f, new Color(1f, 0.72f, 0.3f, 0.5f * (1f - 0.5f * e)));
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(p.x - size * 0.5f, p.y - size * 0.5f, size, size), waxIcon.texture, ScaleMode.ScaleToFit);
            }
            GUI.color = before;
        }

        // ------------------------------------------------------------------ vela

        void DrawCandle(Rect board, float cell)
        {
            if (sCandle == null) return;
            var tex = sCandle.texture;
            float tw = tex.width, th = tex.height;
            var width = cell * 0.98f; var height = width * th / tw;
            var rect = new Rect(board.x + CandleCell.x * cell + (cell - width) * 0.5f, board.y + (CandleCell.y + 1) * cell - height - cell * 0.04f, width, height);
            var melt = candleMeltAt > -5f ? Mathf.Clamp01((clock - candleMeltAt) / 0.5f) : 0f;
            var sinceHit = clock - candleHitAt;
            var settle = Mathf.Clamp01(sinceHit / 0.25f);
            var sinkSteps = Mathf.Lerp(Mathf.Max(0, candleHits - 1), candleHits, settle * settle * (3f - 2f * settle));
            var sink = rect.height * (CandleSink * Mathf.Min(sinkSteps, 2.5f) + 0.5f * melt);

            // corpo da vela (colunas do meio, acima da borda da frente da tigela): afunda atrás da borda
            const float cutY = 352f, left = 285f, right = 850f;
            var cut = rect.y + rect.height * cutY / th;
            var bodyX = rect.x + rect.width * left / tw; var bodyW = rect.width * (right - left) / tw;
            var bodyClip = Rect.MinMaxRect(bodyX, rect.y - cell, bodyX + bodyW, cut);
            var before = GUI.color;
            // luz quente da vela
            var glow = 0.25f + 0.35f * Mathf.Clamp01(1f - sinceHit / 0.35f) + 0.6f * melt;
            DrawGlowDot(new Vector2(rect.center.x, rect.y + rect.height * 0.15f + sink), cell * (1.3f + 0.6f * melt), new Color(1f, 0.7f, 0.3f, glow * 0.6f));
            GUI.BeginClip(bodyClip);
            GUI.color = new Color(1f, 1f, 1f, 1f - 0.3f * melt);
            var body = new Rect(rect.x - bodyClip.x, rect.y - bodyClip.y + sink, rect.width, rect.height);
            GUI.DrawTextureWithTexCoords(body, tex, new Rect(0f, 0f, 1f, 1f));
            // gotas de cera escorrendo: crescem a cada golpe
            if (waxDrips != null)
            {
                var drip = Mathf.Clamp01(sinkSteps / 2.5f + melt);
                if (drip > 0.01f)
                {
                    var dw = body.width * 0.46f; var dh = dw * 0.55f * (0.35f + 0.9f * drip);
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(body.x + body.width * 0.52f - dw * 0.5f, body.y + body.height * 0.13f, dw, dh), waxDrips, ScaleMode.StretchToFill);
                }
            }
            GUI.EndClip();
            // resto da tigela (por cima do corpo da vela, alças e base sem mexer)
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(rect.x, cut, rect.width, rect.yMax - cut), tex, new Rect(0f, 0f, 1f, 1f - cutY / th));
            GUI.BeginClip(Rect.MinMaxRect(rect.x, rect.y, bodyX, cut));
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, rect.width, rect.height), tex, new Rect(0f, 0f, 1f, 1f));
            GUI.EndClip();
            GUI.BeginClip(Rect.MinMaxRect(bodyX + bodyW, rect.y, rect.xMax, cut));
            GUI.DrawTextureWithTexCoords(new Rect(rect.x - bodyX - bodyW, 0f, rect.width, rect.height), tex, new Rect(0f, 0f, 1f, 1f));
            GUI.EndClip();
            GUI.color = before;

            // chama no pavio (com a cor da peça na variante avançada); no golpe dá um susto, na cor errada só tremelica
            if (melt >= 0.95f) return;
            var wick = new Vector2(rect.x + rect.width * 0.489f, rect.y + rect.height * 0.02f + sink);
            var flare = Mathf.Clamp01(1f - sinceHit / 0.3f);
            var dud = Mathf.Clamp01(1f - (clock - candleDudAt) / 0.3f);
            var size = cell * (0.42f + 0.25f * flare) * (1f - 0.35f * dud * (0.5f + 0.5f * Mathf.Sin(clock * 60f))) * (1f - melt);
            var sway = Mathf.Sin(clock * 5.3f) * 5f + Mathf.Sin(clock * 13f) * 2f + dud * Mathf.Sin(clock * 47f) * 14f;
            if (candleAdvanced) DrawTintFlame(wick, size, sway, PieceColors[candleColor]);
            else DrawFlame(wick, size, sway, 1f);
        }

        void DrawTintFlame(Vector2 at, float size, float sway, Color tint)
        {
            if (flameWhite == null || size <= 0.5f) return;
            var before = GUI.color; var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(sway, at);
            float w = size * 0.5f, coreSize = size * 0.58f, coreW = coreSize * 0.5f;
            DrawGlowDot(at - new Vector2(0f, size * 0.35f), size * 1.6f, new Color(tint.r, tint.g, tint.b, 0.35f));
            GUI.color = new Color(tint.r, tint.g, tint.b, 1f);
            GUI.DrawTexture(new Rect(at.x - w * 0.5f, at.y - size * 0.9f, w, size), flameWhite, ScaleMode.StretchToFill);
            GUI.color = Color.Lerp(tint, Color.white, 0.7f);
            GUI.DrawTexture(new Rect(at.x - coreW * 0.5f, at.y - coreSize * 0.86f, coreW, coreSize), flameWhiteCore, ScaleMode.StretchToFill);
            GUI.color = before; GUI.matrix = matrix;
        }

        // chama branca (a mesma forma da chama do pergaminho), para pintar com a cor da peça
        static Texture2D WhiteFlame(bool core)
        {
            var source = FlameTexture(core, false);
            var px = source.GetPixels();
            for (var i = 0; i < px.Length; i++) { var v = Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b)); var l = Mathf.Lerp(0.7f, 1f, (px[i].g + px[i].b) * 0.5f); px[i] = new Color(l, l, l, px[i].a * v); }
            source.SetPixels(px); source.Apply();
            return source;
        }

        // Matcap da cera (v11), 256x256, lido no shader com normal.xy (y para cima): âmbar saturado (#D9861E) na beirada,
        // dourado (#F2BE4E) no meio, creme claro (#FCE7A0) de frente; brilho branco de borda firme em cima/esquerda e um
        // menor ao lado; anel fino claro na beirada (luz atravessando). Gerado em memória (sem compressão) e salvo como
        // wax_matcap.png na pasta da arte para referência.
        static Texture2D WaxMatcap()
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false, false) { name = "Wax matcap", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            Color edge = new Color(0.851f, 0.525f, 0.118f), mid = new Color(0.949f, 0.745f, 0.306f), face = new Color(0.988f, 0.906f, 0.627f);
            var ldir = new Vector2(-0.63f, 0.78f);
            var px = new Color[S * S];
            for (var y = 0; y < S; y++)
                for (var x = 0; x < S; x++)
                {
                    float nx = (x + 0.5f) / S * 2f - 1f, ny = (y + 0.5f) / S * 2f - 1f;
                    var r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 0.999f) { nx /= r / 0.999f; ny /= r / 0.999f; r = 0.999f; }
                    var nz = Mathf.Sqrt(1f - r * r);
                    var c = Color.Lerp(edge, mid, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.72f, nz)));
                    c = Color.Lerp(c, face, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.985f, nz)));
                    // lado de baixo/direita mais âmbar, lado da luz um pouco mais claro
                    var toward = nx * ldir.x + ny * ldir.y;
                    c = Color.Lerp(c, edge, Mathf.Clamp01(-toward) * 0.35f);
                    c = Color.Lerp(c, face, Mathf.Clamp01(toward) * 0.25f * nz);
                    // anel fino claro na beirada, mais forte embaixo/direita (luz atravessando a cera)
                    var band = Mathf.SmoothStep(0.84f, 0.92f, r) * (1f - Mathf.SmoothStep(0.95f, 0.995f, r));
                    c = Color.Lerp(c, new Color(1f, 0.88f, 0.55f), band * (0.35f + 0.4f * Mathf.Clamp01(-toward)));
                    // brilho principal: elipse esticada na tangente, borda firme, com halo curto
                    Vector2 h1 = new Vector2(-0.27f, 0.34f), t1 = new Vector2(0.78f, 0.63f);
                    float dx = nx - h1.x, dy = ny - h1.y;
                    float along = dx * t1.x + dy * t1.y, across = -dx * t1.y + dy * t1.x;
                    var e1 = Mathf.Sqrt(along * along / (0.19f * 0.19f) + across * across / (0.085f * 0.085f));
                    var halo = Mathf.Exp(-e1 * e1 * 0.6f) * 0.35f;
                    c = Color.Lerp(c, new Color(1f, 0.98f, 0.88f), halo);
                    c = Color.Lerp(c, Color.white, 1f - Mathf.SmoothStep(0.82f, 1f, e1));
                    // brilho secundário menor
                    float sx = nx - 0.02f, sy = ny - 0.66f;
                    var e2 = Mathf.Sqrt(sx * sx / (0.07f * 0.07f) + sy * sy / (0.045f * 0.045f));
                    c = Color.Lerp(c, Color.white, (1f - Mathf.SmoothStep(0.75f, 1f, e2)) * 0.9f);
                    c.a = 1f;
                    px[x + y * S] = c;
                }
            tex.SetPixels(px); tex.Apply(false, false);
            try
            {
                var path = WaxArtFolder + "wax_matcap.png";
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            catch (System.Exception e) { Debug.LogWarning("wax_matcap.png não foi salvo: " + e.Message); }
            return tex;
        }

        // gotas de cera: faixa na borda de cima e 4 gotas compridas de tamanhos diferentes, creme com brilho
        static Texture2D DripTexture()
        {
            const int w = 128, h = 72;
            var texture = NewArt(w, h);
            var pixels = new Color[w * h];
            float[] dx = { 0.14f, 0.38f, 0.63f, 0.86f }, len = { 0.55f, 0.95f, 0.7f, 0.45f }, rad = { 0.06f, 0.075f, 0.065f, 0.05f };
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = 1f - (y + 0.5f) / h;      // v = 0 em cima
                    var d = v - 0.22f - 0.03f * Mathf.Sin(u * 18f);      // faixa
                    for (var k = 0; k < 4; k++)
                    {
                        var bottom = len[k];
                        var core = Mathf.Abs(u - dx[k]) - rad[k] * (1f - 0.25f * Mathf.Clamp01(v / bottom));
                        var tip = new Vector2((u - dx[k]) * w / h, v - bottom).magnitude - rad[k] * w / h * 0.85f;
                        var drop = v < bottom ? core * w / h : tip;
                        d = Mathf.Min(d, drop);
                    }
                    var alpha = 1f - Mathf.SmoothStep(0f, 1f, (d + 0.01f) / 0.03f);
                    var shade = Mathf.Lerp(1f, 0.86f, Mathf.Clamp01(v * 1.1f));
                    var colour = new Color(1f * shade, 0.95f * shade, 0.84f * shade, alpha);
                    pixels[y * w + x] = colour;
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        // ------------------------------------------------------------------ painel

        void WaxPanel()
        {
            EditorGUILayout.LabelField("Cera (Upper Layer)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Fica por cima de tudo (como o slime) e as casas vizinhas viram uma placa só. 2 golpes por casa: racha, depois quebra.\nClique na cera: golpe. Clique numa casa vazia: põe cera. Pincel ligado: clique põe ou tira, sem golpe.", MessageType.None);
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                waxPreset = GUILayout.SelectionGrid(waxPreset, WaxPresets, 3);
                if (check.changed) ResetWax();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Recomeçar")) ResetWax();
                waxBrush = GUILayout.Toggle(waxBrush, "Pincel (pôr/tirar)", "Button");
            }
            EditorGUILayout.Space();
            // só estes três refazem a máscara (contorno e escorridos); o resto é do shader
            EditorGUI.BeginChangeCheck();
            WaxRound = EditorGUILayout.Slider("Cantos arredondados (casa)", WaxRound, 0.1f, 0.6f);
            DripDensity = EditorGUILayout.Slider("DripDensity (escorridos)", DripDensity, 0f, 1.3f);
            DripLength = EditorGUILayout.Slider("DripLength (tamanho)", DripLength, 0.5f, 1.6f);
            if (EditorGUI.EndChangeCheck()) waxDirty = true;
            WaxHeight = EditorGUILayout.Slider("WaxHeight (dobras)", WaxHeight, 0f, 2.5f);
            WaveScale = EditorGUILayout.Slider("WaveScale (casas por dobra)", WaveScale, 0.8f, 5f);
            EdgeThickness = EditorGUILayout.Slider("EdgeThickness (rolo, casa)", EdgeThickness, 0.08f, 0.45f);
            NormalStrength = EditorGUILayout.Slider("NormalStrength", NormalStrength, 0f, 3f);
            HighlightStrength = EditorGUILayout.Slider("HighlightStrength", HighlightStrength, 0f, 2f);
            Smoothness = EditorGUILayout.Slider("Smoothness", Smoothness, 0f, 1f);
            CrackDepth = EditorGUILayout.Slider("CrackDepth", CrackDepth, 0f, 1f);
            WaxWobble = EditorGUILayout.Slider("Borda ondulada", WaxWobble, 0f, 3f);
            WaxGlow = EditorGUILayout.Slider("Calor de dentro", WaxGlow, 0f, 2f);
            WaxLight = EditorGUILayout.Slider("Luz", WaxLight, 0f, 1.5f);
            WaxShade = EditorGUILayout.Slider("Âmbar na borda", WaxShade, 0f, 2f);
            WaxCrackScale = EditorGUILayout.Slider("Rachadura (x casa)", WaxCrackScale, 0.6f, 1.2f);
            WaxBitLife = EditorGUILayout.Slider("Lascas: duração (s)", WaxBitLife, 0.2f, 0.8f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Vela geradora (3 golpes vira 4 blocos de cera)", EditorStyles.boldLabel);
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                waxCandleOn = EditorGUILayout.Toggle("Vela no tabuleiro", waxCandleOn);
                candleAdvanced = EditorGUILayout.Toggle("Avançada: chama com cor", candleAdvanced);
                if (candleAdvanced) candleColor = GUILayout.SelectionGrid(candleColor, ColorNames, 5);
                if (check.changed) { candleHits = 0; candleHitAt = candleDudAt = candleMeltAt = -10f; candleGone = false; }
            }
            if (candleAdvanced)
            {
                EditorGUILayout.LabelField("Combinação ao lado da vela:");
                using (new EditorGUILayout.HorizontalScope())
                    for (var c = 0; c < 5; c++)
                    {
                        var old = GUI.backgroundColor; GUI.backgroundColor = PieceColors[c];
                        if (GUILayout.Button(ColorNames[c])) CandleMatch(c);
                        GUI.backgroundColor = old;
                    }
            }
            else if (GUILayout.Button("Combinação ao lado da vela")) CandleMatch(-1);
            if (GUILayout.Button("Vela de novo")) { candleHits = 0; candleHitAt = candleDudAt = candleMeltAt = -10f; candleGone = false; }
            CandleSink = EditorGUILayout.Slider("Vela: quanto baixa por golpe", CandleSink, 0.03f, 0.2f);
            EditorGUILayout.LabelField("Golpes na vela: " + candleHits + " / 3" + (candleGone ? " (virou cera)" : ""));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sons", EditorStyles.boldLabel);
            VolWaxCrack = SfxSlider("Cera rachando", VolWaxCrack, SndWaxCrack);
            VolWaxBreak = SfxSlider("Cera quebrando", VolWaxBreak, SndWaxBreak);
            VolCandleTick = SfxSlider("Vela: golpe (chama)", VolCandleTick, SndFlare);
            VolCandleMelt = SfxSlider("Vela virando cera", VolCandleMelt, SndLid);
            if ((waxSurface == null || waxCrackArt == null) && GUILayout.Button("Recarregar artes")) LoadArt();
            if (Shader.Find("RoyalAves/WaxSurface") == null) EditorGUILayout.HelpBox("Shader RoyalAves/WaxSurface não encontrado.", MessageType.Warning);
            EditorGUILayout.HelpBox("Só no preview: a cera e a vela ainda não existem no jogo (sem tipo de casa, prefab nem fase). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        // ------------------------------------------------------------------ fotos

        /// stage 0: formas (com "cracked" casas rachadas); 1: uma casa quebrando aos "t" s; 2: vela com "hits" golpes;
        /// 3: vela virando cera aos "t" s depois do 3º golpe. "advanced": chama com cor.
        public void DemoWax(int stage, int preset, int hits, float t, bool advanced)
        {
            Random.InitState(20261215);
            LoadWaxArt();
            leaves.Clear(); waxPreset = preset; candleAdvanced = advanced; candleColor = 4; waxCandleOn = stage >= 2;
            ResetWax();
            if (stage == 0)
            {
                for (var i = 0; i < hits; i++)
                {
                    var n = 0;
                    for (var r = 0; r < Rows && n <= i; r++) for (var c = 0; c < Cols && n <= i; c++) if (waxHp[c, r] == 2 && (c * 7 + r * 3) % 4 == 0) { if (n == i) WaxHit(c, r); n++; }
                }
                StepWax(0.6f); return;
            }
            if (stage == 1) { WaxHit(5, 5); StepWax(0.3f); WaxHit(5, 5); StepWax(t); return; }
            for (var i = 0; i < Mathf.Min(hits, 3); i++) { CandleMatch(advanced ? candleColor : -1); StepWax(0.4f); }
            if (stage == 3) StepWax(t); else StepWax(0.6f);
        }

        /// Captura: monta a cera casa a casa (trincas de col, linha, vida 2/1), já com a rachadura toda aberta.
        public void DemoWaxCells(params int[] cells)
        {
            DemoWax(0, 4, 0, 0f, false);
            for (var i = 0; i + 2 < cells.Length; i += 3)
            {
                int c = cells[i], r = cells[i + 1];
                waxHp[c, r] = cells[i + 2]; waxCrackAt[c, r] = clock - 2f;
                if (cells[i + 2] > 0) goalLeft[WaxGoal]++;
            }
            waxDirty = true; Repaint();
        }

        void StepWax(float seconds)
        {
            const float step = 1f / 120f;
            for (var s = 0f; s < seconds; s += step)
            {
                clock += step; TickWax(step);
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
