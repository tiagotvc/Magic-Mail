// Folhagem (cobertura de cima, "top layer"): tapete de folhas com flores que cobre a casa e esconde a peça. Fica ABAIXO
// do slime (se houver slime na mesma casa, o golpe é dele primeiro). Funciona como a grama: ocupa a casa de forma
// uniforme e emenda com as vizinhas, e a peça de baixo continua no jogo: o jogador não troca ela, mas ela combina se outra peça fechar a linha.
// Sai com um match na casa ou em um vizinho ortogonal, ou com um especial que acerte a casa.
// Não é o Arbusto (BushLayer), que é um bloqueador 2x2 de 5 golpes, nem o slime, que prende a peça.
//
// Vida: quando uma folhagem é mexida (golpe ou toque), ela solta folhas e pétalas, e todas as folhagens por perto
// balançam em onda a partir dela, como um bicho passando no mato.
//
// Como o golpe é percebido (igual ao slime e ao arbusto, sem mexer no motor): a camada deixa a peça entrar e sair, é
// marcada como "não destrutível" para o motor não aplicar a remoção genérica dele, e este script observa o marcador de
// golpe da casa (Square.destroyIteration).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [AddComponentMenu("Royal Aves/Folhagem")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class FoliageLayer : MonoBehaviour
    {
        /// Tipo do bloco. Provisório: vale 22, um valor ainda sem nome em SquareTypes. Por isso o prefab se chama "22".
        public const SquareTypes BlockType = (SquareTypes)22;

        /// Tamanho do desenho em relação à casa: o miolo cobre a casa e as pontas das folhas passam para as vizinhas.
        public static float Fit = 1.16f;
        /// Onda: velocidade (casas por segundo), alcance (casas), duração do balanço de cada folhagem, giro máximo
        /// (graus), empurrão para longe de quem mexeu (fração da casa) e o quanto ela amassa.
        public static float WaveSpeed = 9f, WaveReach = 7f, WaveSeconds = 0.75f, SwayAngle = 1.5f, SwayPush = 0.04f, SwaySquash = 0.10f;
        /// Força da onda de um toque (a do golpe é 1).
        public static float TouchWave = 0.6f;
        /// Folhas e pétalas soltas num golpe e num toque.
        public static int BreakLeaves = 14, BreakPetals = 4, TouchLeaves = 3;
        /// Estouro do desenho ao sair (segundos).
        public static float PopSeconds = 0.28f;
        /// Tamanho do desenho saindo, em u (0..1): encolhe um instante (o golpe) e estoura para fora.
        public static float PopScale(float u) => u < 0.2f ? 1f - 0.10f * Mathf.Sin(u / 0.2f * Mathf.PI) : 1f + 0.30f * Mathf.Sin((u - 0.2f) / 0.8f * Mathf.PI * 0.5f);
        public static readonly Color LeafDark = new Color(0.27f, 0.62f, 0.07f), LeafLight = new Color(0.62f, 0.90f, 0.20f);
        public static readonly Color PetalPurple = new Color(0.78f, 0.30f, 0.86f), PetalCream = new Color(1f, 0.93f, 0.70f);

        static readonly List<FoliageLayer> alive = new List<FoliageLayer>();

        /// Depois que a folhagem sai, o que está embaixo dela (peça, caixa, arbusto) fica protegido por este tempo: é o
        /// resto do mesmo golpe (a combinação ao lado quebra as peças um quadro depois e bate nos vizinhos; a explosão que
        /// acerta a casa mais de uma vez).
        public static float ShieldSeconds = 0.3f;
        static readonly Dictionary<Square, float> clearedAt = new Dictionary<Square, float>();

        /// A folhagem desta casa acabou de sair: o golpe atual não passa para a camada de baixo nem para a peça.
        public static bool Shields(Square square) =>
            square != null && clearedAt.TryGetValue(square, out var at) && Time.time - at >= 0f && Time.time - at < ShieldSeconds;

        /// A casa está coberta por folhagem: a peça de baixo não pode ser trocada pelo jogador (mas ainda combina se
        /// outra peça formar a linha com ela, e aí a folhagem sai).
        public static bool Covers(Square square)
        {
            if (square == null) return false;
            var top = square.GetSubSquare();
            var foliage = top != null ? top.GetComponent<FoliageLayer>() : null;
            return foliage != null && !foliage.removed;
        }

        /// Golpe numa peça desta casa: com folhagem por cima, o golpe é só dela (sai agora) e a peça fica. Devolve true
        /// se a peça deve ser poupada.
        public static bool ShieldItem(Square square)
        {
            if (square == null) return false;
            if (Shields(square)) return true;
            var top = square.GetSubSquare();
            var foliage = top != null ? top.GetComponent<FoliageLayer>() : null;
            if (foliage == null || !foliage.started || foliage.removed) return false;
            foliage.Clear();
            return true;
        }

        SpriteRenderer visual;
        Square layer, cell;
        Vector3 restScale, restPosition;
        Quaternion restRotation;
        float swayAt = -1f, swayStrength, side;
        Vector2 swayFrom;
        bool started, removed, marked;

        public static int CountCells(LevelData data) => data == null || data.fields == null ? 0 : data.fields.Sum(field =>
            field.levelSquares.Count(square => square.block == BlockType || square.obstacle == BlockType ||
                (square.blocks != null && square.blocks.Any(l => l.squareType == BlockType))));

        void Start()
        {
            layer = GetComponent<Square>();
            visual = GetComponent<SpriteRenderer>();
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
            FitToCell();
            restScale = transform.localScale;
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            started = true;
            alive.Add(this);
        }

        void FitToCell()
        {
            if (cell == null || cell.field == null || visual == null || visual.sprite == null) return;
            var board = cell.field.transform.lossyScale;
            var parent = transform.parent.lossyScale;
            var size = visual.sprite.bounds.size;
            if (size.x <= 0f || size.y <= 0f || Mathf.Approximately(parent.x, 0f) || Mathf.Approximately(parent.y, 0f)) return;
            side = cell.field.squareWidth * Mathf.Abs(board.x);
            transform.localScale = new Vector3(
                side * Fit / (size.x * Mathf.Abs(parent.x)),
                cell.field.squareHeight * Mathf.Abs(board.y) * Fit / (size.y * Mathf.Abs(parent.y)), 1f);
        }

        public static void ClearBesideMatch(IEnumerable<Square> matchSquares)
        {
            var matched = new HashSet<Square>(matchSquares);
            foreach (var origin in matched)
            {
                foreach (var neighbor in origin.GetAllNeghborsCross())
                {
                    if (matched.Contains(neighbor) || neighbor.IsItemLocked) continue;
                    var foliage = neighbor.GetSubSquare().GetComponent<FoliageLayer>();
                    if (foliage != null && foliage.started && !foliage.removed)
                        foliage.Clear();
                }
            }
        }

        void Update()
        {
            if (!started || removed || cell == null) return;
            var hit = cell.destroyIteration != 0;
            // só quem está no topo da casa leva o golpe (com slime por cima, o golpe é dele)
            if (hit && !marked && cell.hitLayer == layer) { Clear(); return; }
            marked = hit;
            StepSway();
        }

        /// Toque do jogador: não causa dano. Solta umas folhas e faz a onda passar pelas folhagens por perto.
        public void Rustle()
        {
            if (removed || !started || visual == null || cell == null || cell.field == null) return;
            BlockerSounds.Play(BlockerSounds.FoliageRustle, 0.8f, 0.12f);
            Shed(TouchLeaves, 0, 0.55f);
            Wave(cell.field, transform.position, TouchWave);
        }

        // Golpe: a folhagem se desfaz em folhas e pétalas, a peça de baixo aparece e a onda passa pelas outras.
        void Clear()
        {
            removed = true;
            alive.Remove(this);
            if (cell != null)
            {
                if (clearedAt.Count > 256) clearedAt.Clear();
                clearedAt[cell] = Time.time;
            }
            var manager = LevelManager.THIS;
            if (manager == null || manager.levelData == null) return;
            var sprite = visual.sprite;
            var counters = manager.levelData.TargetCounters.Where(counter =>
                counter.collectingAction == CollectingTypes.Destroy &&
                counter.extraObjects != null && counter.extraObjects.Contains(sprite)).ToArray();
            var field = cell.field;
            BlockerSounds.Play(BlockerSounds.FoliageBreak);
            Shed(BreakLeaves, BreakPetals, 1f);
            Wave(field, transform.position, 1f);
            if (field != null) field.StartCoroutine(Pop(Ghost(field)));
            // esta camada é destruída aqui: o resto corre no tabuleiro
            if (!cell.CompleteLayerRemoval(layer)) return;
            foreach (var counter in counters) counter.CountBroken();   // a meta da folhagem desce na hora, com o pulinho do ícone
            // As peças que a folhagem poupou continuam no lugar; se elas ficaram alinhadas (3 em linha), combinam quando a
            // proteção acaba, em vez de ficarem paradas formando um match no tabuleiro.
            var data = manager.levelData;
            manager.delayedCall(ShieldSeconds + 0.05f, () =>
            {
                if (LevelManager.THIS == manager && manager.levelData == data && manager.gameStatus == GameState.Playing)
                    manager.FindMatches();
            });
        }

        // Cópia do desenho, para estourar e sumir depois que a camada já saiu.
        SpriteRenderer Ghost(FieldBoard field)
        {
            RestorePose();
            var holder = new GameObject("Folhagem saindo") { layer = gameObject.layer };
            holder.transform.SetParent(field.transform, true);
            holder.transform.SetPositionAndRotation(transform.position, transform.rotation);
            holder.transform.localScale = Vector3.one;
            var parent = holder.transform.lossyScale; var own = transform.lossyScale;
            holder.transform.localScale = new Vector3(own.x / Mathf.Max(0.0001f, parent.x), own.y / Mathf.Max(0.0001f, parent.y), 1f);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = visual.sprite; drawn.color = visual.color;
            drawn.sortingLayerID = visual.sortingLayerID; drawn.sortingOrder = visual.sortingOrder;
            return drawn;
        }

        static IEnumerator Pop(SpriteRenderer ghost)
        {
            var from = ghost.transform.localScale;
            var seconds = Mathf.Max(0.05f, PopSeconds);
            for (var t = 0f; t < seconds && ghost != null; t += Time.deltaTime)
            {
                var u = t / seconds;
                ghost.transform.localScale = from * PopScale(u);
                ghost.color = new Color(1f, 1f, 1f, 1f - u * u);
                yield return null;
            }
            if (ghost != null) Destroy(ghost.gameObject);
        }

        // Folhas (e pétalas) saindo da casa para todos os lados, com mais força para cima, caindo devagar e virando no ar.
        void Shed(int leaves, int petals, float force)
        {
            var field = cell != null ? cell.field : null;
            if (field == null || side <= 0f) return;
            var bits = new List<BlockerBits.Bit>();
            var centre = transform.position; centre.z -= 0.05f;
            for (var i = 0; i < leaves + petals; i++)
            {
                var petal = i >= leaves;
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.2f, 3.8f) * force;
                var color = petal ? (Random.value < 0.5f ? PetalPurple : PetalCream) : Color.Lerp(LeafDark, LeafLight, Random.value);
                var at = centre + (Vector3)(Random.insideUnitCircle * 0.32f * side);
                var bit = BlockerBits.New(field, petal ? BlockerBits.PetalSprite : BlockerBits.LeafSprite, color, at, gameObject.layer);
                bit.speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.9f) * speed;
                bit.gravity = -6.5f; bit.flutter = Random.Range(0.4f, 1.1f);
                bit.life = Random.Range(0.6f, 1.05f); bit.size = petal ? Random.Range(0.10f, 0.15f) : Random.Range(0.16f, 0.30f);
                bit.aspect = petal ? 1f : 0.62f;
                bit.turn = Random.Range(0f, 360f); bit.spin = Random.Range(-420f, 420f);
                bit.age = -Random.Range(0f, 0.06f);
                bits.Add(bit);
            }
            // no golpe, um sopro macio de folhinhas miúdas
            for (var i = 0; force >= 1f && i < 5; i++)
            {
                var puff = BlockerBits.New(field, BlockerBits.DustSprite, new Color(0.80f, 0.95f, 0.55f, 0.45f), centre + (Vector3)(Random.insideUnitCircle * 0.25f * side), gameObject.layer, 1);
                puff.speed = Random.insideUnitCircle * 0.9f; puff.gravity = 0.3f; puff.grow = Random.Range(0.5f, 0.9f);
                puff.life = Random.Range(0.3f, 0.5f); puff.size = Random.Range(0.35f, 0.55f);
                bits.Add(puff);
            }
            BlockerBits.Fly(field, bits, side);
        }

        // ---- onda nas folhagens por perto

        /// A onda sai de "origin" (mundo) e chega a cada folhagem do tabuleiro com atraso e força conforme a distância.
        public static void Wave(FieldBoard field, Vector3 origin, float strength)
        {
            if (field == null) return;
            foreach (var foliage in alive)
            {
                if (foliage == null || foliage.removed || !foliage.started || foliage.cell == null || foliage.cell.field != field || foliage.side <= 0f) continue;
                Vector2 away = foliage.cell.transform.position - origin;
                var distance = away.magnitude / foliage.side;        // em casas
                if (distance > WaveReach) continue;
                var gain = strength * (1f - distance / Mathf.Max(0.5f, WaveReach)) / (1f + distance * 0.12f);
                // não corta uma onda mais forte que ainda está passando
                if (foliage.swayAt >= 0f && Time.time - foliage.swayAt < WaveSeconds * 0.5f && foliage.swayStrength > gain) continue;
                foliage.swayAt = Time.time + distance / Mathf.Max(0.5f, WaveSpeed);
                foliage.swayStrength = gain;
                foliage.swayFrom = distance > 0.05f ? away.normalized : Vector2.up;
            }
        }

        /// Pose do balanço para a força "wave" (com sinal): a folhagem NUNCA descobre a casa. Ela só cresce (incha para
        /// um lado e depois para o outro) e o empurrão fica dentro do que cresceu, então nenhuma borda recua.
        /// grow = quanto cresce em x e y (fração); reach = empurrão, em casas, para longe de quem mexeu.
        public static void SwayPose(float wave, out Vector2 grow, out float reach)
        {
            var swell = Mathf.Abs(wave) * SwaySquash;
            grow = wave > 0f ? new Vector2(swell, swell * 0.5f) : new Vector2(swell * 0.5f, swell);
            reach = Mathf.Sign(wave) * Mathf.Min(Mathf.Abs(wave) * SwayPush, Fit * Mathf.Min(grow.x, grow.y) * 0.5f);
        }

        /// Balanço em u (0..1) do tempo: vai e volta três vezes, morrendo.
        public static float SwayCurve(float u) => u <= 0f || u >= 1f ? 0f : Mathf.Sin(u * Mathf.PI * 3f) * Mathf.Exp(-u * 3.2f) * 1.6f;

        void StepSway()
        {
            if (swayAt < 0f) return;
            var u = (Time.time - swayAt) / Mathf.Max(0.05f, WaveSeconds);
            if (u < 0f) return;
            if (u >= 1f) { swayAt = -1f; RestorePose(); return; }
            var wave = SwayCurve(u) * swayStrength;
            SwayPose(wave, out var grow, out var reach);
            var push = (Vector3)(swayFrom * (reach * side));
            transform.position = transform.parent.TransformPoint(restPosition) + push;
            transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, -wave * SwayAngle * (swayFrom.x >= 0f ? 1f : -1f));
            transform.localScale = Vector3.Scale(restScale, new Vector3(1f + grow.x, 1f + grow.y, 1f));
        }

        void RestorePose()
        {
            if (!started) return;
            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
            transform.localScale = restScale;
        }

        void OnDisable()
        {
            swayAt = -1f;
            RestorePose();
        }

        void OnDestroy() => alive.Remove(this);
    }
}
