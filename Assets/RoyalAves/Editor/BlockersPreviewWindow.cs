using System.Collections.Generic;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    /// Menu Royal Magic/Blockers. Os bloqueadores separados por tipo, cada um com um preview num tabuleiro de mentira, sem
    /// precisar dar Play: clicar no bloqueador é um golpe. Os tempos e tamanhos são os campos estáticos do script do
    /// bloqueador (valem no jogo até a próxima recompilação).
    public sealed partial class BlockersPreviewWindow : EditorWindow
    {
        static readonly string[] Types = { "Layered", "Column", "Generator", "Container", "Consecutive", "Downward", "Upper Layer", "Lower Layer", "Only Boosters", "Special" };
        const int Cols = 8, Rows = 8, BushCol = 3, BushRow = 3;
        const float Panel = 270f;

        sealed class Leaf { public Vector2 at, speed; public float age, life, size, turn, grow, gravity = 3.2f, aspect = 0.56f, flutter; public Color color; public Texture2D art; }

        int type;
        Vector2 hiveScroll;
        double lastTime;
        // Arbusto
        Sprite[] stages; Sprite niche; Texture grass, grassDark;
        int hits; float sinceHit = 10f, sinceGone = -1f;
        readonly bool[,] planted = new bool[Cols, Rows];
        readonly float[,] plantedAt = new float[Cols, Rows];
        readonly List<Leaf> leaves = new List<Leaf>();
        float clock;
        // Objetivo: quadrinho em cima do tabuleiro com o ícone e quanto falta; cada peça coletada voa até ele girando.
        // Tipos: 0 bambu, 1 folhagem, 2 grama, 3 vaso, 4 abelha, 5 caixote, 6 poção, 7 caixote colorido, 8 slime, 9 runa.
        sealed class Flyer { public Vector2 from, to, bend; public float age, life, spin; public int kind; public Sprite art; }
        readonly List<Flyer> flyers = new List<Flyer>();
        readonly int[] goalLeft = new int[21]; readonly float[] goalPulse = Enumerable.Repeat(10f, 21).ToArray();      // 10 e 11 areia (Sand.cs, Scroll.cs), 12 espírito (Urn.cs), 13 areia do unicórnio (Unicorn.cs), 14 sarcófago (Sarcophagus.cs), 15 ampulheta (Hourglass.cs), 16 pedra rúnica (RuneStone.cs), 17 cera (Wax.cs), 18 livros e 19 cofre de livros (Books.cs)
        Sprite bambooGoal, grassGoal; Rect lastBoard, goalBox; float lastCell = 1f;
        // Corte da grama: o mesmo efeito do jogo (GrassDefoliateEffect): um risco claro atravessa a casa e, atrás dele,
        // lâminas recortadas da própria arte da grama saltam, giram e caem.
        sealed class Blade { public Rect region; public float side, lift, spin, delay, phase, tilt; }
        sealed class Cut { public int col, row; public float age; public Blade[] blades; }
        readonly List<Cut> cuts = new List<Cut>();
        Material bladeMaterial; Texture2D slashArt;
        static readonly Vector2[] BladeOutline =
        {
            new Vector2(0.50f, 0f), new Vector2(0.20f, 0.03f), new Vector2(0.06f, 0.34f), new Vector2(0.22f, 0.74f),
            new Vector2(0.50f, 1f), new Vector2(0.78f, 0.74f), new Vector2(0.94f, 0.34f), new Vector2(0.80f, 0.03f)
        };
        // Grama (Lower Layer)
        readonly bool[,] turf = new bool[Cols, Rows]; readonly float[,] turfGone = new float[Cols, Rows];
        static readonly string[] TurfShape = { "........", ".GGGGGG.", ".GGGGGG.", ".GGGGGG.", ".GGGGGG.", ".GGGGGG.", ".GGGGGG.", "........" };
        // Folhagem (Upper Layer)
        Sprite folArt; Texture2D leafArt, petalArt;
        readonly bool[,] fol = new bool[Cols, Rows];
        readonly float[,] folSwayAt = new float[Cols, Rows], folGain = new float[Cols, Rows], folGone = new float[Cols, Rows];
        readonly Vector2[,] folFrom = new Vector2[Cols, Rows];
        readonly int[,] pieceColor = new int[Cols, Rows];
        Vector2Int folHover = new Vector2Int(-1, -1);
        static readonly string[] FoliageShape = { "........", "..FFFF..", ".FFFFFF.", ".FFFFFF.", ".FFFFFF.", "..FFFF..", "........", "F......F" };
        static readonly Color[] PieceColors = { new Color(0.93f, 0.25f, 0.25f), new Color(0.25f, 0.55f, 0.95f), new Color(0.98f, 0.80f, 0.20f), new Color(0.35f, 0.80f, 0.35f), new Color(0.70f, 0.40f, 0.90f) };
        // Bambu (Column): BambooCells casas de bambu e a máquina na casa seguinte
        const int BambooRow = 3, BambooFirst = 0, BambooCells = Cols - 1;      // da primeira à última coluna, a máquina na casa da borda
        Sprite bFront, bMiddle, bLong, bRing, bMachine, bTeeth; Texture2D shine, chipArt, dustArt;
        int bHits, shineTip; float bSlide, bFrom, bSince = 10f, bGone = -1f, shineIn = 1f, shineAge = -1f;

        [MenuItem("Royal Magic/Blockers")]
        static void Open() => GetWindow<BlockersPreviewWindow>("Blockers").minSize = new Vector2(780f, 520f);

        void OnEnable()
        {
            lastTime = EditorApplication.timeSinceStartup;
            wantsMouseMove = true;
            EditorApplication.update += Tick;
            LoadArt();
            ResetBush();
            ResetBamboo();
            ResetFoliage();
            ResetGrass();
            ResetVase();
            ResetHive();
            ResetCrate();
            ResetPotion();
            ResetColorCrate();
            ResetPortal();
            ResetSlime();
            ResetRune();
            ResetScroll();
            ResetLowerSand();
            ResetUrn();
            ResetUnicorn();
            ResetSarcophagus();
            ResetPlate();
            ResetBelt();
            ResetHourglass();
            ResetRuneStone();
            ResetWax();
            ResetBooks();
            ResetSafeBooks();
            ResetStone();
        }

        void OnDisable() { EditorApplication.update -= Tick; ReleaseSlime(); ReleaseRune(); ReleaseWax(); }

        void LoadArt()
        {
            stages = Enumerable.Range(1, BushLayer.Hits).Select(BushTools.Stage).ToArray();
            niche = BushTools.Niche;
            grass = null;
            try
            {
                var prefab = SweetSugar.Scripts.Editor.SquareUtils.GetBlockPrefab(SquareTypes.SugarSquare).FirstOrDefault();
                var drawn = prefab != null ? prefab.GetComponent<SpriteRenderer>() : null;
                if (drawn != null && drawn.sprite != null) grass = drawn.sprite.texture;
            }
            catch (System.Exception) { }
            grassDark = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RoyalAves/Art/Obstacles/grass.png");
            if (grass == null) grass = grassDark;
            bambooGoal = AssetDatabase.LoadAssetAtPath<Sprite>(BambooTools.Art + "bamboo-objective.png");
            grassGoal = AssetDatabase.LoadAssetAtPath<Sprite>(RoyalAvesAssetImporter.GrassObjectiveAsset);
            folArt = FoliageTools.Art; leafArt = RoyalAves.Effects.BlockerBits.LeafTexture(); petalArt = RoyalAves.Effects.BlockerBits.PetalTexture();
            bFront = BambooTools.Front; bMiddle = BambooTools.Middle; bLong = BambooTools.Long; bRing = BambooTools.Ring; bMachine = BambooTools.Machine; bTeeth = BambooTools.Teeth;
            LoadVaseArt();
            LoadHiveArt();
            LoadCrateArt();
            LoadPotionArt();
            LoadColorCrateArt();
            LoadPortalArt();
            LoadSlimeArt();
            LoadScrollArt();
            LoadUrnArt();
            LoadUnicornArt();
            LoadSarcophagusArt();
            LoadPlateArt();
            LoadBeltArt();
            LoadHourglassArt();
            LoadRuneStoneArt();
            LoadWaxArt();
            LoadBookArt();
            if (shine == null) shine = BambooLayer.ShineTexture();
            if (chipArt == null) chipArt = BambooLayer.ChipTexture();
            if (dustArt == null) dustArt = BambooLayer.DustTexture();
        }

        void ResetBush()
        {
            hits = 0; sinceHit = 10f; sinceGone = -1f; leaves.Clear();
            for (var c = 0; c < Cols; c++) for (var r = 0; r < Rows; r++) planted[c, r] = false;
        }

        void ResetBamboo()
        {
            bHits = 0; bSlide = bFrom = 0f; bSince = 10f; bGone = -1f; shineAge = -1f; shineIn = 1f; leaves.Clear();
            goalLeft[0] = BambooCells; flyers.RemoveAll(f => f.kind == 0);
        }

        void HitBamboo()
        {
            if (bHits >= BambooCells) return;
            bHits++; bFrom = bSlide; bSince = 0f;
            // o pedaço que entrou vira um bambuzinho que sai da máquina e voa até o objetivo
            Launch(0, new Vector2(BambooFirst + BambooCells + 0.5f, BambooRow + 0.25f), BambooLayer.PullSeconds * 0.45f);
            RoyalAves.Effects.BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            RoyalAves.Effects.BlockerSounds.Play(RoyalAves.Effects.BlockerSounds.BambooGrind);
            // Lascas: farpas finas de bambu (casca verde e miolo claro) cuspidas da boca dos dentes para a esquerda e
            // para cima, em arco, girando, saindo aos poucos enquanto a máquina tritura; e uns sopros de pó de serragem.
            var mouth = new Vector2(BambooFirst + BambooCells + 0.5f + BambooLayer.TeethCentre - BambooLayer.TeethWidth * 0.25f, BambooRow + 0.5f + BambooLayer.BambooDrop);
            var work = Mathf.Max(0.05f, BambooLayer.PullSeconds);
            for (var i = 0; i < BambooLayer.Chips * 2; i++)
            {
                var angle = Random.Range(105f, 205f) * Mathf.Deg2Rad; var speed = Random.Range(1.6f, 4.8f);
                var skin = Random.value < 0.6f;
                leaves.Add(new Leaf
                {
                    art = chipArt, gravity = 10f, aspect = Random.Range(0.16f, 0.30f),
                    at = mouth + new Vector2(0f, Random.Range(-0.28f, 0.28f)),
                    speed = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle) - 0.35f) * speed,
                    life = Random.Range(0.45f, 0.85f), size = Random.Range(0.12f, 0.30f), turn = Random.Range(-900f, 900f), age = -Random.Range(0f, work * 0.65f),
                    color = skin ? Color.Lerp(new Color(0.30f, 0.62f, 0.06f), new Color(0.58f, 0.86f, 0.16f), Random.value)
                                 : Color.Lerp(new Color(0.86f, 0.80f, 0.42f), new Color(0.98f, 0.95f, 0.70f), Random.value),
                });
            }
            for (var i = 0; i < 5; i++)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = -0.4f, aspect = 1f, grow = Random.Range(0.5f, 0.9f),
                    at = mouth + new Vector2(Random.Range(-0.1f, 0.05f), Random.Range(-0.25f, 0.25f)),
                    speed = new Vector2(Random.Range(-1.2f, -0.3f), Random.Range(-0.6f, 0.1f)),
                    life = Random.Range(0.35f, 0.6f), size = Random.Range(0.22f, 0.34f), turn = 0f, age = -Random.Range(0f, work * 0.6f),
                    color = new Color(0.90f, 0.95f, 0.66f, 0.38f),
                });
        }

        void TickBamboo(float dt)
        {
            bSince += dt;
            var u = Mathf.Clamp01(bSince / Mathf.Max(0.05f, BambooLayer.PullSeconds));
            bSlide = Mathf.Lerp(bFrom, bHits, BambooLayer.PullEase(u));
            if (bHits >= BambooCells && u >= 1f && bGone < 0f)
            {
                bGone = 0f;
                RoyalAves.Effects.BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
                RoyalAves.Effects.BlockerSounds.Play(RoyalAves.Effects.BlockerSounds.BambooDone);
            }
            if (bGone >= 0f) bGone += dt;
            if (shineAge < 0f)
            {
                shineIn -= dt * (u < 1f ? 3f : 1f);
                if (shineIn <= 0f) { shineIn = Random.Range(0.6f, 1.4f) * Mathf.Max(0.2f, BambooLayer.ShineEvery); shineAge = 0f; shineTip = Random.Range(0, BambooLayer.TeethTips.Length); }
            }
            else { shineAge += dt; if (shineAge >= BambooLayer.ShineSeconds) shineAge = -1f; }
        }

        void Tick()
        {
            var now = EditorApplication.timeSinceStartup;
            var dt = frozen ? 0f : Mathf.Min(0.05f, (float)(now - lastTime)); lastTime = now;
            clock += dt;
            var busy = sinceHit < BushLayer.HitSeconds + 0.1f || leaves.Count > 0 || (sinceGone >= 0f && sinceGone < 2f);
            sinceHit += dt;
            if (sinceGone >= 0f)
            {
                sinceGone += dt;
                // grama: as casas do bloco primeiro, depois um anel de cada vez
                for (var ring = 0; ring <= BushLayer.GrassRing; ring++)
                {
                    if (sinceGone < ring * Mathf.Max(0f, BushLayer.GrassStep)) break;
                    for (var c = BushCol - ring; c <= BushCol + 1 + ring; c++)
                        for (var r = BushRow - ring; r <= BushRow + 1 + ring; r++)
                        {
                            if (c < 0 || r < 0 || c >= Cols || r >= Rows || planted[c, r]) continue;
                            planted[c, r] = true; plantedAt[c, r] = clock;
                        }
                }
            }
            for (var i = leaves.Count - 1; i >= 0; i--)
            {
                var leaf = leaves[i];
                leaf.age += dt;
                if (leaf.age < 0f) continue;      // lasca que ainda não saiu
                if (leaf.age >= leaf.life) { leaves.RemoveAt(i); continue; }
                leaf.speed.y += leaf.gravity * dt;
                if (leaf.flutter > 0f) leaf.at.x += Mathf.Sin(leaf.age * 9f + leaf.turn) * leaf.flutter * dt; leaf.speed *= Mathf.Exp(-1.8f * dt);
                leaf.at += leaf.speed * dt;
            }
            for (var i = flyers.Count - 1; i >= 0; i--)
            {
                var flyer = flyers[i]; flyer.age += dt;
                if (flyer.age < flyer.life) continue;
                // chegou: conta e o quadrinho dá um pulo
                goalLeft[flyer.kind] = Mathf.Max(0, goalLeft[flyer.kind] - 1); goalPulse[flyer.kind] = 0f;
                flyers.RemoveAt(i);
            }
            for (var i = 0; i < goalPulse.Length; i++) goalPulse[i] += dt;
            for (var i = cuts.Count - 1; i >= 0; i--) { cuts[i].age += dt; if (cuts[i].age >= 0.8f) cuts.RemoveAt(i); }
            TickVase(dt);
            TickHive(dt);
            TickCrate(dt);
            TickPotion(dt);
            TickSlime(dt);
            TickWax(dt);
            if (Types[type] == "Layered" && layeredKind == 5) TickUnicorn(dt);
            if (Types[type] == "Layered" && layeredKind == 7) TickBooks(dt);
            if (Types[type] == "Only Boosters") { if (boosterKind == 1) TickRuneStone(dt); else if (boosterKind == 0) TickRune(dt); Repaint(); }
            if (Types[type] == "Special") { if (specialKind == 3) TickHourglass(dt); else if (specialKind == 2) { TickPlate(dt); TickBelt(dt); } else if (specialKind == 1) TickPlate(dt); else TickPortal(dt); Repaint(); }
            if (Types[type] == "Column") { if (columnKind == 1) TickScroll(dt); else TickBamboo(dt); Repaint(); }
            if (Types[type] == "Generator" && generatorKind == 1) TickUrn(dt);
            else if (Types[type] == "Generator" || (Types[type] == "Layered" && layeredKind >= 1)) Repaint();
            else if (Types[type] == "Upper Layer" || Types[type] == "Lower Layer") Repaint();
            else if (busy) Repaint();
        }

        void Hit()
        {
            if (hits >= BushLayer.Hits) return;
            hits++; sinceHit = 0f;
            var last = hits >= BushLayer.Hits;
            RoyalAves.Effects.BlockerSounds.PreviewSound = EditorSoundPlayer.Play;      // some depois de recompilar: religa sempre
            RoyalAves.Effects.BlockerSounds.Play(last ? RoyalAves.Effects.BlockerSounds.BushClear : RoyalAves.Effects.BlockerSounds.BushCut);
            // folhas podadas: saem do arbusto para todos os lados, com mais força para cima, e caem devagar virando no
            // ar; no primeiro golpe (arbusto florido) vão pétalas junto; no último, o arbusto inteiro se desfaz
            int count = last ? 40 : 14, petals = hits == 1 ? 6 : 0;
            for (var i = 0; i < count + petals; i++)
            {
                var petal = i >= count;
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.2f, last ? 4.6f : 3.4f);
                leaves.Add(new Leaf
                {
                    art = petal ? petalArt : leafArt, gravity = 6.5f, aspect = petal ? 1f : 0.62f, flutter = Random.Range(0.4f, 1.1f),
                    at = new Vector2(BushCol + 1f, BushRow + 1f) + Random.insideUnitCircle * 0.65f,
                    speed = new Vector2(Mathf.Cos(angle), -(Mathf.Sin(angle) * 0.8f + 0.9f)) * speed,
                    life = Random.Range(0.6f, 1.1f), size = petal ? Random.Range(0.12f, 0.17f) : Random.Range(0.18f, 0.34f),
                    turn = Random.Range(-420f, 420f), age = -Random.Range(0f, 0.07f),
                    color = petal ? (Random.value < 0.5f ? FoliageLayer.PetalPurple : FoliageLayer.PetalCream) : Color.Lerp(new Color(0.20f, 0.52f, 0.06f), new Color(0.52f, 0.84f, 0.16f), Random.value),
                });
            }
            if (last) { Puff(BushCol, BushRow, new Color(0.80f, 0.95f, 0.55f, 0.45f)); Puff(BushCol + 1, BushRow + 1, new Color(0.80f, 0.95f, 0.55f, 0.45f)); }
            if (last) sinceGone = 0f;
        }

        // ------------------------------------------------------------------ janela

        void OnGUI()
        {
            if (frozen && Event.current.type == EventType.MouseDown) frozen = false;      // clique do usuário: solta a pausa das fotos
            type = GUILayout.Toolbar(type, Types, GUILayout.Height(24f));
            var area = new Rect(0f, 30f, Mathf.Max(100f, position.width - Panel), position.height - 30f);
            var side = new Rect(area.xMax + 8f, 38f, Panel - 16f, position.height - 46f);
            EditorGUI.DrawRect(area, new Color(0.16f, 0.15f, 0.21f, 1f));
            switch (Types[type])
            {
                case "Layered":
                    if (layeredKind == 7) DrawBooks(area); else if (layeredKind == 6) DrawSarcophagus(area); else if (layeredKind == 5) DrawUnicorn(area); else if (layeredKind == 4) DrawColorCrate(area); else if (layeredKind == 3) DrawPotion(area); else if (layeredKind == 2) DrawCrate(area); else if (layeredKind == 1) DrawVase(area); else DrawBush(area);
                    GUILayout.BeginArea(side);
                    layeredKind = GUILayout.SelectionGrid(layeredKind, LayeredKinds, 3);
                    EditorGUILayout.Space();
                    if (layeredKind == 7) { booksScroll = GUILayout.BeginScrollView(booksScroll); BooksPanel(); GUILayout.EndScrollView(); } else if (layeredKind == 6) SarcophagusPanel(); else if (layeredKind == 5) UnicornPanel(); else if (layeredKind == 4) ColorCratePanel(); else if (layeredKind == 3) PotionPanel(); else if (layeredKind == 2) CratePanel(); else if (layeredKind == 1) VasePanel(); else BushPanel();
                    GUILayout.EndArea();
                    break;
                case "Generator":
                    if (generatorKind == 1) DrawUrn(area); else DrawHive(area);
                    GUILayout.BeginArea(side);
                    generatorKind = GUILayout.SelectionGrid(generatorKind, GeneratorKinds, 2);
                    EditorGUILayout.Space();
                    hiveScroll = GUILayout.BeginScrollView(hiveScroll);
                    if (generatorKind == 1) UrnPanel(); else HivePanel();
                    GUILayout.EndScrollView(); GUILayout.EndArea();
                    break;
                case "Column":
                    if (columnKind == 1) DrawScroll(area); else DrawBamboo(area);
                    GUILayout.BeginArea(side);
                    columnKind = GUILayout.SelectionGrid(columnKind, ColumnKinds, 2);
                    EditorGUILayout.Space();
                    if (columnKind == 1) { scrollPanelScroll = GUILayout.BeginScrollView(scrollPanelScroll); ScrollPanel(); GUILayout.EndScrollView(); } else BambooPanel();
                    GUILayout.EndArea();
                    break;
                case "Lower Layer":
                    if (lowerKind == 2) DrawStone(area); else if (lowerKind == 1) DrawLowerSand(area); else DrawGrass(area);
                    GUILayout.BeginArea(side);
                    lowerKind = GUILayout.SelectionGrid(lowerKind, LowerKinds, 3);
                    EditorGUILayout.Space();
                    if (lowerKind == 2) StonePanel(); else if (lowerKind == 1) SandLowerPanel(); else LowerPanel();
                    GUILayout.EndArea();
                    break;
                case "Upper Layer":
                    if (upperKind == 2) DrawWaxBoard(area); else if (upperKind == 1) DrawSlimeBoard(area); else DrawFoliage(area);
                    GUILayout.BeginArea(side);
                    upperKind = GUILayout.SelectionGrid(upperKind, UpperKinds, 3);
                    EditorGUILayout.Space();
                    if (upperKind == 2) { waxScroll = GUILayout.BeginScrollView(waxScroll); WaxPanel(); GUILayout.EndScrollView(); } else if (upperKind == 1) { slimeScroll = GUILayout.BeginScrollView(slimeScroll); SlimePanel(); GUILayout.EndScrollView(); } else UpperPanel();
                    GUILayout.EndArea();
                    break;
                case "Only Boosters":
                    if (boosterKind == 2) DrawSafeBooks(area); else if (boosterKind == 1) DrawRuneStoneBoard(area); else DrawRune(area);
                    GUILayout.BeginArea(side);
                    boosterKind = GUILayout.SelectionGrid(boosterKind, BoosterKinds, 2);
                    EditorGUILayout.Space();
                    if (boosterKind == 2) { safeScroll = GUILayout.BeginScrollView(safeScroll); SafeBooksPanel(); GUILayout.EndScrollView(); } else if (boosterKind == 1) { rsScroll = GUILayout.BeginScrollView(rsScroll); RuneStonePanel(); GUILayout.EndScrollView(); } else RunePanel();
                    GUILayout.EndArea();
                    break;
                case "Special":
                    if (specialKind == 3) DrawHourglassBoard(area); else if (specialKind == 2) DrawBelts(area); else if (specialKind == 1) DrawPlates(area); else DrawPortal(area);
                    GUILayout.BeginArea(side);
                    var kindBefore = specialKind;
                    specialKind = GUILayout.SelectionGrid(specialKind, SpecialKinds, 2);
                    if (kindBefore != specialKind) { ResetPlate(); ResetBelt(); ResetHourglass(); }
                    EditorGUILayout.Space();
                    if (specialKind == 3) { hgScroll = GUILayout.BeginScrollView(hgScroll); HourglassPanel(); GUILayout.EndScrollView(); } else if (specialKind == 2) BeltPanel(); else if (specialKind == 1) PlatePanel(); else PortalPanel();
                    GUILayout.EndArea();
                    break;
                default: Note(area, "Ainda não há bloqueador deste tipo."); break;
            }
            CaptureIfAsked();
        }

        static void Note(Rect area, string text)
        {
            var style = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            style.normal.textColor = new Color(0.8f, 0.8f, 0.86f);
            GUI.Label(area, text, style);
        }

        void UpperPanel()
        {
            EditorGUILayout.LabelField("Folhagem (Upper Layer)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Cobre a casa e esconde a peça, e a peça não troca nem combina até ela sair. Sai com um golpe (combinação ao lado ou especial).\nClique numa folhagem: golpe. Passe o mouse: mexe nela (toque). As vizinhas balançam em onda.", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetFoliage();
            EditorGUILayout.Space();
            FoliageLayer.Fit = EditorGUILayout.Slider("Tamanho", FoliageLayer.Fit, 1f, 1.4f);
            EditorGUILayout.LabelField("Onda", EditorStyles.boldLabel);
            FoliageLayer.WaveSpeed = EditorGUILayout.Slider("Velocidade (casas/s)", FoliageLayer.WaveSpeed, 2f, 25f);
            FoliageLayer.WaveReach = EditorGUILayout.Slider("Alcance (casas)", FoliageLayer.WaveReach, 1f, 12f);
            FoliageLayer.WaveSeconds = EditorGUILayout.Slider("Balanço (s)", FoliageLayer.WaveSeconds, 0.2f, 1.6f);
            FoliageLayer.SwayAngle = EditorGUILayout.Slider("Giro (graus)", FoliageLayer.SwayAngle, 0f, 8f);
            FoliageLayer.SwayPush = EditorGUILayout.Slider("Empurrão", FoliageLayer.SwayPush, 0f, 0.25f);
            FoliageLayer.SwaySquash = EditorGUILayout.Slider("Inchada", FoliageLayer.SwaySquash, 0f, 0.3f);
            FoliageLayer.TouchWave = EditorGUILayout.Slider("Força no toque", FoliageLayer.TouchWave, 0f, 1f);
            EditorGUILayout.LabelField("Pedaços", EditorStyles.boldLabel);
            FoliageLayer.BreakLeaves = EditorGUILayout.IntSlider("Folhas no golpe", FoliageLayer.BreakLeaves, 0, 40);
            FoliageLayer.BreakPetals = EditorGUILayout.IntSlider("Pétalas no golpe", FoliageLayer.BreakPetals, 0, 12);
            FoliageLayer.TouchLeaves = EditorGUILayout.IntSlider("Folhas no toque", FoliageLayer.TouchLeaves, 0, 10);
            EditorGUILayout.Space();
            if (folArt == null)
            {
                EditorGUILayout.HelpBox("Arte não importada. Rode: Royal Aves > Elementos > Folhagem > Preparar folhagem.", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (GUILayout.Button("Jogar fase de teste (Play)")) FoliageTools.PlayTestLevel();
            EditorGUILayout.HelpBox("Os ajustes valem no jogo, mas voltam ao padrão na próxima recompilação. Me passe os valores que ficarem bons para eu gravar no código.", MessageType.Info);
        }

        // ------------------------------------------------------------------ Upper Layer: folhagem

        void ResetFoliage()
        {
            leaves.Clear(); folHover = new Vector2Int(-1, -1);
            goalLeft[1] = FoliageShape.Sum(line => line.Count(ch => ch == 'F')); flyers.RemoveAll(f => f.kind == 1);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    fol[c, r] = FoliageShape[r][c] == 'F'; folSwayAt[c, r] = -1f; folGone[c, r] = -1f;
                    pieceColor[c, r] = Random.Range(0, PieceColors.Length);
                }
        }

        // A mesma onda do jogo (FoliageLayer.Wave), a partir da casa (col, row).
        void FoliageWave(int col, int row, float strength)
        {
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    if (!fol[c, r]) continue;
                    var away = new Vector2(c - col, -(r - row)); var distance = away.magnitude;
                    if (distance > FoliageLayer.WaveReach) continue;
                    var gain = strength * (1f - distance / Mathf.Max(0.5f, FoliageLayer.WaveReach)) / (1f + distance * 0.12f);
                    if (folSwayAt[c, r] >= 0f && clock - folSwayAt[c, r] < FoliageLayer.WaveSeconds * 0.5f && folGain[c, r] > gain) continue;
                    folSwayAt[c, r] = clock + distance / Mathf.Max(0.5f, FoliageLayer.WaveSpeed);
                    folGain[c, r] = gain; folFrom[c, r] = distance > 0.05f ? away.normalized : Vector2.up;
                }
        }

        void FoliageShed(int col, int row, int count, int petals, float force)
        {
            for (var i = 0; i < count + petals; i++)
            {
                var petal = i >= count;
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.2f, 3.8f) * force;
                leaves.Add(new Leaf
                {
                    art = petal ? petalArt : leafArt, gravity = 6.5f, aspect = petal ? 1f : 0.62f, flutter = Random.Range(0.4f, 1.1f),
                    at = new Vector2(col + 0.5f, row + 0.5f) + Random.insideUnitCircle * 0.32f,
                    speed = new Vector2(Mathf.Cos(angle), -(Mathf.Sin(angle) * 0.8f + 0.9f)) * speed,
                    life = Random.Range(0.6f, 1.05f), size = petal ? Random.Range(0.10f, 0.15f) : Random.Range(0.16f, 0.30f),
                    turn = Random.Range(-420f, 420f), age = -Random.Range(0f, 0.06f),
                    color = petal ? (Random.value < 0.5f ? FoliageLayer.PetalPurple : FoliageLayer.PetalCream) : Color.Lerp(FoliageLayer.LeafDark, FoliageLayer.LeafLight, Random.value),
                });
            }
        }

        void FoliageHit(int col, int row)
        {
            if (!fol[col, row]) return;
            fol[col, row] = false; folGone[col, row] = clock;
            RoyalAves.Effects.BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            RoyalAves.Effects.BlockerSounds.Play(RoyalAves.Effects.BlockerSounds.FoliageBreak);
            FoliageShed(col, row, FoliageLayer.BreakLeaves, FoliageLayer.BreakPetals, 1f);
            Puff(col, row, new Color(0.80f, 0.95f, 0.55f, 0.45f));
            Launch(1, new Vector2(col + 0.5f, row + 0.5f), 0.06f);
            FoliageWave(col, row, 1f);
        }

        void FoliageTouch(int col, int row)
        {
            if (!fol[col, row]) return;
            RoyalAves.Effects.BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            RoyalAves.Effects.BlockerSounds.Play(RoyalAves.Effects.BlockerSounds.FoliageRustle, 0.8f, 0.12f);
            FoliageShed(col, row, FoliageLayer.TouchLeaves, 0, 0.55f);
            FoliageWave(col, row, FoliageLayer.TouchWave);
        }

        void DrawFoliage(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    var rect = new Rect(board.x + c * cell, board.y + r * cell, cell, cell);
                    EditorGUI.DrawRect(rect, (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
                    // peça de mentira (todas as casas têm peça, inclusive por baixo da folhagem)
                    if (dustArt != null)
                    {
                        var before = GUI.color; GUI.color = PieceColors[pieceColor[c, r]];
                        var inner = new Rect(rect.x + cell * 0.06f, rect.y + cell * 0.06f, cell * 0.88f, cell * 0.88f);
                        GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill); GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill);
                        GUI.color = before;
                    }
                }
            if (folArt != null)
                for (var r = 0; r < Rows; r++)
                    for (var c = 0; c < Cols; c++)
                    {
                        var centre = new Vector2(board.x + (c + 0.5f) * cell, board.y + (r + 0.5f) * cell);
                        var size = cell * FoliageLayer.Fit;
                        if (!fol[c, r])
                        {
                            // saindo: estufa e some
                            if (folGone[c, r] < 0f) continue;
                            var u = (clock - folGone[c, r]) / Mathf.Max(0.05f, FoliageLayer.PopSeconds);
                            if (u >= 1f) { folGone[c, r] = -1f; continue; }
                            var pop = size * FoliageLayer.PopScale(u);
                            var faded = GUI.color; GUI.color = new Color(1f, 1f, 1f, 1f - u * u);
                            GUI.DrawTexture(new Rect(centre.x - pop * 0.5f, centre.y - pop * 0.5f, pop, pop), folArt.texture, ScaleMode.StretchToFill);
                            GUI.color = faded;
                            continue;
                        }
                        var wave = 0f;
                        if (folSwayAt[c, r] >= 0f)
                        {
                            var u = (clock - folSwayAt[c, r]) / Mathf.Max(0.05f, FoliageLayer.WaveSeconds);
                            if (u >= 1f) folSwayAt[c, r] = -1f; else wave = FoliageLayer.SwayCurve(u) * folGain[c, r];
                        }
                        var from = folFrom[c, r];
                        FoliageLayer.SwayPose(wave, out var grow, out var reach);
                        centre += new Vector2(from.x, -from.y) * (reach * cell);
                        float w = size * (1f + grow.x), h = size * (1f + grow.y);
                        var matrix = GUI.matrix;
                        GUIUtility.RotateAroundPivot(wave * FoliageLayer.SwayAngle * (from.x >= 0f ? 1f : -1f), centre);
                        GUI.DrawTexture(new Rect(centre.x - w * 0.5f, centre.y - h * 0.5f, w, h), folArt.texture, ScaleMode.StretchToFill);
                        GUI.matrix = matrix;
                    }
            DrawLeaves(board, cell);
            DrawGoal(1, cell); DrawFlyers(1, board, cell);

            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            var inside = over.x >= 0 && over.y >= 0 && over.x < Cols && over.y < Rows;
            if (e.type == EventType.MouseDown && e.button == 0 && inside && fol[over.x, over.y]) { FoliageHit(over.x, over.y); e.Use(); Repaint(); }
            else if (e.type == EventType.MouseMove || e.type == EventType.Repaint)
            {
                // um toque por entrada na casa
                if (!inside) folHover = new Vector2Int(-1, -1);
                else if (over != folHover) { folHover = over; FoliageTouch(over.x, over.y); }
            }
        }

        void BushPanel()
        {
            EditorGUILayout.LabelField("Arbusto (Layered)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("2x2 dentro do nicho, 5 estados. Clique nele: um golpe.\nNo quinto ele se desfaz e a grama nasce nas casas dele e em volta (4x4).", MessageType.None);
            EditorGUILayout.LabelField("Golpes", hits + " de " + BushLayer.Hits);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Golpe")) Hit();
                if (GUILayout.Button("Recomeçar")) ResetBush();
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tamanho", EditorStyles.boldLabel);
            BushLayer.NicheFit = EditorGUILayout.Slider("Nicho", BushLayer.NicheFit, 0.7f, 1.5f);
            BushLayer.BushFit = EditorGUILayout.Slider("Escultura", BushLayer.BushFit, 0.5f, 1.3f);
            BushLayer.BushLift = EditorGUILayout.Slider("Altura da escultura", BushLayer.BushLift, -0.15f, 0.15f);
            if (hits < BushLayer.Hits)
            {
                // acerto fino do estado que está na tela
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Acerto do estado " + (hits + 1), EditorStyles.boldLabel);
                var fine = BushLayer.StageSize[hits]; var shift = BushLayer.StageShift[hits];
                fine.x = EditorGUILayout.Slider("Largura", fine.x, 0.7f, 1.2f);
                fine.y = EditorGUILayout.Slider("Altura", fine.y, 0.7f, 1.2f);
                shift.x = EditorGUILayout.Slider("Para a direita", shift.x, -0.1f, 0.1f);
                shift.y = EditorGUILayout.Slider("Para cima", shift.y, -0.1f, 0.1f);
                BushLayer.StageSize[hits] = fine; BushLayer.StageShift[hits] = shift;
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Golpe", EditorStyles.boldLabel);
            BushLayer.HitSeconds = EditorGUILayout.Slider("Tremida (s)", BushLayer.HitSeconds, 0.1f, 0.8f);
            BushLayer.HitSquash = EditorGUILayout.Slider("Amassada", BushLayer.HitSquash, 0f, 0.4f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Grama", EditorStyles.boldLabel);
            BushLayer.GrassRing = EditorGUILayout.IntSlider("Casas em volta", BushLayer.GrassRing, 0, 3);
            BushLayer.GrassLayers = EditorGUILayout.IntSlider("Camadas de grama", BushLayer.GrassLayers, 1, 2);
            BushLayer.GrassStep = EditorGUILayout.Slider("Atraso por anel (s)", BushLayer.GrassStep, 0f, 0.3f);
            EditorGUILayout.Space();
            if (stages == null || stages.Any(s => s == null) || niche == null)
            {
                EditorGUILayout.HelpBox("Artes não importadas como sprite. Rode: Royal Aves > Elementos > Arbusto > Preparar arbusto.", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (GUILayout.Button("Jogar fase de teste (Play)")) BushTools.PlayTestLevel();
            EditorGUILayout.HelpBox("Os ajustes valem no jogo, mas voltam ao padrão na próxima recompilação. Me passe os valores que ficarem bons para eu gravar no código.", MessageType.Info);
        }

        void DrawBush(Rect area)
        {
            var cell = Mathf.Floor(Mathf.Min(area.width / (Cols + 1f), area.height / (Rows + 1f)));
            var board = new Rect(area.x + (area.width - cell * Cols) * 0.5f, area.y + (area.height - cell * Rows) * 0.5f, cell * Cols, cell * Rows);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                {
                    var rect = new Rect(board.x + c * cell, board.y + r * cell, cell, cell);
                    EditorGUI.DrawRect(rect, (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
                }
            // grama por cima de todas as casas: como no jogo, o miolo da arte tem o tamanho da casa e as pontas das folhas
            // passam um pouco para as casas vizinhas (por isso é desenhada depois do piso, senão o piso corta as pontas)
            var blades = BushLayer.GrassLayers >= 2 && grassDark != null ? grassDark : grass;
            if (blades != null)
                for (var r = 0; r < Rows; r++)
                    for (var c = 0; c < Cols; c++)
                    {
                        if (!planted[c, r]) continue;
                        var centre = new Vector2(board.x + (c + 0.5f) * cell, board.y + (r + 0.5f) * cell);
                        // nasce crescendo
                        var grow = Mathf.Clamp01((clock - plantedAt[c, r]) / 0.18f);
                        var size = cell / 0.88f * (0.4f + 0.6f * grow) * (1f + 0.15f * Mathf.Sin(grow * Mathf.PI));
                        GUI.DrawTexture(new Rect(centre.x - size * 0.5f, centre.y - size * 0.5f, size, size), blades, ScaleMode.StretchToFill);
                    }

            var block = new Rect(board.x + BushCol * cell, board.y + BushRow * cell, cell * 2f, cell * 2f);
            var gone = hits >= BushLayer.Hits;
            if (niche != null)
            {
                // some depois da grama do bloco
                var fade = gone ? 1f - Mathf.Clamp01((sinceGone - 0.05f) / Mathf.Max(0.05f, BushLayer.LeaveSeconds)) : 1f;
                if (fade > 0f)
                {
                    var size = block.width * BushLayer.NicheFit * (gone ? 0.75f + 0.25f * fade : 1f);
                    var before = GUI.color; GUI.color = new Color(1f, 1f, 1f, fade);
                    GUI.DrawTexture(new Rect(block.center.x - size * 0.5f, block.center.y - size * 0.5f, size, size), niche.texture, ScaleMode.ScaleToFit);
                    GUI.color = before;
                }
            }
            if (!gone && stages != null && stages.Length > 0 && stages[Mathf.Min(hits, stages.Length - 1)] != null)
            {
                var u = Mathf.Clamp01(sinceHit / Mathf.Max(0.05f, BushLayer.HitSeconds));
                var wave = u < 1f ? Mathf.Sin(u * Mathf.PI * 3f) * Mathf.Exp(-u * 3.5f) : 0f;
                // o mesmo acerto fino por estado do jogo (BushLayer.StageSize / StageShift)
                var stage = Mathf.Min(hits, stages.Length - 1);
                var fine = BushLayer.StageSize[Mathf.Min(stage, BushLayer.StageSize.Length - 1)];
                var shift = BushLayer.StageShift[Mathf.Min(stage, BushLayer.StageShift.Length - 1)];
                var texture = stages[stage].texture;
                var fit = block.width * BushLayer.BushFit / Mathf.Max(texture.width, texture.height);
                float w = texture.width * fit * fine.x * (1f + wave * BushLayer.HitSquash), h = texture.height * fit * fine.y * (1f - wave * BushLayer.HitSquash);
                var centre = new Vector2(block.center.x + block.width * shift.x, block.center.y - block.width * (BushLayer.BushLift + shift.y));
                var rect = new Rect(centre.x - w * 0.5f, centre.y - h * 0.5f, w, h);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-wave * 4f, centre);
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill);
                GUI.matrix = matrix;
            }

            DrawLeaves(board, cell);

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && block.Contains(e.mousePosition)) { Hit(); e.Use(); Repaint(); }
        }

        void DrawLeaves(Rect board, float cell)
        {
            foreach (var leaf in leaves)
            {
                if (leaf.age < 0f) continue;
                var k = leaf.age / leaf.life;
                var at = new Vector2(board.x + leaf.at.x * cell, board.y + leaf.at.y * cell);
                var size = leaf.size * cell * (leaf.grow > 0f ? 1f + leaf.grow * k * 2f : 1f - 0.4f * k);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(leaf.turn * leaf.age, at);
                var color = leaf.color; color.a *= 1f - Mathf.Clamp01((k - 0.5f) / 0.5f);
                var tall = size * leaf.aspect * (leaf.flutter > 0f ? 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(leaf.age * 7f + leaf.turn)) : 1f);      // a folha vira no ar
                var rect = new Rect(at.x - size * 0.5f, at.y - tall * 0.5f, size, tall);
                if (leaf.art != null)
                {
                    var before = GUI.color; GUI.color = color;
                    GUI.DrawTexture(rect, leaf.art, ScaleMode.StretchToFill);
                    GUI.color = before;
                }
                else EditorGUI.DrawRect(rect, color);
                GUI.matrix = matrix;
            }
        }

        // ------------------------------------------------------------------ objetivo (quadrinho e voo)

        // Tabuleiro com espaço em cima para o quadrinho do objetivo.
        Rect Layout(Rect area, out float cell)
        {
            cell = Mathf.Floor(Mathf.Min(area.width / (Cols + 1f), area.height / (Rows + 2.2f)));
            var board = new Rect(area.x + (area.width - cell * Cols) * 0.5f, area.y + (area.height - cell * (Rows + 1.3f)) * 0.5f + cell * 1.3f, cell * Cols, cell * Rows);
            lastBoard = board; lastCell = cell;
            goalBox = new Rect(board.center.x - cell * 0.95f, board.y - cell * 1.2f, cell * 1.9f, cell * 1.05f);
            return board;
        }

        // Igual ao jogo: o que quebra só quebra e conta, sem voar até o quadrinho (0 bambu, 1 folhagem, 2 grama).
        static bool OnlyBreaks(int kind) => kind <= 2 || kind == StoneGoal || kind == VaseGoal || kind == CrateGoal || kind == PotionGoal ||
            kind == ColorCrateGoal || kind == SlimeGoal || kind == RuneGoal;

        // from em casas do tabuleiro; delay em segundos.
        void Launch(int kind, Vector2 from, float delay, Sprite art = null)
        {
            if (lastCell <= 1f) return;
            var to = (new Vector2(goalBox.x + goalBox.height * 0.5f, goalBox.center.y) - lastBoard.position) / lastCell;
            flyers.Add(new Flyer
            {
                kind = kind, art = art, from = from, to = to, age = -delay, life = OnlyBreaks(kind) ? 0f : 0.8f, spin = Random.value < 0.5f ? 720f : -720f,
                bend = Vector2.Lerp(from, to, 0.5f) + new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(-0.3f, 0.9f)),
            });
        }

        void DrawIcon(int kind, Vector2 centre, float size, float angle, float alpha, Sprite own = null)
        {
            if (kind == HiveGoal) { DrawBee(centre, size, false, angle, alpha, false); return; }      // a abelha inteira, de asas paradas
            var sprite = own != null ? own : kind == StoneGoal ? stoneLight[0] : kind == BookGoal ? (bookArt != null ? bookArt[0] : null) : kind == SafeBookGoal ? safeClosed : kind == WaxGoal ? waxIcon : kind == RuneStoneGoal ? rsIcon : kind == HourglassGoal ? hgIcon : kind == SarcGoal ? sarcLid : kind == SandGoal && sheetArt != null ? sheetArt : kind == SandGoal || kind == SandLowerGoal || kind == UnicornGoal ? sandArt : kind == SpiritGoal ? spiritArt : kind == RuneGoal ? RoyalAves.Effects.RuneArt.Whole : kind == SlimeGoal ? slimeGoalArt : kind == ColorCrateGoal ? colorCrateGoalArt : kind == PotionGoal ? potionGoalArt : kind == 0 ? bambooGoal : kind == 1 ? folArt : kind == VaseGoal ? vaseWhole : kind == CrateGoal ? (crateArt != null ? crateArt[0] : null) : grassGoal;
            var texture = sprite != null ? sprite.texture : kind == 2 ? grass : null;
            if (texture == null) return;
            float h = size, w = size * texture.width / Mathf.Max(1f, texture.height);
            if (w > size) { h *= size / w; w = size; }
            var matrix = GUI.matrix; var before = GUI.color;
            GUIUtility.RotateAroundPivot(angle, centre);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(centre.x - w * 0.5f, centre.y - h * 0.5f, w, h), texture, ScaleMode.StretchToFill);
            GUI.matrix = matrix; GUI.color = before;
        }

        void DrawGoal(int kind, float cell)
        {
            var pulse = goalPulse[kind] < 0.25f ? 1f + 0.14f * Mathf.Sin(goalPulse[kind] / 0.25f * Mathf.PI) : 1f;
            var box = goalBox; var centre = box.center; box.width *= pulse; box.height *= pulse; box.center = centre;
            EditorGUI.DrawRect(new Rect(box.x - 3f, box.y - 3f, box.width + 6f, box.height + 6f), new Color(0.98f, 0.80f, 0.30f));
            EditorGUI.DrawRect(box, new Color(0.20f, 0.22f, 0.40f));
            DrawIcon(kind, new Vector2(box.x + box.height * 0.5f, box.center.y), box.height * 0.84f, 0f, 1f);
            var done = goalLeft[kind] <= 0;
            var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(10, (int)(box.height * 0.44f)) };
            style.normal.textColor = done ? new Color(0.45f, 0.95f, 0.45f) : Color.white;
            GUI.Label(new Rect(box.x + box.height * 0.9f, box.y, box.width - box.height * 0.9f, box.height), done ? "✓" : goalLeft[kind].ToString(), style);
        }

        void DrawFlyers(int kind, Rect board, float cell)
        {
            foreach (var flyer in flyers)
            {
                if (flyer.kind != kind || flyer.age < 0f || flyer.life <= 0f) continue;
                var u = Mathf.Clamp01(flyer.age / flyer.life); var e = u * u * (3f - 2f * u);
                // arco de saída até o quadrinho
                var at = Vector2.Lerp(Vector2.Lerp(flyer.from, flyer.bend, e), Vector2.Lerp(flyer.bend, flyer.to, e), e);
                var size = cell * Mathf.Lerp(0.95f, 0.6f, e) * (1f + 0.3f * Mathf.Sin(Mathf.Clamp01(u * 5f) * Mathf.PI));
                DrawIcon(kind, new Vector2(board.x + at.x * cell, board.y + at.y * cell), size, flyer.spin * e, Mathf.Clamp01(u * 8f), flyer.art);
            }
        }

        // Sopro macio (pó, folhinhas miúdas) na casa.
        void Puff(int col, int row, Color color)
        {
            for (var i = 0; i < 5; i++)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = -0.3f, aspect = 1f, grow = Random.Range(0.5f, 0.9f),
                    at = new Vector2(col + 0.5f, row + 0.5f) + Random.insideUnitCircle * 0.25f,
                    speed = Random.insideUnitCircle * 0.9f, life = Random.Range(0.3f, 0.5f), size = Random.Range(0.35f, 0.55f), color = color,
                });
        }

        // ------------------------------------------------------------------ Lower Layer: grama

        void ResetGrass()
        {
            leaves.Clear(); cuts.Clear(); flyers.RemoveAll(f => f.kind == 2); goalLeft[2] = 0;
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++) { turf[c, r] = TurfShape[r][c] == 'G'; turfGone[c, r] = -1f; if (turf[c, r]) goalLeft[2]++; }
        }

        void LowerPanel()
        {
            EditorGUILayout.LabelField("Lower Layer", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Grama", EditorStyles.miniBoldLabel);
            EditorGUILayout.HelpBox("Fica por baixo da peça. Uma combinação na casa (ou power-up) arranca a grama dela.\nClique numa casa com grama: golpe.", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetGrass();
        }

        void GrassHit(int col, int row)
        {
            if (!turf[col, row]) return;
            turf[col, row] = false; turfGone[col, row] = clock;
            RoyalAves.Effects.BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            RoyalAves.Effects.BlockerSounds.Play(RoyalAves.Effects.BlockerSounds.BushCut, 0.7f);
            // as mesmas 18 lâminas do jogo (última camada), recortadas da arte em posições espalhadas pela casa
            var blades = new Blade[18];
            for (var i = 0; i < blades.Length; i++)
            {
                var region = new Rect(0.12f + (i % 4) * 0.19f + Random.Range(0f, 0.05f), 0.10f + (i / 4 % 4) * 0.17f + Random.Range(0f, 0.06f), Random.Range(0.11f, 0.15f), Random.Range(0.20f, 0.28f));
                var side = Random.Range(0.35f, 1.3f) * (Random.value < 0.5f ? -1f : 1f);
                blades[i] = new Blade
                {
                    region = region, side = side, lift = Random.Range(1.5f, 2.6f), spin = Random.Range(220f, 520f) * (side > 0f ? -1f : 1f),
                    // a lâmina só salta quando o risco passa por ela (da esquerda para a direita)
                    delay = region.center.x * 0.10f + Random.Range(0f, 0.03f), phase = Random.Range(0f, Mathf.PI * 2f), tilt = Random.Range(-35f, 35f),
                };
            }
            cuts.Add(new Cut { col = col, row = row, blades = blades });
            Launch(2, new Vector2(col + 0.5f, row + 0.5f), 0.06f);
        }

        // Lâminas e risco do corte, com as contas do GrassDefoliateEffect. Medidas do jogo em unidades da arte da grama
        // (a casa vale 1,95 unidade; a arte passa da casa: casa / 0,88).
        void DrawCuts(Rect board, float cell)
        {
            if (Event.current.type != EventType.Repaint || grass == null || cuts.Count == 0) return;
            if (bladeMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                bladeMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            const float trajectory = 0.62f + 0.55f, leafSeconds = 0.8f;
            float art = cell / 0.88f, unit = cell / 1.95f;
            bladeMaterial.mainTexture = grass;
            bladeMaterial.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            foreach (var cut in cuts)
            {
                var centre = new Vector2(board.x + (cut.col + 0.5f) * cell, board.y + (cut.row + 0.5f) * cell);
                foreach (var blade in cut.blades)
                {
                    var age = cut.age * trajectory / leafSeconds - blade.delay;
                    if (age < 0f) continue;
                    var t = Mathf.Clamp01(age / (trajectory - blade.delay));
                    var travel = 1f - Mathf.Exp(-3f * age);
                    var flutter = Mathf.Sin(t * Mathf.PI * 3f + blade.phase) * 0.045f * Mathf.Sin(t * Mathf.PI);
                    // deslocamento em unidades da arte, y para cima
                    var offset = new Vector2(blade.side * travel + flutter, blade.lift * 2f * age - 5.5f * age * age) * unit;
                    var rotation = (blade.tilt + blade.spin * t) * Mathf.Deg2Rad; float sin = Mathf.Sin(rotation), cos = Mathf.Cos(rotation);
                    var scale = 1f - t * 0.15f; var turn = 0.20f + 0.80f * Mathf.Abs(Mathf.Cos(t * Mathf.PI * 2f));
                    var alpha = Mathf.Clamp01(age / 0.035f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.72f) / 0.28f)));
                    var middle = blade.region.center;
                    GL.Color(new Color(1f, 1f, 1f, alpha));
                    for (var edge = 0; edge < BladeOutline.Length; edge++)
                        for (var corner = 0; corner < 3; corner++)
                        {
                            var normal = corner == 0 ? new Vector2(0.47f, 0.48f) : BladeOutline[(edge + corner - 1) % BladeOutline.Length];
                            var point = blade.region.min + Vector2.Scale(normal, blade.region.size);
                            var shape = (point - middle) * art * 1.45f;
                            float x = shape.x * turn * scale, y = shape.y * scale;
                            var at = (middle - new Vector2(0.5f, 0.5f)) * art + offset + new Vector2(x * cos - y * sin, x * sin + y * cos);
                            GL.TexCoord2(point.x, point.y);
                            GL.Vertex3(centre.x + at.x, centre.y - at.y, 0f);
                        }
                }
            }
            GL.End();

            // risco: traço claro, fino nas pontas, que cresce atravessando a casa (inclinado 16 graus) e some
            if (slashArt == null)
            {
                const int w = 96, h = 16;
                slashArt = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[w * h];
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        float u = (x + 0.5f) / w, v = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                        pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((Mathf.Sin(u * Mathf.PI) - v) * 3f));
                    }
                slashArt.SetPixels(pixels); slashArt.Apply();
            }
            foreach (var cut in cuts)
            {
                const float sweep = 0.10f, life = 0.24f;
                if (cut.age >= life) continue;
                var centre = new Vector2(board.x + (cut.col + 0.5f) * cell, board.y + (cut.row + 0.5f) * cell);
                var grow = Mathf.Clamp01(cut.age / sweep); var fade = 1f - Mathf.Clamp01((cut.age - sweep) / (life - sweep));
                var length = art * 1.25f;
                float wide = length * (1f - (1f - grow) * (1f - grow)), thick = length * 0.55f * (0.35f + 0.65f * fade) * 16f / 96f;
                var matrix = GUI.matrix; var before = GUI.color;
                GUIUtility.RotateAroundPivot(-16f, centre);
                GUI.color = new Color(1f, 1f, 0.9f, 0.9f * fade);
                GUI.DrawTexture(new Rect(centre.x - length * 0.5f, centre.y - thick * 0.5f, wide, thick), slashArt, ScaleMode.StretchToFill);
                GUI.matrix = matrix; GUI.color = before;
            }
        }

        void DrawGrass(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));
            // grama por cima do piso (as pontas passam um pouco para as casas vizinhas) e por baixo das peças
            if (grass != null)
                for (var r = 0; r < Rows; r++)
                    for (var c = 0; c < Cols; c++)
                    {
                        var centre = new Vector2(board.x + (c + 0.5f) * cell, board.y + (r + 0.5f) * cell);
                        var size = cell / 0.88f; var alpha = 1f;
                        if (!turf[c, r])
                        {
                            // cortada: some em 0,2 s encolhendo um pouco (como no jogo)
                            if (turfGone[c, r] < 0f) continue;
                            var u = (clock - turfGone[c, r]) / 0.20f;
                            if (u >= 1f) { turfGone[c, r] = -1f; continue; }
                            size *= 1f - u * 0.08f; alpha = 1f - Mathf.SmoothStep(0f, 1f, u);
                        }
                        var before = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
                        GUI.DrawTexture(new Rect(centre.x - size * 0.5f, centre.y - size * 0.5f, size, size), grass, ScaleMode.StretchToFill);
                        GUI.color = before;
                    }
            if (dustArt != null)
                for (var c = 0; c < Cols; c++)
                    for (var r = 0; r < Rows; r++)
                    {
                        var before = GUI.color; GUI.color = PieceColors[pieceColor[c, r]];
                        var inner = new Rect(board.x + (c + 0.14f) * cell, board.y + (r + 0.14f) * cell, cell * 0.72f, cell * 0.72f);
                        GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill); GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill);
                        GUI.color = before;
                    }
            DrawCuts(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(2, cell); DrawFlyers(2, board, cell);

            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            if (e.type == EventType.MouseDown && e.button == 0 && over.x >= 0 && over.y >= 0 && over.x < Cols && over.y < Rows && turf[over.x, over.y]) { GrassHit(over.x, over.y); e.Use(); Repaint(); }
        }

        // ------------------------------------------------------------------ Column: bambu

        void BambooPanel()
        {
            EditorGUILayout.LabelField("Bambu (Column)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Tipo coluna: nada quebra, o bloqueador é consumido pela ponta. Cada golpe em qualquer casa do bambu (match ao lado ou power-up) liga a máquina e uma casa de bambu entra nela. Clique no bambu: um golpe.", MessageType.None);
            EditorGUILayout.LabelField("Golpes", bHits + " de " + BambooCells);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Golpe")) HitBamboo();
                if (GUILayout.Button("Recomeçar")) ResetBamboo();
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tamanho", EditorStyles.boldLabel);
            BambooLayer.BambooFit = EditorGUILayout.Slider("Bambu", BambooLayer.BambooFit, 0.4f, 1f);
            BambooLayer.MachineFit = EditorGUILayout.Slider("Máquina", BambooLayer.MachineFit, 0.6f, 1.3f);
            BambooLayer.TeethFit = EditorGUILayout.Slider("Dentes", BambooLayer.TeethFit, 0.6f, 1.3f);
            BambooLayer.TeethOut = EditorGUILayout.Slider("Dentes para fora da casa", BambooLayer.TeethOut, -0.2f, 0.3f);
            BambooLayer.RingWidth = EditorGUILayout.Slider("Largura do anel", BambooLayer.RingWidth, 0.4f, 1.2f);
            BambooLayer.BambooDrop = EditorGUILayout.Slider("Bambu para baixo", BambooLayer.BambooDrop, -0.08f, 0.08f);
            BambooLayer.Tuck = EditorGUILayout.Slider("Peça por baixo do anel", BambooLayer.Tuck, 0f, 0.15f);
            BambooLayer.Cover = EditorGUILayout.Slider("Peça por cima do anel", BambooLayer.Cover, 0f, 0.15f);
            BambooLayer.LastReach = EditorGUILayout.Slider("Última peça nos dentes", BambooLayer.LastReach, 0f, 0.5f);
            BambooLayer.RingShift = EditorGUILayout.Slider("Anel para a direita", BambooLayer.RingShift, -0.1f, 0.15f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Golpe", EditorStyles.boldLabel);
            BambooLayer.PullSeconds = EditorGUILayout.Slider("Máquina trabalhando (s)", BambooLayer.PullSeconds, 0.2f, 1.2f);
            BambooLayer.MachineShake = EditorGUILayout.Slider("Vibração da máquina", BambooLayer.MachineShake, 0f, 0.1f);
            BambooLayer.BambooTremble = EditorGUILayout.Slider("Tremida do bambu", BambooLayer.BambooTremble, 0f, 0.06f);
            BambooLayer.TeethBite = EditorGUILayout.Slider("Mordida dos dentes", BambooLayer.TeethBite, 0f, 0.2f);
            BambooLayer.Chips = EditorGUILayout.IntSlider("Lascas", BambooLayer.Chips, 0, 24);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Brilho dos dentes", EditorStyles.boldLabel);
            BambooLayer.ShineEvery = EditorGUILayout.Slider("Intervalo (s)", BambooLayer.ShineEvery, 0.3f, 6f);
            BambooLayer.ShineSeconds = EditorGUILayout.Slider("Duração (s)", BambooLayer.ShineSeconds, 0.15f, 1.2f);
            BambooLayer.ShineSize = EditorGUILayout.Slider("Tamanho", BambooLayer.ShineSize, 0.15f, 0.9f);
            EditorGUILayout.Space();
            if (bFront == null || bMiddle == null || bLong == null || bRing == null || bMachine == null || bTeeth == null)
            {
                EditorGUILayout.HelpBox("Artes não importadas como sprite. Rode: Royal Aves > Elementos > Bambu > Preparar bambu.", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (GUILayout.Button("Jogar fase de teste (Play)")) BambooTools.PlayTestLevel();
            EditorGUILayout.HelpBox("Os ajustes valem no jogo, mas voltam ao padrão na próxima recompilação. Me passe os valores que ficarem bons para eu gravar no código.", MessageType.Info);
        }

        // cx, cy, w, h em casas, a partir de o (cy para cima).
        static void Piece(Sprite sprite, Vector2 o, float cell, float cx, float cy, float w, float h)
        {
            if (sprite == null) return;
            GUI.DrawTexture(new Rect(o.x + (cx - w * 0.5f) * cell, o.y - (cy + h * 0.5f) * cell, w * cell, h * cell), sprite.texture, ScaleMode.StretchToFill);
        }

        // Sombra leve, como a do jogo (SoftShadow), para uma arte desenhada no retângulo "rect".
        static void Shade(Rect rect, Sprite sprite)
        {
            var art = sprite != null ? RoyalAves.Effects.PieceShadow.ShadowOf(sprite) : null;
            if (art == null) return;
            var grow = RoyalAves.Effects.PieceShadow.Scale;
            var size = new Vector2(rect.width * art.bounds.size.x / sprite.bounds.size.x, rect.height * art.bounds.size.y / sprite.bounds.size.y) * grow;
            var offset = RoyalAves.Effects.PieceShadow.Offset * rect.height;
            var centre = rect.center + new Vector2(offset.x, -offset.y);
            var before = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, RoyalAves.Effects.SoftShadow.Opacity * before.a);
            GUI.DrawTexture(new Rect(centre - size * 0.5f, size), art.texture, ScaleMode.StretchToFill);
            GUI.color = before;
        }

        static void PieceShade(Sprite sprite, Vector2 o, float cell, float cx, float cy, float w, float h) =>
            Shade(new Rect(o.x + (cx - w * 0.5f) * cell, o.y - (cy + h * 0.5f) * cell, w * cell, h * cell), sprite);

        void DrawBamboo(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));

            // origem: centro da casa da máquina (as mesmas medidas do jogo, BambooLayer)
            var origin = new Vector2(board.x + (BambooFirst + BambooCells + 0.5f) * cell, board.y + (BambooRow + 0.5f) * cell);
            var u = Mathf.Clamp01(bSince / Mathf.Max(0.05f, BambooLayer.PullSeconds));
            var working = u < 1f && bHits > 0;
            var power = working ? Mathf.Sin(u * Mathf.PI) * 0.6f + 0.4f * (1f - u) : 0f;
            if (bGone < 0f)
            {
                // o bambu só aparece à esquerda da boca da máquina
                var clip = new Rect(board.x - cell, origin.y - cell * 0.7f, origin.x + BambooLayer.Mouth * cell - (board.x - cell), cell * 1.4f);
                GUI.BeginClip(clip);
                var o = origin - clip.position;
                var tremble = Mathf.Sin(clock * 95f) * BambooLayer.BambooTremble * power - BambooLayer.BambooDrop;
                // A mesma arrumação do jogo (BambooLayer.Lay): sobra sempre ponta aberta, gomos do meio e o gomo longo junto
                // da máquina. De trás para a frente: cada peça fica atrás da que está à esquerda dela.
                var done = Mathf.Min(BambooCells, Mathf.FloorToInt(bSlide + 0.0001f));
                var left = BambooCells - done; var shift = bSlide - done;
                for (var j = left - 1; j >= 0; j--)
                {
                    // todas as sombras antes de qualquer gomo, como no jogo
                    BambooLayer.PieceShape(j, left, out var k, out var from, out var wide);
                    PieceShade(k == 0 ? bFront : k == 2 ? bLong : bMiddle, o, cell, from + shift + wide * 0.5f, tremble, wide, BambooLayer.BambooFit);
                    if (j > 0) PieceShade(bRing, o, cell, -0.5f - left + j + shift + BambooLayer.RingShift, tremble, BambooLayer.RingDrawWidth, BambooLayer.RingHeight);
                }
                for (var j = left - 1; j >= 0; j--)
                {
                    BambooLayer.PieceShape(j, left, out var kind, out var edge, out var width);
                    Piece(kind == 0 ? bFront : kind == 2 ? bLong : bMiddle, o, cell, edge + shift + width * 0.5f, tremble, width, BambooLayer.BambooFit);
                    if (j > 0) Piece(bRing, o, cell, -0.5f - left + j + shift + BambooLayer.RingShift, tremble, BambooLayer.RingDrawWidth, BambooLayer.RingHeight);
                }
                GUI.EndClip();
            }
            var leave = bGone < 0f ? 0f : Mathf.Clamp01(bGone / Mathf.Max(0.05f, BambooLayer.LeaveSeconds));
            if (leave < 1f)
            {
                var size = bGone < 0f ? 1f : leave < 0.35f ? 1f + 0.18f * Mathf.Sin(leave / 0.35f * Mathf.PI * 0.5f) : 1.18f * (1f - (leave - 0.35f) / 0.65f);
                var shake = BambooLayer.MachineShake * power;
                var at = origin + new Vector2(Mathf.Sin(clock * 83f), Mathf.Cos(clock * 117f)) * shake * cell;
                var matrix = GUI.matrix; var before = GUI.color;
                GUIUtility.ScaleAroundPivot(Vector2.one * size, at);
                GUIUtility.RotateAroundPivot(Mathf.Sin(clock * 61f) * 2.2f * power, at);
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - leave) * 2.5f));
                var bite = Mathf.Abs(Mathf.Sin(clock * 55f)) * BambooLayer.TeethBite * power;
                PieceShade(bMachine, at, cell, BambooLayer.BodyCentre, 0f, BambooLayer.BodyWidth, BambooLayer.MachineFit);
                PieceShade(bTeeth, at, cell, BambooLayer.TeethCentre - bite * 0.5f, 0f, BambooLayer.TeethWidth, BambooLayer.TeethFit);
                Piece(bMachine, at, cell, BambooLayer.BodyCentre, 0f, BambooLayer.BodyWidth, BambooLayer.MachineFit);
                Piece(bTeeth, at, cell, BambooLayer.TeethCentre - bite * 0.5f, 0f, BambooLayer.TeethWidth, BambooLayer.TeethFit);
                if (shineAge >= 0f && shine != null)
                {
                    var k = shineAge / Mathf.Max(0.05f, BambooLayer.ShineSeconds); var grow = Mathf.Sin(k * Mathf.PI);
                    var glint = BambooLayer.ShineSize * (0.25f + 0.75f * grow) * cell;
                    var centre = at + new Vector2((BambooLayer.TeethCentre - BambooLayer.TeethWidth * 0.30f) * cell, -BambooLayer.TeethTips[shineTip] * BambooLayer.TeethFit * cell);
                    GUI.color = new Color(1f, 1f, 1f, grow * GUI.color.a);
                    GUIUtility.RotateAroundPivot(-k * 70f, centre);
                    GUI.DrawTexture(new Rect(centre.x - glint * 0.5f, centre.y - glint * 0.5f, glint, glint), shine, ScaleMode.StretchToFill);
                }
                GUI.matrix = matrix; GUI.color = before;
            }
            DrawLeaves(board, cell);
            DrawGoal(0, cell); DrawFlyers(0, board, cell);

            var e = Event.current;
            var row = new Rect(board.x + BambooFirst * cell, board.y + BambooRow * cell, (BambooCells + 1) * cell, cell);
            if (e.type == EventType.MouseDown && e.button == 0 && row.Contains(e.mousePosition)) { HitBamboo(); e.Use(); Repaint(); }
        }
    }
}
