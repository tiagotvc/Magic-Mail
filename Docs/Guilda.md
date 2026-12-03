# Guilda (lógica)

Lógica completa das guildas, sem tela nem arte. Código em `Assets/RoyalAves/Scripts/Guilds/`.

## O que existe

| Arquivo | Papel |
|---|---|
| `GuildModels.cs` | Dados: guilda, membro, pedido de entrada, pedido de vidas, mensagem, resultado das operações. |
| `GuildRules.cs` | Regras e números, ajustáveis no Inspector (crie o asset em `Resources/Settings/GuildRules`). |
| `IGuildBackend.cs` | Contrato de quem guarda as guildas e aplica as regras. |
| `LocalGuildBackend.cs` | O "servidor" dentro do aparelho (PlayerPrefs). Aplica todas as regras. |
| `GuildService.cs` | Porta de entrada para as telas; liga a guilda a moedas, vidas e fases vencidas. |
| `GuildSimulation.cs` | Colegas de mentira, só para teste. |
| `Editor/GuildTestPanel.cs` | Menu **Royal Aves > Guilda > Painel de teste**. |

## Regras (padrões; iguais aos times do Royal Match onde a regra é conhecida)

- Abre na fase 21. Criar custa 100 moedas. Até 50 membros.
- Guilda **aberta** (entra na hora) ou **fechada** (pedido aceito pelo líder ou por um colíder), com nível mínimo.
- Cargos: líder, colíder (até 5) e membro.
  - Líder: muda cargos, passa a liderança, remove qualquer um, edita a guilda, responde pedidos.
  - Colíder: remove membros, edita a guilda, responde pedidos.
  - Se o líder sai, a liderança passa ao colíder mais antigo (ou ao membro mais antigo). O último a sair apaga a guilda.
  - Quem é removido não pode voltar para a mesma guilda.
- Conversa: mensagens de até 200 letras; a guilda guarda as últimas 100.
- Vidas: um pedido de 5 vidas a cada 4 horas; cada colega doa 1 por pedido; as vidas ficam guardadas até o dono recolher, e só entram as que cabem.
- Pontuação semanal: cada fase vencida por um membro vale 1 ponto. Zera toda segunda-feira (UTC).
- Baú semanal: 3 níveis (50, 150 e 350 pontos) que dão moedas a cada membro e reputação à guilda.

## Poder, reputação e títulos

- **Poder** do membro = fases × 10 + estrelas × 2 + ajudas da semana × 5. Poder da guilda = soma dos membros.
- **Reputação** da guilda (acumulada, não zera): +1 por fase vencida, +2 por vida doada, bônus ao abrir cada nível do baú.
- **Títulos** pela reputação: Aprendizes do Selo (0), Mensageiros Encantados (150), Arautos da Coruja (600),
  Guardiões do Correio (1.800), Ordem Arcana (5.000), Lendas do Correio Mágico (12.000).
- Rankings: pontuação da semana, poder e reputação.

## Como uma tela usa

```csharp
await GuildService.RefreshAsync();                  // carrega a guilda do jogador
GuildService.Changed += Redesenhar;                 // avisa a cada mudança
var result = await GuildService.Join(guildId);      // toda operação devolve ok/erro
if (!result.ok) Mostrar(result.error);              // a mensagem já vem pronta em português
```

`GuildService.Current` é a guilda atual; `TitleOf`, `LivesWaiting`, `LifeRequestWait`, `ChestCoinsWaiting`,
`CanKick`, `CanChangeRole` e `CanManage` dão o que a tela precisa mostrar.

## O que falta

- **Servidor.** Hoje as guildas vivem só no aparelho: sem servidor, o jogador não encontra outras pessoas.
  Para ligar um servidor, escreva uma classe com os métodos de `IGuildBackend` e atribua em `GuildService.Backend`.
- **Tela.** A aba "Equipes" do lobby ainda usa as equipes locais antigas (`MetaProgress`), não esta lógica.
- **Simulação.** `GuildRules.simulateOtherPlayers` cria guildas e colegas de mentira para testar. Deixe desligado ao publicar.
