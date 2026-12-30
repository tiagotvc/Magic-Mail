// Dica animada de obstáculo novo: na fase em que um obstáculo aparece pela primeira vez (entrada do ElementIntroCatalog),
// depois da tela "Novo item desbloqueado!", o tabuleiro escurece, as peças de uma jogada que acerta o obstáculo ficam
// acesas, uma mão mostra o arrasto e uma placa (a mesma da tela "Novo item desbloqueado!") explica como destruir.
// Enquanto a dica está na tela só as duas peças da jogada respondem ao toque (trava de tutorial do motor) e as dicas
// automáticas de jogada (HintDirector) ficam desligadas; feita a jogada, a dica some e tudo volta ao normal.
// A jogada mostrada tem de ser de verdade o tempo todo: a dica só é montada com o tabuleiro parado e depois de o baú dos
// modificadores entregar os power-ups, e é reconferida enquanto está na tela. Se alguma coisa mexer nas peças dela sem o
// jogador jogar, a dica sai (soltando a trava de toque) e procura outra jogada.
// O tipo da dica e o texto vêm da entrada do catálogo (ver ElementIntroCatalog.Entry: hintKind, hintPt, hintEn).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class ObstacleHint : MonoBehaviour
    {
        const string SortingLayer = "Effects";      // acima da folhagem
        const int DimOrder = 80;
        static ObstacleHint current;
        // fase em que a dica já foi iniciada: ela aparece uma vez só, no começo (os eventos de início podem disparar de novo no meio da fase)
        static LevelData startedFor;
        static Sprite white, rounded, hand;

        readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
        CanvasGroup banner;
        Transform handTransform;
        SpriteRenderer handRenderer;
        Vector3 from, to;
        float cell, shown, closing = -1f;
        LevelData data;
        int startMove;
        Item moveA, moveB;
        // a jogada que está na tela, para reconferir: casas trocadas, casas acesas, obstáculo e tipo da dica
        ElementIntroCatalog.Entry shownEntry;
        Vector2Int cellA, cellB;
        List<Square> litSquares;
        SquareTypes hintType;
        bool hintOver;
        float nextCheck;
        int rebuilds;
        /// Quantas vezes a dica pode ser refeita por ter deixado de valer; depois disso ela só some.
        const int MaxRebuilds = 4;

        /// A dica com a mão está na tela (as dicas automáticas não aparecem por cima dela).
        public static bool IsActive => current != null && current.sprites.Count > 0 && current.closing < 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            LevelManager.OnEnterGame -= Begin; LevelManager.OnEnterGame += Begin;
            LevelManager.OnLevelLoaded -= Begin; LevelManager.OnLevelLoaded += Begin;
            LevelManager.OnStartPlay -= Begin; LevelManager.OnStartPlay += Begin;
            LevelManager.OnMove -= CloseCurrent; LevelManager.OnMove += CloseCurrent;
        }

        static void CloseCurrent() { if (current != null) current.Close(); }

        static void Begin()
        {
            var manager = LevelManager.THIS;
            if (manager == null || manager.levelData == null) return;
            if (startedFor == manager.levelData) return;
            if (current != null) { if (current.data == manager.levelData) return; Destroy(current.gameObject); current = null; }
            var entry = ElementIntroCatalog.FindFor(manager.levelData);
            if (entry == null || ElementIntroCatalog.ResolveHintKind(entry) == ElementIntroCatalog.HintKind.Off) return;
            if (!ElementIntroCatalog.TryGetBlockType(entry, out _)) return;
            var root = new GameObject("Dica de obstáculo novo");
            current = root.AddComponent<ObstacleHint>();
            current.data = manager.levelData;
            startedFor = manager.levelData;
            current.startMove = manager.moveID;
            current.StartCoroutine(current.Run(entry));
        }

        IEnumerator Run(ElementIntroCatalog.Entry entry)
        {
            var manager = LevelManager.THIS;
            // espera a fase começar de verdade: tela de introdução fechada, jogo em "Playing" e tabuleiro parado por meio
            // segundo seguido, já com os power-ups do baú entregues (o baú troca peças ao acaso depois que a fase abre)
            var waited = 0f;
            var calm = 0f;
            while (true)
            {
                if (manager == null || manager.levelData != data || manager.moveID != startMove || waited > 40f) { Destroy(gameObject); yield break; }
                var busy = FindFirstObjectByType<ElementIntroScreen>() != null || FindFirstObjectByType<ElementIntroPrototype>() != null;
                calm = !busy && manager.gameStatus == GameState.Playing && Settled(manager) ? calm + Time.deltaTime : 0f;
                if (calm >= 0.5f) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            ElementIntroCatalog.TryGetBlockType(entry, out var type);
            var over = ElementIntroCatalog.ResolveHintKind(entry) == ElementIntroCatalog.HintKind.MatchOver;
            Square a = null, b = null; List<Square> lit = null;
            for (var attempt = 0; attempt < 12; attempt++)
            {
                if (manager == null || manager.levelData != data || manager.moveID != startMove || manager.gameStatus != GameState.Playing) { Destroy(gameObject); yield break; }
                if (Settled(manager) && FindMove(manager.field, type, over, out a, out b, out lit)) break;
                a = b = null;
                yield return new WaitForSeconds(0.3f);
            }
            if (a == null || b == null) { Destroy(gameObject); yield break; }      // nenhuma jogada serve: sem dica
            shownEntry = entry; hintType = type; hintOver = over;
            Build(manager.field, a, b, lit, ElementIntroCatalog.HintText(entry, GameLanguage.Portuguese), ElementIntroCatalog.HintText(entry, GameLanguage.English));
        }

        /// Tabuleiro parado e sem nada marcado para mexer nele: nenhuma tela por cima, toque liberado, baú dos modificadores
        /// já entregue, nenhuma peça caindo, sumindo ou virando power-up.
        static bool Settled(LevelManager manager)
        {
            if (manager.field == null || manager.DragBlocked || manager.findMatchesStarted || manager.StopFall) return false;
            if (RoyalAves.Effects.BoosterChest.IsPending || RoyalAves.Effects.ChestOpenScreen.IsOpen || BoosterIntroScreen.IsOpen) return false;
            foreach (var item in manager.field.GetItems())
            {
                if (item == null) continue;
                if (item.falling || item.needFall || item.destroying || item.IsMulticolorReserved || item.NextType != ItemsTypes.NONE) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------------------------------ achar a jogada

        static bool HasType(Square square, SquareTypes type) =>
            square != null && (square.type == type || (square.subSquares != null && square.subSquares.Any(s => s != null && s.type == type)));

        // Peça comum, parada e viva na casa (a peça que virou power-up volta para o estoque: ela não conta mais).
        static bool Plain(Square square)
        {
            if (square == null || square.IsNone()) return false;
            var item = square.Item;
            return item != null && item.isActiveAndEnabled && item.square == square && item.currentType == ItemsTypes.NONE &&
                   item.NextType == ItemsTypes.NONE && item.CanMatchByColor && !item.falling && !item.destroying && !item.IsMulticolorReserved;
        }

        static bool Movable(Square square) =>
            Plain(square) && !square.IsItemLocked && square.GetSubSquare() != null && square.GetSubSquare().CanGoOut() && square.GetSubSquare().CanGoInto();

        /// Procura uma troca de duas peças vizinhas que forma uma linha de três e acerta o obstáculo: "ao lado" (alguma
        /// peça da linha encosta nele) ou "em cima" (alguma peça da linha está na casa dele).
        static readonly Vector2Int[] Steps = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        static bool FindMove(FieldBoard field, SquareTypes type, bool over, out Square from, out Square to, out List<Square> lit)
        {
            from = to = null; lit = null;
            if (field == null || field.fieldData == null) return false;
            int cols = field.fieldData.maxCols, rows = field.fieldData.maxRows;
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                    foreach (var step in Steps)
                        if (TryMove(field, new Vector2Int(c, r), new Vector2Int(c + step.x, r + step.y), type, over, out from, out to, out lit)) return true;
            from = to = null; lit = null;
            return false;
        }

        /// A troca da peça da casa "ca" com a da vizinha "cb" forma, agora, uma linha de três que acerta o obstáculo?
        /// É a mesma conta para achar a jogada e para reconferir a que está na tela.
        static bool TryMove(FieldBoard field, Vector2Int ca, Vector2Int cb, SquareTypes type, bool over, out Square from, out Square to, out List<Square> lit)
        {
            from = to = null; lit = null;
            if (field == null || field.fieldData == null) return false;
            int cols = field.fieldData.maxCols, rows = field.fieldData.maxRows;
            Square At(int x, int y) => x < 0 || y < 0 || x >= cols || y >= rows ? null : field.GetSquare(x, y, true);
            if (Mathf.Abs(ca.x - cb.x) + Mathf.Abs(ca.y - cb.y) != 1) return false;
            var a = At(ca.x, ca.y); var b = At(cb.x, cb.y);
            if (!Movable(a) || !Movable(b)) return false;
            var color = a.Item.color;
            if (b.Item.color == color) return false;
            int c = ca.x, r = ca.y, bc = cb.x, br = cb.y;
            // cor de cada casa depois da troca (a peça "a" passa a estar na casa de "b")
            int ColorAt(int x, int y)
            {
                if (x == bc && y == br) return color;
                if (x == c && y == r) return -1;
                var square = At(x, y);
                return Plain(square) ? square.Item.color : -1;
            }
            foreach (var axis in new[] { new Vector2Int(1, 0), new Vector2Int(0, 1) })
            {
                var run = new List<Vector2Int> { new Vector2Int(bc, br) };
                for (var k = 1; ColorAt(bc + axis.x * k, br + axis.y * k) == color; k++) run.Add(new Vector2Int(bc + axis.x * k, br + axis.y * k));
                for (var k = 1; ColorAt(bc - axis.x * k, br - axis.y * k) == color; k++) run.Add(new Vector2Int(bc - axis.x * k, br - axis.y * k));
                if (run.Count < 3) continue;
                var hits = over
                    ? run.Any(p => HasType(At(p.x, p.y), type))
                    : run.Any(p => Steps.Any(n => HasType(At(p.x + n.x, p.y + n.y), type) && !run.Contains(new Vector2Int(p.x + n.x, p.y + n.y))));
                if (!hits) continue;
                from = a; to = b;
                lit = run.Select(p => At(p.x, p.y)).Where(s => s != null).ToList();
                if (!lit.Contains(a)) lit.Add(a);
                return true;
            }
            return false;
        }

        /// A jogada que está na tela continua sendo de verdade? Durante a troca do próprio jogador (toque travado pelo
        /// motor) quem decide é o motor: se a troca vale a dica fecha pelo OnMove, se não vale as peças voltam ao lugar.
        bool StillReal(LevelManager manager)
        {
            if (manager.DragBlocked || manager.findMatchesStarted) return true;
            if (moveA == null || moveB == null || litSquares == null) return false;
            if (!TryMove(manager.field, cellA, cellB, hintType, hintOver, out var a, out var b, out var lit)) return false;
            if (a.Item != moveA || b.Item != moveB || lit.Count != litSquares.Count) return false;
            foreach (var square in lit) if (!litSquares.Contains(square)) return false;
            return true;
        }

        /// A jogada mostrada deixou de valer: apaga o desenho, solta a trava de toque e procura outra com o tabuleiro parado.
        void Rebuild()
        {
            Debug.LogWarning("[Dica] a jogada da dica de obstáculo deixou de existir no tabuleiro (" + cellA + " -> " + cellB + "); refazendo.");
            Release();
            foreach (var sr in sprites) if (sr != null) Destroy(sr.gameObject);
            sprites.Clear();
            if (banner != null) Destroy(banner.gameObject);
            banner = null; handTransform = null; handRenderer = null; litSquares = null;
            shown = 0f;
            StopAllCoroutines();
            if (++rebuilds > MaxRebuilds || shownEntry == null) { Destroy(gameObject); return; }
            StartCoroutine(Run(shownEntry));
        }

        // ------------------------------------------------------------------------------------------ desenho

        static Sprite Solid(int size, Func<float, float, float> alpha, Vector4 border)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f)));
            texture.SetPixels(pixels); texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static void EnsureArt()
        {
            if (white == null) white = Solid(4, (x, y) => 1f, Vector4.zero);
            if (rounded == null)
                rounded = Solid(64, (x, y) =>
                {
                    // retângulo de cantos arredondados (raio = 40% do lado), borda suavizada
                    const float radius = 0.4f;
                    var dx = Mathf.Max(0f, Mathf.Abs(x) - (1f - radius)); var dy = Mathf.Max(0f, Mathf.Abs(y) - (1f - radius));
                    return (radius - Mathf.Sqrt(dx * dx + dy * dy)) * 20f;
                }, new Vector4(24, 24, 24, 24));
            if (hand == null)
            {
                var texture = Resources.Load<Texture2D>("UI/TutorialHand");
                // o pivô fica na ponta do dedo, que na imagem está no alto, à esquerda
                if (texture != null) hand = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.22f, 0.92f), texture.width);
            }
        }

        SpriteRenderer Quad(Sprite sprite, Vector3 at, Vector2 size, Color color, int order)
        {
            var go = new GameObject("quad");
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.color = color;
            sr.sortingLayerName = SortingLayer; sr.sortingOrder = order;
            sprites.Add(sr);
            return sr;
        }

        void Build(FieldBoard field, Square a, Square b, List<Square> lit, string textPt, string textEn)
        {
            EnsureArt();
            moveA = a.Item; moveB = b.Item;
            cellA = CellOf(field, a); cellB = CellOf(field, b);
            litSquares = lit;
            nextCheck = 0f;
            RoyalAves.Effects.HintDirector.CancelAll();
            from = a.transform.position; to = b.transform.position;
            cell = Mathf.Max(0.1f, Vector2.Distance(from, to));
            var z = from.z - 0.5f;
            // escurece todas as casas do tabuleiro menos as da jogada; as da jogada ganham um fundo claro
            foreach (var square in field.squaresArray)
            {
                if (square == null || square.IsNone()) continue;
                var at = square.transform.position; at.z = z;
                var on = lit.Contains(square) || square == b;
                if (on) Quad(rounded, at, Vector2.one * (cell * 0.98f), new Color(0.72f, 0.84f, 1f, 0.3f), DimOrder);
                else Quad(white, at, Vector2.one * (cell * 1.01f), new Color(0.03f, 0.02f, 0.1f, 0.6f), DimOrder);
            }
            if (hand != null)
            {
                handRenderer = Quad(hand, from, Vector2.one * (cell * 1.25f), Color.white, DimOrder + 6);
                handTransform = handRenderer.transform;
            }
            BuildBanner(lit.Select(s => s.transform.position).Concat(new[] { to }).ToList(), textPt, textEn);
        }

        static Vector2Int CellOf(FieldBoard field, Square square)
        {
            int cols = field.fieldData.maxCols, rows = field.fieldData.maxRows;
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                    if (field.GetSquare(c, r, true) == square) return new Vector2Int(c, r);
            return new Vector2Int(-9, -9);
        }

        /// Tamanho da placa da dica em relação à placa da tela de item novo.
        public static float PlateScale = 0.68f;      // cabe entre o HUD de cima e o tabuleiro

        // A placa da tela "Novo item desbloqueado!" (prefab UI/ElementIntroScreen), com o texto dela: mesma arte, fonte e cores.
        static RectTransform IntroPlate(Transform parent, string textPt, string textEn)
        {
            var prefab = Resources.Load<GameObject>(ElementIntroScreen.PrefabPath);
            if (prefab == null) return null;
            var source = prefab.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name.StartsWith("Placa") && r.GetComponent<Image>() != null);
            if (source == null) return null;
            var plate = (RectTransform)Instantiate(source.gameObject, parent, false).transform;
            plate.name = "placa";
            plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0.5f, 0.5f);
            plate.localScale = Vector3.one * PlateScale;
            plate.gameObject.SetActive(true);
            foreach (var graphic in plate.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            var localized = plate.GetComponentInChildren<LocalizedTextTMP>(true);
            if (localized != null) localized.SetTexts(textPt, textEn);
            else
            {
                var label = plate.GetComponentInChildren<TMP_Text>(true);
                if (label == null) { Destroy(plate.gameObject); return null; }
                label.text = (LocalizedImage.Current == GameLanguage.Portuguese ? textPt : textEn ?? "").Replace("<hl>", "<color=#FF1F99>").Replace("</hl>", "</color>");
            }
            return plate;
        }

        void BuildBanner(List<Vector3> points, string textPt, string textEn)
        {
            var root = new GameObject("Faixa da dica", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            banner = root.GetComponent<CanvasGroup>();
            banner.blocksRaycasts = false; banner.interactable = false; banner.alpha = 0f;

            Image Panel(string label, Transform parent, Color color, Vector2 size)
            {
                var go = new GameObject(label, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var image = go.GetComponent<Image>();
                image.sprite = rounded; image.type = Image.Type.Sliced; image.color = color; image.raycastTarget = false;
                image.pixelsPerUnitMultiplier = 0.6f;
                ((RectTransform)go.transform).sizeDelta = size;
                return image;
            }
            var frameRect = IntroPlate(root.transform, textPt, textEn);
            if (frameRect == null) frameRect = PlainBanner(root.transform, Panel, LocalizedImage.Current == GameLanguage.Portuguese ? textPt : textEn);
            Place(root, frameRect, points);
        }

        // Reserva: faixa simples desenhada por código, usada só se o prefab da tela de item novo não existir.
        static RectTransform PlainBanner(Transform root, Func<string, Transform, Color, Vector2, Image> Panel, string text)
        {
            var size = new Vector2(820f, 190f);
            var frame = Panel("moldura", root, new Color(0.12f, 0.33f, 0.72f), size + new Vector2(18f, 18f));
            Panel("fundo", frame.transform, new Color(1f, 0.96f, 0.84f), size);

            var label = new GameObject("texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(frame.transform, false);
            var tmp = label.GetComponent<TextMeshProUGUI>();
            var prefab = Resources.Load<GameObject>("UI/ElementIntroScreen");
            var reference = prefab != null ? prefab.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (reference != null) tmp.font = reference.font;
            tmp.text = (text ?? "").Replace("<hl>", "<color=#C2185B>").Replace("</hl>", "</color>");
            tmp.color = new Color(0.1f, 0.2f, 0.5f);
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 26; tmp.fontSizeMax = 52;
            tmp.raycastTarget = false;
            var rect = (RectTransform)label.transform;
            rect.sizeDelta = size - new Vector2(70f, 40f);
            return (RectTransform)frame.transform;
        }

        // a placa fica logo acima das peças da jogada (ou abaixo, se não couber em cima)
        void Place(GameObject root, RectTransform frameRect, List<Vector3> points)
        {
            var camera = Camera.main;
            var canvasRect = (RectTransform)root.transform;
            if (camera == null || points.Count == 0) { frameRect.anchoredPosition = new Vector2(0f, 420f); return; }
            // tudo em pixels da tela: meia altura da placa, a folga até as peças e o limite de baixo do HUD de cima
            var pixelsPerCanvas = Screen.height / Mathf.Max(1f, canvasRect.rect.height);
            var half = frameRect.rect.height * frameRect.localScale.y * 0.5f * pixelsPerCanvas;
            var top = camera.WorldToScreenPoint(new Vector3(0f, points.Max(p => p.y) + cell * 0.5f, 0f)).y;
            var bottom = camera.WorldToScreenPoint(new Vector3(0f, points.Min(p => p.y) - cell * 0.5f, 0f)).y;
            var margin = camera.WorldToScreenPoint(new Vector3(0f, cell * 0.25f, 0f)).y - camera.WorldToScreenPoint(Vector3.zero).y;
            var ceiling = HudBottom() - margin * 0.5f;
            // logo abaixo do HUD de cima (no vão entre ele e o tabuleiro), sem passar muito acima das peças da jogada
            var y = Mathf.Min(ceiling - half, top + margin * 6f + half);
            if (y - half < top) y = bottom - margin - half;                // não coube em cima: vai para baixo delas
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, new Vector2(Screen.width * 0.5f, y), null, out var local);
            frameRect.anchoredPosition = local;
        }

        // Borda de baixo do painel de cima da fase (objetivos, jogadas, avatar), em pixels da tela.
        static float HudBottom()
        {
            var limit = Screen.height * 0.84f;
            var panel = GameObject.Find("TopPanel");
            if (panel == null) return limit;
            var canvas = panel.GetComponentInParent<Canvas>();
            var uiCamera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            var corners = new Vector3[4];
            foreach (var graphic in panel.GetComponentsInChildren<Graphic>(false))
            {
                if (!graphic.enabled || graphic.color.a < 0.05f) continue;
                graphic.rectTransform.GetWorldCorners(corners);
                var low = Mathf.Min(RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]).y, RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]).y);
                if (low > Screen.height * 0.5f && low < limit) limit = low;
            }
            return limit;
        }

        // ------------------------------------------------------------------------------------------ vida

        public void Close() { if (closing < 0f) { closing = 0f; Release(); } }

        // Trava de tutorial do motor: com ela ligada só as peças marcadas respondem ao toque. O motor desliga a trava a
        // cada toque válido, por isso ela é religada a cada quadro enquanto a dica está na tela.
        void Hold()
        {
            var manager = LevelManager.THIS;
            if (manager == null) return;
            manager.tutorialTime = true;
            if (moveA != null) moveA.tutorialUsableItem = true;
            if (moveB != null) moveB.tutorialUsableItem = true;
        }

        void Release()
        {
            if (moveA == null && moveB == null) return;
            if (moveA != null) moveA.tutorialUsableItem = false;
            if (moveB != null) moveB.tutorialUsableItem = false;
            moveA = moveB = null;
            var manager = LevelManager.THIS;
            if (manager != null) manager.tutorialTime = false;
        }

        void Update()
        {
            if (sprites.Count == 0) return;                      // ainda esperando a fase começar
            var manager = LevelManager.THIS;
            if (closing < 0f && (manager == null || manager.levelData != data || manager.gameStatus != GameState.Playing || manager.moveID != startMove)) Close();
            // a jogada tem de continuar existindo: reconfere algumas vezes por segundo, antes de religar a trava de toque
            if (closing < 0f && Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.1f;
                if (!StillReal(manager)) { Rebuild(); return; }
            }
            if (closing < 0f) Hold();
            shown += Time.unscaledDeltaTime;
            var fade = Mathf.Clamp01(shown / 0.25f);
            if (closing >= 0f)
            {
                closing += Time.unscaledDeltaTime;
                fade *= 1f - Mathf.Clamp01(closing / 0.2f);
                if (closing >= 0.2f) { Destroy(gameObject); return; }
            }
            foreach (var sr in sprites)
            {
                if (sr == null || sr == handRenderer) continue;
                var color = sr.color; color.a = (sr.sprite == white ? 0.6f : 0.3f) * fade; sr.color = color;
            }
            if (banner != null) banner.alpha = fade;

            // mão: aparece na peça, "aperta", arrasta até a vizinha, solta e repete
            if (handTransform == null) return;
            const float period = 1.6f;
            var t = Mathf.Repeat(shown, period) / period;
            var press = Mathf.Clamp01(t / 0.18f);
            var slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.25f) / 0.4f));
            var leave = Mathf.Clamp01((t - 0.8f) / 0.2f);
            var at = Vector3.Lerp(from, to, slide); at.z = from.z - 0.6f;
            handTransform.position = at + new Vector3(0.04f, -0.04f, 0f) * cell * (1f - press);
            var scale = hand != null ? cell * 1.25f / hand.bounds.size.x : 1f;
            handTransform.localScale = Vector3.one * (scale * (1.12f - 0.12f * press));
            handRenderer.color = new Color(1f, 1f, 1f, fade * Mathf.Clamp01(t / 0.1f) * (1f - leave));
        }

        void OnDestroy() { Release(); if (current == this) current = null; }
    }
}
