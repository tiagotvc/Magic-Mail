// Tipos básicos da camada RPG (inimigos, equipamentos e atributos). Só dados: nada aqui toca no tabuleiro.
using System;
using UnityEngine;

namespace RoyalAves.Rpg
{
    public enum EnemyKind { Minion, Boss }

    /// Onde o item é equipado. A ordem de liberação no jogo é varinha, depois runas, depois pets.
    public enum EquipmentSlot { Wand, Rune, Pet }

    public enum EquipmentRarity { Common, Rare, Epic, Legendary }

    /// Atributos que um equipamento dá. Os de todos os itens equipados são somados.
    [Serializable]
    public struct EquipmentStats
    {
        [Tooltip("Dano somado a cada golpe no inimigo.")]
        public int power;
        [Tooltip("Chance de golpe crítico (0 a 1).")]
        [Range(0, 1)] public float critChance;
        [Tooltip("Dano a mais do crítico (0,5 = +50%).")]
        [Min(0)] public float critBonus;
        [Tooltip("Pontos a mais por inimigo derrotado (0,1 = +10%).")]
        [Min(0)] public float scoreBonus;
        [Tooltip("Moedas a mais no fim da fase (0,1 = +10%).")]
        [Min(0)] public float coinBonus;

        public static EquipmentStats operator +(EquipmentStats a, EquipmentStats b) => new EquipmentStats
        {
            power = a.power + b.power,
            critChance = Mathf.Clamp01(a.critChance + b.critChance),
            critBonus = a.critBonus + b.critBonus,
            scoreBonus = a.scoreBonus + b.scoreBonus,
            coinBonus = a.coinBonus + b.coinBonus,
        };

        /// Os mesmos atributos multiplicados (usado para somar o ganho de cada nível do item).
        public EquipmentStats Times(int times) => new EquipmentStats
        {
            power = power * times,
            critChance = Mathf.Clamp01(critChance * times),
            critBonus = critBonus * times,
            scoreBonus = scoreBonus * times,
            coinBonus = coinBonus * times,
        };
    }
}
