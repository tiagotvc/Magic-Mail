# Royal Magic — Shader de cera escorrida e solidificada

## Objetivo
Implemente o material de Upper Layer Wax usando o sistema existente de Slime, preservando a lógica de união de regiões, seus vazados e o processamento de hits. A aparência não pode ser uma placa lisa com uma borda artificial, nem a versão amarela do slime. A superfície deve parecer cera de vela derramada, resfriada e endurecida, com acúmulos arredondados de cera, volumes em gradiente e luz suave. Uma única cobertura, sem emendas entre tiles.

Referência artística principal: imagem aprovada "Manto de cera dourada com dois vazios.png" (obter junto ao designer; já está no projeto Royal Magic da biblioteca). A imagem Reference/Wax_TechnicalPreview.png é um teste offline construído a partir destes mapas; não é a meta artística final e não é um screenshot de Unity.

## 1. Integração
- Antes de implementar, examine o código real do Slime e as convenções de máscara, shader, sorting layer, coordenadas, câmera, editor de níveis, pooling e render pipeline do projeto.
- Reuse a infraestrutura genérica existente, não altere a arte nem as propriedades do Slime. Crie material/shader específico para Wax.
- A camada tem HP por célula: 2 intacta; 1 rachada; 0 removida. A máscara geométrica considera HP > 0 independentemente do estágio de dano. A cobertura mantém opacidade e continua conectada após o primeiro hit.
- O primeiro hit mostra a rachadura só na célula atingida. Segundo hit revela a peça e atualiza a máscara/topologia; não recalcular desnecessariamente a cobertura em todos os frames.
- Reaproveite as regras de hits do protótipo acordado; não invente mudanças de gameplay.

## 2. Assets (sem iluminação baked no albedo)
Maps:
- Wax_Albedo.png — RGB cor base amarelo-creme. sRGB ON.
- Wax_Height_16bit.png — mapa de altura linear de grande escala (16 bits). Use R16 se o pipeline/importador preservar precisão. Wax_Height_8bit.png é fallback.
- Wax_Normal_Yplus.png — normal tangent-space RGB derivada diretamente do height, Y+, importar Normal Map se usar UnpackNormal; se importar Default linear, decodificar RGB*2-1. Não aplicar as duas decodificações. Verificar orientação vertical na cena.
- Wax_Occlusion.png — aproximação artística da oclusão de vales, não AO físico.
- Wax_Smoothness.png — suavidade acetinada, não roughness. Roughness = 1-smoothness.
- Wax_MaterialPacked.png — R altura 8 bits, G oclusão, B smoothness, A 1. Alternativa compacta aos três mapas, não necessária junto de todos os individuais. Não é o formato padrão de mask de URP/HDRP; amostrar explicitamente os canais.
- Todos os mapas acima são 1024², periodicizados; usar Repeat. Todos exceto albedo: sRGB OFF (dados lineares). Bilinear e mipmaps conforme resolução real do board.
Drips:
- Wax_Drip_01_H e demais arquivos com sufixo _Height.png — 4 depósitos de cera em 512²: dupla gota larga, língua curva, dupla gota compacta, acúmulo ondulado horizontal. Preto=altura extra zero, branco=altura máxima.
- Normais _Normal.png correspondentes, Y+; normal neutra fora da forma. Clamp; sRGB OFF.
- Estes depósitos são usados como relevo integrado, NÃO desenhados como adesivos de cor separados, e NÃO devem recortar o alpha da cobertura.

## 3. Campo de distância (SDF) e silhueta
Preservar a funcionalidade de vazados, cantos internos/externos, L, T, cruz e regiões separadas.
- Campo D em unidades de tile, positivo para dentro da cera. Se o sistema existente usa convenção inversa, converter.
- Opcional: pequena deformação contínua de borda perto de D=0 (ruído suave em coordenadas do tabuleiro), amplitude 0,015–0,035 tile, sem invadir peças vizinhas ou fechar vazados.
- Alpha = smoothstep(-aa, aa, D). Usar antialias adequado ao tamanho real.
- Para relevo do contorno, use uma seção arredondada, não anel colorido:
  t = saturate(D / edgeWidth)
  edgeHeight = sqrt(saturate(1 - (1-t)*(1-t)))
  A derivada próxima de zero pode ser íngreme; limitar a inclinação e usar amostragem/AA adequado. Pode substituir por curva suave equivalente.
- EdgeHeight só influencia o relevo e a luz, nunca cria uma moldura desenhada. D é distância ao perímetro da região unificada, não distância à borda de cada tile.

## 4. UVs e campo de altura contínuo
Use coordenadas estáveis do tabuleiro em unidades de células, por exemplo boardUV = (localPos-boardOrigin)/cellSize. Nunca usar uv de SpriteRenderer individual repetindo as ondulações a cada tile.
- Comece com 1 repetição do mapa de altura a cada 4–5 tiles; varie offset por nível determinístico, não por célula nem por frame.
- Para acúmulos, gere poucos stamps estáveis usando as máscaras Drip. Posicione predominantemente próximos ao perímetro e alguns no interior; orientar de forma coerente com a gravidade visual (para baixo na tela), variando escala e rotação moderadamente. Evite padrão regular e exagero.
- Stamps não podem aparecer onde não há cera e devem permanecer estáveis quando uma célula sofre hit. Recompute somente áreas afetadas pela topologia. Use máscara de ocupação para recorte.
- Opção eficiente: compor os valores de altura dos depósitos em uma textura de dados do board (R8/R16), reaproveitando a infraestrutura de máscaras. Use max ou smooth max para juntar depósitos sem acumular picos, não um blend de cores.
- Altura final em tiles, sugestão:
  H = EdgeHeight * (shellBaseHeight + waveAmplitude * waveHeight + dripAmplitude * dripHeight).
- Começar shellBaseHeight 0,18, waveAmplitude 0,085, dripAmplitude 0,14 (unidades tile). EdgeWidth 0,18–0,23. As amplitudes são iniciais, sujeitas a tuning.

## 5. Normais e iluminação
A aparência final deve vir de uma iluminação coerente de cima/esquerda, com sombras âmbar e reflexo suave de cera.
Escolher uma das alternativas:
A. Recomendada: calcule gradiente do H combinado (incluindo SDF e depósitos) em espaço do board por diferenças centrais, a partir de textura/campo de altura. Se hx/hy são derivadas em tile, N = normalize(float3(-hx,-hy,1)). Garanta a convenção Y+ em UV e calibre a força. Assim não se duplica o relevo.
B. Se o pipeline já produz normais a partir do SDF, combinar essa normal com Wax_Normal e normal dos depósitos usando composição de inclinações ou RNM, respeitando transformações de UV, direção de rotação e escalas. Como os mapas são derivados das alturas, não somar a mesma normal duas vezes.
- Metalness = 0; não emissivo. Luz superior esquerda e ambiente quente suave.
- Difusa e reflexão especular larga, controlada. A cera NÃO deve parecer vidro, mel líquido, plástico ou metal. Sem halo, sem bolhas, sem ondulação animada do Slime.
- Aplique AO discreto nos vales, com sombra de contato junto a relevos apenas se melhorar leitura.
- Sugestão de referências de cor: creme #FFE6A5–#FFF2CD, sombras quentes #D99A39–#BC7A25. Ajustar conversão linear/sRGB no shader e evitar clipping.
- Materiais unlit com iluminação estilizada manual são aceitáveis caso o pipeline 2D do jogo não use luz real; não aplicar luz duplicada.

## 6. Degradação
Usar o pacote RoyalMagic_Cera_Assets.zip anterior para Wax_Crack.png, 5 sprites de fragmentos e referência de tile. Rachadura após primeiro hit, integrada e limitada à máscara; não criar borda em cada célula rachada. Se necessário, derive um rebaixo local da máscara de alpha da rachadura, discretamente, para parecer cortada na casca; manter o decal visual até a remoção. Segundo hit: fragmentos sólidos e curtos, sem respingo líquido. Atualizar o contorno do vazado novo. Não usar o sprite de referência de 1 tile como fundo repetido.

## 7. Editor de protótipos
Expor WaxHeight, WaveScale (tiles por repetição), WaveAmplitude, DripDensity, DripLength, DripAmplitude, EdgeThickness, EdgeWobble, NormalStrength, HighlightStrength, Smoothness, ShadowColor, BaseColor, OcclusionStrength e CrackDepth. Incluir um preset inicial próximo aos valores deste documento. Deve ser possível alterar em runtime e visualizar no tamanho real do jogo.
Variações do board de teste: 1 tile; retângulo 4x4; 5x5 com dois buracos; L; T; corredores de 1 tile; ilhas; células com HP misto.
Validar que não há emendas visíveis, que as ondulações não reiniciam por tile, que os vazados permanecem claros, que o material parece cera e que a topologia mantém os vizinhos conectados.

## 8. Performance e entrega
Evitar draw calls por drip. Preferir um campo composto por board/região ou reaproveitar batches e máscaras existentes, sem alocação por frame. Testar compressão/formatos de dados, memória e desempenho mobile na configuração existente. Antes de finalizar, mostrar preview comparando o resultado no tabuleiro com a arte aprovada e ajustar as propriedades de forma iterativa.
