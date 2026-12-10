// Musgo: cobertura que fica por cima de tudo na casa. A peça de baixo fica escondida e presa; uma combinação numa
// casa vizinha (em cruz, não na diagonal) ou um power-up que acerte a casa tira o musgo de uma vez e revela a peça.
// Não cai, não se espalha e não tem estado de dano: está ou não está.
//
// O desenho NÃO é o sprite deste objeto (ele fica desligado e serve só para o objetivo reconhecer a casa e para o
// editor de fases mostrar o ícone): quem desenha é o SlimeOverlay do tabuleiro (visual de slime mágico), que junta todas as casas de
// musgo numa massa só.
//
// Como o golpe é percebido: a camada é marcada como "não destrutível" para o motor não aplicar a remoção genérica
// dele (som de caixa e o bloco caindo), e este script observa o marcador de golpe da casa (Square.destroyIteration),
// que o motor liga em qualquer golpe na casa, venha de combinação vizinha ou de power-up.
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
    [AddComponentMenu("Royal Aves/Musgo")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class MossLayer : MonoBehaviour
    {
        /// Tipo do bloco. Provisório: vale 23, um valor ainda sem nome em SquareTypes (o 22 é o da folhagem). Por isso
        /// o prefab se chama "23" (o motor carrega o bloco pelo nome do tipo). Quando a linha "Moss," entrar no enum
        /// (Assets/SweetSugar/Scripts/Blocks/Square.cs), o prefab passa a se chamar "Moss".
        public const SquareTypes BlockType = (SquareTypes)23;

        [Tooltip("Aparência do musgo: textura, contorno e pedaços.")]
        [SerializeField] private ConnectedOverlayData overlayData;

        Square layer, cell;
        SpriteRenderer marker;
        SlimeOverlay overlay;
        bool removed, grown;

        /// Casa do tabuleiro onde o musgo está.
        public Square Cell => cell;
        /// true se este musgo está vivo, no topo da casa, neste tabuleiro.
        public bool IsOnBoard(SweetSugar.Scripts.Level.FieldBoard board) =>
            !removed && cell != null && cell.field == board && cell.GetSubSquare() == layer;

        public ConnectedOverlayData OverlayData { get => overlayData; set => overlayData = value; }

        public static int CountCells(LevelData data) => data == null || data.fields == null ? 0 : data.fields.Sum(field =>
            field.levelSquares.Count(square => square.blocks != null && square.blocks.Any(l => l.squareType == BlockType)));

        // Nasceu pelo crescimento (MossGrowth) e não pela fase: entra animado.
        void Awake() => grown = MossGrowth.IsGrowing;

        void Start()
        {
            layer = GetComponent<Square>();
            marker = GetComponent<SpriteRenderer>();
            marker.enabled = false;
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
            if (cell == null || cell.field == null) return;
            overlay = SlimeOverlay.For(cell.field, overlayData);
            if (overlay != null) overlay.Add(cell.col, cell.row, cell.transform.position, grown);
            MossGrowth.Register(this);
        }

        void Update()
        {
            if (removed || cell == null) return;
            // Só o que está no topo da casa leva o golpe.
            if (cell.destroyIteration != 0 && cell.GetSubSquare() == layer) Clear();
        }

        // Tira o musgo: a lógica acontece já; o sumiço do desenho corre por conta da cobertura.
        void Clear()
        {
            removed = true;
            MossGrowth.Unregister(this);
            MossGrowth.NotifyCleared();
            var manager = LevelManager.THIS;
            if (manager == null || manager.levelData == null) return;
            var data = manager.levelData;
            var sprite = marker.sprite;
            var counters = data.TargetCounters.Where(counter =>
                counter.collectingAction == CollectingTypes.Destroy &&
                counter.extraObjects != null && counter.extraObjects.Contains(sprite)).ToArray();
            var boardCell = cell;
            if (overlay != null) overlay.Remove(boardCell.col, boardCell.row, true);
            overlay = null;
            if (!boardCell.CompleteLayerRemoval(layer)) return;
            foreach (var counter in counters) counter.changeCount(-1);
            HiddenPiece.Reveal(boardCell, data);
        }

        void OnDestroy()
        {
            MossGrowth.Unregister(this);
            // Fase reiniciada ou trocada com o musgo ainda no lugar.
            if (!removed && overlay != null && cell != null) overlay.Remove(cell.col, cell.row, false);
        }
    }

    /// A peça "que estava embaixo" de uma cobertura: aparece na própria casa, sem cair, com uma cor que não fecha
    /// trinca com as vizinhas (a revelação não pode combinar sozinha).
    public static class HiddenPiece
    {
        public static void Reveal(Square boardCell, LevelData data)
        {
            // Se há peça em cima que vai cair nesta casa, é ela que ocupa o lugar: criar outra aqui deixava duas
            // peças na mesma casa (a revelada e a que caiu).
            if (boardCell == null || boardCell.Item != null || !boardCell.IsFree() || boardCell.IsHaveFallingItemsAbove()) return;
            var color = data.RandomPieceColor();
            for (var attempt = 0; attempt < 8 && FormsLine(boardCell, color); attempt++) color = data.RandomPieceColor();
            boardCell.GenItem(false, ItemsTypes.NONE, color);
        }

        static bool FormsLine(Square center, int color) =>
            Run(center, color, -1, 0) + Run(center, color, 1, 0) >= 2 || Run(center, color, 0, -1) + Run(center, color, 0, 1) >= 2;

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
    }
}
