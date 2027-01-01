using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Effects
{
    // Passar o dedo (ou o mouse pressionado) por cima de um bloqueador: ele dá uma chacoalhada bem leve e solta
    // duas ou três lasquinhas do material. Só visual: não causa dano nem mexe na jogada.
    public static class BlockerTouchFeedback
    {
        /// Chave geral do feedback de toque nos bloqueadores.
        public static bool Enabled = true;
        static Square last;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            last = null;
            InputHandler.OnDown -= Touch; InputHandler.OnMove -= Touch; InputHandler.OnUp -= Release;
            InputHandler.OnDown += Touch; InputHandler.OnMove += Touch; InputHandler.OnUp += Release;
        }

        static void Release(Vector2 position) => last = null;

        static void Touch(Vector2 position)
        {
            if (!Enabled) return;
            var manager = LevelManager.THIS;
            if (manager == null || manager.gameStatus != GameState.Playing || manager.field == null || manager.field.squaresArray == null) return;
            Square cell = null, top = null;
            SpriteRenderer visual = null;
            foreach (var square in manager.field.squaresArray)
            {
                if (square == null || square.subSquares == null || square.subSquares.Count == 0) continue;
                var candidate = square.GetSubSquare();
                if (candidate == null || candidate == square || !IsBlocker(candidate.type)) continue;
                var renderer = candidate.GetComponent<SpriteRenderer>();
                if (renderer == null || !renderer.enabled)
                {
                    // quem desenha pode ser um filho (o vaso desliga o desenho da camada e desenha preso pelo pé)
                    renderer = null;
                    foreach (var child in candidate.GetComponentsInChildren<SpriteRenderer>())
                        if (child.enabled) { renderer = child; break; }
                }
                // o armário de poções desenha o bloco 2x2 inteiro num objeto à parte
                var cabinet = renderer == null ? candidate.GetComponent<PotionShelfLayer>() : null;
                if (cabinet != null) renderer = cabinet.View;
                if (renderer == null) continue;
                var bounds = renderer.bounds;
                if (position.x < bounds.min.x || position.x > bounds.max.x || position.y < bounds.min.y || position.y > bounds.max.y) continue;
                cell = square; top = candidate; visual = renderer;
                break;
            }
            // Um toque por entrada na casa: sair e voltar dispara de novo.
            if (cell == last) return;
            last = cell;
            if (cell == null) return;

            var at = new Vector3(position.x, position.y, visual.bounds.center.z);
            // Folhagem: solta folhas e balança em dominó pela coluna (ver FoliageLayer.Rustle).
            var foliage = top.GetComponent<FoliageLayer>();
            if (foliage != null) { foliage.Rustle(); return; }
            // Runa: a letra acende.
            var rune = top.GetComponent<RuneLayer>();
            if (rune != null) { rune.Touch(); return; }
            // Vaso: balança no pé.
            var vase = top.GetComponent<VaseLayer>();
            if (vase != null) { vase.Touch(); return; }
            // Colmeia: balança e uma abelhinha dá uma volta.
            var hive = top.GetComponent<HiveLayer>();
            if (hive != null) { hive.Touch(); return; }
            // Armário de poções: elas balançam em fila.
            var shelf = top.GetComponent<PotionShelfLayer>();
            if (shelf != null) { shelf.Touch(); return; }
            // Caixote colorido: treme e solta farpas da cor.
            var colorCrate = top.GetComponent<ColorCrateLayer>();
            if (colorCrate != null) { colorCrate.Touch(); return; }
            var parcel = top.GetComponent<ParcelStackLayer>();
            if (parcel != null)
            {
                if (parcel.IsFinishing) return;
                parcel.PlayHitReaction();
                if (BoxBreakEffect.Handles(visual)) BoxBreakEffect.Chips(visual, at);
                else if (BookBlockerArt.Is(visual)) Soft3DElementEffect.Burst(visual, BookBreakEffect.Light, 3, 0.45f);
                else Soft3DElementEffect.Burst(visual, ChipColor(top.type), 3, 0.45f);
                return;
            }
            if (top.GetComponent<BlockerTouchWobble>() == null) top.gameObject.AddComponent<BlockerTouchWobble>();
            Soft3DElementEffect.Burst(visual, ChipColor(top.type), 3, 0.45f);
        }

        static bool IsBlocker(SquareTypes type)
        {
            if (PotionShelfLayer.Is(type) || ColorCrateLayer.Is(type)) return true;
            switch (type)
            {
                case SquareTypes.SolidBlock:
                case SquareTypes.UndestrBlock:
                case SquareTypes.EnchantedStone:
                case SquareTypes.Inkwell:
                case SquareTypes.RoutePotions:
                case SquareTypes.BagOpenings:
                case FoliageLayer.BlockType:
                case VaseLayer.BlockType:
                case RuneLayer.BlockType:
                case HiveLayer.BlockType:
                case SquareTypes.SortingSignals:
                    return true;
                default:
                    // Cofre, escaninho e franqueadora têm animação própria; gelo, grama e corrente ficam sobre a peça.
                    return false;
            }
        }

        static Color ChipColor(SquareTypes type)
        {
            switch (type)
            {
                case SquareTypes.EnchantedStone:
                case SquareTypes.UndestrBlock: return new Color(0.62f, 0.63f, 0.72f);
                case SquareTypes.Inkwell: return new Color(0.24f, 0.28f, 0.55f);
                case SquareTypes.RoutePotions: return new Color(0.72f, 0.86f, 0.95f);
                case SquareTypes.BagOpenings: return new Color(0.62f, 0.42f, 0.24f);
                case SquareTypes.SortingSignals: return new Color(0.85f, 0.3f, 0.25f);
                default: return new Color(0.96f, 0.56f, 0.09f);
            }
        }
    }

    /// Chacoalhada curta e leve; devolve a pose exata e se remove ao terminar ou ao ser desativada.
    public sealed class BlockerTouchWobble : MonoBehaviour
    {
        const float Duration = 0.2f;
        Vector3 restScale;
        Quaternion restRotation;
        float elapsed;

        void Awake()
        {
            restScale = transform.localScale;
            restRotation = transform.localRotation;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / Duration);
            if (t >= 1f) { Destroy(this); return; }
            var pulse = Mathf.Sin(t * Mathf.PI * 2f) * Mathf.Exp(-t * 3f);
            transform.localScale = Vector3.Scale(restScale, new Vector3(1f + pulse * 0.04f, 1f - pulse * 0.05f, 1f));
            transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, pulse * 1.6f);
        }

        void OnDisable() => Restore();
        void OnDestroy() => Restore();

        void Restore()
        {
            transform.localScale = restScale;
            transform.localRotation = restRotation;
        }
    }
}
