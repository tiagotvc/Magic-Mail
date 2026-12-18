// Monta os prefabs da modal de fim de fase (Resources/UI/LevelClearModal.prefab e LevelFailedModal.prefab) com a janela
// creme de Assets/Royal Postman Art/Screens/PreGame/Pngs/panel_clear.png e as peças que o jogo já tem (faixa, estrelas,
// raios, moeda, botões verde e azul, caveiras).
//   Royal Aves > Modal de vitória > Montar prefabs   (apaga e refaz; ajustes feitos à mão nos prefabs se perdem)
// As medidas estão em pixels da arte da janela (894x1275), com o zero no canto de cima à esquerda, como no
// PreGameModalBuilder, de onde vêm as funções de montagem. A ligação com o jogo fica em LevelClearModal.
using System.IO;
using RoyalAves.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static RoyalAves.EditorTools.PreGameModalBuilder;

namespace RoyalAves.EditorTools
{
    public static class LevelClearModalBuilder
    {
        const string Pngs = "Assets/Royal Postman Art/Screens/PreGame/Pngs/";
        const string ClearPrefab = "Assets/Royal Postman Art/Resources/UI/LevelClearModal.prefab";
        const string FailedPrefab = "Assets/Royal Postman Art/Resources/UI/LevelFailedModal.prefab";
        // Artes que já existem no projeto e são reaproveitadas.
        const string Modal = "Assets/Royal Postman Art/Screens/Modal/";
        const string Victory = "Assets/Royal Postman Art/Screens/Gameplay/Frames/vitoria/";
        const string Skulls = "Assets/Royal Postman Art/Resources/UI/Home/hard_skulls.png";
        const string Glow = "Assets/RoyalAves/Art/UI/Generated/glow.png";

        // Estrelas atrás da faixa: x, y (arte), tamanho e inclinação de cada uma (esquerda, direita, meio na frente).
        static readonly float[] StarX = { 262f, 632f, 447f }, StarY = { -178f, -178f, -212f }, StarSize = { 236f, 236f, 276f }, StarTilt = { 12f, -12f, 0f };
        static readonly int[] StarOrder = { 0, 2, 1 };       // posição na lista da modal: esquerda, meio, direita

        [MenuItem("Royal Aves/Modal de vitória/Montar prefabs")]
        static void BuildFromMenu()
        {
            if ((File.Exists(ClearPrefab) || File.Exists(FailedPrefab)) && !EditorUtility.DisplayDialog("Modal de vitória",
                    "Os prefabs já existem. Montar de novo apaga os ajustes feitos à mão neles.", "Montar de novo", "Cancelar")) return;
            Build();
        }

        public static void Build()
        {
            LoadTextStyle();
            BuildOne(false);
            BuildOne(true);
            AssetDatabase.SaveAssets();
            Debug.Log("Royal Aves: prefabs da modal de fim de fase montados em " + Path.GetDirectoryName(ClearPrefab));
        }

        static void BuildOne(bool failed)
        {
            var root = new GameObject(failed ? "LevelFailedModal" : "LevelClearModal", typeof(RectTransform));
            var rootRt = (RectTransform)root.transform;
            Stretch(rootRt);
            var view = root.AddComponent<LevelClearModalView>();
            view.failed = failed;
            view.above = failed ? 330f : 340f;

            // Fundo escuro: bem maior que a tela. Segura o toque, mas não fecha a modal.
            var dim = New("Dim", rootRt);
            dim.sizeDelta = new Vector2(6000f, 6000f);
            var dimImage = dim.gameObject.AddComponent<Image>(); dimImage.color = new Color(0f, 0f, 0f, 0.72f); dimImage.raycastTarget = true;

            if (!failed)
            {
                // Fogos: entre o fundo e a janela, para estourarem em volta dela.
                var fireworks = New("Fireworks", rootRt);
                view.fireworks = fireworks.gameObject.AddComponent<VictoryFireworks>();
                view.fireworks.Spark = LoadArt(Glow);
            }

            var panel = Picture("Panel", rootRt, Pngs + "panel_clear.png", LevelClearModalView.PanelWidth, LevelClearModalView.PanelHeight);
            panel.GetComponent<Image>().raycastTarget = true;
            view.panel = panel;

            if (failed)
            {
                var skulls = Picture("Skulls", panel, Skulls, 398, 249); At(skulls, 447, -205);
            }
            else
            {
                // Raios mágicos atrás das estrelas: o mesmo efeito da tela de vitória antiga (leque rosa e violeta com
                // pulsos de luz, StarRaysGraphic), no tamanho proporcional à janela nova.
                // Ficam recortados na linha do topo da janela, para não passarem por cima dela.
                var clip = New("RaysClip", panel); clip.sizeDelta = new Vector2(1700, 920); At(clip, 447, -450);
                clip.gameObject.AddComponent<RectMask2D>();
                var rays = New("Rays", clip); rays.sizeDelta = new Vector2(1450, 1450); Center(rays, 0, -280);
                var glow = rays.gameObject.AddComponent<RoyalAves.Effects.StarRaysGraphic>();
                glow.raycastTarget = false;
                view.rays = glow;

                view.goldStars = new RectTransform[3];
                for (var i = 0; i < 3; i++)
                {
                    var grey = Picture("Star" + (StarOrder[i] + 1), panel, Victory + "star_empty.png", StarSize[i], StarSize[i]); At(grey, StarX[i], StarY[i]);
                    grey.localRotation = Quaternion.Euler(0f, 0f, StarTilt[i]);
                    var gold = Picture("Gold", grey, Victory + "star.png", StarSize[i], StarSize[i]); Center(gold, 0, 0);
                    gold.gameObject.SetActive(false);
                    view.goldStars[StarOrder[i]] = gold;
                }
                var raysSetup = new SerializedObject(glow);
                raysSetup.FindProperty("target").objectReferenceValue = view.goldStars[0];
                raysSetup.FindProperty("strength").floatValue = 0.65f;
                raysSetup.FindProperty("fadeSeconds").floatValue = 0.35f;
                raysSetup.ApplyModifiedPropertiesWithoutUndo();
            }

            var ribbon = Picture("Ribbon", panel, Pngs + "ribbon.png", 863, 227); At(ribbon, 447, 6);
            view.title = Label("Title", ribbon, failed ? "Fase 5 falhou" : "Nível concluído!", 84, 610, 130); Center(view.title.rectTransform, 6, 34);
            Shrink(view.title, 84, 48);

            view.scoreLabel = Label("ScoreLabel", panel, "Pontuação", 64, 700, 90); At(view.scoreLabel.rectTransform, 447, 150);
            view.score = Label("Score", panel, "9500", 150, 760, 190); At(view.score.rectTransform, 447, 292);
            Shrink(view.score, 150, 70);
            view.rewardsLabel = Label("RewardsLabel", panel, failed ? "Não foi dessa vez" : "Recompensas", 62, 780, 90); At(view.rewardsLabel.rectTransform, 447, 486);
            Shrink(view.rewardsLabel, 62, 38);

            // O quadro já vem pintado na arte da janela (73..817 x 555..948).
            if (failed)
            {
                view.message = Label("Message", panel, "Acabaram os movimentos!\nTente de novo.", 60, 680, 330); At(view.message.rectTransform, 445, 751);
                view.message.textWrappingMode = TextWrappingModes.Normal;
                Shrink(view.message, 60, 34);
            }
            else
            {
                view.starsItem = Reward("Stars", panel, Victory + "star.png", 136, 652, out view.starsAmount, "x2");
                view.coinsItem = Reward("Coins", panel, Modal + "coin.png", 124, 850, out view.coinsAmount, "150");
            }

            // Botão azul: "x2" com o ícone de vídeo na vitória (anúncio que dobra as moedas); "Início" na derrota.
            var second = Picture("DoubleButton", panel, Modal + "button_border.png", 344, 156); At(second, 263, 1082); second.localScale = Vector3.one * BottomButtonScale;
            var secondCenter = Inside(second, Modal + "btn_blue.png");
            if (failed)
            {
                view.doubleLabel = Label("Label", secondCenter, "Início", 62, 280, 110); Center(view.doubleLabel.rectTransform, 0, 3);
            }
            else
            {
                var film = Picture("Icon", secondCenter, Modal + "Ícone dourado de filme com play vermelho.png", 112, 80); Center(film, -68, 2);
                view.doubleIcon = film.gameObject;
                view.doubleLabel = Label("Label", secondCenter, "x2", 72, 150, 110); Center(view.doubleLabel.rectTransform, 62, 3);
            }
            Shrink(view.doubleLabel, view.doubleLabel.fontSize, 32);
            view.doubleButton = MakeButton(second, secondCenter, SoftPress);

            var go = Picture("ContinueButton", panel, Modal + "button_border.png", 344, 156); At(go, 631, 1082); go.localScale = Vector3.one * BottomButtonScale;
            var goCenter = Inside(go, Modal + "button_center.png");
            view.continueLabel = Label("Label", goCenter, failed ? "De novo" : "Continuar", 62, 280, 110); Center(view.continueLabel.rectTransform, 0, 3);
            Shrink(view.continueLabel, 62, 32);
            view.continueButton = MakeButton(go, goCenter, SoftPress);

            var path = failed ? FailedPrefab : ClearPrefab;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            if (!failed) ApplyWeeklyLayout();
        }

        // ---- janela com a barra da semana: pontuação em cima, barra de 20 vitórias com o baú e o quadro das recompensas
        const string Padrao = Modal + "Padrao/";
        const string FillArt = Padrao + "FimDeFase/barra_semana_fill.png";

        [MenuItem("Royal Magic/Modal de vitória/Aplicar layout com a barra da semana")]
        public static void ApplyWeeklyLayout()
        {
            LoadTextStyle();
            ImportFill();
            SmoothChests();
            var root = PrefabUtility.LoadPrefabContents(ClearPrefab);
            try
            {
                var view = root.GetComponent<LevelClearModalView>();
                var panel = view.panel;
                foreach (var made in new[] { "Miolo", "RewardsFrame", "WeekBar", "WeekLabel", "WeekChest" })
                {
                    var before = panel.Find(made);
                    if (before != null) Object.DestroyImmediate(before.gameObject);
                }
                panel.GetComponent<Image>().sprite = LoadArt(Padrao + "Grande/borda_grande.png");
                var miolo = Picture("Miolo", panel, Padrao + "Grande/miolo_creme.png", 844, 1215); At(miolo, 446, 626.5f);
                miolo.SetAsFirstSibling();

                // conteúdo um pouco mais para cima e botões mais para baixo: folga maior entre o quadro das recompensas e os botões
                At(view.scoreLabel.rectTransform, 447, 128);
                At(view.score.rectTransform, 447, 258); view.score.rectTransform.sizeDelta = new Vector2(760, 150);
                Shrink(view.score, 110, 60);

                var bar = Picture("WeekBar", panel, Padrao + "FimDeFase/barra_semana.png", 693, 73); At(bar, 443, 418);
                var fill = New("Fill", bar);
                fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0f, 0.5f);
                fill.anchoredPosition = new Vector2((693f - 663f) * 0.5f, 0f); fill.sizeDelta = new Vector2(663, 48);
                var fillImage = fill.gameObject.AddComponent<Image>();
                fillImage.sprite = LoadArt(FillArt); fillImage.type = Image.Type.Sliced; fillImage.raycastTarget = false;
                view.weekFill = fill; view.weekFillWidth = 663f;
                view.weekCount = Label("Count", bar, "1/20", 46, 260, 64); Center(view.weekCount.rectTransform, 0, 2);
                var chest = Picture("WeekChest", panel, "Assets/Royal Postman Art/Screens/DailyReward/chest_silver_closed.png", 136, 126); At(chest, 762, 402);
                view.weekChest = chest.GetComponent<Image>();
                view.weekLabel = Label("WeekLabel", panel, "Vença 20 níveis na semana e ganhe uma caixa.", 30, 620, 46); At(view.weekLabel.rectTransform, 415, 480);
                view.weekLabel.fontSharedMaterial = PlainMaterial(view.weekLabel.fontSharedMaterial);      // sem contorno, como no mock
                view.weekLabel.color = new Color32(196, 98, 72, 255);
                Shrink(view.weekLabel, 30, 20);

                At(view.rewardsLabel.rectTransform, 447, 580);
                Shrink(view.rewardsLabel, 60, 38);
                var frame = Picture("RewardsFrame", panel, Padrao + "FimDeFase/recompensas_creme.png", 753, 295); At(frame, 445, 770);
                frame.SetSiblingIndex(view.starsItem.GetSiblingIndex());
                Row(view.starsItem, 710, 108);
                Row(view.coinsItem, 830, 100);

                At((RectTransform)view.doubleButton.transform, 263, 1086);
                At((RectTransform)view.continueButton.transform, 631, 1086);
                PrefabUtility.SaveAsPrefabAsset(root, ClearPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        static void Row(RectTransform item, float y, float icon)
        {
            At(item, 290, y); item.sizeDelta = new Vector2(360, 116);
            ((RectTransform)item.Find("Icon")).sizeDelta = new Vector2(icon, icon);
        }

        // Texto liso: sem contorno nem sombra.
        static Material PlainMaterial(Material source)
        {
            const string path = "Assets/RoyalAves/Fonts/LilitaOne Liso.mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (made != null) return made;
            made = new Material(source) { name = "LilitaOne Liso" };
            made.SetFloat("_OutlineWidth", 0f);
            made.SetColor("_UnderlayColor", Color.clear);
            made.DisableKeyword("UNDERLAY_ON");
            made.DisableKeyword("OUTLINE_ON");
            AssetDatabase.CreateAsset(made, path);
            return made;
        }

        // Os baús aparecem pequenos na barra: sem mipmap saíam serrilhados.
        static void SmoothChests()
        {
            foreach (var rarity in new[] { "bronze", "silver", "gold" })
                foreach (var state in new[] { "closed", "open" })
                {
                    if (!(AssetImporter.GetAtPath($"Assets/Royal Postman Art/Screens/DailyReward/chest_{rarity}_{state}.png") is TextureImporter importer) || importer.mipmapEnabled) continue;
                    importer.mipmapEnabled = true;
                    importer.filterMode = FilterMode.Trilinear;
                    importer.SaveAndReimport();
                }
        }

        // Pontas redondas de 24 px preservadas em qualquer largura (9 fatias).
        static void ImportFill()
        {
            LoadArt(FillArt);
            var importer = (TextureImporter)AssetImporter.GetAtPath(FillArt);
            var border = new Vector4(24, 0, 24, 0);
            if (importer.spriteBorder == border && importer.spriteImportMode == SpriteImportMode.Single) return;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }

        /// Linha de recompensa no quadro: ícone à esquerda e a quantidade ao lado, como no mock.
        static RectTransform Reward(string name, RectTransform panel, string icon, float iconSize, float y, out TMP_Text amount, string sample)
        {
            var item = New(name, panel); item.sizeDelta = new Vector2(360, 150); At(item, 290, y);
            var picture = Picture("Icon", item, icon, iconSize, iconSize); Center(picture, -112, 0);
            var text = Label("Amount", item, sample, 68, 230, 100); Center(text.rectTransform, 82, 2);
            text.alignment = TextAlignmentOptions.Left;
            Shrink(text, 68, 36);
            amount = text;
            return item;
        }

        static void Shrink(TMP_Text text, float max, float min)
        {
            text.enableAutoSizing = true; text.fontSizeMax = max; text.fontSizeMin = min;
        }

        /// Miolo de um botão dentro da moldura dourada (mesmas margens do botão verde das outras telas).
        // Os dois botões de baixo ficam um pouco menores que a arte, para não encostarem nos ornamentos dos cantos.
        const float BottomButtonScale = 0.88f;

        static RectTransform Inside(RectTransform frame, string path)
        {
            var center = Picture("Center", frame, path, 100, 100);
            center.anchorMin = new Vector2(0.047f, 0.11f); center.anchorMax = new Vector2(0.953f, 0.89f);
            center.offsetMin = center.offsetMax = Vector2.zero;
            center.GetComponent<Image>().preserveAspect = false;
            return center;
        }
    }
}
