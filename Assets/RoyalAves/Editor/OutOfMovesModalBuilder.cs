// Monta o prefab da modal "Acabaram as jogadas" (Resources/UI/OutOfMovesModal.prefab) com as artes de
// Assets/Royal Postman Art/Screens/Modal/Padrao/AcabaramJogadas, seguindo o mock.
//   Royal Magic > Modal acabaram as jogadas > Montar prefab   (refaz; ajustes feitos à mão no prefab se perdem)
// Medidas em pixels da arte da borda (894x841), com o zero no canto de cima à esquerda.
using System.IO;
using RoyalAves.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static RoyalAves.EditorTools.PreGameModalBuilder;

namespace RoyalAves.EditorTools
{
    public static class OutOfMovesModalBuilder
    {
        const string PrefabPath = "Assets/Royal Postman Art/Resources/UI/OutOfMovesModal.prefab";
        const string Modal = "Assets/Royal Postman Art/Screens/Modal/";
        const string Art = Modal + "Padrao/AcabaramJogadas/";
        const string CloseArt = "Assets/Royal Postman Art/Screens/Configurations/Pngs/Buttons/Close/";

        [MenuItem("Royal Magic/Modal acabaram as jogadas/Montar prefab")]
        static void BuildFromMenu()
        {
            if (File.Exists(PrefabPath) && !EditorUtility.DisplayDialog("Modal acabaram as jogadas",
                    "O prefab já existe. Montar de novo apaga os ajustes feitos à mão nele.", "Montar de novo", "Cancelar")) return;
            Build();
        }

        public static void Build()
        {
            LoadTextStyle();
            var root = new GameObject("OutOfMovesModal", typeof(RectTransform));
            Stretch((RectTransform)root.transform);
            var view = root.AddComponent<OutOfMovesView>();

            // Fundo escuro: bem maior que a tela. Segura o toque, mas não fecha a modal.
            var dim = New("Dim", root.transform); dim.sizeDelta = new Vector2(6000, 6000);
            view.dim = dim.gameObject.AddComponent<Image>(); view.dim.color = new Color(0f, 0f, 0f, 0.72f);

            var panel = Picture("Panel", root.transform, Art + "borda.png", OutOfMovesView.PanelWidth, OutOfMovesView.PanelHeight);
            panel.GetComponent<Image>().raycastTarget = true;
            view.panel = panel;
            At(Picture("Miolo", panel, Art + "miolo.png", 844, 781), 447, 409.5f);

            var ribbon = Picture("Ribbon", panel, "Assets/Royal Postman Art/Screens/PreGame/Pngs/ribbon.png", 863, 227); At(ribbon, 447, 6);
            view.title = Label("Title", ribbon, OutOfMovesModal.Title(true), 68, 580, 120); Center(view.title.rectTransform, 6, 34); Shrink(view.title, 68, 40);
            view.question = Label("Question", panel, "Continuar?", 92, 720, 120); At(view.question.rectTransform, 447, 141); Shrink(view.question, 92, 50);

            At(Picture("Container", panel, Art + "container.png", 676, 265), 447, 355);
            var ball = Picture("Ball", panel, Art + "bola.png", 230, 226); At(ball, 447, 354);
            view.ball = ball;
            view.ballText = Label("Amount", ball, "+5", 102, 186, 124); Center(view.ballText.rectTransform, -4, 4); Shrink(view.ballText, 102, 54);
            view.ballText.fontSharedMaterial = Variant("LilitaOne Mais Jogadas", view.ballText.fontSharedMaterial, new Color(0.80f, 0.42f, 0.05f), 0.09f);
            view.ballText.enableVertexGradient = true;
            Color top = new Color32(255, 245, 70, 255), bottom = new Color32(255, 196, 30, 255);
            view.ballText.colorGradient = new VertexGradient(top, top, bottom, bottom);

            view.message = Label("Message", panel, OutOfMovesModal.Message(5, false, false, true), 40, 680, 58); At(view.message.rectTransform, 447, 522); Shrink(view.message, 40, 26);
            var plain = AssetDatabase.LoadAssetAtPath<Material>("Assets/RoyalAves/Fonts/LilitaOne Liso.mat");
            if (plain != null) view.message.fontSharedMaterial = plain;
            view.message.color = new Color32(232, 0, 104, 255);

            view.buy = MakeChoice("BuyButton", panel, 282, "button_center.png", "coin.png", 78, 78, "900", out view.buyLabel);
            view.watch = MakeChoice("WatchButton", panel, 612, "btn_blue.png", "Ícone dourado de filme com play vermelho.png", 98, 70, "Grátis", out view.watchLabel);

            var close = Picture("CloseButton", panel, CloseArt + "border_close.png", 122, 122); At(close, 852, 30);
            var center = Picture("Center", close, CloseArt + "center_close.png", 101, 102); Center(center, 0, 0);
            Center(Picture("Icon", center, CloseArt + "icone_close.png", 64, 61), 0, 0);
            view.close = MakeButton(close, center);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("Royal Magic: prefab da modal acabaram as jogadas montado em " + PrefabPath);
        }

        static Button MakeChoice(string name, RectTransform panel, float x, string fill, string icon, float iconW, float iconH, string text, out TMP_Text label)
        {
            var frame = Picture(name, panel, Modal + "button_border.png", 324, 147); At(frame, x, 668); frame.localScale = Vector3.one * 0.88f;
            var center = Picture("Center", frame, Modal + fill, 100, 100);
            center.anchorMin = new Vector2(0.047f, 0.11f); center.anchorMax = new Vector2(0.953f, 0.89f);
            center.offsetMin = center.offsetMax = Vector2.zero;
            center.GetComponent<Image>().preserveAspect = false;
            Center(Picture("Icon", center, Modal + icon, iconW, iconH), -84, 2);
            label = Label("Label", center, text, 58, 160, 100); Center(label.rectTransform, 46, 3); Shrink(label, 58, 28);
            return MakeButton(frame, center, SoftPress);
        }

        static Material Variant(string name, Material source, Color outline, float width)
        {
            var path = "Assets/RoyalAves/Fonts/" + name + ".mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (made == null) { made = new Material(source) { name = name }; AssetDatabase.CreateAsset(made, path); }
            made.SetColor("_OutlineColor", outline);
            made.SetFloat("_OutlineWidth", width);
            made.SetColor("_UnderlayColor", outline);
            EditorUtility.SetDirty(made);
            return made;
        }

        static void Shrink(TMP_Text text, float max, float min)
        {
            text.enableAutoSizing = true; text.fontSizeMax = max; text.fontSizeMin = min;
        }
    }
}
