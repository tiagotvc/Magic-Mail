// Monta a tela de álbuns (aba "Collection" do menu inferior) DENTRO do prefab CanvasGlobal, só com as artes de
// Assets/Royal Postman Art/Screens/Albuns/pngs, nas posições do mock.png:
//
//   Royal Aves > Tela de álbuns > Criar no CanvasGlobal
//       cria CanvasGlobal/Home/Content/Album (fundo de papel, barra roxa com o título, fita "Coming Soon!",
//       quadro e tarja de baixo), liga no campo "screen" da aba Collection da HomeScreen, põe o BottomBar por
//       último (a tela passa por cima do TopHud e do Play, e por baixo do menu) e salva o prefab.
//
// Layout proporcional, não em pixels fixos: o mock tem 1080x1980, e cada peça vira uma fração da tela
// (âncoras) + um AspectRatioFitter que tira a altura da largura. Assim a tela serve em qualquer celular —
// num 9:16 o CanvasGlobal (referência 1536x2048, match 0.61) tem só ~1289 unidades de largura, e medidas
// fixas em unidades estourariam as bordas.
using System.Linq;
using RoyalAves.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.EditorTools
{
    public static class AlbumScreenBuilder
    {
        const string PrefabPath = "Assets/SweetSugar/Prefabs/CanvasGlobal.prefab";
        const string AlbumArt = "Assets/Royal Postman Art/Screens/Albuns/pngs/";
        const string FontPath = "Assets/RoyalAves/Fonts/LilitaOne SDF.asset";
        const string CollectionTab = "TabCollection";

        // Tela do mock (as medidas abaixo são lidas direto dele, em pixels).
        const float MockW = 1080f, MockH = 1980f;

        [MenuItem("Royal Aves/Tela de álbuns/Criar no CanvasGlobal")]
        static void BuildMenu()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root == null) { EditorUtility.DisplayDialog("Tela de álbuns", "Não achei o prefab " + PrefabPath + ".", "OK"); return; }
            try
            {
                var home = root.GetComponentInChildren<HomeScreen>(true);
                if (home == null) { EditorUtility.DisplayDialog("Tela de álbuns", "Não achei a HomeScreen dentro do CanvasGlobal.", "OK"); return; }

                var content = FindDeep(home.transform, "Content");
                if (content != null && content.Find(AlbumScreen.ObjectName) != null
                    && !EditorUtility.DisplayDialog("Tela de álbuns",
                        "Já existe um objeto Album no CanvasGlobal. Recriar apaga os ajustes feitos nele.", "Recriar", "Cancelar")) return;

                var message = Build(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Royal Aves: " + message);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// Entrada para rodar sem abrir o editor (-executeMethod RoyalAves.EditorTools.AlbumScreenBuilder.BuildBatch).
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
            catch (System.Exception e) { Debug.LogError("Royal Aves: falhou ao montar a tela de álbuns: " + e); EditorApplication.Exit(1); return; }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// Monta (ou remonta) a tela dentro do CanvasGlobal já carregado. Devolve um resumo para o log.
        static string Build(GameObject canvasRoot)
        {
            var screenComponent = canvasRoot.GetComponentInChildren<HomeScreen>(true);
            if (screenComponent == null) throw new System.Exception("não há HomeScreen dentro do CanvasGlobal");
            var content = FindDeep(screenComponent.transform, "Content");
            if (content == null) throw new System.Exception("não achei Home/Content");

            var old = content.Find(AlbumScreen.ObjectName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            // ---------- raiz ----------
            var album = New(AlbumScreen.ObjectName, content);
            Stretch(album);
            var albumScreen = album.gameObject.AddComponent<AlbumScreen>();

            // ---------- fundo de papel (cobre a tela e segura os toques) ----------
            var background = New("Background", album);
            Stretch(background);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.sprite = LoadSprite(AlbumArt + "stars_background_pattern_paper.png");
            backgroundImage.raycastTarget = true; // bloqueia o mapa atrás
            var backgroundFitter = background.gameObject.AddComponent<AspectRatioFitter>();
            backgroundFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backgroundFitter.aspectRatio = 1095f / 1988f;

            // ---------- barra roxa + título ----------
            // Encostada no topo; a arte é mais larga que a tela de propósito (sangra 6,4% de cada lado).
            var bar = Picture("TopBar", album, "barra_superior.png", 1218f, 293f);
            SpanX(bar, MockW / 2f, 1218f, MockW);
            bar.anchorMin = new Vector2(bar.anchorMin.x, 1f);
            bar.anchorMax = new Vector2(bar.anchorMax.x, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;

            // Título: imagem por idioma (PT e EN têm alturas diferentes; o Fitter cuida da altura).
            var title = Picture("Title", bar, "title_PT.png", 551f, 187f);
            SpanX(title, 548f - (MockW / 2f - 1218f / 2f), 551f, 1218f); // x dentro da barra
            AnchorY(title, 130f, 293f);
            var localized = title.gameObject.AddComponent<LocalizedImage>();
            localized.SetSprite(GameLanguage.Portuguese, LoadSprite(AlbumArt + "title_PT.png"));
            localized.SetSprite(GameLanguage.English, LoadSprite(AlbumArt + "album_EN.png"));

            // ---------- fita "Coming Soon!" ----------
            var ribbon = Picture("Ribbon", album, "ribbon_screens.png", 871f, 180f);
            SpanX(ribbon, 516f, 871f, MockW);
            AnchorY(ribbon, 456f, MockH);

            var padlock = Picture("Lock", ribbon, "lock.png", 64f, 73f);
            SpanX(padlock, 314f - (516f - 871f / 2f), 64f, 871f);
            AnchorY(padlock, 432f - (456f - 180f / 2f), 180f);

            var ribbonText = Text("Label", ribbon, font, "Coming Soon!", 110f);
            Box(ribbonText.rectTransform, 0.30f, 0.74f, 0.22f, 0.86f); // à direita do cadeado, como no mock

            // ---------- quadro da ilustração ----------
            var frame = New("Frame", album);
            var frameFitter = frame.gameObject.AddComponent<AspectRatioFitter>();
            frameFitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            frameFitter.aspectRatio = 939f / 629f;
            SpanX(frame, MockW / 2f, 939f, MockW);
            AnchorY(frame, 972f, MockH);

            var illustration = New("Illustration", frame);
            Box(illustration, 37f / 939f, 894f / 939f, 24f / 629f, 595f / 629f);
            AddPicture(illustration, "quadro_albuns.png");

            var border = New("Moldura", frame);
            Stretch(border);
            AddPicture(border, "moldura_albuns.png");

            // ---------- tarja de baixo ----------
            var footer = Picture("Footer", album, "container_background.png", 856f, 179f);
            SpanX(footer, 532f, 856f, MockW);
            AnchorY(footer, 1486f, MockH);

            var footerText = Text("Label", footer, font, "Colecione selos e ganhe muitas recompensas!", 90f);
            Box(footerText.rectTransform, 0.05f, 0.95f, 0.18f, 0.82f);

            // ---------- liga os textos no AlbumScreen ----------
            var albumSo = new SerializedObject(albumScreen);
            albumSo.FindProperty("ribbonText").objectReferenceValue = ribbonText;
            albumSo.FindProperty("footerText").objectReferenceValue = footerText;
            albumSo.ApplyModifiedPropertiesWithoutUndo();

            // ---------- liga na aba Collection e deixa o menu por cima ----------
            var wired = WireTab(screenComponent, album.gameObject);
            var bottomBar = content.Find("BottomBar");
            if (bottomBar != null)
            {
                bottomBar.SetAsLastSibling();
                album.SetSiblingIndex(bottomBar.GetSiblingIndex() - 1);
            }
            else album.SetAsLastSibling();

            album.gameObject.SetActive(false); // fechada: quem abre é a aba

            return "tela de álbuns criada em CanvasGlobal/Home/Content/Album"
                   + (wired ? ", ligada na aba " + CollectionTab + "." : ". ATENÇÃO: não achei a aba " + CollectionTab + " na HomeScreen; ligue o campo Screen à mão.");
        }

        /// Põe a tela no campo "screen" da aba cujo botão se chama TabCollection. Devolve se achou a aba.
        static bool WireTab(HomeScreen screen, GameObject album)
        {
            var so = new SerializedObject(screen);
            var tabs = so.FindProperty("tabs");
            for (var i = 0; i < tabs.arraySize; i++)
            {
                var element = tabs.GetArrayElementAtIndex(i);
                var button = element.FindPropertyRelative("button").objectReferenceValue as Button;
                if (button == null || button.gameObject.name != CollectionTab) continue;
                element.FindPropertyRelative("screen").objectReferenceValue = album;
                so.ApplyModifiedPropertiesWithoutUndo();
                return true;
            }
            return false;
        }

        // ---------- utilitários de layout proporcional ----------

        /// Largura como fração da largura do pai: "centerX" e "width" são pixels do mock dentro de "parentWidth".
        static void SpanX(RectTransform rt, float centerX, float width, float parentWidth)
        {
            var half = width / parentWidth / 2f;
            var center = centerX / parentWidth;
            rt.anchorMin = new Vector2(center - half, rt.anchorMin.y);
            rt.anchorMax = new Vector2(center + half, rt.anchorMax.y);
            rt.sizeDelta = new Vector2(0f, rt.sizeDelta.y);
            rt.anchoredPosition = new Vector2(0f, rt.anchoredPosition.y);
        }

        /// Altura da posição: "centerY" em pixels do mock, contados do topo de "parentHeight".
        static void AnchorY(RectTransform rt, float centerY, float parentHeight)
        {
            var y = 1f - centerY / parentHeight;
            rt.anchorMin = new Vector2(rt.anchorMin.x, y);
            rt.anchorMax = new Vector2(rt.anchorMax.x, y);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 0f);
        }

        /// Caixa esticada nos dois eixos, em frações do pai (y contado do topo).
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

        /// Image com a arte; a altura sai da largura pelo AspectRatioFitter (quem chama define a largura em SpanX).
        static RectTransform Picture(string name, Transform parent, string file, float width, float height)
        {
            var rt = New(name, parent);
            AddPicture(rt, file);
            var fitter = rt.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = width / height;
            return rt;
        }

        static void AddPicture(RectTransform rt, string file)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(AlbumArt + file);
            image.raycastTarget = false;
            if (image.sprite == null) Debug.LogWarning("Royal Aves: não achei o sprite " + AlbumArt + file, rt);
        }

        /// Texto que encolhe sozinho para caber na caixa (quem chama define a caixa em Box).
        static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, string value, float maxSize)
        {
            var rt = New(name, parent);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = value;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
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
