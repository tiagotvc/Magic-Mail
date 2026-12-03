using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    /// Martelo Postal 3D: modelo e textura vêm de Tools/models3d/hammer/build_hammer.py (Blender). Aqui só montamos o
    /// material (shader RoyalAves/Toon/Stylized3D) e o prefab, uma vez. Se já existirem, são do usuário e não mudam.
    public static class Hammer3DAssets
    {
        public const string Folder = "Assets/RoyalAves/Art/Boosters3D/Hammer/";
        public const string ModelPath = Folder + "hammer.fbx";
        public const string TexturePath = Folder + "hammer-paint.png";
        public const string MaterialPath = Folder + "HammerToon.mat";
        public const string PrefabPath = Folder + "Hammer3D.prefab";

        [MenuItem("Royal Aves/VFX/Power-ups/Martelo 3D/Criar material e prefab (se faltar)")]
        static void CreateMenu()
        {
            var prefab = EnsurePrefab();
            if (prefab != null) { Selection.activeObject = prefab; EditorGUIUtility.PingObject(prefab); }
        }

        public const string NormalPath = Folder + "hammer-normal.png";
        public const string MaskPath = Folder + "hammer-mask.png";

        public static Material EnsureMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                var shader = Shader.Find("RoyalAves/Toon/Stylized3D");
                if (shader == null) { Debug.LogWarning("Shader RoyalAves/Toon/Stylized3D não compilou."); return null; }
                material = new Material(shader) { name = "HammerToon" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            // Só preenche mapa vazio: troca feita à mão no material fica.
            var changed = Fill(material, "_MainTex", TexturePath) | Fill(material, "_NormalMap", NormalPath) | Fill(material, "_MaskMap", MaskPath);
            if (changed) { EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material); }
            return material;
        }

        static bool Fill(Material material, string property, string path)
        {
            if (!material.HasProperty(property) || material.GetTexture(property) != null) return false;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) return false;
            material.SetTexture(property, texture);
            return true;
        }

        /// Raiz do prefab = centro da cabeça; o modelo vai como filho (o cabo aponta para -Y).
        public static GameObject EnsurePrefab()
        {
            var material = EnsureMaterial();
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) return existing;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null || material == null) { Debug.LogWarning("Falta o modelo do martelo 3D: " + ModelPath); return null; }

            var root = new GameObject("Hammer3D");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(model);
            body.name = "Model";
            body.transform.SetParent(root.transform, false);
            foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                for (var i = 0; i < slots.Length; i++) slots[i] = material;
                renderer.sharedMaterials = slots;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
