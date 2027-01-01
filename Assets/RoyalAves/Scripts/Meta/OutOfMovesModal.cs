// Liga a modal "Acabaram as jogadas" à janela PreFailed do motor. A regra continua no motor (quanto custa, quantas jogadas
// entram, o que acontece ao desistir): aqui ficam só o desenho, a entrada e a saída suaves e os toques.
// A animação antiga (bannerFailed) segue viva por baixo porque é ela que fecha a janela: para em WaitForGiveUp esperando
// a escolha e, quando o jogador escolhe, corre até o fim. Aqui ela é adiantada para terminar junto com a nossa saída.
using System.Linq;
using SweetSugar.Scripts;
using SweetSugar.Scripts.AdsEvents;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.System;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DefaultExecutionOrder(100)]
    public sealed class OutOfMovesModal : MonoBehaviour
    {
        /// Respiro entre a última jogada e a janela (s).
        public static float OpenDelay = 0.7f;
        /// Entrada: o fundo escurece enquanto a janela sobe e aparece; depois a bola e os botões. Saída no fim.
        public static float DimSeconds = 0.45f, EnterSeconds = 0.6f, BallDelay = 0.35f, BallSeconds = 0.45f, ButtonsDelay = 0.6f, ButtonsSeconds = 0.35f, ExitSeconds = 0.35f;
        const string Clip = "bannerFailed";

        OutOfMovesView view;
        Graphic[] old = new Graphic[0];
        Renderer[] oldRenderers = new Renderer[0];
        AnimationEventManager engine;
        PreFailed rules;
        AnimationState banner;
        CanvasGroup group, buyGroup, watchGroup;
        Vector2 buyRest;
        float dimAlpha, clock, exitAt = -1f, adAskedAt = -10f;
        bool waited;
        // O vídeo vale uma vez por tentativa da fase: da segunda vez em diante só sobra continuar com moedas.
        static bool adUsed;
        bool adOffered, adPending;

        /// O prefab existe: o motor pula a palavra antiga e abre a janela logo (LevelManager, estado PreFailed).
        public static bool Ready => MenuReference.THIS != null && MenuReference.THIS.PreFailed != null && MenuReference.THIS.PreFailed.GetComponent<OutOfMovesModal>() != null;

        sealed class Watcher : MonoBehaviour
        {
            GameObject seen;
            void Update()
            {
                var menu = MenuReference.THIS != null ? MenuReference.THIS.PreFailed : null;
                if (menu != null && menu != seen && Install(menu)) seen = menu;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            adUsed = false;
            LevelManager.OnEnterGame -= NewAttempt;
            LevelManager.OnEnterGame += NewAttempt;
            var go = new GameObject("Modal acabaram as jogadas (vigia)") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        static void NewAttempt() => adUsed = false;

        public static bool Install(GameObject menu)
        {
            if (menu == null) return false;
            if (menu.GetComponent<OutOfMovesModal>() != null) return true;
            var prefab = Resources.Load<GameObject>(OutOfMovesView.ResourcePath);
            if (prefab == null || prefab.GetComponent<OutOfMovesView>() == null) return false;
            var modal = menu.AddComponent<OutOfMovesModal>();
            modal.Build(prefab);
            if (menu.activeInHierarchy) modal.Begin();
            return true;
        }

        void Build(GameObject prefab)
        {
            engine = GetComponent<AnimationEventManager>();
            rules = GetComponent<PreFailed>();
            var anim = GetComponent<Animation>();
            if (anim != null) banner = anim[Clip];
            old = GetComponentsInChildren<Graphic>(true);
            oldRenderers = GetComponentsInChildren<Renderer>(true);
            HideOld();

            view = Instantiate(prefab, transform, false).GetComponent<OutOfMovesView>();
            view.name = "OutOfMovesModal";
            foreach (var child in view.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = gameObject.layer;
            group = Group(view.panel);
            buyGroup = Group(view.buy.transform);
            watchGroup = Group(view.watch.transform);
            buyRest = ((RectTransform)view.buy.transform).anchoredPosition;
            dimAlpha = view.dim.color.a;
            view.buy.onClick.AddListener(Buy);
            view.watch.onClick.AddListener(Watch);
            view.close.onClick.AddListener(GiveUp);
        }

        static CanvasGroup Group(Transform t)
        {
            var g = t.GetComponent<CanvasGroup>();
            return g != null ? g : t.gameObject.AddComponent<CanvasGroup>();
        }

        void OnEnable() { if (view != null) Begin(); }

        void Begin()
        {
            clock = 0f; exitAt = -1f; adAskedAt = -10f; waited = false;
            adOffered = !adUsed; adPending = false;      // decidido ao abrir: o botão não some no meio da saída
            view.buy.interactable = true;
            Draw();
            Sync();
        }

        // ------------------------------------------------------------------------------------------ escolhas

        bool CanChoose => exitAt < 0f && waited;

        void Buy()
        {
            if (!CanChoose || LevelManager.THIS == null || engine == null) return;
            if (InitScript.Gems < LevelManager.THIS.ContinueCost)
            {
                Click();
                var shop = MenuReference.THIS.GemsShop;
                if (!HomeScreen.TryOpenShop() && shop != null)
                {
                    shop.transform.SetAsLastSibling();
                    shop.gameObject.SetActive(true);
                }
                return;
            }
            adPending = false;
            engine.BuyFailed(view.buy.gameObject);      // cobra, soma as jogadas e solta a animação antiga
        }

        static bool AdReady() => AdsManager.THIS != null && AdsManager.THIS.GetRewardedUnityAdsReady();

        static bool AdAvailable()
        {
#if UNITY_EDITOR
            return true;       // no editor o vídeo é simulado
#else
            return AdReady();
#endif
        }

        void Watch()
        {
            var init = InitScript.Instance;
            if (!CanChoose || !adOffered || init == null || Time.unscaledTime - adAskedAt < 1.5f) return;
            var ready = AdReady();
#if !UNITY_EDITOR
            if (!ready) return;
#endif
            adAskedAt = Time.unscaledTime;
            Click();
            // a janela fica aberta durante o vídeo: só fecha quando o prêmio chega (GoOnFailed)
            adPending = true;
            init.currentReward = RewardsType.GetGoOn;
            if (ready) AdsManager.THIS.ShowRewardedAds();
            else init.ShowReward();
        }

        void GiveUp()
        {
            if (!CanChoose || engine == null) return;
            Click();
            adPending = false;
            engine.GiveUp();
        }

        static void Click() { if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click); }

        // ------------------------------------------------------------------------------------------ desenho

        void HideOld()
        {
            foreach (var graphic in old) if (graphic != null && graphic.enabled) graphic.enabled = false;
            foreach (var r in oldRenderers) if (r != null && r.enabled) r.enabled = false;
        }

        void LateUpdate()
        {
            if (view == null) return;
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            HideOld();
            FollowBanner();
            Draw();
            Sync();
        }

        // Parada = esperando a escolha. Voltou a andar = o motor aceitou a compra, o vídeo ou a desistência: sai.
        void FollowBanner()
        {
            if (banner == null) { waited = true; return; }
            if (banner.speed == 0f)
            {
                waited = true;
                banner.time = Mathf.Max(banner.time, banner.length - ExitSeconds);
            }
            else if (waited && exitAt < 0f)
            {
                exitAt = clock;
                if (adPending) adUsed = true;      // saiu pelo prêmio do vídeo (fechar o vídeo antes do fim não gasta a chance)
                adPending = false;
            }
        }

        static float Part(float time, float delay, float seconds) => Mathf.Clamp01((time - delay) / Mathf.Max(0.01f, seconds));
        static float Smooth(float t) => t * t * (3f - 2f * t);
        static float Out(float t) { t = 1f - t; return 1f - t * t * t; }
        static float Back(float t) { t -= 1f; return 1f + 2.2f * t * t * t + 1.2f * t * t; }

        void Draw()
        {
            var leave = exitAt < 0f ? 0f : Smooth(Part(clock, exitAt, ExitSeconds * 0.85f));
            var c = view.dim.color; c.a = dimAlpha * Smooth(Part(clock, 0f, DimSeconds)) * (1f - leave); view.dim.color = c;

            var enter = Out(Part(clock, 0.1f, EnterSeconds));
            view.Fit();
            view.panel.localScale *= Mathf.Lerp(0.9f, 1f, enter) * Mathf.Lerp(1f, 0.94f, leave);
            view.panel.anchoredPosition += new Vector2(0f, Mathf.Lerp(-90f, 0f, enter) - 40f * leave);
            group.alpha = Smooth(Part(clock, 0.1f, EnterSeconds * 0.7f)) * (1f - leave);
            group.interactable = exitAt < 0f;

            // a bola cresce dentro do quadro e fica respirando de leve
            var ball = Part(clock, BallDelay, BallSeconds);
            var breath = 1f + 0.018f * Mathf.Sin((clock - BallDelay - BallSeconds) * 2.6f) * Part(clock, BallDelay + BallSeconds, 0.6f);
            view.ball.localScale = Vector3.one * (ball <= 0f ? 0f : Back(ball) * breath);
            buyGroup.alpha = watchGroup.alpha = Smooth(Part(clock, ButtonsDelay, ButtonsSeconds));
        }

        void Sync()
        {
            var level = LevelManager.THIS;
            if (level == null) return;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var bomb = rules != null && rules.objects != null && rules.objects.Length > 1 && rules.objects[1].activeSelf;
            var time = !bomb && level.levelData != null && level.levelData.limitType == LIMIT.TIME;
            var amount = bomb ? 5 : time ? level.ExtraFailedSecs : level.ExtraFailedMoves;
            view.title.text = bomb ? (pt ? "A bomba vai explodir" : "The bomb will explode") : time ? (pt ? "Acabou o tempo" : "Out of time") : Title(pt);
            view.question.text = pt ? "Continuar?" : "Continue?";
            view.ballText.text = "+" + amount;
            view.message.text = Message(amount, bomb, time, pt);
            view.buyLabel.text = CoinFormat.Short(level.ContinueCost);
            view.watchLabel.text = pt ? "Grátis" : "Free";

            var ad = adOffered && AdAvailable();
            if (view.watch.gameObject.activeSelf != ad) view.watch.gameObject.SetActive(ad);
            ((RectTransform)view.buy.transform).anchoredPosition = ad ? buyRest : new Vector2(OutOfMovesView.PanelWidth * 0.5f, buyRest.y);
        }

        // "jogadas" começa com letras que descem (j, g) e termina sem nenhuma: na mesma linha de base parece subir. Compensação
        // óptica: um respiro antes do j e o fim da palavra um nada mais baixo.
        const string Plays = "<space=0.06em>jog<voffset=-0.008em>ad</voffset><voffset=-0.016em>as</voffset>";

        public static string Title(bool pt) => pt ? "Acabaram as " + Plays : "Out of moves";

        public static string Message(int amount, bool bomb, bool time, bool pt)
        {
            var n = "<color=#CD6414>" + amount + "</color>";
            if (bomb) return pt ? $"Adicione {n} {Plays} à bomba!" : $"Add {n} moves to the bomb!";
            if (time) return pt ? $"Adicione {n} segundos para continuar!" : $"Add {n} seconds to keep going!";
            return pt ? $"Adicione {n} {Plays} para continuar!" : $"Add {n} moves to keep going!";
        }
    }
}
