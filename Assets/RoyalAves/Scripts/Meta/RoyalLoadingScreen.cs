// Tela de carregamento "Royal Magic": aparece depois da tela da empresa, carrega o jogo ao fundo e enche a barra,
// com magia dentro do preenchimento (shader Royal Aves/UI Magic Fill) e estrelas douradas e rosas na frente dela.
// O prefab é Resources/UI/RoyalLoadingScreen (arte em Royal Postman Art/Screens/Loading).
//
// O efeito é função só do instante (Evaluate): a prévia no editor mostra exatamente o que o jogo desenha.
using System;
using System.Collections;
using System.Collections.Generic;
using RoyalAves.UI;
using SweetSugar.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Tela de carregamento Royal Magic")]
    public sealed class RoyalLoadingScreen : MonoBehaviour
    {
        public const string ResourcePath = "UI/RoyalLoadingScreen";

        [Header("Peças")]
        [SerializeField] private CanvasGroup group;
        [Tooltip("A imagem do preenchimento (usa o material com o shader mágico).")]
        [SerializeField] private Image fill;
        [Tooltip("Brilho suave atrás de cada estrela.")]
        [SerializeField] private MagicQuadsGraphic halos;
        [Tooltip("As estrelas coloridas.")]
        [SerializeField] private MagicQuadsGraphic stars;
        [Tooltip("Miolo branco das estrelas (mistura aditiva).")]
        [SerializeField] private MagicQuadsGraphic cores;

        [Header("Texto")]
        [SerializeField] private TMP_Text message;
        [SerializeField] private string portuguese = "Carregando um novo conto";
        [SerializeField] private string english = "A new tale is loading";

        [Header("Carregamento")]
        [Tooltip("Tempo mínimo para a barra encher, mesmo em aparelhos rápidos.")]
        [SerializeField, Min(0.5f)] private float minimumSeconds = 3f;
        [Tooltip("Pausa com a barra cheia antes de entrar no jogo.")]
        [SerializeField, Min(0f)] private float fullHoldSeconds = 0.35f;
        [SerializeField, Min(0f)] private float fadeSeconds = 0.35f;

        [Header("Estrelas")]
        [SerializeField] private Color gold = new Color(1f, 0.76f, 0.16f, 1f);
        [SerializeField] private Color pink = new Color(1f, 0.30f, 0.78f, 1f);
        [Tooltip("Segundos entre uma estrela e a próxima.")]
        [SerializeField, Min(0.01f)] private float interval = 0.052f;
        [Tooltip("Quanto cada estrela dura (mínimo e máximo).")]
        [SerializeField] private Vector2 life = new Vector2(0.7f, 1.5f);
        [Tooltip("Tamanho como fração da altura do preenchimento (mínimo e máximo).")]
        [SerializeField] private Vector2 size = new Vector2(0.24f, 1.75f);
        [Tooltip("Quanto da largura da barra o rastro alcança atrás da frente.")]
        [SerializeField, Range(0.1f, 1f)] private float trail = 0.62f;
        [Tooltip("Tamanho do clarão na frente, como fração da altura do preenchimento.")]
        [SerializeField, Range(0f, 4f)] private float frontFlare = 1.9f;

        static readonly int ProgressId = Shader.PropertyToID("_Progress");
        static readonly int AnimId = Shader.PropertyToID("_Anim");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");

        Material fillMaterial;
        string shownMessage;
        RoyalAves.Effects.PageWindGraphic wind;

        // ---- abertura -----------------------------------------------------------------------------------------------

        /// Cria a tela e começa a carregar a cena. False se o prefab não existir.
        public static bool Show(string sceneName)
        {
            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab == null) return false;
            var screen = Instantiate(prefab).GetComponent<RoyalLoadingScreen>();
            DontDestroyOnLoad(screen.gameObject);
            PlayHomeMusic();
            screen.StartCoroutine(screen.Load(sceneName));
            return true;
        }

        /// Trilha da tela inicial e dos menus. Desligada: a faixa é rápida demais e só a fase toca música
        /// (o motor, MusicBase, ainda manda tocar a faixa 0 ao voltar para o mapa; PlayHomeMusic a cala).
        public const bool HomeMusic = false;

        // Com HomeMusic ligada, a trilha da tela inicial começa junto com o carregamento; como o motor não reinicia a
        // faixa 0 que já está tocando, ela segue sem corte quando o jogo abre. O liga/desliga da música continua no mixer.
        internal static void PlayHomeMusic()
        {
            var player = MusicBase.Instance;
            if (player == null || player.music == null || player.music.Length == 0) return;
            var source = player.GetComponent<AudioSource>();
            if (!HomeMusic)
            {
                if (source.isPlaying && source.clip == player.music[0]) source.Stop();
                return;
            }
            if (source.clip == player.music[0] && source.isPlaying) return;
            source.clip = player.music[0];
            source.loop = true;
            source.Play();
        }

        IEnumerator Load(string sceneName)
        {
            var history = new List<Vector2>(); // (instante, progresso): as estrelas perguntam onde a frente estava ao nascer
            Func<float, float> progressAt = t =>
            {
                for (var i = history.Count - 1; i >= 0; i--)
                    if (history[i].x <= t) return history[i].y;
                return 0f;
            };
            Evaluate(0f, progressAt);
            yield return null; // o primeiro quadro costuma ser longo; o tempo conta a partir do seguinte

            var load = SceneManager.LoadSceneAsync(sceneName);
            load.allowSceneActivation = false;
            var time = 0f;
            var shown = 0f;
            var full = 0f;
            while (full < fullHoldSeconds)
            {
                var step = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f); // um engasgo do carregamento não pula a barra
                time += step;
                // A Unity para em 0.9 até a cena poder ativar.
                var target = Mathf.Min(Mathf.Clamp01(load.progress / 0.9f), Ease(time / minimumSeconds));
                shown = Mathf.MoveTowards(shown, target, step * 1.2f);
                if (shown >= 0.999f) full += step;
                history.Add(new Vector2(time, shown));
                if (history.Count > 240) history.RemoveRange(0, history.Count - 240);
                Evaluate(time, progressAt);
                yield return null;
            }

            load.allowSceneActivation = true;
            var after = 0f;
            var settle = 2; // dois quadros da cena nova antes de abrir
            while (!load.isDone || settle-- > 0 || after < fadeSeconds)
            {
                var step = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
                time += step;
                history.Add(new Vector2(time, 1f));
                if (history.Count > 240) history.RemoveRange(0, history.Count - 240);
                Evaluate(time, progressAt);
                if (load.isDone && settle <= 0)
                {
                    after += step;
                    if (group != null) group.alpha = 1f - Mathf.Clamp01(after / Mathf.Max(0.01f, fadeSeconds));
                }
                yield return null;
            }
            Destroy(gameObject);
        }

        // Avança firme, com saída e chegada suaves.
        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return Mathf.Lerp(t, t * t * (3f - 2f * t), 0.6f);
        }

        void OnDestroy()
        {
            if (fillMaterial == null) return;
            if (Application.isPlaying) Destroy(fillMaterial); else DestroyImmediate(fillMaterial);
        }

        // ---- o efeito -----------------------------------------------------------------------------------------------

        /// Desenha o instante `time` (segundos desde o começo). progressAt(t) diz quanto a barra tinha no instante t.
        public void Evaluate(float time, Func<float, float> progressAt)
        {
            Write(time);
            if (wind == null) wind = RoyalAves.Effects.PageWindGraphic.Ensure(transform);
            wind.Draw(time);
            if (fill == null) return;
            var rect = fill.rectTransform.rect;
            var progress = Mathf.Clamp01(progressAt(time));

            if (fillMaterial == null)
            {
                fillMaterial = new Material(fill.material) { hideFlags = HideFlags.DontSave };
                fill.material = fillMaterial;
            }
            fillMaterial.SetFloat(ProgressId, progress);
            fillMaterial.SetFloat(AnimId, time);
            fillMaterial.SetFloat(AspectId, rect.width / Mathf.Max(1f, rect.height));

            if (halos == null || stars == null || cores == null) return;
            halos.Clear(); stars.Clear(); cores.Clear();

            // As três camadas ocupam o mesmo retângulo do preenchimento.
            var h = rect.height;
            var front = Mathf.Lerp(rect.xMin, rect.xMax, progress);
            var middle = rect.center.y;

            var last = Mathf.FloorToInt(time / interval);
            var first = Mathf.Max(0, Mathf.FloorToInt((time - life.y) / interval));
            for (var n = first; n <= last; n++)
            {
                var born = n * interval;
                var age = time - born;
                var r = new System.Random(unchecked(n * 104729 + 1931));
                float F() => (float)r.NextDouble();
                var duration = Mathf.Lerp(life.x, life.y, F());
                var back = F(); back *= back;
                var offset = F() - F();
                var drift = F() - 0.5f;
                var big = F(); big *= big;
                var isPink = F() < 0.45f;
                var tilt = (F() - 0.5f) * 14f;
                var phase = F() * 6.28f;
                if (age < 0f || age >= duration) continue;
                var bornAt = Mathf.Clamp01(progressAt(born));
                if (bornAt <= 0.004f) continue;

                var x = Mathf.Lerp(rect.xMin, rect.xMax, bornAt) - back * rect.width * trail - age * h * 0.25f;
                if (x < rect.xMin) continue;
                var u = age / duration;
                var y = middle + offset * h * 0.82f + drift * u * h * 1.1f;
                var envelope = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.6f)); // acende rápido e apaga devagar
                var twinkle = 0.78f + 0.22f * Mathf.Sin(time * 11f + phase);
                var s = Mathf.Lerp(size.x, size.y, big) * h * (0.35f + 0.65f * envelope) * twinkle;
                var tint = isPink ? pink : gold;
                Spark(new Vector2(x, y), s, tilt, tint, envelope * Mathf.Lerp(1f, 0.6f, back));
            }

            // Poeira fina ao longo do que já encheu, para a barra continuar viva atrás do rastro.
            for (var i = 0; i < 26; i++)
            {
                var r = new System.Random(unchecked(i * 7919 + 77));
                float F() => (float)r.NextDouble();
                var at = F(); var up = F() - 0.5f; var speed = 1.3f + F() * 2.2f; var phase = F() * 6.28f; var isPink = F() < 0.5f;
                if (at > progress - 0.02f) continue;
                var blink = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * speed + phase)), 4f);
                var pos = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, at), middle + up * h * 1.15f);
                Spark(pos, h * (0.14f + 0.3f * F()) * (0.5f + 0.5f * blink), 0f, isPink ? pink : gold, blink);
            }

            // O clarão que puxa a barra.
            if (frontFlare > 0f && progress > 0.004f)
            {
                var grow = Mathf.Clamp01(progress * 14f);
                var pulse = 0.9f + 0.1f * Mathf.Sin(time * 9f);
                var tip = new Vector2(Mathf.Max(rect.xMin + h * 0.2f, front - h * 0.12f), middle);
                halos.Add(tip, h * frontFlare * 1.25f * grow * pulse, 0f, new Color(gold.r, gold.g, gold.b, 0.75f));
                stars.Add(tip, h * frontFlare * grow * pulse, Mathf.Sin(time * 2.1f) * 6f, new Color(1f, 0.9f, 0.45f, 1f));
                cores.Add(tip, h * frontFlare * 0.82f * grow * pulse, Mathf.Sin(time * 2.1f) * 6f, new Color(1f, 1f, 0.92f, 1f));
                cores.Add(tip, h * frontFlare * 0.5f * grow, 45f + time * 30f, new Color(1f, 0.85f, 0.5f, 0.7f));
            }

            halos.Apply(); stars.Apply(); cores.Apply();
        }

        // Os três pontos acendem um a um; os apagados continuam ocupando espaço, para a frase não andar.
        void Write(float time)
        {
            if (message == null) return;
            var lit = 1 + (int)(time * 2.5f) % 3;
            var phrase = LocalizedImage.Current == GameLanguage.Portuguese ? portuguese : english;
            var text = phrase + " " + new string('.', lit) + "<alpha=#00>" + new string('.', 3 - lit);
            if (text == shownMessage) return;
            shownMessage = text;
            message.text = text;
        }

        void Spark(Vector2 at, float s, float angle, Color tint, float alpha)
        {
            halos.Add(at, s * 0.95f, 0f, new Color(tint.r, tint.g, tint.b, alpha * 0.55f));
            stars.Add(at, s, angle, new Color(tint.r, tint.g, tint.b, alpha));
            cores.Add(at, s * 0.62f, angle, new Color(1f, 0.96f, 0.9f, alpha));
        }
    }
}
