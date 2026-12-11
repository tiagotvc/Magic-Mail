// Armário de poções (em camadas, colorido): 2x2 casas, sem peça embaixo, com três poções em cima e três embaixo. São
// 3 camadas, cada uma é um par (a de cima e a de baixo da mesma coluna): primeiro a esquerda, depois a direita e por
// último o meio. Só quebra com uma combinação da cor da poção encostada no armário, ou com power-up que acerte uma das
// casas. Depois do último par, o armário se desmonta e as quatro casas ficam livres.
//
// Cada poção tem a sua cor (slots: 0..2 em cima, 3..5 embaixo). Com um par de duas cores, a combinação quebra só a
// poção daquela cor, e a camada passa quando as duas saem. Hoje há um prefab por cor única (tipos 28 a 32); um desenho
// misto é um prefab novo com outro vetor de cores.
//
// Como o golpe chega (sem mexer no motor): o prefab leva um SortingSignalCell DESLIGADO. O motor já pergunta por esse
// componente antes de qualquer golpe (Square.DestroyBlock) e entrega a casa de onde o golpe veio; desligado, ele só
// repassa para cá. É o que permite saber a cor da combinação.
using System.Collections;
using System.Collections.Generic;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.System;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    [AddComponentMenu("Royal Aves/Armário de poções")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class PotionShelfLayer : MonoBehaviour, IColorHit
    {
        /// Tipos de bloco, um por cor, na ordem de KindNames (28 = vermelha ... 32 = roxa). Valores sem nome em
        /// SquareTypes: o motor carrega o prefab pelo número.
        public const SquareTypes FirstType = (SquareTypes)28;
        public static readonly string[] KindNames = { "vermelha", "amarela", "verde", "azul", "roxa" };
        /// Índice de cor da peça (item.color) que quebra cada poção: maçã, pedra amarela, trevo, livro e caldeirão.
        public static readonly int[] PieceColor = { 3, 2, 1, 4, 0 };
        public static SquareTypes TypeOf(int kind) => (SquareTypes)((int)FirstType + kind);
        public static bool Is(SquareTypes type) => (int)type >= (int)FirstType && (int)type < (int)FirstType + KindNames.Length;

        public const int Slots = 6, Pairs = 3;
        /// Ordem das camadas, pela coluna: esquerda, direita, meio.
        public static readonly int[] Order = { 0, 2, 1 };
        /// Armário em relação às casas que ocupa (1 = a largura delas) e altura da poção em relação ao armário.
        public static float Fit = 0.98f, PotionHeight = 0.30f;
        /// Onde as poções ficam, em fração da arte do armário (x da esquerda; y de cima, no pé da poção).
        public static readonly float[] SlotX = { 0.232f, 0.499f, 0.766f };
        public static readonly float[] ShelfY = { 0.478f, 0.925f };
        /// Estouro da poção: quanto ela infla antes de quebrar e por quanto tempo.
        public static float PopSeconds = 0.11f, PopSwell = 0.22f;
        /// Balanço das poções: ao toque e quando a cor da combinação não é a delas (graus e segundos).
        public static float TouchAngle = 9f, TouchSeconds = 0.6f, DenyAngle = 7f, DenySeconds = 0.35f, TouchStagger = 0.07f;
        /// Casas diferentes atingidas pelo mesmo power-up dentro deste tempo contam como um golpe só (segundos).
        public static float SpecialGap = 0.25f;

        [Tooltip("O armário vazio.")]
        [SerializeField] private Sprite cabinet;
        [Tooltip("As poções, na ordem: vermelha, amarela, verde, azul, roxa.")]
        [SerializeField] private Sprite[] potions;
        [Tooltip("Cor de cada poção (índice na lista acima): 0..2 em cima, 3..5 embaixo, da esquerda para a direita.")]
        [SerializeField] private int[] slots = new int[Slots];

        sealed class Bottle { public SpriteRenderer view; public SoftShadow shadow; public Vector3 foot, scale; public float height, rockAt = -10f, angle, seconds; public bool alive = true; }

        Square layer, cell;
        PotionShelfLayer owner;
        readonly List<PotionShelfLayer> members = new List<PotionShelfLayer>();
        readonly Bottle[] bottles = new Bottle[Slots];
        readonly HashSet<long> matches = new HashSet<long>();
        SpriteRenderer cabinetView;
        Transform root;
        LevelManager manager;
        LevelData data;
        AnimateItems barrier;
        float blockSide, nextSpecial;
        int broken;
        bool removed, grouped;

        public Sprite Cabinet { get => cabinet; set => cabinet = value; }
        public Sprite[] Potions { get => potions; set => potions = value; }
        public int[] SlotColors { get => slots; set => slots = value; }
        /// Desenho do móvel (do bloco inteiro), para o toque saber onde ele está.
        public SpriteRenderer View => owner != null ? owner.cabinetView : null;
        /// Pares já quebrados no armário (o bloco inteiro).
        public int PairsBroken => owner != null ? owner.broken : 0;

        void Start()
        {
            layer = GetComponent<Square>();
            GetComponent<SpriteRenderer>().enabled = false;      // quem desenha é o dono do bloco
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
        }

        // ---- montagem dos blocos 2x2 (como o arbusto: de cima para baixo, da esquerda para a direita)

        PotionShelfLayer At(FieldBoard field, int col, int row, SquareTypes type)
        {
            if (col < 0 || row < 0 || col >= field.fieldData.maxCols || row >= field.fieldData.maxRows) return null;
            var square = field.GetSquare(col, row);
            if (square == null || square.subSquares == null) return null;
            foreach (var sub in square.subSquares)
            {
                var shelf = sub != null && sub.type == type ? sub.GetComponent<PotionShelfLayer>() : null;
                if (shelf != null && !shelf.removed && !shelf.grouped) return shelf;
            }
            return null;
        }

        void GroupField()
        {
            var field = cell.field;
            var type = GetComponent<Square>().type;
            for (var row = 0; row < field.fieldData.maxRows; row++)
                for (var col = 0; col < field.fieldData.maxCols; col++)
                {
                    var first = At(field, col, row, type);
                    if (first == null) continue;
                    PotionShelfLayer right = At(field, col + 1, row, type), below = At(field, col, row + 1, type), across = At(field, col + 1, row + 1, type);
                    var group = right != null && below != null && across != null ? new[] { first, right, below, across } : new[] { first };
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
            manager = LevelManager.THIS; data = manager != null ? manager.levelData : null;
            var field = cell.field;
            Vector3 min = members[0].cell.transform.position, max = min;
            foreach (var member in members) { min = Vector3.Min(min, member.cell.transform.position); max = Vector3.Max(max, member.cell.transform.position); }
            var board = field.transform.lossyScale;
            blockSide = (members.Count > 1 ? 2f : 1f) * field.squareWidth * Mathf.Abs(board.x);
            var holder = new GameObject("Armário de poções") { layer = gameObject.layer };
            root = holder.transform;
            root.SetParent(field.transform, false);
            var centre = (min + max) * 0.5f; centre.z = cell.transform.position.z - 0.02f;
            root.position = centre;
            root.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(board.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(board.y)), 1f);
            var marker = GetComponent<SpriteRenderer>();

            if (cabinet == null) return;
            var size = cabinet.bounds.size;
            var k = blockSide * Fit / Mathf.Max(0.0001f, size.x);
            cabinetView = Part("Móvel", cabinet, marker, 0, k, Vector3.zero);
            SoftShadow.Under(cabinetView, marker.sortingOrder - 1);
            float wide = size.x * k, tall = size.y * k;
            for (var i = 0; i < Slots; i++)
            {
                var kind = Mathf.Clamp(slots != null && i < slots.Length ? slots[i] : 0, 0, KindNames.Length - 1);
                var art = potions != null && kind < potions.Length ? potions[kind] : null;
                if (art == null) continue;
                var bottle = new Bottle { height = PotionHeight * tall };
                var scale = bottle.height / Mathf.Max(0.0001f, art.bounds.size.y);
                bottle.foot = new Vector3((SlotX[i % 3] - 0.5f) * wide, (0.5f - ShelfY[i / 3]) * tall, -0.002f);
                bottle.view = Part("Poção " + (i + 1), art, marker, 2, scale, bottle.foot + Vector3.up * (bottle.height * 0.5f));
                bottle.scale = bottle.view.transform.localScale;
                bottle.shadow = SoftShadow.Under(bottle.view, marker.sortingOrder + 1);
                bottles[i] = bottle;
            }
        }

        SpriteRenderer Part(string label, Sprite sprite, SpriteRenderer like, int order, float scale, Vector3 at)
        {
            var holder = new GameObject(label) { layer = gameObject.layer };
            holder.transform.SetParent(root, false);
            holder.transform.localPosition = at;
            holder.transform.localScale = new Vector3(scale, scale, 1f);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            drawn.sortingLayerID = like.sortingLayerID; drawn.sortingOrder = like.sortingOrder + order;
            return drawn;
        }

        // ---- golpes

        void Update()
        {
            if (cell == null || cell.field == null) return;
            if (!grouped) GroupField();
            if (owner != this || removed) return;
            foreach (var bottle in bottles)
            {
                if (bottle == null || !bottle.alive || bottle.view == null) continue;
                var u = (Time.time - bottle.rockAt) / Mathf.Max(0.05f, bottle.seconds);
                var lean = u >= 0f && u < 1f ? Lean(u) * bottle.angle : 0f;
                var turn = Quaternion.Euler(0f, 0f, lean);
                bottle.view.transform.localRotation = turn;
                bottle.view.transform.localPosition = bottle.foot + turn * (Vector3.up * (bottle.height * 0.5f));
            }
        }

        /// Balanço no pé: idas e voltas que vão morrendo (u de 0 a 1; devolve de -1 a 1).
        public static float Lean(float u) => Mathf.Sin(u * Mathf.PI * 5f) * Mathf.Exp(-u * 3f);

        void Rock(int slot, float angle, float seconds, float delay)
        {
            var bottle = bottles[slot];
            if (bottle == null || !bottle.alive) return;
            bottle.angle = angle * (Random.value < 0.5f ? -1f : 1f); bottle.seconds = seconds; bottle.rockAt = Time.time + delay;
        }

        /// Chamado pelo motor (via SortingSignalCell desligado). origin = casa da combinação ao lado; nulo ou a própria
        /// casa = power-up acertando em cheio.
        public bool HandleHit(Square origin) => owner != null && !owner.removed && cell != null && owner.Hit(cell, origin);

        bool Hit(Square from, Square origin)
        {
            if (manager == null || manager.levelData != data || broken >= Pairs) return false;
            var column = Order[broken];
            var pair = new[] { column, column + 3 };
            var targets = new List<int>();
            if (origin == null || origin == from)
            {
                if (Time.time < nextSpecial) return false;
                nextSpecial = Time.time + SpecialGap;
                foreach (var slot in pair) if (bottles[slot] != null && bottles[slot].alive) targets.Add(slot);
            }
            else
            {
                if (Mathf.Abs(from.col - origin.col) + Mathf.Abs(from.row - origin.row) != 1) return false;
                var item = origin.Item;
                if (item == null || item.currentType != ItemsTypes.NONE || item.explodedItem != null) return false;
                // a mesma combinação encosta em mais de uma casa do armário: conta uma vez só
                var key = item.combinationID != -1 ? (long)item.combinationID << 1 : ((long)manager.destLoopIterations << 32) | (uint)Time.frameCount;
                if (!matches.Add(key)) return false;
                foreach (var slot in pair)
                    if (bottles[slot] != null && bottles[slot].alive && PieceColor[Mathf.Clamp(slots[slot], 0, PieceColor.Length - 1)] == item.color) targets.Add(slot);
                if (targets.Count == 0)
                {
                    // cor errada: as poções da vez sacodem, pedindo a cor delas
                    foreach (var slot in pair) Rock(slot, DenyAngle, DenySeconds, 0f);
                    return false;
                }
            }
            var field = cell.field;
            var unit = blockSide / (members.Count > 1 ? 2f : 1f);
            for (var i = 0; i < targets.Count; i++)
            {
                var bottle = bottles[targets[i]];
                bottle.alive = false;
                field.StartCoroutine(Pop(field, bottle, slots[targets[i]], unit, i * 0.05f));
                // cada poção conta para o objetivo, saindo quando estoura
                if (bottle.view != null) BlockerGoals.Collect(BlockerGoals.Potions, bottle.view.transform.position, bottle.view.sprite, i * 0.05f + PopSeconds);
            }
            var left = false;
            foreach (var slot in pair) left |= bottles[slot] != null && bottles[slot].alive;
            if (!left) broken++;
            if (broken >= Pairs) { removed = true; StartCoroutine(Leave(unit)); }
            return true;
        }

        // A poção infla um instante e estoura (corre no tabuleiro: continua mesmo se o armário sair).
        static IEnumerator Pop(FieldBoard field, Bottle bottle, int kind, float unit, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var view = bottle.view;
            for (var t = 0f; t < PopSeconds && view != null; t += Time.deltaTime)
            {
                var u = t / PopSeconds;
                view.transform.localScale = Vector3.Scale(bottle.scale, new Vector3(1f + PopSwell * u, 1f + PopSwell * 0.7f * u, 1f));
                yield return null;
            }
            if (view == null || field == null) yield break;
            view.transform.localScale = bottle.scale;
            PotionShatter.Burst(field, view, kind, unit);
            BlockerSounds.Play(BlockerSounds.PotionBreak);
            if (bottle.shadow != null) Destroy(bottle.shadow.gameObject);
            Destroy(view.gameObject);
        }

        // Último par: espera as poções estourarem, o móvel se desmonta e as casas ficam livres.
        IEnumerator Leave(float unit)
        {
            barrier = gameObject.AddComponent<AnimateItems>(); barrier.target = true; manager.animateItems.Add(barrier);
            yield return new WaitForSeconds(PopSeconds + 0.18f);
            RemoveBarrier();
            if (manager == null || manager.levelData != data || cell == null || cell.field == null) yield break;
            if (cabinetView != null)
            {
                PotionShatter.Cabinet(cell.field, cabinetView, unit);
                BlockerSounds.Play(BlockerSounds.CrateBreak, 0.8f);
                cabinetView.enabled = false;
            }
            if (root != null) { Destroy(root.gameObject); root = null; }
            // este objeto é uma das camadas e é destruído no meio do laço: tudo acontece no mesmo quadro
            foreach (var member in members.ToArray())
            {
                if (member == null) continue;
                member.removed = true;
                if (member.cell != null && member.layer != null) member.cell.CompleteLayerRemoval(member.layer);
            }
        }

        // ---- toque

        /// Passar o dedo: as poções balançam em fila, soltando bolhinhas.
        public void Touch()
        {
            var shelf = owner;
            if (shelf == null || shelf.removed || shelf.cell == null || shelf.root == null) return;
            foreach (var bottle in shelf.bottles)
                if (bottle != null && bottle.alive && Time.time - bottle.rockAt < bottle.seconds) return;
            var unit = shelf.blockSide / (shelf.members.Count > 1 ? 2f : 1f);
            for (var i = 0; i < Slots; i++)
            {
                var bottle = shelf.bottles[i];
                if (bottle == null || !bottle.alive) continue;
                shelf.Rock(i, TouchAngle, TouchSeconds, (i % 3) * TouchStagger);
                PotionShatter.Bubbles(shelf.cell.field, shelf.root.TransformPoint(bottle.foot + Vector3.up * bottle.height), unit, shelf.slots[i], gameObject.layer);
            }
            BlockerSounds.Play(BlockerSounds.PotionTouch, 0.8f, 0.2f);
        }

        void RemoveBarrier()
        {
            if (barrier == null) return;
            if (manager != null) manager.animateItems.Remove(barrier);
            Destroy(barrier);
            barrier = null;
        }

        void OnDestroy()
        {
            RemoveBarrier();
            // fase reiniciada ou trocada com o armário ainda no lugar
            if (root != null) Destroy(root.gameObject);
        }
    }
}
