// Modal do Coin Bank (prefab Resources/UI/CoinBankScreen, montado por Royal Magic > Coin Bank > Montar prefabs).
// Mostra o baú no pedestal, o balão com as moedas guardadas e o botão de compra com o preço da loja. Tocar em comprar
// abre direto o pagamento da Google Play / App Store (RoyalShop); quando a loja confirma, ShopDelivery chama
// CoinBankState.Redeem e aqui as moedas voam até o contador lá de cima e a modal fecha.
// Abre sozinha uma vez por dia, depois da recompensa diária (AutoOpenModals, prioridade 20), e pelo ícone da tela inicial.
using System.Collections;
using System.Collections.Generic;
using RoyalAves.Effects;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts;
using SweetSugar.Scripts.System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Coin Bank Screen")]
    public sealed class CoinBankScreen : MonoBehaviour
    {
        public const string ResourcePath = "UI/CoinBankScreen";
        public const string ObjectName = "CoinBankScreen";

        [Tooltip("Duração da entrada da modal (s).")]
        [SerializeField] float openSeconds = 0.38f;

        static CoinBankScreen instance;
        public static bool IsOpen => instance != null && instance.gameObject.activeInHierarchy && !instance.closing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RegisterAutoOpen() =>
            AutoOpenModals.Register("coin-bank", 20,
                wants: () => CoinBankState.ShouldAutoOpen && !DailyRewardScreen.IsOpen,
                open: () => { if (!Open()) return false; CoinBankState.MarkAutoOpened(); return true; },
                isOpen: () => IsOpen);

        /// Abre a modal (cria a partir do prefab na primeira vez). False se não deu (prefab faltando, fora do mapa).
        public static bool Open()
        {
            var menus = MenuReference.THIS;
            if (menus == null) return false;
            var parent = menus.transform;
            var existing = parent.Find(ObjectName);
            if (existing == null)
            {
                var prefab = Resources.Load<GameObject>(ResourcePath);
                if (prefab == null) { Debug.LogWarning("Royal Aves: falta o prefab Resources/" + ResourcePath + " (Royal Magic > Coin Bank > Montar prefabs)."); return false; }
                var created = Instantiate(prefab, parent, false);
                created.name = ObjectName;
                existing = created.transform;
            }
            existing.SetAsLastSibling();
            existing.gameObject.SetActive(true);
            SoundBase.PlayModalOpen();
            return true;
        }

        // ------------------------------------------------------------------------------------------ peças

        RectTransform window, chest, balloon, buyRect, flyers;
        CanvasGroup group, buyGroup;
        TMP_Text title, message, value, price;
        Button buy;
        Vector2 chestRest, balloonRest;
        bool closing, busy, waitingStore;
        float waitingSince;
        Coroutine openRoutine;
        float fitScale = 1f;

        void Awake()
        {
            instance = this;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            window = Child("Window") as RectTransform;
            chest = Child("Window/Chest") as RectTransform;
            balloon = Child("Window/Balloon") as RectTransform;
            flyers = Child("Flyers") as RectTransform;
            title = Text("Window/Ribbon/Title");
            message = Text("Window/Message");
            value = Text("Window/Balloon/Value/Text");
            price = Text("Window/Buy/Center/Label");
            buy = Child("Window/Buy")?.GetComponent<Button>();
            buyRect = buy != null ? (RectTransform)buy.transform : null;
            buyGroup = buy != null ? buy.GetComponent<CanvasGroup>() : null;
            if (buy != null && buyGroup == null) buyGroup = buy.gameObject.AddComponent<CanvasGroup>();
            if (chest != null) chestRest = chest.anchoredPosition;
            if (balloon != null) balloonRest = balloon.anchoredPosition;

            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                if (text != value) ConfigScreen.ApplyShadow(text);

            var close = Child("Window/Close")?.GetComponent<Button>();
            if (close != null) close.onClick.AddListener(Close);
            if (buy != null) buy.onClick.AddListener(OnBuy);
            CoinBankState.Changed += Refresh;
            CoinBankState.Redeemed += OnRedeemed;
        }

        void OnDestroy()
        {
            CoinBankState.Changed -= Refresh;
            CoinBankState.Redeemed -= OnRedeemed;
            if (instance == this) instance = null;
        }

        void OnEnable()
        {
            closing = false; busy = false; waitingStore = false;
            Refresh();
            if (openRoutine != null) StopCoroutine(openRoutine);
            openRoutine = StartCoroutine(OpenAnimation());
        }

        Transform Child(string path) => transform.Find(path);
        TMP_Text Text(string path) => Child(path)?.GetComponent<TMP_Text>();

        // ------------------------------------------------------------------------------------------ estado

        void Refresh()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            if (title != null) title.text = "Coin Bank";
            if (value != null) value.text = CoinBankState.Format(CoinBankState.Balance);
            if (price != null) price.text = CoinBankState.Price;
            if (message != null)
            {
                if (CoinBankState.IsFull)
                    message.text = pt ? "O Coin Bank está <color=#FFD54A>CHEIO</color>!\nCorra e compre o Coin Bank\ncom preço de desconto!"
                                      : "The Coin Bank is <color=#FFD54A>FULL</color>!\nHurry up and buy the Coin Bank\nat a discounted price!";
                else if (CoinBankState.CanBuy)
                    message.text = pt ? "Cada fase vencida enche o Coin Bank!\nCompre agora e leve todas as moedas\ncom preço de desconto!"
                                      : "Every level you win fills the Coin Bank!\nBuy it now and take all the coins\nat a discounted price!";
                else
                {
                    var min = CoinBankState.Format(CoinBankSettings.Instance.minToBuy);
                    message.text = pt ? "Cada fase vencida enche o Coin Bank!\nA compra libera com\n<color=#FFD54A>" + min + "</color> moedas."
                                      : "Every level you win fills the Coin Bank!\nYou can buy it at\n<color=#FFD54A>" + min + "</color> coins.";
                }
            }
            if (buyGroup != null) buyGroup.alpha = CoinBankState.CanBuy ? 1f : 0.55f;
        }

        void Update()
        {
            var t = Time.unscaledTime;
            // o baú fica parado no pedestal; só o balão flutua
            if (balloon != null) balloon.anchoredPosition = balloonRest + Vector2.up * Mathf.Sin(t * 2.2f + 1.2f) * 8f;
            // a loja não respondeu (pagamento cancelado ou fechado): libera o botão de novo
            if (waitingStore && Time.unscaledTime - waitingSince > 1.5f && Application.isFocused) waitingStore = false;
            if (price != null && !busy) price.text = CoinBankState.Price;
            Fit();
        }

        // ------------------------------------------------------------------------------------------ ações

        void OnBuy()
        {
            if (busy || closing || waitingStore) return;
            if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
            if (!CoinBankState.CanBuy) { StartCoroutine(Shake(buyRect)); return; }
            var id = CoinBankState.ProductId;
            if (RoyalShop.Store != null && RoyalShop.Store.Buy(id)) { waitingStore = true; waitingSince = Time.unscaledTime; return; }
#if UNITY_EDITOR
            // sem loja no editor: simula a compra confirmada, para dar para testar a entrega e a animação
            Debug.Log("Royal Aves: Coin Bank sem loja no editor, compra simulada.");
            ShopDelivery.Deliver(id, "editor-" + System.DateTime.Now.Ticks);
#else
            StartCoroutine(Shake(buyRect));
#endif
        }

        void OnRedeemed(int coins)
        {
            waitingStore = false;
            if (!isActiveAndEnabled || closing) return;
            StartCoroutine(RedeemAnimation(coins));
        }

        public void Close()
        {
            if (closing) return;
            if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
            StartCoroutine(CloseAnimation());
        }

        // ------------------------------------------------------------------------------------------ animações

        IEnumerator OpenAnimation()
        {
            group.alpha = 0f;
            for (float e = 0f; e < openSeconds; e += Time.unscaledDeltaTime)
            {
                var p = e / openSeconds;
                group.alpha = Mathf.Clamp01(p * 2.2f);
                if (window != null) window.localScale = Vector3.one * fitScale * Mathf.LerpUnclamped(0.82f, 1f, BackOut(p));
                yield return null;
            }
            group.alpha = 1f;
            openRoutine = null;
            Fit();
        }

        IEnumerator CloseAnimation()
        {
            closing = true;
            var from = window != null ? window.localScale.x : 1f;
            for (float e = 0f; e < 0.2f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.2f;
                group.alpha = 1f - p;
                if (window != null) window.localScale = Vector3.one * Mathf.Lerp(from, from * 0.88f, p);
                yield return null;
            }
            gameObject.SetActive(false);
            closing = false;
        }

        static IEnumerator Shake(RectTransform target)
        {
            if (target == null) yield break;
            var rest = target.anchoredPosition;
            for (float e = 0f; e < 0.3f; e += Time.unscaledDeltaTime)
            {
                target.anchoredPosition = rest + Vector2.right * Mathf.Sin(e * 60f) * 10f * (1f - e / 0.3f);
                yield return null;
            }
            target.anchoredPosition = rest;
        }

        /// Compra confirmada: o baú pula, as moedas saem dele e voam até o contador de moedas lá em cima, e a modal fecha.
        IEnumerator RedeemAnimation(int coins)
        {
            busy = true;
            if (SoundBase.Instance != null && SoundBase.Instance.cash != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.cash);
            var coinNode = Child("Window/Balloon/Value/Coin");
            var coinImage = coinNode != null ? coinNode.GetComponent<Image>() : null;
            var coinSprite = coinImage != null ? coinImage.sprite : null;
            var layer = flyers != null ? flyers : (RectTransform)transform;
            var from = chest != null ? chest.position : transform.position;
            var to = CoinCounterPosition(layer);
            var list = new List<RectTransform>();
            const int count = 14;
            for (var i = 0; i < count && coinSprite != null; i++)
            {
                var go = new GameObject("Moeda", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(layer, false);
                rt.sizeDelta = new Vector2(70f, 70f);
                var img = go.GetComponent<Image>(); img.sprite = coinSprite; img.preserveAspect = true; img.raycastTarget = false;
                go.SetActive(false);
                list.Add(rt);
            }
            const float gap = 0.05f, fly = 0.65f;
            var total = count * gap + fly;
            var shown = coins;
            for (float t = 0f; t < total + 0.15f; t += Time.unscaledDeltaTime)
            {
                if (chest != null) chest.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI));
                var landed = 0;
                for (var i = 0; i < list.Count; i++)
                {
                    var u = (t - i * gap) / fly;
                    if (u >= 1f) landed++;
                    var flying = u > 0f && u < 1f;
                    if (list[i].gameObject.activeSelf != flying) list[i].gameObject.SetActive(flying);
                    if (!flying) continue;
                    var e = u * u * (3f - 2f * u);
                    var span = (to - from).magnitude;
                    var side = ((i % 2 == 0) ? 1f : -1f) * (0.2f + 0.1f * (i % 3)) * span;
                    var mid = (from + to) * 0.5f + layer.right * side + layer.up * span * 0.15f;
                    list[i].position = Vector3.Lerp(Vector3.Lerp(from, mid, e), Vector3.Lerp(mid, to, e), e);
                    list[i].localScale = Vector3.one * Mathf.Lerp(1.3f, 0.7f, e) * Mathf.Clamp01(u * 6f);
                }
                // o balão esvazia conforme as moedas saem
                shown = Mathf.RoundToInt(coins * (1f - landed / (float)Mathf.Max(1, list.Count)));
                if (value != null) value.text = CoinBankState.Format(list.Count > 0 ? shown : 0);
                yield return null;
            }
            foreach (var rt in list) if (rt != null) Destroy(rt.gameObject);
            if (chest != null) chest.localScale = Vector3.one;
            busy = false;
            Refresh();
            yield return new WaitForSecondsRealtime(0.35f);
            Close();
        }

        /// O ícone de moedas da barra de cima da tela inicial, convertido para dentro de "layer" (ou o alto da tela).
        Vector3 CoinCounterPosition(RectTransform layer)
        {
            Transform target = null;
            foreach (var home in FindObjectsByType<HomeScreen>())
                foreach (var t in home.GetComponentsInChildren<RectTransform>(true))
                    if (t.name == "Coins" && t.parent != null && t.parent.name == "TopHud" && t.gameObject.activeInHierarchy) { target = t; break; }
            var corners = new Vector3[4]; layer.GetWorldCorners(corners);
            if (target == null) return Vector3.Lerp(corners[1], corners[2], 0.5f);
            var targetCanvas = target.GetComponentInParent<Canvas>();
            var cam = targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? targetCanvas.worldCamera : null;
            var screen = RectTransformUtility.WorldToScreenPoint(cam, target.position);
            var ourCanvas = GetComponentInParent<Canvas>();
            var ourCam = ourCanvas != null && ourCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? ourCanvas.worldCamera : null;
            return RectTransformUtility.ScreenPointToWorldPointInRectangle(layer, screen, ourCam, out var world) ? world : target.position;
        }

        /// Tamanho comum das modais (RoyalAves.UI.ModalFit): a moldura (Panel) ocupa a mesma fração da largura da área
        /// segura que as outras modais, sem passar da altura máxima; escala igual em x e y.
        void Fit()
        {
            if (window == null) return;
            var parent = (RectTransform)transform;
            var area = RoyalAves.UI.ModalFit.SafeArea(parent);
            if (area.width <= 0f || area.height <= 0f) return;
            var k = RoyalAves.UI.ModalFit.Scale(area, RoyalAves.UI.ModalFit.VisibleWidth(window), window.rect.height);
            if (!closing && openRoutine == null) window.localScale = Vector3.one * k;
            fitScale = k;
        }

        static float BackOut(float p)
        {
            const float s = 1.70158f;
            p -= 1f;
            return p * p * ((s + 1f) * p + s) + 1f;
        }
    }
}
