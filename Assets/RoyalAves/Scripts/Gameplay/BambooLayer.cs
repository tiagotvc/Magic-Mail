// Bambu (tipo "coluna"): um bambu deitado numa fileira de casas, com a máquina de cortar na ponta direita. Regra do tipo
// coluna: nada quebra, o bloqueador é CONSUMIDO aos poucos por alguma coisa na ponta (sugado, entrando num pote, furado).
// Aqui cada golpe em qualquer casa do bambu (combinação ao lado ou power-up) liga a máquina: ela vibra, tritura, solta
// lascas, e o bambu inteiro anda uma casa para dentro dela. A casa da ponta esquerda fica livre. Quando o último pedaço
// entra, a máquina vai embora e libera a casa dela.
//
// Na fase cada casa da fileira tem esta camada (tipo 25). Ao começar, casas vizinhas na mesma linha se juntam numa
// fileira só; a casa mais à direita é a da máquina e é a dona (desenha tudo). Uma fileira de N casas tem N-1 casas de
// bambu e sai em N-1 golpes. Duas fileiras na mesma linha precisam de pelo menos uma casa de intervalo.
//
// Como o golpe é percebido (igual ao Arbusto e ao Slime, sem mexer no motor): a camada é "não destrutível" para o motor
// e cada casa observa o marcador de golpe (Square.destroyIteration). Golpes que chegam juntos em casas diferentes da
// mesma fileira contam como um só.
using System.Collections;
using System.Collections.Generic;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [AddComponentMenu("Royal Aves/Bambu (coluna)")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class BambooLayer : MonoBehaviour
    {
        /// Tipo do bloco. Provisório: vale 25, um valor ainda sem nome em SquareTypes (22 = folhagem, 23 = slime,
        /// 24 = arbusto). Por isso o prefab se chama "25".
        public const SquareTypes BlockType = (SquareTypes)25;

        // ---- medidas, em fração da casa (as mesmas no jogo e no preview da janela Blockers)
        /// Altura do bambu, da máquina e dos dentes.
        public static float BambooFit = 0.70f, MachineFit = 0.92f, TeethFit = 0.875f;
        /// A máquina inteira (dentes e corpo) cabe na casa dela: o corpo encosta na borda direita e os dentes na esquerda.
        /// TeethOut é quanto os dentes passam da borda esquerda da casa (fração da casa).
        public static float TeethOut = 0.02f;
        /// Quanto o bambu fica abaixo do centro da casa (fração da casa), para casar com a boca dos dentes.
        public static float BambooDrop = 0.02f;
        /// Largura do anel dourado em relação à arte (1 = proporção da imagem).
        public static float RingWidth = 0.85f;
        /// Quanto o anel fica à direita da divisa entre as casas (fração da casa): mais, e aparece mais anel atrás da peça da frente.
        public static float RingShift = 0f;
        // ---- golpe
        /// Tempo da máquina trabalhando a cada golpe (o bambu entra no começo e ela ainda tritura o resto do tempo).
        public static float PullSeconds = 0.5f;
        /// Vibração da máquina e tremida do bambu (fração da casa), e quanto os dentes mordem.
        public static float MachineShake = 0.035f, BambooTremble = 0.016f, TeethBite = 0.07f;
        /// Lascas por golpe.
        public static int Chips = 9;
        /// Golpes mais próximos que isto, em casas diferentes da mesma fileira, contam como um só (segundos).
        public static float HitWindow = 0.08f;
        // ---- brilho nos dentes (metal afiado)
        /// Intervalo médio entre brilhos, duração de cada um e tamanho (fração da casa).
        public static float ShineEvery = 2.4f, ShineSeconds = 0.5f, ShineSize = 0.42f;
        /// Saída da máquina no fim.
        public static float LeaveSeconds = 0.3f;
        /// Altura (fração da altura dos dentes, a partir do centro) das cinco pontas dos dentes.
        public static readonly float[] TeethTips = { 0.36f, 0.19f, 0.01f, -0.17f, -0.35f };

        // Medidas derivadas, em casas, com a origem no centro da casa da máquina (x para a direita).
        public static float BodyWidth => MachineFit * 95f / 99f;
        public static float BodyLeft => 0.5f - BodyWidth;
        public static float BodyCentre => 0.5f - BodyWidth * 0.5f;
        public static float TeethWidth => TeethFit * 38f / 96f;
        public static float TeethCentre => -0.5f - TeethOut + TeethWidth * 0.5f;
        /// Onde o bambu some dentro da máquina.
        public const float Mouth = 0f;
        public static float RingHeight => BambooFit * 1.085f;
        public static float RingDrawWidth => RingHeight * 30f / 84f * RingWidth;
        // O anel fica bem na divisa entre duas casas e as peças ficam GRUDADAS nele: cada peça entra Tuck por baixo do
        // anel de cada lado (fração da casa), sem vão. A ponta aberta começa na borda da casa dela. A peça longa é a que
        // fica junto da máquina enquanto sobram duas ou mais: passa da casa e entra por baixo dos dentes, sem anel à
        // direita. Quando sobra uma só, é a ponta aberta, esticada LastReach para dentro dos dentes.
        public static float Tuck = 0.06f, LastReach = 0.24f;
        /// Quanto a ponta direita de cada peça passa por cima do anel seguinte (fração da casa): menos, e aparece mais anel.
        public static float Cover = 0.04f;
        public static float FrontWidth => 1f + Cover;
        public static float MiddleWidth => 1f + Tuck + Cover;
        public static float LongWidth => BambooFit * 147f / 76f;
        /// Arte (0 ponta, 1 gomo, 2 longo), borda esquerda e largura da peça j de "left" que sobram, em casas, com a
        /// origem no centro da casa da máquina.
        public static void PieceShape(int j, int left, out int art, out float edge, out float width)
        {
            var cellLeft = -0.5f - left + j;
            if (j == 0) { art = 0; edge = cellLeft; width = left == 1 ? 1f + LastReach : FrontWidth; }
            else if (j == left - 1) { art = 2; edge = cellLeft - Tuck; width = LongWidth + Tuck; }
            else { art = 1; edge = cellLeft - Tuck; width = MiddleWidth; }
        }
        /// Quanto do caminho o bambu já andou em u (0..1) do tempo do golpe: entra rápido e a máquina termina de triturar.
        public static float PullEase(float u) { u = Mathf.Clamp01(u / 0.55f); return 1f - (1f - u) * (1f - u) * (1f - u); }

        [Tooltip("Ponta aberta do bambu (fica na casa mais longe da máquina).")]
        [SerializeField] private Sprite front;
        [Tooltip("Gomo do bambu, um por casa.")]
        [SerializeField] private Sprite middle;
        [Tooltip("Gomo longo, o que fica junto da máquina e entra por baixo dos dentes.")]
        [SerializeField] private Sprite longPiece;
        [Tooltip("Anel dourado entre os gomos.")]
        [SerializeField] private Sprite ring;
        [Tooltip("Corpo da máquina de cortar.")]
        [SerializeField] private Sprite machine;
        [Tooltip("Dentes da máquina.")]
        [SerializeField] private Sprite teeth;

        Square layer, cell;
        BambooLayer owner;
        readonly List<BambooLayer> members = new List<BambooLayer>();   // da esquerda para a direita; o último é a máquina
        Transform root, bamboo, machineRoot;
        readonly List<SpriteRenderer> pieces = new List<SpriteRenderer>(), rings = new List<SpriteRenderer>();
        float laid = -1f;
        SpriteRenderer bodyView, teethView, shineView;
        float side;                 // lado da casa no mundo
        int hits, bambooCells;
        float lastHit = -10f, slide, slideFrom, sincePull = 10f, shineIn, shineAge = -1f;
        Vector3 shineAt;
        bool marked, removed, grouped, freed;
        static Sprite maskSprite, shineSprite;

        public Sprite Front { get => front; set => front = value; }
        public Sprite Middle { get => middle; set => middle = value; }
        public Sprite Long { get => longPiece; set => longPiece = value; }
        public Sprite Ring { get => ring; set => ring = value; }
        public Sprite Machine { get => machine; set => machine = value; }
        public Sprite Teeth { get => teeth; set => teeth = value; }

        void Start()
        {
            layer = GetComponent<Square>();
            GetComponent<SpriteRenderer>().enabled = false;      // quem desenha é a dona da fileira
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
        }

        // ---- montagem das fileiras (uma vez por tabuleiro, depois que todas as casas existem)

        static BambooLayer At(FieldBoard field, int col, int row)
        {
            if (col < 0 || row < 0 || col >= field.fieldData.maxCols || row >= field.fieldData.maxRows) return null;
            var square = field.GetSquare(col, row);
            if (square == null || square.subSquares == null) return null;
            foreach (var sub in square.subSquares)
            {
                var found = sub != null ? sub.GetComponent<BambooLayer>() : null;
                if (found != null && !found.removed) return found;
            }
            return null;
        }

        void GroupField()
        {
            var field = cell.field;
            for (var row = 0; row < field.fieldData.maxRows; row++)
            {
                var run = new List<BambooLayer>();
                for (var col = 0; col <= field.fieldData.maxCols; col++)
                {
                    var here = At(field, col, row);
                    if (here != null && !here.grouped) { run.Add(here); continue; }
                    if (run.Count == 0) continue;
                    var last = run[run.Count - 1];
                    foreach (var member in run)
                    {
                        member.grouped = true; member.owner = last;
                        if (member.cell == null) member.cell = member.transform.parent.GetComponent<Square>();
                        if (member.layer == null) member.layer = member.GetComponent<Square>();
                        last.members.Add(member);
                    }
                    last.BuildVisual();
                    run = new List<BambooLayer>();
                }
            }
        }

        void BuildVisual()
        {
            var field = cell.field;
            var board = field.transform.lossyScale;
            side = field.squareWidth * Mathf.Abs(board.x);
            bambooCells = members.Count - 1;
            var holder = new GameObject("Bambu " + members.Count + "x1") { layer = gameObject.layer };
            root = holder.transform;
            root.SetParent(field.transform, false);
            var centre = cell.transform.position; centre.z -= 0.02f;
            root.position = centre;
            // escala desfeita: daqui para baixo as medidas são do mundo
            root.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(board.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(board.y)), 1f);
            var marker = GetComponent<SpriteRenderer>();

            // Tudo num grupo de ordenação: por dentro a ordem é só nossa (e a janela do bambu não corta mais nada).
            var group = holder.AddComponent<UnityEngine.Rendering.SortingGroup>();
            group.sortingLayerID = marker.sortingLayerID; group.sortingOrder = marker.sortingOrder;
            bamboo = Child("Bambu", root);
            // Uma peça por casa e um anel entre duas peças; quem escolhe a arte e o lugar de cada uma é Lay.
            for (var k = 0; k < bambooCells; k++)
            {
                var piece = Part("Gomo", middle, bamboo, marker, 0, Vector2.one, Vector3.zero);
                piece.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                pieces.Add(piece);
                if (k == 0) continue;
                var band = Part("Anel", ring, bamboo, marker, 0, new Vector2(RingDrawWidth, RingHeight), Vector3.zero);
                band.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                band.sharedMaterial = RingMaterial(band.sharedMaterial);
                rings.Add(band);
            }
            Lay(0f);
            // sombra leve de cada gomo e anel, por baixo de todo o bambu (ordem -1 dentro do grupo)
            foreach (var piece in pieces) SoftShadow.Under(piece, -1);
            foreach (var band in rings) SoftShadow.Under(band, -1);
            // janela por onde o bambu aparece: tudo à esquerda da boca da máquina
            var window = new GameObject("Janela do bambu") { layer = gameObject.layer };
            window.transform.SetParent(root, false);
            var width = bambooCells + 2f;
            window.transform.localPosition = new Vector3((Mouth - width * 0.5f) * side, 0f, 0f);
            window.transform.localScale = new Vector3(width * side, side * 1.4f, 1f);
            window.AddComponent<SpriteMask>().sprite = MaskSprite();

            var machineOrder = 2 * bambooCells + 4;      // a máquina por cima de todo o bambu
            machineRoot = Child("Maquina", root);
            bodyView = Part("Corpo", machine, machineRoot, marker, machineOrder, new Vector2(BodyWidth, MachineFit), new Vector3(BodyCentre, 0f, -0.002f));
            teethView = Part("Dentes", teeth, machineRoot, marker, machineOrder + 1, new Vector2(TeethWidth, TeethFit), new Vector3(TeethCentre, 0f, -0.003f));
            shineView = Part("Brilho", ShineSprite(), machineRoot, marker, machineOrder + 2, Vector2.one * ShineSize, Vector3.zero);
            shineView.enabled = false;
            // a máquina também, por baixo de tudo
            SoftShadow.Under(bodyView, -1);
            SoftShadow.Under(teethView, -1);
            shineIn = Random.Range(0.4f, ShineEvery);
        }

        // Arruma o bambu para "moved" casas já andadas (pode ser fração, no meio de um golpe). O que sobra é sempre: ponta
        // aberta, gomos do meio e o gomo longo junto da máquina. Encaixe: cada peça fica ATRÁS da que está à esquerda
        // dela (a ponta aberta é a da frente, o anel seguinte atrás dela, o gomo seguinte atrás do anel...).
        void Lay(float moved)
        {
            if (Mathf.Approximately(moved, laid)) return;
            laid = moved;
            var done = Mathf.Min(bambooCells, Mathf.FloorToInt(moved + 0.0001f));
            var left = bambooCells - done;                  // peças que sobram
            var shift = moved - done;                       // quanto a peça da vez já entrou
            for (var j = 0; j < pieces.Count; j++)
            {
                var piece = pieces[j];
                piece.enabled = j < left;
                if (j >= left) continue;
                PieceShape(j, left, out var kind, out var edge, out var width);
                var art = kind == 0 ? front : kind == 2 && longPiece != null ? longPiece : middle;
                Place(piece, art, new Vector2(width, BambooFit), edge + shift + width * 0.5f, 2 * (left - j) + 1);
            }
            for (var j = 0; j < rings.Count; j++)
            {
                // anel j: entre a peça j e a j+1
                var band = rings[j];
                band.enabled = j < left - 1;
                if (band.enabled) Place(band, ring, new Vector2(RingDrawWidth, RingHeight), -0.5f - left + j + 1 + shift + RingShift, 2 * (left - j));
            }
        }

        void Place(SpriteRenderer drawn, Sprite sprite, Vector2 size, float x, int order)
        {
            drawn.sprite = sprite; drawn.sortingOrder = order;
            drawn.transform.localPosition = new Vector3(x * side, 0f, 0f);
            if (sprite == null) return;
            var bounds = sprite.bounds.size;
            drawn.transform.localScale = new Vector3(size.x * side / Mathf.Max(0.0001f, bounds.x), size.y * side / Mathf.Max(0.0001f, bounds.y), 1f);
        }

        Transform Child(string label, Transform parent)
        {
            var holder = new GameObject(label) { layer = gameObject.layer };
            holder.transform.SetParent(parent, false);
            return holder.transform;
        }

        // size e at em casas.
        SpriteRenderer Part(string label, Sprite sprite, Transform parent, SpriteRenderer like, int order, Vector2 size, Vector3 at)
        {
            var holder = Child(label, parent);
            holder.localPosition = new Vector3(at.x * side, at.y * side, at.z);
            var drawn = holder.gameObject.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            drawn.sortingLayerID = like.sortingLayerID; drawn.sortingOrder = order;      // ordem dentro do grupo
            if (sprite != null)
            {
                var bounds = sprite.bounds.size;
                holder.localScale = new Vector3(size.x * side / Mathf.Max(0.0001f, bounds.x), size.y * side / Mathf.Max(0.0001f, bounds.y), 1f);
            }
            return drawn;
        }

        // Os anéis precisam de um material só deles. Com o mesmo material dos gomos, o Unity junta anel e gomo intercalados
        // no mesmo lote e o gomo seguinte sai desenhado com a textura do anel esticada (tubo dourado oco no lugar do gomo
        // verde). Visto no jogo em 15/12/2026; com material próprio o lote quebra e cada um usa a sua textura.
        static Material ringMaterial;
        static Material RingMaterial(Material like)
        {
            if (like == null) return null;
            if (ringMaterial == null || ringMaterial.shader != like.shader)
                ringMaterial = new Material(like) { name = like.name + " (anel do bambu)", hideFlags = HideFlags.HideAndDontSave };
            return ringMaterial;
        }

        static Sprite MaskSprite()
        {
            if (maskSprite != null) return maskSprite;
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[16];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels); texture.Apply();
            maskSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            maskSprite.hideFlags = HideFlags.HideAndDontSave;
            return maskSprite;
        }

        /// Brilho de quatro pontas (estrela fina com miolo), branco com transparência.
        public static Texture2D ShineTexture(int size = 64)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f), v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    var star = Mathf.Clamp01(1f - (Mathf.Sqrt(u) + Mathf.Sqrt(v)));
                    var core = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) * 3.2f);
                    var alpha = Mathf.Clamp01(star * star * 3.5f + core * core);
                    pixels[y * size + x] = new Color(1f, 1f, 0.94f, alpha);
                }
            texture.SetPixels32(pixels); texture.Apply();
            return texture;
        }

        static Sprite ShineSprite()
        {
            if (shineSprite != null) return shineSprite;
            shineSprite = Sprite.Create(ShineTexture(), new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 64f);
            shineSprite.hideFlags = HideFlags.HideAndDontSave;
            return shineSprite;
        }

        // ---- lascas (as mesmas do preview da janela Blockers)

        // Farpa: tira fina que afina nas pontas, com uma ponta lascada, mais clara em cima e escura embaixo (a cor vem de quem desenha).
        public static Texture2D ChipTexture()
        {
            const int w = 64, h = 20;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h * 2f - 1f;
                    // meia espessura: ponta fina à esquerda, lascada (em degraus) à direita
                    var half = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI * 0.5f), 0.7f) * (u > 0.86f ? (v > 0.1f ? 0.55f : 0.95f) * Mathf.Clamp01((1f - u) / 0.14f + (v > 0.1f ? 0f : 0.45f)) : 0.95f);
                    var alpha = Mathf.Clamp01((half - Mathf.Abs(v)) * h * 0.5f);
                    var shade = Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(v * 0.5f + 0.5f)) + (v > 0.35f && v < 0.6f ? 0.22f : 0f);
                    pixels[y * w + x] = new Color(shade, shade, shade, alpha);
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        public static Texture2D DustTexture()
        {
            const int n = 48;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var d = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                    pixels[y * n + x] = new Color(1f, 1f, 1f, d * d * (3f - 2f * d));
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        sealed class Chip { public Transform at; public SpriteRenderer drawn; public Vector2 speed; public float age, life, size, turn, grow, gravity, aspect, fade; }

        static Sprite chipSprite, dustSprite;

        static Sprite Whole(Texture2D texture)
        {
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Farpas finas de bambu (casca verde e miolo claro) cuspidas da boca dos dentes para a esquerda e para cima, em
        // arco, girando, saindo aos poucos enquanto a máquina tritura; e uns sopros de pó de serragem. Correm no
        // tabuleiro (continuam mesmo se esta camada sair no último golpe).
        void SpitChips()
        {
            var field = cell != null ? cell.field : null;
            if (field == null || root == null || Chips <= 0) return;
            if (chipSprite == null) chipSprite = Whole(ChipTexture());
            if (dustSprite == null) dustSprite = Whole(DustTexture());
            var mouth = root.TransformPoint(new Vector3((TeethCentre - TeethWidth * 0.25f) * side, -BambooDrop * side, -0.05f));
            var work = Mathf.Max(0.05f, PullSeconds);
            var list = new List<Chip>();
            for (var i = 0; i < Chips * 2 + 5; i++)
            {
                var dust = i >= Chips * 2;
                var holder = new GameObject(dust ? "Po de bambu" : "Lasca de bambu") { layer = gameObject.layer };
                holder.transform.SetParent(field.transform, true);
                var drawn = holder.AddComponent<SpriteRenderer>();
                drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + (dust ? 1 : 2);
                drawn.enabled = false;
                var chip = new Chip { at = holder.transform, drawn = drawn };
                if (dust)
                {
                    drawn.sprite = dustSprite; drawn.color = new Color(0.90f, 0.95f, 0.66f, 0.38f);
                    chip.gravity = 0.4f; chip.aspect = 1f; chip.grow = Random.Range(0.5f, 0.9f);
                    holder.transform.position = mouth + new Vector3(Random.Range(-0.1f, 0.05f), Random.Range(-0.25f, 0.25f), 0f) * side;
                    chip.speed = new Vector2(Random.Range(-1.2f, -0.3f), Random.Range(-0.1f, 0.6f));
                    chip.life = Random.Range(0.35f, 0.6f); chip.size = Random.Range(0.22f, 0.34f); chip.age = -Random.Range(0f, work * 0.6f);
                }
                else
                {
                    var angle = Random.Range(105f, 205f) * Mathf.Deg2Rad; var speed = Random.Range(1.6f, 4.8f);
                    drawn.sprite = chipSprite;
                    drawn.color = Random.value < 0.6f ? Color.Lerp(new Color(0.30f, 0.62f, 0.06f), new Color(0.58f, 0.86f, 0.16f), Random.value)
                                                      : Color.Lerp(new Color(0.86f, 0.80f, 0.42f), new Color(0.98f, 0.95f, 0.70f), Random.value);
                    chip.gravity = -10f; chip.aspect = Random.Range(0.16f, 0.30f);
                    holder.transform.position = mouth + new Vector3(0f, Random.Range(-0.28f, 0.28f), 0f) * side;
                    chip.speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) + 0.35f) * speed;
                    chip.life = Random.Range(0.45f, 0.85f); chip.size = Random.Range(0.12f, 0.30f); chip.turn = Random.Range(-900f, 900f);
                    chip.age = -Random.Range(0f, work * 0.65f);
                }
                chip.fade = drawn.color.a;
                list.Add(chip);
            }
            field.StartCoroutine(FlyChips(list, side));
        }

        // Medidas das lascas em casas (unit = lado da casa no mundo), y para cima.
        static IEnumerator FlyChips(List<Chip> list, float unit)
        {
            var alive = list.Count;
            while (alive > 0)
            {
                var dt = Time.deltaTime; alive = 0;
                foreach (var chip in list)
                {
                    if (chip.at == null) continue;
                    chip.age += dt;
                    if (chip.age < 0f) { alive++; continue; }            // ainda não saiu
                    if (chip.age >= chip.life) { Destroy(chip.at.gameObject); chip.at = null; continue; }
                    alive++;
                    chip.speed.y += chip.gravity * dt; chip.speed *= Mathf.Exp(-1.8f * dt);
                    chip.at.position += (Vector3)(chip.speed * dt * unit);
                    var k = chip.age / chip.life;
                    var size = chip.size * unit * (chip.grow > 0f ? 1f + chip.grow * k * 2f : 1f - 0.4f * k);
                    chip.at.localScale = Vector3.one;
                    var world = chip.at.lossyScale;
                    chip.at.localScale = new Vector3(size / Mathf.Max(0.0001f, Mathf.Abs(world.x)), size * chip.aspect / Mathf.Max(0.0001f, Mathf.Abs(world.y)), 1f);
                    chip.at.rotation = Quaternion.Euler(0f, 0f, chip.turn * chip.age);
                    var color = chip.drawn.color; color.a = chip.fade * (1f - Mathf.Clamp01((k - 0.5f) / 0.5f));
                    chip.drawn.color = color; chip.drawn.enabled = true;
                }
                yield return null;
            }
        }

        // ---- golpes

        void Update()
        {
            if (cell == null || cell.field == null) return;
            if (!grouped) GroupField();
            if (owner == null || owner.removed) return;
            var hit = cell.destroyIteration != 0;
            // só conta quando o marcador liga, e só se o bambu é o que está no topo da casa (cobertura por cima leva antes)
            if (hit && !marked && !removed && cell.GetSubSquare() == layer) owner.TakeHit();
            marked = hit;
            if (owner == this) Animate(Time.deltaTime);
        }

        void TakeHit()
        {
            if (removed || root == null || Time.time - lastHit < HitWindow) return;
            lastHit = Time.time;
            hits++;
            slideFrom = slide; sincePull = 0f;
            var last = hits >= Mathf.Max(1, bambooCells);
            BlockerSounds.Play(BlockerSounds.BambooGrind);
            SpitChips();
            // a casa da ponta fica livre já (a lógica não espera a animação; o bambu sai dela no começo do golpe)
            if (hits <= bambooCells)
            {
                var freed = members[hits - 1];
                if (freed != null && freed.cell != null) BlockerGoals.Collect(BlockerGoals.Bamboo, freed.cell.transform.position, middle);
                Free(freed);
            }
            if (last) { removed = true; StartCoroutine(Leave()); }
        }

        static void Free(BambooLayer member)
        {
            if (member == null || member.freed) return;
            member.freed = member.removed = true;
            if (member.cell != null && member.layer != null) member.cell.CompleteLayerRemoval(member.layer);
        }

        // O bambu anda até o número de golpes, treme enquanto é triturado; a máquina vibra e os dentes mordem e brilham.
        void Animate(float dt)
        {
            if (root == null) return;
            sincePull += dt;
            var u = Mathf.Clamp01(sincePull / Mathf.Max(0.05f, PullSeconds));
            var working = u < 1f;
            slide = Mathf.Lerp(slideFrom, Mathf.Min(hits, bambooCells), PullEase(u));
            var power = working ? Mathf.Sin(u * Mathf.PI) * 0.6f + 0.4f * (1f - u) : 0f;
            if (bamboo != null)
            {
                var tremble = working ? Mathf.Sin(Time.time * 95f) * BambooTremble * power : 0f;
                Lay(slide);
                bamboo.localPosition = new Vector3(0f, (tremble - BambooDrop) * side, 0f);
                bamboo.localRotation = Quaternion.Euler(0f, 0f, working ? Mathf.Sin(Time.time * 70f) * 0.5f * power : 0f);
            }
            if (machineRoot != null)
            {
                var shake = working ? MachineShake * power * side : 0f;
                machineRoot.localPosition = new Vector3(Mathf.Sin(Time.time * 83f) * shake, Mathf.Cos(Time.time * 117f) * shake, 0f);
                machineRoot.localRotation = Quaternion.Euler(0f, 0f, working ? Mathf.Sin(Time.time * 61f) * 2.2f * power : 0f);
            }
            if (teethView != null)
            {
                var bite = working ? Mathf.Sin(Time.time * 55f) * TeethBite * power : 0f;
                teethView.transform.localPosition = new Vector3((TeethCentre - Mathf.Abs(bite) * 0.5f) * side, 0f, -0.003f);
            }
            StepShine(dt, working);
        }

        void StepShine(float dt, bool working)
        {
            if (shineView == null || teethView == null) return;
            if (shineAge < 0f)
            {
                shineIn -= dt * (working ? 3f : 1f);     // trabalhando, brilha mais
                if (shineIn > 0f) return;
                shineIn = Random.Range(0.6f, 1.4f) * Mathf.Max(0.2f, ShineEvery);
                shineAge = 0f;
                var tip = TeethTips[Random.Range(0, TeethTips.Length)];
                shineAt = new Vector3((TeethCentre - TeethWidth * 0.30f) * side, tip * TeethFit * side, -0.004f);
                shineView.enabled = true;
            }
            shineAge += dt;
            var k = shineAge / Mathf.Max(0.05f, ShineSeconds);
            if (k >= 1f) { shineAge = -1f; shineView.enabled = false; return; }
            var grow = Mathf.Sin(k * Mathf.PI);
            var bounds = shineView.sprite.bounds.size.x;
            var size = ShineSize * side * (0.25f + 0.75f * grow) / Mathf.Max(0.0001f, bounds);
            shineView.transform.localPosition = shineAt;
            shineView.transform.localScale = new Vector3(size, size, 1f);
            shineView.transform.localRotation = Quaternion.Euler(0f, 0f, k * 70f);
            shineView.color = new Color(1f, 1f, 1f, grow);
        }

        // Último pedaço: a máquina termina de triturar, dá um pulo e some; a casa dela fica livre.
        IEnumerator Leave()
        {
            var field = cell.field;
            var visual = root; var machineView = machineRoot; var moving = bamboo;
            var from = slide - laid; float cells = bambooCells - laid, unit = side;      // a partir de como o bambu está arrumado agora
            root = null;
            if (field != null) field.StartCoroutine(Aftermath(visual, machineView, moving, from, cells, unit));
            else if (visual != null) Destroy(visual.gameObject);
            // esta camada é a da máquina e vai ser destruída junto: o resto corre no tabuleiro
            foreach (var member in members.ToArray()) Free(member);
            yield break;
        }

        static IEnumerator Aftermath(Transform visual, Transform machineView, Transform moving, float from, float cells, float unit)
        {
            var seconds = Mathf.Max(0.05f, PullSeconds);
            for (var t = 0f; t < seconds && visual != null; t += Time.deltaTime)
            {
                var u = t / seconds;
                var power = Mathf.Sin(u * Mathf.PI) * 0.6f + 0.4f * (1f - u);
                if (moving != null)
                    moving.localPosition = new Vector3(Mathf.Lerp(from, cells, PullEase(u)) * unit, (Mathf.Sin(Time.time * 95f) * BambooTremble * power - BambooDrop) * unit, 0f);
                if (machineView != null)
                {
                    var shake = MachineShake * power * unit;
                    machineView.localPosition = new Vector3(Mathf.Sin(Time.time * 83f) * shake, Mathf.Cos(Time.time * 117f) * shake, 0f);
                    machineView.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 61f) * 2.2f * power);
                }
                yield return null;
            }
            if (visual == null) yield break;
            BlockerSounds.Play(BlockerSounds.BambooDone);
            if (moving != null) moving.gameObject.SetActive(false);
            if (machineView != null)
            {
                machineView.localRotation = Quaternion.identity;
                var drawn = machineView.GetComponentsInChildren<SpriteRenderer>();
                var leave = Mathf.Max(0.05f, LeaveSeconds);
                for (var t = 0f; t < leave && machineView != null; t += Time.deltaTime)
                {
                    var u = t / leave;
                    // estufa e some
                    var size = u < 0.35f ? 1f + 0.18f * Mathf.Sin(u / 0.35f * Mathf.PI * 0.5f) : 1.18f * (1f - (u - 0.35f) / 0.65f);
                    machineView.localScale = new Vector3(size, size, 1f);
                    foreach (var one in drawn) if (one != null) one.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - u) * 2.5f));
                    yield return null;
                }
            }
            if (visual != null) Destroy(visual.gameObject);
        }

        void OnDestroy()
        {
            // fase reiniciada ou trocada com o bambu ainda no lugar
            if (root != null) Destroy(root.gameObject);
        }
    }
}
