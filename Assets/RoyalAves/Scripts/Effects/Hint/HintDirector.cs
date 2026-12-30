// Liga o efeito de dica (HintEffect) ao jogo. Reaproveita o sistema do Sweet Sugar: o AI.cs continua achando uma jogada
// e esperando o tempo de inatividade; no momento de mostrar a dica ele chama HintDirector.Begin. A partir daí:
//  - lista TODAS as jogadas possíveis do tabuleiro (HintMoveFinder), a jogada achada pelo AI vai primeiro;
//  - mostra uma por vez (showSeconds), com uma pausa entre elas, e quando acabam todas recomeça embaralhando;
//  - cancela na hora quando o jogador toca, o tabuleiro se mexe, a fase termina ou muda.
// Não troca peças de verdade e não altera regras: só lê o tabuleiro e desenha.
// Regra de ouro: só aparece dica de jogada que existe AGORA no tabuleiro. Toda jogada (a do AI.cs também) é refeita pela
// mesma conta (HintMoveFinder.Evaluate) na hora de mostrar e reconferida enquanto está na tela; se uma peça dela mudou
// (virou power-up, saiu, trocou de cor ou de casa) a dica some na hora. Jogada que não confere não é mostrada.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public class HintCandidate
    {
        public List<Vector2Int> cells = new List<Vector2Int>();   // casas do contorno (o conjunto final do match)
        public List<Item> pieces = new List<Item>();              // peças que acendem
        public int moverIndex = -1;                                // qual delas escorrega
        public Vector3 direction;                                  // direção do empurrão no mundo
        public string key;
        public Vector2Int a, b;                                    // as duas casas trocadas (para reconferir a jogada)
        public bool extended;                                      // veio do AI.cs: vale também quadrado e troca com power-up

        public void MakeKey()
        {
            var sorted = cells.OrderBy(c => c.x).ThenBy(c => c.y).Select(c => c.x + "," + c.y);
            var mover = moverIndex >= 0 && moverIndex < pieces.Count && pieces[moverIndex] != null && pieces[moverIndex].square != null
                ? pieces[moverIndex].square.col + "," + pieces[moverIndex].square.row : "-";
            key = string.Join(";", sorted) + "|" + mover;
        }
    }

    /// Lê o tabuleiro e devolve todas as trocas que formam um match (3, 4, 5, L, T, cruz).
    public static class HintMoveFinder
    {
        public static bool TryGrid(out HintGrid grid)
        {
            grid = default;
            var lm = LevelManager.THIS;
            if (lm == null || lm.levelData == null) return false;
            var cols = lm.levelData.maxCols; var rows = lm.levelData.maxRows;
            for (var c = 0; c < cols; c++)
                for (var r = 0; r < rows; r++)
                {
                    var s = lm.GetSquare(c, r);
                    if (s == null) continue;
                    var sx = lm.GetSquare(c + 1, r); var sxm = lm.GetSquare(c - 1, r);
                    var sy = lm.GetSquare(c, r + 1); var sym = lm.GetSquare(c, r - 1);
                    var ex = sx != null ? sx.transform.position - s.transform.position
                        : sxm != null ? s.transform.position - sxm.transform.position : new Vector3(lm.squareWidth, 0, 0);
                    var ey = sy != null ? sy.transform.position - s.transform.position
                        : sym != null ? s.transform.position - sym.transform.position : new Vector3(0, -lm.squareWidth, 0);
                    ex.z = 0; ey.z = 0;
                    grid = new HintGrid { ex = ex, ey = ey, origin = s.transform.position - ex * c - ey * r };
                    grid.origin.z = 0;
                    return true;
                }
            return false;
        }

        /// Retrato do tabuleiro neste instante: só entra peça parada e viva na própria casa. A peça que virou power-up
        /// volta para o estoque (fica desligada) e a casa passa a apontar para o power-up, que não combina por cor.
        sealed class Board
        {
            public int cols, rows;
            public Item[,] piece;      // peça parada na casa, de qualquer tipo
            public int[,] color;       // cor para combinar; -1 quando a peça da casa não combina por cor
            public bool[,] movable;    // o jogador consegue trocar a peça desta casa
            public bool In(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < cols && p.y < rows;
        }

        static Board Read(LevelManager lm)
        {
            var cols = lm.levelData.maxCols; var rows = lm.levelData.maxRows;
            var board = new Board { cols = cols, rows = rows, piece = new Item[cols, rows], color = new int[cols, rows], movable = new bool[cols, rows] };
            for (var c = 0; c < cols; c++)
                for (var r = 0; r < rows; r++)
                {
                    board.color[c, r] = -1;
                    var sq = lm.GetSquare(c, r);
                    if (sq == null || sq.IsNone()) continue;
                    var it = sq.Item;
                    if (it == null || !it.isActiveAndEnabled || it.falling || it.destroying || it.square != sq ||
                        it.IsMulticolorReserved || it.NextType != ItemsTypes.NONE) continue;
                    board.piece[c, r] = it;
                    if (it.CanMatchByColor) board.color[c, r] = it.color;   // power-up guarda a cor de origem, mas não faz match por cor
                    board.movable[c, r] = sq.CanGoOut() && sq.CanGoInto() && !sq.IsItemLocked && !RoyalAves.Gameplay.FoliageLayer.Covers(sq);
                }
            return board;
        }

        /// A troca das casas vizinhas "a" e "b" forma alguma coisa neste tabuleiro? Devolve a dica pronta ou null.
        /// Normal: linha de 3 ou mais (3, 4, 5, L, T, cruz) entre duas peças comuns. "extended" (jogada do AI.cs) aceita
        /// também o quadrado de 4 (com a peça dele já apresentada), a troca com um power-up, que sempre dispara, e a
        /// troca de uma peça comum com um item que não combina (ingrediente), quando a comum fecha a linha.
        static HintCandidate Evaluate(LevelManager lm, Board board, HintGrid grid, Vector2Int a, Vector2Int b, bool extended)
        {
            if (!board.In(a) || !board.In(b) || Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) != 1) return null;
            var itemA = board.piece[a.x, a.y]; var itemB = board.piece[b.x, b.y];
            if (itemA == null || itemB == null || !board.movable[a.x, a.y] || !board.movable[b.x, b.y]) return null;
            var sa = lm.GetSquare(a.x, a.y); var sb = lm.GetSquare(b.x, b.y);
            var dv = new Vector2(b.x - a.x, b.y - a.y);
            if (sa.IsDirectionRestricted(dv) || sa.IsDirectionRestricted(-dv) ||
                sb.IsDirectionRestricted(dv) || sb.IsDirectionRestricted(-dv)) return null;

            var cand = new HintCandidate { a = a, b = b, extended = extended };
            if (Item.IsPlayerPowerUpType(itemA.currentType) || Item.IsPlayerPowerUpType(itemB.currentType))
            {
                if (!extended) return null;
                cand.cells.Add(a); cand.cells.Add(b);
                cand.pieces.Add(itemB); cand.pieces.Add(itemA);
                cand.moverIndex = 1;
                cand.direction = (grid.Center(b.x, b.y) - grid.Center(a.x, a.y)).normalized;
                cand.MakeKey();
                return cand;
            }

            var ca = board.color[a.x, a.y]; var cb = board.color[b.x, b.y];
            if (ca == cb) return null;
            if (!extended && (ca < 0 || cb < 0)) return null;
            int ColorAt(int x, int y)
            {
                if (x < 0 || y < 0 || x >= board.cols || y >= board.rows) return -2;
                if (x == a.x && y == a.y) return cb;
                if (x == b.x && y == b.y) return ca;
                return board.color[x, y];
            }
            List<Vector2Int> Match(Vector2Int origin, int col)
            {
                var cells = new List<Vector2Int>();
                if (col < 0) return cells;
                var h = new List<Vector2Int> { origin };
                var v = new List<Vector2Int> { origin };
                for (var s = 1; ColorAt(origin.x + s, origin.y) == col; s++) h.Add(new Vector2Int(origin.x + s, origin.y));
                for (var s = 1; ColorAt(origin.x - s, origin.y) == col; s++) h.Add(new Vector2Int(origin.x - s, origin.y));
                for (var s = 1; ColorAt(origin.x, origin.y + s) == col; s++) v.Add(new Vector2Int(origin.x, origin.y + s));
                for (var s = 1; ColorAt(origin.x, origin.y - s) == col; s++) v.Add(new Vector2Int(origin.x, origin.y - s));
                if (h.Count >= 3) cells.AddRange(h);
                if (v.Count >= 3) foreach (var x in v) if (!cells.Contains(x)) cells.Add(x);
                return cells;
            }
            List<Vector2Int> Block(Vector2Int origin, int col)
            {
                var cells = new List<Vector2Int>();
                if (col < 0) return cells;
                for (var ox = -1; ox <= 0; ox++)
                    for (var oy = -1; oy <= 0; oy++)
                    {
                        int x = origin.x + ox, y = origin.y + oy;
                        if (ColorAt(x, y) != col || ColorAt(x + 1, y) != col || ColorAt(x, y + 1) != col || ColorAt(x + 1, y + 1) != col) continue;
                        cells.Add(new Vector2Int(x, y)); cells.Add(new Vector2Int(x + 1, y));
                        cells.Add(new Vector2Int(x, y + 1)); cells.Add(new Vector2Int(x + 1, y + 1));
                        return cells;
                    }
                return cells;
            }

            var matchA = Match(a, cb);   // a peça que estava em B chega em A
            var matchB = Match(b, ca);   // a peça que estava em A chega em B
            if (matchA.Count == 0 && matchB.Count == 0 && extended && RoyalAves.Meta.PowerUpUnlocks.IsUnlocked(ItemsTypes.MARMALADE))
            {
                matchA = Block(a, cb);
                matchB = Block(b, ca);
            }
            if (matchA.Count == 0 && matchB.Count == 0) return null;

            foreach (var cell in matchA.Concat(matchB).Distinct()) cand.cells.Add(cell);
            foreach (var cell in cand.cells)
                if (cell != a && cell != b && board.piece[cell.x, cell.y] != null) cand.pieces.Add(board.piece[cell.x, cell.y]);
            // A peça que se mexe é a que chega ao match maior (empate: a de A, que vai para B).
            var fromA = matchB.Count > 0 && matchB.Count >= matchA.Count;
            var moverCell = fromA ? a : b;
            var otherCell = fromA ? b : a;
            if (matchA.Count > 0 && matchB.Count > 0)
                cand.pieces.Add(board.piece[otherCell.x, otherCell.y]);
            cand.pieces.Add(board.piece[moverCell.x, moverCell.y]);
            cand.moverIndex = cand.pieces.Count - 1;
            cand.direction = (grid.Center(otherCell.x, otherCell.y) - grid.Center(moverCell.x, moverCell.y)).normalized;
            cand.MakeKey();
            return cand;
        }

        public static List<HintCandidate> FindAll()
        {
            var result = new List<HintCandidate>();
            var lm = LevelManager.THIS;
            if (lm == null || lm.levelData == null || !TryGrid(out var grid)) return result;
            var board = Read(lm);
            var directions = new[] { new Vector2Int(1, 0), new Vector2Int(0, 1) };
            var seen = new HashSet<string>();
            for (var c = 0; c < board.cols; c++)
                for (var r = 0; r < board.rows; r++)
                    foreach (var d in directions)
                    {
                        var cand = Evaluate(lm, board, grid, new Vector2Int(c, r), new Vector2Int(c + d.x, r + d.y), false);
                        if (cand != null && seen.Add(cand.key)) result.Add(cand);
                    }
            return result;
        }

        /// A jogada desta dica existe agora, igual, no tabuleiro? Refaz a conta com as peças que estão nas casas neste
        /// instante e compara casas e peças uma a uma.
        public static bool IsReal(HintCandidate cand)
        {
            var lm = LevelManager.THIS;
            if (cand == null || lm == null || lm.levelData == null || !TryGrid(out var grid)) return false;
            var now = Evaluate(lm, Read(lm), grid, cand.a, cand.b, cand.extended);
            if (now == null || now.key != cand.key || now.pieces.Count != cand.pieces.Count) return false;
            for (var i = 0; i < now.pieces.Count; i++)
                if (now.pieces[i] != cand.pieces[i]) return false;
            return true;
        }

        /// Converte a jogada que o AI.cs achou (inclui quadrado e bônus, que o localizador acima não lista) numa dica
        /// conferida no tabuleiro de agora. O AI.cs acha a jogada segundos antes de a dica aparecer e às vezes entrega a
        /// peça ou a direção trocada; por isso a jogada é refeita aqui: primeiro com a peça e a direção indicadas, depois
        /// com qualquer troca de verdade que mexa uma das peças apontadas. Nada confere = null (nenhuma dica).
        public static HintCandidate FromAI(List<Item> aiItems, Item tip, Vector3 direction)
        {
            var lm = LevelManager.THIS;
            if (aiItems == null || lm == null || lm.levelData == null || !TryGrid(out var grid)) return null;
            var board = Read(lm);
            bool Find(Item item, out Vector2Int cell)
            {
                cell = default;
                if (item == null) return false;
                for (var c = 0; c < board.cols; c++)
                    for (var r = 0; r < board.rows; r++)
                        if (board.piece[c, r] == item) { cell = new Vector2Int(c, r); return true; }
                return false;
            }

            var dir = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.zero;
            if (dir != Vector3.zero && aiItems.Contains(tip) && Find(tip, out var from))
            {
                var dc = Mathf.RoundToInt(Vector3.Dot(dir, grid.ex.normalized));
                var dr = Mathf.RoundToInt(Vector3.Dot(dir, grid.ey.normalized));
                var cand = Evaluate(lm, board, grid, from, from + new Vector2Int(dc, dr), true);
                if (cand != null) return cand;
            }
            var steps = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            foreach (var item in aiItems)
            {
                if (!Find(item, out var cell)) continue;
                foreach (var step in steps)
                {
                    var cand = Evaluate(lm, board, grid, cell, cell + step, true);
                    if (cand != null) return cand;
                }
            }
            return null;
        }
    }

    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Hint Director")]
    public class HintDirector : MonoBehaviour
    {
        public const string ResourcePath = "Effects/Hint/HintEffect";

        [Header("Ciclo de dicas")]
        [Tooltip("Quanto tempo cada dica fica na tela.")]
        [Min(0.8f)] public float showSeconds = 3.2f;
        [Tooltip("Pausa entre uma dica e a seguinte.")]
        [Min(0)] public float pauseSeconds = 0.8f;
        [Tooltip("Embaralha a ordem das dicas a cada volta.")]
        public bool shuffle = true;
        [Tooltip("Limite de dicas por volta (0 = todas as possíveis).")]
        [Min(0)] public int maxHintsPerRound = 0;
        [Tooltip("Depois de tocar na tela sem jogar, a dica volta após o tempo de inatividade padrão do jogo.")]
        public bool rearmAfterTouch = true;

        [SerializeField] HintEffect effect;

        static HintDirector instance;
        Coroutine run;
        bool running;
        int runMoveID = -1;
        bool touchedCancel;
        int warnedMove = -1;
        /// De quanto em quanto tempo a jogada que está na tela é refeita no tabuleiro (as peças são conferidas todo quadro).
        const float RecheckSeconds = 0.1f;

        public static bool IsShowing => instance != null && instance.running;

        static HintDirector Get()
        {
            if (instance != null) return instance;
            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab == null || prefab.GetComponent<HintDirector>() == null) return null;
            var go = Instantiate(prefab);
            go.name = "HintEffect (runtime)";
            instance = go.GetComponent<HintDirector>();
            if (instance.effect == null) instance.effect = go.GetComponent<HintEffect>();
            return instance;
        }

        /// Chamado pelo AI.cs quando a dica deve aparecer. false = prefab ausente (o chamador usa a animação antiga).
        public static bool Begin(List<Item> aiItems, Item aiTip, Vector3 aiDirection)
        {
            var director = Get();
            if (director == null || director.effect == null) return false;
            var lm = LevelManager.THIS;
            if (lm == null) return true;
            // dica de obstáculo novo (mão + placa) na tela: nenhuma dica automática por cima dela
            if (RoyalAves.Meta.ObstacleHint.IsActive) { director.Cancel(); return true; }
            if (director.running && director.runMoveID == lm.moveID) return true;   // já está mostrando as dicas desta jogada
            director.StartRun(aiItems != null ? new List<Item>(aiItems) : null, aiTip, aiDirection);
            return true;
        }

        public static void CancelAll()
        {
            if (instance != null) instance.Cancel();
        }

        void StartRun(List<Item> aiItems, Item aiTip, Vector3 aiDirection)
        {
            Cancel();
            runMoveID = LevelManager.THIS.moveID;
            touchedCancel = false;
            running = true;
            run = StartCoroutine(Run(runMoveID, aiItems, aiTip, aiDirection));
        }

        void Cancel()
        {
            if (run != null) StopCoroutine(run);
            run = null;
            running = false;
            if (effect != null) effect.Stop();
        }

        void OnEnable()
        {
            LevelManager.OnMove += OnBoardEvent;
            LevelManager.OnLevelLoaded += OnBoardEvent;
            LevelManager.OnEnterGame += OnBoardEvent;
            LevelManager.OnWin += OnBoardEvent;
            LevelManager.OnLose += OnBoardEvent;
            InputHandler.OnDown += OnDown;
            InputHandler.OnUp += OnUp;
        }

        void OnDisable()
        {
            LevelManager.OnMove -= OnBoardEvent;
            LevelManager.OnLevelLoaded -= OnBoardEvent;
            LevelManager.OnEnterGame -= OnBoardEvent;
            LevelManager.OnWin -= OnBoardEvent;
            LevelManager.OnLose -= OnBoardEvent;
            InputHandler.OnDown -= OnDown;
            InputHandler.OnUp -= OnUp;
            if (effect != null && effect.IsPlaying) effect.Stop();
            if (instance == this) instance = null;
        }

        void OnBoardEvent() => Cancel();

        void OnDown(Vector2 position)
        {
            if (!running) return;
            touchedCancel = true;
            Cancel();
        }

        void OnUp(Vector2 position)
        {
            if (!touchedCancel || !rearmAfterTouch) return;
            touchedCancel = false;
            StartCoroutine(Rearm());
        }

        IEnumerator Rearm()
        {
            yield return new WaitForSeconds(0.25f);
            var lm = LevelManager.THIS;
            if (lm == null || AI.THIS == null || lm.gameStatus != GameState.Playing || lm.DragBlocked || lm.findMatchesStarted) yield break;
            AI.THIS.StartCoroutine(AI.THIS.CheckPossibleCombines());
        }

        bool Alive(int moveID)
        {
            var lm = LevelManager.THIS;
            return lm != null && (lm.gameStatus == GameState.Playing || lm.gameStatus == GameState.Tutorial) &&
                   !lm.DragBlocked && !lm.findMatchesStarted && lm.moveID == moveID && !RoyalAves.Meta.ObstacleHint.IsActive;
        }

        // Barato, todo quadro: as peças da dica continuam vivas e nas casas delas.
        static bool PiecesAlive(HintCandidate cand)
        {
            foreach (var item in cand.pieces)
                if (item == null || !item.isActiveAndEnabled || item.falling || item.destroying || item.square == null || item.square.Item != item)
                    return false;
            return true;
        }

        // Completo: além das peças, a jogada inteira ainda existe no tabuleiro (HintMoveFinder.IsReal refaz a conta).
        static bool StillValid(HintCandidate cand) => cand != null && PiecesAlive(cand) && HintMoveFinder.IsReal(cand);

        IEnumerator Run(int moveID, List<Item> aiItems, Item aiTip, Vector3 aiDirection)
        {
            while (Alive(moveID))
            {
                var list = new List<HintCandidate>();
                if (LevelManager.THIS.gameStatus != GameState.Tutorial) list.AddRange(HintMoveFinder.FindAll());
                if (shuffle)
                    for (var i = list.Count - 1; i > 0; i--)
                    {
                        var j = Random.Range(0, i + 1);
                        (list[i], list[j]) = (list[j], list[i]);
                    }
                // A jogada do AI.cs só entra quando o localizador daqui não achou nenhuma (quadrado, bônus, tutorial), e já
                // chega conferida no tabuleiro (HintMoveFinder.FromAI); a cada volta ela é refeita, nunca reaproveitada.
                if (list.Count == 0)
                {
                    var fromAI = HintMoveFinder.FromAI(aiItems, aiTip, aiDirection);
                    if (fromAI != null) list.Add(fromAI);
                }
                if (maxHintsPerRound > 0 && list.Count > maxHintsPerRound) list.RemoveRange(maxHintsPerRound, list.Count - maxHintsPerRound);
                if (list.Count == 0)
                {
                    // O motor disse que havia jogada, mas nenhuma confere no tabuleiro: não mostra nada (e avisa uma vez).
                    if (warnedMove != moveID)
                    {
                        warnedMove = moveID;
                        Debug.LogWarning("[Dica] o motor apontou uma jogada que não confere no tabuleiro; nenhuma dica mostrada (jogada nº " + moveID + ").");
                    }
                    break;
                }

                foreach (var cand in list)
                {
                    if (!Alive(moveID)) break;
                    if (!StillValid(cand) || !HintMoveFinder.TryGrid(out var grid)) continue;

                    var pieces = cand.pieces.Select(MakePiece).ToList();
                    effect.Play(cand.cells, grid, pieces, cand.moverIndex, cand.direction, showSeconds);
                    var recheck = RecheckSeconds;
                    for (var t = 0f; t < showSeconds; t += Time.deltaTime)
                    {
                        if (!Alive(moveID) || !PiecesAlive(cand)) break;
                        recheck -= Time.deltaTime;
                        if (recheck <= 0f)
                        {
                            recheck = RecheckSeconds;
                            if (!HintMoveFinder.IsReal(cand)) break;
                        }
                        effect.Evaluate(t);
                        yield return null;
                    }
                    effect.Stop();

                    for (var t = 0f; t < pauseSeconds && Alive(moveID); t += Time.deltaTime) yield return null;
                }
            }
            running = false;
            run = null;
            if (effect != null) effect.Stop();
        }

        static HintPiece MakePiece(Item item)
        {
            var renderers = item.GetSpriteRenderers().Where(r => r != null && r.enabled && r.sprite != null).ToArray();
            var main = renderers.OrderByDescending(r => r.bounds.size.x * r.bounds.size.y).FirstOrDefault();
            Transform nudge = item.itemAnimTransform != null && item.itemAnimTransform != item.transform ? item.itemAnimTransform
                : main != null && main.transform != item.transform ? main.transform : item.transform;
            return new HintPiece { nudge = nudge, sources = main != null ? new[] { main } : new SpriteRenderer[0] };
        }
    }
}
