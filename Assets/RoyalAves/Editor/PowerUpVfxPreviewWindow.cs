using System.Collections.Generic;
using System.Linq;
using RoyalAves.Effects;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Items._Interfaces;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    /// Menu Royal Magic/Preview de efeitos. Dispara os efeitos mágicos (match 3/4/5/L, bombas de raio 1-3 e encadeadas, line
    /// cleaner nos 4 sentidos) num tabuleiro de mentira, quantas vezes quiser, com câmera lenta, zoom e os parâmetros do prefab
    /// ao lado (gravados na hora). No Play, a parte de baixo dispara os efeitos NO JOGO REAL, com as animações originais
    /// (cacos das peças, metades do foguete) funcionando junto.
    public sealed class PowerUpVfxPreviewWindow : EditorWindow
    {
        const int Cols = 9, Rows = 7;

        PreviewRenderUtility preview;
        GameObject root;
        PowerUpVfxPlayer prefab, player;
        readonly SpriteRenderer[,] pieces = new SpriteRenderer[Cols, Rows];
        readonly Color[,] pieceColors = new Color[Cols, Rows];
        Sprite pieceSprite, tileSprite;
        // Arte real do jogo: sprites das peças (Resources/Items/Item) e ícones dos power-ups (prefabs de Resources/Items).
        readonly int[,] pieceKinds = new int[Cols, Rows];
        readonly Sprite[,] baseSprites = new Sprite[Cols, Rows];
        Sprite[] realPieces;
        Sprite iconLightBall, iconBomb, iconRocketH, iconRocketV, iconSeeker;
        Sprite[] ballFrames, seekerFrames;      // quadros de giro reais (globo e hélice)
        const float PieceSize = 0.8f;
        // A casa de verdade do jogo (Blocks/EmptySquare): a arte item_spot_01 com 0,84 unidade, numa grade de 0,82.
        const string TilePath = "Assets/SweetSugar/Textures_png/Items/item_spot_01.png";
        const float TileSize = 0.84f / 0.82f;
        bool realTile;
        float pieceScale;                       // uma escala só para todas as peças, como no jogo (cada joia fica do tamanho que foi desenhada)
        Material spriteMaterial;
        // Um material por textura: no preview a Unity junta os sprites num lote e desenha todos com a textura do primeiro.
        readonly Dictionary<Texture, Material> materialByTexture = new Dictionary<Texture, Material>();

        Material MaterialFor(Sprite sprite)
        {
            var texture = sprite != null ? sprite.texture : null;
            if (texture == null) return spriteMaterial;
            if (TntBox.IsRest(sprite) && BombPress.RubyMaterial != null) return BombPress.RubyMaterial;
            if (materialByTexture.TryGetValue(texture, out var material) && material != null) return material;
            material = new Material(spriteMaterial) { hideFlags = HideFlags.HideAndDontSave, mainTexture = texture };
            materialByTexture[texture] = material;
            return material;
        }
        UnityEditor.Editor editor;

        sealed class Pending { public float time; public Vector2Int cell; }
        readonly List<Pending> hides = new List<Pending>();
        readonly List<System.Action> queued = new List<System.Action>();
        readonly List<float> queuedTimes = new List<float>();

        float clock, speed = 0.6f, zoom = 1f;
        bool paused, loop;
        System.Action lastAction;
        double lastTime, nextLoopAt;
        Vector2 scroll;
        bool needsRebuild;

        [MenuItem("Royal Magic/Preview de efeitos")]
        static void Open()
        {
            var window = GetWindow<PowerUpVfxPreviewWindow>("Power-ups VFX");
            window.minSize = new Vector2(1000, 620);
        }

        void OnEnable()
        {
            EditorApplication.update += OnUpdate;
            lastTime = EditorApplication.timeSinceStartup;
        }

        void OnDisable()
        {
            LightBallLaserV2.StopStraySounds();
            EditorApplication.update -= OnUpdate;
            Teardown();
            StopPreviewSounds();
            if (editor != null) DestroyImmediate(editor);
        }

        void Teardown()
        {
            if (player != null) DestroyImmediate(player.gameObject);
            player = null;
            if (preview != null) { preview.Cleanup(); preview = null; }
            foreach (var material in materialByTexture.Values) if (material != null) DestroyImmediate(material);
            materialByTexture.Clear();
            root = null;
        }

        // ------------------------------------------------------------------------------------------ montagem

        bool EnsureReady()
        {
            if (prefab == null)
            {
                if (!System.IO.File.Exists(PowerUpVfxBuilder.PrefabPath)) PowerUpVfxBuilder.Build();
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(PowerUpVfxBuilder.PrefabPath);
                prefab = go != null ? go.GetComponent<PowerUpVfxPlayer>() : null;
                if (prefab == null) return false;
            }
            if (preview != null && root != null && player != null && !needsRebuild) return true;

            Teardown();
            needsRebuild = false;
            preview = new PreviewRenderUtility();
            var camera = preview.camera;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.05f, 0.13f, 1f);
            camera.orthographic = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;

            if (pieceSprite == null) pieceSprite = MakeRounded(64, 0.28f);
            LoadGameArt();
            if (tileSprite == null || !realTile)
            {
                var tile = AssetDatabase.LoadAssetAtPath<Sprite>(TilePath);
                realTile = tile != null;
                tileSprite = realTile ? tile : MakeRounded(64, 0.18f);
            }
            if (spriteMaterial == null) spriteMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };

            root = new GameObject("Tabuleiro de teste");
            preview.AddSingleGO(root);
            BuildBoard();

            player = Instantiate(prefab);
            player.name = "Player (preview)";
            player.manual = true;
            player.viewCamera = preview.camera;
            preview.AddSingleGO(player.gameObject);
            return true;
        }

        void LoadGameArt()
        {
            var item = Resources.Load<GameObject>("Items/Item");
            var colorable = item != null ? item.GetComponentInChildren<IColorableComponent>(true) : null;
            realPieces = colorable != null && colorable.Sprites.Count > 0 && colorable.Sprites[0].Sprites != null
                ? colorable.Sprites[0].Sprites.Where(sprite => sprite != null).Take(5).ToArray() : new Sprite[0];
            var largest = 0f;
            foreach (var piece in realPieces) largest = Mathf.Max(largest, Mathf.Max(piece.bounds.size.x, piece.bounds.size.y));
            pieceScale = largest > 0f ? PieceSize / largest : 0f;
            iconLightBall = IconOf("MULTICOLOR");
            // poção de cores: a arte nova do color bomb (o líquido vivo é ligado em StepFuses)
            if (ColorPotion.HasArt) iconLightBall = ColorPotion.RestSprite;
            // orbe cósmico: a arte atual do color bomb (chegada e giro pelos quadros do LightGlobe, raios Tesla em StepFuses)
            if (CosmicOrb.Active) iconLightBall = CosmicOrb.Rest(CosmicOrb.BoardSide);
            ColorPotion.PreviewSound = PlayPreviewSound;      // os sons da poção tocam aqui na janela também
            FireworkRocket.PreviewSound = PlayPreviewSound; FireworkRocket.PreviewLoop = PlayPreviewLoop;
            BoosterSounds.PreviewSound = PlayPreviewSound;
            iconBomb = IconOf("PACKAGE");
            // "line" é o line cleaner de verdade (a mesma arte para os dois sentidos: em pé = vertical, deitado = horizontal,
            // como o LineV2Visual faz no jogo); o X cleaner é outra peça, com ícone e disparo próprios
            iconX = IconOf("CROSS_X");
            iconRocketH = iconRocketV = LineV2Entry.TryGetArt(out var lineFrames, out _) && lineFrames.Length > 0 ? lineFrames[0] : iconX;
            if (CrimsonLine.IsArt(iconRocketV)) iconRocketH = CrimsonLine.Icon(true);
            iconSeeker = IconOf("MARMALADE");
            // fogo de artifício: a arte nova do seeker (o pavio aceso é ligado em StepFuses)
            if (FireworkRocket.HasArt) iconSeeker = FireworkRocket.RestSprite;
            var ballPrefab = Resources.Load<GameObject>("Items/MULTICOLOR");
            var ballItem = ballPrefab != null ? ballPrefab.GetComponentInChildren<SweetSugar.Scripts.Items.ItemMulticolor>(true) : null;
            ballFrames = ballItem != null && ballItem.SpinFrames != null && ballItem.SpinFrames.Length > 0 ? ballItem.SpinFrames : null;
            // globo de luz: os quadros da ativação (metades girando em sentidos opostos), como o LightGlobe liga no jogo
            if (ballFrames == null && LightGlobe.IsRest(iconLightBall)) ballFrames = LightGlobe.SpinFrames(iconLightBall);
            var seekerPrefab = Resources.Load<GameObject>("Items/MARMALADE");
            var seekerFly = seekerPrefab != null ? seekerPrefab.GetComponentInChildren<SweetSugar.Scripts.Items.MarmaladeFly>(true) : null;
            seekerFrames = seekerFly != null && seekerFly.SpinFrames != null && seekerFly.SpinFrames.Length > 0 ? seekerFly.SpinFrames : null;
        }

        // Toca um som no editor, fora do Play (a ferramenta de prévia de áudio do Unity é interna: vai por reflexão).
        // Sons do jogo nesta janela: no jogo quem toca é o SoundBase (que não existe aqui); os clipes vêm do prefab dele e do GameSounds.
        SweetSugar.Scripts.SoundBase gameSounds;
        readonly Dictionary<AudioClip, float> sfxAt = new Dictionary<AudioClip, float>();
        SweetSugar.Scripts.SoundBase Sounds
        {
            get
            {
                if (gameSounds == null)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SweetSugar/Prefabs/SoundBase.prefab");
                    gameSounds = prefab != null ? prefab.GetComponent<SweetSugar.Scripts.SoundBase>() : null;
                }
                return gameSounds;
            }
        }
        AudioClip MatchClip => RoyalAves.Audio.GameSounds.MatchBreak != null ? RoyalAves.Audio.GameSounds.MatchBreak : Sounds != null && Sounds.destroy != null && Sounds.destroy.Length > 0 ? Sounds.destroy[0] : null;
        AudioClip BoomClip => Resources.Load<AudioClip>("Audio/explosao-som");
        AudioClip LineClip => Sounds != null ? Sounds.strippedExplosion : null;
        AudioClip CastClip => RoyalAves.Audio.GameSounds.TalismanCast != null ? RoyalAves.Audio.GameSounds.TalismanCast : Sounds != null ? Sounds.colorBombExpl : null;
        AudioClip SeekerClip => Sounds != null ? Sounds.helixLaunch : null;
        /// Toca um som do jogo; "gap" evita repetir o mesmo som várias vezes no mesmo instante (várias peças quebrando juntas).
        void Sfx(AudioClip clip, float gap = 0.1f)
        {
            if (clip == null) return;
            if (sfxAt.TryGetValue(clip, out var at) && clock - at >= 0f && clock - at < gap) return;
            sfxAt[clip] = clock;
            PlayPreviewSound(clip, 1f);
        }

        // ---- sons da janela
        // O player de pré-escuta do editor (AudioUtil) toca um clipe por vez: um som novo cortava o anterior (o estouro da
        // bomba sumia atrás de outro som, por exemplo). Aqui a janela tem um objeto escondido com várias fontes de áudio:
        // cada som pega uma fonte livre, então eles tocam por cima um do outro como no jogo.
        const string SoundRootName = "Preview de efeitos (sons)";
        const int SoundVoices = 14;
        static GameObject soundRoot;
        static AudioSource[] soundVoices;
        static int soundNext;

        static void EnsureSoundVoices()
        {
            if (soundRoot != null && soundVoices != null && soundVoices.Length == SoundVoices && soundVoices[0] != null) return;
            foreach (var old in Resources.FindObjectsOfTypeAll<GameObject>())      // sobra de antes de uma recompilação
                if (old != null && old.name == SoundRootName && old.hideFlags == HideFlags.HideAndDontSave) DestroyImmediate(old);
            soundRoot = new GameObject(SoundRootName) { hideFlags = HideFlags.HideAndDontSave };
            soundVoices = new AudioSource[SoundVoices];
            for (var i = 0; i < SoundVoices; i++)
            {
                var voice = soundRoot.AddComponent<AudioSource>();
                voice.playOnAwake = false; voice.loop = false; voice.spatialBlend = 0f; voice.dopplerLevel = 0f;
                voice.bypassEffects = true; voice.bypassListenerEffects = true; voice.bypassReverbZones = true; voice.ignoreListenerPause = true;
                soundVoices[i] = voice;
            }
        }

        static void StopPreviewSounds()
        {
            if (soundRoot != null) DestroyImmediate(soundRoot);
            soundRoot = null; soundVoices = null;
        }

        static void PlayPreviewSound(AudioClip clip, float volume)
        {
            if (clip == null) return;
            EnsureSoundVoices();
            AudioSource free = null;
            for (var i = 0; i < SoundVoices && free == null; i++)
            {
                var voice = soundVoices[(soundNext + i) % SoundVoices];
                if (!voice.isPlaying) free = voice;
            }
            if (free == null) free = soundVoices[soundNext % SoundVoices];      // todas ocupadas: corta a mais antiga
            soundNext = (System.Array.IndexOf(soundVoices, free) + 1) % SoundVoices;
            free.Stop(); free.loop = false; free.clip = clip; free.volume = Mathf.Clamp01(volume); free.Play();
        }

        // Som em loop (as batidas de asa do seeker): toca até quem pediu mandar parar.
        static System.Action PlayPreviewLoop(AudioClip clip, float volume)
        {
            if (clip == null) return null;
            PlayPreviewSound(clip, volume);
            var voice = soundVoices[(soundNext + SoundVoices - 1) % SoundVoices];
            voice.loop = true;
            return () => { if (voice != null && voice.clip == clip && voice.loop) { voice.loop = false; voice.Stop(); } };
        }



        /// O sprite principal de um prefab de item: o filho "Sprite" se existir, senão o maior; por último, a primeira cor do item.
        static Sprite IconOf(string resource)
        {
            var go = Resources.Load<GameObject>("Items/" + resource);
            if (go == null) return null;
            var renderer = go.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.sprite != null)
                .OrderByDescending(r => r.name == "Sprite").ThenByDescending(r => r.sprite.bounds.size.x * r.sprite.bounds.size.y).FirstOrDefault();
            if (renderer != null) return renderer.sprite;
            var colorable = go.GetComponentInChildren<IColorableComponent>(true);
            return colorable != null && colorable.Sprites.Count > 0 && colorable.Sprites[0].Sprites.Length > 0 ? colorable.Sprites[0].Sprites[0] : null;
        }

        /// Troca o desenho de uma casa (por exemplo, pelo ícone do power-up que vai disparar); ResetBoard devolve a peça.
        Sprite iconX;

        bool IsLineIcon(Sprite sprite) => sprite != null && (sprite == iconRocketH || sprite == iconRocketV || (CrimsonLine.IsArt(sprite) && CrimsonLine.IsArt(iconRocketV))) && sprite != iconX;      // os quadros do giro também são o line cleaner

        /// Deita (horizontal) ou deixa em pé (vertical) o desenho do line cleaner.
        void TurnLine(SpriteRenderer sr, bool horizontal)
        {
            if (sr == null || !IsLineIcon(sr.sprite)) return;
            if (CrimsonLine.IsArt(sr.sprite))
            {
                sr.sprite = CrimsonLine.Icon(horizontal);
                sr.sharedMaterial = MaterialFor(sr.sprite);
                sr.transform.localRotation = Quaternion.identity;
            }
            else sr.transform.localRotation = Quaternion.Euler(0f, 0f, horizontal ? 90f : 0f);
        }

        // A cápsula do line cleaner ocupa a imagem inteira (as outras artes têm margem em volta), então com a mesma
        // conta ela saía maior que os outros power-ups; este fator deixa a cápsula do tamanho deles.
        const float LineIconScale = 0.9f;
        // A arte da poção tem margem em volta (a aura e a rolha precisam de espaço): este fator deixa o frasco do tamanho
        // dos outros power-ups.
        const float PotionIconScale = 1.16f;
        // O fogo de artifício ocupa a arte quase inteira na diagonal: um pouco menor para ficar do tamanho dos outros.
        const float FireworkIconScale = 0.92f;

        /// Escala de um desenho na janela para ele medir "size" casas no lado maior. As peças comuns usam todas a mesma
        /// escala (cada uma fica do tamanho com que foi desenhada, como no jogo).
        float ScaleFor(Sprite sprite, float size)
        {
            if (sprite == null) return 1f;
            if (pieceScale > 0f && size == PieceSize && realPieces != null && System.Array.IndexOf(realPieces, sprite) >= 0) return pieceScale;
            if (IsLineIcon(sprite) && !CrimsonLine.IsArt(sprite)) size *= LineIconScale;
            if (CrimsonLine.IsArt(sprite)) size *= CrimsonLine.PreviewScale;
            if (ColorPotion.IsRest(sprite)) size *= PotionIconScale;
            if (FireworkRocket.IsRest(sprite)) size *= FireworkIconScale;
            if (FireworkRocket.IsRest(sprite) && FireworkRocket.LanternArt) size *= FireworkRocket.LanternPreviewScale;      // a lanterna na proporção do jogo
            return size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        }

        void SetPiece(int c, int r, Sprite sprite, float size = PieceSize)
        {
            if (sprite == null || c < 0 || c >= Cols || r < 0 || r >= Rows) return;
            var piece = pieces[c, r];
            piece.transform.localRotation = Quaternion.identity;
            piece.sprite = sprite;
            piece.sharedMaterial = MaterialFor(sprite);
            piece.color = sprite == pieceSprite ? pieceColors[c, r] : Color.white;
            piece.transform.localScale = Vector3.one * ScaleFor(sprite, size);
        }

        /// Um objeto solto com o ícone real (ou o quadrado colorido, se o ícone não foi achado).
        SpriteRenderer MakeIcon(string label, Sprite icon, Color fallbackTint, Vector3 position, float size, int order)
        {
            if (CosmicOrb.IsRest(icon)) size *= CosmicOrb.BoardScale;      // a light ball aparece no tamanho do tabuleiro do jogo
            if (TntBox.Barrel && TntBox.IsRest(icon)) size *= TntBox.PreviewScale;      // o barril também: no jogo o quadro dele é maior que o de um ícone comum
            var made = Make(label, icon != null ? icon : pieceSprite, icon != null ? Color.white : fallbackTint, position, size, order);
            if (icon != null) made.transform.localScale = Vector3.one * ScaleFor(icon, size);
            return made;
        }

        void BuildBoard()
        {
            var colors = new[]
            {
                new Color(0.93f, 0.22f, 0.30f), new Color(0.22f, 0.78f, 0.38f), new Color(0.26f, 0.52f, 0.98f),
                new Color(1f, 0.80f, 0.16f), new Color(1f, 0.58f, 0.14f),
            };
            // o mesmo tabuleiro do jogo e do editor de fases: fundo, casas clara e escura em xadrez e moldura do kit
            var kit = RoyalAves.Meta.RoyalPostmanGameplayKit.Load();
            var kitBoard = kit != null && kit.squareLight != null && kit.squareDark != null;
            if (kitBoard && solidSprite == null) solidSprite = MakeSolid();
            var under = kitBoard && kit.squareUnder != null ? (Color)RoyalAves.Meta.BoardCellVisual.UnderFill(kit.squareUnder) : new Color(0.57f, 0.45f, 0.7f);
            var rng = new System.Random(11);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    if (kitBoard)
                    {
                        Make("Fundo", solidSprite, under, new Vector3(c, r, 0), 1.01f, -2);
                        Make("Casa", ((c + r) & 1) == 1 ? kit.squareDark : kit.squareLight, Color.white, new Vector3(c, r, 0), kit.tileFill, -1);
                    }
                    else Make("Casa", tileSprite, realTile ? Color.white : new Color(0.36f, 0.27f, 0.55f), new Vector3(c, r, 0), realTile ? TileSize : 0.93f, -1);
                    var kind = rng.Next(colors.Length);
                    var color = colors[kind];
                    var real = realPieces != null && realPieces.Length > 0 ? realPieces[kind % realPieces.Length] : null;
                    if (real != null)
                    {
                        kind %= realPieces.Length;
                        var sampled = PieceColors.Of(real);
                        if (sampled.a > 0.5f) color = sampled;
                    }
                    pieceKinds[c, r] = kind;
                    pieceColors[c, r] = color;
                    baseSprites[c, r] = real != null ? real : pieceSprite;
                    pieces[c, r] = Make("Peça", pieceSprite, color, new Vector3(c, r, 0), 0.74f, 1);
                    SetPiece(c, r, baseSprites[c, r]);
                }
            if (kitBoard && kit.HasBorder) BuildBorder(kit);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    shadows[c, r] = Make("Sombra", pieceSprite, Color.clear, new Vector3(c, r, 0), 0.74f, 0);
                    shadows[c, r].enabled = false;
                }
            StepShadows();
        }

        Sprite solidSprite;

        // Sombra das peças comuns, igual à do jogo (PieceShadow): a mesma arte borrada, a mesma opacidade e o mesmo
        // deslocamento, uma por casa, logo abaixo da peça. Como no jogo, power-up não tem sombra.
        readonly SpriteRenderer[,] shadows = new SpriteRenderer[Cols, Rows];

        void StepShadows()
        {
            if (root == null) return;
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    var shadow = shadows[c, r]; var piece = pieces[c, r];
                    if (shadow == null) continue;
                    var common = piece != null && piece.enabled && piece.gameObject.activeInHierarchy && piece.sprite != null
                                 && realPieces != null && System.Array.IndexOf(realPieces, piece.sprite) >= 0;
                    var art = common ? PieceShadow.ShadowOf(piece.sprite) : null;
                    shadow.enabled = art != null;
                    if (art == null) continue;
                    if (shadow.sprite != art) { shadow.sprite = art; shadow.sharedMaterial = MaterialFor(art); }
                    shadow.color = new Color(0f, 0f, 0f, PieceShadow.Opacity * piece.color.a);
                    var height = piece.sprite.bounds.size.y;
                    shadow.transform.SetPositionAndRotation(
                        piece.transform.TransformPoint(new Vector3(PieceShadow.Offset.x * height, PieceShadow.Offset.y * height, 0f)), piece.transform.rotation);
                    shadow.transform.localScale = piece.transform.lossyScale * PieceShadow.Scale;
                }
        }

        static Sprite MakeSolid()
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[16];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Moldura do kit em volta do tabuleiro retangular: quatro cantos e quatro faixas retas, com as mesmas contas
        // da moldura do jogo (espessura e afastamento em casas; a arte dos cantos já traz o arco).
        void BuildBorder(RoyalAves.Meta.RoyalPostmanGameplayKit kit)
        {
            float thickness = kit.borderThickness, offset = thickness * kit.borderOffset;
            float scale = thickness / kit.straight.rect.width;            // casas por pixel da arte
            float half = kit.straight.rect.width * 0.5f;
            float left = -0.5f - offset, right = Cols - 0.5f + offset, bottom = -0.5f - offset, top = Rows - 0.5f + offset;
            // sentido horário a partir do canto de cima à esquerda; "stubs" = para onde saem as duas pontas do canto
            var corners = new (Vector2 position, Sprite sprite, Vector2 stubs)[]
            {
                (new Vector2(left, top), kit.cornerUpLeft, new Vector2(1f, -1f)),
                (new Vector2(right, top), kit.cornerUpRight, new Vector2(-1f, -1f)),
                (new Vector2(right, bottom), kit.cornerDownRight, new Vector2(-1f, 1f)),
                (new Vector2(left, bottom), kit.cornerDownLeft, new Vector2(1f, 1f)),
            };
            SpriteRenderer Piece(string label, Sprite sprite, Vector2 centre, Vector2 size, float angle)
            {
                var go = new GameObject(label);
                go.transform.SetParent(root.transform, false);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
                // o centro do desenho (e não o pivô) vai para "centre"
                go.transform.localPosition = (Vector3)centre - go.transform.localRotation * Vector3.Scale(sprite.bounds.center, go.transform.localScale);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sharedMaterial = MaterialFor(sprite);
                sr.sortingOrder = 0;
                return sr;
            }
            for (var i = 0; i < corners.Length; i++)
            {
                var a = corners[i]; var b = corners[(i + 1) % corners.Length];
                var sizeA = a.sprite.rect.size * scale;
                Piece("Moldura (canto)", a.sprite, a.position + new Vector2(a.stubs.x * (sizeA.x - thickness) * 0.5f, a.stubs.y * (sizeA.y - thickness) * 0.5f), sizeA, 0f);
                var along = b.position - a.position;
                var horizontal = Mathf.Abs(along.x) > Mathf.Abs(along.y);
                float reachA = ((horizontal ? a.sprite.rect.width : a.sprite.rect.height) - half) * scale;
                float reachB = ((horizontal ? b.sprite.rect.width : b.sprite.rect.height) - half) * scale;
                float length = along.magnitude - reachA - reachB;
                if (length <= 0.01f) continue;
                var middle = a.position + along.normalized * (reachA + length * 0.5f);
                // a faixa reta da arte é em pé: deitada, gira um quarto de volta
                Piece("Moldura (faixa)", kit.straight, middle, new Vector2(thickness, length + 0.02f), horizontal ? 90f : 0f);
            }
        }

        static Sprite MakeRounded(int size, float radius)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            var r = radius * size;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - r), 0f);
                    var dy = Mathf.Max(Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - r), 0f);
                    var a = Mathf.Clamp01(0.5f - (Mathf.Sqrt(dx * dx + dy * dy) - r));
                    var shade = Mathf.Lerp(0.82f, 1f, y / (float)size);
                    texture.SetPixel(x, y, new Color(shade, shade, shade, a));
                }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        SpriteRenderer Make(string label, Sprite sprite, Color color, Vector3 position, float size, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * (size / sprite.bounds.size.x);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = MaterialFor(sprite);
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        // ------------------------------------------------------------------------------------------ disparos

        void ResetBoard()
        {
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    pieces[c, r].enabled = true;
                    pieces[c, r].transform.localPosition = new Vector3(c, r, 0);
                    SetPiece(c, r, baseSprites[c, r]);
                }
            hatPlan = null; staffPlan = null;
            ClearCombos();
            ClearBoosters();
            crossMock = null;
            hides.Clear(); queued.Clear(); queuedTimes.Clear();
            foreach (var flight in flights) if (flight.go != null) DestroyImmediate(flight.go);
            flights.Clear();
            if (mockBall != null) DestroyImmediate(mockBall);
            if (mockA != null) DestroyImmediate(mockA.gameObject);
            if (mockB != null) DestroyImmediate(mockB.gameObject);
            mockPlan = null;
            player?.StopAll();
            clock = 0f;
        }

        static Vector3 W(int c, int r) => new Vector3(c, r, 0f);

        void Fire(System.Action action)
        {
            lastAction = action;
            ResetBoard();
            action();
        }

        void HideAt(int c, int r, float time)
        {
            if (c < 0 || c >= Cols || r < 0 || r >= Rows) return;
            hides.Add(new Pending { time = clock + time, cell = new Vector2Int(c, r) });
        }

        void FireMatch(IList<Vector2Int> cells)
        {
            Fire(() =>
            {
                foreach (var cell in cells)
                {
                    Sfx(MatchClip, 0.05f); player.PlayMatch(W(cell.x, cell.y), pieceColors[cell.x, cell.y], 1f);
                    HideAt(cell.x, cell.y, 0.02f);
                }
            });
        }

        void FireBomb(int radius, int cx = Cols / 2, int cy = Rows / 2, bool keepBoard = false)
        {
            System.Action fire = () =>
            {
                SetPiece(cx, cy, iconBomb, 0.86f);
                System.Action boom = () =>
                {
                    var cells = new List<Vector3>(); var colors = new List<Color>();
                    for (var c = 0; c < Cols; c++)
                        for (var r = 0; r < Rows; r++)
                            if (Mathf.Abs(c - cx) <= radius && Mathf.Abs(r - cy) <= radius)
                            {
                                cells.Add(W(c, r)); colors.Add(pieceColors[c, r]);
                                HideAt(c, r, 0.05f + 0.025f * Mathf.Max(Mathf.Abs(c - cx), Mathf.Abs(r - cy)));
                            }
                    Sfx(BoomClip); player.PlayBomb(W(cx, cy), radius, 1f, cells, colors);
                };
                // barril TNT: balança e infla antes de explodir (como TntBarrelShake + a sequência de uso do jogo)
                var barrel = TntBox.Barrel && pieces[cx, cy] != null ? pieces[cx, cy].transform : null;
                if (barrel == null || TntBarrelShake.ArmSeconds <= 0f) { boom(); return; }
                var armScale = barrel.localScale; var armTurn = barrel.localRotation; var armSeconds = TntBarrelShake.ArmSeconds;
                var armSteps = Mathf.CeilToInt(armSeconds * 60f);
                for (var i = 1; i <= armSteps; i++)
                {
                    var at = armSeconds * i / armSteps;
                    After(at, () =>
                    {
                        if (barrel == null) return;
                        barrel.localScale = armScale * TntBarrelShake.SwellAt(at / armSeconds);
                        barrel.localRotation = armTurn * Quaternion.Euler(0f, 0f, TntBarrelShake.AngleAt(at));
                    });
                }
                After(armSeconds, () => { if (barrel != null) { barrel.localScale = armScale; barrel.localRotation = armTurn; } boom(); });
            };
            if (keepBoard) fire(); else Fire(fire);
        }

        // Girocóptero de mentira: espera parado (decolagem), voa em arco até o alvo (rastro + marcador) e bate (impacto).
        sealed class MockFlight { public GameObject go; public Vector3 start, control, end; public float startAt, time; public Vector2Int target; public bool marked; public System.Action onArrive;
            public SpriteRenderer body, rotor, load; public SpriteRenderer[] rotorGhosts, loadGhosts; public float windUp = MockWindUp; public ComboWhirl whirl; }
        // Redemoinhos de vento e fogo das duplas em voo (Giro + Line, Giro + Bomba).
        readonly List<ComboWhirl> whirls = new List<ComboWhirl>();
        readonly List<MockFlight> flights = new List<MockFlight>();
        const float MockWindUp = 0.35f;

        /// from: de onde decola (vazio = um canto); cargo: power-up que ele carrega; onArrive: o que acontece na chegada em vez do impacto normal.
        void LaunchSeeker(Vector2Int target, Vector3? origin = null, Sprite cargo = null, System.Action onArrive = null)
        {
            var from = target.x >= Cols / 2 ? new Vector2Int(1, 1) : new Vector2Int(Cols - 2, 1);
            var start = origin ?? W(from.x, from.y); var end = W(target.x, target.y);
            var distance = Vector3.Distance(start, end);
            var apex = Vector3.Lerp(start, end, 0.5f) + Vector3.up * Mathf.Max(1f, distance * 0.35f);
            var mockTime = Mathf.Clamp(distance / 6.2f, 0.42f, 1.15f);
            // fogo de artifício: o voo é dele (sobe reto, some por cima, volta pelo lado e estoura no alvo)
            // line + seeker / bomba + seeker com a arte própria: o personagem do combo voa como o seeker normal
            var comboArt = cargo != null && FireworkRocket.IsRest(iconSeeker) ? FireworkRocket.CargoSprite(cargo == iconBomb) : null;
            if ((cargo == null || comboArt != null) && FireworkRocket.IsRest(iconSeeker))
            {
                var rocket = MakeIcon("Fogo de artifício", comboArt != null ? comboArt : iconSeeker, Color.white, start, 0.86f, 6);
                rocket.sortingLayerName = player.sortingLayer; rocket.sortingOrder = player.sortingBase + 20;
                comboObjects.Add(rocket.gameObject);
                if (origin == null) pieces[from.x, from.y].enabled = false;
                var flown = FireworkRocket.Preview(rocket, MaterialFor);
                if (!rockets.Contains(flown)) rockets.Add(flown);
                FireworkRocket.Launch(rocket.transform, end, pieceColors[target.x, target.y], 1f, new Rect(-0.5f, -0.5f, Cols, Rows), () =>
                {
                    if (onArrive != null) onArrive(); else if (FireworkRocket.LanternArt) MatchAt(target.x, target.y); else HideAt(target.x, target.y, 0.02f);
                });
                return;
            }
            if (seekerFrames == null && SeekerBeetle.RocketMode && SeekerBeetle.HasBat)
            {
                // foguete: mesmo arco e mesmo tempo que o jogo calcula (MarmaladeFly com SeekerBeetle.Tuning)
                var rocket = SeekerBeetle.Tuning;
                apex = Vector3.Lerp(start, end, 0.5f) + Vector3.up * Mathf.Max(0.6f, distance * rocket.flyArc);
                mockTime = Mathf.Clamp(distance / Mathf.Max(0.5f, rocket.flySpeed), Mathf.Min(rocket.flySeconds.x, rocket.flySeconds.y), Mathf.Max(rocket.flySeconds.x, rocket.flySeconds.y));
            }
            var copter = MakeIcon("Girocóptero", iconSeeker, new Color(0.62f, 0.3f, 0.9f), start, 0.8f, 6);
            copter.sortingLayerName = player.sortingLayer; copter.sortingOrder = player.sortingBase + 20;
            flights.Add(new MockFlight { go = copter.gameObject, start = start, end = end, control = 2f * apex - (start + end) * 0.5f, startAt = clock, time = mockTime, target = target, onArrive = onArrive });
            if (cargo != null)
            {
                var load = MakeIcon("Carga", cargo, Color.white, start + Vector3.down * 0.32f, 0.5f, 6);
                load.sortingLayerName = player.sortingLayer; load.sortingOrder = player.sortingBase + 19;
                load.transform.SetParent(copter.transform, true);
                // como no jogo: o seeker e a carga voam girando um em volta do outro (o corpo some; quem aparece é uma cópia em órbita)
                var rotorObject = new GameObject("Seeker em órbita") { hideFlags = HideFlags.HideAndDontSave };
                rotorObject.layer = copter.gameObject.layer;
                rotorObject.transform.SetParent(copter.transform, false);
                var rotor = rotorObject.AddComponent<SpriteRenderer>();
                rotor.sortingLayerName = player.sortingLayer;
                var pair = flights[flights.Count - 1];
                pair.body = copter; pair.rotor = rotor; pair.load = load; pair.windUp = SeekerCombo.WindUpSeconds; pair.time *= SeekerCombo.FlightTimeScale;
            }
            var top = seekerFrames == null ? TopOf(copter) : null;
            if (top != null) top.SetFlight(true);      // pião: gira no eixo o voo inteiro
            var bug = top == null ? BeetleOf(copter, true) : null;      // escaravelho: carapaça aberta e asas batendo o voo inteiro
            if (bug != null && bug.rig != null) bug.rig.FlightTarget = end;      // foguete: precisa do destino para as piruetas
            if (cargo != null && FireworkRocket.IsRest(iconSeeker))
            {
                // fogo de artifício com carga: redemoinho de vento e fogo em volta da dupla, com o som do giro (sem helicóptero)
                var whirl = ComboWhirl.Begin(copter.transform, 1f, SortingLayer.NameToID(player.sortingLayer), player.sortingBase + 20, true);
                if (whirl != null) { flights[flights.Count - 1].whirl = whirl; whirls.Add(whirl); comboObjects.Add(whirl.gameObject); }
                BoosterSounds.Play(BoosterSounds.ComboWhirl);
                return;
            }
            Sfx(SeekerClip); player.PlaySeekerFlight(copter.transform, 1f);
            if (seekerFrames == null && (bug == null || cargo != null)) player.PlaySeekerWhirl(copter.transform, 0f, 1f);      // vento de giro em volta, o voo inteiro
        }

        // ------------------------------------------------------------------------------------------ power-ups de uso
        // Flecha, martelo e canhão: os efeitos de verdade do jogo, com o tempo controlado por esta janela.

        ArrowFlightEffect arrowFx; float arrowStart;
        CannonFireRunner cannonFx; float cannonLast;
        SpriteRenderer hammerSr; float hammerStart; Vector2Int hammerCell; bool hammerHit;

        void ClearBoosters()
        {
            if (arrowFx != null) DestroyImmediate(arrowFx.gameObject);
            if (cannonFx != null) DestroyImmediate(cannonFx.gameObject);
            if (hammerSr != null) DestroyImmediate(hammerSr.gameObject);
            if (hammer3D != null) DestroyImmediate(hammer3D);
            arrowFx = null; cannonFx = null; hammerSr = null; hammer3D = null;
        }

        // ---- Martelo 3D (modelo de Tools/models3d/hammer, shader RoyalAves/Toon/Stylized3D)
        enum Hammer3DMode { Pose, Spin, Smash }
        GameObject hammer3D; Transform hammer3DModel; float hammer3DStart; Hammer3DMode hammer3DMode; bool hammer3DHit;
        static readonly Vector2Int Hammer3DCell = new Vector2Int(4, 3);
        const float Hammer3DShowScale = 2.05f, Hammer3DSmashScale = 1.05f;
        // No modelo: centro da cabeça na origem, meio da empunhadura em y = -1,28, meia-cabeça (até a face da ponteira) 0,845.
        const float Hammer3DGrip = 1.28f, Hammer3DHalfHead = 0.845f, Hammer3DMiddle = 0.61f;

        void FireHammer3D(Hammer3DMode mode)
        {
            Fire(() =>
            {
                var source = Hammer3DAssets.EnsurePrefab();
                if (source == null) return;
                hammer3D = new GameObject("Martelo 3D (pivô)");
                var model = (GameObject)Instantiate(source);
                model.name = "Martelo 3D";
                model.transform.SetParent(hammer3D.transform, false);
                hammer3DModel = model.transform;
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                {
                    renderer.sortingLayerName = player.sortingLayer;
                    renderer.sortingOrder = player.sortingBase + 20;
                }
                preview.AddSingleGO(hammer3D);
                hammer3DMode = mode; hammer3DStart = clock; hammer3DHit = false;
                StepHammer3D();
            });
        }

        static float EaseOutBack(float x) { const float c = 1.9f; x -= 1f; return 1f + (c + 1f) * x * x * x + c * x * x; }

        void StepHammer3D()
        {
            if (hammer3D == null) return;
            var t = clock - hammer3DStart;
            var pivot = hammer3D.transform;
            if (hammer3DMode != Hammer3DMode.Smash)
            {
                // Vitrine: no meio do tabuleiro, inclinado como a arte de referência (vista 3/4 com a ponta direita à mostra).
                var yaw = hammer3DMode == Hammer3DMode.Spin ? -32f + t * 70f : -32f;
                hammer3DModel.localPosition = new Vector3(0f, Hammer3DMiddle, 0f);
                pivot.position = new Vector3((Cols - 1) * 0.5f, (Rows - 1) * 0.5f, -4f);
                pivot.rotation = Quaternion.Euler(0f, 0f, -17f) * Quaternion.Euler(10f, yaw, 0f);
                pivot.localScale = Vector3.one * Hammer3DShowScale * Mathf.Min(1f, EaseOutBack(Mathf.Clamp01(t / 0.25f)));
                return;
            }

            // Golpe: pivô na empunhadura, à direita da peça. Aparece, pega impulso, desce e bate com a face da ponteira.
            var s = Hammer3DSmashScale;
            var target = W(Hammer3DCell.x, Hammer3DCell.y);
            hammer3DModel.localPosition = new Vector3(0f, Hammer3DGrip, 0f);
            pivot.position = target + new Vector3(Hammer3DGrip * s, 0.42f + Hammer3DHalfHead * s, -4f);
            const float popEnd = 0.16f, windEnd = 0.42f, hitAt = 0.54f, recoilEnd = 0.68f, holdEnd = 0.9f, end = 1.1f;
            float angle, scale = s, squash = 1f;
            if (t < popEnd) { angle = -10f; scale = s * EaseOutBack(t / popEnd); }
            else if (t < windEnd) { var k = (t - popEnd) / (windEnd - popEnd); angle = Mathf.Lerp(-10f, -42f, 1f - (1f - k) * (1f - k)); }
            else if (t < hitAt) { var k = (t - windEnd) / (hitAt - windEnd); angle = Mathf.Lerp(-42f, 90f, k * k * k); }
            else if (t < recoilEnd)
            {
                var k = (t - hitAt) / (recoilEnd - hitAt);
                angle = 90f - 14f * Mathf.Sin(k * Mathf.PI);
                squash = 1f - 0.12f * Mathf.Sin(Mathf.Min(1f, k * 2f) * Mathf.PI);
            }
            else if (t < holdEnd) angle = 90f;
            else if (t < end) { angle = 90f; scale = s * (1f - Mathf.SmoothStep(0f, 1f, (t - holdEnd) / (end - holdEnd))); }
            else { DestroyImmediate(hammer3D); hammer3D = null; return; }

            pivot.rotation = Quaternion.Euler(0f, 0f, angle) * Quaternion.Euler(8f, -24f, 0f);
            pivot.localScale = new Vector3(scale * (2f - squash), scale * squash, scale);
            if (!hammer3DHit && t >= hitAt)
            {
                hammer3DHit = true;
                Sfx(MatchClip, 0.05f); player.PlayMatch(target, pieceColors[Hammer3DCell.x, Hammer3DCell.y], 1f);
                HideAt(Hammer3DCell.x, Hammer3DCell.y, 0f);
            }
        }

        /// Flecha: atravessa a linha do meio, da esquerda até a borda direita da tela.
        void FireArrow()
        {
            Fire(() =>
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(ArrowFlightBuilder.PrefabPath);
                var effect = source != null ? source.GetComponent<ArrowFlightEffect>() : null;
                if (effect == null) { Debug.LogWarning("Prefab da flecha não encontrado: " + ArrowFlightBuilder.PrefabPath); return; }
                const int row = 3;
                var positions = Enumerable.Range(0, Cols).Select(c => W(c, row)).ToList();
                arrowFx = ArrowFlightEffect.CreatePreview(effect, positions, 1f, i => { if (i >= 0) HideAt(i, row, 0f); }, preview.camera);
                preview.AddSingleGO(arrowFx.gameObject);
                arrowStart = clock;
            });
        }

        /// Canhão: entra embaixo da coluna do meio, acende o pavio e a bala sobe quebrando as peças.
        void FireCannon()
        {
            Fire(() =>
            {
                const int col = 4;
                var rows = Enumerable.Range(0, Rows).OrderBy(r => W(col, r).y).ToList();
                cannonFx = CannonFireEffect.CreatePreview(rows.Select(r => W(col, r)).ToList(), rows.Select(r => pieceColors[col, r]).ToList(),
                    i => { if (i >= 0 && i < rows.Count) HideAt(col, rows[i], 0f); }, preview.camera);
                if (cannonFx == null) { Debug.LogWarning("Arte do canhão não configurada (Resources/Effects/CannonFireEffectData)."); return; }
                preview.AddSingleGO(cannonFx.gameObject);
                cannonLast = clock;
            });
        }

        /// Martelo: aparece em cima da peça do meio, pega impulso e golpeia.
        // Cajado Arcano: o mesmo efeito do jogo, na coluna do meio do tabuleiro.
        void FireArcaneStaff()
        {
            Fire(() =>
            {
                const int col = 4;
                var rows = Enumerable.Range(0, Rows).OrderBy(r => W(col, r).y).ToList();
                var seconds = player.PlayArcaneStaff(rows.Select(r => W(col, r)).ToList(), rows.Select(r => pieceColors[col, r]).ToList(), 1f,
                    i => { Sfx(MatchClip, 0.05f); player.PlayMatch(W(col, rows[i]), pieceColors[col, rows[i]], 1f); HideAt(col, rows[i], 0f); });
                if (seconds <= 0f) Debug.LogWarning("Arte do Cajado Arcano não encontrada em Resources/Boosters/ArcaneStaff/staff.");
            });
        }

        // Rompe Tormenta: o mesmo efeito do jogo, na linha do meio do tabuleiro.
        void FireStormAxe()
        {
            Fire(() =>
            {
                const int row = 3;
                var positions = Enumerable.Range(0, Cols).Select(c => W(c, row)).ToList();
                var colors = Enumerable.Range(0, Cols).Select(c => pieceColors[c, row]).ToList();
                var seconds = player.PlayStormAxe(positions, colors, 1f, c => { Sfx(MatchClip, 0.05f); player.PlayMatch(W(c, row), pieceColors[c, row], 1f); HideAt(c, row, 0f); });
                if (seconds <= 0f) Debug.LogWarning("Arte do Rompe Tormenta não encontrada em Resources/Boosters/StormAxe (axe e target).");
            });
        }

        // Martelo do Trovão: o mesmo efeito do jogo, numa peça do meio do tabuleiro.
        void FireThor()
        {
            Fire(() =>
            {
                var cell = new Vector2Int(4, 3);
                var seconds = player.PlayThor(W(cell.x, cell.y), pieceColors[cell.x, cell.y], 1f, () => HideAt(cell.x, cell.y, 0f));
                if (seconds <= 0f) Debug.LogWarning("Arte do Martelo do Trovão não encontrada em Resources/Boosters/ThorHammer/hammer.");
            });
        }

        void FireHammer()
        {
            Fire(() =>
            {
                hammerCell = new Vector2Int(4, 3);
                if (!HammerSmashEffect.PreviewFrame(0f, out var first, out _, out _)) { Debug.LogWarning("Arte do martelo não configurada (Resources/Effects/HammerSmashEffectData)."); return; }
                hammerSr = Make("Martelo", first, Color.white, W(hammerCell.x, hammerCell.y), 1f, 6);
                hammerSr.sortingLayerName = player.sortingLayer; hammerSr.sortingOrder = player.sortingBase + 20;
                hammerStart = clock; hammerHit = false;
                StepBoosters();
            });
        }

        void StepBoosters()
        {
            if (arrowFx != null)
            {
                var t = clock - arrowStart;
                arrowFx.Evaluate(Mathf.Min(t, arrowFx.Duration));
                if (t > arrowFx.Duration) { DestroyImmediate(arrowFx.gameObject); arrowFx = null; }
            }
            if (cannonFx != null)
            {
                var dt = Mathf.Max(0f, clock - cannonLast); cannonLast = clock;
                if (cannonFx.IsRunning) cannonFx.Step(dt);
                else { DestroyImmediate(cannonFx.gameObject); cannonFx = null; }
            }
            if (hammerSr != null)
            {
                var t = clock - hammerStart;
                if (HammerSmashEffect.PreviewFrame(t, out var sprite, out var impactAt, out var scale))
                {
                    hammerSr.sprite = sprite; hammerSr.sharedMaterial = MaterialFor(sprite);
                    hammerSr.transform.localScale = Vector3.one * (scale / 1.2f);          // no jogo a casa tem 1,2; aqui tem 1
                    if (!hammerHit && t >= impactAt)
                    {
                        hammerHit = true;
                        Sfx(MatchClip, 0.05f); player.PlayMatch(W(hammerCell.x, hammerCell.y), pieceColors[hammerCell.x, hammerCell.y], 1f);
                        HideAt(hammerCell.x, hammerCell.y, 0f);
                    }
                }
                else { DestroyImmediate(hammerSr.gameObject); hammerSr = null; }
            }
            StepHammer3D();
        }

        // ------------------------------------------------------------------------------------------ Cross-X
        // A peça em camadas (base, mísseis, engrenagem) como CrossXVisual monta no jogo, e o disparo em cruz ou em X.

        sealed class MockCrossX { public SpriteRenderer body; public Transform rockets, gear; public int step = 1; public float sinceTurn, turnAge = -1f, last, gearAngle; }
        MockCrossX crossMock;

        MockCrossX MakeCrossX(Vector2Int cell)
        {
            if (!CrossXVisual.TryGetArt(out var bodySprite, out var rocketsSprite, out var gearSprite)) { Debug.LogWarning("Arte do Cross-X não encontrada em Resources/Boosters/CrossX."); return null; }
            pieces[cell.x, cell.y].enabled = false;
            var mock = new MockCrossX { body = Make("Cross-X", bodySprite, Color.white, W(cell.x, cell.y), 0.9f, 6), last = clock };
            SpriteRenderer Layer(string label, Sprite sprite, int order)
            {
                var go = new GameObject(label);
                go.transform.SetParent(mock.body.transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite; sr.sharedMaterial = MaterialFor(sprite); sr.sortingOrder = order;
                return sr;
            }
            mock.rockets = Layer("Mísseis", rocketsSprite, 7).transform;
            mock.gear = Layer("Engrenagem", gearSprite, 8).transform;
            comboObjects.Add(mock.body.gameObject);
            return mock;
        }

        /// Cross-X parado: a engrenagem gira sem parar e os mísseis trocam de modo (cruz ↔ X) de tempos em tempos.
        void FireCrossXIdle()
        {
            Fire(() =>
            {
                crossMock = MakeCrossX(new Vector2Int(4, 3));
                if (crossMock == null) return;
                player.PlayCrossXIdle(crossMock.body.transform, crossMock.rockets, 1f, false);
                StepCrossX();
            });
        }

        void StepCrossX()
        {
            var mock = crossMock;
            if (mock == null) return;
            if (mock.body == null) { crossMock = null; return; }
            var s = player.crossX;
            var dt = Mathf.Max(0f, clock - mock.last); mock.last = clock;
            mock.gearAngle -= s.gearSpin * dt;
            if (mock.turnAge >= 0f) { mock.turnAge += dt; if (mock.turnAge >= s.turnSeconds) mock.turnAge = -1f; }
            else
            {
                mock.sinceTurn += dt;
                if (mock.sinceTurn >= Mathf.Min(s.turnEvery, 2.5f)) { mock.sinceTurn = 0f; mock.step++; mock.turnAge = 0f; }      // no preview troca mais rápido, para dar para ver
            }
            var angle = mock.step * 45f;
            if (mock.turnAge >= 0f)
            {
                var u = Mathf.Clamp01(mock.turnAge / Mathf.Max(0.05f, s.turnSeconds));
                angle = (mock.step - 1) * 45f + 45f * (u * u * (3f - 2f * u) + 0.12f * Mathf.Sin(Mathf.PI * u) * (1f - u));
            }
            mock.rockets.localRotation = Quaternion.Euler(0f, 0f, -angle);
            var rocketScale = s.RocketScale(angle);
            mock.rockets.localScale = new Vector3(rocketScale, rocketScale, 1f);
            mock.gear.localRotation = Quaternion.Euler(0f, 0f, mock.gearAngle);
        }

        /// Disparo do Cross-X a partir do meio do tabuleiro: em cruz (linha + coluna) ou em X (as duas diagonais).
        void FireCrossX(bool diagonal) => Fire(() => BlastCrossX(new Vector2Int(4, 3), !diagonal, diagonal));

        /// Mísseis do Cross-X saindo de "origin": em cruz, em X ou nos dois (a junção de dois Cross-X).
        void BlastCrossX(Vector2Int origin, bool cross, bool diagonal)
        {
            {
                var cells = new List<Vector2Int>();
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++)
                    {
                        var dc = c - origin.x; var dr = r - origin.y;
                        if ((diagonal && Mathf.Abs(dc) == Mathf.Abs(dr)) || (cross && (dc == 0 || dr == 0))) cells.Add(new Vector2Int(c, r));
                    }
                // a ponta de cada braço é a casa mais distante naquele sentido
                var far = new Dictionary<Vector2Int, Vector2Int>();
                foreach (var cell in cells)
                {
                    var key = new Vector2Int(System.Math.Sign(cell.x - origin.x), System.Math.Sign(cell.y - origin.y));
                    if (key == Vector2Int.zero) continue;
                    if (!far.TryGetValue(key, out var best) || (cell - origin).sqrMagnitude > (best - origin).sqrMagnitude) far[key] = cell;
                }
                var o = W(origin.x, origin.y);
                var ends = far.Values.Select(cell => W(cell.x, cell.y)).ToList();
                Sfx(LineClip); player.PlayCrossX(o, ends, cells.Select(cell => W(cell.x, cell.y)).ToList(), cells.Select(cell => pieceColors[cell.x, cell.y]).ToList(), 1f);
                foreach (var cell in cells)
                {
                    var key = new Vector2Int(System.Math.Sign(cell.x - origin.x), System.Math.Sign(cell.y - origin.y));
                    var side = key == Vector2Int.zero ? 1f : Vector2.Distance(W(far[key].x, far[key].y), o);
                    HideAt(cell.x, cell.y, player.LineTimeAt(Vector2.Distance(W(cell.x, cell.y), o), side, 1f) + 0.04f);
                }
            }
        }

        void StepFlights()
        {
            // depois de recompilar os ganchos de som voltam vazios: religa sempre
            ColorPotion.PreviewSound = PlayPreviewSound; FireworkRocket.PreviewSound = PlayPreviewSound; FireworkRocket.PreviewLoop = PlayPreviewLoop; BoosterSounds.PreviewSound = PlayPreviewSound;
            StepCrossX();
            StepBoosters();
            StepDouble();
            StepHat();
            StepCombos();
            for (var i = flights.Count - 1; i >= 0; i--)
            {
                var flight = flights[i];
                var age = clock - flight.startAt - flight.windUp;
                if (flight.rotor != null && flight.body != null)
                {
                    // dupla: órbita achatada, quem está na frente desenha por cima, com rastro de giro
                    var spin = clock - flight.startAt;
                    flight.rotor.sprite = flight.body.sprite; flight.rotor.sharedMaterial = flight.body.sharedMaterial; flight.rotor.color = flight.body.color;
                    flight.body.enabled = false;
                    var size = flight.rotor.sprite != null ? flight.rotor.sprite.bounds.size.y : 1f;
                    var angle = spin * Mathf.PI * 2f * SeekerCombo.RevsPerSecond;
                    var amount = 0.35f + 0.65f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(spin / 0.35f));
                    var orbit = SeekerCombo.Orbit(angle, size, out var depth) * amount;
                    flight.rotor.transform.localPosition = orbit;
                    flight.rotor.transform.localScale = Vector3.one * (1f + 0.1f * depth);
                    flight.load.transform.localPosition = -orbit;
                    flight.rotor.sortingOrder = player.sortingBase + (depth >= 0f ? 21 : 19);
                    flight.load.sortingOrder = player.sortingBase + (depth >= 0f ? 19 : 21);
                    SeekerCombo.Blur(flight.rotor, ref flight.rotorGhosts, angle, size, 1f, amount);
                    SeekerCombo.Blur(flight.load, ref flight.loadGhosts, angle, size, -1f, amount);
                }
                // rotor novo: gira no próprio plano desde a decolagem (com carga pendurada fica parado, para a carga não rodar junto)
                if (seekerFrames == null && flight.go.transform.childCount == 0 && flight.go.GetComponent<SeekerBeetle>() == null)
                    flight.go.transform.localRotation = Quaternion.Euler(0f, 0f, -player.whirl.flightSpin * (clock - flight.startAt));
                if (age < 0f) continue;
                if (!flight.marked) { flight.marked = true; player.PlaySeekerMarker(flight.end, flight.time, 1f); }
                var u = Mathf.Clamp01(age / flight.time);
                var e = u * u * (3f - 2f * u);
                flight.go.transform.position = (1f - e) * (1f - e) * flight.start + 2f * (1f - e) * e * flight.control + e * e * flight.end;
                if (u < 1f) continue;
                if (flight.whirl != null) flight.whirl.End();
                if (flight.onArrive != null) flight.onArrive();
                else
                {
                    player.PlaySeekerImpact(flight.end, pieceColors[flight.target.x, flight.target.y], 1f);
                    HideAt(flight.target.x, flight.target.y, 0.04f);
                }
                DestroyImmediate(flight.go);
                flights.RemoveAt(i);
            }
        }

        void FireSeeker(Vector2Int cell)
        {
            Fire(() => LaunchSeeker(cell));
        }

        // Seeker luck no preview: mesma decolagem do seeker, com a arte luck no lugar da normal (a divisão em três vem do SeekerLuck, só no jogo).
        void WithLuck(System.Action launch)
        {
            var luck = FireworkRocket.LuckRestSprite;
            if (luck == null) { Debug.LogWarning("[Correio Mágico] Arte do seeker luck não encontrada (luck-rest)."); return; }
            var keep = iconSeeker; iconSeeker = luck;
            try { launch(); } finally { iconSeeker = keep; }
        }
        void FireSeekerLuck(Vector2Int cell) { Fire(() => WithLuck(() => LaunchSeeker(cell))); }
        void FireSeekersLuck()
        {
            Fire(() =>
            {
                var targets = new[] { new Vector2Int(2, 4), new Vector2Int(5, 2), new Vector2Int(7, 5) };
                for (var i = 0; i < targets.Length; i++)
                {
                    var target = targets[i];
                    queuedTimes.Add(clock + 0.15f * i);
                    queued.Add(() => WithLuck(() => LaunchSeeker(target)));
                }
            });
        }

        void FireSeekers()
        {
            Fire(() =>
            {
                var targets = new[] { new Vector2Int(2, 4), new Vector2Int(5, 2), new Vector2Int(7, 5) };
                for (var i = 0; i < targets.Length; i++)
                {
                    var target = targets[i];
                    queuedTimes.Add(clock + 0.3f * i);
                    queued.Add(() => LaunchSeeker(target));
                }
            });
        }

        // Light ball de mentira: carrega, conecta peça por peça (todas de uma cor, ou o tabuleiro todo) e explode tudo junto.
        GameObject mockBall;

        void FireLightBall(bool wholeBoard)
        {
            Fire(() =>
            {
                var origin = new Vector2Int(4, 3);
                var ball = MakeIcon("Light ball", iconLightBall, Color.white, W(origin.x, origin.y), 0.86f, 6);
                mockBall = ball.gameObject;
                pieces[origin.x, origin.y].enabled = false;
                var owner = ball.transform;
                // orbe: o uso novo (LightBallLaserV2), o mesmo do jogo
                if (!wholeBoard && LightBallLaserV2.Wants(ball))
                {
                    var chosenKind = pieceKinds[5, 3];
                    var picked = new List<Vector2Int>();
                    for (var c = 0; c < Cols; c++)
                        for (var r = 0; r < Rows; r++)
                            if ((c != origin.x || r != origin.y) && pieceKinds[c, r] == chosenKind) picked.Add(new Vector2Int(c, r));
                    FireLaserMock(ball, origin, picked);
                    return;
                }
                Spin(ball);
                var potionBall = ColorPotion.IsRest(ball.sprite);      // a poção tem o efeito dela (ColorPotion), sem a carga do globo
                if (!potionBall) { Sfx(CastClip); player.PlayLightBallCharge(owner, owner, 1f); }
                var kind = pieceKinds[5, 3];
                var targets = new List<Vector2Int>();
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++)
                        if ((c != origin.x || r != origin.y) && (wholeBoard || pieceKinds[c, r] == kind)) targets.Add(new Vector2Int(c, r));
                // rajada: todos os projéteis saem juntos depois da carga, e as peças somem quando eles chegam
                var volley = player.CastIsVolley;
                var step = volley ? 0f : wholeBoard ? 0.012f : 0.08f;
                var start = volley ? player.CastWindup : 0.3f;
                // poção: ferve, estoura (rolha e frasco) e solta um projétil por peça, na cor dela; a peça some quando ele chega
                if (potionBall)
                {
                    const float charge = 0.28f, fly = 0.36f;
                    var chosen = pieceColors[5, 3];
                    ColorPotion.Charge(owner, charge, chosen);
                    queuedTimes.Add(clock + charge);
                    queued.Add(() =>
                    {
                        ColorPotion.Burst(owner, chosen, 1f);
                        for (var i = 0; i < targets.Count; i++)
                        {
                            var target = targets[i];
                            ColorPotion.Shoot(owner, pieces[target.x, target.y].transform.position, pieceColors[target.x, target.y],
                                wholeBoard ? i * 0.004f : i * 0.015f, fly, 1f, () => HideAt(target.x, target.y, 0.02f));
                        }
                    });
                    return;
                }
                for (var i = 0; i < targets.Count; i++)
                {
                    var target = targets[i];
                    queuedTimes.Add(clock + start + step * i);
                    queued.Add(() => player.PlayLightBallBeam(owner, pieces[target.x, target.y].transform, pieceColors[target.x, target.y]));
                }
                queuedTimes.Add(clock + start + step * targets.Count + (volley ? player.CastSeconds : 0.3f));
                queued.Add(() =>
                {
                    player.DetonateLightBall(owner);
                    ball.enabled = false;
                    foreach (var target in targets) HideAt(target.x, target.y, 0.03f);
                });
            });
        }

        // Light ball (orbe) com o uso novo: carga, um laser por peça (ordem embaralhada, como se escolhesse), pausa e
        // todas estouram juntas. Tempos do LightBallLaserV2, os mesmos do ItemMulticolor.
        readonly List<LightBallLaserV2> laserCasts = new List<LightBallLaserV2>();
        float laserClock = -1f;

        void FireLaserMock(SpriteRenderer ball, Vector2Int origin, List<Vector2Int> targets)
        {
            Sfx(LightBallLaserV2.ChargeClip != null ? LightBallLaserV2.ChargeClip : CastClip);
            var rng = new System.Random(7);
            targets = targets.OrderBy(_ => rng.Next()).ToList();
            var cast = LightBallLaserV2.Begin(ball, 1f, true, MaterialFor);
            laserCasts.Add(cast); laserClock = clock;
            var step = LightBallLaserV2.StepFor(targets.Count);
            var start = LightBallLaserV2.Windup;
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                var shot = i;
                After(start + step * i, () => { cast.Fire(pieces[target.x, target.y].transform); Sfx(LightBallLaserV2.LaserClip(shot), 0f); });
            }
            After(start + step * targets.Count + LightBallLaserV2.Hold, () =>
            {
                cast.Finish();
                player.PlayMatch(W(origin.x, origin.y), new Color(0.75f, 0.4f, 1f), 1.2f);
                ball.enabled = false;
                Sfx(LightBallLaserV2.BurstClip != null ? LightBallLaserV2.BurstClip : BoomClip);
                foreach (var target in targets)
                {
                    Sfx(MatchClip, 0.05f);
                    player.PlayMatch(W(target.x, target.y), pieceColors[target.x, target.y], 1f);
                    HideAt(target.x, target.y, 0.02f);
                }
            });
        }

        void StepLasers()
        {
            var dt = laserClock >= 0f ? Mathf.Clamp(clock - laserClock, 0f, 0.1f) : 0f; laserClock = clock;
            for (var i = laserCasts.Count - 1; i >= 0; i--)
            {
                if (laserCasts[i] == null || !laserCasts[i].Running) { laserCasts.RemoveAt(i); continue; }
                laserCasts[i].ManualStep(dt);
            }
        }

        // Combinação de dois light balls: dois globos de mentira seguem o roteiro (órbita e colapso) e as peças somem quando a onda chega.
        PowerUpVfxPlayer.DoubleBallPlan mockPlan;
        SpriteRenderer mockA, mockB;
        float mockStart;

        // Junção de duas poções: elas se unem como as bombas, a poção unida superaquece (líquido vermelho, luz forte) e estoura
        // com a explosão da combinação dupla (as ondas que limpam o tabuleiro), sem a órbita nem o vórtice.
        void FireDoublePotion()
        {
            Fire(() =>
            {
                mockPlan = null;
                ColorPotion.MergeSound();      // vento das duas girando até se unirem
                var main = ComboIcon(iconLightBall, ComboA); var other = ComboIcon(iconLightBall, ComboB);
                Merge(main, other, () =>
                {
                    const float heat = 0.85f;      // tempo pegando fogo antes de estourar
                    other.enabled = false;
                    ColorPotion.Overheat(main.transform, heat);
                    After(heat, () =>
                    {
                        ColorPotion.Burst(main.transform, ColorPotion.HotColor, 1f);      // com o som da rolha saltando
                        ColorPotion.WaveSound();      // onda explosiva
                        var cells = new List<Vector3>(); var colors = new List<Color>();
                        for (var c = 0; c < Cols; c++)
                            for (var r = 0; r < Rows; r++)
                                if (!(c == ComboA.x && r == ComboA.y) && !(c == ComboB.x && r == ComboB.y)) { cells.Add(W(c, r)); colors.Add(pieceColors[c, r]); }
                        var s = player.doubleBall;
                        var plan = player.PlayDoubleLightBall(main.transform, main.transform, cells, colors, 1f, s.ExplodeT / s.speed);
                        if (plan == null) return;
                        for (var c = 0; c < Cols; c++)
                            for (var r = 0; r < Rows; r++)
                                if (!(c == ComboA.x && r == ComboA.y) && !(c == ComboB.x && r == ComboB.y)) HideAt(c, r, plan.HitTime(W(c, r)));
                    });
                });
            });
        }

        void FireDoubleBall()
        {
            if (ColorPotion.IsRest(iconLightBall)) { FireDoublePotion(); return; }
            Fire(() =>
            {
                var a = new Vector2Int(4, 3); var b = new Vector2Int(5, 3);
                mockA = MakeIcon("Light ball A", iconLightBall, Color.white, W(a.x, a.y), 0.86f, 6);
                mockB = MakeIcon("Light ball B", iconLightBall, new Color(1f, 0.9f, 0.95f), W(b.x, b.y), 0.86f, 6);
                foreach (var ball in new[] { mockA, mockB }) { ball.sortingLayerName = player.sortingLayer; ball.sortingOrder = player.sortingBase - 1; }
                pieces[a.x, a.y].enabled = false; pieces[b.x, b.y].enabled = false;
                var cells = new List<Vector3>(); var colors = new List<Color>();
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++)
                        if (!(c == a.x && r == a.y) && !(c == b.x && r == b.y)) { cells.Add(W(c, r)); colors.Add(pieceColors[c, r]); }
                if (!(LightBallDuo.Enabled && CosmicOrb.Active)) { Spin(mockA, false); Spin(mockB, false); }      // união nova: bolas nítidas, sem o giro borrado
                if (!(LightBallDuo.Enabled && CosmicOrb.Active)) Sfx(CastClip);      // a união nova toca os sons dela (energia e explosão)
                mockPlan = player.PlayDoubleLightBall(mockA.transform, mockB.transform, cells, colors, 1f);
                mockStart = clock;
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++)
                        if (!(c == a.x && r == a.y) && !(c == b.x && r == b.y)) HideAt(c, r, mockPlan.ExplodeAt + mockPlan.HitTime(W(c, r)));
            });
        }

        void StepDouble()
        {
            if (mockPlan == null || mockA == null || mockB == null) return;
            var t = clock - mockStart;
            if (t >= mockPlan.ExplodeAt) { mockA.enabled = false; mockB.enabled = false; return; }
            mockPlan.Pose(t, out var a, out var b, out var scaleA, out var scaleB, out var aInFront);
            mockA.transform.position = a; mockB.transform.position = b;
            var unit = ScaleFor(mockA.sprite, 0.86f);
            mockA.transform.localScale = Vector3.one * (unit * scaleA); mockB.transform.localScale = Vector3.one * (unit * scaleB);
            mockA.sortingOrder = aInFront ? mockPlan.FrontOrder : mockPlan.BackOrder;
            mockB.sortingOrder = aInFront ? mockPlan.BackOrder : mockPlan.FrontOrder;
        }

        // Chapéu de Mago de mentira: as peças do tabuleiro seguem o roteiro do redemoinho; depois o cajado troca a cor de algumas.
        PowerUpVfxPlayer.HatShufflePlan hatPlan;
        PowerUpVfxPlayer.StaffCastPlan staffPlan;
        readonly List<SpriteRenderer> hatPieces = new List<SpriteRenderer>();
        readonly List<Vector3> hatStart = new List<Vector3>(), hatTarget = new List<Vector3>(), hatScale = new List<Vector3>();
        readonly List<SpriteRenderer> staffPieces = new List<SpriteRenderer>();
        readonly List<Sprite> staffSprites = new List<Sprite>();
        float hatStartTime, staffStartTime;
        int staffNext;

        void FireHat()
        {
            Fire(() =>
            {
                hatPieces.Clear(); hatStart.Clear(); hatTarget.Clear(); hatScale.Clear();
                var colors = new List<Color>();
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++)
                    {
                        hatPieces.Add(pieces[c, r]); hatStart.Add(W(c, r)); hatScale.Add(pieces[c, r].transform.localScale); colors.Add(pieceColors[c, r]);
                    }
                hatTarget.AddRange(hatStart);
                var rng = new System.Random(5);
                for (var i = hatTarget.Count - 1; i > 0; i--)
                {
                    var j = rng.Next(i + 1);
                    (hatTarget[i], hatTarget[j]) = (hatTarget[j], hatTarget[i]);
                }
                hatPlan = player.PlayHatShuffle(hatPieces.Select(piece => piece.transform).ToList(), colors, new Vector3((Cols - 1) * 0.5f, (Rows - 1) * 0.5f, 0f), 1f);
                hatStartTime = clock;
            });
        }

        void StepHat()
        {
            if (hatPlan != null)
            {
                var t = clock - hatStartTime;
                for (var i = 0; i < hatPieces.Count; i++)
                {
                    hatPieces[i].transform.position = hatPlan.Pose(hatStart[i], hatTarget[i], t, out var scale);
                    hatPieces[i].transform.localScale = hatScale[i] * scale;
                }
                if (t < hatPlan.Seconds) return;
                for (var i = 0; i < hatPieces.Count; i++) { hatPieces[i].transform.position = hatTarget[i]; hatPieces[i].transform.localScale = hatScale[i]; }
                var magnetic = hatPlan.IsMagnet;
                hatPlan = null;
                if (magnetic) return;      // a ferradura só embaralha: sem cajado

                // cajado: troca a figura de algumas peças pela de outra cor
                staffPieces.Clear(); staffSprites.Clear(); staffNext = 0;
                var targets = new List<Vector3>(); var tints = new List<Color>();
                var rng = new System.Random(9);
                var kinds = realPieces != null ? realPieces.Length : 0;
                for (var n = 0; n < player.hat.recolorCount && kinds > 1; n++)
                {
                    var index = rng.Next(hatPieces.Count);
                    if (staffPieces.Contains(hatPieces[index])) continue;
                    var sprite = realPieces[rng.Next(kinds)];
                    if (sprite == hatPieces[index].sprite) continue;
                    staffPieces.Add(hatPieces[index]); staffSprites.Add(sprite);
                    targets.Add(hatTarget[index]); tints.Add(PieceColors.Of(sprite));
                }
                staffPlan = targets.Count > 0 ? player.PlayStaffCast(new Vector3((Cols - 1) * 0.5f, -player.hat.staffBelowBoard, 0f), targets, tints, 1f) : null;
                staffStartTime = clock;
            }
            if (staffPlan == null) return;
            var elapsed = clock - staffStartTime;
            while (staffNext < staffPieces.Count && staffPlan.HitTime(staffNext) <= elapsed)
            {
                var piece = staffPieces[staffNext]; var sprite = staffSprites[staffNext];
                piece.sprite = sprite; piece.sharedMaterial = MaterialFor(sprite); piece.color = Color.white;
                piece.transform.localScale = Vector3.one * ScaleFor(sprite, PieceSize);
                staffNext++;
            }
            if (staffNext >= staffPieces.Count) staffPlan = null;
        }

        // ------------------------------------------------------------------------------------------ combinações de dois power-ups
        // Reproduz o que o jogo faz hoje em cada combinação (mesmos tempos e mesmas chamadas ao PowerUpVfxPlayer), com peças de
        // mentira. O que não é do PowerUpVfxPlayer (pavio da bomba, metades do foguete voando) não aparece aqui.
        sealed class ComboTween { public Transform target; public Vector3 from, to, scale; public float toMul, start, seconds; public bool hide; }
        readonly List<GameObject> comboObjects = new List<GameObject>();
        readonly List<ComboTween> tweens = new List<ComboTween>();
        static readonly Vector2Int ComboA = new Vector2Int(4, 3), ComboB = new Vector2Int(5, 3);
        const int BlastRadius = 2;          // ItemDestroyAnimation.BlastRadius
        const float BeamStep = 0.08f;       // ItemMulticolor.BeamStepDelay

        void After(float delay, System.Action action) { queuedTimes.Add(clock + delay); queued.Add(action); }

        void ClearCombos()
        {
            foreach (var go in comboObjects) if (go != null) DestroyImmediate(go);
            comboObjects.Clear(); tweens.Clear(); spins.Clear(); laserCasts.Clear(); laserClock = -1f; arrivals.Clear(); merges.Clear(); lineV2s.Clear(); tops.Clear();
        }

        static void Drop(SpriteRenderer sr) { if (sr != null) DestroyImmediate(sr.gameObject); }

        /// Ícone solto no lugar da peça de uma casa (para poder mover e crescer).
        SpriteRenderer ComboIcon(Sprite icon, Vector2Int cell, bool raise = true)
        {
            pieces[cell.x, cell.y].enabled = false;
            var sr = MakeIcon("Combinação", icon, Color.white, W(cell.x, cell.y), 0.86f, 6);
            if (raise) { sr.sortingLayerName = player.sortingLayer; sr.sortingOrder = player.sortingBase + 18; }
            comboObjects.Add(sr.gameObject);
            return sr;
        }

        void Tween(SpriteRenderer sr, Vector3 to, float toMul, float delay, float seconds, bool hide = false)
        {
            tweens.Add(new ComboTween { target = sr.transform, from = sr.transform.position, to = to, scale = sr.transform.localScale, toMul = toMul, start = clock + delay, seconds = seconds, hide = hide });
        }

        void StepCombos()
        {
            for (var i = tweens.Count - 1; i >= 0; i--)
            {
                var tween = tweens[i];
                if (tween.target == null) { tweens.RemoveAt(i); continue; }
                if (clock < tween.start) continue;
                var u = Mathf.Clamp01((clock - tween.start) / Mathf.Max(0.001f, tween.seconds));
                var e = u * u * (3f - 2f * u);
                tween.target.position = Vector3.Lerp(tween.from, tween.to, e);
                tween.target.localScale = tween.scale * Mathf.Lerp(1f, tween.toMul, e);
                if (u < 1f) continue;
                if (tween.hide) tween.target.GetComponent<SpriteRenderer>().enabled = false;
                tweens.RemoveAt(i);
            }
            StepLasers(); StepSpins(); StepArrivals(); StepMerges(); StepLineV2s(); StepTops(); StepBeetles(); StepShines(); StepFuses(); StepShadows();
        }

        // Poção de cores (líquido vivo e reflexos): o mesmo componente do jogo.
        readonly List<ColorPotion> potions = new List<ColorPotion>();
        // Fogo de artifício (pavio aceso, voo e estouro): o mesmo componente do jogo.
        readonly List<FireworkRocket> rockets = new List<FireworkRocket>();
        // Barril TNT: faíscas na ponta do pavio, o mesmo componente do jogo.
        readonly List<TntFuseFlame> tntFuses = new List<TntFuseFlame>();
        float fuseClock = -1f;
        void StepFuses()
        {
            if (root == null) return;
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(false))
                if (sr.enabled && ColorPotion.IsRest(sr.sprite))
                {
                    // cópias de brilho/borrão penduradas no próprio desenho da poção não ganham líquido
                    var above = sr.transform.parent != null ? sr.transform.parent.GetComponent<SpriteRenderer>() : null;
                    if (above != null && ColorPotion.IsRest(above.sprite)) continue;
                    var potion = sr.GetComponent<ColorPotion>();
                    if (potion == null || !potions.Contains(potion)) potions.Add(ColorPotion.Preview(sr, MaterialFor));
                }
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(false))
                if (sr.enabled && FireworkRocket.IsRest(sr.sprite))
                {
                    // cópias de brilho/borrão penduradas no próprio desenho do foguete não ganham pavio
                    var above = sr.transform.parent != null ? sr.transform.parent.GetComponent<SpriteRenderer>() : null;
                    if (above != null && FireworkRocket.IsRest(above.sprite)) continue;
                    var rocket = sr.GetComponent<FireworkRocket>();
                    if (rocket == null || !rockets.Contains(rocket)) rockets.Add(FireworkRocket.Preview(sr, MaterialFor));
                }
            if (TntBox.Barrel)
                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(false))
                    if (sr.enabled && (TntBox.IsRest(sr.sprite) || TntBox.IsFrame(sr.sprite)))
                    {
                        // cópias de brilho/borrão penduradas no próprio desenho do barril não ganham pavio
                        var above = sr.transform.parent != null ? sr.transform.parent.GetComponent<SpriteRenderer>() : null;
                        if (above != null && (TntBox.IsRest(above.sprite) || TntBox.IsFrame(above.sprite))) continue;
                        var fuse = sr.GetComponent<TntFuseFlame>();
                        if (fuse == null || !tntFuses.Contains(fuse)) tntFuses.Add(TntFuseFlame.Preview(sr, MaterialFor));
                    }
            var dt = fuseClock >= 0f ? Mathf.Clamp(clock - fuseClock, 0f, 0.1f) : 0f; fuseClock = clock;
            for (var i = tntFuses.Count - 1; i >= 0; i--)
            {
                if (tntFuses[i] == null) { tntFuses.RemoveAt(i); continue; }
                tntFuses[i].ManualStep(dt);
            }
            for (var i = whirls.Count - 1; i >= 0; i--)
            {
                if (whirls[i] == null) { whirls.RemoveAt(i); continue; }
                whirls[i].ManualStep(dt);
                if (whirls[i].Finished) { DestroyImmediate(whirls[i].gameObject); whirls.RemoveAt(i); }
            }
            for (var i = rockets.Count - 1; i >= 0; i--)
            {
                if (rockets[i] == null) { rockets.RemoveAt(i); continue; }
                rockets[i].ManualStep(dt);
            }
            // energia da estrela (color bomb): o mesmo componente do jogo em todo desenho dela que estiver na janela
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(false))
                if (sr.name != StarEnergy.OverlayName && LightGlobe.Uses(sr) && !CosmicOrb.Uses(sr))
                {
                    // cópias de brilho/borrão penduradas no próprio desenho da estrela não ganham energia
                    var parent = sr.transform.parent != null ? sr.transform.parent.GetComponent<SpriteRenderer>() : null;
                    if (parent != null && LightGlobe.Uses(parent)) continue;
                    var energy = sr.GetComponent<StarEnergy>();
                    if (energy == null) energy = StarEnergy.Ensure(sr);
                    if (energy != null) energy.ManualStep(dt);
                }
            // raios Tesla do orbe cósmico: o mesmo componente do jogo (num quadro do giro = girando, mais forte)
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(false))
                if (sr.enabled && CosmicOrb.Uses(sr))
                {
                    var parent = sr.transform.parent != null ? sr.transform.parent.GetComponent<SpriteRenderer>() : null;
                    if (parent != null && CosmicOrb.Uses(parent)) continue;      // cópias de borrão penduradas no desenho
                    CosmicOrbLightning.Attach(sr).ManualStep(clock, LightGlobe.IsFrame(sr.sprite));
                }
            ColorPotion.ManualTime(dt);
            for (var i = potions.Count - 1; i >= 0; i--)
            {
                if (potions[i] == null) { potions.RemoveAt(i); continue; }
                potions[i].ManualStep(dt);
            }
        }

        // Globo ativo: os quadros de giro reais, o aperto do começo e a respiração (como ItemMulticolor.SpinCor).
        sealed class MockSpin { public SpriteRenderer sr; public Vector3 scale; public float last, age, phase; public bool scaleToo; public ArcaneStone stone; public LightBallSpin blur; }
        readonly List<MockSpin> spins = new List<MockSpin>();

        void Spin(SpriteRenderer sr, bool scaleToo = true)
        {
            if (sr == null) return;
            // poção de cores: não gira; cresce um pouco e ferve até estourar (ColorPotion)
            if (ColorPotion.IsRest(sr.sprite)) { ColorPotion.Charge(sr.transform, 0.3f); return; }
            // Light Ball nova: o giro em quadros com motion blur e brilho é do ArcaneStone (o mesmo do jogo)
            spins.Add(new MockSpin { sr = sr, scale = sr.transform.localScale, last = clock, scaleToo = scaleToo, stone = ArcaneStone.Preview(sr) });
        }

        void StepSpins()
        {
            for (var i = spins.Count - 1; i >= 0; i--)
            {
                var spin = spins[i];
                // a bola sumiu (estourou): apaga também a luz interna e o borrão do giro, que são desenhos filhos dela
                // (no jogo quem faz isso é o LateUpdate do LightBallSpin, que não roda nesta janela)
                if (spin.sr == null || !spin.sr.enabled) { if (spin.blur != null) spin.blur.Hide(); spins.RemoveAt(i); continue; }
                var dt = clock - spin.last; spin.last = clock; spin.age += dt;
                var period = ballFrames != null ? ballFrames.Length * 0.018f : 360f / Mathf.Max(1f, Mathf.Abs(player.presence.ballSpin));
                var speed = ballFrames != null ? LightBallSpin.Speed(spin.age) : Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(spin.age / 0.16f)) / period;
                spin.phase += dt * speed;
                if (spin.stone != null) spin.stone.ManualStep(true, dt, clock);
                else if (ballFrames != null && spin.scaleToo)
                {
                    // Light Ball V2: o mesmo giro do jogo (borrão e luz interna)
                    if (spin.blur == null) spin.blur = LightBallSpin.Get(spin.sr);
                    spin.blur.Step(ballFrames, spin.phase, speed, spin.age, Mathf.Max(dt, 1f / 60f), player.AdditiveFor, MaterialFor);
                    spin.sr.sharedMaterial = MaterialFor(spin.sr.sprite);
                }
                else if (ballFrames != null)
                {
                    var frame = ballFrames[Mathf.FloorToInt(spin.phase * ballFrames.Length) % ballFrames.Length];
                    spin.sr.sprite = frame; spin.sr.sharedMaterial = MaterialFor(frame);
                }
                else spin.sr.transform.localRotation = Quaternion.Euler(0f, 0f, -spin.phase * 360f);      // medalhão: gira no próprio plano
                if (!spin.scaleToo) continue;
                var pose = ballFrames != null ? LightBallSpin.Pose(spin.age) : SweetSugar.Scripts.Items.ItemMulticolor.SpinScaleAt(spin.age);
                if (ballFrames == null) { var round = (pose.x + pose.y) * 0.5f; pose = new Vector2(round, round); }      // medalhão: sem achatar
                pose *= 1f - player.presence.ballBreath * (0.5f - 0.5f * Mathf.Cos(spin.age * Mathf.PI * 2f * player.presence.ballBreathFrequency));
                spin.sr.transform.localScale = Vector3.Scale(spin.scale, new Vector3(pose.x, pose.y, 1f));
            }
        }

        // Chegada de um power-up no tabuleiro (como PowerUpArrivalMotion no jogo).
        sealed class MockArrival { public SpriteRenderer sr; public PowerUpKind kind; public float start; public Vector3 scale; public Sprite rest; public Sprite[] frames; public bool still; }

        // Pião (seeker novo): o giro no próprio eixo é do SeekerTopSpin; aqui só o relógio da janela.
        readonly List<SeekerTopSpin> tops = new List<SeekerTopSpin>();
        SeekerTopSpin TopOf(SpriteRenderer sr)
        {
            if (sr != null && FireworkRocket.IsRest(sr.sprite)) return null;      // fogo de artifício: não é o pião
            var top = SeekerTopSpin.Get(sr, MaterialFor, () => clock);
            if (top != null && !tops.Contains(top)) tops.Add(top);
            return top;
        }
        void StepTops()
        {
            for (var i = tops.Count - 1; i >= 0; i--)
            {
                if (tops[i] == null) { tops.RemoveAt(i); continue; }
                tops[i].Tick();
            }
        }
        // Escaravelho (seeker novo): a carapaça e as asas são do SeekerBeetle (o mesmo do jogo); aqui só o relógio da janela.
        sealed class MockBeetle { public SeekerBeetle rig; public bool flying; public float last; }
        readonly List<MockBeetle> beetles = new List<MockBeetle>();
        MockBeetle BeetleOf(SpriteRenderer sr, bool flying)
        {
            if (sr != null && FireworkRocket.IsRest(sr.sprite)) return null;      // fogo de artifício: não vira o foguete antigo
            var rig = SeekerBeetle.Preview(sr, MaterialFor, clock);
            if (rig == null) return null;
            var mock = beetles.Find(b => b.rig == rig);
            if (mock == null) { mock = new MockBeetle { rig = rig, last = clock }; beetles.Add(mock); }
            mock.flying = flying;
            return mock;
        }
        void StepBeetles()
        {
            for (var i = beetles.Count - 1; i >= 0; i--)
            {
                var mock = beetles[i];
                if (mock.rig == null) { beetles.RemoveAt(i); continue; }
                var dt = Mathf.Max(0f, clock - mock.last); mock.last = clock;
                mock.rig.ManualStep(mock.flying, dt, clock);
            }
        }
        // Brilho de joia (feixe de luz, glow, faíscas, fumaça): o mesmo componente do jogo, com o relógio da janela.
        readonly List<PowerUpJewelShine> shines = new List<PowerUpJewelShine>();
        void Shine(SpriteRenderer sr, JewelShineKind kind)
        {
            var shine = PowerUpJewelShine.Preview(sr, kind);
            if (shine != null && !shines.Contains(shine)) shines.Add(shine);
        }
        void StepShines()
        {
            for (var i = shines.Count - 1; i >= 0; i--)
            {
                if (shines[i] == null) { shines.RemoveAt(i); continue; }
                shines[i].ManualStep(clock);
            }
        }
        readonly List<MockArrival> arrivals = new List<MockArrival>();

        void Arrive(PowerUpKind kind, Vector2Int cell)
        {
            var icon = kind == PowerUpKind.Bomb ? iconBomb : kind == PowerUpKind.Ball ? iconLightBall : kind == PowerUpKind.Seeker ? iconSeeker : iconX;
            var sr = ComboIcon(icon, cell, false);
            if (!ColorPotion.IsRest(sr.sprite)) Shine(sr, kind == PowerUpKind.Bomb ? JewelShineKind.Bomb : kind == PowerUpKind.Ball ? JewelShineKind.Talisman : kind == PowerUpKind.Seeker ? JewelShineKind.Seeker : JewelShineKind.Cross);
            var top = kind == PowerUpKind.Seeker && seekerFrames == null ? TopOf(sr) : null;
            if (top != null) top.PlayEntry();      // o pião não cresce nem roda no plano: só o giro no eixo dele
            var bug = kind == PowerUpKind.Seeker && top == null ? BeetleOf(sr, false) : null;
            if (bug != null) bug.rig.PlayEntry();  // escaravelho: abre a carapaça e bate as asas ao chegar
            arrivals.Add(new MockArrival { sr = sr, kind = kind, start = clock, scale = sr.transform.localScale, rest = sr.sprite, still = top != null,
                frames = kind == PowerUpKind.Ball ? ballFrames : kind == PowerUpKind.Seeker && !FireworkRocket.IsRest(sr.sprite) ? seekerFrames : null });
            player.PlayArrival(sr.transform, kind, 1f);
            if (kind == PowerUpKind.Bomb && TntBox.IsRest(sr.sprite) && TntBox.FramesFor(sr) != null) player.PlayTntWind(sr.transform, TntBox.ArrivalSeconds, 1f);
            if (kind == PowerUpKind.Seeker && seekerFrames == null && !FireworkRocket.IsRest(sr.sprite))
            {
                if (bug == null) player.PlaySeekerWhirl(sr.transform, player.presence.seekerSeconds, 1f, player.whirl.arrivalWind);
                // depois de pousar, o giro de tempos em tempos (como SeekerIdleSpin no jogo); o primeiro vem logo, para dar para ver
                idleSpins.Add(new MockIdleSpin { sr = sr, nextAt = clock + player.presence.seekerSeconds + 1f });
            }
            if (kind == PowerUpKind.Bomb) player.PlayBombIdle(sr.transform, 1f, false);
            if (kind == PowerUpKind.Ball && !ColorPotion.IsRest(sr.sprite) && !CosmicOrb.Uses(sr)) player.PlayLightBallIdle(sr.transform, 1f, false);      // o brilho permanente fica depois da chegada
            StepArrivals();
        }

        // Seeker parado: giro rápido de tempos em tempos, com o vento suave em volta.
        sealed class MockIdleSpin { public SpriteRenderer sr; public float nextAt, startedAt = -1f; public SeekerTopSpin top; }
        readonly List<MockIdleSpin> idleSpins = new List<MockIdleSpin>();

        void StepIdleSpins()
        {
            var s = player.whirl;
            for (var i = idleSpins.Count - 1; i >= 0; i--)
            {
                var idle = idleSpins[i];
                if (idle.sr == null) { idleSpins.RemoveAt(i); continue; }
                if (idle.startedAt < 0f)
                {
                    if (clock < idle.nextAt) continue;
                    var rig = idle.sr.GetComponent<SeekerBeetle>();
                    if (rig != null)
                    {
                        // escaravelho: treme as asas em vez de girar
                        if (rig.IdleSeconds > 0f) rig.Flutter(rig.IdleSeconds);
                        idle.nextAt = clock + Mathf.Min(s.idleEvery.x, s.idleEvery.y);
                        continue;
                    }
                    idle.startedAt = clock;
                    idle.top = idle.sr.GetComponent<SeekerTopSpin>();
                    if (idle.top != null) idle.top.PlayBurst(s.idleSeconds, s.idleTurns);
                    player.PlaySeekerWhirl(idle.sr.transform, s.idleSeconds, 1f, s.idleWind);
                }
                var u = Mathf.Clamp01((clock - idle.startedAt) / Mathf.Max(0.05f, s.idleSeconds));
                if (idle.top == null) idle.sr.transform.localRotation = Quaternion.Euler(0f, 0f, -360f * s.idleTurns * (u * u * (3f - 2f * u)));
                if (u < 1f) continue;
                if (idle.top == null) idle.sr.transform.localRotation = Quaternion.identity;
                idle.startedAt = -1f;
                idle.nextAt = clock + Mathf.Min(s.idleEvery.x, s.idleEvery.y);      // no preview usa o intervalo mais curto
            }
        }

        void StepArrivals()
        {
            StepIdleSpins();
            for (var i = arrivals.Count - 1; i >= 0; i--)
            {
                var arrival = arrivals[i];
                if (arrival.sr == null) { arrivals.RemoveAt(i); continue; }
                var t = clock - arrival.start;
                // caixa TNT e globo de luz: as chegadas próprias, como no PowerUpArrivalMotion
                var box = arrival.kind == PowerUpKind.Bomb && TntBox.IsRest(arrival.rest) ? TntBox.FramesFor(arrival.sr) : null;
                var globe = arrival.kind == PowerUpKind.Ball && LightGlobe.IsRest(arrival.rest) && LightGlobe.HasArt;
                var total = box != null ? TntBox.ArrivalSeconds : player.presence.ArrivalSeconds(arrival.kind);
                var ended = t >= total;
                var potion = ColorPotion.IsRest(arrival.rest) || FireworkRocket.IsRest(arrival.rest);      // a poção e o fogo de artifício não giram: só o salto de entrada
                player.presence.ArrivalPose(arrival.kind, box != null ? t * player.presence.ArrivalSeconds(arrival.kind) / Mathf.Max(0.05f, total) : t, out var scale, out var phase, arrival.kind != PowerUpKind.Bomb && !potion);      // a bomba não gira ao chegar
                if (arrival.still) { if (ended) arrivals.RemoveAt(i); continue; }
                var lantern = arrival.kind == PowerUpKind.Seeker && FireworkRocket.LanternArt && FireworkRocket.IsRest(arrival.rest);      // a lanterna já nasce no tamanho certo, como no jogo
                arrival.sr.transform.localScale = ended || lantern ? arrival.scale : Vector3.Scale(arrival.scale, new Vector3(scale.x, scale.y, 1f));
                if (box != null || globe)
                {
                    var own = ended ? arrival.rest : box != null ? TntBox.ArrivalFrame(t / total) : LightGlobe.ArrivalFrame(t / total);
                    if (own != null) { arrival.sr.sprite = own; arrival.sr.sharedMaterial = MaterialFor(own); }
                }
                else if (potion) { if (arrival.kind == PowerUpKind.Seeker && FireworkRocket.LanternArt && FireworkRocket.IsRest(arrival.rest)) { var wing = ended ? arrival.rest : FireworkRocket.FlapFrame(arrival.rest, t / Mathf.Max(0.05f, total) * Mathf.Max(1f, Mathf.Round(total / FireworkRocket.ArrivalFlapBeatSeconds))); if (wing != null) { arrival.sr.sprite = wing; arrival.sr.sharedMaterial = MaterialFor(wing); } } }
                else if (arrival.frames != null)
                {
                    var sprite = ended ? arrival.rest : arrival.frames[Mathf.FloorToInt(phase * arrival.frames.Length) % arrival.frames.Length];
                    arrival.sr.sprite = sprite; arrival.sr.sharedMaterial = MaterialFor(sprite);
                }
                else if ((arrival.kind == PowerUpKind.Ball || arrival.kind == PowerUpKind.Seeker) && arrival.sr.GetComponent<SeekerBeetle>() == null) arrival.sr.transform.localRotation = ended ? Quaternion.identity : Quaternion.Euler(0f, 0f, -phase * 360f);
                if (ended) arrivals.RemoveAt(i);
            }
        }

        void FireArrival(PowerUpKind kind) { Fire(() => Arrive(kind, ComboA)); }

        // Mostra um ciclo completo da cápsula usando o relógio da janela.
        sealed class MockLineV2 { public LineV2Entry entry; public float start; }
        readonly List<MockLineV2> lineV2s = new List<MockLineV2>();

        void ArriveLineV2(Vector2Int cell)
        {
            if (!LineV2Entry.TryGetArt(out var frames, out _))
            {
                Debug.LogWarning("[Correio Mágico] Arte do line cleaner não encontrada em Resources/Boosters/LineCrimson.");
                return;
            }
            var sr = ComboIcon(frames[0], cell, false);
            Shine(sr, JewelShineKind.Line);
            player.PlayArrival(sr.transform, PowerUpKind.Line, 1f);      // só a luz da chegada: a cápsula não cresce nem pulsa
            var entry = LineV2Entry.Begin(sr, MaterialFor);
            if (entry != null) lineV2s.Add(new MockLineV2 { entry = entry, start = clock });
            StepArrivals(); StepLineV2s();
        }

        void StepLineV2s()
        {
            for (var i = lineV2s.Count - 1; i >= 0; i--)
            {
                var mock = lineV2s[i];
                if (mock.entry == null || mock.entry.Step(clock - mock.start, player.lineV2)) lineV2s.RemoveAt(i);
            }
            // parado: as tampas do candy roll giram de vez em quando (menos nas peças que estão na animação de chegada)
            if (root == null) return;
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!sr.enabled || !CrimsonLine.IsArt(sr.sprite)) continue;
                var above = sr.transform.parent != null ? sr.transform.parent.GetComponent<SpriteRenderer>() : null;
                if (above != null && CrimsonLine.IsArt(above.sprite)) continue;      // cópias de brilho penduradas na peça
                var entry = sr.GetComponent<LineV2Entry>();
                if (entry != null && entry.Running) continue;
                var place = sr.transform.position;
                var idle = CrimsonLine.Frame(CrimsonLine.IsHorizontal(sr.sprite), CrimsonLine.Duration + clock, place.x * 1.7f + place.y * 3.1f);
                if (sr.sprite != idle) { sr.sprite = idle; sr.sharedMaterial = MaterialFor(idle); }
            }
        }

        void FireArrivalLineV2() { Fire(() => ArriveLineV2(ComboA)); }

        // Seeker luck (laranja e prata): a mesma chegada do giro, com a arte luck no lugar da normal.
        void ArriveLuck(Vector2Int cell)
        {
            var luck = FireworkRocket.LuckRestSprite;
            if (luck == null) { Debug.LogWarning("[Correio Mágico] Arte do seeker luck não encontrada (luck-rest)."); return; }
            var keep = iconSeeker; iconSeeker = luck;
            try { Arrive(PowerUpKind.Seeker, cell); } finally { iconSeeker = keep; }
        }
        void FireArrivalLuck() { Fire(() => ArriveLuck(ComboA)); }

        // Seeker bomba e seeker line cleaner (os personagens do combo): a mesma chegada, para comparar a cor com o seeker normal.
        void ArriveCargo(Vector2Int cell, bool bomb)
        {
            var art = FireworkRocket.CargoSprite(bomb);
            if (art == null) { Debug.LogWarning("[Correio Mágico] Arte do seeker de combo não encontrada (" + (bomb ? "bomb" : "line") + "-rest)."); return; }
            var keep = iconSeeker; iconSeeker = art;
            try { Arrive(PowerUpKind.Seeker, cell); } finally { iconSeeker = keep; }
        }

        void FireArrivalAll()
        {
            Fire(() =>
            {
                Arrive(PowerUpKind.Bomb, new Vector2Int(1, 3));
                After(0.15f, () => Arrive(PowerUpKind.Ball, new Vector2Int(3, 3)));
                After(0.3f, () => Arrive(PowerUpKind.Seeker, new Vector2Int(5, 3)));
                After(0.45f, () => ArriveLineV2(new Vector2Int(7, 3)));
                After(0.6f, () => ArriveLuck(new Vector2Int(8, 3)));
                After(0.75f, () => ArriveCargo(new Vector2Int(0, 4), true));
                After(0.9f, () => ArriveCargo(new Vector2Int(1, 4), false));
            });
        }

        // Junção de dois power-ups (como PowerUpMerge no jogo): gira cada um no eixo, depois um em volta do outro; "then" é a
        // animação própria da combinação, que continua com os dois de volta nas casas.
        sealed class MockMerge { public SpriteRenderer a, b; public PowerUpVfxPlayer.MergePlan plan; public float start; public Vector3 posA, posB, scaleA, scaleB; public int orderA, orderB; public System.Action then; }
        readonly List<MockMerge> merges = new List<MockMerge>();

        void Merge(SpriteRenderer a, SpriteRenderer b, System.Action then)
        {
            ColorPotion.MergeSound();      // vento dos dois se unindo, em toda junção
            var plan = player.PlayMerge(a.transform, b.transform, 1f, a.transform.position);      // gira no centro da casa da combinação (a da primeira peça), como no jogo
            a.sortingLayerName = player.sortingLayer; b.sortingLayerName = player.sortingLayer;
            merges.Add(new MockMerge { a = a, b = b, plan = plan, start = clock, posA = a.transform.position, posB = b.transform.position,
                scaleA = a.transform.localScale, scaleB = b.transform.localScale, orderA = a.sortingOrder, orderB = b.sortingOrder, then = then });
        }

        void StepMerges()
        {
            for (var i = merges.Count - 1; i >= 0; i--)
            {
                var merge = merges[i];
                if (merge.a == null || merge.b == null) { merges.RemoveAt(i); continue; }
                var t = clock - merge.start;
                if (t < merge.plan.Seconds)
                {
                    merge.plan.Pose(t, out var pa, out var pb, out var sa, out var sb, out var aInFront);
                    merge.a.transform.position = pa; merge.b.transform.position = pb;
                    merge.a.transform.localScale = Vector3.Scale(merge.scaleA, new Vector3(sa.x, sa.y, 1f));
                    merge.b.transform.localScale = Vector3.Scale(merge.scaleB, new Vector3(sb.x, sb.y, 1f));
                    merge.a.sortingOrder = aInFront ? player.MergeFrontOrder : player.MergeBackOrder;
                    merge.b.sortingOrder = aInFront ? player.MergeBackOrder : player.MergeFrontOrder;
                    continue;
                }
                merge.a.transform.position = merge.posA; merge.b.transform.position = merge.posB;
                merge.a.transform.localScale = merge.scaleA; merge.b.transform.localScale = merge.scaleB;
                merge.a.sortingOrder = merge.orderA; merge.b.sortingOrder = merge.orderB;
                merge.plan.Cancel();
                merges.RemoveAt(i);
                merge.then?.Invoke();
            }
        }

        static bool Inside(int c, int r) => c >= 0 && c < Cols && r >= 0 && r < Rows;

        /// Line cleaner para os dois lados a partir da casa, sem escurecer a tela (como no jogo fora de power-up).
        void LineAt(int c, int r, bool horizontal, bool fire = false)
        {
            if (!Inside(c, r)) return;
            var length = horizontal ? Cols : Rows;
            var cells = new List<Vector3>(); var colors = new List<Color>();
            for (var i = 0; i < length; i++)
            {
                var cc = horizontal ? i : c; var rr = horizontal ? r : i;
                cells.Add(W(cc, rr)); colors.Add(pieceColors[cc, rr]);
                var distance = horizontal ? cc - c : rr - r;
                var side = distance < 0 ? (horizontal ? c : r) : (horizontal ? Cols - 1 - c : Rows - 1 - r);
                HideAt(cc, rr, player.LineTimeAt(Mathf.Abs(distance), side, 1f) + 0.04f);
            }
            Sfx(LineClip); player.PlayLine(W(c, r), horizontal, horizontal ? W(0, r) : W(c, 0), horizontal ? W(Cols - 1, r) : W(c, Rows - 1), false, false, cells, colors, 1f, false, true, fire);
        }

        void BombAt(int cx, int cy, int radius)
        {
            var cells = new List<Vector3>(); var colors = new List<Color>();
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    if (Mathf.Abs(c - cx) <= radius && Mathf.Abs(r - cy) <= radius)
                    {
                        cells.Add(W(c, r)); colors.Add(pieceColors[c, r]);
                        HideAt(c, r, 0.05f + 0.025f * Mathf.Max(Mathf.Abs(c - cx), Mathf.Abs(r - cy)));
                    }
            Sfx(BoomClip); player.PlayBomb(W(cx, cy), radius, 1f, cells, colors, false);
        }

        void MatchAt(int c, int r)
        {
            if (!Inside(c, r) || !pieces[c, r].enabled) return;
            Sfx(MatchClip, 0.05f); player.PlayMatch(W(c, r), pieceColors[c, r], 1f);
            HideAt(c, r, 0.02f);
        }

        // Line + Line: junção e depois um feixe na linha e outro na coluna da casa onde a troca terminou.
        void ComboLineLine()
        {
            Fire(() =>
            {
                var first = ComboIcon(iconRocketH, ComboA); var second = ComboIcon(iconRocketV, ComboB);
                TurnLine(first, true); TurnLine(second, false);
                {
                    // sem junção, como no jogo: sai direto um na horizontal e outro na vertical
                    Drop(first); Drop(second);
                    LineAt(ComboA.x, ComboA.y, true, true); LineAt(ComboA.x, ComboA.y, false, true);      // combinação: fogo do Cross-X
                }
            });
        }

        // Line + X ou X + X: como no jogo, se um dos dois é o X saem oito mísseis, em cruz e em X.
        void ComboWithX(bool both)
        {
            Fire(() =>
            {
                var first = ComboIcon(iconX, ComboA); var second = ComboIcon(both ? iconX : iconRocketH, ComboB);
                TurnLine(second, true);
                Merge(first, second, () =>
                {
                    Drop(first); Drop(second);
                    BlastCrossX(ComboA, true, true);
                });
            });
        }

        // Line + Bomba: junção; o foguete é puxado para a bomba, que cresce (0,7 s); depois 3 linhas e 3 colunas.
        void ComboLineBomb()
        {
            Fire(() =>
            {
                var bomb = ComboIcon(iconBomb, ComboA); var rocket = ComboIcon(iconRocketH, ComboB);
                TurnLine(rocket, true);
                {
                    // substitui o giro de junção comum, como no jogo: preparação (bomba girando e balançando, line cleaner em órbita, brilho em raios e energia); depois
                    // os dois somem e os mísseis saem
                    var combo = LineBombCombo.Begin(bomb, rocket, W(ComboA.x, ComboA.y), 1f, MaterialFor, player);
                    var wait = combo != null ? LineBombCombo.Seconds : 0f;
                    if (combo != null)
                    {
                        comboObjects.Add(combo.Root);
                        var began = clock;
                        const int steps = 96;
                        for (var step = 1; step <= steps; step++)
                        {
                            var at = wait * step / steps;
                            queuedTimes.Add(began + at); queued.Add(() => combo.Pose(at));
                        }
                    }
                    else { rocket.enabled = false; bomb.enabled = false; }
                    After(wait, () =>
                    {
                        combo?.End();
                        Drop(bomb); Drop(rocket);
                        for (var d = -1; d <= 1; d++) { LineAt(ComboA.x, ComboA.y + d, true, true); LineAt(ComboA.x + d, ComboA.y, false, true); }      // três linhas e três colunas saindo da casa da combinação
                    });
                }
            });
        }

        // Bomba + Bomba: as duas se unem no meio, a bomba unida cresce acesa e a explosão dupla limpa o tabuleiro inteiro.
        void ComboBombBomb()
        {
            Fire(() =>
            {
                var main = ComboIcon(iconBomb, ComboA); var other = ComboIcon(iconBomb, ComboB);
                // sem giro de junção: a segunda desliza para cima da primeira, o barril único deforma, cresce, solta luz e explode
                // (tudo desenhado por PlayBombDuoCharge, PowerUpVfxPlayerBombDuo.cs)
                {
                    var s = player.presence;
                    var middle = W(ComboA.x, ComboA.y);
                    var from = other.transform.position;
                    other.enabled = false;
                    player.PlayBombDuoCharge(main.transform, from, s.doubleChargeSeconds, 1f);
                    After(s.doubleChargeSeconds, () =>
                    {
                        Drop(main); Drop(other);
                        var radius = SweetSugar.Scripts.Items.ItemDestroyAnimation.DoubleBlastRadius;      // o mesmo alcance do jogo
                        var cells = new List<Vector3>(); var colors = new List<Color>();
                        for (var c = 0; c < Cols; c++)
                            for (var r = 0; r < Rows; r++)
                            {
                                if (Mathf.Max(Mathf.Abs(c - ComboA.x), Mathf.Abs(r - ComboA.y)) > radius) continue;
                                cells.Add(W(c, r)); colors.Add(pieceColors[c, r]);
                                HideAt(c, r, 0.05f + 0.025f * Mathf.Max(Mathf.Abs(c - ComboA.x), Mathf.Abs(r - ComboA.y)));
                            }
                        Sfx(BoomClip); player.PlayBomb(middle, radius, 1f, cells, colors, false);
                        player.PlayDoubleBombBurst(middle, radius, 1f);
                    });
                }
            });
        }

        // Globo + outro power-up: o globo carrega, cada raio transforma uma peça da cor no power-up parceiro e, na explosão,
        // todos disparam juntos. mode: 0 = bomba (cor mais comum do tabuleiro), 1 = line cleaner (direção sorteada), 2 = giro.
        void ComboGlobe(int mode)
        {
            Fire(() =>
            {
                var ball = ComboIcon(iconLightBall, ComboA, false);
                var owner = ball.transform;
                var potion = ColorPotion.IsRest(ball.sprite);      // a poção tem a coreografia dela (mais abaixo)
                // orbe: o mesmo uso do globo sozinho (LightBallLaserV2), só que cada peça atingida vira o parceiro
                var laserUse = !potion && LightBallLaserV2.Wants(ball);
                if (!potion && !laserUse) Spin(ball);
                var partnerIcon = mode == 0 ? iconBomb : mode == 1 ? iconRocketH : iconSeeker;
                if (!potion)
                {
                    SetPiece(ComboB.x, ComboB.y, partnerIcon, 0.86f);
                    if (mode == 1) TurnLine(pieces[ComboB.x, ComboB.y], true);
                    if (!laserUse) { Sfx(CastClip); player.PlayLightBallCharge(owner, owner, 1f); }
                }
                var kind = pieceKinds[ComboB.x, ComboB.y];
                if (mode == 0)
                {
                    var counts = new Dictionary<int, int>();
                    for (var c = 0; c < Cols; c++)
                        for (var r = 0; r < Rows; r++)
                        {
                            var cell = new Vector2Int(c, r);
                            if (cell == ComboA || cell == ComboB) continue;
                            counts.TryGetValue(pieceKinds[c, r], out var n); counts[pieceKinds[c, r]] = n + 1;
                        }
                    kind = counts.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).First().Key;
                }
                var targets = new List<Vector2Int>();
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++)
                    {
                        var cell = new Vector2Int(c, r);
                        if (cell != ComboA && cell != ComboB && pieceKinds[c, r] == kind) targets.Add(cell);
                    }
                targets.Add(ComboB);                       // o parceiro é o último a ser marcado
                var rng = new System.Random(3);
                var horizontal = targets.Select(cell => cell == ComboB || rng.Next(2) == 0).ToList();
                // Poção + outro power-up: o mesmo uso da poção (ferve, estoura, respingos em arco), mas o líquido, a aura e os
                // respingos ficam nas cores do parceiro; cada respingo que cai numa peça da cor vira um parceiro novo, e depois
                // eles disparam em cascata, um atrás do outro.
                if (potion)
                {
                    const float gulp = 0f, boil = 0.46f, fly = 0.40f, each = 0.022f, pause = 0.28f, cascade = 0.06f;
                    // as cores do parceiro: line (vermelho, dourado, verde), bomba (vermelho, dourado, laranja), fogo de artifício (vermelho, dourado)
                    var palette = mode == 1 ? new[] { new Color(0.93f, 0.14f, 0.20f), new Color(1f, 0.78f, 0.12f), new Color(0.10f, 0.74f, 0.42f) }
                        : mode == 0 ? new[] { new Color(0.90f, 0.10f, 0.10f), new Color(1f, 0.76f, 0.14f), new Color(1f, 0.45f, 0.08f) }
                        : new[] { new Color(0.92f, 0.12f, 0.16f), new Color(1f, 0.78f, 0.12f) };
                    var chosen = palette[0];
                    // primeiro o giro da junção (o mesmo das outras combinações); sobra a poção, que então ferve nas cores do parceiro
                    var partner = ComboIcon(partnerIcon, ComboB);
                    if (mode == 1) TurnLine(partner, true);
                    ColorPotion.MergeSound();
                    Merge(ball, partner, () =>
                    {
                    partner.enabled = false;
                    ColorPotion.Charge(owner, boil, palette[0], palette[1]);
                    After(gulp + boil, () =>
                    {
                        ColorPotion.Burst(owner, chosen, 1f);
                        for (var i = 0; i < targets.Count; i++)
                        {
                            var target = targets[i]; var across = horizontal[i];
                            ColorPotion.Shoot(owner, W(target.x, target.y), palette[i % palette.Length], i * each, fly, 1f, () =>
                            {
                                SetPiece(target.x, target.y, mode == 1 ? (across ? iconRocketH : iconRocketV) : partnerIcon, 0.86f);
                                if (mode == 1) TurnLine(pieces[target.x, target.y], across);
                                pieces[target.x, target.y].enabled = true;
                            });
                        }
                    });
                    var landed = gulp + boil + targets.Count * each + fly + pause;
                    var used = new HashSet<Vector2Int>(targets) { ComboA };
                    for (var i = 0; i < targets.Count; i++)
                    {
                        var target = targets[i]; var across = horizontal[i];
                        After(landed + cascade * i, () =>
                        {
                            if (mode == 0) BombAt(target.x, target.y, BlastRadius);
                            else if (mode == 1) LineAt(target.x, target.y, across);
                            else
                            {
                                var goal = target;
                                for (var tries = 0; tries < 40 && !used.Add(goal); tries++) goal = new Vector2Int(rng.Next(Cols), rng.Next(Rows));
                                pieces[target.x, target.y].enabled = false;
                                LaunchSeeker(goal, W(target.x, target.y));
                            }
                        });
                    }
                    });
                    return;
                }
                if (laserUse)
                {
                    Sfx(LightBallLaserV2.ChargeClip != null ? LightBallLaserV2.ChargeClip : CastClip);
                    var cast = LightBallLaserV2.Begin(ball, 1f, true, MaterialFor);
                    laserCasts.Add(cast); laserClock = clock;
                    var step = LightBallLaserV2.StepFor(targets.Count);
                    var start = LightBallLaserV2.Windup;
                    for (var i = 0; i < targets.Count; i++)
                    {
                        var target = targets[i]; var across = horizontal[i]; var shot = i;
                        After(start + step * i, () =>
                        {
                            // o laser acerta a peça e ela vira o power-up combinado (o parceiro já é um)
                            if (target != ComboB) SetPiece(target.x, target.y, mode == 1 ? (across ? iconRocketH : iconRocketV) : partnerIcon, 0.86f);
                            if (mode == 1) TurnLine(pieces[target.x, target.y], across);
                            cast.Fire(pieces[target.x, target.y].transform); Sfx(LightBallLaserV2.LaserClip(shot), 0f);
                        });
                    }
                    After(start + step * targets.Count + LightBallLaserV2.Hold, () =>
                    {
                        cast.Finish();
                        player.PlayMatch(W(ComboA.x, ComboA.y), new Color(0.75f, 0.4f, 1f), 1.2f);
                        ball.enabled = false;
                        Sfx(LightBallLaserV2.BurstClip != null ? LightBallLaserV2.BurstClip : BoomClip);
                        // em vez de quebrar, os power-ups criados disparam
                        var taken = new HashSet<Vector2Int>(targets) { ComboA };
                        for (var i = 0; i < targets.Count; i++)
                        {
                            var target = targets[i]; var across = horizontal[i];
                            if (mode == 0) BombAt(target.x, target.y, BlastRadius);
                            else if (mode == 1) LineAt(target.x, target.y, across);
                            else
                            {
                                var goal = target;
                                for (var tries = 0; tries < 40 && !taken.Add(goal); tries++) goal = new Vector2Int(rng.Next(Cols), rng.Next(Rows));
                                pieces[target.x, target.y].enabled = false;
                                LaunchSeeker(goal, W(target.x, target.y));
                            }
                        }
                    });
                    return;
                }
                for (var i = 0; i < targets.Count; i++)
                {
                    var target = targets[i]; var across = horizontal[i];
                    After(0.3f + BeamStep * i, () =>
                    {
                        if (target != ComboB) SetPiece(target.x, target.y, mode == 1 ? (across ? iconRocketH : iconRocketV) : partnerIcon, 0.86f);
                        if (mode == 1) TurnLine(pieces[target.x, target.y], across);
                        player.PlayLightBallBeam(owner, pieces[target.x, target.y].transform, pieceColors[target.x, target.y]);
                    });
                }
                After(0.3f + BeamStep * targets.Count + 0.3f, () =>
                {
                    player.DetonateLightBall(owner);
                    ball.enabled = false;
                    var taken = new HashSet<Vector2Int>(targets) { ComboA };
                    for (var i = 0; i < targets.Count; i++)
                    {
                        var target = targets[i]; var across = horizontal[i];
                        if (mode == 0) After(0.32f, () => BombAt(target.x, target.y, BlastRadius));      // 0,32 s de pavio de cada bomba
                        else if (mode == 1) LineAt(target.x, target.y, across);
                        else
                        {
                            var goal = target;
                            for (var tries = 0; tries < 40 && !taken.Add(goal); tries++) goal = new Vector2Int(rng.Next(Cols), rng.Next(Rows));
                            pieces[target.x, target.y].enabled = false;
                            LaunchSeeker(goal, W(target.x, target.y));
                        }
                    }
                });
            });
        }

        // Giro + Line ou Giro + Bomba: sem giro parado. Os dois já saem voando, girando um em volta do outro dentro de um
        // redemoinho de vento e fogo; as casas vizinhas estouram na saída e o parceiro dispara onde eles chegam.
        void ComboSeekerCargo(bool bomb)
        {
            Fire(() =>
            {
                var seeker = ComboIcon(iconSeeker, ComboA); var partner = ComboIcon(bomb ? iconBomb : iconRocketH, ComboB);
                Drop(seeker); Drop(partner);
                MatchAt(ComboA.x - 1, ComboA.y); MatchAt(ComboA.x, ComboA.y + 1); MatchAt(ComboA.x, ComboA.y - 1);
                var target = new Vector2Int(7, 5);
                LaunchSeeker(target, (W(ComboA.x, ComboA.y) + W(ComboB.x, ComboB.y)) * 0.5f, bomb ? iconBomb : iconRocketH, () =>
                {
                    // direto na chegada: sem bomba parada nem pavio
                    if (!bomb) LineAt(target.x, target.y, true); else BombAt(target.x, target.y, BlastRadius);
                });
            });
        }

        // Giro + Giro: junção; os dois se fundem no meio (0,12 s), saem três giros e as casas em cruz estouram.
        void ComboSeekerSeeker()
        {
            Fire(() =>
            {
                var main = ComboIcon(iconSeeker, ComboA); var other = ComboIcon(iconSeeker, ComboB);
                if (FireworkRocket.IsRest(iconSeeker) && FireworkRocket.LanternArt)
                {
                    // lanterna: sem girar um em volta do outro; os dois decolam direto, cada um para o seu alvo
                    Drop(main); Drop(other);
                    LaunchSeeker(new Vector2Int(1, 5), W(ComboA.x, ComboA.y));
                    LaunchSeeker(new Vector2Int(7, 5), W(ComboB.x, ComboB.y));
                    MatchAt(ComboA.x - 1, ComboA.y); MatchAt(ComboA.x, ComboA.y + 1); MatchAt(ComboA.x, ComboA.y - 1);
                    return;
                }
                if (FireworkRocket.IsRest(iconSeeker))
                {
                    // fogo de artifício: giro parado, os dois viram um só maior com aura azul, ele sobe reto com rastro forte
                    // e volta como três pequenos, um em cada alvo
                    Merge(main, other, () =>
                    {
                        var home = W(ComboA.x, ComboA.y);
                        Tween(other, home, 0.3f, 0f, 0.10f, true);
                        After(0.10f, () =>
                        {
                            Drop(other);
                            if (main == null) return;
                            main.sortingLayerName = player.sortingLayer; main.sortingOrder = player.sortingBase + 20;
                            var big = FireworkRocket.Preview(main, MaterialFor);
                            if (!rockets.Contains(big)) rockets.Add(big);
                            var board = new Rect(-0.5f, -0.5f, Cols, Rows);
                            After(FireworkRocket.SuperChargeSeconds + FireworkRocket.IgniteSeconds, () =>
                            {
                                MatchAt(ComboA.x - 1, ComboA.y); MatchAt(ComboA.x, ComboA.y + 1); MatchAt(ComboA.x, ComboA.y - 1);
                            });
                            FireworkRocket.LaunchSuper(main.transform, 1f, board, () =>
                            {
                                var targets = new[] { new Vector2Int(1, 5), new Vector2Int(7, 5), new Vector2Int(6, 0) };
                                for (var i = 0; i < targets.Length; i++)
                                {
                                    var target = targets[i];
                                    var small = MakeIcon("Fogo de artifício pequeno", iconSeeker, Color.white, home, 0.86f * 0.62f, 6);
                                    small.sortingLayerName = player.sortingLayer; small.sortingOrder = player.sortingBase + 20;
                                    comboObjects.Add(small.gameObject);
                                    var flown = FireworkRocket.Preview(small, MaterialFor);
                                    if (!rockets.Contains(flown)) rockets.Add(flown);
                                    FireworkRocket.Return(small.transform, W(target.x, target.y), pieceColors[target.x, target.y], 0.72f, board, () => { if (FireworkRocket.LanternArt) MatchAt(target.x, target.y); else HideAt(target.x, target.y, 0.02f); }, i * 0.10f);
                                }
                            });
                        });
                    });
                    return;
                }
                Merge(main, other, () =>
                {
                    var merge = (W(ComboA.x, ComboA.y) + W(ComboB.x, ComboB.y)) * 0.5f;
                    Tween(other, merge, 0.22f, 0f, 0.12f, true);
                    Tween(main, merge, 1f, 0f, 0.12f);
                    After(0.12f, () =>
                    {
                        Drop(main); Drop(other);
                        foreach (var target in new[] { new Vector2Int(1, 5), new Vector2Int(7, 5), new Vector2Int(6, 0) }) LaunchSeeker(target, merge);
                        MatchAt(ComboA.x - 1, ComboA.y); MatchAt(ComboA.x, ComboA.y + 1); MatchAt(ComboA.x, ComboA.y - 1);
                    });
                });
            });
        }

        bool FireCombo(string kind)
        {
            switch (kind)
            {
                case "c_lineline": ComboLineLine(); return true;
                case "c_linex": ComboWithX(false); return true;
                case "c_xx": ComboWithX(true); return true;
                case "c_linebomb": ComboLineBomb(); return true;
                case "c_bombbomb": ComboBombBomb(); return true;
                case "c_globebomb": ComboGlobe(0); return true;
                case "c_globeline": ComboGlobe(1); return true;
                case "c_globeseeker": ComboGlobe(2); return true;
                case "c_seekerline": ComboSeekerCargo(false); return true;
                case "c_seekerbomb": ComboSeekerCargo(true); return true;
                case "c_seekerseeker": ComboSeekerSeeker(); return true;
                case "c_arrive": FireArrivalAll(); return true;
                case "c_linev2": FireArrivalLineV2(); return true;
            }
            return false;
        }

        void FireChain()
        {
            Fire(() =>
            {
                var centers = new[] { new Vector2Int(2, 3), new Vector2Int(4, 3), new Vector2Int(6, 3) };
                for (var i = 0; i < centers.Length; i++)
                {
                    var center = centers[i];
                    queuedTimes.Add(clock + 0.28f * i);
                    queued.Add(() => FireBomb(1, center.x, center.y, true));
                }
            });
        }

        void FireLine(Vector2Int origin, bool horizontal, bool toNegative, bool toPositive)
        {
            Fire(() =>
            {
                var length = horizontal ? Cols : Rows;
                var cells = new List<Vector3>(); var colors = new List<Color>();
                for (var i = 0; i < length; i++)
                {
                    var c = horizontal ? i : origin.x; var r = horizontal ? origin.y : i;
                    cells.Add(W(c, r)); colors.Add(pieceColors[c, r]);
                }
                SetPiece(origin.x, origin.y, horizontal ? iconRocketH : iconRocketV, 0.86f);
                TurnLine(pieces[origin.x, origin.y], horizontal);
                var o = W(origin.x, origin.y);
                var first = horizontal ? W(0, origin.y) : W(origin.x, 0);
                var last = horizontal ? W(Cols - 1, origin.y) : W(origin.x, Rows - 1);
                // Só um sentido: o outro "extremo" fica na própria origem
                var endA = toNegative ? first : o; var endB = toPositive ? last : o;
                Sfx(LineClip); player.PlayLine(o, horizontal, endA, endB, false, false, cells, colors, 1f, true, true);      // com as duas cabeças, como no jogo
                for (var i = 0; i < length; i++)
                {
                    var c = horizontal ? i : origin.x; var r = horizontal ? origin.y : i;
                    var pos = horizontal ? i : i;
                    var along = Mathf.Abs((horizontal ? c - origin.x : r - origin.y));
                    var negative = (horizontal ? c < origin.x : r < origin.y);
                    if ((negative && !toNegative) || (!negative && !toPositive && along > 0)) continue;
                    var side = negative ? (horizontal ? origin.x : origin.y) : (horizontal ? Cols - 1 - origin.x : Rows - 1 - origin.y);
                    HideAt(c, r, player.LineTimeAt(along, side, 1f) + 0.04f);
                }
            });
        }

        // ------------------------------------------------------------------------------------------ laço

        void OnUpdate()
        {
            var now = EditorApplication.timeSinceStartup;
            var dt = (float)(now - lastTime);
            lastTime = now;
            if (preview == null || player == null) return;
            if (!paused)
            {
                var step = Mathf.Min(dt, 0.1f) * speed;
                clock += step;
                StepFlights();
                player.Tick(step);
                for (var i = queued.Count - 1; i >= 0; i--)
                    if (clock >= queuedTimes[i]) { var action = queued[i]; queued.RemoveAt(i); queuedTimes.RemoveAt(i); action(); }
                for (var i = hides.Count - 1; i >= 0; i--)
                    if (clock >= hides[i].time) { pieces[hides[i].cell.x, hides[i].cell.y].enabled = false; hides.RemoveAt(i); }
                if (loop && lastAction != null && player.ActiveCount == 0 && queued.Count == 0)
                {
                    if (nextLoopAt == 0) nextLoopAt = now + 0.6;
                    if (now >= nextLoopAt) { nextLoopAt = 0; Fire(lastAction); }
                }
            }
            Repaint();
        }

        // ------------------------------------------------------------------------------------------ capturas automáticas

        // Para conferir o efeito sem depender de captura de tela manual: se existir Temp/vfx_capture_request.txt (uma linha por
        // pedido: "bomb1 0.05,0.14,0.26,0.42"), renderiza cada instante no mesmo tabuleiro do preview e grava PNGs em Temp/VfxShots.
        const string CaptureRequest = "Temp/vfx_capture_request.txt";
        const string CaptureFolder = "Temp/VfxShots";
        static double nextCapturePoll;

        [InitializeOnLoadMethod]
        static void CaptureHook() => EditorApplication.update += PollCapture;

        static void PollCapture()
        {
            if (EditorApplication.timeSinceStartup < nextCapturePoll) return;
            nextCapturePoll = EditorApplication.timeSinceStartup + 1.0;
            if (!System.IO.File.Exists(CaptureRequest) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var text = System.IO.File.ReadAllText(CaptureRequest);
            System.IO.File.Delete(CaptureRequest);
            System.IO.Directory.CreateDirectory(CaptureFolder);
            try
            {
                var window = GetWindow<PowerUpVfxPreviewWindow>("Power-ups VFX");
                window.needsRebuild = true;
                window.Capture(text);
                System.IO.File.WriteAllText(CaptureFolder + "/done.txt", System.DateTime.Now.ToString("o"));
            }
            catch (System.Exception e) { System.IO.File.WriteAllText(CaptureFolder + "/error.txt", e.ToString()); }
        }

        void Capture(string text)
        {
            foreach (var raw in text.Split('\n'))
            {
                var parts = raw.Trim().Split(' ');
                if (parts.Length < 2 || !EnsureReady()) continue;
                var kind = parts[0];
                var solo = -1;
                if (kind.Contains(":")) { solo = int.Parse(kind.Split(':')[1]); kind = kind.Split(':')[0]; }
                PowerUpVfxPlayer.DebugSolo = solo;
                foreach (var stamp in parts[1].Split(','))
                {
                    var time = float.Parse(stamp, System.Globalization.CultureInfo.InvariantCulture);
                    switch (kind)
                    {
                        case "bomb1": FireBomb(1); break;
                        case "bomb2": FireBomb(2); break;
                        case "bomb3": FireBomb(3); break;
                        case "match": FireMatch(new[] { new Vector2Int(3, 3), new Vector2Int(4, 3), new Vector2Int(5, 3) }); break;
                        case "seeker": FireSeeker(new Vector2Int(4, 3)); break;
                        case "line": FireLine(new Vector2Int(4, 3), true, true, true); break;
                        case "lightball": player.castStyleOverride = (int)PowerUpVfxPlayer.CastStyle.Conexoes; FireLightBall(false); break;
                        case "lightball_v": player.castStyleOverride = (int)PowerUpVfxPlayer.CastStyle.Rajada; FireLightBall(false); break;
                        case "lightball_p": player.castStyleOverride = (int)PowerUpVfxPlayer.CastStyle.Projeteis; FireLightBall(false); break;
                        case "lightball2": FireLightBall(true); break;
                        case "double": FireDoubleBall(); break;
                        case "hat": FireHat(); break;
                        case "crossx": FireCrossX(false); break;
                        case "crossx_x": FireCrossX(true); break;
                        case "crossx_idle": FireCrossXIdle(); break;
                        case "arrow": FireArrow(); break;
                        case "cannon": FireCannon(); break;
                        case "hammer": FireHammer(); break;
                        case "hammer3d": FireHammer3D(Hammer3DMode.Smash); break;
                        case "hammer3d_pose": FireHammer3D(Hammer3DMode.Pose); break;
                        case "hammer3d_spin": FireHammer3D(Hammer3DMode.Spin); break;
                        default: if (!FireCombo(kind)) continue; break;
                    }
                    for (var elapsed = 0f; elapsed < time; elapsed += 1f / 120f)
                    {
                        clock += 1f / 120f;
                        StepFlights();
                        player.Tick(1f / 120f);
                        for (var i = queued.Count - 1; i >= 0; i--)
                            if (clock >= queuedTimes[i]) { var action = queued[i]; queued.RemoveAt(i); queuedTimes.RemoveAt(i); action(); }
                        for (var i = hides.Count - 1; i >= 0; i--)
                            if (clock >= hides[i].time) { pieces[hides[i].cell.x, hides[i].cell.y].enabled = false; hides.RemoveAt(i); }
                    }
                    var area = new Rect(0, 0, 900, 700);
                    var camera = preview.camera;
                    camera.orthographicSize = Mathf.Max((Cols + 1.5f) * 0.5f * area.height / area.width, (Rows + 1f) * 0.5f);
                    camera.transform.position = new Vector3((Cols - 1) * 0.5f, (Rows - 1) * 0.5f, -10f);
                    camera.transform.rotation = Quaternion.identity;
                    preview.BeginStaticPreview(area);
                    camera.Render();
                    var shot = preview.EndStaticPreview();
                    System.IO.File.WriteAllBytes(CaptureFolder + "/" + kind + (solo >= 0 ? "_solo" + solo : "") + "_" + stamp.Replace(".", "_") + ".png", shot.EncodeToPNG());
                    DestroyImmediate(shot);
                    // junto da imagem, a lista do que estava desenhado (para achar sobra de efeito): nome, pai, sprite, posição, escala
                    var drawnList = new System.Text.StringBuilder();
                    foreach (var scene in new[] { preview.camera.scene })
                        foreach (var top in scene.GetRootGameObjects())
                            foreach (var sr in top.GetComponentsInChildren<SpriteRenderer>(false))
                                if (sr.enabled && sr.sprite != null && sr.color.a > 0.01f && (sr.transform.parent == null || sr.transform.parent.name != "Tabuleiro"))
                                    drawnList.AppendLine(sr.name + " < " + (sr.transform.parent != null ? sr.transform.parent.name : "-") + " | " + sr.sprite.name + "/" + (sr.sprite.texture != null ? sr.sprite.texture.name : "?") + " | " + ((Vector2)sr.transform.position).ToString("0.00") + " x" + sr.transform.lossyScale.x.ToString("0.00") + " ordem " + sr.sortingOrder);
                    System.IO.File.WriteAllText(CaptureFolder + "/" + kind + "_" + stamp.Replace(".", "_") + ".txt", drawnList.ToString());
                }
            }
            PowerUpVfxPlayer.DebugSolo = -1;
            ResetBoard();
        }

        // ------------------------------------------------------------------------------------------ interface

        void OnGUI()
        {
            if (!EnsureReady())
            {
                EditorGUILayout.HelpBox("Não achei o prefab dos efeitos. Use o menu Royal Aves/VFX/Power-ups/Recriar prefab.", MessageType.Warning);
                return;
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                paused = GUILayout.Toggle(paused, paused ? "▶ Continuar" : "❚❚ Pausar", EditorStyles.toolbarButton, GUILayout.Width(90));
                if (GUILayout.Button("Limpar", EditorStyles.toolbarButton, GUILayout.Width(60))) ResetBoard();
                loop = GUILayout.Toggle(loop, "Repetir", EditorStyles.toolbarButton, GUILayout.Width(60));
                GUILayout.Label("Velocidade", GUILayout.Width(70));
                speed = GUILayout.HorizontalSlider(speed, 0.05f, 1.5f, GUILayout.Width(100));
                GUILayout.Label("Zoom", GUILayout.Width(40));
                zoom = GUILayout.HorizontalSlider(zoom, 0.5f, 2.5f, GUILayout.Width(100));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Selecionar prefab", EditorStyles.toolbarButton, GUILayout.Width(110))) Selection.activeObject = prefab.gameObject;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                // o tabuleiro ocupa toda a esquerda, na altura inteira da janela
                var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                DrawPreview(area);
                // painel lateral estreito, com os botões e os ajustes separados em abas
                var side = Mathf.Clamp(position.width * 0.2f, 300f, 420f);
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(side)))
                {
                    var picked = GUILayout.SelectionGrid(sideTab, SideTabs, 3);
                    if (picked != sideTab) { sideTab = picked; scroll = Vector2.zero; }
                    using (var scrollView = new EditorGUILayout.ScrollViewScope(scroll))
                    {
                        scroll = scrollView.scrollPosition;
                        if (sideTab == SideTabs.Length - 1) DrawSettings(); else DrawButtons();
                    }
                }
            }
        }

        // Abas do painel lateral: as cinco primeiras são grupos de botões de teste; a última, os campos do prefab.
        static readonly string[] SideTabs = { "Peças", "Chegada", "Combos", "Boosters", "No jogo", "Ajustes" };
        [SerializeField] int sideTab;

        void DrawButtons()
        {
            if (sideTab == 0)
            {
            EditorGUILayout.LabelField("Match", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Match 3")) FireMatch(Enumerable.Range(3, 3).Select(c => new Vector2Int(c, 3)).ToList());
                if (GUILayout.Button("Match 4")) FireMatch(Enumerable.Range(2, 4).Select(c => new Vector2Int(c, 3)).ToList());
                if (GUILayout.Button("Match 5")) FireMatch(Enumerable.Range(2, 5).Select(c => new Vector2Int(c, 3)).ToList());
                if (GUILayout.Button("Match em L"))
                    FireMatch(new[] { new Vector2Int(3, 2), new Vector2Int(3, 3), new Vector2Int(3, 4), new Vector2Int(4, 2), new Vector2Int(5, 2) });
            }
            }
            if (sideTab == 0)
            {
            EditorGUILayout.LabelField("Bomba", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Raio 1 (3x3)")) FireBomb(1);
                if (GUILayout.Button("Raio 2 (5x5)")) FireBomb(2);
                if (GUILayout.Button("Raio 3 (7x7)")) FireBomb(3);
                if (GUILayout.Button("3 encadeadas")) FireChain();
            }
            }
            if (sideTab == 0)
            {
            EditorGUILayout.LabelField("Seeker (impacto na peça-alvo)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Seeker no centro")) FireSeeker(new Vector2Int(4, 3));
                if (GUILayout.Button("Seeker na borda")) FireSeeker(new Vector2Int(7, 5));
                if (GUILayout.Button("Seeker em 3 alvos")) FireSeekers();
                EditorGUILayout.LabelField("Seeker luck (laranja e prata)", EditorStyles.boldLabel);
                if (GUILayout.Button("Luck no centro")) FireSeekerLuck(new Vector2Int(4, 3));
                if (GUILayout.Button("Luck na borda")) FireSeekerLuck(new Vector2Int(7, 5));
                if (GUILayout.Button("Luck em 3 alvos")) FireSeekersLuck();
                EditorGUILayout.LabelField("Line cleaner", EditorStyles.boldLabel);
                if (GUILayout.Button("Line cleaner horizontal")) FireLine(new Vector2Int(4, 3), true, true, true);
                if (GUILayout.Button("Line cleaner vertical")) FireLine(new Vector2Int(4, 3), false, true, true);
            }
            }
            if (sideTab == 0)
            {
            EditorGUILayout.LabelField("Light Ball (carga → conexões → explosão)", EditorStyles.boldLabel);
            if (player != null)
            {
                var castNow = player.CastStyleNow;
                var castPick = (PowerUpVfxPlayer.CastStyle)EditorGUILayout.EnumPopup(new GUIContent("Estilo do uso", "Só para olhar aqui no preview. O que vale no jogo é o campo Cast Style do prefab PowerUpVfx."), castNow);
                if (castPick != castNow) player.castStyleOverride = (int)castPick;
            }
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Light ball + cor")) FireLightBall(false);
                if (GUILayout.Button("Combinação de dois (órbita → vórtice → ondas)")) FireDoubleBall();
            }
            }
            if (sideTab == 1)
            {
            EditorGUILayout.LabelField("Chegada no tabuleiro (gira, pulsa e acende)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Bomba")) FireArrival(PowerUpKind.Bomb);
                if (GUILayout.Button("Globo")) FireArrival(PowerUpKind.Ball);
                if (GUILayout.Button("Giro")) FireArrival(PowerUpKind.Seeker);
                if (GUILayout.Button("Luck")) FireArrivalLuck();
                if (GUILayout.Button("Seeker bomba")) Fire(() => ArriveCargo(ComboA, true));
                if (GUILayout.Button("Seeker line cleaner")) Fire(() => ArriveCargo(ComboA, false));
                if (GUILayout.Button("Line")) FireArrivalLineV2();
                if (GUILayout.Button("X")) FireArrival(PowerUpKind.Line);
                if (GUILayout.Button("Todos")) FireArrivalAll();
            }
            }
            if (sideTab == 2)
            {
            EditorGUILayout.LabelField("Combinações de dois power-ups (junção + efeito)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Line + Line")) ComboLineLine();
                if (GUILayout.Button("Line + Bomba")) ComboLineBomb();
                if (GUILayout.Button("Bomba + Bomba")) ComboBombBomb();
            }
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Line + X")) ComboWithX(false);
                if (GUILayout.Button("X + X")) ComboWithX(true);
            }
            }
            if (sideTab == 2)
            {
            EditorGUILayout.LabelField("X cleaner (o efeito dele sozinho)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("X: disparo nas diagonais")) FireCrossX(true);
                if (GUILayout.Button("X: disparo em cruz (+)")) FireCrossX(false);
                if (GUILayout.Button("X parado")) FireCrossXIdle();
            }
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Globo + Bomba")) ComboGlobe(0);
                if (GUILayout.Button("Globo + Line")) ComboGlobe(1);
                if (GUILayout.Button("Globo + Giro")) ComboGlobe(2);
            }
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Giro + Line")) ComboSeekerCargo(false);
                if (GUILayout.Button("Giro + Bomba")) ComboSeekerCargo(true);
                if (GUILayout.Button("Giro + Giro")) ComboSeekerSeeker();
            }
            }
            if (sideTab == 3)
            {
            EditorGUILayout.LabelField("Power-ups de uso (efeito completo de cada um)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Flecha (linha)")) FireArrow();
                if (GUILayout.Button("Canhão (coluna)")) FireCannon();
                if (GUILayout.Button("Martelo do Trovão")) FireThor();
                if (GUILayout.Button("Rompe Tormenta (linha)")) FireStormAxe();
                if (GUILayout.Button("Cajado Arcano (coluna)")) FireArcaneStaff();
                if (GUILayout.Button("Martelo antigo")) FireHammer();
                if (GUILayout.Button("Ferradura Magnética (embaralhar)")) FireHat();
            }
            }
            if (sideTab == 3)
            {
            EditorGUILayout.LabelField("Martelo 3D (modelo novo, shader toon)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Pose da referência")) FireHammer3D(Hammer3DMode.Pose);
                if (GUILayout.Button("Vitrine girando")) FireHammer3D(Hammer3DMode.Spin);
                if (GUILayout.Button("Golpe 3D (uma peça)")) FireHammer3D(Hammer3DMode.Smash);
                if (GUILayout.Button("Material", GUILayout.Width(70))) Selection.activeObject = Hammer3DAssets.EnsureMaterial();
            }
            }
            if (sideTab == 2)
            {
            EditorGUILayout.LabelField("X cleaner (mesmos testes de cima)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Parado (engrenagem, troca de modo, eletricidade)")) FireCrossXIdle();
                if (GUILayout.Button("Disparo em cruz (+)")) FireCrossX(false);
                if (GUILayout.Button("Disparo em X (diagonais)")) FireCrossX(true);
            }
            }
            if (sideTab == 2)
            {
            EditorGUILayout.LabelField("Mísseis em uma linha (usado nas combinações)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("→ Direita")) FireLine(new Vector2Int(0, 3), true, false, true);
                if (GUILayout.Button("← Esquerda")) FireLine(new Vector2Int(Cols - 1, 3), true, true, false);
                if (GUILayout.Button("↑ Cima")) FireLine(new Vector2Int(4, 0), false, false, true);
                if (GUILayout.Button("↓ Baixo")) FireLine(new Vector2Int(4, Rows - 1), false, true, false);
                if (GUILayout.Button("↔ Foguete (dois lados)")) FireLine(new Vector2Int(4, 3), true, true, true);
            }

            EditorGUILayout.Space();
            }
            if (sideTab == 4)
            {
            EditorGUILayout.LabelField("No jogo real (Play) — com as animações originais", EditorStyles.boldLabel);
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Entre no Play e comece uma fase: os botões abaixo disparam no tabuleiro de verdade, com os cacos das peças e as metades do foguete originais.", MessageType.None);
                return;
            }
            using (new EditorGUILayout.VerticalScope())
            {
                if (GUILayout.Button("Quebrar 3 peças")) GameBreak(3);
                if (GUILayout.Button("Bomba (raio 1)")) GameBomb(1);
                if (GUILayout.Button("Bomba (raio 2)")) GameBomb(2);
                if (GUILayout.Button("Foguete na linha")) GameRocket();
            }
            }
        }

        // ---- disparos no jogo real
        static Square MiddleSquare()
        {
            var lm = LevelManager.THIS;
            if (lm == null || lm.field == null) return null;
            return lm.field.GetSquares().Where(s => s != null && s.Item != null && !s.IsNone())
                .OrderBy(s => Mathf.Abs(s.col - lm.levelData.maxCols / 2) + Mathf.Abs(s.row - lm.levelData.maxRows / 2)).FirstOrDefault();
        }

        void GameBreak(int count)
        {
            var origin = MiddleSquare();
            if (origin == null) return;
            var row = LevelManager.THIS.GetRowSquare(origin.row).Where(s => s.Item != null).OrderBy(s => Mathf.Abs(s.col - origin.col)).Take(count).ToList();
            foreach (var square in row) square.Item.DestroyItem(true);
        }

        void GameBomb(int radius)
        {
            var origin = MiddleSquare();
            if (origin == null) return;
            var lm = LevelManager.THIS;
            DynamiteBlastEffect.Play(origin.transform.position, lm.squareWidth, radius, false);
            foreach (var square in lm.field.GetSquares())
                if (square != null && square.Item != null && Mathf.Abs(square.col - origin.col) <= radius && Mathf.Abs(square.row - origin.row) <= radius)
                    square.Item.DestroyItem(true);
        }

        void GameRocket()
        {
            var origin = MiddleSquare();
            if (origin == null) return;
            var lm = LevelManager.THIS;
            var line = lm.GetRowSquare(origin.row);
            var items = line.ToDictionary(s => s, s => s.Item);
            lm.StripedShowPass(origin.Item.gameObject, true, line, sq => { if (items.TryGetValue(sq, out var item) && item != null) item.DestroyItem(true); });
        }

        void DrawSettings()
        {
            EditorGUILayout.HelpBox("Campos do prefab PowerUpVfx: o que você muda é gravado nele e vale no jogo. Os efeitos disparam de novo para você ver.", MessageType.None);
            if (editor == null || editor.target != prefab) { if (editor != null) DestroyImmediate(editor); editor = UnityEditor.Editor.CreateEditor(prefab); }
            EditorGUI.BeginChangeCheck();
            editor.OnInspectorGUI();
            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(prefab);
                AssetDatabase.SaveAssetIfDirty(prefab);
                needsRebuild = true;
                var again = lastAction;
                EditorApplication.delayCall += () => { if (this != null && again != null && EnsureReady()) Fire(again); };
            }
        }

        void DrawPreview(Rect area)
        {
            EditorGUI.DrawRect(area, new Color(0.06f, 0.05f, 0.1f));
            if (preview == null || area.width < 20 || area.height < 20 || Event.current.type != EventType.Repaint) return;
            var camera = preview.camera;
            var viewWidth = Cols + 1.5f;
            camera.orthographicSize = Mathf.Max(1.5f, Mathf.Max(viewWidth * 0.5f * area.height / area.width, (Rows + 1f) * 0.5f)) / zoom;
            camera.transform.position = new Vector3((Cols - 1) * 0.5f, (Rows - 1) * 0.5f, -10f);
            camera.transform.rotation = Quaternion.identity;
            preview.BeginPreview(area, GUIStyle.none);
            camera.Render();
            var texture = preview.EndPreview();
            GUI.DrawTexture(area, texture, ScaleMode.StretchToFill, false);
        }
    }
}
