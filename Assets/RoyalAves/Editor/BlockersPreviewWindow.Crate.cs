// Royal Magic/Blockers, aba Layered > Caixote: os mesmos recortes e o mesmo lançamento da quebra do jogo (WoodShards).
// Cada clique é um golpe: ferros, tábua de cima, tábua de baixo e o caixote. Passar o mouse = toque.
using RoyalAves.Effects;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int CrateGoal = 5;
        const float CrateFit = 0.95f;
        static readonly Vector2Int[] CrateCells = { new Vector2Int(2, 2), new Vector2Int(5, 2), new Vector2Int(3, 4), new Vector2Int(4, 4), new Vector2Int(2, 6), new Vector2Int(5, 6) };
        static readonly string[] CrateStates = { "caixote_2_inteiro", "caixote_3_uma_tabua", "caixote_4_duas_tabuas", "caixote_5_ferro" };

        // outline = recorte na arte; sem outline = pedaço inteiro (farpa, ferro, pó)
        sealed class Wood { public Vector2[] outline; public Texture2D art; public Vector2 at, speed, size; public float spin, angle, age, life, gravity, grow; public Color color = Color.white; }

        Sprite[] crateArt; Texture2D plankArt, ironLeftArt, ironRightArt;
        readonly int[] crateLayers = new int[6];
        readonly float[] crateShakeAt = new float[6];
        readonly List<Wood> wood = new List<Wood>();
        int crateHover = -1;

        void LoadCrateArt()
        {
            crateArt = new Sprite[CrateStates.Length];
            for (var i = 0; i < crateArt.Length; i++) crateArt[i] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RoyalAves/Art/Obstacles/CrateV2/" + CrateStates[i] + ".png");
            plankArt = Resources.Load<Texture2D>("Blockers/CrateV2/tabua");
            ironLeftArt = Resources.Load<Texture2D>("Blockers/CrateV2/ferro_esquerdo");
            ironRightArt = Resources.Load<Texture2D>("Blockers/CrateV2/ferro_direito");
        }

        void ResetCrate()
        {
            wood.Clear(); crateHover = -1; goalLeft[CrateGoal] = CrateCells.Length;
            for (var i = 0; i < crateLayers.Length; i++) { crateLayers[i] = 4; crateShakeAt[i] = -10f; }
        }

        void TickCrate(float dt)
        {
            for (var i = wood.Count - 1; i >= 0; i--)
            {
                var piece = wood[i]; piece.age += dt;
                if (piece.age < 0f) continue;
                if (piece.age >= piece.life) { wood.RemoveAt(i); continue; }
                piece.speed.y -= piece.gravity * dt;      // y para cima, como no jogo
                piece.at += new Vector2(piece.speed.x, -piece.speed.y) * dt;
                piece.angle += piece.spin * dt;
            }
        }

        void Splinter(Vector2 centre, Vector2 spread, int count, float force, Color[] tones = null)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var size = Random.Range(0.16f, 0.40f);
                var texture = WoodShards.SplinterSprite.texture;
                wood.Add(new Wood
                {
                    art = texture, size = new Vector2(size, size * texture.height / texture.width),
                    at = centre + new Vector2(Random.Range(-spread.x, spread.x), Random.Range(-spread.y, spread.y)),
                    speed = (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.4f, 4.2f) + Vector2.up * 1.4f) * force,
                    angle = Random.Range(0f, 360f), spin = Random.Range(-720f, 720f), life = Random.Range(0.4f, 0.8f), gravity = WoodShards.Gravity,
                    color = i % 4 == 0 ? (tones != null ? tones[2] : WoodShards.WoodCore) : Color.Lerp(tones != null ? tones[0] : WoodShards.WoodDark, tones != null ? tones[1] : WoodShards.WoodLight, Random.value),
                });
            }
        }

        void CrateHit(int index)
        {
            var layers = crateLayers[index];
            if (layers <= 0) return;
            crateLayers[index]--; crateShakeAt[index] = clock;
            var cell = CrateCells[index];
            var centre = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            var width = CrateFit; var height = CrateFit * 536f / 546f;
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            if (layers == 4)
            {
                BlockerSounds.Play(BlockerSounds.CrateIron, 1f, 0.03f);
                foreach (var side in new[] { -1f, 1f })
                    foreach (var y in new[] { 0.22f, -0.165f })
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
                Splinter(centre, new Vector2(0.40f, 0.30f), 8, 0.8f);
            }
            else if (layers > 1)
            {
                BlockerSounds.Play(BlockerSounds.CratePlank, 1f, 0.03f);
                var at = centre + new Vector2(0f, -(layers == 3 ? 0.22f : -0.165f) * height);
                if (plankArt != null)
                    for (var i = 0; i < WoodShards.Plank.Length; i++)
                    {
                        var outline = WoodShards.Plank[i]; var middle = WoodShards.Centre(outline);
                        var size = new Vector2(0.894f * width, 0.894f * width * plankArt.height / plankArt.width);
                        WoodShards.Throw(true, i, out var speed, out var spin);
                        wood.Add(new Wood { outline = outline, art = plankArt, size = size, at = at + new Vector2((middle.x - 0.5f) * size.x, -(middle.y - 0.5f) * size.y), speed = speed, spin = spin, life = WoodShards.Life, gravity = WoodShards.Gravity });
                    }
                Splinter(at, new Vector2(0.10f, 0.16f), WoodShards.PlankSplinters, 0.9f);
                Puff(cell.x, cell.y, new Color(1f, 0.82f, 0.55f, 0.45f));
            }
            else
            {
                BlockerSounds.Play(BlockerSounds.CrateBreak, 1f, 0.03f);
                var art = crateArt != null && crateArt[0] != null ? crateArt[0].texture : null;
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
                Splinter(centre, new Vector2(0.40f, 0.40f), WoodShards.CrateSplinters, 1.15f);
                Puff(cell.x, cell.y, new Color(1f, 0.82f, 0.55f, 0.5f));
                Launch(CrateGoal, centre, 0.12f);
            }
        }

        void CrateTouch(int index)
        {
            if (crateLayers[index] <= 0 || clock - crateShakeAt[index] < 0.25f) return;
            crateShakeAt[index] = clock;
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.CrateTouch, 0.8f, 0.12f);
            Splinter(new Vector2(CrateCells[index].x + 0.5f, CrateCells[index].y + 0.4f), new Vector2(0.1f, 0.1f), 4, 0.5f);
        }

        void CratePanel()
        {
            EditorGUILayout.LabelField("Caixote (Layered)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("4 golpes: saem os ferros, parte a tábua de cima, parte a de baixo e o caixote desmonta.\nClique num caixote: golpe. Passe o mouse: toque.", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetCrate();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Quebra", EditorStyles.boldLabel);
            WoodShards.Force = EditorGUILayout.Slider("Força dos pedaços", WoodShards.Force, 0.4f, 2f);
            WoodShards.Gravity = EditorGUILayout.Slider("Queda", WoodShards.Gravity, 4f, 25f);
            WoodShards.Life = EditorGUILayout.Slider("Duração (s)", WoodShards.Life, 0.4f, 1.6f);
            WoodShards.PlankSplinters = EditorGUILayout.IntSlider("Farpas na tábua", WoodShards.PlankSplinters, 0, 30);
            WoodShards.CrateSplinters = EditorGUILayout.IntSlider("Farpas no caixote", WoodShards.CrateSplinters, 0, 60);
        }

        void DrawCrate(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));

            for (var i = 0; i < CrateCells.Length; i++)
            {
                var layers = crateLayers[i];
                if (layers <= 0 || crateArt == null || crateArt[layers - 1] == null) continue;
                var sprite = crateArt[layers - 1];
                var centre = new Vector2(board.x + (CrateCells[i].x + 0.5f) * cell, board.y + (CrateCells[i].y + 0.5f) * cell);
                float w = CrateFit * cell, h = w * sprite.rect.height / sprite.rect.width;
                var u = (clock - crateShakeAt[i]) / 0.2f;
                var pulse = u >= 0f && u < 1f ? Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Exp(-u * 3f) : 0f;
                var rect = new Rect(centre.x - w * (1f + pulse * 0.045f) * 0.5f, centre.y - h * (1f - pulse * 0.055f) * 0.5f, w * (1f + pulse * 0.045f), h * (1f - pulse * 0.055f));
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-pulse * 1.8f, centre);
                Shade(rect, sprite);
                GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill);
                GUI.matrix = matrix;
            }

            DrawWoodShards(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(CrateGoal, cell);
            DrawFlyers(CrateGoal, board, cell);

            var e = Event.current;
            var over = -1;
            for (var i = 0; i < CrateCells.Length; i++)
                if (new Rect(board.x + CrateCells[i].x * cell, board.y + CrateCells[i].y * cell, cell, cell).Contains(e.mousePosition)) over = i;
            if (e.type == EventType.MouseDown && e.button == 0 && over >= 0) { CrateHit(over); e.Use(); Repaint(); }
            else if (e.type == EventType.MouseMove && over != crateHover)
            {
                crateHover = over;
                if (over >= 0) CrateTouch(over);
            }
        }

        void DrawWoodShards(Rect board, float cell)
        {
            foreach (var piece in wood)
            {
                if (piece.age < 0f || piece.outline != null || piece.art == null) continue;
                var centre = board.position + piece.at * cell;
                var size = piece.size * cell;
                var colour = piece.color; colour.a *= 1f - Mathf.Clamp01((piece.age / piece.life - WoodShards.FadeFrom) / (1f - WoodShards.FadeFrom));
                var matrix = GUI.matrix; var before = GUI.color;
                GUIUtility.RotateAroundPivot(-piece.angle, centre);
                GUI.color = colour;
                GUI.DrawTexture(new Rect(centre - size * 0.5f, size), piece.art, ScaleMode.StretchToFill);
                GUI.matrix = matrix; GUI.color = before;
            }
            if (Event.current.type != EventType.Repaint) return;
            if (bladeMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                bladeMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            // primeiro todas as sombras (mais abaixo, em preto), depois os pedaços
            for (var pass = 0; pass < 2; pass++)
            foreach (var piece in wood)
            {
                if (piece.age < 0f || piece.outline == null) continue;
                var middle = WoodShards.Centre(piece.outline);
                var centre = board.position + piece.at * cell + new Vector2(0f, pass == 0 ? WoodShards.ShadowDrop * cell : 0f);
                var turn = piece.angle * Mathf.Deg2Rad; float sin = Mathf.Sin(turn), cos = Mathf.Cos(turn);
                var alpha = 1f - Mathf.Clamp01((piece.age / piece.life - WoodShards.FadeFrom) / (1f - WoodShards.FadeFrom));
                bladeMaterial.mainTexture = piece.art;
                bladeMaterial.SetPass(0);
                GL.Begin(GL.TRIANGLES);
                GL.Color(pass == 0 ? new Color(0f, 0f, 0f, alpha * SoftShadow.Opacity) : new Color(1f, 1f, 1f, alpha));
                for (var edge = 0; edge < piece.outline.Length; edge++)
                    for (var corner = 0; corner < 3; corner++)
                    {
                        var point = corner == 0 ? middle : piece.outline[(edge + corner - 1) % piece.outline.Length];
                        float x = (point.x - middle.x) * piece.size.x * cell, y = (point.y - middle.y) * piece.size.y * cell;
                        GL.TexCoord2(point.x, point.y);
                        GL.Vertex3(centre.x + x * cos - y * sin, centre.y - (x * sin + y * cos), 0f);
                    }
                GL.End();
            }
        }
    }
}
