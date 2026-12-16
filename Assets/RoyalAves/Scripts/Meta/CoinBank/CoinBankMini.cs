// Baú pequeno do Coin Bank em cima da modal de vitória (prefab Resources/UI/CoinBankMini). Na vitória as moedas da
// fase entram no cofre (CoinBankState.AddWin): o baú aparece num canto da janela, moedinhas voam até ele e o balão
// conta do valor antigo até o novo. Cheio, o balão mostra "CHEIO". Posição e tamanho: CoinBankSettings.
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    public sealed class CoinBankMini : MonoBehaviour
    {
        public const string ResourcePath = "UI/CoinBankMini";
        const string ObjectName = "CoinBankMini";

        /// Quando o baú aparece e quando as moedinhas saem (s depois da modal abrir), quantas são e quanto dura cada voo.
        public static float ShowAt = 0.9f, FlyAt = 1.5f, FlyGap = 0.08f, FlyTime = 0.55f;
        public static int Flyers = 7;

        /// Vitória: põe as moedas da fase no cofre e anima o baú pequeno na janela. "source" é de onde as moedinhas saem
        /// (a recompensa de moedas da modal); null = do meio da janela.
        public static void Play(RectTransform panel, RectTransform source)
        {
            if (panel == null) return;
            var before = CoinBankState.Balance;
            var added = CoinBankState.AddWin();
            var mini = panel.Find(ObjectName)?.GetComponent<CoinBankMini>();
            if (mini == null)
            {
                var prefab = Resources.Load<GameObject>(ResourcePath);
                if (prefab == null) return;
                var go = Instantiate(prefab, panel, false);
                go.name = ObjectName;
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = panel.gameObject.layer;
                mini = go.AddComponent<CoinBankMini>();
            }
            var settings = CoinBankSettings.Instance;
            var rt = (RectTransform)mini.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = settings.levelEndOffset;
            rt.SetAsLastSibling();
            mini.size = settings.levelEndSize / Mathf.Max(1f, rt.sizeDelta.x);
            mini.gameObject.SetActive(true);
            mini.StopAllCoroutines();
            mini.StartCoroutine(mini.Run(before, before + added, source));
        }

        float size = 1f;
        RectTransform body, balloon;
        TMP_Text value;
        Image coinIcon;

        void Awake()
        {
            body = transform.Find("Body") as RectTransform;
            balloon = transform.Find("Balloon") as RectTransform;
            value = transform.Find("Balloon/Value/Text")?.GetComponent<TMP_Text>();
            var coin = transform.Find("Balloon/Value/Coin");
            coinIcon = coin != null ? coin.GetComponent<Image>() : null;
        }

        void Show(int coins, bool full)
        {
            if (value == null) return;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            value.text = full ? (pt ? "CHEIO" : "FULL") : CoinBankState.Format(coins);
            if (coinIcon != null) coinIcon.gameObject.SetActive(!full);
        }

        IEnumerator Run(int from, int to, RectTransform source)
        {
            var capacity = CoinBankState.Capacity;
            Show(from, from >= capacity);
            transform.localScale = Vector3.zero;
            var clock = 0f;
            while (clock < ShowAt) { clock += Time.unscaledDeltaTime; yield return null; }
            // entra com um pulo
            for (float e = 0f; e < 0.35f; e += Time.unscaledDeltaTime)
            {
                var p = e / 0.35f;
                transform.localScale = Vector3.one * size * (p + Mathf.Sin(p * Mathf.PI) * 0.25f);
                yield return null;
            }
            transform.localScale = Vector3.one * size;
            clock += 0.35f;
            while (clock < FlyAt) { clock += Time.unscaledDeltaTime; yield return null; }

            if (to <= from)
            {
                // já estava cheio: só chama atenção
                yield return Bump(0.18f);
                yield break;
            }

            var layer = (RectTransform)transform.parent;
            var target = body != null ? body : (RectTransform)transform;
            var start = source != null && source.gameObject.activeInHierarchy ? source.position : layer.position;
            var sprite = coinIcon != null ? coinIcon.sprite : null;
            var list = new List<RectTransform>();
            for (var i = 0; i < Flyers && sprite != null; i++)
            {
                var go = new GameObject("Moeda do cofre", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.layer = gameObject.layer;
                var rt = (RectTransform)go.transform;
                rt.SetParent(layer, false);
                rt.sizeDelta = new Vector2(80f, 80f);
                var img = go.GetComponent<Image>(); img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
                go.SetActive(false);
                list.Add(rt);
            }
            var total = (list.Count - 1) * FlyGap + FlyTime;
            var lastArrival = -10f;
            for (float t = 0f; t < total + 0.35f; t += Time.unscaledDeltaTime)
            {
                var landed = 0;
                var end = target.position;
                for (var i = 0; i < list.Count; i++)
                {
                    var u = (t - i * FlyGap) / FlyTime;
                    if (u >= 1f) { landed++; lastArrival = Mathf.Max(lastArrival, i * FlyGap + FlyTime); }
                    var flying = u > 0f && u < 1f;
                    if (list[i].gameObject.activeSelf != flying) list[i].gameObject.SetActive(flying);
                    if (!flying) continue;
                    var e = u * u * (3f - 2f * u);
                    var span = (end - start).magnitude;
                    var mid = (start + end) * 0.5f + layer.up * span * 0.35f + layer.right * ((i % 2 == 0) ? 1f : -1f) * span * 0.12f;
                    list[i].position = Vector3.Lerp(Vector3.Lerp(start, mid, e), Vector3.Lerp(mid, end, e), e);
                    list[i].localScale = Vector3.one * Mathf.Lerp(1.1f, 0.6f, e) * Mathf.Clamp01(u * 6f);
                }
                // o balão conta até o valor novo conforme as moedinhas chegam; o baú pula a cada chegada
                var shown = from + Mathf.RoundToInt((to - from) * (landed / (float)Mathf.Max(1, list.Count)));
                Show(shown, list.Count > 0 && landed == list.Count && to >= capacity);
                var bump = lastArrival > 0f ? Mathf.Exp(-(t - lastArrival) * 12f) : 0f;
                if (body != null) body.localScale = Vector3.one * (1f + 0.2f * bump);
                yield return null;
            }
            foreach (var rt in list) if (rt != null) Destroy(rt.gameObject);
            if (body != null) body.localScale = Vector3.one;
            Show(to, to >= capacity);
            if (to >= capacity) yield return Bump(0.18f);
        }

        IEnumerator Bump(float amount)
        {
            if (balloon == null) yield break;
            for (float e = 0f; e < 0.3f; e += Time.unscaledDeltaTime)
            {
                balloon.localScale = Vector3.one * (1f + amount * Mathf.Sin(e / 0.3f * Mathf.PI));
                yield return null;
            }
            balloon.localScale = Vector3.one;
        }
    }
}
