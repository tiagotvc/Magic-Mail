using System;
using System.Collections;
using SweetSugar.Scripts;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    /// Moedinhas que saem de um ponto da tela e sobem até o ícone de moedas da HUD (mesma curva da tela inicial).
    /// O contador da HUD se atualiza sozinho (HomeScreen); aqui só sobem as moedas, com o pulinho do ícone e o som.
    public static class CoinFlight
    {
        /// Ícone de moedas da HUD da tela inicial (ou null se ela não existir na cena).
        public static RectTransform HudTarget()
        {
            var home = UnityEngine.Object.FindAnyObjectByType<HomeScreen>();
            return home != null ? home.CoinTarget : null;
        }

        public static void Play(MonoBehaviour runner, Vector3 fromWorld, RectTransform layer, RectTransform target, Sprite sprite, int count = 5,
                                float flightSeconds = 0.75f)
        {
            if (runner == null || layer == null || target == null) return;
            runner.StartCoroutine(Run(runner, fromWorld, layer, target, sprite, count, flightSeconds));
        }

        static IEnumerator Run(MonoBehaviour runner, Vector3 from, RectTransform layer, RectTransform target, Sprite sprite, int count, float seconds)
        {
            var toLayer = layer.lossyScale.x > 0f ? target.lossyScale.x / layer.lossyScale.x : 1f;
            var size = target.rect.size * toLayer * 0.8f;
            var iconScale = target.localScale;
            var landed = 0;
            for (var i = 0; i < count; i++)
            {
                var spread = new Vector3(UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(-30f, 50f), 0f) * layer.lossyScale.x;
                runner.StartCoroutine(Fly(runner, sprite, size, layer, from + spread, target, i * 0.07f, seconds, () =>
                {
                    landed++;
                    if (landed % 2 == 1 && SoundBase.Instance != null && SoundBase.Instance.cash != null)
                        SoundBase.Instance.PlayOneShot(SoundBase.Instance.cash);
                    if (target != null) runner.StartCoroutine(Bump(target, iconScale));
                }));
            }
            while (landed < count) yield return null;
            if (target != null) target.localScale = iconScale;
        }

        static IEnumerator Fly(MonoBehaviour runner, Sprite sprite, Vector2 size, RectTransform layer, Vector3 from, RectTransform target, float delay, float seconds, Action landed)
        {
            yield return new WaitForSecondsRealtime(delay);
            var coin = new GameObject("Moeda voando", typeof(RectTransform), typeof(Image)) { layer = layer.gameObject.layer };
            var rect = (RectTransform)coin.transform;
            rect.SetParent(layer, false);
            rect.SetAsLastSibling();
            rect.sizeDelta = size;
            var image = coin.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            rect.position = from;
            var control = from + new Vector3(UnityEngine.Random.Range(-220f, 220f), 260f, 0f) * layer.lossyScale.x;
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                if (target == null) break;
                var e = t * t;
                rect.position = Vector3.Lerp(Vector3.Lerp(from, control, e), Vector3.Lerp(control, target.position, e), e);
                rect.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.8f, e);
                yield return null;
            }
            UnityEngine.Object.Destroy(coin);
            landed?.Invoke();
        }

        static IEnumerator Bump(Transform icon, Vector3 baseScale)
        {
            for (var t = 0f; t < 0.16f && icon != null; t += Time.unscaledDeltaTime)
            {
                icon.localScale = baseScale * (1f + 0.18f * Mathf.Sin(t / 0.16f * Mathf.PI));
                yield return null;
            }
            if (icon != null) icon.localScale = baseScale;
        }
    }
}
