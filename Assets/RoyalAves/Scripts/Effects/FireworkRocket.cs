// Fogo de artifício (o seeker novo): o foguete roxo e dourado com turbina (antes, o vermelho com pavio de corda).
// Parado: turbina apagada (FuseLit = false); com FuseLit, a brasa e as faíscas do foguete antigo saem da boca da turbina.
// Uso (Launch): acende, sobe em linha reta como um rojão, com cauda de fogo e de magia, some por cima do tabuleiro,
// volta pelo lado na altura do alvo e estoura nele como fogo de artifício; avisa (onHit) na chegada.
// A arte fica em Royal Postman Art/Resources/Boosters/Firework (rest). As luzes usam o shader RoyalAves/PotionGlow.
// Só visual: não decide nada do jogo.
using System.Collections.Generic;
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class FireworkRocket : MonoBehaviour
    {
        const string Folder = "Boosters/Firework/";

        /// Para onde o bico aponta na arte parada (graus a partir do eixo x, anti-horário).
        /// Foguete roxo e dourado (render do Meshy "Starlight Rocket", inclinado 22° para a esquerda, com a chama da turbina
        /// já na arte): bico em cima à esquerda, turbina embaixo à direita.
        public static float AxisAngle = 112f;
        /// Pontos da arte, em fração do lado dela a partir do centro: bico, boca da turbina (de onde sai o fogo) e ponta da
        /// chama (de onde saem as faíscas paradas; era a ponta do pavio no foguete antigo).
        public static Vector2 Nose = new Vector2(-0.248f, 0.478f), Tail = new Vector2(0.102f, -0.39f), Fuse = new Vector2(0.102f, -0.39f);
        /// Parado, a turbina fica apagada (sem brasa nem faíscas): o fogo só aparece no uso.
        public static bool FuseLit = false;
        public static float Speed = 1f;
        /// Quanto o voo da lanterna é mais rápido que o do foguete antigo (1 = igual).
        public static float LanternSpeed = 1.0f;
        static float Pace => Mathf.Max(0.01f, Speed * (LanternArt ? LanternSpeed : 1f));
        /// Tempos do voo: acender, subir, sumido lá em cima, voltar pelo lado.
        public static float IgniteSeconds = 0.18f, RiseSeconds = 0.44f, AwaySeconds = 0.14f, ReturnSeconds = 0.42f;
        /// Quanto ele passa da borda do tabuleiro ao sair e ao voltar, e de quão acima do alvo ele entra (em casas).
        public static float ExitMargin = 3f, EntryRise = 1.0f;
        /// Pavio parado: uma faísca a cada tantos segundos, e o tamanho delas (em vezes a arte).
        public static float FuseSparkEvery = 0.04f, FuseSparkSize = 0.20f, FuseGlow = 0.22f;
        /// Cauda: tamanho do fogo (em casas), pontos da fita mágica e intervalo das faíscas soltas.
        public static float FlameLength = 1.7f, FlameWidth = 0.56f, TailEvery = 0.009f;
        public static int RibbonDots = 40;
        public static float RibbonStep = 0.0075f, RibbonSize = 0.46f;
        /// Estouro: quantos raios e o alcance deles (em casas por segundo).
        public static int BurstRays = 22;
        public static Vector2 BurstSpeed = new Vector2(7f, 11f);
        /// Giro + Giro: tempo crescendo com a aura azul antes de subir, e o tamanho que ele atinge.
        public static float SuperChargeSeconds = 0.62f, SuperScale = 1.5f;
        public static Color SuperBlue = new Color(0.20f, 0.58f, 1f);

        // ---- Seeker lanterna (a arte nova do seeker: bola roxa com janelas de fogo, asas e antena; render do modelo em
        // Tools/models3d/Seeker-Lanterna). Com a arte em Resources/Boosters/SeekerLantern (rest + fly), ela substitui o
        // foguete em tudo o que usa esta classe: parada solta faíscas na antena; no uso sobe crescendo (como quem se
        // aproxima da tela), bate as asas e vai até o alvo numa curva solta, com desvios e inclinando o corpo, como um
        // pomo voador; estoura no alvo igual ao foguete. Giro + Giro continua subindo reto.
        public static bool Lantern = true;
        const string LanternFolder = "Boosters/SeekerLantern/";
        const int FlyColumns = 4, FlyCount = 8, TurnCount = 4;
        /// Pontos da arte (fração do lado, a partir do centro): bolinha da antena e fundo do corpo.
        public static Vector2 LanternAntenna = new Vector2(0.029f, 0.301f), LanternTail = new Vector2(0f, -0.36f);
        /// Tamanho no tabuleiro em relação ao foguete (a lanterna é larga e baixa; o foguete era estreito e alto).
        public static float LanternBoardScale = 1.15f;
        /// Ponto do desenho que fica no centro da casa (0..1). Acima de 0.5 no y = a lanterna desce na casa.
        public static Vector2 LanternPivot = new Vector2(0.5f, 0.52f);
        static Vector2 ArtPivot => lanternArt ? LanternPivot : new Vector2(0.5f, 0.5f);
        /// Antena parada: uma faísca a cada tantos segundos, tamanho delas e do brilho (em vezes a arte).
        /// Faísca da antena (a mesma do pavio da TNT): tamanho em relação ao da TNT e inclinação em graus (0 = para cima).
        public static float LanternSparkScale = 0.42f, LanternSparkLean = 0f;
        /// Só para a janela de preview, que iguala o tamanho dos ícones: quanto o quadro da lanterna é maior que o de um
        /// ícone comum, para ela aparecer lá na mesma proporção do jogo.
        public static float LanternPreviewScale = 1.51f;
        /// Voo: parte do tempo subindo, altura da subida (casas) e quanto cresce ("zoom" de quem chega perto da tela).
        public static float LanternLiftPart = 0.22f, LanternLift = 0.85f, LanternZoom = 1.5f;
        /// Voo: parte do tempo pairando antes do dash, balanço enquanto paira e recuo para pegar impulso (casas).
        public static float LanternHoverPart = 0.38f, LanternBob = 0.07f, LanternWindup = 0.22f;
        /// Clarão amarelo das asas: posição no desenho (fração do lado, a partir do centro) e tamanho; largura do rastro do dash (casas).
        /// Vulto do dash: força (0..1) e quanto dura cada cópia (segundos).
        /// Trail das asas: tamanho (em vezes a arte), distância entre os pedaços (em quadros da batida) e força.
        public static float LanternWingTrail = 0.13f, LanternWingTrailStep = 0.45f, LanternWingTrailAlpha = 0f;      // 0 = desligado: o rastro já vem nos quadros, na asa inteira
        public static float LanternGhost = 0.3f, LanternGhostSeconds = 0.13f;
        /// Voo: abertura da curva, tamanho e número dos desvios, tremor fino (casas) e inclinação máxima do corpo (graus).
        public static float LanternSwerve = 0.3f, LanternWeave = 0.38f, LanternWeaves = 2.5f, LanternFlutter = 0.05f, LanternBank = 16f;
        /// Voo: batidas de asa (quadros por segundo), intervalo das estrelinhas do rastro e força da sombra no tabuleiro.
        public static float LanternFlapFps = 80f, LanternTrailEvery = 0.022f, LanternShadow = 0.24f;
        static Texture2D flapSheet, luckFlapSheet;      // folhas do bater de asas na pose parada do tabuleiro (flap, luck-flap)
        static bool lanternArt; static Texture2D flySheet, luckFlySheet, turnSheet, luckTurnSheet;
        /// Parte da subida gasta virando de lado para de frente (o resto já é batendo as asas).
        public static float LanternTurnPart = 0.5f;
        // Versão luck (laranja e prata): mesma lanterna, outra textura (luck-rest + luck-fly). Quem decide se a peça é luck é SeekerLuck.
        static Sprite luckSprite, luckBoard; static float luckBoardWide;
        public static bool HasLuckArt { get { Load(); return lanternArt && luckSprite != null; } }
        public static bool IsLuck(Sprite sprite) => sprite != null && luckSprite != null && sprite.texture == luckSprite.texture;
        /// A arte da peça no tamanho do tabuleiro, na versão normal ou na luck.
        public static Sprite BoardSprite(float unitsWide, bool luck)
        {
            if (!luck || !HasLuckArt) return BoardSprite(unitsWide);
            unitsWide *= LanternBoardScale;
            if (luckBoard != null && Mathf.Abs(luckBoardWide - unitsWide) < 0.001f) return luckBoard;
            var texture = luckSprite.texture;
            luckBoard = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), ArtPivot, texture.width / Mathf.Max(0.01f, unitsWide), 0, SpriteMeshType.FullRect);
            luckBoard.name = texture.name + " (peça)"; luckBoard.hideFlags = HideFlags.HideAndDontSave;
            luckBoardWide = unitsWide;
            return luckBoard;
        }
        // Seeker de combo: line + seeker (0) e bomba + seeker (1) viram outro personagem, que só voa (line-rest + line-fly,
        // bomb-rest + bomb-fly na mesma pasta da lanterna). Sem a arte, o combo segue como antes.
        static readonly string[] CargoNames = { "line", "bomb" };
        static readonly Sprite[] cargoSprite = new Sprite[2], cargoBoard = new Sprite[2];
        static readonly float[] cargoBoardWide = new float[2];
        static readonly Texture2D[] cargoFly = new Texture2D[2], cargoTurn = new Texture2D[2], cargoFlap = new Texture2D[2];      // turn e flap: virada e batida na pose do tabuleiro (line-turn, line-flap...)
        public static bool HasCargoArt(bool bomb) { Load(); var i = bomb ? 1 : 0; return lanternArt && cargoSprite[i] != null && cargoFly[i] != null; }
        static int CargoOf(Sprite sprite)
        {
            if (sprite == null) return -1;
            for (var i = 0; i < cargoSprite.Length; i++) if (cargoSprite[i] != null && sprite.texture == cargoSprite[i].texture) return i;
            return -1;
        }
        /// O personagem do combo com 1 unidade de largura (para a janela de preview).
        public static Sprite CargoSprite(bool bomb) => HasCargoArt(bomb) ? cargoSprite[bomb ? 1 : 0] : null;
        /// O personagem do combo no tamanho do tabuleiro (como BoardSprite).
        public static Sprite CargoBoardSprite(float unitsWide, bool bomb)
        {
            if (!HasCargoArt(bomb)) return null;
            var i = bomb ? 1 : 0;
            unitsWide *= LanternBoardScale;
            if (cargoBoard[i] != null && Mathf.Abs(cargoBoardWide[i] - unitsWide) < 0.001f) return cargoBoard[i];
            var texture = cargoSprite[i].texture;
            cargoBoard[i] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), ArtPivot, texture.width / Mathf.Max(0.01f, unitsWide), 0, SpriteMeshType.FullRect);
            cargoBoard[i].name = texture.name + " (peça)"; cargoBoard[i].hideFlags = HideFlags.HideAndDontSave;
            cargoBoardWide[i] = unitsWide;
            return cargoBoard[i];
        }
        static readonly Dictionary<int, Sprite[]> flyBySize = new Dictionary<int, Sprite[]>();
        /// A arte em uso é a lanterna (e não o foguete)?
        public static bool LanternArt { get { Load(); return lanternArt; } }
        static float Axis => lanternArt ? 90f : AxisAngle;      // a lanterna fica em pé na arte
        // Seeker luck: o voo da lanterna avisa quando larga a pairada (posição no mundo e segundos que faltam), para ele se dividir ali.
        public static event System.Action<FireworkRocket, Vector3, float> LanternDash;
        /// Quem criou este foguete (o seeker), para o evento saber de quem é o voo.
        public object Owner;
        /// Lado e tamanho da curva do próximo voo da lanterna (0 = sorteia): os três da luck seguem caminhos diferentes.
        public static float NextSide, NextSwerve;
        public float LanternSideOf => lanternSide;
        /// Quanto a lanterna luck cresce ao se aproximar da tela, em relação à normal.
        public static float LuckZoom = 1.2f;
        float swerveK = 1f;
        Sprite restOnView; SpriteRenderer shadow; Vector2 lanternLast; float lanternTilt, lanternSide = 1f, lanternTrail; bool lanternMoved, lanternDashing;
        Vector2 lanternDashFrom; SpriteRenderer[] wingTrail; float lanternDepth; static int lanternLaunches;
        TntFuseFlame lanternFuse; SpriteRenderer lanternFuseView;

        // Quadros do voo (asas batendo) no mesmo tamanho do desenho parado que está na peça.
        // turn: os quadros da virada (de lado, asas recolhidas, até de frente com as asas abertas), para a decolagem.
        static Sprite[] FlyFrames(Sprite like, bool turn = false)
        {
            if (like == null) return null;
            var luck = IsLuck(like) && luckFlySheet != null;
            var flySheet = turn ? (luck ? luckTurnSheet : turnSheet) : (luck ? luckFlySheet : FireworkRocket.flySheet);
            var cargo = CargoOf(like);
            if (cargo >= 0) flySheet = turn && cargoTurn[cargo] != null ? cargoTurn[cargo] : cargoFly[cargo];      // sem a folha da virada, usa os quadros do voo
            if (flySheet == null) return null;
            var wide = like.rect.width / like.pixelsPerUnit;
            var key = Mathf.RoundToInt(wide * 1000f) * 16 + (luck ? 1 : 0) + (turn ? 2 : 0) + (cargo + 1) * 4;
            if (flyBySize.TryGetValue(key, out var made) && made != null && made.Length > 0 && made[0] != null && made[0].texture == flySheet) return made;
            var cell = flySheet.width / FlyColumns;
            var rows = Mathf.Max(1, flySheet.height / Mathf.Max(1, cell));
            made = new Sprite[Mathf.Min(turn ? TurnCount : FlyCount, FlyColumns * rows)];
            for (var i = 0; i < made.Length; i++)
            {
                var rect = new Rect(i % FlyColumns * cell, flySheet.height - (i / FlyColumns + 1) * cell, cell, cell);
                made[i] = Sprite.Create(flySheet, rect, ArtPivot, cell / Mathf.Max(0.01f, wide), 0, SpriteMeshType.FullRect);
                made[i].name = (turn ? "seeker-virada-" : "seeker-voo-") + i; made[i].hideFlags = HideFlags.HideAndDontSave;
            }
            flyBySize[key] = made;
            return made;
        }

        void EndLantern()
        {
            if (restOnView != null && view != null) view.sprite = restOnView;
            restOnView = null;
            if (bombFuse != null) { bombFuse.Douse(); bombFuse.enabled = false; bombFuse = null; }
            if (shadow != null) shadow.enabled = false;
            lanternDashing = false; StopWings(); ClearGhosts();
            if (wingTrail != null) foreach (var piece in wingTrail) if (piece != null) piece.enabled = false;
        }

        // Ponta da asa direita em cada quadro do voo (fração do lado, a partir do centro), medida na folha (s_tips.py).
        static readonly Vector2[] WingTips =
        {
            new Vector2(0.383f, 0.318f), new Vector2(0.268f, 0.357f), new Vector2(0.219f, 0.359f), new Vector2(0.268f, 0.357f),
            new Vector2(0.383f, 0.318f), new Vector2(0.471f, 0.247f), new Vector2(0.497f, 0.211f), new Vector2(0.471f, 0.247f),
        };
        const int WingTrailCount = 6;
        static Vector2 WingTip(float frame)
        {
            var n = WingTips.Length; frame = Mathf.Repeat(frame, n);
            var i = Mathf.FloorToInt(frame) % n;
            return Vector2.Lerp(WingTips[i], WingTips[(i + 1) % n], frame - Mathf.Floor(frame));
        }

        // Antena parada: um brilho pequeno na bolinha e faíscas saltando para cima e para os lados.
        void StepLanternIdle(float dt)
        {
            if (CargoOf(view.sprite) >= 0) return;      // o personagem do combo não fica parado no tabuleiro: sem faísca de antena
            var side = Side();
            var tip = Point(LanternAntenna);
            // A faísca da antena é a mesma do pavio da TNT (mesmo componente e mesmos ajustes do prefab).
            if (lanternFuse == null || lanternFuseView != view)
            {
                lanternFuseView = view;
                lanternFuse = TntFuseFlame.On(view, LanternAntenna + new Vector2(0.5f, 0.5f), LanternSparkLean, LanternSparkScale, IsRest, materialFor);
            }
            if (lanternFuse != null && !Application.isPlaying) lanternFuse.ManualStep(dt / Pace);      // no ritmo da TNT, sem a pressa do voo
        }

        // Seeker + seeker com a lanterna: a grande sobe um pouco crescendo, vira de frente, paira batendo as asas, dá um
        // tranco e se divide ali mesmo (quem chamou solta as três pequenas, que partem desse ponto). Sem fogo nem aura.
        static Vector3 lanternSplitWorld; static float lanternSplitAt = -100f;
        void StepLanternSuper(float dt)
        {
            var total = SuperChargeSeconds + IgniteSeconds + RiseSeconds;
            var u = flightAge / Mathf.Max(0.05f, total);
            var hover = from + Vector2.up * (LanternLift * unit);
            if (u >= 1f)
            {
                lanternSplitWorld = fxRoot.TransformPoint(new Vector3(hover.x, hover.y, basePosition.z)); lanternSplitAt = Time.realtimeSinceStartup;
                EndLantern(); Gone(); return;
            }
            const float liftPart = 0.4f;
            var k = Mathf.Clamp01(u / liftPart);
            var position = Vector2.Lerp(from, hover, 1f - (1f - k) * (1f - k) * (1f - k));
            var zoom = Mathf.Lerp(1f, LanternZoom, Mathf.SmoothStep(0f, 1f, k));
            if (u > liftPart) position += new Vector2(Mathf.Sin(clock * 5.2f) * 0.5f, Mathf.Sin(clock * 8.1f)) * (LanternBob * unit);
            var swell = Mathf.SmoothStep(0f, 1f, (u - 0.82f) / 0.18f);      // tranco antes de se dividir
            zoom *= 1f + 0.16f * swell;

            view.enabled = true;
            var turning = k / Mathf.Max(0.01f, LanternTurnPart);
            var turn = turning < 1f ? FlyFrames(restOnView, true) : null;
            var frames = FlyFrames(restOnView);
            if (turn != null && turn.Length > 0) view.sprite = turn[Mathf.Min(turn.Length - 1, Mathf.FloorToInt(turning * turn.Length))];
            else if (frames != null && frames.Length > 0) view.sprite = frames[Mathf.FloorToInt(clock * LanternFlapFps) % frames.Length];
            view.transform.localPosition = new Vector3(position.x, position.y, basePosition.z - lanternDepth);
            view.transform.localRotation = baseRotation;
            view.transform.localScale = baseScale * (zoom * grown);

            if (shadow == null) shadow = Light("Sombra do seeker", blobSprite, false, -1);
            var high = Mathf.Max(0f, zoom - 1f);
            var wide = 0.85f * unit * grown * (1f + 0.35f * high);
            shadow.enabled = true;
            shadow.transform.localPosition = new Vector3(position.x, position.y - (0.30f + 1.25f * high) * unit * grown, basePosition.z + 0.001f);
            shadow.transform.localScale = new Vector3(wide, wide * 0.45f, 1f);
            Paint(shadow, new Color(0.06f, 0.02f, 0.14f, LanternShadow * (1f - 0.5f * Mathf.Clamp01(high))));
        }

        // Voo da lanterna: sobe crescendo, bate as asas e vai ao alvo numa curva com desvios, inclinando o corpo.
        /// Bomba + seeker (barril alado): a ponta do pavio na arte (0-1 a partir do centro), a inclinação e o tamanho da faísca.
        public static Vector2 BombFuseTip = new Vector2(0.047f, 0.351f);
        public static float BombFuseLean = 0f, BombFuseScale = 0.5f;
        static bool IsBombCargo(Sprite sprite) => sprite != null && cargoSprite[1] != null && (sprite.texture == cargoSprite[1].texture || sprite.texture == cargoFly[1] || (cargoTurn[1] != null && sprite.texture == cargoTurn[1]));
        TntFuseFlame bombFuse;

        // O barril alado voa com o pavio queimando (a mesma faísca da TNT), até acertar o alvo.
        void StepBombFuse(float dt)
        {
            if (!IsBombCargo(restOnView)) return;
            if (bombFuse == null) bombFuse = TntFuseFlame.On(view, BombFuseTip + new Vector2(0.5f, 0.5f), BombFuseLean, BombFuseScale, IsBombCargo, materialFor);
            if (bombFuse != null && !bombFuse.enabled) bombFuse.enabled = true;
            if (bombFuse != null && !Application.isPlaying) bombFuse.ManualStep(dt / Pace);
        }

        void StepLanternFlight(float dt)
        {
            StepBombFuse(dt);
            float lead = IgniteSeconds + RiseSeconds + AwaySeconds, back = returnSeconds > 0f ? returnSeconds : ReturnSeconds;
            var t = flightAge;
            if (returnOnly)
            {
                if (t < lead) { view.enabled = false; if (shadow != null) shadow.enabled = false; return; }
                t -= lead;
            }
            var u = t / Mathf.Max(0.05f, returnOnly ? back : lead + back);
            if (u >= 1f) { Arrive(); return; }
            var liftPart = returnOnly ? 0f : Mathf.Clamp(LanternLiftPart, 0f, 0.6f);
            var hoverPart = returnOnly ? 0f : Mathf.Clamp(LanternHoverPart, 0f, 0.9f - liftPart);
            var start = returnOnly ? entry : from;
            var hover = start + Vector2.up * (returnOnly ? 0f : LanternLift * unit);
            Vector2 position; float zoom; var dashing = false;
            var zoomTop = LanternZoom * (IsLuck(restOnView) ? LuckZoom : 1f);      // a luck chega mais perto da tela antes de se dividir
            if (u < liftPart)
            {
                var k = u / liftPart;
                position = Vector2.Lerp(start, hover, 1f - (1f - k) * (1f - k) * (1f - k));
                zoom = Mathf.Lerp(1f, zoomTop, Mathf.SmoothStep(0f, 1f, k));
                lanternDashing = false;
            }
            else if (u < liftPart + hoverPart)
            {
                // pairando: balança de leve no lugar e, no fim, recua um pouco para pegar impulso
                var k = (u - liftPart) / hoverPart;
                var gap = target - hover; var away = gap.sqrMagnitude > 1e-6f ? -gap.normalized : Vector2.down;
                float settle = Mathf.SmoothStep(0f, 1f, k / 0.2f), windup = Mathf.SmoothStep(0f, 1f, (k - 0.7f) / 0.3f);
                position = hover + new Vector2(Mathf.Sin(clock * 5.2f) * 0.5f, Mathf.Sin(clock * 8.1f)) * (LanternBob * unit * settle) + away * (LanternWindup * unit * windup);
                zoom = zoomTop * (1f + 0.03f * Mathf.Sin(clock * 6.3f));
                lanternDashing = false;
            }
            else
            {
                // dash: arranca de onde estava pairando e acelera até o alvo, numa curva leve
                if (!lanternDashing)
                {
                    lanternDashing = true; lanternDashFrom = returnOnly || !lanternMoved ? hover : lanternLast;
                    if (!returnOnly && IsLuck(restOnView))
                    {
                        var splitAt = fxRoot.TransformPoint(new Vector3(lanternDashFrom.x, lanternDashFrom.y, basePosition.z));
                        lanternSplitWorld = splitAt; lanternSplitAt = Time.realtimeSinceStartup;
                        LanternDash?.Invoke(this, splitAt, (1f - u) * (lead + back) / Pace);
                    }
                }
                var v = (u - liftPart - hoverPart) / Mathf.Max(0.01f, 1f - liftPart - hoverPart);
                var e = v * v * (0.35f + 0.65f * v);
                var span = target - lanternDashFrom; var length = span.magnitude;
                var along = length > 1e-4f ? span / length : Vector2.right; var across = new Vector2(-along.y, along.x);
                var bend = (lanternDashFrom + target) * 0.5f + across * (lanternSide * LanternSwerve * swerveK * 0.5f * Mathf.Min(length, 5f * unit));
                position = (1f - e) * (1f - e) * lanternDashFrom + 2f * (1f - e) * e * bend + e * e * target;
                zoom = returnOnly ? Mathf.Lerp(IsLuck(restOnView) ? zoomTop : 1.15f, 1f, v) : Mathf.Lerp(zoomTop, 1f, Mathf.SmoothStep(0f, 1f, (v - 0.35f) / 0.65f));
                dashing = true;
            }
            var moved = lanternMoved ? position - lanternLast : Vector2.zero;

            // inclina para o lado em que está indo, com atraso (peso)
            if (lanternMoved && dt > 1e-5f)
            {
                var lean = Mathf.Clamp((position.x - lanternLast.x) / dt / (6f * unit), -1f, 1f) * -LanternBank;
                lanternTilt = Mathf.Lerp(lanternTilt, lean, 1f - Mathf.Exp(-dt * 10f));
            }
            lanternLast = position; lanternMoved = true;

            view.enabled = true;
            // parado ele fica de lado com as asas recolhidas: no começo da subida vira de frente abrindo as asas
            var turning = liftPart > 0f && LanternTurnPart > 0f ? u / (liftPart * LanternTurnPart) : 1f;
            var turn = turning < 1f ? FlyFrames(restOnView, true) : null;
            var frames = FlyFrames(restOnView);
            if (turn != null && turn.Length > 0) view.sprite = turn[Mathf.Min(turn.Length - 1, Mathf.FloorToInt(turning * turn.Length))];
            else if (frames != null && frames.Length > 0) view.sprite = frames[Mathf.FloorToInt(clock * LanternFlapFps) % frames.Length];
            // cada lanterna voa numa profundidade própria: com a mesma ordem de desenho, duas que se cruzam ficariam trocando de frente
            view.transform.localPosition = new Vector3(position.x, position.y, basePosition.z - lanternDepth);
            view.transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, lanternTilt);
            view.transform.localScale = baseScale * (zoom * grown);

            // sombra no tabuleiro: quanto mais alto (maior), mais longe e mais fraca
            if (shadow == null) shadow = Light("Sombra do seeker", blobSprite, false, -1);
            var high = Mathf.Max(0f, zoom - 1f);
            var wide = 0.85f * unit * (1f + 0.35f * high);
            shadow.enabled = true;
            shadow.transform.localPosition = new Vector3(position.x, position.y - (0.30f + 1.25f * high) * unit, basePosition.z + 0.001f);
            shadow.transform.localScale = new Vector3(wide, wide * 0.45f, 1f);
            Paint(shadow, new Color(0.06f, 0.02f, 0.14f, LanternShadow * (1f - 0.5f * Mathf.Clamp01(high))));

            // trail das asas: uma fita clara que segue a ponta de cada asa pelo caminho da batida e some logo atrás
            if (wingTrail == null)
            {
                wingTrail = new SpriteRenderer[2 * WingTrailCount];
                for (var i = 0; i < wingTrail.Length; i++) wingTrail[i] = Light("Trail da asa", blobSprite, false, 1);
            }
            var beating = turning >= 1f && LanternWingTrailAlpha > 0f;
            var wingSide = Side();
            var beat = clock * LanternFlapFps;
            for (var i = 0; i < wingTrail.Length; i++)
            {
                var piece = wingTrail[i]; piece.enabled = beating;
                if (!beating) continue;
                var sign = i < WingTrailCount ? 1f : -1f; var j = i % WingTrailCount;
                var when = beat - j * LanternWingTrailStep;
                Vector2 tip = WingTip(when), before = WingTip(when - 0.35f);
                Vector2 at = Point(new Vector2(tip.x * sign, tip.y)), prior = Point(new Vector2(before.x * sign, before.y));
                var way = at - prior; var fade = 1f - j / (float)WingTrailCount;
                var size = LanternWingTrail * wingSide * (0.45f + 0.55f * fade);
                piece.transform.localPosition = new Vector3(at.x, at.y, basePosition.z - 0.001f);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, way.sqrMagnitude > 1e-10f ? Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg : 0f);
                piece.transform.localScale = new Vector3(size * 1.9f, size * 0.6f, 1f);
                Paint(piece, new Color(1f, 0.94f, 0.55f, LanternWingTrailAlpha * fade * fade * view.color.a));
            }

            // dash: só um vulto, cópias apagadas da própria lanterna ficando para trás
            lanternTrail += dt;
            while (dashing && lanternTrail >= LanternTrailEvery)
            {
                lanternTrail -= LanternTrailEvery;
                AddGhost();
            }
            if (!dashing) lanternTrail = 0f;
            StepGhosts(dt);
        }

        // Vulto do dash: cópia exata do desenho (mesmo pai, posição, giro, tamanho e material), que só vai apagando.
        // (Não usa as partículas de luz: o material delas pinta silhueta e o tamanho delas é em outra medida.)
        readonly List<SpriteRenderer> ghosts = new List<SpriteRenderer>();
        readonly List<float> ghostAges = new List<float>();
        void AddGhost()
        {
            var holder = new GameObject("Vulto do seeker") { hideFlags = HideFlags.DontSave };
            holder.transform.SetParent(view.transform.parent, false);
            holder.transform.localPosition = view.transform.localPosition + new Vector3(0f, 0f, 0.0005f);
            holder.transform.localRotation = view.transform.localRotation;
            holder.transform.localScale = view.transform.localScale;
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = view.sprite; drawn.sharedMaterial = view.sharedMaterial;
            drawn.sortingLayerID = view.sortingLayerID; drawn.sortingOrder = view.sortingOrder - 1; drawn.maskInteraction = view.maskInteraction;
            drawn.color = new Color(1f, 1f, 1f, LanternGhost * view.color.a);
            ghosts.Add(drawn); ghostAges.Add(0f);
        }

        void StepGhosts(float dt)
        {
            for (var i = ghosts.Count - 1; i >= 0; i--)
            {
                ghostAges[i] += dt;
                var left = 1f - ghostAges[i] / Mathf.Max(0.01f, LanternGhostSeconds);
                if (ghosts[i] == null || left <= 0f) { Remove(ghosts[i]); ghosts.RemoveAt(i); ghostAges.RemoveAt(i); continue; }
                ghosts[i].color = new Color(1f, 1f, 1f, LanternGhost * left);
            }
        }

        void ClearGhosts()
        {
            foreach (var ghost in ghosts) Remove(ghost);
            ghosts.Clear(); ghostAges.Clear();
        }

        static bool loaded;
        static Sprite restSprite, discSprite, blobSprite, starSprite, ringSprite;
        static Shader glowShader;
        static readonly Dictionary<Texture, Material> glowByTexture = new Dictionary<Texture, Material>(), lightByTexture = new Dictionary<Texture, Material>();
        static readonly int ColorId = Shader.PropertyToID("_Color"), BlendId = Shader.PropertyToID("_Dst");
        static MaterialPropertyBlock paint;

        sealed class Bit
        {
            public SpriteRenderer drawn; public bool light, align, twinkle;
            public Vector2 position, velocity; public Color color, colorTo;
            public float gravity, drag, angle, spin, age, life, sizeFrom, sizeTo, stretch = 1f, fadeFrom = 0.4f, seed, shedEvery, shedTimer;
            public bool pop; public Color shedColor = Color.white;
        }
        readonly List<Bit> bits = new List<Bit>();

        SpriteRenderer view;
        System.Func<Sprite, Material> materialFor;
        Transform fxRoot;
        SpriteRenderer ember, emberStar, flameOuter, flameInner, flameHalo, auraBack, auraLight, auraStar, auraFront;
        bool super, returnOnly; float grown = 1f, auraTimer;
        SpriteRenderer[] ribbon;
        readonly List<Vector3> history = new List<Vector3>();      // x, y = posição do fundo do foguete; z = instante
        bool manual, flying, arrived, lifted;
        float manualDt, clock, sparkTimer, tailTimer, flightAge, unit;
        Vector3 basePosition, baseScale; Quaternion baseRotation;
        Vector2 from, target, entry; float topY;
        Color flightColor = Color.white;
        System.Action onHit;

        public static bool HasArt { get { Load(); return restSprite != null && glowShader != null; } }
        public static Sprite RestSprite { get { Load(); return restSprite; } }
        /// A arte parada da versão luck (laranja e prata), para o preview; null se não houver.
        public static Sprite LuckRestSprite { get { Load(); return luckSprite; } }
        /// Bater de asas na pose parada do tabuleiro (a mesma da arte parada, só as asas mexem; quadro 0 = parado).
        /// Na chegada e de tempos em tempos com ele parado. Sem a folha (flap, luck-flap, line-flap, bomb-flap) não há batida.
        public static float FlapBeatSeconds = 0.42f, FlapBeats = 3f, ArrivalFlapBeatSeconds = 0.24f;      // na chegada bate mais rápido do que parado
        static readonly Dictionary<int, Sprite[]> flapBySize = new Dictionary<int, Sprite[]>();
        static Sprite[] FlapFrames(Sprite like)
        {
            if (like == null) return null;
            Load();
            var cargo = CargoOf(like);
            var luck = IsLuck(like);
            var sheet = cargo >= 0 ? cargoFlap[cargo] : luck ? luckFlapSheet : flapSheet;
            if (sheet == null) return null;
            var wide = like.rect.width / like.pixelsPerUnit;
            var key = Mathf.RoundToInt(wide * 1000f) * 4 + (cargo >= 0 ? 2 + cargo : luck ? 1 : 0);
            if (flapBySize.TryGetValue(key, out var made) && made != null && made.Length > 0 && made[0] != null && made[0].texture == sheet) return made;
            var cell = sheet.width / FlyColumns;
            var rows = Mathf.Max(1, sheet.height / Mathf.Max(1, cell));
            made = new Sprite[Mathf.Min(FlyCount, FlyColumns * rows)];
            for (var i = 0; i < made.Length; i++)
            {
                var rect = new Rect(i % FlyColumns * cell, sheet.height - (i / FlyColumns + 1) * cell, cell, cell);
                made[i] = Sprite.Create(sheet, rect, ArtPivot, cell / Mathf.Max(0.01f, wide), 0, SpriteMeshType.FullRect);
                made[i].name = "seeker-asas-" + i; made[i].hideFlags = HideFlags.HideAndDontSave;
            }
            flapBySize[key] = made;
            return made;
        }
        public static bool HasFlap(Sprite like) { var frames = FlapFrames(like); return frames != null && frames.Length > 0; }
        /// Quadro do bater de asas; beats = quantas batidas já passaram (parte inteira ignorada: uma batida é um ciclo). Null sem a arte.
        public static Sprite FlapFrame(Sprite like, float beats)
        {
            var frames = FlapFrames(like);
            if (frames == null || frames.Length == 0) return null;
            var phase = Mathf.Max(0f, beats) % 1f;
            return frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(phase * frames.Length))];
        }
        public static bool IsRest(Sprite sprite) => sprite != null && (sprite == restSprite || sprite == boardSprite || (luckSprite != null && (sprite == luckSprite || sprite == luckBoard)) || CargoOf(sprite) >= 0);

        /// A mesma arte com outra largura (em unidades do desenho), para a peça do jogo: lá quem manda no tamanho é o
        /// sprite, não a escala. Vale como arte parada (IsRest).
        public static Sprite BoardSprite(float unitsWide)
        {
            Load();
            if (restSprite == null) return null;
            if (lanternArt) unitsWide *= LanternBoardScale;
            if (boardSprite != null && Mathf.Abs(boardWide - unitsWide) < 0.001f) return boardSprite;
            var texture = restSprite.texture;
            boardSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), ArtPivot, texture.width / Mathf.Max(0.01f, unitsWide), 0, SpriteMeshType.FullRect);
            boardSprite.name = texture.name + " (peça)"; boardSprite.hideFlags = HideFlags.HideAndDontSave;
            boardWide = unitsWide;
            return boardSprite;
        }
        static Sprite boardSprite; static float boardWide;

        /// Duração do voo inteiro (acende, sobe, some, volta e estoura), em segundos.
        public static float FlightSeconds => (IgniteSeconds + RiseSeconds + AwaySeconds + ReturnSeconds) / Pace;

        /// Liga o pavio aceso num desenho que mostra o foguete parado (no jogo: anda sozinho a cada quadro).
        public static FireworkRocket Attach(SpriteRenderer view)
        {
            if (view == null) return null;
            var rocket = view.GetComponent<FireworkRocket>();
            if (rocket == null) rocket = view.gameObject.AddComponent<FireworkRocket>();
            rocket.view = view;
            return rocket;
        }

        /// Para a janela de preview: a janela chama ManualStep(dt) em cada foguete. materialFor: o material que ela usa por textura.
        public static FireworkRocket Preview(SpriteRenderer view, System.Func<Sprite, Material> materialFor)
        {
            var rocket = Attach(view);
            if (rocket == null) return null;
            rocket.manual = true; rocket.materialFor = materialFor;
            return rocket;
        }

        public void ManualStep(float dt) { manualDt = dt; LateUpdate(); }

        /// O voo terminou (bateu no alvo) e as luzes já apagaram.
        public bool Finished => arrived && bits.Count == 0;

        /// Dispara: "visual" é o desenho do foguete (ele mesmo voa), "target" o alvo no mundo, "color" a cor da peça atingida,
        /// "cell" o tamanho de uma casa e "board" o retângulo do tabuleiro no mundo (ele sai por cima e volta pelo lado dele).
        public static void Launch(Transform visual, Vector3 target, Color color, float cell, Rect board, System.Action onHit = null) =>
            Launch(visual, target, color, cell, board, onHit, 0f);

        /// seconds maior que zero: o voo inteiro dura esse tempo (no jogo, o tempo do voo que o motor calculou).
        public static void Launch(Transform visual, Vector3 target, Color color, float cell, Rect board, System.Action onHit, float seconds)
        {
            if (visual == null) return;
            var drawn = visual.GetComponent<SpriteRenderer>();
            var rocket = visual.GetComponent<FireworkRocket>();
            if (rocket == null || rocket.view == null) rocket = drawn != null && IsRest(drawn.sprite) ? Attach(drawn) : null;
            if (rocket == null || rocket.flying) return;
            rocket.Begin(target, color, cell, board, onHit, 0, 0f);
            if (seconds > 0f) rocket.returnSeconds = Mathf.Max(0.2f, seconds * Pace - IgniteSeconds - RiseSeconds - AwaySeconds);
        }

        /// Giro + Giro, ida: cresce com uma aura azul forte, sobe reto deixando um rastro grosso e some por cima.
        /// onGone é chamado quando ele some (é a hora de soltar os pequenos com Return).
        public static void LaunchSuper(Transform visual, float cell, Rect board, System.Action onGone = null)
        {
            if (visual == null) return;
            var drawn = visual.GetComponent<SpriteRenderer>();
            var rocket = visual.GetComponent<FireworkRocket>();
            if (rocket == null || rocket.view == null) rocket = drawn != null && IsRest(drawn.sprite) ? Attach(drawn) : null;
            if (rocket == null || rocket.flying) return;
            rocket.Begin(visual.position, Color.white, cell, board, onGone, 1, 0f);
        }

        /// Giro + Giro, volta: um foguete pequeno (o tamanho é o do desenho) que só faz a volta pelo lado e estoura no alvo.
        /// delay: espera antes de aparecer, em segundos. cell menor que a casa deixa o fogo e o estouro proporcionais.
        public static void Return(Transform visual, Vector3 target, Color color, float cell, Rect board, System.Action onHit = null, float delay = 0f, float seconds = 0f)
        {
            if (visual == null) return;
            var drawn = visual.GetComponent<SpriteRenderer>();
            var rocket = visual.GetComponent<FireworkRocket>();
            if (rocket == null || rocket.view == null) rocket = drawn != null && IsRest(drawn.sprite) ? Attach(drawn) : null;
            if (rocket == null || rocket.flying) return;
            rocket.Begin(target, color, cell, board, onHit, 2, delay);
            if (seconds > 0f) rocket.returnSeconds = Mathf.Max(0.2f, seconds * Pace);
        }

        // ---- para o jogo: o foguete voa num objeto próprio, e quem decide alvo e hora do impacto é o voo do motor

        float returnSeconds; bool autoDestroy;

        /// Some sozinho (objeto e luzes) quando o voo e o estouro terminarem.
        public void DestroyWhenDone() { autoDestroy = true; }
        public bool IsFlying => flying;

        /// O alvo mudou de lugar, ou o jogo trocou de alvo no meio do voo.
        public void Aim(Vector3 worldTarget)
        {
            if (!flying || super || fxRoot == null) return;
            target = fxRoot.InverseTransformPoint(worldTarget);
            if (flightAge < IgniteSeconds + RiseSeconds + AwaySeconds) entry.y = target.y + EntryRise * unit;
        }

        /// O jogo já acertou o alvo: estoura agora, onde o alvo está.
        public void FinishNow()
        {
            if (!flying) return;
            if (super) Gone(); else Arrive();
        }

        void Begin(Vector3 worldTarget, Color color, float cell, Rect board, System.Action hit, int mode, float delay)
        {
            Load();
            EnsureFx();
            flying = true; arrived = false; lifted = false; flightAge = 0f; tailTimer = 0f; history.Clear();
            // a faísca da antena fica na peça parada: voando ela ficaria congelada no ar (e depois, no lugar de onde saiu)
            var antenna = view.GetComponent<TntFuseFlame>(); if (antenna != null) antenna.Douse();
            basePosition = view.transform.localPosition; baseScale = view.transform.localScale; baseRotation = view.transform.localRotation;
            unit = cell / Mathf.Max(0.0001f, Mathf.Abs(fxRoot.lossyScale.x));
            from = basePosition;
            target = fxRoot.InverseTransformPoint(worldTarget);
            Vector2 low = fxRoot.InverseTransformPoint(new Vector3(board.xMin, board.yMin, worldTarget.z)), high = fxRoot.InverseTransformPoint(new Vector3(board.xMax, board.yMax, worldTarget.z));
            topY = Mathf.Max(low.y, high.y) + ExitMargin * unit;
            // volta pelo lado mais distante do alvo: a travessia fica mais longa e dá para ver
            var middle = (low.x + high.x) * 0.5f;
            var side = target.x > middle ? Mathf.Min(low.x, high.x) - ExitMargin * unit : Mathf.Max(low.x, high.x) + ExitMargin * unit;
            entry = new Vector2(side, target.y + EntryRise * unit);
            flightColor = new Color(color.r, color.g, color.b, 1f);
            onHit = hit;
            restOnView = lanternArt ? view.sprite : null; lanternSide = NextSide != 0f ? NextSide : (Random.value < 0.5f ? -1f : 1f); swerveK = NextSwerve > 0f ? NextSwerve : 1f; NextSide = 0f; NextSwerve = 0f; lanternMoved = false; lanternDashing = false; lanternDepth = 0.02f * (1 + lanternLaunches++ % 12); lanternTilt = 0f; lanternTrail = 0f;
            super = mode == 1; returnOnly = mode == 2; grown = super ? SuperScale : 1f; auraTimer = 0f; returnSeconds = ReturnSeconds;
            if (returnOnly)
            {
                flightAge = IgniteSeconds + RiseSeconds + AwaySeconds - Mathf.Max(0f, delay); lifted = true; view.enabled = false;
                // lanterna: as três saem de onde a grande estava pairando, não de fora do tabuleiro
                if (lanternArt)
                {
                    if (Time.realtimeSinceStartup - lanternSplitAt < 2f) entry = fxRoot.InverseTransformPoint(lanternSplitWorld);
                    StartWings();
                }
            }
            else if (lanternArt) StartWings();
            else Sound(super ? ChargeClip : LaunchClip, 1f, 0.08f);
        }

        // Som da lanterna: as batidas de asa em loop, aceleradas, do começo do voo até acertar a peça.
        AudioSource wings;
        void StartWings()
        {
            if (!clips.TryGetValue(WingsClip, out var audio) || audio == null) clips[WingsClip] = audio = Resources.Load<AudioClip>(AudioFolder + WingsClip);
            if (audio == null) return;
            if (!Application.isPlaying)
            {
                StopWings();
                if (PreviewLoop != null) wingsStop = PreviewLoop(audio, LanternWingsVolume); else PreviewSound?.Invoke(audio, LanternWingsVolume);
                return;
            }
            if (wings == null)
            {
                // num objeto filho: o SeekerBeetle cala as fontes de som do próprio objeto (som de voo do motor)
                var holder = new GameObject("Asas (som)") { hideFlags = HideFlags.DontSave };
                holder.transform.SetParent(transform, false);
                wings = holder.AddComponent<AudioSource>();
                wings.playOnAwake = false; wings.loop = true; wings.spatialBlend = 0f;
                var game = SoundBase.Instance != null ? SoundBase.Instance.GetComponent<AudioSource>() : null;
                if (game != null) wings.outputAudioMixerGroup = game.outputAudioMixerGroup;
            }
            wings.clip = audio; wings.pitch = LanternWingsPitch;
            wings.volume = LanternWingsVolume * Mathf.Clamp01(ParcelSoundEffects.Volume);
            wings.mute = false; wings.Play();
        }

        System.Action wingsStop;
        void StopWings()
        {
            if (wings != null && wings.isPlaying) wings.Stop();
            var stop = wingsStop; wingsStop = null; stop?.Invoke();
        }

        // ---- sons (largada e estouro)

        const string AudioFolder = "Audio/Firework/";
        public const string LaunchClip = "firework_launch", BurstClip = "firework_burst", ChargeClip = "firework_charge";
        /// A lanterna só tem um som: as batidas de asa na largada (a quebra da peça é o som normal do jogo).
        public const string WingsClip = "seeker_wings";
        /// Batidas de asa: velocidade do som (1 = como gravado) e volume.
        public static float LanternWingsPitch = 1f, LanternWingsVolume = 0.9f;
        /// Fora do jogo (janela de preview) não há a fonte de som do jogo: quem toca é quem preencher isto.
        public static System.Action<AudioClip, float> PreviewSound;
        /// Idem, para som em loop: toca e devolve como parar.
        public static System.Func<AudioClip, float, System.Action> PreviewLoop;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        // gap: tempo mínimo entre dois toques do mesmo som (vários foguetes juntos são um som só).
        static void Sound(string clip, float volume, float gap)
        {
            if (lanternArt) return;      // a lanterna só tem as batidas de asa (StartWings)
            var now = Time.realtimeSinceStartup;
            if (lastPlayed.TryGetValue(clip, out var last) && now - last >= 0f && now - last < gap) return;
            if (!clips.TryGetValue(clip, out var audio) || audio == null) clips[clip] = audio = Resources.Load<AudioClip>(AudioFolder + clip);
            if (audio == null) return;
            lastPlayed[clip] = now;
            if (!Application.isPlaying) { PreviewSound?.Invoke(audio, volume); return; }
            var sound = SoundBase.Instance;
            var source = sound != null ? sound.GetComponent<AudioSource>() : null;
            if (source != null) source.PlayOneShot(audio, volume * Mathf.Clamp01(ParcelSoundEffects.Volume));
        }

        // ---- artes e materiais

        static void Load()
        {
            if (loaded && restSprite != null) return;
            loaded = true;
            var lantern = Lantern ? Resources.Load<Texture2D>(LanternFolder + "rest") : null;
            lanternArt = lantern != null;
            flySheet = lanternArt ? Resources.Load<Texture2D>(LanternFolder + "fly") : null;
            turnSheet = lanternArt ? Resources.Load<Texture2D>(LanternFolder + "turn") : null;
            flapSheet = lanternArt ? Resources.Load<Texture2D>(LanternFolder + "flap") : null;
            luckSprite = lanternArt ? Make(Resources.Load<Texture2D>(LanternFolder + "luck-rest"), true) : null;
            luckFlySheet = luckSprite != null ? Resources.Load<Texture2D>(LanternFolder + "luck-fly") : null;
            luckTurnSheet = luckSprite != null ? Resources.Load<Texture2D>(LanternFolder + "luck-turn") : null;
            luckFlapSheet = luckSprite != null ? Resources.Load<Texture2D>(LanternFolder + "luck-flap") : null;
            for (var i = 0; i < CargoNames.Length; i++)
            {
                cargoSprite[i] = lanternArt ? Make(Resources.Load<Texture2D>(LanternFolder + CargoNames[i] + "-rest"), true) : null;
                cargoFly[i] = cargoSprite[i] != null ? Resources.Load<Texture2D>(LanternFolder + CargoNames[i] + "-fly") : null;
                cargoTurn[i] = cargoSprite[i] != null ? Resources.Load<Texture2D>(LanternFolder + CargoNames[i] + "-turn") : null;
                cargoFlap[i] = cargoSprite[i] != null ? Resources.Load<Texture2D>(LanternFolder + CargoNames[i] + "-flap") : null;
                cargoBoard[i] = null;
            }
            restSprite = Make(lanternArt ? lantern : Resources.Load<Texture2D>(Folder + "rest"), true);
            var shader = Shader.Find("RoyalAves/PotionGlow");
            glowShader = shader != null ? shader : Resources.Load<Shader>("Shaders/PotionGlow");
            discSprite = Draw(64, (x, y) => { var a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return a * a; });
            blobSprite = Draw(64, (x, y) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.40f, 1f, Mathf.Sqrt(x * x + y * y))));
            starSprite = Draw(64, (x, y) =>
            {
                float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                var rays = Mathf.Exp(-(ax * 5f + ay * 42f)) + Mathf.Exp(-(ax * 42f + ay * 5f));
                return Mathf.Clamp01((rays + Mathf.Exp(-(x * x + y * y) * 60f)) * Mathf.Clamp01(1.15f - Mathf.Sqrt(x * x + y * y)));
            });
            ringSprite = Draw(128, (x, y) => { var d = (Mathf.Sqrt(x * x + y * y) - 0.80f) / 0.075f; return Mathf.Exp(-d * d); });
        }

        // As mesmas luzes para outros efeitos da família (ComboWhirl: o giro com vento e fogo).
        internal static Sprite DiscArt { get { Load(); return discSprite; } }
        internal static Sprite BlobArt { get { Load(); return blobSprite; } }
        internal static Sprite StarArt { get { Load(); return starSprite; } }
        internal static Material LightMaterial(Sprite sprite, bool add) { Load(); return Glow(sprite, add); }
        internal static void Tint(SpriteRenderer drawn, Color color) => Paint(drawn, color);
        internal static Color MagicColor(float h) => Magic(h);

        // Sprite com 1 unidade de largura, para o tamanho sair direto da escala.
        static Sprite Make(Texture2D texture, bool piece = false)
        {
            if (texture == null) return null;
            texture.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), piece ? ArtPivot : new Vector2(0.5f, 0.5f), texture.width, 0, SpriteMeshType.FullRect);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Textura branca com o alfa dado por shape(x, y), x e y de -1 a 1.
        static Sprite Draw(int size, System.Func<float, float, float> shape)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(shape((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f)));
            texture.SetPixels(pixels); texture.Apply();
            return Make(texture);
        }

        // Material das luzes, um por textura. add: soma luz; senão, cor por cima.
        static Material Glow(Sprite sprite, bool add)
        {
            if (sprite == null || glowShader == null) return null;
            var byTexture = add ? lightByTexture : glowByTexture;
            if (byTexture.TryGetValue(sprite.texture, out var made) && made != null) return made;
            made = new Material(glowShader) { name = add ? "Firework light" : "Firework glow", hideFlags = HideFlags.HideAndDontSave, mainTexture = sprite.texture };
            made.SetFloat(BlendId, add ? 1f : 10f);
            byTexture[sprite.texture] = made;
            return made;
        }

        // A cor das luzes vai direto no material (a cor do SpriteRenderer não chega ao shader delas).
        static void Paint(SpriteRenderer drawn, Color color)
        {
            if (paint == null) paint = new MaterialPropertyBlock();
            drawn.GetPropertyBlock(paint);
            paint.SetColor(ColorId, color);
            drawn.SetPropertyBlock(paint);
        }

        static Color Bright(Color color, float white) { var c = Color.Lerp(color, Color.white, white); c.a = 1f; return c; }

        void EnsureFx()
        {
            if (fxRoot != null) return;
            fxRoot = new GameObject("Fogo de artifício (efeito)") { hideFlags = HideFlags.DontSave }.transform;
            fxRoot.SetParent(view != null ? view.transform.parent : transform.parent, false);
        }

        SpriteRenderer Light(string label, Sprite sprite, bool add, int orderOffset)
        {
            var holder = new GameObject(label) { hideFlags = HideFlags.DontSave };
            holder.transform.SetParent(fxRoot, false);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = sprite;
            drawn.sharedMaterial = Glow(sprite, add);
            drawn.sortingLayerID = view.sortingLayerID; drawn.sortingOrder = view.sortingOrder + orderOffset; drawn.maskInteraction = view.maskInteraction;
            drawn.enabled = false;      // só aparece depois de receber tamanho e cor
            return drawn;
        }

        Bit Add(Sprite sprite, bool add, Vector2 position, Color color, float sizeFrom, float sizeTo, float life, int orderOffset)
        {
            var drawn = Light("Luz", sprite, add, orderOffset);
            var bit = new Bit { drawn = drawn, position = position, color = color, colorTo = color, sizeFrom = sizeFrom, sizeTo = sizeTo, life = life, seed = Random.value * 40f };
            bits.Add(bit);
            return bit;
        }

        // Ponto da arte (fração do lado, a partir do centro) no espaço do efeito.
        Vector2 Point(Vector2 art)
        {
            var sprite = view.sprite;
            var side = sprite.rect.width / sprite.pixelsPerUnit;
            Vector3 centre = (sprite.rect.size * 0.5f - sprite.pivot) / sprite.pixelsPerUnit;
            return fxRoot.InverseTransformPoint(view.transform.TransformPoint(centre + (Vector3)(art * side)));
        }

        // Lado da arte no espaço do efeito.
        float Side()
        {
            var sprite = view.sprite;
            return sprite.rect.width / sprite.pixelsPerUnit * Mathf.Abs(view.transform.lossyScale.x) / Mathf.Max(0.0001f, Mathf.Abs(fxRoot.lossyScale.x));
        }

        static readonly Color Gold = new Color(1f, 0.74f, 0.10f), Orange = new Color(1f, 0.48f, 0.08f), Pink = new Color(1f, 0.22f, 0.62f),
            Cyan = new Color(0.12f, 0.80f, 1f), Violet = new Color(0.58f, 0.30f, 1f);

        static Color Magic(float h)
        {
            h = Mathf.Repeat(h, 1f) * 4f;
            var k = (int)h; var f = h - k;
            var a = k == 0 ? Gold : k == 1 ? Pink : k == 2 ? Violet : Cyan;
            var b = k == 0 ? Pink : k == 1 ? Violet : k == 2 ? Cyan : Gold;
            return Color.Lerp(a, b, f);
        }

        // ---- parado: pavio aceso

        void StepIdle(float dt)
        {
            if (lanternArt) { StepLanternIdle(dt); return; }
            if (!FuseLit)
            {
                if (ember != null) { ember.enabled = false; emberStar.enabled = false; }
                return;
            }
            var side = Side();
            var tip = Point(Fuse);
            var flicker = 0.75f + 0.25f * Mathf.Sin(clock * 37f) * Mathf.Sin(clock * 23f + 1.3f);
            if (ember == null) { ember = Light("Brasa do pavio", discSprite, true, 1); emberStar = Light("Brilho do pavio", starSprite, true, 1); }
            ember.enabled = emberStar.enabled = true;
            ember.transform.localPosition = new Vector3(tip.x, tip.y, -0.002f);
            ember.transform.localScale = Vector3.one * (FuseGlow * side * (0.8f + 0.3f * flicker));
            Paint(ember, new Color(1f, 0.62f, 0.16f, 0.85f * flicker * view.color.a));
            emberStar.transform.localPosition = new Vector3(tip.x, tip.y, -0.0022f);
            emberStar.transform.localRotation = Quaternion.Euler(0f, 0f, clock * 140f);
            emberStar.transform.localScale = Vector3.one * (FuseGlow * 1.25f * side * (0.55f + 0.45f * flicker));
            Paint(emberStar, new Color(1f, 0.95f, 0.75f, flicker * view.color.a));

            sparkTimer += dt;
            while (sparkTimer >= FuseSparkEvery)
            {
                sparkTimer -= FuseSparkEvery;
                // saem para o lado de fora do pavio (contra o bico), em leque, e caem
                var away = Quaternion.Euler(0f, 0f, AxisAngle + 180f + Random.Range(-70f, 70f)) * Vector3.right;
                var direction = (Vector2)(view.transform.rotation * away);
                var star = Random.value < 0.55f;
                var spark = Add(star ? starSprite : blobSprite, star, tip + Random.insideUnitCircle * 0.02f * side,
                    Random.value < 0.5f ? Bright(Gold, 0.5f) : Bright(Orange, 0.2f), FuseSparkSize * side * Random.Range(0.6f, 1.2f) * (star ? 1.5f : 0.5f), 0.01f * side, Random.Range(0.28f, 0.52f), 1);
                spark.colorTo = Orange;
                spark.velocity = direction * Random.Range(0.5f, 1.5f) * side; spark.gravity = 2.2f * side; spark.drag = 1.5f;
                spark.spin = Random.Range(-360f, 360f); spark.twinkle = star;
            }
        }

        void HideIdle()
        {
            if (ember != null) ember.enabled = false;
            if (emberStar != null) emberStar.enabled = false;
        }

        // ---- voo

        Vector2 ReturnPoint(float e)
        {
            // entra pelo lado um pouco acima do alvo e desce de leve até ele
            var bend = new Vector2(Mathf.Lerp(entry.x, target.x, 0.6f), target.y + EntryRise * unit * 0.15f);
            return (1f - e) * (1f - e) * entry + 2f * (1f - e) * e * bend + e * e * target;
        }

        void StepFlight(float dt)
        {
            flightAge += dt;
            HideIdle();
            if (lanternArt) { if (super) StepLanternSuper(dt); else StepLanternFlight(dt); return; }
            float ignite = IgniteSeconds, rise = RiseSeconds, away = AwaySeconds, back = returnSeconds > 0f ? returnSeconds : ReturnSeconds;
            var t = flightAge;
            if (super)
            {
                if (t < SuperChargeSeconds) { StepCharge(t / SuperChargeSeconds, dt); return; }
                t -= SuperChargeSeconds;
            }
            Vector2 position; Vector2 direction; float scale; var visible = true; var power = 1f;
            if (returnOnly && t < ignite + rise + away)
            {
                position = entry; direction = Vector2.right; scale = 1f; visible = false;
                history.Clear();
            }
            else if (t < ignite)
            {
                // acende: vira o bico para cima, agacha um pouco e o fogo cresce
                var u = t / ignite;
                var dip = Mathf.Sin(u * Mathf.PI);
                position = from + Vector2.down * (0.10f * unit * dip);
                var turned = Mathf.Lerp(Axis, 90f, Mathf.SmoothStep(0f, 1f, u));
                direction = new Vector2(Mathf.Cos(turned * Mathf.Deg2Rad), Mathf.Sin(turned * Mathf.Deg2Rad));
                scale = 1f + 0.10f * dip;
                power = 0.35f + 0.65f * u;
            }
            else if (t < ignite + rise)
            {
                // sobe em linha reta, acelerando, até sumir por cima do tabuleiro
                if (!lifted) { lifted = true; LiftOff(); if (super) Sound(LaunchClip, 1f, 0.08f); }
                var u = (t - ignite) / rise;
                position = new Vector2(from.x, Mathf.Lerp(from.y, topY, u * u * (0.35f + 0.65f * u)));
                direction = Vector2.up;
                scale = 1f + 0.12f * u;
            }
            else if (t < ignite + rise + away)
            {
                if (super) { Gone(); return; }
                position = new Vector2(from.x, topY); direction = Vector2.up; scale = 1f; visible = false;
                history.Clear();
            }
            else if (t < ignite + rise + away + back)
            {
                // volta pelo lado, na altura do alvo
                var u = (t - ignite - rise - away) / back;
                var e = Mathf.Pow(u, 0.9f);
                position = ReturnPoint(e);
                var ahead = ReturnPoint(Mathf.Min(1f, e + 0.02f)) - ReturnPoint(Mathf.Max(0f, e - 0.02f));
                direction = ahead.sqrMagnitude > 1e-8f ? ahead.normalized : Vector2.right;
                scale = 1.12f - 0.12f * u;
            }
            else
            {
                Arrive();
                return;
            }

            view.enabled = visible;
            view.transform.localPosition = new Vector3(position.x, position.y, basePosition.z);
            view.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - Axis);
            view.transform.localScale = baseScale * (scale * grown);
            StepTail(dt, visible, direction, power * (super ? 1.3f : 1f));
            if (super || returnOnly) StepAura(dt, visible ? (super ? 1f : 0.7f) : 0f);
        }

        // Fogo colado no fundo do foguete, fita mágica atrás dele e faíscas soltas.
        void StepTail(float dt, bool visible, Vector2 direction, float power)
        {
            if (flameOuter == null)
            {
                flameHalo = Light("Clarão do fogo", discSprite, true, -1);
                flameOuter = Light("Fogo", blobSprite, false, -1);
                flameInner = Light("Miolo do fogo", blobSprite, false, -1);
                ribbon = new SpriteRenderer[RibbonDots];
                for (var i = 0; i < ribbon.Length; i++) ribbon[i] = Light("Fita mágica", blobSprite, false, -2);
            }
            flameHalo.enabled = flameOuter.enabled = flameInner.enabled = visible;
            if (!visible) { foreach (var dot in ribbon) dot.enabled = false; return; }

            var tail = Point(lanternArt ? LanternTail : Tail);
            var back = -direction;
            var angle = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
            var flicker = 0.85f + 0.15f * Mathf.Sin(clock * 61f) * Mathf.Sin(clock * 37f + 0.7f);
            var length = FlameLength * unit * power * flicker;
            void Flame(SpriteRenderer drawn, float longK, float wideK, Color color, float depth)
            {
                drawn.transform.localPosition = (Vector3)(tail + back * (length * longK * 0.36f)) + new Vector3(0f, 0f, depth);
                drawn.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                drawn.transform.localScale = new Vector3(length * longK, FlameWidth * unit * wideK * (0.9f + 0.1f * flicker), 1f);
                Paint(drawn, color);
            }
            var blue = super || returnOnly;
            Flame(flameOuter, 1f, 1f, blue ? new Color(0.14f, 0.46f, 1f, 0.95f) : new Color(1f, 0.42f, 0.06f, 0.95f), 0.0012f);
            Flame(flameInner, 0.62f, 0.55f, blue ? new Color(0.84f, 0.97f, 1f, 1f) : new Color(1f, 0.93f, 0.55f, 1f), 0.0010f);
            flameHalo.transform.localPosition = (Vector3)(tail + back * (length * 0.2f)) + new Vector3(0f, 0f, 0.0014f);
            flameHalo.transform.localScale = Vector3.one * (unit * 1.5f * power);
            Paint(flameHalo, blue ? new Color(0.30f, 0.66f, 1f, 0.7f * flicker) : new Color(1f, 0.55f, 0.15f, 0.55f * flicker));

            // fita mágica: pontos pelo caminho já percorrido, afinando e mudando de cor
            history.Add(new Vector3(tail.x, tail.y, clock));
            var step = RibbonStep * (super ? 2.2f : 1f); var thick = super ? 2.2f : 1f;      // Giro + Giro: rastro mais comprido e grosso
            while (history.Count > 2 && clock - history[1].z > RibbonDots * step + 0.05f) history.RemoveAt(0);
            for (var i = 0; i < ribbon.Length; i++)
            {
                var dot = ribbon[i];
                var when = clock - (i + 1) * step;
                if (history.Count < 2 || when < history[0].z) { dot.enabled = false; continue; }
                var at = Sample(when);
                var k = i / (float)(ribbon.Length - 1);
                dot.enabled = true;
                dot.transform.localPosition = new Vector3(at.x, at.y, 0.0016f + 0.00002f * i);
                dot.transform.localScale = Vector3.one * (RibbonSize * thick * unit * (1f - 0.85f * k) * (0.6f + 0.4f * power));
                var color = blue ? Color.Lerp(new Color(0.88f, 0.98f, 1f), Color.Lerp(Cyan, Violet, 0.5f + 0.5f * Mathf.Sin(k * 5f - clock * 7f)), Mathf.Clamp01(k * 2.6f))
                    : Color.Lerp(Bright(Gold, 0.35f), Magic(k * 0.75f + clock * 0.9f), Mathf.Clamp01(k * 2.2f));
                color.a = (1f - k) * 0.9f;
                Paint(dot, color);
            }

            // faíscas soltas: brasas do fogo e estrelas de magia
            tailTimer += dt;
            while (tailTimer >= TailEvery)
            {
                tailTimer -= TailEvery;
                var across = new Vector2(-back.y, back.x);
                var coal = Add(blobSprite, false, tail + back * Random.Range(0f, 0.3f) * unit + across * Random.Range(-0.10f, 0.10f) * unit,
                    blue ? Bright(Cyan, Random.Range(0.2f, 0.7f)) : Bright(Orange, Random.Range(0.1f, 0.5f)), Random.Range(0.20f, 0.34f) * unit, 0.03f * unit, Random.Range(0.22f, 0.40f), -1);
                coal.colorTo = blue ? Violet : new Color(0.95f, 0.16f, 0.06f);
                coal.velocity = (back * Random.Range(0.8f, 2.4f) + across * Random.Range(-0.7f, 0.7f)) * unit; coal.drag = 2.5f; coal.gravity = 1.2f * unit;
                var star = Add(starSprite, true, tail + back * Random.Range(0f, 0.25f) * unit + across * Random.Range(-0.16f, 0.16f) * unit,
                    blue ? Bright(Random.value < 0.6f ? Cyan : Violet, Random.Range(0.3f, 0.8f)) : Bright(Magic(Random.value), 0.35f), Random.Range(0.34f, 0.62f) * unit, 0.04f * unit, Random.Range(0.40f, 0.75f), 0);
                star.velocity = (back * Random.Range(0.2f, 1.0f) + across * Random.Range(-0.9f, 0.9f)) * unit; star.drag = 2f; star.gravity = 0.6f * unit;
                star.spin = Random.Range(-300f, 300f); star.twinkle = true; star.fadeFrom = 0.2f;
                if (!super) continue;
                // coluna de magia que fica no ar depois que ele passa
                var mist = Add(blobSprite, false, tail + across * Random.Range(-0.12f, 0.12f) * unit, Color.Lerp(Cyan, Color.white, Random.Range(0.2f, 0.6f)), Random.Range(0.50f, 0.78f) * unit, 0.06f * unit, Random.Range(0.50f, 0.80f), -2);
                mist.colorTo = Violet; mist.velocity = across * Random.Range(-0.35f, 0.35f) * unit; mist.fadeFrom = 0.15f;
                var glint = Add(starSprite, true, tail + across * Random.Range(-0.4f, 0.4f) * unit, Bright(Cyan, 0.7f), Random.Range(0.45f, 0.85f) * unit, 0.05f * unit, Random.Range(0.55f, 0.95f), 0);
                glint.velocity = across * Random.Range(-0.8f, 0.8f) * unit; glint.drag = 2f; glint.spin = Random.Range(-240f, 240f); glint.twinkle = true; glint.fadeFrom = 0.3f;
            }
        }

        // ---- Giro + Giro: aura azul e carga

        static float OutBack(float u) { const float s = 1.9f; u -= 1f; return 1f + u * u * ((s + 1f) * u + s); }

        // Cresce no lugar, tremendo de leve no fim, com a aura azul acendendo e estrelas sendo puxadas para ele.
        void StepCharge(float u, float dt)
        {
            var shake = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u)) * 0.035f * unit;
            var jitter = new Vector2(Mathf.Sin(clock * 91f), Mathf.Sin(clock * 73f + 1.1f)) * shake;
            view.enabled = true;
            view.transform.localPosition = new Vector3(from.x + jitter.x, from.y + jitter.y, basePosition.z);
            view.transform.localRotation = baseRotation;
            view.transform.localScale = baseScale * Mathf.LerpUnclamped(1f, SuperScale, OutBack(Mathf.Clamp01(u / 0.8f)));
            StepAura(dt, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.6f)));
            if (u < 0.85f && Random.value < dt / 0.012f)
            {
                var angle = Random.value * Mathf.PI * 2f; var far = Random.Range(1.0f, 1.6f) * unit;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var pulled = Add(starSprite, true, from + outward * far, Bright(Random.value < 0.6f ? Cyan : Violet, 0.6f), 0.5f * unit, 0.12f * unit, 0.26f, 2);
                pulled.velocity = -outward * (far / 0.26f) * 1.6f + new Vector2(-outward.y, outward.x) * 1.5f * unit; pulled.drag = 2.4f; pulled.twinkle = true; pulled.fadeFrom = 0.7f;
            }
        }

        void StepAura(float dt, float strength)
        {
            if (auraBack == null)
            {
                auraLight = Light("Aura (luz)", discSprite, true, -1);
                auraStar = Light("Aura (estrela)", starSprite, true, -1);
                auraBack = Light("Aura", discSprite, false, -1);
                auraFront = Light("Aura (miolo)", blobSprite, false, -1);
            }
            var on = strength > 0.01f && view.enabled;
            auraBack.enabled = auraLight.enabled = auraStar.enabled = auraFront.enabled = on;
            if (!on) return;
            var side = Side();
            Vector3 centre = Point(Vector2.zero);
            var pulse = 0.82f + 0.18f * Mathf.Sin(clock * 21f);
            void Put(SpriteRenderer drawn, float size, Color color, float depth)
            {
                drawn.transform.localPosition = centre + new Vector3(0f, 0f, depth);
                drawn.transform.localScale = Vector3.one * (size * side);
                color.a *= strength; Paint(drawn, color);
            }
            Put(auraLight, 3.3f * pulse, new Color(0.30f, 0.66f, 1f, 0.75f), 0.0022f);
            Put(auraBack, 2.8f * (0.94f + 0.06f * pulse), new Color(SuperBlue.r, SuperBlue.g, SuperBlue.b, 0.95f), 0.0020f);
            Put(auraStar, 3.6f * pulse, new Color(0.72f, 0.92f, 1f, 0.85f), 0.0018f);
            auraStar.transform.localRotation = Quaternion.Euler(0f, 0f, clock * 95f);
            Put(auraFront, 1.75f * (0.95f + 0.05f * pulse), new Color(0.10f, 0.42f, 1f, 0.55f), 0.0019f);
            auraTimer += dt;
            while (auraTimer >= 0.022f)
            {
                auraTimer -= 0.022f;
                var around = Random.insideUnitCircle.normalized;
                var spark = Add(starSprite, true, (Vector2)centre + around * Random.Range(0.3f, 0.75f) * side, Bright(Random.value < 0.7f ? Cyan : Violet, Random.Range(0.4f, 0.9f)),
                    Random.Range(0.28f, 0.50f) * side, 0.04f * side, Random.Range(0.30f, 0.55f), 2);
                spark.velocity = (around * Random.Range(0.3f, 1.0f) + Vector2.up * Random.Range(0.4f, 1.2f)) * side; spark.drag = 2f; spark.spin = Random.Range(-300f, 300f); spark.twinkle = true; spark.color.a = strength;
            }
        }

        void HideAura()
        {
            if (auraBack != null) auraBack.enabled = auraLight.enabled = auraStar.enabled = auraFront.enabled = false;
        }

        // O foguete grande sumiu por cima: avisa quem lançou (os pequenos voltam em seguida) e apaga as luzes dele.
        void Gone()
        {
            flying = false; arrived = true;
            view.enabled = false;
            view.transform.localPosition = basePosition; view.transform.localRotation = baseRotation; view.transform.localScale = baseScale;
            if (flameOuter != null)
            {
                flameHalo.enabled = flameOuter.enabled = flameInner.enabled = false;
                foreach (var dot in ribbon) dot.enabled = false;
            }
            HideAura();
            var gone = onHit; onHit = null;
            gone?.Invoke();
        }

        // Largada: clarão no chão, anel achatado e um chafariz de faíscas para os lados e para baixo, como rojão saindo.
        void LiftOff()
        {
            var ground = from + Vector2.down * 0.30f * unit;
            var flash = Add(discSprite, true, ground, Bright(Gold, 0.6f), 0.6f * unit, 2.6f * unit, 0.24f, 2);
            flash.fadeFrom = 0f;
            var ring = Add(ringSprite, false, ground, Bright(Gold, 0.2f), 0.3f * unit, 2.2f * unit, 0.34f, -1);
            ring.fadeFrom = 0.1f;
            var puff = Add(ringSprite, true, ground, Bright(Orange, 0.3f), 0.2f * unit, 1.5f * unit, 0.26f, -1);
            puff.fadeFrom = 0.1f;
            for (var i = 0; i < 26; i++)
            {
                // leque aberto para os dois lados, com um pouco para cima
                var angle = (i % 2 == 0 ? Random.Range(-35f, 40f) : Random.Range(140f, 215f));
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector3.right);
                var tint = i % 3 == 0 ? Magic(Random.value) : i % 3 == 1 ? Gold : Orange;
                var streak = Add(blobSprite, false, ground + direction * 0.1f * unit, Bright(tint, 0.1f), Random.Range(0.16f, 0.28f) * unit, 0.03f * unit, Random.Range(0.35f, 0.65f), 1);
                streak.velocity = direction * Random.Range(2.5f, 6.5f) * unit; streak.drag = 4f; streak.gravity = 3f * unit; streak.align = true; streak.stretch = 3f; streak.fadeFrom = 0.4f;
                var star = Add(starSprite, true, ground + direction * 0.1f * unit, Bright(tint, 0.6f), Random.Range(0.30f, 0.55f) * unit, 0.05f * unit, streak.life, 2);
                star.velocity = streak.velocity; star.drag = streak.drag; star.gravity = streak.gravity; star.spin = Random.Range(-240f, 240f); star.twinkle = true; star.fadeFrom = 0.5f;
            }
        }

        Vector2 Sample(float when)
        {
            for (var i = history.Count - 1; i > 0; i--)
            {
                if (history[i - 1].z > when) continue;
                var span = history[i].z - history[i - 1].z;
                return Vector2.Lerp(history[i - 1], history[i], span > 1e-6f ? (when - history[i - 1].z) / span : 0f);
            }
            return history[0];
        }

        void Arrive()
        {
            flying = false; arrived = true;
            view.enabled = false;
            view.transform.localPosition = basePosition; view.transform.localRotation = baseRotation; view.transform.localScale = baseScale;
            EndLantern();
            if (flameOuter != null)
            {
                flameHalo.enabled = flameOuter.enabled = flameInner.enabled = false;
                foreach (var dot in ribbon) dot.enabled = false;
            }
            HideAura();
            if (!lanternArt) Burst(target, flightColor);      // a lanterna não estoura em fogo de artifício: só a peça quebra
            Sound(BurstClip, 1f, 0.06f);
            var hit = onHit; onHit = null;
            hit?.Invoke();
        }

        // Estouro de fogo de artifício, em camadas: clarão e estrela de luz no centro, véu de cor, anéis, uma coroa de raios
        // finos que largam purpurina e terminam num estalo, uma coroa menor por dentro, uma segunda flor atrasada e a
        // purpurina que fica caindo.
        void Burst(Vector2 centre, Color color)
        {
            var flash = Add(discSprite, true, centre, Bright(color, 0.55f), 1.0f * unit, 3.8f * unit, 0.22f, 2);
            flash.fadeFrom = 0f;
            var veil = Add(discSprite, false, centre, new Color(color.r, color.g, color.b, 0.55f), 1.4f * unit, 3.4f * unit, 0.55f, 0);
            veil.fadeFrom = 0.1f;
            // estrela de luz: duas cruzes, uma girando para cada lado
            var flare = Add(starSprite, true, centre, Bright(Gold, 0.75f), 1.4f * unit, 5.2f * unit, 0.36f, 3);
            flare.spin = 70f; flare.fadeFrom = 0.15f;
            var cross = Add(starSprite, true, centre, Bright(color, 0.5f), 1.0f * unit, 3.6f * unit, 0.42f, 3);
            cross.angle = 45f; cross.spin = -90f; cross.fadeFrom = 0.15f;
            var ring = Add(ringSprite, false, centre, Bright(color, 0.2f), 0.5f * unit, 3.8f * unit, 0.42f, 1);
            ring.fadeFrom = 0.15f;
            var gold = Add(ringSprite, true, centre, Bright(Gold, 0.3f), 0.3f * unit, 2.6f * unit, 0.30f, 1);
            gold.fadeFrom = 0.1f;

            var second = Magic(Random.value);
            // coroa de fora: raios finos e compridos, com cabeça de luz, purpurina pelo caminho e estalo no fim
            for (var i = 0; i < BurstRays; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, 360f * (i + Random.Range(-0.25f, 0.25f)) / BurstRays) * Vector3.right);
                var tint = i % 2 == 0 ? color : Gold;
                var speed = Random.Range(BurstSpeed.x, BurstSpeed.y) * unit;
                var ray = Add(blobSprite, false, centre + direction * 0.15f * unit, Bright(tint, 0f), Random.Range(0.12f, 0.16f) * unit, 0.04f * unit, Random.Range(0.60f, 0.90f), 1);
                ray.colorTo = Bright(tint, 0.35f);
                ray.velocity = direction * speed; ray.drag = 4.4f; ray.gravity = 2.4f * unit; ray.align = true; ray.stretch = 7f; ray.fadeFrom = 0.55f;
                var head = Add(starSprite, true, ray.position, Bright(tint, 0.65f), Random.Range(0.40f, 0.56f) * unit, 0.10f * unit, ray.life, 2);
                head.velocity = ray.velocity; head.drag = ray.drag; head.gravity = ray.gravity; head.spin = Random.Range(-240f, 240f); head.twinkle = true; head.fadeFrom = 0.6f;
                head.shedEvery = 0.05f; head.shedTimer = Random.value * 0.05f; head.pop = true; head.shedColor = tint;
            }
            // coroa de dentro: mais curta, em outra cor
            var inner = Mathf.Max(8, BurstRays / 2);
            for (var i = 0; i < inner; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, 360f * (i + 0.5f + Random.Range(-0.2f, 0.2f)) / inner) * Vector3.right);
                var speed = Random.Range(BurstSpeed.x, BurstSpeed.y) * 0.5f * unit;
                var ray = Add(blobSprite, false, centre + direction * 0.1f * unit, Bright(second, 0f), Random.Range(0.10f, 0.14f) * unit, 0.03f * unit, Random.Range(0.45f, 0.70f), 1);
                ray.velocity = direction * speed; ray.drag = 4.4f; ray.gravity = 2.0f * unit; ray.align = true; ray.stretch = 6f; ray.fadeFrom = 0.5f;
                var head = Add(starSprite, true, ray.position, Bright(second, 0.6f), Random.Range(0.30f, 0.42f) * unit, 0.06f * unit, ray.life, 2);
                head.velocity = ray.velocity; head.drag = ray.drag; head.gravity = ray.gravity; head.spin = Random.Range(-240f, 240f); head.twinkle = true; head.fadeFrom = 0.55f;
            }
            // segunda flor, um instante depois: estrelas que abrem devagar
            for (var i = 0; i < 12; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0f, 0f, 30f * i + 15f) * Vector3.right);
                var bloom = Add(starSprite, true, centre + direction * 0.5f * unit, Bright(i % 2 == 0 ? Pink : Cyan, 0.45f), 0.75f * unit, 0.10f * unit, Random.Range(0.45f, 0.60f), 2);
                bloom.age = -0.16f; bloom.velocity = direction * Random.Range(2.4f, 3.2f) * unit; bloom.drag = 3.5f; bloom.gravity = 1.0f * unit;
                bloom.spin = Random.Range(-160f, 160f); bloom.twinkle = true; bloom.fadeFrom = 0.3f;
            }
            // purpurina que fica caindo
            for (var i = 0; i < 26; i++)
            {
                var dust = Add(starSprite, true, centre + Random.insideUnitCircle * 2.1f * unit, Bright(i % 3 == 0 ? color : i % 3 == 1 ? Gold : second, 0.6f),
                    Random.Range(0.22f, 0.44f) * unit, 0.03f * unit, Random.Range(0.55f, 1.0f), 2);
                dust.age = -Random.Range(0.12f, 0.50f); dust.velocity = Vector2.down * Random.Range(0.2f, 0.7f) * unit; dust.gravity = 0.9f * unit;
                dust.spin = Random.Range(-200f, 200f); dust.twinkle = true; dust.fadeFrom = 0.2f;
            }
        }

        // Purpurina que a cabeça de um raio larga pelo caminho.
        void Glitter(Bit from)
        {
            var dust = Add(starSprite, true, from.position + Random.insideUnitCircle * 0.05f * unit, Bright(from.shedColor, Random.Range(0.4f, 0.8f)),
                Random.Range(0.16f, 0.30f) * unit, 0.02f * unit, Random.Range(0.35f, 0.65f), 1);
            dust.velocity = from.velocity * 0.12f + Random.insideUnitCircle * 0.3f * unit; dust.gravity = 1.1f * unit;
            dust.spin = Random.Range(-240f, 240f); dust.twinkle = true; dust.fadeFrom = 0.2f;
        }

        // Estalo no fim de um raio.
        void Pop(Bit from)
        {
            var pop = Add(starSprite, true, from.position, Bright(from.shedColor, 0.7f), 0.20f * unit, 0.75f * unit, 0.20f, 2);
            pop.spin = Random.Range(-120f, 120f); pop.fadeFrom = 0.2f;
        }

        // ---- passo

        void StepBits(float dt)
        {
            for (var i = bits.Count - 1; i >= 0; i--)
            {
                var bit = bits[i];
                if (bit.drawn == null) { bits.RemoveAt(i); continue; }
                bit.age += dt;
                if (bit.age < 0f) continue;      // ainda não acendeu
                var t = Mathf.Clamp01(bit.age / bit.life);
                if (t >= 1f) { if (bit.pop) Pop(bit); Remove(bit.drawn); bits.RemoveAt(i); continue; }
                bit.velocity *= Mathf.Exp(-bit.drag * dt);
                bit.velocity.y -= bit.gravity * dt;
                bit.position += bit.velocity * dt;
                if (bit.shedEvery > 0f && t < 0.75f)
                {
                    bit.shedTimer += dt;
                    while (bit.shedTimer >= bit.shedEvery) { bit.shedTimer -= bit.shedEvery; Glitter(bit); }
                }
                if (bit.align && bit.velocity.sqrMagnitude > 1e-6f) bit.angle = Mathf.Atan2(bit.velocity.y, bit.velocity.x) * Mathf.Rad2Deg;
                else bit.angle += bit.spin * dt;
                var depth = bit.drawn.transform.localPosition.z;
                bit.drawn.transform.localPosition = new Vector3(bit.position.x, bit.position.y, depth);
                bit.drawn.transform.localRotation = Quaternion.Euler(0f, 0f, bit.angle);
                var size = Mathf.Lerp(bit.sizeFrom, bit.sizeTo, 1f - (1f - t) * (1f - t));
                if (bit.twinkle) size *= 0.65f + 0.35f * Mathf.Sin(bit.age * 38f + bit.seed);
                bit.drawn.transform.localScale = new Vector3(size * bit.stretch, size, 1f);
                var color = Color.Lerp(bit.color, bit.colorTo, t);
                color.a *= 1f - Mathf.InverseLerp(bit.fadeFrom, 1f, t);
                Paint(bit.drawn, color);
                if (!bit.drawn.enabled) bit.drawn.enabled = true;
            }
        }

        static void Remove(SpriteRenderer drawn)
        {
            if (drawn == null) return;
            if (Application.isPlaying) Destroy(drawn.gameObject); else DestroyImmediate(drawn.gameObject);
        }

        void LateUpdate()
        {
            var dt = (manual ? manualDt : Time.deltaTime) * Pace; manualDt = 0f;
            clock += dt;
            if (fxRoot != null) StepBits(dt);
            Load();
            if (view == null) view = GetComponent<SpriteRenderer>();
            if (view == null) return;
            if (flying) { StepFlight(dt); return; }
            if (autoDestroy && Finished && Application.isPlaying) { Destroy(gameObject); return; }
            if (!view.enabled || !view.gameObject.activeInHierarchy || !IsRest(view.sprite) || glowShader == null) { HideIdle(); return; }
            EnsureFx();
            StepIdle(dt);
        }

        void ClearFx()
        {
            bits.Clear();
            ember = emberStar = flameOuter = flameInner = flameHalo = auraBack = auraLight = auraStar = auraFront = shadow = null; ribbon = null; wingTrail = null;
            if (fxRoot == null) return;
            if (Application.isPlaying) Destroy(fxRoot.gameObject); else DestroyImmediate(fxRoot.gameObject);
            fxRoot = null;
        }

        void OnDisable()
        {
            if (flying && view != null) { view.transform.localPosition = basePosition; view.transform.localRotation = baseRotation; view.transform.localScale = baseScale; EndLantern(); }
            flying = false;
            ClearFx();
        }

        void OnDestroy() { ClearFx(); }
    }
}
