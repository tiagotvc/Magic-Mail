// Monta as peças do Coin Bank com a arte de Screens/CoinBank e cria a configuração (Resources/CoinBank):
//   Resources/UI/CoinBankScreen.prefab -> a modal (baú no pedestal, balão com as moedas, texto e botão de compra);
//   Resources/UI/CoinBankIcon.prefab   -> o ícone de evento da tela inicial (círculo, baú, pilhas de moedas e faixa);
//   Resources/UI/CoinBankMini.prefab   -> o baú pequeno que aparece em cima da modal de vitória.
// Roda sozinho quando falta um prefab ou a versão mudou (suba Version ao mudar a montagem).
// Coordenadas da modal: as do mock (1080 de largura, centro do objeto, y de cima para baixo dentro da janela).
using System.IO;
using System.Linq;
using RoyalAves.Effects;
using RoyalAves.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.EditorTools
{
    [InitializeOnLoad]
    public static class CoinBankBuilder
    {
        const string Art = "Assets/Royal Postman Art/Screens/CoinBank/";
        const string ConfigArt = "Assets/Royal Postman Art/Screens/Configurations/Pngs/";
        const string UiFolder = "Assets/Royal Postman Art/Resources/UI/";
        const string ScreenPath = UiFolder + "CoinBankScreen.prefab";
        const string IconPath = UiFolder + "CoinBankIcon.prefab";
        const string MiniPath = UiFolder + "CoinBankMini.prefab";
        const string SettingsPath = "Assets/Royal Postman Art/Resources/CoinBank/CoinBankSettings.asset";
        const string FontPath = "Assets/RoyalAves/Fonts/LilitaOne SDF.asset";
        const string AdditivePath = "Assets/Royal Postman Art/VFX/Materials/ImpactAdditive.mat";
        const string RibbonPath = "Assets/Royal Postman Art/Screens/PreGame/Pngs/ribbon.png";
        const string ButtonBorder = "Assets/Royal Postman Art/Screens/Modal/button_border.png";
        const string ButtonCenter = "Assets/Royal Postman Art/Screens/Modal/button_center.png";
        const string CoinIconPath = ConfigArt + "Icons/coin icon.png";
        const float K = 1536f / 1080f;
        const float WindowW = 1000f, WindowH = 1460f;
        const int Version = 2;

        static TMP_FontAsset font;
        static Material additive;

        static CoinBankBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureSettings();
                if (IsOld(ScreenPath) || IsOld(IconPath) || IsOld(MiniPath)) Build(false);
            };
        }

        static bool IsOld(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var mark = prefab != null ? prefab.GetComponent<CoinBankPiece>() : null;
            return mark == null || mark.BuilderVersion < Version;
        }

        // ---------------------------------------------------------------------------------------------- menus

        [MenuItem("Royal Magic/Coin Bank/Montar prefabs")]
        static void BuildFromMenu() => Build(true);

        [MenuItem("Royal Magic/Coin Bank/Selecionar configuração")]
        static void SelectSettings()
        {
            Selection.activeObject = EnsureSettings();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem("Royal Magic/Coin Bank/Abrir (Play)")]
        static void OpenInPlay() { if (Application.isPlaying) CoinBankScreen.Open(); else Debug.Log("Royal Aves: entre no Play para abrir a modal."); }

        [MenuItem("Royal Magic/Coin Bank/Teste: encher o cofre")]
        static void Fill() { CoinBankState.DebugSet(CoinBankState.Capacity); Debug.Log("Royal Aves: Coin Bank cheio (" + CoinBankState.Balance + ")."); }

        [MenuItem("Royal Magic/Coin Bank/Teste: +1 vitória")]
        static void AddWin() { CoinBankState.AddWin(); Debug.Log("Royal Aves: Coin Bank = " + CoinBankState.Balance); }

        [MenuItem("Royal Magic/Coin Bank/Teste: zerar")]
        static void ResetBank() { CoinBankState.DebugReset(); Debug.Log("Royal Aves: Coin Bank zerado (volta às moedas iniciais e a modal abre de novo hoje)."); }

        static CoinBankSettings EnsureSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CoinBankSettings>(SettingsPath);
            if (settings != null) return settings;
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            AssetDatabase.Refresh();
            settings = ScriptableObject.CreateInstance<CoinBankSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Royal Aves: configuração do Coin Bank criada em " + SettingsPath);
            return settings;
        }

        // ---------------------------------------------------------------------------------------------- montagem

        static void Build(bool verbose)
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            additive = AssetDatabase.LoadAssetAtPath<Material>(AdditivePath);
            Directory.CreateDirectory(UiFolder);
            BuildScreen();
            BuildIcon();
            BuildMini();
            AssetDatabase.Refresh();
            Debug.Log("Royal Aves: prefabs do Coin Bank montados em " + UiFolder);
            if (verbose) Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(ScreenPath);
        }

        static void Save(GameObject root, string path)
        {
            var mark = root.GetComponent<CoinBankPiece>();
            var so = new SerializedObject(mark);
            so.FindProperty("builderVersion").intValue = Version;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(path != ScreenPath);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // ---- modal

        static void BuildScreen()
        {
            var root = new GameObject(CoinBankScreen.ObjectName, typeof(RectTransform)) { layer = 5 };
            var rootRt = (RectTransform)root.transform;
            Stretch(rootRt);
            root.AddComponent<CanvasGroup>();
            root.AddComponent<CoinBankPiece>();
            root.AddComponent<CoinBankScreen>();

            var dim = New("Dim", rootRt); Stretch(dim);
            var dimImage = dim.gameObject.AddComponent<Image>(); dimImage.color = new Color(0.03f, 0.03f, 0.12f, 0.72f);

            var window = New("Window", rootRt);
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.anchoredPosition = Vector2.zero;
            window.sizeDelta = new Vector2(WindowW * K, WindowH * K);

            var panel = Picture("Panel", window, Art + "modal_panel.png", 860, 1227, 540, 760);
            panel.GetComponent<Image>().preserveAspect = false;
            panel.GetComponent<Image>().raycastTarget = true;
            AddShadow(panel, 0.4f, 0, -14);

            // brilho atrás do baú (dentro da parte azul de cima)
            var glowRt = New("Glow", window); glowRt.sizeDelta = new Vector2(820f * K, 820f * K); Top(glowRt, 540, 540);
            var glow = BoosterIntroBuilder.AddGlow(glowRt, additive, false);
            glow.glowColor = new Color(1f, 0.82f, 0.4f, 1f); glow.rayColor = new Color(1f, 0.9f, 0.6f, 1f); glow.sparkleColor = new Color(1f, 0.95f, 0.75f, 1f);
            glow.glowAlpha = 0.6f; glow.rayAlpha = 0.18f; glow.rayCount = 18; glow.sparkleCount = 14;

            var pedestal = Picture("Pedestal", window, Art + "pedestal.png", 700, 293, 540, 749);
            AddShadow(pedestal, 0.35f, 0, -10);
            Picture("CoinsBack", window, Art + "coins_back_left.png", 130, 158, 385, 640);
            Picture("Chest", window, Art + "chest.png", 360, 304, 540, 562);
            Picture("CoinsRight", window, Art + "coins_right.png", 220, 209, 765, 680);
            Picture("CoinsFront", window, Art + "coins_front.png", 230, 153, 465, 712);   // encostadas no pé do baú
            var lone = Picture("CoinLone", window, Art + "coin.png", 80, 73, 385, 722);
            lone.localRotation = Quaternion.Euler(0f, 0f, 18f);

            // balão com as moedas do cofre e o símbolo da moeda
            var balloon = Picture("Balloon", window, Art + "balloon.png", 330, 322, 540, 330);
            AddShadow(balloon, 0.3f, 0, -6);
            ValueRow(balloon, 0, 5, 54, 64, new Color32(110, 62, 20, 255));

            BuildRibbon(window);
            CloseButton(window, 929.6f, 175.4f);

            var message = Label("Message", window, 540, 1000, 790, 230, 44);
            var text = message.GetComponent<TMP_Text>();
            text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = true; text.fontSizeMax = 44f * K; text.fontSizeMin = 30f * K;
            text.lineSpacing = -6f;

            BuyButton(window, 540, 1205, 366, 166);

            // moedas voando na compra (o script cria as cópias aqui dentro, por cima de tudo)
            Container("Flyers", rootRt);
            Save(root, ScreenPath);
        }

        static void BuildRibbon(RectTransform window)
        {
            var ribbon = Picture("Ribbon", window, RibbonPath, 900, 237, 540, 160);
            AddShadow(ribbon, 0.3f, 0, -8);
            var title = Label("Title", ribbon, 0, 0, 600, 96, 62, true);
            title.anchoredPosition = new Vector2(0f, 28f * K);
            var text = title.GetComponent<TMP_Text>();
            text.text = "Coin Bank";
            text.enableAutoSizing = true; text.fontSizeMax = 62f * K; text.fontSizeMin = 36f * K;
        }

        static void BuyButton(RectTransform parent, float x, float y, float w, float h)
        {
            var border = Picture("Buy", parent, ButtonBorder, w, h, x, y);
            border.GetComponent<Image>().preserveAspect = false;
            var center = Picture("Center", border, ButtonCenter, 547, 214);
            center.anchorMin = new Vector2(0.047f, 0.11f); center.anchorMax = new Vector2(0.953f, 0.89f);
            center.offsetMin = center.offsetMax = Vector2.zero;
            center.GetComponent<Image>().preserveAspect = false;
            var label = Label("Label", center, 0, 3, w * 0.85f, h * 0.6f, 50, true);
            var text = label.GetComponent<TMP_Text>();
            text.text = "R$ 29,90";
            text.enableAutoSizing = true; text.fontSizeMax = 50f * K; text.fontSizeMin = 26f * K;
            border.gameObject.AddComponent<CanvasGroup>();
            MakeButton(border, center);
        }

        // ---- ícone da tela inicial (tamanho de referência 250 de largura; o script escala pelo homeIconSize)

        static void BuildIcon()
        {
            var root = new GameObject("CoinBankIcon", typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(250f, 300f);
            root.AddComponent<CoinBankPiece>();
            root.AddComponent<CoinBankIcon>();
            var hit = root.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);
            var button = root.AddComponent<Button>(); button.transition = Selectable.Transition.None; button.targetGraphic = hit;

            var body = Raw("Body", rt, 250, 300, 0, 0);   // o que pula no toque
            Raw("Border", body, Art + "icon_border.png", 250, 244, 0, 20);
            Raw("Background", body, Art + "icon_background.png", 202, 194, 0, 20);
            var glowRt = Raw("Glow", body, 230, 230, 0, 32);
            var glow = BoosterIntroBuilder.AddGlow(glowRt, additive, false);
            glow.glowColor = new Color(1f, 0.8f, 0.35f, 1f); glow.rayColor = new Color(1f, 0.88f, 0.55f, 1f);
            glow.glowAlpha = 0.7f; glow.rayAlpha = 0.25f; glow.rayCount = 10; glow.sparkleCount = 6;
            Piles(body, 1f, 0f);
            var ribbon = Raw("Ribbon", body, Art + "icon_ribbon.png", 262, 114, 0, -78);
            var value = Label("Text", ribbon, 0, 0, 170, 52, 36 / K, true);
            value.anchoredPosition = new Vector2(0f, -16f);   // a parte rosa da faixa fica abaixo do meio da figura
            value.sizeDelta = new Vector2(170f, 52f);
            var tmp = value.GetComponent<TMP_Text>();
            tmp.text = "4.000";
            tmp.fontSize = 36f;
            tmp.enableAutoSizing = true; tmp.fontSizeMax = 36f; tmp.fontSizeMin = 20f;
            tmp.alignment = TextAlignmentOptions.CenterGeoAligned;
            Container("Drops", body);
            var so = new SerializedObject(root.GetComponent<CoinBankIcon>());
            so.FindProperty("coin").objectReferenceValue = Load(Art + "coin.png");
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(root, IconPath);
        }

        // ---- baú pequeno da modal de vitória (tamanho de referência 230)

        static void BuildMini()
        {
            var root = new GameObject("CoinBankMini", typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(230f, 230f);
            root.AddComponent<CoinBankPiece>();
            var body = Raw("Body", rt, 230, 230, 0, -10);
            var glowRt = Raw("Glow", body, 300, 300, 0, 10);
            var glow = BoosterIntroBuilder.AddGlow(glowRt, additive, false);
            glow.glowColor = new Color(1f, 0.8f, 0.35f, 1f); glow.rayColor = new Color(1f, 0.88f, 0.55f, 1f);
            glow.glowAlpha = 0.75f; glow.rayAlpha = 0.3f; glow.rayCount = 12; glow.sparkleCount = 8;
            Piles(body, 1.15f, -20f);
            // a parte creme é só ~72% da largura da arte: o balão precisa ser largo para "3,200 (moeda)" caber sem cortar
            var balloon = Raw("Balloon", rt, Art + "balloon.png", 270, 263, 0, 126);
            ValueRow(balloon, 0, 4, 34, 36, new Color32(110, 62, 20, 255), false);
            Save(root, MiniPath);
        }

        /// Baú com as três pilhas de moedas (atrás à esquerda, à direita e na frente), na proporção do mock do ícone.
        static void Piles(RectTransform parent, float s, float dy)
        {
            Raw("CoinsBack", parent, Art + "coins_back_left.png", 50 * s, 61 * s, -70 * s, 8 * s + dy);
            Raw("Chest", parent, Art + "icon_chest.png", 153 * s, 145 * s, 0, 36 * s + dy);
            Raw("CoinsRight", parent, Art + "coins_right.png", 62 * s, 59 * s, 66 * s, -21 * s + dy);
            Raw("CoinsFront", parent, Art + "coins_front.png", 90 * s, 60 * s, -25 * s, -43 * s + dy);
        }

        /// "4.000 (moeda)" centrado: o texto cresce e a moeda vai junto (HorizontalLayoutGroup).
        static void ValueRow(RectTransform parent, float x, float y, float size, float coin, Color32 color, bool mock = true)
        {
            var row = New("Value", parent);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
            var k = mock ? K : 1f;
            row.anchoredPosition = new Vector2(x * k, y * k);
            row.sizeDelta = new Vector2(10f, coin * k);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 8f * k;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fitter = row.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var label = New("Text", row);
            var text = label.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size * k;
            text.color = color;
            text.alignment = TextAlignmentOptions.CenterGeoAligned;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = "4.000";

            var icon = New("Coin", row);
            var image = icon.gameObject.AddComponent<Image>();
            image.sprite = Load(CoinIconPath); image.preserveAspect = true; image.raycastTarget = false;
            var element = icon.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = coin * k; element.preferredHeight = coin * k;
        }

        // ---------------------------------------------------------------------------------------------- peças

        static void CloseButton(RectTransform parent, float x, float y)
        {
            const string p = "Buttons/Close/";
            var border = Picture("Close", parent, ConfigArt + p + "border_close.png", 117.4f, 117.4f, x, y);
            var center = Picture("Center", border, ConfigArt + p + "center_close.png", 97.2f, 98.1f); Mid(center, 0, 0);
            Picture("Icon", center, ConfigArt + p + "icone_close.png", 61.6f, 58.7f);
            AddShadow(border, 0.35f, 0, -6);
            MakeButton(border, center);
        }

        static void AddShadow(RectTransform rt, float alpha, float dx, float dy)
        {
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.03f, 0.15f, alpha);
            shadow.effectDistance = new Vector2(dx, dy);
        }

        static RectTransform New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        static RectTransform Container(string name, Transform parent) { var rt = New(name, parent); Stretch(rt); return rt; }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// Coordenada do mock (centro, y de cima para baixo, x com 540 no meio) -> posição dentro da janela.
        static void Top(RectTransform rt, float x, float y)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2((x - 540f) * K, -y * K);
        }

        static void Mid(RectTransform rt, float dx, float dy)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(dx * K, dy * K);
        }

        static RectTransform Picture(string name, Transform parent, string path, float w, float h, float x = float.NaN, float y = float.NaN)
        {
            var rt = New(name, parent);
            rt.sizeDelta = new Vector2(w * K, h * K);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = Load(path);
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (!float.IsNaN(x)) Top(rt, x, y); else Mid(rt, 0, 0);
            return rt;
        }

        /// Peça sem escala do mock (ícone e baú pequeno): tamanho e posição em unidades do próprio prefab, a partir do centro.
        static RectTransform Raw(string name, Transform parent, string path, float w, float h, float x, float y)
        {
            var rt = Raw(name, parent, w, h, x, y);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = Load(path);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return rt;
        }

        static RectTransform Raw(string name, Transform parent, float w, float h, float x, float y)
        {
            var rt = New(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        static RectTransform Label(string name, Transform parent, float x, float y, float w, float h, float size, bool relativeToCenter = false)
        {
            var rt = New(name, parent);
            rt.sizeDelta = new Vector2(w * K, h * K);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size * K;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.text = name;
            if (relativeToCenter) Mid(rt, x, y); else Top(rt, x, y);
            return rt;
        }

        static void MakeButton(RectTransform frame, RectTransform center)
        {
            var image = frame.GetComponent<Image>();
            image.raycastTarget = true;
            var button = frame.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            var pop = frame.gameObject.AddComponent<ButtonPopPress>();
            var so = new SerializedObject(pop);
            so.FindProperty("target").objectReferenceValue = center;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Sprite Load(string path)
        {
            // As artes do Coin Bank são uma figura só: ficam sempre Single, com a imagem inteira. As de outras telas
            // não são mexidas (mudar o modo trocaria o sprite que os prefabs delas usam).
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var ours = path.StartsWith(Art);
            var single = importer == null || !ours || (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single);
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sprite != null && single) return sprite;
            if (importer != null)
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
