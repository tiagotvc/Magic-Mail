// Folhagem: monta o prefab do bloco (Resources/Blocks/Foliage) e registra o objetivo "Foliage" no fim da lista de
// objetivos, sem mexer nos índices dos que já existem. Rode de novo depois de trocar as imagens em Art/Obstacles/Foliage.
using System;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class FoliageTools
    {
        public const string PrefabPath = "Assets/SweetSugar/Resources/Blocks/Foliage.prefab";

        [MenuItem("Royal Aves/Elementos/Folhagem/Preparar folhagem (prefab e objetivo)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare a folhagem fora do Play Mode.");
            var board = ImportBoardArt();
            AssetDatabase.ImportAsset(RoyalAvesAssetImporter.FoliageObjectiveAsset, ImportAssetOptions.ForceSynchronousImport);
            var objective = AssetDatabase.LoadAssetAtPath<Sprite>(RoyalAvesAssetImporter.FoliageObjectiveAsset);
            if (board == null || objective == null) throw new InvalidOperationException("Imagens da folhagem ausentes em Art/Obstacles/Foliage.");

            var root = new GameObject("Foliage") { layer = 10 };
            GameObject prefab;
            try
            {
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = board;
                // Por cima das peças e dos outros blocos da casa: a folhagem esconde o que está embaixo.
                renderer.sortingOrder = 6;
                var square = root.AddComponent<Square>();
                square.type = FoliageLayer.BlockType;
                square.canMoveIn = false;
                square.canMoveOut = false;
                square.aboveItem = false;
                square.cannotBeDestroy = false;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                root.AddComponent<BindLayer>().order = 6;
                root.AddComponent<FoliageLayer>();
                prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            RegisterTarget(prefab, board, objective);
            AssetDatabase.SaveAssets();
            Debug.Log("Folhagem preparada: prefab em " + PrefabPath + " e objetivo \"Foliage\" registrado.");
        }

        static Sprite ImportBoardArt()
        {
            var path = RoyalAvesAssetImporter.FoliageAsset;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            RoyalAvesAssetImporter.ConfigureGrassFloor(importer);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void RegisterTarget(GameObject prefab, Sprite board, Sprite objective)
        {
            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            var target = config.targets.FirstOrDefault(t => t.name == "Foliage");
            if (target == null)
            {
                // Sempre no fim: as fases guardam o objetivo pelo índice.
                target = new TargetContainer { name = "Foliage", localization =
                    JsonUtility.FromJson<LocalizationIndexFolder>(JsonUtility.ToJson(config.targets.First(t => t.name == "SolidBlock").localization)) };
                config.targets.Add(target);
            }
            target.collectAction = CollectingTypes.Destroy;
            target.localization.description.index = -1;
            target.localization.description.text = "Remova a folhagem";
            target.localization.failed.index = -1;
            target.localization.failed.text = "Ainda há folhagem";
            target.setCount = SetCount.FromLevel;
            target.prefabs = new System.Collections.Generic.List<GameObject> { prefab };
            // A imagem do tabuleiro fica na lista (é por ela que o objetivo reconhece a casa); o ícone é o arbusto com contorno.
            var list = new SpriteList();
            list.Add(new SpriteObject { icon = board });
            list.Add(new SpriteObject { icon = objective, uiSprite = true });
            target.defaultSprites = new SprArrays();
            target.defaultSprites.Add(new SprArray { sprites = list });
            EditorUtility.SetDirty(config);
        }
    }
}
