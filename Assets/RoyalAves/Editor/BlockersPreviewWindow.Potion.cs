// Royal Magic/Blockers, aba Layered > Poções: o armário 2x2 com as mesmas posições, a mesma ordem dos pares, o mesmo
// estouro e os mesmos recortes do jogo (PotionShelfLayer / PotionShatter), num tabuleiro de mentira. Escolha o golpe
// (uma cor ou power-up) e clique num armário; passar o mouse = toque.
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int PotionGoal = 6;
        static readonly Vector2Int[] ShelfAt = { new Vector2Int(1, 1), new Vector2Int(5, 1), new Vector2Int(3, 4) };
        static readonly string[] PotionHits = { "Vermelha", "Amarela", "Verde", "Azul", "Roxa", "Power-up" };
        static readonly string[] PotionDesigns = { "Uma cor só", "Uma cor em cima e outra embaixo", "Um par de cada cor" };

        sealed class Shelf { public readonly float[] popAt = new float[PotionShelfLayer.Slots], rockAt = new float[PotionShelfLayer.Slots], angle = new float[PotionShelfLayer.Slots], seconds = new float[PotionShelfLayer.Slots]; public readonly bool[] gone = new bool[PotionShelfLayer.Slots]; public int pairs; public float leaveAt = -1f; public bool left; }
        sealed class Chunk { public Texture texture; public Vector2[] outline; public Vector2 size, at, speed; public float spin, angle, age, life; }

        Sprite cabinetArt, potionGoalArt; Sprite[] potionArt;
        Shelf[] shelves;
        readonly List<Chunk> chunks = new List<Chunk>();
        int potionHit, potionDesign;
        int shelfHover = -1;

        void LoadPotionArt()
        {
            cabinetArt = PotionShelfTools.Cabinet; potionGoalArt = PotionShelfTools.Rainbow; potionArt = PotionShelfTools.Potions;
        }

        bool PotionReady => cabinetArt != null && potionArt != null && System.Array.TrueForAll(potionArt, p => p != null);

        // Cores dos 6 lugares em cada desenho (índices de PotionShelfLayer.KindNames).
        int SlotKind(int slot)
        {
            if (potionDesign == 1) return slot < 3 ? 0 : 1;
            if (potionDesign == 2) return slot % 3 == 0 ? 0 : slot % 3 == 2 ? 3 : 2;
            return 0;
        }

        void ResetPotion()
        {
            chunks.Clear(); leaves.Clear(); flyers.RemoveAll(f => f.kind == PotionGoal); shelfHover = -1;
            shelves = new Shelf[ShelfAt.Length];
            for (var i = 0; i < shelves.Length; i++)
            {
                shelves[i] = new Shelf();
                for (var s = 0; s < PotionShelfLayer.Slots; s++) { shelves[i].popAt[s] = -1f; shelves[i].rockAt[s] = -10f; }
            }
            goalLeft[PotionGoal] = shelves.Length * PotionShelfLayer.Slots;
        }

        // Retângulo do armário e de cada poção, em casas (y para baixo, como a tela).
        Rect CabinetCells(int index)
        {
            var wide = 2f * PotionShelfLayer.Fit;
            var tall = cabinetArt != null ? wide * cabinetArt.rect.height / cabinetArt.rect.width : wide;
            var centre = new Vector2(ShelfAt[index].x + 1f, ShelfAt[index].y + 1f);
            return new Rect(centre.x - wide * 0.5f, centre.y - tall * 0.5f, wide, tall);
        }

        Rect BottleCells(int index, int slot)
        {
            var cabinet = CabinetCells(index);
            var art = potionArt[SlotKind(slot)];
            var tall = PotionShelfLayer.PotionHeight * cabinet.height;
            var wide = tall * art.rect.width / art.rect.height;
            var foot = new Vector2(cabinet.x + PotionShelfLayer.SlotX[slot % 3] * cabinet.width, cabinet.y + PotionShelfLayer.ShelfY[slot / 3] * cabinet.height);
            return new Rect(foot.x - wide * 0.5f, foot.y - tall, wide, tall);
        }

        void Chunks(Texture texture, Rect cells, Vector2[][] outlines, bool furniture, float life)
        {
            for (var i = 0; i < outlines.Length; i++)
            {
                var middle = PotionShatter.Centre(outlines[i]);
                PotionShatter.Throw(furniture, i, out var speed, out var spin, out var delay);
                chunks.Add(new Chunk
                {
                    texture = texture, outline = outlines[i], size = cells.size, speed = speed, spin = spin, age = -delay, life = life,
                    at = new Vector2(cells.x + middle.x * cells.width, cells.yMax - middle.y * cells.height),
                });
            }
        }

        void Bits(Vector2 at, int count, Color[] colors, Texture2D art, float force, float gravity, float minSize, float maxSize, float life)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.2f, 4.2f) * force;
                leaves.Add(new Leaf
                {
                    art = art, gravity = gravity, aspect = 1f, at = at + Random.insideUnitCircle * 0.15f,
                    speed = new Vector2(Mathf.Cos(angle), -(Mathf.Sin(angle) * 0.7f + 0.9f)) * speed,
                    life = life * Random.Range(0.7f, 1.2f), size = Random.Range(minSize, maxSize), turn = Random.Range(-500f, 500f), age = -Random.Range(0f, 0.04f),
                    color = colors[Random.Range(0, colors.Length)],
                });
            }
        }

        void BurstBottle(int index, int slot)
        {
            var rect = BottleCells(index, slot); var kind = SlotKind(slot); var color = PotionShatter.Liquid[kind];
            Chunks(potionArt[kind].texture, rect, PotionShatter.Bottle, false, PotionShatter.BottleLife);
            leaves.Add(new Leaf { art = dustArt, at = rect.center, gravity = 0f, aspect = 1f, grow = 0.8f, life = 0.3f, size = 0.6f, color = new Color(color.r, color.g, color.b, 0.8f) });
            Bits(rect.center, PotionShatter.Drops, new[] { color, Color.Lerp(color, Color.white, 0.3f) }, PotionShatter.DropTexture(), 1f, 12f, 0.06f, 0.15f, 0.6f);
            Bits(rect.center, 7, PotionShatter.Glass, crumbArt, 0.9f, 12f, 0.07f, 0.14f, 0.6f);
            Bits(rect.center, PotionShatter.Glints, new[] { Color.white }, PotionShatter.GlintTexture(), 0.25f, 0f, 0.18f, 0.34f, 0.4f);
            BlockerSounds.Play(BlockerSounds.PotionBreak);
            Launch(PotionGoal, rect.center, 0.12f, potionArt[kind]);   // voa a poção da cor; o multicolorido é só o quadrinho
        }

        void ShelfHit(int index)
        {
            var shelf = shelves[index];
            if (shelf.left || shelf.pairs >= PotionShelfLayer.Pairs) return;
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            var column = PotionShelfLayer.Order[shelf.pairs];
            var any = false; var left = false; var count = 0;
            foreach (var slot in new[] { column, column + 3 })
            {
                if (shelf.gone[slot]) continue;
                if (potionHit == 5 || SlotKind(slot) == potionHit) { shelf.gone[slot] = true; shelf.popAt[slot] = clock + count++ * 0.05f; any = true; }
                else left = true;
            }
            if (!any)
            {
                foreach (var slot in new[] { column, column + 3 }) ShelfRock(shelf, slot, PotionShelfLayer.DenyAngle, PotionShelfLayer.DenySeconds, 0f);
                return;
            }
            if (!left) shelf.pairs++;
            if (shelf.pairs >= PotionShelfLayer.Pairs) shelf.leaveAt = clock + PotionShelfLayer.PopSeconds + 0.18f;
        }

        void ShelfRock(Shelf shelf, int slot, float angle, float seconds, float delay)
        {
            if (shelf.gone[slot]) return;
            shelf.angle[slot] = angle * (Random.value < 0.5f ? -1f : 1f); shelf.seconds[slot] = seconds; shelf.rockAt[slot] = clock + delay;
        }

        void ShelfTouch(int index)
        {
            var shelf = shelves[index];
            if (shelf.left) return;
            for (var s = 0; s < PotionShelfLayer.Slots; s++) if (!shelf.gone[s] && clock - shelf.rockAt[s] < shelf.seconds[s]) return;
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.PotionTouch, 0.8f, 0.2f);
            for (var s = 0; s < PotionShelfLayer.Slots; s++)
            {
                if (shelf.gone[s]) continue;
                ShelfRock(shelf, s, PotionShelfLayer.TouchAngle, PotionShelfLayer.TouchSeconds, (s % 3) * PotionShelfLayer.TouchStagger);
                var rect = BottleCells(index, s);
                var color = Color.Lerp(PotionShatter.Liquid[SlotKind(s)], Color.white, 0.25f);
                for (var i = 0; i < 2; i++)
                    leaves.Add(new Leaf { art = PotionShatter.DropTexture(), gravity = -0.8f, aspect = 1f, at = new Vector2(rect.center.x, rect.y) + Random.insideUnitCircle * 0.08f, speed = new Vector2(Random.Range(-0.25f, 0.25f), -Random.Range(0.5f, 1f)), life = Random.Range(0.45f, 0.75f), size = Random.Range(0.05f, 0.1f), age = -Random.Range(0f, 0.2f), color = color });
            }
        }

        void TickPotion(float dt)
        {
            if (shelves != null && PotionReady)
                for (var i = 0; i < shelves.Length; i++)
                {
                    var shelf = shelves[i];
                    for (var s = 0; s < PotionShelfLayer.Slots; s++)
                        if (shelf.popAt[s] >= 0f && clock >= shelf.popAt[s] + PotionShelfLayer.PopSeconds) { shelf.popAt[s] = -1f; BurstBottle(i, s); }
                    if (shelf.left || shelf.leaveAt < 0f || clock < shelf.leaveAt) continue;
                    shelf.left = true;
                    var rect = CabinetCells(i);
                    Chunks(cabinetArt.texture, rect, PotionShatter.Furniture, true, PotionShatter.FurnitureLife);
                    Bits(rect.center, 22, PotionShatter.Wood, crumbArt, 1.2f, 12f, 0.09f, 0.18f, 0.7f);
                    BlockerSounds.Play(BlockerSounds.CrateBreak, 0.8f);
                }
            for (var i = chunks.Count - 1; i >= 0; i--)
            {
                var chunk = chunks[i]; chunk.age += dt;
                if (chunk.age < 0f) continue;
                if (chunk.age >= chunk.life) { chunks.RemoveAt(i); continue; }
                chunk.speed.y -= PotionShatter.Gravity * dt;
                chunk.at += new Vector2(chunk.speed.x, -chunk.speed.y) * dt;
                chunk.angle += chunk.spin * dt;
            }
        }

        void PotionPanel()
        {
            EditorGUILayout.LabelField("Armário de poções (Layered)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("2×2, 3 camadas (pares): esquerda, direita e meio. Só quebra com a cor da poção ao lado ou power-up.\nEscolha o golpe e clique num armário. Passe o mouse: mexe nas poções.", MessageType.None);
            EditorGUILayout.LabelField("Golpe", EditorStyles.boldLabel);
            potionHit = GUILayout.SelectionGrid(potionHit, PotionHits, 3);
            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            potionDesign = EditorGUILayout.Popup("Desenho", potionDesign, PotionDesigns);
            if (EditorGUI.EndChangeCheck() || GUILayout.Button("Recomeçar")) ResetPotion();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tamanho", EditorStyles.boldLabel);
            PotionShelfLayer.Fit = EditorGUILayout.Slider("Armário", PotionShelfLayer.Fit, 0.8f, 1.1f);
            PotionShelfLayer.PotionHeight = EditorGUILayout.Slider("Poção", PotionShelfLayer.PotionHeight, 0.22f, 0.38f);
            EditorGUILayout.LabelField("Movimento", EditorStyles.boldLabel);
            PotionShelfLayer.TouchAngle = EditorGUILayout.Slider("Toque: ângulo", PotionShelfLayer.TouchAngle, 0f, 20f);
            PotionShelfLayer.PopSeconds = EditorGUILayout.Slider("Inflar (s)", PotionShelfLayer.PopSeconds, 0f, 0.3f);
            PotionShelfLayer.PopSwell = EditorGUILayout.Slider("Inflar: quanto", PotionShelfLayer.PopSwell, 0f, 0.5f);
            PotionShatter.Drops = EditorGUILayout.IntSlider("Gotas", PotionShatter.Drops, 0, 40);
            EditorGUILayout.Space();
            if (!PotionReady)
            {
                EditorGUILayout.HelpBox("Arte não importada. Rode: Royal Aves > Elementos > Armário de poções > Preparar armário.", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (GUILayout.Button("Jogar fase de teste (Play)")) PotionShelfTools.PlayTestLevel();
        }

        void DrawPotion(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
            if (shelves == null || !PotionReady) return;

            Rect Screen(Rect cells) => new Rect(board.x + cells.x * cell, board.y + cells.y * cell, cells.width * cell, cells.height * cell);
            for (var i = 0; i < shelves.Length; i++)
            {
                var shelf = shelves[i];
                if (shelf.left) continue;
                var cabinet = Screen(CabinetCells(i));
                Shade(cabinet, cabinetArt);
                GUI.DrawTexture(cabinet, cabinetArt.texture, ScaleMode.StretchToFill);
                for (var s = 0; s < PotionShelfLayer.Slots; s++)
                {
                    if (shelf.gone[s] && shelf.popAt[s] < 0f) continue;
                    var art = potionArt[SlotKind(s)];
                    var rect = Screen(BottleCells(i, s));
                    var foot = new Vector2(rect.center.x, rect.yMax);
                    if (shelf.popAt[s] >= 0f)
                    {
                        var swell = Mathf.Clamp01((clock - shelf.popAt[s]) / Mathf.Max(0.01f, PotionShelfLayer.PopSeconds)) * PotionShelfLayer.PopSwell;
                        var centre = rect.center; rect.size = Vector2.Scale(rect.size, new Vector2(1f + swell, 1f + swell * 0.7f)); rect.center = centre;
                    }
                    var u = (clock - shelf.rockAt[s]) / Mathf.Max(0.05f, shelf.seconds[s]);
                    var matrix = GUI.matrix;
                    if (u >= 0f && u < 1f) GUIUtility.RotateAroundPivot(-PotionShelfLayer.Lean(u) * shelf.angle[s], foot);
                    Shade(rect, art);
                    GUI.DrawTexture(rect, art.texture, ScaleMode.StretchToFill);
                    GUI.matrix = matrix;
                }
            }

            DrawChunks(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(PotionGoal, cell);
            DrawFlyers(PotionGoal, board, cell);

            var e = Event.current;
            var over = -1;
            for (var i = 0; i < shelves.Length; i++)
                if (Screen(new Rect(ShelfAt[i].x, ShelfAt[i].y, 2f, 2f)).Contains(e.mousePosition)) over = i;
            if (e.type == EventType.MouseDown && e.button == 0 && over >= 0) { ShelfHit(over); e.Use(); Repaint(); }
            else if (e.type == EventType.MouseMove && over != shelfHover)
            {
                shelfHover = over;
                if (over >= 0) ShelfTouch(over);
            }
        }

        // Cacos de vidro e ripas: cada recorte da arte como um leque de triângulos girando no próprio meio.
        void DrawChunks(Rect board, float cell)
        {
            if (Event.current.type != EventType.Repaint || chunks.Count == 0) return;
            if (bladeMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                bladeMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            foreach (var chunk in chunks)
            {
                if (chunk.age < 0f || chunk.texture == null) continue;
                bladeMaterial.mainTexture = chunk.texture;
                bladeMaterial.SetPass(0);
                var middle = PotionShatter.Centre(chunk.outline);
                var alpha = 1f - Mathf.Clamp01((chunk.age / chunk.life - PotionShatter.FadeFrom) / Mathf.Max(0.01f, 1f - PotionShatter.FadeFrom));
                var centre = new Vector2(board.x + chunk.at.x * cell, board.y + chunk.at.y * cell);
                var turn = chunk.angle * Mathf.Deg2Rad; float sin = Mathf.Sin(turn), cos = Mathf.Cos(turn);
                GL.Begin(GL.TRIANGLES);
                GL.Color(new Color(1f, 1f, 1f, alpha));
                for (var edge = 0; edge < chunk.outline.Length; edge++)
                    for (var corner = 0; corner < 3; corner++)
                    {
                        var point = corner == 0 ? middle : chunk.outline[(edge + corner - 1) % chunk.outline.Length];
                        float x = (point.x - middle.x) * chunk.size.x * cell, y = (point.y - middle.y) * chunk.size.y * cell;
                        GL.TexCoord2(point.x, point.y);
                        GL.Vertex3(centre.x + x * cos - y * sin, centre.y - (x * sin + y * cos), 0f);
                    }
                GL.End();
            }
        }
    }
}
