// "Sem jogadas" com a Ferradura Magnética: em vez do texto na tela e de trocar as cores das peças, a ferradura
// embaralha as peças que já estão no tabuleiro. Aqui se escolhe para onde cada peça vai: sorteia arrumações até achar
// uma sem combinação pronta (três em linha ou quadrado 2x2) e com pelo menos uma troca que forma combinação.
// Só entram as peças simples que o jogador pode mexer: peça presa (fita, gelo, folhagem...) fica onde está.
using System.Collections.Generic;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public static class ShufflePlanner
    {
        public static int Tries = 400;

        /// Peças que podem trocar de lugar no embaralhar do "sem jogadas".
        public static List<Item> Movable(LevelManager level)
        {
            var result = new List<Item>();
            if (level == null || level.field == null) return result;
            foreach (var item in level.field.GetItems(true))
                if (IsMovable(item)) result.Add(item);
            return result;
        }

        static bool IsMovable(Item item)
        {
            if (item == null || !item.isActiveAndEnabled || item.falling || item.destroying || !item.CanMatchByColor || item.IsMulticolorReserved) return false;
            var sq = item.square;
            return sq != null && sq.Item == item && MovableSquare(sq);
        }

        static bool MovableSquare(Square sq) => sq != null && !sq.IsNone() && sq.CanGoOut() && sq.CanGoInto() && !sq.IsItemLocked && !FoliageLayer.Covers(sq);

        /// Para cada peça, a casa para onde ela vai (mesma ordem). null = nenhuma arrumação boa encontrada.
        public static List<Square> Plan(LevelManager level, List<Item> items)
        {
            if (level == null || level.levelData == null || items == null || items.Count < 2) return null;
            var cols = level.levelData.maxCols; var rows = level.levelData.maxRows;
            var color = new int[cols, rows];
            var movable = new bool[cols, rows];
            var squares = new Square[cols, rows];
            for (var c = 0; c < cols; c++)
                for (var r = 0; r < rows; r++)
                {
                    color[c, r] = -1;
                    var sq = level.GetSquare(c, r);
                    squares[c, r] = sq;
                    if (sq == null || sq.IsNone()) continue;
                    var it = sq.Item;
                    if (it != null && it.isActiveAndEnabled && it.square == sq && it.CanMatchByColor && !it.IsMulticolorReserved && !it.destroying)
                        color[c, r] = it.color;
                    movable[c, r] = MovableSquare(sq);
                }

            var slots = new List<Square>();
            var colors = new List<int>();
            foreach (var item in items) { slots.Add(item.square); colors.Add(item.color); }
            var order = new List<int>();
            for (var i = 0; i < items.Count; i++) order.Add(i);

            for (var attempt = 0; attempt < Tries; attempt++)
            {
                for (var i = order.Count - 1; i > 0; i--) { var j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
                // a peça i vai para a casa slots[order[i]]
                for (var i = 0; i < items.Count; i++) color[slots[order[i]].col, slots[order[i]].row] = colors[i];
                if (!HasMatch(color, cols, rows) && HasMove(color, movable, squares, cols, rows))
                {
                    var result = new List<Square>();
                    for (var i = 0; i < items.Count; i++) result.Add(slots[order[i]]);
                    return result;
                }
            }
            return null;
        }

        static int At(int[,] color, int cols, int rows, int x, int y) => x < 0 || y < 0 || x >= cols || y >= rows ? -2 : color[x, y];

        static bool HasMatch(int[,] color, int cols, int rows)
        {
            for (var c = 0; c < cols; c++)
                for (var r = 0; r < rows; r++)
                {
                    var k = color[c, r];
                    if (k < 0) continue;
                    if (At(color, cols, rows, c + 1, r) == k && At(color, cols, rows, c + 2, r) == k) return true;
                    if (At(color, cols, rows, c, r + 1) == k && At(color, cols, rows, c, r + 2) == k) return true;
                    if (At(color, cols, rows, c + 1, r) == k && At(color, cols, rows, c, r + 1) == k && At(color, cols, rows, c + 1, r + 1) == k) return true;
                }
            return false;
        }

        static bool HasMove(int[,] color, bool[,] movable, Square[,] squares, int cols, int rows)
        {
            for (var c = 0; c < cols; c++)
                for (var r = 0; r < rows; r++)
                    for (var d = 0; d < 2; d++)
                    {
                        var bx = c + (d == 0 ? 1 : 0); var by = r + (d == 1 ? 1 : 0);
                        if (bx >= cols || by >= rows || !movable[c, r] || !movable[bx, by]) continue;
                        var ca = color[c, r]; var cb = color[bx, by];
                        if (ca < 0 || cb < 0 || ca == cb) continue;
                        var dv = new Vector2(bx - c, by - r);
                        var sa = squares[c, r]; var sb = squares[bx, by];
                        if (sa.IsDirectionRestricted(dv) || sa.IsDirectionRestricted(-dv) || sb.IsDirectionRestricted(dv) || sb.IsDirectionRestricted(-dv)) continue;
                        color[c, r] = cb; color[bx, by] = ca;
                        var ok = LineAt(color, cols, rows, c, r) || LineAt(color, cols, rows, bx, by);
                        color[c, r] = ca; color[bx, by] = cb;
                        if (ok) return true;
                    }
            return false;
        }

        static bool LineAt(int[,] color, int cols, int rows, int x, int y)
        {
            var k = color[x, y];
            int h = 1, v = 1;
            for (var s = 1; At(color, cols, rows, x + s, y) == k; s++) h++;
            for (var s = 1; At(color, cols, rows, x - s, y) == k; s++) h++;
            for (var s = 1; At(color, cols, rows, x, y + s) == k; s++) v++;
            for (var s = 1; At(color, cols, rows, x, y - s) == k; s++) v++;
            return h >= 3 || v >= 3;
        }
    }
}
