// Royal Magic/Blockers, aba Layered > Bússola (antigo vaso): o mesmo balanço (VaseLayer.RockPose), os mesmos recortes e o mesmo lançamento
// dos cacos do jogo (VaseShards.Pieces / Throw), num tabuleiro de mentira. Clique = golpe; passar o mouse = toque.
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int VaseGoal = 3;
        static readonly string[] LayeredKinds = { "Arbusto", "Bússola", "Caixote", "Poções", "Caixote cor", "Unicórnio", "Sarcófago", "Livros" };
        static readonly string[] VaseShape = { "........", "........", "..V..V..", "...VV...", "...VV...", "..V..V..", "........", "V......V" };

        sealed class Shard { public int piece; public Vector2 at, speed; public float spin, angle, age; }

        int layeredKind;
        Sprite vaseWhole, vaseCracked; Texture2D crumbArt;
        readonly int[,] vaseHits = new int[Cols, Rows];
        readonly float[,] vaseRockAt = new float[Cols, Rows], vaseRockAngle = new float[Cols, Rows], vaseRockSeconds = new float[Cols, Rows], vaseRockSquash = new float[Cols, Rows];
        readonly List<Shard> shards = new List<Shard>();
        Vector2Int vaseHover = new Vector2Int(-1, -1);

        void LoadVaseArt()
        {
            vaseWhole = VaseTools.Whole; vaseCracked = VaseTools.Cracked;
            if (crumbArt == null) crumbArt = BlockerBits.CrumbTexture();
        }

        void ResetVase()
        {
            leaves.Clear(); shards.Clear(); flyers.RemoveAll(f => f.kind == VaseGoal); goalLeft[VaseGoal] = 0; vaseHover = new Vector2Int(-1, -1);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    vaseHits[c, r] = VaseShape[r][c] == 'V' ? 0 : VaseLayer.Hits; vaseRockAt[c, r] = -10f;
                    if (VaseShape[r][c] == 'V') goalLeft[VaseGoal]++;
                }
        }

        void TickVase(float dt)
        {
            for (var i = shards.Count - 1; i >= 0; i--)
            {
                var shard = shards[i]; shard.age += dt;
                if (shard.age < 0f) continue;
                if (shard.age >= VaseShards.Life) { shards.RemoveAt(i); continue; }
                // casas por segundo, y para cima no jogo: aqui a tela cresce para baixo
                shard.speed.y -= VaseShards.Gravity * dt;
                shard.at += new Vector2(shard.speed.x, -shard.speed.y) * dt;
                shard.angle += shard.spin * dt;
            }
        }

        void VaseRock(int col, int row, float angle, float seconds, float squash)
        {
            vaseRockAt[col, row] = clock; vaseRockAngle[col, row] = angle * (Random.value < 0.5f ? -1f : 1f);
            vaseRockSeconds[col, row] = seconds; vaseRockSquash[col, row] = squash;
        }

        void VaseCrumbs(int col, int row, int count, float force, bool puff)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.5f, 4.2f) * force;
                leaves.Add(new Leaf
                {
                    art = crumbArt, gravity = 12f, aspect = 1f, at = new Vector2(col + 0.5f, row + 0.5f) + Random.insideUnitCircle * 0.3f,
                    speed = new Vector2(Mathf.Cos(angle), -(Mathf.Sin(angle) * 0.7f + 1.1f)) * speed,
                    life = Random.Range(0.45f, 0.85f), size = Random.Range(0.08f, 0.17f), turn = Random.Range(-900f, 900f), age = -Random.Range(0f, 0.04f),
                    color = VaseLayer.Ceramic[Random.Range(0, VaseLayer.Ceramic.Length)],
                });
            }
            if (puff) Puff(col, row, new Color(1f, 0.93f, 0.84f, 0.5f));
        }

        void VaseHit(int col, int row)
        {
            if (vaseHits[col, row] >= VaseLayer.Hits) return;
            vaseHits[col, row]++;
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            if (vaseHits[col, row] < VaseLayer.Hits)
            {
                BlockerSounds.Play(BlockerSounds.VaseCrack);
                VaseCrumbs(col, row, VaseLayer.CrackCrumbs, 0.8f, false);
                VaseRock(col, row, VaseLayer.HitAngle, VaseLayer.HitSeconds, VaseLayer.HitSquash);
                return;
            }
            BlockerSounds.Play(BlockerSounds.VaseBreak);
            // os cacos saem de onde cada recorte está na arte (a altura da arte ocupa a casa)
            var texture = vaseCracked != null ? vaseCracked.texture : null;
            float tall = VaseLayer.Fit, wide = texture != null ? tall * VaseLayer.Wide * texture.width / Mathf.Max(1f, texture.height) : tall;
            for (var i = 0; i < VaseShards.Pieces.Length; i++)
            {
                var middle = VaseShards.Centre(i);
                VaseShards.Throw(i, out var speed, out var spin, out var delay);
                shards.Add(new Shard
                {
                    piece = i, speed = speed, spin = spin, age = -delay,
                    at = new Vector2(col + 0.5f + (middle.x - 0.5f) * wide, row + 0.5f + VaseLayer.Drop - (middle.y - 0.5f) * tall),
                });
            }
            VaseCrumbs(col, row, VaseLayer.BreakCrumbs, 1.15f, true);
            Launch(VaseGoal, new Vector2(col + 0.5f, row + 0.5f), 0.12f);
        }

        void VaseTouch(int col, int row)
        {
            if (vaseHits[col, row] >= VaseLayer.Hits || clock - vaseRockAt[col, row] < vaseRockSeconds[col, row]) return;
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.VaseTouch, 0.8f, 0.15f);
            VaseRock(col, row, VaseLayer.TouchAngle, VaseLayer.TouchSeconds, 0f);
        }

        void VasePanel()
        {
            EditorGUILayout.LabelField("Bússola (Layered)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("1 casa, 2 golpes: o primeiro racha, o segundo quebra em cacos grandes (o ponteiro salta girando).\nClique numa bússola: golpe. Passe o mouse: mexe nela (balança).", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetVase();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tamanho", EditorStyles.boldLabel);
            VaseLayer.Fit = EditorGUILayout.Slider("Altura na casa", VaseLayer.Fit, 0.6f, 1.3f);
            VaseLayer.Wide = EditorGUILayout.Slider("Largura", VaseLayer.Wide, 0.8f, 1.35f);
            VaseLayer.Drop = EditorGUILayout.Slider("Descer", VaseLayer.Drop, -0.2f, 0.2f);
            EditorGUILayout.LabelField("Balanço", EditorStyles.boldLabel);
            VaseLayer.TouchAngle = EditorGUILayout.Slider("Toque: ângulo", VaseLayer.TouchAngle, 0f, 15f);
            VaseLayer.TouchSeconds = EditorGUILayout.Slider("Toque: tempo (s)", VaseLayer.TouchSeconds, 0.2f, 1.2f);
            VaseLayer.HitAngle = EditorGUILayout.Slider("Golpe: ângulo", VaseLayer.HitAngle, 0f, 20f);
            VaseLayer.HitSeconds = EditorGUILayout.Slider("Golpe: tempo (s)", VaseLayer.HitSeconds, 0.2f, 1.2f);
            VaseLayer.HitSquash = EditorGUILayout.Slider("Golpe: amassada", VaseLayer.HitSquash, 0f, 0.3f);
            VaseLayer.Swings = EditorGUILayout.Slider("Idas e voltas", VaseLayer.Swings, 1f, 5f);
            EditorGUILayout.LabelField("Quebra", EditorStyles.boldLabel);
            VaseShards.Force = EditorGUILayout.Slider("Força dos cacos", VaseShards.Force, 0.4f, 2f);
            VaseShards.Gravity = EditorGUILayout.Slider("Queda", VaseShards.Gravity, 4f, 25f);
            VaseShards.Life = EditorGUILayout.Slider("Duração (s)", VaseShards.Life, 0.4f, 1.8f);
            VaseLayer.CrackCrumbs = EditorGUILayout.IntSlider("Farelos ao rachar", VaseLayer.CrackCrumbs, 0, 20);
            VaseLayer.BreakCrumbs = EditorGUILayout.IntSlider("Farelos ao quebrar", VaseLayer.BreakCrumbs, 0, 40);
            EditorGUILayout.Space();
            if (vaseWhole == null || vaseCracked == null)
            {
                EditorGUILayout.HelpBox("Arte não importada. Rode: Royal Aves > Elementos > Bússola > Preparar bússola.", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (GUILayout.Button("Jogar fase de teste (Play)")) VaseTools.PlayTestLevel();
            EditorGUILayout.HelpBox("Os ajustes valem no jogo, mas voltam ao padrão na próxima recompilação. Me passe os valores que ficarem bons para eu gravar no código.", MessageType.Info);
        }

        void DrawVase(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));

            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    if (vaseHits[c, r] >= VaseLayer.Hits) continue;
                    var sprite = vaseHits[c, r] == 0 ? vaseWhole : vaseCracked;
                    if (sprite == null) continue;
                    var texture = sprite.texture;
                    float tall = cell * VaseLayer.Fit, wide = tall * VaseLayer.Wide * texture.width / Mathf.Max(1f, texture.height);
                    // pé do vaso: o balanço gira aqui
                    var foot = new Vector2(board.x + (c + 0.5f) * cell, board.y + (r + 0.5f + VaseLayer.Drop) * cell + tall * 0.5f);
                    float lean = 0f, press = 0f;
                    var u = (clock - vaseRockAt[c, r]) / Mathf.Max(0.05f, vaseRockSeconds[c, r]);
                    if (u >= 0f && u < 1f) VaseLayer.RockPose(u, out lean, out press);
                    press *= vaseRockSquash[c, r];
                    float w = wide * (1f + press), h = tall * (1f - press);
                    var matrix = GUI.matrix;
                    GUIUtility.RotateAroundPivot(-lean * vaseRockAngle[c, r], foot);
                    var rect = new Rect(foot.x - w * 0.5f, foot.y - h, w, h);
                    Shade(rect, sprite);
                    GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill);
                    GUI.matrix = matrix;
                }

            DrawShards(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(VaseGoal, cell);
            DrawFlyers(VaseGoal, board, cell);

            var e = Event.current;
            var over = new Vector2Int(-1, -1);
            if (board.Contains(e.mousePosition))
                over = new Vector2Int(Mathf.Clamp((int)((e.mousePosition.x - board.x) / cell), 0, Cols - 1), Mathf.Clamp((int)((e.mousePosition.y - board.y) / cell), 0, Rows - 1));
            if (e.type == EventType.MouseDown && e.button == 0 && over.x >= 0) { VaseHit(over.x, over.y); e.Use(); Repaint(); }
            else if (e.type == EventType.MouseMove && over != vaseHover)
            {
                // um toque por entrada na casa, como no jogo
                vaseHover = over;
                if (over.x >= 0) VaseTouch(over.x, over.y);
            }
        }

        // Cacos: cada recorte da arte rachada desenhado como um leque de triângulos, girando em volta do próprio meio.
        void DrawShards(Rect board, float cell)
        {
            if (Event.current.type != EventType.Repaint || shards.Count == 0 || vaseCracked == null) return;
            if (bladeMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                bladeMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            var texture = vaseCracked.texture;
            float tall = cell * VaseLayer.Fit, wide = tall * VaseLayer.Wide * texture.width / Mathf.Max(1f, texture.height);
            bladeMaterial.mainTexture = texture;
            bladeMaterial.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            foreach (var shard in shards)
            {
                if (shard.age < 0f) continue;
                var outline = VaseShards.Pieces[shard.piece]; var middle = VaseShards.Centre(shard.piece);
                var k = shard.age / VaseShards.Life;
                var alpha = 1f - Mathf.Clamp01((k - VaseShards.FadeFrom) / Mathf.Max(0.01f, 1f - VaseShards.FadeFrom));
                var centre = new Vector2(board.x + shard.at.x * cell, board.y + shard.at.y * cell);
                var turn = shard.angle * Mathf.Deg2Rad; float sin = Mathf.Sin(turn), cos = Mathf.Cos(turn);
                GL.Color(new Color(1f, 1f, 1f, alpha));
                for (var edge = 0; edge < outline.Length; edge++)
                    for (var corner = 0; corner < 3; corner++)
                    {
                        var point = corner == 0 ? middle : outline[(edge + corner - 1) % outline.Length];
                        // em pixels da tela, y para cima; o giro é anti-horário como no jogo
                        float x = (point.x - middle.x) * wide, y = (point.y - middle.y) * tall;
                        GL.TexCoord2(point.x, point.y);
                        GL.Vertex3(centre.x + x * cos - y * sin, centre.y - (x * sin + y * cos), 0f);
                    }
            }
            GL.End();
        }
    }
}
