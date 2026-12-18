// Monta o prefab da modal de missão falha (Resources/UI/MissionFailedModal.prefab) a partir do prefab da modal pré-jogo,
// já com a arte da fase difícil e sem as caveiras. O prefab da pré-jogo não é alterado.
//   Royal Magic > Modal de missão falha > Montar prefab   (refaz; ajustes feitos à mão no prefab se perdem)
// Medidas em pixels da arte da janela (894x1275), como no PreGameModalBuilder.
using System.IO;
using RoyalAves.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static RoyalAves.EditorTools.PreGameModalBuilder;

namespace RoyalAves.EditorTools
{
    public static class MissionFailedModalBuilder
    {
        const string Source = "Assets/Royal Postman Art/Resources/UI/PreGameModal.prefab";
        const string PrefabPath = "Assets/Royal Postman Art/Resources/UI/MissionFailedModal.prefab";
        const string Modal = "Assets/Royal Postman Art/Screens/Modal/";
        const string Padrao = Modal + "Padrao/";
        const string Pngs = "Assets/Royal Postman Art/Screens/PreGame/Pngs/";
        const string CheckIcon = "Assets/Royal Postman Art/Screens/Avatar/Pngs/Modal Avatar/Aba Avatar/check_icon.png";

        [MenuItem("Royal Magic/Modal de missão falha/Montar prefab")]
        static void BuildFromMenu()
        {
            if (File.Exists(PrefabPath) && !EditorUtility.DisplayDialog("Modal de missão falha",
                    "O prefab já existe. Montar de novo apaga os ajustes feitos à mão nele.", "Montar de novo", "Cancelar")) return;
            Build();
        }

        public static void Build()
        {
            LoadTextStyle();
            var root = PrefabUtility.LoadPrefabContents(Source);
            try
            {
                root.name = "MissionFailedModal";
                var view = root.GetComponent<PreGameModalView>();
                var extra = root.AddComponent<MissionFailedView>();
                extra.window = view;
                var panel = view.panel;

                // arte da fase difícil, sem caveiras e sem o "Difícil": só a fase na faixa
                view.miolo.sprite = view.mioloHard;
                view.goalsFrame.sprite = view.goalsHard;
                view.hardHeader.SetActive(true);
                view.normalHeader.SetActive(false);
                var skulls = view.hardHeader.transform.Find("Skulls");
                if (skulls != null) Object.DestroyImmediate(skulls.gameObject);
                view.difficultyLabel.gameObject.SetActive(false);
                Center(view.titleHard.rectTransform, 4, 34);
                Fit(view.titleHard, 92, 48);
                Fit(view.goalsLabel, view.goalsLabel.fontSize, 40);

                // marcas dos objetivos, copiadas em cada ícone
                var missed = Picture("Missed", view.goalsArea, Padrao + "FimDeFase/x_objetivo.png", 92, 92); Center(missed, 0, 0);
                extra.missedMark = missed.GetComponent<Image>();
                var done = Picture("Done", view.goalsArea, Pngs + "pill_green.png", 84, 84); Center(done, 0, 0);
                var tick = Picture("Mark", done, CheckIcon, 90, 90); Center(tick, 2, 4);
                extra.doneMark = done.GetComponent<Image>();
                missed.gameObject.SetActive(false); done.gameObject.SetActive(false);

                // "De novo" (verde) e o modificador grátis por anúncio (azul), lado a lado
                var play = (RectTransform)view.play.transform;
                play.sizeDelta = new Vector2(360, 163); At(play, 250, 1068);
                view.playLabel.rectTransform.sizeDelta = new Vector2(290, 116);
                Fit(view.playLabel, 66, 34);

                var free = Picture("FreeButton", panel, Modal + "button_border.png", 360, 163); At(free, 638, 1068);
                var center = Picture("Center", free, Modal + "btn_blue.png", 100, 100);
                center.anchorMin = new Vector2(0.047f, 0.11f); center.anchorMax = new Vector2(0.953f, 0.89f);
                center.offsetMin = center.offsetMax = Vector2.zero;
                center.GetComponent<Image>().preserveAspect = false;
                var film = Picture("Film", center, Modal + "Ícone dourado de filme com play vermelho.png", 92, 66); Center(film, -108, 0);
                extra.freeLabel = Label("Label", center, "Booster\ngrátis", 46, 190, 112); Center(extra.freeLabel.rectTransform, 24, 0);
                extra.freeLabel.lineSpacing = -22f;
                Fit(extra.freeLabel, 46, 26);
                extra.free = MakeButton(free, center, SoftPress);
                extra.freeGroup = free.gameObject.AddComponent<CanvasGroup>();

                // bolinha com o modificador da vez, no canto de cima do botão
                var badge = Picture("Badge", free, Padrao + "Containers/borda_powerup.png", 112, 110); Center(badge, 164, 82);
                var fill = Picture("Center", badge, Pngs + "button_yellow.png", 99, 97); Center(fill, 0, 0);
                var icon = Picture("Icon", fill, null, 72, 72); Center(icon, 0, 1);
                icon.GetComponent<Image>().sprite = view.bombIcon;
                extra.badge = badge;
                extra.badgeIcon = icon.GetComponent<Image>();

                view.close.transform.SetAsLastSibling();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("Royal Magic: prefab da modal de missão falha montado em " + PrefabPath);
        }

        static void Fit(TMP_Text text, float max, float min)
        {
            text.enableAutoSizing = true; text.fontSizeMax = max; text.fontSizeMin = min;
        }
    }
}
