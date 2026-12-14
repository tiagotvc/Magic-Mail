// Monta o prefab da modal nova de compra de power-up (Resources/UI/BoostShopModal.prefab) com a janela roxa de
// Assets/Royal Postman Art/Screens/BoostShop/Pngs e as peças que o jogo já tem (faixa, botão verde, botão azul do
// vídeo, moeda, X padrão).
//   Royal Aves > Modal de compra de power-up > Montar prefab novo   (apaga e refaz; ajustes à mão no prefab se perdem)
// As medidas estão em pixels da arte da janela (panel.png, 894x1275), com o zero no canto de cima à esquerda, como no
// PreGameModalBuilder, de onde vêm as funções de montagem. A ligação com o jogo fica em BoostShopModal.
using System.IO;
using RoyalAves.Meta;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static RoyalAves.EditorTools.PreGameModalBuilder;

namespace RoyalAves.EditorTools
{
    public static class BoostShopModalBuilder
    {
        const string Panel = "Assets/Royal Postman Art/Screens/BoostShop/Pngs/panel.png";
        const string PrefabPath = "Assets/Royal Postman Art/Resources/UI/BoostShopModal.prefab";
        // Artes que já existem no projeto e são reaproveitadas.
        const string Ribbon = "Assets/Royal Postman Art/Screens/PreGame/Pngs/ribbon.png";
        const string Modal = "Assets/Royal Postman Art/Screens/Modal/";
        const string CloseArt = "Assets/Royal Postman Art/Screens/Configurations/Pngs/Buttons/Close/";

        // Força dos raios atrás da figura (0 = invisível, 1 = branco cheio).
        const float RaysAlpha = 0.28f;

        [MenuItem("Royal Aves/Modal de compra de power-up/Montar prefab novo")]
        static void BuildFromMenu()
        {
            if (File.Exists(PrefabPath) && !EditorUtility.DisplayDialog("Modal de compra de power-up",
                    "O prefab já existe. Montar de novo apaga os ajustes feitos à mão nele.", "Montar de novo", "Cancelar")) return;
            Build();
        }

        public static void Build()
        {
            LoadTextStyle();

            var root = new GameObject("BoostShopModal", typeof(RectTransform));
            var rootRt = (RectTransform)root.transform;
            Stretch(rootRt);
            var view = root.AddComponent<BoostShopModalView>();

            // Fundo escuro: bem maior que a tela, para cobrir tudo mesmo se o pai não for a tela inteira.
            var dim = New("Dim", rootRt);
            dim.sizeDelta = new Vector2(6000f, 6000f);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            view.dim = Plain(dim);

            var panel = Picture("Panel", rootRt, Panel, BoostShopModalView.PanelWidth, BoostShopModalView.PanelHeight);
            panel.GetComponent<Image>().raycastTarget = true;      // tocar na janela não fecha a modal
            view.panel = panel;

            var ribbon = Picture("Ribbon", panel, Ribbon, 863, 227); At(ribbon, 447, 6);
            view.title = Label("Title", ribbon, "Color Potion", 78, 600, 130); Center(view.title.rectTransform, 6, 34);
            view.title.enableAutoSizing = true; view.title.fontSizeMax = 78; view.title.fontSizeMin = 46;

            // O quadro escuro já vem pintado na arte da janela (113..765 x 135..577): aqui entra só a figura.
            // Atrás dela, os raios brancos da modal antiga girando, recortados no formato do quadro.
            var box = Picture("RaysMask", panel, Modal + "pt2.png", 644, 434); At(box, 439, 356);
            box.GetComponent<Image>().preserveAspect = false;
            box.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var rays = Picture("Rays", box, Modal + "Explosão Radial Branca Transparente.png", 1100, 774); Center(rays, 0, 0);
            view.rays = rays.GetComponent<Image>();
            view.rays.color = new Color(1f, 1f, 1f, RaysAlpha);
            rays.gameObject.AddComponent<SpinningRays>().DegreesPerSecond = -25f;
            var icon = Picture("Icon", panel, null, 340, 340); At(icon, 439, 356);
            view.icon = icon.GetComponent<Image>();
            view.count = Label("Count", panel, "x3", 84, 220, 100); At(view.count.rectTransform, 668, 512);

            // A descrição ocupa o espaço entre o quadro e os botões, em até duas linhas.
            view.description = Label("Description", panel, "Comece o nível com uma poção de cor", 62, 760, 300); At(view.description.rectTransform, 447, 800);
            view.description.textWrappingMode = TMPro.TextWrappingModes.Normal;
            view.description.enableAutoSizing = true; view.description.fontSizeMax = 62; view.description.fontSizeMin = 36;

            // Os dois botões ficam lado a lado embaixo, entre os ornamentos, do tamanho dos da modal de vitória.
            // Comprar: o botão verde das outras telas, com a moeda e o preço.
            var buy = Picture("BuyButton", panel, Modal + "button_border.png", 344, 156); At(buy, 263, 1082); buy.localScale = Vector3.one * BottomButtonScale;
            var buyCenter = Inside(buy, Modal + "button_center.png");
            var coin = Picture("Coin", buyCenter, Modal + "coin.png", 64, 64); Center(coin, -84, 3);
            view.price = Label("Price", buyCenter, "900", 56, 190, 110); Center(view.price.rectTransform, 38, 3);
            view.price.enableAutoSizing = true; view.price.fontSizeMax = 56; view.price.fontSizeMin = 32;
            view.buy = MakeButton(buy, buyCenter, SoftPress);

            // Assistir vídeo: o botão azul da modal antiga, ao lado do de comprar.
            var watch = Picture("WatchButton", panel, Modal + "button_border.png", 344, 156); At(watch, 631, 1082); watch.localScale = Vector3.one * BottomButtonScale;
            var watchCenter = Inside(watch, Modal + "btn_blue.png");
            view.watchCenter = watchCenter.GetComponent<Image>();
            var film = Picture("Icon", watchCenter, Modal + "Ícone dourado de filme com play vermelho.png", 104, 74); Center(film, -92, 2);
            view.watchIcon = film.GetComponent<Image>();
            view.watchLabel = Label("Label", watchCenter, "Assistir", 46, 176, 100); Center(view.watchLabel.rectTransform, 40, 2);
            view.watchLabel.enableAutoSizing = true; view.watchLabel.fontSizeMax = 46; view.watchLabel.fontSizeMin = 26;
            view.watch = MakeButton(watch, watchCenter, SoftPress);

            // O X padrão das modais, sobre a ponta direita da faixa (mesma posição da modal pré-jogo).
            var close = Picture("CloseButton", panel, CloseArt + "border_close.png", 122, 122); At(close, 852, 30);
            var closeCenter = Picture("Center", close, CloseArt + "center_close.png", 101, 102); Center(closeCenter, 0, 0);
            var closeIcon = Picture("Icon", closeCenter, CloseArt + "icone_close.png", 64, 61); Center(closeIcon, 0, 0);
            view.close = MakeButton(close, closeCenter);

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("Royal Aves: prefab da modal de compra de power-up montado em " + PrefabPath);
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
