// Sombra suave embaixo das peças base e do caixote, para parecerem apoiados no tabuleiro e não soltos no ar.
// A arte não tem sombra: ela é feita aqui, a partir da silhueta da própria arte (borrada e escurecida), uma vez por arte.
// As sombras NÃO são filhas da peça: ficam num objeto à parte e seguem cada peça a cada quadro. O jogo trata todo
// desenho dentro de uma peça como parte dela (clona na dica e na formação de power-up, pinta, liga e desliga), então
// uma sombra pendurada na peça era copiada e pintada junto.
// Só peça comum ganha sombra; power-ups ficam como estão.
using System.Collections.Generic;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class PieceShadow
    {
        /// Escuro da sombra (0 = sem sombra).
        public static float Opacity = 0.34f;
        /// Deslocamento da sombra, em fração da altura da peça (x para a direita, y para cima).
        public static Vector2 Offset = new Vector2(0f, -0.075f);
        /// Quanto a sombra é borrada, em fração do tamanho da peça.
        public static float Blur = 0.07f;
        /// Tamanho da sombra em relação à peça.
        public static float Scale = 0.98f;

        const int BakeSize = 72;
        static readonly Dictionary<Sprite, Sprite> baked = new Dictionary<Sprite, Sprite>();

        /// Silhueta borrada da arte, do mesmo tamanho no mundo que ela (com folga em volta para o borrão).
        public static Sprite ShadowOf(Sprite source)
        {
            if (source == null || source.texture == null) return null;
            if (baked.TryGetValue(source, out var made) && made != null) return made;

            var rect = source.rect;
            var texture = source.texture;
            var ratio = BakeSize / Mathf.Max(rect.width, rect.height);
            int w = Mathf.Max(4, Mathf.RoundToInt(rect.width * ratio)), h = Mathf.Max(4, Mathf.RoundToInt(rect.height * ratio));

            // Lê a arte por uma RenderTexture (a importação não precisa de Read/Write), já reduzida.
            var buffer = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(texture, buffer, new Vector2(rect.width / texture.width, rect.height / texture.height),
                new Vector2(rect.x / texture.width, rect.y / texture.height));
            var previous = RenderTexture.active;
            RenderTexture.active = buffer;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(buffer);
            var pixels = copy.GetPixels32();
            if (Application.isPlaying) Object.Destroy(copy); else Object.DestroyImmediate(copy);

            int radius = Mathf.Max(1, Mathf.RoundToInt(BakeSize * Blur));
            int pad = radius * 2 + 2;
            int fullW = w + pad * 2, fullH = h + pad * 2;
            var alpha = new float[fullW * fullH];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    alpha[(y + pad) * fullW + x + pad] = pixels[y * w + x].a / 255f;
            // duas passadas de média em cada eixo: perto de um borrão gaussiano
            var scratch = new float[alpha.Length];
            for (var pass = 0; pass < 2; pass++)
            {
                BoxBlur(alpha, scratch, fullW, fullH, radius, true);
                BoxBlur(scratch, alpha, fullW, fullH, radius, false);
            }

            var result = new Color32[alpha.Length];
            for (var i = 0; i < alpha.Length; i++) result[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha[i]) * 255f));
            var shadowTexture = new Texture2D(fullW, fullH, TextureFormat.RGBA32, false)
                { name = "PieceShadow " + source.name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            shadowTexture.SetPixels32(result);
            shadowTexture.Apply(false, true);

            var pivot = new Vector2((pad + source.pivot.x * ratio) / fullW, (pad + source.pivot.y * ratio) / fullH);
            made = Sprite.Create(shadowTexture, new Rect(0, 0, fullW, fullH), pivot, source.pixelsPerUnit * ratio, 0, SpriteMeshType.FullRect);
            made.name = shadowTexture.name;
            made.hideFlags = HideFlags.HideAndDontSave;
            baked[source] = made;
            return made;
        }

        static void BoxBlur(float[] from, float[] to, int w, int h, int radius, bool horizontal)
        {
            var window = radius * 2 + 1;
            int lines = horizontal ? h : w, length = horizontal ? w : h, step = horizontal ? 1 : w;
            for (var line = 0; line < lines; line++)
            {
                var start = horizontal ? line * w : line;
                var sum = 0f;
                for (var i = -radius; i <= radius; i++) sum += from[start + Mathf.Clamp(i, 0, length - 1) * step];
                for (var i = 0; i < length; i++)
                {
                    to[start + i * step] = sum / window;
                    sum += from[start + Mathf.Min(length - 1, i + radius + 1) * step] - from[start + Mathf.Max(0, i - radius) * step];
                }
            }
        }
    }

    /// Desenha a sombra de cada peça comum e de cada caixote à mostra, sem depender de chamada do motor e sem pendurar
    /// nada nas peças: guarda a lista do que existe no tabuleiro (refeita de tempos em tempos, porque o pool cresce) e,
    /// a cada quadro, põe uma sombra atrás de cada desenho visível.
    public sealed class PieceShadowWatcher : MonoBehaviour
    {
        const float Interval = 0.5f;
        static PieceShadowWatcher instance;
        readonly List<Item> items = new List<Item>();
        readonly List<SpriteRenderer> crates = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        float next;
        int used;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            LevelManager.OnLevelLoaded -= Rescan;
            LevelManager.OnLevelLoaded += Rescan;
            if (instance != null) return;
            var holder = new GameObject("Sombra das peças") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<PieceShadowWatcher>();
        }

        static void Rescan() { if (instance != null) instance.next = 0f; }

        void Scan()
        {
            items.Clear();
            crates.Clear();
            items.AddRange(FindObjectsByType<Item>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            foreach (var layer in FindObjectsByType<RoyalAves.Gameplay.ParcelStackLayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var drawn = layer.GetComponent<SpriteRenderer>();
                if (drawn != null) crates.Add(drawn);
            }
        }

        void LateUpdate()
        {
            used = 0;
            if (LevelManager.THIS != null && PieceShadow.Opacity > 0f)
            {
                if (Time.unscaledTime >= next) { next = Time.unscaledTime + Interval; Scan(); }
                foreach (var item in items)
                {
                    if (item == null || !item.isActiveAndEnabled || item.currentType != ItemsTypes.NONE) continue;
                    Draw(item.GetSpriteRenderer());
                }
                foreach (var crate in crates) Draw(crate);
            }
            for (var i = used; i < pool.Count; i++)
                if (pool[i] != null) pool[i].enabled = false;
        }

        void Draw(SpriteRenderer main)
        {
            if (main == null || !main.enabled || !main.gameObject.activeInHierarchy || main.sprite == null || main.color.a <= 0.01f) return;
            var art = PieceShadow.ShadowOf(main.sprite);
            if (art == null) return;
            if (used == pool.Count || pool[used] == null)
            {
                var child = new GameObject("Sombra");
                child.transform.SetParent(transform, false);
                var made = child.AddComponent<SpriteRenderer>();
                if (used == pool.Count) pool.Add(made); else pool[used] = made;
            }
            var shadow = pool[used++];
            shadow.enabled = true;
            shadow.sprite = art;
            shadow.sortingLayerID = main.sortingLayerID;
            shadow.sortingOrder = main.sortingOrder - 1;
            shadow.maskInteraction = main.maskInteraction;
            shadow.color = new Color(0f, 0f, 0f, PieceShadow.Opacity * main.color.a);
            var source = main.transform;
            var height = main.sprite.bounds.size.y;
            shadow.transform.SetPositionAndRotation(
                source.TransformPoint(new Vector3(PieceShadow.Offset.x * height, PieceShadow.Offset.y * height, 0f)), source.rotation);
            shadow.transform.localScale = source.lossyScale * PieceShadow.Scale;
        }
    }
}
