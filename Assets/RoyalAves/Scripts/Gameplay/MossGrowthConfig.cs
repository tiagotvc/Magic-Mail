// Em quais fases o musgo cresce (ver MossGrowth.cs). Asset: Assets/RoyalAves/Resources/RoyalAvesMoss.asset.
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [CreateAssetMenu(fileName = "RoyalAvesMoss", menuName = "Royal Aves/Musgo (em quais fases cresce)")]
    public class MossGrowthConfig : ScriptableObject
    {
        public const string ResourcePath = "RoyalAvesMoss";

        [Tooltip("A partir de qual fase o musgo cresce. 0 = não cresce em nenhuma (só nas fases da lista abaixo).")]
        [Min(0)] public int growsFromLevel;
        [Tooltip("Fases em que o musgo cresce mesmo antes da fase acima.")]
        public List<int> growingLevels = new List<int>();
        [Tooltip("Fases em que o musgo fica parado mesmo depois da fase acima.")]
        public List<int> stillLevels = new List<int>();
        [Tooltip("De quantas em quantas jogadas sem tirar musgo ele cresce. 1 = toda jogada.")]
        [Min(1)] public int movesPerGrowth = 1;

        public bool GrowsIn(int level)
        {
            if (stillLevels.Contains(level)) return false;
            if (growingLevels.Contains(level)) return true;
            return growsFromLevel > 0 && level >= growsFromLevel;
        }
    }
}
