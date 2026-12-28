// Modal "Brasão da Equipe": grade de emblemas (EmblemCatalog) em rolagem, com a borda da liga escolhida.
// Abre pelo botão Procurar da aba Criar (TeamsScreen). Tocar num emblema só marca; "Selecionar" confirma e fecha,
// o X e o fundo escuro fecham sem mudar nada. Montada pelo TeamsScreenBuilder (menu Royal Magic > Tela de equipes).
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Emblem Picker Modal")]
    public sealed class EmblemPickerModal : MonoBehaviour
    {
        [SerializeField] Button dim;
        [SerializeField] Button closeButton;
        [SerializeField] Button selectButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text selectText;
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform viewport;
        [SerializeField] RectTransform content;
        [Tooltip("Molde de uma casa da grade (fica desligado dentro do Content).")]
        [SerializeField] Button cellTemplate;

        [Header("Medidas (em unidades da arte do modal, 1037 de largura)")]
        [SerializeField] float viewWidth = 800f;
        [SerializeField] Vector2 cellSize = new Vector2(171f, 150f);
        [Tooltip("Distância entre os centros de duas linhas.")]
        [SerializeField] float rowPitch = 196f;
        [Tooltip("Do topo da área de rolagem até o centro da primeira linha (e do último até o fim).")]
        [SerializeField] float edge = 98f;
        [Tooltip("Centro de cada coluna, a partir da esquerda da área de rolagem.")]
        [SerializeField] float[] columnCenters = { 115f, 302f, 491f, 679f };
        [SerializeField] float selectedScale = 1.1f;
        [SerializeField] Color selectedGlow = new Color(1f, 1f, 1f, 0.9f);

        readonly List<Image> cells = new List<Image>();
        int selected, current;
        bool solar = true, wired;
        float laidOutWidth = -1f;
        Action<int> picked;

        public bool IsOpen => gameObject.activeSelf;

        /// Abre com o emblema atual marcado. onPicked recebe o índice quando o jogador confirma.
        public void Open(int currentEmblem, bool solarLeague, Action<int> onPicked)
        {
            Wire();
            solar = solarLeague;
            picked = onPicked;
            current = selected = EmblemCatalog.Wrap(currentEmblem);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            ApplyTexts();
            BuildCells();
            Layout(true);
            Paint();
            ScrollTo(selected);
        }

        public void Close()
        {
            picked = null;
            gameObject.SetActive(false);
        }

        void Wire()
        {
            if (wired) return;
            wired = true;
            if (dim != null) dim.onClick.AddListener(Close);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (selectButton != null) selectButton.onClick.AddListener(Confirm);
            if (cellTemplate != null) cellTemplate.gameObject.SetActive(false);
        }

        void Confirm()
        {
            var callback = picked;
            Close();
            callback?.Invoke(selected);
        }

        void ApplyTexts()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            if (titleText != null) titleText.text = pt ? "Brasão da Equipe" : "Team Emblem";
            if (selectText != null) selectText.text = pt ? "Selecionar" : "Select";
        }

        void BuildCells()
        {
            if (cells.Count > 0 || cellTemplate == null || content == null) return;
            for (var i = 0; i < EmblemCatalog.Count; i++)
            {
                var index = i;
                var cell = Instantiate(cellTemplate, content);
                cell.gameObject.name = "Emblem " + i;
                cell.gameObject.SetActive(true);
                cell.onClick.AddListener(() => { selected = index; Paint(); });
                var image = cell.GetComponent<Image>();
                cells.Add(image);
            }
        }

        void LateUpdate()
        {
            if (viewport != null && Mathf.Abs(viewport.rect.width - laidOutWidth) > 0.5f) Layout(false);
        }

        float Scale => viewport != null && viewWidth > 0f ? viewport.rect.width / viewWidth : 1f;

        float ContentHeight => (edge * 2f + rowPitch * (RowCount - 1)) * Scale;
        static int RowCount => (EmblemCatalog.Count + EmblemCatalog.Columns - 1) / EmblemCatalog.Columns;

        void Layout(bool force)
        {
            if (viewport == null || content == null) return;
            laidOutWidth = viewport.rect.width;
            var k = Scale;
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = force ? new Vector2(0f, content.anchoredPosition.y) : content.anchoredPosition;
            content.sizeDelta = new Vector2(0f, ContentHeight);
            for (var i = 0; i < cells.Count; i++)
            {
                var rt = cells[i].rectTransform;
                var column = i % EmblemCatalog.Columns;
                var row = i / EmblemCatalog.Columns;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                var x = columnCenters[Mathf.Min(column, columnCenters.Length - 1)] * k;
                rt.anchoredPosition = new Vector2(x, -(edge + row * rowPitch) * k);
                rt.sizeDelta = cellSize * k;
            }
        }

        void Paint()
        {
            for (var i = 0; i < cells.Count; i++)
            {
                var image = cells[i];
                image.sprite = EmblemCatalog.Get(i, solar);
                image.enabled = image.sprite != null;
                var on = i == selected;
                image.rectTransform.localScale = on ? Vector3.one * selectedScale : Vector3.one;
                var glow = image.GetComponent<Outline>();
                if (on)
                {
                    if (glow == null) glow = image.gameObject.AddComponent<Outline>();
                    glow.effectColor = selectedGlow;
                    glow.effectDistance = new Vector2(4f, 4f);
                    glow.useGraphicAlpha = true;
                    glow.enabled = true;
                    image.transform.SetAsLastSibling();   // a casa marcada fica por cima das vizinhas
                }
                else if (glow != null) glow.enabled = false;
            }
        }

        void ScrollTo(int index)
        {
            if (scroll == null || viewport == null) return;
            Canvas.ForceUpdateCanvases();
            var k = Scale;
            var rowY = (edge + (index / EmblemCatalog.Columns) * rowPitch) * k;
            var overflow = ContentHeight - viewport.rect.height;
            if (overflow <= 0f) { scroll.verticalNormalizedPosition = 1f; return; }
            var top = Mathf.Clamp(rowY - viewport.rect.height * 0.5f, 0f, overflow);
            scroll.verticalNormalizedPosition = 1f - top / overflow;
        }
    }
}
