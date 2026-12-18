using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    // Peças de interface (botões, modais, containers, faixas, abas) vão para o Android SEM compressão, no tamanho original:
    // o ASTC sujava os degradês e as bordas finas. Fundos de tela, ilustrações e imagens enormes seguem comprimidos,
    // porque sem compressão cada pixel ocupa 4 bytes de memória no celular.
    public static class UiTexturePolicy
    {
        // maior que qualquer modal (894x1275); acima disso é fundo ou ilustração
        const long MaxPixels = 1500000;

        static readonly string[] Folders =
        {
            "Assets/Royal Postman Art/Screens/",
            "Assets/Royal Postman Art/Buttons/",
            "Assets/Royal Postman Art/Resources/UI/",
        };
        static readonly string[] Skip =
        {
            "/Background/", "/New item achieved/", "/Albuns/", "/Loading/", "/Teams/", "/Icons/", "background", "mock",
        };

        public static bool Owns(string path)
        {
            if (!Folders.Any(path.StartsWith) || Skip.Any(s => path.IndexOf(s, System.StringComparison.OrdinalIgnoreCase) >= 0)) return false;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return false;
            ti.GetSourceTextureWidthAndHeight(out var w, out var h);
            return (long)w * h <= MaxPixels;
        }

        [MenuItem("Royal Magic/Build/UI sem compressão (botões, modais, containers)")]
        public static void ApplyFromMenu() => Apply();

        /// Aplica a regra nas imagens que entram no jogo. Devolve quantas mudaram.
        public static int Apply()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path);
            var res = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.Contains("/Resources/")
                && !p.Contains("/Editor/") && !AssetDatabase.IsValidFolder(p));
            var changed = 0; var owned = 0; long bytes = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in AssetDatabase.GetDependencies(scenes.Concat(res).ToArray(), true).Where(Owns))
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                    ti.GetSourceTextureWidthAndHeight(out var w, out var h);
                    owned++; bytes += (long)w * h * 4;
                    var ps = ti.GetPlatformTextureSettings("Android");
                    if (ps.overridden && ps.format == TextureImporterFormat.RGBA32 && ps.maxTextureSize >= 2048) continue;
                    ps.overridden = true;
                    ps.format = TextureImporterFormat.RGBA32;
                    ps.maxTextureSize = 2048;
                    ti.SetPlatformTextureSettings(ps);
                    ti.SaveAndReimport();
                    changed++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[UiTexturePolicy] UI sem compressão: {owned} imagens, {bytes / 1048576f:0} MB, {changed} alteradas agora");
            return changed;
        }
    }
}
