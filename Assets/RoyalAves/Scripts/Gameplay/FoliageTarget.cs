using RoyalAves.Gameplay;
using SweetSugar.Scripts.Level;

namespace SweetSugar.Scripts.TargetScripts
{
    // O carregador de fases acha o objetivo por este namespace e nome exatos (igual ao tipo do bloco).
    public sealed class Foliage : SolidBlock
    {
        public override void InitTarget(LevelData levelData)
        {
            for (int i = 0; i < subTargetContainers.Length; i++)
                subTargetContainers[i].count = i == 0 ? FoliageLayer.CountCells(levelData) : 0;
        }
    }
}
