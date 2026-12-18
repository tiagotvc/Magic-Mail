// Caixas da semana (barra da modal de vitória): cria a configuração e traz atalhos de teste.
using System.IO;
using RoyalAves.Meta;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class WeeklyWinsMenu
    {
        const string AssetPath = "Assets/Royal Postman Art/Resources/" + WeeklyWinsSettings.ResourcePath + ".asset";

        [MenuItem("Royal Magic/Caixas da semana/Selecionar configuração")]
        static void Select() => Selection.activeObject = EnsureAsset();

        public static WeeklyWinsSettings EnsureAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<WeeklyWinsSettings>(AssetPath);
            if (asset != null) return asset;
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            AssetDatabase.Refresh();
            asset = ScriptableObject.CreateInstance<WeeklyWinsSettings>();
            asset.FillDefaults();
            AssetDatabase.CreateAsset(asset, AssetPath);
            AssetDatabase.SaveAssets();
            return asset;
        }

        [MenuItem("Royal Magic/Caixas da semana/Teste: falta 1 vitória para a caixa")]
        static void AlmostThere()
        {
            var now = WeeklyWinsState.Current;
            if (now.allDone) { Debug.Log("Caixas da semana: todas já foram ganhas. Zere a semana para testar de novo."); return; }
            WeeklyWinsState.DebugSet(WeeklyWinsState.DebugCount + now.goal - now.wins - 1);
            Debug.Log("Caixas da semana: a próxima vitória completa a caixa " + now.rarity + ".");
        }

        [MenuItem("Royal Magic/Caixas da semana/Teste: zerar a semana")]
        static void Reset()
        {
            WeeklyWinsState.DebugSet(0);
            Debug.Log("Caixas da semana: zerado.");
        }
    }
}
