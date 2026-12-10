// Mochila e equipamento do jogador: os itens que ele tem, o nível de cada um e o que está equipado
// (1 varinha, N runas, 1 pet). Salvo no PlayerPrefs e enviado para a nuvem pelo SaveGame.
//
//   RpgInventory.Add("wand-apprentice")   -> põe um item na mochila
//   RpgInventory.Equip(item.uid)          -> equipa no lugar certo para o tipo do item
//   RpgInventory.Stats                    -> soma dos atributos de tudo que está equipado
//
// O preço de melhorar um item (Upgrade) é de quem chama: aqui só sobe o nível.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Rpg
{
    public static class RpgInventory
    {
        /// Chave do PlayerPrefs. Está registrada em SaveGame para ir para a nuvem.
        public const string SaveKey = "royal-magic-rpg-v1";

        [Serializable]
        public class BagItem
        {
            public string uid;
            public string definitionId;
            public int level = 1;
        }

        [Serializable]
        class SaveData
        {
            public List<BagItem> bag = new List<BagItem>();
            public string wand = "";
            public List<string> runes = new List<string>();
            public string pet = "";
            public int nextUid = 1;
            public bool starterGranted;
        }

        static SaveData data;
        static SaveData Data => data ??= Load();

        /// Chamado depois de cada mudança salva.
        public static event Action Changed;

        public static IReadOnlyList<BagItem> Bag => Data.bag;
        public static bool IsFull => Data.bag.Count >= EquipmentCatalog.Instance.bagCapacity;

        public static BagItem Find(string uid) =>
            string.IsNullOrEmpty(uid) ? null : Data.bag.Find(i => i.uid == uid);

        public static EquipmentDefinition Definition(BagItem item) =>
            item == null ? null : EquipmentCatalog.Instance.Item(item.definitionId);

        /// Põe um item novo na mochila. Devolve null se a mochila está cheia ou o id não existe no catálogo.
        public static BagItem Add(string definitionId)
        {
            var item = AddSilently(Data, definitionId);
            if (item != null) Save();
            return item;
        }

        /// Tira o item da mochila (e do equipamento, se estava equipado).
        public static bool Remove(string uid)
        {
            var item = Find(uid);
            if (item == null) return false;
            ClearSlots(Data, uid);
            Data.bag.Remove(item);
            Save();
            return true;
        }

        /// Equipa o item. Runa vai para o primeiro espaço vazio; sem espaço vazio, troca a do primeiro.
        public static bool Equip(string uid)
        {
            var definition = Definition(Find(uid));
            if (definition == null) return false;
            if (definition.slot != EquipmentSlot.Rune) return EquipSilently(Data, uid, 0) && SaveAndTrue();
            if (Data.runes.Contains(uid)) return true;
            var free = Data.runes.IndexOf("");
            return EquipRune(uid, free < 0 ? 0 : free);
        }

        /// Equipa a runa num espaço específico (0 é o primeiro).
        public static bool EquipRune(string uid, int slotIndex)
        {
            var definition = Definition(Find(uid));
            if (definition == null || definition.slot != EquipmentSlot.Rune) return false;
            return EquipSilently(Data, uid, slotIndex) && SaveAndTrue();
        }

        public static void Unequip(EquipmentSlot slot, int runeIndex = 0)
        {
            switch (slot)
            {
                case EquipmentSlot.Wand: Data.wand = ""; break;
                case EquipmentSlot.Pet: Data.pet = ""; break;
                default:
                    if (runeIndex < 0 || runeIndex >= Data.runes.Count) return;
                    Data.runes[runeIndex] = "";
                    break;
            }
            Save();
        }

        /// Item equipado no lugar pedido, ou null se está vazio.
        public static BagItem Equipped(EquipmentSlot slot, int runeIndex = 0)
        {
            switch (slot)
            {
                case EquipmentSlot.Wand: return Find(Data.wand);
                case EquipmentSlot.Pet: return Find(Data.pet);
                default: return runeIndex >= 0 && runeIndex < Data.runes.Count ? Find(Data.runes[runeIndex]) : null;
            }
        }

        public static int RuneSlots => Data.runes.Count;

        public static bool IsEquipped(string uid) =>
            !string.IsNullOrEmpty(uid) && (Data.wand == uid || Data.pet == uid || Data.runes.Contains(uid));

        /// Sobe um nível do item. Devolve false se já está no nível máximo.
        public static bool Upgrade(string uid)
        {
            var item = Find(uid);
            var definition = Definition(item);
            if (definition == null || item.level >= definition.maxLevel) return false;
            item.level++;
            Save();
            return true;
        }

        /// Soma dos atributos de tudo que está equipado.
        public static EquipmentStats Stats
        {
            get
            {
                var total = new EquipmentStats();
                Sum(ref total, Find(Data.wand));
                Sum(ref total, Find(Data.pet));
                foreach (var uid in Data.runes) Sum(ref total, Find(uid));
                return total;
            }
        }

        static void Sum(ref EquipmentStats total, BagItem item)
        {
            var definition = Definition(item);
            if (definition != null) total += definition.StatsAt(item.level);
        }

        public static void ResetAll()
        {
            data = Normalize(new SaveData());
            Save();
        }

        /// Descarta o cache em memória (o save da nuvem foi aplicado no PlayerPrefs); a próxima leitura relê de lá.
        public static void InvalidateCache()
        {
            data = null;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetOnPlay() => data = null;

        // ---------------------------------------------------------------------------------------------

        static BagItem AddSilently(SaveData save, string definitionId)
        {
            var catalog = EquipmentCatalog.Instance;
            if (catalog.Item(definitionId) == null || save.bag.Count >= catalog.bagCapacity) return null;
            var item = new BagItem { uid = "i" + save.nextUid++, definitionId = definitionId };
            save.bag.Add(item);
            return item;
        }

        static bool EquipSilently(SaveData save, string uid, int runeIndex)
        {
            var item = save.bag.Find(i => i.uid == uid);
            var definition = Definition(item);
            if (definition == null) return false;
            if (definition.slot == EquipmentSlot.Rune && (runeIndex < 0 || runeIndex >= save.runes.Count)) return false;
            ClearSlots(save, uid);
            switch (definition.slot)
            {
                case EquipmentSlot.Wand: save.wand = uid; break;
                case EquipmentSlot.Pet: save.pet = uid; break;
                default: save.runes[runeIndex] = uid; break;
            }
            return true;
        }

        static void ClearSlots(SaveData save, string uid)
        {
            if (save.wand == uid) save.wand = "";
            if (save.pet == uid) save.pet = "";
            for (var i = 0; i < save.runes.Count; i++)
                if (save.runes[i] == uid) save.runes[i] = "";
        }

        static bool SaveAndTrue()
        {
            Save();
            return true;
        }

        static SaveData Load()
        {
            SaveData save = null;
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { save = JsonUtility.FromJson<SaveData>(json); }
                catch (ArgumentException) { save = null; }
            }
            return Normalize(save ?? new SaveData());
        }

        // Ajusta o save ao catálogo atual: número de espaços de runa e itens iniciais.
        static SaveData Normalize(SaveData save)
        {
            var catalog = EquipmentCatalog.Instance;
            save.bag ??= new List<BagItem>();
            save.runes ??= new List<string>();
            save.wand ??= "";
            save.pet ??= "";
            while (save.runes.Count < catalog.runeSlots) save.runes.Add("");
            if (save.runes.Count > catalog.runeSlots) save.runes.RemoveRange(catalog.runeSlots, save.runes.Count - catalog.runeSlots);
            for (var i = 0; i < save.runes.Count; i++) save.runes[i] ??= "";

            if (!save.starterGranted)
            {
                save.starterGranted = true;
                foreach (var id in catalog.starterItemIds)
                {
                    var item = AddSilently(save, id);
                    if (item == null) continue;
                    var definition = catalog.Item(id);
                    var free = definition.slot == EquipmentSlot.Rune ? save.runes.IndexOf("") : 0;
                    var taken = definition.slot == EquipmentSlot.Wand ? save.wand != "" : definition.slot == EquipmentSlot.Pet && save.pet != "";
                    if (free >= 0 && !taken) EquipSilently(save, item.uid, free);
                }
            }
            return save;
        }

        static void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
