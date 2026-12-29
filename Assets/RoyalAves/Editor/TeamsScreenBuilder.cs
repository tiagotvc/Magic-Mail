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
        const float CardW = 1075f, CardH = 1285f, CardL = 2f, CardT = 351f;
        // As peças do formulário foram medidas no mock com o card no topo 340; InCard converte a partir daí.
        const float CardMockT = 339f;
        // Base das abas (tabs-base 1080x174, encostada embaixo das abas: guarda a busca na aba Procurar) e topo da lista.
        // Arte nova: tabs-base 1080x73 com o topo em BandTop; a busca da aba Procurar fica logo abaixo dela (SearchRowCy).
        const float BandTop = 265f, BandH = 73f, BandCy = BandTop + BandH / 2f, SearchRowCy = 326f, ListTop = 391f, SearchBandH = 126f;
        // A aba escolhida (por cima da base) desce até as laterais douradas encostarem na listra do topo da base e o pé creme
        // entrar no corpo dela; a aba inativa fica ATRÁS da base e só mostra o que sobe acima da listra.
        // Arte nova (418x121): as duas abas descem 36 px para dentro da base, o pe roxo delas se funde com ela.
        const float TabSelectedOverlap = 41f, TabIdleOverlap = 41f;
        // Header no tamanho normal das telas (a barra do ranking, 1218x293 -> 260 de altura no mock, subida 30): aparecem 230, com a listra dourada visível acima das abas.
        const float HeaderBarH = 350f, HeaderLift = 20f, HeaderH = 230f, HeaderTitleCy = 135f;
        // Header padrão novo (header-standard.png, 1080x280, faixa dourada embaixo): usado na ficha da equipe e no bloqueio.
        const float InfoHeaderH = 280f, InfoTitleCy = 160f;
        // Lista: margens em px do mock e a escala aproximada do mock para unidades do canvas (1536 de referência).
        const float RowSide = 5f, RowGap = 9f, RowGapTop = 13f, UiScale = 1536f / MockW;

        // Textos da tela de criação: brancos com a sombra 30043e; só o texto dentro dos inputs (e o valor dos seletores) é roxo escuro.
        static readonly Color LabelColor = Color.white;
        static readonly Color PlaceholderColor = new Color32(200, 145, 240, 255);
        static readonly Color InputTextColor = new Color32(59, 23, 102, 255);
        // Barra de busca (arte antiga, marrom).
        static readonly Color SearchPlaceholderColor = new Color32(196, 150, 110, 255);
        static readonly Color SearchTextColor = new Color32(104, 58, 20, 255);
        const string TextShadowHex = "30043e";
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
            RebuildNow(true);
        }

        /// Refaz a tela sem perguntar (usado por scripts). Faz o backup antes.
        public static void RebuildNow(bool showDialog)
        {
            Backup();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var message = Build(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Royal Magic: " + message);
                if (showDialog) EditorUtility.DisplayDialog("Tela de equipes", message, "OK");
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

            EmblemAtlasSlicer.Ensure();   // os sprites dos emblemas precisam ser assets para o prefab guardar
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
            var tabsBaseSearch = Flat("TabsBaseSearch", page, Art + "tabs-base-search.png");   // mais grossa: guarda o campo e o botão da busca
            tabsBaseSearch.GetComponent<Image>().preserveAspect = false;
            Place(tabsBaseSearch, 540f, BandTop + SearchBandH / 2f, MockW, SearchBandH, 0f, 0f, MockW, MockH);
            var searchTab = TabPiece(page, tabsIdle, font, "TabSearch", 330f, "Pesquisar", "Search");
            var createTab = TabPiece(page, tabsIdle, font, "TabCreate", 762f, "Criar", "Create");

            // ---------- card ----------
            var card = Flat("Card", page, Art + "card-base.png");
            Place(card, CardL + CardW / 2f, CardT + CardH / 2f, CardW, CardH, 0f, 0f, MockW, MockH);

            // --- aba Procurar: barra de busca na base das abas e a lista de equipes rolando por baixo ---
            var searchPanel = New("SearchPanel", page);
            Stretch(searchPanel);
            var searchInput = Input(searchPanel, font, "SearchInput", Art + "search-input.png", 358f, SearchRowCy, 515f, 79f,
                                    "Digite o nome da Equipe...", false, GuildNameMax(), out var searchPlaceholder, true);
            ((RectTransform)searchInput.textViewport).anchorMax = new Vector2(0.86f, ((RectTransform)searchInput.textViewport).anchorMax.y);
            var clear = Flat("Clear", searchInput.transform, Art + "search-clear.png");
            Box(clear, 1f - 0.035f - 46f / 515f, 1f - 0.035f, 0.5f - 23f / 79f, 0.5f + 23f / 79f);
            clear.GetComponent<Image>().raycastTarget = true;
            var clearButton = clear.gameObject.AddComponent<Button>();
            clearButton.transition = Selectable.Transition.None;
            clearButton.targetGraphic = clear.GetComponent<Image>();
            var search = RoundButton(searchPanel, font, "SearchButton", "btn-round-center-orange.png", 846f, SearchRowCy, 232f, 96f,
                                     "Pesquisar", 46f, out var searchButtonText, MockW, MockH);
            searchButtonText.enableAutoSizing = true; searchButtonText.fontSizeMin = 30f; searchButtonText.fontSizeMax = 46f;
            var searchShadow = ShadowMaterial(font, TextShadowHex);
            if (searchShadow != null) searchButtonText.fontSharedMaterial = searchShadow;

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
            AddMockRows(rowTemplate, listContent);

            var searchMessage = Text("Message", searchPanel, font, "", 40f, TextAlignmentOptions.Center, Color.white);
            searchMessage.textWrappingMode = TextWrappingModes.Normal;
            Place(searchMessage.rectTransform, 540f, ListTop + 120f, 900f, 160f, 0f, 0f, MockW, MockH);
            searchMessage.gameObject.SetActive(false);

            // --- aba Criar: o formulário do mock ---
            var createPanel = New("CreatePanel", card);
            Stretch(createPanel);

            // Medidas tiradas do mock da tela de criação (coordenadas absolutas do mock 1080x1975; InCard converte).
            // Layout v2 (mock refeito no Photoshop): todas as peças no tamanho exportado, 1 px da arte = 1 unidade do mock.
            var nameLabel = Label(createPanel, font, "NameLabel", "Nome da\nEquipe:", 470f);
            var nameInput = Input(createPanel, font, "NameInput", Art + "input-name.png", 684f, 477f, 519f, 106f,
                                  "Digite o nome da equipe...", false, GuildNameMax(), out var namePlaceholder);

            var emblemLabel = Label(createPanel, font, "EmblemLabel", "Emblema da\nEquipe:", 639f);
            // O emblema escolhido já vem montado (borda da liga + miolo + símbolo), em 125x118 no mock.
            var emblem = New("Emblem", createPanel);
            var emblemImage = emblem.gameObject.AddComponent<Image>();
            emblemImage.preserveAspect = true;
            emblemImage.raycastTarget = false;
            emblemImage.sprite = EmblemCatalog.Get(0, false);   // para não aparecer um quadrado branco
            SoftShadow(emblemImage);
            InCard(emblem, 556f, 635f, 125f, 118f);
            var choose = RoundButton(createPanel, font, "ChooseButton", "btn-round-center-orange.png",
                                     815f, 638f, 260f, 121f, "Procurar", 58f, out var chooseText);
            var formShadow = ShadowMaterial(font, TextShadowHex);
            if (formShadow != null) chooseText.fontSharedMaterial = formShadow;

            var descriptionLabel = Label(createPanel, font, "DescriptionLabel", "Descrição da\nEquipe:", 788f);
            var descriptionInput = Input(createPanel, font, "DescriptionInput", Art + "input-description.png", 684f, 859f, 519f, 224f,
                                         "Digite a descrição da equipe...", true, GuildDescriptionMax(), out var descriptionPlaceholder);

            var levelLabel = Label(createPanel, font, "LevelLabel", "Nível\nObrigatório:", 1069f);
            var level = StepperPiece(createPanel, font, null, "LevelStepper", 1072f, "0");
            var leagueLabel = Label(createPanel, font, "LeagueLabel", "Tipo de\nLiga:", 1223f);
            var league = StepperPiece(createPanel, font, null, "LeagueStepper", 1226f, "Lunar");
            TMP_Text accessLabel = null;
            StepperBits access = null;   // o mock não tem Tipo de Equipe
            var leagueRadios = new RadioBits[0];   // a liga voltou a ser seletor com setas

            var create = RoundButton(createPanel, font, "CreateButton", "Assets/Royal Postman Art/Screens/Modal/button_center.png",
                                     561f, 1417f, 350f, 156f, "Criar", 64f, out var createText);
            if (formShadow != null) createText.fontSharedMaterial = formShadow;
            // O mock mostra o preço ao lado do "Criar": o texto do botão sobe para a esquerda e o custo fica à direita.
            var createRow = (RectTransform)createText.transform.parent;   // "Criar", moeda e custo lado a lado, centrados no miolo
            var rowLayout = createRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.spacing = 12f;
            rowLayout.childControlWidth = true; rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false; rowLayout.childForceExpandHeight = false;
            rowLayout.padding = new RectOffset(6, 6, 6, 6);
            createText.textWrappingMode = TextWrappingModes.NoWrap;
            var coin = Flat("Coin", createRow, "Assets/Royal Postman Art/Screens/Modal/coin.png");
            var coinSize = coin.gameObject.AddComponent<LayoutElement>();
            coinSize.preferredWidth = 58f; coinSize.preferredHeight = 58f;
            var createCost = Text("Cost", createRow, font, "100", 64f, TextAlignmentOptions.Midline, Color.white);
            createCost.enableAutoSizing = false; createCost.fontSize = 64f; createCost.raycastTarget = false;
            createCost.textWrappingMode = TextWrappingModes.NoWrap;
            if (formShadow != null) createCost.fontSharedMaterial = formShadow;
            var status = Text("Status", createPanel, font, "", 34f, TextAlignmentOptions.Center, new Color(0.42f, 0.25f, 0.12f));
            status.textWrappingMode = TextWrappingModes.Normal;
            InCard(status.rectTransform, 540f, 1303f, 900f, 40f);

            // --- bloqueio por fase: abas e card somem; entra a arte dos heróis, o VS e os textos. O painel fica fora
            // da página (cobre a tela inteira) e o LockedTeamsLayout distribui as peças pela altura real do aparelho:
            // header no topo, menu de baixo reservado e a arte crescendo para preencher o meio. ---
            var lockPanel = New("LockPanel", screen);
            Stretch(lockPanel);
            var lockCatcher = lockPanel.gameObject.AddComponent<Image>();
            lockCatcher.color = new Color(1f, 1f, 1f, 0f);
            lockCatcher.raycastTarget = true; // engole os toques no mapa
            var lockBar = Flat("TopBar", lockPanel, Art + "header-standard.png");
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
            var chat = BuildChat(page, font, buttonMaterial);   // a conversa da equipe fica por baixo da ficha
            var info = BuildInfo(page, font, buttonMaterial);
            var tabButton = FindDeep(home.transform, TeamsTab);
            var footer = tabButton != null ? tabButton.parent : null;
            { var chatSo = new SerializedObject(chat); chatSo.FindProperty("footer").objectReferenceValue = footer as RectTransform; chatSo.ApplyModifiedPropertiesWithoutUndo(); }

            var emblemPicker = BuildEmblemModal(screen, font);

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
            Set(so, "emblemPicker", emblemPicker);
            WireStepper(so.FindProperty("levelStepper"), level);
            WireStepper(so.FindProperty("accessStepper"), access);
            WireStepper(so.FindProperty("leagueStepper"), league);
            WireRadios(so.FindProperty("leagueRadios"), leagueRadios);
            Set(so, "createButton", create);
            Set(so, "createText", createText);
            Set(so, "createCostText", createCost);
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
            hidden.arraySize = 6;
            hidden.GetArrayElementAtIndex(5).objectReferenceValue = tabsBaseSearch.gameObject;
            Set(so, "searchBase", tabsBaseSearch.gameObject);
            Set(so, "createBase", tabsBase.gameObject);
            Set(so, "formCard", card.gameObject);
            hidden.GetArrayElementAtIndex(0).objectReferenceValue = searchTab.button.gameObject;
            hidden.GetArrayElementAtIndex(1).objectReferenceValue = createTab.button.gameObject;
            hidden.GetArrayElementAtIndex(2).objectReferenceValue = tabsBase.gameObject;
            hidden.GetArrayElementAtIndex(3).objectReferenceValue = card.gameObject;
            hidden.GetArrayElementAtIndex(4).objectReferenceValue = searchPanel.gameObject;
            Set(so, "infoScreen", info);
            Set(so, "chat", chat);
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
            const float W = 418f, H = 121f, Bottom = BandTop + TabSelectedOverlap;
            var box = New(name, page);
            Place(box, centerX, Bottom - H / 2f, W, H, 0f, 0f, MockW, MockH);

            var selected = Flat("Selected", box, Art + "tab-selected.png");
            Stretch(selected);
            // A inativa (330x122) fica junto das outras inativas, antes da base: a base cobre o pe dela.
            const float IdleW = 418f, IdleH = 122f, IdleBottom = BandTop + TabIdleOverlap;
            var unselected = Flat(name + "Idle", idleParent, Art + "tab-not-selected.png");
            Place(unselected, centerX, IdleBottom - IdleH / 2f, IdleW, IdleH, 0f, 0f, MockW, MockH);

            var label = Text("Label", box, font, pt, 64f);
            label.enableAutoSizing = false;
            label.fontSize = 64f;
            var tabShadow = ShadowMaterial(font, TextShadowHex);
            if (tabShadow != null) label.fontSharedMaterial = tabShadow;
            Box(label.rectTransform, 0.04f, 0.96f, 0.10f, 0.58f);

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
            var text = Text(name, panel, font, value, 55f, TextAlignmentOptions.MidlineLeft, LabelColor);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = false;
            text.fontSize = 55f;
            var shadow = ShadowMaterial(font, TextShadowHex);
            if (shadow != null) text.fontSharedMaterial = shadow;
            InCard(text.rectTransform, 255f, centerY, 320f, 130f);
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
            if (!inPage) image.preserveAspect = false;
            image.raycastTarget = true;

            var fs = inPage ? 44f : 36f;
            var area = New("Text Area", box);
            if (inPage) Box(area, 0.05f, 0.95f, 0.14f, 0.86f); else Box(area, 0.06f, 0.94f, multiline ? 0.12f : 0.22f, multiline ? 0.88f : 0.78f);
            area.gameObject.AddComponent<RectMask2D>();

            var ph = Text("Placeholder", area, font, placeholderText, 34f, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft, PlaceholderColor);
            ph.enableAutoSizing = false; ph.fontSize = fs;
            ph.textWrappingMode = multiline ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            Stretch(ph.rectTransform);

            var text = Text("Text", area, font, "", 34f, multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft, InputTextColor);
            text.enableAutoSizing = false; text.fontSize = fs;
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
            field.pointSize = fs;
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
                                   bool inPage = false, float frameW = 0f, float frameH = 0f, float stretchH = 1f)
        {
            const float BorderW = 923f, BorderH = 380f;
            var border = Flat(name, panel, Art + "btn-squared-border.png");
            var h = w * BorderH / BorderW * stretchH;
            border.GetComponent<Image>().preserveAspect = false;   // a borda estica junto com o miolo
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
            popSo.FindProperty("pressedScale").floatValue = 0.93f;
            popSo.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        /// Linha da lista (1043x209 no mock): card, moldura + emblema, nome, capacidade e o botão "Info da Equipe".
        /// A altura vem do AspectRatioFitter; o VerticalLayoutGroup do Content só cuida da largura.
        static TeamRow RowPiece(RectTransform content, TMP_FontAsset font, Material material)
        {
            const float W = 1070f, H = 191f;
            var row = Flat("RowTemplate", content, Art + "search-card-silver.png");
            var rowImage = row.GetComponent<Image>();
            rowImage.preserveAspect = false;
            rowImage.raycastTarget = true;
            var rowFitter = row.gameObject.AddComponent<AspectRatioFitter>();
            rowFitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            rowFitter.aspectRatio = W / H;

            var emblem = New("Emblem", row);   // o emblema do catálogo já traz a borda da liga
            var emblemImage = emblem.gameObject.AddComponent<Image>();
            emblemImage.preserveAspect = true;
            emblemImage.raycastTarget = false;
            Place(emblem, 106f, 95f, 125f, 116f, 0f, 0f, W, H);
            SoftShadow(emblemImage);

            var name = Text("Name", row, font, "Equipe", 46f, TextAlignmentOptions.MidlineLeft, SilverNameColor);
            name.textWrappingMode = TextWrappingModes.NoWrap; name.overflowMode = TextOverflowModes.Ellipsis;
            Place(name.rectTransform, 360f, 96f, 340f, 90f, 0f, 0f, W, H);

            var capacityLabel = Text("CapacityLabel", row, font, "Membros", 30f, TextAlignmentOptions.Center, SilverLabelColor);
            Place(capacityLabel.rectTransform, 623f, 66f, 230f, 40f, 0f, 0f, W, H);
            var capacityBox = Flat("CapacityBox", row, Art + "search-members-silver.png");
            Place(capacityBox, 623f, 116f, 160f, 65f, 0f, 0f, W, H);
            var membersIcon = Flat("MembersIcon", row, Art + "info-members-icon.png");   // metade dentro, metade fora do container
            Place(membersIcon, 531f, 116f, 68f, 58f, 0f, 0f, W, H);
            var capacity = Text("Value", capacityBox, font, "0/0", 40f, TextAlignmentOptions.Center, SilverNameColor);
            var capacityShadow = ShadowMaterial(font, TextShadowHex);
            if (capacityShadow != null) capacity.fontSharedMaterial = capacityShadow;
            Box(capacity.rectTransform, 0.02f, 0.98f, 0.08f, 0.92f);   // centrado no container

            var info = SquareButton(row, font, material, "InfoButton", "btn-round-center-orange.png", 901f, 96f, 231f, "Ver Equipe", out var infoText, false, W, H, 1.18f);
            infoText.enableAutoSizing = true; infoText.fontSizeMin = 28f; infoText.fontSizeMax = 46f; infoText.fontSize = 46f;
            var infoShadow = ShadowMaterial(font, TextShadowHex);
            if (infoShadow != null) infoText.fontSharedMaterial = infoShadow;

            var teamRow = row.gameObject.AddComponent<TeamRow>();
            var so = new SerializedObject(teamRow);
            Set(so, "card", rowImage);
                        Set(so, "emblem", emblemImage);
            Set(so, "nameText", name);
            Set(so, "capacityLabel", capacityLabel);
            Set(so, "capacityBox", capacityBox.GetComponent<Image>());
            Set(so, "capacityText", capacity);
            Set(so, "infoButton", info);
            Set(so, "infoBorder", info.GetComponent<Image>());
            Set(so, "infoText", infoText);
            Skin(so.FindProperty("silver"), "search-card-silver.png", "", "search-members-silver.png", "btn-squared-border-silver.png", SilverNameColor, SilverLabelColor, SilverNameColor);
            Skin(so.FindProperty("gold"), "search-card-gold.png", "", "search-members-gold.png", "btn-squared-border.png", GoldNameColor, GoldLabelColor, Color.white);
            so.ApplyModifiedPropertiesWithoutUndo();
            return teamRow;
        }

        /// Cards de exemplo no prefab (o TeamsScreen apaga os "Mock_*" ao iniciar): 3 solares e 3 lunares.
        static void AddMockRows(TeamRow template, RectTransform content)
        {
            var samples = new[] {
                ("Azaleia", 30, 0, 1), ("Lua de Prata", 12, 1, 0), ("Sol Nascente", 48, 2, 1),
                ("Noite Escura", 7, 3, 0), ("Girassol", 50, 4, 1), ("Estrela do Norte", 21, 5, 0) };
            for (var i = 0; i < samples.Length; i++)
            {
                var s = samples[i];
                var guild = new RoyalAves.Guilds.Guild { name = s.Item1, capacity = 50, emblem = s.Item3 * 4 + (i % 4), league = s.Item4 };
                for (var m = 0; m < s.Item2; m++) guild.members.Add(new RoyalAves.Guilds.GuildMember());
                var row = Object.Instantiate(template, content);
                row.name = "Mock_" + (i + 1);
                row.gameObject.SetActive(true);
                var golden = s.Item4 == 1;
                row.Show(guild, golden, EmblemCatalog.Get(guild.emblem, golden), true);
            }
        }

        static void Skin(SerializedProperty skin, string card, string frame, string capacity, string border, Color name, Color label, Color value)
        {
            skin.FindPropertyRelative("card").objectReferenceValue = LoadSprite(Art + card);
            skin.FindPropertyRelative("emblemFrame").objectReferenceValue = string.IsNullOrEmpty(frame) ? null : LoadSprite(Art + frame);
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

            // Header normal com a faixa dourada (o mesmo do bloqueio), por cima do header com abas da tela de equipes.
            var infoBar = Flat("TopBar", root, Art + "header-standard.png");
            infoBar.GetComponent<Image>().preserveAspect = false;
            infoBar.GetComponent<Image>().raycastTarget = true;
            Place(infoBar, 540f, InfoHeaderH / 2f, MockW, InfoHeaderH, 0f, 0f, MockW, MockH);
            var infoTitle = Flat("Title", root, Art + "title-pt.png");
            Place(infoTitle, 540f, InfoTitleCy, 279f, 77f, 0f, 0f, MockW, MockH);
            var infoTitleLocalized = infoTitle.gameObject.AddComponent<LocalizedImage>();
            infoTitleLocalized.SetSprite(GameLanguage.Portuguese, LoadSprite(Art + "title-pt.png"));
            infoTitleLocalized.SetSprite(GameLanguage.English, LoadSprite(Art + "title-en.png"));

            // Fundo preto a 80%: do fim do header até bem abaixo da página (telas mais altas).
            var overlay = New("Overlay", root);
            overlay.anchorMin = new Vector2(0f, -0.5f); overlay.anchorMax = new Vector2(1f, 1f - InfoHeaderH / MockH);
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            var overlayImage = overlay.gameObject.AddComponent<Image>();
            overlayImage.color = new Color(0f, 0f, 0f, 0.8f);
            overlayImage.raycastTarget = true;

            var close = (RectTransform)((GameObject)PrefabUtility.InstantiatePrefab(RoyalAves.EditorTools.CloseButtonPrefab.GetOrCreate(), root)).transform;   // prefab CloseButton
            Place(close, 968f, 140f, 118f, 113f, 0f, 0f, MockW, MockH);
            var closeButton = close.GetComponent<Button>();

            // Rolagem: card grande + membros.
            var scrollArea = New("Scroll", root);
            Place(scrollArea, 540f, (InfoHeaderH + 45f + MockH) / 2f, MockW, MockH - InfoHeaderH - 45f, 0f, 0f, MockW, MockH);
            scrollArea.anchorMin = new Vector2(scrollArea.anchorMin.x, -0.5f);   // a rolagem usa a altura toda do aparelho, até o pé da tela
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
            var formShadow = ShadowMaterial(font, TextShadowHex);   // a mesma sombra dos textos do formulário de criar

            // --- card grande ---
            // O card fica fixo no alto (filho da tela, por cima da rolagem); os membros passam por trás dele.
            var card = Flat("Card", root, Art + "info-card-solar.png");
            var cardTop = 1f - (InfoHeaderH + 45f) / MockH;
            card.anchorMin = new Vector2(0f, cardTop); card.anchorMax = new Vector2(1f, cardTop);
            card.pivot = new Vector2(0.5f, 1f);
            card.offsetMin = card.offsetMax = Vector2.zero;
            card.GetComponent<Image>().preserveAspect = false;
            card.GetComponent<Image>().raycastTarget = true;
            var cardFitter = card.gameObject.AddComponent<AspectRatioFitter>();
            cardFitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            cardFitter.aspectRatio = InfoCardW / InfoCardH;

            var emblem = New("Emblem", card);   // o emblema do catálogo já traz a borda da liga; fica dentro do cabeçalho, acima da divisória
            var emblemImage = emblem.gameObject.AddComponent<Image>();
            emblemImage.preserveAspect = true; emblemImage.raycastTarget = false;
            emblemImage.sprite = EmblemCatalog.Get(0, true);
            SoftShadow(emblemImage);
            InInfo(emblem, 84f, 74f, 92f, 92f);

            var name = Text("Name", card, font, "Equipe", 58f, TextAlignmentOptions.MidlineLeft);
            name.fontSharedMaterial = formShadow;
            InInfo(name.rectTransform, 415f, 72f, 500f, 90f);

            var membersLabel = Text("MembersLabel", card, font, "Membros", 30f);   // mesmo estilo da lista: rótulo, container e ícone saindo pela esquerda
            membersLabel.fontSharedMaterial = formShadow;
            InInfo(membersLabel.rectTransform, 940f, 30f, 230f, 40f);
            var membersBox = Flat("MembersBox", card, Art + "search-members-gold.png");
            InInfo(membersBox, 940f, 88f, 160f, 65f);
            var membersIcon = Flat("MembersIcon", card, Art + "info-members-icon.png");
            InInfo(membersIcon, 848f, 88f, 68f, 58f);
            var membersText = Text("Value", membersBox, font, "0/0", 40f);
            membersText.fontSharedMaterial = formShadow;
            Box(membersText.rectTransform, 0.02f, 0.98f, 0.08f, 0.92f);

            var score = InfoLine(card, font, "Score", "Pontuação: 0", 64f, 243f, formShadow);
            var level = InfoLine(card, font, "Level", "Nível exigido: 0", 64f, 303f, formShadow);
            var helps = InfoLine(card, font, "Helps", "Ajudas: 0", 555f, 243f, formShadow);
            var access = InfoLine(card, font, "Access", "Tipo de equipe: Aberta", 555f, 303f, formShadow);

            var join = RoundButton(card, font, "JoinButton", "Assets/Royal Postman Art/Screens/Modal/button_center.png", 540f, 455f, 330f, 130f,
                                  "Entrar", 60f, out var joinText, InfoCardW, InfoCardH);
            joinText.fontSharedMaterial = formShadow;
            joinText.enableAutoSizing = true; joinText.fontSizeMin = 30f; joinText.fontSizeMax = 60f;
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
            Set(so, "joinBorder", join.transform.Find("Ring").GetComponent<Image>());   // o anel troca por liga (prata na Lunar)
                        Set(so, "joinText", joinText);
            Set(so, "statusText", status);
            Set(so, "rowTemplate", row);
            Set(so, "rowsParent", content);
            InfoSkin(so.FindProperty("lunar"), "lunar", "emblem-frame-silver.png", "btn-silver-ring.png",
                     Color.white, formShadow, Color.white, Hex("5b158b"), Hex("b711e0"), Hex("a55ddd"), Hex("a55ddd"), blackShadow, lunarShadow);
            InfoSkin(so.FindProperty("solar"), "solar", "emblem-frame-gold.png", "btn-gold-ring.png",
                     Color.white, formShadow, Color.white, Hex("740618"), Hex("a3004e"), Hex("ff8207"), Hex("ff8207"), blackShadow, solarMemberShadow);
            so.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return info;
        }

        // ---------- equipe ativa: card fixo no alto, conversa rolando por trás, botões fixos embaixo ----------

        const float ChatCardCy = 392f, ChatButtonsCy = 1526f, ChatScrollTop = 300f;

        static TeamChatScreen BuildChat(RectTransform page, TMP_FontAsset font, Material buttonMaterial)
        {
            const float W = 1070f, H = 191f;
            var root = New("Chat", page);
            Stretch(root);
            var chat = root.gameObject.AddComponent<TeamChatScreen>();
            var so = new SerializedObject(chat);
            var formShadow = ShadowMaterial(font, TextShadowHex);

            var background = New("Background", root);
            background.anchorMin = new Vector2(0f, -0.5f); background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = new Color(1f, 1f, 1f, 0f);
            backgroundImage.raycastTarget = true;   // segura os toques na tela de baixo
            background.gameObject.AddComponent<RectMask2D>();
            // A arte (1080x1980) nunca estica: entra na largura e repete para baixo, a segunda espelhada para emendar sem corte.
            background.gameObject.AddComponent<TiledBackground>();   // posiciona os blocos (altura pela proporção da arte)
            for (var tile = 0; tile < 3; tile++)
            {
                var piece = New("Tile" + tile, background);
                var raw = piece.gameObject.AddComponent<RawImage>();   // o recorte e o espelho vêm do TiledBackground (uvRect)
                var sprite = LoadSprite(Art + "chat-background.png");
                raw.texture = sprite != null ? sprite.texture : null;
                raw.raycastTarget = false;
            }

            // Conversa: ocupa do header até o fim da página; o card e os botões ficam por cima dela.
            var scrollArea = New("Scroll", root);
            Place(scrollArea, 540f, (ChatScrollTop + MockH) / 2f, MockW, MockH - ChatScrollTop, 0f, 0f, MockW, MockH);
            scrollArea.gameObject.AddComponent<RectMask2D>();
            var catcher = scrollArea.gameObject.AddComponent<Image>();
            catcher.color = new Color(1f, 1f, 1f, 0f);
            catcher.raycastTarget = true;
            var content = New("Content", scrollArea);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true; layout.childForceExpandWidth = true;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.viewport = scrollArea;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f; scroll.inertia = true; scroll.decelerationRate = 0.135f; scroll.scrollSensitivity = 30f;

            // Card da equipe (fixo, por cima das mensagens).
            var topCard = Flat("TopCard", root, Art + "chat-top-card.png");
            var topCardImage = topCard.GetComponent<Image>();
            topCardImage.preserveAspect = false; topCardImage.raycastTarget = true;
            Place(topCard, 540f, ChatCardCy, W, H, 0f, 0f, MockW, MockH);
            var emblem = New("Emblem", topCard);
            var emblemImage = emblem.gameObject.AddComponent<Image>();
            emblemImage.preserveAspect = true; emblemImage.raycastTarget = false;
            emblemImage.sprite = EmblemCatalog.Get(0, false);
            Place(emblem, 106f, 95f, 125f, 116f, 0f, 0f, W, H);
            SoftShadow(emblemImage);
            var name = Text("Name", topCard, font, "Equipe", 84f, TextAlignmentOptions.MidlineLeft, new Color32(59, 23, 102, 255));
            name.overflowMode = TextOverflowModes.Ellipsis;
            Place(name.rectTransform, 480f, 96f, 560f, 120f, 0f, 0f, W, H);   // do emblema até o botão Info
            var plain = PlainMaterial(font);   // nome sem sombra nem contorno
            if (plain != null) name.fontSharedMaterial = plain;
            var info = SquareButton(topCard, font, buttonMaterial, "InfoButton", "btn-round-center-orange.png", 901f, 96f, 231f, "Info da Equipe", out var infoText, false, W, H, 1.18f);
            infoText.enableAutoSizing = true; infoText.fontSizeMin = 24f; infoText.fontSizeMax = 44f; infoText.fontSize = 44f;
            if (formShadow != null) infoText.fontSharedMaterial = formShadow;

            // Header padrão com o título (por cima do topo da conversa).
            var bar = Flat("TopBar", root, Art + "header-standard.png");
            bar.GetComponent<Image>().preserveAspect = false;
            bar.GetComponent<Image>().raycastTarget = true;
            Place(bar, 540f, InfoHeaderH / 2f, MockW, InfoHeaderH, 0f, 0f, MockW, MockH);
            var title = Flat("Title", root, Art + "title-pt.png");
            Place(title, 540f, InfoTitleCy, 279f, 77f, 0f, 0f, MockW, MockH);
            var titleLocalized = title.gameObject.AddComponent<LocalizedImage>();
            titleLocalized.SetSprite(GameLanguage.Portuguese, LoadSprite(Art + "title-pt.png"));
            titleLocalized.SetSprite(GameLanguage.English, LoadSprite(Art + "title-en.png"));

            // Botões de baixo (fixos). A borda é prateada na liga Lunar e dourada na Solar (o script troca).
            var bottomBar = New("BottomBar", root);   // acompanha o menu de baixo (o TeamChatScreen posiciona)
            Stretch(bottomBar);
            var request = RoundButton(bottomBar, font, "RequestButton", "chat-help-green.png", 229f, ChatButtonsCy, 394f, 162f, "Pedir Vidas", 56f, out var requestText, MockW, MockH, -1f);
            var requestCenter = (RectTransform)requestText.transform.parent;
            var heartIcon = Flat("Heart", requestCenter, Art + "icon-life.png");
            Box(heartIcon, 0.03f, 0.33f, 0.1f, 0.9f);
            Box(requestText.rectTransform, 0.33f, 0.96f, 0.1f, 0.88f);
            var message = RoundButton(bottomBar, font, "MessageButton", "chat-btn-blue.png", 841f, ChatButtonsCy, 370f, 160f, "Mensagem", 56f, out var messageText, MockW, MockH, -1f);
            foreach (var label in new[] { requestText, messageText })
            {
                label.enableAutoSizing = true; label.fontSizeMin = 24f; label.fontSizeMax = 56f; label.fontSize = 56f;
                if (formShadow != null) label.fontSharedMaterial = formShadow;
            }

            var toast = Text("Toast", bottomBar, font, "", 38f, TextAlignmentOptions.Center, Color.white);
            toast.textWrappingMode = TextWrappingModes.Normal;
            if (formShadow != null) toast.fontSharedMaterial = formShadow;
            Place(toast.rectTransform, 540f, 1404f, 940f, 70f, 0f, 0f, MockW, MockH);
            toast.gameObject.SetActive(false);

            // Barra de escrever: aparece no lugar dos botões (e sobe junto com o teclado do celular).
            var composer = New("Composer", bottomBar);
            Stretch(composer);
            var strip = New("Strip", composer);
            Place(strip, 540f, (1420f + MockH) / 2f + 100f, MockW, MockH - 1420f + 200f, 0f, 0f, MockW, MockH);
            var stripImage = strip.gameObject.AddComponent<Image>();
            stripImage.color = new Color(0.13f, 0.04f, 0.27f, 0.96f);
            stripImage.raycastTarget = true;
            var closeComposer = (RectTransform)((GameObject)PrefabUtility.InstantiatePrefab(RoyalAves.EditorTools.CloseButtonPrefab.GetOrCreate(), composer)).transform;
            Place(closeComposer, 84f, ChatButtonsCy, 96f, 92f, 0f, 0f, MockW, MockH);
            var field = Input(composer, font, "MessageInput", Art + "search-input.png", 468f, ChatButtonsCy, 600f, 96f,
                              "Escreva uma mensagem...", false, RoyalAves.Guilds.GuildRules.Instance.messageMaxLength, out var placeholder, true);
            field.textComponent.color = SearchTextColor; placeholder.color = SearchPlaceholderColor; field.caretColor = SearchTextColor;
            var send = RoundButton(composer, font, "SendButton", "btn-round-center-orange.png", 900f, ChatButtonsCy, 250f, 112f, "Enviar", 46f, out var sendText, MockW, MockH);
            sendText.enableAutoSizing = true; sendText.fontSizeMin = 26f; sendText.fontSizeMax = 46f;
            if (formShadow != null) sendText.fontSharedMaterial = formShadow;
            composer.gameObject.SetActive(false);

            // ---------- liga os campos ----------
            Set(so, "topCard", topCardImage);
            Set(so, "emblem", emblemImage);
            Set(so, "nameText", name);
            Set(so, "infoButton", info);
            Set(so, "infoText", infoText);
            Set(so, "goldCard", LoadSprite(Art + "search-card-gold.png"));
            Set(so, "silverCard", LoadSprite(Art + "chat-top-card.png"));
            Set(so, "requestButton", request);
            Set(so, "requestText", requestText);
            Set(so, "messageButton", message);
            Set(so, "messageText", messageText);
            var borders = so.FindProperty("borders");
            borders.arraySize = 3;
            borders.arraySize = 1;
            borders.GetArrayElementAtIndex(0).objectReferenceValue = info.GetComponent<Image>();
            var rings = so.FindProperty("rings");
            rings.arraySize = 2;
            rings.GetArrayElementAtIndex(0).objectReferenceValue = request.transform.Find("Ring").GetComponent<Image>();
            rings.GetArrayElementAtIndex(1).objectReferenceValue = message.transform.Find("Ring").GetComponent<Image>();
            Set(so, "goldRing", LoadSprite(Art + "btn-gold-ring.png"));
            Set(so, "silverRing", LoadSprite(Art + "btn-silver-ring.png"));
            Set(so, "goldBorder", LoadSprite(Art + "btn-squared-border.png"));
            Set(so, "silverBorder", LoadSprite(Art + "btn-squared-border-silver.png"));
            Set(so, "toastText", toast);
            Set(so, "scroll", scroll);
            Set(so, "bottomBar", bottomBar);
            so.FindProperty("bottomPad").floatValue = 215f;
            Set(so, "content", content);
            so.FindProperty("topPad").floatValue = ChatCardCy + 95.5f + 14f - ChatScrollTop;
            Set(so, "font", font);
            Set(so, "shadowMaterial", formShadow);
            Set(so, "plainMaterial", PlainMaterial(font));
            var bubbles = so.FindProperty("bubbles");
            bubbles.arraySize = 4;
            for (var i = 0; i < 4; i++) bubbles.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite(Art + "chat-bubble-" + (i + 1) + ".png");
            Set(so, "lifeBase", LoadSprite(Art + "chat-life-base.png"));
            Set(so, "notice", LoadSprite(Art + "chat-notice.png"));
            Set(so, "avatarBox", LoadSprite(Art + "info-avatar-box-solar.png"));
            Set(so, "heart", LoadSprite(Art + "icon-life.png"));
            Set(so, "barBox", LoadSprite(Art + "chat-bar-box.png"));
            Set(so, "barFill", LoadSprite(Art + "chat-bar-fill.png"));
            Set(so, "helpBox", LoadSprite(Art + "chat-help-box.png"));
            Set(so, "helpGreen", LoadSprite(Art + "chat-help-green.png"));
            Set(so, "composer", composer);
            Set(so, "input", field);
            Set(so, "inputPlaceholder", placeholder);
            Set(so, "sendButton", send);
            Set(so, "sendText", sendText);
            Set(so, "closeComposerButton", closeComposer.GetComponent<Button>());
            so.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return chat;
        }

        /// Sombra leve atrás do brasão da equipe (o desenho do brasão não traz sombra).
        static void SoftShadow(Image image)
        {
            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.12f, 0.02f, 0.25f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -7f);
            shadow.useGraphicAlpha = true;
        }

        static void InInfo(RectTransform rt, float cx, float cy, float w, float h) => Place(rt, cx, cy, w, h, 0f, 0f, InfoCardW, InfoCardH);
        static void InMember(RectTransform rt, float cx, float cy, float w, float h) => Place(rt, cx, cy, w, h, 0f, 0f, MemberW, MemberH);

        static TMP_Text InfoLine(RectTransform card, TMP_FontAsset font, string name, string value, float left, float cy, Material material)
        {
            var text = Text(name, card, font, value, 46f, TextAlignmentOptions.MidlineLeft);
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
            Box(avatar, 0.075f, 0.925f, 0.075f, 0.925f);

            var levelLabel = Text("LevelLabel", row, font, "Nível", 60f);
            levelLabel.fontSharedMaterial = blackShadow;
            InMember(levelLabel.rectTransform, 324f, 48f, 220f, 62f);
            var levelValue = Text("LevelValue", row, font, "0", 68f);
            levelValue.fontSharedMaterial = lunarShadow;
            InMember(levelValue.rectTransform, 324f, 102f, 190f, 72f);

            var name = Text("Name", row, font, "Jogador", 80f, TextAlignmentOptions.MidlineLeft);
            name.fontSharedMaterial = PlainMaterial(font);   // sem borda nem sombra
            InMember(name.rectTransform, 245f, 204f, 420f, 78f);
            var leader = Text("Leader", row, font, "Líder", 60f, TextAlignmentOptions.MidlineLeft);
            leader.fontSharedMaterial = PlainMaterial(font);
            InMember(leader.rectTransform, 245f, 262f, 420f, 60f);

            var helpsBox = Flat("HelpsBox", row, Art + "info-helps-box-lunar.png");
            InMember(helpsBox, 888f, 233f, 264f, 64f);
            var helpsIcon = Flat("Icon", helpsBox, Art + "info-helps-icon.png");
            Box(helpsIcon, 0.06f, 0.2f, 0.2f, 0.8f);
            var helpsLabel = Text("Label", helpsBox, font, "Ajudas", 42f);
            helpsLabel.fontSharedMaterial = lunarShadow;
            Box(helpsLabel.rectTransform, 0.2f, 0.68f, 0.02f, 0.98f);
            var helpsValue = Text("Value", helpsBox, font, "0", 46f);
            helpsValue.fontSharedMaterial = blackShadow;
            Box(helpsValue.rectTransform, 0.68f, 0.97f, 0.04f, 0.96f);

            // Medalha por último: fica por cima da borda do card.
            var medal = Flat("Medal", row, Art + "info-medal-gold.png");
            InMember(medal, 38f, 102f, 82f, 96f);
            var rank = Text("Rank", medal, font, "1", 70f);
            rank.fontSharedMaterial = blackShadow;
            Box(rank.rectTransform, 0.02f, 0.98f, 0.04f, 0.94f);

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
            skin.FindPropertyRelative("membersBox").objectReferenceValue = LoadSprite(Art + "search-members-" + (league == "solar" ? "gold" : "silver") + ".png");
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
        /// Sombra do formulário (30043e): marcada, reta para baixo, como no mock.
        static void ApplyFormShadow(Material material)
        {
            material.SetFloat("_UnderlayOffsetX", 0f);
            material.SetFloat("_UnderlayOffsetY", -1f);
            material.SetFloat("_UnderlayDilate", 0.85f);
            material.SetFloat("_UnderlaySoftness", 0.1f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        /// Fonte sem sombra nem contorno (os textos de cor lisa).
        static Material PlainMaterial(TMP_FontAsset font)
        {
            const string path = "Assets/RoyalAves/Fonts/LilitaOne Limpo.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null || font == null || font.material == null) return material;
            material = new Material(font.material);
            material.SetTexture("_MainTex", font.atlasTexture);
            material.DisableKeyword("UNDERLAY_ON");
            material.DisableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0f);
            material.SetFloat("_UnderlayDilate", 0f);
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0f));
            material.SetColor("_FaceColor", Color.white);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Material ShadowMaterial(TMP_FontAsset font, string hex)
        {
            var path = "Assets/RoyalAves/Fonts/LilitaOne Sombra " + hex + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) { if (hex == TextShadowHex) ApplyFormShadow(material); return material; }
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/RoyalAves/Fonts/LilitaOne Loja Sombra.mat");
            if (source == null) source = font != null ? font.material : null;
            if (source == null) return null;
            material = new Material(source);
            if (font != null) material.SetTexture("_MainTex", font.atlasTexture);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", Hex(hex));
            material.SetFloat("_UnderlayOffsetX", 0f);
            var soft = hex == TextShadowHex;
            material.SetFloat("_UnderlayOffsetY", soft ? -1f : -0.7f);
            material.SetFloat("_UnderlayDilate", soft ? 0.85f : 0.3f);
            material.SetFloat("_UnderlaySoftness", soft ? 0.1f : 0f);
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
            var previous = Arrow(row, "Previous", 465f, cy, true);
            var next = Arrow(row, "Next", 899f, cy, false);

            var box = Flat("Value", row, Art + "input-selector.png");
            box.GetComponent<Image>().preserveAspect = false;
            InCard(box, 678f, cy, 317f, 106f);
            var value = Text("Label", box, font, initial, 57f);
            value.enableAutoSizing = false;
            value.fontSize = 57f;
            if (material != null) value.fontSharedMaterial = material;
            Box(value.rectTransform, 0.1f, 0.9f, 0.18f, 0.82f);
            value.color = Color.white;
            var valueShadow = ShadowMaterial(font, TextShadowHex);
            if (valueShadow != null) value.fontSharedMaterial = valueShadow;

            return new StepperBits { previous = previous, next = next, value = value };
        }

        static Button Arrow(RectTransform row, string name, float cx, float cy, bool flipped)
        {
            const float BorderW = 77f, BorderH = 86f, CenterW = 56f, CenterH = 62f, W = 77f;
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
            popSo.FindProperty("pressedScale").floatValue = 0.93f;
            popSo.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        /// Botão do formulário: borda prateada parada e miolo de cantos arredondados (31..892 x 31..353 da borda 923x384)
        /// que afunda ao apertar. O tamanho do texto vem de fora (24 px do mock vira 49; o Criar é maior).
        static Button RoundButton(RectTransform panel, TMP_FontAsset font, string name, string centerFile,
                                  float cx, float cy, float w, float h, string label, float fontSize, out TMP_Text text,
                                  float parentW = 0f, float parentH = 0f, float under = 2f)
        {
            // Borda dourada v3 sem sombra (917x378, vão laranja a partir de 28 px); a sombra vem de um componente Shadow.
            const float BorderW = 917f, BorderH = 378f, Edge = 28f, Visible = 917f, VisibleH = 378f;
            var border = New(name, panel);
            var rootImage = border.gameObject.AddComponent<Image>();
            rootImage.color = new Color(1f, 1f, 1f, 0f);   // só recebe o toque
            var drawW = w * BorderW / Visible; var drawH = h * BorderH / VisibleH;
            if (parentW > 0f) Place(border, cx, cy, drawW, drawH, 0f, 0f, parentW, parentH);   // dentro de outra peça (ex.: a modal)
            else InCard(border, cx, cy, drawW, drawH);
            rootImage.raycastTarget = true;
            // sem componente Shadow: a sombra do botão vem na arte exportada

            var center = Flat("Center", border, (centerFile.StartsWith("Assets/") ? centerFile : Art + centerFile));
            center.GetComponent<Image>().preserveAspect = false;
            // o miolo entra 2 px sob o anel, que fica por cima e esconde os cantos
            Box(center, (Edge - under) / BorderW, (BorderW - Edge + under) / BorderW, (Edge - under) / BorderH, (BorderH - Edge + under) / BorderH);
            var ring = Flat("Ring", border, Art + "btn-gold-ring.png");
            ring.GetComponent<Image>().preserveAspect = false;
            Stretch(ring);

            text = Text("Label", center, font, label, fontSize);
            text.enableAutoSizing = false;
            text.fontSize = fontSize;
            text.raycastTarget = false;
            Box(text.rectTransform, 0.04f, 0.96f, 0.04f, 0.96f);

            var button = border.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = border.GetComponent<Image>();
            var pop = border.gameObject.AddComponent<ButtonPopPress>();
            var popSo = new SerializedObject(pop);
            popSo.FindProperty("target").objectReferenceValue = center;
            popSo.FindProperty("pressedScale").floatValue = 0.93f;
            popSo.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        sealed class RadioBits { public Button button; public GameObject selected; public TMP_Text label; }

        /// Radio do mock: bolinha escura com anel roxo (50 px) e, quando escolhida, o miolo verde por cima; o nome fica ao lado.
        static RadioBits RadioPiece(RectTransform panel, TMP_FontAsset font, string name, float cx, float cy, string label)
        {
            const float D = 50f;
            var row = New(name, panel);
            InCard(row, cx + 130f, cy, D + 280f, 70f);
            var ring = Flat("Ring", row, Art + "radio-border.png");
            Place(ring, cx, cy, D, D, CardL, CardMockT, CardW, CardH);
            // o Place acima mede no card; reancora relativo à linha:
            Box(ring, 0f, D / (D + 280f), 0.5f - D / 140f, 0.5f + D / 140f);
            ring.GetComponent<Image>().raycastTarget = true;
            var dot = Flat("Selected", ring, Art + "radio-selector.png");
            Box(dot, 0.1f, 0.9f, 0.1f, 0.9f);

            var text = Text("Label", row, font, label, 49f, TextAlignmentOptions.MidlineLeft, LabelColor);
            text.enableAutoSizing = false;
            text.fontSize = 49f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            var shadow = ShadowMaterial(font, TextShadowHex);
            if (shadow != null) text.fontSharedMaterial = shadow;
            Box(text.rectTransform, (D + 22f) / (D + 280f), 1f, 0f, 1f);

            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;
            button.targetGraphic = hit;
            return new RadioBits { button = button, selected = dot.gameObject, label = text };
        }

        static void WireRadios(SerializedProperty array, RadioBits[] radios)
        {
            array.arraySize = radios.Length;
            for (var i = 0; i < radios.Length; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("button").objectReferenceValue = radios[i].button;
                element.FindPropertyRelative("selected").objectReferenceValue = radios[i].selected;
                element.FindPropertyRelative("label").objectReferenceValue = radios[i].label;
            }
        }

        static void WireStepper(SerializedProperty stepper, StepperBits bits)
        {
            if (bits == null) return;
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

        // ---------- modal de emblemas ----------

        // Arte da modal (emblem-modal-base, 1037x1639) e onde ela fica na página: topo em 165 do mock, centrada.
        const float ModalW = 1037f, ModalH = 1639f, ModalTop = 165f;

        static void InWin(RectTransform rt, float cx, float cy, float w, float h) => Place(rt, cx, cy, w, h, 0f, 0f, ModalW, ModalH);

        /// Modal "Brasão da Equipe": fundo escuro, janela com título, grade de emblemas em rolagem, botão Selecionar e o X.
        /// As medidas saíram do mock do Photoshop (modal 1037x1639 a 100%). Fica desligada; o TeamsScreen abre.
        static EmblemPickerModal BuildEmblemModal(RectTransform screen, TMP_FontAsset font)
        {
            var shadow = ShadowMaterial(font, TextShadowHex);
            var root = New("EmblemModal", screen);
            Stretch(root);
            var picker = root.gameObject.AddComponent<EmblemPickerModal>();

            // fundo escuro que também fecha ao tocar fora da janela
            var dim = New("Dim", root);
            Stretch(dim);
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0.06f, 0f, 0.14f, 0.8f);
            dimImage.raycastTarget = true;
            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.targetGraphic = dimImage;

            // mesma página das outras peças (proporção do mock, presa no topo)
            var page = New("Page", root);
            page.anchorMin = new Vector2(0f, 1f); page.anchorMax = new Vector2(1f, 1f);
            page.pivot = new Vector2(0.5f, 1f);
            page.anchoredPosition = Vector2.zero; page.sizeDelta = Vector2.zero;
            var fitter = page.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = MockW / MockH;

            var window = Flat("Window", page, Art + "emblem-modal-base.png");
            Place(window, MockW / 2f, ModalTop + ModalH / 2f, ModalW, ModalH, 0f, 0f, MockW, MockH);
            window.GetComponent<Image>().raycastTarget = true;   // a janela segura o toque: só o fundo fecha

            var title = Text("Title", window, font, "Brasão da Equipe", 92f, TextAlignmentOptions.Center, Color.white);
            title.fontSizeMin = 40f;
            if (shadow != null) title.fontSharedMaterial = shadow;
            InWin(title.rectTransform, 509f, 181f, 600f, 130f);

            var container = Flat("Container", window, Art + "emblem-modal-container.png");
            container.GetComponent<Image>().preserveAspect = false;
            InWin(container, 520f, 827f, 839f, 976f);

            // área de rolagem: o último emblema visível aparece cortado, como no mock
            var viewport = New("Viewport", window);
            InWin(viewport, 520f, 832f, 800f, 930f);
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(1f, 1f, 1f, 0f);
            catcher.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = New("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0f, 2300f);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 30f;

            // molde de uma casa da grade
            var cell = New("CellTemplate", content);
            cell.anchorMin = cell.anchorMax = new Vector2(0f, 1f);
            cell.pivot = new Vector2(0.5f, 0.5f);
            cell.sizeDelta = new Vector2(171f, 150f);
            var cellImage = cell.gameObject.AddComponent<Image>();
            cellImage.preserveAspect = true;
            cellImage.raycastTarget = true;
            var cellButton = cell.gameObject.AddComponent<Button>();
            cellButton.transition = Selectable.Transition.None;
            cellButton.targetGraphic = cellImage;
            cell.gameObject.SetActive(false);

            var selectBtn = RoundButton(window, font, "SelectButton", "Assets/Royal Postman Art/Screens/Modal/button_center.png",
                                     515f, 1437f, 420f, 172f, "Selecionar", 66f, out var selectText, ModalW, ModalH);
            selectText.enableAutoSizing = true;
            selectText.fontSizeMin = 30f; selectText.fontSizeMax = 66f;
            if (shadow != null) selectText.fontSharedMaterial = shadow;

            // botão de fechar reutilizável (prefab CloseButton): anel dourado + X, por cima do círculo da arte da janela
            var close = (RectTransform)((GameObject)PrefabUtility.InstantiatePrefab(RoyalAves.EditorTools.CloseButtonPrefab.GetOrCreate(), window)).transform;
            InWin(close, 949f, 76f, 130f, 125f);
            var closeButton = close.GetComponent<Button>();

            var so = new SerializedObject(picker);
            Set(so, "dim", dimButton);
            Set(so, "closeButton", closeButton);
            Set(so, "selectButton", selectBtn);
            Set(so, "titleText", title);
            Set(so, "selectText", selectText);
            Set(so, "scroll", scroll);
            Set(so, "viewport", viewport);
            Set(so, "content", content);
            Set(so, "cellTemplate", cellButton);
            so.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return picker;
        }

        /// Só adiciona (ou refaz) a modal de emblemas na tela de equipes que já existe, sem mexer no resto: os ajustes
        /// à mão ficam. Faz backup do CanvasGlobal antes. Feche o CanvasGlobal aberto em modo prefab antes de rodar.
        [MenuItem("Royal Magic/Tela de equipes/Adicionar modal de emblemas (sem refazer a tela)")]
        static void AddEmblemModalMenu()
        {
            if (UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                EditorUtility.DisplayDialog("Modal de emblemas", "Feche o prefab aberto (seta de voltar na Hierarchy) antes: ele pode ter ajustes sem salvar.", "OK");
                return;
            }
            Backup();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var teams = root.GetComponentInChildren<TeamsScreen>(true);
                if (teams == null) { EditorUtility.DisplayDialog("Modal de emblemas", "Não achei a tela de equipes no CanvasGlobal. Rode 'Criar no CanvasGlobal' primeiro.", "OK"); return; }
                var old = teams.transform.Find("EmblemModal");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                var picker = BuildEmblemModal((RectTransform)teams.transform, font);
                var so = new SerializedObject(teams);
                Set(so, "emblemPicker", picker);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Royal Magic: modal de emblemas adicionada em Teams/EmblemModal e ligada ao botão Procurar.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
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
