// O line cleaner (candy roll) tem dois renders com luz própria (deitado e em pé) e uma folha de giro das tampas por eixo.
// Os ajustes antigos de entrada em camadas continuam disponíveis para a arte LineV4.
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

    // Line cleaner = candy roll: rolo listrado entre dois anéis dourados, com uma tampa roxa em ponta de cada lado.
    // nucleo-H / nucleo-V: a peça parada (deitada / em pé). giro-H / giro-V: as tampas dando uma volta, uma para cada
    // lado (o quadro 0 é a peça parada). Renders e scripts: Tools/models3d/Candy-Roll.
    public static class CrimsonLine
    {
        const string Folder = "Boosters/LineCrimson/";
        const int Columns = 8;
        const float CanvasUnits = 2.06f;      // tamanho no tabuleiro (era 1.84)
        /// Só para a janela de preview, que iguala o tamanho dos ícones: o mesmo aumento do tabuleiro.
        public static float PreviewScale = 1.12f;
        /// Quanto do quadro o rolo ocupa no comprimento e na largura (o render deixa margem em volta).
        public const float VisibleLength = .80f;
        public const float VisibleWidth = .67f;
        /// Onde começa a tampa roxa, a partir do centro, em fração do quadro (as pontas que voam no uso saem daí).
        public const float CapStart = .1664f;
        /// Giro das tampas na chegada ao tabuleiro: duração (segundos), voltas e quanto freia no fim (0 = velocidade
        /// constante; 1 = freia muito e o último quadro demora).
        public const float Duration = 0.8f;
        public static float ArrivalTurns = 2f, ArrivalBrake = 0.6f;
        /// Parado, de vez em quando as tampas dão um giro: uma vez a cada IdleWindow segundos, num instante sorteado
        /// depois de IdleQuiet; o giro leva IdleSeconds e dá IdleTurns voltas.
        public static float IdleWindow = 5.5f, IdleQuiet = 1.5f, IdleSeconds = 0.7f, IdleTurns = 1f;
        /// Desligado = peça sempre parada (sem giro na chegada nem de vez em quando).
        public static bool Spin = true;

        /// Voltas das tampas no instante t (segundos desde que a peça chegou). seed: muda os instantes dos giros de uma
        /// peça para outra, para não girarem todas juntas.
        public static float Turns(float t, float seed = 0f)
        {
            if (t < 0f) return 0f;
            if (t < Duration)
            {
                var u = t / Duration;
                return ArrivalTurns * Mathf.Lerp(u, 1f - (1f - u) * (1f - u), ArrivalBrake);
            }
            var window = Mathf.Max(IdleWindow, IdleSeconds + 0.1f);
            var since = t - Duration;
            var index = Mathf.Floor(since / window);
            var quiet = Mathf.Min(IdleQuiet, window - IdleSeconds);
            var chance = Mathf.Abs(Mathf.Sin(index * 12.9898f + seed * 78.233f) * 43758.5453f) % 1f;
            var start = quiet + chance * (window - IdleSeconds - quiet);
            var v = (since - index * window - start) / IdleSeconds;
            if (v <= 0f || v >= 1f) return 0f;
            return IdleTurns * v * v * (3f - 2f * v);
        }

        // Uma única folha compartilhada por direção. Os ícones não carregam as folhas.
        sealed class Axis
        {
            readonly string suffix;
            Sprite icon;
            Sprite[] frames;
            int sheetWidth;
            public Axis(string suffix) { this.suffix = suffix; }

            Sprite Make(Texture2D texture, Rect rect)
            {
                var sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f),
                    rect.width / CanvasUnits, 0, SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            }

            public Sprite Icon()
            {
                if (icon != null) return icon;
                var texture = Resources.Load<Texture2D>(Folder + "nucleo-" + suffix);
                if (texture == null) return null;
                icon = Make(texture, new Rect(0, 0, texture.width, texture.height));
                icon.name = texture.name;
                return icon;
            }

            public Sprite Frame(float turns)
            {
                if (!Spin) return Icon();
                if (frames == null || frames.Length == 0 || frames[0] == null || frames[0].texture == null || frames[0].texture.width != sheetWidth)
                {
                    var atlas = Resources.Load<Texture2D>(Folder + "giro-" + suffix);
                    if (atlas == null || atlas.width % Columns != 0 || atlas.height % (atlas.width / Columns) != 0) return Icon();
                    atlas.wrapMode = TextureWrapMode.Clamp;
                    int side = atlas.width / Columns, rows = atlas.height / side;
                    sheetWidth = atlas.width;
                    frames = new Sprite[Columns * rows];
                    for (int i = 0; i < frames.Length; i++)      // quadro 0 no canto de cima à esquerda (a textura conta de baixo)
                    {
                        frames[i] = Make(atlas, new Rect(i % Columns * side, (rows - 1 - i / Columns) * side, side, side));
                        frames[i].name = atlas.name + "-" + i;
                    }
                }
                var index = Mathf.RoundToInt(Mathf.Repeat(turns, 1f) * frames.Length) % frames.Length;
                return index == 0 ? Icon() : frames[index];      // parado = a imagem grande, mais nítida
            }

            public bool Owns(Sprite sprite) => sprite != null && (sprite == icon ||
                (frames != null && frames.Length > 0 && frames[0] != null && sprite.texture == frames[0].texture));
        }

        static readonly Axis horizontal = new Axis("H"), vertical = new Axis("V");
        public static Sprite Icon(bool across) => (across ? horizontal : vertical).Icon();
        /// O desenho da peça no instante seconds (desde a chegada): gira na chegada e, depois, de vez em quando.
        public static Sprite Frame(bool across, float seconds, float seed = 0f) => (across ? horizontal : vertical).Frame(Turns(seconds, seed));
        public static bool IsHorizontal(Sprite sprite) => horizontal.Owns(sprite);
        public static bool IsArt(Sprite sprite) => horizontal.Owns(sprite) || vertical.Owns(sprite);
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
        bool running, across;
        /// A animação de chegada ainda está tocando?
        public bool Running => running;

        static void Load()
        {
            loaded = true;
            full = ends = core = null; rest = null;
            if (classic)
            {
                rest = CrimsonLine.Icon(false);
                if (rest != null)
                {
                    full = new[] { rest };
                    return;
                }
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
            // No primeiro import o OnEnable da loja pode preceder a importação das texturas.
            // Reavalie a arte de reserva assim que o núcleo estiver disponível.
            if (!loaded || full == null || full[0] == null ||
                (classic && !CrimsonLine.IsArt(rest) && CrimsonLine.Icon(false) != null)) Load();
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
            // No tabuleiro o próprio LineV2Orientation mantém o ciclo durante e após o pulso de entrada.
            if (main == null || !TryGetArt(out _, out _)) return null;
            if (core == null && (materialFor == null || !CrimsonLine.IsArt(rest))) return null;
            var entry = main.GetComponent<LineV2Entry>();
            if (entry == null) entry = main.gameObject.AddComponent<LineV2Entry>();
            entry.main = main;
            entry.materialFor = materialFor;
            if (core != null && entry.endsLayer == null) entry.endsLayer = entry.Layer("Line cleaner (pontas)");
            entry.across = CrimsonLine.IsHorizontal(main.sprite);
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
            if (CrimsonLine.IsArt(rest))
            {
                if (t >= CrimsonLine.Duration) { Finish(); return true; }
                Show(main, CrimsonLine.Frame(across, t));
                return false;
            }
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
            if (main != null && rest != null) Show(main, CrimsonLine.IsArt(rest) ? CrimsonLine.Icon(across) ?? rest : rest);
        }

        /// O desenho é um dos quadros da cápsula (parada, miolo ou pontas)?
        public static bool IsArt(Sprite sprite)
        {
            if (CrimsonLine.IsArt(sprite)) return true;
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

    /// A orientação é definida pelo tipo lógico da peça, inclusive depois de uma troca.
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
            LineV2Orientation.Attach(item, main.transform);
        }

        public static bool Uses(SweetSugar.Scripts.Items.Item item) =>
            item is SweetSugar.Scripts.Items.ItemStriped &&
            (item.currentType == SweetSugar.Scripts.Items.ItemsTypes.HORIZONTAL_STRIPED ||
             item.currentType == SweetSugar.Scripts.Items.ItemsTypes.VERTICAL_STRIPED);
    }
}
