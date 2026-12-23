// Monta a tela de equipes (TeamsScreen) dentro do CanvasGlobal, em Home/Content/Teams, a partir do mock de 1080x1975
// (Assets/Royal Postman Art/Screens/Teams/Pngs) e liga na aba TabTeams do HomeScreen.
//
// Como as outras telas (ranking, álbum): tudo fica dentro de um "Page" preso no topo, com a proporção do mock, e cada
// peça é posicionada por frações (coordenadas do mock). Rodar de novo recria a tela do zero: antes de salvar o prefab
// ele copia o CanvasGlobal.prefab para Backups/teams-<data>/.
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
        const float CardW = 1054f, CardH = 1292f, CardL = 13f, CardT = 528f;
        // As peças do formulário foram medidas no mock com o card no topo 340; InCard converte a partir daí.
        const float CardMockT = 340f;
        // Base das abas (tabs-base 1080x174, encostada embaixo das abas: guarda a busca na aba Procurar) e topo da lista.
        const float BandCy = 441f, BandH = 174f, ListTop = 580f;
        // A aba escolhida (por cima da base) desce até as laterais douradas encostarem na listra do topo da base e o pé creme
        // entrar no corpo dela; a aba inativa fica ATRÁS da base e só mostra o que sobe acima da listra.
        const float TabSelectedOverlap = 46f, TabIdleOverlap = 22f;
        // Header no tamanho normal das telas (a barra do ranking, 1218x293 -> 260 de altura no mock, subida 30): aparecem 230, com a listra dourada visível acima das abas.
        const float HeaderBarH = 260f, HeaderLift = 30f, HeaderH = 230f, HeaderTitleCy = 135f;
        // Lista: margens em px do mock e a escala aproximada do mock para unidades do canvas (1536 de referência).
        const float RowSide = 18f, RowGap = 15f, RowGapTop = 24f, UiScale = 1536f / MockW;

        static readonly Color LabelColor = new Color32(155, 45, 200, 255);
        static readonly Color PlaceholderColor = new Color32(196, 150, 110, 255);
        static readonly Color InputTextColor = new Color32(104, 58, 20, 255);
        static readonly Color SilverNameColor = new Color32(236, 220, 255, 255);
        static readonly Color SilverLabelColor = new Color32(214, 186, 255, 255);
        static readonly Color GoldNameColor = new Color32(140, 80, 30, 255);
        static readonly Color GoldLabelColor = new Color32(170, 110, 50, 255);

        /// Abre o CanvasGlobal em modo prefab e seleciona a tela de equipes, para ajustar tudo à mão no editor.
        [MenuItem("Royal Magic/Tela de equipes/Abrir para editar à mão")]
        static void OpenForEditing()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) return;
            AssetDatabase.OpenAsset(prefab);
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null) return;
            var home = stage.prefabContentsRoot.GetComponentInChildren<HomeScreen>(true);
            var content = home != null ? FindDeep(home.transform, "Content") : null;
            var screen = content != null ? content.Find(TeamsScreen.ObjectName) : null;
            var page = screen != null ? screen.Find("Page") : null;
            if (page == null) { Debug.LogWarning("Royal Magic: não achei Teams/Page no CanvasGlobal."); return; }
            Selection.activeGameObject = page.gameObject;
            EditorGUIUtility.PingObject(page.gameObject);
            Debug.Log("Royal Magic: tela de equipes selecionada (Home > Content > Teams > Page). Se a Scene view estiver vazia, marque o checkbox dos pais que estiverem desligados. Salve com Ctrl+S.");
        }

        [MenuItem("Royal Magic/Tela de equipes/Criar no CanvasGlobal")]
        static void BuildMenu()
        {
            if (!EditorUtility.DisplayDialog("Refazer a tela de equipes",
                "Isto apaga e recria a tela de equipes do zero e DESFAZ qualquer ajuste feito à mão no editor. Um backup do CanvasGlobal vai para Backups/teams-<data>. Para só ajustar posições, use 'Abrir para editar à mão'.",
                "Refazer tudo", "Cancelar")) return;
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

            // Header normal: a barra (subida HeaderLift para fora da tela) e, nela, o título por idioma (Equipes 279x77 / Teams 231x61).
            var headerBar = Flat("TopBar", page, Art + "header-bar.png");
            headerBar.GetComponent<Image>().preserveAspect = false;
            Place(headerBar, 540f, HeaderBarH / 2f - HeaderLift, MockW, HeaderBarH, 0f, 0f, MockW, MockH);
            var title = Flat("Title", page, Art + "title-pt.png");
            Place(title, 540f, HeaderTitleCy, 279f, 77f, 0f, 0f, MockW, MockH);
            var titleLocalized = title.gameObject.AddComponent<LocalizedImage>();
            titleLocalized.SetSprite(GameLanguage.Portuguese, LoadSprite(Art + "title-pt.png"));
            titleLocalized.SetSprite(GameLanguage.English, LoadSprite(Art + "title-en.png"));

            // ---------- abas ----------
            var tabsProp = so.FindProperty("tabs");
            tabsProp.arraySize = 2;
            // Ordem: abas inativas (atras) -> base -> aba escolhida e rotulos (por cima).
            var tabsIdle = New("TabsIdle", page);
            Stretch(tabsIdle);
            var tabsBase = Flat("TabsBase", page, Art + "tabs-base.png");
            Place(tabsBase, 540f, BandCy, MockW, BandH, 0f, 0f, MockW, MockH);
            var searchTab = TabPiece(page, tabsIdle, font, "TabSearch", 386f, "Procurar", "Search");
            var createTab = TabPiece(page, tabsIdle, font, "TabCreate", 744f, "Criar", "Create");

            // ---------- card ----------
            var card = Flat("Card", page, Art + "card-base.png");
            Place(card, CardL + CardW / 2f, CardT + CardH / 2f, CardW, CardH, 0f, 0f, MockW, MockH);

            // --- aba Procurar: barra de busca na base das abas e a lista de equipes rolando por baixo ---
            var searchPanel = New("SearchPanel", page);
            Stretch(searchPanel);
            var searchInput = Input(searchPanel, font, "SearchInput", Art + "input-search.png", 314f, BandCy, 560f, 96f,
                                    "Digite o nome da Equipe...", false, GuildNameMax(), out var searchPlaceholder, true);
            ((RectTransform)searchInput.textViewport).anchorMax = new Vector2(0.86f, ((RectTransform)searchInput.textViewport).anchorMax.y);
            var clear = Flat("Clear", searchInput.transform, Art + "close-icon.png");
            Box(clear, 1f - 0.03f - 50f / 560f, 1f - 0.03f, 0.25f, 0.75f);
            clear.GetComponent<Image>().raycastTarget = true;
            var clearButton = clear.gameObject.AddComponent<Button>();
            clearButton.transition = Selectable.Transition.None;
            clearButton.targetGraphic = clear.GetComponent<Image>();
            var search = SquareButton(searchPanel, font, buttonMaterial, "SearchButton", "btn-squared-center-yellow.png",
                                      814f, BandCy, 240f, "Procurar", out var searchButtonText, true);

            var list = New("List", searchPanel);
            Place(list, 540f, (ListTop + MockH) / 2f, MockW, MockH - ListTop, 0f, 0f, MockW, MockH);
            list.gameObject.AddComponent<RectMask2D>();
            var listCatcher = list.gameObject.AddComponent<Image>();
            listCatcher.color = new Color(1f, 1f, 1f, 0f);
            listCatcher.raycastTarget = true;
            var listContent = New("Content", list);
            listContent.anchorMin = new Vector2(0f, 1f); listContent.anchorMax = Vector2.one;
            listContent.pivot = new Vector2(0.5f, 1f);
            listContent.offsetMin = listContent.offsetMax = Vector2.zero;
            var layout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(Mathf.RoundToInt(RowSide * UiScale), Mathf.RoundToInt(RowSide * UiScale), Mathf.RoundToInt(RowGapTop * UiScale), Mathf.RoundToInt(RowGap * UiScale));
            layout.spacing = RowGap * UiScale;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true; layout.childForceExpandWidth = true;
            layout.childControlHeight = false; layout.childForceExpandHeight = false;
            var fitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.content = listContent;
            scroll.viewport = list;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 30f;

            var rowTemplate = RowPiece(listContent, font, buttonMaterial);
            rowTemplate.gameObject.SetActive(false);

            var searchMessage = Text("Message", searchPanel, font, "", 40f, TextAlignmentOptions.Center, Color.white);
            searchMessage.textWrappingMode = TextWrappingModes.Normal;
            Place(searchMessage.rectTransform, 540f, ListTop + 120f, 900f, 160f, 0f, 0f, MockW, MockH);
            searchMessage.gameObject.SetActive(false);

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

            // --- bloqueio por fase: abas e card somem; entra a arte dos heróis, o VS e os textos. O painel fica fora
            // da página (cobre a tela inteira) e o LockedTeamsLayout distribui as peças pela altura real do aparelho:
            // header no topo, menu de baixo reservado e a arte crescendo para preencher o meio. ---
            var lockPanel = New("LockPanel", screen);
            Stretch(lockPanel);
            var lockCatcher = lockPanel.gameObject.AddComponent<Image>();
            lockCatcher.color = new Color(1f, 1f, 1f, 0f);
            lockCatcher.raycastTarget = true; // engole os toques no mapa
            var lockBar = Flat("TopBar", lockPanel, Art + "header-bar-lock.png");
            lockBar.GetComponent<Image>().preserveAspect = false;
            var lockTitle = Flat("Title", lockPanel, Art + "title-pt.png");
            var lockTitleLocalized = lockTitle.gameObject.AddComponent<LocalizedImage>();
            lockTitleLocalized.SetSprite(GameLanguage.Portuguese, LoadSprite(Art + "title-pt.png"));
            lockTitleLocalized.SetSprite(GameLanguage.English, LoadSprite(Art + "title-en.png"));

            var lockArt = Flat("Art", lockPanel, Art + "card-locked.png");
            // Luz passando na borda: a Image é só o desenho da moldura e o shader acende uma banda que anda por ela.
            var shine = Flat("Shine", lockArt, Art + "card-locked-frame.png");
            Stretch(shine);
            shine.GetComponent<Image>().preserveAspect = false;
            shine.GetComponent<Image>().material = ShineMaterial();
            shine.gameObject.AddComponent<BorderShine>();
            var vs = Flat("Vs", lockPanel, Art + "vs-text.png");

            var lockText = Text("Message", lockPanel, font, "Alcance o <color=#FFD54A>Nível 51</color> para entrar em uma equipe!", 70f, TextAlignmentOptions.Center, Color.white);
            // Sombra preta deslocada (3D), sem contorno: material LilitaOne Sombra 000000.
            var lockShadow = ShadowMaterial(font, "000000") ?? buttonMaterial;
            if (lockShadow != null) lockText.fontSharedMaterial = lockShadow;
            lockText.richText = true;
            lockText.textWrappingMode = TextWrappingModes.Normal;
            var lockHint = RewardLine(lockPanel, font, lockShadow, "LifeLine", "Ganhe vidas", "icon-life.png");
            var lockHint2 = RewardLine(lockPanel, font, lockShadow, "CoinLine", "E outras recompensas", "icon-coin.png");

            var lockLayout = lockPanel.gameObject.AddComponent<LockedTeamsLayout>();
            var layoutSo = new SerializedObject(lockLayout);
            Set(layoutSo, "header", lockBar);
            Set(layoutSo, "title", lockTitle);
            Set(layoutSo, "art", lockArt);
            Set(layoutSo, "vs", vs);
            Set(layoutSo, "message", lockText.rectTransform);
            var linesProp = layoutSo.FindProperty("lines");
            linesProp.arraySize = 2;
            linesProp.GetArrayElementAtIndex(0).objectReferenceValue = lockHint.transform.parent;
            linesProp.GetArrayElementAtIndex(1).objectReferenceValue = lockHint2.transform.parent;
            layoutSo.ApplyModifiedPropertiesWithoutUndo();
            lockPanel.SetAsLastSibling();

            // --- ficha da equipe (por cima de tudo na página) ---
            var info = BuildInfo(page, font, buttonMaterial);
            var tabButton = FindDeep(home.transform, TeamsTab);
            var footer = tabButton != null ? tabButton.parent : null;

            // ---------- liga os campos ----------
            WireTabElement(tabsProp.GetArrayElementAtIndex(0), searchTab, searchPanel.gameObject);
            WireTabElement(tabsProp.GetArrayElementAtIndex(1), createTab, card.gameObject);
            so.FindProperty("startTab").intValue = 0;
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
            Set(so, "searchInput", searchInput);
            Set(so, "searchPlaceholder", searchPlaceholder);
            Set(so, "clearSearchButton", clearButton);
            Set(so, "searchButton", search);
            Set(so, "searchButtonText", searchButtonText);
            Set(so, "listScroll", scroll);
            Set(so, "listContent", listContent);
            Set(so, "rowTemplate", rowTemplate);
            Set(so, "searchMessage", searchMessage);
            Set(so, "lockPanel", lockPanel.gameObject);
            Set(so, "lockText", lockText);
            Set(so, "lockHint", lockHint);
            Set(so, "lockHint2", lockHint2);
            var hidden = so.FindProperty("hiddenWhenLocked");
            hidden.arraySize = 5;
            hidden.GetArrayElementAtIndex(0).objectReferenceValue = searchTab.button.gameObject;
            hidden.GetArrayElementAtIndex(1).objectReferenceValue = createTab.button.gameObject;
            hidden.GetArrayElementAtIndex(2).objectReferenceValue = tabsBase.gameObject;
            hidden.GetArrayElementAtIndex(3).objectReferenceValue = card.gameObject;
            hidden.GetArrayElementAtIndex(4).objectReferenceValue = searchPanel.gameObject;
            Set(so, "infoScreen", info);
            var whileInfo = so.FindProperty("hiddenWhileInfoOpen");
            whileInfo.arraySize = footer != null ? 1 : 0;
            if (footer != null) whileInfo.GetArrayElementAtIndex(0).objectReferenceValue = footer.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Estado inicial no prefab: aba Procurar aberta, sem bloqueio (o TeamsScreen acerta ao abrir).
            searchTab.selected.SetActive(true); searchTab.unselected.SetActive(false);
            createTab.selected.SetActive(false); createTab.unselected.SetActive(true); card.gameObject.SetActive(false);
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
        static TabBits TabPiece(RectTransform page, RectTransform idleParent, TMP_FontAsset font, string name, float centerX, string pt, string en)
        {
            const float W = 357f, H = 140f, Bottom = BandCy - BandH / 2f + TabSelectedOverlap;
            var box = New(name, page);
            Place(box, centerX, Bottom - H / 2f, W, H, 0f, 0f, MockW, MockH);

            var selected = Flat("Selected", box, Art + "tab-selected.png");
            Stretch(selected);
            // A inativa (330x122) fica junto das outras inativas, antes da base: a base cobre o pe dela.
            const float IdleW = 330f, IdleH = 122f, IdleBottom = BandCy - BandH / 2f + TabIdleOverlap;
            var unselected = Flat(name + "Idle", idleParent, Art + "tab-not-selected.png");
            Place(unselected, centerX, IdleBottom - IdleH / 2f, IdleW, IdleH, 0f, 0f, MockW, MockH);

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
                                    out TMP_Text placeholder, bool inPage = false)
        {
            var box = Flat(name, panel, artPath);
            if (inPage) Place(box, cx, cy, w, h, 0f, 0f, MockW, MockH); else InCard(box, cx, cy, w, h);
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

        /// Botão quadrado do mock: borda dourada v2 (923x380) parada, miolo colorido esticado no vão dela (31..892 x 31..353)
        /// que afunda ao apertar (ButtonPopPress) e o texto dentro do miolo. Por padrão posiciona dentro do card; inPage
        /// posiciona na página; frameW/frameH posicionam dentro de outro retângulo do mock (ex.: a linha da lista).
        static Button SquareButton(RectTransform panel, TMP_FontAsset font, Material material, string name, string centerFile,
                                   float cx, float cy, float w, string label, out TMP_Text text,
                                   bool inPage = false, float frameW = 0f, float frameH = 0f)
        {
            const float BorderW = 923f, BorderH = 380f;
            var border = Flat(name, panel, Art + "btn-squared-border.png");
            var h = w * BorderH / BorderW;
            if (frameW > 0f) Place(border, cx, cy, w, h, 0f, 0f, frameW, frameH);
            else if (inPage) Place(border, cx, cy, w, h, 0f, 0f, MockW, MockH);
            else InCard(border, cx, cy, w, h);
            border.GetComponent<Image>().raycastTarget = true;

            var center = Flat("Center", border, Art + centerFile);
            center.GetComponent<Image>().preserveAspect = false;
            Box(center, 31f / BorderW, 892f / BorderW, 31f / BorderH, 353f / BorderH);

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

        /// Linha da lista (1043x209 no mock): card, moldura + emblema, nome, capacidade e o botão "Info da Equipe".
        /// A altura vem do AspectRatioFitter; o VerticalLayoutGroup do Content só cuida da largura.
        static TeamRow RowPiece(RectTransform content, TMP_FontAsset font, Material material)
        {
            const float W = 1043f, H = 209f;
            var row = Flat("RowTemplate", content, Art + "team-card-silver.png");
            var rowImage = row.GetComponent<Image>();
            rowImage.preserveAspect = false;
            rowImage.raycastTarget = true;
            var rowFitter = row.gameObject.AddComponent<AspectRatioFitter>();
            rowFitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            rowFitter.aspectRatio = W / H;

            var frame = Flat("EmblemFrame", row, Art + "emblem-frame-silver.png");
            Place(frame, 110f, 104f, 127f, 126f, 0f, 0f, W, H);
            var emblem = New("Emblem", frame);
            var emblemImage = emblem.gameObject.AddComponent<Image>();
            emblemImage.preserveAspect = true;
            emblemImage.raycastTarget = false;
            Box(emblem, 0.22f, 0.78f, 0.22f, 0.78f);

            var name = Text("Name", row, font, "Equipe", 44f, TextAlignmentOptions.MidlineLeft, SilverNameColor);
            if (material != null) name.fontSharedMaterial = material;
            Place(name.rectTransform, 390f, 104f, 320f, 90f, 0f, 0f, W, H);

            var capacityLabel = Text("CapacityLabel", row, font, "Capacidade", 26f, TextAlignmentOptions.Center, SilverLabelColor);
            Place(capacityLabel.rectTransform, 618f, 54f, 230f, 40f, 0f, 0f, W, H);
            var capacityBox = Flat("CapacityBox", row, Art + "capacity-silver.png");
            Place(capacityBox, 618f, 118f, 222f, 74f, 0f, 0f, W, H);
            var capacity = Text("Value", capacityBox, font, "0/0", 40f, TextAlignmentOptions.Center, SilverNameColor);
            if (material != null) capacity.fontSharedMaterial = material;
            Box(capacity.rectTransform, 0.08f, 0.92f, 0.1f, 0.9f);

            var info = SquareButton(row, font, material, "InfoButton", "btn-squared-center-yellow.png", 889f, 104f, 230f, "Info da Equipe", out var infoText, false, W, H);
            infoText.fontSizeMax = 30f; infoText.fontSize = 30f;

            var teamRow = row.gameObject.AddComponent<TeamRow>();
            var so = new SerializedObject(teamRow);
            Set(so, "card", rowImage);
            Set(so, "emblemFrame", frame.GetComponent<Image>());
            Set(so, "emblem", emblemImage);
            Set(so, "nameText", name);
            Set(so, "capacityLabel", capacityLabel);
            Set(so, "capacityBox", capacityBox.GetComponent<Image>());
            Set(so, "capacityText", capacity);
            Set(so, "infoButton", info);
            Set(so, "infoBorder", info.GetComponent<Image>());
            Set(so, "infoText", infoText);
            Skin(so.FindProperty("silver"), "team-card-silver.png", "emblem-frame-silver.png", "capacity-silver.png", "btn-squared-border-silver.png", SilverNameColor, SilverLabelColor, SilverNameColor);
            Skin(so.FindProperty("gold"), "team-card-gold.png", "emblem-frame-gold.png", "capacity-gold.png", "btn-squared-border.png", GoldNameColor, GoldLabelColor, Color.white);
            so.ApplyModifiedPropertiesWithoutUndo();
            return teamRow;
        }

        static void Skin(SerializedProperty skin, string card, string frame, string capacity, string border, Color name, Color label, Color value)
        {
            skin.FindPropertyRelative("card").objectReferenceValue = LoadSprite(Art + card);
            skin.FindPropertyRelative("emblemFrame").objectReferenceValue = LoadSprite(Art + frame);
            skin.FindPropertyRelative("capacityBox").objectReferenceValue = LoadSprite(Art + capacity);
            skin.FindPropertyRelative("buttonBorder").objectReferenceValue = LoadSprite(Art + border);
            skin.FindPropertyRelative("nameColor").colorValue = name;
            skin.FindPropertyRelative("capacityLabelColor").colorValue = label;
            skin.FindPropertyRelative("capacityColor").colorValue = value;
        }

        // ------------------------------------------------------------------------------------------------
        // Ficha da equipe (TeamInfoScreen): fundo preto a 80% abaixo do header, botão de fechar no header, rolagem com o
        // card grande (1078x539) e as linhas de membro (1067x301). As artes são as da liga Solar/Lunar e o componente
        // troca entre elas pela liga da equipe.
        // ------------------------------------------------------------------------------------------------

        const float InfoCardW = 1078f, InfoCardH = 539f, MemberW = 1067f, MemberH = 301f;

        static TeamInfoScreen BuildInfo(RectTransform page, TMP_FontAsset font, Material buttonMaterial)
        {
            var root = New("Info", page);
            Stretch(root);
            var info = root.gameObject.AddComponent<TeamInfoScreen>();
            var so = new SerializedObject(info);

            // Fundo preto a 80%: do fim do header até bem abaixo da página (telas mais altas).
            var overlay = New("Overlay", root);
            overlay.anchorMin = new Vector2(0f, -0.5f); overlay.anchorMax = new Vector2(1f, 1f - HeaderH / MockH);
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            var overlayImage = overlay.gameObject.AddComponent<Image>();
            overlayImage.color = new Color(0f, 0f, 0f, 0.8f);
            overlayImage.raycastTarget = true;

            var close = Flat("CloseButton", root, Art + "close-icon.png");
            Place(close, 1000f, 85f, 70f, 68f, 0f, 0f, MockW, MockH);
            close.GetComponent<Image>().raycastTarget = true;
            var closeButton = close.gameObject.AddComponent<Button>();
            closeButton.transition = Selectable.Transition.ColorTint;
            closeButton.targetGraphic = close.GetComponent<Image>();

            // Rolagem: card grande + membros.
            var scrollArea = New("Scroll", root);
            Place(scrollArea, 540f, (HeaderH + 10f + MockH) / 2f, MockW, MockH - HeaderH - 10f, 0f, 0f, MockW, MockH);
            scrollArea.gameObject.AddComponent<RectMask2D>();
            var catcher = scrollArea.gameObject.AddComponent<Image>();
            catcher.color = new Color(1f, 1f, 1f, 0f);
            catcher.raycastTarget = true;
            var content = New("Content", scrollArea);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(Mathf.RoundToInt(1f * UiScale), Mathf.RoundToInt(1f * UiScale), 0, Mathf.RoundToInt(60f * UiScale));
            layout.spacing = 20f * UiScale;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true; layout.childForceExpandWidth = true;
            layout.childControlHeight = false; layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = scrollArea;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 30f;

            // Materiais de texto com sombra (criados em Assets/RoyalAves/Fonts se ainda não existirem).
            var lunarShadow = ShadowMaterial(font, "5b158b");
            var blackShadow = ShadowMaterial(font, "000000");
            var solarShadow = ShadowMaterial(font, "6b0716");
            var solarMemberShadow = ShadowMaterial(font, "740618");

            // --- card grande ---
            var card = Flat("Card", content, Art + "info-card-solar.png");
            card.GetComponent<Image>().preserveAspect = false;
            card.GetComponent<Image>().raycastTarget = true;
            var cardFitter = card.gameObject.AddComponent<AspectRatioFitter>();
            cardFitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            cardFitter.aspectRatio = InfoCardW / InfoCardH;

            var emblemFrame = Flat("EmblemFrame", card, Art + "emblem-frame-gold.png");
            InInfo(emblemFrame, 85f, 95f, 122f, 115f);
            var emblem = New("Emblem", emblemFrame);
            var emblemImage = emblem.gameObject.AddComponent<Image>();
            emblemImage.preserveAspect = true; emblemImage.raycastTarget = false;
            Box(emblem, 0.2f, 0.8f, 0.2f, 0.8f);

            var name = Text("Name", card, font, "Equipe", 54f, TextAlignmentOptions.MidlineLeft);
            name.fontSharedMaterial = lunarShadow;
            InInfo(name.rectTransform, 415f, 95f, 500f, 90f);

            var membersLabel = Text("MembersLabel", card, font, "Membros", 26f);
            InInfo(membersLabel.rectTransform, 942f, 60f, 220f, 40f);
            var membersIcon = Flat("MembersIcon", card, Art + "info-members-icon.png");
            InInfo(membersIcon, 838f, 116f, 64f, 55f);
            var membersBox = Flat("MembersBox", card, Art + "info-members-box-solar.png");
            InInfo(membersBox, 942f, 116f, 143f, 50f);
            var membersText = Text("Value", membersBox, font, "0/0", 32f);
            membersText.fontSharedMaterial = lunarShadow;
            Box(membersText.rectTransform, 0.06f, 0.94f, 0.08f, 0.92f);

            var score = InfoLine(card, font, "Score", "Pontuação: 0", 64f, 258f, lunarShadow);
            var level = InfoLine(card, font, "Level", "Nível exigido: 0", 64f, 313f, lunarShadow);
            var helps = InfoLine(card, font, "Helps", "Ajudas: 0", 555f, 258f, lunarShadow);
            var access = InfoLine(card, font, "Access", "Tipo de equipe: Aberta", 555f, 313f, lunarShadow);

            var join = SquareButton(card, font, buttonMaterial, "JoinButton", "btn-squared-center-green.png", 540f, 455f, 303f, "Entrar", out var joinText, false, InfoCardW, InfoCardH);
            var status = Text("Status", card, font, "", 26f, TextAlignmentOptions.Center, Color.white);
            status.textWrappingMode = TextWrappingModes.Normal;
            InInfo(status.rectTransform, 540f, 520f, 960f, 40f);

            // --- linha de membro ---
            var row = MemberPiece(content, font, lunarShadow, blackShadow);
            row.gameObject.SetActive(false);

            // --- liga os campos ---
            Set(so, "overlay", overlay.gameObject);
            Set(so, "closeButton", closeButton);
            Set(so, "scroll", scroll);
            Set(so, "card", card.GetComponent<Image>());
            Set(so, "emblemFrame", emblemFrame.GetComponent<Image>());
            Set(so, "emblem", emblemImage);
            Set(so, "nameText", name);
            Set(so, "membersLabel", membersLabel);
            Set(so, "membersBox", membersBox.GetComponent<Image>());
            Set(so, "membersText", membersText);
            Set(so, "scoreText", score);
            Set(so, "helpsText", helps);
            Set(so, "levelText", level);
            Set(so, "accessText", access);
            Set(so, "joinButton", join);
            Set(so, "joinBorder", join.GetComponent<Image>());
            Set(so, "joinText", joinText);
            Set(so, "statusText", status);
            Set(so, "rowTemplate", row);
            Set(so, "rowsParent", content);
            InfoSkin(so.FindProperty("lunar"), "lunar", "emblem-frame-silver.png", "btn-squared-border-silver.png",
                     Hex("ddb9f9"), lunarShadow, Hex("5b158b"), Hex("5b158b"), Hex("b711e0"), Hex("a55ddd"), Hex("a55ddd"), blackShadow, lunarShadow);
            InfoSkin(so.FindProperty("solar"), "solar", "emblem-frame-gold.png", "btn-squared-border.png",
                     Hex("6b0716"), solarShadow, Hex("6b0716"), Hex("740618"), Hex("a3004e"), Hex("ff8207"), Hex("ff8207"), blackShadow, solarMemberShadow);
            so.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return info;
        }

        static void InInfo(RectTransform rt, float cx, float cy, float w, float h) => Place(rt, cx, cy, w, h, 0f, 0f, InfoCardW, InfoCardH);
        static void InMember(RectTransform rt, float cx, float cy, float w, float h) => Place(rt, cx, cy, w, h, 0f, 0f, MemberW, MemberH);

        static TMP_Text InfoLine(RectTransform card, TMP_FontAsset font, string name, string value, float left, float cy, Material material)
        {
            var text = Text(name, card, font, value, 34f, TextAlignmentOptions.MidlineLeft);
            text.fontSharedMaterial = material;
            text.richText = true;
            InInfo(text.rectTransform, left + 235f, cy, 470f, 56f);
            return text;
        }

        static TeamMemberRow MemberPiece(RectTransform content, TMP_FontAsset font, Material lunarShadow, Material blackShadow)
        {
            var row = Flat("MemberTemplate", content, Art + "info-member-card-lunar.png");
            row.GetComponent<Image>().preserveAspect = false;
            row.GetComponent<Image>().raycastTarget = true;
            var rowFitter = row.gameObject.AddComponent<AspectRatioFitter>();
            rowFitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            rowFitter.aspectRatio = MemberW / MemberH;

            // Pattern separado do card (vai poder ser trocado pelo jogador) e a área clara da esquerda por cima dele.
            var pattern = Flat("Pattern", row, Art + "info-pattern-lunar.png");
            pattern.GetComponent<Image>().preserveAspect = false;
            Box(pattern, 11f / MemberW, 1056f / MemberW, 11f / MemberH, 290f / MemberH);
            var left = Flat("Left", row, Art + "info-member-left-lunar.png");
            left.GetComponent<Image>().preserveAspect = false;
            Box(left, 11f / MemberW, 450f / MemberW, 13f / MemberH, 288f / MemberH);

            var avatarBox = Flat("AvatarBox", row, Art + "info-avatar-box-lunar.png");
            InMember(avatarBox, 180f, 95f, 141f, 131f);
            var avatar = New("Avatar", avatarBox);
            var avatarImage = avatar.gameObject.AddComponent<Image>();
            avatarImage.preserveAspect = true; avatarImage.raycastTarget = false;
            Box(avatar, 0.1f, 0.9f, 0.1f, 0.9f);

            var levelLabel = Text("LevelLabel", row, font, "Nível", 26f);
            levelLabel.fontSharedMaterial = blackShadow;
            InMember(levelLabel.rectTransform, 324f, 53f, 160f, 40f);
            var levelValue = Text("LevelValue", row, font, "0", 40f);
            levelValue.fontSharedMaterial = lunarShadow;
            InMember(levelValue.rectTransform, 324f, 100f, 170f, 60f);

            var name = Text("Name", row, font, "Jogador", 38f, TextAlignmentOptions.MidlineLeft);
            InMember(name.rectTransform, 235f, 212f, 380f, 56f);
            var leader = Text("Leader", row, font, "Líder", 26f, TextAlignmentOptions.MidlineLeft);
            InMember(leader.rectTransform, 235f, 250f, 380f, 40f);

            var helpsBox = Flat("HelpsBox", row, Art + "info-helps-box-lunar.png");
            InMember(helpsBox, 888f, 233f, 264f, 64f);
            var helpsIcon = Flat("Icon", helpsBox, Art + "info-helps-icon.png");
            Box(helpsIcon, 0.06f, 0.2f, 0.2f, 0.8f);
            var helpsLabel = Text("Label", helpsBox, font, "Ajudas", 26f);
            helpsLabel.fontSharedMaterial = lunarShadow;
            Box(helpsLabel.rectTransform, 0.22f, 0.74f, 0.1f, 0.9f);
            var helpsValue = Text("Value", helpsBox, font, "0", 30f);
            helpsValue.fontSharedMaterial = blackShadow;
            Box(helpsValue.rectTransform, 0.74f, 0.95f, 0.1f, 0.9f);

            // Medalha por último: fica por cima da borda do card.
            var medal = Flat("Medal", row, Art + "info-medal-gold.png");
            InMember(medal, 38f, 102f, 82f, 96f);
            var rank = Text("Rank", medal, font, "1", 44f);
            rank.fontSharedMaterial = blackShadow;
            Box(rank.rectTransform, 0.08f, 0.92f, 0.12f, 0.88f);

            var member = row.gameObject.AddComponent<TeamMemberRow>();
            var so = new SerializedObject(member);
            Set(so, "card", row.GetComponent<Image>());
            Set(so, "pattern", pattern.GetComponent<Image>());
            Set(so, "left", left.GetComponent<Image>());
            Set(so, "medal", medal.GetComponent<Image>());
            Set(so, "rankText", rank);
            Set(so, "avatarBox", avatarBox.GetComponent<Image>());
            Set(so, "avatar", avatarImage);
            Set(so, "levelLabel", levelLabel);
            Set(so, "levelValue", levelValue);
            Set(so, "nameText", name);
            Set(so, "leaderText", leader);
            Set(so, "helpsBox", helpsBox.GetComponent<Image>());
            Set(so, "helpsLabel", helpsLabel);
            Set(so, "helpsValue", helpsValue);
            Set(so, "medalGold", LoadSprite(Art + "info-medal-gold.png"));
            Set(so, "medalSilver", LoadSprite(Art + "info-medal-silver.png"));
            Set(so, "medalBronze", LoadSprite(Art + "info-medal-bronze.png"));
            so.ApplyModifiedPropertiesWithoutUndo();
            return member;
        }

        static void InfoSkin(SerializedProperty skin, string league, string emblemFrame, string buttonBorder,
                             Color membersLabel, Material mainMaterial, Color valueColor, Color memberName, Color leader,
                             Color levelLabel, Color helpsValue, Material darkShadow, Material memberShadow)
        {
            skin.FindPropertyRelative("card").objectReferenceValue = LoadSprite(Art + "info-card-" + league + ".png");
            skin.FindPropertyRelative("emblemFrame").objectReferenceValue = LoadSprite(Art + emblemFrame);
            skin.FindPropertyRelative("membersBox").objectReferenceValue = LoadSprite(Art + "info-members-box-" + league + ".png");
            skin.FindPropertyRelative("buttonBorder").objectReferenceValue = LoadSprite(Art + buttonBorder);
            skin.FindPropertyRelative("membersLabel").colorValue = membersLabel;
            skin.FindPropertyRelative("mainMaterial").objectReferenceValue = mainMaterial;
            skin.FindPropertyRelative("valueColor").colorValue = valueColor;
            skin.FindPropertyRelative("memberCard").objectReferenceValue = LoadSprite(Art + "info-member-card-" + league + ".png");
            skin.FindPropertyRelative("memberLeft").objectReferenceValue = LoadSprite(Art + "info-member-left-" + league + ".png");
            skin.FindPropertyRelative("pattern").objectReferenceValue = LoadSprite(Art + "info-pattern-" + league + ".png");
            skin.FindPropertyRelative("avatarBox").objectReferenceValue = LoadSprite(Art + "info-avatar-box-" + league + ".png");
            skin.FindPropertyRelative("helpsBox").objectReferenceValue = LoadSprite(Art + "info-helps-box-" + league + ".png");
            skin.FindPropertyRelative("memberName").colorValue = memberName;
            skin.FindPropertyRelative("leader").colorValue = leader;
            skin.FindPropertyRelative("levelLabel").colorValue = levelLabel;
            skin.FindPropertyRelative("helpsValue").colorValue = helpsValue;
            skin.FindPropertyRelative("darkShadowMaterial").objectReferenceValue = darkShadow;
            skin.FindPropertyRelative("memberShadowMaterial").objectReferenceValue = memberShadow;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var color) ? color : Color.white;

        /// Material da LilitaOne com sombra (underlay) na cor pedida: "LilitaOne Sombra <hex>.mat" em Assets/RoyalAves/Fonts.
        static Material ShadowMaterial(TMP_FontAsset font, string hex)
        {
            var path = "Assets/RoyalAves/Fonts/LilitaOne Sombra " + hex + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/RoyalAves/Fonts/LilitaOne Loja Sombra.mat");
            if (source == null) source = font != null ? font.material : null;
            if (source == null) return null;
            material = new Material(source);
            if (font != null) material.SetTexture("_MainTex", font.atlasTexture);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", Hex(hex));
            material.SetFloat("_UnderlayOffsetX", 0f);
            material.SetFloat("_UnderlayOffsetY", -0.7f);
            material.SetFloat("_UnderlayDilate", 0.3f);
            material.SetFloat("_UnderlaySoftness", 0f);
            material.SetFloat("_OutlineWidth", 0f);
            material.SetColor("_FaceColor", Color.white);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // ------------------------------------------------------------------------------------------------
        // Headers das outras telas (ranking, álbum): a mesma barra, puxada um pouco para cima sem redimensionar,
        // com o título mais perto da listra dourada. Pode rodar de novo: parte sempre da posição original.
        // ------------------------------------------------------------------------------------------------

        [MenuItem("Royal Magic/Tela de equipes/Levantar headers das outras telas")]
        static void LiftHeadersMenu()
        {
            const float shift = 60f / MockH;            // 60 px do mock, em fração da tela
            const float titleDrop = 45f / 293f;         // título desce 45 px da barra (293 de altura)
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var home = root.GetComponentInChildren<HomeScreen>(true);
                var content = FindDeep(home.transform, "Content");
                var count = 0;
                foreach (var bar in content.GetComponentsInChildren<RectTransform>(true))
                {
                    if (bar.name != "TopBar") continue;
                    var screen = bar;
                    while (screen.parent != content) screen = (RectTransform)screen.parent;
                    if (screen.name == TeamsScreen.ObjectName) continue;
                    var title = bar.Find("Title") as RectTransform;
                    if (title == null) continue;
                    // Posição original guardada no nome do objeto para a operação ser idempotente.
                    var original = bar.anchorMax.y <= 1f ? bar.anchorMax.y : 1f;
                    bar.anchorMin = new Vector2(bar.anchorMin.x, original + shift);
                    bar.anchorMax = new Vector2(bar.anchorMax.x, original + shift);
                    bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, 0f);
                    var marker = title.Find("OriginalY");
                    float titleY;
                    if (marker == null)
                    {
                        titleY = title.anchorMin.y;
                        var keep = new GameObject("OriginalY", typeof(RectTransform));
                        keep.transform.SetParent(title, false);
                        ((RectTransform)keep.transform).anchoredPosition = new Vector2(titleY, 0f);
                        keep.SetActive(false);
                    }
                    else titleY = ((RectTransform)marker).anchoredPosition.x;
                    title.anchorMin = new Vector2(title.anchorMin.x, titleY - titleDrop);
                    title.anchorMax = new Vector2(title.anchorMax.x, titleY - titleDrop);
                    title.anchoredPosition = new Vector2(title.anchoredPosition.x, 0f);
                    count++;
                    Debug.Log("Royal Magic: header levantado em " + screen.name);
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Royal Magic: " + count + " header(s) ajustado(s).");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ------------------------------------------------------------------------------------------------
        // Título da loja por idioma (Loja / Shop), na mesma imagem que a tela já usa.
        // ------------------------------------------------------------------------------------------------

        [MenuItem("Royal Magic/Tela de equipes/Título da loja por idioma")]
        static void ShopTitleMenu()
        {
            const string shopPrefab = "Assets/Royal Postman Art/Resources/UI/ShopScreen.prefab";
            const string shopArt = "Assets/Royal Postman Art/Screens/Shop/Pngs/";
            var root = PrefabUtility.LoadPrefabContents(shopPrefab);
            try
            {
                Image title = null;
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                    if (image.sprite != null && image.sprite.name == "title_shop") { title = image; break; }
                if (title == null) throw new System.Exception("não achei a imagem com o sprite title_shop no ShopScreen.prefab");
                var localized = title.GetComponent<LocalizedImage>();
                if (localized == null) localized = title.gameObject.AddComponent<LocalizedImage>();
                localized.SetSprite(GameLanguage.Portuguese, LoadSprite(shopArt + "title_PT.png"));
                localized.SetSprite(GameLanguage.English, LoadSprite(shopArt + "title_EN.png"));
                title.preserveAspect = true;
                PrefabUtility.SaveAsPrefabAsset(root, shopPrefab);
                Debug.Log("Royal Magic: título da loja localizado em " + title.transform.name);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// Linha "texto + ícone" do bloqueio: o texto termina perto do centro e o ícone fica logo à direita.
        /// A posição da linha é do LockedTeamsLayout; aqui só o conteúdo.
        static TMP_Text RewardLine(RectTransform panel, TMP_FontAsset font, Material material, string name, string value, string iconFile)
        {
            var row = New(name, panel);
            var text = Text("Text", row, font, value, 56f, TextAlignmentOptions.MidlineRight, Color.white);
            if (material != null) text.fontSharedMaterial = material;
            Box(text.rectTransform, 0f, 0.58f, 0f, 1f);
            var icon = Flat("Icon", row, Art + iconFile);
            Box(icon, 0.6f, 0.6f + 0.09f, 0f, 1f);
            var iconShadow = icon.gameObject.AddComponent<Shadow>();   // sombra leve no ícone
            iconShadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            iconShadow.effectDistance = new Vector2(4f, -5f);
            return text;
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
        static void InCard(RectTransform rt, float cx, float cy, float w, float h) => Place(rt, cx, cy, w, h, CardL, CardMockT, CardW, CardH);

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
        const string ShineMaterialPath = "Assets/RoyalAves/Art/UI/Shaders/BorderShine.mat";

        /// Material do brilho da moldura (shader Royal Magic/UI/Border Shine); cria o asset na primeira vez.
        static Material ShineMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ShineMaterialPath);
            if (material != null) return material;
            var shader = Shader.Find(BorderShine.ShaderName);
            if (shader == null) { Debug.LogWarning("Royal Magic: não achei o shader " + BorderShine.ShaderName); return null; }
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, ShineMaterialPath);
            return material;
        }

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
