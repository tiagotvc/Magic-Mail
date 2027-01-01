// Liga a modal pré-jogo nova (prefab Resources/UI/PreGameModal) ao pré-nível do motor. O MenuPlay e os BoostIcon do
// SweetSugar continuam mandando na regra (escolher, comprar, travar, começar a fase): aqui só se esconde o desenho
// antigo e se mostra o novo, repassando os toques.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI;
using SweetSugar.Scripts.GUI.Boost;
using SweetSugar.Scripts.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class PreGameModal : MonoBehaviour
    {
        /// Tamanho do ícone dentro do botão, em pixels da arte da janela. A light ball preenche a arte quase toda,
        /// então fica menor que os outros para caber no círculo.
        public static float LineIconSize = 175f, RocketIconSize = 165f, BombIconSize = 190f, PotionIconSize = 155f;
        /// Sombra dos ícones dos modificadores: deslocamento (pixels da arte da janela) e cor.
        public static Vector2 IconShadowOffset = new Vector2(5f, -9f);
        public static Color IconShadowColor = new Color(0.30f, 0.12f, 0f, 0.45f);
        /// Objetivos na modal de missão falha: tamanho do ícone e distância máxima entre eles.
        public static float GoalIconSize = 150f, GoalStep = 190f;
        /// Distância máxima entre as recompensas.
        public static float RewardStep = 230f;

        PreGameModalView view;
        int difficultyLevel = -1;
        LevelDifficulty difficulty = LevelDifficulty.Normal;
        bool eyeFlamesAdded;
        BoostIcon[] backends = new BoostIcon[0];
        Image[] rewardIcons = new Image[0];
        TMP_Text[] rewardTexts = new TMP_Text[0];

        // Vigia: assim que o pré-nível do motor existe na cena, a modal nova assume o desenho dele. Assim não importa
        // por onde o pré-nível é aberto (tela inicial, mapa, repetir fase).
        sealed class Watcher : MonoBehaviour
        {
            GameObject seen;
            void Update()
            {
                var menus = SweetSugar.Scripts.System.MenuReference.THIS;
                var menu = menus != null ? menus.MenuPlay : null;
                if (menu == null || menu == seen) return;
                if (Install(menu)) seen = menu;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            var go = new GameObject("Modal pré-jogo (vigia)") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        /// true = a modal nova assumiu este MenuPlay (ou já tinha assumido). false = o prefab não existe.
        public static bool Install(GameObject menu)
        {
            if (menu == null) return false;
            if (menu.GetComponent<PreGameModal>() != null) return true;
            var prefab = Resources.Load<GameObject>(PreGameModalView.ResourcePath);
            if (prefab == null || prefab.GetComponent<PreGameModalView>() == null) return false;
            var modal = menu.AddComponent<PreGameModal>();
            modal.Build(prefab);
            if (menu.activeInHierarchy) modal.Refresh();
            return true;
        }

        void Build(GameObject prefab)
        {
            var baked = BakedModal.In<PreGameModalView>(this);
            var originals = BakedModal.Old<Button>(this, baked);
            var play = originals.FirstOrDefault(b => b.name == "Play");
            var close = originals.FirstOrDefault(b => b.name == "Close");
            backends = PickBackends();
            // Só o desenho e o toque do pré-nível antigo somem; os botões e animações dele continuam vivos por baixo.
            foreach (var graphic in BakedModal.Old<Graphic>(this, baked)) graphic.enabled = false;

            view = baked != null ? baked : Instantiate(prefab, transform, false).GetComponent<PreGameModalView>();
            view.name = "PreGameModal";
            foreach (var child in view.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = gameObject.layer;

            if (view.play != null)
                view.play.onClick.AddListener(() => { if (play != null) play.onClick.Invoke(); else GetComponent<AnimationEventManager>()?.Play(); });
            UnityEngine.Events.UnityAction closeIt = () => { if (close != null) close.onClick.Invoke(); else gameObject.SetActive(false); };
            if (view.dim != null) view.dim.onClick.AddListener(closeIt);
            if (view.close != null) view.close.onClick.AddListener(closeIt);

            for (var i = 0; i < view.slots.Length; i++)
            {
                var slot = view.slots[i];
                if (slot == null || slot.button == null) continue;
                if (i >= backends.Length) { slot.button.gameObject.SetActive(false); continue; }
                var backend = backends[i];
                PreGameSlots.SetIcon(view, slot, backend.type);
                // Com o modificador ilimitado o toque só liga e desliga (sem estoque, compra nem trava).
                slot.button.onClick.AddListener(() =>
                {
                    if (!PowerUpUnlocks.IsUnlocked(backend.type, PlayerPrefs.GetInt("OpenLevel", 1))) return; // ainda não apresentado
                    if (InfiniteBoosters.RemainingFor(backend.type) <= System.TimeSpan.Zero) { backend.ActivateBoost(); return; }
                    InfiniteBoosters.Toggle(backend.type);
                    if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
                });
            }

            if (view.goalIcon != null) view.goalIcon.gameObject.SetActive(false);
            if (view.goalCount != null) view.goalCount.gameObject.SetActive(false);
            Sync();
        }

        // Os três modificadores do pré-jogo, na ordem do mock: fogo de artifício, dinamite e poção de cor. O motor trata
        // os três (BoostMarmalade, BoostPackage, BoostColorfullBomb), mas o pré-nível da cena pode trazer os ícones com
        // outro tipo: nesse caso um ícone livre assume o tipo que falta, só enquanto o jogo roda (a cena não muda).
        static readonly BoostType[] Wanted = { BoostType.Stripes, BoostType.Packages, BoostType.MulticolorCandy };      // line cleaner, bomba e light ball (o seeker não entra)

        BoostIcon[] PickBackends()
        {
            var all = GetComponentsInChildren<BoostIcon>(true);
            var picked = new BoostIcon[Wanted.Length];
            for (var i = 0; i < Wanted.Length; i++)
                picked[i] = all.Where(b => b.type == Wanted[i]).OrderByDescending(b => b.gameObject.activeSelf).FirstOrDefault();
            for (var i = 0; i < Wanted.Length; i++)
            {
                if (picked[i] != null) continue;
                var spare = all.Where(b => !picked.Contains(b) && !Wanted.Contains(b.type)).OrderByDescending(b => b.gameObject.activeSelf).FirstOrDefault();
                if (spare == null) continue;
                spare.type = Wanted[i];
                picked[i] = spare;
            }
            foreach (var backend in picked)
            {
                if (backend == null) continue;
                if (!backend.gameObject.activeSelf) backend.gameObject.SetActive(true);
                // refaz a leitura do produto e da quantidade com o tipo certo (OnEnable do ícone)
                if (backend.isActiveAndEnabled) { backend.enabled = false; backend.enabled = true; }
            }
            return picked.Where(b => b != null).ToArray();
        }

        void OnEnable() { if (view != null) StartCoroutine(RefreshAfterLoad()); }
        IEnumerator RefreshAfterLoad() { yield return null; Refresh(); }
        void LateUpdate() { if (view != null) Sync(); }

        public void Refresh() { RefreshRewards(); Sync(); }

        void Sync()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var number = PlayerPrefs.GetInt("OpenLevel", 1);
            if (number != difficultyLevel) { difficultyLevel = number; difficulty = HomeScreen.DifficultyOf(number); }
            // Fase difícil (e, por enquanto, a super difícil): janela rosada, faixa roxa e caveiras.
            var hard = difficulty != LevelDifficulty.Normal && view.hardHeader != null && view.panelHard != null;
            view.hard = hard;
            if (view.normalHeader != null) view.normalHeader.SetActive(!hard);
            if (view.hardHeader != null) view.hardHeader.SetActive(hard);
            if (hard && !eyeFlamesAdded)
            {
                // Fogo místico roxo saindo dos olhos, igual às caveiras do botão de Play da home.
                eyeFlamesAdded = true;
                var skulls = view.hardHeader.transform.Find("Skulls");
                if (skulls == null) foreach (var t in view.hardHeader.GetComponentsInChildren<Transform>(true)) if (t.name == "Skulls") { skulls = t; break; }
                if (skulls != null && skulls.GetComponent<RoyalAves.Effects.MysticEyeFlames>() == null)
                    skulls.gameObject.AddComponent<RoyalAves.Effects.MysticEyeFlames>();
            }
            var window = view.panel != null ? view.panel.GetComponent<Image>() : null;
            var art = hard ? view.panelHard : view.panelNormal;
            if (window != null && art != null) window.sprite = art;
            var miolo = hard ? view.mioloHard : view.mioloNormal;
            if (view.miolo != null) { if (miolo != null) view.miolo.sprite = miolo; view.miolo.enabled = miolo != null; } // na arte nova a janela já traz o miolo
            var goalsFrame = hard ? view.goalsHard : view.goalsNormal;
            if (view.goalsFrame != null && goalsFrame != null) view.goalsFrame.sprite = goalsFrame;
            var ring = hard ? view.ringHard : view.ringNormal;
            if (ring != null) foreach (var slot in view.slots) if (slot.button != null && slot.button.image != null) slot.button.image.sprite = ring;
            var playCenter = hard ? view.playCenterHard : view.playCenterNormal;
            if (view.playCenter != null && playCenter != null) view.playCenter.sprite = playCenter;
            if (view.title != null) view.title.text = (pt ? "Nível " : "Level ") + number;
            if (view.titleHard != null) view.titleHard.text = (pt ? "Nível " : "Level ") + number;
            if (view.difficultyLabel != null)
                view.difficultyLabel.text = difficulty == LevelDifficulty.SuperHard ? (pt ? "Super difícil" : "Super Hard") : pt ? "Difícil" : "Hard";
            if (view.goalsLabel != null) view.goalsLabel.text = pt ? "Recompensas" : "Rewards";
            if (view.boostersLabel != null) view.boostersLabel.text = pt ? "Escolha os modificadores" : "Choose your boosters";
            if (view.playLabel != null) view.playLabel.text = pt ? "Jogar" : "Play";

            // cada modificador tem o seu tempo (loja = os três; recompensa diária = só o ganho)
            for (var i = 0; i < backends.Length && i < view.slots.Length; i++)
            {
                var backend = backends[i]; var slot = view.slots[i];
                if (backend == null || slot == null) continue;
                var lockMark = backend.transform.Find("Lock");
                PreGameSlots.Paint(view, slot, backend.type, number, lockMark != null && lockMark.gameObject.activeSelf,
                    backend.check != null && backend.check.activeSelf, pt);
            }
        }

        struct Reward { public Sprite icon; public string text; }

        // O que a fase paga: moedas, estrelas que ainda faltam nela e, no futuro, os itens dos eventos (é só acrescentar
        // na lista, a caixa se ajeita sozinha). As moedas saem da pontuação, então aqui vale o prêmio das três estrelas.
        List<Reward> RewardsOf(int number, bool pt)
        {
            var rewards = new List<Reward>();
            var config = AreaProgressionConfig.Instance;
            var level = LoadingManager.LoadForPlay(number);
            var upTo = pt ? "até " : "up to ";
            if (config != null && level != null)
            {
                // a mesma conta de VictoryRewards, que é quem credita
                var share = number > MetaProgress.LevelsWon ? 1f : config.replayCoinShare;
                var coins = Mathf.RoundToInt(level.star3 * config.coinsPerPoint * share);
                if (coins > 0) rewards.Add(new Reward { icon = view.coinIcon, text = upTo + CoinFormat.Short(coins) });
            }
            var stars = MetaProgress.StarsLeft(number, config);
            if (stars > 0) rewards.Add(new Reward { icon = view.starIcon, text = (stars > 1 ? upTo : "") + stars });
            return rewards;
        }

        void RefreshRewards()
        {
            if (view == null || view.goalsArea == null || view.goalIcon == null || view.goalCount == null) return;
            var rewards = RewardsOf(Mathf.Max(1, PlayerPrefs.GetInt("OpenLevel", 1)), LocalizedImage.Current == GameLanguage.Portuguese);
            var count = rewards.Count;

            if (rewardIcons.Length < count)
            {
                var from = rewardIcons.Length;
                System.Array.Resize(ref rewardIcons, count); System.Array.Resize(ref rewardTexts, count);
                for (var i = from; i < count; i++)
                {
                    rewardIcons[i] = Instantiate(view.goalIcon, view.goalsArea, false); rewardIcons[i].name = "Reward " + (i + 1);
                    rewardTexts[i] = Instantiate(view.goalCount, view.goalsArea, false); rewardTexts[i].name = "Reward text " + (i + 1);
                }
            }

            var step = Mathf.Min(RewardStep, (view.goalsArea.rect.width - 40f) / Mathf.Max(1, count));
            var side = Mathf.Min(view.goalIconSize, step * 0.88f);
            var iconY = view.goalIcon.rectTransform.anchoredPosition.y;
            var textY = view.goalCount.rectTransform.anchoredPosition.y;
            for (var i = 0; i < rewardIcons.Length; i++)
            {
                var shown = i < count;
                rewardIcons[i].gameObject.SetActive(shown); rewardTexts[i].gameObject.SetActive(shown);
                if (!shown) continue;
                var x = (i - (count - 1) * 0.5f) * step;
                rewardIcons[i].sprite = rewards[i].icon;
                rewardIcons[i].enabled = rewards[i].icon != null;
                rewardIcons[i].rectTransform.sizeDelta = new Vector2(side, side);
                rewardIcons[i].rectTransform.anchoredPosition = new Vector2(x, iconY);
                rewardTexts[i].text = rewards[i].text;
                rewardTexts[i].rectTransform.anchoredPosition = new Vector2(x, textY);
            }
        }
    }
}
