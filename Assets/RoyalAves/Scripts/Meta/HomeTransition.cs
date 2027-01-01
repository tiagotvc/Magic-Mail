// Volta da fase (vencida, perdida ou abandonada) para a tela inicial sem a tela de "Loading" do pacote original: a imagem escurece, a cena é
// recarregada por trás (o mesmo que o "Next" do motor fazia) e a tela inicial aparece clareando.
// A regra não muda: o próximo nível aberto e o aviso de "abrir o próximo" são gravados como o motor gravava.
using System.Collections;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.MapScripts.StaticMap.Editor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    public sealed class HomeTransition : MonoBehaviour
    {
        /// Tempo para escurecer e para clarear, em segundos.
        public static float FadeOutSeconds = 0.28f, FadeInSeconds = 0.4f;
        /// Cor do véu (roxo bem escuro, do tema).
        public static Color Veil = new Color(0.07f, 0.03f, 0.13f, 1f);

        static HomeTransition running;
        Image veil;

        /// Sai da fase vencida para a tela inicial. false = fora de uma fase (nada acontece).
        public static bool AfterWin() => LevelManager.THIS != null && Go(LevelManager.THIS.currentLevel + 1);

        /// Sai da fase perdida ou abandonada: a mesma troca, sem abrir o próximo nível.
        public static bool Leave() => Go(0);

        static bool Go(int nextLevel)
        {
            if (running != null) return true;
            var game = LevelManager.THIS;
            if (game == null) return false;
            var go = new GameObject("Transição para a tela inicial");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            go.AddComponent<GraphicRaycaster>();      // o véu segura os toques durante a troca
            var image = new GameObject("Véu", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(go.transform, false);
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            image.color = new Color(Veil.r, Veil.g, Veil.b, 0f);
            running = go.AddComponent<HomeTransition>();
            running.veil = image;
            if (SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(SoundBase.Instance.click);
            running.StartCoroutine(running.Run(nextLevel));
            return true;
        }

        IEnumerator Run(int nextLevel)
        {
            yield return Fade(0f, 1f, FadeOutSeconds);
            Time.timeScale = 1f;
            if (nextLevel > 0)
            {
                PlayerPrefs.SetInt("OpenLevel", nextLevel);
                CrosssceneData.openNextLevel = true;
            }
            var switcher = Resources.Load<MapSwitcher>("Scriptable/MapSwitcher");
            SceneManager.LoadScene(switcher != null ? switcher.GetSceneName() : SceneManager.GetActiveScene().name);
            // a cena nova monta a tela inicial nos primeiros quadros: o véu só abre depois
            yield return null; yield return null; yield return null;
            yield return Fade(1f, 0f, FadeInSeconds);
            running = null;
            Destroy(gameObject);
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            for (var t = 0f; t < seconds; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                var k = Mathf.SmoothStep(0f, 1f, t / seconds);
                veil.color = new Color(Veil.r, Veil.g, Veil.b, Mathf.Lerp(from, to, k));
                yield return null;
            }
            veil.color = new Color(Veil.r, Veil.g, Veil.b, to);
        }
    }
}
