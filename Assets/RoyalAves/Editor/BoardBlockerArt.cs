// Desenho dos bloqueadores no Editor de fases com as medidas do jogo (as mesmas contas da janela Royal Magic/Blockers,
// que por sua vez copiam as de cada XxxLayer): vaso e colmeia no tamanho certo, arbusto e armário de poções como um
// bloco 2x2, bambu como fileira com a máquina na ponta direita, caixote colorido pelo número de camadas, runa acesa.
// Só o estado parado: sem animação, sem partículas.
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Level;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    internal static class BoardBlockerArt
    {
        // papel de cada casa num bloco 2x2: dona (desenha o bloco), parte (a dona já desenhou) ou sozinha
        const int Owner = 1, Member = 2, Lone = 3;
        static readonly Dictionary<SquareTypes, int[,]> roles = new Dictionary<SquareTypes, int[,]>();
        static Material runeGlow, runeLight;
        static readonly HashSet<(SquareBlocks, SquareTypes)> stacksDrawn = new HashSet<(SquareBlocks, SquareTypes)>();

        static bool Has(FieldData field, int c, int r, SquareTypes type) =>
            PlaygroundWindow.Inside(field, c, r) && PlaygroundWindow.At(field, c, r).blocks.Any(b => b.squareType == type);

        /// Uma vez por repintura, antes das casas: junta os blocos 2x2 do jeito do jogo (de cima para baixo, da esquerda
        /// para a direita; quatro casas livres viram um bloco, senão a casa fica sozinha).
        internal static void Begin(FieldData field)
        {
            roles.Clear();
            stacksDrawn.Clear();
            var types = new List<SquareTypes> { BushLayer.BlockType };
            for (var kind = 0; kind < PotionShelfLayer.KindNames.Length; kind++) types.Add(PotionShelfLayer.TypeOf(kind));
            foreach (var type in types)
            {
                var map = new int[field.maxCols + 1, field.maxRows + 1];
                var any = false;
                for (var r = 0; r < field.maxRows; r++)
                    for (var c = 0; c < field.maxCols; c++)
                    {
                        if (map[c, r] != 0 || !Has(field, c, r, type)) continue;
                        any = true;
                        var full = Has(field, c + 1, r, type) && Has(field, c, r + 1, type) && Has(field, c + 1, r + 1, type) &&
                                   map[c + 1, r] == 0 && map[c, r + 1] == 0 && map[c + 1, r + 1] == 0;
                        map[c, r] = full ? Owner : Lone;
                        if (full) map[c + 1, r] = map[c, r + 1] = map[c + 1, r + 1] = Member;
                    }
                if (any) roles[type] = map;
            }
        }

        /// Desenha a camada com a aparência do jogo. false = este tipo não tem desenho próprio aqui (segue o ícone).
        internal static bool Draw(FieldData field, int c, int r, SquareBlocks cell, SquareTypeLayer layer, Rect rect, float cellPixels)
        {
            var type = layer.squareType;
            if (type == VaseLayer.BlockType) return Standing(VaseTools.Whole, rect, cellPixels, VaseLayer.Fit, VaseLayer.Wide, VaseLayer.Drop);
            if (type == HiveLayer.BlockType) return Standing(HiveTools.Hive, rect, cellPixels, HiveLayer.Fit, 1f, HiveLayer.Drop);
            if (type == RuneLayer.BlockType) return Rune(rect, cellPixels, c, r);
            if (type == FoliageLayer.BlockType) return Foliage(rect, cellPixels);
            if (type == BambooLayer.BlockType) return Bamboo(field, c, r, rect, cellPixels);
            if (ColorCrateLayer.Is(type)) return ColorCrate(cell, layer, rect, cellPixels);
            if (type == BushLayer.BlockType || PotionShelfLayer.Is(type))
            {
                if (!roles.TryGetValue(type, out var map)) return false;
                var role = map[c, r];
                if (role == Member) return true;
                var block = role == Owner ? new Rect(rect.x, rect.y, cellPixels * 2f, cellPixels * 2f) : rect;
                return type == BushLayer.BlockType ? Bush(block) : Shelf(block, (int)type - (int)PotionShelfLayer.FirstType);
            }
            return false;
        }

        // Sombra leve, como a do jogo (SoftShadow).
        static void Shade(Rect rect, Sprite sprite)
        {
            var art = sprite != null ? PieceShadow.ShadowOf(sprite) : null;
            if (art == null) return;
            var size = new Vector2(rect.width * art.bounds.size.x / sprite.bounds.size.x, rect.height * art.bounds.size.y / sprite.bounds.size.y) * PieceShadow.Scale;
            var offset = PieceShadow.Offset * rect.height;
            var centre = rect.center + new Vector2(offset.x, -offset.y);
            var before = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, SoftShadow.Opacity * before.a);
            GUI.DrawTexture(new Rect(centre - size * 0.5f, size), art.texture, ScaleMode.StretchToFill);
            GUI.color = before;
        }

        static void Art(Rect rect, Sprite sprite)
        {
            Shade(rect, sprite);
            GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill);
        }

        // vaso e colmeia: altura pela casa, largura pela proporção da arte, apoiados no pé
        static bool Standing(Sprite sprite, Rect rect, float cell, float fit, float wideFactor, float drop)
        {
            if (sprite == null) return false;
            float tall = cell * fit, wide = tall * wideFactor * sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            var foot = new Vector2(rect.center.x, rect.center.y + drop * cell + tall * 0.5f);
            Art(new Rect(foot.x - wide * 0.5f, foot.y - tall, wide, tall), sprite);
            return true;
        }

        static bool Foliage(Rect rect, float cell)
        {
            var icon = PlaygroundWindow.BlockIcon(FoliageLayer.BlockType);
            if (icon == null) return false;
            var side = cell * FoliageLayer.Fit;
            GUI.DrawTexture(new Rect(rect.center.x - side * 0.5f, rect.center.y - side * 0.5f, side, side), icon, ScaleMode.StretchToFill);
            return true;
        }

        static bool ColorCrate(SquareBlocks cell, SquareTypeLayer layer, Rect rect, float cellPixels)
        {
            var type = layer.squareType;
            // a pilha inteira é um desenho só (o estado mostra quantas camadas faltam)
            if (!stacksDrawn.Add((cell, type))) return true;
            var layers = Mathf.Clamp(cell.blocks.Count(b => b.squareType == type), 1, ColorCrateLayer.MaxLayers);
            var sprite = ColorCrateTools.State((int)type - (int)ColorCrateLayer.FirstType, layers);
            if (sprite == null) return false;
            var side = cellPixels * ColorCrateLayer.Fit;
            Art(new Rect(rect.center.x - side * 0.5f, rect.center.y - side * 0.5f, side, side), sprite);
            return true;
        }

        static bool Bush(Rect block)
        {
            Sprite niche = BushTools.Niche, stage = BushTools.Stage(1);
            if (niche == null || stage == null) return false;
            var size = block.width * BushLayer.NicheFit;
            GUI.DrawTexture(new Rect(block.center.x - size * 0.5f, block.center.y - size * 0.5f, size, size), niche.texture, ScaleMode.ScaleToFit);
            Vector2 fine = BushLayer.StageSize[0], shift = BushLayer.StageShift[0];
            var texture = stage.texture;
            var fit = block.width * BushLayer.BushFit / Mathf.Max(texture.width, texture.height);
            float w = texture.width * fit * fine.x, h = texture.height * fit * fine.y;
            var centre = new Vector2(block.center.x + block.width * shift.x, block.center.y - block.width * (BushLayer.BushLift + shift.y));
            GUI.DrawTexture(new Rect(centre.x - w * 0.5f, centre.y - h * 0.5f, w, h), texture, ScaleMode.StretchToFill);
            return true;
        }

        static bool Shelf(Rect block, int kind)
        {
            Sprite cabinet = PotionShelfTools.Cabinet, potion = PotionShelfTools.Potion(Mathf.Clamp(kind, 0, PotionShelfLayer.KindNames.Length - 1));
            if (cabinet == null || potion == null) return false;
            var wide = block.width * PotionShelfLayer.Fit;
            var tall = wide * cabinet.rect.height / cabinet.rect.width;
            var body = new Rect(block.center.x - wide * 0.5f, block.center.y - tall * 0.5f, wide, tall);
            Art(body, cabinet);
            for (var slot = 0; slot < PotionShelfLayer.Slots; slot++)
            {
                var high = PotionShelfLayer.PotionHeight * body.height;
                var across = high * potion.rect.width / potion.rect.height;
                var foot = new Vector2(body.x + PotionShelfLayer.SlotX[slot % 3] * body.width, body.y + PotionShelfLayer.ShelfY[slot / 3] * body.height);
                Art(new Rect(foot.x - across * 0.5f, foot.y - high, across, high), potion);
            }
            return true;
        }

        // ---- bambu: a fileira inteira sai da casa mais à esquerda (a máquina fica na mais à direita)

        static void Piece(Sprite sprite, Vector2 o, float cell, float cx, float cy, float w, float h, bool shade)
        {
            if (sprite == null) return;
            var rect = new Rect(o.x + (cx - w * 0.5f) * cell, o.y - (cy + h * 0.5f) * cell, w * cell, h * cell);
            if (shade) Shade(rect, sprite); else GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill);
        }

        static bool Bamboo(FieldData field, int c, int r, Rect rect, float cell)
        {
            var type = BambooLayer.BlockType;
            if (Has(field, c - 1, r, type)) return true;   // a casa da esquerda já desenhou a fileira
            var length = 1;
            while (Has(field, c + length, r, type)) length++;
            Sprite front = BambooTools.Front, middle = BambooTools.Middle, longPiece = BambooTools.Long, ring = BambooTools.Ring,
                machine = BambooTools.Machine, teeth = BambooTools.Teeth;
            if (front == null || middle == null || longPiece == null || ring == null || machine == null || teeth == null) return false;

            // origem: centro da casa da máquina
            var origin = new Vector2(rect.x + (length - 0.5f) * cell, rect.center.y);
            var left = length - 1;
            if (left > 0)
            {
                // o bambu só aparece à esquerda da boca da máquina
                var clip = new Rect(rect.x - cell, origin.y - cell * 0.7f, origin.x + BambooLayer.Mouth * cell - (rect.x - cell), cell * 1.4f);
                GUI.BeginClip(clip);
                var o = origin - clip.position;
                var drop = -BambooLayer.BambooDrop;
                for (var pass = 0; pass < 2; pass++)   // todas as sombras antes de qualquer gomo, como no jogo
                    for (var j = left - 1; j >= 0; j--)
                    {
                        BambooLayer.PieceShape(j, left, out var art, out var edge, out var width);
                        Piece(art == 0 ? front : art == 2 ? longPiece : middle, o, cell, edge + width * 0.5f, drop, width, BambooLayer.BambooFit, pass == 0);
                        if (j > 0) Piece(ring, o, cell, -0.5f - left + j + BambooLayer.RingShift, drop, BambooLayer.RingDrawWidth, BambooLayer.RingHeight, pass == 0);
                    }
                GUI.EndClip();
            }
            Piece(machine, origin, cell, BambooLayer.BodyCentre, 0f, BambooLayer.BodyWidth, BambooLayer.MachineFit, true);
            Piece(teeth, origin, cell, BambooLayer.TeethCentre, 0f, BambooLayer.TeethWidth, BambooLayer.TeethFit, true);
            Piece(machine, origin, cell, BambooLayer.BodyCentre, 0f, BambooLayer.BodyWidth, BambooLayer.MachineFit, false);
            Piece(teeth, origin, cell, BambooLayer.TeethCentre, 0f, BambooLayer.TeethWidth, BambooLayer.TeethFit, false);
            return true;
        }

        // ---- runa: madeira, letra acesa (o material do jogo) e o brilho em volta, no meio do pulso

        static void Quad(Rect rect)
        {
            GL.Begin(GL.QUADS);
            GL.TexCoord2(0f, 1f); GL.Vertex3(rect.xMin, rect.yMin, 0f);
            GL.TexCoord2(1f, 1f); GL.Vertex3(rect.xMax, rect.yMin, 0f);
            GL.TexCoord2(1f, 0f); GL.Vertex3(rect.xMax, rect.yMax, 0f);
            GL.TexCoord2(0f, 0f); GL.Vertex3(rect.xMin, rect.yMax, 0f);
            GL.End();
        }

        static bool Rune(Rect cellRect, float cell, int c, int r)
        {
            if (RuneArt.Whole == null) return false;
            var side = cell * RuneArt.Fit;
            var rect = new Rect(cellRect.center.x - side * 0.5f, cellRect.center.y - side * 0.5f, side, side);
            Art(rect, RuneArt.Whole);
            if (Event.current.type != EventType.Repaint || RuneArt.Core == null || RuneArt.Halo == null) return true;
            const float pulse = 0.7f;
            if (runeGlow == null) runeGlow = RuneArt.GlowMaterial();
            if (runeGlow != null)
            {
                runeGlow.mainTexture = RuneArt.Core.texture;
                runeGlow.SetColor("_Color", RuneArt.Glow); runeGlow.SetColor("_Hot", RuneArt.Hot);
                runeGlow.SetVector("_Glow", RuneArt.GlowValues(pulse, 0f, 0f, (c * 0.37f + r * 0.61f) % 1f));
                runeGlow.SetPass(0);
                Quad(rect);
            }
            if (runeLight == null) runeLight = RuneArt.LightMaterial();
            if (runeLight != null)
            {
                runeLight.mainTexture = RuneArt.Halo.texture;
                runeLight.SetColor("_Color", RuneArt.HaloColor(pulse, 0f));
                runeLight.SetPass(0);
                Quad(rect);
            }
            return true;
        }

        // ---- o que a cobertura esconde: no jogo não aparece, mas quem monta a fase precisa ver

        static bool IsCover(SquareTypes type) => type == FoliageLayer.BlockType || type == MossLayer.BlockType;

        /// Selo no canto da casa com o bloqueador que está embaixo de folhagem ou slime. Vai depois do slime, que é
        /// desenhado por cima de tudo.
        internal static void DrawHidden(FieldData field, Rect area, float cellPixels)
        {
            for (var r = 0; r < field.maxRows; r++)
                for (var c = 0; c < field.maxCols; c++)
                {
                    var cell = PlaygroundWindow.At(field, c, r);
                    if (PlaygroundWindow.IsHole(cell) || !cell.blocks.Any(b => IsCover(b.squareType))) continue;
                    var index = cell.blocks.FindLastIndex(b => b.squareType != SquareTypes.EmptySquare && b.squareType != SquareTypes.NONE &&
                                                               b.squareType != SquareTypes.SugarSquare && !IsCover(b.squareType));
                    if (index < 0) continue;
                    var under = cell.blocks[index];
                    Texture icon;
                    try { icon = PlaygroundWindow.BlockIcon(under.squareType); } catch (System.Exception) { icon = null; }
                    if (icon == null) continue;
                    var side = cellPixels * 0.46f;
                    var badge = new Rect(area.x + (c + 0.5f) * cellPixels - side * 0.5f, area.y + (r + 0.5f) * cellPixels - side * 0.5f, side, side);
                    EditorGUI.DrawRect(badge, new Color(0.10f, 0.08f, 0.16f, 0.82f));
                    GUI.DrawTexture(new Rect(badge.x + 2f, badge.y + 2f, badge.width - 4f, badge.height - 4f), icon, ScaleMode.ScaleToFit);
                }
        }
    }
}
