// Pedra de chão (Lower Layer): substituiu a grama no jogo, menos nas fases com arbusto (StoneFloorArt, StoneFloorVisual e
// StoneBreakEffect). Aqui é a bancada de ajuste: mudar um valor nesta janela não muda o jogo.
//
// Fica por baixo da peça e preenche a casa inteira. Duas camadas: a laje escura por cima e a clara por baixo. Cada
// combinação na casa (ou power-up) quebra uma camada. Há 8 desenhos de cada cor, sorteados por casa sem repetir o vizinho.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int StoneGoal = 20, StoneVariants = 8;
        const string StoneArtPath = "Assets/RoyalAves/Art/Obstacles/StoneFloor/";
        static readonly string[] StonePieces = { "stamp", "envelope", "gift", "bow", "quill" };

        // ---- ajustes (valem até a próxima recompilação)
        /// Camadas no começo, tamanho da laje na casa, força dos cacos e volumes.
        static int StoneLayers = 2;
        /// Rachando no lugar (s), queda (casas/s²), nuvens de poeira e pedrinhas de cascalho.
        static float StoneCrack = 0.07f, StoneGravity = 15f;
        static int StoneDust = 6, StoneGravel = 16;
        static float StoneFit = 1f, StoneForce = 1f, VolStoneTop = 0.45f, VolStoneLast = 0.5f;

        readonly int[,] stone = new int[Cols, Rows], stoneArt = new int[Cols, Rows];
        readonly Sprite[] stoneDark = new Sprite[StoneVariants], stoneLight = new Sprite[StoneVariants];
        readonly Texture2D[] stonePiece = new Texture2D[5];
        Sprite bitsDark, bitsLight, bitsDust;
        static double lastStoneSound = -10.0;

        void LoadStoneArt()
        {
            bitsDark = LoadSpriteAt(StoneArtPath + "cacos_escura.png"); bitsLight = LoadSpriteAt(StoneArtPath + "cacos_clara.png"); bitsDust = LoadSpriteAt(StoneArtPath + "poeira.png");
            for (var i = 0; i < StoneVariants; i++)
            {
                stoneDark[i] = LoadSpriteAt(StoneArtPath + "escura_" + i + ".png");
                stoneLight[i] = LoadSpriteAt(StoneArtPath + "clara_" + i + ".png");
            }
            for (var i = 0; i < stonePiece.Length; i++)
                stonePiece[i] = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RoyalAves/Art/Pieces/" + StonePieces[i] + ".png");
        }

        void ResetStone()
        {
            if (stoneDark[0] == null) LoadStoneArt();
            leaves.Clear(); stoneBits.Clear(); flyers.RemoveAll(f => f.kind == StoneGoal); goalLeft[StoneGoal] = 0;
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    stone[c, r] = StoneLayers; goalLeft[StoneGoal]++;
                    do stoneArt[c, r] = Random.Range(0, StoneVariants);
                    while (c > 0 && stoneArt[c - 1, r] == stoneArt[c, r] || r > 0 && stoneArt[c, r - 1] == stoneArt[c, r]);
                }
        }

        void StoneHit(int col, int row)
        {
            if (stone[col, row] <= 0) return;
            var dark = stone[col, row] == 2;
            stone[col, row]--;
            var centre = new Vector2(col + 0.5f, row + 0.5f);
            BreakSlab(centre, dark);
            if (stone[col, row] == 0) Launch(StoneGoal, centre, 0.05f);
            // várias quebrando juntas tocam uma vez só
            var now = EditorApplication.timeSinceStartup;
            if (now - lastStoneSound < 0.07) return;
            lastStoneSound = now;
            Sfx(SndCrumble, dark ? VolStoneTop : VolStoneLast, Random.Range(0.95f, 1.05f) * (dark ? 1.25f : 1.05f));
        }

        // Quebra: a laje racha no lugar (StoneCrack s), depois os blocos saltam, tombam em 3D e caem, com cascalho e poeira.
        // Os blocos são pedras com espessura renderizadas no Blender: cacos_escura/clara.png, uma pedra por linha (10 da
        // laje e 4 de cascalho) e 24 quadros de giro por linha; no quadro 0 os 10 blocos remontam a laje.
        sealed class StoneBit { public Vector2 origin, off, speed; public float start, life, rise, size, spin, frame; public int row; public bool dark, dust; }
        readonly List<StoneBit> stoneBits = new List<StoneBit>();
        const int BitFrames = 24, BitRows = 14, BitBig = 10;
        const float BitCell = 0.52f;      // lado de um quadro da folha, em casas
        /// Centro de cada bloco na laje, em casas (a partir do meio, y para baixo).
        static readonly Vector2[] BitAt =
        {
            new Vector2(-0.345f, -0.308f), new Vector2(-0.039f, -0.371f), new Vector2(0.312f, -0.334f), new Vector2(-0.363f, 0.049f), new Vector2(-0.110f, -0.045f),
            new Vector2(0.141f, -0.108f), new Vector2(0.375f, 0f), new Vector2(-0.257f, 0.332f), new Vector2(0.051f, 0.279f), new Vector2(0.321f, 0.333f)
        };

        void BreakSlab(Vector2 centre, bool dark)
        {
            stoneBits.RemoveAll(b => clock - b.start >= b.life);
            // ponto da pancada: um pouco fora do meio, para a pedra não abrir igual todas as vezes
            var blow = Random.insideUnitCircle * 0.15f;
            for (var i = 0; i < StoneDust; i++)
            {
                var way = Random.insideUnitCircle;
                stoneBits.Add(new StoneBit
                {
                    dust = true, dark = dark, origin = centre, off = way * 0.3f, speed = way * 0.55f + new Vector2(0f, -0.12f),
                    start = clock + StoneCrack * 0.6f, life = Random.Range(0.55f, 0.9f), size = Random.Range(0.75f, 1.15f), row = Random.Range(0, 4), spin = Random.Range(-35f, 35f),
                });
            }
            for (var i = 0; i < BitBig; i++)
            {
                var way = BitAt[i] - blow;
                stoneBits.Add(new StoneBit
                {
                    dark = dark, row = i, origin = centre, off = BitAt[i], size = 1f, start = clock,
                    speed = (way * Random.Range(2.6f, 4.2f) + new Vector2(Random.Range(-0.35f, 0.35f), -Random.Range(1.6f, 3f))) * StoneForce,
                    rise = Random.Range(1.6f, 3.2f), spin = Random.Range(14f, 30f) * (Random.value < 0.5f ? 1f : -1f), life = Random.Range(0.75f, 0.95f),
                });
            }
            for (var i = 0; i < StoneGravel; i++)
            {
                var way = Random.insideUnitCircle;
                stoneBits.Add(new StoneBit
                {
                    dark = dark, row = BitBig + Random.Range(0, BitRows - BitBig), origin = centre, off = way * 0.42f, size = Random.Range(0.45f, 1.1f), start = clock + StoneCrack * Random.Range(0.9f, 1.4f),
                    speed = (way * Random.Range(1.5f, 3.6f) + new Vector2(0f, -Random.Range(1f, 3.6f))) * StoneForce,
                    rise = Random.Range(1f, 3.5f), spin = Random.Range(-55f, 55f), frame = Random.Range(0, BitFrames), life = Random.Range(0.5f, 0.85f),
                });
            }
        }

        /// A pedra fica por baixo da peça: enquanto racha (e no comecinho do salto) os blocos também ficam.
        bool Under(StoneBit bit) => clock - bit.start < StoneCrack + 0.05f;

        void DrawStoneBits(Rect board, float cell, bool under)
        {
            if (Event.current.type != EventType.Repaint || stoneBits.Count == 0) return;
            foreach (var bit in stoneBits) if (bit.dust && !under) DrawDust(bit, board, cell);
            foreach (var bit in stoneBits) if (!bit.dust && bit.row < BitBig && under == Under(bit)) DrawBit(bit, board, cell);
            foreach (var bit in stoneBits) if (!bit.dust && bit.row >= BitBig && !under) DrawBit(bit, board, cell);
        }

        void DrawBit(StoneBit bit, Rect board, float cell)
        {
            var sheet = bit.dark ? bitsDark : bitsLight;
            var age = clock - bit.start;
            if (sheet == null || age < 0f || age >= bit.life) return;
            // rachando: os blocos só se afastam um pouquinho; soltos: velocidade, gravidade e giro
            var open = Mathf.Clamp01(age / Mathf.Max(0.01f, StoneCrack)); var t = Mathf.Max(0f, age - StoneCrack);
            var at = bit.origin + bit.off * (1f + 0.09f * open) + bit.speed * t + new Vector2(0f, StoneGravity * 0.5f * t * t);
            var height = Mathf.Max(0f, bit.rise * t - 5f * t * t);      // salta na direção da câmera
            var end = Mathf.Clamp01((age / bit.life - 0.72f) / 0.28f);
            var size = BitCell * bit.size * (1f + height * 0.55f) * (1f - 0.45f * end) * cell;
            var frame = Mathf.FloorToInt(Mathf.Repeat(bit.frame + bit.spin * t, BitFrames)) % BitFrames;
            var uv = new Rect((float)frame / BitFrames, 1f - (bit.row + 1f) / BitRows, 1f / BitFrames, 1f / BitRows);
            var p = new Vector2(board.x + at.x * cell, board.y + at.y * cell);
            var before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 1f - end * end);
            GUI.DrawTextureWithTexCoords(new Rect(p.x - size * 0.5f, p.y - size * 0.5f, size, size), sheet.texture, uv);
            GUI.color = before;
        }

        void DrawDust(StoneBit bit, Rect board, float cell)
        {
            var age = clock - bit.start;
            if (bitsDust == null || age < 0f || age >= bit.life) return;
            var u = age / bit.life; var ease = 1f - (1f - u) * (1f - u) * (1f - u);
            var at = bit.origin + bit.off + bit.speed * ease;
            var size = bit.size * Mathf.Lerp(0.5f, 1.25f, ease) * cell;
            var p = new Vector2(board.x + at.x * cell, board.y + at.y * cell);
            var tint = bit.dark ? new Color(0.62f, 0.62f, 0.70f) : new Color(0.90f, 0.91f, 0.95f);
            tint.a = 0.8f * Mathf.Clamp01(u * 10f) * (1f - u) * (1f - u);
            var before = GUI.color; var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(bit.spin * ease, p);
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(p.x - size * 0.5f, p.y - size * 0.5f, size, size), bitsDust.texture, new Rect(bit.row * 0.25f, 0f, 0.25f, 1f));
            GUI.color = before; GUI.matrix = matrix;
        }

        bool HasStone(int c, int r) => c >= 0 && r >= 0 && c < Cols && r < Rows && stone[c, r] > 0;

        void DrawStone(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    if (stone[c, r] <= 0) continue;
                    var box = new Rect(board.x + c * cell, board.y + r * cell, cell, cell);
                    var art = (stone[c, r] == 2 ? stoneDark : stoneLight)[stoneArt[c, r]];
                    if (art == null) continue;
                    var size = cell * StoneFit;
                    GUI.DrawTexture(new Rect(box.center.x - size * 0.5f, box.center.y - size * 0.5f, size, size), art.texture, ScaleMode.StretchToFill);
                }
            DrawStoneBits(board, cell, true);
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    var art = stonePiece[pieceColor[c, r]];
                    if (art == null) continue;
                    GUI.DrawTexture(FitBox(new Vector2(board.x + (c + 0.5f) * cell, board.y + (r + 0.5f) * cell), cell * 0.8f, (float)art.width / Mathf.Max(1, art.height)), art, ScaleMode.StretchToFill);
                }
            DrawStoneBits(board, cell, false);
            DrawGoal(StoneGoal, cell); DrawFlyers(StoneGoal, board, cell);
            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            if (e.type == EventType.MouseDown && e.button == 0 && over.x >= 0 && over.y >= 0 && over.x < Cols && over.y < Rows && stone[over.x, over.y] > 0)
            { StoneHit(over.x, over.y); e.Use(); Repaint(); }
        }

        /// Monta o tabuleiro para foto: miolo limpo, algumas casas na clara e cacos no ar ("age" s depois do golpe). Sem som.
        public void PoseStone(float age)
        {
            var mute = MuteSfx; MuteSfx = true;
            ResetStone();
            for (var c = 3; c < 5; c++) for (var r = 3; r < 5; r++) { StoneHit(c, r); StoneHit(c, r); }
            stoneBits.Clear();
            StoneHit(3, 2); StoneHit(4, 2); StoneHit(2, 3); StoneHit(5, 4); StoneHit(6, 6); StoneHit(1, 6); StoneHit(1, 6);
            foreach (var bit in stoneBits) bit.start -= age;
            MuteSfx = mute;
            Repaint();
        }

        void StonePanel()
        {
            EditorGUILayout.LabelField("Pedra", EditorStyles.miniBoldLabel);
            EditorGUILayout.HelpBox("Fica por baixo da peça e preenche a casa inteira. A laje escura quebra e mostra a clara; o segundo golpe tira a clara.\nClique numa casa: golpe.", MessageType.None);
            var layers = GUILayout.SelectionGrid(StoneLayers - 1, new[] { "Só a clara", "Escura e clara" }, 2) + 1;
            if (layers != StoneLayers) { StoneLayers = layers; ResetStone(); }
            if (GUILayout.Button("Golpe em todas"))
                for (var c = 0; c < Cols; c++) for (var r = 0; r < Rows; r++) StoneHit(c, r);
            if (GUILayout.Button("Recomeçar")) ResetStone();
            EditorGUILayout.Space();
            StoneFit = EditorGUILayout.Slider("Tamanho na casa", StoneFit, 0.9f, 1.05f);
            StoneForce = EditorGUILayout.Slider("Força dos cacos", StoneForce, 0.3f, 2f);
            StoneCrack = EditorGUILayout.Slider("Rachando (s)", StoneCrack, 0f, 0.25f);
            StoneGravity = EditorGUILayout.Slider("Queda", StoneGravity, 5f, 30f);
            StoneGravel = EditorGUILayout.IntSlider("Cascalho", StoneGravel, 0, 40);
            StoneDust = EditorGUILayout.IntSlider("Poeira", StoneDust, 0, 14);
            VolStoneTop = SfxSlider("Som da escura", VolStoneTop, SndCrumble);
            VolStoneLast = SfxSlider("Som da clara", VolStoneLast, SndCrumble);
            if (stoneDark[0] == null)
            {
                EditorGUILayout.HelpBox("Arte não encontrada em " + StoneArtPath + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadStoneArt();
            }
        }
    }
}
