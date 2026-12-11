// Runa: importa as artes e monta o prefab do bloco (Resources/Blocks/38). Pode rodar de novo: só regrava.
using System;
using System.IO;
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class RuneTools
    {
        const string Art = "Assets/RoyalAves/Resources/Blockers/Rune/";
        // O motor carrega o bloco por Resources "Blocks/<nome do tipo>"; o tipo da runa não tem nome (ver RuneLayer.BlockType).
        public const string PrefabPath = "Assets/RoyalAves/Resources/Blocks/38.prefab";

        [MenuItem("Royal Aves/Elementos/Runa/Preparar runa (artes e prefab)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare a runa fora do Play Mode.");
            foreach (var file in new[] { "rune.png", "rune-core.png", "rune-halo.png" }) Import(Art + file);
            var whole = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "rune.png");
            if (whole == null) throw new InvalidOperationException("Imagens da runa ausentes em " + Art);

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = new GameObject(Path.GetFileNameWithoutExtension(PrefabPath)) { layer = 10 };
            try
            {
                // Este sprite não é desenhado no jogo (RuneLayer monta o próprio): serve de ícone no editor de fases.
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = whole;
                renderer.sortingOrder = 6;
                var square = root.AddComponent<Square>();
                square.type = RuneLayer.BlockType;
                square.canMoveIn = false;
                square.canMoveOut = false;
                square.aboveItem = false;
                square.cannotBeDestroy = false;
                square.undestroyable = false;
                square.sizeInSquares = Vector2Int.one;
                square.score = 100;
                root.AddComponent<BindLayer>().order = 6;
                root.AddComponent<EnchantedStone>();
                root.AddComponent<RuneLayer>();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("[Runa] Pronto: " + PrefabPath);
        }

        static void Import(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Imagem ausente: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
