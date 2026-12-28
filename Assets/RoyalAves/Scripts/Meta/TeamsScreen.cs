// Tela de equipes (aba "Teams" do menu inicial), em cima da lógica de guildas de Scripts/Guilds.
//
// - Duas abas no topo: Procurar e Criar. A de Criar é o formulário do mock (nome, emblema, descrição, nível
//   obrigatório, tipo de equipe e tipo de liga) e chama GuildService.Create. A de Procurar tem a busca por nome e a
//   lista de equipes (GuildService.Search) em rolagem com paginação: entram pageSize linhas por vez e as próximas
//   quando a rolagem chega ao fim. Linha da liga Lunar sai roxa com prata, da Solar dourada (TeamRow).
// - "Info da Equipe" abre a ficha (TeamInfoScreen) por cima: abas, card e menu de baixo somem, entra o fundo preto a 80%.
//   Quem já está em uma equipe vê direto a ficha dela na aba (sem fechar, menu visível).
// - A tela só libera a partir da fase GuildRules.unlockLevel (51): antes disso as abas e o card somem e entra o card
//   dos vilões (card-locked) com o aviso da fase e o rodapé de vidas e recompensas.
// - O botão Procurar do emblema abre a EmblemPickerModal (catálogo em EmblemCatalog: borda da liga + miolo + símbolo).
// - Textos PT/EN inline, como nas outras telas (LocalizedImage.Current).
//
// Montada pelo menu Royal Magic > Tela de equipes > Criar no CanvasGlobal (TeamsScreenBuilder), dentro de
// CanvasGlobal/Home/Content/Teams, e ligada à aba TabTeams do HomeScreen.
using System;
using System.Collections.Generic;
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
        public class Radio
        {
            public Button button;
            public GameObject selected;
            public TMP_Text label;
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
        [SerializeField] Color unselectedLabelColor = new Color32(215, 180, 255, 255);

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
        [Tooltip("Modal de escolha do emblema, aberta pelo botão Procurar. Vazia: o botão só passa para o próximo emblema.")]
        [SerializeField] EmblemPickerModal emblemPicker;
        [SerializeField] Stepper levelStepper;
        [SerializeField] Stepper accessStepper;
        [SerializeField] Stepper leagueStepper;
        [Tooltip("Radios da liga, na ordem de leaguesPt (0 = Lunar, 1 = Solar).")]
        [SerializeField] Radio[] leagueRadios = new Radio[0];
        [SerializeField] Button createButton;
        [SerializeField] TMP_Text createText;
        [SerializeField] TMP_Text createCostText;
        [Tooltip("Mensagem embaixo do botão Criar (erro da criação ou confirmação).")]
        [SerializeField] TMP_Text statusText;
        [SerializeField] Color statusErrorColor = new Color32(214, 60, 60, 255);
        [SerializeField] Color statusOkColor = new Color32(60, 160, 60, 255);

        [Header("Criar: opções")]
        [Tooltip("Passo do nível obrigatório (0, 5, 10... até o nível do jogador).")]
        [Min(1)] [SerializeField] int levelStep = 5;
        [Tooltip("Nomes das ligas (o índice escolhido vai em Guild.league).")]
        [SerializeField] string[] leaguesPt = { "Lunar", "Solar" };
        [SerializeField] string[] leaguesEn = { "Lunar", "Solar" };
        [Tooltip("Emblemas que o jogador pode escolher. Vazio = lista teamEmblems de Resources/" + LobbyFeaturesConfig.ResourcePath + ".")]
        [SerializeField] Sprite[] emblems = new Sprite[0];

        [Header("Procurar")]
        [SerializeField] TMP_InputField searchInput;
        [SerializeField] TMP_Text searchPlaceholder;
        [SerializeField] Button clearSearchButton;
        [SerializeField] Button searchButton;
        [SerializeField] TMP_Text searchButtonText;
        [SerializeField] ScrollRect listScroll;
        [SerializeField] RectTransform listContent;
        [Tooltip("Linha modelo (desativada) clonada para cada equipe.")]
        [SerializeField] TeamRow rowTemplate;
        [Tooltip("Aviso em cima da lista (procurando, nada encontrado, ficha em breve).")]
        [SerializeField] TMP_Text searchMessage;
        [Tooltip("Quantas linhas entram por vez; as próximas entram quando a rolagem chega ao fim.")]
        [Min(1)] [SerializeField] int pageSize = 6;
        [Tooltip("Índice da liga Lunar em leaguesPt: equipes dela usam o card roxo com prata, as outras o dourado.")]
        [Min(0)] [SerializeField] int lunarLeague = 0;

        [Header("Ficha da equipe")]
        [SerializeField] TeamInfoScreen infoScreen;
        [Tooltip("Visão da equipe (conversa e pedido de vidas) quando o jogador já está em uma.")]
        [SerializeField] TeamChatScreen chat;
        [Tooltip("Some enquanto a ficha está aberta por cima (o menu de baixo do HomeScreen).")]
        [SerializeField] GameObject[] hiddenWhileInfoOpen;

        [Header("Bloqueio por fase")]
        [SerializeField] GameObject lockPanel;
        [SerializeField] TMP_Text lockText;
        [Tooltip("Linhas de recompensa embaixo do aviso: vidas e outras recompensas (cada uma com o ícone ao lado).")]
        [SerializeField] TMP_Text lockHint;
        [SerializeField] TMP_Text lockHint2;
        [Tooltip("Abas, base das abas e card: somem enquanto a tela está bloqueada.")]
        [SerializeField] GameObject[] hiddenWhenLocked;
        [Tooltip("Base das abas mais grossa da aba Pesquisar (guarda o campo e o botão de busca).")] [SerializeField] GameObject searchBase;
        [Tooltip("Base das abas fina da aba Criar.")] [SerializeField] GameObject createBase;
        [Tooltip("Card claro do formulário: só aparece na aba Criar.")] [SerializeField] GameObject formCard;

        readonly List<Guild> results = new List<Guild>();
        readonly List<TeamRow> rows = new List<TeamRow>();
        int shown;
        bool searched, searching;
        string lastQuery = "";

        int current = -1;
        int emblem, levelIndex, accessIndex, leagueIndex = 0;   // Lunar vem escolhida, como no mock
        bool wired, busy, textsApplied, infoOpen;
        string chatGuildId;
        GameLanguage shownLanguage;

        bool Pt => shownLanguage == GameLanguage.Portuguese;
        int MaxLevelIndex => Mathf.Max(0, MetaProgress.LevelsWon / Mathf.Max(1, levelStep));
        Sprite[] Emblems => emblems != null && emblems.Length > 0 ? emblems
            : LobbyFeaturesConfig.Instance != null ? LobbyFeaturesConfig.Instance.teamEmblems.ToArray() : new Sprite[0];

        void Awake()
        {
            RemoveMockRows();
            Wire();
        }

        /// Os cards "Mock_*" só existem no prefab, para ver a lista sem rodar o jogo; em jogo saem antes de a lista ser montada.
        void RemoveMockRows()
        {
            if (rowTemplate == null || rowTemplate.transform.parent == null) return;
            var parent = rowTemplate.transform.parent;
            for (var i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i).name.StartsWith("Mock_")) Destroy(parent.GetChild(i).gameObject);
        }

        void OnEnable()
        {
            // Rede de seguranca: o menu inferior nunca deve nascer escondido (so some com a ficha aberta por cima).
            infoOpen = false;
            if (hiddenWhileInfoOpen != null)
                foreach (var go in hiddenWhileInfoOpen) if (go != null) go.SetActive(true);
            // A ficha e o chat so aparecem quando abertos por codigo; nunca herdam um estado ligado da cena.
            if (infoScreen != null && infoScreen.gameObject.activeSelf) infoScreen.gameObject.SetActive(false);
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

        void OnDisable()
        {
            GuildService.Changed -= RefreshForm;
            if (infoOpen) HideInfo();
        }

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
            for (var r = 0; r < leagueRadios.Length; r++)
            {
                var index = r;
                if (leagueRadios[r] != null && leagueRadios[r].button != null)
                    leagueRadios[r].button.onClick.AddListener(() => { leagueIndex = index; RefreshForm(); });
            }
            if (chooseEmblemButton != null) chooseEmblemButton.onClick.AddListener(ChooseEmblem);
            if (createButton != null) createButton.onClick.AddListener(() => _ = CreateAsync());
            if (nameInput != null) nameInput.onValueChanged.AddListener(_ => SetStatus("", false));
            if (searchButton != null) searchButton.onClick.AddListener(() => _ = SearchAsync(searchInput != null ? searchInput.text : ""));
            if (searchInput != null) searchInput.onSubmit.AddListener(query => _ = SearchAsync(query));
            if (clearSearchButton != null) clearSearchButton.onClick.AddListener(ClearSearch);
            if (listScroll != null) listScroll.onValueChanged.AddListener(OnScrolled);
            if (infoScreen != null) infoScreen.Closed += OnInfoClosed;
            if (chat != null) chat.InfoRequested += OpenInfo;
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
                if (tab.selected != null) tab.selected.SetActive(on && !infoOpen);   // com a ficha da equipe aberta as abas somem
                if (tab.unselected != null) tab.unselected.SetActive(!on && !infoOpen);
                if (tab.label != null) tab.label.gameObject.SetActive(!infoOpen);
                if (tab.label != null) tab.label.color = on ? selectedLabelColor : unselectedLabelColor;
            }
            ApplyPanels();
            if (current == 0 && !searched && isActiveAndEnabled) _ = SearchAsync(searchInput != null ? searchInput.text : "");
        }

        /// Só o painel da aba escolhida fica ligado (e nenhum com a ficha da equipe aberta).
        void ApplyPanels()
        {
            var showForm = GuildService.Unlocked && !infoOpen;
            if (searchBase != null) searchBase.SetActive(showForm && current == 0);
            if (createBase != null) createBase.SetActive(showForm && current != 0);
            if (formCard != null) formCard.SetActive(showForm && current != 0);
            for (var i = 0; i < tabs.Length; i++)
                if (tabs[i].panel != null) tabs[i].panel.SetActive(i == current && !infoOpen);
        }

        // ---------- textos ----------

        public void ApplyTexts()
        {
            textsApplied = true;
            shownLanguage = LocalizedImage.Current;
            var pt = Pt;
            foreach (var tab in tabs)
                if (tab.label != null) tab.label.text = pt ? tab.labelPt : tab.labelEn;
            Set(nameLabel, pt ? "Nome da\nEquipe:" : "Team\nName:");
            Set(emblemLabel, pt ? "Emblema da\nEquipe:" : "Team\nEmblem:");
            Set(descriptionLabel, pt ? "Descrição da\nEquipe:" : "Team\nDescription:");
            Set(levelLabel, pt ? "Nível\nObrigatório:" : "Required\nLevel:");
            Set(accessLabel, pt ? "Tipo de\nEquipe :" : "Team\nType :");
            Set(leagueLabel, pt ? "Tipo de\nLiga:" : "League\nType:");
            Set(namePlaceholder, pt ? "Digite o nome da equipe..." : "Type the team name...");
            Set(descriptionPlaceholder, pt ? "Digite a descrição da equipe..." : "Type the team description...");
            Set(chooseEmblemText, pt ? "Procurar" : "Search");
            Set(createText, pt ? "Criar" : "Create");
            Set(createCostText, GuildService.Rules.createCost.ToString());
            Set(searchPlaceholder, pt ? "Digite o nome da Equipe..." : "Type the team name...");
            Set(searchButtonText, pt ? "Pesquisar" : "Search");
            RefreshRows();
            var unlock = GuildService.Rules.unlockLevel;
            Set(lockText, pt ? $"Alcance o <color=#FFD54A>Nível {unlock}</color> para entrar em uma equipe!" : $"Reach <color=#FFD54A>Level {unlock}</color> to join a team!");
            Set(lockHint, pt ? "Ganhe vidas" : "Earn lives");
            Set(lockHint2, pt ? "E outras recompensas" : "And other rewards");
        }

        static void Set(TMP_Text text, string value) { if (text != null) text.text = value; }

        // ---------- formulário ----------

        void RefreshLock()
        {
            var locked = !GuildService.Unlocked;
            if (lockPanel != null) lockPanel.SetActive(locked);
            if (hiddenWhenLocked != null)
                foreach (var go in hiddenWhenLocked) if (go != null) go.SetActive(!locked && !infoOpen);
            // hiddenWhenLocked inclui os painéis das duas abas: religar tudo mostraria Procurar e Criar juntos.
            if (!locked && !infoOpen && tabs != null && tabs.Length > 0) ApplyPanels();
        }

        void RefreshForm()
        {
            if (!isActiveAndEnabled) return;
            RefreshMine();
            RefreshLock();
            var pt = Pt;
            if (emblemImage != null)
            {
                emblemImage.sprite = EmblemCatalog.Get(emblem, leagueIndex != lunarLeague);
                emblemImage.enabled = emblemImage.sprite != null;
            }
            levelIndex = Mathf.Clamp(levelIndex, 0, MaxLevelIndex);
            Set(levelStepper?.value, (levelIndex * levelStep).ToString());
            Set(accessStepper?.value, accessIndex == 0 ? (pt ? "Aberto" : "Open") : (pt ? "Fechado" : "Closed"));
            var leagues = pt ? leaguesPt : leaguesEn;
            if (leagues == null || leagues.Length == 0) leagues = leaguesPt;
            leagueIndex = leagues.Length > 0 ? Mathf.Clamp(leagueIndex, 0, leagues.Length - 1) : 0;
            Set(leagueStepper?.value, leagues.Length > 0 ? leagues[leagueIndex] : "");
            for (var r = 0; r < leagueRadios.Length; r++)
            {
                var radio = leagueRadios[r];
                if (radio == null) continue;
                if (radio.selected != null) radio.selected.SetActive(r == leagueIndex);
                if (radio.label != null && r < leagues.Length) radio.label.text = leagues[r];
            }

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

        /// Abre a modal de emblemas (a borda dela segue a liga escolhida no formulário).
        void ChooseEmblem()
        {
            if (emblemPicker != null)
            {
                emblemPicker.Open(emblem, leagueIndex != lunarLeague, picked => { emblem = picked; RefreshForm(); });
                return;
            }
            emblem = EmblemCatalog.Wrap(emblem + 1);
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

        // ---------- procurar ----------

        async Task SearchAsync(string query)
        {
            if (searching) return;
            searching = true;
            searched = true;
            lastQuery = (query ?? "").Trim();
            var pt = Pt;
            SetSearchMessage(pt ? "Procurando..." : "Searching...");
            List<Guild> found;
            try { found = await GuildService.Search(lastQuery); }
            catch (Exception e) { Debug.LogException(e, this); found = null; }
            searching = false;
            if (this == null) return;
            results.Clear();
            if (found != null) results.AddRange(found);
            shown = 0;
            foreach (var row in rows) row.gameObject.SetActive(false);
            if (listScroll != null) listScroll.verticalNormalizedPosition = 1f;
            if (found == null) SetSearchMessage(pt ? "Não deu para procurar agora." : "Could not search right now.");
            else if (results.Count == 0)
                SetSearchMessage(lastQuery.Length > 0 ? (pt ? "Nenhuma equipe com esse nome." : "No team with that name.")
                                                      : (pt ? "Nenhuma equipe para mostrar." : "No teams to show."));
            else SetSearchMessage("");
            AppendPage();
        }

        /// Rolagem infinita: chegou perto do fim, entra a próxima página.
        void OnScrolled(Vector2 _)
        {
            if (listScroll == null || searching || shown >= results.Count) return;
            if (listScroll.verticalNormalizedPosition <= 0.02f) AppendPage();
        }

        void AppendPage()
        {
            var end = Mathf.Min(results.Count, shown + pageSize);
            for (; shown < end; shown++)
            {
                var row = RowAt(shown);
                if (row == null) break;
                row.gameObject.SetActive(true);
                row.transform.SetAsLastSibling();
                ShowRow(row, results[shown]);
            }
        }

        void ShowRow(TeamRow row, Guild guild)
        {
            var golden = guild.league != lunarLeague;
            row.Show(guild, golden, EmblemCatalog.Get(guild.emblem, golden), Pt);
        }

        /// Reaplica idioma e artes nas linhas já visíveis.
        void RefreshRows()
        {
            for (var i = 0; i < shown && i < rows.Count; i++) ShowRow(rows[i], results[i]);
        }

        TeamRow RowAt(int index)
        {
            if (index < rows.Count) return rows[index];
            if (rowTemplate == null) return null;
            var parent = listContent != null ? listContent : rowTemplate.transform.parent as RectTransform;
            var row = Instantiate(rowTemplate, parent);
            row.name = "Row " + (index + 1);
            row.InfoRequested += OpenInfo;
            rows.Add(row);
            return row;
        }

        public void OpenInfo(Guild guild)
        {
            if (infoScreen == null)
            {
                SetSearchMessage(Pt ? $"A ficha da equipe {guild.name} chega em breve." : $"Team info for {guild.name} is coming soon.");
                return;
            }
            ShowInfo(guild, true);
        }

        // ---------- ficha da equipe ----------

        /// Abre a ficha: por cima (closable, sem o menu de baixo) ou fixa (a própria equipe do jogador).
        void ShowInfo(Guild guild, bool closable)
        {
            infoOpen = true;
            if (hiddenWhileInfoOpen != null)
                foreach (var go in hiddenWhileInfoOpen) if (go != null) go.SetActive(!closable);
            RefreshLock();
            Select(current);
            infoScreen.Open(guild, closable);
        }

        void HideInfo()
        {
            infoOpen = false;
            if (hiddenWhileInfoOpen != null)
                foreach (var go in hiddenWhileInfoOpen) if (go != null) go.SetActive(true);
            if (infoScreen != null && infoScreen.IsOpen) infoScreen.Close();
        }

        void OnInfoClosed()
        {
            if (!infoOpen) return;
            infoOpen = false;
            if (hiddenWhileInfoOpen != null)
                foreach (var go in hiddenWhileInfoOpen) if (go != null) go.SetActive(true);
            if (!isActiveAndEnabled) return;
            RefreshLock();
            Select(current);
            RefreshMine();
        }

        /// Jogador em uma equipe: a aba mostra direto a ficha dela. Saiu: volta para as abas.
        void RefreshMine()
        {
            if (chat != null && isActiveAndEnabled)
            {
                var team = GuildService.Current;
                if (team != null && GuildService.Unlocked)
                {
                    if (infoOpen && infoScreen != null && infoScreen.Closable) return;   // olhando outra ficha por cima da conversa
                    var solar = team.league != lunarLeague;
                    if (!chat.gameObject.activeSelf || chatGuildId != team.id) { chatGuildId = team.id; chat.Open(team, solar); }
                    else chat.Show(team, solar);
                }
                else if (chat.gameObject.activeSelf) { chat.Close(); chatGuildId = null; }
                return;
            }
            if (infoScreen == null || !isActiveAndEnabled) return;
            var mine = GuildService.Current;
            if (mine != null && GuildService.Unlocked)
            {
                if (infoOpen && infoScreen.Closable) return;   // olhando outra equipe: não atropela
                if (!infoOpen || infoScreen.Guild == null || infoScreen.Guild.id != mine.id) ShowInfo(mine, false);
                else infoScreen.Show(mine);
            }
            else if (infoOpen && !infoScreen.Closable)
            {
                infoOpen = false;
                infoScreen.Close();
                RefreshLock();
                Select(current);
            }
        }

        void ClearSearch()
        {
            if (searchInput != null) searchInput.text = "";
            _ = SearchAsync("");
        }

        void SetSearchMessage(string message)
        {
            if (searchMessage == null) return;
            searchMessage.text = message ?? "";
            searchMessage.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        void SetStatus(string message, bool error, bool ok = false)
        {
            if (statusText == null) return;
            statusText.text = message ?? "";
            statusText.color = error ? statusErrorColor : ok ? statusOkColor : new Color(0.42f, 0.25f, 0.12f);
        }
    }
}
