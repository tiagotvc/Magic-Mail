// Abertura de um baú (bronze, prata ou ouro) por cima da tela: ele entra, treme, abre com um clarão e os prêmios saem em
// arco. SÓ MOSTRA: quem chama já creditou. Usa a peça "ChestPopup" do prefab Resources/UI/DailyRewardScreen e as figuras
// dele; a recompensa diária e as caixas da semana passam por aqui.
using System;
using System.Collections;
using System.Collections.Generic;
using RoyalAves.Effects;
using SweetSugar.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public static class ChestRewardPopup
    {
        /// Abre por cima de "parent" (uma tela cheia) uma cópia da peça, e a destrói no fim. Para telas sem a peça.
        public static IEnumerator PlayOver(Transform parent, ChestRarity rarity, List<DailyRewardState.Grant> grants)
        {
            var prefab = Resources.Load<GameObject>(DailyRewardScreen.ResourcePath);
            var art = prefab != null ? prefab.GetComponent<DailyRewardScreen>() : null;
            var source = prefab != null ? prefab.transform.Find("ChestPopup") : null;
            if (art == null || source == null || parent == null) yield break;
            var popup = (RectTransform)UnityEngine.Object.Instantiate(source.gameObject, parent, false).transform;
            popup.name = "ChestPopup";
            foreach (var t in popup.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = parent.gameObject.layer;
            foreach (var text in popup.GetComponentsInChildren<TMP_Text>(true)) ConfigScreen.ApplyShadow(text);
            yield return Play(popup, art, rarity, grants, null);
            if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
        }

        /// opened: chamado quando os prêmios já saíram e só falta o toque para fechar.
        public static IEnumerator Play(RectTransform popup, DailyRewardScreen art, ChestRarity rarity, List<DailyRewardState.Grant> grants, Action opened)
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var popupChest = popup.Find("Chest") as RectTransform;
            var popupImage = popupChest != null ? popupChest.GetComponent<Image>() : null;
            var popupGlow = popup.Find("Glow")?.GetComponent<UIMagicGlow>();
            var popupTitle = popup.Find("Title")?.GetComponent<TMP_Text>();
            var hint = popup.Find("Hint")?.GetComponent<TMP_Text>();
            var itemsRoot = popup.Find("Items") as RectTransform;
            var itemTemplate = popup.Find("Items/Item") as RectTransform;
            var popupGroup = popup.GetComponent<CanvasGroup>();
            if (popupGroup == null) popupGroup = popup.gameObject.AddComponent<CanvasGroup>();
            if (popupTitle != null)
                popupTitle.text = rarity == ChestRarity.Gold ? (pt ? "Baú de Ouro!" : "Gold Chest!") : rarity == ChestRarity.Silver ? (pt ? "Baú de Prata!" : "Silver Chest!") : (pt ? "Baú de Bronze!" : "Bronze Chest!");
            if (hint != null) { hint.text = pt ? "Toque para continuar" : "Tap to continue"; hint.gameObject.SetActive(false); }
            if (popupImage != null) { popupImage.sprite = art.ChestSprite(rarity, false); popupImage.preserveAspect = true; DailyRewardScreen.AddIconShadow(popupChest, 0.8f); }
            if (popupGlow != null) popupGlow.intensity = 0.35f;
            if (itemTemplate != null) itemTemplate.gameObject.SetActive(false);
            if (itemsRoot != null)
                for (var i = itemsRoot.childCount - 1; i >= 0; i--)
                    if (itemsRoot.GetChild(i) != itemTemplate) UnityEngine.Object.Destroy(itemsRoot.GetChild(i).gameObject);
            popup.gameObject.SetActive(true);
            popup.SetAsLastSibling();
            var tapped = false;
            var dim = popup.Find("Dim")?.GetComponent<Button>();
            UnityEngine.Events.UnityAction tap = () => tapped = true;
            if (dim != null) dim.onClick.AddListener(tap);

            // entra
            for (float e = 0f; e < 0.3f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.3f;
                popupGroup.alpha = p;
                if (popupChest != null) popupChest.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, DailyRewardScreen.BackOut(p));
                yield return null;
            }
            popupGroup.alpha = 1f;
            // antecipação: treme cada vez mais forte
            for (float e = 0f; e < 0.7f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.7f;
                if (popupChest != null) popupChest.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(e * 55f) * 7f * p);
                if (popupGlow != null) popupGlow.intensity = Mathf.Lerp(0.35f, 0.8f, p);
                yield return null;
            }
            // abre com estouro de luz
            var sounds = SoundBase.Instance;
            if (popupChest != null) popupChest.localRotation = Quaternion.identity;
            if (popupImage != null) popupImage.sprite = art.ChestSprite(rarity, true);
            if (sounds != null && sounds.star != null && sounds.star.Length > 0) sounds.PlayOneShot(sounds.star[sounds.star.Length - 1]);
            for (float e = 0f; e < 0.25f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.25f;
                if (popupChest != null) popupChest.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.18f);
                if (popupGlow != null) { popupGlow.intensity = 1f; popupGlow.transform.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.5f); }
                yield return null;
            }
            if (popupGlow != null) popupGlow.transform.localScale = Vector3.one;

            // prêmios saem do baú em arco e pousam em fila
            if (itemsRoot != null && itemTemplate != null)
            {
                const float spacing = 230f;
                var start = -(grants.Count - 1) * spacing * 0.5f;
                var origin = popupChest != null ? (Vector2)itemsRoot.InverseTransformPoint(popupChest.position) : Vector2.zero;
                for (var i = 0; i < grants.Count; i++)
                {
                    var g = grants[i];
                    var go = UnityEngine.Object.Instantiate(itemTemplate.gameObject, itemsRoot, false);
                    go.SetActive(true);
                    var rt = (RectTransform)go.transform;
                    var icon = go.transform.Find("Icon")?.GetComponent<Image>();
                    var text = go.transform.Find("Text")?.GetComponent<TMP_Text>();
                    if (icon != null) { icon.sprite = g.coins ? art.CoinSprite : art.IconFor(g.type); icon.preserveAspect = true; DailyRewardScreen.AddIconShadow(icon.rectTransform); }
                    if (text != null) { text.text = g.coins ? "+" + g.amount : g.minutes > 0 ? DailyRewardScreen.Minutes(g.minutes) : "x" + g.amount; ConfigScreen.ApplyShadow(text); }
                    if (sounds != null && sounds.swish != null && sounds.swish.Length > 0) sounds.PlayOneShot(sounds.swish[0]);
                    var target = new Vector2(start + i * spacing, 0f);
                    for (float e = 0f; e < 0.42f; e += Time.unscaledDeltaTime)
                    {
                        var p = e / 0.42f;
                        var q = 1f - (1f - p) * (1f - p);
                        rt.anchoredPosition = Vector2.Lerp(origin, target, q) + Vector2.up * Mathf.Sin(p * Mathf.PI) * 160f;
                        rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, q);
                        yield return null;
                    }
                    rt.anchoredPosition = target; rt.localScale = Vector3.one;
                    if (g.coins && sounds != null && sounds.cash != null) sounds.PlayOneShot(sounds.cash);
                }
            }
            if (hint != null) hint.gameObject.SetActive(true);
            opened?.Invoke();
            tapped = false;
            while (!tapped)
            {
                if (hint != null) hint.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                yield return null;
            }
            if (dim != null) dim.onClick.RemoveListener(tap);
            for (float e = 0f; e < 0.2f; e += Time.unscaledDeltaTime) { popupGroup.alpha = 1f - e / 0.2f; yield return null; }
            popup.gameObject.SetActive(false);
        }
    }
}
