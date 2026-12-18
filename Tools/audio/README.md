# Trilha do mapa
- `compose-map-music-v4.cjs`: composicao v4 (misterio+aventura, Mi dorico, 118 bpm, 24 compassos); a v3 e a anterior (156 bpm, 32 compassos) -> MIDI -> WAV com instrumentos sampleados.
  `node compose-map-music-v4.cjs <fluidsynth.exe> <GeneralUser-GS.sf2> Assets/RoyalAves/Resources/RoyalAvesMapMusic.wav`
- FluidSynth: https://github.com/FluidSynth/fluidsynth/releases | SoundFont: https://github.com/mrbumpy409/GeneralUser-GS (30 MB, nao versionado).
- `mapa-aventura.mid`: o MIDI da composicao (abra em qualquer DAW/MuseScore para editar).
- `compose-map-music.cjs` / `-v2.cjs`: versoes anteriores, sintese por codigo (soam como toque de celular).

# Light ball
- `gen_light_ball_sfx.py`: gera os sons de `Assets/RoyalAves/Resources/Audio/LightBall` (ignição, cinco estalos elétricos e estouro) a partir de gravações reais de eletricidade em `sources/eletricidade`. Rodar da raiz: `python Tools/audio/gen_light_ball_sfx.py`. Os estalos não são um por raio: o `LightBallLaser` toca em ritmo fixo (`ZapGaps`) enquanto os raios saem, e a pausa antes do estouro fica em silêncio.
- Fontes (todas CC0, OpenGameArt; aqui em mono 44,1 kHz):
  - `spark.wav`, `continuousspark.wav`: "Electricity Sound Effects", gravadas de um pequeno gerador Tesla. https://opengameart.org/content/electricity-sound-effects-0
  - `buzz.wav`: "Electric Buzz", de bonder (era `buzz_0.ogg`). https://opengameart.org/content/electric-buzz
  - `turbo.wav`: "Electricity Game Sound Pack", de PFNienow (os 4 primeiros segundos de `turbo.wav`). https://opengameart.org/content/electricity-game-sound-pack
