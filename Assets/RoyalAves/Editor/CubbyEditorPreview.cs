// Editor de fases: o escaninho (armário postal) ocupa um bloco de 2x2 casas. Aqui ele é desenhado como no jogo: um
// armário só cobrindo as quatro casas, com as portas e as cartas dentro, e repetindo a sequência de quebra
// (portas caem, as cartas saem em quatro levas, o armário some).
// O grupo de 2x2 é achado pela mesma regra do jogo (MailCubbyCell.IsGroupAnchor): a casa de cima à esquerda é a âncora.
// Casas de escaninho que não fecham um 2x2 continuam com o desenho antigo, uma por casa, para o erro ficar visível.
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Level;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class CubbyEditorPreview
    {
        sealed class Part { public Sprite sprite; public Rect area; public int order; public Color color; public int door = -1, letter = -1; }

        static List<Part> parts;
        static Rect visible;
        static int[] lettersPerHit;
        static int doorCount, letterCount;
        static GameObject builtFrom;

        // tempos da repetição, em segundos
        const float Closed = 1.1f, DoorsFall = 0.5f, Hit = 0.75f, Break = 0.5f, Empty = 0.7f;

        static bool IsCubby(SquareBlocks cell) =>
            cell != null && (cell.blocks != null && cell.blocks.Count > 0
                ? cell.blocks.Any(layer => layer.squareType == SquareTypes.MailCubby)
                : cell.block == SquareTypes.MailCubby || cell.obstacle == SquareTypes.MailCubby);

        static bool Active(Transform transform, Transform root)
        {
            for (var t = transform; t != null; t = t.parent)
            {
                if (!t.gameObject.activeSelf) return false;
                if (t == root) break;
            }
            return true;
        }

        static bool Build()
        {
            var prefab = Resources.Load<GameObject>("Blocks/MailCubby");
            var cell = prefab != null ? prefab.GetComponentInChildren<MailCubbyCell>(true) : null;
            var visual = cell != null ? cell.visualPrefab : null;
            if (visual == null) return false;
            if (parts != null && builtFrom == visual) return true;
            var animation = visual.GetComponent<MailCubbyAnimation>();
            if (animation == null || animation.cabinet == null || animation.cabinet.sprite == null) return false;
            var root = visual.transform;
            var doors = animation.doors ?? new SpriteRenderer[0];
            var letters = animation.letters ?? new SpriteRenderer[0];
            parts = new List<Part>();
            foreach (var renderer in visual.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.sprite == null || !renderer.enabled || !Active(renderer.transform, root)) continue;
                // área do desenho no espaço do armário (sem giro: as peças do armário ficam retas)
                var scale = renderer.transform.lossyScale;
                var center = root.InverseTransformPoint(renderer.transform.position) + Vector3.Scale(renderer.sprite.bounds.center, scale);
                var size = Vector3.Scale(renderer.sprite.bounds.size, scale);
                parts.Add(new Part
                {
                    sprite = renderer.sprite, order = renderer.sortingOrder, color = renderer.color,
                    area = new Rect(center.x - Mathf.Abs(size.x) * 0.5f, center.y - Mathf.Abs(size.y) * 0.5f, Mathf.Abs(size.x), Mathf.Abs(size.y)),
                    door = System.Array.IndexOf(doors, renderer), letter = System.Array.IndexOf(letters, renderer),
                });
            }
            parts = parts.OrderBy(part => part.order).ToList();
            visible = animation.cabinetVisibleBounds;
            if (visible.width <= 0f || visible.height <= 0f)
            {
                var body = parts.Find(part => part.sprite == animation.cabinet.sprite);
                visible = body != null ? body.area : new Rect(-1f, -1f, 2f, 2f);
            }
            doorCount = doors.Length; letterCount = letters.Length;
            lettersPerHit = animation.lettersPerHit != null && animation.lettersPerHit.Length > 0 && animation.lettersPerHit.Sum() == letterCount
                ? animation.lettersPerHit : Enumerable.Repeat(Mathf.Max(1, letterCount / 4), 4).ToArray();
            builtFrom = visual;
            return true;
        }

        static bool IsAnchor(FieldData field, int c, int r)
        {
            int cols = field.maxCols, rows = field.maxRows;
            bool Has(int x, int y) => x >= 0 && y >= 0 && x < cols && y < rows && y * cols + x < field.levelSquares.Length && IsCubby(field.levelSquares[y * cols + x]);
            if (!Has(c, r) || !Has(c + 1, r) || !Has(c, r + 1) || !Has(c + 1, r + 1)) return false;
            int left = 0, up = 0;
            while (Has(c - 1 - left, r)) left++;
            while (Has(c, r - 1 - up)) up++;
            return left % 2 == 0 && up % 2 == 0;
        }

        /// A casa faz parte de um armário 2x2 completo (então o editor não desenha o armarinho individual nela).
        public static bool InGroup(FieldData field, int col, int row)
        {
            if (field == null || field.levelSquares == null) return false;
            for (var dy = 0; dy <= 1; dy++)
                for (var dx = 0; dx <= 1; dx++)
                    if (IsAnchor(field, col - dx, row - dy)) return true;
            return false;
        }

        /// Desenha os armários do campo por cima das casas. Chamado pelo editor de fases depois das casas.
        public static void Draw(FieldData field)
        {
            if (field == null || field.levelSquares == null || Event.current.type != EventType.Repaint) return;
            int cols = field.maxCols, rows = field.maxRows;
            SquareBlocks At(int c, int r) => c < 0 || r < 0 || c >= cols || r >= rows || r * cols + c >= field.levelSquares.Length ? null : field.levelSquares[r * cols + c];
            bool Has(int c, int r) => IsCubby(At(c, r));
            var any = false;
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    if (!Has(c, r) || !Has(c + 1, r) || !Has(c, r + 1) || !Has(c + 1, r + 1)) continue;
                    int left = 0, up = 0;
                    while (Has(c - 1 - left, r)) left++;
                    while (Has(c, r - 1 - up)) up++;
                    if (left % 2 != 0 || up % 2 != 0) continue;
                    var a = At(c, r).guiRect; var b = At(c + 1, r + 1).guiRect;
                    if (a.width <= 0f || b.width <= 0f) continue;
                    if (!Build()) return;
                    var area = Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
                    Paint(area);
                    any = true;
                }
            if (any && EditorWindow.focusedWindow != null) EditorWindow.focusedWindow.Repaint();       // mantém a animação rodando
        }

        static void Paint(Rect area)
        {
            // encaixa a moldura visível do armário nas quatro casas, com a mesma folga do jogo (97%)
            var fit = Mathf.Min(area.width / visible.width, area.height / visible.height) * 0.97f;
            var center = area.center;
            Rect Map(Rect local, Vector2 shift)
            {
                var x = center.x + (local.x - visible.center.x) * fit + shift.x;
                var y = center.y - (local.yMax - visible.center.y) * fit + shift.y;      // a tela cresce para baixo
                return new Rect(x, y, local.width * fit, local.height * fit);
            }

            var hits = lettersPerHit.Length;
            var total = Closed + DoorsFall + hits * Hit + Break + Empty;
            var t = Mathf.Repeat((float)EditorApplication.timeSinceStartup, total);
            var doorFall = Mathf.Clamp01((t - Closed) / DoorsFall);
            var hitClock = t - Closed - DoorsFall;
            var breaking = Mathf.Clamp01((t - Closed - DoorsFall - hits * Hit) / Break);
            var gone = t > Closed + DoorsFall + hits * Hit + Break;
            if (gone) return;

            // um tranco curto a cada batida
            var bump = 0f;
            if (hitClock >= 0f && breaking <= 0f) bump = Mathf.Sin(Mathf.Clamp01(Mathf.Repeat(hitClock, Hit) / 0.18f) * Mathf.PI) * 0.03f * area.width;
            var previous = GUI.color;
            foreach (var part in parts)
            {
                var alpha = 1f - breaking;
                var shift = new Vector2(0f, -bump);
                if (part.door >= 0)
                {
                    // portas: caem e somem
                    shift.y += doorFall * doorFall * area.height * 0.55f;
                    shift.x += (part.door % 2 == 0 ? -1f : 1f) * doorFall * area.width * 0.06f;
                    alpha *= 1f - doorFall;
                }
                else if (part.letter >= 0)
                {
                    // cartas: cada leva sai voando para cima quando chega a batida dela
                    int wave = 0, before = 0;
                    while (wave < hits - 1 && part.letter >= before + lettersPerHit[wave]) { before += lettersPerHit[wave]; wave++; }
                    var fly = Mathf.Clamp01((hitClock - wave * Hit) / (Hit * 0.6f));
                    if (hitClock < wave * Hit) fly = 0f;
                    shift.y -= fly * fly * area.height * 0.7f;
                    alpha *= 1f - fly;
                }
                if (alpha <= 0.01f) continue;
                GUI.color = new Color(part.color.r, part.color.g, part.color.b, part.color.a * alpha);
                var texture = part.sprite.texture; var source = part.sprite.textureRect;
                GUI.DrawTextureWithTexCoords(Map(part.area, shift), texture,
                    new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height), true);
            }
            GUI.color = previous;
        }
    }
}
