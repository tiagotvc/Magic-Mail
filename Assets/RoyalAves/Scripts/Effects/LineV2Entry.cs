// Line cleaner (pontas azuis, anéis de cobre com rebites e miolo branco torcido; render do modelo 3D em
// Royal Postman Art/Resources/Boosters/LineV4, em camadas): animação de entrada.
//  - line-cleaner-ends: 60 quadros (8 x 8 de 256 px, em pé) só das pontas com os anéis, com o miolo como máscara.
//    No quadro f a ponta de cima girou +f/60 de volta e a de baixo -f/60 (uma ao contrário da outra).
//  - line-cleaner-core: 30 quadros (8 x 4) só do miolo inteiro (as pontas são desenhadas por cima); 30 quadros fecham uma volta dele.
//  - line-cleaner-rest: a peça inteira parada.
// As duas camadas encaixam sem emenda em qualquer combinação de giro. Na chegada, as pontas dão uma girada leve e
// voltam, enquanto o miolo dá voltas e desacelera até parar de frente; parada, a peça é o desenho inteiro.
// Só visual. O efeito de chegada dos power-ups (PowerUpVfxPlayer.PlayArrival) e o efeito de uso continuam iguais.
using System;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class LineV2Settings
        {
            [Header("Pontas: girada leve, uma ao contrário da outra")]
            [Tooltip("Quanto as pontas giram antes de voltar, em voltas (0,22 = 79 graus).")]
            [Range(0f, 0.5f)] public float twistTurns = 0.22f;
            [Tooltip("Tempo da girada das pontas (vai, volta com um rebote pequeno e para).")]
            [Min(0.05f)] public float twistSeconds = 0.6f;
            [Tooltip("Tamanho do rebote ao voltar (0 = volta direto).")]
            [Range(0f, 1f)] public float twistRebound = 0.45f;
            [Header("Miolo: gira e desacelera até parar de frente")]
            [Min(0)] public int centerTurns = 2;
            [Min(0.05f)] public float centerSeconds = 0.8f;

            /// Quanto dura a animação inteira, em segundos.
            public float TotalSeconds => Mathf.Max(twistSeconds, centerSeconds);

            /// Pose no instante t: giro das pontas e do miolo, em voltas, e se a animação acabou.
            public void Pose(float t, out float capsTurns, out float centerTurnsNow, out bool done)
            {
                t = Mathf.Max(0f, t);
                done = t >= TotalSeconds;
                // pontas: sobe até twistTurns, volta, passa um pouco para o outro lado (rebote) e assenta em zero
                var u = Mathf.Clamp01(t / twistSeconds);
                var swing = u < 2f / 3f ? Mathf.Sin(u * 1.5f * Mathf.PI) : twistRebound * Mathf.Sin(u * 1.5f * Mathf.PI) * (1f - u) * 3f;
                capsTurns = done ? 0f : twistTurns * swing;
                // miolo: voltas inteiras com desaceleração (ease-out), termina de frente
                var c = Mathf.Clamp01(t / centerSeconds);
                centerTurnsNow = done ? 0f : centerTurns * (1f - (1f - c) * (1f - c) * (1f - c));
            }
        }

        [Header("Line cleaner (cápsula 3D)")]
        public LineV2Settings lineV2 = new LineV2Settings();
    }

    public sealed class LineV2Entry : MonoBehaviour
    {
        const string Folder = "Boosters/LineV4/";
        const int Frames = 60, CoreFrames = 30, Columns = 8, Cell = 256;

        // Tamanho do quadro inteiro, em unidades do desenho da peça (que o prefab ainda reduz a 88%): a cápsula ocupa
        // ~87% do quadro. Com 1,8 a parte visível media 0,65 casa (menor que as peças comuns, de 0,76); com 2,3 fica em ~0,83 e com 2,1 em ~0,76.
        const float CanvasUnits = 2.1f;

        // Cápsula clássica (pontas vermelhas, miolo verde-água, faixas douradas): uma imagem só, em pé, sem quadros de giro.
        // Com ela ligada a peça não tem a animação em camadas; a chegada é o pulso comum dos power-ups.
        const string ClassicArt = "Boosters/LineClassic/line-cleaner-classic";
        /// Lado maior da cápsula clássica, em unidades do desenho da peça. Com 1,9 ela ficava maior que os outros
        /// power-ups (a arte ocupa a imagem inteira, sem margem); 1,75 deixa 8% menor.
        const float ClassicUnits = 1.75f;
        static bool classic = true;
        public static bool Classic
        {
            get => classic;
            set { if (classic != value) { classic = value; loaded = false; } }
        }

        static Sprite rest;
        static Sprite[] full, ends, core;
        static bool loaded;

        SpriteRenderer main, endsLayer;
        Func<Sprite, Material> materialFor;
        float age;
        bool running;

        static void Load()
        {
            loaded = true;
            full = ends = core = null; rest = null;
            if (classic)
            {
                var art = Resources.Load<Texture2D>(ClassicArt);
                if (art == null) return;
                art.wrapMode = TextureWrapMode.Clamp;
                rest = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f), Mathf.Max(art.width, art.height) / ClassicUnits, 0, SpriteMeshType.FullRect);
                rest.hideFlags = HideFlags.HideAndDontSave;
                full = new[] { rest };
                return;
            }
            var endsTexture = Resources.Load<Texture2D>(Folder + "line-cleaner-ends");
            var coreTexture = Resources.Load<Texture2D>(Folder + "line-cleaner-core");
            var restTexture = Resources.Load<Texture2D>(Folder + "line-cleaner-rest");
            if (endsTexture == null || coreTexture == null || restTexture == null) return;
            var ppu = Cell / CanvasUnits;
            Sprite Make(Texture2D texture, Rect rect)
            {
                texture.wrapMode = TextureWrapMode.Clamp;
                var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), ppu * rect.width / Cell, 0, SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            }
            Sprite[] Slice(Texture2D texture, int count)
            {
                var set = new Sprite[count];
                for (var i = 0; i < count; i++)      // quadro 0 no canto de cima à esquerda (a textura conta de baixo)
                    set[i] = Make(texture, new Rect((i % Columns) * Cell, texture.height - (i / Columns + 1) * Cell, Cell, Cell));
                return set;
            }
            ends = Slice(endsTexture, Frames);
            core = Slice(coreTexture, CoreFrames);
            rest = Make(restTexture, new Rect(0, 0, restTexture.width, restTexture.height));
            full = new[] { rest };
        }

        /// frames[0]: a peça inteira parada. capsSprite: o mesmo desenho (compatibilidade). false = arte ausente.
        public static bool TryGetArt(out Sprite[] frames, out Sprite capsSprite)
        {
            if (!loaded || full == null || full[0] == null) Load();
            frames = full; capsSprite = full != null ? full[0] : null;
            return full != null && full[0] != null;
        }

        static int Wrap(int value, int period) => ((value % period) + period) % period;

        /// Quadro das pontas para um giro delas (em voltas): a de cima gira +, a de baixo − no mesmo quadro.
        static int CapsFrame(float turns) => Wrap(Mathf.RoundToInt(turns * Frames), Frames);
        /// Quadro do miolo para um giro dele (em voltas): ele dá duas voltas a cada 60 quadros, então repete a cada 30.
        static int CenterFrame(float turns) => Wrap(Mathf.RoundToInt(turns * CoreFrames), CoreFrames);

        /// Monta as camadas num desenho de peça e começa a animação. materialFor: só para quem precisa de um material por
        /// textura (a janela de preview). Quem chama fora do jogo avança o tempo com Step; no jogo ela anda sozinha.
        public static LineV2Entry Begin(SpriteRenderer main, Func<Sprite, Material> materialFor = null)
        {
            if (main == null || !TryGetArt(out _, out _) || core == null) return null;      // clássica: sem camadas
            var entry = main.GetComponent<LineV2Entry>();
            if (entry == null) entry = main.gameObject.AddComponent<LineV2Entry>();
            entry.main = main;
            entry.materialFor = materialFor;
            if (entry.endsLayer == null) entry.endsLayer = entry.Layer("Line cleaner (pontas)");
            entry.age = 0f;
            entry.running = true;
            entry.Step(0f);
            return entry;
        }

        SpriteRenderer Layer(string name)
        {
            var go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(main.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.01f);      // um fio à frente do miolo, na mesma ordem
            return go.AddComponent<SpriteRenderer>();
        }

        /// Posiciona a animação no instante t (segundos desde o começo). Devolve true quando ela já terminou.
        public bool Step(float t)
        {
            if (main == null) return true;
            var settings = PowerUpVfx.IsAvailable ? PowerUpVfx.Player.lineV2 : null;
            if (settings == null) settings = fallback ?? (fallback = new PowerUpVfxPlayer.LineV2Settings());
            return Step(t, settings);
        }

        static PowerUpVfxPlayer.LineV2Settings fallback;

        void Show(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer.sprite == sprite) return;
            renderer.sprite = sprite;
            if (materialFor != null) renderer.sharedMaterial = materialFor(sprite);
        }

        public bool Step(float t, PowerUpVfxPlayer.LineV2Settings settings)
        {
            if (main == null || full == null) return true;
            settings.Pose(t, out var capsTurns, out var centerTurns, out var done);
            if (done) { Finish(); return true; }
            Show(main, core[CenterFrame(centerTurns)]);
            if (endsLayer != null)
            {
                Show(endsLayer, ends[CapsFrame(capsTurns)]);
                // as pontas ficam na mesma camada e ordem do miolo, com a mesma cor e máscara (uma camada não cobre a outra)
                endsLayer.enabled = main.enabled;
                endsLayer.sortingLayerID = main.sortingLayerID;
                endsLayer.sortingOrder = main.sortingOrder;
                endsLayer.color = main.color;
                endsLayer.maskInteraction = main.maskInteraction;
            }
            return false;
        }

        /// Termina a animação na hora, na pose de descanso (a peça vai ser usada, movida ou devolvida ao pool).
        public void Finish()
        {
            running = false;
            if (endsLayer != null) endsLayer.enabled = false;
            if (main != null && rest != null) Show(main, rest);
        }

        /// O desenho é um dos quadros da cápsula (parada, miolo ou pontas)?
        public static bool IsArt(Sprite sprite)
        {
            if (sprite == null || rest == null) return false;
            var texture = sprite.texture;
            return texture == rest.texture || (core != null && core.Length > 0 && texture == core[0].texture) || (ends != null && ends.Length > 0 && texture == ends[0].texture);
        }

        /// Devolve a cápsula parada se outra coisa trocou o desenho da peça (a cor aplicada depois de nascer e a entrada
        /// antiga do Animator recolocam o desenho do prefab, que é o X: acontecia nas peças criadas no fim da fase).
        public static void Guard(SpriteRenderer main)
        {
            if (main == null || IsArt(main.sprite) || !TryGetArt(out _, out _)) return;
            main.sprite = rest;
        }

        public static void Finish(SpriteRenderer main)
        {
            var entry = main != null ? main.GetComponent<LineV2Entry>() : null;
            if (entry != null) entry.Finish();
        }

        void Update()
        {
            if (!running || !Application.isPlaying) return;
            age += Time.deltaTime;
            Step(age);
        }

        void OnDisable()
        {
            running = false;
            if (endsLayer != null) endsLayer.enabled = false;
        }
    }

    /// Line cleaner no tabuleiro: troca o desenho da peça listrada pela cápsula. A arte é em pé (limpa a coluna); a peça
    /// que limpa a linha usa a mesma arte deitada.
    public static class LineV2Visual
    {
        public static void Attach(SweetSugar.Scripts.Items.Item item)
        {
            if (item == null || !LineV2Entry.TryGetArt(out var frames, out _)) return;
            var main = item.GetSpriteRenderer();
            if (main == null) return;
            LineV2Entry.Finish(main);
            main.sprite = frames[0];
            main.transform.localRotation = Quaternion.identity;
            LineV2Orientation.Attach(item, main.transform);      // deitada (linha) ou em pé (coluna), sem o Animator desfazer
        }

        public static bool Uses(SweetSugar.Scripts.Items.Item item) =>
            item is SweetSugar.Scripts.Items.ItemStriped && item.currentType != SweetSugar.Scripts.Items.ItemsTypes.CROSS_X;
    }
}
