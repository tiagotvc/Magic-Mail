// Tela de equipes (aba "Teams" do menu inicial), em cima da lógica de guildas de Scripts/Guilds.
//
// - Duas abas no topo: Procurar e Criar. A de Criar é o formulário do mock (nome, emblema, descrição, nível
//   obrigatório, tipo de equipe e tipo de liga) e chama GuildService.Create. A de Procurar ainda não tem arte: mostra
//   só um aviso.
// - A tela só libera a partir da fase GuildRules.unlockLevel (51): antes disso as abas e o card somem e entra o card
//   dos vilões (card-locked) com o aviso da fase e o rodapé de vidas e recompensas.
// - O botão "Escolher" do emblema ainda não tem a modal: por enquanto passa para o próximo emblema da lista.
// - Textos PT/EN inline, como nas outras telas (LocalizedImage.Current).
//
// Montada pelo menu Royal Magic > Tela de equipes > Criar no CanvasGlobal (TeamsScreenBuilder), dentro de
// CanvasGlobal/Home/Content/Teams, e ligada à aba TabTeams do HomeScreen.
using System;
using System.Threading.Tasks;
using RoyalAves.Guilds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalAves.Meta
{
    [AddComponentMenu("Royal Aves/Teams Screen")]
    public class TeamsScreen : MonoBehaviour
    {
        public const string ObjectName = "Teams";

        [Serializable]
        public class Tab
        {
            public Button button;
            [Tooltip("Arte da aba selecionada (bege, maior).")] public GameObject selected;
            [Tooltip("Arte da aba apagada (roxa, menor).")] public GameObject unselected;
            public TMP_Text label;
            public string labelPt, labelEn;
            [Tooltip("Conteúdo do card que esta aba mostra.")] public GameObject panel;
        }

        [Serializable]
        public class Stepper
        {
            public Button previous, next;
            public TMP_Text value;
        }

        [Header("Abas")]
        [SerializeField] Tab[] tabs = new Tab[0];
        [Tooltip("Aba aberta ao entrar na tela (0 = Procurar, 1 = Criar).")]
        [SerializeField] int startTab = 1;
        [SerializeField] Color selectedLabelColor = Color.white;
        [SerializeField] Color unselectedLabelColor = new Color32(214, 186, 255, 255);

        [Header("Criar: rótulos")]
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text emblemLabel;
        [SerializeField] TMP_Text descriptionLabel;
        [SerializeField] TMP_Text levelLabel;
        [SerializeField] TMP_Text accessLabel;
        [SerializeField] TMP_Text leagueLabel;

        [Header("Criar: campos")]
        [SerializeField] TMP_InputField nameInput;
        [SerializeField] TMP_Text namePlaceholder;
        [SerializeField] TMP_InputField descriptionInput;
        [SerializeField] TMP_Text descriptionPlaceholder;
        [SerializeField] Image emblemImage;
        [SerializeField] Button chooseEmblemButton;
        [SerializeField] TMP_Text chooseEmblemText;
        [SerializeField] Stepper levelStepper;
        [SerializeField] Stepper accessStepper;
        [SerializeField] Stepper leagueStepper;
        [SerializeField] Button createButton;
        [SerializeField] TMP_Text createText;
        [Tooltip("Mensagem embaixo do botão Criar (erro da criação ou confirmação).")]
        [SerializeField] TMP_Text statusText;
        [SerializeField] Color statusErrorColor = new Color32(214, 60, 60, 255);
        [SerializeField] Color statusOkColor = new Color32(60, 160, 60, 255);

        [Header("Criar: opções")]
        [Tooltip("Passo do nível obrigatório (0, 5, 10... até o nível do jogador).")]
        [Min(1)] [SerializeField] int levelStep = 5;
        [Tooltip("Nomes das ligas (o índice escolhido vai em Guild.league).")]
        [SerializeField] string[] leaguesPt = { "Sombria", "Lunar", "Solar", "Arcana" };
        [SerializeField] string[] leaguesEn = { "Shadow", "Lunar", "Solar", "Arcane" };
        [Tooltip("Emblemas que o jogador pode escolher. Vazio = lista teamEmblems de Resources/" + LobbyFeaturesConfig.ResourcePath + ".")]
        [SerializeField] Sprite[] emblems = new Sprite[0];

        [Header("Procurar")]
        [SerializeField] TMP_Text searchMessage;

        [Header("Bloqueio por fase")]
        [SerializeField] GameObject lockPanel;
        [SerializeField] TMP_Text lockText;
        [SerializeField] TMP_Text lockHint;
        [Tooltip("Abas, base das abas e card: somem enquanto a tela está bloqueada.")]
        [SerializeField] GameObject[] hiddenWhenLocked;

        int current = -1;
        int emblem, levelIndex, accessIndex, leagueIndex;
        bool wired, busy, textsApplied;
        GameLanguage shownLanguage;

        bool Pt => shownLanguage == GameLanguage.Portuguese;
        int MaxLevelIndex => Mathf.Max(0, MetaProgress.LevelsWon / Mathf.Max(1, levelStep));
        Sprite[] Emblems => emblems != null && emblems.Length > 0 ? emblems
            : LobbyFeaturesConfig.Instance != null ? LobbyFeaturesConfig.Instance.teamEmblems.ToArray() : new Sprite[0];

        void Awake() => Wire();

        void OnEnable()
        {
            Wire();
            ApplyTexts();
            if (current < 0) current = Mathf.Clamp(startTab, 0, Mathf.Max(0, tabs.Length - 1));
            Select(current);
            SetStatus("", false);
            RefreshLock();
            RefreshForm();
            GuildService.Changed += RefreshForm;
            _ = GuildService.RefreshAsync();
        }

        void OnDisable() => GuildService.Changed -= RefreshForm;

        void LateUpdate()
        {
            if (!textsApplied || LocalizedImage.Current != shownLanguage) { ApplyTexts(); RefreshForm(); }
        }

        void Wire()
        {
            if (wired) return;
            wired = true;
            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                if (tabs[i].button != null) tabs[i].button.onClick.AddListener(() => Select(index));
            }
            Bind(levelStepper, () => StepLevel(-1), () => StepLevel(1));
            Bind(accessStepper, () => StepAccess(), () => StepAccess());
            Bind(leagueStepper, () => StepLeague(-1), () => StepLeague(1));
            if (chooseEmblemButton != null) chooseEmblemButton.onClick.AddListener(ChooseEmblem);
            if (createButton != null) createButton.onClick.AddListener(() => _ = CreateAsync());
            if (nameInput != null) nameInput.onValueChanged.AddListener(_ => SetStatus("", false));
        }

        static void Bind(Stepper stepper, Action previous, Action next)
        {
            if (stepper == null) return;
            if (stepper.previous != null) stepper.previous.onClick.AddListener(() => previous());
            if (stepper.next != null) stepper.next.onClick.AddListener(() => next());
        }

        // ---------- abas ----------

        public void Select(int index)
        {
            if (tabs.Length == 0) return;
            current = Mathf.Clamp(index, 0, tabs.Length - 1);
            for (var i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                var on = i == current;
                if (tab.selected != null) tab.selected.SetActive(on);
                if (tab.unselected != null) tab.unselected.SetActive(!on);
                if (tab.label != null) tab.label.color = on ? selectedLabelColor : unselectedLabelColor;
                if (tab.panel != null) tab.panel.SetActive(on);
            }
        }

        // ---------- textos ----------

        public void ApplyTexts()
        {
            textsApplied = true;
            shownLanguage = LocalizedImage.Current;
            var pt = Pt;
            foreach (var tab in tabs)
                if (tab.label != null) tab.label.text = pt ? tab.labelPt : tab.labelEn;
            Set(nameLabel, pt ? "Nome da\nGuilda :" : "Guild\nName :");
            Set(emblemLabel, pt ? "Emblema da\nGuilda :" : "Guild\nEmblem :");
            Set(descriptionLabel, pt ? "Descrição :" : "Description :");
            Set(levelLabel, pt ? "Nível\nObrigatório :" : "Required\nLevel :");
            Set(accessLabel, pt ? "Tipo de\nEquipe :" : "Team\nType :");
            Set(leagueLabel, pt ? "Tipo de\nLiga :" : "League\nType :");
            Set(namePlaceholder, pt ? "Digite o nome da equipe..." : "Type the team name...");
            Set(descriptionPlaceholder, pt ? "Digite a descrição da equipe..." : "Type the team description...");
            Set(chooseEmblemText, pt ? "Escolher" : "Choose");
            Set(createText, pt ? "Criar" : "Create");
            Set(searchMessage, pt ? "A busca de equipes chega em breve." : "Team search is coming soon.");
            var unlock = GuildService.Rules.unlockLevel;
            Set(lockText, pt ? $"Alcance o Nível {unlock} para entrar em uma equipe!" : $"Reach Level {unlock} to join a team!");
            Set(lockHint, pt ? "Reúna sua equipe, jogue com amigos e ganhe vidas e recompensas!" : "Team up, play with friends and earn lives and rewards!");
        }

        static void Set(TMP_Text text, string value) { if (text != null) text.text = value; }

        // ---------- formulário ----------

        void RefreshLock()
        {
            var locked = !GuildService.Unlocked;
            if (lockPanel != null) lockPanel.SetActive(locked);
            if (hiddenWhenLocked != null)
                foreach (var go in hiddenWhenLocked) if (go != null) go.SetActive(!locked);
        }

        void RefreshForm()
        {
            if (!isActiveAndEnabled) return;
            RefreshLock();
            var pt = Pt;
            var list = Emblems;
            if (emblemImage != null)
            {
                emblemImage.sprite = list.Length > 0 ? list[Mathf.Clamp(emblem, 0, list.Length - 1)] : null;
                emblemImage.enabled = emblemImage.sprite != null;
            }
            levelIndex = Mathf.Clamp(levelIndex, 0, MaxLevelIndex);
            Set(levelStepper?.value, (levelIndex * levelStep).ToString());
            Set(accessStepper?.value, accessIndex == 0 ? (pt ? "Aberto" : "Open") : (pt ? "Fechado" : "Closed"));
            var leagues = pt ? leaguesPt : leaguesEn;
            if (leagues == null || leagues.Length == 0) leagues = leaguesPt;
            leagueIndex = leagues.Length > 0 ? Mathf.Clamp(leagueIndex, 0, leagues.Length - 1) : 0;
            Set(leagueStepper?.value, leagues.Length > 0 ? leagues[leagueIndex] : "");

            // Quem já tem equipe não cria outra.
            var mine = GuildService.Current;
            if (createButton != null) createButton.interactable = !busy && mine == null;
            if (mine != null)
                SetStatus(pt ? $"Você já está na equipe {mine.name}." : $"You are already in team {mine.name}.", false);
        }

        void StepLevel(int delta)
        {
            var max = MaxLevelIndex;
            levelIndex = max == 0 ? 0 : (levelIndex + delta + max + 1) % (max + 1);
            RefreshForm();
        }

        void StepAccess()
        {
            accessIndex = accessIndex == 0 ? 1 : 0;
            RefreshForm();
        }

        void StepLeague(int delta)
        {
            var count = Mathf.Max(1, leaguesPt != null ? leaguesPt.Length : 0);
            leagueIndex = (leagueIndex + delta + count) % count;
            RefreshForm();
        }

        /// Ainda sem a modal de escolha: passa para o próximo emblema da lista.
        void ChooseEmblem()
        {
            var count = Emblems.Length;
            if (count == 0) return;
            emblem = (emblem + 1) % count;
            RefreshForm();
        }

        async Task CreateAsync()
        {
            if (busy) return;
            var pt = Pt;
            var name = nameInput != null ? nameInput.text.Trim() : "";
            var rules = GuildService.Rules;
            if (name.Length < rules.nameMinLength)
            {
                SetStatus(pt ? $"O nome precisa ter pelo menos {rules.nameMinLength} letras." : $"The name needs at least {rules.nameMinLength} characters.", true);
                return;
            }
            busy = true;
            RefreshForm();
            SetStatus(pt ? "Criando..." : "Creating...", false);
            GuildResult result;
            try
            {
                var description = descriptionInput != null ? descriptionInput.text.Trim() : "";
                result = await GuildService.Create(name, description, emblem, accessIndex == 0 ? GuildAccess.Open : GuildAccess.Closed,
                                                   levelIndex * levelStep, leagueIndex);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                result = GuildResult.Fail(pt ? "Não deu para criar a equipe agora." : "Could not create the team right now.");
            }
            busy = false;
            if (this == null || !isActiveAndEnabled) return;
            RefreshForm();
            if (result.ok)
            {
                SetStatus(pt ? $"Equipe {result.guild?.name ?? name} criada!" : $"Team {result.guild?.name ?? name} created!", false, true);
                if (nameInput != null) nameInput.text = "";
                if (descriptionInput != null) descriptionInput.text = "";
            }
            else SetStatus(result.error, true);
        }

        void SetStatus(string message, bool error, bool ok = false)
        {
            if (statusText == null) return;
            statusText.text = message ?? "";
            statusText.color = error ? statusErrorColor : ok ? statusOkColor : new Color(0.42f, 0.25f, 0.12f);
        }
    }
}
