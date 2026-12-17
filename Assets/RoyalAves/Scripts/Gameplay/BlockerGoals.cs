// Objetivos dos bloqueadores novos (vaso, arbusto, bambu, abelhas, poções, caixote colorido e runa).
//
// Para o motor todos são objetivos de quantidade fixa: a fase guarda o número e ganha quando ele chega a zero. Menos as
// abelhas (quem decide é quem monta a fase), a quantidade vem do tabuleiro: Count devolve o número, o editor de fases
// grava sozinho e, por segurança, o jogo confere de novo ao começar (Sync).
//
// Cada bloqueador avisa aqui quando sai (Collect): o ícone voa até o painel do objetivo e só então o número desce. A
// partida espera o voo terminar antes de decidir vitória ou derrota (mesma trava que o motor usa nos voos dele).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public static class BlockerGoals
    {
        // Nomes dos objetivos: iguais aos da lista de objetivos e às classes em SweetSugar.Scripts.TargetScripts.
        public const string Vases = "Vases", Bushes = "Bushes", Bamboo = "Bamboo", Bees = "Bees", Potions = "Potions",
            ColorCrates = "ColorCrates", Runes = "Runes";

        /// Voo do ícone até o painel (segundos) e tamanho dele na saída (fração da casa).
        public static float FlySeconds = 0.6f, FlySize = 0.8f;

        /// A quantidade deste objetivo é a que está no tabuleiro (ninguém digita).
        public static bool CountsFromBoard(string name) =>
            name == Vases || name == Bushes || name == Bamboo || name == Potions || name == ColorCrates || name == Runes;

        public static int Count(LevelData data, string name) =>
            data == null || data.fields == null ? 0 : data.fields.Sum(field => Count(field, name));

        static int Count(FieldData field, string name)
        {
            if (field == null || field.levelSquares == null) return 0;
            switch (name)
            {
                case Vases: return Cells(field, type => type == VaseLayer.BlockType);
                case Runes: return Cells(field, type => type == RuneLayer.BlockType);
                case ColorCrates: return Cells(field, ColorCrateLayer.Is);
                // o objetivo do arbusto é a grama que ele espalha ao quebrar (as casas dele e o anel em volta)
                case Bushes: return BushGrass(field).Sum(plan => plan.cells.Count);
                case Potions:
                    var shelves = 0;
                    for (var kind = 0; kind < PotionShelfLayer.KindNames.Length; kind++)
                    {
                        var own = PotionShelfLayer.TypeOf(kind);
                        shelves += Blocks(field, type => type == own);
                    }
                    return shelves * PotionShelfLayer.Slots;
                case Bamboo:
                    // fileira de N casas seguidas = N-1 casas de bambu (a da direita é a máquina)
                    var stalks = 0;
                    for (var row = 0; row < field.maxRows; row++)
                    {
                        var run = 0;
                        for (var col = 0; col <= field.maxCols; col++)
                        {
                            if (col < field.maxCols && Has(field, col, row, type => type == BambooLayer.BlockType)) { run++; continue; }
                            if (run > 1) stalks += run - 1;
                            run = 0;
                        }
                    }
                    return stalks;
                default: return 0;
            }
        }

        static bool Has(FieldData field, int col, int row, Func<SquareTypes, bool> match)
        {
            if (col < 0 || row < 0 || col >= field.maxCols || row >= field.maxRows) return false;
            var index = row * field.maxCols + col;
            if (index >= field.levelSquares.Length) return false;
            var cell = field.levelSquares[index];
            return cell != null && cell.blocks != null && cell.blocks.Any(layer => match(layer.squareType));
        }

        static int Cells(FieldData field, Func<SquareTypes, bool> match)
        {
            var count = 0;
            for (var row = 0; row < field.maxRows; row++)
                for (var col = 0; col < field.maxCols; col++)
                    if (Has(field, col, row, match)) count++;
            return count;
        }

        // Blocos 2x2: a mesma junção que o jogo faz (da esquerda para a direita, de cima para baixo; quatro casas livres
        // viram um bloco, senão a casa fica sozinha).
        static int Blocks(FieldData field, Func<SquareTypes, bool> match)
        {
            var used = new bool[field.maxCols + 1, field.maxRows + 1];
            var count = 0;
            for (var row = 0; row < field.maxRows; row++)
                for (var col = 0; col < field.maxCols; col++)
                {
                    if (used[col, row] || !Has(field, col, row, match)) continue;
                    var full = Has(field, col + 1, row, match) && Has(field, col, row + 1, match) && Has(field, col + 1, row + 1, match) &&
                               !used[col + 1, row] && !used[col, row + 1] && !used[col + 1, row + 1];
                    used[col, row] = true;
                    if (full) used[col + 1, row] = used[col, row + 1] = used[col + 1, row + 1] = true;
                    count++;
                }
            return count;
        }

        /// Grama que um arbusto vai plantar: bloco (canto de cima à esquerda e lado, 1 ou 2) e as casas.
        public sealed class BushGrassPlan
        {
            public int col, row, size;
            public readonly List<Vector2Int> cells = new List<Vector2Int>();
            public bool Owns(int c, int r) => c >= col && c < col + size && r >= row && r < row + size;
        }

        /// A grama de cada arbusto, na mesma ordem e junção 2x2 do jogo. Casa que dois arbustos alcançam conta só para o
        /// primeiro. Vale a mesma regra do plantio (BushLayer.PlantGrass): só casa de chão livre, sem grama nem bloqueador;
        /// as casas do próprio arbusto valem se embaixo dele só houver chão.
        public static List<BushGrassPlan> BushGrass(FieldData field)
        {
            var plans = new List<BushGrassPlan>();
            if (field == null || field.levelSquares == null) return plans;
            Func<SquareTypes, bool> bush = type => type == BushLayer.BlockType;
            var used = new bool[field.maxCols + 1, field.maxRows + 1];
            for (var row = 0; row < field.maxRows; row++)
                for (var col = 0; col < field.maxCols; col++)
                {
                    if (used[col, row] || !Has(field, col, row, bush)) continue;
                    var full = Has(field, col + 1, row, bush) && Has(field, col, row + 1, bush) && Has(field, col + 1, row + 1, bush) &&
                               !used[col + 1, row] && !used[col, row + 1] && !used[col + 1, row + 1];
                    used[col, row] = true;
                    if (full) used[col + 1, row] = used[col, row + 1] = used[col + 1, row + 1] = true;
                    plans.Add(new BushGrassPlan { col = col, row = row, size = full ? 2 : 1 });
                }
            var claimed = new HashSet<Vector2Int>();
            var ring = Mathf.Max(0, BushLayer.GrassRing);
            foreach (var plan in plans)
                for (var row = plan.row - ring; row < plan.row + plan.size + ring; row++)
                    for (var col = plan.col - ring; col < plan.col + plan.size + ring; col++)
                    {
                        if (col < 0 || row < 0 || col >= field.maxCols || row >= field.maxRows) continue;
                        var at = new Vector2Int(col, row);
                        if (claimed.Contains(at) || !WillGetGrass(field, col, row, plan.Owns(col, row))) continue;
                        claimed.Add(at);
                        plan.cells.Add(at);
                    }
            return plans;
        }

        static bool WillGetGrass(FieldData field, int col, int row, bool ownCell)
        {
            var index = row * field.maxCols + col;
            if (index >= field.levelSquares.Length) return false;
            var cell = field.levelSquares[index];
            if (cell == null || cell.block == SquareTypes.NONE || cell.blocks == null || cell.blocks.Count == 0) return false;
            foreach (var layer in cell.blocks)
            {
                if (ownCell && layer.squareType == BushLayer.BlockType) return true;      // o que está por cima do arbusto sai antes dele
                if (layer.squareType != SquareTypes.EmptySquare) return false;
            }
            return !ownCell;
        }

        /// Corrige um objetivo durante a partida: para cima sem conferir vitória; para baixo como uma coleta sem voo.
        public static void Adjust(string name, int delta)
        {
            if (delta == 0) return;
            Sync();
            var manager = LevelManager.THIS;
            var data = manager != null ? manager.levelData : null;
            var counter = data?.TargetCounters?.FirstOrDefault(c => c != null && c.targetLevel != null && c.targetLevel.name == name);
            if (counter == null) return;
            if (delta > 0) counter.count += delta;
            else if (counter.count > 0) counter.changeCount(Mathf.Max(delta, -counter.count));
        }

        // ---------------------------------------------------------------- no jogo

        static object synced;

        /// Confere a quantidade dos objetivos que vêm do tabuleiro, uma vez por partida, antes de qualquer coleta.
        public static void Sync()
        {
            var manager = LevelManager.THIS;
            var data = manager != null ? manager.levelData : null;
            var counters = data != null ? data.TargetCounters : null;
            if (counters == null || ReferenceEquals(counters, synced)) return;
            synced = counters;
            foreach (var counter in counters)
            {
                if (counter == null || counter.targetLevel == null || !CountsFromBoard(counter.targetLevel.name)) continue;
                var onBoard = Count(data, counter.targetLevel.name);
                if (onBoard > 0) counter.count = onBoard;
            }
        }

        /// Um bloqueador saiu: o ícone voa de "from" (mundo) até o painel e o objetivo desce um. Sem esse objetivo na
        /// fase, não faz nada.
        public static void Collect(string name, Vector3 from, Sprite icon, float delay = 0f)
        {
            Sync();
            var manager = LevelManager.THIS;
            var data = manager != null ? manager.levelData : null;
            if (data == null || data.TargetCounters == null) return;
            var counter = data.TargetCounters.FirstOrDefault(c => c != null && c.targetLevel != null && c.targetLevel.name == name);
            if (counter == null || counter.count <= 0) return;
            manager.StartCoroutine(Flight(manager, data, counter, from, icon, delay));
        }

        static IEnumerator Flight(LevelManager manager, LevelData data, TargetCounter counter, Vector3 from, Sprite icon, float delay)
        {
            var gui = UnityEngine.Object.FindObjectsByType<TargetGUI>(FindObjectsSortMode.None)
                .FirstOrDefault(g => g.subTargetContainer == counter && g.image != null);
            var field = manager.field;
            GameObject holder = null;
            AnimateItems barrier = null;
            if (icon != null && gui != null && field != null)
            {
                holder = new GameObject("Objetivo coletado") { layer = field.gameObject.layer };
                holder.transform.position = from + Vector3.back * 0.1f;
                var drawn = holder.AddComponent<SpriteRenderer>();
                drawn.sprite = icon; drawn.enabled = false;
                drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + 7;
                // trava: a partida não decide vitória/derrota com coleta no ar
                barrier = holder.AddComponent<AnimateItems>(); barrier.target = true; manager.animateItems.Add(barrier);
                if (delay > 0f) yield return new WaitForSeconds(delay);
                if (holder != null)
                {
                    var unit = field != null ? field.squareWidth * Mathf.Abs(field.transform.lossyScale.x) : 1f;
                    var size = unit * FlySize / Mathf.Max(0.0001f, Mathf.Max(icon.bounds.size.x, icon.bounds.size.y));
                    var start = holder.transform.position;
                    var end = Destination(gui, start);
                    var side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                    var bend = Vector3.Lerp(start, end, 0.35f) + new Vector3(side * unit * UnityEngine.Random.Range(0.8f, 1.6f), -unit * 0.4f, 0f);
                    var spin = side * UnityEngine.Random.Range(160f, 300f);
                    drawn.enabled = true;
                    for (var t = 0f; t < FlySeconds && holder != null; t += Time.deltaTime)
                    {
                        var u = t / FlySeconds;
                        var e = u * u * (3f - 2f * u);
                        holder.transform.position = Vector3.Lerp(Vector3.Lerp(start, bend, e), Vector3.Lerp(bend, end, e), e);
                        // salta ao sair e encolhe chegando
                        var pop = 1f + 0.25f * Mathf.Sin(Mathf.Clamp01(u * 4f) * Mathf.PI);
                        holder.transform.localScale = Vector3.one * (size * pop * Mathf.Lerp(1f, 0.55f, e));
                        holder.transform.rotation = Quaternion.Euler(0f, 0f, spin * e);
                        yield return null;
                    }
                }
            }
            else if (delay > 0f) yield return new WaitForSeconds(delay);

            if (barrier != null && manager != null) manager.animateItems.Remove(barrier);
            if (holder != null) UnityEngine.Object.Destroy(holder);
            if (manager == null || manager.levelData != data) yield break;
            if (gui != null) gui.PlayCollectionArrival();
            if (counter.count > 0) counter.changeCount(-1);
        }

        // Onde o painel do objetivo fica no mundo.
        static Vector3 Destination(TargetGUI gui, Vector3 from)
        {
            var camera = Camera.main;
            if (camera == null) return from + Vector3.up * 5f;
            var depth = Mathf.Abs(camera.transform.position.z - from.z);
            var canvas = gui.GetComponentInParent<Canvas>();
            var world = gui.image.rectTransform.TransformPoint(gui.image.rectTransform.rect.center);
            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, world);
                world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            }
            world.z = from.z;
            return world;
        }
    }
}

namespace SweetSugar.Scripts.TargetScripts
{
    // O carregador de fases acha o objetivo por este namespace e pelo nome exato (igual ao da lista de objetivos).
    public class BoardBlockerGoal : SolidBlock
    {
        protected virtual string Goal => null;

        public override void InitTarget(LevelData data)
        {
            if (!RoyalAves.Gameplay.BlockerGoals.CountsFromBoard(Goal)) return;
            foreach (var target in subTargetContainers) target.count = RoyalAves.Gameplay.BlockerGoals.Count(data, Goal);
        }

        public override void FulfillTarget<T>(T[] items) { }

        public override int GetDestinationCount()
        {
            var manager = LevelManager.THIS;
            var counters = manager != null && manager.levelData != null ? manager.levelData.TargetCounters : null;
            return counters == null ? 0 : counters.Where(c => c != null && c.targetLevel != null && c.targetLevel.name == Goal).Sum(c => c.count);
        }

        public override int GetDestinationCountSublevel() => GetDestinationCount();
    }

    public sealed class Vases : BoardBlockerGoal { protected override string Goal => RoyalAves.Gameplay.BlockerGoals.Vases; }
    public sealed class Bushes : BoardBlockerGoal { protected override string Goal => RoyalAves.Gameplay.BlockerGoals.Bushes; }
    public sealed class Bamboo : BoardBlockerGoal { protected override string Goal => RoyalAves.Gameplay.BlockerGoals.Bamboo; }
    public sealed class Bees : BoardBlockerGoal { protected override string Goal => RoyalAves.Gameplay.BlockerGoals.Bees; }
    public sealed class Potions : BoardBlockerGoal { protected override string Goal => RoyalAves.Gameplay.BlockerGoals.Potions; }
    public sealed class ColorCrates : BoardBlockerGoal { protected override string Goal => RoyalAves.Gameplay.BlockerGoals.ColorCrates; }
    public sealed class Runes : BoardBlockerGoal { protected override string Goal => RoyalAves.Gameplay.BlockerGoals.Runes; }

    // O slime (tipo "Moss") conta pelas casas cobertas, como a folhagem.
    public sealed class Moss : SolidBlock
    {
        public override void InitTarget(LevelData data)
        {
            for (var i = 0; i < subTargetContainers.Length; i++)
                subTargetContainers[i].count = i == 0 ? RoyalAves.Gameplay.MossLayer.CountCells(data) : 0;
        }
    }
}
