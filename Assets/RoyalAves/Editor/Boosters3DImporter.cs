using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    /// Importação dos modelos 3D dos power-ups (Assets/RoyalAves/Art/Boosters3D/*.fbx, gerados pelos scripts de
    /// Tools/models3d). Mantém as cores por vértice (máscara do dourado e largura do contorno), não cria materiais e grava
    /// no TEXCOORD3 a normal suavizada por posição: o contorno do shader RoyalAves/Toon/Stylized3D não abre nas quinas.
    public sealed class Boosters3DImporter : AssetPostprocessor
    {
        const string Folder = "Assets/RoyalAves/Art/Boosters3D/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;     // igual ao Blender, que assou o mapa de normal
            importer.isReadable = true;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            var normal = assetPath.EndsWith("-normal.png");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal && !assetPath.EndsWith("-mask.png");     // máscara é dado, não cor
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Folder)) return;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) BakeSmoothNormals(filter.sharedMesh);
        }

        public static void BakeSmoothNormals(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var sums = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
            for (var i = 0; i < vertices.Length; i++)
            {
                var key = Key(vertices[i]);
                sums.TryGetValue(key, out var sum);
                sums[key] = sum + normals[i];
            }
            var smooth = new List<Vector3>(vertices.Length);
            for (var i = 0; i < vertices.Length; i++) smooth.Add(sums[Key(vertices[i])].normalized);
            mesh.SetUVs(3, smooth);
        }
    }
}
