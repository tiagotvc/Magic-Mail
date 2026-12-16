// Urna dos espíritos (Generator, 1x1). Por enquanto só existe neste preview: ainda não há tipo de bloco, prefab nem fase.
//
// Como a colmeia: não sai do tabuleiro e cada golpe (match ao lado ou power-up) solta um espírito, que voa até o
// objetivo. O espírito sai da boca verde da urna num sopro de fumaça fantasma turquesa e toca o som de espírito
// (Resources/Audio/Blockers/spirit_out, sintetizado no projeto). Parada, a boca solta uma fumacinha baixa.
//
// A fumaça é feita de baforadas macias (textura de nuvem gerada aqui: ruído fractal com borda suave, miolo um pouco mais
// claro): cada baforada são duas nuvens sobrepostas girando devagar, que nascem pequenas na boca, crescem ao subir, vão
// um pouco de lado e somem. Sobe pouco: parada, uns 0,7 de casa; no sopro do espírito, até 1,2 casa. Transparente, com
// um brilho suave na boca.
using System.Collections.Generic;
using RoyalAves.Effects;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        const int SpiritGoal = 12;
        static readonly string[] GeneratorKinds = { "Colmeia", "Urna" };
        const string UrnArtFolder = "Assets/RoyalAves/Art/Obstacles/Generator/Urn/";
        public const string SpiritSound = "spirit_out";
        /// Casa da urna (1x1).
        static readonly Vector2Int UrnCell = new Vector2Int(3, 3);
        const int CloudKinds = 3;

        // ---- ajustes (frações da casa; valem até a próxima recompilação)
        static int UrnSpirits = 12;
        /// Altura da urna na casa (passa um pouco, como os outros bloqueadores) e boca (fração da arte, do canto de cima à esquerda).
        static float UrnFit = 1.06f; static Vector2 UrnMouth = new Vector2(0.5f, 0.13f);
        /// Golpe: tempo e gelatina; toque: tempo, gelatina e ângulo.
        static float UrnHitSeconds = 0.45f, UrnHitSquash = 0.14f, UrnTouchSeconds = 0.35f, UrnTouchSquash = 0.06f, UrnTouchAngle = 4f;
        /// Espírito: tamanho (casas) ao sair, subida para fora da boca (s, casas), voo até o objetivo (s), ondulação do voo (casas).
        static float SpiritSize = 0.6f, SpiritRise = 0.38f, SpiritLift = 0.55f, SpiritFly = 0.75f, SpiritWave = 0.35f;
        /// Fumaça: altura da fumaça parada e do sopro (casas acima da boca), baforadas por segundo parada, baforadas no
        /// sopro, transparência (força), névoa da boca e o rastro do espírito (baforadas por segundo; 0 = sem rastro).
        static float IdleHeight = 0.7f, BurstHeight = 1.2f, UrnIdleSmoke = 3.5f, SmokeStrength = 0.9f, UrnGlow = 0.4f, SpiritTrail = 10f;
        static int SpiritPuff = 8;
        static float SpiritVolume = 0.9f;
        static readonly Color SpiritTeal = new Color(0.16f, 0.62f, 0.60f), SpiritPale = new Color(0.86f, 1f, 0.97f), UrnGreen = new Color(0.30f, 0.95f, 0.50f);

        sealed class Spirit { public Vector2 mouth; public float age, side, trail; public bool peek; }
        // Baforada: sobe freando (para na altura certa), cresce, vai de lado e some.
        sealed class SmokePuff { public Vector2 at, speed; public float age, life, size, brake, spin, phase, strength = 1f; public int a, b; public bool back; }

        Sprite urnArt, spiritArt; Texture2D hazeArt; Texture2D[] cloudArt;
        readonly List<Spirit> spirits = new List<Spirit>();
        readonly List<SmokePuff> puffs = new List<SmokePuff>();
        int generatorKind; bool urnHover, urnQuiet;
        float urnAt = -10f, urnSeconds = 0.4f, urnSquash, urnAngle, urnSmokeDue = 0.2f, urnFlash = -10f;

        void LoadUrnArt()
        {
            urnArt = LoadSpriteAt(UrnArtFolder + "urn.png");
            spiritArt = LoadSpriteAt(UrnArtFolder + "spirit.png");
            if (hazeArt == null) hazeArt = HazeTexture();
            if (cloudArt == null || cloudArt.Length != CloudKinds || cloudArt[0] == null)
            {
                cloudArt = new Texture2D[CloudKinds];
                for (var i = 0; i < CloudKinds; i++) cloudArt[i] = CloudTexture(i);
            }
        }

        void ResetUrn()
        {
            spirits.Clear(); puffs.Clear(); urnAt = urnFlash = -10f; urnHover = false;
            goalLeft[SpiritGoal] = UrnSpirits; flyers.RemoveAll(f => f.kind == SpiritGoal);
        }

        /// Foto do preview: sempre o mesmo sorteio, 2,5 s de fumaça parada e, se "after" >= 0, um golpe e mais "after"
        /// segundos. Sem som.
        public void DemoUrn(float after)
        {
            generatorKind = 1;
            LoadUrnArt();
            Random.InitState(20261215);
            ResetUrn();
            const float step = 1f / 60f;
            for (var t = 0f; t < 2.5f; t += step) { clock += step; TickUrn(step); }
            if (after >= 0f)
            {
                urnQuiet = true; UrnHit(); urnQuiet = false;
                for (var t = 0f; t < after; t += step) { clock += step; TickUrn(step); }
            }
            Repaint();
        }

        // ------------------------------------------------------------------ texturas procedurais

        static float Hash(int x, int y)
        {
            unchecked
            {
                var h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static float Noise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            var a = Mathf.Lerp(Hash(xi, yi), Hash(xi + 1, yi), fx);
            var b = Mathf.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), fx);
            return Mathf.Lerp(a, b, fy);
        }

        static float Fbm(float x, float y)
        {
            float sum = 0f, amp = 0.5f;
            for (var i = 0; i < 4; i++) { sum += Noise(x, y) * amp; x *= 2.03f; y *= 2.03f; amp *= 0.5f; }
            return sum / 0.9375f;
        }

        static Texture2D NewArt(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        // Nuvem macia: bolha de ruído fractal com contorno irregular e borda bem suave, falhas por dentro, miolo um pouco
        // mais claro.
        static Texture2D CloudTexture(int seed)
        {
            const int n = 128;
            var texture = NewArt(n, n);
            var pixels = new Color[n * n];
            var s = seed * 7.31f + 1.7f;
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var r = Mathf.Sqrt(u * u + v * v); var angle = Mathf.Atan2(v, u);
                    // contorno em lóbulos (como uma nuvem), mexido pelo ruído
                    var edge = 0.62f + 0.3f * Fbm(Mathf.Cos(angle) * 1.3f + s, Mathf.Sin(angle) * 1.3f + s);
                    var body = 1f - Mathf.SmoothStep(0f, 1f, (r - edge * 0.45f) / Mathf.Max(0.05f, edge * 0.55f));
                    var breakup = 0.45f + 0.7f * Fbm(u * 2.6f + s * 3f, v * 2.6f - s);
                    var density = Mathf.Clamp01(body * breakup);
                    var colour = Color.Lerp(SpiritTeal, SpiritPale, Mathf.Clamp01(density * (1f - r) * 1.6f));
                    colour.a = density * density * (3f - 2f * density);
                    pixels[y * n + x] = colour;
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        // Brilho da boca: halo suave com lóbulos de ruído, verde por fora e claro no meio.
        static Texture2D HazeTexture()
        {
            const int n = 128;
            var texture = NewArt(n, n);
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var r = Mathf.Sqrt(u * u + v * v); var angle = Mathf.Atan2(v, u);
                    var lobes = 0.75f + 0.4f * Fbm(Mathf.Cos(angle) * 1.6f + 3f + r * 1.5f, Mathf.Sin(angle) * 1.6f + 3f);
                    var glow = Mathf.Exp(-Mathf.Pow(r / (0.55f * lobes), 2f) * 2.2f) * (1f - Mathf.SmoothStep(0f, 1f, (r - 0.8f) / 0.2f));
                    var colour = Color.Lerp(UrnGreen, SpiritPale, Mathf.Exp(-r * r * 10f));
                    colour.a = Mathf.Clamp01(glow);
                    pixels[y * n + x] = colour;
                }
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        // ------------------------------------------------------------------ medidas

        Rect UrnBlock(Rect board, float cell) => new Rect(board.x + UrnCell.x * cell, board.y + UrnCell.y * cell, cell, cell);

        Vector2 UrnSize()
        {
            float tall = UrnFit, wide = urnArt != null ? tall * urnArt.rect.width / Mathf.Max(1f, urnArt.rect.height) : tall;
            return new Vector2(wide, tall);
        }

        /// Boca da urna em casas do tabuleiro (y para baixo). A urna fica apoiada no fundo da casa.
        Vector2 UrnMouthCell()
        {
            var size = UrnSize();
            return new Vector2(UrnCell.x + 0.5f + (UrnMouth.x - 0.5f) * size.x, UrnCell.y + 1f - size.y + UrnMouth.y * size.y);
        }

        Vector2 SpiritGoalPoint() => (new Vector2(goalBox.x + goalBox.height * 0.5f, goalBox.center.y) - lastBoard.position) / Mathf.Max(1f, lastCell);

        // Onde está o espírito (casas, y para baixo), escala e transparência.
        Vector2 SpiritAt(Spirit spirit, out float scale, out float alpha, out float tilt)
        {
            var rise = Mathf.Max(0.05f, SpiritRise);
            var top = spirit.mouth + new Vector2(0f, -SpiritLift);
            tilt = 0f;
            if (spirit.age < rise)
            {
                // sai da boca crescendo, com um pulinho no fim
                var u = spirit.age / rise; const float back = 1.6f; var g = u - 1f;
                scale = Mathf.Max(0f, 1f + g * g * ((back + 1f) * g + back));
                alpha = Mathf.Clamp01(u * 3f);
                return Vector2.Lerp(spirit.mouth + new Vector2(0f, 0.1f), top, 1f - (1f - u) * (1f - u));
            }
            if (spirit.peek)
            {
                // só espia: fica um instante, volta e some na boca
                var k = Mathf.Clamp01((spirit.age - rise) / 0.5f);
                scale = 1f - 0.4f * k; alpha = 1f - k;
                return Vector2.Lerp(top, spirit.mouth, k * k);
            }
            var t = Mathf.Clamp01((spirit.age - rise) / Mathf.Max(0.1f, SpiritFly));
            var e = t * t * (3f - 2f * t);
            var goal = SpiritGoalPoint();
            var bend = top + new Vector2(spirit.side * 1.6f, -1.2f);
            var p = Vector2.Lerp(Vector2.Lerp(top, bend, e), Vector2.Lerp(bend, goal, e), e);
            // ondula de lado como um fantasma, menos perto do objetivo
            p.x += Mathf.Sin(t * Mathf.PI * 3f) * SpiritWave * (1f - t);
            scale = Mathf.Lerp(1f, 1.4f, e); alpha = 1f;
            tilt = Mathf.Cos(t * Mathf.PI * 3f) * 12f * (1f - t);
            return p;
        }

        // ------------------------------------------------------------------ golpes

        void UrnHit()
        {
            if (!urnQuiet)
            {
                BlockerSounds.PreviewSound = EditorSoundPlayer.Play;
                BlockerSounds.Play(SpiritSound, SpiritVolume);
            }
            urnAt = clock; urnSeconds = UrnHitSeconds; urnSquash = UrnHitSquash; urnAngle = 0f; urnFlash = clock;
            var mouth = UrnMouthCell();
            spirits.Add(new Spirit { mouth = mouth, side = Random.value < 0.5f ? -1f : 1f });
            SmokeBurst(mouth, SpiritPuff);
        }

        void UrnTouch()
        {
            if (clock - urnAt < urnSeconds) return;
            urnAt = clock; urnSeconds = UrnTouchSeconds; urnSquash = UrnTouchSquash; urnAngle = UrnTouchAngle * (Random.value < 0.5f ? -1f : 1f);
            IdlePuff(UrnMouthCell(), 1.2f);
            if (!spirits.Exists(s => s.peek)) spirits.Add(new Spirit { mouth = UrnMouthCell(), peek = true });
        }

        // "height" = quanto a baforada sobe no total (casas): sobe freando, a velocidade inicial sai da altura.
        SmokePuff NewPuff(Vector2 at, Vector2 direction, float height, float size, float life)
        {
            var a = Random.Range(0, CloudKinds);
            var brake = 3f;
            return new SmokePuff
            {
                at = at, speed = direction.normalized * height * brake, brake = brake, size = size, life = life,
                spin = Random.Range(-40f, 40f), phase = Random.Range(0f, 10f),
                a = a, b = (a + 1 + Random.Range(0, CloudKinds - 1)) % CloudKinds,
            };
        }

        // Fumaça parada: baforada pequena e lenta que sobe uns 0,7 de casa.
        void IdlePuff(Vector2 mouth, float boost = 1f)
        {
            var puff = NewPuff(mouth + new Vector2(Random.Range(-0.08f, 0.08f), 0.02f), new Vector2(Random.Range(-0.25f, 0.25f), -1f),
                IdleHeight * Random.Range(0.75f, 1f) * boost, Random.Range(0.95f, 1.15f) * boost, Random.Range(1.3f, 1.8f));
            puff.strength = 0.75f;
            puffs.Add(puff);
        }

        // Sopro da saída do espírito: baforadas maiores abrindo em leque, até ~1,2 casa.
        void SmokeBurst(Vector2 mouth, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var side = count > 1 ? (i / (count - 1f)) * 2f - 1f : 0f;
                var puff = NewPuff(mouth + new Vector2(side * 0.1f, 0f), new Vector2(side * 0.8f, -1f),
                    BurstHeight * Random.Range(0.7f, 1f), Random.Range(1.2f, 1.5f), Random.Range(0.9f, 1.25f));
                puff.brake = 3.5f; puff.speed *= 3.5f / 3f;
                puffs.Add(puff);
            }
        }

        void TickUrn(float dt)
        {
            for (var i = spirits.Count - 1; i >= 0; i--)
            {
                var spirit = spirits[i]; spirit.age += dt;
                var done = spirit.peek ? SpiritRise + 0.5f : SpiritRise + SpiritFly;
                if (!spirit.peek && spirit.age > SpiritRise && SpiritTrail > 0f)
                {
                    // rastro: névoa leve que fica parada onde o espírito passou
                    spirit.trail += dt * SpiritTrail;
                    while (spirit.trail >= 1f)
                    {
                        spirit.trail -= 1f;
                        var at = SpiritAt(spirit, out var scale, out _, out _);
                        var mist = NewPuff(at + Random.insideUnitCircle * 0.06f, Vector2.up, 0.05f, Random.Range(0.3f, 0.42f) * scale, Random.Range(0.45f, 0.65f));
                        mist.back = true; mist.strength = 0.35f;
                        puffs.Add(mist);
                    }
                }
                if (spirit.age < done) continue;
                spirits.RemoveAt(i);
                if (spirit.peek) continue;
                goalLeft[SpiritGoal] = Mathf.Max(0, goalLeft[SpiritGoal] - 1); goalPulse[SpiritGoal] = 0f;
            }
            for (var i = puffs.Count - 1; i >= 0; i--)
            {
                var puff = puffs[i]; puff.age += dt;
                if (puff.age >= puff.life) { puffs.RemoveAt(i); continue; }
                puff.at += puff.speed * dt;
                puff.speed *= Mathf.Exp(-puff.brake * dt);
                puff.at.x += Mathf.Sin(puff.age * 1.6f + puff.phase) * 0.06f * dt;
            }
            urnSmokeDue -= dt * UrnIdleSmoke;
            if (urnSmokeDue <= 0f) { urnSmokeDue += Random.Range(0.7f, 1.3f); IdlePuff(UrnMouthCell()); }
            Repaint();
        }

        // ------------------------------------------------------------------ desenho

        void DrawPuffs(Rect board, float cell, bool back)
        {
            if (cloudArt == null) return;
            foreach (var puff in puffs)
            {
                if (puff.back != back) continue;
                var k = puff.age / puff.life;
                var alpha = Mathf.SmoothStep(0f, 1f, k / 0.15f) * (1f - Mathf.SmoothStep(0f, 1f, (k - 0.35f) / 0.65f)) * SmokeStrength * puff.strength;
                if (alpha <= 0.002f) continue;
                // nasce pequena na boca e cresce ao subir
                var grow = 0.45f + 0.55f * (1f - (1f - k) * (1f - k));
                var size = puff.size * grow * cell;
                var at = new Vector2(board.x + puff.at.x * cell, board.y + puff.at.y * cell);
                var before = GUI.color; var matrix = GUI.matrix;
                // duas nuvens sobrepostas girando devagar em sentidos opostos: a forma muda sem virar risco
                GUIUtility.RotateAroundPivot(puff.spin * puff.age + puff.phase * 30f, at);
                GUI.color = new Color(1f, 1f, 1f, alpha * 0.85f);
                GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.45f, size, size * 0.9f), cloudArt[puff.a], ScaleMode.StretchToFill);
                GUI.matrix = matrix;
                GUIUtility.RotateAroundPivot(-puff.spin * 0.7f * puff.age - puff.phase * 20f, at);
                var inner = size * 0.8f;
                GUI.color = new Color(1f, 1f, 1f, alpha * 0.7f);
                GUI.DrawTexture(new Rect(at.x - inner * 0.5f, at.y - inner * 0.5f, inner, inner), cloudArt[puff.b], ScaleMode.StretchToFill);
                GUI.color = before; GUI.matrix = matrix;
            }
        }

        void DrawUrn(Rect area)
        {
            var board = Layout(area, out var cell);
            DrawFloor(board, cell);
            var block = UrnBlock(board, cell);
            DrawPieces(board, cell, (c, r) => c == UrnCell.x && r == UrnCell.y);

            var mouth = new Vector2(board.x + UrnMouthCell().x * cell, board.y + UrnMouthCell().y * cell);
            var flash = Mathf.Clamp01(1f - (clock - urnFlash) / 0.6f);
            DrawPuffs(board, cell, true);

            if (urnArt != null)
            {
                var size = UrnSize() * cell;
                var foot = new Vector2(block.center.x, block.yMax);
                float press = 0f, lean = 0f;
                var u = (clock - urnAt) / Mathf.Max(0.05f, urnSeconds);
                if (u >= 0f && u < 1f) RoyalAves.Gameplay.HiveLayer.WobblePose(u, out press, out lean);
                float w = size.x * (1f + press * urnSquash), h = size.y * (1f - press * urnSquash);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-lean * urnAngle, foot);
                var rect = new Rect(foot.x - w * 0.5f, foot.y - h, w, h);
                Shade(rect, urnArt);
                GUI.DrawTexture(rect, urnArt.texture, ScaleMode.StretchToFill);
                GUI.matrix = matrix;
                mouth = new Vector2(rect.x + UrnMouth.x * w, rect.y + UrnMouth.y * h);
            }
            // brilho suave na boca, um pouco mais forte logo depois do golpe
            if (hazeArt != null)
            {
                var pulse = 0.85f + 0.15f * Mathf.Sin(clock * 2.2f);
                var before = GUI.color;
                float hw = cell * 0.8f * (1f + flash * 0.3f), hh = cell * 0.4f * (1f + flash * 0.4f);
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(UrnGlow * pulse + flash * 0.3f));
                GUI.DrawTexture(new Rect(mouth.x - hw * 0.5f, mouth.y - hh * 0.6f, hw, hh), hazeArt, ScaleMode.StretchToFill);
                GUI.color = before;
            }

            // a fumaça sai da boca por cima da urna
            DrawPuffs(board, cell, false);

            // espíritos (por cima da fumaça)
            if (spiritArt != null)
                foreach (var spirit in spirits)
                {
                    var p = SpiritAt(spirit, out var scale, out var alpha, out var tilt);
                    var at = new Vector2(board.x + p.x * cell, board.y + p.y * cell);
                    var s = SpiritSize * cell * scale;
                    // bamboleio de gelatina
                    var wobble = Mathf.Sin(spirit.age * 13f) * 0.06f;
                    float w = s * (1f + wobble), h = s * (1f - wobble);
                    var before = GUI.color; var matrix = GUI.matrix;
                    GUIUtility.RotateAroundPivot(tilt, at);
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(new Rect(at.x - w * 0.5f, at.y - h * 0.5f, w, h), spiritArt.texture, ScaleMode.StretchToFill);
                    GUI.color = before; GUI.matrix = matrix;
                }
            DrawLeaves(board, cell);
            DrawGoal(SpiritGoal, cell); DrawFlyers(SpiritGoal, board, cell);

            var e = Event.current;
            var over = block.Contains(e.mousePosition);
            if (e.type == EventType.MouseDown && e.button == 0 && over) { UrnHit(); e.Use(); Repaint(); }
            else if (e.type == EventType.MouseMove && over != urnHover) { urnHover = over; if (over) UrnTouch(); }
        }

        void UrnPanel()
        {
            EditorGUILayout.LabelField("Urna dos espíritos (Generator, 1x1)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Não sai do tabuleiro: cada golpe solta um espírito que sai da boca num sopro de fumaça e voa até o objetivo.\nClique na urna: golpe. Passe o mouse: balança e um espírito espia.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Golpe")) UrnHit();
                if (GUILayout.Button("Recomeçar")) ResetUrn();
            }
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                UrnSpirits = EditorGUILayout.IntSlider("Espíritos do objetivo", UrnSpirits, 1, 40);
                if (check.changed) ResetUrn();
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Urna", EditorStyles.boldLabel);
            UrnFit = EditorGUILayout.Slider("Altura na casa", UrnFit, 0.7f, 1.4f);
            UrnMouth = new Vector2(EditorGUILayout.Slider("Boca: x", UrnMouth.x, 0.3f, 0.7f), EditorGUILayout.Slider("Boca: y (de cima)", UrnMouth.y, 0f, 0.4f));
            UrnGlow = EditorGUILayout.Slider("Brilho da boca", UrnGlow, 0f, 1f);
            UrnHitSquash = EditorGUILayout.Slider("Golpe: gelatina", UrnHitSquash, 0f, 0.35f);
            UrnTouchSquash = EditorGUILayout.Slider("Toque: gelatina", UrnTouchSquash, 0f, 0.25f);
            UrnTouchAngle = EditorGUILayout.Slider("Toque: ângulo", UrnTouchAngle, 0f, 15f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Fumaça", EditorStyles.boldLabel);
            SmokeStrength = EditorGUILayout.Slider("Força (transparência)", SmokeStrength, 0f, 1.2f);
            IdleHeight = EditorGUILayout.Slider("Altura parada (casas)", IdleHeight, 0.2f, 1.2f);
            BurstHeight = EditorGUILayout.Slider("Altura do sopro (casas)", BurstHeight, 0.4f, 2f);
            UrnIdleSmoke = EditorGUILayout.Slider("Parada (baforadas/s)", UrnIdleSmoke, 0f, 6f);
            SpiritPuff = EditorGUILayout.IntSlider("Baforadas no sopro", SpiritPuff, 0, 16);
            SpiritTrail = EditorGUILayout.Slider("Rastro do espírito (/s)", SpiritTrail, 0f, 30f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Espírito", EditorStyles.boldLabel);
            SpiritSize = EditorGUILayout.Slider("Tamanho ao sair", SpiritSize, 0.3f, 1.2f);
            SpiritRise = EditorGUILayout.Slider("Saída da boca (s)", SpiritRise, 0.1f, 1f);
            SpiritLift = EditorGUILayout.Slider("Altura da saída", SpiritLift, 0.2f, 1.2f);
            SpiritFly = EditorGUILayout.Slider("Voo (s)", SpiritFly, 0.3f, 1.6f);
            SpiritWave = EditorGUILayout.Slider("Ondulação", SpiritWave, 0f, 0.8f);
            SpiritVolume = EditorGUILayout.Slider("Volume do som", SpiritVolume, 0f, 1f);
            EditorGUILayout.Space();
            if (urnArt == null || spiritArt == null)
            {
                EditorGUILayout.HelpBox("Artes não encontradas em " + UrnArtFolder + ".", MessageType.Warning);
                if (GUILayout.Button("Recarregar artes")) LoadArt();
            }
            EditorGUILayout.HelpBox("Só no preview: a urna ainda não existe no jogo (sem tipo de bloco, prefab nem fase de teste). Os ajustes voltam ao padrão na próxima recompilação.", MessageType.Info);
        }
    }
}
