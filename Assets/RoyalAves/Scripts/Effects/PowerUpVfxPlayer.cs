// Efeitos mágicos dos power-ups e do match (kit Royal Postman/VFX/Power ups): MATCH normal, BOMBA em área e LINE CLEANER.
// Tudo é montado em camadas separadas de sprites (as máscaras do kit), animadas em função do tempo, com cores do Royal Postman
// (dourado #FFC54D, magenta #EE70F1, violeta #9F5AF2). Os sprites vêm de um pool, então não há instanciar/destruir por efeito.
//
// É o componente do prefab Resources/Effects/PowerUps/PowerUpVfx: arte, cores, tamanhos, contagens e tempos aparecem no
// Inspector (e na janela Royal Aves/VFX/Power-ups/Preview). O jogo usa a fachada PowerUpVfx; a janela de preview usa este
// componente direto, avançando o tempo à mão (manual = true).
//
// Cada efeito só escuta o gameplay: nunca decide pontuação, remoção de peças nem movimento.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Royal Aves/Power-Up VFX Player")]
    public sealed partial class PowerUpVfxPlayer : MonoBehaviour
    {
        public const string ResourcePath = "Effects/PowerUps/PowerUpVfx";

        // ------------------------------------------------------------------------------------------ arte

        [Header("Máscaras comuns (00_Comuns)")]
        public Sprite radialGlow;
        public Sprite sparkle4;
        public Sprite sparkle6;
        public Sprite[] fragments = new Sprite[0];     // losango, lasca, triângulo
        public Sprite dot;

        [Header("Match (01_Match_Normal)")]
        public Sprite matchRing;
        public Sprite matchFlash;
        public Sprite matchRingFragmented;
        public Sprite matchSparkleTrail;

        [Header("Bomba (02_Bomba_Area)")]
        public Sprite bombFlash;
        public Sprite bombRingThin;
        public Sprite bombRingWide;
        public Sprite bombRaysLong;
        public Sprite bombRaysShort;
        public Sprite bombAura;

        [Header("Line Cleaner (03_Line_Cleaner)")]
        public Sprite lineCore;
        public Sprite lineGlow;
        public Sprite ribbonA;
        public Sprite ribbonB;
        public Sprite lineTip;
        public Sprite lineBreakRing;
        public Sprite lineDust;

        [Header("Seeker / girocóptero (04_Seeker_Impacto)")]
        public Sprite seekerRing;
        public Sprite seekerFlash;
        public Sprite seekerStar;
        public Sprite seekerArc;
        public Sprite seekerTrail;
        public Sprite seekerMicroStar;

        [Header("Light Ball (VFX/Light ball/Mascaras_PNG)")]
        public Sprite lbCoreGlow;
        public Sprite lbPulseRing;
        public Sprite lbOrbitEllipse;
        public Sprite lbOrbitArc;
        public Sprite lbChargeFlare;
        public Sprite lbBeamCore;
        public Sprite lbBeamHalo;
        public Sprite lbRibbonWave;
        public Sprite lbRibbonSecondary;
        public Sprite lbTargetHalo;
        public Sprite lbTargetPreflash;
        public Sprite lbTargetPop;
        public Sprite lbFinalBurst;
        public Sprite lbStars;

        [Header("Combinação de dois Light Balls (VFX/Light ball/doubles/Mascaras_PNG, 01 a 16)")]
        public Sprite[] doubleMasks = new Sprite[0];

        [Header("Material e desenho")]
        [Tooltip("Aditivo (luz). Os fragmentos usam o material normal de sprite.")]
        public Material additive;
        public string sortingLayer = "Effects";      // acima da folhagem
        [Tooltip("Ordem base dentro da camada; os efeitos ficam acima das peças.")]
        public int sortingBase = 70;

        [Header("Cores do Royal Postman")]
        public Color white = new Color(1f, 0.97f, 0.88f, 1f);
        public Color gold = new Color(1f, 0.77f, 0.30f, 1f);        // #FFC54D
        public Color magenta = new Color(0.93f, 0.44f, 0.95f, 1f);  // #EE70F1
        public Color violet = new Color(0.62f, 0.35f, 0.95f, 1f);   // #9F5AF2
        public Color[] confettiColors =
        {
            new Color(0.93f, 0.22f, 0.30f), new Color(0.22f, 0.78f, 0.38f), new Color(0.26f, 0.52f, 0.98f), new Color(1f, 0.80f, 0.16f),
        };

        // ------------------------------------------------------------------------------------------ parâmetros

        [Serializable]
        public sealed class MatchSettings
        {
            [Min(0.1f)] public float duration = 0.5f;
            [Header("Explosãozinha da peça (a mesma de cada casa na combinação de dois Light Balls)")]
            [Tooltip("Tempo do anel, do clarão e dos brilhos.")]
            [Min(0.05f)] public float impactSeconds = 0.3f;
            [Tooltip("Clarão no centro: branco-dourado que vira a cor da peça.")]
            [Range(0f, 1f)] public float flashAlpha = 0.8f;
            [Min(0)] public float flashSize = 1.25f;
            [Tooltip("Anel magenta que abre em volta da peça.")]
            [Range(0f, 1f)] public float ringAlpha = 0.9f;
            [Min(0)] public float ringSize = 1.25f;
            [Tooltip("Estrela de 4 pontas no centro.")]
            [Range(0f, 1f)] public float starAlpha = 1f;
            [Min(0)] public float starSize = 0.95f;
            [Header("Brilhos que saem do centro")]
            [Min(0)] public int sparkleCount = 3;
            [Min(0)] public float sparkleSize = 0.28f;
            [Min(0)] public float sparkleTravel = 0.6f;
            [Header("Confetes (cores da peça)")]
            [Min(0)] public int confettiCount = 6;
            [Min(0)] public float confettiSize = 0.11f;
            [Min(0)] public float confettiSpeed = 2.6f;
            [Min(0)] public float confettiGravity = 5.5f;
            [Min(0.1f)] public float confettiLife = 0.55f;
        }

        [Serializable]
        public sealed class BombSettings
        {
            [Min(0.1f)] public float duration = 0.6f;
            [Header("Tela escura (o efeito brilha mais no escuro)")]
            [Range(0f, 1f)] public float dimAlpha = 0.55f;
            [Header("Núcleo (miolo branco + halo amarelo)")]
            [Range(0f, 1f)] public float coreAlpha = 1f;
            [Min(0)] public float coreSize = 1f;
            [Tooltip("Explosão grande (duas bombas): quanto sobra do clarão branco, amarelo e laranja da bomba comum (0 = nada).")]
            [Range(0f, 1f)] public float bigBlastWhite = 0.3f;
            [Tooltip("Explosão grande: tamanho máximo do miolo, em casas.")]
            [Min(0.5f)] public float bigBlastCore = 2f;
            [Header("Explosão em estrela (raios grossos dourados)")]
            [Range(0f, 1f)] public float sunburstAlpha = 1f;
            [Tooltip("Tamanho dos raios em relação ao diâmetro da área.")]
            [Min(0)] public float sunburstSize = 1.25f;
            [Min(0)] public float sunburstSpin = 0f;
            [Range(0f, 1f)] public float warmGlowAlpha = 0.2f;
            [Range(0f, 1f)] public float ringBoldAlpha = 1f;
            [Header("Clarão central")]
            [Min(0.03f)] public float flashSeconds = 0.12f;
            [Min(0)] public float flashSize = 2.6f;
            [Header("Ondas de choque")]
            [Tooltip("Tempo para o círculo crescer do centro até a borda da área.")]
            [Min(0.05f)] public float ringSeconds = 0.2f;
            [Range(0f, 1f)] public float ringThinAlpha = 1f;
            [Range(0f, 1f)] public float ringWideAlpha = 1f;
            [Min(0)] public float ringWideDelay = 0.03f;
            [Header("Raios e aura")]
            [Range(0f, 1f)] public float raysAlpha = 1f;
            [Min(0)] public float raysSpin = 25f;
            [Range(0f, 1f)] public float auraAlpha = 0.5f;
            [Header("Fragmentos por célula atingida")]
            [Min(0)] public int fragmentsPerCell = 4;
            [Min(0)] public float fragmentSize = 0.13f;
            [Min(0)] public float fragmentSpeed = 3.4f;
            [Min(0)] public float fragmentGravity = 5f;
            [Min(0.1f)] public float fragmentLife = 0.6f;
            [Header("Estrelinhas radiais")]
            [Min(0)] public int sparkleCount = 16;
            [Min(0)] public float sparkleSize = 0.3f;
            [Header("Fogo (labaredas cartoon como as do Cross-X, nas cores do grupo Linha)")]
            [Range(0f, 1f)] public float fireAlpha = 1f;
            [Tooltip("Bola de fogo no centro, em relação ao diâmetro da área.")]
            [Min(0)] public float fireballSize = 0.62f;
            [Tooltip("Labaredas em cada casa atingida.")]
            [Range(0, 5)] public int flamesPerCell = 2;
            [Tooltip("Tamanho de cada labareda, em casas.")]
            [Min(0)] public float flameSize = 0.78f;
            [Min(0.1f)] public float flameLife = 0.5f;
            [Tooltip("Fumaça amarelada que fica em cada casa.")]
            [Range(0f, 1f)] public float smokeAlpha = 0.7f;
            [Header("Pedaços dourados lançados do centro")]
            [Min(0)] public int chunkCount = 0;
            [Min(0)] public float chunkSize = 0.2f;
            [Header("Magia (cores de prisma, ondas e estrelas por cima do fogo)")]
            [Tooltip("Quanto o fogo puxa para as cores mágicas (0 = fogo laranja de antes, 1 = todo mágico).")]
            [Range(0f, 1f)] public float magic = 0.65f;
            [Tooltip("Ligado: as labaredas viram orbes de luz (brilho somado, miolo em estrela). Desligado: as bolhas de fogo cartoon de antes.")]
            public bool magicOrbs = true;
            [Tooltip("Quanto os orbes estouram em luz.")]
            [Range(0.5f, 4f)] public float magicOrbGlow = 1.6f;
            [Header("Fogo do Cross-X (vermelho, laranja e amarelo, com raios)")]
            [Tooltip("Ligado: a explosão usa as cores de fogo do Cross-X (sem violeta, ondas magenta/ciano nem estrelas de prisma), com jatos de fogo e raios saindo do centro. Desligado: a explosão mágica de antes.")]
            public bool fireStyle = true;
            [Tooltip("Jatos de fogo saindo do centro, como as caudas dos mísseis do Cross-X.")]
            [Range(0, 16)] public int fireJets = 10;
            [Tooltip("Raios elétricos saindo do centro.")]
            [Range(0, 12)] public int fireBolts = 6;
            public Color magicOuter = new Color(0.72f, 0.16f, 1f);
            public Color magicMid = new Color(1f, 0.3f, 0.72f);
            public Color magicHot = new Color(1f, 0.93f, 0.62f);
            [Tooltip("Ondas magenta e ciano que saem depois da onda dourada.")]
            [Range(0f, 1.5f)] public float magicRingAlpha = 0.9f;
            [Tooltip("Estrelas de quatro pontas piscando pela área depois do clarão.")]
            [Range(0, 40)] public int magicStars = 18;
            [Tooltip("Tamanho das estrelas, em casas.")]
            [Min(0)] public float magicStarSize = 0.6f;
        }

        [Serializable]
        public sealed class SeekerSettings
        {
            [Header("1. Decolagem (anéis mágicos girando embaixo)")]
            [Range(0f, 1f)] public float takeoffAlpha = 0.85f;
            [Min(0)] public float takeoffSize = 1.5f;
            [Header("2. Voo: rastro mágico (dourado na frente, magenta na cauda)")]
            [Tooltip("Quanto tempo de voo o rastro guarda.")]
            [Min(0.1f)] public float trailSeconds = 0.5f;
            [Min(0)] public float trailWidth = 0.42f;
            [Range(0f, 1f)] public float trailAlpha = 0.95f;
            [Range(0f, 1f)] public float trailGlowAlpha = 0.65f;
            [Min(0)] public int trailSparkles = 18;
            [Tooltip("Tamanho do efeito quando ele acerta a peça (1 = como era).")]
            [Range(0.2f, 1.5f)] public float impactScale = 0.6f;
            [Tooltip("Faíscas soltas pelo caminho (riscos ciano, dourados e rosa).")]
            [Min(0)] public int trailEmbers = 20;
            [Tooltip("Pequenas descargas elétricas em volta do girocóptero enquanto voa.")]
            [Range(0f, 1f)] public float flightLightning = 0f;
            [Header("Alvo mágico (mira que trava na peça onde ele vai cair)")]
            [Range(0f, 1f)] public float markerAlpha = 0.9f;
            [Min(0)] public float markerSize = 1.1f;
            [Tooltip("Tempo para a mira fechar e travar no alvo.")]
            [Min(0.05f)] public float markerLockSeconds = 0.28f;
            [Tooltip("Giro da mira, em graus por segundo.")]
            public float markerSpin = 90f;
            [Header("3. Impacto e limpeza")]
            [Min(0.1f)] public float duration = 0.5f;
            [Min(0)] public float flashSize = 0.85f;
            [Range(0f, 1f)] public float raysAlpha = 1f;
            [Min(0)] public float raysSize = 2.7f;
            [Tooltip("Riscos magenta entre os raios dourados.")]
            [Range(0f, 1f)] public float streakAlpha = 0.65f;
            [Min(0)] public float ringSize = 1.6f;
            [Min(0)] public int sparkleCount = 6;
            [Min(0)] public int fragmentCount = 9;
            [Min(0)] public float fragmentSize = 0.13f;
            [Header("Impacto: ondas de choque, faíscas e raios")]
            [Range(0f, 1f)] public float shockAlpha = 0.9f;
            [Tooltip("Diâmetro final da onda de choque maior, em casas.")]
            [Min(0)] public float shockSize = 2.9f;
            [Tooltip("Faíscas radiais (riscos de luz).")]
            [Min(0)] public int sparkCount = 14;
            [Tooltip("Raios curtos saindo do ponto de impacto.")]
            [Range(0, 8)] public int boltCount = 5;
        }

        [Serializable]
        public sealed class LineSettings
        {
            [Header("Tela escura")]
            [Range(0f, 1f)] public float dimAlpha = 0.4f;
            [Header("Voo do feixe")]
            [Tooltip("Unidades de mundo por segundo (igual à do foguete, para andarem juntos).")]
            [Min(1f)] public float speed = 9f;
            [Tooltip("Comprimento visível atrás da frente, em casas.")]
            [Min(0.5f)] public float tailCells = 4.5f;
            [Min(0.05f)] public float retractSeconds = 0.35f;
            [Min(0)] public float exitOvershootCells = 0.8f;
            [Header("Espessuras (em casas)")]
            [Tooltip("Largura do halo da cauda na frente (afunila até a ponta).")]
            [Min(0)] public float glowWidth = 1.05f;
            [Tooltip("Largura do centro neon na frente.")]
            [Min(0)] public float coreWidth = 0.2f;
            [Header("Intensidades")]
            [Range(0f, 1f)] public float glowAlpha = 0.42f;
            [Range(0f, 1f)] public float coreAlpha = 1f;
            [Min(0)] public float tipSize = 1.5f;
            [Header("Aura esfumaçada (roxo, roxo escuro e amarelo)")]
            [Range(0f, 1f)] public float smokeAlpha = 0.5f;
            [Min(0)] public float smokeWidth = 2.5f;
            [Tooltip("Velocidade com que a fumaça desliza da frente para a ponta da cauda.")]
            public float smokeSpeed = 2.4f;
            [Header("Fogo amarelo esfumaçado")]
            [Range(0f, 1f)] public float fireAlpha = 0.8f;
            [Min(0)] public float fireWidth = 1.5f;
            [Header("Partículas redondas saindo da cauda")]
            [Min(0)] public int particleCount = 64;
            [Min(0)] public float particleSize = 0.11f;
            [Tooltip("Até onde as partículas se afastam do centro, em casas.")]
            [Min(0)] public float particleSpread = 0.85f;
            [Min(0)] public float particleRate = 2.2f;
            [Header("V2: raio roxo emissivo (só o line cleaner; o X e a bomba continuam com o fogo dourado)")]
            public bool violet = true;
            public Color violetHot = new Color(0.97f, 0.84f, 1f);
            public Color violetMid = new Color(0.78f, 0.3f, 1f);
            public Color violetEnd = new Color(0.42f, 0.13f, 0.92f);
            public Color violetSpark = new Color(1f, 0.45f, 0.9f);
            [Tooltip("Multiplica a quantidade de partículas do rastro no raio roxo.")]
            [Range(0.5f, 4f)] public float violetParticles = 2f;
            [Header("Cauda de foguete: fogo cartoon que fica para trás")]
            [Tooltip("As cabeças aceleram ao sair, no mesmo ritmo das metades do foguete no jogo.")]
            public bool easeIn = true;
            public Color fireHot = new Color(1f, 0.95f, 0.3f);
            public Color fireMid = new Color(1f, 0.55f, 0.02f);
            public Color fireEnd = new Color(0.98f, 0.2f, 0.03f);
            [Tooltip("Labaredas por casa percorrida.")]
            [Min(0)] public float flamesPerCell = 6f;
            [Tooltip("Tamanho de cada labareda, em casas.")]
            [Min(0)] public float flameSize = 0.62f;
            [Tooltip("Quanto tempo cada labareda fica no rastro, em segundos.")]
            [Min(0.05f)] public float flameLife = 0.5f;
            [Tooltip("Espalhamento das labaredas para os lados, em casas.")]
            [Min(0)] public float flameSpread = 0.16f;
            [Header("Fumaça amarelada que fica para trás")]
            public Color puffColor = new Color(1f, 0.87f, 0.32f);
            public Color puffColorEnd = new Color(0.97f, 0.6f, 0.18f);
            [Range(0f, 1f)] public float puffAlpha = 0.8f;
            [Tooltip("Nuvens por casa percorrida.")]
            [Min(0)] public float puffsPerCell = 2.5f;
            [Tooltip("Tamanho de cada nuvem, em casas.")]
            [Min(0)] public float puffSize = 0.85f;
            [Min(0.1f)] public float puffLife = 0.95f;
            [Header("Cabeças (as duas metades do line cleaner)")]
            [Tooltip("Altura da cabeça, em casas.")]
            [Min(0)] public float headSize = 0.66f;
            [Tooltip("Clarão na boca do fogo, atrás da cabeça (multiplica o Tip Size).")]
            [Range(0f, 1.5f)] public float nozzleFlare = 0.55f;
            [Header("Cada casa atingida")]
            [Min(0.05f)] public float breakRingSeconds = 0.22f;
            [Min(0)] public float breakRingSize = 1.25f;
            [Min(0)] public int fragmentsPerCell = 5;
            [Min(0)] public float fragmentSize = 0.12f;
            [Min(0)] public float fragmentSpeed = 2.6f;
            [Min(0)] public float fragmentGravity = 5f;
            [Min(0.1f)] public float fragmentLife = 0.6f;
        }

        [Serializable]
        public sealed class LightBallSettings
        {
            [Header("1. Carga mágica (em volta do globo)")]
            [Range(0f, 1f)] public float auraAlpha = 0.85f;
            [Min(0)] public float auraSize = 2.7f;
            [Range(0f, 1f)] public float raysAlpha = 0.75f;
            [Min(0)] public float raysSize = 2.3f;
            [Tooltip("Graus por segundo.")]
            public float raysSpin = 40f;
            [Header("Raios de várias cores atrás do globo")]
            [Min(0)] public int rainbowRays = 16;
            [Range(0f, 1.5f)] public float rainbowAlpha = 0.35f;
            [Tooltip("Comprimento dos raios, em casas.")]
            [Min(0)] public float rainbowLength = 2.3f;
            [Tooltip("Largura dos raios, em casas.")]
            [Min(0)] public float rainbowWidth = 0.55f;
            [Tooltip("Graus por segundo.")]
            public float rainbowSpin = 14f;
            [Header("Brilho amarelo quente colado no globo (como o da flecha)")]
            public Color warmGlow = new Color(1f, 0.74f, 0.2f);
            [Range(0f, 1.5f)] public float warmGlowAlpha = 0.45f;
            [Tooltip("Tamanho do clarão quente atrás do globo, em casas.")]
            [Min(0)] public float warmGlowSize = 2.4f;
            [Header("Impacto (o que deixa o uso satisfatório)")]
            [Tooltip("Soco de luz no instante em que o talismã é usado: clarão, aro abrindo e os raios coloridos esticando.")]
            [Range(0f, 2f)] public float activationKick = 0.15f;
            [Tooltip("Força geral das luzes em cima do globo enquanto ele carrega (aura, halos, órbitas, pulsos). 1 = como era; menos = dá para ver o globo girando.")]
            [Range(0f, 1f)] public float chargeStrength = 0.1f;
            [Tooltip("Contorno luminoso colado no globo enquanto ele gira (o mesmo da junção de dois globos): luz clara na borda e halo magenta.")]
            [Range(0f, 1.5f)] public float rimGlow = 1f;
            [Tooltip("Raios no estilo do Cajado Arcano: faixa reta de magia (halo violeta, corpo rosa, miolo claro) em vez do relâmpago em ziguezague.")]
            public bool rayStaff = true;
            [Tooltip("Largura do raio no estilo do cajado, em casas (a coluna do cajado tem 1,05).")]
            [Range(0.05f, 1f)] public float rayStaffWidth = 0.24f;
            [Tooltip("Lasers multicoloridos (as cores da estrela correndo ao longo do feixe, miolo branco) em vez do raio do cajado.")]
            public bool rayLaser = true;
            [Tooltip("Largura do laser, em casas.")]
            [Range(0.05f, 1f)] public float rayLaserWidth = 0.2f;
            [Tooltip("Força do clarão no centro quando o globo estoura (miolo branco e raios do estouro). 1 = como era.")]
            [Range(0f, 1f)] public float burstStrength = 0.45f;
            [Tooltip("Quadrado brilhante em cima de cada peça marcada, até ela estourar.")]
            [Range(0f, 1f)] public float cellGlowAlpha = 0.7f;
            [Tooltip("Quanto os raios coloridos disparam para fora na explosão (também vale para a combinação de dois).")]
            [Range(0f, 2f)] public float burstRainbow = 1f;
            [Header("Órbitas (aro elíptico dourado e arco magenta girando)")]
            [Range(0f, 1f)] public float orbitAlpha = 0.9f;
            [Min(0)] public float orbitSize = 2.1f;
            [Tooltip("Graus por segundo.")]
            public float orbitSpin = 70f;
            [Header("Fitas arco-íris girando em volta do globo")]
            [Range(0, 4)] public int swirlCount = 2;
            [Range(0f, 1f)] public float swirlAlpha = 0.9f;
            [Min(0)] public float swirlRadius = 0.85f;
            [Min(0)] public float swirlWidth = 0.09f;
            [Tooltip("Voltas por segundo.")]
            public float swirlSpeed = 1.6f;
            [Min(0)] public int sparkleCount = 8;
            [Header("Estilo do uso: conexões de luz ou projéteis mágicos")]
            [Tooltip("Conexoes: um feixe de luz liga o talismã a cada peça. Projeteis: o talismã dispara um projétil por vez e as peças estouram juntas no fim. Rajada: todos os projéteis saem juntos, rápido, e cada peça quebra quando o seu projétil bate.")]
            public CastStyle castStyle = CastStyle.Raios;
            [Header("Raios (relâmpagos coloridos e emissivos, todos quase juntos)")]
            [Tooltip("Tempo que o talismã carrega antes de soltar os raios, em segundos.")]
            [Min(0)] public float rayWindup = 0.35f;
            [Tooltip("Tempo entre o primeiro raio e as peças quebrarem, em segundos.")]
            [Min(0.05f)] public float raySeconds = 0.3f;
            [Tooltip("Atraso entre um raio e o seguinte, em segundos. 0 = todos saem ao mesmo tempo.")]
            [Min(0)] public float rayStagger = 0f;
            [Tooltip("Tempo que cada raio leva do talismã até a peça, em segundos.")]
            [Min(0.01f)] public float rayTravel = 0.06f;
            [Tooltip("Grossura do raio.")]
            [Range(0.2f, 6f)] public float rayThickness = 1f;
            [Tooltip("Largura da luz colorida em volta do raio.")]
            [Range(1f, 8f)] public float rayGlowWidth = 1.3f;
            [Tooltip("Quanto o raio dobra no caminho (0 = reto e alongado, 1 = ziguezague de relâmpago).")]
            [Range(0f, 1f)] public float rayJag = 0.22f;
            [Tooltip("Força do raio (miolo e luz em volta).")]
            [Range(0f, 2f)] public float rayAlpha = 0.8f;
            [Tooltip("Quanto o miolo do raio é branco (0 = da cor do raio, 1 = branco puro). É o que dá o centro emissivo.")]
            [Range(0f, 1f)] public float rayCoreWhite = 0.6f;
            [Header("Poeira cósmica correndo pelo raio (energia fluindo do talismã até a peça)")]
            [Tooltip("Grãos por raio.")]
            [Range(0, 12)] public int rayDust = 6;
            [Tooltip("Tamanho de cada grão, em casas.")]
            [Range(0.02f, 0.3f)] public float rayDustSize = 0.085f;
            [Tooltip("Quantas vezes por segundo um grão percorre o raio inteiro.")]
            [Min(0.1f)] public float rayDustSpeed = 2.6f;
            [Tooltip("Quanto os grãos se afastam do raio, em casas.")]
            [Range(0f, 0.6f)] public float rayDustSpread = 0.2f;
            [Tooltip("Quanto o raio estoura no instante em que acerta a peça (raio duplo, mais aceso).")]
            [Range(0f, 3f)] public float rayStrikeBoost = 0.3f;
            [Tooltip("Quanto sobra dos clarões brancos nas peças e no talismã (1 = como nos outros estilos).")]
            [Range(0f, 1f)] public float rayWhiteout = 0.3f;
            [Tooltip("Cores dos raios, uma por peça, em rodízio.")]
            public Color[] rayColors =
            {
                new Color(1f, 0.78f, 0.2f), new Color(1f, 0.25f, 0.8f), new Color(0.2f, 0.85f, 1f), new Color(0.6f, 0.3f, 1f),
                new Color(0.35f, 1f, 0.45f), new Color(1f, 0.45f, 0.2f), new Color(1f, 0.4f, 0.6f),
            };
            [Header("Rajada (todos os projéteis de uma vez)")]
            [Tooltip("Tempo que o talismã carrega antes de disparar, em segundos.")]
            [Min(0)] public float volleyWindup = 0.14f;
            [Tooltip("Tempo de voo dos projéteis da rajada, em segundos. As peças quebram quando ele acaba.")]
            [Min(0.05f)] public float volleySeconds = 0.32f;
            [Tooltip("Quanto os projéteis abrem em leque ao sair do talismã antes de virar para o alvo, em casas.")]
            [Min(0)] public float volleyFan = 1.5f;
            [Tooltip("Brilhos deixados pelo caminho por cada projétil.")]
            [Range(0, 8)] public int trailSparkles = 4;
            [Header("Projéteis (um por vez)")]
            [Tooltip("Tempo de voo de cada projétil, em segundos.")]
            [Min(0.05f)] public float projectileSeconds = 0.36f;
            [Tooltip("Quanto o voo do projétil faz curva (0 = reto).")]
            [Range(0f, 0.8f)] public float projectileCurve = 0.34f;
            [Tooltip("Tamanho da cabeça do projétil, em casas.")]
            [Min(0)] public float projectileSize = 0.62f;
            [Tooltip("Comprimento do rastro, como fração do caminho.")]
            [Range(0.05f, 0.9f)] public float projectileTrail = 0.42f;
            [Tooltip("Largura do rastro, em relação à das conexões.")]
            [Range(0.2f, 2f)] public float projectileTrailWidth = 0.75f;
            [Header("2. Conexões luminosas (do globo até cada peça)")]
            [Min(0.01f)] public float beamTravelSeconds = 0.09f;
            [Range(0f, 1f)] public float beamAlpha = 1f;
            [Min(0)] public float beamCoreWidth = 0.09f;
            [Range(0f, 1f)] public float beamGlowAlpha = 0.5f;
            [Min(0)] public float beamGlowWidth = 0.75f;
            [Tooltip("Fio arco-íris enrolado em volta de cada conexão.")]
            [Range(0f, 1f)] public float beamStrandAlpha = 0.8f;
            [Tooltip("Altura da ondulação das fitas entrelaçadas, em casas.")]
            [Min(0)] public float beamStrandWidth = 0.4f;
            [Tooltip("Quanto a conexão faz curva (0 = reta).")]
            [Range(0f, 0.6f)] public float beamCurve = 0.18f;
            [Tooltip("Altura da ondulação (em S) de cada conexão, em casas.")]
            [Min(0)] public float beamWave = 0.3f;
            [Tooltip("Quantas ondas cabem numa conexão.")]
            [Min(0)] public float beamWaves = 1.5f;
            [Header("3. Alvos carregando (brilho na cor da peça + aura magenta com pontinhos)")]
            [Range(0f, 1f)] public float targetGlowAlpha = 0.6f;
            [Range(0f, 1f)] public float nodeAlpha = 0.8f;
            [Min(0)] public float nodeSize = 1.4f;
            [Header("4. Explosão mágica: cada peça")]
            [Min(0.1f)] public float burstSeconds = 0.5f;
            [Min(0)] public float targetFlashSize = 1f;
            [Min(0)] public float targetStarSize = 2.2f;
            [Min(0)] public float targetRingSize = 1.3f;
            [Range(0f, 1f)] public float targetRingAlpha = 0.9f;
            [Min(0)] public int targetConfetti = 5;
            [Header("4. Explosão mágica: o globo")]
            [Min(0)] public float ballFlashSize = 2f;
            [Min(0)] public float ballRaysSize = 7f;
            [Tooltip("Raios magenta entre os raios dourados.")]
            [Range(0f, 1f)] public float ballStreakAlpha = 0.8f;
            [Min(0)] public float ballRingSize = 3.6f;
            [Min(0)] public int ballConfetti = 20;
            [Header("5. Limpeza: redemoinho magenta e confetes flutuando")]
            [Range(0f, 1f)] public float sweepAlpha = 0.85f;
            [Tooltip("Raio do redemoinho, em casas.")]
            [Min(0)] public float sweepRadius = 3.8f;
            [Min(0)] public float sweepWidth = 0.22f;
            [Min(0.1f)] public float sweepSeconds = 0.9f;
            [Min(0.1f)] public float confettiLife = 0.9f;
            [Min(0)] public float confettiGravity = 2.5f;
            [Header("6. Finalização: brilhos piscando onde as peças sumiram")]
            [Range(0f, 1f)] public float finishAlpha = 0.9f;
            [Min(0.1f)] public float finishSeconds = 1.1f;
            [Min(0)] public float confettiSize = 0.12f;
            [Tooltip("Com mais alvos que isto (dois globos juntos), cada peça usa uma versão mais leve do efeito.")]
            [Min(1)] public int lightAbove = 24;
        }

        [Serializable]
        public sealed class DoubleBallSettings
        {
            [Header("Geral")]
            [Tooltip("Multiplicador de velocidade da sequência inteira.")]
            [Min(0.1f)] public float speed = 1f;
            [Tooltip("Intensidade geral dos brilhos.")]
            [Range(0f, 2f)] public float intensity = 1f;
            [Tooltip("Quanto a tela escurece (o tabuleiro continua visível).")]
            [Range(0f, 1f)] public float darkness = 0.6f;
            [Min(0.05f)] public float dimSeconds = 0.25f;
            [Tooltip("Tempo, no fim, para a tela voltar ao normal.")]
            [Min(0.05f)] public float restoreSeconds = 0.5f;
            [Header("Carga dos dois globos")]
            [Min(0.05f)] public float chargeSeconds = 0.55f;
            [Tooltip("Tamanho máximo dos globos (1 = tamanho normal).")]
            [Min(1f)] public float maxScale = 1.3f;
            [Range(0f, 1f)] public float chargeGlow = 0.8f;
            public float pulseFrequency = 9f;
            [Header("Órbita")]
            [Min(0.1f)] public float orbitSeconds = 0.9f;
            [Tooltip("Quantas voltas os globos dão um em volta do outro.")]
            public float turns = 2.5f;
            [Tooltip("Avanço do giro ao longo da órbita (0 a 1): começa devagar e acelera.")]
            public AnimationCurve orbitAngle = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0.2f), new Keyframe(1f, 1f, 2.4f, 0f));
            [Tooltip("Raio da órbita ao longo do tempo, em múltiplos da distância inicial: abre um pouco e converge para o centro.")]
            public AnimationCurve orbitRadius = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.25f, 1.35f), new Keyframe(0.7f, 0.95f), new Keyframe(1f, 0f));
            [Tooltip("Inclinação da órbita: 0 = círculo de frente para a tela (giro na vertical), 1 = órbita deitada, vista totalmente de lado.")]
            [Range(0f, 1f)] public float orbitTilt = 0.68f;
            [Tooltip("Profundidade da órbita deitada: quanto o globo que passa na frente cresce e o que passa atrás diminui.")]
            [Range(0f, 0.6f)] public float orbitDepth = 0.24f;
            [Tooltip("Fração da órbita que leva para ela deitar (os globos saem das casas sem dar salto).")]
            [Range(0.02f, 1f)] public float orbitTiltEase = 0.22f;
            [Header("Rastros dos globos (violeta e dourado)")]
            [Min(0.05f)] public float trailSeconds = 0.3f;
            [Min(0)] public float trailWidth = 0.34f;
            [Range(0f, 1f)] public float trailAlpha = 0.95f;
            [Header("Vórtice")]
            [Tooltip("Diâmetro do vórtice, em casas.")]
            [Min(0)] public float vortexScale = 6.5f;
            [Tooltip("Quanto o vórtice gira em relação ao giro dos globos.")]
            public float vortexSpin = 1f;
            [Range(0f, 1f)] public float vortexAlpha = 0.85f;
            public Color vortexOuter = new Color(0.62f, 0.35f, 0.95f);
            public Color vortexMid = new Color(1f, 0.35f, 0.85f);
            public Color vortexInner = new Color(1f, 0.82f, 0.42f);
            [Tooltip("Partículas atraídas para o centro.")]
            [Min(0)] public int particleCount = 22;
            [Header("Colapso e explosão")]
            [Tooltip("Pausa curtíssima entre o colapso e a explosão.")]
            [Min(0)] public float collapsePause = 0.06f;
            [Range(0f, 1f)] public float flashIntensity = 1f;
            [Min(0.05f)] public float flashSeconds = 0.35f;
            [Tooltip("Diâmetro da estrela de raios, em casas.")]
            [Min(0)] public float explosionScale = 8f;
            [Tooltip("Tremor da câmera na explosão, em unidades de mundo (0 = desligado).")]
            [Min(0)] public float shakeAmount = 0.04f;
            [Min(0.01f)] public float shakeSeconds = 0.25f;
            [Header("Ondas circulares")]
            [Range(1, 5)] public int waveCount = 3;
            [Min(0)] public float waveDelay = 0.2f;
            [Min(0.1f)] public float waveSeconds = 0.75f;
            [Range(0f, 1f)] public float waveOpacity = 0.95f;
            [Header("Cada peça destruída")]
            [Min(0.05f)] public float cellFlashSeconds = 0.3f;
            [Min(0)] public float cellFlashSize = 1.3f;
            [Min(0)] public int fragmentsPerCell = 2;
            [Min(0)] public float fragmentSize = 0.12f;
            [Min(0)] public float fragmentSpeed = 2.6f;
            [Min(0.1f)] public float fragmentLife = 0.7f;
            [Header("Dissipação")]
            [Min(0)] public int lingerSparkles = 14;

            public float ExplodeT => chargeSeconds + orbitSeconds + collapsePause;
            public float TotalT => ExplodeT + (Mathf.Max(1, waveCount) - 1) * waveDelay + waveSeconds + restoreSeconds;
        }

        /// Roteiro da combinação dupla: o jogo usa para mover os dois globos (Pose) e destruir cada peça quando a onda chega (HitTime).
        public sealed class DoubleBallPlan
        {
            internal DoubleBallSettings s;
            internal Vector3 center, homeA;
            internal float cell, maxDistance, maxRadius;
            internal Action cancel;
            internal int frontOrder;
            /// União nova (LightBallDuo): órbita, raios e clarão amarelo, com os tempos de lá.
            internal bool duo;

            /// Ordem de desenho do globo que está passando na frente e do que está passando atrás.
            public int FrontOrder => frontOrder;
            public int BackOrder => frontOrder - 1;

            public Vector3 Center => center;
            /// Segundos (reais) do início até a explosão.
            public float ExplodeAt => duo ? LightBallDuo.ExplodeSeconds : s.ExplodeT / s.speed;
            public float Total => duo ? LightBallDuo.TotalSeconds : s.TotalT / s.speed;

            /// Posição dos dois globos e a escala deles, "seconds" depois do início.
            public void Pose(float seconds, out Vector3 a, out Vector3 b, out float scale) => Pose(seconds, out a, out b, out scale, out _, out _);

            /// Igual, com a órbita deitada: cada globo tem a sua escala (o da frente maior) e "aInFront" diz qual passa na frente.
            public void Pose(float seconds, out Vector3 a, out Vector3 b, out float scaleA, out float scaleB, out bool aInFront)
            {
                if (duo) { LightBallDuo.Pose(seconds, center, homeA, cell, out a, out b, out scaleA, out scaleB, out aInFront); return; }
                float scale;
                var T = seconds * s.speed;
                var charge = Mathf.Clamp01(T / s.chargeSeconds);
                var p = Mathf.Clamp01((T - s.chargeSeconds) / s.orbitSeconds);
                var arm = homeA - center; arm.z = 0f;
                var angle = Mathf.Atan2(arm.y, arm.x) + Mathf.PI * 2f * s.turns * s.orbitAngle.Evaluate(p);
                var radius = arm.magnitude * Mathf.Max(0f, s.orbitRadius.Evaluate(p));
                // a órbita deita aos poucos: no começo é o círculo (os globos estão nas casas), depois vira uma elipse horizontal
                var lay = Smooth(p / Mathf.Max(0.02f, s.orbitTiltEase));
                var sin = Mathf.Sin(angle);
                var offset = new Vector3(Mathf.Cos(angle), sin * (1f - s.orbitTilt * lay), 0f) * radius;
                a = center + offset; b = center - offset;
                var depth = s.orbitDepth * lay * sin * Mathf.Clamp01(radius / Mathf.Max(0.001f, arm.magnitude));   // em cima = longe
                aInFront = sin < 0f;
                var grow = 1f - (1f - charge) * (1f - charge) * (1f - charge) + 0.08f * Mathf.Sin(charge * Mathf.PI);   // cresce com um leve excesso
                scale = (1f + (s.maxScale - 1f) * grow) * (1f + 0.03f * Mathf.Sin(T * s.pulseFrequency)) * (1f - 0.75f * Smooth((p - 0.82f) / 0.18f));
                scaleA = scale * (1f - depth); scaleB = scale * (1f + depth);
            }

            /// Segundos (reais) depois da explosão em que a onda chega nesta posição. As peças são divididas em faixas de
            /// distância (uma por onda), calculadas pela peça mais distante, e cada peça é atingida só pela onda da sua faixa.
            public float HitTime(Vector3 position)
            {
                var delta = position - center; delta.z = 0f;
                var distance = delta.magnitude;
                if (duo) return LightBallDuo.HitTime(distance, maxRadius);
                var waves = Mathf.Max(1, s.waveCount);
                var band = Mathf.Min(waves - 1, (int)(waves * distance / (maxDistance + 0.001f)));
                var x = 1f - Mathf.Pow(1f - Mathf.Clamp01(distance / maxRadius), 1f / 1.5f);
                return (band * s.waveDelay + x * s.waveSeconds) / s.speed;
            }

            public void Cancel() => cancel?.Invoke();
        }

        public SeekerSettings seeker = new SeekerSettings();
        public MatchSettings match = new MatchSettings();
        public BombSettings bomb = new BombSettings();
        public LineSettings line = new LineSettings();
        public LightBallSettings lightBall = new LightBallSettings();
        public DoubleBallSettings doubleBall = new DoubleBallSettings();

        [Header("Execução")]
        [Tooltip("Câmera usada para cobrir a tela com o escurecimento (vazio = a câmera principal; o preview define a dele).")]
        public Camera viewCamera;
        [Tooltip("O preview do editor avança o tempo à mão (Tick); no jogo isto fica desligado.")]
        public bool manual;
        [Tooltip("Limite de efeitos ao mesmo tempo (os mais antigos terminam antes).")]
        [Min(4)] public int maxActive = 60;

        // ------------------------------------------------------------------------------------------ pool

        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        readonly List<Effect> active = new List<Effect>();
        Material defaultMaterial;
        Transform poolRoot;

        SpriteRenderer Rent(Sprite sprite, int order, bool additiveMaterial)
        {
            SpriteRenderer sr;
            sr = pool.Count > 0 ? pool.Pop() : CreateRenderer();
            sr.gameObject.SetActive(true);
            sr.sprite = sprite;
            sr.sharedMaterial = additiveMaterial && additive != null ? MaterialFor(sprite != null ? sprite.texture : null) : defaultMaterial;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingBase + order;
            sr.color = new Color(1, 1, 1, 0);
            sr.transform.localScale = Vector3.one;
            sr.transform.rotation = Quaternion.identity;
            return sr;
        }

        SpriteRenderer CreateRenderer()
        {
            if (poolRoot == null) { poolRoot = new GameObject("Pool").transform; poolRoot.SetParent(transform, false); }
            var go = new GameObject("VFX");
            go.transform.SetParent(poolRoot, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (defaultMaterial == null) defaultMaterial = sr.sharedMaterial;
            return sr;
        }

        /// Cria as camadas aos poucos antes de uma sequência grande (bônus do fim da fase); criadas na hora do disparo, engasgavam.
        public System.Collections.IEnumerator Prewarm(int count, int perFrame)
        {
            for (var made = 0; made < count && pool.Count < count; made++)
            {
                Return(CreateRenderer());
                if (made % perFrame == perFrame - 1) yield return null;
            }
        }

        // Um material por textura: com um material só, a Unity junta os sprites num lote e desenha todos com a textura do primeiro.
        readonly Dictionary<Texture, Material> materialByTexture = new Dictionary<Texture, Material>();

        Material MaterialFor(Texture texture)
        {
            if (texture == null) return additive;
            if (materialByTexture.TryGetValue(texture, out var material) && material != null) return material;
            material = new Material(additive) { hideFlags = HideFlags.HideAndDontSave, mainTexture = texture };
            materialByTexture[texture] = material;
            return material;
        }

        void OnDestroy()
        {
            foreach (var material in materialByTexture.Values)
                if (material != null) { if (Application.isPlaying) Destroy(material); else DestroyImmediate(material); }
            materialByTexture.Clear();
        }

        void Return(SpriteRenderer sr)
        {
            if (sr == null) return;
            sr.sprite = null;
            sr.gameObject.SetActive(false);
            pool.Push(sr);
        }

        // ------------------------------------------------------------------------------------------ ciclo

        void Update()
        {
            if (!manual) Tick(Time.deltaTime);
        }

        /// Avança todos os efeitos ativos (o jogo chama a cada quadro; o preview, com o tempo que quiser).
        public void Tick(float dt)
        {
            UpdateBloom(dt);
            for (var i = active.Count - 1; i >= 0; i--)
            {
                var effect = active[i];
                effect.age += dt;
                if (effect.age >= effect.duration) { effect.Release(); active.RemoveAt(i); continue; }
                effect.Evaluate(effect.age);
                if (DebugSolo >= 0) effect.Solo(DebugSolo);
            }
            TickIdle(dt);
        }

        /// Diagnóstico (capturas do editor): mostra só a camada N de cada efeito. -1 = normal.
        public static int DebugSolo = -1;

        public int ActiveCount => active.Count;

        public void StopAll()
        {
            foreach (var effect in active) effect.Release();
            active.Clear();
            StopIdle();
        }

        void Launch(Effect effect)
        {
            if (active.Count >= maxActive) { active[0].Release(); active.RemoveAt(0); }
            effect.player = this;
            effect.Begin();
            active.Add(effect);
            effect.Evaluate(0f);
        }

        void OnDisable() { StopAll(); RestoreBloom(); }

        // ------------------------------------------------------------------------------------------ API

        /// Match normal: efeito pequeno e delicado numa peça que sai do tabuleiro.
        public void PlayMatch(Vector3 position, Color pieceColor, float cell)
        {
            if (matchRing == null) return;
            Launch(new MatchEffect { position = position, pieceColor = Normalize(pieceColor), cell = cell });
        }

        /// Bomba em área: onda circular, clarão, raios e fragmentos saindo de cada célula atingida.
        /// radiusCells: raio da bomba em casas; cells/colors (opcionais): posição e cor das peças da área.
        public float PlayBomb(Vector3 center, float radiusCells, float cell, IList<Vector3> cells = null, IList<Color> colors = null, bool dimScreen = true)
        {
            if (bombRingThin == null) return 0f;
            var effect = new BombEffect { center = center, radius = Mathf.Max(0.5f, radiusCells), cell = cell, cells = cells, colors = colors, dimScreen = dimScreen };
            Launch(effect);
            return effect.duration;
        }

        /// Line Cleaner: feixe de energia que sai de origin para os dois lados (ou só um). cells: posição de cada casa da linha.
        /// stopA/stopB: o feixe termina na última casa (barreira) em vez de sair do tabuleiro.
        /// heads: desenha também as duas cabeças (no jogo quem desenha é o RocketSplitEffect; o preview usa true).
        public float PlayLine(Vector3 origin, bool horizontal, Vector3 endA, Vector3 endB, bool stopA, bool stopB, IList<Vector3> cells, IList<Color> colors, float cell, bool dimScreen = true, bool heads = false, bool fire = false)
        {
            // fire: combinação (line + line, line + bomba) com a cor de fogo e os raios do Cross-X em vez do raio roxo
            if (lineCore == null) return 0f;
            var effect = new LineEffect { origin = origin, horizontal = horizontal, endA = endA, endB = endB, stopA = stopA, stopB = stopB, cells = cells, colors = colors, cell = cell, dimScreen = dimScreen, violet = line.violet && !fire, electric = fire, heads = heads };
            Launch(effect);
            return effect.duration;
        }

        /// Instante em que a cabeça do line cleaner passa a "along" da origem, num lado de comprimento "side" (até a última casa).
        public float LineTimeAt(float along, float side, float cell)
        {
            var length = Mathf.Max(0.01f, side + line.exitOvershootCells * cell);
            if (!line.easeIn) return along / line.speed;
            return Mathf.Max(0.25f, length / line.speed) * Mathf.Sqrt(Mathf.Clamp01(along / length));
        }

        static Sprite smokePuffSprite, flameBlobSprite;
        // Nuvem de fumaça: vários tufos macios juntos, sem borda marcada.
        static Sprite SmokePuff => smokePuffSprite != null ? smokePuffSprite : smokePuffSprite = Procedural(128, (x, y) =>
        {
            var d2 = x * x + y * y;
            if (d2 >= 1f) return 0f;
            float Tuft(float cx, float cy, float r) { var dx = x - cx; var dy = y - cy; return Mathf.Exp(-(dx * dx + dy * dy) / (r * r)); }
            var a = 0.85f * Tuft(0f, 0.02f, 0.42f) + 0.6f * Tuft(-0.34f, 0.1f, 0.3f) + 0.6f * Tuft(0.33f, -0.06f, 0.31f)
                + 0.5f * Tuft(0.08f, 0.36f, 0.27f) + 0.5f * Tuft(-0.1f, -0.36f, 0.28f) + 0.35f * Tuft(0.36f, 0.34f, 0.2f) + 0.35f * Tuft(-0.38f, -0.3f, 0.2f);
            return Mathf.Clamp01(a) * (1f - d2) * (1f - d2);
        });
        // Labareda cartoon: disco cheio de cor chapada, só a beirada macia.
        static Sprite FlameBlob => flameBlobSprite != null ? flameBlobSprite : flameBlobSprite = Procedural(128, (x, y) => Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) / 0.22f));

        static readonly Dictionary<Texture2D, Sprite> lineHeads = new Dictionary<Texture2D, Sprite>();
        static RocketSplitEffectData lineHeadData;

        static Sprite crossXHead;
        static bool crossXHeadLoaded;

        /// Ponta do míssil do Cross-X (Resources/Boosters/CrossX/head), apontando para +x, com o pivô na borda de trás. null = arte ausente.
        static Sprite CrossXHead()
        {
            if (crossXHeadLoaded && crossXHead != null) return crossXHead;
            crossXHeadLoaded = true;
            var texture = Resources.Load<Texture2D>("Boosters/CrossX/head");
            if (texture == null) return null;
            crossXHead = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0f, 0.5f), 100f);
            crossXHead.hideFlags = HideFlags.HideAndDontSave;
            return crossXHead;
        }

        static Sprite pieceHead;
        static Texture pieceHeadSource;
        /// Altura da ponta nova em relação a line.headSize (a arte da peça ocupa a imagem inteira, sem margem).
        public static float PieceHeadScale = 0.78f;

        /// Ponta do line cleaner tirada da própria peça em uso (metade de cima da cápsula em pé), deitada para apontar
        /// para +x, com o pivô na borda de trás. null = arte ausente (aí vale a ponta antiga).
        public static Sprite PieceLineHead()
        {
            if (!LineV2Entry.TryGetArt(out var frames, out _) || frames[0] == null) return null;
            var art = frames[0];
            // O render horizontal já aponta para +X. Recorte a metade direita sem ler a textura na CPU.
            if (CrimsonLine.IsArt(art) && CrimsonLine.Icon(true) is Sprite across)
            {
                if (pieceHead != null && pieceHeadSource == across.texture) return pieceHead;
                var area = across.rect;
                area.xMin = area.center.x + CrimsonLine.CapStart * area.width;      // só a tampa roxa em ponta (o rolo fica)
                var inset = (1f - CrimsonLine.VisibleWidth) * area.height * .5f;
                area.yMin += inset;
                area.yMax -= inset;
                pieceHead = Sprite.Create(across.texture, area, new Vector2(0f, .5f), 100f, 0, SpriteMeshType.FullRect);
                pieceHead.hideFlags = HideFlags.HideAndDontSave;
                pieceHeadSource = across.texture;
                return pieceHead;
            }
            var source = art.texture;
            if (pieceHead != null && pieceHeadSource == source) return pieceHead;
            // a textura da peça não é legível: copia por uma RenderTexture
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            var before = RenderTexture.active;
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            var rect = art.rect; int w = (int)rect.width, h = (int)rect.height, half = h / 2;
            var copy = new Texture2D(w, half, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(rect.x, rect.y + h - half, w, half), 0, 0);      // metade de cima da arte
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            var from = copy.GetPixels32();
            if (Application.isPlaying) Destroy(copy); else DestroyImmediate(copy);
            var turned = new Color32[half * w];
            for (var y = 0; y < w; y++) for (var x = 0; x < half; x++) turned[y * half + x] = from[x * w + (w - 1 - y)];
            var texture = new Texture2D(half, w, TextureFormat.RGBA32, false) { name = "Ponta do line cleaner", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(turned); texture.Apply(false, true);
            pieceHead = Sprite.Create(texture, new Rect(0, 0, half, w), new Vector2(0f, 0.5f), 100f);
            pieceHead.hideFlags = HideFlags.HideAndDontSave;
            pieceHeadSource = source;
            return pieceHead;
        }

        /// Cabeça do line cleaner (metade da peça) com o pivô na borda de trás, onde sai o fogo. forward = sentido positivo do eixo.
        static Sprite LineHead(bool forward)
        {
            if (lineHeadData == null) lineHeadData = Resources.Load<RocketSplitEffectData>("Effects/RocketSplitEffectData");
            var texture = lineHeadData == null ? null : forward ? lineHeadData.HalfRight : lineHeadData.HalfLeft;
            if (texture == null) return null;
            if (lineHeads.TryGetValue(texture, out var sprite) && sprite != null) return sprite;
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(forward ? 0f : 1f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            lineHeads[texture] = sprite;
            return sprite;
        }

        /// Impacto do girocóptero na peça-alvo: marcador mágico, clarão branco-dourado, estrela de raios e fragmentos na cor da peça.
        public float PlaySeekerImpact(Vector3 position, Color pieceColor, float cell)
        {
            if (seekerFlash == null) return 0f;
            var effect = new SeekerEffect { position = position, pieceColor = Normalize(pieceColor), cell = cell * seeker.impactScale };
            Launch(effect);
            return effect.duration;
        }

        /// Decolagem e rastro mágico do girocóptero: acompanha o transform enquanto ele existir/estiver ativo.
        public void PlaySeekerFlight(Transform follow, float cell)
        {
            if (follow == null) return;
            Launch(new SeekerFlightEffect { follow = follow, cell = cell });
        }

        /// Marcador dourado no alvo enquanto o girocóptero voa até ele.
        public void PlaySeekerMarker(Vector3 position, float seconds, float cell)
        {
            Launch(new SeekerMarkerEffect { position = position, seconds = seconds, cell = cell });
        }

        // ---- Light ball: um efeito por globo (carga → conexões → explosão), achado pelo transform do item.
        public enum CastStyle { Conexoes, Projeteis, Rajada, Raios }

        /// Para testar um estilo sem mexer no prefab (janela de preview): -1 = usa o do Inspector.
        [NonSerialized] public int castStyleOverride = -1;
        public CastStyle CastStyleNow => castStyleOverride >= 0 ? (CastStyle)castStyleOverride : lightBall.castStyle;
        /// Rajada e Raios marcam todas as peças no mesmo instante; o jogo espera a carga e depois o tempo do disparo.
        public bool CastIsVolley => CastStyleNow == CastStyle.Rajada || CastStyleNow == CastStyle.Raios;
        public float CastWindup => CastStyleNow == CastStyle.Raios ? lightBall.rayWindup : lightBall.volleyWindup;
        public float CastSeconds => CastStyleNow == CastStyle.Raios ? lightBall.raySeconds : lightBall.volleySeconds;

        readonly Dictionary<Transform, LightBallEffect> lightBalls = new Dictionary<Transform, LightBallEffect>();

        LightBallEffect LightBallOf(Transform owner)
        {
            if (owner == null || !lightBalls.TryGetValue(owner, out var effect)) return null;
            if (effect.done || effect.Ended) { lightBalls.Remove(owner); return null; }
            return effect;
        }

        /// 1. Carga mágica: aura, raios e anéis arco-íris em volta do globo (segue follow) até detonar ou cancelar.
        public bool PlayLightBallCharge(Transform owner, Transform follow, float cell)
        {
            if (owner == null) return false;
            if (LightBallOf(owner) != null) return true;
            var effect = new LightBallEffect { follow = follow != null ? follow : owner, cell = cell };
            Launch(effect);
            lightBalls[owner] = effect;
            return true;
        }

        /// 2. Conexão luminosa do globo até uma peça; fica acesa até a explosão.
        public bool PlayLightBallBeam(Transform owner, Transform target, Color pieceColor)
        {
            var effect = LightBallOf(owner);
            if (effect == null || target == null) return false;
            effect.AddBeam(target, Normalize(pieceColor));
            return true;
        }

        /// 3. Explosão coordenada: o globo e todas as peças conectadas estouram juntos.
        public bool DetonateLightBall(Transform owner)
        {
            var effect = LightBallOf(owner);
            if (effect == null) return false;
            effect.Detonate();
            // Pedra Arcana: as pedras roxas se soltam e voam para fora
            if (effect.follow != null && ArcaneStone.IsStone(effect.follow.GetComponent<SpriteRenderer>())) PlayArcaneBurst(effect.follow.position, effect.cell);
            return true;
        }

        /// Sequência interrompida: apaga carga e conexões sem explosão.
        public void CancelLightBall(Transform owner)
        {
            var effect = LightBallOf(owner);
            if (effect != null) effect.Cancel();
        }

        /// Combinação de dois light balls: escurece, carrega, órbita, vórtice, explosão, ondas e dissipação.
        /// cells/colors: posição e cor de cada peça que as ondas vão destruir.
        /// "skip": segundos (reais) do roteiro a pular; com plan.ExplodeAt começa direto na explosão (junção de duas poções).
        public DoubleBallPlan PlayDoubleLightBall(Transform ballA, Transform ballB, IList<Vector3> cells, IList<Color> colors, float cell, float skip = 0f)
        {
            if (ballA == null || ballB == null) return null;
            var plan = new DoubleBallPlan { frontOrder = sortingBase - 1, s = doubleBall, cell = cell, homeA = ballA.position, center = (ballA.position + ballB.position) * 0.5f };
            var far = cell;
            if (cells != null)
                foreach (var position in cells)
                {
                    var delta = position - plan.center; delta.z = 0f;
                    far = Mathf.Max(far, delta.magnitude);
                }
            plan.maxDistance = far; plan.maxRadius = far + 0.9f * cell;
            // a bola nova (CosmicOrb) tem a união própria; "skip" é a junção de duas poções, que continua na explosão antiga
            if (LightBallDuo.Enabled && skip <= 0f && CosmicOrb.Active)
            {
                plan.duo = true;
                var duoEffect = new LightBallDuoEffect { plan = plan, ballA = ballA, ballB = ballB };
                plan.cancel = () => { if (!duoEffect.done) duoEffect.duration = Mathf.Min(duoEffect.duration, duoEffect.age); };
                Launch(duoEffect);
                return plan;
            }
            var normalized = new List<Color>();
            if (cells != null) for (var i = 0; i < cells.Count; i++) normalized.Add(Normalize(colors != null && i < colors.Count ? colors[i] : Color.clear));
            var effect = new DoubleLightBallEffect { plan = plan, ballA = ballA, ballB = ballB, cells = cells ?? new List<Vector3>(), colors = normalized };
            plan.cancel = () => { if (!effect.done) effect.duration = Mathf.Min(effect.duration, effect.age); };
            Launch(effect);
            if (skip > 0f) { effect.age = skip; effect.Evaluate(skip); }
            return plan;
        }

        /// Põe um sprite do jogo (os globos) acima da tela escura e abaixo dos brilhos.
        public void RaiseAboveDim(SpriteRenderer renderer)
        {
            if (renderer == null) return;
            renderer.sortingLayerName = sortingLayer;
            renderer.sortingOrder = sortingBase - 1;
        }

        Color Normalize(Color c)
        {
            if (c.a < 0.5f) return confettiColors.Length > 0 ? confettiColors[0] : gold;
            c.a = 1f;
            return c;
        }

        // ------------------------------------------------------------------------------------------ utilidades

        static float Hash(int a, int b)
        {
            unchecked
            {
                var x = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ 0x9E3779B9u;
                x ^= x >> 13; x *= 0x5bd1e995u; x ^= x >> 15;
                return (x & 0xFFFFFF) / 16777216f;
            }
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }
        static Color A(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
        static float Sw(Sprite s) => s == null ? 1f : Mathf.Max(0.01f, s.bounds.size.x);
        static float Sh(Sprite s) => s == null ? 1f : Mathf.Max(0.01f, s.bounds.size.y);

        /// Posiciona um sprite com largura/altura em unidades de mundo (independe do pixels-per-unit da importação).
        static void Place(SpriteRenderer sr, Vector3 pos, float width, float height, Color color, float angle = 0f)
        {
            if (sr == null) return;
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.Euler(0, 0, angle);
            sr.transform.localScale = new Vector3(Mathf.Max(0.0005f, width) / Sw(sr.sprite), Mathf.Max(0.0005f, height) / Sh(sr.sprite), 1f);
            sr.color = color;
        }

        static Sprite solidSprite, sunburstSprite, boldRingSprite;

        static Sprite Solid
        {
            get
            {
                if (solidSprite != null) return solidSprite;
                var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
                for (var i = 0; i < 16; i++) texture.SetPixel(i % 4, i / 4, Color.white);
                texture.Apply();
                solidSprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
                solidSprite.hideFlags = HideFlags.HideAndDontSave;
                return solidSprite;
            }
        }

        // Sprites gerados em código (FullRect, sem recorte em polígono). Usados onde as máscaras do kit são finas demais para a
        // intensidade da referência: estrela de raios, anéis nítidos com brilho e glow redondo.
        static Sprite glowDotSprite, ringCoreSprite, ringHaloSprite;

        static Sprite Procedural(int n, Func<float, float, float> alpha)
        {
            // Aquecimento (PowerUpVfxPlayerPrewarm.cs): só anota o desenho pedido, ou usa os pixels já calculados fora da thread principal.
            if (capturingProcedural) { capturedAlpha = alpha; capturedSize = n; return null; }
            if (!preparedPixels.TryGetValue(alpha, out var pixels) || pixels.Length != n * n) pixels = ProceduralPixels(n, alpha);
            preparedPixels.Remove(alpha);
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// Glow redondo e macio.
        static Sprite GlowDot => glowDotSprite != null ? glowDotSprite : glowDotSprite = Procedural(128, (x, y) =>
        {
            var d2 = x * x + y * y;
            return d2 >= 1f ? 0f : Mathf.Exp(-d2 * 5.5f) * (1f - d2);
        });

        /// Estrela de 16 raios: 8 longos e 8 curtos, cada um uma linha fina e muito clara com um brilho macio ao lado, e um núcleo no meio.
        static Sprite Sunburst
        {
            get
            {
                if (sunburstSprite != null) return sunburstSprite;
                const int n = 512, rays = 16;
                var step = Mathf.PI * 2f / rays;
                sunburstSprite = Procedural(n, (x, y) =>
                {
                    var r = Mathf.Sqrt(x * x + y * y);
                    if (r >= 1f) return 0f;
                    var theta = Mathf.Atan2(y, x);
                    var k = Mathf.RoundToInt(theta / step);
                    var delta = theta - k * step;
                    var perpendicular = r * Mathf.Sin(delta) * (n * 0.5f);     // distância ao raio, em pixels
                    var major = ((k % 2) + 2) % 2 == 0;
                    var reach = major ? 1f : 0.42f;
                    var fade = Mathf.Clamp01(1f - r / reach);
                    var line = Mathf.Exp(-(perpendicular / 1.5f) * (perpendicular / 1.5f)) * Mathf.Pow(fade, 0.35f);
                    var glow = Mathf.Exp(-(perpendicular / 11f) * (perpendicular / 11f)) * 0.16f * Mathf.Pow(fade, 0.9f);
                    return line + glow;
                });
                return sunburstSprite;
            }
        }

        /// Anel nítido (linha fina muito clara + brilho curto). O raio do anel é 0,9 da metade do sprite.
        static Sprite RingCore => ringCoreSprite != null ? ringCoreSprite : ringCoreSprite = Procedural(512, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 1f) return 0f;
            var d = (r - 0.9f) * 256f;
            return Mathf.Exp(-(d / 1.9f) * (d / 1.9f)) + 0.3f * Mathf.Exp(-(d / 9f) * (d / 9f));
        });

        /// Halo largo e macio em volta do anel (para tingir de magenta). O raio do anel é 0,74 da metade do sprite.
        static Sprite RingHalo => ringHaloSprite != null ? ringHaloSprite : ringHaloSprite = Procedural(512, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 1f) return 0f;
            var d = (r - 0.74f) * 256f;
            return 0.85f * Mathf.Exp(-(d / 26f) * (d / 26f));
        });

        // ---- Match: contorno dourado arredondado (destaque da peça) e estrela de 4 pontas (brilho em cruz e faíscas).
        static Sprite matchOutline, crossStar;

        static Sprite MatchOutline => matchOutline != null ? matchOutline : matchOutline = Procedural(256, (x, y) =>
        {
            const float half = 0.62f, corner = 0.24f;
            var qx = Mathf.Abs(x) - (half - corner); var qy = Mathf.Abs(y) - (half - corner);
            var outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            var d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - corner;       // distância à borda do quadrado arredondado
            return 0.9f * Gauss(d, 0.05f) + 0.4f * Gauss(d, 0.15f) + (d < 0f ? 0.22f : 0f);
        });

        static Sprite CrossStar => crossStar != null ? crossStar : crossStar = Procedural(256, (x, y) =>
        {
            var ax = Mathf.Abs(x); var ay = Mathf.Abs(y);
            if (ax >= 1f || ay >= 1f) return 0f;
            var horizontal = Gauss(ay, 0.012f + 0.05f * (1f - ax) * (1f - ax)) * Mathf.Pow(1f - ax, 1.3f);
            var vertical = Gauss(ax, 0.012f + 0.05f * (1f - ay) * (1f - ay)) * Mathf.Pow(1f - ay, 1.3f);
            return horizontal + vertical + 0.8f * Gauss(Mathf.Sqrt(x * x + y * y), 0.13f);
        });

        // ---- Seeker: mira mágica. Aro com quatro aberturas, quatro marcas nos eixos, aro interno tracejado e ponto central.
        static Sprite targetReticle;
        static Sprite TargetReticle => targetReticle != null ? targetReticle : targetReticle = Procedural(256, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 1f) return 0f;
            var theta = Mathf.Atan2(y, x);
            const float quarter = Mathf.PI * 0.5f;
            var toAxis = Mathf.Abs(theta - Mathf.Round(theta / quarter) * quarter);                     // 0 no eixo, 45° na diagonal
            var open = Smooth((Mathf.PI * 0.25f - toAxis - 0.2f) / 0.06f + 1f) * Smooth((Mathf.PI * 0.25f - toAxis) / 0.2f);   // some perto das diagonais
            var a = (Gauss(r - 0.74f, 0.016f) + 0.25f * Gauss(r - 0.74f, 0.06f)) * open;
            if (r > 0.8f && r < 0.97f) a += Gauss(r * Mathf.Sin(toAxis), 0.016f) * Smooth((0.97f - r) / 0.03f);   // marcas nos eixos
            a += Gauss(r - 0.44f, 0.011f) * (Mathf.Cos(theta * 12f) > 0f ? 1f : 0f);                              // aro interno tracejado
            a += 0.9f * Gauss(r, 0.05f);
            return a;
        });

        // ---- Bomba: camadas desenhadas em código. O anel fica em 0,8 da metade do sprite, para os raios dos eixos passarem dele.
        const float BombRing = 0.8f;
        static Sprite bombDisc, bombRingMagenta, bombRingGold, bombRingLine, bombRaysGlow, bombRaysLine, bombCoreWhite;

        static float Gauss(float d, float sigma) => Mathf.Exp(-(d / sigma) * (d / sigma));

        /// Preenchimento violeta do círculo (mais forte perto da borda).
        static Sprite BombDisc => bombDisc != null ? bombDisc : bombDisc = Procedural(256, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            return r < BombRing ? 0.45f + 0.55f * Mathf.Pow(r / BombRing, 2.5f) : Gauss(r - BombRing, 0.07f);
        });
        static Sprite BombRingMagenta => bombRingMagenta != null ? bombRingMagenta : bombRingMagenta = Procedural(512, (x, y) => Gauss(Mathf.Sqrt(x * x + y * y) - BombRing - 0.03f, 0.055f));
        static Sprite BombRingGold => bombRingGold != null ? bombRingGold : bombRingGold = Procedural(512, (x, y) => Gauss(Mathf.Sqrt(x * x + y * y) - BombRing + 0.012f, 0.032f));
        static Sprite BombRingLine => bombRingLine != null ? bombRingLine : bombRingLine = Procedural(512, (x, y) => Gauss(Mathf.Sqrt(x * x + y * y) - BombRing, 0.0075f));
        static Sprite BombRaysGlow => bombRaysGlow != null ? bombRaysGlow : bombRaysGlow = Procedural(512, (x, y) => BombRays(x, y, true));
        static Sprite BombRaysLine => bombRaysLine != null ? bombRaysLine : bombRaysLine = Procedural(512, (x, y) => BombRays(x, y, false));
        static Sprite BombCoreWhite => bombCoreWhite != null ? bombCoreWhite : bombCoreWhite = Procedural(128, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            return 1.7f * Gauss(r, 0.42f) * (1f - Mathf.Clamp01(r));
        });

        /// 8 raios longos afinando para a ponta (os dos eixos passam do anel, as diagonais chegam nele), 8 médios,
        /// risquinhos curtos entre eles e um brilho onde cada raio longo cruza o anel. glow = versão larga e macia.
        static Sprite seekerRaysGlow, seekerRaysLine;
        static Sprite SeekerRaysGlow => seekerRaysGlow != null ? seekerRaysGlow : seekerRaysGlow = Procedural(256, (x, y) => BombRays(x, y, true, false));
        static Sprite SeekerRaysLine => seekerRaysLine != null ? seekerRaysLine : seekerRaysLine = Procedural(256, (x, y) => BombRays(x, y, false, false));

        static float BombRays(float x, float y, bool glow, bool glints = true)
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 1f) return 0f;
            var theta = Mathf.Atan2(y, x);
            var a = 0f;
            const float step = Mathf.PI / 8f;
            var k = Mathf.RoundToInt(theta / step);
            var delta = theta - k * step;
            var p = Mathf.Abs(r * Mathf.Sin(delta));
            var idx = ((k % 16) + 16) % 16;
            var major = idx % 2 == 0;
            var reach = major ? (idx % 4 == 0 ? 0.99f : 0.86f) : 0.42f;
            if (r < reach && Mathf.Cos(delta) > 0f)
            {
                var q = 1f - r / reach;
                var w = (major ? 1f : 0.45f) * (0.0055f + 0.02f * Mathf.Pow(q, 1.4f));
                var end = Mathf.Clamp01(q / 0.1f);
                a += glow ? 0.75f * Gauss(p, w * 3.2f + 0.012f) * end * (0.45f + 0.55f * q) : Gauss(p, w) * end;
            }
            const float step2 = Mathf.PI / 16f;
            var k2 = Mathf.RoundToInt(theta / step2);
            var d2 = theta - k2 * step2;
            if (((k2 % 2) + 2) % 2 == 1)
            {
                var seed = Mathf.Repeat(Mathf.Abs(Mathf.Sin(k2 * 12.9898f) * 43758.5453f), 1f);
                var r1 = 0.3f + 0.1f * seed; var r2 = r1 + 0.16f + 0.1f * seed;
                var seg = Smooth((r - r1) / 0.04f) * (1f - Smooth((r - r2) / 0.06f));
                a += (glow ? 0.25f * Gauss(r * Mathf.Sin(d2), 0.014f) : 0.7f * Gauss(r * Mathf.Sin(d2), 0.0045f)) * seg;
            }
            if (major && glints)
            {
                var dist = Mathf.Sqrt(Mathf.Max(0f, r * r + BombRing * BombRing - 2f * r * BombRing * Mathf.Cos(delta)));
                a += glow ? 0.55f * Gauss(dist, 0.06f) : 0.9f * Gauss(dist, 0.022f);
            }
            return a;
        }

        /// Anel de pontinhos (raio em BombRing), para a explosão de cada peça do light ball.
        static Sprite dottedRing;
        static Sprite DottedRing => dottedRing != null ? dottedRing : dottedRing = Procedural(256, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            const float step = Mathf.PI * 2f / 18f;
            var theta = Mathf.Atan2(y, x);
            var delta = theta - Mathf.Round(theta / step) * step;
            var dist = Mathf.Sqrt(Mathf.Max(0f, r * r + BombRing * BombRing - 2f * r * BombRing * Mathf.Cos(delta)));
            return Gauss(dist, 0.04f);
        });

        /// Cobre a tela com preto (atrás do efeito, acima das peças).
        static void PlaceDim(SpriteRenderer sr, Camera cam, float z, float alpha)
        {
            if (sr == null) return;
            if (cam == null) { sr.color = A(Color.black, 0f); return; }
            var h = cam.orthographicSize * 2f * 1.4f;
            var w = h * Mathf.Max(1f, cam.aspect) * 1.1f;
            Place(sr, new Vector3(cam.transform.position.x, cam.transform.position.y, z), w, h, A(Color.black, alpha));
        }

        Camera ViewCam => viewCamera != null ? viewCamera : Camera.main;

        Sprite Fragment(int i) => fragments != null && fragments.Length > 0 ? fragments[i % fragments.Length] : null;

        // ------------------------------------------------------------------------------------------ fitas procedurais

        const int RibbonSegments = 56;
        static Texture2D ribbonProfile;

        static Texture2D RibbonProfile
        {
            get
            {
                if (ribbonProfile != null) return ribbonProfile;
                const int h = 64;
                ribbonProfile = new Texture2D(4, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (var y = 0; y < h; y++)
                {
                    var v = (y + 0.5f) / h * 2f - 1f;
                    var a = Mathf.Exp(-v * v * 4.5f) * Mathf.Clamp01((1f - Mathf.Abs(v)) * 5f);
                    for (var x = 0; x < 4; x++) ribbonProfile.SetPixel(x, y, new Color(1, 1, 1, a));
                }
                ribbonProfile.Apply();
                return ribbonProfile;
            }
        }

        sealed class Ribbon
        {
            public Mesh mesh;
            public Vector3[] v = new Vector3[2 * (RibbonSegments + 1)];
            public Color[] c = new Color[2 * (RibbonSegments + 1)];
            public Vector2[] uv = new Vector2[2 * (RibbonSegments + 1)];
        }

        static Texture2D smokeTexture;

        static float ValueNoise(float x, float y, int periodX, int seed)
        {
            var xi = Mathf.FloorToInt(x); var yi = Mathf.FloorToInt(y);
            var fx = x - xi; var fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int X(int v) => ((v % periodX) + periodX) % periodX;
            var a = Hash(X(xi) + yi * 57, seed); var b = Hash(X(xi + 1) + yi * 57, seed);
            var c = Hash(X(xi) + (yi + 1) * 57, seed); var d = Hash(X(xi + 1) + (yi + 1) * 57, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// Fumaça mágica em faixas (repete no comprimento): desliza pela cauda para dar a sensação de força saindo do foguete.
        static Texture2D SmokeTexture
        {
            get
            {
                if (smokeTexture != null) return smokeTexture;
                const int w = 256, h = 64;
                smokeTexture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                smokeTexture.wrapModeU = TextureWrapMode.Repeat; smokeTexture.wrapModeV = TextureWrapMode.Clamp;
                var pixels = new Color[w * h];
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        var u = x / (float)w; var v = (y + 0.5f) / h;
                        var n = 0.55f * ValueNoise(u * 4f, v * 3f, 4, 201) + 0.3f * ValueNoise(u * 8f, v * 6f, 8, 202) + 0.15f * ValueNoise(u * 16f, v * 10f, 16, 203);
                        var vv = v * 2f - 1f;
                        var profile = Mathf.Exp(-vv * vv * 2.2f) * Mathf.Clamp01((1f - Mathf.Abs(vv)) * 3f);
                        pixels[y * w + x] = new Color(1, 1, 1, Smooth((n - 0.36f) / 0.34f) * profile);
                    }
                smokeTexture.SetPixels(pixels);
                smokeTexture.Apply();
                return smokeTexture;
            }
        }

        Ribbon MakeRibbon(string label, int order, List<GameObject> owner, Texture texture = null)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(texture != null ? texture : RibbonProfile);
            renderer.sortingLayerName = sortingLayer;
            renderer.sortingOrder = sortingBase + order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", texture != null ? texture : RibbonProfile);
            renderer.SetPropertyBlock(block);
            var ribbon = new Ribbon { mesh = new Mesh { name = "PowerUpRibbon" } };
            ribbon.mesh.MarkDynamic();
            var tris = new int[RibbonSegments * 6];
            for (var i = 0; i < RibbonSegments; i++)
            {
                var a = i * 2;
                tris[i * 6] = a; tris[i * 6 + 1] = a + 1; tris[i * 6 + 2] = a + 2;
                tris[i * 6 + 3] = a + 1; tris[i * 6 + 4] = a + 3; tris[i * 6 + 5] = a + 2;
            }
            for (var i = 0; i <= RibbonSegments; i++)
            {
                ribbon.uv[2 * i] = new Vector2(i / (float)RibbonSegments, 0f);
                ribbon.uv[2 * i + 1] = new Vector2(i / (float)RibbonSegments, 1f);
            }
            ribbon.mesh.vertices = ribbon.v; ribbon.mesh.uv = ribbon.uv; ribbon.mesh.colors = ribbon.c; ribbon.mesh.triangles = tris;
            ribbon.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            filter.sharedMesh = ribbon.mesh;
            owner.Add(go);
            return ribbon;
        }

        // ------------------------------------------------------------------------------------------ efeito base

        abstract class Effect
        {
            public PowerUpVfxPlayer player;
            public float age, duration;
            public bool done;
            protected readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
            protected readonly List<GameObject> objects = new List<GameObject>();

            protected SpriteRenderer Add(Sprite sprite, int order, bool additive = true)
            {
                var sr = player.Rent(sprite, order, additive);
                sprites.Add(sr);
                return sr;
            }

            public void Solo(int index)
            {
                for (var i = 0; i < sprites.Count; i++)
                    if (i != index) { var c = sprites[i].color; c.a = 0f; sprites[i].color = c; }
            }

            public abstract void Begin();
            public abstract void Evaluate(float t);

            protected virtual void OnRelease() { }

            public void Release()
            {
                done = true;
                OnRelease();
                foreach (var sr in sprites) player.Return(sr);
                sprites.Clear();
                foreach (var go in objects)
                {
                    if (go == null) continue;
                    var filter = go.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null) { if (Application.isPlaying) Destroy(filter.sharedMesh); else DestroyImmediate(filter.sharedMesh); }
                    if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
                }
                objects.Clear();
            }
        }

        /// Fragmento que voa com gravidade (confete, caco).
        struct Shard
        {
            public SpriteRenderer sr;
            public Vector3 origin;
            public Vector2 velocity;
            public float spin, size, life, delay;
            public Color color;
        }

        static void UpdateShard(in Shard s, float t, float cell, float gravity)
        {
            var a = t - s.delay;
            if (a < 0f || a > s.life) { s.sr.color = A(Color.white, 0f); return; }
            var f = a / s.life;
            var p = new Vector3(s.origin.x + s.velocity.x * cell * a, s.origin.y + s.velocity.y * cell * a - 0.5f * gravity * cell * a * a, s.origin.z);
            var size = s.size * cell * (1f - 0.4f * f);
            s.sr.transform.position = p;
            s.sr.transform.rotation = Quaternion.Euler(0, 0, s.spin * a);
            s.sr.transform.localScale = new Vector3(size / Sw(s.sr.sprite), size / Sh(s.sr.sprite), 1f);
            s.sr.color = A(s.color, 1f - Smooth((f - 0.55f) / 0.45f));
        }

        // ------------------------------------------------------------------------------------------ MATCH

        /// Match normal: a explosãozinha de cada casa da combinação dupla (anel magenta pequeno, clarão branco-dourado que
        /// vira a cor da peça, estrela e brilhos saindo), mais os confetes na cor da peça. Tamanho e rotação variam de peça para peça.
        sealed class MatchEffect : Effect
        {
            public Vector3 position; public Color pieceColor; public float cell;
            MatchSettings s;
            SpriteRenderer flash, ring, star;
            SpriteRenderer[] sparkles;
            Shard[] confetti;
            int seed;

            public override void Begin()
            {
                s = player.match;
                duration = Mathf.Max(s.duration, s.impactSeconds, 0.12f + s.confettiLife * 1.2f);
                seed = Mathf.RoundToInt(position.x * 100f) * 31 + Mathf.RoundToInt(position.y * 100f);
                ring = Add(BombRingMagenta, 1);
                flash = Add(GlowDot, 2);
                star = Add(CrossStar, 3);
                sparkles = new SpriteRenderer[s.sparkleCount];
                for (var i = 0; i < sparkles.Length; i++) sparkles[i] = Add(CrossStar, 4);
                confetti = new Shard[s.confettiCount];
                for (var i = 0; i < confetti.Length; i++)
                {
                    var angle = Hash(i, 11) * Mathf.PI * 2f;
                    var speed = s.confettiSpeed * (0.45f + 0.75f * Hash(i, 12));
                    var kind = Hash(i, 13);
                    var color = kind < 0.2f ? Color.Lerp(player.white, player.gold, Hash(i, 14))
                        : kind < 0.3f ? player.magenta
                        : kind < 0.65f ? Color.Lerp(pieceColor, Color.white, 0.25f + 0.3f * Hash(i, 15))
                        : Color.Lerp(pieceColor, Color.black, 0.18f * Hash(i, 16));
                    confetti[i] = new Shard
                    {
                        sr = Add(player.Fragment(i), 8, false), origin = position,
                        velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                        spin = (Hash(i, 17) - 0.5f) * 720f, size = s.confettiSize * (0.6f + 0.9f * Hash(i, 18)),
                        life = s.confettiLife * (0.7f + 0.5f * Hash(i, 19)), delay = 0.04f + 0.02f * Hash(i, 20), color = color,
                    };
                }
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var a = t / s.impactSeconds;
                if (a <= 1f)
                {
                    var vary = 0.8f + 0.4f * Hash(seed, 271);
                    var size = cell * s.flashSize * 0.75f * vary * (0.6f + 0.6f * a);
                    Place(flash, position, size, size, A(Color.Lerp(Color.Lerp(Color.white, p.prismGold, 0.4f), pieceColor, a), s.flashAlpha * Mathf.Pow(1f - a, 1.5f)));
                    var ringSize = cell * s.ringSize * vary * (0.45f + 0.55f * EaseOut(a)) / BombRing;
                    Place(ring, position, ringSize, ringSize, A(p.prismMagenta, s.ringAlpha * (1f - a)));
                    var starSize = cell * s.starSize * vary * (0.5f + 0.5f * EaseOut(a));
                    Place(star, position, starSize, starSize, A(Color.Lerp(Color.white, p.prismGold, 0.3f), s.starAlpha * Mathf.Pow(1f - a, 1.6f)), Hash(seed, 272) * 90f);
                    for (var k = 0; k < sparkles.Length; k++)
                    {
                        var id = seed * 3 + k;
                        var angle = (k + Hash(id, 273)) / sparkles.Length * Mathf.PI * 2f + Hash(seed, 274) * 6.28f;
                        var dist = cell * (0.2f + s.sparkleTravel * EaseOut(a)) * (0.7f + 0.6f * Hash(id, 275));
                        var env = Mathf.Sin(Mathf.PI * Mathf.Pow(a, 0.6f));
                        var sparkle = cell * s.sparkleSize * (0.5f + Hash(id, 276)) * (0.5f + 0.5f * env);
                        Place(sparkles[k], position + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f), sparkle, sparkle,
                            A(k % 3 == 0 ? p.prismCyan : k % 3 == 1 ? p.prismPink : Color.Lerp(p.prismGold, Color.white, 0.5f), env));
                    }
                }
                else
                {
                    var off = A(Color.white, 0f);
                    flash.color = off; ring.color = off; star.color = off;
                    for (var k = 0; k < sparkles.Length; k++) sparkles[k].color = off;
                }
                for (var i = 0; i < confetti.Length; i++) UpdateShard(confetti[i], t, cell, s.confettiGravity);
            }
        }

        // ------------------------------------------------------------------------------------------ BOMBA

        sealed class BombEffect : Effect
        {
            public Vector3 center; public float radius, cell; public bool dimScreen = true;
            public IList<Vector3> cells; public IList<Color> colors;
            BombSettings s;
            SpriteRenderer dim, field, warm, haloRing, haloRing2, starB, starA, ring, ring2, flashHot, flashCore;
            SpriteRenderer[] sparkHalo, sparkStar, sparkCore, chunks, dust, flames = new SpriteRenderer[0];
            SpriteRenderer ballRed, ballOrange, ballYellow, magicRingA, magicRingB;
            SpriteRenderer[] magicStar = new SpriteRenderer[0], magicGlow = new SpriteRenderer[0];
            Vector3[] dustAt, flameAt;
            float[] flameDelay, dustDelay;
            Shard[] shards;
            float diameter;
            bool orbs, fireStyle;                          // fireStyle: cores e explosão do Cross-X
            SpriteRenderer[] jets = new SpriteRenderer[0];
            BoltSet bolts;

            public override void Begin()
            {
                s = player.bomb;
                fireStyle = s.fireStyle;
                duration = s.duration;
                diameter = (radius * 2f + 1f) * cell;
                dim = Add(Solid, -2, false);
                // orbes mágicos: luz somada (halo colorido, miolo claro e uma estrela no centro) em vez das bolhas opacas de fogo
                orbs = s.magicOrbs && !fireStyle;
                ballRed = Add(orbs ? GlowDot : FlameBlob, 1, orbs); ballOrange = Add(orbs ? GlowDot : FlameBlob, 2, orbs); ballYellow = Add(orbs ? CrossStar : FlameBlob, 3, orbs);
                field = Add(BombDisc, 0);
                warm = Add(GlowDot, 1);
                haloRing = Add(BombRingMagenta, 2);
                haloRing2 = Add(BombRingGold, 2);
                starB = Add(BombRaysGlow, 3);
                starA = Add(BombRaysLine, 4);
                ring = Add(BombRingLine, 5);
                ring2 = Add(GlowDot, 6);
                flashHot = Add(GlowDot, 7);
                flashCore = Add(BombCoreWhite, 8);
                var n = s.sparkleCount;
                sparkHalo = new SpriteRenderer[n]; sparkStar = new SpriteRenderer[n]; sparkCore = new SpriteRenderer[n];
                for (var i = 0; i < n; i++) { sparkHalo[i] = Add(GlowDot, 9); sparkStar[i] = Add(player.sparkle4, 10); sparkCore[i] = Add(GlowDot, 11); }
                magicRingA = Add(BombRingMagenta, 5); magicRingB = Add(BombRingMagenta, 5);
                magicStar = new SpriteRenderer[player.sparkle4 != null && !fireStyle ? s.magicStars : 0]; magicGlow = new SpriteRenderer[magicStar.Length];
                for (var i = 0; i < magicStar.Length; i++) { magicGlow[i] = Add(GlowDot, 12); magicStar[i] = Add(player.sparkle4, 13); }
                if (fireStyle)
                {
                    jets = new SpriteRenderer[s.fireJets * 3];
                    for (var i = 0; i < jets.Length; i++) jets[i] = Add(FlameBlob, 1 + i % 3, false);
                    if (s.fireBolts > 0)
                    {
                        bolts = new BoltSet(player, objects, 9, s.fireBolts * 2);
                        var x = player.crossX;
                        bolts.Style(x.boltWidth, x.boltGlow, x.boltJag, x.boltCore, x.boltColor);
                    }
                }
                chunks = new SpriteRenderer[s.chunkCount];
                for (var i = 0; i < chunks.Length; i++) chunks[i] = Add(player.Fragment(i), 12, false);

                // Fragmentos: saem de cada célula atingida (ou de pontos na área, se não há lista), em dourado e nas cores das peças.
                var points = cells != null && cells.Count > 0 ? new List<Vector3>(cells) : new List<Vector3>();
                if (points.Count == 0)
                {
                    var count = Mathf.Max(4, Mathf.RoundToInt(radius * radius * 3.14f));
                    for (var i = 0; i < count; i++)
                    {
                        var a = Hash(i, 41) * Mathf.PI * 2f; var d = Mathf.Sqrt(Hash(i, 42)) * radius * cell;
                        points.Add(center + new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0f));
                    }
                }
                var list = new List<Shard>();
                for (var c = 0; c < points.Count; c++)
                {
                    var color = colors != null && c < colors.Count && colors[c].a > 0.5f ? colors[c] : player.confettiColors[c % Mathf.Max(1, player.confettiColors.Length)];
                    var away = points[c] - center; away.z = 0f;
                    var baseDir = away.sqrMagnitude > 1e-4f ? away.normalized : new Vector3(Hash(c, 43) - 0.5f, Hash(c, 44) - 0.5f, 0f).normalized;
                    var perCell = Mathf.Clamp(120 / Mathf.Max(1, points.Count), 1, s.fragmentsPerCell);   // limita o total em bombas gigantes
                    for (var k = 0; k < perCell; k++)
                    {
                        var jitter = (Hash(c * 7 + k, 45) - 0.5f) * 1.6f;
                        var dir = Quaternion.Euler(0, 0, jitter * Mathf.Rad2Deg) * baseDir;
                        var tone = Hash(c * 7 + k, 46);
                        list.Add(new Shard
                        {
                            sr = Add(player.Fragment(c + k), 12, false), origin = points[c],
                            velocity = new Vector2(dir.x, dir.y) * s.fragmentSpeed * (0.5f + 0.8f * Hash(c * 7 + k, 47)),
                            spin = (Hash(c * 7 + k, 48) - 0.5f) * 800f, size = s.fragmentSize * (0.6f + 0.9f * Hash(c * 7 + k, 49)),
                            life = s.fragmentLife * (0.75f + 0.5f * Hash(c * 7 + k, 50)), delay = 0.03f + 0.02f * Hash(c, 51),
                            color = tone < 0.5f ? Color.Lerp(player.gold, player.white, Hash(c + k, 52) * 0.5f) : Color.Lerp(color, Color.white, 0.15f + 0.25f * Hash(c * 7 + k, 53)),
                        });
                    }
                }
                shards = list.ToArray();
                // Poeira violeta que fica em cada célula limpa e some devagar
                var dustCount = Mathf.Min(points.Count, 60);
                dust = new SpriteRenderer[dustCount]; dustAt = new Vector3[dustCount];
                dustDelay = new float[dustCount];
                for (var i = 0; i < dustCount; i++)
                {
                    dust[i] = Add(SmokePuff, 0, false); dustAt[i] = points[i];
                    var reach = points[i] - center; reach.z = 0f;
                    dustDelay[i] = Mathf.Clamp01(reach.magnitude / Mathf.Max(0.01f, diameter * 0.5f)) * s.ringSeconds;
                }
                // Labaredas: nascem em cada casa quando a onda de fogo chega nela
                var burning = s.fireAlpha > 0f ? Mathf.Min(points.Count, 40) : 0;
                var perPoint = Mathf.Clamp(96 / Mathf.Max(1, burning), 1, Mathf.Max(1, s.flamesPerCell));
                if (s.flamesPerCell == 0) burning = 0;
                flames = new SpriteRenderer[burning * perPoint * 3]; flameAt = new Vector3[burning * perPoint]; flameDelay = new float[burning * perPoint];
                for (var i = 0; i < flameAt.Length; i++)
                {
                    var point = points[i / perPoint];
                    flameAt[i] = point + new Vector3(Hash(i, 171) - 0.5f, Hash(i, 172) - 0.5f, 0f) * (0.55f * cell);
                    var reach = point - center; reach.z = 0f;
                    flameDelay[i] = Mathf.Clamp01(reach.magnitude / Mathf.Max(0.01f, diameter * 0.5f)) * s.ringSeconds + 0.06f * Hash(i, 173);
                    for (var k = 0; k < 3; k++) flames[3 * i + k] = Add(orbs ? (k == 2 ? CrossStar : GlowDot) : FlameBlob, 1 + k, orbs);
                }
                duration = Mathf.Max(s.duration, s.ringSeconds + 0.06f + s.flameLife * 1.3f);
            }

            public override void Evaluate(float t)
            {
                var D = diameter;
                var duration = s.duration;          // os tempos da explosão seguem o ajuste; o fogo pode durar um pouco mais
                var fire = player.line;             // mesmas cores do fogo do line cleaner / Cross-X
                // magia: o fogo puxa para violeta por fora, rosa no meio e dourado claro no miolo
                var magic = fireStyle ? 0f : s.magic; var hdr = player.Hdr;
                var fEnd = Color.Lerp(fire.fireEnd, s.magicOuter, magic); var fMid = Color.Lerp(fire.fireMid, s.magicMid, magic); var fHot = Color.Lerp(fire.fireHot, s.magicHot, magic);
                if (orbs) { fEnd = X(fEnd, 0.8f * s.magicOrbGlow); fMid = X(fMid, s.magicOrbGlow); fHot = X(Color.Lerp(fHot, Color.white, 0.4f), s.magicOrbGlow * hdr); }
                var starK = orbs ? 2.4f : 1f;      // o miolo dos orbes é uma estrela, que precisa ser maior que a bolha amarela
                var f = t / duration;
                var growth = EaseOut(Mathf.Clamp01(t / 0.2f));           // a explosão cresce rápido do centro para fora
                var late = Mathf.Clamp01((t - 0.12f) / 0.4f);

                // Tela escura (a explosão brilha mais no escuro)
                PlaceDim(dim, player.ViewCam, center.z, (dimScreen ? s.dimAlpha : 0f) * Smooth(t / 0.05f) * (1f - Smooth((t - duration * 0.5f) / (duration * 0.5f))));

                // Tudo (círculo violeta, anel, raios) cresce junto do centro até a borda da área, segura e some.
                var k3 = 1f - Mathf.Clamp01(t / s.ringSeconds);
                var grow = 0.14f + 0.86f * (1f - k3 * k3 * k3) + 0.05f * Mathf.Clamp01(f);
                var ringRadius = D * 0.5f * 0.97f * grow;
                var S = 2f * ringRadius / BombRing;
                var life = Smooth(t / 0.03f) * (1f - Smooth((t - duration * 0.5f) / (duration * 0.5f)));
                var hot = Smooth(t / 0.02f) * (1f - Smooth((t - duration * 0.27f) / (duration * 0.57f)));
                warm.color = A(Color.white, 0f);
                Place(field, center, S, S, A(Color.Lerp(new Color(1f, 0.4f, 0.06f), new Color(0.5f, 0.18f, 1f), magic), s.auraAlpha * life));
                Place(haloRing, center, S, S, A(Color.Lerp(new Color(1f, 0.28f, 0.05f), player.prismMagenta, magic), 0.45f * s.ringWideAlpha * life));

                // BOLA DE FOGO no centro: vermelho por fora, laranja no meio, amarelo no miolo; abre de uma vez e o amarelo
                // some primeiro, depois o laranja, e o vermelho encolhe por último
                var ballF = Mathf.Clamp01(t / 0.42f);
                var ball = D * s.fireballSize * EaseOut(Mathf.Clamp01(t / 0.1f)) * (1f + 0.06f * Mathf.Sin(t * 40f));
                var ballOuter = ball * (1f - 0.7f * ballF * ballF);
                Place(ballRed, center, ballOuter, ballOuter, A(fEnd, s.fireAlpha * Smooth((1f - ballF) / 0.3f)));
                var ballMiddle = ball * 0.74f * Mathf.Clamp01(1f - ballF / 0.8f);
                Place(ballOrange, center, ballMiddle, ballMiddle, A(fMid, ballMiddle > 0.001f ? s.fireAlpha : 0f));
                var ballInner = ball * 0.48f * Mathf.Clamp01(1f - ballF / 0.55f);
                Place(ballYellow, center, ballInner * starK, ballInner * starK, A(fHot, ballInner > 0.001f ? s.fireAlpha : 0f), orbs ? t * 90f : 0f);

                // LABAREDAS em cada casa: acendem quando a onda chega, sobem um pouco e apagam de dentro para fora
                for (var i = 0; i < flameAt.Length; i++)
                {
                    var red = flames[3 * i]; var orange = flames[3 * i + 1]; var yellow = flames[3 * i + 2];
                    var age = t - flameDelay[i];
                    var flameLife = s.flameLife * (0.7f + 0.6f * Hash(i, 174));
                    if (age < 0f || age > flameLife) { red.color = orange.color = yellow.color = A(Color.white, 0f); continue; }
                    var q = age / flameLife;
                    var at = flameAt[i] + Vector3.up * (0.34f * cell * q);
                    var size = s.flameSize * cell * (0.75f + 0.5f * Hash(i, 175)) * Smooth(q / 0.12f) * (1f + 0.1f * Mathf.Sin(t * 26f + i * 1.3f));
                    var outer = size * (1f - 0.6f * q * q);
                    Place(red, at, outer, outer * 1.2f, A(fEnd, s.fireAlpha * Smooth((1f - q) / 0.3f)));
                    var middle = size * 0.72f * Mathf.Clamp01(1f - q / 0.8f);
                    Place(orange, at + Vector3.up * (0.04f * cell), middle, middle * 1.2f, A(fMid, middle > 0.001f ? s.fireAlpha : 0f));
                    var inner = size * 0.44f * Mathf.Clamp01(1f - q / 0.5f);
                    Place(yellow, at + Vector3.up * (orbs ? 0f : 0.07f * cell), inner * starK, inner * (orbs ? starK : 1.2f), A(fHot, inner > 0.001f ? s.fireAlpha : 0f), orbs ? t * 140f + i * 37f : 0f);
                }
                Place(haloRing2, center, S, S, A(new Color(1f, 0.62f, 0.12f), 0.95f * s.ringThinAlpha * life));
                var bigMagic = radius > 2.5f && !fireStyle;
                var big = radius > 2.5f;                       // duas bombas: sem o clarão branco/laranja do tamanho da área
                var calm = big ? s.bigBlastWhite : 1f;
                Place(starB, center, S, S, A(bigMagic ? new Color(0.62f, 0.3f, 1f) : new Color(1f, 0.55f, 0.1f), s.sunburstAlpha * life * (big ? 0.6f : 1f)), t * s.sunburstSpin);
                Place(starA, center, S, S, A(bigMagic ? new Color(1f, 0.55f, 0.95f) : new Color(1f, 0.86f, 0.5f), s.sunburstAlpha * life * (big ? 0.6f : 1f)), t * s.sunburstSpin);
                Place(ring, center, S, S, A(new Color(1f, 0.88f, 0.55f), s.ringThinAlpha * life));

                // Núcleo: miolo branco, halo amarelo e borda laranja
                var core = D * (0.34f + 0.2f * (1f - k3 * k3 * k3)) * s.coreSize;
                if (big) core = Mathf.Min(core, s.bigBlastCore * cell);
                Place(ring2, center, core * 2.8f, core * 2.8f, A(bigMagic ? new Color(0.5f, 0.2f, 1f) : new Color(1f, 0.5f, 0.1f), 0.55f * s.coreAlpha * hot * calm));
                Place(flashHot, center, core * 1.9f, core * 1.9f, A(bigMagic ? new Color(1f, 0.45f, 0.9f) : new Color(1f, 0.8f, 0.25f), s.coreAlpha * hot * calm));
                Place(flashCore, center, core, core, A(player.white, s.coreAlpha * hot * calm));

                // Partículas saindo do centro: pontinhos dourados pequenos
                for (var i = 0; i < sparkCore.Length; i++)
                {
                    var delay = 0.01f + 0.012f * (i % 9);
                    var sparkLife = duration * (0.55f + 0.3f * Hash(i, 61));
                    var tt = Mathf.Clamp01((t - delay) / sparkLife);
                    var angle = (i / (float)sparkCore.Length) * Mathf.PI * 2f + Hash(i, 62) * 0.5f;
                    var dist = D * 0.5f * (0.1f + 1.0f * EaseOut(tt)) * (0.7f + 0.4f * Hash(i, 63));
                    var env = Mathf.Sin(Mathf.PI * Mathf.Pow(tt, 0.7f));
                    var size = s.sparkleSize * cell * (0.35f + 0.6f * Hash(i, 64)) * (0.6f + 0.4f * env);
                    var pos = center + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f);
                    var pick = Hash(i, 65);
                    var tint = pick < 0.7f ? player.gold : player.white;
                    if (Hash(i, 66) < magic) tint = pick < 0.35f ? player.prismPink : pick < 0.6f ? player.prismCyan : pick < 0.8f ? player.gold : player.white;
                    Place(sparkHalo[i], pos, size * 1.8f, size * 1.8f, A(tint, 0.22f * env));
                    Place(sparkCore[i], pos, size * 0.7f, size * 0.7f, A(Color.Lerp(tint, player.white, 0.5f), 0.95f * env));
                    if (i % 3 == 0 && magic > 0f) Place(sparkStar[i], pos, size * 2.2f, size * 2.2f, A(X(Color.Lerp(tint, player.white, 0.5f), hdr), 0.9f * env * magic), t * 220f + i * 40f);
                    else sparkStar[i].color = A(Color.white, 0f);
                }
                for (var i = 0; i < chunks.Length; i++) chunks[i].color = A(Color.white, 0f);

                // ONDAS MÁGICAS: magenta e ciano, saem logo atrás da onda dourada e passam um pouco da área
                for (var j = 0; j < 2; j++)
                {
                    var wave = j == 0 ? magicRingA : magicRingB;
                    var u = Mathf.Clamp01((t - 0.05f - 0.08f * j) / Mathf.Max(0.1f, s.ringSeconds * 2.4f));
                    var waveSize = D * (0.3f + (0.82f + 0.14f * j) * EaseOut(u)) / BombRing;
                    var waveAlpha = (fireStyle ? 0f : s.magicRingAlpha) * Smooth(u / 0.1f) * (1f - Smooth((u - 0.3f) / 0.7f));
                    Place(wave, center, waveSize, waveSize, A(X(j == 0 ? player.prismMagenta : player.prismCyan, hdr), Mathf.Clamp01(waveAlpha)));
                }
                // ESTRELAS: piscam pela área depois do clarão, girando, nas cores do prisma
                for (var i = 0; i < magicStar.Length; i++)
                {
                    var u = (t - 0.07f - 0.32f * Hash(i, 301) * duration) / (0.26f + 0.2f * Hash(i, 302));
                    if (u <= 0f || u >= 1f) { magicStar[i].color = magicGlow[i].color = A(Color.white, 0f); continue; }
                    var a = Hash(i, 303) * Mathf.PI * 2f; var d = Mathf.Sqrt(Hash(i, 304)) * D * 0.52f;
                    var at = center + new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d + 0.12f * cell * u, 0f);
                    var twinkle = Mathf.Sin(Mathf.PI * u);
                    var starSize = s.magicStarSize * cell * (0.45f + 0.85f * Hash(i, 305)) * twinkle;
                    var pick = Hash(i, 306);
                    var tint = pick < 0.3f ? player.prismPink : pick < 0.55f ? player.prismCyan : pick < 0.75f ? player.prismViolet : pick < 0.9f ? player.gold : player.white;
                    Place(magicGlow[i], at, starSize * 1.5f, starSize * 1.5f, A(tint, 0.4f * twinkle));
                    Place(magicStar[i], at, starSize, starSize, A(X(Color.Lerp(tint, Color.white, 0.55f), hdr), twinkle), (i % 2 == 0 ? 1f : -1f) * t * 160f + Hash(i, 307) * 90f);
                }

                // JATOS DE FOGO (como as caudas dos mísseis do Cross-X): línguas vermelha, laranja e amarela saindo do centro
                var jetCount = jets.Length / 3;
                for (var j = 0; j < jetCount; j++)
                {
                    var angle = (j + 0.5f * Hash(j, 311)) / jetCount * Mathf.PI * 2f;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var u = Mathf.Clamp01(t / (0.34f + 0.1f * Hash(j, 312)));
                    var reach = D * 0.5f * (0.8f + 0.35f * Hash(j, 313)) * EaseOut(u);
                    var thick = cell * 0.6f * (0.8f + 0.4f * Hash(j, 314)) * (1f - 0.7f * u) * (1f + 0.08f * Mathf.Sin(t * 38f + j));
                    var jetAlpha = s.fireAlpha * Smooth(t / 0.02f) * (1f - Smooth((u - 0.55f) / 0.45f));
                    for (var k = 0; k < 3; k++)
                    {
                        var length = reach * (k == 0 ? 1f : k == 1 ? 0.86f : 0.7f);
                        PlaceStreak(jets[3 * j + k], center + direction * (length * 0.5f), direction, length, thick * (k == 0 ? 1f : k == 1 ? 0.66f : 0.36f),
                            A(k == 0 ? fEnd : k == 1 ? fMid : fHot, jetAlpha));
                    }
                }
                // RAIOS do Cross-X saindo do centro
                if (bolts != null)
                {
                    bolts.Begin();
                    var electric = 1f - Smooth(t / 0.32f);
                    if (electric > 0.01f)
                        for (var i = 0; i < s.fireBolts; i++)
                        {
                            var angle = (i + 0.5f * Hash(i, 315)) / s.fireBolts * Mathf.PI * 2f;
                            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                            bolts.Arc(center + direction * (0.3f * cell), center + direction * (D * 0.5f * (0.75f + 0.4f * Hash(i, 316)) * EaseOut(t / 0.14f)), t, 930 + i, electric, cell, 0f, true, 1f);
                        }
                    bolts.End();
                }

                // Fase "limpeza e partículas": poeira violeta em cada célula e cacos saindo das células
                for (var i = 0; i < dust.Length; i++)
                {
                    // fumaça amarelada: nasce quando a onda passa, cresce, gira, sobe um pouco e some
                    var df = Mathf.Clamp01((t - dustDelay[i] - 0.05f) / Mathf.Max(0.1f, base.duration - dustDelay[i] - 0.05f));
                    var size = cell * (0.6f + 0.7f * df) * (0.85f + 0.4f * Hash(i, 91));
                    Place(dust[i], dustAt[i] + Vector3.up * (0.2f * cell * df), size, size,
                        A(Color.Lerp(fire.puffColor, fire.puffColorEnd, df), s.smokeAlpha * Smooth(df / 0.12f) * (1f - Smooth((df - 0.3f) / 0.7f))),
                        Hash(i, 92) * 360f + t * 40f * (i % 2 == 0 ? 1f : -1f));
                }
                for (var i = 0; i < shards.Length; i++) UpdateShard(shards[i], t, cell, s.fragmentGravity);
            }
        }

        // ------------------------------------------------------------------------------------------ SEEKER

        /// 3. Impacto e limpeza: núcleo branco, raios dourados, riscos magenta, anel e fragmentos na cor da peça.
        sealed class SeekerEffect : Effect
        {
            public Vector3 position; public Color pieceColor; public float cell;
            SeekerSettings s;
            SpriteRenderer glowOrange, glowYellow, glowPiece, core, raysGlow, raysLine, streaks, ring, ringGold, shockMagenta, shockCyan;
            SpriteRenderer[] sparkles, sparks;
            Shard[] shards;
            BoltSet bolts;
            bool rocket;                                   // foguete: explosão de fogo e fumaça em vez do estouro mágico
            SpriteRenderer[] smoke = new SpriteRenderer[0];

            public override void Begin()
            {
                s = player.seeker;
                duration = s.duration;
                rocket = SeekerBeetle.RocketMode && SeekerBeetle.HasBat;
                if (rocket)
                {
                    cell *= 1.3f;
                    smoke = new SpriteRenderer[8];
                    for (var i = 0; i < smoke.Length; i++) smoke[i] = Add(GlowDot, 0, false);
                }
                glowPiece = Add(GlowDot, 0);
                glowOrange = Add(GlowDot, 0);
                streaks = Add(SeekerRaysLine, 1);
                shockCyan = Add(BombRingLine, 2);
                shockMagenta = Add(BombRingMagenta, 2);
                ringGold = Add(BombRingGold, 2);
                raysGlow = Add(SeekerRaysGlow, 3);
                raysLine = Add(SeekerRaysLine, 4);
                ring = Add(BombRingLine, 5);
                glowYellow = Add(GlowDot, 6);
                core = Add(BombCoreWhite, 7);
                sparkles = new SpriteRenderer[s.sparkleCount];
                for (var i = 0; i < sparkles.Length; i++) sparkles[i] = Add(CrossStar, 8);
                sparks = new SpriteRenderer[s.sparkCount];
                for (var i = 0; i < sparks.Length; i++) sparks[i] = Add(GlowDot, 8);
                if (s.boltCount > 0 && !rocket) bolts = new BoltSet(player, objects, 9, s.boltCount * 2);
                shards = new Shard[s.fragmentCount];
                for (var i = 0; i < shards.Length; i++)
                {
                    var angle = Hash(i, 81) * Mathf.PI * 2f;
                    var tone = Hash(i, 82);
                    shards[i] = new Shard
                    {
                        sr = Add(player.Fragment(i), 9, false), origin = position,
                        velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (2f + 2.2f * Hash(i, 83)),
                        spin = (Hash(i, 84) - 0.5f) * 720f, size = s.fragmentSize * (0.6f + 0.9f * Hash(i, 85)),
                        life = duration * (0.7f + 0.3f * Hash(i, 86)), delay = 0.02f,
                        color = tone < 0.2f ? Color.Lerp(player.white, player.gold, Hash(i, 87)) : Color.Lerp(pieceColor, Color.white, 0.12f + 0.25f * Hash(i, 88)),
                    };
                }
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var x = Mathf.Clamp01(t / duration);
                var hotA = rocket ? new Color(1f, 0.38f, 0.06f) : p.prismMagenta;
                var hotB = rocket ? new Color(1f, 0.85f, 0.4f) : p.prismCyan;
                var hotC = rocket ? new Color(1f, 0.6f, 0.15f) : p.prismPink;
                // fumaça da explosão: bolas que abrem para fora, sobem um pouco e passam de fogo para cinza
                for (var i = 0; i < smoke.Length; i++)
                {
                    var angle = (i + Hash(i, 96)) / smoke.Length * Mathf.PI * 2f;
                    var away = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (cell * (0.2f + 0.75f * EaseOut(x)) * (0.6f + 0.6f * Hash(i, 97)));
                    var puff = cell * (0.45f + 0.7f * EaseOut(x)) * (0.75f + 0.5f * Hash(i, 98));
                    Place(smoke[i], position + away + Vector3.up * (cell * 0.18f * x), puff, puff,
                        A(Color.Lerp(new Color(1f, 0.72f, 0.38f), new Color(0.36f, 0.34f, 0.38f), Smooth(x / 0.35f)), 0.6f * (1f - x) * Smooth(t / 0.03f)));
                }
                var grow = EaseOut(Mathf.Clamp01(t / 0.14f));
                var life = Smooth(t / 0.02f) * (1f - Smooth((t - 0.12f) / (duration - 0.12f)));
                var hot = Smooth(t / 0.02f) * (1f - Smooth((t - 0.05f) / 0.28f));
                var rays = s.raysSize * cell * (0.35f + 0.65f * grow);
                Place(raysGlow, position, rays, rays, A(new Color(1f, 0.55f, 0.1f), s.raysAlpha * life));
                Place(raysLine, position, rays, rays, A(new Color(1f, 0.9f, 0.6f), s.raysAlpha * life));
                var streak = s.raysSize * 1.25f * cell * (0.3f + 0.7f * grow);
                Place(streaks, position, streak, streak, A(hotA, s.streakAlpha * life), 22.5f);
                var ringDiameter = s.ringSize * cell * (0.35f + 0.65f * EaseOut(Mathf.Clamp01(t / 0.24f)));
                var ringAlpha = 1f - Smooth(t / 0.32f);
                Place(ring, position, ringDiameter / BombRing, ringDiameter / BombRing, A(new Color(1f, 0.9f, 0.6f), ringAlpha));
                Place(ringGold, position, ringDiameter / BombRing, ringDiameter / BombRing, A(Color.Lerp(hotC, p.prismGold, 0.4f), 0.7f * ringAlpha));

                // duas ondas de choque maiores e mais lentas: magenta larga e ciano fina, cada uma no seu ritmo
                var magenta = s.shockSize * cell * (0.25f + 0.75f * EaseOut(Mathf.Clamp01(t / (duration * 0.7f))));
                Place(shockMagenta, position, magenta / BombRing, magenta / BombRing, A(hotA, s.shockAlpha * (1f - Smooth(t / (duration * 0.75f)))));
                var cyan = s.shockSize * 1.2f * cell * (0.2f + 0.8f * EaseOut(Mathf.Clamp01((t - 0.04f) / (duration * 0.85f))));
                Place(shockCyan, position, cyan / BombRing, cyan / BombRing, A(hotB, t > 0.04f ? 0.8f * s.shockAlpha * (1f - Smooth((t - 0.04f) / (duration * 0.85f))) : 0f));

                var c = s.flashSize * cell * (0.6f + 0.4f * grow);
                Place(glowPiece, position, c * 2.6f, c * 2.6f, A(pieceColor, 0.55f * (1f - x) * (1f - x)));
                Place(glowOrange, position, c * 2.4f, c * 2.4f, A(new Color(1f, 0.5f, 0.1f), 0.5f * hot));
                Place(glowYellow, position, c * 1.6f, c * 1.6f, A(new Color(1f, 0.82f, 0.28f), hot));
                Place(core, position, c * 0.9f, c * 0.9f, A(p.white, hot));
                for (var i = 0; i < sparkles.Length; i++)
                {
                    var tt = Mathf.Clamp01((t - 0.03f) / (duration * 0.85f));
                    var angle = (i / (float)Mathf.Max(1, sparkles.Length)) * Mathf.PI * 2f + Hash(i, 89) * 0.8f;
                    var dist = cell * (0.35f + 0.85f * EaseOut(tt)) * (0.75f + 0.4f * Hash(i, 91));
                    var e = Mathf.Sin(Mathf.PI * Mathf.Pow(tt, 0.7f));
                    var size = cell * 0.34f * (0.6f + 0.6f * Hash(i, 90)) * (0.5f + 0.5f * e);
                    Place(sparkles[i], position + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f), size, size,
                        A(i % 3 == 0 ? hotB : i % 3 == 1 ? p.white : Color.Lerp(p.gold, p.white, 0.3f), e));
                }
                // faíscas radiais: riscos de luz que saem rápido e desaceleram
                for (var i = 0; i < sparks.Length; i++)
                {
                    var angle = (i + Hash(i, 92)) / sparks.Length * Mathf.PI * 2f;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var dist = cell * (0.3f + (1.4f + 1.3f * Hash(i, 93)) * EaseOut(x));
                    PlaceStreak(sparks[i], position + direction * dist, direction, cell * 0.45f * Mathf.Max(0.15f, 1f - x), cell * 0.1f,
                        A(i % 3 == 0 ? hotB : i % 3 == 1 ? p.prismGold : hotC, Mathf.Pow(1f - x, 1.3f)));
                }
                if (bolts != null)
                {
                    bolts.Begin();
                    var electric = 1f - Smooth(t / 0.2f);
                    for (var i = 0; i < s.boltCount; i++)
                    {
                        var angle = (i + 0.5f * Hash(i, 94)) / s.boltCount * Mathf.PI * 2f;
                        var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                        bolts.Arc(position + direction * (0.2f * cell), position + direction * ((1.1f + 0.7f * Hash(i, 95)) * cell * EaseOut(t / 0.12f)), t, 900 + i, electric, cell, 0f, true, 1f);
                    }
                    bolts.End();
                }
                for (var i = 0; i < shards.Length; i++) UpdateShard(shards[i], t, cell, 5f);
            }
        }

        /// Alvo mágico: uma mira grande desce girando, fecha e trava na peça (com um clarão quando trava); depois fica pulsando,
        /// com uma mira dourada menor girando ao contrário e pulsos ciano saindo dela, até o girocóptero chegar.
        sealed class SeekerMarkerEffect : Effect
        {
            public Vector3 position; public float seconds, cell;
            SeekerSettings s;
            SpriteRenderer glow, reticle, inner, pulse, flare;

            public override void Begin()
            {
                s = player.seeker;
                duration = seconds + 0.18f;
                glow = Add(GlowDot, 0);
                pulse = Add(BombRingLine, 1);
                reticle = Add(TargetReticle, 2);
                inner = Add(TargetReticle, 2);
                flare = Add(CrossStar, 3);
            }

            public override void Evaluate(float t)
            {
                var p = player;
                var lockIn = Smooth(t / s.markerLockSeconds);
                var alpha = s.markerAlpha * Smooth(t / 0.08f) * (1f - Smooth((t - seconds) / 0.18f));
                var beat = 0.5f + 0.5f * Mathf.Sin(t * 13f);
                var size = s.markerSize * cell * (2.6f - 1.3f * lockIn) * (1f + 0.035f * beat * lockIn);
                Place(reticle, position, size, size, A(p.prismMagenta, alpha), (1f - lockIn) * 160f + t * s.markerSpin);
                Place(inner, position, size * 0.6f, size * 0.6f, A(p.prismGold, alpha * lockIn), -t * s.markerSpin * 1.5f);
                Place(glow, position, size * 1.25f, size * 1.25f, A(p.prismViolet, 0.4f * alpha));
                // pulsos ciano saindo da mira depois que ela trava
                var phase = Mathf.Repeat((t - s.markerLockSeconds) * 2.2f, 1f);
                var pulseSize = s.markerSize * cell * (0.9f + 1.1f * phase) / BombRing;
                Place(pulse, position, pulseSize, pulseSize, A(p.prismCyan, t > s.markerLockSeconds ? 0.6f * alpha * (1f - phase) : 0f));
                // clarão em cruz no instante em que trava, depois um brilho pequeno pulsando no centro
                var snap = 1f - Smooth((t - s.markerLockSeconds) / 0.18f);
                var locked = t >= s.markerLockSeconds * 0.85f ? 1f : 0f;
                var flareSize = s.markerSize * cell * (1.1f + 1.5f * snap) * (0.92f + 0.08f * beat);
                Place(flare, position, flareSize, flareSize, A(Color.Lerp(p.prismGold, p.white, 0.5f + 0.5f * snap), alpha * locked * (0.45f + 0.55f * snap)));
            }
        }

        /// 1. Decolagem e 2. voo com rastro mágico: segue o girocóptero. Termina sozinho quando ele some.
        sealed class SeekerFlightEffect : Effect
        {
            public Transform follow; public float cell;
            SeekerSettings s;
            SpriteRenderer aura, swirlA, swirlB;
            SpriteRenderer[] sparkles;
            Ribbon trail, trailGlow;
            SpriteRenderer[] embers;
            BoltSet bolts;
            readonly List<Vector4> history = new List<Vector4>();
            readonly Vector3[] points = new Vector3[RibbonSegments + 1];
            Vector3 last;
            float lostAt = -1f;
            bool beetle;                                   // escaravelho: o rastro é poeira mágica saindo das asas
            bool rocket;                                   // foguete: lançamento com clarão e fumaça
            bool fireTrail;                                // rastro de fogo e fumaça em vez do rastro mágico
            bool golden;                                   // rastro de fogo dourado: fita longa pelos laços, fumaça clara e faíscas
            float trailSeconds;
            SeekerBeetle rocketRig;                        // o rastro segue o ponto onde o foguete está desenhado (com a pirueta)
            float launchAt = -1f; Vector3 launchPos;
            SpriteRenderer[] puffs = new SpriteRenderer[0], burst = new SpriteRenderer[0];
            SpriteRenderer launchFlash;
            SpriteRenderer[] dust = new SpriteRenderer[0];

            public override void Begin()
            {
                s = player.seeker;
                beetle = follow.GetComponent<SeekerBeetle>() != null;
                rocket = beetle && SeekerBeetle.RocketMode && SeekerBeetle.HasBat;
                golden = rocket && SeekerBeetle.RocketGoldenTrail;
                fireTrail = rocket && !golden && !SeekerBeetle.RocketMagicTrail;
                trailSeconds = golden ? Mathf.Max(s.trailSeconds, SeekerBeetle.RocketGoldenSeconds) : s.trailSeconds;
                rocketRig = rocket ? follow.GetComponent<SeekerBeetle>() : null;
                launchPos = follow.position;
                duration = 12f;
                last = follow.position;
                aura = Add(GlowDot, 0);
                swirlB = Add(BombRingMagenta, 1);
                swirlA = Add(BombRingGold, 1);
                trailGlow = player.MakeRibbon("Rastro (brilho)", 1, objects);
                trail = player.MakeRibbon("Rastro mágico", 2, objects);
                sparkles = new SpriteRenderer[fireTrail ? 0 : beetle ? Mathf.RoundToInt(s.trailSparkles * player.beetle.dustStars) : s.trailSparkles];
                for (var i = 0; i < sparkles.Length; i++) sparkles[i] = Add(CrossStar, 3);
                embers = new SpriteRenderer[beetle ? 0 : s.trailEmbers];
                dust = new SpriteRenderer[beetle && !fireTrail ? player.beetle.dustCount : 0];
                for (var i = 0; i < dust.Length; i++) dust[i] = Add(GlowDot, 3);
                for (var i = 0; i < embers.Length; i++) embers[i] = Add(GlowDot, 3);
                if (s.flightLightning > 0f) bolts = new BoltSet(player, objects, 4, 4);
                if (rocket)
                {
                    puffs = new SpriteRenderer[golden ? 28 : fireTrail ? 18 : 0];
                    for (var i = 0; i < puffs.Length; i++) puffs[i] = Add(golden ? SmokePuff : GlowDot, 0, false);
                    burst = new SpriteRenderer[10];
                    for (var i = 0; i < burst.Length; i++) burst[i] = Add(GlowDot, 0, false);
                    launchFlash = Add(GlowDot, 3);
                }
            }

            Vector3 Sample(float time)
            {
                for (var i = history.Count - 1; i >= 0; i--)
                {
                    if (history[i].w > time) continue;
                    if (i == history.Count - 1) return history[i];
                    var a = history[i]; var b = history[i + 1];
                    var k = Mathf.Clamp01((time - a.w) / Mathf.Max(1e-5f, b.w - a.w));
                    return Vector3.Lerp(a, b, k);
                }
                return history.Count > 0 ? (Vector3)history[0] : last;
            }

            public override void Evaluate(float t)
            {
                var alive = follow != null && follow.gameObject.activeInHierarchy;
                if (alive)
                {
                    last = rocketRig != null ? rocketRig.VisualPosition : follow.position;
                    history.Add(new Vector4(last.x, last.y, last.z, t));
                    while (history.Count > 2 && history[1].w < t - trailSeconds - 0.1f) history.RemoveAt(0);
                }
                else if (lostAt < 0f) { lostAt = t; duration = t + 0.3f; }
                var fade = lostAt < 0f ? 1f : 1f - Smooth((t - lostAt) / 0.3f);
                var ribbonK = rocket ? 1f : beetle ? player.beetle.dustRibbon : 1f;
                // foguete: o lançamento é o instante em que ele sai do lugar
                if (rocket && launchAt < 0f) { if ((last - launchPos).magnitude > 0.06f * cell) launchAt = t; else launchPos = last; }

                // 1. DECOLAGEM: dois anéis achatados (como vistos de cima) abrindo embaixo dele + aura dourada
                var under = last - new Vector3(0f, cell * 0.28f, 0f);
                for (var i = 0; i < 2; i++)
                {
                    var tf = (t - 0.14f * i) / 0.45f;
                    var sr = i == 0 ? swirlA : swirlB;
                    if (tf < 0f || tf > 1f) { sr.color = A(Color.white, 0f); continue; }
                    var w = s.takeoffSize * cell * (0.35f + 0.75f * EaseOut(tf)) / BombRing;
                    Place(sr, under, w, w * 0.38f, A(i == 0 ? new Color(1f, 0.82f, 0.35f) : player.magenta, (beetle ? 0f : s.takeoffAlpha) * Mathf.Pow(1f - tf, 0.8f) * fade));
                }
                Place(aura, last, cell * 1.7f, cell * 1.7f, A(golden ? new Color(1f, 0.66f, 0.16f) : fireTrail ? new Color(1f, 0.5f, 0.12f) : Color.Lerp(player.gold, player.magenta, 0.25f), (golden ? 0.55f : rocket ? 0.4f : beetle ? player.beetle.dustAura : 0.5f) * fade * Smooth(t / 0.2f)));

                // 2. RASTRO MÁGICO: fita pelo caminho percorrido, larga e dourada perto dele, fina e magenta na ponta
                for (var k = 0; k <= RibbonSegments; k++) points[k] = Sample(t - k / (float)RibbonSegments * trailSeconds);
                var travelled = (points[0] - points[RibbonSegments]).magnitude;
                var moving = Smooth(travelled / (0.8f * cell));
                for (var k = 0; k <= RibbonSegments; k++)
                {
                    var q = k / (float)RibbonSegments;
                    var tangent = points[Mathf.Max(0, k - 1)] - points[Mathf.Min(RibbonSegments, k + 1)]; tangent.z = 0f;
                    tangent = tangent.sqrMagnitude > 1e-10f ? tangent.normalized : Vector3.up;
                    var normal = new Vector3(-tangent.y, tangent.x, 0f);
                    var width = s.trailWidth * (golden ? SeekerBeetle.RocketGoldenWidth : rocket ? 0.8f : beetle ? player.beetle.dustRibbonWidth : 1f) * cell * Mathf.Pow(1f - q, golden ? 0.45f : 0.8f) * Smooth(q / 0.04f + 0.3f);
                    trail.v[2 * k] = points[k] - normal * (width * 0.5f); trail.v[2 * k + 1] = points[k] + normal * (width * 0.5f);
                    trailGlow.v[2 * k] = points[k] - normal * (width * 1.6f); trailGlow.v[2 * k + 1] = points[k] + normal * (width * 1.6f);
                    var col = q < 0.35f ? Color.Lerp(Color.Lerp(player.white, player.gold, 0.35f), player.gold, q / 0.35f) : Color.Lerp(player.gold, player.magenta, (q - 0.35f) / 0.5f);
                    if (fireTrail) col = q < 0.25f ? Color.Lerp(new Color(1f, 0.98f, 0.85f), new Color(1f, 0.82f, 0.25f), q / 0.25f) : Color.Lerp(new Color(1f, 0.82f, 0.25f), new Color(1f, 0.3f, 0.05f), (q - 0.25f) / 0.75f);
                    // dourado: miolo quase branco perto do foguete, ouro no meio, laranja na ponta
                    if (golden) col = q < 0.3f ? Color.Lerp(new Color(1f, 1f, 0.88f), new Color(1f, 0.86f, 0.25f), q / 0.3f) : Color.Lerp(new Color(1f, 0.86f, 0.25f), new Color(1f, 0.5f, 0.08f), (q - 0.3f) / 0.7f);
                    col.a = Mathf.Clamp01(ribbonK * s.trailAlpha * fade * moving * Mathf.Pow(1f - q, 0.6f));
                    trail.c[2 * k] = col; trail.c[2 * k + 1] = col;
                    var glowColor = Color.Lerp(new Color(1f, 0.6f, 0.15f), player.violet, Mathf.Clamp01(q * 1.3f));
                    if (fireTrail) glowColor = Color.Lerp(new Color(1f, 0.5f, 0.08f), new Color(0.9f, 0.16f, 0.03f), q);
                    if (golden) glowColor = Color.Lerp(new Color(1f, 0.62f, 0.1f), new Color(1f, 0.32f, 0.04f), q);
                    glowColor.a = Mathf.Clamp01(ribbonK * s.trailGlowAlpha * fade * moving * Mathf.Pow(1f - q, 0.7f));
                    trailGlow.c[2 * k] = glowColor; trailGlow.c[2 * k + 1] = glowColor;
                }
                trail.mesh.vertices = trail.v; trail.mesh.colors = trail.c;
                trailGlow.mesh.vertices = trailGlow.v; trailGlow.mesh.colors = trailGlow.c;

                // Faíscas soltas: nascem no girocóptero, ficam para trás no caminho e se afastam dele em curva
                for (var i = 0; i < embers.Length; i++)
                {
                    var phase = Mathf.Repeat(t * (1.6f + 0.8f * Hash(i, 131)) + Hash(i, 132), 1f);
                    var at = Sample(t - phase * trailSeconds);
                    var ahead = Sample(t - phase * trailSeconds + 0.03f);
                    var along = ahead - at; along.z = 0f;
                    along = along.sqrMagnitude > 1e-10f ? along.normalized : Vector3.up;
                    var side = new Vector3(-along.y, along.x, 0f) * (Hash(i, 133) > 0.5f ? 1f : -1f);
                    var drift = side * (cell * 0.55f * phase * (0.4f + 0.6f * Hash(i, 134)));
                    PlaceStreak(embers[i], at + drift, along, cell * 0.3f * (1f - 0.5f * phase), cell * 0.09f,
                        A(i % 3 == 0 ? player.prismCyan : i % 3 == 1 ? Color.Lerp(player.gold, player.white, 0.4f) : player.prismPink, s.trailAlpha * fade * moving * Mathf.Sin(Mathf.PI * phase)));
                }
                // Pequenas descargas elétricas em volta do girocóptero
                if (bolts != null)
                {
                    bolts.Begin();
                    if (alive)
                        for (var i = 0; i < 2; i++)
                        {
                            var a0 = i * Mathf.PI + t * 2.3f;
                            var a1 = a0 + 1.3f + 0.5f * Mathf.Sin(t * 4f + i);
                            bolts.Arc(last + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * (0.42f * cell), last + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * (0.6f * cell),
                                t, 950 + i, s.flightLightning * fade, cell, 0.22f);
                        }
                    bolts.End();
                }

                // POEIRA MÁGICA (escaravelho): grãos redondos minúsculos que nascem nas duas asas, ficam para trás no caminho,
                // abrem um pouco para os lados, caem de leve e apagam piscando
                for (var i = 0; i < dust.Length; i++)
                {
                    var b = player.beetle;
                    var life = b.dustSeconds * (0.55f + 0.9f * Hash(i, 141));
                    var clock = t / life + Hash(i, 142);
                    var round = Mathf.FloorToInt(clock); var u = clock - round;
                    var bornAt = t - u * life;
                    var at = Sample(bornAt); var ahead = Sample(bornAt + 0.03f);
                    var along = ahead - at; along.z = 0f;
                    along = along.sqrMagnitude > 1e-10f ? along.normalized : Vector3.up;
                    var side = new Vector3(-along.y, along.x, 0f) * (i % 2 == 0 ? 1f : -1f);         // uma asa de cada lado
                    var spread = side * (0.25f + 0.75f * Hash(i, 143 + round)) - along * (0.35f * Hash(i, 144 + round));
                    var pos = at + side * (cell * 0.3f * (0.6f + 0.4f * Hash(i, 146 + round))) + spread * (cell * b.dustSpread * u) + Vector3.down * (cell * 0.16f * u * u);
                    var twinkle = 0.55f + 0.45f * Mathf.Sin(t * 24f + i * 1.7f);
                    var grain = b.dustSize * cell * (0.45f + 0.95f * Hash(i, 145)) * (1f - 0.55f * u);
                    var pick = Hash(i, 147);
                    var tint = pick < 0.34f ? Color.Lerp(player.gold, player.white, 0.45f) : pick < 0.58f ? player.prismPink : pick < 0.8f ? player.prismCyan : player.white;
                    if (golden) tint = pick < 0.5f ? Color.Lerp(player.gold, player.white, 0.45f) : pick < 0.8f ? new Color(1f, 0.62f, 0.18f) : player.white;
                    Place(dust[i], pos, grain, grain, A(X(tint, 1.5f), Mathf.Clamp01(1.3f * fade * moving * twinkle * (1f - u * u) * Smooth(u / 0.06f))));
                }

                // Faíscas piscando ao longo do rastro
                for (var i = 0; i < sparkles.Length; i++)
                {
                    var q = (i + 0.5f) / sparkles.Length;
                    var at = Sample(t - q * trailSeconds) + new Vector3((Hash(i, 121) - 0.5f) * cell * 0.5f, (Hash(i, 122) - 0.5f) * cell * 0.5f, 0f);
                    var twinkle = 0.5f + 0.5f * Mathf.Sin(t * 17f + i * 2.4f);
                    var size = cell * 0.3f * (0.5f + 0.7f * Hash(i, 123)) * (0.6f + 0.4f * twinkle) * (1f - 0.5f * q);
                    Place(sparkles[i], at, size, size, A(i % 3 == 0 ? Color.Lerp(golden ? new Color(1f, 0.6f, 0.15f) : player.magenta, player.white, 0.4f) : Color.Lerp(player.gold, player.white, 0.4f), s.trailAlpha * fade * moving * twinkle * (1f - 0.6f * q)));
                }

                if (!rocket) return;
                // FOGUETE, fumaça do rastro: bolas que nascem no caminho, crescem, sobem um pouco e passam de fogo para cinza
                for (var i = 0; i < puffs.Length; i++)
                {
                    var life = (golden ? 0.75f : 0.45f) * (0.7f + 0.6f * Hash(i, 151));
                    var clock = t / life + Hash(i, 152);
                    var round = Mathf.FloorToInt(clock); var u = clock - round;
                    var bornAt = t - u * life;
                    if (launchAt < 0f || bornAt < launchAt || (lostAt >= 0f && bornAt > lostAt)) { puffs[i].color = A(Color.white, 0f); continue; }
                    var offset = new Vector3(Hash(i, 153 + round) - 0.5f, Hash(i, 154 + round) - 0.5f, 0f) * (cell * 0.22f * (0.4f + u)) + Vector3.up * (cell * 0.12f * u);
                    var size = cell * (0.2f + 0.5f * u) * (0.7f + 0.6f * Hash(i, 155));
                    // dourado: fumaça de desenho, laranja perto do fogo e creme depois (não fica cinza)
                    var smoke = golden ? Color.Lerp(new Color(1f, 0.6f, 0.22f), new Color(1f, 0.86f, 0.68f), Smooth(u / 0.45f)) : Color.Lerp(new Color(1f, 0.8f, 0.55f), new Color(0.8f, 0.8f, 0.84f), Smooth(u / 0.3f));
                    Place(puffs[i], Sample(bornAt) + offset, size, size, A(smoke, (golden ? 0.62f : 0.5f) * (1f - u) * Smooth(u / 0.08f)));
                }
                // FOGUETE, lançamento: clarão, anel de choque e fumaça abrindo rente ao chão no ponto de saída
                var lt = launchAt < 0f ? -1f : t - launchAt;
                for (var i = 0; i < burst.Length; i++)
                {
                    if (lt < 0f || lt > 0.6f) { burst[i].color = A(Color.white, 0f); continue; }
                    var x = lt / 0.6f;
                    var angle = (i + Hash(i, 161)) / burst.Length * Mathf.PI * 2f;
                    var away = new Vector3(Mathf.Cos(angle), 0.45f * Mathf.Sin(angle), 0f) * (cell * (0.2f + 0.8f * EaseOut(x)) * (0.7f + 0.5f * Hash(i, 162)));
                    var size = cell * (0.3f + 0.5f * EaseOut(x)) * (0.75f + 0.5f * Hash(i, 163));
                    Place(burst[i], launchPos + away, size, size, A(Color.Lerp(new Color(1f, 0.85f, 0.6f), new Color(0.82f, 0.82f, 0.86f), Smooth(x / 0.25f)), 0.6f * Mathf.Pow(1f - x, 1.2f)));
                }
                if (lt >= 0f && lt < 0.22f)
                {
                    var flash = cell * (0.8f + 1.6f * EaseOut(lt / 0.22f));
                    Place(launchFlash, launchPos, flash, flash, A(new Color(1f, 0.76f, 0.3f), 0.9f * (1f - lt / 0.22f)));
                }
                else launchFlash.color = A(Color.white, 0f);
                if (lt >= 0f && lt < 0.32f)
                {
                    var ring = cell * (0.4f + 1.5f * EaseOut(lt / 0.32f)) / BombRing;
                    Place(swirlA, launchPos, ring, ring, A(new Color(1f, 0.8f, 0.4f), 0.8f * (1f - lt / 0.32f)));
                }
            }
        }

        // Light Ball e combinação dupla: ver PowerUpVfxPlayerLightBall.cs

        // ------------------------------------------------------------------------------------------ LINE CLEANER

        /// Quanto do recheio do feixe do line cleaner é desenhado (labaredas, fumaça, faíscas, fragmentos, raios).
        /// 1 = tudo, como era (pesado: centenas de sprites por feixe); menor = mais leve.
        public static float LineDetail = 0.35f;
        /// A labareda de fora do rastro (a mais escura, que parecia fumaça). false = só o laranja e o amarelo.
        public static bool LineOuterFlame = false;

        sealed class LineEffect : Effect
        {
            static float Detail => Mathf.Clamp(LineDetail, 0.1f, 1f);
            static bool Lite => LineDetail < 0.99f;
            public bool violet;                // v2 do line cleaner: raio roxo emissivo em vez do fogo dourado
            public Vector3 origin, endA, endB; public bool horizontal, stopA, stopB;
            public IList<Vector3> ends;          // Cross-X: um braço para cada ponta (em vez de endA/endB)
            public bool electric;                // Cross-X: raios correndo pela cauda
            BoltSet bolts;
            public IList<Vector3> cells; public IList<Color> colors; public float cell; public bool dimScreen = true, heads;
            LineSettings s;

            sealed class Beam
            {
                public Vector3 dir; public float length, angle; public float startOffset;
                public float time;                       // tempo de voo até o fim do caminho
                public SpriteRenderer tip, warm, head;
                public SpriteRenderer[] flames = new SpriteRenderer[0], puffs = new SpriteRenderer[0];
                public Ribbon halo, mid, core;
                public Ribbon[] smoke;
                public SpriteRenderer[] particles;
            }

            /// Molda uma fita reta atrás da frente do feixe: larga na frente, afunilando até a ponta da cauda.
            void Shape(Ribbon ribbon, Vector3 head, Vector3 dir, Vector3 perp, float length, float width, float taper, Color color, float alpha, float alphaFall,
                float softNose, float wobble, float wobblePhase, bool scroll, float uScale, float uOffset)
            {
                for (var k = 0; k <= RibbonSegments; k++)
                {
                    var q = k / (float)RibbonSegments;                     // 0 = frente, 1 = ponta da cauda
                    var w = width * Mathf.Pow(1f - q, taper) * (1f + wobble * Mathf.Sin(q * 11f + wobblePhase));
                    var at = head - dir * (q * length);
                    var half = perp * (w * 0.5f);
                    ribbon.v[2 * k] = at - half; ribbon.v[2 * k + 1] = at + half;
                    var a = alpha * Mathf.Pow(1f - q, alphaFall) * (softNose > 0f ? Smooth(q / softNose) : 1f);
                    var col = new Color(color.r, color.g, color.b, Mathf.Clamp01(a));
                    ribbon.c[2 * k] = col; ribbon.c[2 * k + 1] = col;
                    if (scroll) { ribbon.uv[2 * k] = new Vector2(q * uScale + uOffset, 0f); ribbon.uv[2 * k + 1] = new Vector2(q * uScale + uOffset, 1f); }
                }
                ribbon.mesh.vertices = ribbon.v; ribbon.mesh.colors = ribbon.c;
                if (scroll) ribbon.mesh.uv = ribbon.uv;
            }

            sealed class CellHit
            {
                public float time; public Vector3 position; public bool beamB;
                public SpriteRenderer ring, puff;
                public Shard[] shards;
            }

            SpriteRenderer dim;
            readonly List<Beam> beams = new List<Beam>();
            readonly List<CellHit> hits = new List<CellHit>();

            Beam MakeBeam(Vector3 end, bool stop)
            {
                var to = end - origin; to.z = 0f;
                var overshoot = stop ? 0.3f * cell : s.exitOvershootCells * cell;
                var dist = to.magnitude;
                if (dist < 0.01f) return null;
                var dir = to / dist;
                var beam = new Beam { dir = dir, length = dist + overshoot, angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg };
                beam.time = s.easeIn ? Mathf.Max(0.25f, beam.length / s.speed) : beam.length / s.speed;
                if (dim == null) dim = Add(Solid, -2, false);
                // fumaça amarelada e labaredas ancoradas no caminho: nascem quando a cabeça passa e ficam para trás
                beam.puffs = new SpriteRenderer[Mathf.Min(Lite ? 10 : 32, Mathf.CeilToInt(beam.length / cell * s.puffsPerCell * Detail))];
                for (var i = 0; i < beam.puffs.Length; i++) beam.puffs[i] = Add(SmokePuff, 0, false);
                beam.flames = new SpriteRenderer[3 * Mathf.Min(Lite ? 18 : 54, Mathf.CeilToInt(beam.length / cell * s.flamesPerCell * Detail))];
                for (var i = 0; i < beam.flames.Length; i++) { beam.flames[i] = Add(FlameBlob, 1 + i % 3, false); if (i % 3 == 0 && !LineOuterFlame) beam.flames[i].enabled = false; }
                beam.warm = Add(GlowDot, 0);
                beam.halo = player.MakeRibbon("Cauda (halo)", 1, objects);
                beam.smoke = new Ribbon[5];
                for (var i = 0; i < beam.smoke.Length; i++) beam.smoke[i] = Lite && i != 1 && i != 4 ? null : player.MakeRibbon("Aura esfumaçada " + i, 2, objects, SmokeTexture);      // leve: só duas faixas
                beam.mid = player.MakeRibbon("Cauda (meio)", 3, objects);
                beam.core = player.MakeRibbon("Cauda (núcleo neon)", 4, objects);
                beam.particles = new SpriteRenderer[Lite ? Mathf.RoundToInt(ParticleCount * Detail * 0.7f) : ParticleCount];
                for (var i = 0; i < beam.particles.Length; i++) beam.particles[i] = Add(GlowDot, 5);
                beam.tip = Add(player.lineTip, 6);
                if (heads)
                {
                    // a cabeça aponta para +x na arte; cada braço gira para o seu sentido. Vários braços = Cross-X, que tem a ponta própria
                    var own = PieceLineHead();
                    var sprite = ends != null ? CrossXHead() ?? own ?? LineHead(true) : own ?? LineHead(true);
                    if (sprite != null) beam.head = Add(sprite, 8, false);
                }
                beams.Add(beam);
                return beam;
            }

            public override void Begin()
            {
                s = player.line;
                if (ends != null) foreach (var end in ends) MakeBeam(end, false);
                else { MakeBeam(endA, stopA); MakeBeam(endB, stopB); }
                var longestTime = 0f;
                foreach (var made in beams) longestTime = Mathf.Max(longestTime, made.time);
                if (electric)
                {
                    bolts = new BoltSet(player, objects, 5, beams.Count * 10);
                    var x = player.crossX;
                    bolts.Style(x.boltWidth, x.boltGlow, x.boltJag, x.boltCore, x.boltColor);
                }
                duration = longestTime + Mathf.Max(s.retractSeconds + 0.35f, s.puffLife * 1.25f + 0.1f);

                if (cells != null)
                    for (var i = 0; i < cells.Count; i++)
                    {
                        var rel = cells[i] - origin; rel.z = 0f;
                        // cada casa pertence ao braço que aponta para ela
                        Beam beam = null; var best = -2f;
                        foreach (var candidate in beams)
                        {
                            var facing = rel.sqrMagnitude < 1e-6f ? 0f : Vector3.Dot(rel.normalized, candidate.dir);
                            if (facing > best) { best = facing; beam = candidate; }
                        }
                        if (beam == null) continue;
                        var along = Mathf.Max(0f, Vector3.Dot(rel, beam.dir));
                        var hit = new CellHit { time = TimeAt(beam, along), position = cells[i] };
                        hit.ring = Add(player.lineBreakRing, 6);
                        hit.puff = Add(player.dot, 7);
                        var color = colors != null && i < colors.Count && colors[i].a > 0.5f ? colors[i] : player.confettiColors[i % Mathf.Max(1, player.confettiColors.Length)];
                        hit.shards = new Shard[Lite ? Mathf.Min(s.fragmentsPerCell, Mathf.Max(2, Mathf.RoundToInt(s.fragmentsPerCell * Detail))) : s.fragmentsPerCell];
                        for (var k = 0; k < hit.shards.Length; k++)
                        {
                            var perp = Quaternion.Euler(0, 0, 90f) * beam.dir;
                            var side = Hash(i * 13 + k, 71) < 0.5f ? 1f : -1f;
                            var dir = (perp * side + beam.dir * (Hash(i * 13 + k, 72) - 0.3f)).normalized;
                            var tone = Hash(i * 13 + k, 73);
                            hit.shards[k] = new Shard
                            {
                                sr = Add(player.Fragment(i + k), 9, false), origin = cells[i],
                                velocity = new Vector2(dir.x, dir.y) * s.fragmentSpeed * (0.5f + 0.8f * Hash(i * 13 + k, 74)),
                                spin = (Hash(i * 13 + k, 75) - 0.5f) * 720f, size = s.fragmentSize * (0.6f + 0.9f * Hash(i * 13 + k, 76)),
                                life = s.fragmentLife * (0.75f + 0.5f * Hash(i * 13 + k, 77)), delay = hit.time,
                                color = tone < 0.25f ? Color.Lerp(player.white, player.gold, Hash(i + k, 78)) : Color.Lerp(color, Color.white, 0.15f + 0.25f * Hash(i * 13 + k, 79)),
                            };
                        }
                        hits.Add(hit);
                    }
            }

            // cores do rastro: fogo dourado (X e o line antigo) ou o raio roxo da v2
            Color fHot => violet ? player.line.violetHot : player.line.fireHot;
            Color fMid => violet ? player.line.violetMid : player.line.fireMid;
            Color fEnd => violet ? player.line.violetEnd : player.line.fireEnd;
            Color puffA => violet ? Color.Lerp(player.line.violetMid, Color.white, 0.25f) : player.line.puffColor;
            Color puffB => violet ? player.line.violetEnd : player.line.puffColorEnd;
            Color V(Color fire, Color magic) => violet ? magic : fire;
            int ParticleCount => violet ? Mathf.RoundToInt(player.line.particleCount * player.line.violetParticles) : player.line.particleCount;

            public override void Evaluate(float t)
            {
                var dimK = Smooth(t / 0.08f) * (1f - Smooth((t - (duration - 0.45f)) / 0.45f));
                PlaceDim(dim, player.ViewCam, origin.z, (dimScreen ? s.dimAlpha : 0f) * dimK);
                if (bolts != null) bolts.Begin();
                foreach (var beam in beams) EvaluateBeam(beam, t);
                if (bolts != null) bolts.End();

                foreach (var hit in hits)
                {
                    var a = t - hit.time;
                    var rf = a / s.breakRingSeconds;
                    if (a >= 0f && rf <= 1f)
                    {
                        var size = Mathf.Lerp(0.35f, 1f, EaseOut(rf)) * s.breakRingSize * cell;
                        Place(hit.ring, hit.position, size, size, A(Color.Lerp(player.white, player.magenta, rf), 0.95f * (1f - rf)));
                        var puffSize = cell * 0.9f * (0.6f + 0.7f * rf);
                        Place(hit.puff, hit.position, puffSize, puffSize, A(Color.Lerp(player.white, player.gold, 0.4f), 0.7f * (1f - rf) * (1f - rf)));
                    }
                    else { hit.ring.color = A(Color.white, 0f); hit.puff.color = A(Color.white, 0f); }
                    for (var k = 0; k < hit.shards.Length; k++) UpdateShard(hit.shards[k], t, cell, s.fragmentGravity);
                }
            }

            /// Instante em que a cabeça passa a "along" da origem (inverso do movimento).
            float TimeAt(Beam beam, float along) => s.easeIn ? beam.time * Mathf.Sqrt(Mathf.Clamp01(along / beam.length)) : along / s.speed;

            void EvaluateBeam(Beam beam, float t)
            {
                var progress = Mathf.Clamp01(t / beam.time);
                var travelled = beam.length * (s.easeIn ? progress * progress : progress);
                var arrived = beam.time;
                var retract = Mathf.Clamp01((t - arrived) / s.retractSeconds);
                var tail = Mathf.Min(s.tailCells * cell, travelled) * (1f - Smooth(retract));
                var head = origin + beam.dir * travelled;
                var center = head - beam.dir * (tail * 0.5f);
                var perp = Quaternion.Euler(0, 0, 90f) * beam.dir;
                var fade = 1f - Smooth(retract);
                var pulse = 0.9f + 0.1f * Mathf.Sin(t * 30f);

                var length = Mathf.Max(0.01f, tail);
                var show = fade * Smooth(tail / (0.6f * cell));

                // FUMAÇA AMARELADA: nuvens que nascem onde a cabeça passou, crescem, giram, sobem um pouco e somem
                for (var j = 0; j < beam.puffs.Length; j++)
                {
                    var h1 = Hash(j, 141); var h2 = Hash(j, 142);
                    var along = (j + 0.5f) / beam.puffs.Length * beam.length;
                    var age = t - TimeAt(beam, along) - 0.05f;
                    var life = s.puffLife * (0.75f + 0.5f * h1);
                    if (age < 0f || age > life) { beam.puffs[j].color = A(Color.white, 0f); continue; }
                    var f = age / life;
                    var at = origin + beam.dir * along + perp * ((h2 - 0.5f) * 0.5f * cell) + Vector3.up * (0.22f * cell * f);
                    var size = s.puffSize * cell * (0.5f + 0.9f * f) * (0.75f + 0.5f * h2);
                    Place(beam.puffs[j], at, size, size, A(Color.Lerp(puffA, puffB, f), s.puffAlpha * Smooth(f / 0.12f) * (1f - Smooth((f - 0.35f) / 0.65f))),
                        h1 * 360f + t * 40f * (j % 2 == 0 ? 1f : -1f));
                }

                // LABAREDAS cartoon: em cada ponto do rastro, vermelho por fora, laranja no meio e amarelo no miolo;
                // o amarelo some primeiro, depois o laranja, e o vermelho encolhe por último
                var flameCount = beam.flames.Length / 3;
                for (var i = 0; i < flameCount; i++)
                {
                    var h1 = Hash(i, 131); var h2 = Hash(i, 132); var h3 = Hash(i, 133);
                    var along = (i + 0.5f) / flameCount * beam.length;
                    var age = t - TimeAt(beam, along);
                    var life = s.flameLife * (0.7f + 0.6f * h1);
                    var red = beam.flames[3 * i]; var orange = beam.flames[3 * i + 1]; var yellow = beam.flames[3 * i + 2];
                    if (age < 0f || age > life) { red.color = orange.color = yellow.color = A(Color.white, 0f); continue; }
                    var f = age / life;
                    var at = origin + beam.dir * (along - 0.3f * cell * f) + perp * ((h2 - 0.5f) * 2f * s.flameSpread * cell * (1f + 0.6f * f));
                    var size = s.flameSize * cell * (0.75f + 0.5f * h3) * (1f + 0.1f * Mathf.Sin(t * 26f + i * 1.3f));
                    var outer = size * (1f - 0.6f * f * f);
                    Place(red, at, outer * 1.25f, outer, A(fEnd, Smooth((1f - f) / 0.3f)), beam.angle);
                    var middle = size * 0.72f * Mathf.Clamp01(1f - f / 0.8f);
                    Place(orange, at + beam.dir * (0.04f * cell), middle * 1.25f, middle, A(fMid, middle > 0.001f ? 1f : 0f), beam.angle);
                    var inner = size * 0.44f * Mathf.Clamp01(1f - f / 0.5f);
                    Place(yellow, at + beam.dir * (0.07f * cell), inner * 1.25f, inner, A(fHot, inner > 0.001f ? 1f : 0f), beam.angle);
                }

                // CAUDA como a da flecha: larga na frente e afunilando; halo translúcido, corpo dourado e centro neon
                Shape(beam.halo, head, beam.dir, perp, length, s.glowWidth * cell, 0.8f, V(Color.Lerp(player.gold, new Color(1f, 0.55f, 0.12f), 0.3f), new Color(0.62f, 0.22f, 1f)), s.glowAlpha * show * pulse, 0.55f, 0f, 0f, 0f, false, 0f, 0f);
                Shape(beam.mid, head, beam.dir, perp, length, s.coreWidth * 2.1f * cell, 0.85f, V(new Color(1f, 0.56f, 0.1f), new Color(0.8f, 0.32f, 1f)), 0.95f * s.coreAlpha * show, 0.35f, 0f, 0f, 0f, false, 0f, 0f);
                Shape(beam.core, head, beam.dir, perp, length, s.coreWidth * cell, 0.9f, V(Color.Lerp(player.white, player.gold, 0.12f), X(new Color(0.98f, 0.92f, 1f), player.Hdr)), s.coreAlpha * show, 0.25f, 0f, 0f, 0f, false, 0f, 0f);

                // AURA esfumaçada por cima (roxo, roxo escuro e amarelo): desliza sem parar da frente até a ponta da cauda
                var scale = length / (cell * 3.2f);
                // (a aura roxa saiu: a cauda agora é só fogo) duas faixas de fogo vermelho-alaranjado no lugar
                if (beam.smoke[0] != null) Shape(beam.smoke[0], head, beam.dir, perp, length, s.fireWidth * 1.35f * cell, 0.7f, fEnd, 0.55f * s.fireAlpha * show, 0.5f, 0.06f, 0.14f, t * 9f, true, scale, -t * s.smokeSpeed);
                Shape(beam.smoke[1], head, beam.dir, perp, length, s.fireWidth * 1.1f * cell, 0.7f, fMid, 0.6f * s.fireAlpha * show, 0.45f, 0.08f, 0.18f, -t * 7f + 2f, true, scale * 0.7f, -t * s.smokeSpeed * 0.7f + 0.37f);
                if (beam.smoke[2] != null) Shape(beam.smoke[2], head, beam.dir, perp, length, s.smokeWidth * 0.7f * cell, 0.8f, V(Color.Lerp(player.gold, player.white, 0.15f), new Color(0.86f, 0.6f, 1f)), 0.4f * s.smokeAlpha * show, 0.6f, 0.05f, 0.12f, t * 12f + 4f, true, scale * 1.3f, -t * s.smokeSpeed * 1.35f + 0.71f);
                Place(beam.warm, head - beam.dir * (length * 0.25f), Mathf.Max(length * 0.9f, cell), s.glowWidth * cell * 1.5f, A(V(new Color(1f, 0.6f, 0.15f), new Color(0.6f, 0.25f, 1f)), (violet ? 0.3f : 0.12f) * show), beam.angle);

                // FOGO amarelo esfumaçado: duas camadas quentes mais perto do centro, deslizando mais rápido e tremulando
                var flicker = 0.85f + 0.15f * Mathf.Sin(t * 37f);
                if (beam.smoke[3] != null) Shape(beam.smoke[3], head, beam.dir, perp, length, s.fireWidth * cell, 0.75f, V(new Color(1f, 0.62f, 0.14f), new Color(0.82f, 0.36f, 1f)), s.fireAlpha * show * flicker, 0.45f, 0.04f, 0.2f, t * 15f + 1f, true, scale * 1.1f, -t * s.smokeSpeed * 1.7f + 0.19f);
                Shape(beam.smoke[4], head, beam.dir, perp, length, s.fireWidth * 0.62f * cell, 0.85f, V(new Color(1f, 0.86f, 0.35f), new Color(1f, 0.72f, 1f)), s.fireAlpha * show, 0.4f, 0.03f, 0.16f, -t * 18f + 3f, true, scale * 1.6f, -t * s.smokeSpeed * 2.2f + 0.53f);

                // PARTÍCULAS redondas pequenas: nascem no centro da cauda e saem para fora, em todo o comprimento
                for (var i = 0; i < beam.particles.Length; i++)
                {
                    var h1 = Hash(i, 111); var h2 = Hash(i, 112); var h3 = Hash(i, 113);
                    var phase = Mathf.Repeat(t * s.particleRate * (0.7f + 0.6f * h2) + h1 * 7f, 1f);
                    var q = Mathf.Clamp01(0.04f + 0.9f * h3 + 0.08f * phase);
                    var side = i % 2 == 0 ? 1f : -1f;
                    var offset = side * (0.04f + phase * s.particleSpread * (0.5f + 0.5f * h2)) * cell * (1f - 0.45f * q);
                    var size = s.particleSize * cell * (0.55f + 0.9f * h1) * (1f - 0.55f * phase);
                    var tone = violet && h2 > 0.8f ? (h2 > 0.9f ? player.prismCyan : s.violetSpark) : h2 < 0.5f ? Color.Lerp(fHot, player.white, 0.35f) : h2 < 0.8f ? fHot : fMid;      // faíscas de fogo
                    Place(beam.particles[i], head - beam.dir * (q * length) + perp * offset, size, size, A(tone, show * Mathf.Sin(Mathf.PI * Mathf.Pow(phase, 0.6f)) * (1f - 0.5f * q)));
                }

                // Frente de impacto: acompanha o ponto de limpeza
                // RAIOS (Cross-X): um correndo por dentro da cauda inteira, outro mais curto, e ramos saltando para os lados
                if (bolts != null && show > 0.01f)
                {
                    var seed = 1000 + beams.IndexOf(beam) * 20;
                    bolts.Arc(head, head - beam.dir * length, t, seed, 0.95f * show, cell, 0.03f, true, 0.85f);
                    if (!Lite) bolts.Arc(head - beam.dir * (0.12f * length), head - beam.dir * (0.7f * length), t, seed + 1, 0.75f * show, cell, -0.05f, true, 0.6f);
                    var slot = Mathf.FloorToInt(t * 14f);
                    for (var j = 0; j < (Lite ? 1 : 2); j++)
                    {
                        var from = head - beam.dir * ((0.08f + 0.8f * Hash(j, seed + 3 + slot)) * length);
                        var reach = (j % 2 == 0 ? 1f : -1f) * (0.22f + 0.24f * Hash(j, seed + 7 + slot)) * cell;
                        bolts.Arc(from, from + perp * reach - beam.dir * (0.12f * cell), t, seed + 10 + j, 0.75f * show, cell, 0.12f, true, 0.4f);
                    }
                }

                // Clarão na boca do fogo (a borda de trás da cabeça) e a cabeça voando na frente dele
                var tipSize = s.tipSize * s.nozzleFlare * cell * (0.9f + 0.15f * Mathf.Sin(t * 26f));
                Place(beam.tip, head, tipSize, tipSize, A(Color.Lerp(player.white, fHot, 0.35f), (1f - Smooth(retract * 3f)) * (t > 0f ? 1f : 0f)), t * 120f);
                if (beam.head != null)
                {
                    var tall = s.headSize * cell * (beam.head.sprite == pieceHead ? PieceHeadScale : 1f);
                    Place(beam.head, head, tall * Sw(beam.head.sprite) / Sh(beam.head.sprite), tall, A(Color.white, retract <= 0f ? 1f : 0f), beam.angle);
                }
            }
        }
    }
}
