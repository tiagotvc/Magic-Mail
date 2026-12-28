// Prefab do botão de fechar (anel dourado + miolo vermelho + X), reaproveitável em qualquer modal ou tela:
// Assets/RoyalAves/Prefabs/UI/CloseButton.prefab. A raiz é o Button (tamanho nativo 122x122); o miolo afunda ao apertar.
using System.Linq;
using RoyalAves.Meta;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.EditorTools
{
    public static class CloseButtonPrefab
    {
        public const string Path = "Assets/RoyalAves/Prefabs/UI/CloseButton.prefab";
        const string Art = "Assets/Royal Postman Art/Screens/Configurations/Pngs/Buttons/Close/";
        const string Teams = "Assets/Royal Postman Art/Screens/Teams/Pngs/";
        const string XIcon = "Assets/Royal Postman Art/Screens/Teams/Pngs/emblem-modal-x.png";
        public const float Width = 152f, Height = 146f;

        [MenuItem("Royal Magic/UI/Criar prefab do botão de fechar")]
        public static void Create() => Debug.Log("Royal Magic: prefab do botão de fechar em " + AssetDatabase.GetAssetPath(GetOrCreate(true)));

        public static GameObject GetOrCreate(bool rebuild = false)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (existing != null && !rebuild) return existing;
            System.IO.Directory.CreateDirectory("Assets/RoyalAves/Prefabs/UI");

            var root = new GameObject("CloseButton", typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(Width, Height);
            var hit = root.AddComponent<Image>();          // área de toque (transparente)
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;
            var button = root.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;

            Piece("Border", rt, Teams + "close-border.png", 152f, 146f);       // anel dourado com fundo laranja
            var center = Piece("Center", rt, Teams + "close-center.png", 133f, 128f);   // miolo vermelho por cima, o laranja aparece como filete
            Piece("XIcon", center, XIcon, 86f, 84f);        // filho do miolo: afunda junto no toque

            var pop = root.AddComponent<ButtonPopPress>();
            var so = new SerializedObject(pop);
            so.FindProperty("target").objectReferenceValue = center;
            so.FindProperty("pressedScale").floatValue = 0.93f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static RectTransform Piece(string name, RectTransform parent, string path, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(w, h);
            var image = go.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            image.raycastTarget = false;
            image.preserveAspect = true;
            if (image.sprite == null) Debug.LogWarning("Royal Magic: não achei o sprite " + path);
            return rt;
        }
    }
}
