// Relógio da bomba (dinamite com relógio; ver TntBox): o ponteiro e o miolo dourado desenhados por cima do
// mostrador da arte. Parado, o ponteiro fica no meio-dia.
// Quando duas bombas se unem, Sweep faz o ponteiro dar uma volta inteira bem rápida a partir do meio-dia, e a parte
// clara do mostrador vai ficando vermelha atrás dele (só por onde ele já passou); ao fechar a volta, a bomba explode.
// As artes ficam em Royal Postman Art/Resources/Boosters/TntClock (pointer = ponteiro, hub = miolo).
// Só visual: não decide nada do jogo.
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class BombClock : MonoBehaviour
    {
        const string Folder = "Boosters/TntClock/";
        const string FillShader = "RoyalAves/ClockFill";
        // Furo do ponteiro (por onde ele gira), em fração da imagem dele a partir do canto de baixo à esquerda.
        static readonly Vector2 PointerPivot = new Vector2(0.5f, 0.186f);

        /// Comprimento do ponteiro (do furo à ponta) e diâmetro do miolo, em raios do mostrador.
        public static float PointerLength = 0.95f, HubSize = 0.50f;
        /// Cor que o mostrador ganha por onde o ponteiro passou.
        public static Color FillColor = new Color(0.90f, 0.12f, 0.10f, 0.92f);
        /// Fração do tempo da carga em que a volta se fecha (o resto ela fica toda vermelha, até explodir).
        public static float SweepPortion = 0.9f;

        static Sprite pointerSprite, hubSprite, discSprite;
        static Material fillMaterial;
        static bool loaded;
        static readonly int FillId = Shader.PropertyToID("_Fill");

        ItemPackage bomb;
        SpriteRenderer view, fill, pointer, hub;
        Transform root;
        MaterialPropertyBlock block;
        bool shown, sweeping, manual;
        float elapsed, duration, manualDt;
        System.Func<Sprite, Material> materialFor;

        public static void Attach(ItemPackage bomb)
        {
            if (bomb == null) return;
            var clock = bomb.GetComponent<BombClock>();
            if (clock == null) clock = bomb.gameObject.AddComponent<BombClock>();
            clock.bomb = bomb;
            clock.ResetSweep();
        }

        /// Começa a volta do ponteiro na bomba dona deste desenho; dura "seconds" (o tempo até a explosão).
        public static void Sweep(Transform visual, float seconds)
        {
            if (visual == null) return;
            var clock = visual.GetComponentInParent<BombClock>();
            if (clock == null) return;
            clock.sweeping = true;
            clock.elapsed = 0f;
            clock.duration = Mathf.Max(0.05f, seconds * SweepPortion);
        }

        /// Para a janela de preview, que não tem a peça do jogo: o relógio num desenho solto da bomba.
        /// Quem chama ManualStep(dt) a cada quadro é a janela. materialFor: o material que a janela usa por textura.
        public static BombClock Preview(SpriteRenderer view, System.Func<Sprite, Material> materialFor)
        {
            if (view == null) return null;
            var clock = view.GetComponent<BombClock>();
            if (clock == null) clock = view.gameObject.AddComponent<BombClock>();
            clock.view = view; clock.manual = true; clock.materialFor = materialFor;
            return clock;
        }

        public void ManualStep(float dt) { manualDt = dt; LateUpdate(); }

        /// Volta o ponteiro para o meio-dia e limpa o mostrador.
        public void ResetSweep() { sweeping = false; elapsed = 0f; }

        static void Load()
        {
            if (loaded && pointerSprite != null) return;
            loaded = true;
            pointerSprite = Make(Resources.Load<Texture2D>(Folder + "pointer"), PointerPivot, false);
            hubSprite = Make(Resources.Load<Texture2D>(Folder + "hub"), new Vector2(0.5f, 0.5f), true);
            // quadrado branco: quem recorta o disco e a fatia é o shader
            var white = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[16];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            white.SetPixels(pixels); white.Apply();
            discSprite = Sprite.Create(white, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4, 0, SpriteMeshType.FullRect);
            discSprite.hideFlags = HideFlags.HideAndDontSave;
            var shader = Shader.Find(FillShader);
            if (shader == null) shader = Resources.Load<Shader>("Shaders/ClockFill");
            if (shader != null) fillMaterial = new Material(shader) { name = "Bomb clock fill", hideFlags = HideFlags.HideAndDontSave };
        }

        // Sprite com 1 unidade no lado de referência (largura ou altura), para o tamanho sair direto da escala.
        static Sprite Make(Texture2D texture, Vector2 pivot, bool unitIsWidth)
        {
            if (texture == null) return null;
            texture.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, unitIsWidth ? texture.width : texture.height, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        SpriteRenderer Layer(string layerName, Sprite sprite, int depth)
        {
            var holder = new GameObject(layerName) { hideFlags = HideFlags.DontSave };
            holder.transform.SetParent(root, false);
            holder.transform.localPosition = new Vector3(0f, 0f, -0.0005f * depth);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            if (materialFor != null && sprite != null) drawn.sharedMaterial = materialFor(sprite);
            return drawn;
        }

        void Build()
        {
            Load();
            root = new GameObject("Bomba (relógio)") { hideFlags = HideFlags.DontSave }.transform;
            root.SetParent(view.transform, false);
            fill = Layer("Mostrador vermelho", discSprite, 1);
            if (fillMaterial != null) fill.sharedMaterial = fillMaterial; else fill.gameObject.SetActive(false);
            pointer = Layer("Ponteiro", pointerSprite, 2);
            hub = Layer("Miolo", hubSprite, 3);
            block = new MaterialPropertyBlock();
        }

        void Hide()
        {
            if (!shown) return;
            shown = false;
            if (root != null) root.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (bomb == null && !manual) return;
            if (view == null && bomb != null) view = bomb.GetSpriteRenderer();
            if (view == null || !view.enabled || !view.gameObject.activeInHierarchy || !TntBox.IsRest(view.sprite)) { Hide(); return; }
            if (root == null) Build();
            if (pointerSprite == null || hubSprite == null) { Hide(); return; }
            if (!shown) { root.gameObject.SetActive(true); shown = true; }

            // quanto da volta já foi (acelera um pouco: sai do meio-dia e fecha rápido)
            var progress = 0f;
            if (sweeping)
            {
                elapsed += manual ? manualDt : Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                progress = Mathf.Pow(t, 1.35f);
            }

            // centro e raio do mostrador no espaço do desenho (acompanha escala e esmagamento da peça)
            var sprite = view.sprite;
            var centre = (Vector2.Scale(TntBox.DialCentre, sprite.rect.size) - sprite.pivot) / sprite.pixelsPerUnit;
            var radius = TntBox.DialRadius * sprite.rect.width / sprite.pixelsPerUnit;
            root.localPosition = new Vector3(centre.x, centre.y, -0.001f);

            var order = view.sortingOrder + 1;
            var alpha = view.color.a;
            void Place(SpriteRenderer drawn, float size, Color color)
            {
                drawn.enabled = true;
                drawn.transform.localScale = new Vector3(size, size, 1f);
                drawn.color = new Color(color.r, color.g, color.b, color.a * alpha);
                drawn.sortingLayerID = view.sortingLayerID; drawn.sortingOrder = order;
                drawn.maskInteraction = view.maskInteraction;
            }
            Place(fill, radius * 2f, FillColor);
            fill.GetPropertyBlock(block);
            block.SetFloat(FillId, progress);
            fill.SetPropertyBlock(block);
            // o sprite do ponteiro tem 1 unidade de altura; do furo à ponta são (1 - pivô) dela
            Place(pointer, radius * PointerLength / (1f - PointerPivot.y), Color.white);
            pointer.transform.localRotation = Quaternion.Euler(0f, 0f, -360f * progress);
            Place(hub, radius * HubSize, Color.white);
        }

        void OnDisable() { Hide(); ResetSweep(); }

        void OnDestroy()
        {
            if (root == null) return;
            if (Application.isPlaying) Destroy(root.gameObject); else DestroyImmediate(root.gameObject);
        }
    }
}
