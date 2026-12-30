// Arbusto (tipo "em camadas"): escultura de folhas 2x2 dentro de um nicho de porcelana. Ocupa as quatro casas, sem peça
// embaixo, e tem 5 estados: cada combinação numa casa vizinha ou power-up que acerte uma das casas poda um pouco, do
// arbusto cheio até a coruja esculpida. No quinto golpe ele se desfaz em folhas, o nicho some e nasce GRAMA nas casas
// dele e em volta (4x4). A meta é a grama (SugarSquare): conta, desde o começo, a grama que os arbustos vão plantar
// (BlockerGoals.GrassLeft), e a fase não acaba com grama dele no tabuleiro. Como a grama só nasce quando ele quebra,
// quebrar o arbusto é obrigatório. As fases não usam a meta "Bushes" (o ícone se confunde com a folhagem); se uma fase
// a tiver, ela desce quando o arbusto quebra, depois que a grama dele nasce.
// Nenhuma peça entra nas casas dele, nem com folhagem por cima (Square.CanGoInto consulta HasSolidLayer).
// Não é a Folhagem (FoliageLayer): ela é uma cobertura de cima (top layer), de um golpe só, e pode ficar por cima do
// arbusto; enquanto houver cobertura por cima, o golpe é dela.
//
// Na fase cada uma das quatro casas tem esta camada (tipo 24). Ao começar, as casas se juntam em blocos 2x2 (de cima
// para baixo, da esquerda para a direita); a casa de cima à esquerda é a dona do bloco e desenha o nicho e o arbusto.
// Uma casa que não fecha um 2x2 vira um arbusto pequeno, de uma casa só.
//
// Como o golpe é percebido (igual ao Slime, sem mexer no motor): a camada é "não destrutível" para o motor não aplicar a
// remoção genérica dele, e cada casa observa o marcador de golpe (Square.destroyIteration), que o motor liga em qualquer
// golpe e desliga 0,2 s depois. Golpes que chegam juntos em casas diferentes do mesmo arbusto contam como um só.
using System.Collections;
using System.Collections.Generic;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [AddComponentMenu("Royal Aves/Arbusto")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class BushLayer : MonoBehaviour
    {
        /// Tipo do bloco. Provisório: vale 24, um valor ainda sem nome em SquareTypes (22 = folhagem, 23 = slime). Por isso
        /// o prefab se chama "24" (o motor carrega o bloco pelo nome do tipo).
        public const SquareTypes BlockType = (SquareTypes)24;
        /// Golpes para remover (um por estado).
        public const int Hits = 5;
        /// Tamanho do nicho e do arbusto em relação ao bloco (1 = do tamanho das casas que ele ocupa), e o quanto o
        /// arbusto fica acima do centro do nicho (fração do bloco).
        public static float NicheFit = 1.18f, BushFit = 0.94f, BushLift = 0.0f;
        /// Acerto fino de cada estado, para a escultura não passar da borda do nicho: tamanho (largura, altura; 1 = sem
        /// mudar) e deslocamento (para a direita, para cima), em fração do bloco. Encolher e deslocar metade do que
        /// encolheu deixa um lado no lugar e encurta só o outro.
        public static readonly Vector2[] StageSize =
        {
            new Vector2(1f, 1f),            // florido
            new Vector2(1f, 0.955f),        // arbusto cheio: encurta embaixo
            new Vector2(0.955f, 0.92f),     // podado: encurta à esquerda, em cima e embaixo
            new Vector2(0.90f, 0.945f),     // quase coruja: encurta nos lados e em cima
            new Vector2(1f, 1f),            // coruja
        };
        public static readonly Vector2[] StageShift =
        {
            Vector2.zero,
            new Vector2(0f, 0.02f),
            new Vector2(0.02f, 0f),
            new Vector2(0f, -0.025f),
            Vector2.zero,
        };
        /// Tremida a cada golpe (segundos) e quanto ele amassa.
        public static float HitSeconds = 0.34f, HitSquash = 0.14f;
        /// Golpes mais próximos que isto, em casas diferentes do mesmo arbusto, contam como um só (segundos).
        public static float HitWindow = 0.08f;
        /// Saída: tempo do nicho sumindo.
        public static float LeaveSeconds = 0.22f;
        /// Grama espalhada: quantas casas além do bloco (1 = 4x4 para o arbusto 2x2), camadas de grama por casa e o
        /// atraso entre um anel e o seguinte.
        public static int GrassRing = 1, GrassLayers = 1;
        public static float GrassStep = 0.07f;
        static readonly Color LeafDark = new Color(0.20f, 0.52f, 0.06f), LeafLight = new Color(0.52f, 0.84f, 0.16f);

        [Tooltip("As 5 artes, do arbusto florido até a coruja esculpida.")]
        [SerializeField] private Sprite[] stages;
        [Tooltip("O nicho de porcelana que fica por baixo.")]
        [SerializeField] private Sprite niche;

        Square layer, cell;
        BushLayer owner;
        readonly List<BushLayer> members = new List<BushLayer>();
        SpriteRenderer nicheView, bushView;
        Transform root;
        Vector3 bushScale; float blockSide;
        int hits;
        float lastHit = -10f;
        bool marked, removed, grouped;
        Coroutine shake;

        public Sprite[] Stages { get => stages; set => stages = value; }

        public Sprite Niche { get => niche; set => niche = value; }
        /// Golpes que o arbusto (o bloco inteiro) já levou.
        public int HitsTaken => owner != null ? owner.hits : 0;

        void Start()
        {
            layer = GetComponent<Square>();
            GetComponent<SpriteRenderer>().enabled = false;      // quem desenha é o dono do bloco
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
        }

        // ---- montagem dos blocos (uma vez por tabuleiro, depois que todas as casas existem)

        BushLayer At(FieldBoard field, int col, int row)
        {
            if (col < 0 || row < 0 || col >= field.fieldData.maxCols || row >= field.fieldData.maxRows) return null;
            var square = field.GetSquare(col, row);
            if (square == null || square.subSquares == null) return null;
            foreach (var sub in square.subSquares)
            {
                var bush = sub != null ? sub.GetComponent<BushLayer>() : null;
                if (bush != null && !bush.removed) return bush;
            }
            return null;
        }

        void GroupField()
        {
            var field = cell.field;
            for (var row = 0; row < field.fieldData.maxRows; row++)
                for (var col = 0; col < field.fieldData.maxCols; col++)
                {
                    var first = At(field, col, row);
                    if (first == null || first.grouped) continue;
                    if (first.cell == null) first.cell = first.transform.parent.GetComponent<Square>();
                    BushLayer right = At(field, col + 1, row), below = At(field, col, row + 1), across = At(field, col + 1, row + 1);
                    var full = right != null && below != null && across != null && !right.grouped && !below.grouped && !across.grouped;
                    var group = full ? new[] { first, right, below, across } : new[] { first };
                    foreach (var member in group)
                    {
                        member.grouped = true; member.owner = first;
                        if (member.cell == null) member.cell = member.transform.parent.GetComponent<Square>();
                        if (member.layer == null) member.layer = member.GetComponent<Square>();
                        first.members.Add(member);
                    }
                    first.BuildVisual();
                }
        }

        void BuildVisual()
        {
            var field = cell.field;
            Vector3 min = members[0].cell.transform.position, max = min;
            foreach (var member in members) { min = Vector3.Min(min, member.cell.transform.position); max = Vector3.Max(max, member.cell.transform.position); }
            var board = field.transform.lossyScale;
            // lado do bloco no mundo: as casas que ele ocupa
            var side = (members.Count > 1 ? 2f : 1f) * field.squareWidth * Mathf.Abs(board.x);
            var holder = new GameObject(members.Count > 1 ? "Arbusto 2x2" : "Arbusto") { layer = gameObject.layer };
            root = holder.transform;
            root.SetParent(field.transform, false);
            var centre = (min + max) * 0.5f; centre.z = cell.transform.position.z - 0.02f;
            root.position = centre;
            root.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(board.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(board.y)), 1f);
            var marker = GetComponent<SpriteRenderer>();
            nicheView = Part("Nicho", niche, marker, 0, side * NicheFit, Vector3.zero);
            bushView = Part("Escultura", stages != null && stages.Length > 0 ? stages[0] : marker.sprite, marker, 1, side * BushFit, new Vector3(0f, side * BushLift, -0.001f));
            blockSide = side;
            ShowStage(0);
        }

        SpriteRenderer Part(string label, Sprite sprite, SpriteRenderer like, int order, float size, Vector3 at)
        {
            var holder = new GameObject(label) { layer = gameObject.layer };
            holder.transform.SetParent(root, false);
            holder.transform.localPosition = at;
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            drawn.sortingLayerID = like.sortingLayerID; drawn.sortingOrder = like.sortingOrder + order;
            if (sprite != null)
            {
                var bounds = sprite.bounds.size;
                var k = size / Mathf.Max(0.0001f, Mathf.Max(bounds.x, bounds.y));
                holder.transform.localScale = new Vector3(k, k, 1f);
            }
            return drawn;
        }

        // Troca a arte do estado: cada arte tem um tamanho de imagem, então o tamanho é refeito para a maior dimensão
        // caber no bloco (como no preview), com o acerto fino do estado.
        void ShowStage(int index)
        {
            if (bushView == null) return;
            if (stages != null && stages.Length > 0)
            {
                var sprite = stages[Mathf.Clamp(index, 0, stages.Length - 1)];
                if (sprite != null) bushView.sprite = sprite;
            }
            if (bushView.sprite == null) return;
            var bounds = bushView.sprite.bounds.size;
            var k = blockSide * BushFit / Mathf.Max(0.0001f, Mathf.Max(bounds.x, bounds.y));
            var size = StageSize[Mathf.Clamp(index, 0, StageSize.Length - 1)];
            var shift = StageShift[Mathf.Clamp(index, 0, StageShift.Length - 1)];
            bushScale = new Vector3(k * size.x, k * size.y, 1f);
            bushView.transform.localScale = bushScale;
            bushView.transform.localPosition = new Vector3(blockSide * shift.x, blockSide * (BushLift + shift.y), -0.001f);
        }

        // ---- golpes

        void Update()
        {
            if (cell == null || cell.field == null) return;
            if (!grouped) { BlockerGoals.Sync(); GroupField(); }      // a meta (a grama que vai nascer) já aparece certa no começo da fase
            if (owner == null || owner.removed) return;
            var hit = cell.destroyIteration != 0;
            // só conta quando o marcador liga, e só se o arbusto é o que está no topo da casa (cobertura por cima leva antes)
            if (hit && !marked && cell.hitLayer == layer) owner.TakeHit();
            marked = hit;
        }

        void TakeHit()
        {
            if (removed || Time.time - lastHit < HitWindow) return;
            lastHit = Time.time;
            hits++;
            // folhas podadas (as mesmas do preview); no primeiro golpe, o arbusto florido solta pétalas junto
            if (root != null && cell != null && cell.field != null)
                BlockerBits.Leaves(cell.field, root.position, blockSide / (members.Count > 1 ? 2f : 1f), members.Count > 1 ? 0.65f : 0.32f,
                    hits >= Hits ? 40 : 14, hits == 1 ? 6 : 0, hits >= Hits ? 1.25f : 1f, gameObject.layer, LeafDark, LeafLight, hits >= Hits);
            if (hits >= Hits && root != null && cell != null)
                BreakAccent.Play(cell.field, root.position, blockSide / (members.Count > 1 ? 2f : 1f), gameObject.layer, new[] { LeafDark, LeafLight, new Color(0.82f, 0.98f, 0.45f) }, members.Count > 1 ? 2f : 1f);
            if (shake != null) { StopCoroutine(shake); shake = null; }
            // tesoura de poda e folhas a cada golpe; no último, o arbusto inteiro se desfazendo
            BlockerSounds.Play(hits >= Hits ? BlockerSounds.BushClear : BlockerSounds.BushCut);
            if (hits >= Hits) { removed = true; StartCoroutine(Leave()); return; }
            ShowStage(hits);
            shake = StartCoroutine(Shake());
        }

        // Golpe: amassa e volta, com um tremor curto.
        IEnumerator Shake()
        {
            for (var t = 0f; t < HitSeconds; t += Time.deltaTime)
            {
                if (bushView == null) yield break;
                var u = t / HitSeconds;
                var wave = Mathf.Sin(u * Mathf.PI * 3f) * Mathf.Exp(-u * 3.5f);
                bushView.transform.localScale = Vector3.Scale(bushScale, new Vector3(1f + wave * HitSquash, 1f - wave * HitSquash, 1f));
                bushView.transform.localRotation = Quaternion.Euler(0f, 0f, wave * 4f);
                yield return null;
            }
            if (bushView != null) { bushView.transform.localScale = bushScale; bushView.transform.localRotation = Quaternion.identity; }
            shake = null;
        }

        // Último golpe: a escultura se desfaz em folhas, as casas ficam livres, o nicho some e a grama se espalha.
        IEnumerator Leave()
        {
            var manager = LevelManager.THIS;
            var data = manager != null ? manager.levelData : null;
            var field = cell.field;
            if (bushView != null) bushView.enabled = false;
            // a meta do arbusto desce depois que a grama dele nascer (Aftermath), para a fase não acabar antes da grama
            int minCol = int.MaxValue, maxCol = int.MinValue, minRow = int.MaxValue, maxRow = int.MinValue;
            foreach (var member in members)
            {
                if (member == null || member.cell == null) continue;
                minCol = Mathf.Min(minCol, member.cell.col); maxCol = Mathf.Max(maxCol, member.cell.col);
                minRow = Mathf.Min(minRow, member.cell.row); maxRow = Mathf.Max(maxRow, member.cell.row);
            }
            // O bloco sai inteiro agora (a lógica não espera a animação). Este objeto é uma das camadas e vai ser
            // destruído junto: o resto corre no tabuleiro.
            var visual = root; var frame = nicheView;
            root = null;
            // primeiro as casas ficam livres: a grama do centro só entra em casa de chão livre
            foreach (var member in members.ToArray())
            {
                if (member == null) continue;
                member.removed = true;
                if (member.cell != null && member.layer != null) member.cell.CompleteLayerRemoval(member.layer);
            }
            if (manager != null && field != null) field.StartCoroutine(Aftermath(field, manager, data, visual, frame, minCol, maxCol, minRow, maxRow));
            yield break;
        }

        static IEnumerator Aftermath(FieldBoard field, LevelManager manager, LevelData data, Transform visual, SpriteRenderer frame,
            int minCol, int maxCol, int minRow, int maxRow)
        {
            // a grama que a meta já contava para este arbusto (mesma conta do começo da fase)
            var expected = new HashSet<Vector2Int>();
            foreach (var plan in BlockerGoals.BushGrass(field.fieldData))
                if (plan.col == minCol && plan.row == minRow) { expected.UnionWith(plan.cells); break; }
            // grama: as folhas saem do arbusto e voam até as casas (primeiro as do bloco, depois um anel de cada vez em volta)
            var origin = visual != null ? visual.position : field.transform.position;
            var unit = field.squareWidth * Mathf.Abs(field.transform.lossyScale.x);
            var sortLayer = frame != null ? frame.sortingLayerID : 0;
            var sortOrder = frame != null ? frame.sortingOrder + 20 : 20;
            var pending = 0;
            for (var ring = 0; ring <= GrassRing; ring++)
            {
                if (manager == null || manager.levelData != data || field == null) break;
                for (var col = minCol - ring; col <= maxCol + ring; col++)
                    for (var row = minRow - ring; row <= maxRow + ring; row++)
                    {
                        var edge = col == minCol - ring || col == maxCol + ring || row == minRow - ring || row == maxRow + ring;
                        if (ring > 0 && !edge) continue;
                        if (col < 0 || row < 0 || col >= field.fieldData.maxCols || row >= field.fieldData.maxRows) continue;
                        var square = field.GetSquare(col, row);
                        if (!CanPlant(square)) continue;
                        pending++;
                        var cellKey = new Vector2Int(col, row);
                        field.StartCoroutine(FlyLeaf(field, square, origin, unit, sortLayer, sortOrder, ring * GrassStep + Random.value * 0.06f, () =>
                        {
                            // prevista: sai da parte "por nascer" da meta de grama. Fora da previsão (a casa ficou livre depois)
                            // ela já entra na conta por estar no tabuleiro.
                            if (manager != null && manager.levelData == data && PlantGrass(square) && expected.Remove(cellKey))
                                BlockerGoals.GrassPlanted(data, 1);
                            pending--;
                        }));
                    }
            }
            while (pending > 0) yield return null;
            // previstas que não receberam grama (bloqueador no caminho, grama de outro arbusto): saem da meta de grama;
            // e agora, com a grama no tabuleiro, o arbusto conta como quebrado
            if (manager != null && manager.levelData == data)
            {
                BlockerGoals.GrassPlanted(data, expected.Count);
                BlockerGoals.Collect(BlockerGoals.Bushes);
                if (!manager.DragBlocked && BlockerGoals.GrassLeft(data) == 0) manager.CheckWinLose();
            }
            // o nicho encolhe e some
            if (frame != null)
            {
                var from = frame.transform.localScale;
                for (var t = 0f; t < LeaveSeconds && frame != null; t += Time.deltaTime)
                {
                    var u = t / LeaveSeconds;
                    frame.transform.localScale = from * (1f - 0.25f * u);
                    frame.color = new Color(1f, 1f, 1f, 1f - u);
                    yield return null;
                }
            }
            if (visual != null) Destroy(visual.gameObject);
        }

        static Sprite leafSprite;
        static Sprite LeafSprite()
        {
            if (leafSprite != null) return leafSprite;
            const int n = 48;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    // folha pontuda em pé: largura cai para as duas pontas
                    var v = (y + 0.5f) / n; var half = 0.42f * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f));
                    var u = Mathf.Abs((x + 0.5f) / n - 0.5f);
                    var a = Mathf.Clamp01((half - u) * n * 0.5f);
                    var shade = Mathf.Clamp01(0.5f + ((x + 0.5f) / n - 0.5f) * 1.2f + (v - 0.5f) * 0.4f);
                    var c = Color.Lerp(LeafDark, LeafLight, shade); c.a = a;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            leafSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return leafSprite;
        }

        // Um tufo de folhas sai do arbusto, sobe em arco girando e cai na casa; ao pousar a grama nasce ali.
        static IEnumerator FlyLeaf(FieldBoard field, Square target, Vector3 from, float unit, int sortLayer, int sortOrder, float delay, System.Action land)
        {
            var holder = new GameObject("Folha do arbusto");
            holder.transform.position = from;
            holder.transform.localScale = Vector3.zero;
            var kinds = new[] { LeafDark, LeafLight, new Color(0.38f, 0.70f, 0.10f) };
            for (var i = 0; i < 3; i++)
            {
                var leaf = new GameObject("f");
                leaf.transform.SetParent(holder.transform, false);
                leaf.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 38f);
                leaf.transform.localPosition = new Vector3((i - 1) * 0.12f, 0.02f * i, 0f) * unit;
                var view = leaf.AddComponent<SpriteRenderer>();
                view.sprite = LeafSprite(); view.color = kinds[i];
                view.sortingLayerID = sortLayer; view.sortingOrder = sortOrder + i;
                leaf.transform.localScale = Vector3.one * unit * (i == 1 ? 0.55f : 0.42f);
            }
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var end = target != null ? target.transform.position : from; end.z = from.z;
            var seconds = 0.46f;
            var arc = Mathf.Max(0.55f, Vector3.Distance(from, end) / Mathf.Max(0.0001f, unit) * 0.28f) * unit;
            var spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(360f, 620f);
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (holder == null) yield break;
                var u = t / seconds;
                var ease = u * u * (3f - 2f * u);
                var p = Vector3.Lerp(from, end, ease); p.y += Mathf.Sin(Mathf.PI * u) * arc;
                holder.transform.position = p;
                holder.transform.localRotation = Quaternion.Euler(0f, 0f, spin * u);
                var grow = Mathf.Clamp01(u * 5f);
                holder.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, grow) * (1f - 0.35f * u);
                yield return null;
            }
            if (target != null) BreakAccent.Soft(field, end, unit, holder.layer, new Color(0.52f, 0.84f, 0.16f));
            land();
            if (holder != null) Destroy(holder);
        }

        static bool CanPlant(Square square)
        {
            return square != null && !square.IsNone() && square.type == SquareTypes.EmptySquare;
        }

        // Grama só em casa de chão livre (com ou sem peça): não entra por baixo de caixa, cofre, pedra etc., nem onde já há grama.
        static bool PlantGrass(Square square)
        {
            if (square == null || square.IsNone() || square.type != SquareTypes.EmptySquare) return false;
            square.SetType(SquareTypes.SugarSquare, Mathf.Max(1, GrassLayers), SquareTypes.NONE, 0);
            return true;
        }

        void OnDestroy()
        {
            // fase reiniciada ou trocada com o arbusto ainda no lugar
            if (root != null) Destroy(root.gameObject);
        }
    }
}
