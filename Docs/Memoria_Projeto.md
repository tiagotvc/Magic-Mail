# Memória do projeto — Magic Mail

## Sinalizador de triagem — laboratório criado em 09/11/2026

Usuário rejeitou os laços e escolheu explorar o sinalizador inspirado na lógica de cor variável. Após o mockup montado, selecionou **a primeira opção do ícone**, com trevo de três folhas (não a correção de quatro folhas), e pediu um laboratório para entender e testar a mecânica. Implementado somente como laboratório na tela real de partida, com três objetos de uma célula, três acertos, match adjacente da cor exigida ou especial direto, ciclo verde/vermelho/lilás/azul após a resolução de cada jogada, meta na quebra final e fragmentos existentes. Primeira troca guiada: linha 3, coluna 2, trevo com selo à direita. HUD real, apresentação e painel de teste/reinício; sem campanha/recompensas/produção normal.

Menu **Royal Aves → Elementos → Sinalizador de triagem → Abrir laboratório no jogo**. Compilação e verificação nativa isolada passaram, incluindo swap/match real iniciado por API, foguete, mudanças de cor, contagem e reinício real. Instalado e aberto na instância principal em Playing. Usuário ainda não deu aceite final ao elemento; não chamar de concluído nem adicionar à paleta de produção sem nova autorização. Guia [Sinalizador_Laboratorio.md](Sinalizador_Laboratorio.md); evidências `Tools/royal-postman/production/review/sorting-signal-v1/`.

## Catálogo do Level Editor auditado — 09/11/2026

Pedido do usuário: conferir disponibilidade e esconder elementos Sweet Sugar para não confundir a autoria de fases. Catálogo explícito de escolhas instalado em `MagicMailEditorCatalog`, aplicado a Blocks, Items, Random, geradores e metas (painel/Inspector/janela global). Ocultar apenas da autoria nova; preservar prefabs, enums, índices e dados de fases existentes.

**Disponíveis de verdade no editor normal: 9 elementos** — caixa, grama, escaninho (a refazer), franqueadora, gelo, ovo mágico (Items), pedra rúnica, tinteiro e cofre. **Poções e Bolsa do carteiro fixa, embora concluídas nos laboratórios, ainda não tinham pincel/prefab independente de produção**: os laboratórios substituem `SolidBlock` apenas quando ativos. Não chamar esses dois de disponíveis para autoria normal sem realizar a migração. O antigo `MAILBAG` móvel não é a bolsa fixa e foi ocultado. Fita não produzida; `WireBlock` do base não é a Fita.

Grama/caixa próprias mantidas sob IDs históricos `SugarSquare`/`SolidBlock`. Removidos das escolhas novas blocos, itens, metas, geradores e tutorial base incompatíveis, incluindo ingredientes, TimeBomb, espiral, geleia, crescimento, bloco indestrutível, bloco grande e marshmallow. Valores legados já presentes permanecem legíveis sem conversão. Guia/tabela completa: [Level_Editor_Catalogo_Magic_Mail.md](Level_Editor_Catalogo_Magic_Mail.md).

## Cofre concluído e aprovado — 09/11/2026

O usuário declarou: **"elemento finalizado com sucesso, testei de todas as formas, ficou legal"**, e pediu o registro na memória. Cofre considerado **concluído, testado e aceito pelo usuário**, incluindo a correção da hélice passando por cima. Esse aceite posterior substitui as pendências de aprovação/teste visual do cofre nos registros anteriores; o alcance dos testes automatizados continua descrito separadamente.

- Modelo aprovado: turquesa cartoon, frontal, cantos chanfrados, barra horizontal prateada e suportes dourados. Sem envelope, roda ou cópia do cofre roxo de referência.
- Ocupa **2×2 / quatro células**, com uma origem, uma resistência compartilhada e uma unidade de meta. Registrado em **Level Editor → Blocks → Cofre 2×2**; pintura e apagamento tratam o grupo inteiro.
- Cinco estágios/acertos de especiais; matches comuns não danificam. No final, o corpo se despedaça e as moedas se espalham com movimentos independentes. Animação por código e fragmentos com espessura, **não flipbook/spritesheet animado**.
- A meta diminui uma vez na quebra final, liberando juntas as quatro células. Moedas são efeito visual, sem crédito de saldo.
- Hélice/power-ups em voo acima do cofre: mesma camada `Item mask`, cofre ordem 90, fragmentos/moedas 93, hélice 100; inicialização corrige também o renderer serializado.
- Não recolocar o cofre como "a produzir" nem refazer o visual/animação aprovados sem novo pedido. Inserção e balanceamento na campanha permanecem uma etapa própria; nenhuma fase recebeu cofres nesta entrega.

Referências: [Cofre_Level_Editor.md](Cofre_Level_Editor.md), [Cofre_Animacao.md](Cofre_Animacao.md); prefab `Assets/SweetSugar/Resources/Blocks/Safe.prefab`; registros `SAFE-EDITOR-V1.json` e `SAFE-ANIMATION-V1.json` em `Tools/royal-postman/production/`.

Regra vigente de franqueadoras: sempre nas extremidades do grid, em grupos fechando fileiras, colunas ou U. Fases 21-30 atualizadas; ver Maquina_Franquear.md e Campanha_Fases_11_a_30.md. Nao posicionar unidades soltas no centro.

Campanha ampliada: fases 11-30 aplicadas. Fontes atuais e verificacoes em [Campanha_Fases_11_a_30.md](Campanha_Fases_11_a_30.md). Armario estreia na 11; franqueadora na 21; ambos com apresentacao. Desafios 15/20/25/30. Bloco aprovado 1-10 preservado; estrelas 11-30 iniciais, pendentes de playtest. Os registros abaixo de fases 11-100 ainda legadas sao historicos.

REGRA VIGENTE (28/10/2026): desafios a cada cinco fases. Parametros atuais de 1-10 em [Campanha_Ciclos_de_Cinco.md](Campanha_Ciclos_de_Cinco.md); essa revisao substitui os movimentos, alvos, camadas e papeis historicos abaixo.

## REGRA VIGENTE: estrelas por pontos (28/10/2026)

Usar 1, 2 ou 3 estrelas por nivel, conforme star1/star2/star3 e a pontuacao final incluindo bonus de movimentos. Substitui qualquer registro anterior de uma estrela fixa. Repeticoes melhores creditam apenas a diferenca; preservar o melhor resultado. Ver Estrelas_Por_Pontuacao.md.


## Sessão 14/10/2026

O usuário avaliou a performance da sessão com nota 10/10.

### Elementos e laboratórios

- Caixa de madeira e grama: arte, estados e efeitos próprios; documentação e backups das versões visuais preservados.
- Escaninho passou a ser um armário estreito de quatro compartimentos, ocupando 2x2. Primeiro hit arranca as duas portas de vidro; os quatro seguintes entregam uma carta cada; vazio, o armário quebra e libera as células.
- Armário com largura completa do 2x2, base alinhada ao grid, topo reduzido, portas sem sobreposição e contador inferior removido. Visual à frente das peças ao redor.
- Cartas seguem o estilo cartoon do jogo, saem com pirueta e rastro e chegam ao contador da meta.
- Máquina de franquear: laboratório próprio, alavanca que baixa antes da ejeção, carta paralela ao bocal e entrega acima do HUD. Protótipo fixo 1x1 com meta de oito cartas.
- Impacto da franqueadora: compressão de 0,055 s, rebote amortecido de 0,365 s; largura +28%, altura -24% na compressão, com a base apoiada.
- Laboratórios de armário e franqueadora permanecem separados da progressão da campanha.

### Tabuleiro e efeitos aprovados

- Grid azul claro uniforme (cores atualizadas em "Cores do grid"), quadrados arredondados, borda dourada fina e simples e cantos externos arredondados.
- Matches que criam power-ups atraem as peças para a célula escolhida pelo jogo em **0,15 s**, com brilho amarelo breve atrás da nova peça.
- Foguete com rastro e quebra das peças adaptados da referência em vídeo; portas do armário se desprendem e caem inteiras.
- Direção final da quebra dos matches comuns: **oito cacos pequenos por sprite**, formas irregulares de cinco a sete lados, tamanhos e posições variados, sem recortar toda a imagem em uma grade. Queda de **0,55 s**, com fade a partir de **0,18 s**. As portas mantêm a queda completa.
- Efeitos decorativos não bloqueiam a resolução do tabuleiro; sprites das peças são restaurados ao retornar ao pool.

### Validação e próximos passos

- Compilação C# validada sem erros após as últimas revisões; avisos existentes do projeto permanecem.
- Laboratórios já conferidos para entrega de cartas, redução da meta, liberação das quatro células do armário e criação de especiais.
- Plano das primeiras 100 fases prevê **11 elementos**. Caixa, grama, armário e franqueadora têm implementações/protótipos; isso não significa campanha completa ou balanceada.
- Próximo elemento previsto depois da franqueadora: carta voadora. Conferir `Plano_Implementacao_Elementos.md` antes de avançar.
- Detalhes das mecânicas e revisões estão em `Escaninho.md`, `Maquina_Franquear.md`, `Criacao_PowerUps.md` e `Efeitos_Referencia_Video.md`.

### Versionamento desta sessão

- Usuário autorizou salvar a memória, comitar todas as alterações locais e enviar ao remoto.
- Branch de trabalho: `sincronizar-remoto`; remoto: `origin` (`tiagotvc/Magic-Mail`).
- Assets, metadados Unity, código, documentação e backups devem acompanhar o commit; caches e logs continuam ignorados.

### Elementos no Level editor (15/10/2026)

- `SquareTypes` ganhou `MailCubby` e `FrankingMachine` (no fim do enum, sem reordenar). Prefabs `Resources/Blocks/MailCubby.prefab` e `FrankingMachine.prefab` são cópias das células de laboratório (mantêm o sprite da carta, que alimenta a contagem de metas); o ícone da paleta vem da arte via `SquareUtils.PaletteTexture`.
- Armário: pintar 4 células (2x2) com `MailCubby`; `MailCubbyCell` acha o canto superior esquerdo do grupo em qualquer posição (antes fixo em 2,2). Máquina: 1 célula.
- Pilha = `SolidBlock` e Grama = `SugarSquare` já estavam na paleta. Ainda não conferido na Unity: compilação, objetivo de cartas em fase normal e fases com mais de um armário.

### Cores do grid (15/10/2026)

- Invertido em relação à sessão anterior: quadrados arredondados em azul médio-claro e linhas entre eles em azul mais claro. Valores em `BoardCellVisual.cs`: preenchimento (181, 201, 229), borda interna (191, 210, 237), linhas (178, 207, 245).
- O preenchimento ficou quase igual às linhas; se faltar separação, escurecer as linhas e não os quadrados. Ainda sem conferência visual do usuário no jogo.


## Sess?o 15/10/2026 ? revis?o das caixas, editor e efeitos

### Decis?es visuais finais

- Caixas cartoon fofinhas e arredondadas, em marrom dourado/alaranjado pr?ximo ? refer?ncia. Sem s?mbolo de carta ou carimbo. Quatro estados: base, primeira t?bua diagonal, segunda na diagonal oposta e terceira horizontal no meio. Manter GUIDs dos sprites.
- Quebra das caixas mais r?pida: lascas grandes, menos numerosas e mais arredondadas (6 por t?bua, 12 na quebra final), contornos org?nicos. T?buas removidas tamb?m se soltam inteiras e caem girando com os estilha?os at? o fim da tela; a anima??o decorativa n?o prende o tabuleiro.
- Cacos dos matches percorrem aproximadamente 30% mais dist?ncia; dura??o de 0,55 s preservada.
- Grama com contorno discreto alinhado ao grid, cantos suaves e pequenas irregularidades. Desfolhar: part?culas 45% maiores, queda de 0,8 s mantendo o percurso aprovado. N?o voltar aos 65% nem ao contorno exagerado.
- Rastro do foguete engrossado novamente; largura externa 0,34, n?cleo 0,11 e raio das part?culas 0,22. Velocidade preservada.
- Pulsos tempor?rios de escala est?o aprovados. Nenhuma pe?a ou power-up deve permanecer maior ap?s forma??o, pouso, sele??o ou retorno ao pool. Raiz padr?o 0,42; respeitar a escala original do sprite (normalmente 0,88, ingredientes 1). Anima??es normalizadas em `Animations/BoardScale`; gerador e testes em `Tools/NormalizeBoardItemAnimations.py` e `Tools/test_board_item_animation_scale.py`.

### Editor de fases e metas

- Corrigido travamento que impedia editar o formato do grid nas fases 4 e 5: removida mistura de pixels desnecess?ria sobre textura n?o leg?vel.
- Nomes de metas: Grama (`SugarSquare`) e Caixa (`SolidBlock`). Bot?o + permite acrescentar v?rios tipos de meta na mesma fase; bot?o ? remove um grupo, preservando pelo menos um. Troca de tipo e contagens independentes, sem duplicar tipos.
- Meta espec?fica `MachineLetters` para cartas da franqueadora, quantidade manual (padr?o 8), separada das cartas do arm?rio. Envelope da m?quina ampliado (escala de voo 1,8).
- Decis?o final do usu?rio: franqueadora fica DENTRO do grid, em uma c?lula. A experi?ncia de posicion?-la fora foi revertida; manter a meta de cartas. Dados antigos de m?quinas externas s?o convertidos para c?lulas livres sem sobrescrever obst?culos.
- Op??o reutiliz?vel `startWithoutItem`: iniciar c?lula sem pe?a, inclusive com grama; afeta apenas o preenchimento inicial, a gravidade posterior segue normal. Editor tem pincel "Iniciar sem pe?a", a??o "Gramas sem pe?a" e limpeza das marca??es.
- Queda diagonal n?o pode atravessar paredes, buracos ou cantos fechados. Conferir os dois vizinhos ortogonais e restri??es de passagem nos quatro lados antes de transferir uma pe?a.

### Caixas bloqueiam efeitos

- Cada ativa??o captura as posi??es das caixas. Pode atingir a primeira caixa, mas n?o pe?as ou grama atr?s dela, inclusive evitando cortes diagonais pelo canto.
- Mesmo destruindo a ?ltima camada, o mesmo impacto continua bloqueado; apenas uma ativa??o posterior pode passar.
- Aplicado a foguetes, combina??es com bombas, explos?es e sua rea??o visual, sele??o/convers?o multicolorida e canh?o (origem na base). Metades do foguete param na caixa, sem avan?o al?m dela.
- Implementa??o compartilhada: `ImpactBarrierSnapshot`. Valida??o no menu `Tools > Magic Mail > Validate Crate Impact Barriers`.

### Valida??o e versionamento

- Runtime e editor C# compilados sem erros nas revis?es finais; permanecem avisos anteriores.
- Quatro testes do gerador de anima??es aprovados; harness de m?ltiplas metas aprovado; barreiras de impacto aprovadas em 12 cen?rios e 120 caminhos rec?procos.
- Compila??o e testes gerenciados n?o substituem confer?ncia visual em Play Mode. Valida??o visual final das ?ltimas regras permanece pendente; o editor encontrado estava na tela de termos da Unity.
- Usu?rio pediu salvar tudo na mem?ria e comitar as altera??es locais, incluindo assets, fases, prefabs, fontes, documenta??o e backups. Logs e caches permanecem ignorados.
- Documentos detalhados desta sess?o: `Caixa_Cartoon_Dourada.md`, `Caixa_Cartoon_Sem_Carimbo.md`, `Caixa_Lascas_Madeira.md`, `Editor_Niveis_Grid_Grama.md`, `Editor_Multiplas_Metas.md`, `Editor_Iniciar_Sem_Peca.md`, `Maquina_Franquear.md`, `Grama.md`, `Foguete_Largura_Rastro.md`, `Pecas_Escala_Padrao.md`, `Queda_Paredes_Buracos.md` e `Caixas_Barreira_Impactos.md`.

## Sessão 16/10/2026 — gelo em dois níveis

- Novo elemento `IceBlock` (14, acrescentado no final do enum), prefab `Resources/Blocks/IceBlock.prefab`, componente `IceLayer`, objetivo **Gelo** e ferramentas em `Royal Aves > Elementos > Gelo`.
- Regra definida pelo usuário: prender a peça por baixo. Um clique no editor coloca gelo fino; o segundo coloca grosso. Grosso → fino → removido, uma camada por impacto. Match deve incluir a peça congelada; match apenas adjacente não quebra. Especiais também atingem o gelo. A peça sobrevive ao impacto que libera a célula.
- Bloqueio de troca, queda, conversão e ativação de power-ups enquanto congelados. Proteção de 0,2 s acompanha a deduplicação de impactos. A meta conta uma célula liberada, sem contar a camada protetora grossa separadamente.
- Corrigida a prévia do editor que mostrava a prancha inteira com os dois sprites juntos. Mostra somente o estado exposto, recortado e com a opacidade do renderer.
- Direção visual atual: cartoon, seguindo o estilo das caixas arredondadas. Assets ativos `ice-thin-v4.png` e `ice-thick-v4.png`. Fino tem superfície branca embaçada completa, sem centro vazio. Variantes anteriores foram preservadas.
- Correção importante: o grosso estava 100% opaco e escondia a peça, tornando o match ilegível. Valores atuais conferidos visualmente: **fino 0,35; grosso 0,60**. Aplicados no prefab, gerador e inicialização runtime.
- Validação: runtime/editor compilados; comparação renderizada na Unity aberta com seis peças reais, material do jogo e `BoardCellVisual`. Captura do prefab corrigido em `Docs/Gelo_Legibilidade_Unity.png`: sem gelo, fino e grosso. Bancada visual, não captura de fase em Play; validação completa das regras em Play permanece pendente.
- Documentação e ferramenta reproduzível: `Docs/Gelo.md` e `IceVisualValidation.cs`.
- Usuário pediu salvar e comitar todas as alterações feitas até agora. Incluir também alterações locais de fases, metas, fontes e metadados do HUD presentes nesta sessão. Branch `sincronizar-remoto`; nenhum push solicitado nesta etapa.

## Fechamento 16/10/2026 — gelo, metas e power-ups

- Quebra do gelo com fragmentos orgânicos cartoon: cinco no grosso e sete no fino. Captura nativa em `Docs/Gelo_Quebra_Unity.png`.
- Meta de gelo automática pelo número de células com gelo na fase; grosso conta uma célula. Ícone da meta de caixa usa a caixa base sem tábuas. Detalhes em `Docs/Metas_Gelo_Caixa.md`.
- Trocar um power-up ativa seu efeito com ou sem match, inclusive arrastando a peça comum para ele. Ativação explícita supera proteções passivas, preservando bloqueios de gelo e combinações entre especiais.
- Pacote explosivo com raio reduzido de duas células: até 5×5, mantendo barreiras de caixas e recorte nas bordas; combinação mantém um passo extra de alcance. Outras vizinhanças mantêm o alcance anterior.
- Validação na Unity aprovada: geometria de 49/16/28 células no centro/canto/lateral e quatro trocas reais da hélice, com/sem match e nos dois sentidos, exatamente uma ativação por caso. Detalhes em `Docs/PowerUps_Troca_Dinamite.md`.
- Usuário solicitou comitar o trabalho pendente ao encerrar o dia, incluindo assets, fontes e fases locais. Nenhum push solicitado.

## Sessão 19/10/2026 — elementos na campanha, editor de fases e queda diagonal

- Plano revisado para 200 níveis: nova seção "Elementos: como funciona e onde aparece" em `Plano_Implementacao_Elementos.md`, com os 12 elementos, regra resumida, fase de estreia, faixa de reforço e status.
- **Grade do editor sumindo**: `SortMergeBlocks` quebrava em `NullReferenceException` porque `MailCubby.prefab` e `FrankingMachine.prefab` eram os únicos prefabs de `Resources/Blocks` sem o componente `BindLayer`. A exceção caía dentro do `OnGUI` e abortava o desenho das linhas seguintes. Adicionado `BindLayer` com `order: 6` nos dois e proteção contra nulo em `LevelData.SortMergeBlocks`.
- **Armário postal**: o móvel é um 2×2 construído pela célula superior-esquerda, mas o pincel pintava 1×1 — células soltas viravam bloqueio invisível. Agora o pincel carimba/apaga o 2×2 inteiro, `ValidateMailCubbyGroups` avisa ao salvar, e `MailCubbyCell` libera a célula órfã em runtime. Detalhes em `Escaninho.md`.
- **Franqueadora concluída pelo usuário**: estava inerte na campanha porque `AcceptImpact` exige a meta `MachineLetters` com saldo, e `TargetLevel11` não tinha. Agora pintar a máquina adiciona a meta sozinha, com quantidade **digitada** (padrão 8), diferente de grama/gelo/caixa, que contam o tabuleiro. Fases antigas recebem a meta ao salvar; meta zerada só gera aviso. Detalhes em `Maquina_Franquear.md`.
- **Queda diagonal**: a regra de 15/10 exigia os dois cantos livres e travava a queda ao lado de qualquer obstáculo. Por decisão do usuário, basta uma das duas rotas em L estar aberta; só paredes, obstáculos nos dois lados ou a borda do tabuleiro proíbem. Teste do menu de validação reescrito. Detalhes em `Queda_Paredes_Buracos.md`.
- Pendências conhecidas naquela etapa: a meta própria do armário foi implementada depois, conforme o fechamento abaixo. A prévia do criador de fases ainda precisa ser conferida para evitar repetir o móvel nas quatro células. A etapa da manhã não teve compilação batch; runtime e editor foram compilados via Roslyn nas revisões visuais seguintes.

## Poções concluídas — 23/10/2026

- Usuário marcou o elemento como **feito** e escolheu o nome **Poções**, substituindo Central de Rotas. Usar o nome novo nos menus, documentação e criação de elementos; não duplicar o antigo.
- Ficha atual: `Pocoes.md`. Plano principal atualizado: elemento 7 concluído; próximo elemento a produzir é Malote. Campanha e balanceamento continuam em etapa própria.
- Estado aprovado: quatro poções em 2×2, match adjacente por cor, especiais por célula/linha/coluna com múltiplos frascos possíveis, gotas independentes 1,38×, quebra do vidro em 0,17 s e suporte explodindo em madeira após o último frasco.
- Nomes técnicos e IDs serializados `RouteCentral*`/`RoutePotions` preservados. Menus e títulos exibidos agora usam **Poções**.

## Fechamento 19/10/2026 — foguete e armário aprovados

- **Foguete aprovado:** conservar exatamente `capsule-half-left/right.png`, com a altura visível do foguete ativado. Acrescentar somente o bocal metálico independente `rocket-engine-nozzle-v1.png`, largo (78% da altura do casco), em grande parte embutido. Não voltar às artes completas `capsule-propelled-half-v1` a `v4`, nem comprimir uma metade horizontalmente ou fazê-la menor que o foguete original. Chama e rastros nascem no bocal, atrás da peça, inclusive no vertical. Partículas paradas antes da configuração para evitar o aviso de duração. Detalhes em `Foguete_Propulsor.md`.
- **Armário aprovado:** modelo roxo com moldura dourada simples e emblema de carta. Estado inicial com **duas portas fechadas**, não abertas — a porta aberta da referência era apenas conceitual. Base ativa `CM_armario_modelo_base_v2.png`; porta `CM_armario_porta_fechada_v3.png`, espelhada para a direita. Portas cobrem todas as cartas e caem no primeiro impacto.
- **Encaixe final do armário:** usar os limites visíveis do corpo, sem somar extensões de portas abertas. Corpo preenche as duas colunas do 2×2 com escala uniforme, base alinhada ao limite inferior; apenas o topo pode avançar ligeiramente para cima. Não reduzir o móvel por causa de portas laterais. Detalhes em `Armario_Portas_Fechadas.md`.
- **Estoque escolhido pelo usuário:** seis pilhas de seis envelopes, três pilhas por prateleira, **36 cartas por armário**. Cada carta desenhada é um sprite real animável. Profundidade com deslocamento para cima/direita, leve redução uniforme e sombra nas cartas de trás; reiniciar restaura posição, escala, cor e ordem.
- **Cinco impactos totais:** primeiro arranca as portas sem coleta; os quatro seguintes entregam nove cartas cada, com pirueta e rastro até a meta. Após a última entrega, quebra e libera quatro células. Tipo de meta próprio `MailCubby`, quantidade automática pelo tabuleiro, separado da franqueadora. Não voltar às contagens antigas de 4 ou 12 cartas. Detalhes em `Escaninho.md`.
- Runtime e editor compilados sem erros usando Roslyn e referências atuais da Unity. Conferências em Play: foguete horizontal/vertical e saída da chama; armário com 36 sprites, meta inicial 36 e entrega de nove reduzindo para 27; portas fechadas e encaixe final capturados. O ciclo completo de cinco impactos não foi repetido após a última revisão visual. Erros de GUI preexistentes em `PopupWords.Update` e `CanvasHelper.Update` observados na sessão.
- Capturas finais preservadas no Git em `Docs/Foguete_Propulsor_Unity.png`, `Docs/Armario_Pilhas_36_Unity.png` e `Docs/Armario_Fechado_Grid_Unity.png`. Logs, requests, caches e binários de compilação continuam ignorados.
- Usuário aprovou o estado final e pediu salvar o progresso do dia e comitar. Incluir o trabalho local do dia em assets, scripts, fases, prefabs, fontes, metadados e documentação, com as variantes de arte preservadas. Nenhum push solicitado.

## Bolsa do carteiro concluída — 23/10/2026

- Usuário aprovou e encerrou a Bolsa do carteiro (antigo Malote). Estado atual documentado no topo de `Malote.md`; propostas de alvo móvel com dois impactos são históricas e foram substituídas.
- Bolsa fixa gera pergaminhos por impactos válidos: abre/fecha em 0,9 s, brilho discreto, pergaminho fechado abrindo, pirueta e voo em arco em 0,72 s sem encolher. Meta manual Pergaminhos (`BagOpenings`) contabilizada na chegada; ícone aberto e proporcional no HUD.
- Plano principal atualizado: oito elementos com implementação/protótipo; os elementos posteriores permanecem em revisão. Pendências anteriores de validação, áudio e campanha não foram declaradas concluídas por esse aceite.
- Próximo elemento: **Encomenda Encantada**.

## Fechamento do dia — 23/10/2026

- Usuário solicitou salvar na memória e **comitar todo o trabalho pendente de hoje**, incluindo suas edições locais em fases, cena, lobby, fontes, assets e recuperação de cena. Branch `sincronizar-remoto`. Nenhum push solicitado.
- **Poções aprovadas:** quebra alinhada de 0,17 s, gotas maiores e independentes, especiais atingem os frascos nas células correspondentes e o suporte quebra em madeira ao esvaziar. Estudos de metaballs e escoamento desenhado preservados como histórico, sem substituir a solução final aprovada.
- **Madeira:** revisão de quebra de caixas, escaninho e suporte dos frascos com lascas e fragmentos, seguindo a direção de madeira explodindo da referência.
- **Bolsa do carteiro aprovada:** bolsa frontal fixa sem alça, animação de 0,9 s, brilho dourado discreto e pergaminho saindo fechado, abrindo e voando com pirueta em arco até a meta em 0,72 s. Largura preservada durante o voo. Meta manual Pergaminhos (`BagOpenings`), contada na chegada, ícone aberto e proporcional no HUD. Laboratório em U com 19 bolsas. Não voltar ao malote móvel de dois impactos.
- **Introdução de elementos:** protótipo atual usa Caixas nas fases 1 a 3, que o usuário considera bem preparadas. As estreias dos demais elementos ainda precisam de revisão; Ovo na fase 21 era apenas exemplo, não progressão aprovada.
- Ordem da introdução: terminar o aviso flutuante de metas (`PrePlay.OnFinished`), escurecer a tela e mostrar a orientação. Último protótipo segue a imagem enviada: título Caixas! com contorno cereja/dourado, subtítulo de novidade, caixa grande iluminada ao centro e placa creme de borda cereja com explicação. Sem botão; leitura por 5 s e fade, liberando a partida ao terminar. Visual ainda em revisão; não tratar como aceite final. Referência e instruções em `Introducao_Elementos.md`.
- Validação mais recente: runtime/editor compilados sem erros em `Logs/crate-intro-reference-build.log`; conferência visual final do novo aviso ainda pendente. Logs, requests e binários temporários permanecem ignorados.
- Lista atual: oito elementos implementados/prototipados. Próximo: **Encomenda Encantada**; a sequência posterior será redefinida. Integração e balanceamento da campanha continuam separados dos aceites dos laboratórios.

## Regra permanente de campanha ? 23/10/2026

Sempre mostrar a tela de apresenta??o combinada quando um elemento novo estreia. Nome, arte e instru??o pr?prios; ap?s as metas iniciais, com escurecimento, bloqueio da partida, cinco segundos e fade, sem bot?o. A estreia e a apresenta??o fazem parte da mesma entrega. Grama ligada ? fase 4. Ver Introducao_Elementos.md.


## Variedade de formas ? 28/10/2026

Feedback do usu?rio: n?o repetir quadrados perfeitos em todos os n?veis. Planejar silhuetas distintas (recortes, faixas, leque, cruz, H e ampulheta), al?m de alvos e movimentos. Fases 4?10 revisadas com c?lulas ausentes reais e entradas de reposi??o nos segmentos verticais. Ver Campanha_Fases_4_a_10.md e Campanha_Formas_4_a_10.svg. Manter apresenta??o aprovada nas estreias de elementos.


## Verifica??o de merges ? 29/10/2026

Usu?rio confirmou a recupera??o do jogo e pediu um roteiro para evitar recorr?ncia. Seguir `Docs/Roteiro_Verificacao_Merge.md` antes do pr?ximo merge/publica??o autorizada. Compila??o n?o substitui conferir hierarquia, Canvases habilitados, clique real e uma fase completa at? vit?ria e retorno ? home. Causas e corre??es em `Docs/Correcao_Tela_Preta_Merge_2026-10-29.md`.

## Tipos de bloqueador e a mecânica de COLUNA — 10/12/2026

Os bloqueadores são separados por tipo (janela **Royal Magic > Blockers**, uma aba por tipo, com preview e sons): Layered, Column, Generator, Container, Consecutive, Downward, Upper Layer, Lower Layer, Other, Special.

### Regra permanente do tipo Column

- Ocupa uma fileira de casas, **em linha ou em coluna**. Cada tema escolhe uma direção e fica nela (o **bambu é sempre em linha**).
- **Nada quebra.** A sensação é sempre de algo sendo **consumido aos poucos por uma ponta**: sugado, entrando num pote, triturado por uma máquina, furado por uma furadeira.
- Cada golpe em **qualquer casa** da fileira (combinação ao lado ou **power-up**) ativa o que está na ponta, e **uma casa** do bloqueador entra/é consumida. O corpo inteiro anda uma casa na direção da ponta; a casa da outra extremidade fica livre.
- O que consome tem que parecer vivo: **vibra** enquanto trabalha, tem **som próprio** de processar, **solta resíduo** (lascas, pó, gotas), e o corpo consumido **treme de leve** e visivelmente se move para dentro.
- Se o que consome é de metal, alguns pontos **brilham de vez em quando** (parado também), para mostrar que é afiado.
- Quando o último pedaço entra, o que consome vai embora e libera a casa dele.
- Mecânicas futuras mais avançadas podem ir além de processar, esconder e destruir, e também **criar coisas no tabuleiro**. O bambu não: ele só consome e coleta bambu.

### Bambu (primeiro Column)

- Script `Assets/RoyalAves/Scripts/Gameplay/BambooLayer.cs`, tipo 25 (prefab `Assets/RoyalAves/Resources/Blocks/25.prefab`), mesmo padrão do Arbusto e do Slime (sem mexer no SweetSugar: a camada observa o marcador de golpe da casa).
- O bambu vai **sempre da primeira à última coluna** do tabuleiro, e começa inteiro. Na fase, pinta-se a linha inteira com o bloco; a **casa mais à direita é a máquina**. N casas = N-1 casas de bambu = N-1 golpes. Duas fileiras na mesma linha precisam de uma casa de intervalo.
- Artes em `Assets/RoyalAves/Art/Obstacles/Column/Bamboo/` (ponta, gomo, gomo longo, anel, corpo da máquina, dentes).
- Encaixe: a máquina inteira (dentes e corpo) cabe na casa dela, na ponta da fileira. A peça junto da máquina é sempre o **gomo longo** (`bamboo-long`), que entra por baixo dos dentes e não tem anel à direita. Cada peça fica **atrás** da que está à esquerda: a ponta aberta é a da frente, o anel seguinte atrás dela, o gomo seguinte atrás do anel, até a máquina. Sons em `Resources/Audio/Blockers/` (`bamboo_grind`, `bamboo_done`).
- Ferramentas: `Royal Aves/Elementos/Bambu/Preparar bambu` e `Jogar fase de teste`; preview na aba Column da janela Blockers.
- Pendente: objetivo de fase "coletar bambu" (hoje o bambu não conta em objetivo nenhum).

### Folhagem (Upper Layer) — 10/12/2026

- É cobertura de cima, mas fica **abaixo do slime** na mesma casa. Não é o Arbusto (Layered, 2x2, 5 golpes).
- Funciona **como a grama**: ocupa a casa de forma uniforme e emenda com as vizinhas (as pontas das folhas passam um pouco). A diferença é que sai com **um golpe só**: combinação numa casa vizinha ou power-up que acerte a casa.
- **A peça de baixo não troca nem combina** até a folhagem sair (regra do usuário, 28/12/2026; antes ela combinava por trás). Também não conta em dica nem em "há jogada": sem jogada fora da folhagem, a Ferradura embaralha. Regra em `Item.CanMatchByColor` e `FoliageLayer.Covers`.
- Vida: mexer numa folhagem (golpe **ou toque**) solta folhas e pétalas e faz **todas as folhagens por perto balançarem em onda** a partir dela, como um bicho passando no mato.
- Script `Assets/RoyalAves/Scripts/Gameplay/FoliageLayer.cs`, tipo 22 (prefab `Assets/RoyalAves/Resources/Blocks/22.prefab`); arte `Assets/RoyalAves/Art/Obstacles/Foliage/foliage.png`; sons `foliage_rustle` e `foliage_break`; pedacinhos em `Scripts/Effects/BlockerBits.cs`.
- Ferramentas: `Royal Aves/Elementos/Folhagem/Preparar folhagem` e `Jogar fase de teste`; preview na aba Upper Layer da janela Blockers.
- Pendente: objetivo de fase "remover a folhagem" não está registrado na lista de objetivos.

## Colmeia (Generator, primeiro gerador) — 10/12/2026

- Tipo provisório `(SquareTypes)27` (`Resources/Blocks/27.prefab`, `HiveLayer.cs`, `Editor/HiveTools.cs`, menu `Royal Aves/Elementos/Colmeia/...`). 1 casa, não sai do tabuleiro; cada golpe (match ao lado ou power-up) solta uma abelha que voa até o objetivo.
- Abelha (`Effects/HiveBee.cs`): corpo e duas asas em artes separadas, montadas como a arte de referência (asa de trás atrás da cabeça; asa da frente POR CIMA das listras). Batida a 10 Hz em volta da raiz. No ícone do objetivo as asas ficam paradas (pedido do usuário). Voo em `HiveLayer.Flight` (recua, faz a volta e arranca, com rastro de brilhos). Medidas em `HiveBee.Rig`.
- Toque: colmeia balança como gelatina, pinga mel e uma abelhinha dá voltas (passa por trás e pela frente) e entra.
- Artes em `Art/Obstacles/Generator/Hive/`; sons `hive_bee/visit/arrive.wav`.
- Objetivo: a abelha procura um contador de objetivo cujo ícone seja o sprite `bee-body`; ainda não há objetivo "abelha" cadastrado, então no jogo ela voa para o alto da tela. Preview em Royal Magic/Blockers > Generator.

- Sombra leve (`Effects/SoftShadow.cs`, opacidade 0,22, mesmo desfoque/deslocamento da `PieceShadow`) no vaso, na colmeia, no bambu e na máquina; colmeia reduzida para 0,9 da casa (10/12/2026).

## Caixote: quebra e sons novos — 10/12/2026

- `Effects/WoodShards.cs`: a tábua pregada parte em duas e o caixote desmonta nas próprias madeiras (moldura e ripas), com farpas e serragem. Sons `crate_touch/plank/iron/break.wav` (substituem `madeira-quebrando` só no CrateV2). Preview em Royal Magic/Blockers > Layered > Caixote.

## Armário de poções (bloqueador em camadas colorido) — 10/12/2026

- `Scripts/Gameplay/PotionShelfLayer.cs`: 2x2, 3 camadas em pares (esquerda, direita, meio). Só combinação da cor ao lado ou power-up. Cor por poção (`slots`, 0..2 em cima, 3..5 embaixo); par de duas cores quebra só a poção da cor.
- Um prefab por cor: `Resources/Blocks/28..32` (vermelha, amarela, verde, azul, roxa). Cor da peça: vermelha 3, amarela 2, verde 1, azul 4, roxa 0 (o sprite chamado "orange" é o caldeirão roxo). A azul precisa de fase com `colorLimit` 5.
- Golpe: o motor pergunta por `SortingSignalCell` em `Square.DestroyBlock`; o prefab leva um desligado, que só repassa para o armário (não editar `Square.cs`). Não misturar com o objetivo `SortingSignals` na mesma fase: o contador contaria as casas do armário.
- Efeito: `Effects/PotionShatter.cs`; sons `potion_break` e `potion_touch`; arte em `Art/Obstacles/Color/PotionShelf/` (a arco-íris é o ícone do objetivo).
- Teste: `Royal Aves/Elementos/Armário de poções/Jogar fase de teste`; preview em `Royal Magic/Blockers` > Layered > Poções.
- Falta: objetivo registrado; jogar em Play e ouvir os sons (não validado).

## Caixote colorido — 10/12/2026

- `Scripts/Gameplay/ColorCrateLayer.cs`: caixote nas cores das peças, só combinação da cor ao lado ou power-up. Até 4 camadas empilhando o mesmo bloco na casa (inteiro, uma tábua, duas, ferros). Prefabs `Resources/Blocks/33..37` (vermelho, amarelo, verde, azul, roxo).
- Arte em `Art/Obstacles/Color/Crates/` (aprovada pelo usuário): recolorida do caixote V2, só a madeira. `crate-multi.png` é só ícone de objetivo (sem tábuas).
- Golpe pelo mesmo repasse do armário (`SortingSignalCell` desligado -> `IColorHit`). Efeitos reaproveitam `WoodShards` (com tons por cor) e `BoxBreakEffect.Irons`.
- No preview, o que voa até o objetivo é a cor que quebrou; o multicolorido fica no quadrinho (vale também para as poções).
- Teste: `Royal Aves/Elementos/Caixote colorido/Jogar fase de teste`; preview em `Royal Magic/Blockers` > Layered > Caixote cor.
- Falta: objetivo registrado na fase; validar em Play (não validado).

## Portais — 10/12/2026

- A lógica é a do motor (SweetSugar): a casa de entrada aponta a casa de saída (`isEnterTeleport`, `teleportCoordinatesLinked`, `...LinkedBack`); a saída não é entrada de peças.
- `Scripts/Effects/PortalVisuals.cs` troca só o visual: portal roxo no pé da entrada, azul no alto da saída, miolo girando, faíscas e a peça sugada; som `portal_pass`. Os dois assentam na moldura dourada, com luz curta em cone aberta para fora que clareia a peça sem apagar (`Resources/Shaders/PortalLight.shader`, mistura screen). Arte do usuário em `Resources/Blockers/Portal/` (pequena, ~110x40 px).
- Editor de fases (Royal Magic): pincel Portal (clique na entrada, depois na saída; clicar num portal remove).
- Teste: `Royal Aves/Elementos/Portais/Jogar fase de teste`; preview em `Royal Magic/Blockers` > Special.
- Não validado em Play.

## Estouro do slime (11/12/2026)

- `Scripts/Effects/SlimeBurst.cs`: ao destruir uma casa o gel incha e estoura (anel, gotas, bolhas, poça curta), com som `slime_pop`; a onda continua. A mesma conta desenha no jogo e no preview.
- O preview do slime saiu da janela própria e foi para Royal Magic/Blockers > Upper Layer > Slime. Ainda não validado em Play.

## Fases 80 a 100 redesenhadas (29/12/2026)

- Pedido do usuário: seguir o padrão das fases que ele revisou até a 79. Bloqueadores juntos, em fileiras, blocos e colunas simétricos, para quebrar vários de uma vez; nada de item isolado nem "um em cada canto"; 2 a 4 metas por fase (não 5); sem facilitar (ele fecha as fases com 0 a 2 jogadas de sobra).
- Slime agora é meta em toda fase que tem slime (pedido do mesmo dia). Não pôr slime em cima de runa: a combinação nunca foi usada no jogo.
- Fases 80 a 100 regravadas direto nos arquivos (a 91, de apresentação do bambu, só mudou de estrelas). Cópia das antigas em `Backups/fases-80-100-2026-12-29/`. As receitas de `Campaign100Tools` NÃO foram atualizadas: rodar "Reescrever fases novas" desfaz este trabalho e o do usuário.
- Jogadas calibradas com um simulador (`Tools/level-sim/`: `sim.py` joga sozinho, `cal.py` mede fases gravadas, `des.py` mede desenhos de `designs.py`, `gen.py` grava os arquivos no formato do Editor de fases). Régua tirada das fases aprovadas: jogadas / mediana do robô = 1,6 a 2,0 nas normais, 1,3 nas difíceis, 1,1 nas super difíceis; fases com arbusto perto de 1,5. É estimativa: o simulador simplifica power-ups e não foi conferido contra partidas reais.
- Estrelas de 80 a 100 estimadas pela pontuação: só peça (10), caixa e grama (100 por camada) pontuam; os bloqueadores novos não dão pontos. 3 estrelas = 100 x camadas + 80 x jogadas (65 com cinco cores). Falta conferir em Play.
- Fases 101 a 200 continuam com os elementos antigos (pedra rúnica, tinteiro, cofre, fita) e não foram mexidas.

## Dicas: só jogada que existe agora (30/12/2026)

- Regra do usuário, reforçada em 30/12/2026: **dica nunca pode mostrar jogada que não é real**. A dica de obstáculo novo trava o toque nas duas peças da jogada; se a jogada é falsa, a tela fica presa.
- Causa achada: na fase de obstáculo novo com power-ups escolhidos, o baú dos modificadores (`BoosterChest`) chegava 0,45 s depois da tela "Novo item desbloqueado!" e a dica da mão (`ObstacleHint`) era montada aos 0,5 s; em seguida o baú trocava peças ao acaso por power-ups, inclusive as da dica.
- `ObstacleHint`: só monta com o tabuleiro parado por 0,5 s e sem entrega do baú pendente (`BoosterChest.IsPending`); reconfere a jogada 10 vezes por segundo (`StillReal`, mesma conta de `TryMove`) e, se ela deixou de existir, apaga, solta a trava e procura outra (`Rebuild`, até 4 vezes).
- `HintDirector`: toda dica passa por `HintMoveFinder.Evaluate` e é reconferida na tela (`IsReal`). A jogada que o `AI.cs` aponta não é mais mostrada como veio: `FromAI` a refaz no tabuleiro de agora (aceita quadrado de 4 e troca com power-up) ou devolve nada.
- Avisos no Console para investigar: `[Dica] a jogada da dica de obstáculo deixou de existir...` e `[Dica] o motor apontou uma jogada que não confere...`.
- Ao criar qualquer coisa que mexa em peça sem o jogador jogar (entrega, embaralhar, gerador), conferir o efeito nas dicas.
- Compilado com `dotnet build`; **não testado em Play** nesta sessão.
