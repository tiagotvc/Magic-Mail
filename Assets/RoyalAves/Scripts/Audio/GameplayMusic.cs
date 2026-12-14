// Música da fase. O motor (MusicBase) toca a faixa 0 no mapa/início e sorteia uma das outras ao entrar na fase; as
// outras ainda eram as do pacote original. Se existir Resources/Audio/Music/gameplay, ela passa a ser a única faixa
// de fase (só enquanto o jogo roda: a cena e o prefab do MusicBase não mudam). Para trocar a música, basta trocar
// esse arquivo. O liga/desliga da música continua no mixer.
// Faixa atual: "Forest Whisper", de Cleyton Kauffman (CC0) - https://soundcloud.com/cleytonkauffman
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Audio
{
    public static class GameplayMusic
    {
        public const string Resource = "Audio/Music/gameplay";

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
            var playingOld = source != null && source.clip != null && source.clip != player.music[0] && source.clip != clip;
            for (var i = 1; i < player.music.Length; i++) player.music[i] = clip;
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
