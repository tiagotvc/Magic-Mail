// Carrega antes, em segundo plano, a arte e o som pesados dos power-ups, logo que a fase abre.
// Sem isto a folha de giro da bomba (1920 x 1920 px) e o som da explosão eram lidos do disco no instante em que a
// primeira bomba começava a girar, e o jogo dava uma travada ali.
using System.Collections.Generic;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class PowerUpWarmup
    {
        // (caminho em Resources, é som?)
        static readonly (string path, bool audio)[] Assets =
        {
            ("Boosters/LineV4/line-cleaner-ends", false),
            ("Boosters/LineV4/line-cleaner-core", false),
            ("Boosters/LineV4/line-cleaner-rest", false),
            ("Audio/explosao-som", true),
        };

        // Segura o que foi carregado para o Unity não descarregar de novo na troca de cena.
        static readonly List<Object> kept = new List<Object>();
        static bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            LevelManager.OnLevelLoaded -= Warm;
            LevelManager.OnLevelLoaded += Warm;
        }

        static void Warm()
        {
            if (started) return;
            started = true;
            foreach (var (path, audio) in Assets)
            {
                var request = audio ? Resources.LoadAsync<AudioClip>(path) : Resources.LoadAsync<Texture2D>(path);
                request.completed += _ =>
                {
                    if (request.asset == null) return;
                    kept.Add(request.asset);
                    // som: decodifica já, para não decodificar na hora da explosão
                    if (request.asset is AudioClip clip && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                };
            }
        }
    }
}
