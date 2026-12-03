// Balão acima da barra de power-ups que explica quando um power-up trancado desbloqueia.
// Abre com um pulinho, fica alguns segundos e fecha sozinho (ou ao tocar nele).
using TMPro;
using UnityEngine;

namespace RoyalAves.UI
{
    [AddComponentMenu("Royal Aves/Balão de power-up trancado")]
    public sealed class BoosterLockPopup : MonoBehaviour
    {
        [Tooltip("O balão em si (fica desligado até alguém tocar num power-up trancado).")]
        [SerializeField] private RectTransform balloon;
        [SerializeField] private TMP_Text label;
        [Tooltip("Quantos segundos o balão fica aberto.")]
        [SerializeField] private float seconds = 2.5f;
        [Tooltip("Duração do pulinho de abrir e de fechar, em segundos.")]
        [SerializeField] private float popSeconds = 0.18f;

        float openedAt = -1f;

        void OnEnable() { Hide(); }

        public void Show(string text)
        {
            if (balloon == null) return;
            if (label != null) label.text = text;
            openedAt = Time.unscaledTime;
            balloon.gameObject.SetActive(true);
            balloon.localScale = Vector3.zero;
        }

        public void Hide()
        {
            openedAt = -1f;
            if (balloon != null) { balloon.localScale = Vector3.one; balloon.gameObject.SetActive(false); }
        }

        void Update()
        {
            if (openedAt < 0f || balloon == null) return;
            var age = Time.unscaledTime - openedAt;
            if (age >= seconds) { Hide(); return; }
            var pop = Mathf.Max(0.01f, popSeconds);
            float scale;
            if (age < pop) { var k = age / pop; scale = 1f + 0.12f * Mathf.Sin(k * Mathf.PI) - (1f - k) * (1f - k); }      // abre passando um pouco do tamanho
            else if (age > seconds - pop) scale = Mathf.Clamp01((seconds - age) / pop);
            else scale = 1f;
            balloon.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
