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
        const int Version = 1;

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

        [MenuItem("Royal Aves/Recompensa diária/Montar prefab")]
        static void BuildFromMenu() => Build(true);

        [MenuItem("Royal Aves/Recompensa diária/Selecionar configuração")]
        static void SelectSettings()
        {
            Selection.activeObject = EnsureSettings();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem("Royal Aves/Recompensa diária/Abrir (Play)")]
        static void OpenInPlay() { if (Application.isPlaying) DailyRewardScreen.Open(); else Debug.Log("Royal Aves: entre no Play para abrir a modal."); }

        [MenuItem("Royal Aves/Recompensa diária/Teste: avançar 1 dia")]
        static void AdvanceDay() { DailyRewardState.DebugAdvanceDay(); Debug.Log("Royal Aves: recompensa diária, relógio de teste +1 dia (" + DailyRewardState.Today.ToString("ddd dd/MM") + ")."); }

        [MenuItem("Royal Aves/Recompensa diária/Teste: +5 logins no mês")]
        static void AddLogins() { DailyRewardState.DebugAddLogins(5); Debug.Log("Royal Aves: logins no mês = " + DailyRewardState.LoginsThisMonth); }

        [MenuItem("Royal Aves/Recompensa diária/Teste: zerar progresso")]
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
            var backGlow = New("BackGlow", window); backGlow.sizeDelta = new Vector2(1500f * K, 1500f * K); Top(backGlow, 540, 900);
            var glow = BoosterIntroBuilder.AddGlow(backGlow, additive, false);
            glow.glowColor = new Color(0.72f, 0.45f, 1f, 1f); glow.rayColor = new Color(0.85f, 0.7f, 1f, 1f); glow.sparkleColor = new Color(1f, 0.92f, 0.75f, 1f);
            glow.glowAlpha = 0.55f; glow.innerGlowAlpha = 0f; glow.rayAlpha = 0.16f; glow.rayCount = 28; glow.sparkleCount = 26;

            var panel = Picture("Panel", window, Art + "modal_panel.png", 940, 1340, 540, 920);
            panel.GetComponent<Image>().raycastTarget = true;
            AddShadow(panel, 0.4f, 0, -14);

            BuildRibbon(window);
            CloseButton(window, 955, 300);

            // relógio até o fim do dia
            var timer = Picture("Timer", window, Art + "badge_time.png", 340, 58, 540, 405);
            timer.GetComponent<Image>().preserveAspect = false;
            var clock = Picture("Clock", timer, ClockPath, 78, 78); Mid(clock, -160, 4);
            AddShadow(clock, 0.35f, 2, -4);
            var timerText = Label("Text", timer, 18, 0, 280, 54, 40, true);

            BuildProgress(window);
            BuildDays(window);
            LongButton("Claim", window, 540, 1505, 520, 160);
            BuildPopup(rootRt);

            var so = new SerializedObject(screen);
            so.FindProperty("smallContainer").objectReferenceValue = Load(Art + "container_small.png");
            so.FindProperty("smallToday").objectReferenceValue = Load(Art + "container_small_today.png");
            so.FindProperty("bigContainer").objectReferenceValue = Load(Art + "container_big.png");
            so.FindProperty("bigToday").objectReferenceValue = Load(Art + "container_big_today.png");
            so.FindProperty("coinIcon").objectReferenceValue = Load(ConfigArt + "Icons/coin icon.png");
            so.FindProperty("calendarSprite").objectReferenceValue = Load(Art + "calendar.png");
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
            if (verbose) EditorUtility.DisplayDialog("Recompensa diária", "Prefab montado em:\n" + PrefabPath, "OK");
        }

        static void BuildRibbon(RectTransform window)
        {
            var ribbon = Picture("Ribbon", window, ConfigArt + "Ribbons.png", 940, 313, 540, 255);
            AddShadow(ribbon, 0.3f, 0, -8);
            var title = Label("Title", ribbon, 0, 0, 740, 120, 70, true);
            title.anchoredPosition = new Vector2(0f, 38f * K);
            var text = title.GetComponent<TMP_Text>();
            text.enableAutoSizing = true; text.fontSizeMax = 70f * K; text.fontSizeMin = 40f * K;
            var arc = title.gameObject.AddComponent<TextArc>();
            arc.curve = new AnimationCurve(
                new Keyframe(0f, 0f, 4f, 4f), new Keyframe(0.25f, 0.75f, 2f, 2f), new Keyframe(0.5f, 1f, 0f, 0f),
                new Keyframe(0.75f, 0.75f, -2f, -2f), new Keyframe(1f, 0f, -4f, -4f));
            arc.height = 70f;
            arc.rotateLetters = true;
        }

        static void BuildProgress(RectTransform window)
        {
            var progress = Container("Progress", window);

            var calendar = Picture("Calendar", progress, Art + "calendar.png", 175, 175, 165, 540);
            AddShadow(calendar, 0.35f, 4, -8);
            var month = Label("Month", calendar, 0, 49, 140, 36, 30, true);
            var day = Label("Day", calendar, 0, -24, 130, 90, 74, true);
            day.GetComponent<TMP_Text>().text = "16";

            var bar = Picture("Bar", progress, Art + "progress_border.png", 680, 61, 600, 568);
            bar.GetComponent<Image>().preserveAspect = false;
            var fill = Picture("Fill", bar, Art + "progress_fill.png", 662, 45); Mid(fill, 0, 1);
            var fillImage = fill.GetComponent<Image>();
            fillImage.preserveAspect = false;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 0.4f;
            var logins = Label("Logins", progress, 470, 628, 440, 44, 34);
            logins.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            // baús por cima da barra (o script espalha uma cópia por meta)
            var chests = Container("Chests", progress);
            var chest = New("Chest", chests); chest.sizeDelta = new Vector2(150f * K, 150f * K); Top(chest, 600, 505);
            var hit = chest.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);
            var button = chest.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None; button.targetGraphic = hit;
            var chestGlow = New("Glow", chest); chestGlow.sizeDelta = new Vector2(300f * K, 300f * K); Mid(chestGlow, 0, 0);
            BoosterIntroBuilder.AddGlow(chestGlow, additive, false);
            var image = Picture("Image", chest, Art + "chest_bronze_closed.png", 130, 164); Mid(image, 0, 0);
            image.pivot = new Vector2(0.5f, 0.5f);
            var check = Picture("Check", chest, CheckPath, 62, 62); Mid(check, 44, -46);
            var label = Label("Label", chest, 0, -98, 90, 40, 32, true);
        }

        static void BuildDays(RectTransform window)
        {
            var days = Container("Days", window);
            float[] xs = { 260, 540, 820 };
            for (var i = 0; i < 6; i++)
                Card(days, "Day" + (i + 1), false, xs[i % 3], i < 3 ? 785 : 1043);
            Card(days, "Day7", true, 540, 1300);
        }

        static void Card(RectTransform parent, string name, bool big, float x, float y)
        {
            float w = big ? 790 : 240, h = big ? 238 : 245;
            var card = Picture(name, parent, Art + (big ? "container_big.png" : "container_small.png"), w, h, x, y);
            card.GetComponent<Image>().preserveAspect = false;
            card.gameObject.AddComponent<CanvasGroup>();
            AddShadow(card, 0.32f, 0, -8);
            var header = Label("Header", card, 0, h * 0.35f, w - 20, h * 0.26f, big ? 46 : 42, true);
            header.GetComponent<TMP_Text>().text = "Dia 1";

            var rewards = New("Rewards", card);
            rewards.anchorMin = rewards.anchorMax = new Vector2(0.5f, 0.5f);
            rewards.sizeDelta = new Vector2(w * K, h * 0.68f * K);
            rewards.anchoredPosition = new Vector2(0f, -h * 0.15f * K);

            var icon = big ? 150f : 130f;
            var reward = New("Reward", rewards); reward.sizeDelta = new Vector2(icon * K, icon * K); Mid(reward, 0, 0);
            var glow = New("Glow", reward); glow.sizeDelta = new Vector2(icon * 1.9f * K, icon * 1.9f * K); Mid(glow, 0, 4);
            BoosterIntroBuilder.AddGlow(glow, additive, false);
            var iconRt = New("Icon", reward); iconRt.sizeDelta = new Vector2(icon * K, icon * K); Mid(iconRt, 0, 10);
            var img = iconRt.gameObject.AddComponent<Image>(); img.preserveAspect = true; img.raycastTarget = false;
            var tag = Picture("Tag", reward, Art + "reward_tag.png", 118, 54); Mid(tag, 0, -icon * 0.5f - 4);
            tag.GetComponent<Image>().preserveAspect = false;
            AddShadow(tag, 0.3f, 0, -4);
            var tagText = Label("Text", tag, 0, 3, 110, 48, 34, true);
            tagText.GetComponent<TMP_Text>().text = "15m";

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
            // machado, martelo, ferradura e cajado: os da abertura de baú
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab ChestOpen"))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var chest = prefab != null ? prefab.GetComponentInChildren<ChestOpenScreen>(true) : null;
                if (chest == null) continue;
                foreach (var e in chest.icons)
                    if (e != null && e.icon != null && (e.type == BoostType.Arrow || e.type == BoostType.Hammer || e.type == BoostType.Cap || e.type == BoostType.Cannon))
                        Add(e.type, e.icon);
                break;
            }
        }

        // ---------------------------------------------------------------------------------------------- peças

        static void CloseButton(RectTransform parent, float x, float y)
        {
            const string p = "Buttons/Close/";
            var border = Picture("Close", parent, ConfigArt + p + "border_close.png", 130, 130, x, y);
            var center = Picture("Center", border, ConfigArt + p + "center_close.png", 108, 109); Mid(center, 0, 0);
            Picture("Icon", center, ConfigArt + p + "icone_close.png", 68, 65);
            AddShadow(border, 0.35f, 0, -6);
            MakeButton(border, center);
        }

        static void LongButton(string name, RectTransform parent, float x, float y, float w, float h)
        {
            var border = Picture(name, parent, ConfigArt + "Buttons/Longed/longed_button_border.png", w, h, x, y);
            border.GetComponent<Image>().preserveAspect = false;
            var center = Picture("Center", border, ConfigArt + "Buttons/Longed/longed_button_center_green.png", w * 0.908f, h * 0.708f); Mid(center, 0, 0);
            center.GetComponent<Image>().preserveAspect = false;
            var label = Label("Label", center, 0, 0, w * 0.85f, h * 0.6f, 64, true);
            var text = label.GetComponent<TMP_Text>();
            text.enableAutoSizing = true; text.fontSizeMax = 64f * K; text.fontSizeMin = 30f * K;
            AddShadow(border, 0.35f, 0, -8);
            // brilho leve atrás do botão
            var glow = New("Glow", parent); glow.sizeDelta = new Vector2(w * 1.25f * K, h * 1.6f * K); Top(glow, x, y);
            glow.SetSiblingIndex(border.GetSiblingIndex());
            var g = BoosterIntroBuilder.AddGlow(glow, additive, true);
            g.glowColor = new Color(0.55f, 1f, 0.45f, 1f); g.glowAlpha = 0.5f; g.rayAlpha = 0.2f;
            MakeButton(border, center);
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
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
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
