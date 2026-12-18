using SweetSugar.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    public sealed class AvatarProfileScreen : MonoBehaviour
    {
        [SerializeField] AvatarProfileArt art;
        [SerializeField] RectTransform layout;
        [SerializeField] GameObject profile, editor, nameEditor;
        [SerializeField] Image profileFrame, profilePortrait, previewFrame, previewPortrait;
        [SerializeField] TMP_Text playerName, guildName, levelTitle, levelNumber, statisticsTitle;
        [SerializeField] TMP_Text firstTryTitle, totalTitle, weeklyTitle, totalWins;
        [SerializeField] TMP_Text editorTitle, nameTitle, namePrompt, namePreview;
        [SerializeField] TMP_Text editorSaveLabel, nameSaveLabel;
        [SerializeField] TMP_Text[] tabLabels;
        [Tooltip("Arte de cada aba (neto do botão, para o ButtonPopPress não desfazer o espelhamento).")]
        [SerializeField] Image[] tabFaces;
        [SerializeField] Button[] tabs, avatarOptions, frameOptions;
        [SerializeField] GameObject[] tabPages, avatarChecks, frameChecks;
        [Tooltip("Aba Nome: um botão por estilo de NameStyles, com o nome do jogador escrito no estilo.")]
        [SerializeField] Button[] nameOptions;
        [SerializeField] GameObject[] nameChecks;
        [SerializeField] TMP_Text[] nameOptionTexts;
        [SerializeField] Button profileClose, profileEdit, editorClose, previewEdit, editorSave, nameClose, nameSave;
        [SerializeField] TMP_InputField nameInput;

        Image hudFrame, hudPortrait;
        string draftName;
        int draftAvatar, draftFrame, draftNameStyle, currentTab;

        internal void Bind(Image hud)
        {
            hudFrame = hud;
            var portrait = new GameObject("Profile portrait", typeof(RectTransform), typeof(Image)) { layer = hud.gameObject.layer };
            var rect = (RectTransform)portrait.transform;
            rect.SetParent(hud.transform, false);
            rect.anchorMin = Vector2.one * .1f;
            rect.anchorMax = Vector2.one * .9f;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            hudPortrait = portrait.GetComponent<Image>();
            hudPortrait.preserveAspect = true;
            hudPortrait.raycastTarget = false;

            hud.raycastTarget = true;
            var button = hud.GetComponent<Button>();
            if (button == null) button = hud.gameObject.AddComponent<Button>();
            button.targetGraphic = hud;
            button.transition = Selectable.Transition.None;
            Wire(button, Open);
            if (hud.GetComponent<ButtonPopPress>() == null) hud.gameObject.AddComponent<ButtonPopPress>();

            Wire(profileClose, Close);
            Wire(profileEdit, BeginEdit);
            Wire(editorClose, ShowProfile);
            Wire(previewEdit, ShowNameEditor);
            Wire(editorSave, SaveProfile);
            Wire(nameClose, () => ShowEditor(currentTab));
            Wire(nameSave, SaveName);
            nameInput.onValueChanged.AddListener(UpdateNameSave);

            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                Wire(tabs[i], () => ShowEditor(index));
            }
            for (var i = 0; i < avatarOptions.Length; i++)
            {
                var index = i;
                Wire(avatarOptions[i], () => { draftAvatar = index; RefreshPreview(); });
            }
            for (var i = 0; i < frameOptions.Length; i++)
            {
                var index = i;
                Wire(frameOptions[i], () => { draftFrame = index; RefreshPreview(); });
            }
            if (nameOptions != null)
                for (var i = 0; i < nameOptions.Length; i++)
                {
                    var index = i;
                    Wire(nameOptions[i], () => { draftNameStyle = index; RefreshPreview(); });
                }

            Close();
            RefreshHud();
        }

        void Open()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            FitPage();
            ShowProfile();
        }

        internal void RefreshHud()
        {
            if (hudFrame == null) return;
            hudFrame.sprite = Frame(MetaProgress.AvatarFrame);
            hudPortrait.sprite = Portrait(MetaProgress.Avatar);
        }

        internal void Close() => gameObject.SetActive(false);

        public void FitPage()
        {
            if (!gameObject.activeInHierarchy) return;
            var bounds = ((RectTransform)transform).rect;
            var inset = NotchInset();
            var scale = Mathf.Min(bounds.width / 1080f, (bounds.height - inset) / 1980f);
            if (scale > 0f) layout.localScale = Vector3.one * scale;
            // a página é presa no topo: desce o quanto o notch cobre
            var at = ((RectTransform)layout).anchoredPosition;
            ((RectTransform)layout).anchoredPosition = new Vector2(at.x, -inset);
            FitWindow(editor, editorTitle, true);
            FitWindow(nameEditor, nameTitle, false);
        }

        // Altura da modal de jogar contando a faixa que passa do topo (PreGameModalView.aboveNormal).
        const float RibbonAbove = 125f;

        // "Editar perfil" e "Digite seu nome" com o mesmo tamanho na tela da modal de jogar (RoyalAves.UI.ModalFit).
        // A página inteira é escalada, então o conteúdo acompanha a moldura. "centred" também põe no mesmo lugar; sem
        // ele a janela mantém a altura dela (a do nome fica mais para cima por causa do teclado).
        void FitWindow(GameObject page, TMP_Text title, bool centred)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (page == null || title == null || canvas == null) return;
            var window = (RectTransform)title.transform.parent;
            var rt = (RectTransform)page.transform;
            var screen = (RectTransform)canvas.rootCanvas.transform;
            var area = RoyalAves.UI.ModalFit.SafeArea(screen);
            if (area.width <= 0f || area.height <= 0f) return;
            rt.localScale = Vector3.one;
            rt.anchoredPosition = Vector2.zero;
            var current = Mathf.Abs(window.lossyScale.x);
            if (current < 0.00001f) return;
            var scale = RoyalAves.UI.ModalFit.Scale(area, PreGameModalView.FrameWidth, PreGameModalView.PanelHeight + RibbonAbove);
            var target = window.TransformPoint(window.rect.center);
            if (centred)
                target = screen.TransformPoint((Vector3)RoyalAves.UI.ModalFit.Centre(area) + Vector3.down * (RibbonAbove * 0.5f * scale));
            var k = scale * Mathf.Abs(screen.lossyScale.x) / current;
            rt.localScale = new Vector3(k, k, 1f);
            var delta = target - window.TransformPoint(window.rect.center);
            rt.position += new Vector3(delta.x, delta.y, 0f);
        }

        // Altura, em unidades desta tela, que fica atrás do notch ou da barra de status.
        float NotchInset()
        {
            var canvas = GetComponentInParent<Canvas>();
            var area = Screen.safeArea;
            if (canvas == null || Screen.height - area.yMax < 1f) return 0f;
            var root = canvas.rootCanvas;
            var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            var rt = (RectTransform)transform;
            Vector2 safe;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, new Vector2(area.center.x, area.yMax), camera, out safe)) return 0f;
            return Mathf.Max(0f, rt.rect.yMax - safe.y);
        }

        void ShowProfile()
        {
            ShowPage(profile);
            RefreshHud();
            playerName.text = MetaProgress.ProfileName;
            Style(playerName, MetaProgress.NameStyle);
            guildName.text = RoyalAves.Guilds.GuildService.Current?.name ?? MetaProgress.CurrentTeam?.name ?? L("Sem guilda", "No guild");
            levelTitle.text = L("Nível", "Level");
            levelNumber.text = HomeScreen.CurrentLevel().ToString();
            statisticsTitle.text = L("Estatísticas Gerais", "General Statistics");
            firstTryTitle.text = L("Vitória de Primeira", "First-try wins");
            totalTitle.text = L("Vitórias Totais de Níveis", "Total levels won");
            weeklyTitle.text = L("Maior Vitória Semanal", "Best weekly wins");
            totalWins.text = MetaProgress.LevelsWon.ToString();
            profileFrame.sprite = Frame(MetaProgress.AvatarFrame);
            profilePortrait.sprite = Portrait(MetaProgress.Avatar);
        }

        void BeginEdit()
        {
            draftName = MetaProgress.ProfileName;
            draftAvatar = MetaProgress.Avatar;
            draftFrame = MetaProgress.AvatarFrame;
            draftNameStyle = NameStyles.Clamp(MetaProgress.NameStyle);
            ShowEditor(0);
        }

        void ShowEditor(int tab)
        {
            ShowPage(editor);
            editorTitle.text = L("Editar perfil", "Edit profile");
            editorSaveLabel.text = L("Salvar", "Save");
            currentTab = tab;
            var titles = tabs.Length >= 3 ? new[] { "Avatar", L("Nome", "Name"), L("Moldura", "Frame") } : new[] { "Avatar", L("Moldura", "Frame") };
            for (var i = 0; i < tabLabels.Length && i < titles.Length; i++) tabLabels[i].text = titles[i];
            var threePart = art.tabSide != null && art.tabMiddle != null && tabs.Length >= 3;
            for (var i = 0; i < tabs.Length; i++)
            {
                var on = i == tab;
                if (threePart)
                {
                    // abas em 3 partes (verdes, 18/12/2026): a lateral tem a ponta redonda à esquerda nos dois estados;
                    // a da direita é a mesma arte espelhada.
                    var side = i == 0 || i == tabs.Length - 1;
                    tabFaces[i].sprite = side ? (on ? art.tabSidePressed : art.tabSide) : (on ? art.tabMiddlePressed : art.tabMiddle);
                    tabFaces[i].rectTransform.localScale = new Vector3(i == tabs.Length - 1 ? -1f : 1f, 1f, 1f);
                }
                else
                {
                    tabFaces[i].sprite = on ? art.tabSelected : art.tabIdle;
                    // A arte selecionada tem a ponta redonda à esquerda e a outra à direita: espelha quando o lado não bate.
                    var roundLeft = i == 0;
                    tabFaces[i].rectTransform.localScale = new Vector3(on == roundLeft ? 1f : -1f, 1f, 1f);
                }
                tabPages[i].SetActive(on);
            }
            RefreshPreview();
        }

        void RefreshPreview()
        {
            namePreview.text = draftName;
            Style(namePreview, draftNameStyle);
            previewFrame.sprite = Frame(draftFrame);
            previewPortrait.sprite = Portrait(draftAvatar);
            for (var i = 0; i < avatarOptions.Length; i++)
            {
                var selected = i == draftAvatar;
                avatarOptions[i].image.sprite = selected ? art.selectedFrame : art.optionFrame;
                avatarChecks[i].SetActive(selected);
            }
            for (var i = 0; i < frameChecks.Length; i++) frameChecks[i].SetActive(i == draftFrame);
            if (nameOptions != null)
                for (var i = 0; i < nameOptions.Length; i++)
                {
                    if (nameChecks != null && i < nameChecks.Length && nameChecks[i] != null) nameChecks[i].SetActive(i == draftNameStyle);
                    if (nameOptionTexts != null && i < nameOptionTexts.Length && nameOptionTexts[i] != null)
                    {
                        nameOptionTexts[i].text = draftName;
                        Style(nameOptionTexts[i], i);
                    }
                }
        }

        void ShowNameEditor()
        {
            ShowPage(nameEditor);
            nameTitle.text = L("Digite seu nome", "Enter your name");
            if (namePrompt != null) namePrompt.text = L("Digite o novo nome", "Enter your new name");   // escondido na modal nova (o título já pede o nome)
            nameSaveLabel.text = L("Salvar", "Save");
            nameInput.SetTextWithoutNotify(draftName);
            UpdateNameSave(draftName);
        }

        void UpdateNameSave(string value) => nameSave.interactable = !string.IsNullOrWhiteSpace(value);

        void SaveName()
        {
            var name = nameInput.text.Trim();
            if (name.Length == 0) return;
            draftName = name;
            ShowEditor(currentTab);
        }

        void SaveProfile()
        {
            MetaProgress.SetProfile(draftName, draftAvatar, draftFrame, draftNameStyle);
            ShowProfile();
        }

        void ShowPage(GameObject page)
        {
            profile.SetActive(page == profile);
            editor.SetActive(page == editor);
            nameEditor.SetActive(page == nameEditor);
        }

        static void Style(TMP_Text text, int style)
        {
            if (text == null) return;
            var styled = text.GetComponent<StyledName>();
            if (styled == null) styled = text.gameObject.AddComponent<StyledName>();
            styled.Apply(style);
        }

        Sprite Portrait(int index) => art.portraits[index >= 0 && index < art.portraits.Length ? index : 0];
        Sprite Frame(int index) => art.frames[index >= 0 && index < art.frames.Length ? index : 0];
        static string L(string pt, string en) => LocalizedImage.Current == GameLanguage.Portuguese ? pt : en;

        static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick.AddListener(() =>
            {
                if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
                action();
            });
        }
    }
}
