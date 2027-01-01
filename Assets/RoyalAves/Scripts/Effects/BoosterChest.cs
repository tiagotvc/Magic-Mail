// Baú dos modificadores (pré-fase): em vez de os power-ups escolhidos na modal já nascerem no tabuleiro, um baú roxo
// entra correndo pela esquerda com rastro de vento, freia esticando e amassando (cartoon), a tampa sobe como a cloche de
// um garçom, e os power-ups pulam de dentro dele para casas aleatórias, onde nascem do jeito normal (ChangeType do
// motor, com a chegada própria de cada power-up). Depois a tampa fecha e o baú sai correndo pela esquerda.
//
// Como funciona sem mexer no motor: o SetPreBoosts do LevelManager lê BoostStriped/BoostPackage/BoostColorfullBomb/
// BoostMarmalade ao gerar o tabuleiro. No próprio OnEnterGame este componente guarda os quatro contadores e os
// zera; coloca os power-ups (e desconta o estoque, como o motor faria) só quando a animação pousa cada um. Com os
// boosters ilimitados da loja nada é descontado (o InfiniteBoosters já cuida disso).
// Arte: Resources/Boosters/BoosterChest/body.png e lid.png (mesmo quadro e mesma câmera; a tampa anda em código).
// Sem a arte, ou com Enabled = false, nada muda: o motor coloca os power-ups direto, como antes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Audio;
using RoyalAves.Meta;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.GUI.Boost;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class BoosterChest : MonoBehaviour
    {
        public static bool Enabled = true;
        public const string Folder = "Boosters/BoosterChest/";
        /// Largura do quadro da arte em casas do tabuleiro (o baú ocupa uns três quartos dela).
        public static float WidthCells = 3.6f;
        /// Tempos, em segundos: entrada, abertura da tampa, pulo de cada power-up, intervalo entre pulos, fechar, saída.
        public static float EnterSeconds = 0.62f, OpenSeconds = 0.42f, JumpSeconds = 0.5f, Stagger = 0.16f, CloseSeconds = 0.26f, ExitSeconds = 0.5f;
        /// Quanto a tampa sobe (em larguras do baú) e a inclinação dela aberta, em graus.
        public static float LidLift = 0.5f, LidTilt = -9f;
        /// Deformação cartoon: estica na corrida, amassa na freada e na saída.
        public static float Stretch = 0.28f, Squash = 0.2f;
        /// Altura do arco dos pulos, em casas, acima do ponto mais alto entre a boca do baú e o alvo.
        public static float JumpArc = 1.6f;
        /// Quanto tempo o tabuleiro fica parado depois de nascer antes de o baú entrar.
        public static float SettleSeconds = 0.45f;
        // ---- vento cartoon (tudo desenhado em código; medidas em larguras do quadro do baú)
        /// Rajadas brancas com a ponta enrolada atrás do baú: quantas, comprimento, espessura (1 = proporção da arte),
        /// opacidade e duração de cada uma.
        public static int GustCount = 4;
        public static float GustSize = 0.95f, GustThick = 1f, GustAlpha = 0.95f, GustSeconds = 0.42f;
        /// Nuvenzinhas que ficam para trás na corrida: intervalo entre elas (s), tamanho, vida (s) e opacidade.
        public static float CloudEvery = 0.04f, CloudSize = 0.3f, CloudLife = 0.5f, CloudAlpha = 0.92f;
        /// Linhas de velocidade: quantas, espessura, comprimento e opacidade.
        public static int SpeedLines = 6;
        public static float SpeedLineThickness = 0.06f, SpeedLineLength = 1.1f, SpeedLineAlpha = 0.8f;
        /// Puff de nuvens da freada: quantas, tamanho, duração (s) e opacidade.
        public static int BrakePuffs = 10;
        public static float BrakePuffSize = 0.36f, BrakePuffSeconds = 0.55f, BrakePuffAlpha = 0.95f;
        /// Quanto do vento aparece na saída (1 = igual à entrada).
        public static float ExitWind = 0.6f;

        static BoosterChest instance;
        static Sprite body, lid;
        static bool looked;
        public static bool HasArt { get { Load(); return body != null && lid != null; } }
        static void Load()
        {
            if (looked) return;
            looked = Application.isPlaying;
            body = Resources.Load<Sprite>(Folder + "body");
            lid = Resources.Load<Sprite>(Folder + "lid");
        }
        /// true enquanto o baú está na tela (entrada, entrega e saída).
        public static bool IsRunning => instance != null && instance.running;
        /// true enquanto há entrega marcada para a fase (o baú ainda vai entrar) ou em andamento: o tabuleiro ainda vai mudar.
        public static bool IsPending => instance != null && (instance.waiting || instance.running);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (instance != null) return;
            var holder = new GameObject("Baú dos modificadores") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<BoosterChest>();
        }

        // contadores guardados: linha, dinamite, bola de luz, foguete (a ordem dos campos do motor)
        readonly int[] counts = new int[4];
        bool waiting, running, holding;
        readonly bool[] free = new bool[4];       // ilimitado valendo (por tipo) quando a fase abriu
        readonly int[] gift = new int[4];         // brinde da fase em que a peça é apresentada: não sai do estoque
        float readySince = -1f;
        LevelData waitingLevel;
        GameObject root, wind;

        void OnEnable() => LevelManager.OnEnterGame += Arm;
        void OnDisable() => LevelManager.OnEnterGame -= Arm;
        // Roda depois do InfiniteBoosters (instalado antes, na mesma lista do evento), então já vê os ilimitados. A leitura tem
        // de ser aqui: o LateUpdate do InfiniteBoosters zera o foguete quando ele foi escolhido sem a dinamite.
        void Arm()
        {
            waiting = false;
            var level = LevelManager.THIS;
            if (level == null || !Enabled || !HasArt || running) return;
            counts[0] = level.BoostStriped; counts[1] = level.BoostPackage; counts[2] = level.BoostColorfullBomb; counts[3] = level.BoostMarmalade;
            AddGift(level);
            for (var i = 0; i < 4; i++) counts[i] += gift[i];
            if (counts.Sum() <= 0) return;
            level.BoostStriped = 0; level.BoostPackage = 0; level.BoostColorfullBomb = 0; level.BoostMarmalade = 0;
            free[0] = InfiniteBoosters.RemainingFor(BoostType.Stripes) > TimeSpan.Zero; free[1] = InfiniteBoosters.RemainingFor(BoostType.Packages) > TimeSpan.Zero;
            free[2] = InfiniteBoosters.RemainingFor(BoostType.MulticolorCandy) > TimeSpan.Zero; free[3] = InfiniteBoosters.RemainingFor(BoostType.Marmalade) > TimeSpan.Zero;
            waiting = true; readySince = -1f; waitingLevel = level.levelData;
        }

        static readonly BoostType[] Kinds = { BoostType.Stripes, BoostType.Packages, BoostType.MulticolorCandy, BoostType.Marmalade };

        /// Correio Mágico: na fase em que a tela "Novo item desbloqueado!" apresenta a peça (foguete, dinamite, globo, hélice),
        /// o jogador ganha uma de brinde, que o baú entrega depois da tela. Vale a cada tentativa, como a própria tela.
        void AddGift(LevelManager level)
        {
            for (var i = 0; i < 4; i++) gift[i] = 0;
            var number = level.levelData != null ? level.levelData.levelNum : level.currentLevel;
#if UNITY_EDITOR
            // fase de teste do editor de fases: sem apresentação, sem brinde
            if (RoyalAves.Gameplay.Playground.IsActive && RoyalAves.Gameplay.Playground.IsTestLevel) return;
#endif
            for (var i = 0; i < 4; i++)
                if (number > 0 && PowerUpUnlocks.LevelOf(Kinds[i]) == number) gift[i] = 1;
        }

        void LateUpdate()
        {
            var level = LevelManager.THIS;
            if (level == null) { waiting = false; return; }
            // O motor solta o toque sozinho depois de 3 s; aqui ele continua preso até o baú começar a sair.
            if (holding && !level.dragBlocked) level.dragBlocked = true;
            if (!waiting) return;
            if (level.levelData != waitingLevel || Over(level)) { waiting = false; return; }
            if (!Calm(level)) { readySince = -1f; return; }
            if (readySince < 0f) { readySince = Time.unscaledTime; return; }
            if (Time.unscaledTime - readySince < SettleSeconds) return;     // as peças terminam de crescer (0,3 s no motor)
            waiting = false;
            StartCoroutine(Deliver(level));
        }

        static bool Over(LevelManager level) =>
            level.gameStatus == GameState.Map || level.gameStatus == GameState.Win || level.gameStatus == GameState.GameOver ||
            level.gameStatus == GameState.PreWinAnimations || level.gameStatus == GameState.PreFailed;

        static bool Alive(LevelManager level) => level != null && LevelManager.THIS == level && !Over(level);

        // Tabuleiro nascido e parado, sem tela por cima.
        static bool Calm(LevelManager level)
        {
            if (level.gameStatus != GameState.Tutorial && level.gameStatus != GameState.Playing) return false;
            if (level.field == null || level.DragBlocked || level.findMatchesStarted || level.StopFall || Time.timeScale <= 0f) return false;
            if (BoosterIntroScreen.IsOpen || ElementIntroScreen.IsOpen || ChestOpenScreen.IsOpen || ObstacleHint.IsActive) return false;
            var any = false;
            foreach (var item in level.field.GetItems())
            {
                if (item == null) continue;
                if (item.falling || item.needFall || item.destroying || !item.gameObject.activeInHierarchy) return false;
                any = true;
            }
            return any;
        }

        // ------------------------------------------------------------------------------------------------ a entrega

        IEnumerator Deliver(LevelManager level)
        {
            running = true;
            level.DragBlocked = true;
            holding = true;
            try
            {
                var field = level.field;
                var cell = field.squareWidth;
                var squares = field.squaresArray.Where(s => s != null).Select(s => s.transform.position).ToList();
                if (squares.Count == 0) yield break;
                var centre = squares.Aggregate(Vector3.zero, (a, p) => a + p) / squares.Count;
                var z = centre.z - 0.5f;
                var cam = Camera.main;
                var leftEdge = cam != null ? cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, 0f)).x : centre.x - 8f * cell;
                var width = WidthCells * cell;
                var bw = body.bounds.size.x;              // largura do desenho, em unidades do sprite
                var scale = width / bw;
                // Corpo e tampa foram desenhados no mesmo quadro (a textura): cada um fica onde o retângulo dele está na
                // textura, mesmo que a importação tenha aparado a transparência. A origem do baú é o meio da base do quadro.
                var canvas = new Vector2(body.texture.width, body.texture.height) / body.pixelsPerUnit;
                var half = Canvas.ChestCentre * canvas.y;
                var height = Canvas.ChestHeight * canvas.y * scale;

                root = new GameObject("Baú dos modificadores (cena)");
                wind = new GameObject("Vento do baú");
                var bodyView = Make(root.transform, "corpo", body, 20, InCanvas(body, canvas));
                var lidView = Make(root.transform, "tampa", lid, 22, InCanvas(lid, canvas));
                var glow = Make(root.transform, "brilho", ChestOpenArt.Glow, 21, new Vector3(0f, Canvas.Mouth * canvas.y * 0.95f, 0f));
                glow.color = new Color(0.45f, 0.85f, 1f, 0f);
                var lidRest = lidView.transform.localPosition;
                var mouth = new Vector3(0f, Canvas.Mouth * canvas.y, 0f);   // boca do corpo, em unidades do sprite
                var baseY = centre.y - half * scale;              // a origem fica no pé, para amassar a partir do chão
                var start = new Vector3(leftEdge - width * 0.7f, baseY, z);
                var stop = new Vector3(centre.x, baseY, z);
                root.transform.position = start;
                root.transform.localScale = Vector3.one * scale;
                var rig = new WindRig(wind.transform);
                StartCoroutine(RunWind(rig));

                // entrada: corre da esquerda esticado, com rajadas, nuvens e linhas de velocidade; freia e amassa
                Play(GameSounds.ChestWhoosh);
                for (var t = 0f; t < EnterSeconds; t += Time.deltaTime)
                {
                    var u = Mathf.Clamp01(t / EnterSeconds);
                    var k = (1f - u) * (1f - u);                          // velocidade relativa (1 → 0)
                    var e = 1f - Mathf.Pow(1f - u, 3f);
                    var bob = Mathf.Abs(Mathf.Sin(t * 20f)) * 0.05f * width * k;
                    root.transform.position = Vector3.Lerp(start, stop, e) + Vector3.up * bob;
                    Deform(scale, 1f + Stretch * k, 1f - Stretch * 0.6f * k);
                    rig.Drive(root.transform.position, width, height, k, 1f);
                    yield return null;
                    if (root == null || !Alive(level)) yield break;
                }
                root.transform.position = stop;
                StartCoroutine(BrakePuff(stop, width, 1f, 1f));
                yield return Spring(scale, Squash, 0.38f, rig, width, height);
                if (!Alive(level)) yield break;

                // abre: a tampa sobe como a cloche de um garçom, com brilho e faíscas saindo de dentro
                Play(GameSounds.ModalOpen);
                StartCoroutine(Sparkle(root.transform.TransformPoint(mouth), 12, cell));
                for (var t = 0f; t < OpenSeconds; t += Time.deltaTime)
                {
                    var u = Mathf.Clamp01(t / OpenSeconds);
                    LidPose(lidView, lidRest, bw, Back(u), 0f);
                    Fit(glow, bw * (0.35f + 0.75f * u));
                    glow.color = new Color(0.45f, 0.85f, 1f, 0.6f * Mathf.Sin(u * Mathf.PI * 0.5f));
                    yield return null;
                    if (root == null || !Alive(level)) yield break;
                }

                // os power-ups pulam para casas aleatórias
                var plan = Plan();
                var targets = Candidates(field, plan.Count);
                var total = Mathf.Min(plan.Count, targets.Count);
                Spend();
                var landed = 0;
                for (var i = 0; i < total; i++)
                    StartCoroutine(Jump(i * Stagger, plan[i], targets[i], root.transform.TransformPoint(mouth), cell, z, () => landed++));
                var since = 0f;
                while (landed < total && Alive(level))
                {
                    since += Time.deltaTime;
                    LidPose(lidView, lidRest, bw, 1f, since);
                    glow.color = new Color(0.45f, 0.85f, 1f, 0.5f + 0.15f * Mathf.Sin(since * 9f));
                    yield return null;
                    if (root == null || !Alive(level)) yield break;
                }
                if (!Alive(level)) yield break;
                yield return new WaitForSeconds(0.2f);

                // fecha a tampa e amassa com a batida
                for (var t = 0f; t < CloseSeconds; t += Time.deltaTime)
                {
                    var u = Mathf.Clamp01(t / CloseSeconds);
                    LidPose(lidView, lidRest, bw, 1f - u * u, 0f);
                    glow.color = new Color(0.45f, 0.85f, 1f, 0.6f * (1f - u));
                    yield return null;
                    if (root == null || !Alive(level)) yield break;
                }
                LidPose(lidView, lidRest, bw, 0f, 0f);
                glow.color = new Color(0.45f, 0.85f, 1f, 0f);
                Play(GameSounds.BombClick);
                yield return Spring(scale, Squash * 0.7f, 0.3f, null, width, height);

                holding = false;
                level.DragBlocked = false;                  // o jogador já pode jogar enquanto o baú vai embora

                // sai: agacha e dispara de volta para a esquerda
                for (var t = 0f; t < 0.16f; t += Time.deltaTime)
                {
                    var s = Mathf.Sin(Mathf.Clamp01(t / 0.16f) * Mathf.PI);
                    Deform(scale, 1f + 0.14f * s, 1f - 0.14f * s);
                    yield return null;
                    if (root == null || !Alive(level)) yield break;
                }
                Play(GameSounds.ChestWhoosh);
                StartCoroutine(BrakePuff(stop, width, -1f, 0.5f));          // poeira da arrancada
                var exit = new Vector3(leftEdge - width * 0.8f, baseY, z);
                for (var t = 0f; t < ExitSeconds; t += Time.deltaTime)
                {
                    var u = Mathf.Clamp01(t / ExitSeconds);
                    var k = u * u;                                           // acelera
                    root.transform.position = Vector3.Lerp(stop, exit, u * u * u);
                    Deform(scale, 1f + Stretch * k, 1f - Stretch * 0.6f * k);
                    rig.Drive(root.transform.position, width, height, k * ExitWind, -1f);
                    yield return null;
                    if (root == null || !Alive(level)) yield break;
                }
            }
            finally
            {
                if (root != null) Destroy(root);
                if (wind != null) Destroy(wind);
                if (holding && LevelManager.THIS == level) level.DragBlocked = false;
                holding = false;
                running = false;
            }
        }

        List<ItemsTypes> Plan()
        {
            var list = new List<ItemsTypes>();
            for (var i = 0; i < counts[3]; i++) list.Add(ItemsTypes.MARMALADE);
            for (var i = 0; i < counts[1]; i++) list.Add(ItemsTypes.PACKAGE);
            for (var i = 0; i < counts[0]; i++) list.Add((ItemsTypes)UnityEngine.Random.Range(4, 6));
            for (var i = 0; i < counts[2]; i++) list.Add(ItemsTypes.MULTICOLOR);
            return list;
        }

        // O motor desconta um do estoque por tipo (não por peça); o tipo que está ilimitado (loja ou recompensa) não desconta,
        // nem o brinde da fase de apresentação.
        void Spend()
        {
            if (InitScript.Instance == null) return;
            for (var i = 0; i < 4; i++) counts[i] -= gift[i];
            try { SpendChosen(); }
            finally { for (var i = 0; i < 4; i++) counts[i] += gift[i]; }
        }

        void SpendChosen()
        {
            if (counts[0] > 0 && !free[0]) InitScript.Instance.SpendBoost(BoostType.Stripes);
            if (counts[1] > 0 && !free[1]) InitScript.Instance.SpendBoost(BoostType.Packages);
            if (counts[2] > 0 && !free[2]) InitScript.Instance.SpendBoost(BoostType.MulticolorCandy);
            if (counts[3] > 0 && !free[3]) InitScript.Instance.SpendBoost(BoostType.Marmalade);
        }

        static List<Item> Candidates(FieldBoard field, int count)
        {
            var pool = field.GetItems(true).Where(i => i != null && i.currentType == ItemsTypes.NONE && i.NextType == ItemsTypes.NONE &&
                                                       i.square != null && !i.square.IsItemLocked && !Covered(i.square) && !i.falling && !i.destroying).ToList();
            for (var i = pool.Count - 1; i > 0; i--)
            {
                var j = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            return pool.Take(count).ToList();
        }

        /// Casa com cobertura por cima da peça (folhagem, gelo, musgo): o power-up cairia escondido embaixo dela.
        static bool Covered(SweetSugar.Scripts.Blocks.Square square) =>
            square.subSquares.Any(s => s != null && (s.aboveItem || s.GetComponent<RoyalAves.Gameplay.MossLayer>() != null));

        IEnumerator Jump(float delay, ItemsTypes type, Item item, Vector3 from, float cell, float z, Action onLand)
        {
            yield return new WaitForSeconds(delay);
            if (item == null || item.square == null || !item.gameObject.activeInHierarchy) { onLand(); yield break; }
            var icon = IconFor(type);
            var flyer = Make(wind.transform, "pulo " + type, icon, 30, from);
            if (type == ItemsTypes.PACKAGE) BombPress.Bind(flyer);      // o mesmo vidro rubi da bomba do tabuleiro
            var fit = icon != null ? cell * 0.95f / Mathf.Max(icon.bounds.size.x, icon.bounds.size.y) : 1f;
            var to = item.transform.position; to.z = z;
            var apex = Mathf.Max(from.y, to.y) + JumpArc * cell;
            var ctrl = new Vector3((from.x + to.x) * 0.5f, 2f * apex - (from.y + to.y) * 0.5f, z);
            var spin = (to.x >= from.x ? -1f : 1f) * 360f;
            for (var t = 0f; t < JumpSeconds; t += Time.deltaTime)
            {
                var u = Mathf.Clamp01(t / JumpSeconds);
                var p = (1f - u) * (1f - u) * from + 2f * (1f - u) * u * ctrl + u * u * to;
                flyer.transform.position = p;
                flyer.transform.localScale = Vector3.one * fit * Mathf.Lerp(0.45f, 1f, Mathf.Sin(u * Mathf.PI * 0.5f));
                flyer.transform.rotation = Quaternion.Euler(0f, 0f, spin * Mathf.Pow(1f - u, 2f));
                yield return null;
                if (flyer == null) { onLand(); yield break; }
            }
            Destroy(flyer.gameObject);
            if (item != null && item.square != null && item.currentType == ItemsTypes.NONE && !item.destroying)
            {
                item.NextType = type;
                item.ChangeType(null, true, false);
            }
            StartCoroutine(Ring(to, cell));
            onLand();
        }

        static Sprite IconFor(ItemsTypes type)
        {
            switch (type)
            {
                case ItemsTypes.MARMALADE: return FireworkRocket.HasArt ? FireworkRocket.RestSprite : PrefabSprite("MARMALADE");
                case ItemsTypes.MULTICOLOR: return CosmicOrb.Active && CosmicOrb.Icon != null ? CosmicOrb.Icon : PrefabSprite("MULTICOLOR");
                case ItemsTypes.PACKAGE: return PrefabSprite("PACKAGE");
                case ItemsTypes.HORIZONTAL_STRIPED: { var s = CrimsonLine.Icon(true); return s != null ? s : PrefabSprite("HORIZONTAL_STRIPED"); }
                case ItemsTypes.VERTICAL_STRIPED: { var s = CrimsonLine.Icon(false); return s != null ? s : PrefabSprite("VERTICAL_STRIPED"); }
            }
            return null;
        }

        static Sprite PrefabSprite(string name)
        {
            var prefab = Resources.Load<GameObject>("Items/" + name);
            var view = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
            return view != null ? view.sprite : null;
        }

        // ------------------------------------------------------------------------------------------------ desenho

        /// Marcas do desenho, em fração da altura do quadro, medidas de baixo para cima: o pé do baú, a boca do corpo
        /// (onde a tampa encosta), o meio do baú fechado e a altura dele.
        static class Canvas
        {
            public const float Foot = 0.04f, Mouth = 0.575f, ChestCentre = 0.50f, ChestHeight = 0.925f;
        }

        /// Posição local do sprite para ele ficar onde está dentro do quadro (origem no meio da base do quadro).
        static Vector3 InCanvas(Sprite sprite, Vector2 canvas)
        {
            var pivot = (sprite.rect.position + sprite.pivot) / sprite.pixelsPerUnit;   // o pivô, em unidades, a partir do canto da textura
            return new Vector3(pivot.x - canvas.x * 0.5f, pivot.y, 0f);
        }

        static SpriteRenderer Make(Transform parent, string name, Sprite sprite, int order, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var view = go.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingLayerName = PowerUpEffectOrder.SortingLayer;
            view.sortingOrder = PowerUpEffectOrder.Value + order;
            return view;
        }

        static void Fit(SpriteRenderer view, float unitsWide)
        {
            if (view == null || view.sprite == null) return;
            view.transform.localScale = Vector3.one * (unitsWide / Mathf.Max(0.001f, view.sprite.bounds.size.x));
        }

        void Deform(float scale, float sx, float sy)
        {
            if (root != null) root.transform.localScale = new Vector3(scale * sx, scale * sy, 1f);
        }

        // freada: amassa e volta oscilando, enquanto o vento some
        IEnumerator Spring(float scale, float amount, float seconds, WindRig rig, float width, float height)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var d = Mathf.Exp(-t * 7.5f);
                var w = Mathf.Cos(t * 24f);
                Deform(scale, 1f + amount * d * w, 1f - amount * d * w);
                rig?.Drive(root.transform.position, width, height, d * 0.4f, 1f);
                yield return null;
                if (root == null) yield break;
            }
            Deform(scale, 1f, 1f);
            rig?.Drive(root.transform.position, width, height, 0f, 1f);
        }

        static float Back(float u)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f);
        }

        static void LidPose(SpriteRenderer lidView, Vector3 rest, float bw, float open, float hover)
        {
            var bob = hover > 0f ? Mathf.Sin(hover * 5f) * 0.012f * bw : 0f;
            var sway = hover > 0f ? Mathf.Sin(hover * 3.3f) * 1.5f : 0f;
            lidView.transform.localPosition = rest + Vector3.up * (LidLift * bw * open + bob);
            lidView.transform.localRotation = Quaternion.Euler(0f, 0f, LidTilt * open + sway);
        }

        // ---- vento cartoon

        static float Rand(float a, float b) => UnityEngine.Random.Range(a, b);

        // Rajadas, linhas de velocidade e nuvens atrás do baú. Deliver chama Drive a cada quadro com a posição do pé do
        // baú, o tamanho dele, a velocidade relativa k (0..1) e o sentido (+1 correndo para a direita, -1 para a esquerda);
        // RunWind anda o desenho, então as nuvens continuam sumindo mesmo com o baú parado.
        sealed class WindRig
        {
            sealed class Gust { public SpriteRenderer view; public float y, phase, len, speed; }
            sealed class Line { public SpriteRenderer view; public float y, len, alpha, wob; }
            sealed class Cloud { public SpriteRenderer view; public Vector3 vel; public float age, life, size, spin; }

            readonly Transform parent;
            readonly List<Gust> gusts = new List<Gust>();
            readonly List<Line> lines = new List<Line>();
            readonly List<Cloud> clouds = new List<Cloud>();
            Vector3 pos; float width, height, k, dir = 1f, cloudTimer;

            public WindRig(Transform parent)
            {
                this.parent = parent;
                for (var i = 0; i < GustCount; i++)
                {
                    var view = Make(parent, "rajada " + i, WindArt.Gust, 17, Vector3.zero);
                    view.enabled = false;
                    gusts.Add(new Gust { view = view, y = Rand(0.15f, 0.85f), phase = (float)i / Mathf.Max(1, GustCount), len = Rand(0.75f, 1.2f), speed = Rand(0.85f, 1.2f) });
                }
                for (var i = 0; i < SpeedLines; i++)
                {
                    var view = Make(parent, "linha de velocidade " + i, WindArt.Line, 18, Vector3.zero);
                    view.enabled = false;
                    lines.Add(new Line { view = view, y = Rand(0.08f, 0.95f), len = Rand(0.6f, 1.3f), alpha = Rand(0.55f, 1f), wob = Rand(0f, 6.28f) });
                }
            }

            public void Drive(Vector3 position, float w, float h, float speed, float direction)
            {
                pos = position; width = w; height = h; k = Mathf.Clamp01(speed); dir = direction;
            }

            public void Step(float dt)
            {
                foreach (var g in gusts)
                {
                    if (g.view == null) continue;
                    g.phase += dt / Mathf.Max(0.05f, GustSeconds) * g.speed;
                    if (g.phase >= 1f) { g.phase -= 1f; g.y = Rand(0.15f, 0.85f); g.len = Rand(0.75f, 1.2f); }
                    var env = Mathf.Sin(g.phase * Mathf.PI);
                    var alpha = GustAlpha * Mathf.Sqrt(k) * env;           // raiz: continua visível até quase parar
                    g.view.enabled = alpha > 0.01f;
                    if (!g.view.enabled) continue;
                    var length = GustSize * width * g.len * (0.55f + 0.45f * k) * (0.6f + 0.4f * env);
                    var back = width * (0.25f + 0.55f * g.phase);           // nasce colada no baú e fica para trás
                    g.view.flipX = dir < 0f;
                    g.view.transform.position = pos + new Vector3(-dir * back, g.y * height + Mathf.Sin((g.phase + g.y) * 6f) * 0.03f * height, 0.12f);
                    g.view.transform.localScale = new Vector3(length, length * GustThick, 1f);
                    g.view.color = new Color(1f, 1f, 1f, alpha);
                }
                foreach (var l in lines)
                {
                    if (l.view == null) continue;
                    var alpha = l.alpha * SpeedLineAlpha * k;
                    l.view.enabled = alpha > 0.01f;
                    if (!l.view.enabled) continue;
                    var length = l.len * width * SpeedLineLength * k * (0.85f + 0.15f * Mathf.Sin(Time.time * 30f + l.wob));
                    var thick = SpeedLineThickness * width * (0.6f + 0.4f * k);
                    l.view.flipX = dir < 0f;
                    l.view.transform.position = pos + new Vector3(-dir * width * 0.34f, l.y * height, 0.1f);
                    l.view.transform.localScale = new Vector3(length, thick / WindArt.LineAspect, 1f);
                    l.view.color = new Color(1f, 1f, 1f, alpha);
                }
                // nuvens: uma a cada CloudEvery enquanto corre; cada uma fica no lugar, cresce e some
                if (k > 0.12f)
                {
                    cloudTimer -= dt;
                    while (cloudTimer <= 0f)
                    {
                        cloudTimer += Mathf.Max(0.01f, CloudEvery);
                        var view = Make(parent, "nuvem", WindArt.Cloud, 19, pos + new Vector3(-dir * width * Rand(0.22f, 0.38f), height * Rand(0.02f, 0.55f), 0.11f));
                        clouds.Add(new Cloud
                        {
                            view = view, life = CloudLife * Rand(0.8f, 1.2f), size = CloudSize * width * Rand(0.7f, 1.2f) * (0.5f + 0.5f * k),
                            vel = new Vector3(-dir * Rand(0.2f, 0.6f), Rand(0f, 0.25f), 0f) * width, spin = Rand(-40f, 40f)
                        });
                    }
                }
                else cloudTimer = 0f;
                for (var i = clouds.Count - 1; i >= 0; i--)
                {
                    var c = clouds[i];
                    c.age += dt;
                    var u = c.age / Mathf.Max(0.05f, c.life);
                    if (c.view == null || u >= 1f) { if (c.view != null) UnityEngine.Object.Destroy(c.view.gameObject); clouds.RemoveAt(i); continue; }
                    c.view.transform.position += c.vel * dt * Mathf.Exp(-3f * u);
                    c.view.transform.localScale = Vector3.one * c.size * (0.45f + 0.75f * (1f - (1f - u) * (1f - u)));
                    c.view.transform.rotation = Quaternion.Euler(0f, 0f, c.spin * c.age);
                    c.view.color = new Color(1f, 1f, 1f, CloudAlpha * Mathf.Clamp01(u / 0.12f) * Mathf.Pow(1f - u, 1.4f));
                }
            }
        }

        IEnumerator RunWind(WindRig rig)
        {
            while (wind != null)
            {
                rig.Step(Time.deltaTime);
                yield return null;
            }
        }

        // Puff de nuvens cartoon no pé do baú: sai para os dois lados e para trás (contra "dir"); parte fica na frente da
        // base, parte atrás. amount = fração do puff (1 na freada, menos na arrancada da saída).
        IEnumerator BrakePuff(Vector3 foot, float width, float dir, float amount)
        {
            var count = Mathf.Max(1, Mathf.RoundToInt(BrakePuffs * amount));
            var views = new List<SpriteRenderer>(); var vel = new List<Vector3>(); var size = new List<float>();
            for (var i = 0; i < count; i++)
            {
                var front = i % 3 != 0;
                var side = i % 2 == 0 ? -1f : 1f;
                var at = foot + new Vector3(side * Rand(0.12f, 0.36f) * width, Rand(0f, 0.06f) * width, front ? -0.12f : 0.12f);
                var view = Make(wind.transform, "nuvem da freada", WindArt.Cloud, front ? 24 : 19, at);
                view.color = new Color(1f, 1f, 1f, 0f);
                views.Add(view);
                vel.Add(new Vector3(side * Rand(0.7f, 1.5f) - dir * Rand(0.2f, 0.7f), Rand(0.08f, 0.4f), 0f) * width);
                size.Add(BrakePuffSize * width * Rand(0.7f, 1.25f) * Mathf.Lerp(0.6f, 1f, amount));
            }
            var life = Mathf.Max(0.05f, BrakePuffSeconds);
            for (var t = 0f; t < life; t += Time.deltaTime)
            {
                var u = t / life;
                for (var i = 0; i < views.Count; i++)
                {
                    if (views[i] == null) continue;
                    views[i].transform.position += vel[i] * Time.deltaTime * Mathf.Exp(-4f * u);
                    views[i].transform.localScale = Vector3.one * size[i] * (0.35f + 0.8f * (1f - (1f - u) * (1f - u)));
                    views[i].color = new Color(1f, 1f, 1f, BrakePuffAlpha * Mathf.Clamp01(u / 0.1f) * Mathf.Pow(1f - u, 1.3f));
                }
                yield return null;
                if (wind == null) yield break;
            }
            foreach (var v in views) if (v != null) Destroy(v.gameObject);
        }

        /// Texturas do vento, geradas uma vez em código. Cada sprite tem 1 unidade de largura.
        public static class WindArt
        {
            static Sprite gust, cloud, line;
            /// Altura / largura da linha de velocidade.
            public const float LineAspect = 16f / 128f;
            /// Rajada: traço branco grosso que afina na cauda (esquerda) e enrola na ponta (direita), com borda azul clara.
            /// Pivô na ponta direita: com flipX ela vira para o outro lado.
            public static Sprite Gust => gust != null ? gust : gust = Whole(GustTexture(), new Vector2(0.86f, 0.42f));
            /// Nuvem fofa branca com sombra lilás embaixo e contorno azul claro.
            public static Sprite Cloud => cloud != null ? cloud : cloud = Whole(CloudTexture(), new Vector2(0.5f, 0.5f));
            /// Linha de velocidade: grossa na ponta direita, fina na cauda. Pivô na ponta direita.
            public static Sprite Line => line != null ? line : line = Whole(LineTexture(), new Vector2(1f, 0.5f));

            static Sprite Whole(Texture2D texture, Vector2 pivot)
            {
                var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), pivot, texture.width, 0, SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            }

            static Texture2D New(int w, int h) =>
                new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };

            // carimba discos ao longo do caminho (x, y, raio), guardando a maior cobertura
            static void Stamp(float[] a, int w, int h, List<Vector3> path, float grow)
            {
                foreach (var p in path)
                {
                    var r = p.z + grow;
                    int x0 = Mathf.Max(0, Mathf.FloorToInt(p.x - r - 2)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(p.x + r + 2));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(p.y - r - 2)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(p.y + r + 2));
                    for (var y = y0; y <= y1; y++)
                        for (var x = x0; x <= x1; x++)
                        {
                            float dx = x + 0.5f - p.x, dy = y + 0.5f - p.y;
                            var c = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                            if (c > a[y * w + x]) a[y * w + x] = c;
                        }
                }
            }

            static Texture2D GustTexture()
            {
                const int w = 256, h = 128;
                var path = new List<Vector3>();
                const float lineEnd = 176f, baseY = 46f, curl = 26f;
                for (var i = 0; i <= 140; i++)
                {
                    var s = i / 140f;
                    path.Add(new Vector3(Mathf.Lerp(8f, lineEnd, s), baseY + Mathf.Sin(s * Mathf.PI * 1.3f) * 5f * (1f - s), Mathf.Lerp(1f, 12f, Mathf.Pow(s, 0.75f))));
                }
                // espiral subindo: começa embaixo do centro e gira no sentido anti-horário, fechando
                for (var i = 1; i <= 110; i++)
                {
                    var v = i / 110f;
                    var ang = (-90f + v * 320f) * Mathf.Deg2Rad;
                    var rad = Mathf.Lerp(curl, 9f, v);
                    path.Add(new Vector3(lineEnd + Mathf.Cos(ang) * rad, baseY + curl + Mathf.Sin(ang) * rad, Mathf.Lerp(12f, 3f, Mathf.Pow(v, 1.2f))));
                }
                var core = new float[w * h]; var edge = new float[w * h];
                Stamp(core, w, h, path, 0f);
                Stamp(edge, w, h, path, 2.5f);
                var texture = New(w, h);
                var pixels = new Color[w * h];
                var rim = new Color(0.55f, 0.80f, 1f);
                for (var i = 0; i < pixels.Length; i++)
                {
                    var c = Color.Lerp(rim, Color.white, core[i]);
                    c.a = Mathf.Max(core[i], edge[i] * 0.55f);
                    pixels[i] = c;
                }
                texture.SetPixels(pixels); texture.Apply();
                return texture;
            }

            static Texture2D CloudTexture()
            {
                const int n = 128;
                var blobs = new[]
                {
                    new Vector3(0.30f, 0.42f, 0.20f), new Vector3(0.50f, 0.52f, 0.25f), new Vector3(0.72f, 0.44f, 0.19f),
                    new Vector3(0.50f, 0.36f, 0.22f), new Vector3(0.17f, 0.34f, 0.12f), new Vector3(0.85f, 0.34f, 0.11f)
                };
                var texture = New(n, n);
                var pixels = new Color[n * n];
                var rim = new Color(0.62f, 0.82f, 1f); var shade = new Color(0.82f, 0.82f, 1f);
                for (var y = 0; y < n; y++)
                    for (var x = 0; x < n; x++)
                    {
                        float best = -10f;
                        foreach (var b in blobs)
                        {
                            float dx = (x + 0.5f) / n - b.x, dy = (y + 0.5f) / n - b.y;
                            best = Mathf.Max(best, (b.z - Mathf.Sqrt(dx * dx + dy * dy)) * n);      // pixels para dentro da borda
                        }
                        var core = Mathf.Clamp01(best - 2.5f + 0.5f);
                        var outline = Mathf.Clamp01(best + 0.5f);
                        var ny = (y + 0.5f) / n;
                        var c = Color.Lerp(shade, Color.white, Mathf.SmoothStep(0.18f, 0.55f, ny));
                        c = Color.Lerp(rim, c, core);
                        c.a = Mathf.Max(core, outline * 0.6f);
                        pixels[y * n + x] = c;
                    }
                texture.SetPixels(pixels); texture.Apply();
                return texture;
            }

            static Texture2D LineTexture()
            {
                const int w = 128, h = 16;
                var texture = New(w, h);
                var pixels = new Color[w * h];
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        var u = (x + 0.5f) / w;
                        var half = 7f * Mathf.Pow(u, 0.6f) * (u > 0.94f ? Mathf.Sqrt(Mathf.Clamp01((1f - u) / 0.06f)) : 1f);
                        var d = Mathf.Abs(y + 0.5f - h * 0.5f);
                        pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(half - d + 0.5f));
                    }
                texture.SetPixels(pixels); texture.Apply();
                return texture;
            }
        }

        // faíscas que sobem da boca do baú quando abre
        IEnumerator Sparkle(Vector3 mouth, int count, float cell)
        {
            var views = new List<SpriteRenderer>(); var vel = new List<Vector3>();
            for (var i = 0; i < count; i++)
            {
                var view = Make(wind.transform, "faísca", ChestOpenArt.Star, 23, mouth + Vector3.back * 0.1f);
                view.color = i % 3 == 0 ? new Color(1f, 0.9f, 0.5f) : new Color(0.6f, 0.9f, 1f);
                Fit(view, cell * UnityEngine.Random.Range(0.12f, 0.26f));
                views.Add(view);
                vel.Add(new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(1.5f, 3.2f), 0f) * cell);
            }
            const float life = 0.65f;
            for (var t = 0f; t < life; t += Time.deltaTime)
            {
                var u = t / life;
                for (var i = 0; i < views.Count; i++)
                {
                    vel[i] += Vector3.down * 4f * cell * Time.deltaTime;
                    views[i].transform.position += vel[i] * Time.deltaTime;
                    views[i].transform.rotation = Quaternion.Euler(0f, 0f, t * 240f * (i % 2 == 0 ? 1f : -1f));
                    var c = views[i].color; c.a = 1f - u * u; views[i].color = c;
                }
                yield return null;
                if (wind == null) yield break;
            }
            foreach (var v in views) if (v != null) Destroy(v.gameObject);
        }

        // anel de pouso na casa onde o power-up nasce
        IEnumerator Ring(Vector3 at, float cell)
        {
            var view = Make(wind != null ? wind.transform : null, "pouso", ChestOpenArt.Ring, 25, at + Vector3.back * 0.1f);
            const float life = 0.3f;
            for (var t = 0f; t < life && view != null; t += Time.deltaTime)
            {
                var u = t / life;
                Fit(view, cell * (0.35f + 1.2f * u));
                view.color = new Color(0.7f, 0.95f, 1f, 0.7f * (1f - u));
                yield return null;
            }
            if (view != null) Destroy(view.gameObject);
        }

        static void Play(AudioClip clip)
        {
            if (clip != null && SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(clip);
        }
    }
}
