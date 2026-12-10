// Dica animada de obstáculo novo: na fase em que um obstáculo aparece pela primeira vez (entrada do ElementIntroCatalog),
// depois da tela "Novo item desbloqueado!", o tabuleiro escurece, as peças de uma jogada que acerta o obstáculo ficam
// acesas, uma mão mostra o arrasto e uma placa (a mesma da tela "Novo item desbloqueado!") explica como destruir.
// A dica não prende o tabuleiro: ela só mostra. O jogador pode jogar onde quiser, e no primeiro toque fora da jogada
// sugerida (ou na primeira jogada) ela sai. As dicas automáticas de jogada (HintDirector) ficam desligadas enquanto
// ela está na tela.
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
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class ObstacleHint : MonoBehaviour
    {
        const string SortingLayer = "Item mask";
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
        Square squareA, squareB;
        int colorA, colorB;

        /// Tempo máximo da dica na tela: passado isso ela sai sozinha, mesmo que o jogador não tenha jogado.
        const float MaxSeconds = 12f;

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
            var entry = ElementIntroCatalog.FindByLevel(manager.levelData.levelNum);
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
            // espera a fase começar de verdade: tela de introdução fechada, jogo em "Playing" e tabuleiro parado
            var waited = 0f;
            while (true)
            {
                if (manager == null || manager.levelData != data || manager.moveID != startMove || waited > 40f) { Destroy(gameObject); yield break; }
                var busy = FindFirstObjectByType<ElementIntroScreen>() != null || FindFirstObjectByType<ElementIntroPrototype>() != null;
                // O tabuleiro precisa estar parado: com ele ainda resolvendo a primeira cascata, as cores mudam
                // depois da busca e a jogada sugerida nasce velha (era o que travava a fase).
                if (!busy && manager.gameStatus == GameState.Playing && !manager.DragBlocked && !manager.findMatchesStarted) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);

            ElementIntroCatalog.TryGetBlockType(entry, out var type);
            var over = ElementIntroCatalog.ResolveHintKind(entry) == ElementIntroCatalog.HintKind.MatchOver;
            Square a = null, b = null; List<Square> lit = null;
            for (var attempt = 0; attempt < 12; attempt++)
            {
                if (manager == null || manager.levelData != data || manager.moveID != startMove || manager.gameStatus != GameState.Playing) { Destroy(gameObject); yield break; }
                if (manager.DragBlocked || manager.findMatchesStarted) { yield return new WaitForSeconds(0.3f); continue; }
                if (FindMove(manager.field, type, over, out a, out b, out lit)) break;
                yield return new WaitForSeconds(0.3f);
            }
            if (a == null || b == null) { Destroy(gameObject); yield break; }      // nenhuma jogada serve: sem dica
            Build(manager.field, a, b, lit, ElementIntroCatalog.HintText(entry, GameLanguage.Portuguese), ElementIntroCatalog.HintText(entry, GameLanguage.English));
        }

        // ------------------------------------------------------------------------------------------ achar a jogada

        static bool HasType(Square square, SquareTypes type) =>
            square != null && (square.type == type || (square.subSquares != null && square.subSquares.Any(s => s != null && s.type == type)));

        // Peça comum que o motor aceita combinar agora: sem bônus, sem reserva do globo de luz, parada e inteira.
        static bool Plain(Square square) => square != null && !square.IsNone() && square.Item != null &&
            square.Item.currentType == ItemsTypes.NONE && square.Item.Combinable && square.Item.isActiveAndEnabled &&
            !square.Item.falling && !square.Item.destroying && !square.Item.IsMulticolorReserved;

        static bool Movable(Square square) =>
            Plain(square) && !square.IsItemLocked && square.GetSubSquare() != null && square.GetSubSquare().CanGoOut() && square.GetSubSquare().CanGoInto();

        /// Procura uma troca de duas peças vizinhas que forma uma linha de três e acerta o obstáculo: "ao lado" (alguma
        /// peça da linha encosta nele) ou "em cima" (alguma peça da linha está na casa dele).
        static bool FindMove(FieldBoard field, SquareTypes type, bool over, out Square from, out Square to, out List<Square> lit)
        {
            from = to = null; lit = null;
            if (field == null || field.fieldData == null) return false;
            int cols = field.fieldData.maxCols, rows = field.fieldData.maxRows;
            Square At(int c, int r) => c < 0 || r < 0 || c >= cols || r >= rows ? null : field.GetSquare(c, r, true);
            var steps = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    var a = At(c, r);
                    if (!Movable(a)) continue;
                    var color = a.Item.color;
                    foreach (var step in steps)
                    {
                        var b = At(c + step.x, r + step.y);
                        if (!Movable(b) || b.Item.color == color) continue;
                        // Casas com seta/mão única: o motor recusa a troca nesse sentido, então ela não serve de dica.
                        var dv = new Vector2(step.x, step.y);
                        if (a.IsDirectionRestricted(dv) || a.IsDirectionRestricted(-dv) ||
                            b.IsDirectionRestricted(dv) || b.IsDirectionRestricted(-dv)) continue;
                        int bc = c + step.x, br = r + step.y;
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
                                : run.Any(p => steps.Any(n => HasType(At(p.x + n.x, p.y + n.y), type) && !run.Contains(new Vector2Int(p.x + n.x, p.y + n.y))));
                            if (!hits) continue;
                            from = a; to = b;
                            lit = run.Select(p => At(p.x, p.y)).Where(s => s != null).ToList();
                            if (!lit.Contains(a)) lit.Add(a);
                            return true;
                        }
                    }
                }
            return false;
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
            squareA = a; squareB = b;
            colorA = moveA.color; colorB = moveB.color;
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

        // A dica não usa a trava de tutorial do motor (tutorialTime/tutorialUsableItem): o jogador fica livre para
        // mexer em qualquer peça enquanto ela está na tela, então não há nada para destravar na saída. Mexer na trava
        // aqui atrapalharia o tutorial de verdade do motor (HandTutorial), que pode estar rodando na mesma fase.
        void Release() => moveA = moveB = null;

        void Update()
        {
            if (sprites.Count == 0) return;                      // ainda esperando a fase começar
            var manager = LevelManager.THIS;
            if (closing < 0f && (manager == null || manager.levelData != data || manager.gameStatus != GameState.Playing || manager.moveID != startMove)) Close();
            // A dica tem fim: jogada sugerida desfeita pelo tabuleiro, ou tempo esgotado.
            if (closing < 0f && (shown > MaxSeconds || !MoveStillValid())) Close();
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

        void OnEnable() { InputHandler.OnDown += OnTouch; }
        void OnDisable() { InputHandler.OnDown -= OnTouch; }

        /// Toque fora das duas peças sugeridas: o jogador quer jogar outra coisa, então a dica sai de cena. O toque
        /// em si vale normalmente — a dica não bloqueia nada.
        void OnTouch(Vector2 position)
        {
            if (sprites.Count == 0 || closing >= 0f) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(-1)) return;
            var hit = Physics2D.OverlapPoint(position, 1 << LayerMask.NameToLayer("Item"));
            var item = hit != null ? hit.GetComponent<Item>() : null;
            if (item != moveA && item != moveB) Close();
        }

        /// A jogada sugerida continua existindo como foi mostrada (mesmas peças, nas mesmas casas, nas mesmas cores).
        bool MoveStillValid()
        {
            if (moveA == null || moveB == null) return false;
            if (!moveA.isActiveAndEnabled || !moveB.isActiveAndEnabled) return false;
            if (moveA.destroying || moveB.destroying || moveA.falling || moveB.falling) return false;
            if (moveA.square != squareA || moveB.square != squareB) return false;
            if (squareA.Item != moveA || squareB.Item != moveB) return false;
            if (moveA.color != colorA || moveB.color != colorB) return false;
            if (moveA.currentType != ItemsTypes.NONE || moveB.currentType != ItemsTypes.NONE) return false;
            return !squareA.IsItemLocked && !squareB.IsItemLocked;
        }

        void OnDestroy() { Release(); if (current == this) current = null; }
    }
}
