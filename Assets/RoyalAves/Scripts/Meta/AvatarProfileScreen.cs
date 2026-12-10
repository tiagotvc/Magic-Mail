using System;
using SweetSugar.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    internal sealed class AvatarProfileScreen
    {
        static readonly Color Cream = new Color32(255, 238, 185, 255);
        static readonly Color Ink = new Color32(64, 16, 87, 255);
        static readonly Color Brown = new Color32(112, 55, 5, 255);
        readonly AvatarProfileArt art;
        readonly RectTransform overlay;
        readonly Image hudFrame, hudPortrait;
        readonly TMP_FontAsset font;
        readonly GameObject homeContent;
        RectTransform currentPage;
        string draftName;
        int draftAvatar, draftFrame;

        public AvatarProfileScreen(GameObject content, Image hud, AvatarProfileArt art, TMP_FontAsset font)
        {
            homeContent = content;
            this.art = art;
            this.font = font;
            hudFrame = hud;
            hudPortrait = Picture(hud.rectTransform, "Profile portrait", null, .10f, .10f, .8f, .8f);
            hudPortrait.preserveAspect = true;

            overlay = Box(content.transform, "Avatar Profile", 0, 0, 1, 1);
            var shade = overlay.gameObject.AddComponent<Image>();
            shade.color = new Color(0, 0, 0, .84f);
            overlay.gameObject.SetActive(false);

            hud.raycastTarget = true;
            var button = hud.GetComponent<Button>();
            if (button == null) button = hud.gameObject.AddComponent<Button>();
            button.targetGraphic = hud;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(Open);
            if (hud.GetComponent<ButtonPopPress>() == null) hud.gameObject.AddComponent<ButtonPopPress>();
            RefreshHud();
        }

        public void RefreshHud()
        {
            hudFrame.sprite = Frame(MetaProgress.AvatarFrame);
            hudPortrait.sprite = Portrait(MetaProgress.Avatar);
        }

        public void Close()
        {
            overlay.gameObject.SetActive(false);
            ClearPage();
        }

        public void FitPage()
        {
            if (currentPage == null) return;
            var bounds = overlay.rect;
            var scale = Mathf.Min(bounds.width / 1080f, bounds.height / 1980f);
            if (scale > 0f) currentPage.localScale = Vector3.one * scale;
        }

        void Open()
        {
            if (!homeContent.activeInHierarchy) return;
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            ShowProfile();
        }

        void ShowProfile()
        {
            RefreshHud();
            var page = Page();
            Picture(page, "Profile card", art.profileCard, 28, 64, 1027, 398);
            PortraitWithFrame(page, MetaProgress.Avatar, MetaProgress.AvatarFrame, 75, 117, 193, 185);
            EditButton(page, 55, 246, BeginEdit);
            var name = Label(page, "Player name", MetaProgress.ProfileName, 296, 107, 475, 94, 68, Cream);
            name.richText = false;
            Picture(page, "Guild field", art.guildField, 337, 256, 379, 88);
            Picture(page, "Guild flag", art.GuildFlag, 305, 240, 130, 120);
            var guild = RoyalAves.Guilds.GuildService.Current?.name ?? MetaProgress.CurrentTeam?.name;
            var guildLabel = Label(page, "Guild name", guild ?? L("Sem guilda", "No guild"), 438, 257, 260, 86, 47, Cream);
            guildLabel.richText = false;
            Picture(page, "Level flag", art.levelFlag, 793, 41, 224, 316);
            Label(page, "Level", L("Nível", "Level"), 812, 130, 184, 78, 55, new Color32(255, 215, 30, 255));
            Label(page, "Level number", HomeScreen.CurrentLevel().ToString(), 812, 218, 184, 93, 78, Color.white);

            Picture(page, "Statistics card", art.statsCard, 27, 492, 1027, 696);
            Picture(page, "Statistics ribbon", art.statsRibbon, 108, 471, 861, 164);
            Label(page, "Statistics", L("Estatísticas Gerais", "General Statistics"), 178, 486, 713, 78, 64, Cream);
            Stat(page, 266, art.firstTryIcon, L("Vitórias de primeira", "First-try wins"), "—");
            Stat(page, 540, art.TotalIcon, L("Vitórias totais de níveis", "Total levels won"), MetaProgress.LevelsWon.ToString());
            Stat(page, 805, art.WeeklyIcon, L("Maior vitória semanal", "Best weekly wins"), "—");
            CloseButton(page, 916, 7, 124, Close);
        }

        void Stat(RectTransform page, int x, Sprite icon, string title, string value)
        {
            Picture(page, title + " icon", icon, x - 75, 700, 150, 147).preserveAspect = true;
            Label(page, title, title, x - 126, 853, 252, 46, 27, Ink);
            Picture(page, title + " field", art.statField, x - 96, 900, 192, 59);
            Label(page, title + " value", value, x - 96, 900, 192, 59, 38, Ink);
        }

        void BeginEdit()
        {
            draftName = MetaProgress.ProfileName;
            draftAvatar = MetaProgress.Avatar;
            draftFrame = MetaProgress.AvatarFrame;
            ShowEditor(0);
        }

        void ShowEditor(int tab)
        {
            var page = Page();
            Picture(page, "Edit panel", art.editBase, 28, 169, 1024, 1638);
            DialogHeader(page, L("Editar perfil", "Edit profile"), ShowProfile);
            PortraitWithFrame(page, draftAvatar, draftFrame, 189, 424, 193, 185);
            var preview = Label(page, "Name preview", draftName, 426, 472, 336, 97, 57, Brown);
            preview.richText = false;
            EditButton(page, 773, 475, ShowNameEditor, 102, 92);

            var labels = new[] { "Avatar", L("Nome", "Name"), L("Moldura", "Frame") };
            for (var i = 0; i < labels.Length; i++)
            {
                var index = i;
                var button = ActionButton(page, labels[i], tab == i ? art.activeTabs[i] : art.tabs[i],
                    174 + i * 239, 747, 242, 110, () => ShowEditor(index));
                Label(button, "Label", labels[i], 0, 0, 1, 1, 60, Cream);
            }

            if (tab == 0)
            {
                AvatarOption(page, 1, 222, 938);
                AvatarOption(page, 2, 449, 938);
                AvatarOption(page, 0, 672, 938);
                AvatarOption(page, 3, 459, 1148);
            }
            else if (tab == 1)
            {
                var field = ActionButton(page, "Edit name", art.nameField, 200, 911, 674, 118, ShowNameEditor);
                var label = Label(field, "Player name", draftName, .05f, 0, .73f, 1, 54, Brown);
                label.richText = false;
                Picture(field, "Pencil", art.editIcon, .82f, .19f, .11f, .62f).preserveAspect = true;
            }
            else
            {
                for (var i = 0; i < art.frames.Length; i++)
                {
                    var index = i;
                    var x = 190 + i * 222;
                    ActionButton(page, "Frame " + (i + 1), art.frames[i], x, 900, 190, 185, () =>
                    {
                        draftFrame = index;
                        ShowEditor(2);
                    });
                    if (i == draftFrame) Picture(page, "Selected frame", art.Check, x + 135, 1024, 62, 62);
                }
            }

            SaveButton(page, 289, 1380, () =>
            {
                MetaProgress.SetProfile(draftName, draftAvatar, draftFrame);
                ShowProfile();
            });
        }

        void AvatarOption(RectTransform page, int index, int x, int y)
        {
            var selected = index == draftAvatar;
            var button = ActionButton(page, "Portrait " + (index + 1), selected ? art.selectedFrame : art.optionFrame,
                x, y, 185, 177, () =>
                {
                    draftAvatar = index;
                    ShowEditor(0);
                });
            Picture(button, "Portrait", Portrait(index), .073f, .073f, .854f, .854f).preserveAspect = true;
            if (selected) Picture(page, "Selected portrait", art.Check, x + 134, y + 118, 74, 74);
        }

        void ShowNameEditor()
        {
            var page = Page();
            Picture(page, "Name panel", art.nameBase, 28, 168, 1024, 1087);
            DialogHeader(page, L("Alterar nome de usuário", "Change player name"), () => ShowEditor(1));
            Label(page, "Name prompt", L("Digite o novo nome", "Enter your new name"), 152, 363, 776, 77, 58, Cream);
            var field = Picture(page, "Name input", art.nameField, 194, 554, 685, 105);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<TMP_InputField>();
            var viewport = Box(field.transform, "Text viewport", .04f, .05f, .92f, .9f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var text = Label(viewport, "Input text", "", 0, 0, 1, 1, 55, Brown);
            text.enableAutoSizing = false;
            text.richText = false;
            input.targetGraphic = field;
            input.textViewport = viewport;
            input.textComponent = text;
            input.richText = false;
            input.characterLimit = 30;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.SetTextWithoutNotify(draftName);
            var save = SaveButton(page, 280, 834, () =>
            {
                var name = input.text.Trim();
                if (name.Length == 0) return;
                draftName = name;
                ShowEditor(1);
            });
            save.interactable = !string.IsNullOrWhiteSpace(input.text);
            input.onValueChanged.AddListener(value => save.interactable = !string.IsNullOrWhiteSpace(value));
        }

        RectTransform Page()
        {
            ClearPage();
            currentPage = Box(overlay, "Profile page", .5f, 0, 0, 0);
            currentPage.pivot = new Vector2(.5f, 1f);
            currentPage.anchoredPosition = Vector2.zero;
            currentPage.sizeDelta = new Vector2(1080f, 1980f);
            FitPage();
            return currentPage;
        }

        void ClearPage()
        {
            if (currentPage == null) return;
            currentPage.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(currentPage.gameObject);
            currentPage = null;
        }

        void DialogHeader(RectTransform page, string title, Action close)
        {
            Picture(page, "Title ribbon", art.dialogRibbon, 73, 80, 891, 320);
            Label(page, "Dialog title", title, 172, 117, 710, 118, 68, Cream);
            CloseButton(page, 873, 155, 153, close);
        }

        void CloseButton(RectTransform page, int x, int y, int size, Action action)
        {
            var button = ActionButton(page, "Close", art.roundBorder, x, y, size, size, action);
            Picture(button, "Red face", art.closeFace, .07f, .07f, .86f, .86f);
            Picture(button, "Cross", art.CloseIcon, .27f, .25f, .46f, .5f).preserveAspect = true;
        }

        void EditButton(RectTransform page, int x, int y, Action action, int width = 75, int height = 72)
        {
            var button = ActionButton(page, "Edit profile", art.editFace, x, y, width, height, action);
            Picture(button, "Pencil", art.editIcon, .225f, .225f, .55f, .55f).preserveAspect = true;
        }

        Button SaveButton(RectTransform page, int x, int y, Action action)
        {
            var button = ActionButton(page, "Save", art.saveBorder, x, y, 503, 227, action);
            Picture(button, "Green face", art.saveFace, .047f, .11f, .906f, .78f);
            Label(button, "Save label", L("Salvar", "Save"), 0, 0, 1, 1, 94, Cream);
            return button.GetComponent<Button>();
        }

        void PortraitWithFrame(RectTransform page, int avatar, int frame, int x, int y, int width, int height)
        {
            var border = Picture(page, "Avatar frame", Frame(frame), x, y, width, height);
            Picture(border.rectTransform, "Portrait", Portrait(avatar), .10f, .10f, .8f, .8f).preserveAspect = true;
        }

        Sprite Portrait(int index) => art.portraits[index >= 0 && index < art.portraits.Length ? index : 0];
        Sprite Frame(int index) => art.frames[index >= 0 && index < art.frames.Length ? index : 0];
        string L(string portuguese, string english) => LocalizedImage.Current == GameLanguage.Portuguese ? portuguese : english;

        static RectTransform ActionButton(RectTransform parent, string name, Sprite sprite, int x, int y, int width, int height, Action action)
        {
            var image = Picture(parent, name, sprite, x, y, width, height);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
                action();
            });
            return image.rectTransform;
        }

        TMP_Text Label(RectTransform parent, string name, string value, int x, int y, int width, int height, int size, Color color)
        {
            return Label(parent, name, value, x / 1080f, y / 1980f, width / 1080f, height / 1980f, size, color);
        }

        TMP_Text Label(RectTransform parent, string name, string value, float x, float y, float width, float height, int size, Color color)
        {
            var label = Box(parent, name, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = value;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14;
            label.fontSizeMax = size;
            label.fontSize = size;
            return label;
        }

        static Image Picture(RectTransform parent, string name, Sprite sprite, int x, int y, int width, int height)
        {
            return Picture(parent, name, sprite, x / 1080f, y / 1980f, width / 1080f, height / 1980f);
        }

        static Image Picture(RectTransform parent, string name, Sprite sprite, float x, float y, float width, float height)
        {
            var image = Box(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x, 1 - y - height);
            rect.anchorMax = new Vector2(x + width, 1 - y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
