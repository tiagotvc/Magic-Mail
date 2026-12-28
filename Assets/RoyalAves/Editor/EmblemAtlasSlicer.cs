// Corta os atlas de emblemas (Resources/Emblems) em 44 sprites cada, nomeados emblem-solar-N / emblem-lunar-N.
// Sprites cortados são assets de verdade: o prefab consegue guardar a referência (um sprite criado em tempo de execução
// se perderia ao salvar e a imagem apareceria como um quadrado branco).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.Meta
{
    public static class EmblemAtlasSlicer
    {
        const string Folder = "Assets/Royal Postman Art/Resources/Emblems/";
        const int Columns = 8, CellW = 197, CellH = 196, Count = 44;

        [MenuItem("Royal Magic/Tela de equipes/Cortar atlas de emblemas")]
        public static void Ensure()
        {
            Slice(Folder + "emblems-solar.png", "emblem-solar-");
            Slice(Folder + "emblems-lunar.png", "emblem-lunar-");
        }

        static void Slice(string path, string prefix)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            #pragma warning disable CS0618
            var current = importer.spritesheet;
#pragma warning restore CS0618
            if (importer.spriteImportMode == SpriteImportMode.Multiple && current != null && current.Length == Count
                && Mathf.Approximately(current[0].rect.width, CellW) && Mathf.Approximately(current[0].rect.height, CellH)) return;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var h = tex != null ? tex.height : CellH * 6;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            var sheet = new List<SpriteMetaData>();
            for (var i = 0; i < Count; i++)
            {
                var col = i % Columns; var row = i / Columns;
                sheet.Add(new SpriteMetaData
                {
                    name = prefix + i,
                    rect = new Rect(col * CellW, h - (row + 1) * CellH, CellW, CellH),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
            }
#pragma warning disable CS0618
            importer.spritesheet = sheet.ToArray();
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }
    }
}
