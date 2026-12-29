// Batalha (fase super difícil, estilo RPG): protótipo. O tabuleiro é o do jogo; por cima dele fica uma zona de combate
// com a mesma largura de colunas, onde os inimigos ocupam casas e têm HP. Cada peça destruída solta um projétil que sobe
// pela coluna dela e acerta o primeiro inimigo daquela coluna. Por enquanto só o turno 1, com arte provisória, e só no
// editor (entra pelo Playground: menu Royal Magic/Batalha).
using System.Collections.Generic;
using RoyalAves.Effects;
using RoyalAves.Meta;
using SweetSugar.Scripts.Core;
using TMPro;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    public static class BattleSetup
    {
        public const string EnabledKey = "MagicMail.Battle";
        public static bool Enabled
        {
#if UNITY_EDITOR
            get => UnityEditor.SessionState.GetBool(EnabledKey, false);
#else
            get => false;
#endif
        }

        /// Linhas da zona de combate (a linha 0 encosta no tabuleiro) e dano base de cada peça destruída. O dano que vale
        /// é o base com o bônus da varinha e do familiar (PlayerStats); por isso os números são de dezena para cima.
        public static int Rows = 5;
        public static int PieceDamage = 10;
        /// Velocidade do projétil (casas por segundo) e tamanho dele (em casas).
        public static float ProjectileSpeed = 16f, ProjectileSize = 0.42f;
        /// Inimigos do turno 1: coluna e linha do canto de baixo à esquerda, largura, altura e HP.
        public static (int col, int row, int wide, int tall, int hp)[] Enemies =
        {
            (0, 2, 2, 2, 300), (3, 3, 3, 2, 500), (7, 2, 2, 2, 400),
        };
        /// Onde a base do tabuleiro fica na tela (0 = embaixo, 1 = em cima): encostado na barra de power-ups.
        public static float BoardBottom = 0.135f;
        /// Mapa (Resources/Battle/map): largura e altura em casas, e em que linha dele a zona de combate começa.
        public static int MapCols = 11, MapRows = 22, MapZoneRow = 10;
        /// Arte dos inimigos: largura da imagem em casas (torre e castelo) e onde fica o centro da base nela.
        public static float TowerUnits = 2.6f, CastleUnits = 3.8f, EnemyPivot = 0.3125f;
        public static Color FloorA = new Color(0.20f, 0.14f, 0.30f), FloorB = new Color(0.25f, 0.18f, 0.37f);
        public static Color EnemyColor = new Color(0.45f, 0.25f, 0.75f);
    }

    [AddComponentMenu("")]
    public sealed class BattleArena : MonoBehaviour
    {
        public static BattleArena Instance { get; private set; }

        readonly List<BattleEnemy> enemies = new List<BattleEnemy>();
        Vector3 origin;      // centro da casa (0, 0) do tabuleiro (em cima, à esquerda)
        float cellWide, cellTall;
        int cols, rows;
        public static int Layer, BaseOrder;
        Object builtFor;
        Transform root;
        TextMeshPro banner;
        bool ended;
        static Sprite white, dot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!BattleSetup.Enabled || Instance != null) return;
            var host = new GameObject("Batalha (protótipo)");
            DontDestroyOnLoad(host);
            Instance = host.AddComponent<BattleArena>();
        }

        void OnEnable() => PowerUpVfx.PieceBroken += OnPieceBroken;
        void OnDisable() => PowerUpVfx.PieceBroken -= OnPieceBroken;

        public Vector3 CellCentre(float col, float row) => origin + new Vector3(col * cellWide, (row + 1f) * cellTall, 0f);
        public float CellWide => cellWide;
        public float CellTall => cellTall;

        void Update()
        {
            var level = LevelManager.THIS;
            if (level == null || level.field == null || level.gameStatus != GameState.Playing) return;
            if (builtFor != level.field) Build(level);
            if (ended || root == null) return;
            var alive = false;
            foreach (var enemy in enemies) if (enemy != null && enemy.Hp > 0) alive = true;
            if (!alive) End(true);
            else if (level.levelData != null && level.levelData.limit <= 0 && !level.DragBlocked && Projectiles == 0) End(false);
        }

        public static int Projectiles;

        void Build(LevelManager level)
        {
            var field = level.field;
            var first = field.GetSquare(0, 0); var right = field.GetSquare(1, 0); var below = field.GetSquare(0, 1);
            if (first == null || right == null || below == null) return;
            builtFor = field;
            if (root != null) Destroy(root.gameObject);
            enemies.Clear(); ended = false; Projectiles = 0;
            cols = field.fieldData.maxCols; rows = field.fieldData.maxRows;
            // tudo da batalha fica na camada das casas, logo atrás delas; só os projéteis vão para a camada de efeitos
            var probe = first.GetComponentInChildren<SpriteRenderer>();
            Layer = probe != null ? probe.sortingLayerID : 0; BaseOrder = (probe != null ? probe.sortingOrder : 0) - 60;
            origin = first.transform.position;
            cellWide = right.transform.position.x - origin.x;
            cellTall = origin.y - below.transform.position.y;
            root = new GameObject("Batalha (zona de combate)").transform;

            var mapArt = Resources.Load<Texture2D>("Battle/map");
            if (mapArt != null)
            {
                // o mapa cobre a tela toda; a zona de combate pintada nele encosta no topo do tabuleiro
                var pivot = new Vector2(1f / BattleSetup.MapCols, (float)BattleSetup.MapZoneRow / BattleSetup.MapRows);
                var map = Box("Mapa", root, Color.white, 0);
                map.sprite = Sprite.Create(mapArt, new Rect(0, 0, mapArt.width, mapArt.height), pivot, mapArt.width / (BattleSetup.MapCols * cellWide), 0, SpriteMeshType.FullRect);
                map.transform.position = new Vector3(origin.x - cellWide * 0.5f, origin.y + cellTall * 0.5f, 0f);
            }
            for (var row = 0; mapArt == null && row < BattleSetup.Rows; row++)
                for (var col = 0; col < cols; col++)
                {
                    var tile = Box("Chão", root, (col + row) % 2 == 0 ? BattleSetup.FloorA : BattleSetup.FloorB, 1);
                    tile.transform.position = CellCentre(col, row);
                    tile.transform.localScale = new Vector3(cellWide, cellTall, 1f);
                }
            foreach (var (col, row, wide, tall, hp) in BattleSetup.Enemies)
            {
                if (col + wide > cols) continue;
                var enemy = new GameObject("Inimigo").AddComponent<BattleEnemy>();
                enemy.transform.SetParent(root, false);
                enemy.Setup(this, col, row, wide, tall, hp);
                enemies.Add(enemy);
            }
            banner = Label("Aviso", root, 9f, 50);
            banner.transform.position = CellCentre((cols - 1) * 0.5f, (BattleSetup.Rows - 1) * 0.5f);
            banner.gameObject.SetActive(false);
        }

        // O tabuleiro fica encostado embaixo, na barra de power-ups, e o mapa aparece por trás até o topo da tela.
        void LateUpdate()
        {
            var view = Camera.main;
            if (root == null || view == null || !view.orthographic) return;
            var bottom = origin.y - (rows - 1) * cellTall - cellTall * 0.56f;
            var y = bottom - (2f * BattleSetup.BoardBottom - 1f) * view.orthographicSize;
            var at = view.transform.position;
            if (Mathf.Abs(at.y - y) > 0.001f) view.transform.position = new Vector3(at.x, y, at.z);
        }

        void End(bool won)
        {
            ended = true;
            banner.text = won ? "Vitória!" : "Sem jogadas";
            banner.color = won ? new Color(1f, 0.9f, 0.3f) : new Color(1f, 0.45f, 0.45f);
            banner.gameObject.SetActive(true);
            Debug.Log(won ? "[Batalha] Vitória: todos os inimigos derrotados." : "[Batalha] Derrota: jogadas esgotadas.");
        }

        void OnPieceBroken(Vector3 position, Color colour)
        {
            if (root == null || ended) return;
            var col = Mathf.Clamp(Mathf.RoundToInt((position.x - origin.x) / cellWide), 0, cols - 1);
            BattleEnemy target = null;
            foreach (var enemy in enemies)
                if (enemy != null && enemy.Expected > 0 && col >= enemy.Col && col < enemy.Col + enemy.Wide && (target == null || enemy.Row < target.Row)) target = enemy;
            var shot = Box("Projétil", root, colour.a > 0.01f ? new Color(colour.r, colour.g, colour.b, 1f) : Color.white, 40, true, true).gameObject.AddComponent<BattleProjectile>();
            var from = new Vector3(origin.x + col * cellWide, position.y, 0f);
            var to = target != null ? new Vector3(from.x, CellCentre(0, target.Row).y - cellTall * 0.35f, 0f) : new Vector3(from.x, CellCentre(0, BattleSetup.Rows).y, 0f);
            var damage = PlayerStats.Damage(BattleSetup.PieceDamage);
            if (target != null) target.Expected -= damage;
            shot.Fire(from, to, target, cellTall, damage);
        }

        // ---- desenho provisório ----
        public static SpriteRenderer Box(string name, Transform parent, Color colour, int order, bool round = false, bool effects = false)
        {
            if (white == null)
            {
                var texture = new Texture2D(4, 4) { hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color[16]; for (var i = 0; i < 16; i++) pixels[i] = Color.white;
                texture.SetPixels(pixels); texture.Apply();
                white = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                const int size = 64;
                var disc = new Texture2D(size, size) { hideFlags = HideFlags.HideAndDontSave };
                for (var y = 0; y < size; y++)
                    for (var x = 0; x < size; x++)
                    {
                        var d = Vector2.Distance(new Vector2(x, y), new Vector2(size - 1, size - 1) * 0.5f) / (size * 0.5f);
                        disc.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 3f)));
                    }
                disc.Apply();
                dot = Sprite.Create(disc, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            }
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(parent, false);
            view.sprite = round ? dot : white; view.color = colour;
            if (effects) { view.sortingLayerName = PowerUpEffectOrder.SortingLayer; view.sortingOrder = order; }
            else { view.sortingLayerID = Layer; view.sortingOrder = BaseOrder + order; }
            return view;
        }

        public static TextMeshPro Label(string name, Transform parent, float size, int order)
        {
            var text = new GameObject(name).AddComponent<TextMeshPro>();
            text.transform.SetParent(parent, false);
            text.fontSize = size; text.alignment = TextAlignmentOptions.Center; text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(8f, 2f);
            text.sortingLayerID = Layer; text.sortingOrder = BaseOrder + order;
            return text;
        }
    }

    [AddComponentMenu("")]
    public sealed class BattleEnemy : MonoBehaviour
    {
        public int Col, Row, Wide, Tall, Hp, MaxHp;
        /// HP descontando os projéteis que já estão a caminho (para ninguém atirar em quem já vai morrer).
        public int Expected;
        SpriteRenderer body, fill;
        TextMeshPro label;
        float barWide, punch;
        Vector3 bodyScale;
        Color rest = BattleSetup.EnemyColor;

        public void Setup(BattleArena arena, int col, int row, int wide, int tall, int hp)
        {
            Col = col; Row = row; Wide = wide; Tall = tall; Hp = MaxHp = Expected = hp;
            transform.position = arena.CellCentre(col + (wide - 1) * 0.5f, row + (tall - 1) * 0.5f);
            bodyScale = new Vector3(wide * arena.CellWide * 0.9f, tall * arena.CellTall * 0.9f, 1f);
            // quem está mais perto do tabuleiro fica na frente
            body = BattleArena.Box("Corpo", transform, BattleSetup.EnemyColor, 10 + (BattleSetup.Rows - row) * 2);
            var art = Resources.Load<Texture2D>(wide >= 3 ? "Battle/castle" : "Battle/tower");
            if (art != null)
            {
                var units = wide >= 3 ? BattleSetup.CastleUnits : BattleSetup.TowerUnits;
                body.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, BattleSetup.EnemyPivot), art.width / (units * arena.CellWide));
                bodyScale = Vector3.one; rest = Color.white; body.color = rest;
            }
            body.transform.localScale = bodyScale;
            barWide = wide * arena.CellWide * 0.8f;
            var barAt = new Vector3(0f, art != null ? arena.CellTall * 2.15f : tall * arena.CellTall * 0.5f + arena.CellTall * 0.16f, 0f);
            var back = BattleArena.Box("Barra", transform, new Color(0.1f, 0.05f, 0.12f), 40);
            back.transform.localPosition = barAt; back.transform.localScale = new Vector3(barWide + 0.06f, arena.CellTall * 0.24f, 1f);
            fill = BattleArena.Box("Vida", transform, new Color(0.9f, 0.2f, 0.25f), 41);
            fill.transform.localPosition = barAt; fill.transform.localScale = new Vector3(barWide, arena.CellTall * 0.16f, 1f);
            label = BattleArena.Label("HP", transform, 3.2f, 42);
            label.transform.localPosition = barAt;
            Show();
        }

        public void Hit(int damage)
        {
            if (Hp <= 0) return;
            Hp = Mathf.Max(0, Hp - damage);
            punch = 1f;
            Show();
            if (Hp == 0) { Expected = 0; gameObject.SetActive(false); }
        }

        void Show()
        {
            var k = MaxHp > 0 ? (float)Hp / MaxHp : 0f;
            fill.transform.localScale = new Vector3(barWide * k, fill.transform.localScale.y, 1f);
            fill.transform.localPosition = new Vector3(-barWide * (1f - k) * 0.5f, fill.transform.localPosition.y, 0f);
            label.text = Hp.ToString();
        }

        void Update()
        {
            if (punch <= 0f) return;
            punch = Mathf.Max(0f, punch - Time.deltaTime * 6f);
            body.transform.localScale = bodyScale * (1f - 0.08f * punch);
            body.color = Color.Lerp(rest, new Color(1f, 0.55f, 0.55f), punch * 0.7f);
        }
    }

    [AddComponentMenu("")]
    public sealed class BattleProjectile : MonoBehaviour
    {
        Vector3 from, to;
        BattleEnemy target;
        float time, seconds;
        int damage;
        SpriteRenderer view;

        public void Fire(Vector3 start, Vector3 end, BattleEnemy enemy, float cell, int hit)
        {
            from = start; to = end; target = enemy; damage = hit;
            seconds = Mathf.Max(0.08f, Vector3.Distance(start, end) / Mathf.Max(0.1f, BattleSetup.ProjectileSpeed * cell));
            view = GetComponent<SpriteRenderer>();
            transform.position = start;
            transform.localScale = Vector3.one * (BattleSetup.ProjectileSize * cell);
            BattleArena.Projectiles++;
        }

        void Update()
        {
            time += Time.deltaTime;
            var u = Mathf.Clamp01(time / seconds);
            transform.position = Vector3.Lerp(from, to, u * u);      // acelera na subida
            if (target == null && view != null) { var c = view.color; c.a = 1f - u; view.color = c; }
            if (u < 1f) return;
            if (target != null) target.Hit(damage);
            Destroy(gameObject);
        }

        void OnDestroy() => BattleArena.Projectiles = Mathf.Max(0, BattleArena.Projectiles - 1);
    }
}
