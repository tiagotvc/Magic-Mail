// Folhagem: arbusto que cobre a casa por cima. A peça de baixo fica escondida e presa; uma combinação numa casa vizinha
// ou um power-up tira a folhagem (um golpe) e revela a peça. Tocar nela não causa dano: o arbusto solta umas folhas e
// balança, e o balanço passa em dominó pelas outras folhagens da mesma coluna, como um vento.
using System.Collections;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class FoliageLayer : MonoBehaviour
    {
        /// Segundos entre uma folhagem e a seguinte no dominó da coluna.
        public static float SwayStep = 0.07f;
        /// Giro máximo do balanço, em graus.
        public static float SwayAngle = 5f;
        /// Duração do balanço de cada folhagem.
        public static float SwaySeconds = 0.6f;
        /// Quanto a imagem passa da casa (cobre o fio entre as casas sem quebrar a emenda).
        const float Overlap = 1.004f;
        /// Tipo do bloco. Provisório: vale 22, o próximo valor livre de SquareTypes, até a linha "Foliage," entrar no enum
        /// (Assets/SweetSugar/Scripts/Blocks/Square.cs); depois disso, trocar por BlockType.
        public const SquareTypes BlockType = (SquareTypes)22;
        static readonly Color LeafColor = new Color(0.36f, 0.72f, 0.08f);

        SpriteRenderer visual;
        Square cell;
        Vector3 restScale;
        Quaternion restRotation;
        Coroutine sway;
        bool started, removed;

        public static int CountCells(LevelData data) => data == null || data.fields == null ? 0 : data.fields.Sum(field =>
            field.levelSquares.Count(square => square.block == BlockType || square.obstacle == BlockType ||
                (square.blocks != null && square.blocks.Any(layer => layer.squareType == BlockType))));

        void Start()
        {
            visual = GetComponent<SpriteRenderer>();
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
            FitToCell();
            restScale = transform.localScale;
            restRotation = transform.localRotation;
            started = true;
        }

        // A imagem é seamless: cada folhagem ocupa exatamente a casa, para emendar com as vizinhas.
        void FitToCell()
        {
            if (cell == null || cell.field == null || visual == null || visual.sprite == null) return;
            var board = cell.field.transform.lossyScale;
            var parent = transform.parent.lossyScale;
            var size = visual.sprite.bounds.size;
            if (size.x <= 0f || size.y <= 0f || Mathf.Approximately(parent.x, 0f) || Mathf.Approximately(parent.y, 0f)) return;
            transform.localScale = new Vector3(
                cell.field.squareWidth * Mathf.Abs(board.x) * Overlap / (size.x * Mathf.Abs(parent.x)),
                cell.field.squareHeight * Mathf.Abs(board.y) * Overlap / (size.y * Mathf.Abs(parent.y)), 1f);
        }

        /// Toque do jogador: folhas soltas e balanço em dominó na coluna. Não causa dano.
        public void Rustle()
        {
            if (removed || !started || visual == null) return;
            Soft3DElementEffect.Burst(visual, LeafColor, 5, 0.55f);
            RippleColumn();
        }

        /// Combinação vizinha ou power-up: a folhagem se desfaz em folhas e revela a peça.
        public void HandleHit(Square boardCell)
        {
            if (removed) return;
            removed = true;
            StopSway();
            var manager = LevelManager.THIS;
            var data = manager.levelData;
            var layer = GetComponent<Square>();
            var source = GetComponent<SpriteRenderer>();
            var sprite = source.sprite;
            var counters = data.TargetCounters.Where(counter =>
                counter.collectingAction == CollectingTypes.Destroy &&
                counter.extraObjects != null && counter.extraObjects.Contains(sprite)).ToArray();
            cell = boardCell;
            RippleColumn();
            GrassDefoliateEffect.Play(source, manager, true, () =>
            {
                // Reiniciar ou sair da fase cancela a remoção da folhagem antiga.
                if (boardCell == null || layer == null || manager == null || manager.levelData != data) return;
                if (!boardCell.CompleteLayerRemoval(layer)) return;
                foreach (var counter in counters) counter.changeCount(-1);
                Reveal(boardCell, data);
            });
            source.enabled = false;
        }

        // A peça "que estava embaixo": aparece na própria casa, sem cair, com uma cor que não fecha trinca com as vizinhas.
        static void Reveal(Square boardCell, LevelData data)
        {
            if (boardCell.Item != null || !boardCell.IsFree() || boardCell.IsHaveFallingItemsAbove()) return;
            var color = data.RandomPieceColor();
            for (var attempt = 0; attempt < 8 && FormsLine(boardCell, color); attempt++) color = data.RandomPieceColor();
            boardCell.GenItem(false, ItemsTypes.NONE, color);
        }

        static bool FormsLine(Square center, int color)
        {
            return Run(center, color, -1, 0) + Run(center, color, 1, 0) >= 2 || Run(center, color, 0, -1) + Run(center, color, 0, 1) >= 2;
        }

        static int Run(Square center, int color, int stepCol, int stepRow)
        {
            var field = center.field;
            var count = 0;
            for (var distance = 1; distance <= 2; distance++)
            {
                int col = center.col + stepCol * distance, row = center.row + stepRow * distance;
                if (col < 0 || row < 0 || col >= field.fieldData.maxCols || row >= field.fieldData.maxRows) break;
                var neighbour = field.GetSquare(col, row);
                var item = neighbour != null ? neighbour.Item : null;
                if (item == null || item.currentType != ItemsTypes.NONE || item.color != color) break;
                count++;
            }
            return count;
        }

        // O balanço começa nesta casa e chega às outras folhagens da coluna com atraso proporcional à distância.
        void RippleColumn()
        {
            if (cell == null || cell.field == null || cell.field.squaresArray == null) return;
            foreach (var square in cell.field.squaresArray)
            {
                if (square == null || square.col != cell.col || square.subSquares == null) continue;
                var distance = Mathf.Abs(square.row - cell.row);
                foreach (var layer in square.subSquares)
                {
                    var foliage = layer != null ? layer.GetComponent<FoliageLayer>() : null;
                    if (foliage == null || foliage.removed || !foliage.started) continue;
                    foliage.Sway(distance * SwayStep, 1f / (1f + distance * 0.18f));
                }
            }
        }

        void Sway(float delay, float strength)
        {
            if (!isActiveAndEnabled) return;
            StopSway();
            sway = StartCoroutine(SwayRoutine(delay, strength));
        }

        IEnumerator SwayRoutine(float delay, float strength)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var elapsed = 0f;
            while (elapsed < SwaySeconds)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / SwaySeconds);
                var wave = Mathf.Sin(t * Mathf.PI * 4f) * Mathf.Exp(-t * 3.2f) * strength;
                transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, wave * SwayAngle);
                transform.localScale = Vector3.Scale(restScale, new Vector3(1f + wave * 0.05f, 1f - wave * 0.04f, 1f));
                yield return null;
            }
            RestorePose();
            sway = null;
        }

        void StopSway()
        {
            if (sway != null) StopCoroutine(sway);
            sway = null;
            RestorePose();
        }

        void RestorePose()
        {
            if (!started) return;
            transform.localRotation = restRotation;
            transform.localScale = restScale;
        }

        void OnDisable()
        {
            sway = null;
            RestorePose();
        }
    }
}
