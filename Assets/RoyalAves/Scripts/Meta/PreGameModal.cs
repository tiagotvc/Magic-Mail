// Liga a modal pré-jogo nova (prefab Resources/UI/PreGameModal) ao pré-nível do motor. O MenuPlay e os BoostIcon do
// SweetSugar continuam mandando na regra (escolher, comprar, travar, começar a fase): aqui só se esconde o desenho
// antigo e se mostra o novo, repassando os toques.
using System.Collections;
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
        public static float RocketIconSize = 165f, BombIconSize = 190f, PotionIconSize = 155f;
        /// Sombra dos ícones dos modificadores: deslocamento (pixels da arte da janela) e cor.
        public static Vector2 IconShadowOffset = new Vector2(5f, -9f);
        public static Color IconShadowColor = new Color(0.30f, 0.12f, 0f, 0.45f);
        /// Objetivos: tamanho do ícone e distância máxima entre eles.
        public static float GoalIconSize = 150f, GoalStep = 190f;

        PreGameModalView view;
        int difficultyLevel = -1;
        LevelDifficulty difficulty = LevelDifficulty.Normal;
        bool eyeFlamesAdded;
        BoostIcon[] backends = new BoostIcon[0];
        Image[] goalIcons = new Image[0];
        TMP_Text[] goalCounts = new TMP_Text[0];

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
                if (slot.icon != null)
                {
                    slot.icon.sprite = IconFor(backend.type);
                    slot.icon.enabled = slot.icon.sprite != null;
                    var size = backend.type == BoostType.Marmalade ? RocketIconSize : backend.type == BoostType.Packages ? BombIconSize : PotionIconSize;
                    slot.icon.rectTransform.sizeDelta = new Vector2(size, size);
                    var shadow = slot.icon.GetComponent<Shadow>();
                    if (shadow == null) shadow = slot.icon.gameObject.AddComponent<Shadow>();
                    shadow.effectDistance = IconShadowOffset; shadow.effectColor = IconShadowColor; shadow.useGraphicAlpha = true;
                }
                // Com o modificador ilimitado o toque só liga e desliga (sem estoque, compra nem trava).
                slot.button.onClick.AddListener(() =>
                {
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
        static readonly BoostType[] Wanted = { BoostType.Marmalade, BoostType.Packages, BoostType.MulticolorCandy };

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

        Sprite IconFor(BoostType type)
        {
            if (type == BoostType.Packages) return view.bombIcon;
            if (type == BoostType.Marmalade) return FireworkRocket.HasArt ? FireworkRocket.RestSprite : null;
            if (type == BoostType.MulticolorCandy) return CosmicOrb.Active ? CosmicOrb.Icon : ColorPotion.HasArt ? ColorPotion.RestSprite : null;
            return null;
        }

        void OnEnable() { if (view != null) StartCoroutine(RefreshAfterLoad()); }
        IEnumerator RefreshAfterLoad() { yield return null; Refresh(); }
        void LateUpdate() { if (view != null) Sync(); }

        public void Refresh() { RefreshGoals(); Sync(); }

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
            if (view.miolo != null && miolo != null) view.miolo.sprite = miolo;
            var goalsFrame = hard ? view.goalsHard : view.goalsNormal;
            if (view.goalsFrame != null && goalsFrame != null) view.goalsFrame.sprite = goalsFrame;
            if (view.title != null) view.title.text = "Level " + number;
            if (view.titleHard != null) view.titleHard.text = "Level " + number;
            if (view.difficultyLabel != null)
                view.difficultyLabel.text = difficulty == LevelDifficulty.SuperHard ? (pt ? "Super difícil" : "Super Hard") : pt ? "Difícil" : "Hard";
            if (view.goalsLabel != null) view.goalsLabel.text = pt ? "Objetivos" : "Goals";
            if (view.boostersLabel != null) view.boostersLabel.text = pt ? "Escolha os modificadores" : "Choose your boosters";
            if (view.playLabel != null) view.playLabel.text = pt ? "Jogar" : "Play";

            // cada modificador tem o seu tempo (loja = os três; recompensa diária = só o ganho)
            for (var i = 0; i < backends.Length && i < view.slots.Length; i++)
            {
                var backend = backends[i]; var slot = view.slots[i];
                if (backend == null || slot == null) continue;
                var left = InfiniteBoosters.RemainingFor(backend.type);
                var infinite = left > System.TimeSpan.Zero;
                var lockMark = backend.transform.Find("Lock");
                // o ilimitado entra na fase mesmo que o modificador ainda esteja travado, então aparece liberado
                var locked = !infinite && lockMark != null && lockMark.gameObject.activeSelf;
                var selected = infinite ? InfiniteBoosters.IsChosen(backend.type) : !locked && backend.check != null && backend.check.activeSelf;
                var amount = PlayerPrefs.GetInt(backend.type.ToString());

                if (slot.center != null) slot.center.sprite = selected ? view.centerSelected : view.centerIdle;
                if (slot.icon != null) slot.icon.color = locked ? new Color(0.45f, 0.45f, 0.45f, 0.75f) : Color.white;
                if (slot.check != null) slot.check.SetActive(!infinite && selected); // no ilimitado só o miolo verde: o ✓ cairia sobre a faixa
                if (slot.count != null) slot.count.SetActive(!infinite && !locked && !selected && amount > 0);
                if (slot.plus != null) slot.plus.SetActive(!infinite && !locked && !selected && amount <= 0);
                if (slot.countText != null) slot.countText.text = amount.ToString();
                if (slot.infinite != null) slot.infinite.SetActive(infinite);
                if (infinite && slot.timerText != null) slot.timerText.text = "<size=150%><color=#6BEA1E><b>∞</b></color></size>\n" + Clock(left);
            }
        }

        static string Clock(System.TimeSpan left) => left.TotalHours >= 1
            ? $"{(int)left.TotalHours}:{left.Minutes:00}:{left.Seconds:00}"
            : $"{left.Minutes:00}:{left.Seconds:00}";

        // Objetivos de bloqueador (caixote, grama...) só ganham a quantidade quando o tabuleiro é montado: antes disso
        // ela vem zerada, então aqui se contam as casas da fase que têm aquele bloco.
        static int GoalAmount(LevelData level, SweetSugar.Scripts.TargetScripts.TargetSystem.TargetCounter target)
        {
            if (target.count > 0 || level == null || level.fields == null || target.targetLevel == null) return target.count;
            var name = target.GetTargetName();
            var fromBoard = RoyalAves.Gameplay.BlockerGoals.Count(level, name);
            if (fromBoard > 0) return fromBoard;
            if (!System.Enum.TryParse(name, out SweetSugar.Scripts.Blocks.SquareTypes block)) return target.count;
            var cells = 0;
            foreach (var field in level.fields)
            {
                if (field == null || field.levelSquares == null) continue;
                foreach (var cell in field.levelSquares)
                    if (cell != null && cell.blocks != null && cell.blocks.Any(layer => layer.squareType == block)) cells++;
            }
            return cells;
        }

        void RefreshGoals()
        {
            if (view == null || view.goalsArea == null || view.goalIcon == null || view.goalCount == null) return;
            var level = LoadingManager.LoadForPlay(Mathf.Max(1, PlayerPrefs.GetInt("OpenLevel", 1)));
            var targets = level != null ? level.GetTargetContainersForUI() : null;
            var count = targets != null ? targets.Length : 0;

            if (goalIcons.Length < count)
            {
                var from = goalIcons.Length;
                System.Array.Resize(ref goalIcons, count); System.Array.Resize(ref goalCounts, count);
                for (var i = from; i < count; i++)
                {
                    goalIcons[i] = Instantiate(view.goalIcon, view.goalsArea, false); goalIcons[i].name = "Goal " + (i + 1);
                    goalCounts[i] = Instantiate(view.goalCount, view.goalsArea, false); goalCounts[i].name = "Goal count " + (i + 1);
                }
            }

            var step = Mathf.Min(GoalStep, (view.goalsArea.rect.width - 40f) / Mathf.Max(1, count));
            var side = Mathf.Min(GoalIconSize, step * 0.88f);
            var iconY = view.goalIcon.rectTransform.anchoredPosition.y;
            var countY = view.goalCount.rectTransform.anchoredPosition.y;
            for (var i = 0; i < goalIcons.Length; i++)
            {
                var shown = i < count;
                goalIcons[i].gameObject.SetActive(shown); goalCounts[i].gameObject.SetActive(shown);
                if (!shown) continue;
                var x = (i - (count - 1) * 0.5f) * step;
                goalIcons[i].sprite = targets[i].extraObject as Sprite;
                goalIcons[i].enabled = goalIcons[i].sprite != null;
                goalIcons[i].rectTransform.sizeDelta = new Vector2(side, side);
                goalIcons[i].rectTransform.anchoredPosition = new Vector2(x, iconY);
                goalCounts[i].text = GoalAmount(level, targets[i]).ToString();
                goalCounts[i].rectTransform.anchoredPosition = new Vector2(x, countY);
            }
        }
    }
}
