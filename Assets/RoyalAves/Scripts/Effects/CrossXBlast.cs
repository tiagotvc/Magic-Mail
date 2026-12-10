// Disparo do Cross-X no jogo: quatro mísseis saem da peça (em cruz ou em X) e cada casa do caminho é atingida no
// instante em que a cabeça do míssil passa por ela. O visual vem do efeito de linha (PowerUpVfx.PlayCrossX).
// Aqui fica só o ritmo: quais casas pertencem a cada braço, quando cada uma é atingida e a trava da queda das peças.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class CrossXBlast
    {
        // Mesmo respiro do foguete: segura a queda um instante depois do último míssil, para dar tempo de ver a limpeza.
        const float FallHoldAfter = 0f; // sem pausa: as peças caem assim que o último míssil acerta

        /// As casas que o Cross-X limpa a partir de "origin": linha + coluna (cruz) ou as duas diagonais (X),
        /// já sem as que ficam atrás de uma barreira.
        public static List<Square> Cells(Square origin, bool diagonal)
        {
            if (origin == null || origin.field == null) return new List<Square>();
            var all = origin.field.squaresArray.Where(cell => cell != null && !cell.IsNone() && (diagonal
                ? Mathf.Abs(cell.col - origin.col) == Mathf.Abs(cell.row - origin.row)
                : cell.col == origin.col || cell.row == origin.row));
            return RoyalAves.Gameplay.ImpactBarrierSnapshot.Capture(origin.field).Filter(origin, all);
        }

        /// Dispara os mísseis. onPassed: chamado uma vez por casa, quando o míssil chega nela. Devolve o tempo até a
        /// última casa ser atingida (0 = sem efeito: as casas já foram processadas na hora).
        public static float Play(Square origin, IList<Square> cells, Action<Square> onPassed)
        {
            var manager = LevelManager.THIS;
            if (origin == null || cells == null || cells.Count == 0) return 0f;
            if (manager == null || !PowerUpVfx.IsAvailable)
            {
                foreach (var cell in cells) onPassed?.Invoke(cell);
                return 0f;
            }

            var center = origin.transform.position;
            var step = Mathf.Max(0.05f, manager.squareWidth);
            // Cada casa pertence ao braço para onde ela está (direção no mundo, arredondada para os oito sentidos).
            var arms = new Dictionary<Vector2Int, List<Square>>();
            foreach (var cell in cells)
            {
                var rel = cell.transform.position - center;
                var key = new Vector2Int(Mathf.Abs(rel.x) < step * 0.25f ? 0 : (int)Mathf.Sign(rel.x), Mathf.Abs(rel.y) < step * 0.25f ? 0 : (int)Mathf.Sign(rel.y));
                if (key == Vector2Int.zero) continue;
                if (!arms.TryGetValue(key, out var list)) arms[key] = list = new List<Square>();
                list.Add(cell);
            }

            var ends = new List<Vector3>();
            var schedule = new List<KeyValuePair<float, Square>>();
            if (cells.Contains(origin)) schedule.Add(new KeyValuePair<float, Square>(0f, origin));
            foreach (var arm in arms.Values)
            {
                var far = arm.OrderByDescending(cell => (cell.transform.position - center).sqrMagnitude).First().transform.position;
                far.z = center.z;
                ends.Add(far);
                var side = Vector2.Distance(far, center);
                foreach (var cell in arm)
                    schedule.Add(new KeyValuePair<float, Square>(PowerUpVfx.LineTimeAt(Vector2.Distance(cell.transform.position, center), side), cell));
            }
            if (ends.Count == 0)
            {
                foreach (var cell in cells) onPassed?.Invoke(cell);
                return 0f;
            }

            PowerUpVfx.PlayCrossX(center, ends, cells);
            schedule.Sort((a, b) => a.Key.CompareTo(b.Key));
            var last = schedule.Count > 0 ? schedule[schedule.Count - 1].Key : 0f;

            // Segura a queda das peças enquanto os mísseis passam (mesmo mecanismo do foguete e do canhão).
            var fallHold = new GameObject("CrossXFallHold");
            fallHold.AddComponent<GameBlocker>();
            UnityEngine.Object.Destroy(fallHold, last + FallHoldAfter);

            var level = manager.levelData;
            manager.StartCoroutine(Run());
            return last;

            IEnumerator Run()
            {
                var elapsed = 0f;
                foreach (var entry in schedule)
                {
                    while (elapsed < entry.Key) { yield return null; elapsed += Time.deltaTime; }
                    if (manager == null || manager.levelData != level) yield break;      // a fase acabou ou mudou
                    if (entry.Value != null) onPassed?.Invoke(entry.Value);
                }
            }
        }
    }
}
