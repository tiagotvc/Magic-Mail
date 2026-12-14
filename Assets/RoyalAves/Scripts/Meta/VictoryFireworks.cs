// Fogos de artifício pequenos da modal de vitória: estouram um de cada vez, em pontos diferentes da tela (nas faixas
// que a janela não cobre), cada um com um clarão e faíscas coloridas que caem e somem. É tudo Image de interface, sem
// sistema de partículas, para ficar na mesma camada da modal.
using System.Collections.Generic;
using RoyalAves.Audio;
using SweetSugar.Scripts;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Fogos da vitória")]
    public sealed class VictoryFireworks : MonoBehaviour
    {
        [Tooltip("Brilho redondo e macio usado nas faíscas e no clarão.")]
        [SerializeField] private Sprite spark;
        [Tooltip("Quantos fogos estouram a cada vez que a modal abre.")]
        [SerializeField] private int bursts = 10;
        [Tooltip("Segundos até o primeiro, e intervalo mínimo e máximo entre um e o próximo.")]
        [SerializeField] private float firstDelay = 0.45f, minGap = 0.3f, maxGap = 0.75f;
        [Tooltip("Faíscas por estouro.")]
        [SerializeField] private int sparksPerBurst = 16;
        [Tooltip("Tamanho do estouro em relação à largura da tela.")]
        [SerializeField] private float size = 0.16f;
        [SerializeField] private Color[] palette =
        {
            new Color(1f, 0.84f, 0.25f), new Color(1f, 0.42f, 0.66f), new Color(0.45f, 0.9f, 1f),
            new Color(0.72f, 0.5f, 1f), new Color(0.55f, 1f, 0.5f), new Color(1f, 0.6f, 0.25f)
        };

        public Sprite Spark { get => spark; set => spark = value; }

        sealed class Particle
        {
            public Image image; public Vector2 position, velocity; public float life, total, size; public Color color; public bool flash;
        }

        readonly List<Particle> live = new List<Particle>();
        readonly Stack<Image> pool = new Stack<Image>();
        float clock, next;
        int fired;
        Rect area;

        /// Recomeça a sequência (chamado quando a modal abre).
        public void Play()
        {
            Clear();
            clock = 0f; fired = 0; next = firstDelay;
        }

        void OnDisable() => Clear();

        void Clear()
        {
            foreach (var p in live) Release(p.image);
            live.Clear();
        }

        void Update()
        {
            if (spark == null) return;
            FitToScreen();
            var dt = Time.unscaledDeltaTime;
            clock += dt;
            if (fired < bursts && clock >= next)
            {
                fired++;
                next = clock + Random.Range(minGap, maxGap);
                Burst();
            }
            for (var i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.life += dt;
                var k = p.life / p.total;
                if (k >= 1f) { Release(p.image); live.RemoveAt(i); continue; }
                if (p.flash)
                {
                    var s = p.size * Mathf.Lerp(0.3f, 1f, Mathf.Sqrt(k));
                    p.image.rectTransform.sizeDelta = new Vector2(s, s);
                    p.image.color = new Color(p.color.r, p.color.g, p.color.b, (1f - k) * 0.85f);
                    continue;
                }
                p.velocity *= Mathf.Exp(-2.4f * dt);                       // o ar segura a faísca
                p.velocity += Vector2.down * (area.width * 0.42f * dt);    // e ela cai
                p.position += p.velocity * dt;
                var size = p.size * (1f - k * 0.6f);
                p.image.rectTransform.anchoredPosition = p.position;
                p.image.rectTransform.sizeDelta = new Vector2(size, size);
                p.image.color = new Color(p.color.r, p.color.g, p.color.b, k < 0.55f ? 1f : 1f - (k - 0.55f) / 0.45f);
            }
        }

        // A camada dos fogos ocupa a tela inteira (o canvas raiz), seja qual for o tamanho e a escala do pai.
        void FitToScreen()
        {
            var rt = (RectTransform)transform;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var screen = (RectTransform)canvas.rootCanvas.transform;
            area = screen.rect;
            var parent = rt.parent;
            var inherited = parent != null && Mathf.Abs(parent.lossyScale.x) > 0.0001f ? Mathf.Abs(screen.lossyScale.x / parent.lossyScale.x) : 1f;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = area.size;
            rt.localScale = new Vector3(inherited, inherited, 1f);
            var centre = screen.TransformPoint(area.center);
            rt.position = new Vector3(centre.x, centre.y, rt.position.z);
        }

        void Burst()
        {
            if (area.width <= 0f) return;
            // Só onde a janela não cobre: faixa de cima, faixa de baixo ou as laterais.
            var w = area.width; var h = area.height;
            Vector2 at;
            var zone = Random.value;
            if (zone < 0.45f) at = new Vector2(Random.Range(-0.42f, 0.42f) * w, Random.Range(0.30f, 0.44f) * h);
            else if (zone < 0.75f) at = new Vector2(Random.Range(-0.42f, 0.42f) * w, Random.Range(-0.44f, -0.36f) * h);
            else at = new Vector2((Random.value < 0.5f ? -1f : 1f) * Random.Range(0.40f, 0.46f) * w, Random.Range(-0.30f, 0.30f) * h);

            var color = palette.Length > 0 ? palette[Random.Range(0, palette.Length)] : Color.white;
            var reach = w * size * Random.Range(0.8f, 1.2f);
            Spawn(at, Vector2.zero, 0.28f, reach * 1.5f, Color.Lerp(color, Color.white, 0.6f), true);
            for (var i = 0; i < sparksPerBurst; i++)
            {
                var angle = (i + Random.Range(-0.35f, 0.35f)) / sparksPerBurst * Mathf.PI * 2f;
                var speed = reach * Random.Range(2.2f, 3.4f);
                var tint = Random.value < 0.25f ? Color.Lerp(color, Color.white, 0.7f) : color;
                Spawn(at, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, Random.Range(0.7f, 1.05f), reach * Random.Range(0.16f, 0.26f), tint, false);
            }
            var pop = GameSounds.FireworkPop;
            if (pop != null && SoundBase.Instance != null) SoundBase.Instance.PlayOneShot(pop);
        }

        void Spawn(Vector2 at, Vector2 velocity, float seconds, float size, Color color, bool flash)
        {
            Image image;
            if (pool.Count > 0) { image = pool.Pop(); image.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("Spark", typeof(RectTransform)) { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                image = go.AddComponent<Image>();
                image.sprite = spark; image.raycastTarget = false;
            }
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = new Vector2(size, size);
            image.color = color;
            live.Add(new Particle { image = image, position = at, velocity = velocity, life = 0f, total = seconds, size = size, color = color, flash = flash });
        }

        void Release(Image image)
        {
            if (image == null) return;
            image.gameObject.SetActive(false);
            pool.Push(image);
        }
    }
}
