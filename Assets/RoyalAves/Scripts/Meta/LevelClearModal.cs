// Liga a modal nova de fim de fase (prefabs Resources/UI/LevelClearModal e LevelFailedModal) às janelas do motor
// (MenuComplete e MenuFailed). O motor continua mandando na regra (estrelas, pontuação, crédito das moedas, próxima
// fase, tentar de novo): aqui só se esconde o desenho antigo e se mostra o novo, repassando os toques.
// Na vitória também entram a fanfarra e os sons das estrelas novos, os fogos e o "x2" (anúncio que dobra as moedas).
using System.Linq;
using RoyalAves.Audio;
using SweetSugar.Scripts;
using SweetSugar.Scripts.AdsEvents;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    // Roda depois do LateUpdate da LevelClearModalView (que reajusta a escala da janela à tela a cada quadro),
    // para a escala da entrada ser aplicada por cima do ajuste.
    [DefaultExecutionOrder(100)]
    public sealed class LevelClearModal : MonoBehaviour
    {
        /// Duração do pulo de cada estrela dourada, em segundos.
        public static float StarPopSeconds = 0.38f;

        // ---- entrada da modal (tempo real, em s)
        /// Fundo escurecendo; depois a janela entra (escala EnterFromScale -> 1 com leve passada, e alpha 0 -> 1).
        public static float DimSeconds = 0.35f, EnterSeconds = 0.4f, EnterFromScale = 0.85f;
        /// Estrelas: a primeira sai StarFirstDelay depois da janela assentar, as outras a cada StarGap.
        public static float StarFirstDelay = 0.08f, StarGap = 0.32f;
        /// Pontuação contando (ease-out): de ScoreMinSeconds (pontuação baixa) a ScoreMaxSeconds (pontuação alta).
        public static float ScoreMinSeconds = 0.8f, ScoreMaxSeconds = 1.2f;

        Image dim;
        float dimAlpha = -1f;
        CanvasGroup panelGroup;
        bool fireworksStarted;
        readonly bool[] starSounded = new bool[3];
        static float Entered => DimSeconds + EnterSeconds;

        LevelClearModalView view;
        bool failed;
        Graphic[] old = new Graphic[0];
        Renderer[] oldRenderers = new Renderer[0];
        Button oldPrimary, oldSecondary;
        float clock;
        readonly float[] starAt = { -1f, -1f, -1f };
        int coins, stars;
        bool doubled, adPending;
        int savedRewardedGems;
        float coinPopAt = -1f;
        Vector2 continueRest;

        // Vigia: assim que as janelas do motor existem na cena, as novas assumem o desenho delas.
        sealed class Watcher : MonoBehaviour
        {
            GameObject seenClear, seenFailed;
            void Update()
            {
                var menus = MenuReference.THIS;
                if (menus == null) return;
                if (menus.MenuComplete != null && menus.MenuComplete != seenClear && Install(menus.MenuComplete, false)) seenClear = menus.MenuComplete;
                if (menus.MenuFailed != null && menus.MenuFailed != seenFailed && (MissionFailedModal.Install(menus.MenuFailed) || Install(menus.MenuFailed, true))) seenFailed = menus.MenuFailed;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            var go = new GameObject("Modal de fim de fase (vigia)") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        /// true = a modal nova assumiu esta janela (ou já tinha assumido). false = o prefab não existe.
        public static bool Install(GameObject menu, bool failed)
        {
            if (menu == null) return false;
            if (menu.GetComponent<LevelClearModal>() != null) return true;
            var prefab = Resources.Load<GameObject>(failed ? LevelClearModalView.FailedResourcePath : LevelClearModalView.ResourcePath);
            if (prefab == null || prefab.GetComponent<LevelClearModalView>() == null) return false;
            var modal = menu.AddComponent<LevelClearModal>();
            modal.failed = failed;
            modal.Build(prefab);
            if (menu.activeInHierarchy) modal.Begin();
            return true;
        }

        void Build(GameObject prefab)
        {
            var baked = BakedModal.In<LevelClearModalView>(this);
            var buttons = BakedModal.Old<Button>(this, baked);
            oldPrimary = buttons.FirstOrDefault(b => b.name == (failed ? "Again" : "Next"));
            oldSecondary = failed ? buttons.FirstOrDefault(b => b.name == "Map") : null;
            // Estrelas e pontuação da janela antiga não são mais espelhadas: a modal nova faz a sequência dela (Sync).
            // O desenho antigo some; os botões, as animações e os componentes dele continuam vivos por baixo.
            old = BakedModal.Old<Graphic>(this, baked);
            oldRenderers = BakedModal.Old<Renderer>(this, baked);
            HideOld();

            view = baked != null ? baked : Instantiate(prefab, transform, false).GetComponent<LevelClearModalView>();
            view.name = failed ? "LevelFailedModal" : "LevelClearModal";
            foreach (var child in view.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = gameObject.layer;
            if (view.continueButton != null)
            {
                view.continueButton.onClick.AddListener(() =>
                {
                    // vitória: direto para a tela inicial, com o véu, sem a tela de "Loading" do pacote
                    if (!failed && HomeTransition.AfterWin()) return;
                    if (oldPrimary != null) oldPrimary.onClick.Invoke();
                });
                continueRest = ((RectTransform)view.continueButton.transform).anchoredPosition;
            }
            if (view.doubleButton != null)
                view.doubleButton.onClick.AddListener(() => { if (failed) { if (oldSecondary != null) oldSecondary.onClick.Invoke(); } else WatchToDouble(); });
            var dimNode = view.transform.Find("Dim");
            dim = dimNode != null ? dimNode.GetComponent<Image>() : null;
            if (dim != null) dimAlpha = dim.color.a;
            if (view.panel != null)
            {
                panelGroup = view.panel.GetComponent<CanvasGroup>();
                if (panelGroup == null) panelGroup = view.panel.gameObject.AddComponent<CanvasGroup>();
            }
            Sync();
        }

        void OnEnable() { if (view != null) Begin(); }

        void Begin()
        {
            clock = 0f; doubled = false; adPending = false; coinPopAt = -1f; landed = 0;
            foreach (var f in flyers) if (f != null) f.gameObject.SetActive(false);
            var game = LevelManager.THIS;
            stars = game != null ? Mathf.Clamp(game.stars, 1, 3) : 3;
            // estrelas em sequência, depois que a janela terminou de entrar
            for (var i = 0; i < starAt.Length; i++)
            {
                starAt[i] = !failed && i < stars ? Entered + StarFirstDelay + i * StarGap : -1f;
                starSounded[i] = false;
            }
            coins = failed ? 0 : Coins(game);
            fireworksStarted = false;
            Enter();
            if (failed) return;
            CoinBankMini.Play(view.panel, view.coinsItem);   // as moedas da fase entram no Coin Bank (baú pequeno no canto da janela)
            BeginWeek(game);
            UseVictorySounds();
            if (view.fireworks != null) view.fireworks.Play();   // recomeça de novo quando a janela começa a entrar
        }

        static float EaseOutCubic(float k) { k = 1f - Mathf.Clamp01(k); return 1f - k * k * k; }

        static float EaseOutBack(float k)
        {
            k = Mathf.Clamp01(k);
            const float c1 = 1.25f, c3 = c1 + 1f;   // passada pequena (~4%)
            var m = k - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }

        // Fundo escurece, depois a janela cresce de EnterFromScale e aparece; os botões só respondem quando ela assentou.
        void Enter()
        {
            if (dim != null && dimAlpha >= 0f)
            {
                var c = dim.color;
                c.a = dimAlpha * EaseOutCubic(clock / DimSeconds);
                dim.color = c;
            }
            var u = Mathf.Clamp01((clock - DimSeconds) / Mathf.Max(0.01f, EnterSeconds));
            if (panelGroup != null)
            {
                panelGroup.alpha = EaseOutCubic(u * 1.4f);
                panelGroup.interactable = u >= 1f;
                panelGroup.blocksRaycasts = true;
            }
            if (view.panel != null && u < 1f)
            {
                view.Fit();   // o ajuste à tela é a base; a entrada só multiplica
                view.panel.localScale *= Mathf.LerpUnclamped(EnterFromScale, 1f, EaseOutBack(u));
            }
            if (!failed && !fireworksStarted && u > 0f)
            {
                fireworksStarted = true;
                if (view.fireworks != null) view.fireworks.Play();
            }
        }

        void OnDisable()
        {
            // anúncio aberto e não concluído: a recompensa pendente não pode sobrar para outra tela
            if (adPending && InitScript.Instance != null)
            {
                if (InitScript.Instance.currentReward == RewardsType.GetGems) InitScript.Instance.currentReward = RewardsType.NONE;
                InitScript.Instance.rewardedGems = savedRewardedGems;
            }
            adPending = false;
        }

        // O motor toca "complete[1]" ao abrir a vitória e "star[n]" a cada estrela: os dois passam a ser os sons novos
        // (só enquanto o jogo roda; os arquivos e a cena não mudam).
        static void UseVictorySounds()
        {
            var sounds = SoundBase.Instance;
            if (sounds == null) return;
            var fanfare = GameSounds.Victory;
            if (fanfare != null && sounds.complete != null && sounds.complete.Length > 1) sounds.complete[1] = fanfare;
            if (sounds.star == null) return;
            for (var i = 0; i < sounds.star.Length && i < 3; i++)
            {
                var clip = GameSounds.VictoryStar(i);
                if (clip != null) sounds.star[i] = clip;
            }
        }

        // A mesma conta de VictoryRewards (que é quem credita as moedas da fase).
        static int Coins(LevelManager game)
        {
            var config = AreaProgressionConfig.Instance;
            if (game == null || config == null) return 0;
            var firstWin = game.currentLevel > MetaProgress.LevelsWon;
            return Mathf.RoundToInt(LevelManager.Score * config.coinsPerPoint * (firstWin ? 1f : config.replayCoinShare));
        }

        void HideOld()
        {
            foreach (var graphic in old) if (graphic != null && graphic.enabled) graphic.enabled = false;
            foreach (var renderer in oldRenderers) if (renderer != null && renderer.enabled) renderer.enabled = false;
        }

        void LateUpdate()
        {
            if (view == null) return;
            // passo limitado: um engasgo ao abrir (troca de estado, GC) não pode pular a entrada inteira
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            HideOld();
            if (adPending && InitScript.Instance != null && InitScript.Instance.currentReward == RewardsType.NONE) Doubled();
            Enter();
            Sync();
        }

        void Sync()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var game = LevelManager.THIS;
            var level = game != null ? game.currentLevel : PlayerPrefs.GetInt("OpenLevel", 1);
            if (view.scoreLabel != null) view.scoreLabel.text = pt ? "Pontuação" : "Score";
            if (failed)
            {
                if (view.title != null) view.title.text = pt ? "Fase " + level + " falhou" : "Level " + level + " failed";
                if (view.score != null) view.score.text = LevelManager.Score.ToString();
                if (view.rewardsLabel != null) view.rewardsLabel.text = pt ? "Não foi dessa vez" : "Not this time";
                var timed = game != null && game.levelData != null && game.levelData.limitType == LIMIT.TIME;
                if (view.message != null)
                    view.message.text = timed ? (pt ? "Acabou o tempo!\nTente de novo." : "Time is up!\nTry again.") : pt ? "Acabaram os movimentos!\nTente de novo." : "Out of moves!\nTry again.";
                if (view.doubleLabel != null) view.doubleLabel.text = pt ? "Início" : "Home";
                if (view.continueLabel != null) view.continueLabel.text = pt ? "De novo" : "Retry";
                return;
            }

            if (view.title != null) view.title.text = pt ? "Nível concluído!" : "Level complete!";
            if (view.rewardsLabel != null) view.rewardsLabel.text = pt ? "Recompensas" : "Rewards";
            if (view.continueLabel != null) view.continueLabel.text = pt ? "Continuar" : "Continue";
            if (view.doubleLabel != null) view.doubleLabel.text = "x2";
            // a pontuação sobe contando (ease-out) depois que a janela entrou; quanto maior, um pouco mais demorado
            if (view.score != null)
            {
                var total = Mathf.Max(0, LevelManager.Score);
                var seconds = Mathf.Lerp(ScoreMinSeconds, ScoreMaxSeconds, Mathf.InverseLerp(1000f, 30000f, total));
                var k = (clock - Entered) / Mathf.Max(0.01f, seconds);
                view.score.text = Mathf.RoundToInt(total * EaseOutCubic(k)).ToString();
            }

            // estrelas: uma depois da outra, cada uma com pulo (0 -> 1,15 -> 1) e o som dela no mesmo instante
            for (var i = 0; i < view.goldStars.Length && i < 3; i++)
            {
                var gold = view.goldStars[i];
                if (gold == null) continue;
                var lit = starAt[i] >= 0f && clock >= starAt[i];
                if (lit && !starSounded[i])
                {
                    starSounded[i] = true;
                    var sounds = SoundBase.Instance;
                    if (sounds != null && sounds.star != null && i < sounds.star.Length) sounds.PlayOneShot(sounds.star[i]);
                }
                if (gold.gameObject.activeSelf != lit) gold.gameObject.SetActive(lit);
                if (!lit) continue;
                var p = (clock - starAt[i]) / StarPopSeconds;
                gold.localScale = Vector3.one * StarPop(p);
                var graphic = gold.GetComponent<Graphic>();
                if (graphic != null) graphic.canvasRenderer.SetAlpha(Mathf.Clamp01(p / 0.35f));
            }

            if (view.starsAmount != null) view.starsAmount.text = "x" + stars;
            // moedas: sempre o valor normal da fase; depois do anúncio do x2, o bônus aparece ao lado em roxo
            if (view.coinsAmount != null) view.coinsAmount.text = CoinFormat.Short(coins);
            SyncBonus();
            SyncWeek(pt);
            if (view.coinsItem != null)
            {
                view.coinsItem.gameObject.SetActive(coins > 0);
                view.coinsItem.localScale = Vector3.one * (coinPopAt < 0f ? 1f : Pop((clock - coinPopAt) / StarPopSeconds));
            }

            // "x2": só quando há moedas para dobrar e um anúncio pronto (no editor o anúncio é simulado)
            var offer = coins > 0 && !doubled && AdAvailable();
            if (view.doubleButton != null && view.doubleButton.gameObject.activeSelf != offer) view.doubleButton.gameObject.SetActive(offer);
            if (view.continueButton != null)
            {
                var rt = (RectTransform)view.continueButton.transform;
                rt.anchoredPosition = offer ? continueRest : new Vector2(LevelClearModalView.PanelWidth * 0.5f, continueRest.y);
            }
        }


        // ---- caixa da semana: cada vitória enche um pedaço da barra; cheia, o baú abre e a próxima caixa começa
        /// Quando a barra começa a andar (s depois de a janela assentar) e quanto leva.
        public static float WeekDelay = 0.9f, WeekSeconds = 0.6f;
        WeeklyWinsState.Win week;
        WeeklyWinsState.Progress weekShown;
        float weekFrom, weekTo, weekStart, weekPopAt;
        bool weekMoved;
        DailyRewardScreen chestArt;

        void BeginWeek(LevelManager game)
        {
            if (view.weekFill == null) return;
            // só numa vitória de verdade; numa prévia da janela a barra aparece parada
            var now = WeeklyWinsState.Current;
            week = game != null && game.gameStatus == GameState.Win ? WeeklyWinsState.AddWin() : new WeeklyWinsState.Win { before = now, after = now, next = now };
            weekShown = week.after;
            weekFrom = week.before.wins; weekTo = week.after.wins;
            weekStart = Entered + WeekDelay; weekPopAt = -1f; weekMoved = false;
            SetWeekChest();
        }

        void SetWeekChest()
        {
            if (view.weekChest == null) return;
            if (chestArt == null)
            {
                var prefab = Resources.Load<GameObject>(DailyRewardScreen.ResourcePath);
                chestArt = prefab != null ? prefab.GetComponent<DailyRewardScreen>() : null;
            }
            if (chestArt != null) view.weekChest.sprite = chestArt.ChestSprite(weekShown.rarity, weekShown.allDone);
            view.weekChest.rectTransform.localRotation = Quaternion.identity;
        }

        void SyncWeek(bool pt)
        {
            if (view.weekFill == null) return;
            var k = Mathf.Clamp01((clock - weekStart) / Mathf.Max(0.01f, WeekSeconds));
            SetWeekFill(view, Mathf.Lerp(weekFrom, weekTo, EaseOutCubic(k)) / Mathf.Max(1, weekShown.goal));
            if (view.weekCount != null) view.weekCount.text = (k >= 0.5f ? (int)weekTo : (int)weekFrom) + "/" + weekShown.goal;
            if (view.weekLabel != null) view.weekLabel.text = WeekText(weekShown, pt);
            if (k >= 1f && !weekMoved)
            {
                weekMoved = true;
                if (weekTo > weekFrom) weekPopAt = clock;
                if (week.grants != null) StartCoroutine(OpenWeekChest());
            }
            if (view.weekChest != null)
                view.weekChest.rectTransform.localScale = Vector3.one * (weekPopAt < 0f ? 1f : 1f + 0.22f * Mathf.Sin(Mathf.Clamp01((clock - weekPopAt) / 0.35f) * Mathf.PI));
        }

        public static string WeekText(WeeklyWinsState.Progress p, bool pt) =>
            p.allDone ? (pt ? "Você ganhou todas as caixas da semana!" : "You won every box this week!")
                : pt ? $"Vença {p.goal} níveis na semana e ganhe uma caixa." : $"Win {p.goal} levels this week to earn a box.";

        /// Barra de pontas redondas em qualquer valor: nunca mais estreita que alta (um círculo); zerada, some.
        public static void SetWeekFill(LevelClearModalView view, float share)
        {
            var size = view.weekFill.sizeDelta;
            size.x = Mathf.Max(size.y, view.weekFillWidth * Mathf.Clamp01(share));
            view.weekFill.sizeDelta = size;
            var on = share > 0f;
            if (view.weekFill.gameObject.activeSelf != on) view.weekFill.gameObject.SetActive(on);
        }

        System.Collections.IEnumerator OpenWeekChest()
        {
            var chest = view.weekChest != null ? view.weekChest.rectTransform : null;
            for (var e = 0f; e < 0.55f; e += Time.unscaledDeltaTime)
            {
                if (chest != null) chest.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(e * 60f) * 9f);
                yield return null;
            }
            if (chest != null) chest.localRotation = Quaternion.identity;
            // o prêmio já foi creditado: aqui só aparece
            var over = MenuReference.THIS != null ? MenuReference.THIS.transform : transform.parent;
            yield return ChestRewardPopup.PlayOver(over, week.after.rarity, week.grants);
            // começa a próxima caixa
            weekShown = week.next;
            weekFrom = weekTo = week.next.wins;
            weekPopAt = clock;
            SetWeekChest();
        }

        /// Cor do bônus do anúncio (roxo dos modificadores).
        public static Color BonusColor = new Color(0.72f, 0.30f, 1f);
        TMP_Text bonus;

        // "+N" roxo do lado do total, só depois que o anúncio do x2 foi assistido (com o mesmo pulo das moedas)
        void SyncBonus()
        {
            var show = doubled && !failed && coins > 0 && view.coinsAmount != null;
            if (!show) { if (bonus != null) bonus.gameObject.SetActive(false); return; }
            if (bonus == null)
            {
                var copy = Instantiate(view.coinsAmount.gameObject, view.coinsAmount.transform.parent, false);
                copy.name = "Bônus do anúncio";
                bonus = copy.GetComponent<TMP_Text>();
                var rt = bonus.rectTransform;
                rt.pivot = new Vector2(0f, rt.pivot.y);
                bonus.alignment = TextAlignmentOptions.MidlineLeft;
                bonus.enableAutoSizing = false;
                bonus.fontSize = view.coinsAmount.fontSize;
            }
            bonus.gameObject.SetActive(true);
            bonus.text = "+" + CoinFormat.Short(coins);
            bonus.color = BonusColor;
            FlyBonus();      // conta o total antes de medir onde o "+N" fica
            // logo depois do fim do número normal
            view.coinsAmount.ForceMeshUpdate();
            var amount = view.coinsAmount.rectTransform;
            var end = amount.localPosition.x + view.coinsAmount.textBounds.max.x;
            var rtb = bonus.rectTransform;
            rtb.localPosition = new Vector3(end + view.coinsAmount.fontSize * 0.35f, amount.localPosition.y, amount.localPosition.z);
            rtb.localScale = Vector3.one * (coinPopAt < 0f ? 1f : Pop((clock - coinPopAt) / StarPopSeconds));
        }

        // ---- moedas do bônus voando até o total (depois do anúncio)
        /// Quantas moedinhas voam, quando a primeira sai (s depois do anúncio), o intervalo entre elas e quanto cada voo dura.
        public static int BonusFlyers = 8;
        public static float FlyStart = 0.45f, FlyGap = 0.08f, FlyTime = 0.55f, FlySize = 0.55f;
        readonly System.Collections.Generic.List<Image> flyers = new System.Collections.Generic.List<Image>();
        Image coinIcon;
        Vector3 coinIconScale = Vector3.one;
        int landed;

        void FlyBonus()
        {
            if (bonus == null || coinPopAt < 0f) return;
            if (coinIcon == null && view.coinsItem != null)
            {
                coinIcon = view.coinsItem.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.sprite != null && i.gameObject != view.coinsAmount.gameObject);
                if (coinIcon != null) coinIconScale = coinIcon.rectTransform.localScale;
            }
            if (coinIcon == null) return;
            var t = clock - coinPopAt;
            var count = Mathf.Max(1, BonusFlyers);
            while (flyers.Count < count)
            {
                var go = new GameObject("Moeda do bônus", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(view.transform, false);      // por cima de tudo da janela
                var img = go.GetComponent<Image>();
                img.sprite = coinIcon.sprite; img.preserveAspect = true; img.raycastTarget = false;
                img.rectTransform.sizeDelta = coinIcon.rectTransform.rect.size * FlySize;
                flyers.Add(img);
            }
            var from = bonus.transform.TransformPoint(bonus.textBounds.center);
            var to = coinIcon.transform.position;
            var arrived = 0; var lastArrival = -10f;
            for (var i = 0; i < flyers.Count; i++)
            {
                var start = FlyStart + i * FlyGap;
                var u = (t - start) / FlyTime;
                var img = flyers[i];
                if (u >= 1f) { arrived++; lastArrival = Mathf.Max(lastArrival, start + FlyTime); }
                var flying = u > 0f && u < 1f;
                if (img.gameObject.activeSelf != flying) img.gameObject.SetActive(flying);
                if (!flying) continue;
                // sobe em arco a partir do "+N" e mergulha na moeda do total
                var e = u * u * (3f - 2f * u);
                var span = (to - from).magnitude;
                var side = ((i % 2 == 0) ? 1f : -1f) * (0.15f + 0.1f * (i % 3)) * span;
                var lift = view.transform.up * span * (0.9f + 0.15f * (i % 4)) + view.transform.right * side;
                var mid = (from + to) * 0.5f + lift;
                var p = Vector3.Lerp(Vector3.Lerp(from, mid, e), Vector3.Lerp(mid, to, e), e);
                img.transform.position = p;
                img.transform.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.8f, e) * Mathf.Clamp01(u * 6f);
                img.transform.localRotation = Quaternion.Euler(0f, 0f, (1f - e) * 40f * ((i % 2 == 0) ? 1f : -1f));
            }
            // o total conta até o valor dobrado conforme as moedas chegam; a moeda do total pula a cada chegada
            var shown = coins + Mathf.RoundToInt(coins * (arrived / (float)flyers.Count));
            if (view.coinsAmount != null) view.coinsAmount.text = CoinFormat.Short(shown);
            var bump = lastArrival > 0f ? Mathf.Exp(-(t - lastArrival) * 12f) : 0f;
            coinIcon.rectTransform.localScale = coinIconScale * (1f + 0.22f * bump);
            if (arrived > landed)
            {
                landed = arrived;
                if (arrived == flyers.Count)
                {
                    var sound = GameSounds.Coins;
                    if (sound != null && SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(sound);
                }
            }
        }
        // estrela: 0 -> 1,15 com ease-out-back nos primeiros 60%, depois assenta em 1
        static float StarPop(float k)
        {
            k = Mathf.Clamp01(k);
            const float peak = 1.15f, split = 0.6f;
            if (k < split) return peak * EaseOutCubic(k / split);
            var u = (k - split) / (1f - split);
            return Mathf.Lerp(peak, 1f, u * u * (3f - 2f * u));
        }

        // cresce passando um pouco do tamanho e assenta
        static float Pop(float k)
        {
            k = Mathf.Clamp01(k);
            return k <= 0f ? 0f : 1f + 0.28f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f) - (1f - k) * (1f - k);
        }

        static bool AdReady() => AdsManager.THIS != null && AdsManager.THIS.GetRewardedUnityAdsReady();

        static bool AdAvailable()
        {
#if UNITY_EDITOR
            return true;       // sem SDK de anúncios no projeto: no editor o vídeo é simulado, para dar para testar
#else
            return AdReady();
#endif
        }

        // Assiste o anúncio e ganha as moedas da fase de novo. Usa a recompensa "GetGems" do motor, com o valor da fase.
        void WatchToDouble()
        {
            var init = InitScript.Instance;
            if (init == null || doubled || coins <= 0) return;
            var ready = AdReady();
#if UNITY_EDITOR
            var simulate = !ready;
#else
            const bool simulate = false;
#endif
            if (!ready && !simulate) return;
            if (!adPending) savedRewardedGems = init.rewardedGems;
            adPending = true;
            init.rewardedGems = coins;
            init.currentReward = RewardsType.GetGems;
            if (simulate) init.ShowReward();
            else AdsManager.THIS.ShowRewardedAds();
        }

        void Doubled()
        {
            adPending = false;
            doubled = true;
            coinPopAt = clock;
            if (InitScript.Instance != null) InitScript.Instance.rewardedGems = savedRewardedGems;
            // o motor abre a janela "você ganhou moedas": aqui o próprio número dobrando já mostra o prêmio
            var reward = MenuReference.THIS != null ? MenuReference.THIS.Reward : null;
            if (reward != null && reward.activeSelf) reward.SetActive(false);
            var sound = GameSounds.Coins;
            if (sound != null && SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(sound);
        }
    }
}
