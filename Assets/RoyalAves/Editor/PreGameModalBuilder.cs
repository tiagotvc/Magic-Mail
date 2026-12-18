// Monta o prefab da modal pré-jogo (Resources/UI/PreGameModal.prefab) com as artes de
// Assets/Royal Postman Art/Screens/PreGame/Pngs, seguindo o mock da modal.
//   Royal Aves > Modal pré-jogo > Montar prefab   (apaga e refaz; ajustes feitos à mão no prefab se perdem)
// As medidas abaixo estão em pixels da arte da janela (panel.png, 894x1275), com o zero no canto de cima à esquerda:
// cada pixel do mock vale 2 da arte. O tamanho na tela é resolvido em PreGameModalView; a ligação com o jogo, em
// PreGameModal.
using System.IO;
using System.Linq;
using RoyalAves.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.EditorTools
{
    public static class PreGameModalBuilder
    {
        const string Pngs = "Assets/Royal Postman Art/Screens/PreGame/Pngs/";
        const string PrefabPath = "Assets/Royal Postman Art/Resources/UI/PreGameModal.prefab";
        const string FontPath = "Assets/RoyalAves/Fonts/LilitaOne SDF.asset";
        const string BaseMaterialPath = "Assets/RoyalAves/Fonts/LilitaOne Modal Botao.mat";
        const string MaterialPath = "Assets/RoyalAves/Fonts/LilitaOne PreGame.mat";
        // Artes que já existem no projeto e são reaproveitadas.
        const string PlayBorder = "Assets/Royal Postman Art/Screens/Modal/button_border.png";
        /// Peças padrão das modais: borda única, miolos e containers separados.
        const string Padrao = "Assets/Royal Postman Art/Screens/Modal/Padrao/";
        const string PlayCenter = "Assets/Royal Postman Art/Screens/Modal/button_center.png";
        const string PlusBadge = "Assets/Royal Postman Art/Screens/Gameplay/plus_button.png";
        const string CheckIcon = "Assets/Royal Postman Art/Screens/Avatar/Pngs/Modal Avatar/Aba Avatar/check_icon.png";
        const string CloseArt = "Assets/Royal Postman Art/Screens/Configurations/Pngs/Buttons/Close/";
        const string HardSkulls = "Assets/Royal Postman Art/Resources/UI/Home/hard_skulls.png";
        const string BombIcon = "Assets/RoyalAves/Art/Specials/dinamite-idle.png";

        static TMP_FontAsset font;
        static Material textMaterial;

        [MenuItem("Royal Aves/Modal pré-jogo/Montar prefab")]
        static void BuildFromMenu()
        {
            if (File.Exists(PrefabPath) && !EditorUtility.DisplayDialog("Modal pré-jogo",
                    "O prefab já existe. Montar de novo apaga os ajustes feitos à mão nele.", "Montar de novo", "Cancelar")) return;
            Build();
        }

        /// Fonte e material de texto das modais novas (usado também pelo BoostShopModalBuilder).
        internal static void LoadTextStyle()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            textMaterial = TextMaterial();
        }

        public static void Build()
        {
            LoadTextStyle();

            var root = new GameObject("PreGameModal", typeof(RectTransform));
            var rootRt = (RectTransform)root.transform;
            Stretch(rootRt);
            var view = root.AddComponent<PreGameModalView>();

            // Fundo escuro: bem maior que a tela, para cobrir tudo mesmo se o pai não for a tela inteira.
            var dim = New("Dim", rootRt);
            dim.anchorMin = dim.anchorMax = new Vector2(0.5f, 0.5f); dim.sizeDelta = new Vector2(6000f, 6000f);
            var dimImage = dim.gameObject.AddComponent<Image>(); dimImage.color = new Color(0f, 0f, 0f, 0.72f);
            view.dim = Plain(dim);

            var panel = Picture("Panel", rootRt, Padrao + "Grande/borda_grande.png", PreGameModalView.PanelWidth, PreGameModalView.PanelHeight);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.GetComponent<Image>().raycastTarget = true;      // tocar na janela não fecha a modal
            view.panel = panel;

            view.panelNormal = view.panelHard = LoadArt(Padrao + "Grande/borda_grande.png");
            var miolo = Picture("Miolo", panel, Padrao + "Grande/miolo_creme.png", 844, 1215); At(miolo, 446, 626.5f);
            view.miolo = miolo.GetComponent<Image>();
            view.mioloNormal = LoadArt(Padrao + "Grande/miolo_creme.png");
            view.mioloHard = LoadArt(Padrao + "Grande/miolo_rosa.png");
            var goalsFrame = Picture("GoalsFrame", panel, Padrao + "Containers/objetivos_creme.png", 755, 292); At(goalsFrame, 442.5f, 332);
            view.goalsFrame = goalsFrame.GetComponent<Image>();
            view.goalsNormal = LoadArt(Padrao + "Containers/objetivos_creme.png");
            view.goalsHard = LoadArt(Padrao + "Containers/objetivos_rosa.png");

            // Cabeçalho da fase difícil: caveiras atrás, faixa roxa, "Difícil" pequeno e o título. Começa desligado.
            var hardHeader = New("HardHeader", panel); hardHeader.sizeDelta = new Vector2(871, 260); At(hardHeader, 447, 7);
            var skulls = Picture("Skulls", hardHeader, HardSkulls, 398, 249); Center(skulls, 0, 178);
            var hardRibbon = Picture("Ribbon", hardHeader, Pngs + "ribbon_hard.png", 871, 260); Center(hardRibbon, 0, 0);
            skulls.SetAsLastSibling(); // na frente da faixa, apoiadas na borda dourada
            view.difficultyLabel = Label("Difficulty", hardHeader, "Hard", 44, 500, 60); Center(view.difficultyLabel.rectTransform, 4, 64);
            view.titleHard = Label("Title", hardHeader, "Level 5", 80, 620, 110); Center(view.titleHard.rectTransform, 4, 12);
            view.hardHeader = hardHeader.gameObject; hardHeader.gameObject.SetActive(false);

            var ribbon = Picture("Ribbon", panel, Pngs + "ribbon.png", 863, 227); At(ribbon, 447, 6);
            view.normalHeader = ribbon.gameObject;
            view.title = Label("Title", ribbon, "Level 5", 92, 620, 130); Center(view.title.rectTransform, 6, 34);

            view.goalsLabel = Label("GoalsLabel", panel, "Objetivos", 68, 700, 100); At(view.goalsLabel.rectTransform, 447, 132);

            // Área dos ícones, dentro do retângulo dos objetivos (GoalsFrame).
            var goals = New("Goals", panel); goals.sizeDelta = new Vector2(745, 282); At(goals, 442, 331);
            view.goalsArea = goals;
            var goalIcon = Picture("GoalIcon", goals, null, 150, 150); Center(goalIcon, 0, 14);
            view.goalIcon = goalIcon.GetComponent<Image>();
            view.goalCount = Label("GoalCount", goals, "12", 58, 200, 70); Center(view.goalCount.rectTransform, 0, -58);   // o número fica colado no ícone, com a parte de cima sobre ele

            view.boostersLabel = Label("BoostersLabel", panel, "Escolha os modificadores", 66, 800, 100); At(view.boostersLabel.rectTransform, 447, 556);
            view.boostersLabel.enableAutoSizing = true; view.boostersLabel.fontSizeMax = 66; view.boostersLabel.fontSizeMin = 40;

            view.centerIdle = LoadArt(Pngs + "button_yellow.png");
            view.centerSelected = LoadArt(Pngs + "button_green.png");
            view.bombIcon = LoadArt(BombIcon);
            var names = new[] { "BoosterRocket", "BoosterBomb", "BoosterPotion" };
            var xs = new[] { 170f, 444f, 718f };
            view.slots = new PreGameModalView.Slot[3];
            for (var i = 0; i < 3; i++) view.slots[i] = BoosterButton(names[i], panel, xs[i], 768);

            var play = Picture("PlayButton", panel, PlayBorder, 398, 180); At(play, 447, 1068);
            var playCenter = Picture("Center", play, PlayCenter, 547, 214);
            playCenter.anchorMin = new Vector2(0.047f, 0.11f); playCenter.anchorMax = new Vector2(0.953f, 0.89f);
            playCenter.offsetMin = playCenter.offsetMax = Vector2.zero;
            playCenter.GetComponent<Image>().preserveAspect = false;
            view.playLabel = Label("Label", playCenter, "Jogar", 77, 330, 128); Center(view.playLabel.rectTransform, 0, 4);
            view.playLabel.enableAutoSizing = true; view.playLabel.fontSizeMax = 77; view.playLabel.fontSizeMin = 40;
            view.play = MakeButton(play, playCenter, SoftPress);

            // O X padrão das modais (o mesmo da tela de configurações), no canto de cima à direita, abaixo da ponta da faixa.
            var close = Picture("CloseButton", panel, CloseArt + "border_close.png", 122, 122); At(close, 852, 30);
            var closeCenter = Picture("Center", close, CloseArt + "center_close.png", 101, 102); Center(closeCenter, 0, 0);
            var closeIcon = Picture("Icon", closeCenter, CloseArt + "icone_close.png", 64, 61); Center(closeIcon, 0, 0);
            view.close = MakeButton(close, closeCenter);

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("Royal Aves: prefab da modal pré-jogo montado em " + PrefabPath);
        }

        /// Botão redondo de modificador: moldura dourada, miolo amarelo/verde (encolhe no toque) com o ícone, e as
        /// três bolinhas do canto (mais, quantidade, check), das quais só uma aparece por vez.
        static PreGameModalView.Slot BoosterButton(string name, RectTransform parent, float x, float y)
        {
            var slot = new PreGameModalView.Slot();
            var border = Picture(name, parent, Padrao + "Containers/borda_powerup.png", 262, 257); At(border, x, y);
            var center = Picture("Center", border, Pngs + "button_yellow.png", 231, 226); Center(center, 0, 0);
            slot.center = center.GetComponent<Image>();
            var icon = Picture("Icon", center, null, 150, 150); Center(icon, 0, 2);
            slot.icon = icon.GetComponent<Image>();

            var plus = Picture("Plus", border, PlusBadge, 80, 80); Center(plus, 84, -94);
            slot.plus = plus.gameObject;

            var count = Picture("Count", border, Pngs + "pill_red.png", 96, 96); Center(count, 82, -92);
            slot.count = count.gameObject;
            slot.countText = Label("Text", count, "10", 54, 110, 80); Center(slot.countText.rectTransform, 0, 2);
            slot.countText.enableAutoSizing = true; slot.countText.fontSizeMax = 54; slot.countText.fontSizeMin = 30;

            var check = Picture("Check", border, Pngs + "pill_green.png", 96, 96); Center(check, 82, -92);
            var mark = Picture("Mark", check, CheckIcon, 104, 104); Center(mark, 2, 4);
            slot.check = check.gameObject;

            count.gameObject.SetActive(false); check.gameObject.SetActive(false);
            slot.button = MakeButton(border, center, SoftPress);
            return slot;
        }

        // ---------------------------------------------------------------------------------------------- base

        /// Texto branco com contorno e sombra marrons, como no mock: parte do material dos botões das modais.
        static Material TextMaterial()
        {
            var made = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (made == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Material>(BaseMaterialPath);
                if (source == null) return null;
                made = new Material(source) { name = "LilitaOne PreGame" };
                AssetDatabase.CreateAsset(made, MaterialPath);
            }
            // Contorno fino e sombra curta: com o contorno grosso dos botões das modais as letras encostavam umas nas
            // outras e a borda saía falhada (passava do limite que a fonte aguenta).
            made.SetFloat("_FaceDilate", 0f);
            made.SetFloat("_OutlineWidth", 0.11f);
            made.SetColor("_OutlineColor", new Color(0.36f, 0.19f, 0.06f, 1f));
            made.SetColor("_UnderlayColor", new Color(0.27f, 0.13f, 0.03f, 1f));
            made.SetFloat("_UnderlayOffsetX", 0f);
            made.SetFloat("_UnderlayOffsetY", -0.42f);
            made.SetFloat("_UnderlayDilate", 0.1f);
            made.SetFloat("_UnderlaySoftness", 0f);
            EditorUtility.SetDirty(made);
            return made;
        }

        internal static RectTransform New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        internal static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// Posição do centro em pixels da arte da janela (x da esquerda, y de cima para baixo).
        internal static void At(RectTransform rt, float x, float y)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        /// Posição em relação ao centro do pai (y para cima).
        internal static void Center(RectTransform rt, float dx, float dy)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(dx, dy);
        }

        internal static RectTransform Picture(string name, Transform parent, string path, float w, float h)
        {
            var rt = New(name, parent);
            rt.sizeDelta = new Vector2(w, h);
            var image = rt.gameObject.AddComponent<Image>();
            if (path != null) image.sprite = LoadArt(path);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return rt;
        }

        internal static TextMeshProUGUI Label(string name, Transform parent, string value, float size, float w, float h)
        {
            var rt = New(name, parent);
            rt.sizeDelta = new Vector2(w, h);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            if (textMaterial != null) text.fontSharedMaterial = textMaterial;
            text.text = value; text.fontSize = size; text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        /// Botão sem transição de cor, só para receber o toque.
        internal static Button Plain(RectTransform rt)
        {
            var image = rt.GetComponent<Image>();
            if (image != null) image.raycastTarget = true;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            if (image != null) button.targetGraphic = image;
            return button;
        }

        /// Botão na moldura, com o efeito de toque encolhendo só o miolo.
        // Quanto o miolo encolhe no toque: bem pouco, só o bastante para parecer um clique (o padrão das outras telas é 0,85).
        internal const float SoftPress = 0.94f;

        internal static Button MakeButton(RectTransform frame, RectTransform center, float pressedScale = 0f)
        {
            var button = Plain(frame);
            var pop = frame.gameObject.AddComponent<ButtonPopPress>();
            var so = new SerializedObject(pop);
            so.FindProperty("target").objectReferenceValue = center;
            if (pressedScale > 0f) so.FindProperty("pressedScale").floatValue = pressedScale;
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        internal static Sprite LoadArt(string path)
        {
            // A arte inteira: se o importador fatiou a imagem (modo Multiple), vale o maior pedaço, não o primeiro.
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
            if (sprite != null) return sprite;
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            }
            if (sprite == null) Debug.LogWarning("Royal Aves: não achei o sprite " + path);
            return sprite;
        }
    }
}
