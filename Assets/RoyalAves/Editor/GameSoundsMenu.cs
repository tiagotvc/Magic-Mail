// Menu Royal Aves > Sons do jogo: abre (e cria, se ainda não existir) o asset com os sons trocáveis do jogo.
// Na criação, cada campo já vem com o som que está em uso (os arquivos de Resources/Audio).
using System.IO;
using RoyalAves.Audio;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class GameSoundsMenu
    {
        const string Folder = "Assets/Royal Postman Art/Resources/Settings";
        const string AssetPath = Folder + "/GameSounds.asset";
        const string Audio = "Assets/Royal Postman Art/Resources/Audio/";

        [InitializeOnLoadMethod]
        static void EnsureLater() => EditorApplication.delayCall += () => Ensure();

        static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + file);

        static GameSounds Ensure()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameSounds>(AssetPath);
            if (asset != null) return asset;
            if (!Directory.Exists(Folder)) { Directory.CreateDirectory(Folder); AssetDatabase.Refresh(); }
            asset = ScriptableObject.CreateInstance<GameSounds>();
            asset.click = Clip("UiClick.ogg");
            asset.modalOpen = Clip("UiModalOpen.ogg");
            asset.coins = Clip("UiCoins.ogg");
            asset.pieceSwap = Clip("PieceSwap.ogg");
            asset.matchBreak = Clip("MatchBreak.ogg");
            asset.talismanCast = Clip("ColorBombCast.wav");
            asset.talismanVolley = Clip("ColorBombVolley.wav");
            asset.bombClick = Clip("BombClick.wav");
            AssetDatabase.CreateAsset(asset, AssetPath);
            AssetDatabase.SaveAssets();
            return asset;
        }

        [MenuItem("Royal Aves/Sons do jogo")]
        static void Open()
        {
            var asset = Ensure();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }
}
