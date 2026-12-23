// Console escondido para digitar códigos de trapaça no celular (CheatCodes). Abre com 7 toques rápidos no painel da
// tela de configurações (CheatTrigger, pendurado pelo ConfigScreen) ou com F8 no editor e em build de desenvolvimento.
// A interface é montada por código, sem prefab: um canvas por cima de tudo com fundo escuro, campo de texto, botão
// Aplicar, botão Fechar e a resposta do código.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public class CheatConsole : MonoBehaviour
    {
        static CheatConsole instance;

        TMP_InputField input;
        TMP_Text message;
        TMP_Text placeholder;
        static bool unlocked;          // senha já aceita nesta execução
        static int wrongTries;
        static float lockedUntil;      // Time.realtimeSinceStartup até quando a senha fica bloqueada
        GameObject root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;   // F8 só no editor e em build de desenvolvimento
            Ensure();
        }

        static CheatConsole Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("CheatConsole");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CheatConsole>();
            return instance;
        }

        public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

        public static void Show()
        {
            if (!CheatCodes.EnabledOnDevice && !Application.isEditor && !Debug.isDebugBuild) return;
            var console = Ensure();
            if (console.root == null) console.Build();
            console.root.SetActive(true);
            console.input.text = "";
            console.Mode();
            console.input.ActivateInputField();
        }

        public static void Hide()
        {
            if (instance != null && instance.root != null) instance.root.SetActive(false);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8)) { if (IsOpen) Hide(); else Show(); }
            if (IsOpen && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Submit();
        }

        void Submit()
        {
            if (input == null) return;
            var code = input.text;
            if (string.IsNullOrWhiteSpace(code)) return;
            if (!Unlocked) { Password(code); return; }
            var reply = CheatCodes.Apply(code);
            Debug.Log("[Correio Mágico] código \"" + code + "\": " + reply.Replace('\n', ' '));
            if (message != null) message.text = reply;   // a cena pode ter sido recarregada (FASE); o console sobrevive
            if (input != null) { input.text = ""; input.ActivateInputField(); }
        }

        // No editor a senha não é pedida; no aparelho só depois dela os códigos valem.
        static bool Unlocked => unlocked || Application.isEditor;

        /// Ajusta campo e mensagem para o passo atual: senha ou códigos.
        void Mode()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            var asking = !Unlocked;
            input.contentType = asking ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            input.ForceLabelUpdate();
            if (placeholder != null) placeholder.text = asking ? (pt ? "Senha" : "Password") : (pt ? "ex.: MOEDAS 5000" : "e.g.: COINS 5000");
            message.text = asking ? (pt ? "Digite a senha." : "Enter the password.") : CheatCodes.Help(pt);
            input.ActivateInputField();
        }

        void Password(string typed)
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            input.text = "";
            if (Time.realtimeSinceStartup < lockedUntil)
            {
                var wait = Mathf.CeilToInt(lockedUntil - Time.realtimeSinceStartup);
                message.text = pt ? "Bloqueado. Tente em " + wait + " s." : "Locked. Try again in " + wait + " s.";
                return;
            }
            if (CheatCodes.CheckPassword(typed))
            {
                unlocked = true; wrongTries = 0;
                Mode();
                return;
            }
            wrongTries++;
            if (wrongTries >= 5)
            {
                wrongTries = 0;
                lockedUntil = Time.realtimeSinceStartup + 60f;
                Hide();
                return;
            }
            message.text = pt ? "Senha incorreta." : "Wrong password.";
            input.ActivateInputField();
        }

        // ---------------------------------------------------------------------------------------------

        void Build()
        {
            var pt = LocalizedImage.Current == GameLanguage.Portuguese;
            root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform, false);

            var dim = Image("Dim", root.transform, new Color(0f, 0f, 0f, 0.82f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var panel = Image("Panel", root.transform, new Color(0.16f, 0.08f, 0.26f, 1f));
            Size(panel.rectTransform, 0.5f, 0.6f, 920f, 620f);

            var title = Label("Title", panel.transform, pt ? "CÓDIGOS" : "CODES", 54f, TextAlignmentOptions.Center);
            Size(title.rectTransform, 0.5f, 1f, 880f, 90f, -60f);

            var res = new TMP_DefaultControls.Resources();
            var field = TMP_DefaultControls.CreateInputField(res);
            field.name = "Input";
            field.transform.SetParent(panel.transform, false);
            input = field.GetComponent<TMP_InputField>();
            var fieldRt = (RectTransform)field.transform;
            Size(fieldRt, 0.5f, 1f, 820f, 110f, -190f);
            field.GetComponent<Image>().color = new Color(0.95f, 0.93f, 1f, 1f);
            input.textComponent.fontSize = 48f;
            input.textComponent.color = new Color(0.2f, 0.08f, 0.3f, 1f);
            input.textComponent.enableAutoSizing = false;
            if (input.placeholder is TMP_Text placeholder)
            {
                this.placeholder = placeholder;
                placeholder.text = pt ? "ex.: MOEDAS 5000" : "e.g.: COINS 5000";
                placeholder.fontSize = 44f;
            }
            input.characterLimit = 40;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.onSubmit.AddListener(_ => Submit());

            var apply = ButtonOf(panel.transform, "Apply", pt ? "APLICAR" : "APPLY", new Color(0.18f, 0.62f, 0.25f, 1f));
            Size((RectTransform)apply.transform, 0.5f, 1f, 400f, 100f, -330f, -230f);
            apply.onClick.AddListener(Submit);

            var close = ButtonOf(panel.transform, "Close", pt ? "FECHAR" : "CLOSE", new Color(0.6f, 0.16f, 0.2f, 1f));
            Size((RectTransform)close.transform, 0.5f, 1f, 400f, 100f, -330f, 230f);
            close.onClick.AddListener(Hide);

            message = Label("Message", panel.transform, "", 38f, TextAlignmentOptions.Top);
            Size(message.rectTransform, 0.5f, 1f, 840f, 200f, -510f);
        }

        static Image Image(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        static TMP_Text Label(string name, Transform parent, string text, float size, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = Color.white;
            label.raycastTarget = false;
            return label;
        }

        static Button ButtonOf(Transform parent, string name, string caption, Color color)
        {
            var image = Image(name, parent, color);
            var button = image.gameObject.AddComponent<Button>();
            var label = Label("Text", image.transform, caption, 42f, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            return button;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// Ancora em (ax, ay) do pai com o tamanho dado; y e x deslocam o centro a partir da âncora.
        static void Size(RectTransform rt, float ax, float ay, float w, float h, float y = 0f, float x = 0f)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
        }
    }

    /// 7 toques em menos de 3 s no objeto abrem o CheatConsole. O ConfigScreen pendura isto no painel dele.
    public class CheatTrigger : MonoBehaviour, IPointerClickHandler
    {
        const int Taps = 7;
        const float Window = 3f;
        int count;
        float first;

        public static void Attach(GameObject target)
        {
            if (target == null || target.GetComponent<CheatTrigger>() != null) return;
            var graphic = target.GetComponent<Graphic>();
            if (graphic == null) { var image = target.AddComponent<Image>(); image.color = Color.clear; graphic = image; }
            graphic.raycastTarget = true;
            target.AddComponent<CheatTrigger>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            var now = Time.unscaledTime;
            if (count == 0 || now - first > Window) { count = 0; first = now; }
            count++;
            if (count < Taps) return;
            count = 0;
            CheatConsole.Show();
        }
    }
}
