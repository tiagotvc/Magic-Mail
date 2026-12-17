// Royal Magic/Blockers: dois obstáculos de livro, por enquanto só neste preview (sem tipo de bloco, prefab nem fase).
//
// Aba Layered > Livros (artes em Art/Obstacles/Layered/Books, livro-1..5, recortadas da folha "Ícones de Livros
// Encantados em 3D (2)" do usuário):
//   - Livros simples: 1x1, quebram com combinação ao lado ou power-up (aqui: clique). Cada camada é uma etapa da arte:
//     4 = espinhos e fita, 3 = cantoneiras, 2 = emblema dourado, 1 = capa lisa. Camadas iniciais no painel (padrão 2).
//   - Pilha de livros (hard): 2x2 (livro-5), 5 golpes e SÓ com power-up. No último golpe ela se desfaz e espalha
//     livros soltos de 3 camadas em casas livres em volta. Os livros soltos são do tipo "livro simples": nunca viram
//     pilha nem se espalham de novo (só a pilha tem a arte das capas empilhadas). O objetivo são os livros.
//
// Aba Only Boosters > Cofre de livros (artes em Art/Obstacles/OnlyBoosters/SafeBook, "Safe book" do usuário): 2x2,
// SÓ power-up, 5 golpes: 1º o cadeado salta; 2º a porta abre e mostra os livros; 3º, 4º e 5º saem os livros
// (book_03, book_02, book_01) e no 5º o cofre vazio some e vai para o objetivo.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int BookGoal = 18, SafeBookGoal = 19;
        const string BookArtFolder = "Assets/RoyalAves/Art/Obstacles/Layered/Books/";
        const string SafeBookArtFolder = "Assets/RoyalAves/Art/Obstacles/OnlyBoosters/SafeBook/";
        const int SafeHitsMax = 5;
        static readonly Vector2Int PileCell = new Vector2Int(3, 3);      // canto de cima/esquerda da pilha 2x2
        static readonly string[] BookShape = { "........", ".B....B.", "..B..B..", "...BB...", "...BB...", "..B..B..", ".B....B.", "........" };
        static readonly Vector2Int[] SafeAnchors = { new Vector2Int(1, 1), new Vector2Int(5, 1), new Vector2Int(1, 5), new Vector2Int(5, 5) };      // canto de cima/esquerda de cada cofre 2x2
        static readonly string[] BookModes = { "Livros simples", "Pilha (hard)" };

        // ---- ajustes (valem até a próxima recompilação)
        static int BookStartLayers = 2, PileSpawn = 6, PileSpawnLayers = 3;
        static float BookFit = 0.9f, PileFit = 1.1f, BookPop = 0.25f, PileShimmer = 0.35f, PileSpawnStep = 0.07f, PileFlight = 0.4f;
        static float SafeFit = 0.95f, SafeBooksFit = 1f, SafeDoor = 0.3f;
        static bool PilePips = true, PileMatchCounts = true;
        /// Contador da pilha: quanto falta para ela se desfazer; combinação ao lado tira 1 (se PileMatchCounts), power-up tira PilePowerHit.
        static int PileNeed = 20, PilePowerHit = 4;
        static float VolBookHit = 0.5f, VolPileHit = 0.7f, VolPileBurst = 0.8f, VolSafeLock = 0.8f, VolSafeDoor = 0.7f, VolSafeBook = 0.5f;

        static readonly Color PaperDust = new Color(0.98f, 0.92f, 0.78f), LeatherChip = new Color(0.78f, 0.45f, 0.20f);

        sealed class BookItem { public Vector2Int cell; public int layers; public float hitAt = -10f, bornAt = -10f, goneAt = -1f; public Vector2 from; public bool spawned; }
        sealed class SafeBox { public Vector2Int cell; public int hits; public float hitAt = -10f, goneAt = -1f; }

        Sprite[] bookArt; Sprite safeClosed, safeBase, safeLock; Sprite[] safeBooks;      // safeBooks[0] = book_03 (cheio) .. [2] = book_01
        readonly List<BookItem> books = new List<BookItem>();
        readonly List<SafeBox> safes = new List<SafeBox>();
        int bookMode, pileHits; float pileHitAt = -10f, pileGoneAt = -1f; bool pileSpread;
        Vector2 booksScroll, safeScroll;

        void LoadBookArt()
        {
            bookArt = new Sprite[5];
            for (var i = 0; i < 5; i++) bookArt[i] = LoadSpriteAt(BookArtFolder + "livro-" + (i + 1) + ".png");
            safeClosed = LoadSpriteAt(SafeBookArtFolder + "safe_closed.png");
            safeBase = LoadSpriteAt(SafeBookArtFolder + "safe_base.png");
            safeLock = LoadSpriteAt(SafeBookArtFolder + "lock.png");
            safeBooks = new[] { LoadSpriteAt(SafeBookArtFolder + "book_03.png"), LoadSpriteAt(SafeBookArtFolder + "book_02.png"), LoadSpriteAt(SafeBookArtFolder + "book_01.png") };
        }

        // ------------------------------------------------------------------ livros (Layered)

        void ResetBooks()
        {
            books.Clear(); flyers.RemoveAll(f => f.kind == BookGoal);
            pileHits = 0; pileHitAt = -10f; pileGoneAt = -1f; pileSpread = false;
            if (bookMode == 0)
            {
                for (var r = 0; r < Rows; r++)
                    for (var c = 0; c < Cols; c++)
                        if (BookShape[r][c] == 'B') books.Add(new BookItem { cell = new Vector2Int(c, r), layers = BookStartLayers });
                goalLeft[BookGoal] = books.Count;
            }
            else goalLeft[BookGoal] = PileSpawn;
        }

        bool PileStanding => bookMode == 1 && (pileGoneAt < 0f || clock < pileGoneAt + 0.2f);
        bool InPile(int c, int r) => c >= PileCell.x && c <= PileCell.x + 1 && r >= PileCell.y && r <= PileCell.y + 1;
        Vector2 PileCentre => new Vector2(PileCell.x + 1f, PileCell.y + 1f);

        BookItem BookAt(int c, int r) => books.Find(b => b.cell.x == c && b.cell.y == r && (b.layers > 0 || clock - b.goneAt < 0.2f));

        void BookHit(BookItem b)
        {
            if (b.layers <= 0 || clock < b.bornAt + PileFlight) return;
            b.layers--; b.hitAt = clock;
            var centre = new Vector2(b.cell.x + 0.5f, b.cell.y + 0.5f);
            PaperBurst(centre, b.layers == 0 ? 10 : 6, b.layers == 0 ? 1.1f : 0.8f);
            LeatherChips(centre, 5, 0.9f);
            Sfx(SndLid, VolBookHit, b.layers == 0 ? 1.15f : 1.4f);
            if (b.layers == 0)
            {
                b.goneAt = clock;
                Puff(b.cell.x, b.cell.y, new Color(PaperDust.r, PaperDust.g, PaperDust.b, 0.5f));
                Launch(BookGoal, centre, 0.12f, bookArt != null ? bookArt[0] : null);
            }
        }

        /// Golpe na pilha: power-up tira PilePowerHit do contador, combinação ao lado tira 1 (se estiver ligado).
        void PileHit(bool power = true)
        {
            if (!PileStanding || pileHits >= PileNeed || (!power && !PileMatchCounts)) return;
            pileHits = Mathf.Min(PileNeed, pileHits + (power ? PilePowerHit : 1)); pileHitAt = clock;
            PaperBurst(PileCentre, power ? 12 : 5, power ? 1.2f : 0.8f);
            LeatherChips(PileCentre, power ? 8 : 3, power ? 1.2f : 0.8f);
            Sfx(SndLid, VolPileHit * (power ? 1f : 0.6f), power ? 0.85f : 1.1f);
            if (pileHits >= PileNeed) pileGoneAt = clock + PileShimmer;
        }

        /// A pilha se desfaz: livros soltos (sempre do tipo simples, com PileSpawnLayers camadas) voam para as casas livres
        /// mais perto dela. Se faltar casa, o que sobra conta direto no objetivo.
        void SpreadPile()
        {
            pileSpread = true;
            Sfx(SndCrumble, VolPileBurst, 1.1f);
            PaperBurst(PileCentre, 30, 1.8f);
            LeatherChips(PileCentre, 16, 1.6f);
            for (var dx = 0; dx < 2; dx++) for (var dy = 0; dy < 2; dy++) Puff(PileCell.x + dx, PileCell.y + dy, new Color(PaperDust.r, PaperDust.g, PaperDust.b, 0.55f));
            var free = new List<Vector2Int>();
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    if (BookAt(c, r) == null) free.Add(new Vector2Int(c, r));
            var keys = new Dictionary<Vector2Int, float>();
            foreach (var f in free) keys[f] = Vector2.Distance(new Vector2(f.x + 0.5f, f.y + 0.5f), PileCentre) + Random.Range(0f, 1.6f);
            free.Sort((a, b) => keys[a].CompareTo(keys[b]));
            var n = Mathf.Min(PileSpawn, free.Count);
            for (var i = 0; i < n; i++)
                books.Add(new BookItem { cell = free[i], layers = PileSpawnLayers, bornAt = clock + i * PileSpawnStep, from = PileCentre, spawned = true });
            goalLeft[BookGoal] -= PileSpawn - n;
        }

        void LeatherChips(Vector2 at, int count, float force)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.2f, 3f) * force;
                leaves.Add(new Leaf
                {
                    art = chipArt, gravity = 8f, aspect = Random.Range(0.6f, 1f),
                    at = at + Random.insideUnitCircle * 0.3f,
                    speed = new Vector2(Mathf.Cos(angle), -(Mathf.Abs(Mathf.Sin(angle)) * 0.9f + 0.5f)) * speed,
                    life = Random.Range(0.4f, 0.7f), size = Random.Range(0.07f, 0.14f), turn = Random.Range(-600f, 600f), age = -Random.Range(0f, 0.04f),
                    color = Color.Lerp(LeatherChip, new Color(1f, 0.78f, 0.3f), Random.value * 0.6f),
                });
            }
        }

        void TickBooks(float dt)
        {
            if (bookMode == 1 && pileGoneAt >= 0f && !pileSpread && clock >= pileGoneAt) SpreadPile();
            // brilho de "vai estourar" na pilha depois do último golpe
            if (bookMode == 1 && pileHits >= PileNeed && !pileSpread && Random.value < dt * 30f)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = -0.8f, aspect = 1f,
                    at = PileCentre + Random.insideUnitCircle * 0.9f, speed = new Vector2(0f, -0.4f),
                    life = Random.Range(0.3f, 0.5f), size = Random.Range(0.05f, 0.1f),
                    color = Color.Lerp(new Color(1f, 0.85f, 0.35f), Color.white, Random.value * 0.6f),
                });
        }

        void BooksPanel()
        {
            EditorGUILayout.LabelField("Livros (Layered)", EditorStyles.boldLabel);
            var mode = GUILayout.Toolbar(bookMode, BookModes);
            if (mode != bookMode) { bookMode = mode; leaves.Clear(); ResetBooks(); }
            EditorGUILayout.Space();
            if (bookMode == 0)
            {
                EditorGUILayout.HelpBox("1x1. Cada combinação ao lado ou power-up tira uma camada: espinhos e fita -> cantoneiras -> emblema dourado -> capa lisa -> some. O objetivo são os livros.\nClique num livro: golpe.", MessageType.None);
                using (var check = new EditorGUI.ChangeCheckScope())
                {
                    BookStartLayers = EditorGUILayout.IntSlider("Camadas de cada livro", BookStartLayers, 1, 4);
                    if (check.changed) ResetBooks();
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Golpe em todos")) foreach (var b in books.ToArray()) BookHit(b);
                    if (GUILayout.Button("Recomeçar")) ResetBooks();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Pilha 2x2 com contador (" + PileNeed + "): cada combinação ao lado tira 1 e cada power-up tira " + PilePowerHit + ". Quando o contador zera ela se desfaz e espalha " + PileSpawn + " livros soltos de " + PileSpawnLayers + " camadas nas casas livres em volta.\nOs livros soltos são livros simples: nunca viram pilha nem se espalham de novo. O objetivo são os livros soltos.\nClique na pilha: power-up. Clique num livro solto: golpe.", MessageType.None);
                EditorGUILayout.LabelField("Contador da pilha", (PileNeed - pileHits) + " de " + PileNeed);
                using (var check = new EditorGUI.ChangeCheckScope())
                {
                    PileSpawn = EditorGUILayout.IntSlider("Livros que espalha (= objetivo)", PileSpawn, 2, 16);
                    PileSpawnLayers = EditorGUILayout.IntSlider("Camadas dos livros soltos", PileSpawnLayers, 1, 4);
                    PileNeed = EditorGUILayout.IntSlider("Contador (golpes para desfazer)", PileNeed, 1, 40);
                    PilePowerHit = EditorGUILayout.IntSlider("Quanto um power-up tira", PilePowerHit, 1, 10);
                    PileMatchCounts = EditorGUILayout.Toggle("Combinação ao lado conta (-1)", PileMatchCounts);
                    if (check.changed) ResetBooks();
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Power-up (-" + PilePowerHit + ")")) PileHit(true);
                    if (PileMatchCounts && GUILayout.Button("Combinação ao lado (-1)")) PileHit(false);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Golpe nos soltos")) foreach (var b in books.ToArray()) BookHit(b);
                }
                if (GUILayout.Button("Recomeçar")) ResetBooks();
                PilePips = EditorGUILayout.Toggle("Mostrar contador na pilha", PilePips);
                PileFit = EditorGUILayout.Slider("Tamanho da pilha", PileFit, 0.7f, 1.3f);
                PileShimmer = EditorGUILayout.Slider("Brilho antes de espalhar (s)", PileShimmer, 0f, 1f);
                PileSpawnStep = EditorGUILayout.Slider("Entre um livro e outro (s)", PileSpawnStep, 0f, 0.2f);
                PileFlight = EditorGUILayout.Slider("Voo de cada livro (s)", PileFlight, 0.15f, 0.8f);
            }
            BookFit = EditorGUILayout.Slider("Tamanho do livro na casa", BookFit, 0.6f, 1f);
            BookPop = EditorGUILayout.Slider("Pulinho do golpe (s)", BookPop, 0.1f, 0.5f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sons", EditorStyles.boldLabel);
            VolBookHit = SfxSlider("Livro (golpe)", VolBookHit, SndLid);
            if (bookMode == 1)
            {
                VolPileHit = SfxSlider("Pilha (power-up)", VolPileHit, SndLid);
                VolPileBurst = SfxSlider("Pilha se desfazendo", VolPileBurst, SndCrumble);
            }
            if (bookArt == null || System.Array.Exists(bookArt, s => s == null))
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + BookArtFolder + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            EditorGUILayout.HelpBox("Só no preview: os livros ainda não existem no jogo (sem tipo de bloco, prefab nem fase). Os sons são provisórios (reaproveitados). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        void DrawBooks(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            DrawPieces(board, cell, (c, r) => BookAt(c, r) != null || (PileStanding && InPile(c, r)));

            if (PileStanding && bookArt != null && bookArt[4] != null)
            {
                var sprite = bookArt[4];
                var centre = board.position + PileCentre * cell;
                var t = clock - pileHitAt;
                var shake = t >= 0f && t < 0.4f ? Mathf.Sin(t * 70f) * Mathf.Exp(-t * 9f) * 0.06f * cell : 0f;
                var pop = t >= 0f && t < BookPop ? Mathf.Sin(t / BookPop * Mathf.PI) * Mathf.Exp(-t / BookPop * 1.5f) : 0f;
                var fade = pileGoneAt < 0f || clock < pileGoneAt ? 1f : 1f - Mathf.Clamp01((clock - pileGoneAt) / 0.2f);
                var box = FitBox(centre + new Vector2(shake, 0f), PileFit * cell * 2f, (float)sprite.texture.width / Mathf.Max(1, sprite.texture.height));
                float sx = 1f + 0.08f * pop, sy = 1f - 0.08f * pop;
                var rect = new Rect(box.center.x - box.width * sx * 0.5f, box.yMax - box.height * sy, box.width * sx, box.height * sy);
                if (pileHits >= PileNeed && fade > 0f) DrawGlowDot(centre, cell * 3f, new Color(1f, 0.85f, 0.45f, 0.3f + 0.2f * Mathf.Sin(clock * 18f)));
                var before = GUI.color; GUI.color = new Color(1f, 1f, 1f, fade);
                Shade(rect, sprite);
                GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill);
                GUI.color = before;
                if (PilePips && fade >= 1f)
                {
                    // contador: medalhão dourado com o número embaixo da pilha (como o da cortina)
                    var left = PileNeed - pileHits; float d = cell * 0.62f;
                    var badge = new Rect(centre.x - d * 0.5f, rect.yMax - d * 0.62f, d, d);
                    var bump = t >= 0f && t < 0.25f ? 1f + 0.25f * Mathf.Sin(t / 0.25f * Mathf.PI) : 1f;
                    var bc = badge.center; badge.width *= bump; badge.height *= bump; badge.center = bc;
                    DrawGlowDot(bc, badge.width * 1.5f, new Color(0f, 0f, 0f, 0.35f));
                    EditorGUI.DrawRect(new Rect(badge.x + badge.width * 0.06f, badge.y + badge.height * 0.06f, badge.width * 0.88f, badge.height * 0.88f), new Color(0.45f, 0.22f, 0.07f));
                    EditorGUI.DrawRect(new Rect(badge.x + badge.width * 0.12f, badge.y + badge.height * 0.12f, badge.width * 0.76f, badge.height * 0.76f), new Color(0.98f, 0.76f, 0.22f));
                    EditorGUI.DrawRect(new Rect(badge.x + badge.width * 0.18f, badge.y + badge.height * 0.18f, badge.width * 0.64f, badge.height * 0.64f), new Color(0.36f, 0.16f, 0.48f));
                    var numStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(10, (int)(badge.height * 0.42f)) };
                    numStyle.normal.textColor = Color.white;
                    GUI.Label(badge, left.ToString(), numStyle);
                }
            }

            foreach (var b in books) DrawBook(board, cell, b);

            DrawLeaves(board, cell);
            DrawGoal(BookGoal, cell);
            DrawFlyers(BookGoal, board, cell);

            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            if (e.type != EventType.MouseDown || e.button != 0 || over.x < 0 || over.y < 0 || over.x >= Cols || over.y >= Rows) return;
            if (PileStanding && InPile(over.x, over.y)) { PileHit(true); e.Use(); Repaint(); return; }
            var hit = BookAt(over.x, over.y);
            if (hit != null) { BookHit(hit); e.Use(); Repaint(); }
        }

        void DrawBook(Rect board, float cell, BookItem b)
        {
            if (bookArt == null || clock < b.bornAt) return;
            var target = new Vector2(b.cell.x + 0.5f, b.cell.y + 0.5f);
            var pos = target; var scale = 1f;
            if (b.spawned)
            {
                // voo em arco saindo da pilha
                var u = Mathf.Clamp01((clock - b.bornAt) / Mathf.Max(0.05f, PileFlight));
                if (u < 1f)
                {
                    var e = u * u * (3f - 2f * u);
                    pos = Vector2.Lerp(b.from, target, e) + new Vector2(0f, -Mathf.Sin(u * Mathf.PI) * 1.1f);
                    scale = Mathf.Lerp(0.5f, 1f, e);
                }
            }
            var k = (clock - b.hitAt) / Mathf.Max(0.05f, BookPop);
            var shown = k >= 0f && k < 0.5f ? b.layers + 1 : b.layers;      // troca de etapa no meio do pulinho
            if (shown <= 0) shown = 1;
            var sprite = bookArt[Mathf.Clamp(shown - 1, 0, 3)];
            if (sprite == null) return;
            var pop = k >= 0f && k < 1f ? Mathf.Sin(k * Mathf.PI) * Mathf.Exp(-k * 1.5f) : 0f;
            var alpha = 1f;
            if (b.layers <= 0)
            {
                var g = (clock - b.goneAt) / 0.2f;
                if (g >= 1f) return;
                alpha = 1f - g; scale *= 1f - 0.3f * g;
            }
            var centre = board.position + pos * cell;
            var box = FitBox(centre, BookFit * cell * scale, (float)sprite.texture.width / Mathf.Max(1, sprite.texture.height));
            float sx = 1f + 0.12f * pop, sy = 1f - 0.12f * pop;
            var rect = new Rect(centre.x - box.width * sx * 0.5f, box.yMax - box.height * sy, box.width * sx, box.height * sy);
            var before = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
            Shade(rect, sprite);
            GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill);
            GUI.color = before;
        }

        // ------------------------------------------------------------------ cofre de livros (Only Boosters)

        void ResetSafeBooks()
        {
            safes.Clear(); flyers.RemoveAll(f => f.kind == SafeBookGoal);
            foreach (var a in SafeAnchors) safes.Add(new SafeBox { cell = a });
            goalLeft[SafeBookGoal] = safes.Count;
        }

        SafeBox SafeAt(int c, int r) => safes.Find(s => c >= s.cell.x && c <= s.cell.x + 1 && r >= s.cell.y && r <= s.cell.y + 1 && (s.goneAt < 0f || clock - s.goneAt < 0.25f));
        static Vector2 SafeCentre(SafeBox s) => new Vector2(s.cell.x + 1f, s.cell.y + 1f);

        /// Golpe de power-up no cofre.
        void SafeHit(SafeBox s)
        {
            if (s.hits >= SafeHitsMax) return;
            s.hits++; s.hitAt = clock;
            var centre = SafeCentre(s);
            if (s.hits == 1)
            {
                // o cadeado salta girando e cai
                Sfx(SndChain, VolSafeLock, 1.2f);
                if (safeLock != null)
                    leaves.Add(new Leaf { art = safeLock.texture, gravity = 9f, aspect = (float)safeLock.texture.height / safeLock.texture.width, at = centre + new Vector2(0.15f, -0.17f), speed = new Vector2(Random.Range(-1.2f, 1.2f), -3.6f), life = 0.75f, size = 0.55f, turn = Random.Range(-500f, 500f), color = Color.white });
                SparkBurst(centre, 14);
            }
            else if (s.hits == 2)
            {
                Sfx(SndLid, VolSafeDoor, 1f);
                SparkBurst(centre, 18);
            }
            else
            {
                // um grupo de livros salta para fora da prateleira
                var group = SafeBookOrder[s.hits - 3];
                var art = safeBooks[group];
                Sfx(SndLid, VolSafeBook, 1.35f);
                if (art != null)
                    leaves.Add(new Leaf { art = art.texture, gravity = 8f, aspect = (float)art.texture.height / art.texture.width, at = centre + new Vector2(new[] { -0.35f, 0.35f, 0f }[group], 0.15f), speed = new Vector2(new[] { -1.2f, 1.2f, 0f }[group] +Random.Range(-0.5f, 0.5f), -3.2f), life = 0.7f, size = SafeBooksFit * 0.75f * art.texture.width / Mathf.Max(1f, art.texture.height), turn = Random.Range(-300f, 300f), color = Color.white });
                PaperBurst(centre, 9, 1.1f);
                if (s.hits >= SafeHitsMax)
                {
                    s.goneAt = clock + 0.15f;
                    for (var dx = 0; dx < 2; dx++) for (var dy = 0; dy < 2; dy++) Puff(s.cell.x + dx, s.cell.y + dy, new Color(0.85f, 0.6f, 1f, 0.5f));
                    Launch(SafeBookGoal, centre, 0.25f, safeClosed);
                }
            }
        }

        /// Ordem em que os grupos saem: primeiro o da frente (2, o L com o livro deitado), depois os pares de trás.
        static readonly int[] SafeBookOrder = { 2, 0, 1 };

        /// Retângulos dos três grupos dentro do cofre aberto (arranjo "A"): os pares azul/vermelho (0) e verde (1) em pé
        /// atrás, enchendo o nicho de ponta a ponta; o grupo em L (2) na frente, no meio, apoiado na beirada da prateleira.
        Rect[] SafeBookRects(Rect box)
        {
            // medidas tiradas do safe_base: paredes do nicho em 0.165 / 0.835 da largura, prateleira em 0.705 da altura
            const float innerL = 0.165f, innerR = 0.835f, floor = 0.705f;
            float W(int i, float hh) { var t = safeBooks[i] != null ? safeBooks[i].texture : null; return t != null ? hh * t.width / Mathf.Max(1f, t.height) : hh * 0.8f; }
            var left = box.x + box.width * innerL; var right = box.x + box.width * innerR;
            var bh = box.height * 0.45f * SafeBooksFit; var backBase = box.y + box.height * floor;               // em pé na prateleira
            var fh = box.height * 0.36f * SafeBooksFit; var frontBase = box.y + box.height * (floor + 0.035f);   // na beirada da frente
            var rects = new Rect[3];
            rects[0] = new Rect(left, backBase - bh, W(0, bh), bh);
            rects[1] = new Rect(right - W(1, bh), backBase - bh, W(1, bh), bh);
            rects[2] = new Rect(box.center.x - W(2, fh) * 0.5f, frontBase - fh, W(2, fh), fh);
            return rects;
        }

        void SparkBurst(Vector2 at, int count)
        {
            for (var i = 0; i < count; i++)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = 2f, aspect = 1f,
                    at = at + Random.insideUnitCircle * 0.2f, speed = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3f),
                    life = Random.Range(0.25f, 0.45f), size = Random.Range(0.06f, 0.11f),
                    color = Color.Lerp(new Color(1f, 0.8f, 0.3f), Color.white, Random.value * 0.5f),
                });
        }

        void SafeBooksPanel()
        {
            EditorGUILayout.LabelField("Cofre de livros (Only Boosters)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("2x2, SÓ power-up, " + SafeHitsMax + " golpes: o cadeado salta -> a porta abre e mostra os livros -> saem os livros em 3 golpes -> o cofre vazio some. Combinação ao lado não faz nada.\nClique num cofre: power-up.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Power-up em todos")) foreach (var s in safes.ToArray()) SafeHit(s);
                if (GUILayout.Button("Recomeçar")) ResetSafeBooks();
            }
            SafeFit = EditorGUILayout.Slider("Tamanho na casa", SafeFit, 0.7f, 1f);
            SafeBooksFit = EditorGUILayout.Slider("Tamanho dos livros", SafeBooksFit, 0.7f, 1.2f);
            SafeDoor = EditorGUILayout.Slider("Porta abrindo (s)", SafeDoor, 0.1f, 0.8f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sons", EditorStyles.boldLabel);
            VolSafeLock = SfxSlider("Cadeado saltando", VolSafeLock, SndChain);
            VolSafeDoor = SfxSlider("Porta abrindo", VolSafeDoor, SndLid);
            VolSafeBook = SfxSlider("Livros saindo", VolSafeBook, SndLid);
            if (safeClosed == null || safeBase == null || safeLock == null || safeBooks == null || System.Array.Exists(safeBooks, s => s == null))
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + SafeBookArtFolder + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            EditorGUILayout.HelpBox("Só no preview: o cofre de livros ainda não existe no jogo (sem tipo de bloco, prefab nem fase). Os sons são provisórios (reaproveitados). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        void DrawSafeBooks(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            DrawPieces(board, cell, (c, r) => SafeAt(c, r) != null);
            foreach (var s in safes) DrawSafe(board, cell, s);
            DrawLeaves(board, cell);
            DrawGoal(SafeBookGoal, cell);
            DrawFlyers(SafeBookGoal, board, cell);

            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            if (e.type != EventType.MouseDown || e.button != 0 || over.x < 0 || over.y < 0 || over.x >= Cols || over.y >= Rows) return;
            var hit = SafeAt(over.x, over.y);
            if (hit != null) { SafeHit(hit); e.Use(); Repaint(); }
        }

        void DrawSafe(Rect board, float cell, SafeBox s)
        {
            if (safeClosed == null || safeBase == null) return;
            var alpha = 1f; var scale = 1f;
            if (s.goneAt >= 0f && clock >= s.goneAt)
            {
                var g = (clock - s.goneAt) / 0.25f;
                if (g >= 1f) return;
                alpha = 1f - g; scale = 1f - 0.3f * g;
            }
            var t = clock - s.hitAt;
            var shake = t >= 0f && t < 0.35f ? Mathf.Sin(t * 70f) * Mathf.Exp(-t * 10f) * 0.08f * cell : 0f;
            var centre = board.position + SafeCentre(s) * cell + new Vector2(shake, 0f);
            var box = FitBox(centre, SafeFit * cell * 2f * scale, (float)safeClosed.texture.width / Mathf.Max(1, safeClosed.texture.height));
            var before = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
            Shade(box, safeClosed);
            var open = s.hits >= 2;
            var door = s.hits == 2 ? Mathf.Clamp01(t / Mathf.Max(0.05f, SafeDoor)) : open ? 1f : 0f;
            if (open)
            {
                GUI.DrawTexture(box, safeBase.texture, ScaleMode.StretchToFill);
                // os três grupos de livros juntos no nicho: dois pares em pé atrás e o L deitado na frente;
                // cada power-up tira um (o da frente, depois o par da esquerda, depois o da direita)
                var gone = Mathf.Max(0, s.hits - 2);
                var rects = SafeBookRects(box);
                foreach (var i in new[] { 0, 1, 2 })      // os de trás primeiro, o L da frente por cima
                {
                    if (System.Array.IndexOf(SafeBookOrder, i) < gone || safeBooks[i] == null) continue;
                    GUI.DrawTexture(rects[i], safeBooks[i].texture, ScaleMode.StretchToFill);
                }
            }
            if (door < 1f)
            {
                // porta girando na dobradiça da esquerda
                var w = box.width * (1f - door);
                GUI.DrawTexture(new Rect(box.x, box.y, w, box.height), safeClosed.texture, ScaleMode.StretchToFill);
                if (door > 0f) EditorGUI.DrawRect(new Rect(box.x, box.y + box.height * 0.08f, w, box.height * 0.84f), new Color(0f, 0f, 0f, 0.25f * door * alpha));
            }
            if (s.hits == 0 && safeLock != null)
            {
                // cadeado pequeno no alto da porta, acima das duas listras
                var lb = FitBox(new Vector2(box.x + box.width * 0.58f, box.y + box.height * 0.41f), box.width * 0.30f, (float)safeLock.texture.width / Mathf.Max(1, safeLock.texture.height));
                GUI.DrawTexture(lb, safeLock.texture, ScaleMode.StretchToFill);
            }
            GUI.color = before;
        }

        // ------------------------------------------------------------------ fotos do preview

        /// Foto dos livros: "pile" false = livros simples depois de "hits" golpes em todos; true = pilha depois de "hits"
        /// power-ups (5 = já espalhou, com os livros no lugar).
        public void DemoBooks(bool pile, int hits)
        {
            Random.InitState(20261216);
            MuteSfx = true;
            bookMode = pile ? 1 : 0; ResetBooks(); leaves.Clear();
            for (var i = 0; i < hits; i++)
            {
                if (pile) PileHit(true); else foreach (var b in books.ToArray()) BookHit(b);
                clock += 1f;
            }
            if (pile && pileHits >= PileNeed && !pileSpread) { clock = pileGoneAt; SpreadPile(); clock += 2f; }
            leaves.Clear(); flyers.Clear();
            MuteSfx = false;
        }

        /// Foto do cofre: cada cofre com um número diferente de golpes (0, 1, 2, 3, 4) para ver todas as etapas juntas.
        public void DemoSafeBooks()
        {
            MuteSfx = true;
            ResetSafeBooks(); leaves.Clear();
            int[] demo = { 0, 2, 3, 4 };      // fechado com cadeado, aberto cheio, sem um grupo, só um grupo
            for (var i = 0; i < safes.Count; i++) for (var h = 0; h < demo[i % demo.Length]; h++) SafeHit(safes[i]);
            clock += 2f; leaves.Clear(); flyers.Clear();
            MuteSfx = false;
        }
    }
}
