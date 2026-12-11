// Royal Magic/Blockers, aba Only Boosters (runa): mesmo brilho, mesma fumaça e mesmos pedaços do jogo (RuneVisuals).
using System.Collections.Generic;
using RoyalAves.Effects;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int RuneGoal = 9;
        static readonly string[] RuneShape = { "........", ".R....R.", "..R..R..", "...RR...", "...RR...", "..R..R..", ".R....R.", "........" };
        sealed class RuneShard { public Vector2 at, speed; public float spin, angle, age; public int piece; }
        sealed class RuneFlash { public Vector2 at; public float age; }
        readonly bool[,] runes = new bool[Cols, Rows];
        readonly RuneSmoke[,] runeSmoke = new RuneSmoke[Cols, Rows];
        readonly float[,] runeFlare = new float[Cols, Rows];
        readonly List<RuneShard> runeShards = new List<RuneShard>();
        readonly List<RuneFlash> runeFlashes = new List<RuneFlash>();
        Vector2Int runeHover = new Vector2Int(-1, -1);
        Material runeLight, runeDraw, runeGlow;

        void ResetRune()
        {
            runeShards.Clear(); runeFlashes.Clear(); flyers.RemoveAll(f => f.kind == RuneGoal);
            goalLeft[RuneGoal] = 0; runeHover = new Vector2Int(-1, -1);
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    runes[c, r] = RuneShape[r][c] == 'R'; runeFlare[c, r] = 0f;
                    runeSmoke[c, r] = new RuneSmoke();
                    for (var i = 0; i < 30; i++) runeSmoke[c, r].Tick(0.05f, RuneArt.SmokeRate);
                    if (runes[c, r]) goalLeft[RuneGoal]++;
                }
        }

        void ReleaseRune()
        {
            if (runeLight != null) DestroyImmediate(runeLight);
            if (runeDraw != null) DestroyImmediate(runeDraw);
            if (runeGlow != null) DestroyImmediate(runeGlow);
        }

        void TickRune(float dt)
        {
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    if (!runes[c, r] || runeSmoke[c, r] == null) continue;
                    runeSmoke[c, r].Tick(dt, RuneArt.SmokeRate);
                    runeFlare[c, r] = Mathf.Max(0f, runeFlare[c, r] - dt / Mathf.Max(0.05f, RuneArt.FlareSeconds));
                }
            for (var i = runeFlashes.Count - 1; i >= 0; i--) { runeFlashes[i].age += dt; if (runeFlashes[i].age >= 0.25f) runeFlashes.RemoveAt(i); }
            for (var i = runeShards.Count - 1; i >= 0; i--)
            {
                var shard = runeShards[i]; shard.age += dt;
                if (shard.age < 0f) continue;
                if (shard.age >= RuneArt.ShardLife) { runeShards.RemoveAt(i); continue; }
                // casas por segundo, y para cima no jogo: aqui a tela cresce para baixo
                shard.speed.y -= RuneArt.Gravity * dt;
                shard.at += new Vector2(shard.speed.x, -shard.speed.y) * dt;
                shard.angle += shard.spin * dt;
            }
        }

        void RuneTouch(int col, int row)
        {
            if (!runes[col, row] || runeFlare[col, row] > 0.2f) return;
            runeFlare[col, row] = 1f;
            for (var i = 0; i < 4; i++) runeSmoke[col, row].Add(1.1f);
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.RuneTouch, 0.7f, 0.15f);
        }

        void RunePower(int col, int row)
        {
            if (!runes[col, row]) return;
            runes[col, row] = false;
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.RuneBreak);
            for (var i = 0; i < RuneArt.Pieces.Length; i++)
            {
                var middle = RuneArt.Centre(i);
                RuneArt.Throw(i, out var speed, out var spin, out var delay);
                runeShards.Add(new RuneShard
                {
                    piece = i, speed = speed, spin = spin, age = -delay,
                    at = new Vector2(col + 0.5f + (middle.x - 0.5f) * RuneArt.Fit, row + 0.5f - (middle.y - 0.5f) * RuneArt.Fit),
                });
            }
            var centre = new Vector2(col + 0.5f, row + 0.5f);
            runeFlashes.Add(new RuneFlash { at = centre });
            for (var i = 0; i < 14; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.6f, 4.4f);
                leaves.Add(new Leaf
                {
                    art = crumbArt, gravity = 12f, aspect = 1f, at = centre + Random.insideUnitCircle * 0.3f,
                    speed = new Vector2(Mathf.Cos(angle), -(Mathf.Sin(angle) * 0.7f + 1.1f)) * speed,
                    life = Random.Range(0.45f, 0.85f), size = Random.Range(0.08f, 0.17f), turn = Random.Range(-900f, 900f),
                    color = RuneArt.Wood[Random.Range(0, RuneArt.Wood.Length)],
                });
            }
            for (var i = 0; i < 12; i++)
                leaves.Add(new Leaf
                {
                    art = RuneArt.SmokeTexture(), gravity = -1.1f, aspect = 1f, at = centre + Random.insideUnitCircle * 0.3f,
                    speed = Random.insideUnitCircle * 1.6f, life = Random.Range(0.5f, 0.9f), size = Random.Range(0.35f, 0.6f),
                    turn = Random.Range(-90f, 90f), color = RuneSmoke.Tint(0, 0.7f),
                });
            Launch(RuneGoal, centre, 0.12f, RuneArt.Whole);
        }

        void DrawRune(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
            if (RuneArt.Whole == null || RuneArt.Core == null || RuneArt.Halo == null)
            {
                Note(area, "Arte não importada. Rode: Royal Aves > Elementos > Runa > Preparar runa.");
                return;
            }

            var side = cell * RuneArt.Fit;
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    if (!runes[c, r]) continue;
                    var rect = new Rect(board.x + (c + 0.5f) * cell - side * 0.5f, board.y + (r + 0.5f) * cell - side * 0.5f, side, side);
                    var phase = (c * 0.37f + r * 0.61f) % 1f;
                    var pulse = RuneArt.Pulse(clock, phase);
                    Shade(rect, RuneArt.Whole);
                    GUI.DrawTexture(rect, RuneArt.Whole.texture, ScaleMode.StretchToFill);
                    RuneCore(rect, pulse, runeFlare[c, r], phase);
                    RuneHalo(rect, RuneArt.HaloColor(pulse, runeFlare[c, r]));
                }

            // fumaça por cima de todas as runas
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Cols; c++)
                {
                    if (!runes[c, r]) continue;
                    foreach (var puff in runeSmoke[c, r].Puffs)
                    {
                        RuneSmoke.Pose(puff, out var at, out var size, out var alpha, out var turn);
                        var centre = new Vector2(board.x + (c + 0.5f + at.x) * cell, board.y + (r + 0.5f - at.y) * cell);
                        RuneQuad(puff.kind, centre, size * cell, turn, RuneSmoke.Tint(puff.kind, alpha));
                    }
                }
            var tint = GUI.color;
            foreach (var flash in runeFlashes)
            {
                var u = flash.age / 0.25f; var size = cell * (1.1f + u);
                var color = Color.Lerp(RuneArt.Glow, Color.white, 0.5f); color.a = 1f - u;
                GUI.color = color;
                GUI.DrawTexture(new Rect(board.x + flash.at.x * cell - size * 0.5f, board.y + flash.at.y * cell - size * 0.5f, size, size), RuneArt.SmokeTexture(), ScaleMode.StretchToFill);
            }
            GUI.color = tint;

            DrawRuneShards(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(RuneGoal, cell);
            DrawFlyers(RuneGoal, board, cell);

            var e = Event.current;
            var over = new Vector2Int(-1, -1);
            if (board.Contains(e.mousePosition))
                over = new Vector2Int(Mathf.Clamp((int)((e.mousePosition.x - board.x) / cell), 0, Cols - 1), Mathf.Clamp((int)((e.mousePosition.y - board.y) / cell), 0, Rows - 1));
            if (e.type == EventType.MouseDown && e.button == 0 && over.x >= 0) { RunePower(over.x, over.y); e.Use(); Repaint(); }
            else if (e.type == EventType.MouseMove && over != runeHover)
            {
                runeHover = over;
                if (over.x >= 0) RuneTouch(over.x, over.y);
            }
        }

        // letra acesa, com o mesmo material do jogo
        void RuneCore(Rect rect, float pulse, float flare, float phase)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (runeGlow == null) runeGlow = RuneArt.GlowMaterial();
            runeGlow.mainTexture = RuneArt.Core.texture;
            runeGlow.SetColor("_Color", RuneArt.Glow); runeGlow.SetColor("_Hot", RuneArt.Hot);
            runeGlow.SetVector("_Glow", RuneArt.GlowValues(pulse, flare, clock, phase));
            runeGlow.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.TexCoord2(0f, 1f); GL.Vertex3(rect.xMin, rect.yMin, 0f);
            GL.TexCoord2(1f, 1f); GL.Vertex3(rect.xMax, rect.yMin, 0f);
            GL.TexCoord2(1f, 0f); GL.Vertex3(rect.xMax, rect.yMax, 0f);
            GL.TexCoord2(0f, 0f); GL.Vertex3(rect.xMin, rect.yMax, 0f);
            GL.End();
        }

        // névoa (pintada) ou luz (clareia), girada em volta do meio
        void RuneQuad(int kind, Vector2 centre, Vector2 size, float turn, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Material material;
            if (RuneSmoke.Lit(kind))
            {
                if (runeLight == null) runeLight = RuneArt.LightMaterial();
                material = runeLight; material.SetColor("_Color", color);
            }
            else
            {
                if (runeDraw == null) runeDraw = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
                material = runeDraw;
            }
            material.mainTexture = RuneSmoke.Texture(kind);
            material.SetPass(0);
            var spin = Quaternion.Euler(0f, 0f, -turn);
            Vector2 x = spin * new Vector3(size.x * 0.5f, 0f, 0f), y = spin * new Vector3(0f, size.y * 0.5f, 0f);
            GL.Begin(GL.QUADS);
            GL.Color(color);
            GL.TexCoord2(0f, 1f); GL.Vertex3(centre.x - x.x - y.x, centre.y - x.y - y.y, 0f);
            GL.TexCoord2(1f, 1f); GL.Vertex3(centre.x + x.x - y.x, centre.y + x.y - y.y, 0f);
            GL.TexCoord2(1f, 0f); GL.Vertex3(centre.x + x.x + y.x, centre.y + x.y + y.y, 0f);
            GL.TexCoord2(0f, 0f); GL.Vertex3(centre.x - x.x + y.x, centre.y - x.y + y.y, 0f);
            GL.End();
        }

        // brilho em "screen", como no jogo: clareia a madeira em volta da letra
        void RuneHalo(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (runeLight == null) runeLight = RuneArt.LightMaterial();
            runeLight.mainTexture = RuneArt.Halo.texture;
            runeLight.SetColor("_Color", color);
            runeLight.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.TexCoord2(0f, 1f); GL.Vertex3(rect.xMin, rect.yMin, 0f);
            GL.TexCoord2(1f, 1f); GL.Vertex3(rect.xMax, rect.yMin, 0f);
            GL.TexCoord2(1f, 0f); GL.Vertex3(rect.xMax, rect.yMax, 0f);
            GL.TexCoord2(0f, 0f); GL.Vertex3(rect.xMin, rect.yMax, 0f);
            GL.End();
        }

        void DrawRuneShards(Rect board, float cell)
        {
            if (Event.current.type != EventType.Repaint || runeShards.Count == 0) return;
            if (runeDraw == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                runeDraw = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            runeDraw.mainTexture = RuneArt.Whole.texture;
            runeDraw.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            foreach (var shard in runeShards)
            {
                if (shard.age < 0f) continue;
                var outline = RuneArt.Pieces[shard.piece]; var middle = RuneArt.Centre(shard.piece);
                var alpha = 1f - Mathf.Clamp01((shard.age / RuneArt.ShardLife - 0.65f) / 0.35f);
                var at = board.position + shard.at * cell;
                var turn = Quaternion.Euler(0f, 0f, -shard.angle);
                for (var edge = 0; edge < outline.Length; edge++)
                    foreach (var point in new[] { middle, outline[edge], outline[(edge + 1) % outline.Length] })
                    {
                        var local = point - middle;
                        var screen = turn * new Vector3(local.x, -local.y, 0f) * (cell * RuneArt.Fit);
                        GL.Color(new Color(1f, 1f, 1f, alpha));
                        GL.TexCoord2(point.x, point.y);
                        GL.Vertex3(at.x + screen.x, at.y + screen.y, 0f);
                    }
            }
            GL.End();
        }

        void RunePanel()
        {
            EditorGUILayout.LabelField("Runa (só power-up quebra)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Passe o mouse: a letra acende. Clique: um power-up acerta a runa. Combinação ao lado não faz nada.", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetRune();
            EditorGUILayout.Space();
            RuneArt.Glow = EditorGUILayout.ColorField("Cor da magia", RuneArt.Glow);
            RuneArt.Hot = EditorGUILayout.ColorField("Cor do miolo", RuneArt.Hot);
            RuneArt.SmokeBody = EditorGUILayout.ColorField("Fumaça: névoa", RuneArt.SmokeBody);
            RuneArt.SmokeWisp = EditorGUILayout.ColorField("Fumaça: fios de luz", RuneArt.SmokeWisp);
            RuneArt.Fit = EditorGUILayout.Slider("Tamanho na casa", RuneArt.Fit, 0.7f, 1.15f);
            RuneArt.PulseSeconds = EditorGUILayout.Slider("Pulsação (s)", RuneArt.PulseSeconds, 0.6f, 5f);
            RuneArt.CoreMin = EditorGUILayout.Slider("Letra: mínimo", RuneArt.CoreMin, 0f, 1f);
            RuneArt.CoreMax = EditorGUILayout.Slider("Letra: máximo", RuneArt.CoreMax, 0f, 1f);
            RuneArt.HaloMin = EditorGUILayout.Slider("Brilho: mínimo", RuneArt.HaloMin, 0f, 1f);
            RuneArt.HaloMax = EditorGUILayout.Slider("Brilho: máximo", RuneArt.HaloMax, 0f, 1f);
            EditorGUILayout.Space();
            RuneArt.SmokeRate = EditorGUILayout.Slider("Fumaça: quantidade", RuneArt.SmokeRate, 0f, 16f);
            RuneArt.SmokeRise = EditorGUILayout.Slider("Fumaça: altura", RuneArt.SmokeRise, 0.1f, 1.4f);
            RuneArt.SmokeSize = EditorGUILayout.Slider("Fumaça: tamanho", RuneArt.SmokeSize, 0.08f, 0.5f);
            RuneArt.SmokeAlpha = EditorGUILayout.Slider("Fumaça: opacidade", RuneArt.SmokeAlpha, 0f, 1f);
            EditorGUILayout.HelpBox("Os ajustes valem no jogo, mas voltam ao padrão na próxima recompilação. Me passe os valores que ficarem bons para eu gravar no código.", MessageType.Info);
        }
    }
}
