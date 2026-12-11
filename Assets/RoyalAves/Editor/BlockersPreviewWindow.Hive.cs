// Royal Magic/Blockers, aba Generator > Colmeia: a mesma montagem da abelha (HiveBee.Rig), o mesmo balanço
// (HiveLayer.WobblePose) e os mesmos voos do jogo, num tabuleiro de mentira. Clique = golpe; passar o mouse = toque.
using RoyalAves.Effects;
using RoyalAves.Gameplay;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int HiveGoal = 4, HiveBees = 20;
        static readonly Vector2Int[] HiveCells = { new Vector2Int(2, 3), new Vector2Int(5, 3), new Vector2Int(3, 6), new Vector2Int(4, 6) };

        sealed class Collected { public Vector2 door; public float age, trail, tilt; }
        sealed class Visitor { public int hive; public float age, way; }
        sealed class Drop { public Vector2 at, speed; public float age, life, size, gravity = 11f; public Color color; }

        Sprite hiveArt, beeBody, beeBack, beeFront; Texture2D dropArt;
        readonly float[] hiveAt = new float[4], hiveSeconds = new float[4], hiveSquash = new float[4], hiveAngle = new float[4];
        readonly List<Collected> collected = new List<Collected>();
        readonly List<Visitor> visitors = new List<Visitor>();
        readonly List<Drop> drops = new List<Drop>();
        int hiveHover = -1;

        void LoadHiveArt()
        {
            hiveArt = HiveTools.Hive; beeBody = HiveTools.BeeBody; beeBack = HiveTools.BeeBackWing; beeFront = HiveTools.BeeFrontWing;
            if (dropArt == null) dropArt = BlockerBits.DustTexture();
        }

        void ResetHive()
        {
            collected.Clear(); visitors.Clear(); drops.Clear(); hiveHover = -1; goalLeft[HiveGoal] = HiveBees;
            for (var i = 0; i < hiveAt.Length; i++) hiveAt[i] = -10f;
        }

        void TickHive(float dt)
        {
            for (var i = collected.Count - 1; i >= 0; i--)
            {
                var bee = collected[i]; bee.age += dt;
                Trail(bee, dt);
                if (bee.age < HiveLayer.LeaveSeconds + HiveLayer.FlySeconds) continue;
                collected.RemoveAt(i);
                goalLeft[HiveGoal] = Mathf.Max(0, goalLeft[HiveGoal] - 1); goalPulse[HiveGoal] = 0f;
                BlockerSounds.Play(BlockerSounds.HiveArrive, 0.7f);
            }
            for (var i = visitors.Count - 1; i >= 0; i--) { visitors[i].age += dt; if (visitors[i].age >= HiveLayer.VisitSeconds) visitors.RemoveAt(i); }
            for (var i = drops.Count - 1; i >= 0; i--)
            {
                var drop = drops[i]; drop.age += dt;
                if (drop.age >= drop.life) { drops.RemoveAt(i); continue; }
                drop.speed.y += drop.gravity * dt; drop.speed *= Mathf.Exp(-1.8f * dt); drop.at += drop.speed * dt;
            }
        }

        // Porta da colmeia em casas do tabuleiro (y para baixo).
        Vector2 HiveDoor(int index)
        {
            var cell = HiveCells[index];
            float tall = HiveLayer.Fit, wide = hiveArt != null ? tall * hiveArt.rect.width / Mathf.Max(1f, hiveArt.rect.height) : tall;
            return new Vector2(cell.x + 0.5f + (HiveLayer.Door.x - 0.5f) * wide, cell.y + 0.5f + HiveLayer.Drop - (HiveLayer.Door.y - 0.5f) * tall);
        }

        void Honey(int index, int count, float force)
        {
            for (var i = 0; i < count; i++)
                drops.Add(new Drop
                {
                    at = HiveDoor(index) + Random.insideUnitCircle * 0.12f, speed = new Vector2(Random.Range(-1.6f, 1.6f), -Random.Range(1.2f, 3.2f)) * force,
                    life = Random.Range(0.4f, 0.7f), size = Random.Range(0.09f, 0.16f),
                    color = Color.Lerp(new Color(0.98f, 0.55f, 0.06f), new Color(1f, 0.80f, 0.20f), Random.value),
                });
        }

        Vector2 HiveGoalPoint() => (new Vector2(goalBox.x + goalBox.height * 0.5f, goalBox.center.y) - lastBoard.position) / Mathf.Max(1f, lastCell);

        void HiveHit(int index)
        {
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.HiveBee);
            hiveAt[index] = clock; hiveSeconds[index] = HiveLayer.HitSeconds; hiveSquash[index] = HiveLayer.HitSquash; hiveAngle[index] = 0f;
            Honey(index, HiveLayer.HitDrops, 1f);
            collected.Add(new Collected { door = HiveDoor(index) });
        }

        void HiveTouch(int index)
        {
            if (clock - hiveAt[index] < hiveSeconds[index]) return;
            hiveAt[index] = clock; hiveSeconds[index] = HiveLayer.TouchSeconds; hiveSquash[index] = HiveLayer.TouchSquash;
            hiveAngle[index] = HiveLayer.TouchAngle * (Random.value < 0.5f ? -1f : 1f);
            Honey(index, HiveLayer.TouchDrops, 0.5f);
            if (visitors.Exists(v => v.hive == index)) return;
            BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
            BlockerSounds.Play(BlockerSounds.HiveVisit, 0.8f, 0.3f);
            visitors.Add(new Visitor { hive = index, way = Random.value < 0.5f ? -1f : 1f });
        }

        void HivePanel()
        {
            EditorGUILayout.LabelField("Colmeia (Generator)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("1 casa, não sai do tabuleiro: cada golpe solta uma abelha que voa até o objetivo.\nClique numa colmeia: golpe. Passe o mouse: balança, pinga mel e uma abelhinha dá uma volta.", MessageType.None);
            if (GUILayout.Button("Recomeçar")) ResetHive();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Colmeia", EditorStyles.boldLabel);
            HiveLayer.Fit = EditorGUILayout.Slider("Altura na casa", HiveLayer.Fit, 0.7f, 1.3f);
            HiveLayer.HitSquash = EditorGUILayout.Slider("Golpe: gelatina", HiveLayer.HitSquash, 0f, 0.35f);
            HiveLayer.TouchSquash = EditorGUILayout.Slider("Toque: gelatina", HiveLayer.TouchSquash, 0f, 0.25f);
            HiveLayer.TouchAngle = EditorGUILayout.Slider("Toque: ângulo", HiveLayer.TouchAngle, 0f, 15f);
            EditorGUILayout.LabelField("Abelha coletada", EditorStyles.boldLabel);
            HiveLayer.BeeSize = EditorGUILayout.Slider("Tamanho", HiveLayer.BeeSize, 0.4f, 1.3f);
            HiveLayer.FlySeconds = EditorGUILayout.Slider("Voo (s)", HiveLayer.FlySeconds, 0.25f, 1.5f);
            HiveLayer.FlyBack = EditorGUILayout.Slider("Recuo antes de arrancar", HiveLayer.FlyBack, 0f, 2.5f);
            HiveLayer.FlyBend = EditorGUILayout.Slider("Curva na chegada", HiveLayer.FlyBend, 0f, 3.5f);
            HiveLayer.FlyBob = EditorGUILayout.Slider("Sobe e desce", HiveLayer.FlyBob, 0f, 0.4f);
            HiveLayer.TrailEvery = EditorGUILayout.Slider("Rastro (intervalo, s)", HiveLayer.TrailEvery, 0f, 0.15f);
            EditorGUILayout.LabelField("Asas", EditorStyles.boldLabel);
            HiveBee.Rig.FlapHz = EditorGUILayout.Slider("Batidas por segundo", HiveBee.Rig.FlapHz, 4f, 20f);
            HiveBee.Rig.FlapAngle = EditorGUILayout.Slider("Giro (graus)", HiveBee.Rig.FlapAngle, 0f, 35f);
            HiveBee.Rig.FlapShorten = EditorGUILayout.Slider("Encurta", HiveBee.Rig.FlapShorten, 0f, 0.5f);
            HiveBee.Rig.WingSize = EditorGUILayout.Slider("Tamanho das asas", HiveBee.Rig.WingSize, 0.6f, 1.3f);
            EditorGUILayout.LabelField("Abelhinha do toque", EditorStyles.boldLabel);
            HiveLayer.VisitSize = EditorGUILayout.Slider("Tamanho", HiveLayer.VisitSize, 0.2f, 0.7f);
            HiveLayer.VisitSeconds = EditorGUILayout.Slider("Tempo (s)", HiveLayer.VisitSeconds, 0.7f, 3f);
            HiveLayer.VisitTurns = EditorGUILayout.Slider("Voltas", HiveLayer.VisitTurns, 1f, 4f);
            EditorGUILayout.Space();
            if (hiveArt == null || beeBody == null)
            {
                EditorGUILayout.HelpBox("Arte não importada. Rode: Royal Aves > Elementos > Colmeia > Preparar colmeia.", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            if (GUILayout.Button("Jogar fase de teste (Play)")) HiveTools.PlayTestLevel();
            EditorGUILayout.HelpBox("Os ajustes valem no jogo, mas voltam ao padrão na próxima recompilação. Me passe os valores que ficarem bons para eu gravar no código.", MessageType.Info);
        }

        void DrawHive(Rect area)
        {
            var board = Layout(area, out var cell);
            for (var c = 0; c < Cols; c++)
                for (var r = 0; r < Rows; r++)
                    EditorGUI.DrawRect(new Rect(board.x + c * cell, board.y + r * cell, cell, cell), (c + r) % 2 == 0 ? new Color(0.66f, 0.72f, 0.86f) : new Color(0.61f, 0.67f, 0.82f));

            for (var i = 0; i < HiveCells.Length; i++)
            {
                foreach (var visitor in visitors) if (visitor.hive == i) DrawVisitor(visitor, board, cell, true);
                if (hiveArt != null)
                {
                    float tall = cell * HiveLayer.Fit, wide = tall * hiveArt.rect.width / Mathf.Max(1f, hiveArt.rect.height);
                    var foot = new Vector2(board.x + (HiveCells[i].x + 0.5f) * cell, board.y + (HiveCells[i].y + 0.5f + HiveLayer.Drop) * cell + tall * 0.5f);
                    float press = 0f, lean = 0f;
                    var u = (clock - hiveAt[i]) / Mathf.Max(0.05f, hiveSeconds[i]);
                    if (u >= 0f && u < 1f) HiveLayer.WobblePose(u, out press, out lean);
                    float w = wide * (1f + press * hiveSquash[i]), h = tall * (1f - press * hiveSquash[i]);
                    var matrix = GUI.matrix;
                    GUIUtility.RotateAroundPivot(-lean * hiveAngle[i], foot);
                    var rect = new Rect(foot.x - w * 0.5f, foot.y - h, w, h);
                    Shade(rect, hiveArt);
                    GUI.DrawTexture(rect, hiveArt.texture, ScaleMode.StretchToFill);
                    GUI.matrix = matrix;
                }
                foreach (var visitor in visitors) if (visitor.hive == i) DrawVisitor(visitor, board, cell, false);
            }

            foreach (var drop in drops)
            {
                var size = drop.size * cell * (1f - 0.35f * drop.age / drop.life);
                var colour = drop.color; colour.a = 1f - Mathf.Clamp01((drop.age / drop.life - 0.6f) / 0.4f);
                var before = GUI.color; GUI.color = colour;
                GUI.DrawTexture(new Rect(board.x + drop.at.x * cell - size * 0.5f, board.y + drop.at.y * cell - size * 0.62f, size, size * 1.25f), dropArt, ScaleMode.StretchToFill);
                GUI.color = before;
            }

            DrawGoal(HiveGoal, cell);
            foreach (var bee in collected) DrawCollected(bee, board, cell);

            var e = Event.current;
            var over = -1;
            for (var i = 0; i < HiveCells.Length; i++)
                if (new Rect(board.x + HiveCells[i].x * cell, board.y + HiveCells[i].y * cell, cell, cell).Contains(e.mousePosition)) over = i;
            if (e.type == EventType.MouseDown && e.button == 0 && over >= 0) { HiveHit(over); e.Use(); Repaint(); }
            else if (e.type == EventType.MouseMove && over != hiveHover)
            {
                hiveHover = over;
                if (over >= 0) HiveTouch(over);
            }
        }

        // Onde está a abelha coletada (casas do tabuleiro, y para baixo) e para que lado olha, pelo mesmo voo do jogo.
        Vector2 CollectedAt(Collected bee, out float facing, out float u)
        {
            var end = HiveGoalPoint();
            facing = end.x < bee.door.x ? -1f : 1f;
            if (bee.age < HiveLayer.LeaveSeconds)
            {
                u = -1f;
                return bee.door + new Vector2(0f, -0.18f * bee.age / Mathf.Max(0.01f, HiveLayer.LeaveSeconds));
            }
            var start = bee.door + new Vector2(0f, -0.18f);
            u = Mathf.Clamp01((bee.age - HiveLayer.LeaveSeconds) / Mathf.Max(0.01f, HiveLayer.FlySeconds));
            var point = HiveLayer.Flight(Vector2.zero, new Vector2(end.x - start.x, start.y - end.y), facing, u);
            return start + new Vector2(point.x, -point.y);
        }

        // Rastro e inclinação (suavizada) andam no relógio da janela.
        void Trail(Collected bee, float dt)
        {
            var at = CollectedAt(bee, out _, out var u);
            if (u < 0f) return;
            var age = bee.age; bee.age = Mathf.Max(0f, age - dt);
            var going = at - CollectedAt(bee, out _, out _); bee.age = age;
            if (going.sqrMagnitude > 0.000001f)
            {
                var aim = Mathf.Clamp(Mathf.Atan2(-going.y, Mathf.Abs(going.x) + 0.02f) * Mathf.Rad2Deg, -40f, 40f) * 0.45f;
                bee.tilt = Mathf.Lerp(bee.tilt, aim, 1f - Mathf.Exp(-14f * dt));
            }
            bee.trail += dt;
            if (HiveLayer.TrailEvery <= 0f || bee.trail < HiveLayer.TrailEvery) return;
            bee.trail = 0f;
            drops.Add(new Drop
            {
                at = at + Random.insideUnitCircle * 0.1f, speed = Random.insideUnitCircle * 0.4f, gravity = 0.8f,
                life = Random.Range(0.22f, 0.38f), size = Random.Range(0.07f, 0.14f),
                color = Color.Lerp(new Color(1f, 0.80f, 0.20f), Color.white, Random.value * 0.6f),
            });
        }

        void DrawCollected(Collected bee, Rect board, float cell)
        {
            var at = CollectedAt(bee, out var facing, out var u);
            float size, alpha = 1f;
            if (u < 0f)
            {
                var out01 = bee.age / Mathf.Max(0.01f, HiveLayer.LeaveSeconds);
                size = Mathf.Lerp(0.2f, 1f, out01 * (2f - out01));
            }
            else
            {
                size = Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((u - 0.6f) / 0.4f));
                alpha = 1f - Mathf.Clamp01((u - 0.92f) / 0.08f);
            }
            DrawBee(board.position + at * cell, cell * HiveLayer.BeeSize * size, facing < 0f, bee.tilt * facing, alpha);
        }

        void DrawVisitor(Visitor visitor, Rect board, float cell, bool behindPass)
        {
            var home = HiveCells[visitor.hive];
            var door = HiveDoor(visitor.hive);
            var centre = new Vector2(home.x + 0.5f, home.y + 0.5f + HiveLayer.Drop - 0.05f);
            var u = Mathf.Clamp01(visitor.age / Mathf.Max(0.1f, HiveLayer.VisitSeconds));
            var open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.18f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.18f));
            var angle = -Mathf.PI * 0.5f + visitor.way * u * Mathf.PI * 2f * HiveLayer.VisitTurns;
            var behind = Mathf.Sin(angle) > 0.15f && open > 0.6f;
            if (behind != behindPass) return;
            var orbit = centre + new Vector2(Mathf.Cos(angle) * HiveLayer.VisitOrbit.x, -Mathf.Sin(angle) * HiveLayer.VisitOrbit.y);
            orbit.y -= Mathf.Sin(u * Mathf.PI * 9f) * 0.03f;
            var at = Vector2.Lerp(door, orbit, open);
            var left = -Mathf.Sin(angle) * visitor.way < 0f;
            var size = Mathf.Lerp(0.25f, 1f, open) * (behind ? 0.88f : 1f);
            DrawBee(board.position + at * cell, cell * HiveLayer.VisitSize * size, left, Mathf.Sin(u * Mathf.PI * 7f) * 8f, 1f);
        }

        // Abelha montada como no jogo. width = largura do corpo em pixels; tilt em graus anti-horários; flap = asas batendo.
        void DrawBee(Vector2 centre, float width, bool left, float tilt, float alpha, bool flap = true)
        {
            if (beeBody == null || width <= 0.5f) return;
            var height = width * beeBody.rect.height / Mathf.Max(1f, beeBody.rect.width);
            var scale = width / Mathf.Max(1f, beeBody.rect.width);
            var body = new Rect(centre.x - width * 0.5f, centre.y - height * 0.5f, width, height);
            var matrix = GUI.matrix; var before = GUI.color;
            // espelho (olhando para a esquerda) e inclinação em volta do meio da abelha
            if (left) GUIUtility.ScaleAroundPivot(new Vector2(-1f, 1f), centre);
            GUIUtility.RotateAroundPivot(-tilt, centre);
            var placed = GUI.matrix;
            Vector2 At(Vector2 point) => new Vector2(body.x + point.x * width, body.yMax - point.y * height);
            float angle = 0f, length = 1f, thick = 1f;
            if (flap) HiveBee.Rig.Flap(clock, 0.12f, out angle, out length, out thick);
            DrawWing(beeBack, HiveBee.Rig.BackTip, HiveBee.Rig.BackAxis, HiveBee.Rig.BackTurn + angle * 0.8f, length, thick, At(HiveBee.Rig.BackAnchor), scale, alpha, placed);
            GUI.matrix = placed;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(body, beeBody.texture, ScaleMode.StretchToFill);
            if (flap) HiveBee.Rig.Flap(clock, 0f, out angle, out length, out thick);
            DrawWing(beeFront, HiveBee.Rig.FrontTip, HiveBee.Rig.FrontAxis, HiveBee.Rig.FrontTurn + angle, length, thick, At(HiveBee.Rig.FrontAnchor), scale, alpha, placed);
            GUI.matrix = matrix; GUI.color = before;
        }

        // A asa presa pela raiz: gira em volta dela e encurta no comprimento.
        void DrawWing(Sprite wing, Vector2 tip, float axis, float turn, float length, float thick, Vector2 anchor, float scale, float alpha, Matrix4x4 placed)
        {
            if (wing == null) return;
            float w = wing.rect.width * scale * HiveBee.Rig.WingSize, h = wing.rect.height * scale * HiveBee.Rig.WingSize;
            var rect = new Rect(anchor.x - tip.x * w, anchor.y - (1f - tip.y) * h, w, h);
            // Na tela o y cresce para baixo: giro anti-horário é negativo. As funções do GUIUtility acertam o pivô dentro da
            // janela; cada chamada entra por fora da anterior (deita a asa, encurta, levanta no ângulo da pose).
            GUI.matrix = Matrix4x4.identity;
            GUIUtility.RotateAroundPivot(axis, anchor);
            GUIUtility.ScaleAroundPivot(new Vector2(length, thick), anchor);
            GUIUtility.RotateAroundPivot(-(turn + axis), anchor);
            GUI.matrix = placed * GUI.matrix;
            GUI.color = new Color(1f, 1f, 1f, alpha * HiveBee.Rig.WingAlpha);
            GUI.DrawTexture(rect, wing.texture, ScaleMode.StretchToFill);
        }
    }
}
