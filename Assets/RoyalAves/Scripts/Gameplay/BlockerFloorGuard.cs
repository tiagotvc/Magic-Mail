// Piso debaixo de bloqueador: o editor de fases às vezes salva uma casa com bloqueador (caixa etc.) sem a camada de
// piso por baixo ("block: NONE" + o bloqueador). O motor trata "sem piso" como buraco e desliga o desenho da casa, então
// a casa ficava sem fundo atrás do bloqueador e continuava sem fundo depois que ele quebrava e as peças passavam por ali.
// Aqui, ao carregar a fase, toda casa que tem alguma coisa (não é buraco de verdade) volta a mostrar o piso.
// Só visual: não muda o tipo da casa nem as regras.
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public static class BlockerFloorGuard
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            LevelManager.OnLevelLoaded -= Restore; LevelManager.OnLevelLoaded += Restore;
        }

        static void Restore()
        {
            var manager = LevelManager.THIS;
            if (manager == null || manager.fieldBoards == null) return;
            foreach (var board in manager.fieldBoards)
            {
                if (board == null || board.squaresArray == null) continue;
                foreach (var square in board.squaresArray)
                {
                    if (square == null || square.type == SquareTypes.NONE) continue;
                    var floor = square.GetComponent<SpriteRenderer>();
                    if (floor != null && !floor.enabled) floor.enabled = true;
                }
            }
        }
    }
}
