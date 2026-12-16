// Ícone de evento do Coin Bank na tela inicial (prefab Resources/UI/CoinBankIcon): círculo roxo com o baú, as pilhas
// de moedas e a faixa com as moedas guardadas. De tempos em tempos as pilhas somem e as moedinhas caem de cima uma a
// uma, voltando a formar as pilhas no lugar. O baú tem brilho atrás. Tocar abre a CoinBankScreen.
// É colocado em tempo de execução dentro do TopHud da tela inicial (some junto com ele fora da aba Home), sem mexer na
// cena. Posição, tamanho e intervalo da animação: CoinBankSettings.
using System.Collections;
using System.Collections.Generic;
using SweetSugar.Scripts;
using SweetSugar.Scripts.System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Coin Bank Icon")]
    public sealed class CoinBankIcon : MonoBehaviour
    {
        public const string ResourcePath = "UI/CoinBankIcon";
        const string ObjectName = "CoinBankIcon";

        /// Duração da queda de cada moedinha (s), intervalo entre elas e quantas caem em cada pilha.
        public static float DropSeconds = 0.32f, DropGap = 0.07f;
        public static int DropsPerPile = 3;

        // ------------------------------------------------------------------------------------------ instalação

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var host = new GameObject("CoinBankIconInstaller") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            host.AddComponent<Installer>();
        }

        /// Procura o TopHud de tempos em tempos e coloca o ícone quando ele aparece (a cena pode recarregar).
        sealed class Installer : MonoBehaviour
        {
            float next;

            void Update()
            {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.5f;
                if (!HomeScreen.Exists || MenuReference.THIS == null) return;
                var home = MenuReference.THIS.transform.Find(HomeScreen.ObjectName);
                if (home == null) return;
                Transform hud = null;
                foreach (var t in home.GetComponentsInChildren<Transform>(true))
                    if (t.name == "TopHud") { hud = t; break; }
                if (hud == null || hud.Find(ObjectName) != null) return;
                var prefab = Resources.Load<GameObject>(ResourcePath);
                if (prefab == null) return;
                var icon = Instantiate(prefab, hud, false);
                icon.name = ObjectName;
                foreach (var t in icon.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = hud.gameObject.layer;
                var settings = CoinBankSettings.Instance;
                var rt = (RectTransform)icon.transform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;   // a partir do canto de baixo à esquerda do TopHud
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = settings.homeIconOffset;
                rt.localScale = Vector3.one * (settings.homeIconSize / Mathf.Max(1f, rt.sizeDelta.x));
            }
        }

        // ------------------------------------------------------------------------------------------ peças

        RectTransform body, drops;
        TMP_Text text;
        readonly List<(RectTransform rt, Vector3 scale)> piles = new List<(RectTransform, Vector3)>();
        [Tooltip("Moedinha que cai nas pilhas.")]
        [SerializeField] Sprite coin;
        float nextDrop;
        bool dropping;

        void Awake()
        {
            body = transform.Find("Body") as RectTransform;
            drops = transform.Find("Body/Drops") as RectTransform;
            text = transform.Find("Body/Ribbon/Text")?.GetComponent<TMP_Text>();
            if (text != null) ConfigScreen.ApplyShadow(text);
            foreach (var name in new[] { "CoinsBack", "CoinsRight", "CoinsFront" })
            {
                var rt = transform.Find("Body/" + name) as RectTransform;
                if (rt != null) piles.Add((rt, rt.localScale));
            }
            var button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(OnTap);
            CoinBankState.Changed += Refresh;
        }

        void OnDestroy() => CoinBankState.Changed -= Refresh;

        void OnEnable()
        {
            Refresh();
            dropping = false;
            foreach (var p in piles) p.rt.localScale = p.scale;
            nextDrop = Time.unscaledTime + 1.2f;
        }

        void Refresh()
        {
            if (text == null) return;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            text.text = CoinBankState.IsFull ? (pt ? "CHEIO" : "FULL") : CoinBankState.Format(CoinBankState.Balance);
        }

        void Update()
        {
            if (!dropping && Time.unscaledTime >= nextDrop) StartCoroutine(Drop());
        }

        void OnTap()
        {
            if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
            StartCoroutine(Pop());
            CoinBankScreen.Open();
        }

        IEnumerator Pop()
        {
            if (body == null) yield break;
            for (float e = 0f; e < 0.25f; e += Time.unscaledDeltaTime)
            {
                body.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(e / 0.25f * Mathf.PI));
                yield return null;
            }
            body.localScale = Vector3.one;
        }

        /// As pilhas somem e as moedinhas caem de cima, uma a uma; cada pilha volta com um pulinho quando a última dela chega.
        IEnumerator Drop()
        {
            dropping = true;
            var sprite = coin != null ? coin : PileCoinSprite();
            // as pilhas encolhem
            for (float e = 0f; e < 0.18f; e += Time.unscaledDeltaTime)
            {
                var k = 1f - e / 0.18f;
                foreach (var p in piles) p.rt.localScale = p.scale * k;
                yield return null;
            }
            foreach (var p in piles) p.rt.localScale = Vector3.zero;

            if (sprite != null && drops != null)
            {
                var items = new List<(RectTransform rt, Vector2 from, Vector2 to, float start, int pile, bool last)>();
                var n = 0;
                for (var i = 0; i < piles.Count; i++)
                    for (var c = 0; c < DropsPerPile; c++, n++)
                    {
                        var go = new GameObject("Moedinha", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                        go.layer = gameObject.layer;
                        var rt = (RectTransform)go.transform;
                        rt.SetParent(drops, false);
                        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                        rt.sizeDelta = new Vector2(30f, 28f);
                        var img = go.GetComponent<Image>(); img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
                        go.SetActive(false);
                        var to = piles[i].rt.anchoredPosition + Vector2.up * (6f * c);
                        var from = to + new Vector2(((c % 2 == 0) ? -1f : 1f) * 10f, 150f);
                        items.Add((rt, from, to, n * DropGap, i, c == DropsPerPile - 1));
                    }
                var landedPile = new float[piles.Count];
                for (var i = 0; i < landedPile.Length; i++) landedPile[i] = -1f;
                var total = (n - 1) * DropGap + DropSeconds;
                for (float t = 0f; t < total + 0.3f; t += Time.unscaledDeltaTime)
                {
                    foreach (var it in items)
                    {
                        var u = (t - it.start) / DropSeconds;
                        var falling = u > 0f && u < 1f;
                        if (it.rt.gameObject.activeSelf != falling) it.rt.gameObject.SetActive(falling);
                        if (u >= 1f && it.last && landedPile[it.pile] < 0f)
                        {
                            landedPile[it.pile] = t;
                        }
                        if (!falling) continue;
                        var e = u * u;   // cai acelerando
                        it.rt.anchoredPosition = Vector2.LerpUnclamped(it.from, it.to, e);
                        it.rt.localRotation = Quaternion.Euler(0f, 0f, (1f - u) * 90f * (it.from.x < it.to.x ? -1f : 1f));
                    }
                    // cada pilha volta inteira quando a última moedinha dela chega, com um pulinho
                    for (var i = 0; i < piles.Count; i++)
                    {
                        if (landedPile[i] < 0f) continue;
                        var k = Mathf.Clamp01((t - landedPile[i]) / 0.22f);
                        piles[i].rt.localScale = piles[i].scale * (k + Mathf.Sin(k * Mathf.PI) * 0.25f);
                    }
                    yield return null;
                }
                foreach (var it in items) if (it.rt != null) Destroy(it.rt.gameObject);
            }
            foreach (var p in piles) p.rt.localScale = p.scale;
            nextDrop = Time.unscaledTime + CoinBankSettings.Instance.idleEvery;
            dropping = false;
        }

        Sprite PileCoinSprite()
        {
            var front = transform.Find("Body/CoinsFront")?.GetComponent<Image>();
            return front != null ? front.sprite : null;
        }
    }
}
