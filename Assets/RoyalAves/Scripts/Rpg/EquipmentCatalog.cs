// Catálogo de equipamentos: varinhas, runas e pets, com os atributos de cada um.
// A mochila do jogador (RpgInventory) guarda só o id do item e o nível; o resto vem daqui.
// Edite Assets/RoyalAves/Resources/RoyalAvesEquipment.asset (menu Royal Aves/RPG/Criar configurações padrão).
// Sem o asset, o jogo usa os valores padrão de CreateDefault().
using System;
using System.Collections.Generic;
using RoyalAves.Meta;
using UnityEngine;

namespace RoyalAves.Rpg
{
    [CreateAssetMenu(fileName = "RoyalAvesEquipment", menuName = "Royal Aves/RPG/Catálogo de equipamentos")]
    public class EquipmentCatalog : ScriptableObject
    {
        public const string ResourcePath = "RoyalAvesEquipment";

        [Tooltip("Quantos itens cabem na mochila.")]
        [Min(1)] public int bagCapacity = 40;
        [Tooltip("Quantas runas podem ficar equipadas ao mesmo tempo.")]
        [Min(0)] public int runeSlots = 3;
        [Tooltip("Itens que o jogador ganha (e já equipa) na primeira vez que abre o jogo.")]
        public List<string> starterItemIds = new List<string>();

        public List<EquipmentDefinition> items = new List<EquipmentDefinition>();

        static EquipmentCatalog instance;

        public static EquipmentCatalog Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<EquipmentCatalog>(ResourcePath);
                if (instance == null) instance = CreateDefault();
                return instance;
            }
        }

        public EquipmentDefinition Item(string id) => items.Find(i => i.id == id);

        /// Só a varinha inicial. Runas e pets entram quando forem definidos.
        public static EquipmentCatalog CreateDefault()
        {
            var catalog = CreateInstance<EquipmentCatalog>();
            catalog.name = ResourcePath;
            catalog.items.Add(new EquipmentDefinition
            {
                id = "wand-apprentice", namePt = "Varinha de Aprendiz", nameEn = "Apprentice Wand",
                slot = EquipmentSlot.Wand, rarity = EquipmentRarity.Common,
                stats = new EquipmentStats { power = 1 },
                statsPerLevel = new EquipmentStats { power = 1 },
            });
            catalog.starterItemIds.Add("wand-apprentice");
            return catalog;
        }
    }

    [Serializable]
    public class EquipmentDefinition
    {
        public string id;
        public string namePt;
        public string nameEn;
        public EquipmentSlot slot;
        public EquipmentRarity rarity;
        public Sprite icon;
        [Tooltip("Atributos no nível 1.")]
        public EquipmentStats stats;
        [Tooltip("Ganho a cada nível acima do 1.")]
        public EquipmentStats statsPerLevel;
        [Min(1)] public int maxLevel = 10;

        public string Name => LocalizedImage.Current == GameLanguage.Portuguese ? namePt : nameEn;

        public EquipmentStats StatsAt(int level) =>
            stats + statsPerLevel.Times(Mathf.Clamp(level, 1, maxLevel) - 1);
    }
}
