// Livro no lugar do caixote: cria o asset de arte, acerta o tamanho do desenho e o ícone da meta das fases da lista.
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class BookBlockerTools
    {
        const string AssetPath = "Assets/RoyalAves/Resources/Blockers/BookBlockerArt.asset";

        [MenuItem("Royal Magic/Livro no lugar do caixote/Atualizar arte e ícones das metas")]
        public static void Apply()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(RoyalAvesAssetImporter.BookAsset);
            importer.spritePixelsPerUnit = RoyalAvesAssetImporter.PixelsPerUnit(RoyalAvesAssetImporter.BookAsset);
            importer.SaveAndReimport();
            var art = AssetDatabase.LoadAssetAtPath<BookBlockerArt>(AssetPath);
            if (art == null) { art = ScriptableObject.CreateInstance<BookBlockerArt>(); AssetDatabase.CreateAsset(art, AssetPath); }
            art.book = AssetDatabase.LoadAssetAtPath<Sprite>(RoyalAvesAssetImporter.BookAsset);
            EditorUtility.SetDirty(art);
            foreach (var level in art.levels)
                SyncGoal(Resources.Load<TargetLevel>("Levels/Targets/TargetLevel" + level), level);
            AssetDatabase.SaveAssets();
        }

        /// Ícone da meta mostrado no editor (no jogo quem decide é Soft3DTargetVisuals).
        public static void SyncGoal(TargetLevel targets, int level)
        {
            var art = BookBlockerArt.Instance;
            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            if (targets == null || targets.targets == null || config == null || art == null || art.book == null || !art.levels.Contains(level)) return;
            var type = config.targets.FindIndex(t => t.name == "SolidBlock");
            foreach (var target in targets.targets)
            {
                if (target == null || target.targetType.type != type) continue;
                var shown = target.sprites?.FirstOrDefault(s => s.uiSprite);
                if (shown == null || shown.icon == art.book) continue;
                shown.icon = art.book;
                EditorUtility.SetDirty(targets);
            }
        }
    }
}
