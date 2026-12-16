// Royal Magic/Blockers, aba Special > Esteira circular: placa mágica 2x2 que gira as 4 peças em cima dela uma posição por
// rodada, no sentido do disco do centro. Por enquanto só existe neste preview: ainda não há tipo de casa, prefab nem
// fase com ela.
//
// A placa fica por baixo das peças (como um piso). A cada rodada (aqui: botão "Rodada" ou automático a cada N s) as quatro
// peças andam uma casa em volta do centro num arco suave (com aceleração e freada), a placa gira 90° junto, o disco do centro gira
// no mesmo sentido e, no fim, as peças dão um quiquezinho. Casa vazia na placa: as outras giram do mesmo jeito.
// As runas azuis brilham (brilho pulsando devagar, mais forte durante o giro).
//
// Artes em Art/Obstacles/Special/RotatingPlate, feitas a partir das do usuário (originais em Source~):
//   plate-q-tl / -tr / -bl / -br: a placa violeta cortada em quatro (uma por casa; aqui desenhadas juntas, como um disco);
//   plate-disc: a placa inteira; plate-runes: só as runas (máscara pela cor ciano); plate-runes-glow: a máscara borrada;
//   spin-cw / spin-ccw: os discos dourados com a seta ciano horária e anti-horária (o halo amarelo/vermelho em volta tirado),
//   com -arrow (só a seta, máscara pela cor ciano) e -glow (a máscara borrada) para a seta brilhar.
//   (gear-cw / gear-ccw, as engrenagens da primeira versão, ficaram na pasta sem uso.)
// Escala sempre igual nos dois eixos.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        static readonly string[] SpecialKinds = { "Portais", "Esteira circular", "Esteira reta", "Ampulheta" };
        int specialKind;

        const string PlateArtFolder = "Assets/RoyalAves/Art/Obstacles/Special/RotatingPlate/";
        // posições na placa, no sentido horário: cima-esq, cima-dir, baixo-dir, baixo-esq (em casas, a partir do centro)
        static readonly Vector2[] PlateSlots = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };

        // ---- ajustes (valem até a próxima recompilação)
        /// Giro (s), quiquezinho no fim (s), rodada automática a cada (s), tamanho da placa (x 2 casas), engrenagem (casas),
        /// brilho das runas parado e durante o giro.
        static float PlateTurnTime = 0.65f, PlateSettle = 0.3f, PlateEvery = 1.6f, PlateFit = 1f, PlateGear = 0.55f, RuneGlowIdle = 0.45f, RuneGlowTurn = 1f;
        static bool PlateTrails = true;

        sealed class Plate
        {
            public Vector2Int cell;            // casa de cima à esquerda (ocupa 2x2)
            public bool ccw;
            public readonly int[] piece = new int[4];      // cor da peça em cada posição (PlateSlots); -1 = vazia
            public float turnAt = -100f, angle, gearAngle;  // ângulo da placa e da engrenagem antes do giro atual
            public Vector2 Centre => new Vector2(cell.x + 1f, cell.y + 1f);
            public bool Covers(int c, int r) => c >= cell.x && c < cell.x + 2 && r >= cell.y && r < cell.y + 2;
        }

        readonly List<Plate> plates = new List<Plate>();
        Sprite[] plateQuads; Sprite plateRunes, plateGlow, spinCw, spinCcw, spinCwArrow, spinCcwArrow, spinCwGlow, spinCcwGlow;
        bool plateCcw, plateEmpty, plateAuto; float plateNext;

        void LoadPlateArt()
        {
            plateQuads = new[] { "plate-q-tl", "plate-q-tr", "plate-q-bl", "plate-q-br" }.Select(n => LoadSpriteAt(PlateArtFolder + n + ".png")).ToArray();
            plateRunes = LoadSpriteAt(PlateArtFolder + "plate-runes.png");
            plateGlow = LoadSpriteAt(PlateArtFolder + "plate-runes-glow.png");
            spinCw = LoadSpriteAt(PlateArtFolder + "spin-cw.png"); spinCcw = LoadSpriteAt(PlateArtFolder + "spin-ccw.png");
            spinCwArrow = LoadSpriteAt(PlateArtFolder + "spin-cw-arrow.png"); spinCcwArrow = LoadSpriteAt(PlateArtFolder + "spin-ccw-arrow.png");
            spinCwGlow = LoadSpriteAt(PlateArtFolder + "spin-cw-glow.png"); spinCcwGlow = LoadSpriteAt(PlateArtFolder + "spin-ccw-glow.png");
        }

        void ResetPlate() => SetPlates(new Vector2Int(3, 3));

        void SetPlates(params Vector2Int[] cells)
        {
            plates.Clear();
            for (var i = 0; i < cells.Length; i++)
            {
                var plate = new Plate { cell = cells[i], ccw = cells.Length > 1 ? i == 1 : plateCcw };
                for (var s = 0; s < 4; s++)
                {
                    var at = plate.Centre + PlateSlots[s];
                    plate.piece[s] = pieceColor[Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)];
                }
                if (plateEmpty) plate.piece[0] = -1;
                plates.Add(plate);
            }
            plateNext = PlateEvery;
        }

        /// Uma rodada: as peças de cada placa andam uma posição no sentido da engrenagem.
        void PlateTurn()
        {
            foreach (var plate in plates)
            {
                if (PlateTurning(plate)) FinishTurn(plate);
                plate.turnAt = clock;
                var moved = new int[4];
                for (var s = 0; s < 4; s++) moved[(s + (plate.ccw ? 3 : 1)) % 4] = plate.piece[s];
                System.Array.Copy(moved, plate.piece, 4);
            }
        }

        bool PlateTurning(Plate plate) => clock - plate.turnAt < PlateTurnTime;

        void FinishTurn(Plate plate)
        {
            var dir = plate.ccw ? -1f : 1f;
            plate.angle += dir * 90f; plate.gearAngle += dir * 90f; plate.turnAt = -100f;
        }

        void TickPlate(float dt)
        {
            foreach (var plate in plates)
            {
                var u = (clock - plate.turnAt) / Mathf.Max(0.05f, PlateTurnTime);
                if (u >= 1f && plate.turnAt > -50f && clock - plate.turnAt >= PlateTurnTime + PlateSettle) FinishTurn(plate);
                // rastro de brilhinhos ciano atrás das peças que estão andando
                if (PlateTrails && u >= 0f && u < 1f)
                    for (var s = 0; s < 4; s++)
                    {
                        if (plate.piece[s] < 0 || Random.value > dt * 40f) continue;
                        leaves.Add(new Leaf
                        {
                            art = dustArt, gravity = -0.3f, aspect = 1f,
                            at = PieceOnPlate(plate, s) + Random.insideUnitCircle * 0.12f, speed = Random.insideUnitCircle * 0.2f,
                            life = Random.Range(0.3f, 0.5f), size = Random.Range(0.06f, 0.12f),
                            color = Color.Lerp(new Color(0.35f, 0.9f, 1f), Color.white, Random.value * 0.5f),
                        });
                    }
            }
            if (plateAuto)
            {
                plateNext -= dt;
                if (plateNext <= 0f) { SpecialTurn(); plateNext = PlateEvery; }
            }
        }

        /// Progresso do giro atual com aceleração e freada (0 parado, 1 no fim).
        float PlateEase(Plate plate)
        {
            if (plate.turnAt < -50f) return 0f;
            var u = Mathf.Clamp01((clock - plate.turnAt) / Mathf.Max(0.05f, PlateTurnTime));
            return u < 0.5f ? 4f * u * u * u : 1f - Mathf.Pow(-2f * u + 2f, 3f) * 0.5f;
        }

        /// Centro (em casas) da peça que está agora na posição "s" (já contando a rodada), andando no arco durante o giro.
        Vector2 PieceOnPlate(Plate plate, int s)
        {
            var e = PlateEase(plate);
            var dir = plate.ccw ? -1f : 1f;
            var target = PlateSlots[s];
            var angle = Mathf.Atan2(target.y, target.x) - dir * (1f - e) * Mathf.PI * 0.5f;      // vem de 90° atrás
            var radius = target.magnitude;
            return plate.Centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        void PlatePanel()
        {
            EditorGUILayout.LabelField("Esteira circular (Special)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Placa 2x2 por baixo das peças. Uma vez por rodada, as 4 peças em cima dela andam uma casa em volta do centro, no sentido da engrenagem (horário ou anti-horário); a placa gira junto. Casa vazia: as outras giram do mesmo jeito. As runas azuis brilham.", MessageType.None);
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                plateCcw = GUILayout.SelectionGrid(plateCcw ? 1 : 0, new[] { "Horário", "Anti-horário" }, 2) == 1;
                plateEmpty = EditorGUILayout.Toggle("Uma casa vazia", plateEmpty);
                if (check.changed) ResetPlate();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rodada")) SpecialTurn();
                if (GUILayout.Button("Recomeçar")) ResetPlate();
            }
            plateAuto = EditorGUILayout.Toggle("Rodada automática", plateAuto);
            PlateEvery = EditorGUILayout.Slider("A cada (s)", PlateEvery, 0.8f, 5f);
            EditorGUILayout.Space();
            PlateTurnTime = EditorGUILayout.Slider("Giro (s)", PlateTurnTime, 0.2f, 1.5f);
            PlateSettle = EditorGUILayout.Slider("Quiquezinho no fim (s)", PlateSettle, 0f, 0.6f);
            PlateFit = EditorGUILayout.Slider("Placa (x 2 casas)", PlateFit, 0.85f, 1.1f);
            PlateGear = EditorGUILayout.Slider("Disco do sentido (casas)", PlateGear, 0.3f, 0.9f);
            RuneGlowIdle = EditorGUILayout.Slider("Brilho das runas parado", RuneGlowIdle, 0f, 1f);
            RuneGlowTurn = EditorGUILayout.Slider("Brilho das runas girando", RuneGlowTurn, 0f, 1.5f);
            PlateTrails = EditorGUILayout.Toggle("Rastro de brilhinhos", PlateTrails);
            ConveyorSoundSliders(false);
            if (plateQuads == null || System.Array.Exists(plateQuads, s => s == null) || spinCw == null || spinCcw == null || plateRunes == null)
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + PlateArtFolder + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            EditorGUILayout.HelpBox("Só no preview: a esteira ainda não existe no jogo (sem tipo de casa, prefab nem fase de teste). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }

        void DrawPlates(Rect area)
        {
            var board = Layout(area, out var cell);
            if (plates.Count == 0) ResetPlate();
            DrawFloor(board, cell);
            DrawPieces(board, cell, (c, r) => plates.Exists(p => p.Covers(c, r)));
            foreach (var plate in plates) DrawPlate(board, cell, plate);
            DrawLeaves(board, cell);

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && board.Contains(e.mousePosition)) { SpecialTurn(); e.Use(); Repaint(); }
        }

        void DrawPlate(Rect board, float cell, Plate plate)
        {
            var centre = board.position + plate.Centre * cell;
            var e = PlateEase(plate);
            var dir = plate.ccw ? -1f : 1f;
            var turning = plate.turnAt > -50f && e < 1f;
            var matrix = GUI.matrix; var before = GUI.color;

            // placa: as quatro partes juntas, girando com as peças
            var size = 2f * PlateFit * cell; var half = size * 0.5f;
            GUIUtility.RotateAroundPivot(plate.angle + dir * 90f * e, centre);
            if (plateQuads != null)
            {
                GUI.color = Color.white;
                for (var q = 0; q < 4; q++)
                {
                    if (plateQuads[q] == null) continue;
                    var rect = new Rect(centre.x - half + (q % 2) * half, centre.y - half + (q / 2) * half, half, half);
                    GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width + 0.5f, rect.height + 0.5f), plateQuads[q].texture, ScaleMode.StretchToFill);
                }
            }
            // runas emissivas: brilho borrado (pulsando devagar, mais forte no giro) e as runas claras por cima
            var glow = Mathf.Lerp(RuneGlowIdle * (0.75f + 0.25f * Mathf.Sin(clock * 2.2f)), RuneGlowTurn, turning ? Mathf.Sin(e * Mathf.PI) : 0f);
            var disc = new Rect(centre.x - half, centre.y - half, size, size);
            if (plateGlow != null && glow > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(glow));
                GUI.DrawTexture(disc, plateGlow.texture, ScaleMode.StretchToFill);
                if (glow > 1f) { GUI.color = new Color(1f, 1f, 1f, glow - 1f); GUI.DrawTexture(disc, plateGlow.texture, ScaleMode.StretchToFill); }
            }
            if (plateRunes != null)
            {
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.35f + glow * 0.6f));
                GUI.DrawTexture(disc, plateRunes.texture, ScaleMode.StretchToFill);
            }
            GUI.matrix = matrix;

            // peças em cima da placa, andando no arco; no fim, um quiquezinho
            var settle = plate.turnAt > -50f ? (clock - plate.turnAt - PlateTurnTime) / Mathf.Max(0.01f, PlateSettle) : 1f;
            var bounce = settle >= 0f && settle < 1f ? Mathf.Sin(settle * Mathf.PI * 2f) * (1f - settle) : 0f;
            for (var s = 0; s < 4; s++)
            {
                if (plate.piece[s] < 0) continue;
                var at = board.position + PieceOnPlate(plate, s) * cell;
                float sx = 1f + 0.1f * bounce, sy = 1f - 0.1f * bounce;
                var inner = new Rect(at.x - cell * 0.36f * sx, at.y - cell * 0.36f * sy, cell * 0.72f * sx, cell * 0.72f * sy);
                GUI.color = PieceColors[plate.piece[s]];
                if (dustArt != null) { GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill); GUI.DrawTexture(inner, dustArt, ScaleMode.StretchToFill); }
            }

            // disco dourado do sentido (seta ciano), no centro e por cima das peças, girando junto com a placa;
            // a seta brilha como as runas (brilho borrado pulsando, mais forte no giro, e a seta clara por cima)
            var spin = plate.ccw ? spinCcw : spinCw;
            if (spin != null)
            {
                var g = PlateGear * cell;
                GUIUtility.RotateAroundPivot(plate.gearAngle + dir * 90f * e, centre);
                var rect = new Rect(centre.x - g * 0.5f, centre.y - g * 0.5f, g, g);
                GUI.color = Color.white;
                Shade(rect, spin);
                GUI.DrawTexture(rect, spin.texture, ScaleMode.StretchToFill);
                var spinGlow = plate.ccw ? spinCcwGlow : spinCwGlow; var spinArrow = plate.ccw ? spinCcwArrow : spinCwArrow;
                var halo = new Rect(rect.x - g * 0.08f, rect.y - g * 0.08f, g * 1.16f, g * 1.16f);
                if (spinGlow != null)
                    for (var pass = 0f; pass < glow; pass += 1f)
                    {
                        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(glow - pass));
                        GUI.DrawTexture(halo, spinGlow.texture, ScaleMode.StretchToFill);
                    }
                if (spinArrow != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.3f + glow * 0.6f));
                    GUI.DrawTexture(rect, spinArrow.texture, ScaleMode.StretchToFill);
                }
                GUI.matrix = matrix;
            }
            GUI.color = before;
        }

        // ------------------------------------------------------------------ fotos do preview

        /// Foto: "mode" 0 = placa parada; 1 = no meio do giro, "t" segundos depois da rodada; 2 = duas placas lado a lado,
        /// horária (esquerda) e anti-horária (direita).
        public void DemoPlate(int mode, float t)
        {
            Random.InitState(20261215);
            leaves.Clear(); plateAuto = false;
            if (mode == 2) { SetPlates(new Vector2Int(1, 3), new Vector2Int(5, 3)); return; }
            ResetPlate();
            if (mode == 1)
            {
                PlateTurn();
                const float step = 1f / 60f;
                for (var s = 0f; s < t; s += step)
                {
                    clock += step; TickPlate(step);
                    for (var i = leaves.Count - 1; i >= 0; i--)
                    {
                        var leaf = leaves[i]; leaf.age += step;
                        if (leaf.age < 0f) continue;
                        if (leaf.age >= leaf.life) { leaves.RemoveAt(i); continue; }
                        leaf.speed.y += leaf.gravity * step; leaf.speed *= Mathf.Exp(-1.8f * step); leaf.at += leaf.speed * step;
                    }
                }
            }
        }
    }
}
