// Registra na lista de objetivos do jogo os objetivos dos bloqueadores novos (ver BlockerGoals.cs). Sempre no fim da
// lista: as fases guardam o objetivo pelo índice, então os que já existem não mudam de lugar. Pode rodar de novo: só
// atualiza os que ele mesmo criou. Antes de gravar, copia a lista atual para Backups/.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class BlockerGoalTools
    {
        const string Blocks = "Assets/RoyalAves/Resources/Blocks/";

        sealed class Goal
        {
            public string name, text, failed, icon;
            public int[] types;
            public bool fromBoardSprite;     // conta pela imagem da casa (folhagem), como o slime
        }

        static readonly Goal[] Goals =
        {
            new Goal { name = "Foliage", text = "Remova a folhagem", failed = "Ainda há folhagem", types = new[] { 22 }, fromBoardSprite = true },
            new Goal { name = BlockerGoals.Vases, text = "Quebre as bússolas", failed = "Ainda há bússolas", types = new[] { 26 },
                icon = "Assets/RoyalAves/Art/Obstacles/Vase/vase.png" },
            new Goal { name = BlockerGoals.Bushes, text = "Pode os arbustos", failed = "Ainda há arbustos", types = new[] { 24 },
                icon = "Assets/RoyalAves/Art/Obstacles/Bush/bush-stage-1.png" },
            new Goal { name = BlockerGoals.Bamboo, text = "Corte o bambu", failed = "Ainda há bambu", types = new[] { 25 },
                icon = "Assets/RoyalAves/Art/Obstacles/Column/Bamboo/bamboo-objective.png" },
            new Goal { name = BlockerGoals.Bees, text = "Solte as abelhas", failed = "Ainda faltam abelhas", types = new[] { 27 },
                icon = "Assets/RoyalAves/Art/Obstacles/Generator/Hive/bee-body.png" },
            new Goal { name = BlockerGoals.Potions, text = "Estoure as poções", failed = "Ainda há poções", types = new[] { 28, 29, 30, 31, 32 },
                icon = "Assets/RoyalAves/Art/Obstacles/Color/PotionShelf/potion-rainbow.png" },
            new Goal { name = BlockerGoals.ColorCrates, text = "Quebre os caixotes coloridos", failed = "Ainda há caixotes", types = new[] { 33, 34, 35, 36, 37 },
                icon = "Assets/RoyalAves/Art/Obstacles/Color/Crates/crate-multi.png" },
            new Goal { name = BlockerGoals.Runes, text = "Quebre as runas com power-ups", failed = "Ainda há runas", types = new[] { 38 },
                icon = "Assets/RoyalAves/Resources/Blockers/Rune/rune.png" },
        };

        [MenuItem("Royal Aves/Elementos/Objetivos/Registrar objetivos dos bloqueadores")]
        public static void Register()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Registre fora do Play Mode.");
            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            if (config == null) throw new InvalidOperationException("Lista de objetivos ausente.");
            var path = AssetDatabase.GetAssetPath(config);
            var folder = "Backups/objetivos-" + DateTime.Now.ToString("yyyy-MM-dd");
            Directory.CreateDirectory(folder);
            var copy = folder + "/TargetEditorScriptable_" + DateTime.Now.ToString("HHmmss") + ".asset";
            File.Copy(path, copy, true);

            var before = config.targets.Select(t => t.name).ToArray();
            var report = new List<string>();
            foreach (var goal in Goals)
            {
                var prefabs = goal.types.Select(type => AssetDatabase.LoadAssetAtPath<GameObject>(Blocks + type + ".prefab")).ToList();
                if (prefabs.Any(p => p == null)) throw new InvalidOperationException("Prefab do bloco ausente para " + goal.name);
                var icon = goal.fromBoardSprite ? prefabs[0].GetComponent<SpriteRenderer>().sprite : AssetDatabase.LoadAssetAtPath<Sprite>(goal.icon);
                if (icon == null) throw new InvalidOperationException("Ícone ausente para " + goal.name);
                var target = config.targets.FirstOrDefault(t => t.name == goal.name);
                var created = target == null;
                if (created)
                {
                    target = new TargetContainer { name = goal.name, localization =
                        JsonUtility.FromJson<LocalizationIndexFolder>(JsonUtility.ToJson(config.targets.First(t => t.name == "SolidBlock").localization)) };
                    config.targets.Add(target);
                }
                target.collectAction = CollectingTypes.Destroy;
                target.localization.description.index = -1; target.localization.description.text = goal.text;
                target.localization.failed.index = -1; target.localization.failed.text = goal.failed;
                target.setCount = goal.fromBoardSprite ? SetCount.FromLevel : SetCount.Manually;
                target.prefabs = prefabs;
                var list = new SpriteList();
                list.Add(new SpriteObject { icon = icon, uiSprite = true });
                target.defaultSprites = new SprArrays();
                target.defaultSprites.Add(new SprArray { sprites = list });
                report.Add(goal.name + (created ? " (novo, índice " + (config.targets.Count - 1) + ")" : " (atualizado)"));
            }
            // os que já existiam continuam no mesmo índice
            for (var i = 0; i < before.Length; i++)
                if (config.targets[i].name != before[i]) throw new InvalidOperationException("Um objetivo antigo mudou de lugar: " + before[i]);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
            Debug.Log("[Objetivos] " + string.Join(", ", report) + ". Cópia da lista anterior: " + copy);
        }
    }
}
