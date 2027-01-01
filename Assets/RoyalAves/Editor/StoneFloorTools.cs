// Pedra de chão no lugar da grama: cria o asset de arte e acerta o ícone da meta de cada fase.
// Fase com arbusto fica com o ícone de grama; todas as outras, com o de pedra.
using System.Linq;
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class StoneFloorTools
    {
        const string Art = "Assets/RoyalAves/Art/Obstacles/StoneFloor/";
        const string AssetPath = "Assets/RoyalAves/Resources/Blockers/StoneFloorArt.asset";

        public static bool HasBush(LevelData data) => data != null && data.fields != null && data.fields.Any(HasBush);
        public static bool HasBush(FieldData field) => field != null && field.levelSquares != null &&
            field.levelSquares.Any(s => s != null && s.blocks != null && s.blocks.Any(b => b.squareType == BushLayer.BlockType));

        [MenuItem("Royal Magic/Pedra de chão/Atualizar arte e ícones das metas")]
        public static void Apply()
        {
            // as folhas de pedaços são grandes: comprimidas no celular (as lajes ficam sem compressão)
            foreach (var sheet in new[] { "cacos_escura.png", "cacos_clara.png" })
                foreach (var platform in new[] { "Android", "iPhone" })
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(Art + sheet);
                    var settings = importer.GetPlatformTextureSettings(platform);
                    if (settings.overridden && settings.format == TextureImporterFormat.ASTC_4x4) continue;
                    settings.overridden = true; settings.format = TextureImporterFormat.ASTC_4x4; settings.maxTextureSize = 4096;
                    importer.SetPlatformTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            var art = AssetDatabase.LoadAssetAtPath<StoneFloorArt>(AssetPath);
            if (art == null) { art = ScriptableObject.CreateInstance<StoneFloorArt>(); AssetDatabase.CreateAsset(art, AssetPath); }
            art.dark = Enumerable.Range(0, 8).Select(i => AssetDatabase.LoadAssetAtPath<Sprite>(Art + "escura_" + i + ".png")).ToArray();
            art.light = Enumerable.Range(0, 8).Select(i => AssetDatabase.LoadAssetAtPath<Sprite>(Art + "clara_" + i + ".png")).ToArray();
            art.bitsDark = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "cacos_escura.png");
            art.bitsLight = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "cacos_clara.png");
            art.dust = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "poeira.png");
            art.goal = art.light[0];
            art.breakSound = Resources.Load<AudioClip>("Audio/pedra-quebrando");
            EditorUtility.SetDirty(art);

            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            var type = config.targets.FindIndex(t => t.name == "SugarSquare");
            foreach (var group in config.targets[type].defaultSprites) SetIcon(group.sprites, art.goal);
            EditorUtility.SetDirty(config);
            int stone = 0, grass = 0;
            foreach (var targets in Resources.LoadAll<TargetLevel>("Levels/Targets"))
            {
                if (!int.TryParse(targets.name.Replace("TargetLevel", ""), out var number)) continue;
                var level = Resources.Load<LevelContainer>("Levels/Level_" + number);
                var bush = level != null && HasBush(level.levelData);
                if (targets.targets == null || !targets.targets.Any(t => t != null && t.targetType.type == type)) continue;
                SyncGoal(targets, bush);
                if (bush) grass++; else stone++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[StoneFloor] metas com ícone de pedra: {stone}; de grama (arbusto): {grass}");
        }

        /// Ícone da meta de chão da fase: grama se ela tem arbusto, pedra se não tem.
        public static void SyncGoal(TargetLevel targets, bool bush)
        {
            var art = StoneFloorArt.Instance;
            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            if (targets == null || targets.targets == null || config == null || art == null) return;
            var type = config.targets.FindIndex(t => t.name == "SugarSquare");
            var icon = bush ? AssetDatabase.LoadAssetAtPath<Sprite>(RoyalAvesAssetImporter.GrassObjectiveAsset) : art.goal;
            var changed = false;
            foreach (var target in targets.targets)
                if (target != null && target.targetType.type == type) changed |= SetIcon(target.sprites, icon);
            if (changed) EditorUtility.SetDirty(targets);
        }

        // Só o ícone mostrado muda; as imagens da grama ficam na lista porque é por elas que a meta reconhece a casa.
        static bool SetIcon(SpriteList sprites, Sprite icon)
        {
            var shown = sprites?.FirstOrDefault(s => s.uiSprite);
            if (shown == null || icon == null || shown.icon == icon) return false;
            shown.icon = icon;
            return true;
        }
    }
}
