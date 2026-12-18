// Monta a modal "Recompensa diária" (Resources/UI/DailyRewardScreen.prefab) com a arte de Screens/DailyReward e
// cria a configuração Resources/DailyReward/DailyRewardSettings.asset. Roda sozinho quando o prefab falta ou está
// numa versão antiga (suba Version ao mudar a montagem). A lógica da tela fica em DailyRewardScreen.
// Coordenadas: as do mock (1080 de largura, centro do objeto, y de cima para baixo dentro da janela).
using System.IO;
using System.Linq;
using RoyalAves.Effects;
using RoyalAves.Meta;
using SweetSugar.Scripts.GUI.Boost;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.EditorTools
{
    [InitializeOnLoad]
    public static class DailyRewardBuilder
    {
        const string Art = "Assets/Royal Postman Art/Screens/DailyReward/";
        const string ConfigArt = "Assets/Royal Postman Art/Screens/Configurations/Pngs/";
        const string PrefabPath = "Assets/Royal Postman Art/Resources/UI/DailyRewardScreen.prefab";
        const string SettingsPath = "Assets/Royal Postman Art/Resources/DailyReward/DailyRewardSettings.asset";
        const string FontPath = "Assets/RoyalAves/Fonts/LilitaOne SDF.asset";
        const string AdditivePath = "Assets/Royal Postman Art/VFX/Materials/ImpactAdditive.mat";
        const string CheckPath = "Assets/Royal Postman Art/Screens/Avatar/Pngs/Modal Avatar/Aba Avatar/check_icon.png";
        const string ClockPath = "Assets/Royal Postman Art/Screens/Shop/Pngs/clock.png";
        const float K = 1536f / 1080f;
        const float WindowW = 1000f, WindowH = 1680f;
        const string RibbonPath = "Assets/Royal Postman Art/Screens/PreGame/Pngs/ribbon.png";
        const string ButtonBorder = "Assets/Royal Postman Art/Screens/Modal/button_border.png";
        const string ButtonCenter = "Assets/Royal Postman Art/Screens/Modal/button_center.png";
        const string ButtonCenterBlue = "Assets/Royal Postman Art/Screens/Modal/btn_blue.png";
        const string VideoIcon = "Assets/Royal Postman Art/Screens/Modal/Ícone de Filme Dourado com Play.png";
        const int Version = 8;

        static TMP_FontAsset font;
        static Material additive;

        static DailyRewardBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureSettings();
                if (!File.Exists(PrefabPath) || PrefabIsOld()) Build(false);
            };
        }

        static bool PrefabIsOld()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var screen = prefab != null ? prefab.GetComponent<DailyRewardScreen>() : null;
            return screen == null || screen.BuilderVersion < Version;
        }

        // ---------------------------------------------------------------------------------------------- menus

        [MenuItem("Royal Magic/Recompensa diária/Montar prefab")]
        static void BuildFromMenu() => Build(true);

        [MenuItem("Royal Magic/Recompensa diária/Selecionar configuração")]
        static void SelectSettings()
        {
            Selection.activeObject = EnsureSettings();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem("Royal Magic/Recompensa diária/Abrir (Play)")]
        static void OpenInPlay() { if (Application.isPlaying) DailyRewardScreen.Open(); else Debug.Log("Royal Aves: entre no Play para abrir a modal."); }

        [MenuItem("Royal Magic/Recompensa diária/Teste: avançar 1 dia")]
        static void AdvanceDay() { DailyRewardState.DebugAdvanceDay(); Debug.Log("Royal Aves: recompensa diária, relógio de teste +1 dia (" + DailyRewardState.Today.ToString("ddd dd/MM") + ")."); }

        [MenuItem("Royal Magic/Recompensa diária/Teste: +5 logins no mês")]
        static void AddLogins() { DailyRewardState.DebugAddLogins(5); Debug.Log("Royal Aves: logins no mês = " + DailyRewardState.LoginsThisMonth); }

        [MenuItem("Royal Magic/Recompensa diária/Teste: zerar progresso")]
        static void ResetProgress() { DailyRewardState.DebugReset(); Debug.Log("Royal Aves: recompensa diária zerada."); }

        static DailyRewardSettings EnsureSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DailyRewardSettings>(SettingsPath);
            if (settings != null) return settings;
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            AssetDatabase.Refresh();
            settings = ScriptableObject.CreateInstance<DailyRewardSettings>();
            settings.FillDefaults();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Royal Aves: configuração da recompensa diária criada em " + SettingsPath);
            return settings;
        }

        // ---------------------------------------------------------------------------------------------- montagem

        static void Build(bool verbose)
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            additive = AssetDatabase.LoadAssetAtPath<Material>(AdditivePath);

            var root = new GameObject(DailyRewardScreen.ObjectName, typeof(RectTransform));
            root.layer = 5;
            var rootRt = (RectTransform)root.transform;
            Stretch(rootRt);
            root.AddComponent<CanvasGroup>();
            var screen = root.AddComponent<DailyRewardScreen>();

            // fundo escurecido (segura os toques)
            var dim = New("Dim", rootRt); Stretch(dim);
            var dimImage = dim.gameObject.AddComponent<Image>(); dimImage.color = new Color(0.05f, 0.02f, 0.1f, 0.72f);

            var window = New("Window", rootRt);
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.anchoredPosition = Vector2.zero;
            window.sizeDelta = new Vector2(WindowW * K, WindowH * K);

            // brilho mágico atrás da modal
            var backGlow = New("BackGlow", window); backGlow.sizeDelta = new Vector2(1500f * K, 1500f * K); Top(backGlow, 540, 890);
            var glow = BoosterIntroBuilder.AddGlow(backGlow, additive, false);
            glow.glowColor = new Color(0.72f, 0.45f, 1f, 1f); glow.rayColor = new Color(0.85f, 0.7f, 1f, 1f); glow.sparkleColor = new Color(1f, 0.92f, 0.75f, 1f);
            glow.glowAlpha = 0.55f; glow.innerGlowAlpha = 0f; glow.rayAlpha = 0.16f; glow.rayCount = 28; glow.sparkleCount = 26;

            var panel = Picture("Panel", window, Art + "modal_panel.png", 940, 1290, 540, 892);
            panel.GetComponent<Image>().preserveAspect = false;
            panel.GetComponent<Image>().raycastTarget = true;
            AddShadow(panel, 0.4f, 0, -14);

            BuildRibbon(window);
            CloseButton(window, 965.8f, 278.5f);

            // relógio até o fim do dia
            var timer = Picture("Timer", window, Art + "badge_time.png", 270, 46, 540, 322);
            timer.GetComponent<Image>().preserveAspect = false;
            var clock = Picture("Clock", timer, ClockPath, 62, 62); Mid(clock, -128, 3);
            AddShadow(clock, 0.35f, 2, -4);
            Label("Text", timer, 14, 0, 220, 44, 32, true);

            BuildProgress(window);
            BuildDays(window);
            // "Resgatar" (verde) e "x2" com vídeo (azul) lado a lado; sem o x2 (já resgatado) o verde vai para o meio
            ClaimButton("Claim", window, ButtonCenter, 382, 1402, 280, 127);
            var dbl = ClaimButton("Double", window, ButtonCenterBlue, 698, 1402, 280, 127);
            var dblLabel = (RectTransform)dbl.Find("Center/Label");
            dblLabel.anchoredPosition = new Vector2(30f * K, 3f * K); dblLabel.sizeDelta = new Vector2(150f * K, 76f * K);
            dblLabel.GetComponent<TMP_Text>().text = "x2";
            var video = Picture("Video", dbl.Find("Center"), VideoIcon, 118, 79); Mid(video, -62, 2);
            BuildPopup(rootRt);

            var so = new SerializedObject(screen);
            so.FindProperty("smallContainer").objectReferenceValue = Load(Art + "container_small.png");
            so.FindProperty("smallToday").objectReferenceValue = Load(Art + "container_small_today.png");
            so.FindProperty("bigContainer").objectReferenceValue = Load(Art + "container_big.png");
            so.FindProperty("bigToday").objectReferenceValue = Load(Art + "container_big_today.png");
            so.FindProperty("coinIcon").objectReferenceValue = Load(ConfigArt + "Icons/coin icon.png");
            var rarities = new[] { "bronze", "silver", "gold" };
            var closed = so.FindProperty("chestClosed"); closed.arraySize = 3;
            var open = so.FindProperty("chestOpen"); open.arraySize = 3;
            for (var i = 0; i < 3; i++)
            {
                closed.GetArrayElementAtIndex(i).objectReferenceValue = Load(Art + "chest_" + rarities[i] + "_closed.png");
                open.GetArrayElementAtIndex(i).objectReferenceValue = Load(Art + "chest_" + rarities[i] + "_open.png");
            }
            FillIcons(so.FindProperty("icons"));
            so.FindProperty("builderVersion").intValue = Version;
            so.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(false);
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Debug.Log("Royal Aves: prefab da recompensa diária montado em " + PrefabPath);
            if (verbose) Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        static void BuildRibbon(RectTransform window)
        {
            // faixa reta (a mesma da pré-fase): o texto fica no meio da parte de cima, sem arco
            var ribbon = Picture("Ribbon", window, RibbonPath, 960, 253, 540, 255);
            AddShadow(ribbon, 0.3f, 0, -8);
            var title = Label("Title", ribbon, 0, 0, 640, 100, 64, true);
            title.anchoredPosition = new Vector2(0f, 30f * K);
            var text = title.GetComponent<TMP_Text>();
            text.enableAutoSizing = true; text.fontSizeMax = 64f * K; text.fontSizeMin = 36f * K;
        }

        static void BuildProgress(RectTransform window)
        {
            var progress = Container("Progress", window);

            var calendar = Picture("Calendar", progress, Art + "calendar.png", 118, 118, 160, 460);
            AddShadow(calendar, 0.35f, 3, -6);
            Label("Month", calendar, 0, 33, 96, 26, 21, true);
            var day = Label("Day", calendar, 0, -16, 90, 62, 50, true);
            day.GetComponent<TMP_Text>().text = "16";

            var bar = Picture("Bar", progress, Art + "progress_border.png", 760, 54, 540, 468);
            calendar.SetSiblingIndex(bar.GetSiblingIndex());   // o calendário fica por cima do começo da barra
            bar.GetComponent<Image>().preserveAspect = false;
            var fill = Picture("Fill", bar, Art + "progress_fill.png", 742, 40); Mid(fill, 0, 1);
            var fillImage = fill.GetComponent<Image>();
            fillImage.preserveAspect = false;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 0.4f;
            // logins do mês dentro da barra ("1/31")
            var logins = Label("Logins", bar, 0, 2, 130, 44, 30, true);   // no meio da barra
            logins.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            // baús em cima da barra, centrados nela (o script espalha uma cópia por meta)
            var chests = Container("Chests", progress);
            var chest = New("Chest", chests); chest.sizeDelta = new Vector2(96f * K, 96f * K); Top(chest, 540, 462);   // sobre a barra (barra em y 468)
            var hit = chest.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);
            var button = chest.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None; button.targetGraphic = hit;
            var chestGlow = New("Glow", chest); chestGlow.sizeDelta = new Vector2(200f * K, 200f * K); Mid(chestGlow, 0, 0);
            BoosterIntroBuilder.AddGlow(chestGlow, additive, false);
            var image = Picture("Image", chest, Art + "chest_bronze_closed.png", 100, 115); Mid(image, 0, 15);   // o quadro tem espaço da tampa aberta em cima: sobe para o corpo ficar na barra
            var check = Picture("Check", chest, CheckPath, 40, 40); Mid(check, 0, -52);   // embaixo da barra
            Label("Label", chest, 0, -52, 80, 32, 26, true);
        }

        static void BuildDays(RectTransform window)
        {
            var days = Container("Days", window);
            float[] xs = { 260, 540, 820 };
            for (var i = 0; i < 6; i++)
                Card(days, "Day" + (i + 1), false, xs[i % 3], i < 3 ? 677 : 935);
            Card(days, "Day7", true, 540, 1188);
        }

        static void Card(RectTransform parent, string name, bool big, float x, float y)
        {
            float w = big ? 790 : 240, h = big ? 238 : 245;
            var card = Picture(name, parent, Art + (big ? "container_big.png" : "container_small.png"), w, h, x, y);
            card.GetComponent<Image>().preserveAspect = false;
            card.gameObject.AddComponent<CanvasGroup>();
            var header = Label("Header", card, 0, h * 0.35f, w - 20, h * 0.26f, big ? 46 : 42, true);
            header.GetComponent<TMP_Text>().text = "Dia 1";

            var rewards = New("Rewards", card);
            rewards.anchorMin = rewards.anchorMax = new Vector2(0.5f, 0.5f);
            rewards.sizeDelta = new Vector2(w * K, h * 0.68f * K);
            rewards.anchoredPosition = new Vector2(0f, -h * 0.15f * K);

            var icon = big ? 150f : 130f;
            var reward = New("Reward", rewards); reward.sizeDelta = new Vector2(icon * K, icon * K); Mid(reward, 0, 0);
            var glow = New("Glow", reward); glow.sizeDelta = new Vector2(icon * 1.9f * K, icon * 1.9f * K); Mid(glow, 0, -4);
            BoosterIntroBuilder.AddGlow(glow, additive, false);
            var iconRt = New("Icon", reward); iconRt.sizeDelta = new Vector2(icon * K, icon * K); Mid(iconRt, 0, -4);
            var img = iconRt.gameObject.AddComponent<Image>(); img.preserveAspect = true; img.raycastTarget = false;
            // faixa dentro do card, no pé dele, por cima da parte de baixo do prêmio
            var tag = Picture("Tag", reward, Art + "reward_tag.png", 118, 54); Mid(tag, 0, -0.35f * h + 35f);
            tag.GetComponent<Image>().preserveAspect = false;
            AddShadow(tag, 0.3f, 0, -4);
            var tagText = Label("Text", tag, 0, -2, 100, 40, 32, true);   // a faixa (sem as pontas) fica um pouco abaixo do centro do quadro
            var tagTmp = tagText.GetComponent<TMP_Text>();
            tagTmp.text = "15m";
            tagTmp.alignment = TextAlignmentOptions.CenterGeoAligned;   // centro pelo desenho das letras, não pela caixa da fonte

            // resgatado: escurece e carimba o ✓
            var claimed = New("Claimed", card); Stretch(claimed);
            var shade = claimed.gameObject.AddComponent<Image>();
            shade.sprite = Load(Art + (big ? "container_big.png" : "container_small.png"));
            shade.type = Image.Type.Simple; shade.color = new Color(0.12f, 0.04f, 0.14f, 0.45f); shade.raycastTarget = false;
            var check = Picture("Check", claimed, CheckPath, big ? 120 : 100, big ? 120 : 100); Mid(check, 0, -h * 0.1f);
            AddShadow(check, 0.4f, 3, -6);
            claimed.gameObject.SetActive(false);
        }

        static void BuildPopup(RectTransform root)
        {
            var popup = Container("ChestPopup", root);
            popup.gameObject.AddComponent<CanvasGroup>();
            var dim = New("Dim", popup); Stretch(dim);
            var dimImage = dim.gameObject.AddComponent<Image>(); dimImage.color = new Color(0.04f, 0.01f, 0.08f, 0.85f);
            var button = dim.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None; button.targetGraphic = dimImage;

            var glow = New("Glow", popup); glow.sizeDelta = new Vector2(1000f * K, 1000f * K); Mid(glow, 0, 140);
            BoosterIntroBuilder.AddGlow(glow, additive, false);
            var chest = Picture("Chest", popup, Art + "chest_gold_closed.png", 400, 503); Mid(chest, 0, 140);
            var title = Label("Title", popup, 0, 560, 900, 110, 84, true);
            var items = New("Items", popup); items.sizeDelta = new Vector2(900f * K, 260f * K); Mid(items, 0, -300);
            var item = New("Item", items); item.sizeDelta = new Vector2(200f * K, 240f * K); Mid(item, 0, 0);
            var icon = New("Icon", item); icon.sizeDelta = new Vector2(150f * K, 150f * K); Mid(icon, 0, 30);
            var img = icon.gameObject.AddComponent<Image>(); img.preserveAspect = true; img.raycastTarget = false;
            Label("Text", item, 0, -80, 200, 60, 50, true);
            Label("Hint", popup, 0, -560, 800, 70, 46, true);
            popup.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------------------------------------- ícones

        static void FillIcons(SerializedProperty list)
        {
            list.arraySize = 0;
            void Add(BoostType type, Sprite sprite)
            {
                if (sprite == null) return;
                var index = list.arraySize;
                list.arraySize++;
                var entry = list.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("type").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(BoostType)), type);
                entry.FindPropertyRelative("icon").objectReferenceValue = sprite;
            }
            // dinamite: o mesmo ícone da modal de pré-fase
            var pregame = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Royal Postman Art/Resources/UI/PreGameModal.prefab");
            var view = pregame != null ? pregame.GetComponentInChildren<PreGameModalView>(true) : null;
            if (view != null) Add(BoostType.Packages, view.bombIcon);
            // Machado Rompedor e Martelo Trovão: os da loja/apresentação de booster (os da abertura de baú são outros)
            Add(BoostType.Arrow, Load("Assets/Royal Postman Art/Screens/Shop/Pngs/power_axe.png"));
            Add(BoostType.Hammer, Load("Assets/Royal Postman Art/Screens/Shop/Pngs/power_hammer.png"));
            // ferradura e cajado: os da abertura de baú
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab ChestOpen"))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var chest = prefab != null ? prefab.GetComponentInChildren<ChestOpenScreen>(true) : null;
                if (chest == null) continue;
                foreach (var e in chest.icons)
                    if (e != null && e.icon != null && (e.type == BoostType.Cap || e.type == BoostType.Cannon))
                        Add(e.type, e.icon);
                break;
            }
        }

        // ---------------------------------------------------------------------------------------------- peças

        static void CloseButton(RectTransform parent, float x, float y)
        {
            const string p = "Buttons/Close/";
            var border = Picture("Close", parent, ConfigArt + p + "border_close.png", 128.3f, 128.3f, x, y);
            var center = Picture("Center", border, ConfigArt + p + "center_close.png", 106.2f, 107.2f); Mid(center, 0, 0);
            Picture("Icon", center, ConfigArt + p + "icone_close.png", 67.3f, 64.1f);
            AddShadow(border, 0.35f, 0, -6);
            MakeButton(border, center);
        }

        /// Botão "Resgatar": o mesmo da modal de pré-fase (moldura dourada, miolo verde que encolhe no clique), sem sombra.
        static RectTransform ClaimButton(string name, RectTransform parent, string centerPath, float x, float y, float w, float h)
        {
            var border = Picture(name, parent, ButtonBorder, w, h, x, y);
            border.GetComponent<Image>().preserveAspect = false;
            var center = Picture("Center", border, centerPath, 547, 214);
            center.anchorMin = new Vector2(0.047f, 0.11f); center.anchorMax = new Vector2(0.953f, 0.89f);
            center.offsetMin = center.offsetMax = Vector2.zero;
            center.GetComponent<Image>().preserveAspect = false;
            var label = Label("Label", center, 0, 3, w * 0.82f, h * 0.6f, 58, true);
            var text = label.GetComponent<TMP_Text>();
            text.enableAutoSizing = true; text.fontSizeMax = 42f * K; text.fontSizeMin = 24f * K;
            MakeButton(border, center);
            return border;
        }

        static void AddShadow(RectTransform rt, float alpha, float dx, float dy)
        {
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.15f, 0.03f, 0.12f, alpha);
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
            // As artes desta tela (pasta DailyReward) são uma figura só: em "Multiple" o recorte salvo no .meta fica velho
            // quando a PNG é trocada (e corta a figura nova). Elas ficam sempre Single, com a imagem inteira. As artes
            // de outras telas não são mexidas (mudar o modo trocaria o sprite que os prefabs delas usam).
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
