// Tela inicial do jogo, dentro do CanvasGlobal (objeto "Home"): barra de cima (avatar, moedas, vidas,
// configurações), botão de Play e menu inferior. Substitui o antigo canvas RoyalAvesLobby.
//
// - Aparece só no estado de mapa (GameState.Map) e some quando a fase começa.
// - Play abre o pré-nível do Sweet Sugar na fase atual do jogador (a mais alta liberada no mapa).
// - Configurações abre o menu Settings do CanvasGlobal.
// - Menu inferior: troca a aba selecionada e move o destaque; aba sem tela ligada (fora a inicial) abre a tela
//   provisória "Coming soon" (ComingSoonScreen), com o título da aba. Voltar = aba inicial.
//
// O objeto "Home" fica sempre ativo (MenuReference.HideAll o poupa pelo nome) e liga/desliga o filho "Content".
// Montagem: menu Royal Aves > Tela inicial > Criar no CanvasGlobal. Todos os campos são opcionais.
using System;
using System.Collections.Generic;
using System.Linq;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.MapScripts;
using SweetSugar.Scripts.System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Home Screen")]
    public class HomeScreen : MonoBehaviour
    {
        public const string ObjectName = "Home";

        [Serializable]
        public class Tab
        {
            public Button button;
            [Tooltip("Ícone da aba (sobe e cresce um pouco quando selecionada).")]
            public RectTransform icon;
            [Tooltip("Opcional: tela que esta aba mostra. Vazio = abre a tela provisória \"Coming soon\" (menos na aba inicial).")]
            public GameObject screen;
            [Tooltip("Título mostrado na tela \"Coming soon\" quando a aba não tem tela. Vazio = deduzido do nome do botão (TabEvents = Eventos).")]
            public string comingSoonTitlePt;
            public string comingSoonTitleEn;
            [Tooltip("Texto embaixo da aba, visível só quando ela está selecionada.")]
            public TMP_Text label;
            [Tooltip("Vazio = deduzido do nome do botão (TabHome = Início / Home).")]
            public string labelPt;
            public string labelEn;
        }

        [Header("Raiz do conteúdo (ligada só no mapa)")]
        [SerializeField] GameObject content;

        [Header("Barra de cima")]
        [SerializeField] TMP_Text coinsText;
        [SerializeField] TMP_Text livesText;
        [SerializeField] Button settingsButton;
        [Tooltip("Botão + das moedas: abre a loja de moedas.")]
        [SerializeField] Button coinsPlusButton;
        [Tooltip("Botão + das vidas: abre a loja de vidas.")]
        [SerializeField] Button livesPlusButton;
        [Tooltip("Moedas passam a \"10k\" a partir deste valor (9999, depois 10k, 11k...).")]
        [SerializeField] int coinsAbbreviateFrom = 10000;

        [Header("Play")]
        [SerializeField] Button playButton;
        [Tooltip("Opcional: mostra o número da fase atual.")]
        [SerializeField] TMP_Text levelText;
        [Tooltip("Texto do número da fase; {0} = número.")]
        [SerializeField] string levelFormatPt = "Nível {0}", levelFormatEn = "Level {0}";
        [Tooltip("Miolo verde do botão normal. Some nas fases Hard / Super Hard (o sprite delas já vem completo).")]
        [SerializeField] Image playCenter;

        [Header("Play por dificuldade da fase (campo Dificuldade do Level editor)")]
        [Tooltip("Image que troca de sprite conforme a dificuldade. Vazio = a Image do próprio botão de Play.")]
        [SerializeField] Image playFace;
        [SerializeField] Sprite playNormal;
        [SerializeField] Sprite playHard;
        [SerializeField] Sprite playSuperHard;
        [Tooltip("Opcional: texto no rebaixo de cima do botão (\"Difícil\" / \"Super difícil\"). Some na fase normal.")]
        [SerializeField] TMP_Text difficultyLabel;
        [SerializeField] string hardPt = "Difícil", hardEn = "Hard";
        [SerializeField] string superHardPt = "Super difícil", superHardEn = "Super Hard";

        [Header("Menu inferior")]
        [SerializeField] Tab[] tabs = new Tab[0];
        [Tooltip("Destaque da aba selecionada (selected_menu). Fica atrás dos ícones.")]
        [SerializeField] RectTransform indicator;
        [SerializeField] int startTab;
        [Tooltip("Quanto o ícone da aba selecionada sobe, em pixels do canvas.")]
        [SerializeField] float iconLift = 55f;
        [SerializeField] float iconGrow = 1.3f;

        [Header("Só na aba Home")]
        [Tooltip("Objetos que aparecem apenas na aba inicial e somem nas outras (ranking, álbum, eventos…). "
                 + "Vazio = o HUD de cima (um filho chamado TopHud) é achado sozinho. Arraste aqui o que mais "
                 + "tiver que sumir junto.")]
        [SerializeField] GameObject[] homeOnly = new GameObject[0];

        [Header("Abas sem tela (\"Coming soon\")")]
        [Tooltip("Aba sem tela ligada (fora a inicial) abre a tela provisória \"Coming soon\". Desligue para a aba só trocar o visual.")]
        [SerializeField] bool comingSoonForEmptyTabs = true;
        [Tooltip("Opcional: tela provisória já colocada na cena. Vazio = criada sozinha a partir de Resources/UI/ComingSoonScreen.")]
        [SerializeField] ComingSoonScreen comingSoon;

        AvatarProfileScreen avatarProfile;
        bool comingSoonWired;
        int selected = -1;
        Vector2[] iconHome;
        Vector3[] iconScale;
        int shownCoins = int.MinValue, shownLives = int.MinValue, shownLevel = int.MinValue;
        GameLanguage shownLanguage;

        [Header("Artes padrão (preenchidas sozinhas no editor)")]
        [SerializeField] Sprite backgroundSprite;
        [SerializeField] Sprite playCenterSprite;

#if UNITY_EDITOR
        void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null || Application.isPlaying) return;
                FillDefaults();
            };
        }

        void FillDefaults()
        {
            var changed = false;
            const string art = "Assets/Royal Postman Art/";
            changed |= Fill(ref backgroundSprite, art + "Screens/Gameplay/Background/background_ready_01.png", false);
            changed |= Fill(ref playCenterSprite, art + "Screens/Modal/button_center.png", false);
            changed |= Fill(ref playNormal, art + "Screens/Modal/button_border.png", true);
            if (changed) UnityEditor.EditorUtility.SetDirty(this);
        }

        static bool Fill(ref Sprite field, string path, bool replaceBlue)
        {
            if (field != null && !(replaceBlue && field.name.StartsWith("btn_blue"))) return false;
            var sprite = System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OfType<Sprite>(UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)));
            if (sprite == null || sprite == field) return false;
            field = sprite;
            return true;
        }
#endif

        // Liga sozinho o que a cena já tem (sem precisar rodar menu): texto de vidas do HeartText, botões "+",
        // miolo verde do Play, rótulos das abas e fundo.
        void AutoWire()
        {
#if UNITY_EDITOR
            FillDefaults(); // garante já no Play: moldura laranja no lugar do azul, fundo e miolo
#endif
            var all = GetComponentsInChildren<Transform>(true);
            Transform Find(string n) { foreach (var t in all) if (t.name == n) return t; return null; }

            var heart = Find("HeartText")?.GetComponent<TMP_Text>();
            if (heart != null && heart != livesText)
            {
                if (livesText != null) livesText.gameObject.SetActive(false);
                livesText = heart;
            }
            if (coinsPlusButton == null && coinsText != null) coinsPlusButton = PlusButton(coinsText.transform.parent);
            if (livesPlusButton == null && livesText != null) livesPlusButton = PlusButton(livesText.transform.parent);

            AvoidCoinIcon();
            var font = levelText != null ? levelText.font : coinsText != null ? coinsText.font : null;
            if (playButton != null)
            {
                if (playCenter == null)
                {
                    var center = playButton.transform.Find("Center");
                    if (center == null && playCenterSprite != null)
                    {
                        var go = new GameObject("Center", typeof(RectTransform), typeof(Image)) { layer = playButton.gameObject.layer };
                        var rt = (RectTransform)go.transform;
                        rt.SetParent(playButton.transform, false);
                        rt.anchorMin = new Vector2(0.047f, 0.11f); rt.anchorMax = new Vector2(0.953f, 0.89f);
                        rt.offsetMin = rt.offsetMax = Vector2.zero;
                        rt.SetAsFirstSibling();
                        var image = go.GetComponent<Image>();
                        image.sprite = playCenterSprite; image.raycastTarget = false;
                        center = rt;
                    }
                    if (center != null) playCenter = center.GetComponent<Image>();
                }
                // Só a moldura do botão e o miolo desenham: qualquer outra Image dentro do botão (sobra de teste) some.
                foreach (var image in playButton.GetComponentsInChildren<Image>(true))
                    if (image.gameObject != playButton.gameObject && image != playCenter) image.enabled = false;
                // Só o número da fase e o texto de dificuldade ficam no botão (some texto provisório, como "Level 100").
                foreach (var text in playButton.GetComponentsInChildren<TMP_Text>(true))
                    if (text != levelText && text != difficultyLabel) text.gameObject.SetActive(false);
                if (levelText != null)
                {
                    levelText.transform.SetAsLastSibling();
                    levelText.alignment = TextAlignmentOptions.Center;
                    var lr = levelText.rectTransform;
                    lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0.5f, 0.5f);
                    lr.anchoredPosition = new Vector2(0f, lr.anchoredPosition.y);
                }
                FitCenter();
            }

            for (var i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                if (tab.label != null || tab.button == null || tab.icon == null) continue;
                var existing = tab.button.transform.Find("Label");
                if (existing != null) { tab.label = existing.GetComponent<TMP_Text>(); if (tab.label != null) continue; }
                var go = new GameObject("Label", typeof(RectTransform)) { layer = tab.button.gameObject.layer };
                var rt = (RectTransform)go.transform;
                rt.SetParent(tab.button.transform, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(300f, 70f);
                rt.anchoredPosition = new Vector2(0f, 45f);
                var label = go.AddComponent<TextMeshProUGUI>();
                if (font != null) label.font = font;
                label.color = Color.white; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = 52;
                tab.label = label;
            }

            if (content != null && backgroundSprite != null && content.transform.Find("Background") == null)
            {
                var go = new GameObject("Background", typeof(RectTransform), typeof(Image)) { layer = content.layer };
                var rt = (RectTransform)go.transform;
                rt.SetParent(content.transform, false);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                rt.SetAsFirstSibling();
                var image = go.GetComponent<Image>();
                image.sprite = backgroundSprite; image.raycastTarget = false;
                image.preserveAspect = false;
                var fitter = go.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = backgroundSprite.rect.width / backgroundSprite.rect.height;
            }
        }

        // Miolo verde centralizado e dentro da moldura: a moldura é desenhada com a proporção do sprite
        // (preserveAspect), então o miolo usa o tamanho REAL desenhado, não o retângulo do botão.
        // Proporção da arte: moldura 604x274, miolo 547x214.
        /// Ícone de moedas da HUD: destino das moedinhas que sobem (CoinFlight).
        public RectTransform CoinTarget
        {
            get
            {
                if (coinsText == null) return null;
                var icon = coinsText.transform.parent != null ? coinsText.transform.parent.Find("CoinIcon") as RectTransform : null;
                return icon != null ? icon : coinsText.rectTransform;
            }
        }

        // O texto das moedas não pode ficar atrás da moeda: margem esquerda = parte do texto coberta pelo CoinIcon.
        void AvoidCoinIcon()
        {
            if (coinsText == null) return;
            var icon = coinsText.transform.parent != null ? coinsText.transform.parent.Find("CoinIcon") as RectTransform : null;
            if (icon == null) return;
            var t = coinsText.rectTransform;
            var iconRight = icon.anchoredPosition.x + icon.rect.width * (1f - icon.pivot.x);
            var textLeft = t.anchoredPosition.x - t.rect.width * t.pivot.x;
            var cover = Mathf.Max(0f, iconRight - textLeft + 10f);
            coinsText.alignment = TextAlignmentOptions.Center;
            var m = coinsText.margin; m.x = cover; coinsText.margin = m;
        }

        void FitCenter()
        {
            var face = playFace != null ? playFace : playButton != null ? playButton.GetComponent<Image>() : null;
            if (playCenter == null || face == null || playNormal == null) return;
            var rect = face.rectTransform.rect;
            var aspect = playNormal.rect.width / playNormal.rect.height;
            var w = rect.width; var h = rect.height;
            // proporção do sprite
            {
                if (w / h > aspect) w = h * aspect; else h = w / aspect;
            }
            var rt = playCenter.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w * 547f / 604f, h * 214f / 274f);
            rt.anchoredPosition = Vector2.zero;
            playCenter.preserveAspect = false;
            face.preserveAspect = true;
        }

        static Button PlusButton(Transform group)
        {
            var plus = group != null ? group.Find("Plus") : null;
            if (plus == null) return null;
            var image = plus.GetComponent<Image>();
            if (image != null) image.raycastTarget = true;
            var button = plus.GetComponent<Button>();
            if (button == null)
            {
                button = plus.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = image;
            }
            if (plus.GetComponent<ButtonPopPress>() == null) plus.gameObject.AddComponent<ButtonPopPress>();
            return button;
        }

        /// Há uma tela inicial nova na cena: a fase em jogo veio da campanha (usado pelo fim de fase no LevelManager).
        public static bool Exists => instance != null;
        static HomeScreen instance;
        void OnDestroy() { if (instance == this) instance = null; }

        void Awake()
        {
            instance = this;
            AutoWire();
            var avatar = content != null ? content.transform.Find("TopHud/Avatar")?.GetComponent<Image>() : null;
            avatarProfile = content != null ? content.GetComponentInChildren<AvatarProfileScreen>(true) : null;
            if (avatar != null && avatarProfile != null) avatarProfile.Bind(avatar);
            iconHome = new Vector2[tabs.Length];
            iconScale = new Vector3[tabs.Length];
            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                if (tabs[i].icon != null) { iconHome[i] = tabs[i].icon.anchoredPosition; iconScale[i] = tabs[i].icon.localScale; }
                if (tabs[i].button != null) tabs[i].button.onClick.AddListener(() =>
                {
                    if (index != selected && SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
                    Select(index);
                });
            }
            ResolveHomeOnly();
            if (playButton != null) playButton.onClick.AddListener(Play);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (coinsPlusButton != null) coinsPlusButton.onClick.AddListener(OpenCoinShop);
            if (livesPlusButton != null) livesPlusButton.onClick.AddListener(OpenLifeShop);
        }

        public void OpenCoinShop()
        {
            if (TryOpenShop()) return;
            if (MenuReference.THIS == null || MenuReference.THIS.GemsShop == null) return;
            MenuReference.THIS.GemsShop.SetActive(true);
        }

        int ShopTab() => Array.FindIndex(tabs, t => t.screen != null && t.screen.GetComponent<ShopScreen>() != null);

        /// Abre a aba da loja nova (moedas) na tela inicial, fechando antes as janelas do motor que ficariam por cima
        /// (pré-fase, compra de power-up, vidas, loja antiga). false = não dá para mostrar a loja nova (fora do mapa,
        /// por exemplo dentro da fase, sem tela inicial na cena ou sem aba de loja): quem chamou abre a loja antiga.
        public static bool TryOpenShop()
        {
            if (instance == null || !instance.isActiveAndEnabled) return false;
            if (LevelManager.THIS == null || LevelManager.GetGameStatus() != GameState.Map) return false;
            var shopTab = instance.ShopTab();
            if (shopTab < 0) return false;

            var menus = MenuReference.THIS;
            if (menus != null)
            {
                Hide(menus.MenuPlay);
                Hide(menus.BoostShop);
                Hide(menus.LiveShop);
                Hide(menus.GemsShop);
            }
            LifeShopModal.CancelReopen(); // a pré-fase não volta por cima da loja depois que a modal de vidas fecha

            if (instance.content != null && !instance.content.activeSelf) instance.content.SetActive(true);
            SoundBase.PlayModalOpen();
            instance.Select(shopTab);
            return true;
        }

        static void Hide(GameObject menu)
        {
            if (menu != null && menu.activeSelf) menu.SetActive(false);
        }

        public void OpenLifeShop()
        {
            if (MenuReference.THIS == null || MenuReference.THIS.LiveShop == null) return;
            // Abre sempre (mesmo com as vidas cheias, para o jogador ver a loja).
            MenuReference.THIS.LiveShop.SetActive(true);
        }

        void Start()
        {
            if (tabs.Length > 0) Select(Mathf.Clamp(startTab, 0, tabs.Length - 1));
            Refresh();
        }

        void OnEnable() => MetaProgress.Changed += RefreshProfile;
        void OnDisable()
        {
            MetaProgress.Changed -= RefreshProfile;
            avatarProfile?.Close();
        }

        void RefreshProfile() => avatarProfile?.RefreshHud();

        void Update()
        {
            Refresh();
            avatarProfile?.FitPage();
        }

        bool homeMusic;

        void Refresh()
        {
            var onMap = LevelManager.THIS != null && LevelManager.GetGameStatus() == GameState.Map;
            if (content != null && content.activeSelf != onMap)
            {
                if (!onMap) avatarProfile?.Close();
                else RefreshProfile();
                content.SetActive(onMap);
                // voltou para a tela inicial: garante a trilha da tela inicial (a da fase as vezes seguia tocando depois da vitoria)
                if (onMap) RoyalLoadingScreen.PlayHomeMusic();
            }
            // a tela inicial pode nascer já visível (volta da fase recarrega a cena): a troca acima não acontece, então
            // a música da home é garantida uma vez sempre que ela aparece. Com a trilha da home desligada
            // (RoyalLoadingScreen.HomeMusic), confere todo quadro: o motor pode mandar tocar a faixa 0 depois de nós.
            if (onMap && (!homeMusic || !RoyalLoadingScreen.HomeMusic)) { RoyalLoadingScreen.PlayHomeMusic(); homeMusic = true; }
            if (!onMap) homeMusic = false;
            if (!onMap) return;

            if (coinsText != null && InitScript.Gems != shownCoins)
            {
                shownCoins = InitScript.Gems;
                coinsText.text = CoinFormat.Short(shownCoins, coinsAbbreviateFrom);
            }
            if (livesText != null && InitScript.lifes != shownLives)
            {
                shownLives = InitScript.lifes;
                livesText.text = shownLives.ToString();
            }
            // Vidas cheias: o "+" some (não há o que comprar).
            if (livesPlusButton != null && InitScript.Instance != null)
            {
                var notFull = InitScript.lifes < InitScript.Instance.CapOfLife;
                if (livesPlusButton.gameObject.activeSelf != notFull) livesPlusButton.gameObject.SetActive(notFull);
            }
            var level = CurrentLevel();
            var language = LocalizedImage.Current;
            if (level == shownLevel && language == shownLanguage) return;
            shownLevel = level;
            shownLanguage = language;
            if (levelText != null)
                levelText.text = string.Format(language == GameLanguage.Portuguese ? levelFormatPt : levelFormatEn, level);
            ShowDifficulty(DifficultyOf(level), language);
            RefreshTabLabels();
        }

        void RefreshTabLabels()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            for (var i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                if (tab.label == null) continue;
                TabLabel(tab, out var labelPt, out var labelEn);
                tab.label.text = pt ? labelPt : labelEn;
                tab.label.gameObject.SetActive(i == selected);
            }
        }

        static void TabLabel(Tab tab, out string pt, out string en)
        {
            pt = tab.labelPt; en = tab.labelEn;
            if (!string.IsNullOrEmpty(pt) || !string.IsNullOrEmpty(en))
            {
                if (string.IsNullOrEmpty(pt)) pt = en;
                if (string.IsNullOrEmpty(en)) en = pt;
                return;
            }
            var name = tab.button != null ? tab.button.name : "";
            if (name.StartsWith("Tab", StringComparison.Ordinal)) name = name.Substring(3);
            switch (name)
            {
                case "Events": pt = "Eventos"; en = "Events"; break;
                case "Collection": pt = "Coleção"; en = "Collection"; break;
                case "Home": pt = "Início"; en = "Home"; break;
                case "Ranking": pt = "Ranking"; en = "Ranking"; break;
                default: pt = en = ""; break;
            }
        }

        void ShowDifficulty(LevelDifficulty difficulty, GameLanguage language)
        {
            var face = playFace != null ? playFace : playButton != null ? playButton.GetComponent<Image>() : null;
            var hard = difficulty == LevelDifficulty.Hard;
            // Fase difícil: botão roxo novo (Resources/UI/Home/play_hard) com as caveiras em cima. Sem a arte, vale o sprite do Inspector.
            if (hardArt == null) hardArt = Resources.Load<Sprite>(HardPlayResource);
            // Com o miolo roxo separado, a difícil usa a moldura do botão verde + esse miolo (só o miolo afunda).
            var split = hard && playCenter != null && HardCenterArt() != null;
            if (playCenter != null && normalCenterArt == null) normalCenterArt = playCenter.sprite;
            var sprite = difficulty == LevelDifficulty.SuperHard ? playSuperHard : split ? playNormal : hard ? (hardArt != null ? hardArt : playHard) : playNormal;
            if (face != null && sprite != null) face.sprite = sprite;
            if (playCenter != null)
            {
                playCenter.sprite = split ? hardCenterArt : normalCenterArt;
                playCenter.enabled = difficulty == LevelDifficulty.Normal || split;
                FitCenter();
            }
            ShowHardSkulls(face, hard && (split || hardArt != null));
            SetPressTarget(difficulty == LevelDifficulty.Normal || split);
            if (difficultyLabel == null) return;
            PlaceDifficultyLabel(hard && (split || hardArt != null), split);
            var pt = language == GameLanguage.Portuguese;
            difficultyLabel.gameObject.SetActive(difficulty != LevelDifficulty.Normal);
            if (difficulty == LevelDifficulty.Hard) difficultyLabel.text = pt ? hardPt : hardEn;
            else if (difficulty == LevelDifficulty.SuperHard) difficultyLabel.text = pt ? superHardPt : superHardEn;
        }

        // ------------------------------------------------------------------ botão de Play da fase difícil
        const string HardPlayResource = "UI/Home/play_hard", HardSkullsResource = "UI/Home/hard_skulls";
        /// Caveiras sobre o botão: largura em relação à largura do botão desenhado, e quanto o centro delas sobe
        /// (em alturas do botão) e desloca para o lado (em larguras).
        /// Valores tirados do mock do usuário (17/12/2026): caveiras sentadas na borda de cima, queixo atrás da moldura.
        public static float HardSkullsWidth = 0.53f, HardSkullsUp = 0.66f, HardSkullsSide = 0.007f;
        /// Rebaixo do texto "Difícil" na arte roxa, em fração do botão desenhado (x mín, y mín, x máx, y máx).
        public static Vector4 HardLabelArea = new Vector4(0.345f, 0.668f, 0.642f, 0.803f);
        Sprite hardArt;
        Image hardSkulls;
        bool labelSaved;
        Vector2 labelMin, labelMax, labelOffsetMin, labelOffsetMax;

        // As caveiras ficam NA FRENTE do botão (irmãs dele, logo depois), sentadas sobre a borda de cima (pedido de 17/12/2026).
        void ShowHardSkulls(Image face, bool show)
        {
            if (!show || face == null) { if (hardSkulls != null) hardSkulls.gameObject.SetActive(false); return; }
            if (hardSkulls == null)
            {
                var art = Resources.Load<Sprite>(HardSkullsResource);
                if (art == null) return;
                var go = new GameObject("HardSkulls", typeof(RectTransform)) { layer = face.gameObject.layer };
                go.transform.SetParent(face.transform.parent, false);
                go.transform.SetSiblingIndex(face.transform.GetSiblingIndex() + 1);
                hardSkulls = go.AddComponent<Image>();
                hardSkulls.sprite = art; hardSkulls.preserveAspect = true; hardSkulls.raycastTarget = false;
                go.AddComponent<RoyalAves.Effects.MysticEyeFlames>();   // fogo místico roxo saindo dos olhos
            }
            hardSkulls.gameObject.SetActive(true);
            var drawn = DrawnSize(face);
            var button = face.rectTransform; var rt = hardSkulls.rectTransform;
            rt.anchorMin = button.anchorMin; rt.anchorMax = button.anchorMax; rt.pivot = new Vector2(0.5f, 0.5f);
            var w = drawn.x * HardSkullsWidth;
            rt.sizeDelta = new Vector2(w, w * hardSkulls.sprite.rect.height / hardSkulls.sprite.rect.width);
            var centre = button.anchoredPosition + Vector2.Scale(button.rect.size, new Vector2(0.5f, 0.5f) - button.pivot);
            rt.anchoredPosition = centre + new Vector2(drawn.x * HardSkullsSide, drawn.y * HardSkullsUp);
        }

        // Ao tocar no Play só o miolo afunda (com o número da fase e o "Difícil"), a moldura fica parada.
        // Fase difícil: a mesma moldura do botão verde com o miolo roxo (Resources/UI/Home/play_hard_center).
        // Sem esse miolo, vale a arte inteira play_hard e o botão todo encolhe.
        const string HardCenterResource = "UI/Home/play_hard_center";
        /// Rebaixo do "Difícil" no miolo roxo, em fração da moldura desenhada (x mín, y mín, x máx, y máx).
        public static Vector4 HardLabelAreaSplit = new Vector4(0.345f, 0.668f, 0.643f, 0.805f);
        Sprite hardCenterArt, normalCenterArt;
        bool hardCenterLooked;
        RectTransform pressTarget;

        Sprite HardCenterArt()
        {
            if (!hardCenterLooked) { hardCenterLooked = true; hardCenterArt = Resources.Load<Sprite>(HardCenterResource); }
            return hardCenterArt;
        }

        void SetPressTarget(bool centerOnly)
        {
            if (playButton == null) return;
            var pop = playButton.GetComponent<ButtonPopPress>();
            if (pop == null) return;
            var target = centerOnly && playCenter != null ? playCenter.rectTransform : (RectTransform)playButton.transform;
            if (target == pressTarget) return;
            pressTarget = target;
            if (target == (RectTransform)playButton.transform) pop.SetTarget(target);
            else pop.SetTarget(target, levelText != null ? levelText.rectTransform : null,
                difficultyLabel != null ? difficultyLabel.rectTransform : null);
        }

        // Tamanho com que o sprite aparece dentro do retângulo do botão (a Image preserva a proporção).
        static Vector2 DrawnSize(Image face)
        {
            var rect = face.rectTransform.rect;
            if (face.sprite == null || !face.preserveAspect) return rect.size;
            var aspect = face.sprite.rect.width / face.sprite.rect.height;
            return rect.width / rect.height > aspect ? new Vector2(rect.height * aspect, rect.height) : new Vector2(rect.width, rect.width / aspect);
        }

        // O texto "Difícil" vai para o rebaixo da arte roxa; nas outras dificuldades volta para onde foi autorado.
        void PlaceDifficultyLabel(bool hard, bool split = false)
        {
            var rt = difficultyLabel.rectTransform;
            if (!labelSaved)
            {
                labelSaved = true;
                labelMin = rt.anchorMin; labelMax = rt.anchorMax; labelOffsetMin = rt.offsetMin; labelOffsetMax = rt.offsetMax;
            }
            if (!hard) { rt.anchorMin = labelMin; rt.anchorMax = labelMax; rt.offsetMin = labelOffsetMin; rt.offsetMax = labelOffsetMax; return; }
            var parent = rt.parent as RectTransform;
            var face = playFace != null ? playFace : playButton != null ? playButton.GetComponent<Image>() : null;
            var fx = 1f; var fy = 1f;
            if (face != null && parent != null && parent.rect.width > 0f && parent.rect.height > 0f)
            {
                var drawn = DrawnSize(face);
                fx = drawn.x / parent.rect.width; fy = drawn.y / parent.rect.height;
            }
            var area = split ? HardLabelAreaSplit : HardLabelArea;
            rt.anchorMin = new Vector2(0.5f + (area.x - 0.5f) * fx, 0.5f + (area.y - 0.5f) * fy);
            rt.anchorMax = new Vector2(0.5f + (area.z - 0.5f) * fx, 0.5f + (area.w - 0.5f) * fy);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// Dificuldade gravada na fase (Resources/Levels/Level_N). Fase sem arquivo vale Normal.
        public static LevelDifficulty DifficultyOf(int level)
        {
            var container = Resources.Load<LevelContainer>("Levels/Level_" + level);
            return container != null && container.levelData != null ? container.levelData.difficulty : LevelDifficulty.Normal;
        }

        /// Fase que o Play abre: a mais alta liberada no mapa do Sweet Sugar.
        public static int CurrentLevel()
        {
            try
            {
                var levels = LevelsMap.GetMapLevels();
                if (levels != null && levels.Any(l => !l.IsLocked)) return Mathf.Max(1, LevelsMap.GetLastestReachedLevel());
            }
            catch (Exception) { /* mapa ainda não montado: cai no progresso salvo */ }
            return Mathf.Max(1, MetaProgress.NextLevel);
        }

        public void Play()
        {
            if (LevelManager.THIS == null || LevelManager.GetGameStatus() != GameState.Map) return;
            try { InitScript.OpenMenuPlay(CurrentLevel()); }
            catch (Exception e) { Debug.LogError("Royal Aves: a tela inicial não conseguiu abrir o pré-nível: " + e, this); }
        }

        public void OpenSettings()
        {
            if (ConfigScreen.Open()) return; // tela nova (Resources/UI/ConfigurationsScreen); sem o prefab, cai na antiga
            var settings = MenuReference.THIS != null ? MenuReference.THIS.Settings : null;
            if (settings != null) settings.SetActive(true);
        }

        public void Select(int index)
        {
            avatarProfile?.Close();
            if (index < 0 || index >= tabs.Length) return;
            selected = index;
            for (var i = 0; i < tabs.Length; i++)
            {
                var on = i == index;
                var tab = tabs[i];
                if (tab.icon != null)
                {
                    tab.icon.anchoredPosition = iconHome[i] + (on ? new Vector2(0f, iconLift) : Vector2.zero);
                    tab.icon.localScale = iconScale[i] * (on ? iconGrow : 1f);
                }
                if (tab.screen != null) tab.screen.SetActive(on);
            }

            var atHome = index == HomeTab;
            if (playButton != null && playButton.gameObject.activeSelf != atHome)
                playButton.gameObject.SetActive(atHome);

            for (var i = 0; i < homeOnlyFound.Count; i++)
            {
                var go = homeOnlyFound[i];
                if (go != null && go.activeSelf != atHome) go.SetActive(atHome);
            }

            // A tela da aba cobre a barra de cima (a "Coming soon" a traz para a frente); só o menu inferior fica por cima.
            if (tabs[index].screen != null)
            {
                BringToFront(tabs[index].screen.transform);
                BringToFront(tabs[index].button != null ? tabs[index].button.transform : null);
            }
            var target = tabs[index].button != null ? (RectTransform)tabs[index].button.transform : null;
            if (indicator != null && target != null)
            {
                indicator.gameObject.SetActive(true);
                var p = indicator.position;
                indicator.position = new Vector3(target.position.x, p.y, p.z);
            }
            RefreshTabLabels();
            ShowComingSoon(index);
        }

        // ---------- O que só existe na aba inicial ----------

        readonly List<GameObject> homeOnlyFound = new List<GameObject>();

        /// Monta a lista do que some fora da Home. Sem nada arrastado no Inspector, procura o HUD de cima
        /// pelo nome, para funcionar sem ninguém ter que ligar o campo à mão.
        void ResolveHomeOnly()
        {
            homeOnlyFound.Clear();
            for (var i = 0; i < homeOnly.Length; i++)
                if (homeOnly[i] != null && !homeOnlyFound.Contains(homeOnly[i])) homeOnlyFound.Add(homeOnly[i]);
            if (homeOnlyFound.Count > 0) return;

            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child.name == "TopHud") { homeOnlyFound.Add(child.gameObject); return; }
        }

        // ---------- Abas sem tela: tela provisória "Coming soon" ----------

        int HomeTab => Mathf.Clamp(startTab, 0, Mathf.Max(0, tabs.Length - 1));

        void ShowComingSoon(int index)
        {
            var tab = tabs[index];
            if (!comingSoonForEmptyTabs || tab.screen != null || index == HomeTab)
            {
                if (comingSoon != null) comingSoon.Hide();
                return;
            }
            try
            {
                if (comingSoon == null)
                    comingSoon = ComingSoonScreen.Create(content != null ? content.transform : transform, levelText != null ? levelText.font : null);
                if (!comingSoonWired)
                {
                    comingSoonWired = true;
                    comingSoon.Closed += () => Select(HomeTab); // Voltar = aba inicial
                }
                // A tela cobre o mapa e o Play; a barra de cima e o menu inferior continuam por cima dela.
                if (content != null && comingSoon.transform.parent == content.transform)
                {
                    comingSoon.transform.SetAsLastSibling();
                    BringToFront(coinsText != null ? coinsText.transform : null);
                    BringToFront(tab.button != null ? tab.button.transform : null);
                }
                TabTitle(tab, out var pt, out var en);
                comingSoon.Show(pt, en);
            }
            catch (Exception e) { Debug.LogError("Royal Aves: a tela inicial não conseguiu abrir a tela \"Coming soon\": " + e, this); }
        }

        /// Põe por último (desenhado por cima) o filho direto de Content que contém "inner".
        void BringToFront(Transform inner)
        {
            if (inner == null || content == null) return;
            var root = content.transform;
            while (inner.parent != null && inner.parent != root) inner = inner.parent;
            if (inner.parent == root) inner.SetAsLastSibling();
        }

        /// Título da aba para a tela provisória: o do Inspector ou, vazio, deduzido do nome do botão.
        static void TabTitle(Tab tab, out string pt, out string en)
        {
            pt = tab.comingSoonTitlePt; en = tab.comingSoonTitleEn;
            if (!string.IsNullOrEmpty(pt) || !string.IsNullOrEmpty(en))
            {
                if (string.IsNullOrEmpty(pt)) pt = en;
                if (string.IsNullOrEmpty(en)) en = pt;
                return;
            }
            var name = tab.button != null ? tab.button.name : "";
            if (name.StartsWith("Tab", StringComparison.Ordinal)) name = name.Substring(3);
            switch (name)
            {
                case "Events": pt = "Eventos"; en = "Events"; break;
                case "Collection": pt = "Coleção"; en = "Collection"; break;
                case "Ranking": pt = "Ranking"; en = "Ranking"; break;
                case "Shop": pt = "Loja"; en = "Shop"; break;
                case "Team": case "Teams": pt = "Equipes"; en = "Teams"; break;
                case "Empty": case "": pt = en = ""; break; // aba ainda sem nome: só "Coming soon"
                default: pt = en = name; break;
            }
        }
    }
}
