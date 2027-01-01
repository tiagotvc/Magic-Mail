// Desenho dos três modificadores (foguete, bomba e globo de luz), usado pela modal pré-jogo e pela de missão falha:
// figura, quantidade, escolhido, ilimitado e o cadeado de quem ainda não foi apresentado.
using System;
using RoyalAves.Effects;
using SweetSugar.Scripts.GUI.Boost;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public static class PreGameSlots
    {
        public static Sprite IconFor(PreGameModalView view, BoostType type)
        {
            if (type == BoostType.Packages) return view.bombIcon;
            if (type == BoostType.Stripes) return LineV2Entry.TryGetArt(out var frames, out _) && frames != null && frames.Length > 0 ? frames[0] : null;
            if (type == BoostType.Marmalade) return FireworkRocket.HasArt ? FireworkRocket.RestSprite : null;
            if (type == BoostType.MulticolorCandy) return CosmicOrb.Active ? CosmicOrb.Icon : ColorPotion.HasArt ? ColorPotion.RestSprite : null;
            return null;
        }

        /// Figura do modificador no botão, com o tamanho e a sombra dele.
        public static void SetIcon(PreGameModalView view, PreGameModalView.Slot slot, BoostType type)
        {
            if (slot.icon == null) return;
            slot.icon.sprite = IconFor(view, type);
            slot.icon.enabled = slot.icon.sprite != null;
            var size = type == BoostType.Stripes ? PreGameModal.LineIconSize : type == BoostType.Marmalade ? PreGameModal.RocketIconSize : type == BoostType.Packages ? PreGameModal.BombIconSize : PreGameModal.PotionIconSize;
            slot.icon.rectTransform.sizeDelta = new Vector2(size, size);
            if (slot.glass != null) return; // na bola de vidro o ícone não tem sombra
            var shadow = slot.icon.GetComponent<Shadow>();
            if (shadow == null) shadow = slot.icon.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = PreGameModal.IconShadowOffset; shadow.effectColor = PreGameModal.IconShadowColor; shadow.useGraphicAlpha = true;
        }

        /// Estado do botão. level = a fase que vai ser jogada; engineLocked = travado pelo motor; picked = escolhido pelo
        /// estoque (no ilimitado vale a escolha guardada em InfiniteBoosters).
        public static void Paint(PreGameModalView view, PreGameModalView.Slot slot, BoostType type, int level, bool engineLocked, bool picked, bool pt)
        {
            var early = !PowerUpUnlocks.IsUnlocked(type, level);   // ainda não foi apresentado: cadeado e a fase
            ShowLock(view, slot, early, PowerUpUnlocks.LevelOf(type), pt);
            var left = InfiniteBoosters.RemainingFor(type);
            var infinite = !early && left > TimeSpan.Zero;
            // o ilimitado entra na fase mesmo que o motor ainda trave o modificador, então aparece liberado
            var locked = early || !infinite && engineLocked;
            var selected = infinite ? InfiniteBoosters.IsChosen(type) : !locked && picked;
            var amount = PlayerPrefs.GetInt(type.ToString());

            SetBall(view, slot, selected, !locked && (infinite || amount > 0));
            if (slot.icon != null) slot.icon.color = locked ? new Color(0.45f, 0.45f, 0.45f, 0.75f) : Color.white;
            if (slot.check != null) slot.check.SetActive(!infinite && selected); // no ilimitado só o miolo verde: o ✓ cairia sobre a faixa
            if (slot.count != null) slot.count.SetActive(!infinite && !locked && !selected && amount > 0);
            if (slot.plus != null) slot.plus.SetActive(!infinite && !locked && !selected && amount <= 0);
            if (slot.countText != null) slot.countText.text = amount.ToString();
            if (slot.infinite != null) slot.infinite.SetActive(infinite);
            if (infinite && slot.timerText != null) slot.timerText.text = view.compactTimer ? ShortClock(left) : "<size=150%><color=#6BEA1E><b>∞</b></color></size>\n" + Clock(left);
        }

        /// Cor da bola: verde = ativo, roxo = tem e não ativou, cinza = não tem (na arte antiga só há ativo e não ativo).
        public static void SetBall(PreGameModalView view, PreGameModalView.Slot slot, bool selected, bool owned)
        {
            var empty = !selected && !owned && view.centerEmpty != null;
            if (slot.center != null) slot.center.sprite = selected ? view.centerSelected : empty ? view.centerEmpty : view.centerIdle;
            if (slot.glass != null) slot.glass.sprite = selected ? view.glassSelected : empty ? view.glassEmpty : view.glassIdle;
        }

        /// Tempo curto para a faixa do ilimitado: "2d 3h", "1h 3m" ou "12:50".
        public static string ShortClock(TimeSpan left) => left.TotalDays >= 1 ? $"{(int)left.TotalDays}d {left.Hours}h"
            : left.TotalHours >= 1 ? $"{left.Hours}h {left.Minutes}m" : $"{left.Minutes:00}:{left.Seconds:00}";

        public static string Clock(TimeSpan left) => left.TotalHours >= 1
            ? $"{(int)left.TotalHours}:{left.Minutes:00}:{left.Seconds:00}"
            : $"{left.Minutes:00}:{left.Seconds:00}";

        // Cadeado e "Fase N" por cima do modificador que ainda não foi apresentado.
        static void ShowLock(PreGameModalView view, PreGameModalView.Slot slot, bool show, int level, bool pt)
        {
            if (slot.button == null) return;
            var root = slot.button.transform.Find("Locked") as RectTransform;
            if (root == null)
            {
                if (!show || slot.countText == null) return;
                root = new GameObject("Locked", typeof(RectTransform)).GetComponent<RectTransform>();
                root.gameObject.layer = slot.button.gameObject.layer;
                root.SetParent(slot.button.transform, false);
                root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
                if (view.lockIcon != null)
                {
                    var mark = new GameObject("Padlock", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    mark.gameObject.layer = root.gameObject.layer;
                    mark.transform.SetParent(root, false);
                    mark.sprite = view.lockIcon; mark.preserveAspect = true; mark.raycastTarget = false;
                    mark.rectTransform.anchorMin = new Vector2(0.25f, 0.36f); mark.rectTransform.anchorMax = new Vector2(0.75f, 0.86f);
                    mark.rectTransform.offsetMin = mark.rectTransform.offsetMax = Vector2.zero;
                }
                var made = UnityEngine.Object.Instantiate(slot.countText, root, false);
                made.name = "Level"; made.gameObject.SetActive(true); made.raycastTarget = false;
                made.rectTransform.anchorMin = new Vector2(0.05f, 0.1f); made.rectTransform.anchorMax = new Vector2(0.95f, 0.36f);
                made.rectTransform.offsetMin = made.rectTransform.offsetMax = Vector2.zero;
                made.alignment = TextAlignmentOptions.Center; made.textWrappingMode = TextWrappingModes.NoWrap;
                made.enableAutoSizing = true; made.fontSizeMin = 14f; made.fontSizeMax = 40f;
            }
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            var label = root.Find("Level")?.GetComponent<TMP_Text>();
            if (label != null) label.text = (pt ? "Fase " : "Level ") + level;
        }
    }
}
