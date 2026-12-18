// Modal "Recompensa diária" (arte em Royal Postman Art/Screens/DailyReward). O prefab Resources/UI/DailyRewardScreen é
// montado por Royal Magic > Recompensa diária > Montar prefab (e sozinho, quando falta ou está velho). Este script acha
// as peças pelo NOME (a hierarquia é a do DailyRewardBuilder) e cuida de tudo:
//   - topo: calendário com a data de hoje, dias com login no mês e a barra com os baús bronze, prata e ouro;
//   - relógio: quanto falta para o dia acabar;
//   - 7 cards (dia 7 é o grande): resgatado (✓), hoje (verde, brilhando), próximos e perdidos (apagados);
//   - "Resgatar" credita o card de hoje; tocar num baú pronto abre o baú com os prêmios sorteados.
// Regras e progresso: DailyRewardState. O que cada dia/baú dá: DailyRewardSettings.
// Abre sozinha no primeiro login do dia (AutoOpenModals); não tem ícone na tela inicial.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using RoyalAves.Effects;
using SweetSugar.Scripts;
using SweetSugar.Scripts.AdsEvents;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI.Boost;
using SweetSugar.Scripts.System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Daily Reward Screen")]
    public sealed class DailyRewardScreen : MonoBehaviour
    {
        public const string ResourcePath = "UI/DailyRewardScreen";
        public const string ObjectName = "DailyRewardScreen";

        [Serializable]
        public class IconEntry
        {
            public BoostType type = BoostType.Arrow;
            public Sprite icon;
        }

        [Header("Cards")]
        [SerializeField] Sprite smallContainer;
        [SerializeField] Sprite smallToday;
        [SerializeField] Sprite bigContainer;
        [SerializeField] Sprite bigToday;

        [Header("Baús (Bronze, Prata, Ouro)")]
        [SerializeField] Sprite[] chestClosed = new Sprite[3];
        [SerializeField] Sprite[] chestOpen = new Sprite[3];

        [Header("Outros")]
        [SerializeField] Sprite coinIcon;
        [Tooltip("Figura de cada power-up. Vazio = a arte viva do jogo (line cleaner, light ball, foguete) ou os catálogos.")]
        [SerializeField] List<IconEntry> icons = new List<IconEntry>();

        [Header("Animação")]
        [SerializeField] float openSeconds = 0.38f;

        [SerializeField, HideInInspector] int builderVersion;
        public int BuilderVersion => builderVersion;

        static DailyRewardScreen instance;
        public static bool IsOpen => instance != null && instance.gameObject.activeInHierarchy && !instance.closing;

        // ------------------------------------------------------------------------------------------ abrir

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RegisterAutoOpen() =>
            AutoOpenModals.Register("daily-reward", 10,
                wants: () => DailyRewardState.ShouldAutoOpen,
                open: Open,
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
                if (prefab == null) { Debug.LogWarning("Royal Aves: falta o prefab Resources/" + ResourcePath + " (Royal Magic > Recompensa diária > Montar prefab)."); return false; }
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

        RectTransform window, popup;
        CanvasGroup group;
        TMP_Text title, timerText, calendarDay, calendarMonth, loginsText, claimLabel;
        Image barFill;
        RectTransform barRect, chestsRoot, chestTemplate;
        Button claimButton, doubleButton;
        CanvasGroup doubleGroup;
        Vector2 claimPos;
        bool adPending;
        // O "x2" usa o caminho de anúncio do jogo (InitScript.PrepareBoosterReward): ao terminar o vídeo o motor credita
        // 1 booster deste tipo e chama o callback; aqui esse 1 é devolvido e o dia é resgatado em dobro.
        const BoostType AdCarrier = BoostType.Hammer;
        readonly List<ChestView> chests = new List<ChestView>();
        readonly DayView[] days = new DayView[DailyRewardState.DaysInWeek];
        bool closing, busy;
        Coroutine openRoutine;
        static Sprite softShadow;

        sealed class DayView
        {
            public RectTransform root, rewards, template;
            public Image background;
            public TMP_Text header;
            public GameObject claimed;
            public RectTransform check;
            public CanvasGroup group;
            public bool big;
            public readonly List<RewardView> items = new List<RewardView>();
        }

        sealed class RewardView
        {
            public RectTransform root, icon;
            public Image image;
            public UIMagicGlow glow;
            public TMP_Text label;
        }

        sealed class ChestView
        {
            public RectTransform root, art;
            public Image image;
            public UIMagicGlow glow;
            public GameObject check;
            public TMP_Text label;
            public int index;
        }

        void Awake()
        {
            instance = this;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            window = Child("Window") as RectTransform;
            popup = Child("ChestPopup") as RectTransform;
            title = Text("Window/Ribbon/Title");
            timerText = Text("Window/Timer/Text");
            calendarDay = Text("Window/Progress/Calendar/Day");
            calendarMonth = Text("Window/Progress/Calendar/Month");
            loginsText = Text("Window/Progress/Bar/Logins");
            barFill = Child("Window/Progress/Bar/Fill")?.GetComponent<Image>();
            barRect = Child("Window/Progress/Bar") as RectTransform;
            chestsRoot = Child("Window/Progress/Chests") as RectTransform;
            chestTemplate = Child("Window/Progress/Chests/Chest") as RectTransform;
            claimButton = Child("Window/Claim")?.GetComponent<Button>();
            claimLabel = Text("Window/Claim/Center/Label");
            if (claimButton != null) claimPos = ((RectTransform)claimButton.transform).anchoredPosition;
            doubleButton = Child("Window/Double")?.GetComponent<Button>();
            if (doubleButton != null) { doubleGroup = doubleButton.GetComponent<CanvasGroup>(); if (doubleGroup == null) doubleGroup = doubleButton.gameObject.AddComponent<CanvasGroup>(); }

            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                if (text != calendarDay) ConfigScreen.ApplyShadow(text);
            if (calendarDay != null) calendarDay.color = new Color32(92, 30, 120, 255);

            Wire("Window/Close", Close);
            if (claimButton != null) claimButton.onClick.AddListener(OnClaim);
            if (doubleButton != null) doubleButton.onClick.AddListener(OnDouble);
            var popupDim = Child("ChestPopup/Dim")?.GetComponent<Button>();
            if (popupDim != null) popupDim.onClick.AddListener(() => popupTapped = true);
            if (popup != null) popup.gameObject.SetActive(false);

            for (var i = 0; i < days.Length; i++) days[i] = BuildDay(i);
            BuildChests();
            DailyRewardState.Changed += Refresh;
        }

        void OnDisable() { adPending = false; }

        void OnDestroy()
        {
            DailyRewardState.Changed -= Refresh;
            if (instance == this) instance = null;
        }

        void OnEnable()
        {
            closing = false; busy = false; adPending = false;
            DailyRewardState.Sync();
            Refresh();
            if (popup != null) popup.gameObject.SetActive(false);
            if (openRoutine != null) StopCoroutine(openRoutine);
            openRoutine = StartCoroutine(OpenAnimation());
        }

        DayView BuildDay(int i)
        {
            var root = Child("Window/Days/Day" + (i + 1)) as RectTransform;
            if (root == null) return null;
            var view = new DayView
            {
                root = root,
                big = i == DailyRewardState.DaysInWeek - 1,
                background = root.GetComponent<Image>(),
                header = root.Find("Header")?.GetComponent<TMP_Text>(),
                rewards = root.Find("Rewards") as RectTransform,
                claimed = root.Find("Claimed")?.gameObject,
                check = root.Find("Claimed/Check") as RectTransform,
            };
            view.group = root.GetComponent<CanvasGroup>();
            if (view.group == null) view.group = root.gameObject.AddComponent<CanvasGroup>();
            view.template = view.rewards != null ? view.rewards.Find("Reward") as RectTransform : null;
            if (view.template != null) view.template.gameObject.SetActive(false);

            var items = DailyRewardSettings.Instance.DayAt(i).items;
            for (var k = 0; k < items.Count && view.template != null; k++)
            {
                var go = Instantiate(view.template.gameObject, view.rewards, false);
                go.name = "Reward" + k;
                go.SetActive(true);
                var r = new RewardView
                {
                    root = (RectTransform)go.transform,
                    icon = go.transform.Find("Icon") as RectTransform,
                    glow = go.transform.Find("Glow")?.GetComponent<UIMagicGlow>(),
                    label = go.transform.Find("Tag/Text")?.GetComponent<TMP_Text>(),
                };
                r.image = r.icon != null ? r.icon.GetComponent<Image>() : null;
                if (r.label != null) ConfigScreen.ApplyShadow(r.label);
                // espalha os prêmios na largura do card
                var t = items.Count == 1 ? 0.5f : (k + 0.5f) / items.Count;
                r.root.anchorMin = r.root.anchorMax = new Vector2(t, 0.5f);
                r.root.anchoredPosition = Vector2.zero;
                var item = items[k];
                if (r.image != null)
                {
                    r.image.sprite = IconFor(item.type);
                    r.image.preserveAspect = true;
                    AddIconShadow(r.icon);
                }
                if (r.label != null) r.label.text = item.Timed ? Minutes(item.minutes) : "x" + item.amount;
                view.items.Add(r);
            }
            return view;
        }

        void BuildChests()
        {
            if (chestsRoot == null || chestTemplate == null || barRect == null) return;
            chestTemplate.gameObject.SetActive(false);
            var list = DailyRewardSettings.Instance.milestones;
            var today = DailyRewardState.Today;
            var max = DateTime.DaysInMonth(today.Year, today.Month);   // a barra é o mês inteiro
            for (var i = 0; i < list.Count; i++)
            {
                var go = Instantiate(chestTemplate.gameObject, chestsRoot, false);
                go.name = "Chest" + i;
                go.SetActive(true);
                var view = new ChestView
                {
                    index = i,
                    root = (RectTransform)go.transform,
                    art = go.transform.Find("Image") as RectTransform,
                    glow = go.transform.Find("Glow")?.GetComponent<UIMagicGlow>(),
                    check = go.transform.Find("Check")?.gameObject,
                    label = go.transform.Find("Label")?.GetComponent<TMP_Text>(),
                };
                view.image = view.art != null ? view.art.GetComponent<Image>() : null;
                if (view.label != null) { view.label.text = list[i].Required(today).ToString(); ConfigScreen.ApplyShadow(view.label); }
                // posição na barra: proporcional à meta no mês (meta 0 = mês inteiro, fica na ponta)
                var t = Mathf.Clamp01((float)list[i].Required(today) / max);
                var width = barRect.rect.width;
                var x = Mathf.Lerp(-width * 0.5f, width * 0.5f, t);
                view.root.anchoredPosition = new Vector2(barRect.anchoredPosition.x + x, view.root.anchoredPosition.y);
                var button = go.GetComponent<Button>();
                var index = i;
                if (button != null) button.onClick.AddListener(() => OnChest(index));
                chests.Add(view);
            }
        }

        // ------------------------------------------------------------------------------------------ estado

        void Refresh()
        {
            if (days[0] == null) return;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            if (title != null) title.text = pt ? "Recompensa Diária" : "Daily Reward";

            var today = DailyRewardState.Today;
            if (calendarDay != null) calendarDay.text = today.Day.ToString();
            if (calendarMonth != null)
                calendarMonth.text = today.ToString("MMM", CultureInfo.GetCultureInfo(pt ? "pt-BR" : "en-US")).TrimEnd('.').ToUpperInvariant();
            var logins = DailyRewardState.LoginsThisMonth;
            var list = DailyRewardSettings.Instance.milestones;
            var max = DateTime.DaysInMonth(today.Year, today.Month);
            if (loginsText != null) loginsText.text = logins + "/" + DateTime.DaysInMonth(today.Year, today.Month);   // dias com login / dias do mês
            if (barFill != null) barFill.fillAmount = Mathf.Clamp01((float)logins / max);

            foreach (var chest in chests)
            {
                var state = DailyRewardState.ChestAt(chest.index);
                var rarity = (int)list[chest.index].rarity;
                if (chest.image != null) chest.image.sprite = state == DailyRewardState.Chest.Opened ? Pick(chestOpen, rarity) : Pick(chestClosed, rarity);
                // brilho só no baú pronto para abrir (o do último, sempre aceso, vazava para fora da modal)
                if (chest.glow != null) chest.glow.gameObject.SetActive(state == DailyRewardState.Chest.Ready);
                if (chest.check != null) chest.check.SetActive(state == DailyRewardState.Chest.Opened);
                if (chest.label != null) chest.label.gameObject.SetActive(state != DailyRewardState.Chest.Opened);
            }

            for (var i = 0; i < days.Length; i++)
            {
                var day = days[i];
                if (day == null) continue;
                var slot = DailyRewardState.SlotAt(i);
                var isToday = slot == DailyRewardState.Slot.Today;
                if (day.background != null) day.background.sprite = day.big ? (isToday ? bigToday : bigContainer) : (isToday ? smallToday : smallContainer);
                if (day.header != null) day.header.text = isToday ? (pt ? "Hoje" : "Today") : (pt ? "Dia " : "Day ") + (i + 1);
                if (day.claimed != null) day.claimed.SetActive(slot == DailyRewardState.Slot.Claimed);
                day.group.alpha = slot == DailyRewardState.Slot.Missed ? 0.45f : 1f;
                foreach (var item in day.items)
                {
                    if (item.glow != null) item.glow.gameObject.SetActive(isToday);
                    if (item.image != null)
                        item.image.color = slot == DailyRewardState.Slot.Missed ? new Color(0.55f, 0.55f, 0.55f, 1f)
                            : slot == DailyRewardState.Slot.Claimed ? new Color(0.8f, 0.8f, 0.8f, 1f) : Color.white;
                }
            }

            var can = DailyRewardState.CanClaimToday;
            if (claimLabel != null) claimLabel.text = can ? (pt ? "Resgatar" : "Claim") : (pt ? "Continuar" : "Continue");
            // com o prêmio de hoje: "Resgatar" e "x2" lado a lado; depois, só "Continuar" no meio
            if (doubleButton != null) doubleButton.gameObject.SetActive(can);
            if (claimButton != null) ((RectTransform)claimButton.transform).anchoredPosition = can && doubleButton != null ? claimPos : new Vector2(0f, claimPos.y);
        }

        void Update()
        {
            // a modal é só do mapa: se a fase começar por baixo, some
            if (LevelManager.THIS != null && LevelManager.GetGameStatus() != GameState.Map && !closing) { gameObject.SetActive(false); return; }
            DailyRewardState.Sync();   // virou o dia com a modal aberta
            if (timerText != null)
            {
                var left = DailyRewardState.UntilTomorrow;
                timerText.text = $"{(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}";
            }
#if !UNITY_EDITOR
            if (doubleGroup != null) doubleGroup.alpha = AdReady() ? 1f : 0.5f;   // sem vídeo carregado: apagado
#endif
            var t = Time.unscaledTime;
            foreach (var chest in chests)
            {
                if (chest.art == null || busy) continue;
                var ready = DailyRewardState.ChestAt(chest.index) == DailyRewardState.Chest.Ready;
                // pronto: balança de leve no lugar, chamando o toque
                chest.art.localRotation = Quaternion.Euler(0f, 0f, ready ? Mathf.Sin(t * 7f) * 4f * Mathf.Max(0f, Mathf.Sin(t * 1.6f)) : 0f);
            }
            Fit();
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

        float fitScale = 1f;

        // ------------------------------------------------------------------------------------------ ações

        void OnClaim()
        {
            if (busy || adPending) return;
            if (!DailyRewardState.CanClaimToday) { Close(); return; }
            var index = DailyRewardState.Claimed;
            var grants = DailyRewardState.Claim();
            if (grants.Count == 0) return;
            StartCoroutine(ClaimAnimation(days[index]));
        }

        void OnDouble()
        {
            if (busy || adPending || !DailyRewardState.CanClaimToday) return;
            var init = InitScript.Instance;
            if (init == null) return;
            var ready = AdReady();
#if UNITY_EDITOR
            var simulate = !ready;   // sem SDK de anúncios no editor: o vídeo é simulado, para dar para testar
#else
            const bool simulate = false;
#endif
            if (!ready && !simulate) return;
            if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
            adPending = true;
            init.PrepareBoosterReward(AdCarrier, 1, OnAdWatched);
            if (simulate) init.ShowReward();
            else AdsManager.THIS.ShowRewardedAds();
        }

        static bool AdReady() => AdsManager.THIS != null && AdsManager.THIS.GetRewardedUnityAdsReady();

        /// O vídeo deu a recompensa: devolve o booster que o motor creditou e espera o anúncio fechar para resgatar em dobro.
        void OnAdWatched()
        {
            if (InitScript.Instance != null) InitScript.Instance.SpendBoost(AdCarrier);
            if (this == null || !adPending || !isActiveAndEnabled) { adPending = false; return; }   // a modal fechou durante o vídeo
            StartCoroutine(ClaimAfterAd());
        }

        /// Alguns SDKs dão a recompensa com o vídeo ainda na tela: o resgate só começa quando o jogo volta ao foco.
        IEnumerator ClaimAfterAd()
        {
            while (!Application.isFocused) yield return null;
            for (float e = 0f; e < 0.35f; e += Time.unscaledDeltaTime) yield return null;
            adPending = false;
            if (!DailyRewardState.CanClaimToday) yield break;
            var index = DailyRewardState.Claimed;
            var grants = DailyRewardState.Claim(2);
            if (grants.Count == 0) yield break;
            // as faixas do card mostram o valor dobrado (30m, x2)
            var day = days[index];
            for (var k = 0; k < day.items.Count && k < grants.Count; k++)
                if (day.items[k].label != null) day.items[k].label.text = grants[k].minutes > 0 ? Minutes(grants[k].minutes) : "x" + grants[k].amount;
            yield return ClaimAnimation(day);
        }

        void OnChest(int index)
        {
            if (busy || DailyRewardState.ChestAt(index) != DailyRewardState.Chest.Ready) return;
            if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
            StartCoroutine(ChestAnimation(chests[index]));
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

        IEnumerator ClaimAnimation(DayView day)
        {
            busy = true;
            if (SoundBase.Instance != null && SoundBase.Instance.cash != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.cash);
            day.root.localScale = Vector3.one;
            // os prêmios pulam e o brilho estoura
            for (float e = 0f; e < 0.45f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.45f;
                var s = 1f + Mathf.Sin(p * Mathf.PI) * 0.35f;
                foreach (var item in day.items)
                {
                    if (item.icon != null) item.icon.localScale = Vector3.one * s;
                    if (item.glow != null) { item.glow.intensity = 1f; item.glow.transform.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.6f); }
                }
                yield return null;
            }
            foreach (var item in day.items) { if (item.icon != null) item.icon.localScale = Vector3.one; if (item.glow != null) item.glow.transform.localScale = Vector3.one; }
            Refresh();
            // carimbo do ✓
            if (day.check != null)
            {
                for (float e = 0f; e < 0.28f; e += Time.unscaledDeltaTime)
                {
                    var p = e / 0.28f;
                    day.check.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, p * p);
                    yield return null;
                }
                day.check.localScale = Vector3.one;
            }
            // os prêmios voam do card até o avatar lá em cima (como as moedas do fim de fase)
            yield return FlyToAvatar(day);
            busy = false;
        }

        /// Quantas cópias de cada prêmio voam, o intervalo entre elas e quanto cada voo dura (s).
        public static int FlyCopies = 3;
        public static float FlyGap = 0.09f, FlyTime = 0.6f;

        IEnumerator FlyToAvatar(DayView day)
        {
            var avatar = FindAvatar();
            var layer = transform as RectTransform;
            if (layer == null) yield break;
            // destino: o avatar da tela inicial (outro canvas): passa pela tela para chegar no nosso
            Vector3 to;
            if (avatar != null)
            {
                var avatarCanvas = avatar.GetComponentInParent<Canvas>();
                var cam = avatarCanvas != null && avatarCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? avatarCanvas.worldCamera : null;
                var screen = RectTransformUtility.WorldToScreenPoint(cam, avatar.position);
                var ourCanvas = GetComponentInParent<Canvas>();
                var ourCam = ourCanvas != null && ourCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? ourCanvas.worldCamera : null;
                if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(layer, screen, ourCam, out to)) to = avatar.position;
            }
            else
            {
                var corners = new Vector3[4]; layer.GetWorldCorners(corners);
                to = Vector3.Lerp(corners[1], corners[2], 0.15f);   // sem avatar: canto de cima à esquerda
            }

            var flyers = new List<(RectTransform rt, Vector3 from, float start, int seed)>();
            var n = 0;
            foreach (var item in day.items)
            {
                if (item.image == null || item.image.sprite == null || item.icon == null) continue;
                for (var c = 0; c < Mathf.Max(1, FlyCopies); c++, n++)
                {
                    var go = new GameObject("Prêmio voando", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    var rt = (RectTransform)go.transform;
                    rt.SetParent(layer, false);   // por cima de tudo da modal
                    rt.sizeDelta = item.icon.rect.size * 0.7f;
                    var img = go.GetComponent<Image>();
                    img.sprite = item.image.sprite; img.preserveAspect = true; img.raycastTarget = false;
                    go.SetActive(false);
                    flyers.Add((rt, item.icon.position, n * FlyGap, n));
                }
            }
            if (flyers.Count == 0) yield break;

            var avatarScale = avatar != null ? avatar.localScale : Vector3.one;
            var total = flyers[flyers.Count - 1].start + FlyTime;
            float lastArrival = -10f;
            var arrived = 0;
            for (float t = 0f; t < total + 0.3f; t += Time.unscaledDeltaTime)
            {
                var landed = 0;
                foreach (var f in flyers)
                {
                    var u = (t - f.start) / FlyTime;
                    if (u >= 1f) { landed++; lastArrival = Mathf.Max(lastArrival, f.start + FlyTime); }
                    var flying = u > 0f && u < 1f;
                    if (f.rt.gameObject.activeSelf != flying) f.rt.gameObject.SetActive(flying);
                    if (!flying) continue;
                    // sobe em arco e mergulha no avatar, encolhendo
                    var e = u * u * (3f - 2f * u);
                    var span = (to - f.from).magnitude;
                    var side = ((f.seed % 2 == 0) ? 1f : -1f) * (0.12f + 0.08f * (f.seed % 3)) * span;
                    var mid = (f.from + to) * 0.5f + layer.up * span * 0.35f + layer.right * side;
                    f.rt.position = Vector3.Lerp(Vector3.Lerp(f.from, mid, e), Vector3.Lerp(mid, to, e), e);
                    f.rt.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.45f, e) * Mathf.Clamp01(u * 6f);
                    f.rt.localRotation = Quaternion.Euler(0f, 0f, (1f - e) * 30f * ((f.seed % 2 == 0) ? 1f : -1f));
                }
                if (landed > arrived)
                {
                    arrived = landed;
                    if (SoundBase.Instance != null && SoundBase.Instance.click != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
                }
                // o avatar pula a cada chegada
                if (avatar != null)
                {
                    var bump = lastArrival > 0f ? Mathf.Exp(-(t - lastArrival) * 12f) : 0f;
                    avatar.localScale = avatarScale * (1f + 0.18f * bump);
                }
                yield return null;
            }
            if (avatar != null) avatar.localScale = avatarScale;
            foreach (var f in flyers) if (f.rt != null) Destroy(f.rt.gameObject);
        }

        /// O avatar da barra de cima da tela inicial (TopHud/Avatar), se estiver na tela.
        static RectTransform FindAvatar()
        {
            foreach (var home in FindObjectsByType<HomeScreen>(FindObjectsSortMode.None))
                foreach (var t in home.GetComponentsInChildren<RectTransform>(true))
                    if (t.name == "Avatar" && t.parent != null && t.parent.name == "TopHud" && t.gameObject.activeInHierarchy)
                        return t;
            return null;
        }

        bool popupTapped;

        IEnumerator ChestAnimation(ChestView chest)
        {
            busy = true;
            var list = DailyRewardSettings.Instance.milestones;
            var rarity = (int)list[chest.index].rarity;
            // treme na barra
            for (float e = 0f; e < 0.35f; e += Time.unscaledDeltaTime)
            {
                if (chest.art != null) chest.art.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(e * 70f) * 9f);
                yield return null;
            }
            if (chest.art != null) chest.art.localRotation = Quaternion.identity;
            var grants = DailyRewardState.OpenChest(chest.index);
            if (popup == null) { Refresh(); busy = false; yield break; }

            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var popupChest = popup.Find("Chest") as RectTransform;
            var popupImage = popupChest != null ? popupChest.GetComponent<Image>() : null;
            var popupGlow = popup.Find("Glow")?.GetComponent<UIMagicGlow>();
            var popupTitle = popup.Find("Title")?.GetComponent<TMP_Text>();
            var hint = popup.Find("Hint")?.GetComponent<TMP_Text>();
            var itemsRoot = popup.Find("Items") as RectTransform;
            var itemTemplate = popup.Find("Items/Item") as RectTransform;
            var popupGroup = popup.GetComponent<CanvasGroup>();
            if (popupGroup == null) popupGroup = popup.gameObject.AddComponent<CanvasGroup>();
            if (popupTitle != null)
                popupTitle.text = rarity == 2 ? (pt ? "Baú de Ouro!" : "Gold Chest!") : rarity == 1 ? (pt ? "Baú de Prata!" : "Silver Chest!") : (pt ? "Baú de Bronze!" : "Bronze Chest!");
            if (hint != null) { hint.text = pt ? "Toque para continuar" : "Tap to continue"; hint.gameObject.SetActive(false); }
            if (popupImage != null) { popupImage.sprite = Pick(chestClosed, rarity); popupImage.preserveAspect = true; AddIconShadow(popupChest, 0.8f); }
            if (popupGlow != null) popupGlow.intensity = 0.35f;
            if (itemTemplate != null) itemTemplate.gameObject.SetActive(false);
            if (itemsRoot != null)
                for (var i = itemsRoot.childCount - 1; i >= 0; i--)
                    if (itemsRoot.GetChild(i) != itemTemplate) Destroy(itemsRoot.GetChild(i).gameObject);
            popup.gameObject.SetActive(true);
            popup.SetAsLastSibling();
            popupTapped = false;

            // entra
            for (float e = 0f; e < 0.3f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.3f;
                popupGroup.alpha = p;
                if (popupChest != null) popupChest.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, BackOut(p));
                yield return null;
            }
            popupGroup.alpha = 1f;
            // antecipação: treme cada vez mais forte
            for (float e = 0f; e < 0.7f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.7f;
                if (popupChest != null) popupChest.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(e * 55f) * 7f * p);
                if (popupGlow != null) popupGlow.intensity = Mathf.Lerp(0.35f, 0.8f, p);
                yield return null;
            }
            // abre com estouro de luz
            if (popupChest != null) popupChest.localRotation = Quaternion.identity;
            if (popupImage != null) popupImage.sprite = Pick(chestOpen, rarity);
            if (SoundBase.Instance != null && SoundBase.Instance.star != null && SoundBase.Instance.star.Length > 0) SoundBase.Instance.PlayOneShot(SoundBase.Instance.star[SoundBase.Instance.star.Length - 1]);
            for (float e = 0f; e < 0.25f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.25f;
                if (popupChest != null) popupChest.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.18f);
                if (popupGlow != null) { popupGlow.intensity = 1f; popupGlow.transform.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.5f); }
                yield return null;
            }
            if (popupGlow != null) popupGlow.transform.localScale = Vector3.one;

            // prêmios saem do baú em arco e pousam em fila
            if (itemsRoot != null && itemTemplate != null)
            {
                var spacing = 230f;
                var start = -(grants.Count - 1) * spacing * 0.5f;
                var origin = popupChest != null ? (Vector2)itemsRoot.InverseTransformPoint(popupChest.position) : Vector2.zero;
                for (var i = 0; i < grants.Count; i++)
                {
                    var g = grants[i];
                    var go = Instantiate(itemTemplate.gameObject, itemsRoot, false);
                    go.SetActive(true);
                    var rt = (RectTransform)go.transform;
                    var icon = go.transform.Find("Icon")?.GetComponent<Image>();
                    var text = go.transform.Find("Text")?.GetComponent<TMP_Text>();
                    if (icon != null) { icon.sprite = g.coins ? coinIcon : IconFor(g.type); icon.preserveAspect = true; AddIconShadow(icon.rectTransform); }
                    if (text != null) { text.text = g.coins ? "+" + g.amount : g.minutes > 0 ? Minutes(g.minutes) : "x" + g.amount; ConfigScreen.ApplyShadow(text); }
                    if (SoundBase.Instance != null && SoundBase.Instance.swish != null && SoundBase.Instance.swish.Length > 0) SoundBase.Instance.PlayOneShot(SoundBase.Instance.swish[0]);
                    var target = new Vector2(start + i * spacing, 0f);
                    for (float e = 0f; e < 0.42f; e += Time.unscaledDeltaTime)
                    {
                        var p = e / 0.42f;
                        var q = 1f - (1f - p) * (1f - p);
                        rt.anchoredPosition = Vector2.Lerp(origin, target, q) + Vector2.up * Mathf.Sin(p * Mathf.PI) * 160f;
                        rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, q);
                        yield return null;
                    }
                    rt.anchoredPosition = target; rt.localScale = Vector3.one;
                    if (g.coins && SoundBase.Instance != null && SoundBase.Instance.cash != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.cash);
                }
            }
            if (hint != null) hint.gameObject.SetActive(true);
            Refresh();
            popupTapped = false;
            while (!popupTapped)
            {
                if (hint != null) hint.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                yield return null;
            }
            for (float e = 0f; e < 0.2f; e += Time.unscaledDeltaTime) { popupGroup.alpha = 1f - e / 0.2f; yield return null; }
            popup.gameObject.SetActive(false);
            busy = false;
        }

        static float BackOut(float t)
        {
            const float s = 1.70158f;
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }

        // ------------------------------------------------------------------------------------------ figuras

        public Sprite IconFor(BoostType type)
        {
            foreach (var entry in icons)
                if (entry != null && entry.type == type && entry.icon != null) return entry.icon;
            switch (type)
            {
                case BoostType.Stripes:
                    if (LineV2Entry.TryGetArt(out var frames, out _) && frames != null && frames.Length > 0) return frames[0];
                    break;
                case BoostType.MulticolorCandy:
                    if (CosmicOrb.Active) return CosmicOrb.IconFilled(0.8f);
                    if (ColorPotion.HasArt) return ColorPotion.RestSprite;
                    break;
                case BoostType.Marmalade:
                    if (FireworkRocket.HasArt) return FireworkRocket.RestSprite;
                    break;
            }
            var shop = BoostShopCatalog.Find(type);
            if (shop != null && shop.icon != null) return shop.icon;
            var intro = BoosterIntroCatalog.Instance;
            if (intro != null)
                foreach (var entry in intro.entries)
                    if (entry != null && entry.type == type && entry.icon != null) return entry.icon;
            return ChestOpenArt.Star;
        }

        /// Sombra dos ícones: a sombra recortada do próprio desenho (deslocada para baixo) e uma mancha macia no "chão".
        static void AddIconShadow(RectTransform icon, float groundWidth = 0.9f)
        {
            if (icon == null) return;
            var image = icon.GetComponent<Image>();
            if (image != null && icon.GetComponent<Shadow>() == null)
            {
                var shadow = icon.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.16f, 0.04f, 0.12f, 0.45f);
                shadow.effectDistance = new Vector2(5f, -9f);
                shadow.useGraphicAlpha = true;
            }
            if (icon.parent == null || icon.parent.Find(icon.name + "Ground") != null) return;
            if (softShadow == null) softShadow = MakeSoftShadow();
            var go = new GameObject(icon.name + "Ground", typeof(RectTransform), typeof(Image)) { layer = icon.gameObject.layer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(icon.parent, false);
            rt.SetSiblingIndex(icon.GetSiblingIndex());
            rt.anchorMin = icon.anchorMin; rt.anchorMax = icon.anchorMax; rt.pivot = new Vector2(0.5f, 0.5f);
            var size = icon.rect.size;
            rt.sizeDelta = new Vector2(size.x * groundWidth, size.y * 0.2f);
            rt.anchoredPosition = icon.anchoredPosition + new Vector2((0.5f - icon.pivot.x) * size.x, -icon.pivot.y * size.y + size.y * 0.06f);
            var img = go.GetComponent<Image>();
            img.sprite = softShadow; img.raycastTarget = false;
            img.color = new Color(0.2f, 0.05f, 0.15f, 0.42f);
        }

        static Sprite MakeSoftShadow()
        {
            const int w = 128, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var dx = (x + 0.5f) / w * 2f - 1f; var dy = (y + 0.5f) / h * 2f - 1f;
                var d = Mathf.Sqrt(dx * dx + dy * dy);
                var a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static Sprite Pick(Sprite[] list, int index) => list != null && list.Length > 0 ? list[Mathf.Clamp(index, 0, list.Length - 1)] : null;

        static string Minutes(int minutes) => minutes >= 60 && minutes % 60 == 0 ? minutes / 60 + "h" : minutes + "m";

        // ------------------------------------------------------------------------------------------ util

        Transform Child(string path) => transform.Find(path);
        TMP_Text Text(string path) => Child(path)?.GetComponent<TMP_Text>();

        void Wire(string path, Action action)
        {
            var button = Child(path)?.GetComponent<Button>();
            if (button != null) button.onClick.AddListener(() => action());
        }
    }
}
