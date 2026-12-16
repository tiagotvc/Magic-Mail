// Royal Magic/Blockers, aba Layered > Unicórnio: escultura de arenito 1x1, três golpes. Por enquanto só existe neste
// preview: ainda não há tipo de bloco, prefab nem fase com ela.
//
// Cada golpe (match ao lado ou power-up; aqui: clique) entalha a pedra: clarão do cinzel, lascas de pedra e poeira de
// areia, um pulinho (achata e volta) e, no meio do pulinho, a arte troca para o estágio seguinte:
//   golpe 1: bloco bruto -> unicórnio esboçado; golpe 2: esboçado -> unicórnio pronto;
//   golpe 3: a escultura pronta brilha (magia) e se desfaz numa explosão de areia que espalha UnicornSands (10) areias
//   em casas livres aleatórias, em arcos, uma depois da outra. A casa dela fica livre.
// O objetivo são as areias (a mesma Areia da camada de baixo: por baixo das peças, sai com um golpe normal). Se houver
// menos casas livres que areias, as que sobram contam direto no objetivo.
//
// Artes em Art/Obstacles/Layered/UnicornSculpture (unicorn-1-bloco, unicorn-2-esboco, unicorn-3-pronto), copiadas do
// "Escultura do unicornio" do usuário (fundo já transparente). Escala sempre igual nos dois eixos.
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int UnicornGoal = 13;
        const string UnicornArtFolder = "Assets/RoyalAves/Art/Obstacles/Layered/UnicornSculpture/";
        static readonly string[] UnicornStages = { "unicorn-1-bloco", "unicorn-2-esboco", "unicorn-3-pronto" };
        static readonly Vector2Int UnicornCell = new Vector2Int(3, 3);

        // ---- ajustes (valem até a próxima recompilação)
        /// Areias espalhadas (= objetivo), tamanho na casa, pulinho do golpe (s), brilho antes de virar areia (s), espera
        /// entre uma areia e outra (s).
        static int UnicornSands = 10;
        static float UnicornFit = 0.95f, UnicornPop = 0.28f, UnicornShimmer = 0.5f, UnicornSandStep = 0.05f;
        /// Lascas de pedra e nuvens de poeira por golpe, grãos de areia na explosão final.
        static int UnicornChips = 10, UnicornDust = 5, UnicornBurstGrains = 40;

        static readonly Color StoneLight = new Color(0.93f, 0.74f, 0.52f), StoneDark = new Color(0.70f, 0.47f, 0.30f), SandDust = new Color(0.98f, 0.86f, 0.62f);

        Sprite[] unicornArt;
        readonly SandField unicornSand = new SandField();
        int uHits; float uHitAt = -10f, uBurstAt = -1f, uFlashAt = -10f; Vector2 uFlashAt2;
        bool unicornShowStages;      // foto: os três estágios lado a lado

        void LoadUnicornArt()
        {
            unicornArt = new Sprite[UnicornStages.Length];
            for (var i = 0; i < unicornArt.Length; i++) unicornArt[i] = LoadSpriteAt(UnicornArtFolder + UnicornStages[i] + ".png");
            if (sandArt == null) LoadSandArt();
        }

        void ResetUnicorn()
        {
            uHits = 0; uHitAt = -10f; uBurstAt = -1f; uFlashAt = -10f; unicornShowStages = false;
            shots.Clear();
            for (var c = 0; c < Cols; c++) for (var r = 0; r < Rows; r++) { unicornSand.has[c, r] = false; unicornSand.gone[c, r] = -1f; }
            goalLeft[UnicornGoal] = UnicornSands; flyers.RemoveAll(f => f.kind == UnicornGoal);
        }

        /// A escultura ainda ocupa a casa? (até a explosão final terminar de se desfazer)
        bool UnicornStanding => uBurstAt < 0f || clock - uBurstAt < 0.25f;
        bool UnicornGone => uBurstAt >= 0f && clock - uBurstAt >= 0.25f;
        Vector2 UnicornCentre => new Vector2(UnicornCell.x + 0.5f, UnicornCell.y + 0.5f);

        void UnicornHit()
        {
            if (uHits >= UnicornStages.Length) return;
            uHits++; uHitAt = clock;
            Sfx(SndChisel, VolChisel);
            uFlashAt = clock; uFlashAt2 = UnicornCentre + new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(-0.3f, 0.1f));
            Carve(UnicornChips, UnicornDust, 1f);
        }

        /// Lascas de pedra (giram e caem) e nuvens de poeira de areia (crescem e somem) saindo da escultura.
        void Carve(int chips, int dust, float force)
        {
            var centre = UnicornCentre;
            for (var i = 0; i < chips; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f); var speed = Random.Range(1.4f, 3.4f) * force;
                leaves.Add(new Leaf
                {
                    art = chipArt, gravity = 9f, aspect = Random.Range(0.6f, 1f),
                    at = centre + Random.insideUnitCircle * 0.3f,
                    speed = new Vector2(Mathf.Cos(angle), -(Mathf.Abs(Mathf.Sin(angle)) * 0.9f + 0.5f)) * speed,
                    life = Random.Range(0.4f, 0.7f), size = Random.Range(0.08f, 0.16f), turn = Random.Range(-600f, 600f), age = -Random.Range(0f, 0.04f),
                    color = Color.Lerp(StoneDark, StoneLight, Random.value),
                });
            }
            for (var i = 0; i < dust; i++)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = -0.4f, aspect = 1f, grow = 0.8f,
                    at = centre + Random.insideUnitCircle * 0.35f,
                    speed = Random.insideUnitCircle * 0.8f * force + new Vector2(0f, -0.3f),
                    life = Random.Range(0.45f, 0.8f), size = Random.Range(0.25f, 0.4f), age = -Random.Range(0f, 0.06f),
                    color = new Color(SandDust.r, SandDust.g, SandDust.b, 0.55f),
                });
        }

        void TickUnicorn(float dt)
        {
            // golpe 3: depois do brilho, a escultura vira areia e espalha as areias
            if (uHits >= UnicornStages.Length && uBurstAt < 0f && clock - uHitAt >= UnicornShimmer)
            {
                uBurstAt = clock;
                Sfx(SndCrumble, VolUnicornBurst);
                var centre = UnicornCentre;
                SandBurst(centre, UnicornBurstGrains, 1.5f);
                Carve(UnicornChips, UnicornDust * 2, 1.3f);
                Puff(UnicornCell.x, UnicornCell.y, new Color(SandLight.r, SandLight.g, SandLight.b, 0.6f));
                ShootSand(unicornSand, (c, r) => false, centre, UnicornSands, 0.08f, UnicornGoal, UnicornSandStep);
            }
            // brilho mágico do unicórnio pronto: brilhinhos dourados subindo
            if (uHits >= UnicornStages.Length && uBurstAt < 0f && Random.value < dt * 30f)
                leaves.Add(new Leaf
                {
                    art = dustArt, gravity = -0.8f, aspect = 1f,
                    at = UnicornCentre + Random.insideUnitCircle * 0.45f, speed = new Vector2(0f, -0.4f),
                    life = Random.Range(0.35f, 0.6f), size = Random.Range(0.05f, 0.1f),
                    color = Color.Lerp(new Color(1f, 0.85f, 0.35f), Color.white, Random.value * 0.6f),
                });
            TickShots(unicornSand, dt);
        }

        void UnicornPanel()
        {
            EditorGUILayout.LabelField("Escultura de unicórnio (Layered)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("1x1, 3 golpes (match ao lado ou power-up): bloco bruto -> unicórnio esboçado -> unicórnio pronto. No 3º golpe ele brilha e vira areia: espalha " + UnicornSands + " areias em casas livres aleatórias, e a casa dele fica livre. O objetivo são as areias (por baixo das peças, saem com um golpe normal). Se houver menos casas livres que areias, as que sobram contam direto no objetivo.\nClique na escultura: golpe. Clique numa areia: golpe normal.", MessageType.None);
            EditorGUILayout.LabelField("Golpes", uHits + " de " + UnicornStages.Length);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Golpe")) UnicornHit();
                if (GUILayout.Button("Recomeçar")) ResetUnicorn();
            }
            EditorGUILayout.Space();
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                UnicornSands = EditorGUILayout.IntSlider("Areias (= objetivo)", UnicornSands, 1, 40);
                if (check.changed) ResetUnicorn();
            }
            UnicornFit = EditorGUILayout.Slider("Tamanho na casa", UnicornFit, 0.6f, 1f);
            UnicornPop = EditorGUILayout.Slider("Pulinho do golpe (s)", UnicornPop, 0.1f, 0.6f);
            UnicornShimmer = EditorGUILayout.Slider("Brilho antes da areia (s)", UnicornShimmer, 0f, 1.5f);
            UnicornSandStep = EditorGUILayout.Slider("Entre uma areia e outra (s)", UnicornSandStep, 0f, 0.2f);
            UnicornChips = EditorGUILayout.IntSlider("Lascas por golpe", UnicornChips, 0, 30);
            UnicornDust = EditorGUILayout.IntSlider("Nuvens de poeira por golpe", UnicornDust, 0, 15);
            UnicornBurstGrains = EditorGUILayout.IntSlider("Grãos na explosão", UnicornBurstGrains, 0, 100);
            EditorGUILayout.Space();
            SandSliders();
            EditorGUILayout.Space();
            UnicornSoundSliders();
            if (unicornArt == null || System.Array.Exists(unicornArt, s => s == null))
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + UnicornArtFolder + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            EditorGUILayout.HelpBox("Só no preview: a escultura ainda não existe no jogo (sem tipo de bloco, prefab nem fase de teste). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        void DrawUnicorn(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            DrawSand(unicornSand, board, cell);
            DrawPieces(board, cell, (c, r) => (c == UnicornCell.x && r == UnicornCell.y && !UnicornGone) || (unicornShowStages && r == UnicornCell.y && c >= UnicornCell.x - 1 && c <= UnicornCell.x + 1));

            if (unicornShowStages)
                for (var i = 0; i < UnicornStages.Length; i++) DrawUnicornStage(board, cell, new Vector2(UnicornCell.x - 1 + i + 0.5f, UnicornCell.y + 0.5f), i, 0f, 1f);
            else if (UnicornStanding && unicornArt != null)
            {
                var u = (clock - uHitAt) / Mathf.Max(0.05f, UnicornPop);
                var stage = Mathf.Clamp(u < 0.5f ? uHits - 1 : uHits, 0, UnicornStages.Length - 1);
                if (uHits == 0) stage = 0;
                var pop = u >= 0f && u < 1f ? Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 1.5f) : 0f;      // achata e volta
                var fade = uBurstAt < 0f ? 1f : 1f - Mathf.Clamp01((clock - uBurstAt) / 0.25f);
                DrawUnicornStage(board, cell, UnicornCentre, stage, pop, fade);
            }

            // clarão do cinzel no ponto do golpe
            var flash = (clock - uFlashAt) / 0.18f;
            if (flash >= 0f && flash < 1f)
            {
                var at = board.position + uFlashAt2 * cell;
                DrawGlowDot(at, cell * (0.5f + 0.5f * flash), new Color(1f, 0.95f, 0.8f, 0.9f * (1f - flash)));
                DrawGlowDot(at, cell * 0.16f, new Color(1f, 1f, 1f, 1f - flash));
            }

            DrawShots(board, cell);
            DrawLeaves(board, cell);
            DrawGoal(UnicornGoal, cell);
            DrawFlyers(UnicornGoal, board, cell);

            var e = Event.current;
            var over = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - board.x) / cell), Mathf.FloorToInt((e.mousePosition.y - board.y) / cell));
            if (e.type != EventType.MouseDown || e.button != 0 || over.x < 0 || over.y < 0 || over.x >= Cols || over.y >= Rows) return;
            if (over == UnicornCell && uBurstAt < 0f) { UnicornHit(); e.Use(); Repaint(); }
            else if (unicornSand.has[over.x, over.y]) { SandHit(unicornSand, over.x, over.y, UnicornGoal); e.Use(); Repaint(); }
        }

        void DrawUnicornStage(Rect board, float cell, Vector2 centreTiles, int stage, float pop, float alpha)
        {
            var sprite = unicornArt != null ? unicornArt[stage] : null;
            if (sprite == null || alpha <= 0f) return;
            var centre = board.position + centreTiles * cell;
            var box = FitBox(centre, UnicornFit * cell, (float)sprite.texture.width / Mathf.Max(1, sprite.texture.height));
            // pulinho: achata (mais largo e mais baixo) com a base parada
            float sx = 1f + 0.12f * pop, sy = 1f - 0.12f * pop;
            var rect = new Rect(centre.x - box.width * sx * 0.5f, box.yMax - box.height * sy, box.width * sx, box.height * sy);
            var shimmer = stage == UnicornStages.Length - 1 && uHits >= UnicornStages.Length && uBurstAt < 0f && !unicornShowStages;
            if (shimmer) DrawGlowDot(centre, cell * 1.5f, new Color(1f, 0.85f, 0.45f, 0.35f + 0.2f * Mathf.Sin(clock * 18f)));
            var before = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
            Shade(rect, sprite);
            GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill);
            GUI.color = before;
            if (shimmer)
            {
                // faixa de brilho atravessando a escultura
                var k = Mathf.Repeat((clock - uHitAt) / Mathf.Max(0.1f, UnicornShimmer * 0.8f), 1f);
                DrawGlowDot(new Vector2(rect.x + rect.width * k, rect.y + rect.height * (1f - k)), cell * 0.5f, new Color(1f, 1f, 0.9f, 0.7f));
            }
        }

        // ------------------------------------------------------------------ fotos do preview

        /// Foto: "mode" 0 = os três estágios lado a lado; 1 = golpe "hit" parado em "t" segundos; 2 = depois do 3º golpe,
        /// "t" segundos depois da explosão.
        public void DemoUnicorn(int mode, int hit, float t)
        {
            Random.InitState(20261215);
            ResetUnicorn(); leaves.Clear();
            if (mode == 0) { unicornShowStages = true; return; }
            const float step = 1f / 60f;
            for (var i = 0; i < hit; i++)
            {
                if (i == hit - 1 && mode == 1) { UnicornHit(); StepUnicorn(t, step); return; }
                UnicornHit(); StepUnicorn(i < 2 ? 0.6f : UnicornShimmer + t, step);
            }
        }

        void StepUnicorn(float seconds, float step)
        {
            for (var s = 0f; s < seconds; s += step)
            {
                clock += step; TickUnicorn(step);
                foreach (var flyer in flyers) flyer.age = Mathf.Min(flyer.age + step, flyer.life * 0.99f);
                for (var i = leaves.Count - 1; i >= 0; i--)
                {
                    var leaf = leaves[i]; leaf.age += step;
                    if (leaf.age < 0f) continue;
                    if (leaf.age >= leaf.life) { leaves.RemoveAt(i); continue; }
                    leaf.speed.y += leaf.gravity * step;
                    if (leaf.flutter > 0f) leaf.at.x += Mathf.Sin(leaf.age * 9f + leaf.turn) * leaf.flutter * step;
                    leaf.speed *= Mathf.Exp(-1.8f * step);
                    leaf.at += leaf.speed * step;
                }
            }
        }
    }
}
