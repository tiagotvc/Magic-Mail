# Royal Magic — Kit 2: Material de Cera
Mapas de material 1024×1024 + quatro depósitos de relevo em 512×512, com normais calculadas numericamente a partir dos mapas de altura. Inclui albedo, height (16 e 8 bits), normal Y+, oclusão aproximada, smoothness e textura compactada RGBA, máscaras/stamps de altura, preview técnico offline e prompt do Claude.

Importe Maps e Drips conforme o prompt. Reference e Tools são arquivos auxiliares e não precisam entrar na Unity. Os scripts regeneram os dados a partir das fontes incluídas e usam Python, NumPy, Pillow e SciPy.

A lógica e os sprites de quebra já estão no kit RoyalMagic_Cera_Assets.zip (anterior). Este segundo kit complementa o primeiro; não é um shader Unity já testado. A imagem de referência artística aprovada do manto é separada. O preview técnico é uma aproximação feita com os mapas e um campo de contorno; ainda é necessário calibrar na Unity.
