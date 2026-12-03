# Sons candidatos (ainda não usados pelo jogo)

Seleção de sons e músicas para substituir os atuais, organizada por uso. Nada aqui está ligado ao jogo:
é para ouvir no Unity (clique no arquivo e use o player do Inspector) e escolher.

Todos são **CC0** (domínio público): uso comercial liberado, sem exigência de crédito e sem restrição de
redistribuição, o que importa porque o repositório é público.

## Pastas e sugestões de primeira escolha

| Pasta | Para quê | Primeira sugestão | Alternativas a comparar |
|---|---|---|---|
| `UI-Clique` | toque em botão | `select_002` | `click_003`, `select_006`, `tick_002` |
| `UI-Troca` | trocar duas peças, alternar opção | `switch_003` | `pluck_001`, `toggle_002`, `drop_002` |
| `UI-Modal-Abrir` | abrir modal ou tela | `maximize_006` | `open_002`, `bookOpen`, `bookFlip2` |
| `UI-Modal-Fechar` | fechar modal ou tela | `minimize_006` | `close_002`, `bookClose` |
| `UI-Confirmar-Erro` | confirmar compra, erro, voltar | `confirmation_002` / `error_004` / `back_002` | `question_003` |
| `UI-Moedas-Gemas` | ganhar moedas, gemas, recompensa | `item_coins_02` / `item_gem_02` | `handleCoins` |
| `PowerUps-Magia` | uso de power-up, magia, brilho | `magical_4` (talismã), `spell_01` (Cross-X), `bell_02` (chegada) | `magical_1`, `magical_7`, `glass_004`, `spell_fire_03` |
| `Jingles` | vitória, derrota, subir de nível | `jingles_STEEL` 05 a 10 | `jingles_HIT` |
| `Musicas` | trilha do mapa e do jogo | `fort-fairy` (alegre, em laço) | `a-new-town` (harpa, calma), `heaven-theme-loop`, `meadow-thoughts` |

As sugestões foram escolhidas pelo nome, tipo e duração de cada arquivo, não ouvindo: confirme de ouvido.

## Origem e licença

| Arquivos | Pacote | Autor | Licença | Página |
|---|---|---|---|---|
| `click_*`, `select_*`, `tick_*`, `switch_*`, `toggle_*`, `pluck_*`, `drop_*`, `open_*`, `close_*`, `maximize_*`, `minimize_*`, `confirmation_*`, `question_*`, `error_*`, `back_*`, `glass_*` | Interface Sounds | Kenney | CC0 | https://opengameart.org/content/interface-sounds |
| `metalClick`, `bookOpen`, `bookClose`, `bookFlip*`, `handleCoins*` | 50 RPG sound effects | Kenney | CC0 | https://opengameart.org/content/50-rpg-sound-effects |
| `jingles_*` | 85 short music jingles | Kenney | CC0 | https://opengameart.org/content/85-short-music-jingles |
| `item_coins_*`, `item_gem_*`, `spell_*`, `spell_fire_*` | 80 CC0 RPG SFX | rubberduck | CC0 | https://opengameart.org/content/80-cc0-rpg-sfx |
| `bell_*`, `wooded_box_open` | 100 CC0 SFX | rubberduck | CC0 | https://opengameart.org/content/100-cc0-sfx |
| `magical_*` | Magic Spell SFX | JaggedStone | CC0 | https://opengameart.org/content/magic-spell-sfx |
| `a-new-town.mp3` | A New Town (RPG Theme) | cynicmusic (The Cynic Project) | CC0 | https://opengameart.org/content/a-new-town-rpg-theme |
| `heaven-theme-loop.ogg` | Heaven Theme Loop | beardalaxy | CC0 | https://opengameart.org/content/heaven-theme-loop |
| `fort-fairy.mp3` | Fort Fairy | (ver página) | CC0 | https://opengameart.org/content/fort-fairy |
| `meadow-thoughts.ogg` | Meadow Thoughts | Écrivain | CC0 | https://opengameart.org/content/meadow-thoughts |

O autor de "A New Town" pede (sem obrigar) crédito a "The Cynic Project / cynicmusic.com".

## Depois de escolher

Os sons escolhidos entram no jogo trocando os clipes do `SoundBase` (clique, troca, explosões, power-ups) e a
trilha em `Assets/RoyalAves/Audio/Music`. O que não for usado pode ser apagado desta pasta.


## Segunda busca (21/11/2026)

Todos vêm do OpenGameArt, de páginas que oferecem a licença CC0 (conferido página por página ao baixar). As sugestões foram escolhidas pelo nome do arquivo e da página, não por audição. Nenhum destes sons está ligado no jogo: para usar um, arraste-o para o campo certo em **Royal Aves > Sons do jogo**.

| Pasta | Para que serve |
|---|---|
| `Derrota-Longa` | Perder a fase (som longo). Começar por: oooooooooo (plateia fazendo "oooo"), losetrumpet (trompete triste), fanfaresad, total_fail. |
| `Vitoria-Longa` | Vencer a fase (som longo). Começar por: applause_fireworks (aplausos com fogos), childrens_game_app_ending, fanfare1, victory, Victory1. |
| `Musicas-Animadas` | Música de jogo e de lobby, longa e animada. Começar por: happy_adveture, Green_Hills, flowerbed_fields, TownTheme, Kings_Feast, the_rainbow_train. |
| `Musicas-Misterio` | Fases ou telas de mistério. Começar por: Unsolved-Investigation, the_y_files, mysterious-clock, exploration_theme, shrine. |
| `Quebra-Vidro` | Quebra de vidro no match. |
| `Quebra-Metal` | Quebra e batida de metal no match. |
| `Quebra-Pedra` | Quebra de pedra no match. |
| `Quebra-Madeira` | Quebra de madeira e caixotes no match. |
| `Ouro-Moedas-Gemas` | Ouro, moedas e gemas. |
| `Gelo` | Gelo quebrando, feitiço de gelo e passos na neve (o mais perto de gelo raspado que achei). |
| `Grama-Folhas` | Grama e folhas secas (poucos arquivos: não achei grama sendo roçada em CC0). |
| `Explosoes` | Bomba e explosões em geral. |
| `Foguete-Lancamento` | Cross-X, foguetes e lançamentos. |
| `Magia` | Lançamento de magia, chapéu mágico, pedra mágica e talismã. |
| `Giro-Vento` | Giro dos power-ups, seeker e redemoinho. |
| `Sinos-Agudos` | Sons agudos de quebra, talismã e acertos. |

### Fontes

**Derrota-Longa**

- [OoOoOoOoOoOoOo](https://opengameart.org/content/oooooooooooooo), de ?
- [Game Over Trumpet SFX](https://opengameart.org/content/game-over-trumpet-sfx), de Mehmet Adil
- [Game Over Theme](https://opengameart.org/content/game-over-theme), de Snabisch
- [Game Over Theme II](https://opengameart.org/content/game-over-theme-ii), de Mhmd
- [Game Over Sad Short Music Clips](https://opengameart.org/content/game-over-sad-short-music-clips), de ?
- [Lose Game Short Music Clip](https://opengameart.org/content/lose-game-short-music-clip), de ?
- [Total Fail](https://opengameart.org/content/total-fail), de ?
- [Happy and Sad Tuba Fanfare](https://opengameart.org/content/happy-and-sad-tuba-fanfare), de KobatoGames
- [Medieval: Defeat Theme](https://opengameart.org/content/medieval-defeat-theme), de ?
- [Icy Game Over](https://opengameart.org/content/icy-game-over), de TylerAW
- [Game Over Dark Short Music Clips](https://opengameart.org/content/game-over-dark-short-music-clips), de ?

**Vitoria-Longa**

- [Applause in a large hall or church](https://opengameart.org/content/applause-in-a-large-hall-or-church), de ?
- [Fireworks With Applause Happy People](https://opengameart.org/content/fireworks-with-applause-happy-people), de ?
- [Video Game Cheerful Ending](https://opengameart.org/content/video-game-cheerful-ending), de ?
- [Well Done](https://opengameart.org/content/well-done), de looneybits
- [Hyper-Ultra-Fanfare](https://opengameart.org/content/hyper-ultra-fanfare), de ?
- [Victory Fanfare](https://opengameart.org/content/victory-fanfare), de ?
- [Victory Fanfare Short](https://opengameart.org/content/victory-fanfare-short), de Thalon
- [Win Fanfare](https://opengameart.org/content/win-fanfare), de ?
- [And the winner is](https://opengameart.org/content/and-the-winner-is), de ?
- [Just a random fanfare](https://opengameart.org/content/just-a-random-fanfare), de ?
- [Medieval: Victory Theme](https://opengameart.org/content/medieval-victory-theme), de ?
- [Level Complete!](https://opengameart.org/content/level-complete), de dgrannum22
- [Victory Theme for RPG](https://opengameart.org/content/victory-theme-for-rpg), de Spring Spring
- [10 Fanfares](https://opengameart.org/content/10-fanfares), de ?
- [Cozy Puzzle Jingle & Result](https://opengameart.org/content/cozy-puzzle-jingle-result), de ?
- [Win Jingle](https://opengameart.org/content/win-jingle), de FlabbyWalls
- [Win sound effect](https://opengameart.org/content/win-sound-effect), de Snabisch
- [Victory sting](https://opengameart.org/content/victory-sting), de Fupi
- [Trop la win](https://opengameart.org/content/trop-la-win), de BjarneK_92

**Musicas-Animadas**

- [Happy Adventure (Loop)](https://opengameart.org/content/happy-adventure-loop), de fluffrabbit
- [Feel good island](https://opengameart.org/content/feel-good-island), de kurt
- [Flowerbed Fields [Loop]](https://opengameart.org/content/flowerbed-fields-loop), de Dylan_B
- [Green Hills](https://opengameart.org/content/green-hills), de looneybits
- [Shop Theme](https://opengameart.org/content/shop-theme), de Snabisch
- [Summer Sunday](https://opengameart.org/content/summer-sunday), de josepharaoh99
- [Town Theme RPG](https://opengameart.org/content/town-theme-rpg), de Bonsaiheldin
- [Children's March Theme](https://opengameart.org/content/childrens-march-theme), de Snabisch
- [Happy Clappy Loop](https://opengameart.org/content/happy-clappy-loop), de gerardogc2378
- [Happy Loop](https://opengameart.org/content/happy-loop), de ?
- [Loop Town](https://opengameart.org/content/loop-town), de ?
- [Overworld Theme](https://opengameart.org/content/overworld-theme-0), de ?
- [The Rainbow Train](https://opengameart.org/content/the-rainbow-train), de ?
- [Medieval: King's Feast](https://opengameart.org/content/medieval-kings-feast), de Snabisch
- [Medieval: Minstrel Dance](https://opengameart.org/content/medieval-minstrel-dance), de Ivan Voirol
- [Apple Cider](https://opengameart.org/content/apple-cider), de SeventhSeeker
- [Catsong](https://opengameart.org/content/catsong), de Snabisch
- [Pretty Maiden - medieval/fantasy game cheerful opening](https://opengameart.org/content/pretty-maiden-medievalfantasy-game-cheerful-opening), de Selfmoon
- [Carnival Rides](https://opengameart.org/content/carnival-rides), de Buch
- [Orchestra Loop](https://opengameart.org/content/orchestra-loop), de qubodup
- [Magic Town](https://opengameart.org/content/magic-town), de 53jxrl

**Musicas-Misterio**

- [Mysterious](https://opengameart.org/content/mysterious), de SurrealEmber
- [Mysterious Ambience (song21)](https://opengameart.org/content/mysterious-ambience-song21), de Yword
- [Mysterious Clock](https://opengameart.org/content/mysterious-clock), de petpan13
- [Unsolved Investigation](https://opengameart.org/content/unsolved-investigation), de AnyRPG
- [A Path Which leads to somewhere](https://opengameart.org/content/a-path-which-leads-to-somewhere), de Calyad
- [Echoes of the Past](https://opengameart.org/content/echoes-of-the-past), de glitchart
- [Awestruck](https://opengameart.org/content/awestruck), de ?
- [Shrine](https://opengameart.org/content/shrine), de vestrel00
- [Dark Shrine Loop](https://opengameart.org/content/dark-shrine-loop), de yd
- [Exploration Theme](https://opengameart.org/content/exploration-theme), de megaconde
- [Cave Theme](https://opengameart.org/content/cave-theme), de Clint Bellanger
- [Crystal Cave (song18)](https://opengameart.org/content/crystal-cave-song18), de messersm
- [The Relic Under the Ice](https://opengameart.org/content/the-relic-under-the-ice), de ?
- [The Y Files](https://opengameart.org/content/the-y-files), de Chasersgaming
- [Atmospheric puzzles](https://opengameart.org/content/atmospheric-puzzles), de nosycat

**Quebra-Vidro**

- [Glass Break](https://opengameart.org/content/glass-break), de ?
- [75 CC0 breaking / falling / hit sfx](https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx), de frances

**Quebra-Metal**

- [Metal Impact Sounds](https://opengameart.org/content/metal-impact-sounds), de Hazmat Harry
- [33 metal clang sounds from cast iron pans](https://opengameart.org/content/33-metal-clang-sounds-cast-iron-pans), de Vertigon
- [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx), de Barina
- [31 pings and metal filing sounds](https://opengameart.org/content/31-pings-and-metal-filing-sounds), de Clint Bellanger
- [75 CC0 breaking / falling / hit sfx](https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx), de frances

**Quebra-Pedra**

- [Breaking Rock](https://opengameart.org/content/breaking-rock), de PFNienow
- [Cave In](https://opengameart.org/content/cave-in), de ?
- [Moving Boulder](https://opengameart.org/content/moving-boulder), de yosoychiro
- [75 CC0 breaking / falling / hit sfx](https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx), de frances

**Quebra-Madeira**

- [35 wooden cracks/hits/destructions](https://opengameart.org/content/35-wooden-crackshitsdestructions), de Pompei2
- [5 break, crunch impacts](https://opengameart.org/content/5-break-crunch-impacts), de supergamez2014
- [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx), de Barina
- [75 CC0 breaking / falling / hit sfx](https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx), de frances

**Ouro-Moedas-Gemas**

- [12 Coin Sound Effects](https://opengameart.org/content/12-coin-sound-effects), de Timattack
- [Coin Splash](https://opengameart.org/content/coin-splash), de ?
- [Gold Coin](https://opengameart.org/content/gold-coin-6), de ?
- [Sack of Gold](https://opengameart.org/content/sack-of-gold), de ?
- [Coin Drop](https://opengameart.org/content/coin-drop), de ?
- [Gem collect SFX](https://opengameart.org/content/gem-collect-sfx), de MedicineStorm
- [Plingy Coin](https://opengameart.org/content/plingy-coin), de ?

**Gelo**

- [Ice breaking/shattering](https://opengameart.org/content/ice-breakingshattering), de Chris_M_The_Gam...
- [Ice spells](https://opengameart.org/content/ice-spells), de pyf
- [Freeze Spell](https://opengameart.org/content/freeze-spell-0), de StarNinjas
- [4 dry snow steps](https://opengameart.org/content/4-dry-snow-steps), de ?
- [9 wet snow steps](https://opengameart.org/content/9-wet-snow-steps), de ?

**Grama-Folhas**

- [Fantozzi's Footsteps (Grass/Sand & Stone)](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone), de Raassh
- [20 Rustles of dry leaves](https://opengameart.org/content/20-rustles-dry-leaves), de Creation Adventurer

**Explosoes**

- [Chunky Explosion](https://opengameart.org/content/chunky-explosion), de looneybits
- [Dull explosion](https://opengameart.org/content/dull-explosion), de ?
- [Explosion](https://opengameart.org/content/explosion-0), de number99
- [Synthesized explosion](https://opengameart.org/content/synthesized-explosion), de megaboots
- [25 CC0 bang / firework SFX](https://opengameart.org/content/25-cc0-bang-firework-sfx), de Snabisch
- [Explosions](https://opengameart.org/content/explosions-4), de compufox
- [Muffled Distant Explosion](https://opengameart.org/content/muffled-distant-explosion), de Cokabear
- [Cannon fire](https://opengameart.org/content/cannon-fire), de ?

**Foguete-Lancamento**

- [Rocket launch](https://opengameart.org/content/rocket-launch), de ?
- [Rocket Engine](https://opengameart.org/content/rocket-engine), de ?
- [Thruster](https://opengameart.org/content/thruster), de ?
- [Boost or Launch or Thruster Sound Effect](https://opengameart.org/content/boost-or-launch-or-thruster-sound-effect), de ?
- [Weird Rocket Launch Sound](https://opengameart.org/content/weird-rocket-launch-sound), de ?
- [A Slide Pop Sound](https://opengameart.org/content/a-slide-pop-sound), de ?
- [Starship Take Off](https://opengameart.org/content/starship-take-off), de ?

**Magia**

- [Fantasy Magic Spell](https://opengameart.org/content/fantasy-magic-spell), de ?
- [Cure Magic](https://opengameart.org/content/cure-magic), de ?
- [Earth Element Magic Spell](https://opengameart.org/content/earth-element-magic-spell), de looneybits
- [Teleport Spell](https://opengameart.org/content/teleport-spell), de Clint Bellanger
- [Spell sounds](https://opengameart.org/content/spell-sounds), de qubodup
- [3 dark magic spells](https://opengameart.org/content/3-dark-magic-spells), de ?
- [Energy Drain](https://opengameart.org/content/energy-drain), de nosycat
- [Magic Words + Healing Sound Effect](https://opengameart.org/content/magic-words-healing-sound-effect), de PFNienow
- [Flight or spell sound](https://opengameart.org/content/flight-or-spell-sound), de ?
- [Sand spell](https://opengameart.org/content/sand-spell), de ?
- [Fire Staff Sound Effects](https://opengameart.org/content/fire-staff-sound-effects), de ?
- [Atmospheric Interaction Sound Pack](https://opengameart.org/content/atmospheric-interaction-sound-pack), de ViRiX
- [Fantasy Accessory SFX Library](https://opengameart.org/content/fantasy-accessory-sfx-library), de WolfTech

**Giro-Vento**

- [Spin](https://opengameart.org/content/spin), de ?
- [Air whoosh](https://opengameart.org/content/air-whoosh), de ?
- [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack), de qubodup
- [Wierd Whooshes](https://opengameart.org/content/wierd-whooshes), de MedicineStorm
- [wind whoosh loop](https://opengameart.org/content/wind-whoosh-loop), de ?
- [Short wind sound](https://opengameart.org/content/short-wind-sound), de Nukaze
- [Swish - bamboo stick weapon swhoshes](https://opengameart.org/content/swish-bamboo-stick-weapon-swhoshes), de Dread Knight
- [Wind, hit, time morph](https://opengameart.org/content/wind-hit-time-morph), de archpablo

**Sinos-Agudos**

- [Bell dings/chimes](https://opengameart.org/content/bell-dingschimes), de ?
- [Completion sound.](https://opengameart.org/content/completion-sound), de manwesulimo2004
- [Pleasing Bell Sound Effect](https://opengameart.org/content/pleasing-bell-sound-effect), de BjarneK_92
- [Point bell](https://opengameart.org/content/point-bell), de qubodup
- [Correct Bell](https://opengameart.org/content/correct-bell), de ?
- [Bell Arpeggio 24](https://opengameart.org/content/bell-arpeggio-24), de ?
