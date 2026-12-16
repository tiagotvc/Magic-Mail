// Música da fase. O motor (MusicBase) toca a faixa 0 no mapa/início e sorteia uma das outras ao entrar na fase; as
// outras ainda eram as do pacote original. Se existir Resources/Audio/Music/gameplay, ela passa a ser a faixa
// de fase; com Resources/Audio/Music/gameplay-2 também, cada fase sorteia uma das duas (metade das vagas para cada).
// Só enquanto o jogo roda: a cena e o prefab do MusicBase não mudam. Para trocar a música, basta trocar
// os arquivos. O liga/desliga da música continua no mixer.
// Faixas: "Forest Whisper", de Cleyton Kauffman (CC0) - https://soundcloud.com/cleytonkauffman
//         "Medieval: King's Feast" (loop), de RandomMind (CC0) - https://opengameart.org/content/medieval-kings-feast
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Audio
{
    public static class GameplayMusic
    {
        public const string Resource = "Audio/Music/gameplay";
        public const string Resource2 = "Audio/Music/gameplay-2";

        sealed class Watcher : MonoBehaviour
        {
            MusicBase applied;
            void Update()
            {
                var player = MusicBase.Instance;
                if (player == null || player == applied) return;
                if (Apply(player)) applied = player;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            var go = new GameObject("Música da fase (vigia)") { hideFlags = HideFlags.HideInHierarchy };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }

        static bool Apply(MusicBase player)
        {
            if (player.music == null || player.music.Length < 2) return true;      // sem faixas de fase: nada a trocar
            var clip = Resources.Load<AudioClip>(Resource);
            if (clip == null) return true;                                          // sem o arquivo: fica a música do motor
            var source = player.GetComponent<AudioSource>();
            // já tocando uma faixa de fase antiga (o jogo abriu direto numa fase): troca na hora
            var playingOld = source != null && source.clip != null && source.clip != player.music[0] && source.clip != clip && source.clip != Resources.Load<AudioClip>(Resource2);
            var second = Resources.Load<AudioClip>(Resource2);
            if (second != null && player.music.Length < 3)
            {
                // só uma vaga de fase: abre outra para as duas faixas terem a mesma chance
                var grown = new AudioClip[3]; grown[0] = player.music[0];
                player.music = grown;
            }
            for (var i = 1; i < player.music.Length; i++) player.music[i] = second != null && i % 2 == 0 ? second : clip;
            if (playingOld)
            {
                var wasPlaying = source.isPlaying;
                source.clip = clip;
                if (wasPlaying) source.Play();
            }
            return true;
        }
    }
}
