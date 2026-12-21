// Monta a tela de equipes (TeamsScreen) dentro do CanvasGlobal, em Home/Content/Teams, a partir do mock de 1080x1975
// (Assets/Royal Postman Art/Screens/Teams/Pngs) e liga na aba TabTeams do HomeScreen.
//
// Como as outras telas (ranking, álbum): tudo fica dentro de um "Page" preso no topo, com a proporção do mock, e cada
// peça é posicionada por frações (coordenadas do mock). Rodar de novo recria a tela do zero: antes de salvar o prefab
// ele copia o CanvasGlobal.prefab para Backups/teams-<data>/.
using System.IO;
using System.Linq;
using RoyalAves.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.EditorTools
{
    public static class TeamsScreenBuilder
    {
        const string PrefabPath = "Assets/SweetSugar/Prefabs/CanvasGlobal.prefab";
        const string Art = "Assets/Royal Postman Art/Screens/Teams/Pngs/";
                const string FontPath = "Assets/RoyalAves/Fonts/LilitaOne SDF.asset";
        const string ButtonMaterialPath = "Assets/RoyalAves/Fonts/LilitaOne Modal Botao.mat";
        const string TeamsTab = "TabTeams";

        // Mock, em pixels.
        const float MockW = 1080f, MockH = 1975f;
        // Card do formulário no mock.
        const float CardW = 1054f, CardH = 1292f, CardL = 13f, CardT = 340f;

        static readonly Color LabelColor = new Color32(155, 45, 200, 255);
        static readonly Color PlaceholderColor = new Color32(196, 150, 110, 255);
        static readonly Color InputTextColor = new Color32(104, 58, 20, 255);

        [MenuItem("Royal Magic/Tela de equipes/Criar no CanvasGlobal")]
        static void BuildMenu()
        {
            Backup();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var message = Build(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Royal Magic: " + message);
                EditorUtility.DisplayDialog("Tela de equipes", message, "OK");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Backup()
        {
            var folder = Path.Combine("Backups", "teams-" + System.DateTime.Now.ToString("yyyy-MM-dd"));
            Directory.CreateDirectory(folder);
            File.Copy(PrefabPath, Path.Combine(folder, "CanvasGlobal.prefab"), true);
        }

        static string Build(GameObject canvasRoot)
        {
            var home = canvasRoot.GetComponentInChildren<HomeScreen>(true);
            if (home == null) throw new System.Exception("não há HomeScreen dentro do CanvasGlobal");
            var content = FindDeep(home.transform, "Content");
            if (content == null) throw new System.Exception("não achei Home/Content");

            var old = content.Find(TeamsScreen.ObjectName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var buttonMaterial = AssetDatabase.LoadAssetAtPath<Material>(ButtonMaterialPath);

            // ---------- raiz ----------
            var screen = New(TeamsScreen.ObjectName, content);
            Stretch(screen);
            var teams = screen.gameObject.AddComponent<TeamsScreen>();
            var so = new SerializedObject(teams);

            // ---------- fundo ----------
            var background = New("Background", screen);
            Stretch(background);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.sprite = LoadSprite(Art + "background.png");
            backgroundImage.raycastTarget = true; // segura os toques no mapa atrás
            var backgroundFitter = background.gameObject.AddComponent<AspectRatioFitter>();
            backgroundFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backgroundFitter.aspectRatio = MockW / MockH;

            // ---------- página com a proporção do mock, presa no topo ----------
            var page = New("Page", screen);
            page.anchorMin = new Vector2(0f, 1f); page.anchorMax = new Vector2(1f, 1f);
            page.pivot = new Vector2(0.5f, 1f);
            page.anchoredPosition = Vector2.zero;
            page.sizeDelta = Vector2.zero;
            var pageFitter = page.gameObject.AddComponent<AspectRatioFitter>();
            pageFitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            pageFitter.aspectRatio = MockW / MockH;

            // Título por idioma (Equipes 363x103 / Teams 302x83), no estilo novo das letras.
            var title = Flat("Title", page, Art + "title-pt.png");
            Place(title, 540f, 72f, 363f, 103f, 0f, 0f, MockW, MockH);
            var titleLocalized = title.gameObject.AddComponent<LocalizedImage>();
            titleLocalized.SetSprite(GameLanguage.Portuguese, LoadSprite(Art + "title-pt.png"));
            titleLocalized.SetSprite(GameLanguage.English, LoadSprite(Art + "title-en.png"));

            // ---------- abas ----------
            var tabsProp = so.FindProperty("tabs");
            tabsProp.arraySize = 2;
            var searchTab = TabPiece(page, font, "TabSearch", 386f, "Procurar", "Search");
            var createTab = TabPiece(page, font, "TabCreate", 744f, "Criar", "Create");

            var tabsBase = Flat("TabsBase", page, Art + "tabs-base.png");
            Place(tabsBase, 540f, 288f, MockW, 104f, 0f, 0f, MockW, MockH);

            // ---------- card ----------
            var card = Flat("Card", page, Art + "card-base.png");
            Place(card, CardL + CardW / 2f, CardT + CardH / 2f, CardW, CardH, 0f, 0f, MockW, MockH);

            // --- aba Procurar: só o aviso, por enquanto ---
            var searchPanel = New("SearchPanel", card);
            Stretch(searchPanel);
            var searchMessage = Text("Message", searchPanel, font, "A busca de equipes chega em breve.", 44f, TextAlignmentOptions.Center, LabelColor);
            searchMessage.textWrappingMode = TextWrappingModes.Normal;
            InCard(searchMessage.rectTransform, 540f, 900f, 820f, 240f);

            // --- aba Criar: o formulário do mock ---
            var createPanel = New("CreatePanel", card);
            Stretch(createPanel);

            var nameLabel = Label(createPanel, font, "NameLabel", "Nome da\nGuilda :", 470f);
            var nameInput = Input(createPanel, font, "NameInput", Art + "input-name.png", 684f, 466f, 616f, 117f,
                                  "Digite o nome da equipe...", false, GuildNameMax(), out var namePlaceholder);

            var emblemLabel = Label(createPanel, font, "EmblemLabel", "Emblema da\nGuilda :", 616f);
            var emblem = New("Emblem", createPanel);
            var emblemImage = emblem.gameObject.AddComponent<Image>();
            emblemImage.preserveAspect = true;
            emblemImage.raycastTarget = false;
            InCard(emblem, 490f, 616f, 150f, 150f);
            var choose = SquareButton(createPanel, font, buttonMaterial, "ChooseButton", "btn-squared-center-yellow.png",
                                      786f, 616f, 360f, "Escolher", out var chooseText);

            var descriptionLabel = Label(createPanel, font, "DescriptionLabel", "Descrição :", 732f);
            var descriptionInput = Input(createPanel, font, "DescriptionInput", Art + "input-description.png", 673f, 844f, 614f, 274f,
                                         "Digite a descrição da equipe...", true, GuildDescriptionMax(), out var descriptionPlaceholder);

            var levelLabel = Label(createPanel, font, "LevelLabel", "Nível\nObrigatório :", 1072f);
            var level = StepperPiece(createPanel, font, buttonMaterial, "LevelStepper", 1072f, "0");
            var accessLabel = Label(createPanel, font, "AccessLabel", "Tipo de\nEquipe :", 1222f);
            var access = StepperPiece(createPanel, font, buttonMaterial, "AccessStepper", 1222f, "Aberto");
            var leagueLabel = Label(createPanel, font, "LeagueLabel", "Tipo de\nLiga :", 1372f);
            var league = StepperPiece(createPanel, font, buttonMaterial, "LeagueStepper", 1372f, "Sombria");

            var create = SquareButton(createPanel, font, buttonMaterial, "CreateButton", "btn-squared-center-green.png",
                                      546f, 1536f, 320f, "Criar", out var createText);
            var status = Text("Status", createPanel, font, "", 34f, TextAlignmentOptions.Center, new Color(0.42f, 0.25f, 0.12f));
            status.textWrappingMode = TextWrappingModes.Normal;
            InCard(status.rectTransform, 540f, 1612f, 940f, 60f);

            // --- bloqueio por fase: abas e card somem; entra o card menor com a arte dos vilões, o VS e os textos ---
            var lockPanel = New("LockPanel", page);
            Stretch(lockPanel);
            const float LockW = 896f, LockH = 1098f, LockCy = 919f; // card-base a 85% do tamanho
            var lockFrame = Flat("Frame", lockPanel, Art + "card-base.png");
            lockFrame.GetComponent<Image>().raycastTarget = true; // engole os toques no mapa
            Place(lockFrame, 540f, LockCy, LockW, LockH, 0f, 0f, MockW, MockH);
            const float LockArtH = 1050f, LockArtW = LockArtH * 955f / 1233f;
            var lockArt = Flat("Art", lockPanel, Art + "card-locked.png");
            Place(lockArt, 540f, LockCy, LockArtW, LockArtH, 0f, 0f, MockW, MockH);
            var vs = Flat("Vs", lockPanel, Art + "vs-text.png");
            Place(vs, 540f, LockCy, 236f, 150f, 0f, 0f, MockW, MockH);
            var lockText = Text("Message", lockPanel, font, "Alcance o Nível 51 para entrar em uma equipe!", 42f, TextAlignmentOptions.Center, Color.white);
            lockText.textWrappingMode = TextWrappingModes.Normal;
            Place(lockText.rectTransform, 540f, 1522f, 980f, 70f, 0f, 0f, MockW, MockH);
            var lockHint = Text("Hint", lockPanel, font, "Reúna sua equipe, jogue com amigos e ganhe vidas e recompensas!", 34f, TextAlignmentOptions.Center, new Color(0.93f, 0.86f, 1f));
            lockHint.textWrappingMode = TextWrappingModes.Normal;
            Place(lockHint.rectTransform, 540f, 1600f, 900f, 100f, 0f, 0f, MockW, MockH);
            lockPanel.SetAsLastSibling();

            // ---------- liga os campos ----------
            WireTabElement(tabsProp.GetArrayElementAtIndex(0), searchTab, searchPanel.gameObject);
            WireTabElement(tabsProp.GetArrayElementAtIndex(1), createTab, createPanel.gameObject);
            so.FindProperty("startTab").intValue = 1;
            Set(so, "nameLabel", nameLabel);
            Set(so, "emblemLabel", emblemLabel);
            Set(so, "descriptionLabel", descriptionLabel);
            Set(so, "levelLabel", levelLabel);
            Set(so, "accessLabel", accessLabel);
            Set(so, "leagueLabel", leagueLabel);
            Set(so, "nameInput", nameInput);
            Set(so, "namePlaceholder", namePlaceholder);
            Set(so, "descriptionInput", descriptionInput);
            Set(so, "descriptionPlaceholder", descriptionPlaceholder);
            Set(so, "emblemImage", emblemImage);
            Set(so, "chooseEmblemButton", choose);
            Set(so, "chooseEmblemText", chooseText);
            WireStepper(so.FindProperty("levelStepper"), level);
            WireStepper(so.FindProperty("accessStepper"), access);
            WireStepper(so.FindProperty("leagueStepper"), league);
            Set(so, "createButton", create);
            Set(so, "createText", createText);
            Set(so, "statusText", status);
            Set(so, "searchMessage", searchMessage);
            Set(so, "lockPanel", lockPanel.gameObject);
            Set(so, "lockText", lockText);
            Set(so, "lockHint", lockHint);
            var hidden = so.FindProperty("hiddenWhenLocked");
            hidden.arraySize = 4;
            hidden.GetArrayElementAtIndex(0).objectReferenceValue = searchTab.button.gameObject;
            hidden.GetArrayElementAtIndex(1).objectReferenceValue = createTab.button.gameObject;
            hidden.GetArrayElementAtIndex(2).objectReferenceValue = tabsBase.gameObject;
            hidden.GetArrayElementAtIndex(3).objectReferenceValue = card.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Estado inicial no prefab: aba Criar aberta, sem bloqueio (o TeamsScreen acerta ao abrir).
            searchTab.selected.SetActive(false); searchTab.unselected.SetActive(true); searchPanel.gameObject.SetActive(false);
            createTab.selected.SetActive(true); createTab.unselected.SetActive(false);
            lockPanel.gameObject.SetActive(false);

            var wired = WireTab(home, screen.gameObject);
            screen.gameObject.SetActive(false);

            return "tela de equipes criada em CanvasGlobal/Home/Content/Teams"
                   + (wired ? ", ligada na aba " + TeamsTab + "." : ". ATENÇÃO: não achei a aba " + TeamsTab + "; ligue o campo Screen à mão.")
                   + " Falta a modal do botão Escolher (por enquanto ele passa para o próximo emblema).";
        }

        static int GuildNameMax() => RoyalAves.Guilds.GuildRules.Instance.nameMaxLength;
        static int GuildDescriptionMax() => RoyalAves.Guilds.GuildRules.Instance.descriptionMaxLength;

        // ---------- pedaços ----------

        sealed class TabBits { public Button button; public GameObject selected, unselected; public TMP_Text label; public string pt, en; }

        /// Uma aba: caixa do tamanho da arte selecionada (357x140), com as duas artes encostadas embaixo e o texto por cima.
        static TabBits TabPiece(RectTransform page, TMP_FontAsset font, string name, float centerX, string pt, string en)
        {
            const float W = 357f, H = 140f, Bottom = 238f;
            var box = New(name, page);
            Place(box, centerX, Bottom - H / 2f, W, H, 0f, 0f, MockW, MockH);

            var selected = Flat("Selected", box, Art + "tab-selected.png");
            Stretch(selected);
            var unselected = Flat("Unselected", box, Art + "tab-not-selected.png");
            Box(unselected, (1f - 330f / W) / 2f, 1f - (1f - 330f / W) / 2f, 1f - 122f / H, 1f);

            var label = Text("Label", box, font, pt, 52f);
            Box(label.rectTransform, 0.08f, 0.92f, 0.12f, 0.80f);

            var button = box.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var catcher = box.gameObject.AddComponent<Image>();
            catcher.color = new Color(1f, 1f, 1f, 0f);
            catcher.raycastTarget = true;
            button.targetGraphic = catcher;

            return new TabBits { button = button, selected = selected.gameObject, unselected = unselected.gameObject, label = label, pt = pt, en = en };
        }

        static void WireTabElement(SerializedProperty element, TabBits bits, GameObject panel)
        {
            element.FindPropertyRelative("button").objectReferenceValue = bits.button;
            element.FindPropertyRelative("selected").objectReferenceValue = bits.selected;
            element.FindPropertyRelative("unselected").objectReferenceValue = bits.unselected;
            element.FindPropertyRelative("label").objectReferenceValue = bits.label;
            element.FindPropertyRelative("labelPt").stringValue = bits.pt;
            element.FindPropertyRelative("labelEn").stringValue = bits.en;
            element.FindPropertyRelative("panel").objectReferenceValue = panel;
        }

        /// Rótulo roxo da coluna da esquerda (x 100..372 no mock), centrado na altura dada.
        static TMP_Text Label(RectTransform panel, TMP_FontAsset font, string name, string value, float centerY)
        {
            var text = Text(name, panel, font, value, 36f, TextAlignmentOptions.MidlineLeft, LabelColor);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = false;
            text.fontSize = 36f;
            InCard(text.rectTransform, 236f, centerY, 272f, 110f);
            return text;
        }

        /// Campo de texto com a arte do mock: TMP_InputField na imagem, área de texto por dentro com placeholder.
        static TMP_InputField Input(RectTransform panel, TMP_FontAsset font, string name, string artPath,
                                    float cx, float cy, float w, float h, string placeholderText, bool multiline, int limit,
                                    out TMP_Text placeholder)
        {
            var box = Flat(name, panel, artPath);
            InCard(box, cx, cy, w, h);
            var image = box.GetComponent<Image>();
            image.raycastTarget = true;

            var area = New("Text Area", box);
            Box(area, 0.05f, 0.95f, multiline ? 0.12f : 0.14f, multiline ? 0.88f : 0.86f);
            area.gameObject.AddComponent<RectMask2D>();

            var ph = Text("Placeholder", area, font, placeholderText, 34f, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft, PlaceholderColor);
            ph.enableAutoSizing = false; ph.fontSize = 34f;
            ph.textWrappingMode = multiline ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            Stretch(ph.rectTransform);

            var text = Text("Text", area, font, "", 34f, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft, InputTextColor);
            text.enableAutoSizing = false; text.fontSize = 34f;
            text.textWrappingMode = multiline ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.richText = false;
            Stretch(text.rectTransform);

            var field = box.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = image;
            field.transition = Selectable.Transition.None;
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = ph;
            field.fontAsset = font;
            field.pointSize = 34f;
            field.characterLimit = limit;
            field.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            field.contentType = TMP_InputField.ContentType.Standard;
            field.caretColor = InputTextColor;
            field.customCaretColor = true;
            field.selectionColor = new Color(0.95f, 0.75f, 0.35f, 0.55f);
            field.richText = false;

            placeholder = ph;
            return field;
        }

        /// Botão quadrado do mock: borda parada, miolo colorido que afunda ao apertar (ButtonPopPress) e o texto dentro do miolo.
        static Button SquareButton(RectTransform panel, TMP_FontAsset font, Material material, string name, string centerFile,
                                   float cx, float cy, float w, string label, out TMP_Text text)
        {
            const float BorderW = 794f, BorderH = 258f, CenterW = 752f, CenterH = 217f;
            var border = Flat(name, panel, Art + "btn-squared-border.png");
            InCard(border, cx, cy, w, w * BorderH / BorderW);
            border.GetComponent<Image>().raycastTarget = true;

            var center = Flat("Center", border, Art + centerFile);
            Box(center, (1f - CenterW / BorderW) / 2f, 1f - (1f - CenterW / BorderW) / 2f, (1f - CenterH / BorderH) / 2f, 1f - (1f - CenterH / BorderH) / 2f);

            text = Text("Label", center, font, label, 52f);
            if (material != null) text.fontSharedMaterial = material;
            Box(text.rectTransform, 0.08f, 0.92f, 0.12f, 0.84f);

            var button = border.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = border.GetComponent<Image>();
            var pop = border.gameObject.AddComponent<ButtonPopPress>();
            var popSo = new SerializedObject(pop);
            popSo.FindProperty("target").objectReferenceValue = center;
            popSo.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        sealed class StepperBits { public Button previous, next; public TMP_Text value; }

        /// Linha de seletor: seta esquerda (510), caixa do valor (718, 284x110) e seta direita (926) espelhada.
        static StepperBits StepperPiece(RectTransform panel, TMP_FontAsset font, Material material, string name, float cy, string initial)
        {
            var row = New(name, panel);
            Stretch(row);
            var previous = Arrow(row, "Previous", 510f, cy, false);
            var next = Arrow(row, "Next", 926f, cy, true);

            var box = Flat("Value", row, Art + "input-selector.png");
            InCard(box, 718f, cy, 284f, 110f);
            var value = Text("Label", box, font, initial, 48f);
            if (material != null) value.fontSharedMaterial = material;
            Box(value.rectTransform, 0.1f, 0.9f, 0.14f, 0.86f);

            return new StepperBits { previous = previous, next = next, value = value };
        }

        static Button Arrow(RectTransform row, string name, float cx, float cy, bool flipped)
        {
            const float BorderW = 336f, BorderH = 395f, CenterW = 277f, CenterH = 324f, W = 110f;
            var border = Flat(name, row, Art + "arrow-border.png");
            InCard(border, cx, cy, W, W * BorderH / BorderW);
            border.GetComponent<Image>().raycastTarget = true;
            if (flipped) border.localScale = new Vector3(-1f, 1f, 1f);

            var center = Flat("Center", border, Art + "arrow-center.png");
            Box(center, (1f - CenterW / BorderW) / 2f, 1f - (1f - CenterW / BorderW) / 2f, (1f - CenterH / BorderH) / 2f, 1f - (1f - CenterH / BorderH) / 2f);

            var button = border.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = border.GetComponent<Image>();
            var pop = border.gameObject.AddComponent<ButtonPopPress>();
            var popSo = new SerializedObject(pop);
            popSo.FindProperty("target").objectReferenceValue = center;
            popSo.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        static void WireStepper(SerializedProperty stepper, StepperBits bits)
        {
            stepper.FindPropertyRelative("previous").objectReferenceValue = bits.previous;
            stepper.FindPropertyRelative("next").objectReferenceValue = bits.next;
            stepper.FindPropertyRelative("value").objectReferenceValue = bits.value;
        }

        static void Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property == null) { Debug.LogWarning("Royal Magic: TeamsScreen não tem o campo " + field); return; }
            property.objectReferenceValue = value;
        }

        static bool WireTab(HomeScreen home, GameObject target)
        {
            var so = new SerializedObject(home);
            var tabs = so.FindProperty("tabs");
            for (var i = 0; i < tabs.arraySize; i++)
            {
                var element = tabs.GetArrayElementAtIndex(i);
                var button = element.FindPropertyRelative("button").objectReferenceValue as Button;
                if (button == null || button.gameObject.name != TeamsTab) continue;
                element.FindPropertyRelative("screen").objectReferenceValue = target;
                so.ApplyModifiedPropertiesWithoutUndo();
                return true;
            }
            return false;
        }

        // ---------- utilitários ----------

        /// Posiciona pelo centro e tamanho no mock, dentro de um pai que cobre o retângulo (parentL, parentT, parentW, parentH) do mock.
        static void Place(RectTransform rt, float cx, float cy, float w, float h, float parentL, float parentT, float parentW, float parentH)
        {
            Box(rt, (cx - w / 2f - parentL) / parentW, (cx + w / 2f - parentL) / parentW,
                (cy - h / 2f - parentT) / parentH, (cy + h / 2f - parentT) / parentH);
        }

        /// O mesmo, para peças dentro do card (ou de um filho esticado dele).
        static void InCard(RectTransform rt, float cx, float cy, float w, float h) => Place(rt, cx, cy, w, h, CardL, CardT, CardW, CardH);

        static void Box(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = new Vector2(left, 1f - bottom);
            rt.anchorMax = new Vector2(right, 1f - top);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        static RectTransform New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// Imagem sem AspectRatioFitter: o tamanho vem só das âncoras (o pai já tem a proporção do mock).
        static RectTransform Flat(string name, Transform parent, string path)
        {
            var rt = New(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(path);
            image.raycastTarget = false;
            image.preserveAspect = true;
            if (image.sprite == null) Debug.LogWarning("Royal Magic: não achei o sprite " + path, rt);
            return rt;
        }

        static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, string value, float maxSize,
                                    TextAlignmentOptions align = TextAlignmentOptions.Center, Color? color = null)
        {
            var rt = New(name, parent);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = value;
            text.color = color ?? Color.white;
            text.alignment = align;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10f;
            text.fontSizeMax = maxSize;
            text.fontSize = maxSize;
            return text;
        }

        static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sprite != null) return sprite;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }
    }
}
