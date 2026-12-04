// Abertura do jogo: tela da empresa (Oak House Games) -> tela de carregamento -> jogo.
//
// A primeira cena do build ("main", do motor) continua sendo carregada, porque é ela que cria o som, a música, o idioma
// e a hora do servidor. A antiga tela de título dela (botão Play) não é mais usada: a arte da empresa cobre tudo e, em
// seguida, a mesma tela de carregamento que o Play abria é ligada e o jogo é carregado sozinho. A única parada possível
// é o aviso de privacidade do primeiro acesso.
// A arte é carregada por nome: Resources/Brand/company-screen.
using System.Collections;
using SweetSugar.Scripts.MapScripts.StaticMap.Editor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class CompanySplash : MonoBehaviour
    {
        const string ArtPath = "Brand/company-screen";
        const string TitleScene = "main";
        const string ConsentKey = "npa";     // gravado pelo aviso de privacidade do motor; -1/ausente = ainda sem resposta
        const float HoldSeconds = 2.2f;      // tempo com a arte da empresa parada
        const float FadeSeconds = 0.4f;      // esmaecimento da arte para o carregamento
        const float LoadingSeconds = 1.8f;   // tempo mínimo da tela de carregamento, para não piscar

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { SceneManager.sceneLoaded -= OnSceneLoaded; }

        // Depois do Awake da primeira cena e antes do Start dela: nenhum quadro é desenhado sem a tela da empresa.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (SceneManager.GetActiveScene().name != TitleScene) return; // abrindo outra cena no editor, não aparece
            Open(Resources.Load<Texture2D>(ArtPath));
        }

        // Se algo do motor voltar para a cena de título durante o jogo, segue direto para o carregamento.
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == TitleScene && mode == LoadSceneMode.Single) Open(null);
        }

        static void Open(Texture2D art)
        {
            var root = new GameObject("CompanySplash", typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            if (art != null)
            {
                var image = new GameObject("Arte", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
                image.transform.SetParent(root.transform, false);
                image.GetComponent<RawImage>().texture = art;
                var fitter = image.GetComponent<AspectRatioFitter>(); // cobre a tela inteira em qualquer proporção
                fitter.aspectRatio = (float)art.width / art.height;
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }
            root.AddComponent<CompanySplash>().hasArt = art != null;
        }

        bool hasArt;

        static bool NeedsConsent() => PlayerPrefs.GetInt(ConsentKey, -1) == -1 && Resources.Load<GameObject>("GDPR") != null;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            var group = GetComponent<CanvasGroup>();
            if (!hasArt) SetVisible(group, 0f);
            HidePlayButtons();
            // o primeiro quadro costuma ser longo (carregamento); o tempo só conta a partir dele
            yield return null;
            if (hasArt) yield return new WaitForSecondsRealtime(HoldSeconds);

            if (NeedsConsent())
            {
                // primeiro acesso: tira a arte da frente até o jogador responder ao aviso de privacidade
                SetVisible(group, 0f);
                while (NeedsConsent()) yield return null;
            }

            ShowTitleLoading();
            for (var t = 0f; t < FadeSeconds && group.alpha > 0f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / FadeSeconds;
                yield return null;
            }
            SetVisible(group, 0f);

            yield return new WaitForSecondsRealtime(LoadingSeconds);
            var switcher = Resources.Load<MapSwitcher>("Scriptable/MapSwitcher");
            SceneManager.LoadScene(switcher != null ? switcher.GetSceneName() : "game");
            Destroy(gameObject);
        }

        // Os botões Play da antiga tela de título (um por orientação).
        static void HidePlayButtons()
        {
            foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
                if (button.name == "Play") button.gameObject.SetActive(false);
        }

        // Liga a tela de carregamento que o botão Play abria (o objeto que ele ativava), na orientação em uso.
        static void ShowTitleLoading()
        {
            foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                if (button.name != "Play" || button.transform.parent == null) continue;
                if (!button.transform.parent.gameObject.activeInHierarchy) continue;
                for (var i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                    if (button.onClick.GetPersistentMethodName(i) == "SetActive" && button.onClick.GetPersistentTarget(i) is GameObject loading)
                        loading.SetActive(true);
            }
        }

        static void SetVisible(CanvasGroup group, float alpha)
        {
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0f;
        }
    }
}
