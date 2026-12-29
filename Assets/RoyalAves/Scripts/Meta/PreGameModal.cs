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
        public static float LineIconSize = 175f, RocketIconSize = 165f, BombIconSize = 190f, PotionIconSize = 155f;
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
                var lockMark = backend.transform.Find("Lock");
                PreGameSlots.Paint(view, slot, backend.type, number, lockMark != null && lockMark.gameObject.activeSelf,
                    backend.check != null && backend.check.activeSelf, pt);
            }
        }

        // Objetivos de bloqueador (caixote, grama...) só ganham a quantidade quando o tabuleiro é montado: antes disso
        // ela vem zerada, então aqui se contam as casas da fase que têm aquele bloco.
        static int GoalAmount(LevelData level, SweetSugar.Scripts.TargetScripts.TargetSystem.TargetCounter target)
        {
            if (level != null && target.targetLevel != null && target.GetTargetName() == "SugarSquare" &&
                RoyalAves.Gameplay.BlockerGoals.HasBushGrass(level))
                return RoyalAves.Gameplay.BlockerGoals.GrassLeft(level);   // inclui a grama que os arbustos vão plantar
            if (target.count > 0 || level == null || level.fields == null || target.targetLevel == null) return target.count;
            var name = target.GetTargetName();
            var fromBoard = RoyalAves.Gameplay.BlockerGoals.Count(level, name);
            if (fromBoard > 0) return fromBoard;
            // folhagem e slime contam as casas cobertas (o tipo deles não tem nome na lista de blocos)
            if (name == "Foliage") return RoyalAves.Gameplay.FoliageLayer.CountCells(level);
            if (name == "Moss") return RoyalAves.Gameplay.MossLayer.CountCells(level);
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
