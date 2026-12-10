// Monta a tela de ranking (aba "Ranking" do menu inferior) DENTRO do prefab CanvasGlobal, com as artes de
// Assets/Royal Postman Art/Screens/Ranking/Pngs, nas posições do ranking_page_mock.png:
//
//   Royal Aves > Tela de ranking > Criar no CanvasGlobal
//       cria CanvasGlobal/Home/Content/Ranking (fundo de papel, barra roxa com o título, fita "Top 3 players",
//       painel do pódio com os três cards, e a lista com a linha do jogador em verde), liga no campo "screen"
//       da aba Ranking da HomeScreen, põe o BottomBar por último e salva o prefab.
//
// Layout proporcional (fração da tela + AspectRatioFitter), igual ao AlbumScreenBuilder — ver o comentário de
// lá sobre por que medidas fixas em unidades estouram no celular.
//
// DUAS ARTES FALTAM no export de PNG (existem no PSD, em Source/ranking_page_source.psd):
//   - "Card_top_3": o painel roxo atrás do pódio. Está usando top3_panel_PLACEHOLDER.png, gerado por código.
//   - A fita do ranking (mais baixa e larga que a do álbum). Está usando a fita de Screens/Albuns.
// Exporte as duas e troque o sprite nos objetos "Podium" e "Ribbon".
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.EditorTools
{
    public static class RankingScreenBuilder
    {
        const string PrefabPath = "Assets/SweetSugar/Prefabs/CanvasGlobal.prefab";
        const string RankArt = "Assets/Royal Postman Art/Screens/Ranking/Pngs/";
        const string AlbumArt = "Assets/Royal Postman Art/Screens/Albuns/pngs/";
        const string FontPath = "Assets/RoyalAves/Fonts/LilitaOne SDF.asset";
        const string RankingTab = "TabRanking";

        // Tela do mock, em pixels.
        const float MockW = 1080f, MockH = 1980f;

        // Lista: até onde as posições vão e o vão entre linhas.
        const int MaxPositions = 1000;
        const float HeaderHeight = 0.84f * MockW;
        const float RowSpacing = 6f;

        // Cores tiradas do mock.
        static readonly Color SilverName = new Color32(97, 96, 124, 255);
        static readonly Color GoldName = new Color32(227, 81, 0, 255);
        static readonly Color BronzeName = new Color32(156, 48, 0, 255);
        static readonly Color RowName = new Color32(205, 33, 216, 255);
        static readonly Color RowGuild = new Color32(139, 18, 161, 255);

        [MenuItem("Royal Aves/Tela de ranking/Criar no CanvasGlobal")]
        static void BuildMenu()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root == null) { EditorUtility.DisplayDialog("Tela de ranking", "Não achei o prefab " + PrefabPath + ".", "OK"); return; }
            try
            {
                var home = root.GetComponentInChildren<HomeScreen>(true);
                if (home == null) { EditorUtility.DisplayDialog("Tela de ranking", "Não achei a HomeScreen dentro do CanvasGlobal.", "OK"); return; }

                var content = FindDeep(home.transform, "Content");
                if (content != null && content.Find(RankingScreen.ObjectName) != null
                    && !EditorUtility.DisplayDialog("Tela de ranking",
                        "Já existe um objeto Ranking no CanvasGlobal. Recriar apaga os ajustes feitos nele.", "Recriar", "Cancelar")) return;

                var message = Build(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Royal Aves: " + message);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// Entrada para rodar sem abrir o editor (-executeMethod RoyalAves.EditorTools.RankingScreenBuilder.BuildBatch).
        public static void BuildBatch()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root == null) { Debug.LogError("Royal Aves: não achei o prefab " + PrefabPath); EditorApplication.Exit(1); return; }
            try
            {
                var message = Build(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Royal Aves: " + message);
            }
            catch (System.Exception e) { Debug.LogError("Royal Aves: falhou ao montar a tela de ranking: " + e); EditorApplication.Exit(1); return; }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static string Build(GameObject canvasRoot)
        {
            var home = canvasRoot.GetComponentInChildren<HomeScreen>(true);
            if (home == null) throw new System.Exception("não há HomeScreen dentro do CanvasGlobal");
            var content = FindDeep(home.transform, "Content");
            if (content == null) throw new System.Exception("não achei Home/Content");

            var old = content.Find(RankingScreen.ObjectName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            // ---------- raiz ----------
            var screen = New(RankingScreen.ObjectName, content);
            Stretch(screen);
            var ranking = screen.gameObject.AddComponent<RankingScreen>();

            // ---------- fundo de papel ----------
            var background = New("Background", screen);
            Stretch(background);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.sprite = LoadSprite(RankArt + "paper_background.png");
            backgroundImage.raycastTarget = true; // segura os toques no mapa atrás
            var backgroundFitter = background.gameObject.AddComponent<AspectRatioFitter>();
            backgroundFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backgroundFitter.aspectRatio = 1189f / 1999f;

            // ---------- barra roxa + título ----------
            var bar = Picture("TopBar", screen, RankArt + "barra_superior.png", 1218f, 293f);
            SpanX(bar, MockW / 2f, 1218f, MockW);
            bar.anchorMin = new Vector2(bar.anchorMin.x, 1f);
            bar.anchorMax = new Vector2(bar.anchorMax.x, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;

            // Título: a arte PT ("Classificação", 1062x183) é bem mais larga que a EN ("Ranking", 681x185);
            // a caixa é do tamanho da PT e o preserveAspect encaixa a EN dentro dela.
            var title = Picture("Title", bar, RankArt + "title_PT.png", 1062f, 183f);
            SpanX(title, 518f - (MockW / 2f - 1218f / 2f), 1062f, 1218f);
            AnchorY(title, 172f, 293f);
            var localized = title.gameObject.AddComponent<LocalizedImage>();
            localized.SetSprite(GameLanguage.Portuguese, LoadSprite(RankArt + "title_PT.png"));
            localized.SetSprite(GameLanguage.English, LoadSprite(RankArt + "tittle_EN.png"));

            // ---------- painel do pódio ----------
            // TODO: trocar pelo export da camada "Card_top_3" do PSD.
            var podium = Picture("Podium", screen, RankArt + "top3_panel_PLACEHOLDER.png", 1070f, 755f);
            SpanX(podium, MockW / 2f, 1070f, MockW);
            AnchorY(podium, 792f, MockH);

            // Cards do pódio. Coordenadas do mock; o pai (Podium) ocupa x 5..1075 e y 414,5..1169,5.
            const float PanelL = 5f, PanelT = 414.5f, PanelW = 1070f, PanelH = 755f;
            var second = Card(podium, "Place2", "silver_card_png.png", 294f, 590f, 189f, 781f, PanelL, PanelT, PanelW, PanelH);
            var first = Card(podium, "Place1", "golden_card_png.png", 310f, 628f, 521f, 808f, PanelL, PanelT, PanelW, PanelH);
            var third = Card(podium, "Place3", "Bronze copiar.png", 294f, 590f, 849f, 781f, PanelL, PanelT, PanelW, PanelH);

            var place2 = Fill(second, font, "Player1", "200k", 294f, 590f, 42f, 486f,
                avatar: new Vector2(184f, 600f), nameY: 710f,
                chest: "silver_box.png", chestSize: new Vector2(141f, 156f), chestAt: new Vector2(172f, 822f),
                star: new Vector2(136f, 958f), pill: new Vector2(220f, 960f), nameColor: SilverName);
            var place1 = Fill(first, font, "Player10", "100", 310f, 628f, 366f, 494f,
                avatar: new Vector2(521f, 600f), nameY: 705f,
                chest: "golden_box.png", chestSize: new Vector2(201f, 215f), chestAt: new Vector2(518f, 844f),
                star: new Vector2(468f, 985f), pill: new Vector2(552f, 987f), nameColor: GoldName);
            var place3 = Fill(third, font, "Player10", "5", 294f, 590f, 702f, 486f,
                avatar: new Vector2(849f, 600f), nameY: 705f,
                chest: "cooper_box.png", chestSize: new Vector2(146f, 145f), chestAt: new Vector2(851f, 816f),
                star: new Vector2(796f, 958f), pill: new Vector2(880f, 960f), nameColor: BronzeName);

            // Medalhas (1º, 2º, 3º): filhas do painel, por cima dos cards.
            Badge(podium, "Badge2", "silver_frame.png", 114f, 111f, 185f, 1064f, PanelL, PanelT, PanelW, PanelH);
            Badge(podium, "Badge1", "golden_frame.png", 121f, 122f, 522f, 1097f, PanelL, PanelT, PanelW, PanelH);
            Badge(podium, "Badge3", "cooper_frame.png", 109f, 110f, 864f, 1061f, PanelL, PanelT, PanelW, PanelH);

            // ---------- fita "Top 3 players" ----------
            // TODO: trocar pelo export da fita do ranking (mais baixa que esta, do álbum).
            var ribbon = Picture("Ribbon", screen, AlbumArt + "ribbon_screens.png", 871f, 180f);
            SpanX(ribbon, 516f, 871f, MockW); // mesma largura da fita da tela de álbuns (tamanho nativo da arte)
            AnchorY(ribbon, 456f, MockH); // mesma altura da fita da tela de álbuns, para a troca de aba não "pular"
            var ribbonText = Text("Label", ribbon, font, "Top 3 players", 110f);
            Box(ribbonText.rectTransform, 0.14f, 0.90f, 0.17f, 0.62f);


            // ---------- lista (4ª posição até a milésima) ----------
            var list = New("List", screen);
            SpanX(list, MockW / 2f, 1010f, MockW);
            list.anchorMin = new Vector2(list.anchorMin.x, 1f - 1600f / MockH); // acima do BottomBar
            list.anchorMax = new Vector2(list.anchorMax.x, 1f - 1212f / MockH);
            list.offsetMin = new Vector2(list.offsetMin.x, 0f);
            list.offsetMax = new Vector2(list.offsetMax.x, 0f);
            TopStretch(Row(EnsureContent(list), font, "RowTemplate", "card_ranking_outros.png", "4º", "Blucheez42", "guildname", "0"));

            // ---------- liga o pódio e a fita no RankingScreen ----------
            var so = new SerializedObject(ranking);
            so.FindProperty("ribbonText").objectReferenceValue = ribbonText;
            var podiumProperty = so.FindProperty("podium");
            podiumProperty.arraySize = 3;
            WirePlace(podiumProperty.GetArrayElementAtIndex(0), place1);
            WirePlace(podiumProperty.GetArrayElementAtIndex(1), place2);
            WirePlace(podiumProperty.GetArrayElementAtIndex(2), place3);
            so.ApplyModifiedPropertiesWithoutUndo();

            // ---------- a página toda rola: pódio e fita entram no que rola, e a lista liga ----------
            PageScroll(screen, ranking);

            // ---------- liga na aba Ranking e deixa o menu por cima ----------
            var wired = WireTab(home, screen.gameObject);
            var bottomBar = content.Find("BottomBar");
            if (bottomBar != null)
            {
                bottomBar.SetAsLastSibling();
                screen.SetSiblingIndex(bottomBar.GetSiblingIndex() - 1);
            }
            else screen.SetAsLastSibling();

            screen.gameObject.SetActive(false);

            return "tela de ranking criada em CanvasGlobal/Home/Content/Ranking"
                   + (wired ? ", ligada na aba " + RankingTab + "." : ". ATENÇÃO: não achei a aba " + RankingTab + "; ligue o campo Screen à mão.")
                   + " Faltam dois exports do PSD: o painel \"Card_top_3\" (está com placeholder) e a fita do ranking (está com a do álbum).";
        }

        // ---------- pedaços ----------

        /// Card do pódio, posicionado em coordenadas do mock dentro do painel.
        static RectTransform Card(RectTransform panel, string name, string file, float w, float h, float cx, float cy,
                                  float panelL, float panelT, float panelW, float panelH)
        {
            var card = Picture(name, panel, RankArt + file, w, h);
            SpanX(card, cx - panelL, w, panelW);
            AnchorY(card, cy - panelT, panelH);
            return card;
        }

        static void Badge(RectTransform panel, string name, string file, float w, float h, float cx, float cy,
                          float panelL, float panelT, float panelW, float panelH)
        {
            var badge = Picture(name, panel, RankArt + file, w, h);
            SpanX(badge, cx - panelL, w, panelW);
            AnchorY(badge, cy - panelT, panelH);
        }

        /// Miolo de um card do pódio. Todas as coordenadas são do mock; cardL/cardT é o canto do card.
        static (TMP_Text name, TMP_Text score, Image avatar) Fill(
            RectTransform card, TMP_FontAsset font, string playerName, string score,
            float cardW, float cardH, float cardL, float cardT,
            Vector2 avatar, float nameY, string chest, Vector2 chestSize, Vector2 chestAt, Vector2 star, Vector2 pill,
            Color nameColor)
        {
            var avatarRect = Picture("Avatar", card, RankArt + "avatar_icon.png", 125f, 127f);
            SpanX(avatarRect, avatar.x - cardL, 125f, cardW);
            AnchorY(avatarRect, avatar.y - cardT, cardH);

            var nameText = Text("Name", card, font, playerName, 90f, TextAlignmentOptions.Center, nameColor);
            nameText.richText = false;
            nameText.overflowMode = TextOverflowModes.Truncate;
            Box(nameText.rectTransform, 0.06f, 0.94f, (nameY - cardT - 45f) / cardH, (nameY - cardT + 45f) / cardH);

            var chestRect = Picture("Chest", card, RankArt + chest, chestSize.x, chestSize.y);
            SpanX(chestRect, chestAt.x - cardL, chestSize.x, cardW);
            AnchorY(chestRect, chestAt.y - cardT, cardH);

            var pillRect = Picture("ScorePill", card, RankArt + "container_card_bege.png", 153f, 60f);
            SpanX(pillRect, pill.x - cardL, 153f, cardW);
            AnchorY(pillRect, pill.y - cardT, cardH);
            var scoreText = Text("Score", pillRect, font, score, 70f);
            Box(scoreText.rectTransform, 0.14f, 0.96f, 0.12f, 0.88f);

            // A estrela fica por cima da tarja, encostada na esquerda dela.
            var starRect = Picture("Star", card, RankArt + "star_icon.png", 81f, 73f);
            SpanX(starRect, star.x - cardL, 81f, cardW);
            AnchorY(starRect, star.y - cardT, cardH);

            return (nameText, scoreText, avatarRect.GetComponent<Image>());
        }

        /// Uma linha da lista. O tamanho vem do AspectRatioFitter; o VerticalLayoutGroup só cuida da largura.
        // ------------------------------------------------------------------------------------------------
        // Rolagem da página: Scroll (ScrollRect + RectMask2D) > Content > Header (pódio + fita) e as
        // linhas abaixo dele. As mil linhas não existem: o RankingScreen cria só as que cabem na tela e as
        // reusa conforme rola.
        // ------------------------------------------------------------------------------------------------

        /// Converte a tela para a rolagem de página inteira (pódio sobe junto com a lista), SEM recriar
        /// nada — é o caminho para não perder os ajustes feitos à mão no pódio, na fita etc. Pode rodar
        /// de novo em cima de uma tela já convertida sem estragar.
        [MenuItem("Royal Aves/Tela de ranking/Converter em rolagem de página")]
        static void ConvertMenu()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root == null) { EditorUtility.DisplayDialog("Tela de ranking", "Não achei o prefab " + PrefabPath + ".", "OK"); return; }
            try
            {
                var message = Convert(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Royal Aves: " + message);
            }
            catch (System.Exception e) { EditorUtility.DisplayDialog("Tela de ranking", e.Message, "OK"); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// Entrada para rodar sem abrir o editor (-executeMethod RoyalAves.EditorTools.RankingScreenBuilder.ConvertBatch).
        public static void ConvertBatch()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root == null) { Debug.LogError("Royal Aves: não achei o prefab " + PrefabPath); EditorApplication.Exit(1); return; }
            try
            {
                var message = Convert(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Royal Aves: " + message);
            }
            catch (System.Exception e) { Debug.LogError("Royal Aves: falhou ao converter a lista: " + e); EditorApplication.Exit(1); return; }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static string Convert(GameObject canvasRoot)
        {
            var home = canvasRoot.GetComponentInChildren<HomeScreen>(true);
            if (home == null) throw new System.Exception("não há HomeScreen dentro do CanvasGlobal");
            var content = FindDeep(home.transform, "Content");
            if (content == null) throw new System.Exception("não achei Home/Content");

            var screen = content.Find(RankingScreen.ObjectName) as RectTransform;
            if (screen == null) throw new System.Exception("não achei a tela Ranking. Rode antes \"Criar no CanvasGlobal\".");
            var ranking = screen.GetComponent<RankingScreen>();
            if (ranking == null) ranking = screen.gameObject.AddComponent<RankingScreen>();

            return PageScroll(screen, ranking);
        }

        /// O trabalho de verdade: transforma a faixa da lista na rolagem da página inteira.
        ///
        /// Antes: o pódio e a fita eram filhos da tela, posicionados em fração da ALTURA DA TELA, e só a
        /// faixa "List" rolava — faixa onde cabiam 2,5 linhas.
        /// Depois: a tela inteira dentro da viewport; pódio e fita entram num "Header" que rola junto, e as
        /// linhas vêm abaixo dele.
        ///
        /// A altura do Header é onde a lista começava, medida na proporção do mock. A conversão das alturas
        /// do pódio e da fita usa o mock (1080x1980) como referência: o layout antigo esticava com a altura
        /// do aparelho, o novo é proporcional à largura — tem que ser, porque o que sobra em altura virou
        /// rolagem. Então as alturas ficam idênticas ao mock, e iguais em qualquer aparelho.
        static string PageScroll(RectTransform screen, RankingScreen ranking)
        {
            var scroll = screen.Find("Scroll") as RectTransform;
            if (scroll == null) scroll = screen.Find("List") as RectTransform;
            if (scroll == null) throw new System.Exception("não achei o objeto List (nem Scroll) dentro da tela Ranking");

            // Medidas que precisam sobreviver à conversão, e que mudam de lugar depois dela.
            var existingHeader = FindDeep(scroll, "Header") as RectTransform;
            var existingTemplate = PickTemplate(scroll);
            float rowLeft, rowRight;
            if (existingHeader != null)
            {
                // Já convertida antes: mantém o que está lá em vez de recalcular da tela.
                rowLeft = existingTemplate != null ? existingTemplate.anchorMin.x : 0.03240740f;
                rowRight = existingTemplate != null ? existingTemplate.anchorMax.x : 0.96759260f;
            }
            else
            {
                rowLeft = scroll.anchorMin.x;
                rowRight = scroll.anchorMax.x;
            }

            // A RankingScreen ajusta os limites da viewport pelas duas barras.
            scroll.name = "Scroll";
            scroll.anchorMin = Vector2.zero;
            scroll.anchorMax = new Vector2(1f, 1f);
            scroll.offsetMin = Vector2.zero;
            scroll.offsetMax = Vector2.zero;

            // O layout antigo empilhava as linhas; agora quem posiciona é o RankingScreen.
            var layout = scroll.GetComponent<VerticalLayoutGroup>();
            if (layout != null) Object.DestroyImmediate(layout);

            var listContent = EnsureContent(scroll);
            DropDock(scroll);
            var scrollRect = EnsureScroll(scroll, listContent);
            var header = EnsureHeader(listContent, HeaderHeight);

            // Pódio e fita usam a largura da tela para manter suas proporções.
            PlaceHeaderArt(screen, header, "Podium", 0.95f, 0.435f);
            PlaceHeaderArt(screen, header, "Ribbon", 0.65f, 0.112f);

            // Aproveita uma das linhas que já existem como modelo, e apaga as outras.
            var template = PickTemplate(scroll);
            if (template == null) throw new System.Exception("não achei nenhuma linha (RowTemplate/Row2/Row3/RowMe) dentro da lista");
            var leftovers = Leftovers(scroll, template);
            template.name = "RowTemplate";
            template.SetParent(listContent, false);
            TopStretch(template);
            template.anchorMin = new Vector2(rowLeft, 1f);
            template.anchorMax = new Vector2(rowRight, 1f);
            template.gameObject.SetActive(true);
            var other = LoadSprite(RankArt + "card_ranking_outros.png");
            var image = template.GetComponent<Image>();
            if (image != null && other != null) image.sprite = other;
            foreach (var leftover in leftovers) Object.DestroyImmediate(leftover.gameObject);

            // A barra do título fica por cima, para o conteúdo passar por baixo dela ao rolar.
            var topBar = screen.Find("TopBar");
            if (topBar != null) topBar.SetAsLastSibling();

            var so = new SerializedObject(ranking);
            WireList(so, scrollRect, listContent, header, template);
            so.FindProperty("topBar").objectReferenceValue = topBar;
            so.FindProperty("bottomBar").objectReferenceValue = screen.parent.Find("BottomBar");
            so.ApplyModifiedPropertiesWithoutUndo();

            return "ranking virou rolagem de página inteira: Scroll > Content > Header (pódio + fita) e as "
                   + MaxPositions + " linhas abaixo dele.";
        }

        /// Bloco do pódio dentro do que rola. Altura por AspectRatioFitter, para ser igual em qualquer tela.
        static RectTransform EnsureHeader(RectTransform listContent, float heightFromTop)
        {
            var found = listContent.Find("Header") as RectTransform;
            var rt = found != null ? found : New("Header", listContent);
            TopStretch(rt);
            rt.SetAsFirstSibling();
            var fitter = rt.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = rt.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = MockW / heightFromTop;
            return rt;
        }

        static void PlaceHeaderArt(RectTransform screen, RectTransform header, string name,
                                   float widthFraction, float centerFromTop)
        {
            var child = (header.Find(name) ?? screen.Find(name)) as RectTransform;
            if (child == null) return;
            if (child.parent != header) child.SetParent(header, false);
            var y = 1f - centerFromTop * MockW / HeaderHeight;
            child.anchorMin = new Vector2((1f - widthFraction) * 0.5f, y);
            child.anchorMax = new Vector2((1f + widthFraction) * 0.5f, y);
            child.anchoredPosition = Vector2.zero;
            child.localScale = Vector3.one;
        }

        static readonly string[] RowNames = { "RowTemplate", "Row2", "Row3", "RowMe" };

        static RectTransform PickTemplate(RectTransform list)
        {
            foreach (var name in RowNames)
            {
                var found = FindDeep(list, name);
                if (found is RectTransform rt) return rt;
            }
            return null;
        }

        static List<Transform> Leftovers(RectTransform list, RectTransform template)
        {
            var found = new List<Transform>();
            foreach (var name in RowNames)
            {
                var row = FindDeep(list, name);
                if (row != null && row != template && !found.Contains(row)) found.Add(row);
            }
            return found;
        }

        /// Cria (ou acha) o objeto que rola dentro do ScrollRect.
        static RectTransform EnsureContent(RectTransform list)
        {
            var found = list.Find("Content") as RectTransform;
            var rt = found != null ? found : New("Content", list);
            TopStretch(rt);
            return rt;
        }

        /// Tira a doca da linha verde presa no rodapé: ela atrapalhava a rolagem.
        static void DropDock(RectTransform list)
        {
            var found = FindDeep(list, "MeDock");
            if (found != null) Object.DestroyImmediate(found.gameObject);
        }

        static ScrollRect EnsureScroll(RectTransform list, RectTransform listContent)
        {
            // Corta o que passa do retângulo da lista, em vez de invadir o menu de baixo.
            if (list.GetComponent<RectMask2D>() == null) list.gameObject.AddComponent<RectMask2D>();

            // SEM ISTO A ROLAGEM NÃO FUNCIONA. O ScrollRect só recebe o arrasto se o dedo cair sobre algum
            // Graphic com raycastTarget ligado, e todas as imagens destas telas são criadas com raycast
            // desligado (Picture). Então a viewport ganha uma imagem invisível, só para apanhar o toque.
            var catcher = list.GetComponent<Image>();
            if (catcher == null) catcher = list.gameObject.AddComponent<Image>();
            catcher.sprite = null;
            catcher.color = new Color(1f, 1f, 1f, 0f);
            catcher.raycastTarget = true;
            var scroll = list.GetComponent<ScrollRect>();
            if (scroll == null) scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.content = listContent;
            scroll.viewport = list;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 30f;
            return scroll;
        }

        static void TopStretch(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, rt.sizeDelta.y);
        }

        static void WireList(SerializedObject so, ScrollRect scroll, RectTransform listContent,
                             RectTransform header, RectTransform template)
        {
            so.FindProperty("scroll").objectReferenceValue = scroll;
            so.FindProperty("content").objectReferenceValue = listContent;
            so.FindProperty("header").objectReferenceValue = header;
            so.FindProperty("rowTemplate").objectReferenceValue = template;
            so.FindProperty("rowSpacing").floatValue = RowSpacing;
            so.FindProperty("maxPositions").intValue = MaxPositions;
            so.FindProperty("rowOtherSprite").objectReferenceValue = LoadSprite(RankArt + "card_ranking_outros.png");
            so.FindProperty("rowMineSprite").objectReferenceValue = LoadSprite(RankArt + "card_ranking_meu_level.png");
        }

        static RectTransform Row(RectTransform parent, TMP_FontAsset font, string name, string file,
                                 string position, string playerName, string guild, string score)
        {
            var row = Picture(name, parent, RankArt + file, 1004f, 199f);
            row.anchorMin = new Vector2(0f, 0.5f); row.anchorMax = new Vector2(1f, 0.5f);
            row.sizeDelta = new Vector2(0f, row.sizeDelta.y);

            // Caixa da linha no mock: x 35..1045, y 1202..1402 (1010 x 200).
            const float RowW = 1010f, RowH = 200f, RowL = 35f, RowT = 1202f;

            var positionText = Text("Position", row, font, position, 54f);
            Box(positionText.rectTransform, 0.037f, 0.118f, 0.30f, 0.70f);

            var avatar = Picture("Avatar", row, RankArt + "avatar_icon.png", 125f, 127f);
            SpanX(avatar, 222f - RowL, 125f, RowW);
            AnchorY(avatar, 1300f - RowT, RowH);

            var nameText = Text("Name", row, font, playerName, 72f, TextAlignmentOptions.Left, RowName);
            nameText.richText = false;
            nameText.overflowMode = TextOverflowModes.Truncate;
            Box(nameText.rectTransform, (300f - RowL) / RowW, 0.74f, (80f - 32f) / RowH, (80f + 32f) / RowH);

            var guildText = Text("Guild", row, font, guild, 46f, TextAlignmentOptions.Left, RowGuild);
            guildText.richText = false;
            guildText.overflowMode = TextOverflowModes.Truncate;
            Box(guildText.rectTransform, (340f - RowL) / RowW, 0.74f, (118f - 24f) / RowH, (118f + 24f) / RowH);

            var pill = Picture("ScorePill", row, RankArt + "container_card_bege.png", 153f, 60f);
            SpanX(pill, 897f - RowL, 153f, RowW);
            AnchorY(pill, 1299f - RowT, RowH);
            var scoreText = Text("Score", pill, font, score, 70f);
            Box(scoreText.rectTransform, 0.14f, 0.96f, 0.12f, 0.88f);

            var star = Picture("Star", row, RankArt + "star_icon.png", 81f, 73f);
            SpanX(star, 825f - RowL, 81f, RowW);
            AnchorY(star, 1297f - RowT, RowH);

            return row;
        }

        static void WirePlace(SerializedProperty element, (TMP_Text name, TMP_Text score, Image avatar) place)
        {
            element.FindPropertyRelative("nameText").objectReferenceValue = place.name;
            element.FindPropertyRelative("scoreText").objectReferenceValue = place.score;
            element.FindPropertyRelative("avatar").objectReferenceValue = place.avatar;
        }

        static bool WireTab(HomeScreen home, GameObject target)
        {
            var so = new SerializedObject(home);
            var tabs = so.FindProperty("tabs");
            for (var i = 0; i < tabs.arraySize; i++)
            {
                var element = tabs.GetArrayElementAtIndex(i);
                var button = element.FindPropertyRelative("button").objectReferenceValue as Button;
                if (button == null || button.gameObject.name != RankingTab) continue;
                element.FindPropertyRelative("screen").objectReferenceValue = target;
                so.ApplyModifiedPropertiesWithoutUndo();
                return true;
            }
            return false;
        }

        // ---------- utilitários (iguais aos do AlbumScreenBuilder) ----------

        static void SpanX(RectTransform rt, float centerX, float width, float parentWidth)
        {
            var half = width / parentWidth / 2f;
            var center = centerX / parentWidth;
            rt.anchorMin = new Vector2(center - half, rt.anchorMin.y);
            rt.anchorMax = new Vector2(center + half, rt.anchorMax.y);
            rt.sizeDelta = new Vector2(0f, rt.sizeDelta.y);
            rt.anchoredPosition = new Vector2(0f, rt.anchoredPosition.y);
        }

        static void AnchorY(RectTransform rt, float centerY, float parentHeight)
        {
            var y = 1f - centerY / parentHeight;
            rt.anchorMin = new Vector2(rt.anchorMin.x, y);
            rt.anchorMax = new Vector2(rt.anchorMax.x, y);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 0f);
        }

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

        static RectTransform Picture(string name, Transform parent, string path, float width, float height)
        {
            var rt = New(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(path);
            image.raycastTarget = false;
            image.preserveAspect = true;
            if (image.sprite == null) Debug.LogWarning("Royal Aves: não achei o sprite " + path, rt);
            var fitter = rt.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = width / height;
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
