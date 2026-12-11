// Royal Magic/Blockers, aba Special > Portais: o mesmo tabuleiro da fase de teste, com uma queda de mentira. Clique numa
// peça para tirá-la: as de cima descem e, quando preciso, atravessam os portais (mesmo giro, brilho e sucção do jogo).
using RoyalAves.Effects;
using RoyalAves.Meta;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        sealed class Falling { public int color; public Vector2 at; public float speed; }
        sealed class Swallowed { public int color; public Vector2 from, to; public float age; }

        Texture2D portalEntry, portalExit;
        Texture2D[] portalPieces;
        Falling[,] portalBoard;
        readonly List<Swallowed> swallowed = new List<Swallowed>();
        readonly float[] portalFlash = new float[8], portalExitFlash = new float[8];
        float portalStep;
        Material portalLight;

        void LoadPortalArt()
        {
            portalEntry = PortalArt.Texture(true); portalExit = PortalArt.Texture(false);
            var names = new[] { "red", "green", "yellow", "blue" };
            portalPieces = new Texture2D[names.Length];
            for (var i = 0; i < names.Length; i++) portalPieces[i] = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Royal Postman Art/Base pieces/" + names[i] + ".png");
        }

        static bool PortalOpen(int c, int r) => c >= 0 && r >= 0 && r < PortalTools.Shape.Length && c < PortalTools.Shape[0].Length && PortalTools.Shape[r][c] != '#';

        static int ExitLink(int c, int r)
        {
            for (var i = 0; i < PortalTools.Links.Length; i++) if (PortalTools.Links[i].to == new Vector2Int(c, r)) return i;
            return -1;
        }

        void ResetPortal()
        {
            swallowed.Clear();
            portalBoard = new Falling[Cols, Rows];
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    if (PortalOpen(c, r)) portalBoard[c, r] = new Falling { color = Random.Range(0, 4), at = new Vector2(c, r) };
        }

        // Um passo da queda: cada casa vazia puxa a peça de quem a alimenta (portal, casa de cima ou entrada nova).
        void PortalFall()
        {
            for (var r = Rows - 1; r >= 0; r--)
                for (var c = 0; c < Cols; c++)
                {
                    if (!PortalOpen(c, r) || portalBoard[c, r] != null) continue;
                    var link = ExitLink(c, r);
                    if (link >= 0)
                    {
                        var from = PortalTools.Links[link].from;
                        var piece = portalBoard[from.x, from.y];
                        if (piece == null || Vector2.Distance(piece.at, from) > 0.05f) continue;
                        portalBoard[from.x, from.y] = null; portalBoard[c, r] = piece;
                        swallowed.Add(new Swallowed { color = piece.color, from = piece.at, to = new Vector2(from.x, from.y + PortalArt.Edge) });
                        piece.at = new Vector2(c, r - 1); piece.speed = 4f;
                        portalFlash[link] = portalExitFlash[link] = 1f;
                        BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
                        BlockerSounds.Play(BlockerSounds.PortalPass, 0.7f, 0.14f);
                    }
                    else if (PortalOpen(c, r - 1))
                    {
                        var piece = portalBoard[c, r - 1];
                        if (piece == null) continue;
                        portalBoard[c, r - 1] = null; portalBoard[c, r] = piece;
                    }
                    else portalBoard[c, r] = new Falling { color = Random.Range(0, 4), at = new Vector2(c, r - 1), speed = 4f };
                }
        }

        void TickPortal(float dt)
        {
            if (portalBoard == null) return;
            portalStep -= dt;
            if (portalStep <= 0f) { portalStep = 0.09f; PortalFall(); }
            foreach (var piece in portalBoard)
            {
                if (piece == null) continue;
                var target = Vector2.zero; var found = false;
                for (var c = 0; c < Cols && !found; c++)
                    for (var r = 0; r < Rows && !found; r++)
                        if (portalBoard[c, r] == piece) { target = new Vector2(c, r); found = true; }
                piece.speed = Vector2.Distance(piece.at, target) < 0.001f ? 0f : Mathf.Min(14f, piece.speed + 30f * dt);
                piece.at = Vector2.MoveTowards(piece.at, target, piece.speed * dt);
            }
            for (var i = swallowed.Count - 1; i >= 0; i--)
            {
                swallowed[i].age += dt;
                if (swallowed[i].age >= PortalArt.SwallowSeconds) swallowed.RemoveAt(i);
            }
            for (var i = 0; i < portalFlash.Length; i++)
            {
                portalFlash[i] = Mathf.Max(0f, portalFlash[i] - dt * 3.5f);
                portalExitFlash[i] = Mathf.Max(0f, portalExitFlash[i] - dt * 3.5f);
            }
        }

        void PortalPanel()
        {
            EditorGUILayout.LabelField("Portais (Special)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("A peça entra no portal roxo (embaixo da casa) e sai no azul (em cima da casa), atravessando o vão.\nClique numa peça para tirá-la e ver a queda.", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetPortal();
            EditorGUILayout.Space();
            PortalArt.Width = EditorGUILayout.Slider("Largura", PortalArt.Width, 0.7f, 1.15f);
            PortalArt.Edge = EditorGUILayout.Slider("Distância do centro", PortalArt.Edge, 0.3f, 0.85f);
            PortalArt.BeamLength = EditorGUILayout.Slider("Luz: comprimento", PortalArt.BeamLength, 0.3f, 1.2f);
            PortalArt.BeamMouth = EditorGUILayout.Slider("Luz: largura na boca", PortalArt.BeamMouth, 0.4f, 1.2f);
            PortalArt.BeamTip = EditorGUILayout.Slider("Luz: largura na ponta", PortalArt.BeamTip, 0.6f, 1.8f);
            PortalArt.BeamAlpha = EditorGUILayout.Slider("Luz: força", PortalArt.BeamAlpha, 0f, 1f);
            PortalArt.Spin = EditorGUILayout.Slider("Giro (graus/s)", PortalArt.Spin, 0f, 400f);
            PortalArt.Core = EditorGUILayout.Slider("Miolo que gira", PortalArt.Core, 0.4f, 0.95f);
            EditorGUILayout.Space();
            if (portalEntry == null || portalExit == null)
            {
                EditorGUILayout.HelpBox("Arte não importada. Rode: Royal Aves > Elementos > Portais > Preparar fase de teste.", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (GUILayout.Button("Jogar fase de teste (Play)")) PortalTools.PlayTestLevel();
        }

        void DrawPortal(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    if (PortalOpen(c, r)) EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
            DrawPortalFrame(board, cell);
            if (portalBoard == null || portalPieces == null) return;

            // peças presas às casas: o que ainda está acima da própria casa de saída não aparece (como a máscara do jogo)
            foreach (var piece in portalBoard)
            {
                if (piece == null || portalPieces[piece.color] == null) continue;
                var hidden = piece.at.y < 0f || !PortalOpen(Mathf.RoundToInt(piece.at.x), Mathf.CeilToInt(piece.at.y - 0.5f));
                if (hidden) continue;
                GUI.DrawTexture(new Rect(board.x + (piece.at.x + 0.08f) * cell, board.y + (piece.at.y + 0.08f) * cell, cell * 0.84f, cell * 0.84f), portalPieces[piece.color], ScaleMode.ScaleToFit);
            }
            if (portalEntry != null && portalExit != null)
                for (var i = 0; i < PortalTools.Links.Length; i++)
                {
                    var (from, to) = PortalTools.Links[i];
                    DrawCone(board, cell, new Vector2(from.x + 0.5f, from.y + 0.5f + PortalArt.Edge), true, portalFlash[i]);
                    DrawCone(board, cell, new Vector2(to.x + 0.5f, to.y + 0.5f - PortalArt.Edge), false, portalExitFlash[i]);
                    DrawGate(board, cell, new Vector2(from.x + 0.5f, from.y + 0.5f + PortalArt.Edge), true, portalFlash[i]);
                    DrawGate(board, cell, new Vector2(to.x + 0.5f, to.y + 0.5f - PortalArt.Edge), false, portalExitFlash[i]);
                }
            foreach (var ghost in swallowed)
            {
                var k = ghost.age / PortalArt.SwallowSeconds;
                var at = Vector2.Lerp(ghost.from, ghost.to, k * k) + new Vector2(0.5f, 0.5f);
                var centre = board.position + at * cell;
                var size = new Vector2(cell * 0.84f * (1f - 0.55f * k), cell * 0.84f * (1f - 0.9f * k * k));
                var matrix = GUI.matrix; var before = GUI.color;
                GUIUtility.RotateAroundPivot(-35f * k, centre);
                GUI.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((k - 0.6f) / 0.4f));
                GUI.DrawTexture(new Rect(centre - size * 0.5f, size), portalPieces[ghost.color], ScaleMode.StretchToFill);
                GUI.matrix = matrix; GUI.color = before;
            }

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && board.Contains(e.mousePosition))
            {
                var c = Mathf.Clamp((int)((e.mousePosition.x - board.x) / cell), 0, Cols - 1);
                var r = Mathf.Clamp((int)((e.mousePosition.y - board.y) / cell), 0, Rows - 1);
                if (PortalOpen(c, r)) portalBoard[c, r] = null;
                e.Use(); Repaint();
            }
        }

        // A moldura original do jogo: os mesmos sprites (RoyalPostmanGameplayKit) nas mesmas posições do
        // BoardBorderRenderer, sem o material de brilho. Vértices em casas, y para baixo.
        static bool FrameStub(int x, int y, int dx, int dy) => dx != 0
            ? PortalOpen(dx > 0 ? x : x - 1, y - 1) != PortalOpen(dx > 0 ? x : x - 1, y)
            : PortalOpen(x - 1, dy > 0 ? y : y - 1) != PortalOpen(x, dy > 0 ? y : y - 1);

        static bool FrameTurn(int x, int y, out int sx, out int sy)
        {
            bool right = FrameStub(x, y, 1, 0), left = FrameStub(x, y, -1, 0), down = FrameStub(x, y, 0, 1), up = FrameStub(x, y, 0, -1);
            sx = right ? 1 : -1; sy = down ? 1 : -1;
            return right != left && up != down;
        }

        void DrawPortalFrame(Rect board, float cell)
        {
            if (Event.current.type != EventType.Repaint) return;
            var kit = RoyalPostmanGameplayKit.Load();
            if (kit == null || !kit.HasBorder) return;
            float thick = cell * kit.borderThickness, offset = thick * kit.borderOffset;
            float pixel = thick / kit.straight.rect.width, half = kit.straight.rect.width * 0.5f;

            // ponto do meio da faixa em cada virada: o vértice empurrado para fora da grade
            Vector2 Middle(int x, int y, int sx, int sy)
            {
                var outX = PortalOpen(x - 1, sy > 0 ? y : y - 1) ? 1f : -1f;
                var outY = PortalOpen(sx > 0 ? x : x - 1, y - 1) ? 1f : -1f;
                return board.position + new Vector2(x, y) * cell + new Vector2(outX, outY) * offset;
            }
            Sprite Corner(int sx, int sy) => sy > 0 ? (sx > 0 ? kit.cornerUpLeft : kit.cornerUpRight) : (sx > 0 ? kit.cornerDownLeft : kit.cornerDownRight);

            for (var x = 0; x <= Cols; x++)
                for (var y = 0; y <= Rows; y++)
                {
                    if (!FrameTurn(x, y, out var sx, out var sy)) continue;
                    var sprite = Corner(sx, sy);
                    var size = sprite.rect.size;
                    var middle = Middle(x, y, sx, sy);
                    var centre = middle + new Vector2(sx * (size.x * 0.5f - half), sy * (size.y * 0.5f - half)) * pixel;
                    GUI.DrawTexture(new Rect(centre - size * pixel * 0.5f, size * pixel), sprite.texture, ScaleMode.StretchToFill);

                    // trechos retos, a partir de cada curva para a direita e para baixo
                    for (var axis = 0; axis < 2; axis++)
                    {
                        if (axis == 0 ? sx < 0 : sy < 0) continue;
                        int ex = x, ey = y, tx = 0, ty = 0;
                        do { if (axis == 0) ex++; else ey++; } while (!FrameTurn(ex, ey, out tx, out ty) && ex <= Cols && ey <= Rows);
                        var end = Middle(ex, ey, tx, ty);
                        var other = Corner(tx, ty);
                        var reachA = ((axis == 0 ? sprite.rect.width : sprite.rect.height) - half) * pixel;
                        var reachB = ((axis == 0 ? other.rect.width : other.rect.height) - half) * pixel;
                        var direction = axis == 0 ? Vector2.right : Vector2.up;
                        var length = Vector2.Dot(end - middle, direction) - reachA - reachB;
                        if (length <= 0.01f) continue;
                        var at = middle + direction * (reachA + length * 0.5f);
                        // o lado esquerdo do sprite fica virado para fora
                        var angle = axis == 0 ? (PortalOpen(x, y) ? 90f : 270f) : (PortalOpen(x, y) ? 0f : 180f);
                        var turn = Quaternion.Euler(0f, 0f, angle);
                        Vector2 Point(float px, float py) => at + (Vector2)(turn * new Vector3(px, py));
                        float w = thick * 0.5f, h = length * 0.5f;
                        if (BladeReady()) Quad(bladeMaterial, kit.straight.texture, Point(-w, -h), Point(w, -h), Point(w, h), Point(-w, h), false);
                    }
                }
        }

        void DrawCone(Rect board, float cell, Vector2 centre, bool entry, float flash)
        {
            if (Event.current.type != EventType.Repaint) return;
            var at = board.position + centre * cell;
            var breathe = 0.5f + 0.5f * Mathf.Sin(clock * 3.2f + (entry ? 0f : 1.6f));
            var wide = cell * PortalArt.BeamTip * (1f + 0.03f * Mathf.Sin(clock * 2.1f));
            var length = cell * PortalArt.BeamLength * (1f + 0.08f * breathe + 0.3f * flash);
            var color = PortalArt.BeamColor(entry); color.a = Mathf.Clamp01(LightPower(breathe, flash));
            Shine(new Rect(at.x - wide * 0.5f, entry ? at.y - length : at.y, wide, length), PortalArt.Beam(), color, !entry);
        }

        static float LightPower(float breathe, float flash) => PortalArt.BeamAlpha * (0.85f + 0.15f * breathe) + 0.3f * flash;

        // Luz que clareia sem apagar, com o mesmo material do jogo.
        void Shine(Rect rect, Texture texture, Color color, bool flip)
        {
            if (portalLight == null) { portalLight = PortalArt.LightMaterial(); portalLight.hideFlags = HideFlags.HideAndDontSave; }
            portalLight.color = color;
            Quad(portalLight, texture, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin), new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), flip);
        }

        bool BladeReady()
        {
            if (bladeMaterial != null) return true;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) return false;
            bladeMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        // Cantos na ordem: alto-esquerda, alto-direita, baixo-direita, baixo-esquerda.
        static void Quad(Material material, Texture texture, Vector2 a, Vector2 b, Vector2 c, Vector2 d, bool flip)
        {
            material.mainTexture = texture;
            material.SetPass(0);
            float top = flip ? 0f : 1f, bottom = 1f - top;
            GL.Begin(GL.QUADS);
            GL.Color(Color.white);
            GL.TexCoord2(0f, top); GL.Vertex3(a.x, a.y, 0f);
            GL.TexCoord2(1f, top); GL.Vertex3(b.x, b.y, 0f);
            GL.TexCoord2(1f, bottom); GL.Vertex3(c.x, c.y, 0f);
            GL.TexCoord2(0f, bottom); GL.Vertex3(d.x, d.y, 0f);
            GL.End();
        }

        // centre em casas do tabuleiro.
        void DrawGate(Rect board, float cell, Vector2 centre, bool entry, float flash)
        {
            if (Event.current.type != EventType.Repaint) return;
            var texture = entry ? portalEntry : portalExit;
            var color = entry ? PortalArt.EntryColor : PortalArt.ExitColor;
            var at = board.position + centre * cell;
            float wide = cell * PortalArt.Width * (1f + 0.12f * flash), tall = wide * texture.height / texture.width;
            var breathe = 0.5f + 0.5f * Mathf.Sin(clock * 3.2f + (entry ? 0f : 1.6f));
            Shine(new Rect(at.x - wide * 0.68f, at.y - tall * 1.1f, wide * 1.36f, tall * 2.2f), BlockerBits.DustTexture(), new Color(color.r, color.g, color.b, 0.28f + 0.22f * breathe + 0.5f * flash), false);
            GUI.DrawTexture(new Rect(at.x - wide * 0.5f, at.y - tall * 0.5f, wide, tall), texture, ScaleMode.StretchToFill);

            if (!BladeReady()) return;
            var count = PortalArt.VertexCount;
            var points = new Vector2[count]; var uv = new Vector2[count]; var alpha = new float[count];
            PortalArt.Disc(clock * PortalArt.Spin * Mathf.Deg2Rad * (entry ? 1f : -1f), points, uv, alpha);
            var triangles = PortalArt.Triangles();
            bladeMaterial.mainTexture = texture;
            bladeMaterial.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            foreach (var i in triangles)
            {
                GL.Color(new Color(1f, 1f, 1f, alpha[i]));
                GL.TexCoord2(uv[i].x, uv[i].y);
                GL.Vertex3(at.x + points[i].x * wide * 0.5f, at.y - points[i].y * tall * 0.5f, 0f);
            }
            GL.End();

            // a boca do aro acesa, do lado que dá para a casa
            var lit = PortalArt.MouthColor(entry); lit.a = Mathf.Clamp01(LightPower(breathe, flash));
            var mouthY = at.y + (entry ? -1f : 1f) * tall * 0.20f;
            Shine(new Rect(at.x - wide * 0.46f, mouthY - tall * 0.425f, wide * 0.92f, tall * 0.85f), BlockerBits.DustTexture(), lit, false);
        }
    }
}
