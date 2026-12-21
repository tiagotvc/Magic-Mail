// Caixote colorido: o caixote de madeira nas cores das peças. Só quebra com combinação da cor encostada nele ou com
// power-up. Como o caixote comum, tem até 4 camadas, empilhando o mesmo bloco na casa: 1 = inteiro, 2 = uma tábua,
// 3 = duas tábuas, 4 = tábuas presas com ferro. Cada golpe tira a camada de cima.
//
// Um prefab por cor (tipos 33 a 37, na mesma ordem das poções). O golpe chega como no armário de poções: o prefab leva
// um SortingSignalCell desligado, que só repassa para cá com a casa de onde veio.
using System.Collections.Generic;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Gameplay
{
    /// Bloqueador que precisa saber de onde veio o golpe (a cor da combinação).
    public interface IColorHit { bool HandleHit(Square origin); }

    // Lembrança da casa: vale para a pilha inteira, para a mesma combinação (que encosta mais de uma vez) ou o mesmo
    // power-up não levarem duas camadas.
    sealed class ColorCrateMemory : MonoBehaviour
    {
        public readonly Dictionary<long, float> matches = new Dictionary<long, float>();
        public float nextSpecial;
    }

    [AddComponentMenu("Royal Aves/Caixote colorido")]
    [RequireComponent(typeof(Square), typeof(SpriteRenderer))]
    public sealed class ColorCrateLayer : MonoBehaviour, IColorHit
    {
        public const SquareTypes FirstType = (SquareTypes)33;
        public const int MaxLayers = 4;
        public static SquareTypes TypeOf(int kind) => (SquareTypes)((int)FirstType + kind);
        public static bool Is(SquareTypes type) => (int)type >= (int)FirstType && (int)type < (int)FirstType + PotionShelfLayer.KindNames.Length;

        /// Largura do caixote em relação à casa.
        public static float Fit = 0.95f;
        /// Tremida (segundos) e quanto ele amassa; a de cor errada é mais fraca.
        public static float ShakeSeconds = 0.22f, ShakeSquash = 0.055f;
        public static float SpecialGap = 0.2f;

        /// Tons das farpas de cada cor (escuro, claro, miolo), na ordem vermelho, amarelo, verde, azul, roxo.
        public static readonly Color[][] Tones =
        {
            new[] { new Color(0.55f, 0.02f, 0.05f), new Color(0.95f, 0.16f, 0.16f), new Color(1f, 0.55f, 0.50f) },
            new[] { new Color(0.80f, 0.55f, 0.00f), new Color(1f, 0.86f, 0.12f), new Color(1f, 0.96f, 0.60f) },
            new[] { new Color(0.08f, 0.42f, 0.02f), new Color(0.30f, 0.82f, 0.10f), new Color(0.70f, 0.98f, 0.52f) },
            new[] { new Color(0.03f, 0.26f, 0.66f), new Color(0.12f, 0.58f, 0.98f), new Color(0.58f, 0.82f, 1f) },
            new[] { new Color(0.36f, 0.05f, 0.55f), new Color(0.70f, 0.22f, 0.92f), new Color(0.88f, 0.62f, 1f) },
        };

        [Tooltip("0 vermelho, 1 amarelo, 2 verde, 3 azul, 4 roxo.")]
        [SerializeField] private int kind;
        [Tooltip("Estados do caixote: inteiro, uma tábua, duas tábuas, ferros.")]
        [SerializeField] private Sprite[] states;
        [Tooltip("A tábua que parte quando uma camada de tábua sai.")]
        [SerializeField] private Sprite plank;

        Square layer, cell;
        SpriteRenderer view;
        SoftShadow shadow;
        Vector3 restScale;
        float shakeAt = -10f, shakePower = 1f;

        public int Kind { get => kind; set => kind = value; }
        public Sprite[] States { get => states; set => states = value; }
        public Sprite PlankArt { get => plank; set => plank = value; }
        public SpriteRenderer View => view;

        void Start()
        {
            layer = GetComponent<Square>();
            cell = transform.parent != null ? transform.parent.GetComponent<Square>() : null;
            var marker = GetComponent<SpriteRenderer>();
            // cópias da animação de coleta não têm casa: ficam com o desenho próprio
            if (cell == null || cell.field == null || states == null || states.Length == 0 || states[0] == null) return;
            marker.enabled = false;
            var holder = new GameObject("Caixote") { layer = gameObject.layer };
            holder.transform.SetParent(transform, false);
            view = holder.AddComponent<SpriteRenderer>();
            view.sprite = states[0];
            view.sortingLayerID = marker.sortingLayerID; view.sortingOrder = marker.sortingOrder;
            var board = cell.field.transform.lossyScale;
            var parent = transform.lossyScale;
            var k = cell.field.squareWidth * Mathf.Abs(board.x) * Fit / Mathf.Max(0.0001f, states[0].bounds.size.x);
            restScale = new Vector3(k / Mathf.Max(0.0001f, Mathf.Abs(parent.x)), k / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
            holder.transform.localScale = restScale;
            shadow = SoftShadow.Under(view, marker.sortingOrder - 1);
        }

        // Quantos caixotes desta cor há na casa (a pilha).
        int Stack() => cell.subSquares.Count(s => s != null && s.type == layer.type);

        void LateUpdate()
        {
            if (view == null || cell == null) return;
            var top = cell.GetSubSquare() == layer;
            view.enabled = top;
            if (!top) return;
            var index = Mathf.Clamp(Stack(), 1, Mathf.Min(MaxLayers, states.Length)) - 1;
            if (states[index] != null) view.sprite = states[index];
            var u = (Time.time - shakeAt) / ShakeSeconds;
            var pulse = u >= 0f && u < 1f ? Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Exp(-u * 3f) * shakePower : 0f;
            view.transform.localScale = Vector3.Scale(restScale, new Vector3(1f + pulse * ShakeSquash * 0.8f, 1f - pulse * ShakeSquash, 1f));
            view.transform.localRotation = Quaternion.Euler(0f, 0f, pulse * 2.4f);
        }

        void Shake(float power) { shakeAt = Time.time; shakePower = power; }

        /// origin = casa da combinação ao lado; nulo ou a própria casa = power-up acertando em cheio.
        public bool HandleHit(Square origin)
        {
            var manager = LevelManager.THIS;
            if (cell == null || view == null || manager == null) return false;
            var memory = cell.GetComponent<ColorCrateMemory>();
            if (memory == null) memory = cell.gameObject.AddComponent<ColorCrateMemory>();
            if (origin == null || origin == cell)
            {
                if (Time.time < memory.nextSpecial) return false;
                memory.nextSpecial = Time.time + SpecialGap;
            }
            else
            {
                if (Mathf.Abs(cell.col - origin.col) + Mathf.Abs(cell.row - origin.row) != 1) return false;
                var item = origin.Item;
                if (item == null || item.currentType != ItemsTypes.NONE || item.explodedItem != null) return false;
                if (item.color != PotionShelfLayer.PieceColor[Mathf.Clamp(kind, 0, PotionShelfLayer.PieceColor.Length - 1)]) { Shake(0.7f); return false; }
                var key = item.combinationID != -1 ? (long)item.combinationID << 1 : ((long)manager.destLoopIterations << 32) | (uint)Time.frameCount;
                if (memory.matches.TryGetValue(key, out var when) && Time.time - when < 0.5f) return false;
                memory.matches[key] = Time.time;
            }
            TakeLayer();
            return true;
        }

        // Tira a camada de cima: ferros, tábua de cima, tábua de baixo ou o caixote.
        void TakeLayer()
        {
            var count = Mathf.Clamp(Stack(), 1, MaxLayers);
            var tones = Tones[Mathf.Clamp(kind, 0, Tones.Length - 1)];
            // o efeito precisa do desenho do estado que está saindo
            view.transform.localScale = restScale; view.transform.localRotation = Quaternion.identity;
            if (states[count - 1] != null) view.sprite = states[count - 1];
            var size = view.bounds.size; var centre = view.bounds.center;
            if (count >= 4)
            {
                BoxBreakEffect.Irons(view);
                WoodShards.Chips(view, centre, size.x, 8, 0.8f, tones);
            }
            else if (count > 1)
            {
                BlockerSounds.Play(BlockerSounds.CratePlank, 1f, 0.03f);
                var place = centre + Vector3.up * (BoxBreakEffect.PlankHeight(count) * size.y);
                if (plank != null)
                {
                    var width = BoxBreakEffect.PlankWidthOnCrate * size.x;
                    WoodShards.BreakPlank(view, plank, place, new Vector2(width, width * plank.bounds.size.y / plank.bounds.size.x), size.x, tones);
                }
            }
            else
            {
                BlockerSounds.Play(BlockerSounds.CrateBreak, 1f, 0.03f);
                WoodShards.BreakCrate(view, tones);
                BreakAccent.Play(cell.field, centre, size.x, gameObject.layer, tones);
            }
            view.enabled = false;
            if (shadow != null) Destroy(shadow.gameObject);
            // a camada de baixo, se houver, aparece tremendo
            var below = cell.subSquares.LastOrDefault(s => s != null && s != layer && s.type == layer.type);
            if (below != null) below.GetComponent<ColorCrateLayer>()?.Shake(1f);
            // era a última camada: o caixote conta para o objetivo
            else BlockerGoals.Collect(BlockerGoals.ColorCrates);
            cell.CompleteLayerRemoval(layer);
        }

        /// Passar o dedo: treme e solta umas farpas da cor dele.
        public void Touch()
        {
            if (view == null || Time.time - shakeAt < ShakeSeconds) return;
            Shake(1f);
            BlockerSounds.Play(BlockerSounds.CrateTouch, 0.8f, 0.12f);
            WoodShards.Chips(view, view.bounds.center, view.bounds.size.x, 4, 0.5f, Tones[Mathf.Clamp(kind, 0, Tones.Length - 1)]);
        }
    }
}
