// Modal pré-jogo (a janela "Level N / Objetivos / Escolha os modificadores / Jogar"). Este componente fica no prefab
// Resources/UI/PreGameModal e só guarda as referências das peças; quem liga tudo ao jogo é o PreGameModal.
// O prefab é montado por Royal Aves > Modal pré-jogo > Montar prefab (PreGameModalBuilder).
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [ExecuteAlways] // com o jogo parado a janela também se ajusta à tela
    [AddComponentMenu("Royal Aves/Modal pré-jogo (peças)")]
    public sealed class PreGameModalView : MonoBehaviour
    {
        public const string ResourcePath = "UI/PreGameModal";
        /// Largura e altura da arte da janela (panel.png) e a largura da moldura dourada dentro dela.
        public const float PanelWidth = 894f, PanelHeight = 1275f, FrameWidth = 876f;

        [Serializable]
        public class Slot
        {
            public Button button;
            [Tooltip("O miolo do botão: amarelo (não escolhido) ou verde (escolhido).")] public Image center;
            public Image icon;
            [Tooltip("Vidro da bola, por cima do ícone. Só na arte nova; a modal de derrota não tem.")] public Image glass;
            [Tooltip("Bolinha verde com o +: aparece quando o jogador não tem nenhum.")] public GameObject plus;
            [Tooltip("Bolinha vermelha com a quantidade.")] public GameObject count;
            public TMP_Text countText;
            [Tooltip("Bolinha verde com o check: aparece quando o modificador está escolhido.")] public GameObject check;
            [Tooltip("Meia-lua roxa com ∞ e o tempo: aparece enquanto o modificador está ilimitado.")] public GameObject infinite;
            public TMP_Text timerText;
        }

        [Tooltip("A janela inteira (arte de 894x1275). O tamanho na tela é ajustado pela escala dela.")]
        public RectTransform panel;
        [Tooltip("Fundo escuro atrás da janela. Tocar nele fecha a modal.")] public Button dim;
        [Tooltip("O X padrão das modais, no canto da janela.")] public Button close;
        public Button play;
        public TMP_Text title, goalsLabel, boostersLabel, playLabel;
        public Slot[] slots = new Slot[0];
        [Tooltip("Miolo do botão não escolhido e escolhido.")] public Sprite centerIdle, centerSelected;
        [Tooltip("Miolo de quem não tem nenhum (cinza). Vazio = arte antiga, só com dois miolos.")] public Sprite centerEmpty;
        [Tooltip("Vidro por cima do ícone em cada estado: tem e não ativou, ativo e não tem.")] public Sprite glassIdle, glassSelected, glassEmpty;
        [Tooltip("Tempo do ilimitado em texto curto (1h 3m): o símbolo de infinito é uma imagem à parte.")] public bool compactTimer;
        [Tooltip("Ícone da dinamite (os outros dois vêm da arte viva do power-up).")] public Sprite bombIcon;

        [Tooltip("Cadeado do modificador que ainda não foi apresentado.")] public Sprite lockIcon;

        [Header("Fase difícil")]
        [Tooltip("Cabeçalho normal (faixa rosa com o título) e o da fase difícil (caveiras, faixa roxa, \"Difícil\" e título).")]
        public GameObject normalHeader, hardHeader;
        public TMP_Text titleHard, difficultyLabel;
        [Tooltip("Borda da janela na fase normal e na difícil (a borda padrão das modais grandes).")] public Sprite panelNormal, panelHard;
        [Tooltip("Miolo da janela, por cima da borda.")] public Image miolo;
        [Tooltip("Arte do miolo na fase normal e na difícil.")] public Sprite mioloNormal, mioloHard;
        [Tooltip("Aro das bolas na fase normal e na difícil.")] public Sprite ringNormal, ringHard;
        [Tooltip("Miolo do botão Jogar e a arte dele na fase normal (verde) e na difícil (roxa).")] public Image playCenter;
        public Sprite playCenterNormal, playCenterHard;
        [Tooltip("Quanto o cabeçalho passa do topo da janela (arte): na fase difícil as caveiras sobem mais.")]
        public float aboveNormal = 125f, aboveHard = 330f;
        [Tooltip("Largura da moldura e altura da arte da janela, usadas para caber na tela.")]
        public float frameWidth = FrameWidth, panelHeight = PanelHeight;
        [HideInInspector] public bool hard;

        [Header("Recompensas (na modal de missão falha, objetivos)")]
        [Tooltip("Ícones das recompensas da fase.")] public Sprite coinIcon, starIcon;
        [Tooltip("Retângulo atrás dos objetivos.")] public Image goalsFrame;
        [Tooltip("Arte do retângulo na fase normal e na difícil.")] public Sprite goalsNormal, goalsHard;
        [Tooltip("Área do retângulo dos objetivos; os ícones são criados aqui dentro.")] public RectTransform goalsArea;
        public Image goalIcon;
        public TMP_Text goalCount;
        [Tooltip("Tamanho máximo do ícone de objetivo.")] public float goalIconSize = 150f;

        // Tamanho na tela: fração comum de todas as modais (RoyalAves.UI.ModalFit.WidthFraction / HeightFraction).

        void OnEnable() => Fit();
        void LateUpdate() => Fit();

        public void Fit()
        {
            if (panel == null) return;
            // O tamanho vem da tela inteira (o canvas raiz), não do pai: o pré-nível do motor é uma janela menor e
            // com escala própria, e a modal nova não deve herdar nem o tamanho nem a escala dela.
            var canvas = GetComponentInParent<Canvas>();
            var screen = canvas != null ? (RectTransform)canvas.rootCanvas.transform : (RectTransform)transform;
            var area = RoyalAves.UI.ModalFit.SafeArea(screen);
            if (area.width <= 0f || area.height <= 0f) return;
            // O cabeçalho passa do topo da janela: a altura total conta com ele.
            var above = hard ? aboveHard : aboveNormal;
            var TotalHeight = panelHeight + above; var RibbonAbove = above;
            var scale = RoyalAves.UI.ModalFit.Scale(area, frameWidth, TotalHeight);
            var parent = panel.parent;
            var inherited = parent != null && Mathf.Abs(parent.lossyScale.x) > 0.0001f ? Mathf.Abs(screen.lossyScale.x / parent.lossyScale.x) : 1f;
            panel.localScale = new Vector3(scale * inherited, scale * inherited, 1f);
            var centre = screen.TransformPoint((Vector3)RoyalAves.UI.ModalFit.Centre(area) + Vector3.down * (RibbonAbove * 0.5f * scale));
            panel.position = new Vector3(centre.x, centre.y, panel.position.z);
        }
    }
}
