// Liga a modal de missão falha (prefab Resources/UI/MissionFailedModal) à janela MenuFailed do motor, que só abre depois
// de o jogador recusar as jogadas extras. Mostra os objetivos com um X nos que faltaram, os modificadores para a próxima
// tentativa e um modificador grátis por anúncio. A regra continua no motor: "De novo" e o X repassam o toque aos botões
// antigos "Again" e "Map", que ficam escondidos por baixo.
using System;
using System.Collections.Generic;
using System.Linq;
using SweetSugar.Scripts;
using SweetSugar.Scripts.AdsEvents;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI.Boost;
using SweetSugar.Scripts.System;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    // Depois do LateUpdate do PreGameModalView, que reajusta a escala da janela à tela a cada quadro.
    [DefaultExecutionOrder(100)]
    public sealed class MissionFailedModal : MonoBehaviour
    {
        /// Segundos que cada modificador fica na bolinha do anúncio antes de trocar pelo próximo.
        public static float BadgeSeconds = 1.6f;
        public static float EnterSeconds = 0.4f, DimSeconds = 0.35f;
        static readonly BoostType[] Types = { BoostType.Stripes, BoostType.Packages, BoostType.MulticolorCandy };

        MissionFailedView extra;
        PreGameModalView view;
        Graphic[] old = new Graphic[0];
        Renderer[] oldRenderers = new Renderer[0];
        Button oldAgain, oldMap;
        CanvasGroup group;
        Image dim;
        float dimAlpha, clock, adAskedAt = -10f;
        readonly HashSet<BoostType> picked = new HashSet<BoostType>();
        readonly List<GameObject> goals = new List<GameObject>();
        BoostType offered = BoostType.None;
        bool leaving;
        bool adWatched;            // um vídeo por derrota; além disso cada modificador tem as horas dele (BoostAdCooldown)
        Vector3 playRest, playAlone;

        /// true = a modal assumiu a janela (ou já tinha assumido). false = falta o prefab: vale a modal de derrota antiga.
        public static bool Install(GameObject menu)
        {
            if (menu == null) return false;
            if (menu.GetComponent<MissionFailedModal>() != null) return true;
            var prefab = Resources.Load<GameObject>(MissionFailedView.ResourcePath);
            if (prefab == null || prefab.GetComponent<MissionFailedView>() == null) return false;
            var modal = menu.AddComponent<MissionFailedModal>();
            modal.Build(prefab);
            if (menu.activeInHierarchy) modal.Begin();
            return true;
        }

        void Build(GameObject prefab)
        {
            var buttons = GetComponentsInChildren<Button>(true);
            oldAgain = buttons.FirstOrDefault(b => b.name == "Again");
            oldMap = buttons.FirstOrDefault(b => b.name == "Map");
            old = GetComponentsInChildren<Graphic>(true);
            oldRenderers = GetComponentsInChildren<Renderer>(true);
            HideOld();

            extra = Instantiate(prefab, transform, false).GetComponent<MissionFailedView>();
            extra.name = "MissionFailedModal";
            view = extra.window;
            foreach (var child in extra.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = gameObject.layer;
            group = view.panel.GetComponent<CanvasGroup>();
            if (group == null) group = view.panel.gameObject.AddComponent<CanvasGroup>();
            dim = view.dim != null ? view.dim.GetComponent<Image>() : null;
            if (dim != null) dimAlpha = dim.color.a;

            // com o vídeo já usado o botão azul some e o "De novo" vai para o meio dos dois
            playRest = view.play.transform.localPosition;
            var freeRest = view.play.transform.parent.InverseTransformPoint(extra.free.transform.position);
            playAlone = new Vector3((playRest.x + freeRest.x) * 0.5f, playRest.y, playRest.z);

            view.play.onClick.AddListener(Retry);
            view.close.onClick.AddListener(Leave);
            extra.free.onClick.AddListener(WatchForBooster);
            for (var i = 0; i < view.slots.Length; i++)
            {
                var slot = view.slots[i];
                if (i >= Types.Length) { slot.button.gameObject.SetActive(false); continue; }
                var type = Types[i];
                PreGameSlots.SetIcon(view, slot, type);
                slot.button.onClick.AddListener(() => Toggle(type));
            }
            if (view.goalIcon != null) view.goalIcon.gameObject.SetActive(false);
            if (view.goalCount != null) view.goalCount.gameObject.SetActive(false);
            extra.missedMark.gameObject.SetActive(false);
            extra.doneMark.gameObject.SetActive(false);
        }

        void OnEnable() { if (view != null) Begin(); }

        void Begin()
        {
            clock = 0f; leaving = false; adWatched = false; adAskedAt = -10f; offered = BoostType.None;
            picked.Clear();
            ShowGoals();
            Enter();
            Sync();
        }

        static int Level => LevelManager.THIS != null ? LevelManager.THIS.currentLevel : PlayerPrefs.GetInt("OpenLevel", 1);

        // ------------------------------------------------------------------------------------------ objetivos

        void ShowGoals()
        {
            foreach (var go in goals) if (go != null) Destroy(go);
            goals.Clear();
            var data = LevelManager.THIS != null ? LevelManager.THIS.levelData : null;
            var targets = data != null ? data.GetTargetContainersForUI() : null;
            if (targets == null || targets.Length == 0 || view.goalIcon == null) return;
            var step = Mathf.Min(PreGameModal.GoalStep, (view.goalsArea.rect.width - 40f) / targets.Length);
            var side = Mathf.Min(PreGameModal.GoalIconSize, step * 0.88f);
            for (var i = 0; i < targets.Length; i++)
                goals.Add(Goal(extra, targets[i].extraObject as Sprite, (i - (targets.Length - 1) * 0.5f) * step, side, targets[i].IsTotalTargetReached()));
        }

        /// Um objetivo no quadro: o ícone e, no canto dele, o X (faltou) ou o ✓ (alcançado).
        public static GameObject Goal(MissionFailedView extra, Sprite sprite, float x, float side, bool reached)
        {
            var view = extra.window;
            var icon = Instantiate(view.goalIcon, view.goalsArea, false);
            icon.name = "Goal";
            icon.gameObject.SetActive(true);
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.rectTransform.sizeDelta = new Vector2(side, side);
            icon.rectTransform.anchoredPosition = new Vector2(x, 0f);
            var mark = Instantiate(reached ? extra.doneMark : extra.missedMark, icon.transform, false);
            mark.gameObject.SetActive(true);
            mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            mark.rectTransform.anchoredPosition = new Vector2(side * 0.3f, -side * 0.3f);
            return icon.gameObject;
        }

        // ------------------------------------------------------------------------------------------ modificadores

        void Toggle(BoostType type)
        {
            if (!PowerUpUnlocks.IsUnlocked(type, Level)) return;
            if (InfiniteBoosters.RemainingFor(type) > TimeSpan.Zero) InfiniteBoosters.Toggle(type);
            else if (picked.Contains(type)) picked.Remove(type);
            else if (PlayerPrefs.GetInt(type.ToString()) > 0) picked.Add(type);
            else { OpenShop(type); return; }
            Click();
        }

        // Sem estoque: abre a compra do motor; comprou, já fica escolhido.
        void OpenShop(BoostType type)
        {
            var menu = MenuReference.THIS != null ? MenuReference.THIS.BoostShop : null;
            var shop = menu != null ? menu.GetComponent<BoostShop>() : null;
            var product = shop != null ? shop.boostProducts.FirstOrDefault(p => p != null && p.boostType == type) : null;
            if (product == null) return;
            Click();
            menu.transform.SetAsLastSibling();
            shop.SetBoost(product, () => { if (PlayerPrefs.GetInt(type.ToString()) > 0) picked.Add(type); });
        }

        // ------------------------------------------------------------------------------------------ modificador grátis

        static bool AdReady() => AdsManager.THIS != null && AdsManager.THIS.GetRewardedUnityAdsReady();

        static bool AdAvailable()
        {
#if UNITY_EDITOR
            return true;       // no editor o vídeo é simulado
#else
            return AdReady();
#endif
        }

        // Os que o jogador já conhece e cujo vídeo já liberou (o mesmo limite de horas da modal de compra).
        static List<BoostType> Offers() =>
            Types.Where(t => PowerUpUnlocks.IsUnlocked(t, Level) && BoostAdCooldown.IsAvailable(t)).ToList();

        void WatchForBooster()
        {
            var init = InitScript.Instance;
            if (init == null || adWatched || offered == BoostType.None || Time.unscaledTime - adAskedAt < 1.5f) return;
            var ready = AdReady();
#if UNITY_EDITOR
            var simulate = !ready;
#else
            const bool simulate = false;
#endif
            if (!ready && !simulate) return;
            adAskedAt = Time.unscaledTime;
            var type = offered;
            Click();
            init.PrepareBoosterReward(type, 1, () =>
            {
                BoostAdCooldown.Start(type);
                adWatched = true;
                if (this != null && InfiniteBoosters.RemainingFor(type) <= TimeSpan.Zero) picked.Add(type);   // já entra na próxima tentativa
            });
            if (simulate) init.ShowReward();
            else AdsManager.THIS.ShowRewardedAds();
        }

        void SyncFree(bool pt)
        {
            if (extra.free.gameObject.activeSelf == adWatched) extra.free.gameObject.SetActive(!adWatched);
            view.play.transform.localPosition = adWatched ? playAlone : playRest;
            if (adWatched) { extra.badge.gameObject.SetActive(false); return; }
            var offers = Offers();
            offered = offers.Count == 0 ? BoostType.None : offers[(int)(clock / Mathf.Max(0.2f, BadgeSeconds)) % offers.Count];
            var can = offered != BoostType.None && AdAvailable();
            extra.free.interactable = can;
            extra.freeGroup.alpha = can ? 1f : 0.55f;
            extra.badge.gameObject.SetActive(offered != BoostType.None);
            if (offered != BoostType.None)
            {
                extra.badgeIcon.sprite = PreGameSlots.IconFor(view, offered);
                var t = clock % Mathf.Max(0.2f, BadgeSeconds);
                extra.badgeIcon.rectTransform.localScale = Vector3.one * (1f + 0.18f * Mathf.Exp(-t * 9f) * Mathf.Cos(t * 18f));   // pulinho na troca
                extra.freeLabel.text = pt ? "Booster\ngrátis" : "Free\nBooster";
                return;
            }
            // todos já foram ganhos: quanto falta para o primeiro liberar
            var next = Types.Where(t => PowerUpUnlocks.IsUnlocked(t, Level)).Select(BoostAdCooldown.Remaining).DefaultIfEmpty(TimeSpan.Zero).Min();
            extra.freeLabel.text = next > TimeSpan.Zero ? PreGameSlots.Clock(next) : pt ? "Booster\ngrátis" : "Free\nBooster";
        }

        // ------------------------------------------------------------------------------------------ sair

        void Retry()
        {
            if (leaving) return;
            // sem vidas a fase não reabre: oferece as vidas antes de recarregar a cena
            var lives = MenuReference.THIS != null ? MenuReference.THIS.LiveShop : null;
            if (InitScript.lifes <= 0 && lives != null)
            {
                Click();
                lives.transform.SetAsLastSibling();
                lives.gameObject.SetActive(true);
                return;
            }
            leaving = true;
            RetryBoosters.Keep(picked);
            if (oldAgain != null) oldAgain.onClick.Invoke();
        }

        void Leave()
        {
            if (leaving) return;
            leaving = true;
            if (HomeTransition.Leave()) return;      // com o véu, sem a tela de "Loading" antiga do pacote
            if (oldMap != null) oldMap.onClick.Invoke(); else gameObject.SetActive(false);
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
            Enter();
            Sync();
        }

        // Fundo escurece, depois a janela cresce e aparece (como na vitória).
        void Enter()
        {
            if (dim != null) { var c = dim.color; c.a = dimAlpha * Mathf.Clamp01(clock / DimSeconds); dim.color = c; }
            var u = Mathf.Clamp01((clock - DimSeconds * 0.5f) / EnterSeconds);
            group.alpha = Mathf.Clamp01(u * 1.6f);
            group.interactable = u >= 1f;
            if (u >= 1f) return;
            view.Fit();
            var m = u - 1f;
            view.panel.localScale *= Mathf.LerpUnclamped(0.85f, 1f, 1f + 2.25f * m * m * m + 1.25f * m * m);
        }

        void Sync()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var level = Level;
            if (view.titleHard != null) view.titleHard.text = (pt ? "Fase " : "Level ") + level;
            if (view.goalsLabel != null) view.goalsLabel.text = pt ? "Missão falhou!" : "Mission Failed!";
            if (view.boostersLabel != null) view.boostersLabel.text = pt ? "Escolha os modificadores" : "Choose your boosters";
            if (view.playLabel != null) view.playLabel.text = pt ? "De novo" : "Retry";
            for (var i = 0; i < Types.Length && i < view.slots.Length; i++)
                PreGameSlots.Paint(view, view.slots[i], Types[i], level, false, picked.Contains(Types[i]) && PlayerPrefs.GetInt(Types[i].ToString()) > 0, pt);
            SyncFree(pt);
        }
    }
}
