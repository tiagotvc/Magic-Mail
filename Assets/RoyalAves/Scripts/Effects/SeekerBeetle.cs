// Escaravelho (o seeker novo, arte parada em Art/Specials/plane.png): as asas e a carapaça.
// Parado, a peça é o desenho fechado. Quando acorda (chegada no tabuleiro, um tremor de tempos em tempos, uso e voo),
// o desenho troca para o corpo sem carapaça e entram quatro partes soltas por cima dele
// (Resources/Boosters/Beetle): as duas metades da carapaça, que abrem para os lados, e as duas asas, que crescem a
// partir do ombro e batem rápido. As posições aberta e fechada foram medidas nos mocks da arte (SeekerActiveMock e
// SeekerInactiveMock). É um esqueleto de transformações (cada parte gira em volta do próprio encaixe), sem malha.
// Só visual: não decide nada do jogo.
using System;
using System.Collections.Generic;
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class BeetleSettings
        {
            [Tooltip("Tempo para a carapaça abrir (ou fechar) e as asas saírem.")]
            [Min(0.03f)] public float openSeconds = 0.14f;
            [Tooltip("Quanto a carapaça passa do ponto ao abrir, antes de assentar (0 = sem repique).")]
            [Range(0f, 3f)] public float openOvershoot = 1.4f;
            [Tooltip("Batidas das asas por segundo.")]
            [Min(1f)] public float flapsPerSecond = 8f;
            [Tooltip("Abertura do bater das asas, em graus para cada lado.")]
            [Range(0f, 60f)] public float flapDegrees = 18f;
            [Tooltip("Quanto a carapaça treme junto com as asas, em graus.")]
            [Range(0f, 12f)] public float shellShake = 1.5f;
            [Range(0f, 1f)] public float wingAlpha = 0.95f;
            [Tooltip("Tempo com as asas abertas quando o escaravelho chega no tabuleiro.")]
            [Min(0f)] public float entrySeconds = 0.55f;
            [Tooltip("Tempo do tremor de asas de tempos em tempos, com a peça parada (0 = não treme).")]
            [Min(0f)] public float idleSeconds = 0.5f;
            [Tooltip("Inclinação do escaravelho parado no tabuleiro, em graus (negativo = pende para a direita). No voo quem gira é o voo.")]
            [Range(-30f, 30f)] public float tiltDegrees = -16f;
            [Header("Voo")]
            [Tooltip("No voo o escaravelho aponta a cabeça para onde vai. Tempo que ele leva para virar, em segundos (menor = vira mais seco).")]
            [Range(0.01f, 0.6f)] public float turnSeconds = 0.22f;
            [Tooltip("Velocidade do voo até o alvo, em unidades do mundo por segundo (uma casa tem ~0,82).")]
            [Min(0.5f)] public float flySpeed = 4.2f;
            [Tooltip("Limites do tempo de voo, em segundos (mínimo, máximo).")]
            public Vector2 flySeconds = new Vector2(0.6f, 1.2f);
            [Tooltip("Altura do arco do voo, em fração da distância.")]
            [Range(0f, 1f)] public float flyArc = 0.3f;
            [Header("Poeira mágica (o rastro do voo: micro partículas redondas saindo das asas)")]
            [Range(0, 200)] public int dustCount = 140;
            [Tooltip("Tamanho de cada grão, em casas.")]
            [Range(0.01f, 0.3f)] public float dustSize = 0.115f;
            [Tooltip("Quanto a poeira se espalha para os lados, em casas.")]
            [Range(0f, 1.5f)] public float dustSpread = 0.45f;
            [Tooltip("Quanto tempo cada grão fica no ar, em segundos.")]
            [Min(0.1f)] public float dustSeconds = 0.75f;
            [Tooltip("Quanto sobra da fita de luz do rastro antigo (0 = só poeira).")]
            [Range(0f, 1f)] public float dustRibbon = 0.5f;
            [Tooltip("Largura da fita de luz em relação à do rastro antigo.")]
            [Range(0.05f, 1f)] public float dustRibbonWidth = 0.3f;
            [Tooltip("Clarão em volta do escaravelho durante o voo.")]
            [Range(0f, 1f)] public float dustAura = 0.3f;
            [Tooltip("Quanto sobra das estrelas grandes piscando no rastro (0 = nenhuma).")]
            [Range(0f, 1f)] public float dustStars = 0.45f;
        }

        [Header("Escaravelho (seeker novo)")]
        public BeetleSettings beetle = new BeetleSettings();
    }

    public sealed class SeekerBeetle : MonoBehaviour
    {
        // As partes são exportadas a 60% da arte original; a arte parada (plane.png) é o mock de 828 px de altura reduzido
        // para 400 px. Com esta escala as partes caem no mesmo tamanho que ela.
        // RestPixelsPerUnit define o tamanho do escaravelho no tabuleiro, parado ou de asas abertas: se a arte parada vier
        // com outro "Pixels Per Unit", o Sized() abaixo troca por uma cópia nesta escala (senão ele crescia só ao abrir).
        const float RestPixelsPerUnit = 165f;
        const float PixelsPerUnit = RestPixelsPerUnit * 0.6f / (400f / 828f);
        // As posições abaixo foram medidas com a arte a 128 px por unidade; Units converte para o tamanho atual.
        const float Units = 128f / RestPixelsPerUnit;
        // O corpo não está no meio da imagem dele (fica 19 px da arte de 60% para a direita): o lado esquerdo espelha em
        // volta deste eixo, não do zero (senão a carapaça esquerda abre mais longe que a direita).
        const float BodyAxis = 19f / (128f * 0.6f / (400f / 828f));
        // Posições medidas nos mocks, em unidades do desenho a partir do centro (x para a direita, y para cima). Lado direito;
        // o esquerdo é espelhado, menos a asa, que na arte é um pouco diferente.
        static readonly Vector2 ShellClosed = new Vector2(0.321f, -0.276f), ShellOpen = new Vector2(0.6945f, -0.2717f);
        const float ShellOpenDegrees = 36f;
        static readonly Vector2 WingRight = new Vector2(1.304f, 0.097f), WingLeft = new Vector2(-1.330f, -0.032f);
        static readonly Vector2 WingRoot = new Vector2(0.45f, 0.2f);           // o ombro: a asa gira e cresce a partir daqui
        // Centro do desenho, em pixels a partir do meio da imagem (x para a direita, y para cima), medido nas artes: o
        // escaravelho gira e fica na casa em volta do centro do desenho, não do meio da imagem.
        static readonly Vector2 RestCenterPixels = new Vector2(15.5f, 14.5f);      // plane.png (432 px)
        static readonly Vector2 BodyCenterPixels = new Vector2(18.5f, 18f);        // Beetle/base.png (411 x 497 px)
        // As partes foram medidas com o corpo centrado na imagem; com o pivô no centro do desenho, elas andam o mesmo tanto.
        static Vector2 BodyShift => BodyCenterPixels / PixelsPerUnit;

        /// Ajustes do escaravelho (o voo usa estes, não os do pião).
        public static PowerUpVfxPlayer.BeetleSettings Tuning => Firework ? FireworkTuning : RocketMode && HasBat ? RocketTuning : Settings;

        // ---- Fogo de artifício (FireworkRocket): o seeker novo, o mesmo da janela de preview.
        // No jogo o motor continua decidindo alvo, caminho lógico e a hora do impacto. O que se vê é outro objeto: quando o
        // voo do motor começa, o desenho da peça some e um foguete solto faz o voo do FireworkRocket (acende, sobe, some por
        // cima, volta pelo lado e estoura no alvo), durando o mesmo tempo do voo do motor. Com carga (line cleaner, bomba) o
        // voo do motor fica como está e ganha o redemoinho de vento e fogo (ComboWhirl). Giro + giro: PowerUpMerge faz a
        // carga azul e a subida, e cada um dos três voos do grupo vira um foguete pequeno voltando pelo lado.
        /// false = volta para o foguete antigo (folha de quadros).
        public static bool FireworkMode = true;
        /// Largura do quadro da arte do fogo de artifício, em unidades do desenho da peça. No jogo: 2,4 passava da casa e
        /// 1,45 ficava com dois terços dela; 2,05 deixa o foguete com quase a altura da casa.
        public static float FireworkSize = 2.05f;
        /// Giro + giro: tamanho dos foguetes pequenos em relação ao normal, e o tamanho do fogo e do estouro deles.
        public static float FireworkSmallScale = 0.62f, FireworkSmallCell = 0.72f;
        /// true = o seeker do jogo é o fogo de artifício (a arte existe e o jogo está rodando).
        public static bool Firework => FireworkMode && Application.isPlaying && FireworkRocket.HasArt;
        static PowerUpVfxPlayer.BeetleSettings fireworkTuning;
        static PowerUpVfxPlayer.BeetleSettings FireworkTuning
        {
            get
            {
                if (fireworkTuning == null) fireworkTuning = new PowerUpVfxPlayer.BeetleSettings();
                // o voo do motor dura o mesmo que o voo do foguete, para o impacto cair junto com o estouro
                fireworkTuning.flySpeed = RocketSpeed; fireworkTuning.flyArc = RocketArc; fireworkTuning.flySeconds = Vector2.one * FireworkRocket.FlightSeconds;
                return fireworkTuning;
            }
        }
        FireworkRocket flightRocket; ComboWhirl whirl;
        /// Seeker luck: voo extra que sai do ponto da divisão (lado e tamanho da curva; 0 = voo normal). Zera ao desligar.
        [System.NonSerialized] public float SplitSide, SplitSwerve;
        bool cargoFlight, hidMain, comboHidden;
        int cargoArt = -1;      // 0 = line, 1 = bomba: o combo vira o personagem próprio (FireworkRocket.CargoBoardSprite)
        readonly List<Renderer> hiddenParts = new List<Renderer>();
        static readonly List<Renderer> partScratch = new List<Renderer>();
        static readonly List<AudioSource> audioScratch = new List<AudioSource>();

        void StepFirework(bool flying, float dt)
        {
            var art = FireworkRocket.BoardSprite(FireworkSize, SeekerLuck.IsLucky(this));
            if (art != null && main.sprite != art) SetMain(art);      // o jogo pode ter devolvido o desenho original
            VisualPosition = main.transform.position;
            if (!flying)
            {
                if (wasFlying) EndFireworkFlight();
                wasFlying = false;
                main.transform.localRotation = Quaternion.identity;
                if (comboHidden) HideDrawing();
                return;
            }
            if (fly == null) fly = GetComponent<MarmaladeFly>();
            var at = main.transform.position;
            if (!wasFlying)
            {
                wasFlying = true; launched = false; lastBase = at; restScale = main.transform.localScale;
                cargoFlight = fly != null && (fly.nextItemType == ItemsTypes.PACKAGE || fly.nextItemType == ItemsTypes.HORIZONTAL_STRIPED || fly.nextItemType == ItemsTypes.VERTICAL_STRIPED);
                cargoArt = cargoFlight && FireworkRocket.HasCargoArt(fly.nextItemType == ItemsTypes.PACKAGE) ? (fly.nextItemType == ItemsTypes.PACKAGE ? 1 : 0) : -1;
                if (cargoArt >= 0) cargoFlight = false;      // voa como o seeker normal, com a arte do combo
                if (cargoFlight)
                {
                    whirl = ComboWhirl.Begin(transform, PowerUpVfx.Cell, main.sortingLayerID, main.sortingOrder + 5);
                    BoosterSounds.Play(BoosterSounds.ComboWhirl);
                }
            }
            // o som de helicóptero do voo antigo não combina com foguete: fica mudo
            GetComponents(audioScratch);
            foreach (var source in audioScratch) { source.mute = true; if (source.isPlaying) source.Stop(); }
            var moving = dt > 0f && (at - lastBase).magnitude / dt > 0.5f; lastBase = at;
            if (cargoFlight)
            {
                // voa girando com a carga, no caminho do motor; só não cresce (o voo do motor aumenta a peça em 50%)
                if (main.transform.localScale.x > restScale.x) main.transform.localScale = new Vector3(restScale.x, restScale.y, main.transform.localScale.z);
                return;
            }
            var group = fly != null && fly.IsCombinedPropeller;
            if (!launched && moving && FlightTarget != null) { launched = true; flightRocket = SpawnRocket(at, group, false, null); }
            if (flightRocket != null && FlightTarget != null) flightRocket.Aim(FlightTarget.Value);
            if (launched || group) HideDrawing();
        }

        // Some com o desenho da peça (e o que estiver pendurado nele) enquanto o foguete solto voa.
        void HideDrawing()
        {
            if (main.enabled) main.enabled = false;
            hidMain = true;
            GetComponentsInChildren(false, partScratch);
            foreach (var part in partScratch)
                if (part != null && part != main && part.enabled) { part.enabled = false; hiddenParts.Add(part); }
        }

        FireworkRocket SpawnRocket(Vector3 at, bool small, bool super, Action onGone)
        {
            var art = cargoArt >= 0 && !small && !super ? FireworkRocket.CargoBoardSprite(FireworkSize, cargoArt == 1) : FireworkRocket.BoardSprite(FireworkSize, SeekerLuck.IsLucky(this));
            if (art == null) return null;
            var holder = new GameObject(super ? "Fogo de artifício (carga)" : "Fogo de artifício (voo)") { hideFlags = HideFlags.DontSave };
            holder.layer = gameObject.layer;
            var parent = main.transform.parent;
            var size = parent != null ? parent.lossyScale : Vector3.one;
            var k = small ? FireworkSmallScale : 1f;
            holder.transform.position = at;
            holder.transform.localScale = new Vector3(Mathf.Abs(size.x) * k, Mathf.Abs(size.y) * k, 1f);
            var drawn = holder.AddComponent<SpriteRenderer>();
            drawn.sprite = art; drawn.sharedMaterial = main.sharedMaterial;
            drawn.sortingLayerName = PowerUpEffectOrder.SortingLayer; drawn.sortingOrder = PowerUpEffectOrder.Value + 3;
            var cell = PowerUpVfx.Cell; var board = PowerUpVfx.BoardRect(at);
            if (super) FireworkRocket.LaunchSuper(holder.transform, cell, board, onGone);
            else
            {
                var target = FlightTarget != null ? FlightTarget.Value : at;
                var color = fly != null && fly.TargetItem is Item hit && hit != null ? PieceColors.Of(hit) : Color.clear;
                if (color.a <= 0.01f) color = new Color(1f, 0.78f, 0.20f);      // alvo sem cor (bloco, obstáculo): dourado
                var left = PowerUpVfx.SeekerFlightLeft(target);
                if (small) FireworkRocket.Return(holder.transform, target, color, cell * FireworkSmallCell, board, null, 0f, left > 0f ? left : 0.6f);
                else if (SplitSide != 0f)
                {
                    // seeker luck: este voo nasce do ponto onde o primeiro se dividiu, no tamanho normal, e segue por uma curva própria
                    FireworkRocket.NextSide = SplitSide; FireworkRocket.NextSwerve = SplitSwerve;
                    FireworkRocket.Return(holder.transform, target, color, cell, board, null, 0f, left > 0f ? left : 0.6f);
                }
                else FireworkRocket.Launch(holder.transform, target, color, cell, board, null, left);
            }
            var rocket = holder.GetComponent<FireworkRocket>();
            if (rocket == null || !rocket.IsFlying) { Destroy(holder); return null; }
            rocket.Owner = this;
            rocket.DestroyWhenDone();
            return rocket;
        }

        void EndFireworkFlight()
        {
            if (flightRocket != null) { flightRocket.FinishNow(); flightRocket = null; }      // o jogo acertou: estoura agora
            if (whirl != null) { whirl.End(); whirl = null; }
            foreach (var part in hiddenParts) if (part != null) part.enabled = true;
            hiddenParts.Clear();
            if (hidMain && main != null) main.enabled = true;
            hidMain = false; comboHidden = false; launched = false; cargoFlight = false; cargoArt = -1;
        }

        /// Giro + giro, depois da junção: um foguete solto cresce com a aura azul, sobe reto e some por cima; onGone avisa
        /// quando ele sumiu. false = sem fogo de artifício (o jogo segue como antes).
        public bool LaunchSuper(Vector3 at, Action onGone)
        {
            if (!Firework) return false;
            if (main == null) main = GetComponent<SpriteRenderer>();
            if (main == null) return false;
            at.z = main.transform.position.z;
            return SpawnRocket(at, false, true, onGone) != null;
        }

        /// Esconde o desenho da peça até ela sair do tabuleiro (o foguete da combinação já está no lugar dela).
        public void HideForCombo()
        {
            if (!Firework) return;
            if (main == null) main = GetComponent<SpriteRenderer>();
            if (main == null) return;
            comboHidden = true;
            HideDrawing();
        }

        /// Voo do foguete: velocidade (unidades por segundo), tempo mínimo e máximo do voo e altura do arco (fração da distância).
        public static float RocketSpeed = 6.5f, RocketArc = 0.2f;
        public static Vector2 RocketFlySeconds = new Vector2(0.75f, 1.15f);
        /// Tempo para o bico alinhar com o rumo do voo, e tremida na contagem antes de sair (graus).
        public static float RocketTurnSeconds = 0.05f, RocketShakeDegrees = 4f;
        /// Tamanho do foguete na casa (1 = o tamanho que o morcego tinha) e escala máxima durante o voo (o voo do jogo
        /// aumenta a peça em 50%, o que para o foguete fica grande demais).
        public static float RocketScale = 0.54f, RocketFlightScale = 1f;
        /// Piruetas no voo: quantas voltas (loops) ele dá entre a saída e o alvo (0 = voa direto) e o raio de cada volta,
        /// em fração da distância do voo (acima de 0,08 a volta fecha; abaixo vira só uma onda).
        public static int RocketLoops = 2;
        public static float RocketLoopSize = 0.12f;
        /// Rastro mágico (fita dourada e magenta, estrelas e poeira) em vez do rastro de fogo e fumaça.
        public static bool RocketMagicTrail = true;
        /// Rastro de fogo dourado (tem prioridade sobre os outros dois): fita larga branca/dourada/laranja que fica desenhada
        /// pelos laços do voo, com fumaça clara e faíscas douradas. RocketGoldenSeconds = por quanto tempo a fita fica no ar;
        /// RocketGoldenWidth = largura da fita em relação ao rastro comum.
        public static bool RocketGoldenTrail = true;
        public static float RocketGoldenSeconds = 0.95f, RocketGoldenWidth = 1.15f;
        /// Para onde o foguete está voando (o jogo preenche com o alvo do voo; a janela de preview, com o destino do teste).
        public Vector3? FlightTarget;
        /// Onde o foguete está desenhado neste quadro (com a pirueta); o rastro segue este ponto.
        public Vector3 VisualPosition { get; private set; }
        Vector3 lastBase, appliedAt, loopStart, restScale = Vector3.one;

        // Desvio da pirueta: uma volta de círculo somada ao caminho do voo (trocoide). Vale zero na saída e na chegada,
        // então o voo do jogo (que decide o caminho e a hora do impacto) não muda; as voltas penduram para baixo do caminho.
        Vector3 LoopOffset(Vector3 basePos)
        {
            if (RocketLoops <= 0 || FlightTarget == null || !launched) return Vector3.zero;
            var line = FlightTarget.Value - loopStart; line.z = 0f;
            var distance = line.magnitude;
            if (distance < 0.3f) return Vector3.zero;
            var along = line / distance;
            var side = new Vector3(-along.y, along.x, 0f); if (side.y > 0f) side = -side;
            var u = Mathf.Clamp01(Vector3.Dot(basePos - loopStart, along) / distance);
            var phase = u * RocketLoops * Mathf.PI * 2f;
            return (along * Mathf.Sin(phase) + side * (1f - Mathf.Cos(phase))) * (distance * RocketLoopSize);
        }
        static PowerUpVfxPlayer.BeetleSettings rocketTuning;
        static PowerUpVfxPlayer.BeetleSettings RocketTuning
        {
            get
            {
                if (rocketTuning == null) rocketTuning = new PowerUpVfxPlayer.BeetleSettings();
                rocketTuning.flySpeed = RocketSpeed; rocketTuning.flyArc = RocketArc; rocketTuning.flySeconds = RocketFlySeconds;
                return rocketTuning;
            }
        }
        /// Para onde o bico aponta no quadro, em graus (o contrário de onde o fogo sai).
        static float RocketNoseDegrees => Mathf.Atan2(-RocketFlameDirection.y, -RocketFlameDirection.x) * Mathf.Rad2Deg;
        bool launched; float flightAge;

        static Sprite body, wingRight, wingLeft, shellRight, shellLeft;

        // ---- Morcego (seeker final, render do modelo 3D): uma folha de quadros em Resources/Boosters/SeekerBat/frames.
        // Quadro 0 = parado, meio de lado, asas encolhidas; 1 a 4 = vira de frente abrindo as asas; 5 a 14 = um ciclo
        // do bater de asas, de frente, cada quadro com a asa borrada ao longo de meia batida (leque, como um pomo de ouro). Quando a folha existe, ela substitui o escaravelho (sem partes soltas).
        const int BatCell = 384, BatColumns = 4, BatTurnFrames = 5, BatFlapFrames = 10;
        // Diâmetro do corpo (a esfera) em unidades do desenho; no quadro ele ocupa metade da largura.
        const float BatBodyUnits = 2.6f, BatBodyInFrame = 0.5f;
        // O centro do corpo fica um pouco abaixo do meio do quadro (as asas ocupam a parte de cima).
        const float BatPivotY = 0.475f;
        /// Tempo para virar de frente (ou voltar a ficar de lado), em segundos.
        public static float BatTurnSeconds = 0.16f;
        /// Batidas de asa por segundo.
        public static float BatFlapsPerSecond = 30f;
        /// Tremida do corpo enquanto voa, como um pomo de ouro: graus para cada lado e vezes por segundo.
        public static float BatWobbleDegrees = 3.5f, BatWobbleHz = 7f;
        /// Quanto o morcego se inclina para o lado em que voa, em graus (0 = voa sempre em pé).
        public static float BatLeanDegrees = 12f;
        /// true = a folha de quadros é o FOGUETE (na diagonal, bico para cima à direita): sem vento de asa nem tremida,
        /// e com o fogo de propulsão saindo do bocal.
        public static bool RocketMode = true;
        /// Onde fica o bocal no quadro (0..1, a partir do canto de baixo à esquerda) e para onde o fogo sai.
        public static Vector2 RocketNozzle = new Vector2(0.32f, 0.225f), RocketFlameDirection = new Vector2(-0.56f, -0.83f);
        /// Fogo de propulsão: comprimento parado e voando, e largura, em frações do quadro; 0 no comprimento = sem fogo.
        public static float RocketFlameIdle = 0.13f, RocketFlameFlying = 0.36f, RocketFlameWidth = 0.1f;
        static Sprite[] bat;
        static bool batLoaded;
        float lean, flapFrom; bool flapping;

        /// true = a folha do morcego está no projeto.
        public static bool HasBat
        {
            get
            {
                if (!batLoaded || (bat != null && bat[0] == null))
                {
                    batLoaded = true; bat = null;
                    var texture = Resources.Load<Texture2D>("Boosters/SeekerBat/frames");
                    int count = BatTurnFrames + BatFlapFrames;
                    if (texture != null && texture.width >= BatCell * BatColumns && texture.height >= BatCell * ((count + BatColumns - 1) / BatColumns))
                    {
                        texture.wrapMode = TextureWrapMode.Clamp;
                        float pixelsPerUnit = BatCell * BatBodyInFrame / BatBodyUnits / (RocketMode ? Mathf.Max(0.1f, RocketScale) : 1f);
                        bat = new Sprite[count];
                        for (int i = 0; i < count; i++)
                        {
                            // quadro 0 no canto de cima, à esquerda; segue por linhas
                            var rect = new Rect(i % BatColumns * BatCell, texture.height - (i / BatColumns + 1) * BatCell, BatCell, BatCell);
                            bat[i] = Sprite.Create(texture, rect, new Vector2(0.5f, BatPivotY), pixelsPerUnit, 0, SpriteMeshType.FullRect);
                            bat[i].name = "SeekerBat" + i; bat[i].hideFlags = HideFlags.HideAndDontSave;
                        }
                    }
                }
                return bat != null;
            }
        }

        static bool IsBat(Sprite sprite) => bat != null && sprite != null && Array.IndexOf(bat, sprite) >= 0;

        void StepBat(bool flying, float dt)
        {
            VisualPosition = main.transform.position;
            if (flying && !wasFlying) restScale = main.transform.localScale;      // tamanho antes de sair voando
            if (!flying || (RocketMode && !main.enabled)) { main.transform.localRotation = Quaternion.identity; lean = 0f; headingSpeed = 0f; }
            else if (RocketMode)
            {
                // foguete: na contagem (ainda parado) vira o bico para cima e treme; depois voa em piruetas, com o bico
                // seguindo o rumo. A posição que o voo do jogo decide é a base; a pirueta é somada por cima a cada quadro.
                var nose = RocketNoseDegrees;
                var current = main.transform.position;
                var basePos = wasFlying && current == appliedAt ? lastBase : current;      // ninguém moveu: a base é a de antes
                if (!wasFlying) { lastAt = basePos; lastBase = basePos; heading = nose; headingSpeed = 0f; launched = false; flightAge = 0f; }
                flightAge += dt;
                if (!launched && dt > 0f && (basePos - lastBase).magnitude / dt > 0.5f) { launched = true; loopStart = lastBase; }
                lastBase = basePos;
                var at = basePos + LoopOffset(basePos);
                main.transform.position = at; appliedAt = main.transform.position;
                VisualPosition = at;
                var step = at - lastAt; step.z = 0f;
                var target = launched ? heading : 90f;
                if (launched && dt > 0f && step.magnitude / dt > 0.5f) target = Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg;
                if (dt > 0f) heading = Mathf.SmoothDampAngle(heading, target, ref headingSpeed, launched ? RocketTurnSeconds : 0.09f, Mathf.Infinity, dt);
                var shake = launched ? 0f : RocketShakeDegrees * Mathf.Sin(Now * 70f) * Mathf.Clamp01(flightAge / 0.2f);
                main.transform.rotation = Quaternion.Euler(0f, 0f, heading - nose + shake);
                lastAt = at;
            }
            else
            {
                // voa de frente, em pé; só pende um pouco para o lado em que está indo
                var at = main.transform.position;
                if (!wasFlying) lastAt = at;
                if (dt > 0f)
                {
                    var target = Mathf.Clamp(-(at.x - lastAt.x) / dt * 4f, -BatLeanDegrees, BatLeanDegrees);
                    lean = Mathf.SmoothDampAngle(lean, target, ref headingSpeed, Settings.turnSeconds, Mathf.Infinity, dt);
                }
                main.transform.rotation = Quaternion.Euler(0f, 0f, lean + (RocketMode ? 0f : BatWobbleDegrees) * Mathf.Sin(Now * BatWobbleHz * Mathf.PI * 2f));
                lastAt = at;
            }
            // o voo do jogo cresce a peça para 1,5; o foguete (sozinho ou com carga) fica do tamanho que tinha parado
            if (flying && RocketMode && main.transform.localScale.x > restScale.x * RocketFlightScale)
                main.transform.localScale = new Vector3(restScale.x * RocketFlightScale, restScale.y * RocketFlightScale, main.transform.localScale.z);
            wasFlying = flying;
            var awake = flying || Now < openUntil;
            open = Mathf.MoveTowards(open, awake ? 1f : 0f, dt / Mathf.Max(0.03f, BatTurnSeconds));
            Sprite frame;
            if (open < 1f) { flapping = false; frame = bat[Mathf.Min(BatTurnFrames - 1, Mathf.FloorToInt(open * BatTurnFrames))]; }
            else
            {
                if (!flapping) { flapping = true; flapFrom = Now; }
                frame = bat[BatTurnFrames + (int)Mathf.Repeat(Mathf.Floor((Now - flapFrom) * BatFlapsPerSecond * BatFlapFrames), BatFlapFrames)];
            }
            if (main.sprite != frame) SetMain(frame);
            StepGusts(flapping && !RocketMode, dt);
            StepFlame(flying, dt);
        }

        // ---- Fogo de propulsão do foguete: três línguas (laranja, amarela, miolo claro) saindo do bocal, tremendo.
        static Sprite flameSprite;
        readonly SpriteRenderer[] flames = new SpriteRenderer[3];
        float thrust;

        static Sprite FlameSprite
        {
            get
            {
                if (flameSprite != null) return flameSprite;
                const int w = 64, h = 128;
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color[w * h];
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        // gota: larga logo depois da base, afinando até a ponta
                        var v = (y + 0.5f) / h; var u = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                        var width = Mathf.Min(1f, v / 0.14f + 0.35f) * Mathf.Pow(1f - v, 0.75f);
                        var across = Mathf.Clamp01(1f - u / Mathf.Max(0.02f, width));
                        pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Pow(across, 1.4f) * Mathf.Pow(1f - v, 0.4f) * 1.3f));
                    }
                texture.SetPixels(pixels); texture.Apply();
                flameSprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), h, 0, SpriteMeshType.FullRect);
                flameSprite.hideFlags = HideFlags.HideAndDontSave;
                return flameSprite;
            }
        }

        void StepFlame(bool flying, float dt)
        {
            var on = RocketMode && RocketFlameIdle > 0f && main != null && main.enabled;
            thrust = Mathf.MoveTowards(thrust, flying ? 1f : 0f, dt / 0.15f);
            var frame = BatBodyUnits / BatBodyInFrame * (RocketMode ? Mathf.Max(0.1f, RocketScale) : 1f);        // lado do quadro, nas unidades do desenho
            var direction = RocketFlameDirection.normalized;
            var degrees = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            var basePoint = new Vector3((RocketNozzle.x - 0.5f) * frame, (RocketNozzle.y - BatPivotY) * frame, 0.0005f);
            for (var i = 0; i < flames.Length; i++)
            {
                if (flames[i] == null)
                {
                    if (!on) continue;
                    var go = new GameObject("Fogo do foguete " + (i + 1)) { hideFlags = HideFlags.DontSave };
                    go.layer = gameObject.layer;
                    go.transform.SetParent(main.transform, false);
                    flames[i] = go.AddComponent<SpriteRenderer>();
                    flames[i].sprite = FlameSprite;
                    if (materialFor != null) flames[i].sharedMaterial = materialFor(FlameSprite);
                }
                var flame = flames[i];
                flame.enabled = on;
                if (!on) continue;
                var flicker = 0.86f + 0.1f * Mathf.Sin(Now * (41f + 9f * i) + i * 1.7f) + 0.07f * Mathf.Sin(Now * (23f + 5f * i) + i);
                var length = Mathf.Lerp(RocketFlameIdle, RocketFlameFlying, thrust) * frame * flicker * (i == 0 ? 1f : i == 1 ? 0.72f : 0.44f);
                var width = RocketFlameWidth * frame * (i == 0 ? 1f : i == 1 ? 0.68f : 0.4f) * (0.94f + 0.06f * Mathf.Sin(Now * 31f + i * 2.3f));
                flame.transform.localPosition = basePoint;
                flame.transform.localRotation = Quaternion.Euler(0f, 0f, degrees + 3f * Mathf.Sin(Now * 17f + i));
                flame.transform.localScale = new Vector3(width / 0.5f, length, 1f);
                var color = i == 0 ? new Color(1f, 0.42f, 0.06f) : i == 1 ? new Color(1f, 0.8f, 0.22f) : new Color(1f, 0.98f, 0.86f);
                color.a = main.color.a * (i == 0 ? 0.85f : 1f); flame.color = color;
                flame.sortingLayerID = main.sortingLayerID; flame.sortingOrder = main.sortingOrder - 1;
                flame.maskInteraction = main.maskInteraction;
            }
        }

        // ---- Vento das asas: riscos claros saindo de cada asa para fora e para baixo enquanto elas batem.
        /// Quantos riscos de vento (metade em cada asa); 0 = sem vento.
        public static int BatGusts = 10;
        /// Força do vento das asas (0 = invisível).
        public static float BatGustAlpha = 0.75f;
        static Sprite gustSprite;
        SpriteRenderer[] gusts = new SpriteRenderer[0];
        float gustLevel;

        static Sprite GustSprite
        {
            get
            {
                if (gustSprite != null) return gustSprite;
                const int w = 96, h = 24;
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color[w * h];
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        // risco afinado nas duas pontas, mais cheio perto da frente
                        var u = (x + 0.5f) / w; var v = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                        var body = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f));
                        var across = Mathf.Clamp01(1f - v / Mathf.Max(0.05f, body));
                        pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(body * across * across));
                    }
                texture.SetPixels(pixels); texture.Apply();
                gustSprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w, 0, SpriteMeshType.FullRect);
                gustSprite.hideFlags = HideFlags.HideAndDontSave;
                return gustSprite;
            }
        }

        static float GustHash(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        void StepGusts(bool on, float dt)
        {
            gustLevel = Mathf.MoveTowards(gustLevel, on ? 1f : 0f, dt / 0.12f);
            if (gusts.Length != BatGusts)
            {
                foreach (var old in gusts) if (old != null) { if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject); }
                gusts = new SpriteRenderer[Mathf.Max(0, BatGusts)];
                for (var i = 0; i < gusts.Length; i++)
                {
                    var go = new GameObject("Vento da asa " + (i + 1)) { hideFlags = HideFlags.DontSave };
                    go.layer = gameObject.layer;
                    go.transform.SetParent(transform, false);
                    gusts[i] = go.AddComponent<SpriteRenderer>();
                    gusts[i].sprite = GustSprite;
                    if (materialFor != null) gusts[i].sharedMaterial = materialFor(GustSprite);
                }
            }
            var frame = BatBodyUnits / BatBodyInFrame * (RocketMode ? Mathf.Max(0.1f, RocketScale) : 1f);        // lado do quadro, nas unidades do desenho
            for (var i = 0; i < gusts.Length; i++)
            {
                var gust = gusts[i];
                if (gust == null) continue;
                if (gustLevel <= 0.001f || BatGustAlpha <= 0f) { gust.enabled = false; continue; }
                var side = i % 2 == 0 ? -1f : 1f;
                var life = 0.2f + 0.14f * GustHash(i, 1);
                var at = Now / life + GustHash(i, 2);
                var u = at - Mathf.Floor(at); var round = Mathf.FloorToInt(at);
                // nasce na asa e é jogado para fora e para baixo, fazendo uma curva
                var angle = (15f + 60f * GustHash(i, round * 3 + 4) + 35f * u) * Mathf.Deg2Rad;
                var direction = new Vector3(side * Mathf.Cos(angle), -Mathf.Sin(angle), 0f);
                var root = new Vector3(side * (0.24f + 0.07f * GustHash(i, round * 5 + 6)) * frame, (0.2f + 0.08f * GustHash(i, round * 7 + 8)) * frame, 0f);
                var reach = (0.05f + 0.2f * u) * frame;
                var position = root + direction * reach; position.z = 0.0005f;
                gust.enabled = true;
                gust.transform.localPosition = position;
                gust.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                gust.transform.localScale = new Vector3((0.1f + 0.1f * GustHash(i, 9)) * frame * (0.6f + 0.6f * u), 0.16f * frame * (1f - 0.5f * u), 1f);
                gust.color = new Color(1f, 1f, 1f, Mathf.Clamp01(BatGustAlpha * gustLevel * Mathf.Sin(Mathf.PI * u)));
                gust.sortingLayerID = main.sortingLayerID; gust.sortingOrder = main.sortingOrder - 1;
                gust.maskInteraction = main.maskInteraction;
            }
        }
        static bool loaded;
        static PowerUpVfxPlayer.BeetleSettings fallback;

        SpriteRenderer main;
        Sprite rest;
        MarmaladeFly fly;
        readonly SpriteRenderer[] parts = new SpriteRenderer[4];              // asa dir, asa esq, carapaça dir, carapaça esq
        float open, openUntil, manualNow, heading, headingSpeed;
        Vector3 lastAt; bool wasFlying;
        bool manual;
        Func<Sprite, Material> materialFor;       // só no preview, que desenha com um material por textura

        float Now => manual ? manualNow : Time.time;

        static Sprite Load(string name, Vector2 centerPixels = default)
        {
            var texture = Resources.Load<Texture2D>("Boosters/Beetle/" + name);
            if (texture == null) return null;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pivot = new Vector2(0.5f + centerPixels.x / texture.width, 0.5f + centerPixels.y / texture.height);
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static readonly Dictionary<Sprite, Sprite> sized = new Dictionary<Sprite, Sprite>();

        /// O desenho parado na mesma escala das partes (o mesmo desenho, se já estiver nela).
        static Sprite Sized(Sprite sprite)
        {
            if (sprite == null || sprite == body || sprite.texture == null || Mathf.Abs(sprite.pixelsPerUnit - RestPixelsPerUnit) < 0.5f) return sprite;
            if (sized.TryGetValue(sprite, out var fit) && fit != null) return fit;
            var rect = sprite.rect;
            // pivô no centro do desenho (a arte parada tem o desenho fora do meio da imagem)
            var pivot = new Vector2((sprite.pivot.x + RestCenterPixels.x) / rect.width, (sprite.pivot.y + RestCenterPixels.y) / rect.height);
            fit = Sprite.Create(sprite.texture, rect, pivot, RestPixelsPerUnit, 0, SpriteMeshType.FullRect);
            fit.name = sprite.name; fit.hideFlags = HideFlags.HideAndDontSave;
            sized[sprite] = fit;
            return fit;
        }

        /// false = as partes do escaravelho não estão no projeto (aí o seeker fica só com o desenho parado).
        public static bool HasArt
        {
            get
            {
                if (!loaded || body == null)
                {
                    body = Load("base", BodyCenterPixels); wingRight = Load("wing_right"); wingLeft = Load("wing_left"); shellRight = Load("shell_right"); shellLeft = Load("shell_left");
                    loaded = true;
                }
                return body != null && wingRight != null && wingLeft != null && shellRight != null && shellLeft != null;
            }
        }

        static PowerUpVfxPlayer.BeetleSettings Settings =>
            PowerUpVfx.IsAvailable ? PowerUpVfx.Player.beetle : fallback ?? (fallback = new PowerUpVfxPlayer.BeetleSettings());

        public static SeekerBeetle Get(SpriteRenderer main)
        {
            if (main == null || !(Firework || HasBat || HasArt) || SeekerHeli.HasArt) return null;      // o seeker com hélice substitui o escaravelho
            var beetle = main.GetComponent<SeekerBeetle>();
            if (beetle == null) beetle = main.gameObject.AddComponent<SeekerBeetle>();
            beetle.main = main;
            if (Firework)
            {
                var art = FireworkRocket.BoardSprite(FireworkSize, SeekerLuck.IsLucky(main));
                if (art != null && main.sprite != art) beetle.SetMain(art);
                FireworkRocket.Attach(main);      // pavio aceso enquanto está parado
                CosmicOrbLightning.AttachRocket(main);      // raios dourados de energia correndo pelo corpo
                return beetle;
            }
            if (HasBat) { if (!IsBat(main.sprite)) beetle.SetMain(bat[0]); return beetle; }
            if (main.sprite != null && main.sprite != body)
            {
                beetle.rest = Sized(main.sprite);
                if (beetle.rest != main.sprite) beetle.SetMain(beetle.rest);
            }
            return beetle;
        }

        /// Liga o escaravelho em todas as cópias do seeker de uma peça.
        public static void Attach(ItemMarmalade item)
        {
            if (item == null || item.marmalades == null) return;
            SeekerLuck.Attach(item);      // sorteia a versão luck antes de montar o desenho
            foreach (var copy in item.marmalades)
                if (copy != null) Get(copy.GetComponent<SpriteRenderer>());
        }

        /// Para as janelas de preview: liga o escaravelho num desenho solto. Quem chama ManualStep a cada quadro é a janela.
        public static SeekerBeetle Preview(SpriteRenderer main, Func<Sprite, Material> materialFor, float now)
        {
            var beetle = Get(main);
            if (beetle == null) return null;
            beetle.manual = true; beetle.materialFor = materialFor; beetle.manualNow = now;
            return beetle;
        }

        public void ManualStep(bool flying, float dt, float now)
        {
            if (!manual) return;
            manualNow = now;
            Step(flying, dt);
        }

        public static bool On(Component owner) => owner != null && owner.GetComponent<SeekerBeetle>() != null;

        /// Abre a carapaça e bate as asas por "seconds" (chegada no tabuleiro, tremor de tempos em tempos).
        public void Flutter(float seconds)
        {
            openUntil = Mathf.Max(openUntil, Now + Mathf.Max(0f, seconds));
        }

        public void PlayEntry() => Flutter(Settings.entrySeconds);

        public float IdleSeconds => Settings.idleSeconds;

        SpriteRenderer Part(int index, Sprite sprite, string label)
        {
            var part = parts[index];
            if (part != null) return part;
            var existing = transform.Find(label);                      // cópia feita com Instantiate já traz as partes
            part = existing != null ? existing.GetComponent<SpriteRenderer>() : null;
            if (part == null)
            {
                var go = new GameObject(label);
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                part = go.AddComponent<SpriteRenderer>();
            }
            part.sprite = sprite;
            parts[index] = part;
            return part;
        }

        void Close()
        {
            open = 0f;
            foreach (var part in parts) if (part != null) part.enabled = false;
            if (main != null && rest != null && main.sprite == body) SetMain(rest);
        }

        void SetMain(Sprite sprite)
        {
            main.sprite = sprite;
            if (materialFor != null) main.sharedMaterial = materialFor(sprite);
        }

        void Pose(SpriteRenderer part, SpriteRenderer main, Vector2 at, float degrees, float scale, float alpha, int order)
        {
            var t = part.transform;
            t.localPosition = new Vector3(at.x * Units - BodyShift.x, at.y * Units - BodyShift.y, 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, degrees);
            t.localScale = new Vector3(scale, scale, 1f);
            part.enabled = main.enabled && alpha > 0.01f;
            part.sharedMaterial = materialFor != null ? materialFor(part.sprite) : main.sharedMaterial;
            part.sortingLayerID = main.sortingLayerID;
            part.sortingOrder = main.sortingOrder + order;
            part.maskInteraction = main.maskInteraction;
            var color = main.color; color.a *= alpha;
            part.color = color;
        }

        static Vector2 Around(Vector2 root, Vector2 point, float degrees)
        {
            var radians = degrees * Mathf.Deg2Rad; var cos = Mathf.Cos(radians); var sin = Mathf.Sin(radians);
            var d = point - root;
            return root + new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos);
        }

        void LateUpdate()
        {
            if (manual || !Application.isPlaying) return;
            if (fly == null) fly = GetComponent<MarmaladeFly>();
            FlightTarget = fly != null && fly.IsFlying && fly.TargetItem is UnityEngine.Object owner && owner != null ? fly.TargetItem.GetGameObject.transform.position : (Vector3?)null;
            Step(fly != null && fly.IsFlying, Time.deltaTime);
        }

        void Step(bool flying, float dt)
        {
            if (main == null) main = GetComponent<SpriteRenderer>();
            if (main == null) return;
            if (Firework) { StepFirework(flying, dt); return; }
            if (HasBat) { StepBat(flying, dt); return; }
            if (!HasArt) return;
            var s = Settings;
            if (main.sprite != null && main.sprite != body)
            {
                var fit = Sized(main.sprite);      // o jogo pode ter devolvido o desenho original
                if (fit != main.sprite) SetMain(fit);
            }
            if (!flying) main.transform.localRotation = Quaternion.Euler(0f, 0f, s.tiltDegrees);
            else
            {
                // no voo a cabeça (que na arte aponta para cima) segue o rumo do movimento, virando suave
                var at = main.transform.position;
                if (!wasFlying) { heading = main.transform.eulerAngles.z; headingSpeed = 0f; lastAt = at; }
                var step = at - lastAt; step.z = 0f;
                if (dt > 0f && step.sqrMagnitude > 1e-8f)
                    heading = Mathf.SmoothDampAngle(heading, Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg - 90f, ref headingSpeed, s.turnSeconds, Mathf.Infinity, dt);
                main.transform.rotation = Quaternion.Euler(0f, 0f, heading);
                lastAt = at;
            }
            wasFlying = flying;
            var awake = flying || Now < openUntil;
            open = Mathf.MoveTowards(open, awake ? 1f : 0f, dt / Mathf.Max(0.03f, s.openSeconds));
            if (open <= 0.001f) { if (parts[0] != null || main.sprite == body) Close(); return; }

            if (main.sprite != body)
            {
                if (main.sprite != null) rest = main.sprite;
                SetMain(body);
            }
            // abre com um repique (passa um pouco do ponto e assenta)
            var u = open - 1f;
            var swing = Mathf.Clamp(1f + (s.openOvershoot + 1f) * u * u * u + s.openOvershoot * u * u, 0f, 1.25f);
            var grow = open * open * (3f - 2f * open);
            var beat = Mathf.Sin(Now * s.flapsPerSecond * Mathf.PI * 2f);
            var flap = beat * s.flapDegrees * grow;
            var shake = beat * s.shellShake * grow;

            var rootLeft = new Vector2(2f * BodyAxis - WingRoot.x, WingRoot.y);
            Pose(Part(0, wingRight, "Asa direita"), main, Vector2.Lerp(WingRoot, Around(WingRoot, WingRight, flap), grow), flap, grow, s.wingAlpha * grow, 1);
            Pose(Part(1, wingLeft, "Asa esquerda"), main, Vector2.Lerp(rootLeft, Around(rootLeft, WingLeft, -flap), grow), -flap, grow, s.wingAlpha * grow, 1);
            var shellAt = Vector2.LerpUnclamped(ShellClosed, ShellOpen, swing);
            Pose(Part(2, shellRight, "Carapaça direita"), main, shellAt, ShellOpenDegrees * swing + shake, 1f, 1f, 5);
            Pose(Part(3, shellLeft, "Carapaça esquerda"), main, new Vector2(2f * BodyAxis - shellAt.x, shellAt.y), -ShellOpenDegrees * swing - shake, 1f, 1f, 5);
        }

        void OnDisable()
        {
            EndFireworkFlight(); wasFlying = false; SplitSide = 0f; SplitSwerve = 0f;
            openUntil = 0f; flapping = false; gustLevel = 0f;
            foreach (var gust in gusts) if (gust != null) gust.enabled = false;
            foreach (var flame in flames) if (flame != null) flame.enabled = false;
            Close();
            if (main != null && IsBat(main.sprite)) { SetMain(bat[0]); main.transform.localRotation = Quaternion.identity; }
        }
    }
}
