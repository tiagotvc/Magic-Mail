// Ícone provisório da recompensa diária na tela inicial: o calendário (com o dia de hoje) logo abaixo do HUD de
// cima, à esquerda. Tem brilho e ponto vermelho quando há algo para pegar. Tocar abre a DailyRewardScreen.
// É colocado em tempo de execução dentro de Home/.../TopHud (some junto com o HUD fora da aba Home), sem mexer na
// cena. Posição e tamanho: DailyRewardSettings (homeIconOffset, homeIconSize). Troque a arte quando houver a final.
using SweetSugar.Scripts.System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RoyalAves.Effects;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Daily Reward Home Icon")]
    public sealed class DailyRewardHomeIcon : MonoBehaviour
    {
        const string IconName = "DailyRewardIcon";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var host = new GameObject("DailyRewardHomeIconInstaller") { hideFlags = HideFlags.HideInHierarchy };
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
                if (hud == null || hud.Find(IconName) != null) return;
                Create((RectTransform)hud);
            }
        }

        static void Create(RectTransform hud)
        {
            var prefab = Resources.Load<GameObject>(DailyRewardScreen.ResourcePath);
            var screen = prefab != null ? prefab.GetComponent<DailyRewardScreen>() : null;
            var settings = DailyRewardSettings.Instance;
            var size = settings.homeIconSize;

            var go = new GameObject(IconName, typeof(RectTransform)) { layer = hud.gameObject.layer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(hud, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = settings.homeIconOffset;
            rt.sizeDelta = new Vector2(size, size);

            var glow = Child("Glow", rt, size * 1.7f);
            var glowImage = glow.gameObject.AddComponent<Image>();
            glowImage.sprite = ChestOpenArt.Glow; glowImage.raycastTarget = false;
            glowImage.color = new Color(1f, 0.78f, 0.35f, 0.75f);

            var art = Child("Art", rt, size);
            var image = art.gameObject.AddComponent<Image>();
            image.sprite = screen != null ? screen.CalendarSprite : null;
            image.preserveAspect = true;
            if (image.sprite == null) image.color = new Color(0.55f, 0.2f, 0.75f, 1f);
            var shadow = art.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.15f, 0.03f, 0.12f, 0.45f);
            shadow.effectDistance = new Vector2(4f, -8f);

            var font = hud.GetComponentInChildren<TMP_Text>(true);
            var day = Text("Day", art, font, size * 0.38f, new Vector2(0f, -size * 0.12f), new Vector2(size * 0.8f, size * 0.45f));
            day.color = new Color32(92, 30, 120, 255);
            var label = Text("Label", rt, font, size * 0.17f, new Vector2(0f, -size * 0.55f), new Vector2(size * 1.4f, size * 0.25f));
            ConfigScreen.ApplyShadow(label);

            var dot = Child("Dot", rt, size * 0.24f);
            dot.anchoredPosition = new Vector2(size * 0.38f, size * 0.36f);
            var dotImage = dot.gameObject.AddComponent<Image>();
            dotImage.sprite = ChestOpenArt.Glow; dotImage.raycastTarget = false;
            dotImage.color = new Color(1f, 0.12f, 0.12f, 1f);
            var dotCore = Child("Core", dot, size * 0.15f);
            var core = dotCore.gameObject.AddComponent<Image>();
            core.color = new Color(0.95f, 0.1f, 0.12f, 1f); core.raycastTarget = false;
            core.sprite = MakeCircle();

            var hit = go.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);
            var button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None; button.targetGraphic = hit;
            button.onClick.AddListener(() =>
            {
                if (SweetSugar.Scripts.SoundBase.Instance != null) SweetSugar.Scripts.SoundBase.Instance.PlayOneShot(SweetSugar.Scripts.SoundBase.Instance.click);
                DailyRewardScreen.Open();
            });
            go.AddComponent<ButtonPopPress>();

            var icon = go.AddComponent<DailyRewardHomeIcon>();
            icon.art = art; icon.glow = glowImage; icon.dot = dot.gameObject; icon.day = day; icon.label = label;
            icon.Refresh();
        }

        RectTransform art;
        Image glow;
        GameObject dot;
        TMP_Text day, label;
        float nextRefresh;

        void OnEnable() { DailyRewardState.Changed += Refresh; }
        void OnDisable() { DailyRewardState.Changed -= Refresh; }

        void Refresh()
        {
            if (day == null) return;
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            day.text = DailyRewardState.Today.Day.ToString();
            label.text = pt ? "Diária" : "Daily";
            var has = DailyRewardState.HasSomething;
            dot.SetActive(has);
            glow.gameObject.SetActive(has);
        }

        void Update()
        {
            if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + 1f; DailyRewardState.Sync(); Refresh(); }
            var t = Time.unscaledTime;
            if (glow != null && glow.gameObject.activeSelf)
            {
                glow.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * 3f));
                var c = glow.color; c.a = 0.55f + 0.25f * Mathf.Sin(t * 3f); glow.color = c;
            }
            // com algo para pegar: balança de vez em quando chamando atenção
            if (art != null)
                art.localRotation = Quaternion.Euler(0f, 0f, dot != null && dot.activeSelf ? Mathf.Sin(t * 14f) * 6f * Mathf.Max(0f, Mathf.Sin(t * 1.3f) - 0.6f) * 2.5f : 0f);
        }

        static RectTransform Child(string name, Transform parent, float size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);
            return rt;
        }

        static TMP_Text Text(string name, Transform parent, TMP_Text like, float size, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            var text = go.AddComponent<TextMeshProUGUI>();
            if (like != null) text.font = like.font;
            text.fontSize = size; text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap; text.raycastTarget = false;
            text.color = Color.white;
            return text;
        }

        static Sprite circle;
        static Sprite MakeCircle()
        {
            if (circle != null) return circle;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01((1f - d) * 20f) * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            return circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
