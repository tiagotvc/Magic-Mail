# Royal Magic — Cera de vela (Upper Layer)

Implemente o novo blocker de cera em Unity no projeto existente. Inspecione primeiro a implementação atual do Slime (Upper Layer), incluindo renderização contínua, estados por célula, contorno, eventos de hit, objetivos e editor de levels. Reutilize seus componentes genéricos sempre que possível, sem alterar o comportamento ou a arte do Slime.

## Comportamento
- A cera é uma cobertura sólida e opaca, acima das peças e obstáculos.
- HP por célula: 2 = intacta, 1 = rachada, 0 = removida.
- O primeiro hit válido altera apenas a célula atingida de 2 para 1, preservando seu conteúdo oculto e o contorno geral.
- O segundo hit remove a célula, revela o conteúdo existente e recalcula o contorno da região restante.
- Como hipótese inicial para o protótipo, reaproveitar as regras atuais de hit do slime (matches adjacentes e impactos de boosters conforme existentes). Confirmar com o designer antes de consolidar regras específicas, contagem de objetivo e se hits atravessam a camada.
- Um hit não pode atingir duas vezes a mesma célula acidentalmente por processamento de callbacks duplicados. Respeitar as regras existentes para eventos distintos.

## Arte (pasta Textures)
- Wax_Surface.png: albedo suave 1024×1024, sem borda. Sample contínuo em coordenadas de tabuleiro/mesh, não UV local reiniciado em cada tile. Para evitar costuras, usar uma única projeção sobre o board ou validar a repetição antes de ativar Repeat.
- Wax_Crack.png: decal RGBA de rachadura, renderizar por célula somente em HP=1, recortado pela cobertura da cera. Não reiniciar a iluminação do material por causa de um decal. Use tamanho aproximado de 85–100% da célula.
- Wax_Fragment_01.png até Wax_Fragment_05.png: sprites RGBA individuais para o efeito de quebra.
- Reference/Wax_SingleTile.png: referência visual de volume/chanfro e cor e possível ícone de objetivo; **não** repetir esse sprite para construir a cobertura.
- Reference/Wax_Atlas.png e Wax_ShardsAtlas.png: referência original da arte; não precisam ser importados.

## Renderização contínua
A cobertura deve parecer uma placa única, incluindo regiões em L, T, cruz, corredores, buracos internos e ilhas separadas. Crie a máscara de ocupação a partir de HP > 0, sem distinguir HP=2 e HP=1 na máscara de ocupação. Use o mesmo sistema de geometria/contorno do slime, se compatível, ou uma máscara + campo de distância para gerar o contorno. Cantos convexos e côncavos suavizados, sem gaps. Não desenhe borda nos limites internos entre células ocupadas.
- Sugestão de chanfro de 0,08–0,14 célula, ajustável.
- Use distância ao perímetro para relevo com luz suave em cima/esquerda e sombreamento âmbar embaixo/direita.
- Centro contínuo amarelo-creme, acabamento acetinado seco; sem bolhas, reflexos líquidos, emissivo, animação de onda, glow externo ou textura granulada.
- A rachadura fica acima do material e é clipada à máscara. Células intactas adjacentes não devem apresentar divisão ou halo.
- Se o sistema de contorno existente for CPU, atualize só quando a ocupação mudar; se for shader, atualize as regiões necessárias da máscara.

## VFX
Primeiro hit: pequena pancada rígida com movimento de escala muito curto (sem elasticidade de slime), decal de rachadura aparecendo rapidamente e algumas lascas pequenas. Segundo hit: 5–8 fragmentos usando os sprites, pequena expansão, rotações variadas, desaceleração/gravidade visual e fade rápido. Duração inicial 0,25–0,45 s. Sem respingos líquidos. Não mover a cera em células vizinhas. Reusar o pool de VFX, se existir.

## Importação
Texturas de cor: sRGB ativo; alpha transparency ativo nos PNGs RGBA; filtro bilinear; compressão de boa qualidade ou desativada se criar halos. Wax_Surface: textura normal sem alpha, Clamp para projeção única. Rachadura e fragmentos: Sprite (2D and UI) se forem renderizados via SpriteRenderer/particles; pivô central. Respeitar pipeline URP/Built-in existente, sorting layers e PPU do projeto.

## Critérios de aceitação
1. Retângulo 4×4 sem linhas internas, com volume visível só no perímetro.
2. Uma célula central rachada não cria bordas artificiais.
3. Após o segundo hit dessa célula, o buraco mostra a peça e ganha contorno interno coerente.
4. Testar regiões em L/T, vizinhos intactos/rachados e ilhas.
5. Testar hits via match/booster e sincronização da animação/objetivo.
6. Validar legibilidade no tamanho real de um tile e conferir ausência de halos.
7. Expor no editor de protótipos os parâmetros de chanfro, luz, sombra, escala da rachadura e VFX.
8. Não alterar as regras de outros blockers.

O pacote é uma proposta de arte e instruções; a integração e a calibração do shader devem ser testadas no projeto real.
