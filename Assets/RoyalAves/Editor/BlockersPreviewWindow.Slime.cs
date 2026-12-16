// Royal Magic/Blockers, aba Upper Layer > Slime: a massa de slime (o mesmo shader e a mesma máscara do jogo) num
// tabuleiro de mentira. Clicar numa casa coberta destrói (o mesmo estouro do jogo, a onda e o som); passar o mouse
// solta a onda menor; clicar numa casa vazia cobre de novo.
using System.Collections.Generic;
using RoyalAves.Effects;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int SlimeGoal = 8, SlimeWaves = 4;
        static readonly string[] UpperKinds = { "Folhagem", "Slime", "Cera" };
        static readonly string[] SlimeShape = { "........", ".SSSSSS.", ".SSSSSS.", ".SSSSSS.", ".SSSSSS.", ".SSS.SS.", "..SS..S.", "........" };

        sealed class Popping { public SlimeBurst model; public int col, row; }

        int upperKind = 1;
        Vector2 slimeScroll;
        Sprite slimeGoalArt;
        readonly bool[,] slimed = new bool[Cols, Rows];
        readonly List<Popping> popping = new List<Popping>();
        readonly Vector4[] slimeWave = new Vector4[SlimeWaves];
        readonly float[] slimeWaveAge = { -1f, -1f, -1f, -1f };
        readonly float[] slimeWaveGain = new float[SlimeWaves];
        Material slimeMass, slimeGel;
        Texture2D slimeShapeMask;
        int[,] slimeGroups;
        bool slimeDirty = true;
        Vector2Int slimeHover = new Vector2Int(-1, -1);
        double slimeHoverAt;

        void LoadSlimeArt() => slimeGoalArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RoyalAves/Art/Obstacles/Moss/moss-objective.png");

        void ResetSlime()
        {
            popping.Clear(); flyers.RemoveAll(f => f.kind == SlimeGoal);
            var count = 0;
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    slimed[c, r] = SlimeShape[r][c] == 'S';
                    if (slimed[c, r]) count++;
                }
            goalLeft[SlimeGoal] = count;
            for (var i = 0; i < SlimeWaves; i++) { slimeWaveAge[i] = -1f; slimeWave[i] = Vector4.zero; }
            slimeDirty = true;
        }

        void ReleaseSlime()
        {
            if (slimeMass != null) DestroyImmediate(slimeMass);
            if (slimeGel != null) DestroyImmediate(slimeGel);
            if (slimeShapeMask != null) DestroyImmediate(slimeShapeMask);
        }

        // Posição na conta do shader: casas da máscara (com a folga), y para cima.
        static Vector2 SlimeSpot(int col, int row) => new Vector2(col + 1.5f, Rows - row + 0.5f);

        void SlimeWave(Vector2 origin, float gain)
        {
            var slot = 0;
            for (var i = 0; i < SlimeWaves; i++)
            {
                if (slimeWaveAge[i] < 0f) { slot = i; break; }
                if (slimeWaveAge[i] > slimeWaveAge[slot]) slot = i;
            }
            slimeWave[slot] = new Vector4(origin.x, origin.y, 0f, 0f);
            slimeWaveAge[slot] = 0f; slimeWaveGain[slot] = gain;
        }

        void SlimeHit(int col, int row)
        {
            slimed[col, row] = false; slimeDirty = true;
            popping.Add(new Popping { model = new SlimeBurst(Vector2.zero), col = col, row = row });
            SlimeWave(SlimeSpot(col, row), 1f);
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.SlimePop);
            Launch(SlimeGoal, new Vector2(col + 0.5f, row + 0.5f), SlimeBurst.Swell + 0.05f);
        }

        void TickSlime(float dt)
        {
            for (var i = popping.Count - 1; i >= 0; i--)
                if (!popping[i].model.Step(dt)) popping.RemoveAt(i);
            var life = Mathf.Max(0.1f, SlimeOverlay.WaveSeconds);
            for (var i = 0; i < SlimeWaves; i++)
            {
                if (slimeWaveAge[i] < 0f) { slimeWave[i].w = 0f; continue; }
                slimeWaveAge[i] += dt;
                var k = slimeWaveAge[i] / life;
                if (k >= 1f) { slimeWaveAge[i] = -1f; slimeWave[i].w = 0f; continue; }
                slimeWave[i].z = slimeWaveAge[i];
                slimeWave[i].w = Mathf.Clamp01(slimeWaveAge[i] / 0.06f) * Mathf.Pow(1f - k, 0.8f) * slimeWaveGain[i];
            }
        }

        void SlimePanel()
        {
            EditorGUILayout.LabelField("Slime (Upper Layer)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Cobre a casa e prende a peça. Sai com um golpe.\nClique no slime: destrói. Casa vazia: cobre de novo. Passe o mouse: onda menor.", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetSlime();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Estouro", EditorStyles.boldLabel);
            SlimeBurst.Swell = EditorGUILayout.Slider("Tempo inchando (s)", SlimeBurst.Swell, 0f, 0.35f);
            SlimeBurst.SwellScale = EditorGUILayout.Slider("Quanto incha", SlimeBurst.SwellScale, 1f, 1.6f);
            SlimeBurst.Force = EditorGUILayout.Slider("Força", SlimeBurst.Force, 0.3f, 2f);
            SlimeBurst.Globs = EditorGUILayout.IntSlider("Gotas grandes", SlimeBurst.Globs, 0, 16);
            SlimeBurst.Drops = EditorGUILayout.IntSlider("Respingos", SlimeBurst.Drops, 0, 30);
            SlimeBurst.Bubbles = EditorGUILayout.IntSlider("Bolhas", SlimeBurst.Bubbles, 0, 10);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Onda", EditorStyles.boldLabel);
            SlimeOverlay.WaveSpeed = EditorGUILayout.Slider("Velocidade (casas/s)", SlimeOverlay.WaveSpeed, 1f, 15f);
            SlimeOverlay.WaveLength = EditorGUILayout.Slider("Comprimento (casas)", SlimeOverlay.WaveLength, 0.4f, 4f);
            SlimeOverlay.WavePush = EditorGUILayout.Slider("Empurrão (casa)", SlimeOverlay.WavePush, 0f, 0.25f);
            SlimeOverlay.WaveShine = EditorGUILayout.Slider("Brilho da crista", SlimeOverlay.WaveShine, 0f, 1.5f);
            SlimeOverlay.WaveSeconds = EditorGUILayout.Slider("Duração (s)", SlimeOverlay.WaveSeconds, 0.4f, 4f);
            SlimeOverlay.HoverWave = EditorGUILayout.Slider("Força no toque", SlimeOverlay.HoverWave, 0f, 1f);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Os ajustes valem no jogo, mas voltam ao padrão na próxima recompilação. Me passe os valores que ficarem bons para eu gravar no código.", MessageType.Info);
        }

        void DrawSlimeBoard(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    var rect = new Rect(board.x + c * cell, board.y + r * cell, cell, cell);
                    EditorGUI.DrawRect(rect, (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
                    var piece = portalPieces != null ? portalPieces[(c * 3 + r * 5 + c * r) % portalPieces.Length] : null;
                    if (piece != null) GUI.DrawTexture(new Rect(rect.x + cell * 0.08f, rect.y + cell * 0.08f, cell * 0.84f, cell * 0.84f), piece, ScaleMode.ScaleToFit);
                }

            if (Event.current.type == EventType.Repaint) DrawSlimeLayers(board, cell);
            DrawGoal(SlimeGoal, cell); DrawFlyers(SlimeGoal, board, cell);

            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            var inside = over.x >= 0 && over.y >= 0 && over.x < Cols && over.y < Rows;
            if (e.type == EventType.MouseDown && inside)
            {
                if (slimed[over.x, over.y] && e.button == 0) SlimeHit(over.x, over.y);
                else if (!slimed[over.x, over.y]) { slimed[over.x, over.y] = true; goalLeft[SlimeGoal]++; slimeDirty = true; }
                e.Use(); Repaint();
            }
            else if (e.type == EventType.MouseMove && SlimeOverlay.HoverWave > 0f)
            {
                if (!inside || !slimed[over.x, over.y]) slimeHover = new Vector2Int(-1, -1);
                else if (over != slimeHover && EditorApplication.timeSinceStartup - slimeHoverAt > 0.08f)
                {
                    slimeHover = over; slimeHoverAt = EditorApplication.timeSinceStartup;
                    SlimeWave(SlimeSpot(over.x, over.y), SlimeOverlay.HoverWave);
                }
            }
        }

        void DrawSlimeLayers(Rect board, float cell)
        {
            if (slimeMass == null) slimeMass = SlimeOverlay.NewMaterial();
            if (slimeGel == null) slimeGel = SlimeOverlay.NewMaterial();
            if (slimeMass == null || slimeGel == null) return;
            if (slimeDirty || slimeShapeMask == null)
            {
                slimeDirty = false;
                var occupied = new bool[Cols + 2, Rows + 2];
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++) occupied[c + 1, Rows - r] = slimed[c, r];
                slimeShapeMask = SlimeOverlay.BuildMask(occupied, SlimeOverlay.PixelsPerCell, slimeShapeMask, Vector2.zero);
                slimeGroups = SlimeOverlay.Groups(occupied);
            }
            slimeMass.SetTexture("_Mask", slimeShapeMask);
            slimeMass.SetVector("_Grid", new Vector4(Cols + 2, Rows + 2, 0f, 0f));
            slimeMass.SetVector("_WaveParams", new Vector4(SlimeOverlay.WaveSpeed, SlimeOverlay.WaveLength, SlimeOverlay.WavePush, SlimeOverlay.WaveShine));
            slimeMass.SetVectorArray("_Waves", slimeWave);
            var reach = Vector4.zero;
            for (var i = 0; i < SlimeWaves; i++)
                if (slimeWaveAge[i] >= 0f) reach[i] = SlimeOverlay.Reach(slimeGroups, new Vector2(slimeWave[i].x, slimeWave[i].y));
            slimeMass.SetVector("_WaveReach", reach);
            SlimeQuad(slimeMass, new Rect(board.x - cell, board.y - cell, (Cols + 2) * cell, (Rows + 2) * cell));

            // poças e anéis, depois o gel inchando, depois o que voa
            foreach (var pop in popping) DrawSlimeBits(board, cell, pop, true);
            foreach (var pop in popping)
            {
                var scale = pop.model.Blob(out var alpha);
                if (alpha <= 0f) continue;
                slimeGel.SetTexture("_Mask", SlimeBurst.BlobMask());
                slimeGel.SetVector("_Grid", new Vector4(3f, 3f, pop.col, Rows - pop.row - 1));
                slimeGel.SetFloat("_Alpha", alpha);
                var centre = board.position + new Vector2(pop.col + 0.5f, pop.row + 0.5f) * cell;
                var size = scale * (3f * cell);
                SlimeQuad(slimeGel, new Rect(centre - size * 0.5f, size));
            }
            foreach (var pop in popping) DrawSlimeBits(board, cell, pop, false);
        }

        void DrawSlimeBits(Rect board, float cell, Popping pop, bool underneath)
        {
            var centre = board.position + new Vector2(pop.col + 0.5f, pop.row + 0.5f) * cell;
            foreach (var bit in pop.model.Bits)
            {
                if (!bit.Visible || (bit.kind == SlimeBurst.Kind.Splat || bit.kind == SlimeBurst.Kind.Ring) != underneath) continue;
                var texture = SlimeBurst.Texture(bit.kind);
                if (texture == null) continue;
                var at = centre + new Vector2(bit.at.x, -bit.at.y) * cell;
                var size = bit.scale * cell;
                var matrix = GUI.matrix; var before = GUI.color;
                GUIUtility.RotateAroundPivot(-bit.turn, at);
                GUI.color = bit.color;
                GUI.DrawTexture(new Rect(at - size * 0.5f, size), texture, ScaleMode.StretchToFill);
                GUI.matrix = matrix; GUI.color = before;
            }
        }

        // Retângulo desenhado com o shader do slime (ele usa a própria máscara, não _MainTex).
        static void SlimeQuad(Material material, Rect rect)
        {
            material.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.TexCoord2(0f, 1f); GL.Vertex3(rect.xMin, rect.yMin, 0f);
            GL.TexCoord2(1f, 1f); GL.Vertex3(rect.xMax, rect.yMin, 0f);
            GL.TexCoord2(1f, 0f); GL.Vertex3(rect.xMax, rect.yMax, 0f);
            GL.TexCoord2(0f, 0f); GL.Vertex3(rect.xMin, rect.yMax, 0f);
            GL.End();
        }
    }
}
