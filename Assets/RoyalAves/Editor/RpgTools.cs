// Ferramentas da camada RPG: cria os assets de configuração (mundo e equipamentos) e confere se estão coerentes.
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Rpg;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class RpgTools
    {
        const string ResourcesFolder = "Assets/RoyalAves/Resources/";

        [MenuItem("Royal Aves/RPG/Criar configurações padrão")]
        public static void CreateDefaults()
        {
            Create(RpgWorldConfig.ResourcePath, RpgWorldConfig.CreateDefault);
            Create(EquipmentCatalog.ResourcePath, EquipmentCatalog.CreateDefault);
            AssetDatabase.SaveAssets();
        }

        // Nunca sobrescreve um asset que já existe: ele pode ter sido editado à mão.
        static void Create<T>(string name, System.Func<T> make) where T : ScriptableObject
        {
            var path = ResourcesFolder + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                Debug.Log($"[RPG] {path} já existe, mantido como está.", existing);
                return;
            }
            var asset = make();
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log($"[RPG] Criado {path}.", asset);
        }

        [MenuItem("Royal Aves/RPG/Conferir configurações")]
        public static void Validate()
        {
            var problems = new List<string>();
            var world = RpgWorldConfig.Instance;
            var catalog = EquipmentCatalog.Instance;

            foreach (var id in world.enemies.GroupBy(e => e.id).Where(g => g.Count() > 1).Select(g => g.Key))
                problems.Add($"Inimigo com id repetido: {id}");
            for (var i = 0; i < world.areas.Count; i++)
            {
                var area = world.areas[i];
                if (i > 0 && area.firstLevel <= world.areas[i - 1].LastLevel)
                    problems.Add($"Área {area.id}: começa na fase {area.firstLevel}, dentro da área anterior.");
                if (area.minionIds.Count == 0) problems.Add($"Área {area.id}: sem minions.");
                if (area.bosses.Count != 4) problems.Add($"Área {area.id}: tem {area.bosses.Count} chefes, o combinado são 4.");
                foreach (var id in area.minionIds)
                {
                    var minion = world.Enemy(id);
                    if (minion == null) problems.Add($"Área {area.id}: minion '{id}' não existe.");
                    else if (minion.kind != EnemyKind.Minion) problems.Add($"Área {area.id}: '{id}' está na lista de minions, mas é chefe.");
                }
                foreach (var slot in area.bosses)
                {
                    var boss = world.Enemy(slot.enemyId);
                    if (boss == null) problems.Add($"Área {area.id}: chefe '{slot.enemyId}' não existe.");
                    else if (boss.kind != EnemyKind.Boss) problems.Add($"Área {area.id}: '{slot.enemyId}' está como chefe, mas é minion.");
                    if (slot.localLevel < 1 || slot.localLevel > area.levelCount)
                        problems.Add($"Área {area.id}: chefe na fase {slot.localLevel}, fora da área (1 a {area.levelCount}).");
                }
            }

            foreach (var id in catalog.items.GroupBy(e => e.id).Where(g => g.Count() > 1).Select(g => g.Key))
                problems.Add($"Equipamento com id repetido: {id}");
            foreach (var id in catalog.starterItemIds)
                if (catalog.Item(id) == null) problems.Add($"Item inicial '{id}' não existe no catálogo.");

            if (problems.Count == 0)
                Debug.Log($"[RPG] Configuração coerente: {world.areas.Count} áreas, {world.enemies.Count} inimigos, {catalog.items.Count} equipamentos.");
            else
                Debug.LogWarning("[RPG] " + problems.Count + " problema(s):\n- " + string.Join("\n- ", problems));
        }
    }
}
