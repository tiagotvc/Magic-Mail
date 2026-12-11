// Royal Magic/Blockers, aba Layered > Caixote cor: os caixotes nas cores das peças, com a mesma quebra do jogo. Escolha
// o golpe (uma cor ou power-up) e clique num caixote. Passar o mouse = toque.
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int ColorCrateGoal = 7;
        static readonly Vector2Int[] ColorCrateCells =
        {
            new Vector2Int(1, 2), new Vector2Int(2, 2), new Vector2Int(5, 2), new Vector2Int(6, 2), new Vector2Int(3, 3), new Vector2Int(4, 3),
            new Vector2Int(1, 5), new Vector2Int(2, 5), new Vector2Int(5, 5), new Vector2Int(6, 5),
        };
        static readonly int[] ColorCrateKinds = { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4 };

        Sprite[][] colorCrateArt; Sprite[] colorPlankArt; Sprite colorCrateGoalArt;
        readonly int[] colorCrateLayers = new int[10];
        readonly float[] colorCrateShakeAt = new float[10], colorCrateShake = new float[10];
        int colorHit, colorCrateHover = -1, colorCrateStart = 4;

        void LoadColorCrateArt()
        {
            var count = PotionShelfLayer.KindNames.Length;
            colorCrateArt = new Sprite[count][]; colorPlankArt = new Sprite[count];
            for (var k = 0; k < count; k++) { colorCrateArt[k] = ColorCrateTools.States(k); colorPlankArt[k] = ColorCrateTools.Plank(k); }
            colorCrateGoalArt = ColorCrateTools.Rainbow;
        }

        void ResetColorCrate()
        {
            wood.Clear(); flyers.RemoveAll(f => f.kind == ColorCrateGoal); colorCrateHover = -1;
            goalLeft[ColorCrateGoal] = ColorCrateCells.Length;
            for (var i = 0; i < ColorCrateCells.Length; i++) { colorCrateLayers[i] = colorCrateStart; colorCrateShakeAt[i] = -10f; }
        }

        void ColorCrateShake(int index, float power) { colorCrateShakeAt[index] = clock; colorCrateShake[index] = power; }

        void ColorCrateHit(int index)
        {
            var layers = colorCrateLayers[index];
            if (layers <= 0 || colorCrateArt == null) return;
            var kind = ColorCrateKinds[index];
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            if (colorHit < 5 && colorHit != kind) { ColorCrateShake(index, 0.7f); return; }
            colorCrateLayers[index]--; ColorCrateShake(index, 1f);
            var tones = ColorCrateLayer.Tones[kind];
            var cell = ColorCrateCells[index];
            var centre = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            var width = ColorCrateLayer.Fit; var height = width * 536f / 546f;
            if (layers == 4)
            {
                BlockerSounds.Play(BlockerSounds.CrateIron, 1f, 0.03f);
                foreach (var side in new[] { -1f, 1f })
                    foreach (var y in new[] { BoxBreakEffect.PlankHeight(3), BoxBreakEffect.PlankHeight(2) })
                    {
                        var texture = side < 0f ? ironLeftArt : ironRightArt;
                        if (texture == null) continue;
                        var wide = 0.255f * width;
                        wood.Add(new Wood
                        {
                            art = texture, size = new Vector2(wide, wide * texture.height / texture.width), at = centre + new Vector2(side * 0.329f * width, -y * height),
                            speed = new Vector2(side * Random.Range(1.3f, 2.2f), Random.Range(1.8f, 3f)), spin = side * Random.Range(-420f, -200f), life = 0.62f, gravity = 9f,
                        });
                    }
                Splinter(centre, new Vector2(0.40f, 0.30f), 8, 0.8f, tones);
            }
            else if (layers > 1)
            {
                BlockerSounds.Play(BlockerSounds.CratePlank, 1f, 0.03f);
                var at = centre + new Vector2(0f, -BoxBreakEffect.PlankHeight(layers) * height);
                var plank = colorPlankArt[kind] != null ? colorPlankArt[kind].texture : null;
                if (plank != null)
                    for (var i = 0; i < WoodShards.Plank.Length; i++)
                    {
                        var outline = WoodShards.Plank[i]; var middle = WoodShards.Centre(outline);
                        var size = new Vector2(BoxBreakEffect.PlankWidthOnCrate * width, BoxBreakEffect.PlankWidthOnCrate * width * plank.height / plank.width);
                        WoodShards.Throw(true, i, out var speed, out var spin);
                        wood.Add(new Wood { outline = outline, art = plank, size = size, at = at + new Vector2((middle.x - 0.5f) * size.x, -(middle.y - 0.5f) * size.y), speed = speed, spin = spin, life = WoodShards.Life, gravity = WoodShards.Gravity });
                    }
                Splinter(at, new Vector2(0.10f, 0.16f), WoodShards.PlankSplinters, 0.9f, tones);
                Puff(cell.x, cell.y, new Color(tones[2].r, tones[2].g, tones[2].b, 0.45f));
            }
            else
            {
                BlockerSounds.Play(BlockerSounds.CrateBreak, 1f, 0.03f);
                var art = colorCrateArt[kind][0] != null ? colorCrateArt[kind][0].texture : null;
                if (art != null)
                    for (var i = 0; i < WoodShards.Crate.Length; i++)
                    {
                        var outline = WoodShards.Crate[i]; var middle = WoodShards.Centre(outline);
                        WoodShards.Throw(false, i, out var speed, out var spin);
                        wood.Add(new Wood
                        {
                            outline = outline, art = art, size = new Vector2(width, height), at = centre + new Vector2((middle.x - 0.5f) * width, -(middle.y - 0.5f) * height),
                            speed = speed, spin = spin, life = WoodShards.Life, gravity = WoodShards.Gravity, age = i < 8 ? 0f : -Random.Range(0.02f, 0.06f),
                        });
                    }
                Splinter(centre, new Vector2(0.40f, 0.40f), WoodShards.CrateSplinters, 1.15f, tones);
                Puff(cell.x, cell.y, new Color(tones[2].r, tones[2].g, tones[2].b, 0.5f));
                Launch(ColorCrateGoal, centre, 0.12f, colorCrateArt[kind][0]);   // voa o da cor; o multicolorido é só o quadrinho
            }
        }

        void ColorCrateTouch(int index)
        {
            if (colorCrateLayers[index] <= 0 || clock - colorCrateShakeAt[index] < ColorCrateLayer.ShakeSeconds) return;
            ColorCrateShake(index, 1f);
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.CrateTouch, 0.8f, 0.12f);
            Splinter(new Vector2(ColorCrateCells[index].x + 0.5f, ColorCrateCells[index].y + 0.4f), new Vector2(0.1f, 0.1f), 4, 0.5f, ColorCrateLayer.Tones[ColorCrateKinds[index]]);
        }

        void ColorCratePanel()
        {
            EditorGUILayout.LabelField("Caixote colorido (Layered)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Só quebra com a cor dele ao lado ou power-up. Até 4 camadas: ferros, duas tábuas e o caixote.\nEscolha o golpe e clique num caixote. Passe o mouse: toque.", MessageType.None);
            EditorGUILayout.LabelField("Golpe", EditorStyles.boldLabel);
            colorHit = GUILayout.SelectionGrid(colorHit, PotionHits, 3);
            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            colorCrateStart = EditorGUILayout.IntSlider("Camadas", colorCrateStart, 1, ColorCrateLayer.MaxLayers);
            if (EditorGUI.EndChangeCheck() || GUILayout.Button("Recomeçar")) ResetColorCrate();
            ColorCrateLayer.Fit = EditorGUILayout.Slider("Tamanho", ColorCrateLayer.Fit, 0.8f, 1.1f);
            EditorGUILayout.Space();
            if (colorCrateGoalArt == null)
            {
                EditorGUILayout.HelpBox("Arte não importada. Rode: Royal Aves > Elementos > Caixote colorido > Preparar caixotes.", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (GUILayout.Button("Jogar fase de teste (Play)")) ColorCrateTools.PlayTestLevel();
        }

        void DrawColorCrate(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
            if (colorCrateArt == null) return;

            for (var i = 0; i < ColorCrateCells.Length; i++)
            {
                var layers = colorCrateLayers[i];
                var sprite = layers > 0 ? colorCrateArt[ColorCrateKinds[i]][layers - 1] : null;
                if (sprite == null) continue;
                var centre = new Vector2(board.x + (ColorCrateCells[i].x + 0.5f) * cell, board.y + (ColorCrateCells[i].y + 0.5f) * cell);
                float w = ColorCrateLayer.Fit * cell, h = w * sprite.rect.height / sprite.rect.width;
                var u = (clock - colorCrateShakeAt[i]) / ColorCrateLayer.ShakeSeconds;
                var pulse = u >= 0f && u < 1f ? Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Exp(-u * 3f) * colorCrateShake[i] : 0f;
                var size = new Vector2(w * (1f + pulse * ColorCrateLayer.ShakeSquash * 0.8f), h * (1f - pulse * ColorCrateLayer.ShakeSquash));
                var rect = new Rect(centre - size * 0.5f, size);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-pulse * 2.4f, centre);
                Shade(rect, sprite);
                GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill);
                GUI.matrix = matrix;
            }

            DrawWoodShards(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(ColorCrateGoal, cell);
            DrawFlyers(ColorCrateGoal, board, cell);

            var e = Event.current;
            var over = -1;
            for (var i = 0; i < ColorCrateCells.Length; i++)
                if (new Rect(board.x + ColorCrateCells[i].x * cell, board.y + ColorCrateCells[i].y * cell, cell, cell).Contains(e.mousePosition)) over = i;
            if (e.type == EventType.MouseDown && e.button == 0 && over >= 0) { ColorCrateHit(over); e.Use(); Repaint(); }
            else if (e.type == EventType.MouseMove && over != colorCrateHover)
            {
                colorCrateHover = over;
                if (over >= 0) ColorCrateTouch(over);
            }
        }
    }
}
