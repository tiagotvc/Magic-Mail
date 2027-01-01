// Quem decide a música do jogo. O tocador continua sendo o do motor (MusicBase); aqui só se escolhe a faixa:
//   apresentação (arte da empresa e tela de carregamento): RoyalAvesMapMusic, a original
//   menu principal: a original da apresentação segue por uns segundos e baixa devagar; depois home, stars e a original, uma depois da outra; cada visita continua a fila e nunca repete a última que tocou
//   fase normal: stars
//   fase Hard ou SuperHard: hard
//   fase vencida: a música sai assim que o bônus começa, toca a fanfarra da vitória e fica em silêncio até voltar ao menu
//     ou abrir outra fase.
// Só enquanto o jogo roda: a cena e o prefab do MusicBase não mudam. Para trocar a música, basta trocar os arquivos
// (Resources/Audio/Music). O liga/desliga da música continua no mixer.
// Faixas geradas por IA para o jogo: "Candlelit Arcana" (home), "Where the Stars Touch Stone" (stars) e
// "Anvils of the Forbidden" (hard).
using RoyalAves.Meta;
using SweetSugar.Scripts;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Audio
{
    public static class GameplayMusic
    {
        public const string Original = "RoyalAvesMapMusic";
        public const string Home = "Audio/Music/home";
        public const string Stars = "Audio/Music/stars";
        public const string Hard = "Audio/Music/hard";
        static readonly string[] Menu = { Home, Stars, Original };

        /// Tempo (s) para a faixa sair e para a nova entrar.
        public static float FadeOut = 0.5f, FadeIn = 0.6f;
        /// A original da apresentação continua no menu por este tempo (s); depois vai baixando devagar e a próxima sobe devagar.
        public static float IntroInMenu = 12f, IntroFadeOut = 4f, NextFadeIn = 3f;

        // As faixas vieram com alturas diferentes: aqui todas soam parecidas (perto do volume que a fase já tinha).
        static float VolumeOf(string track) =>
            track == Original ? 0.5f : 0.36f;

        sealed class Watcher : MonoBehaviour
        {
            MusicBase player;
            AudioSource source;
            float fullVolume = 1f;
            bool won, inMenu, seenGame, slow;
            float introLeft;
            int next, level = -1;
            string menuTrack, levelTrack, lastPlayed;

            void Update()
            {
                if (MusicBase.Instance == null) return;
                if (player != MusicBase.Instance)
                {
                    player = MusicBase.Instance;
                    source = player.GetComponent<AudioSource>();
                    if (source == null) return;
                    fullVolume = source.volume;
                    source.Stop();
                    source.volume = 0f;
                }
                if (source == null) return;

                var track = Wanted();
                var clip = track != null ? Resources.Load<AudioClip>(track) : null;
                // a faixa do menu chegou ao fim: entra a próxima da fila
                if (inMenu && clip != null && source.clip == clip && lastPlayed == track && !source.isPlaying)
                {
                    introLeft = 0f;
                    menuTrack = track = NextMenuTrack();
                    clip = Resources.Load<AudioClip>(track);
                }
                var step = Mathf.Min(Time.unscaledDeltaTime, 0.1f);      // um quadro longo de carregamento não corta a transição
                var gentle = slow && inMenu;
                if (clip == null || source.clip != clip)
                {
                    // sai a que estava tocando e só então entra a nova
                    if (source.isPlaying && source.volume > 0.001f)
                    {
                        source.volume = Mathf.MoveTowards(source.volume, 0f, fullVolume * VolumeOf(lastPlayed) * step / Mathf.Max(0.01f, gentle ? IntroFadeOut : FadeOut));
                        return;
                    }
                    if (source.isPlaying) source.Stop();
                    source.volume = 0f;
                    if (clip == null) return;
                    source.clip = clip;
                    // o motor também troca de faixa sozinho ao entrar no mapa e na fase: só com a atual, não há o que ele tocar errado
                    player.music = new[] { clip, clip };
                }
                source.loop = !inMenu;
                if (!source.isPlaying) source.Play();
                lastPlayed = track;
                var volume = fullVolume * VolumeOf(track);
                source.volume = Mathf.MoveTowards(source.volume, volume, volume * step / Mathf.Max(0.01f, gentle ? NextFadeIn : FadeIn));
                if (source.volume >= volume && track != Original) slow = false;
            }

            string NextMenuTrack()
            {
                var track = Menu[next++ % Menu.Length];
                return track == lastPlayed ? Menu[next++ % Menu.Length] : track;
            }

            string Wanted()
            {
                var game = LevelManager.THIS;
                // antes do jogo abrir é a apresentação; entre uma cena e outra segue a faixa em que estava
                if (game == null) return seenGame ? won ? null : lastPlayed : Original;
                seenGame = true;
                var state = game.gameStatus;
                if (state == GameState.Map)
                {
                    won = false;
                    if (!inMenu)
                    {
                        inMenu = true;
                        // veio da apresentação: a original segue tocando mais um pouco antes de dar lugar à próxima
                        slow = lastPlayed == Original;
                        introLeft = slow ? IntroInMenu : 0f;
                        menuTrack = slow ? Original : NextMenuTrack();
                    }
                    else if (introLeft > 0f)
                    {
                        introLeft -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                        if (introLeft <= 0f) menuTrack = NextMenuTrack();
                    }
                    return menuTrack;
                }
                inMenu = false;
                if (state == GameState.PreWinAnimations || state == GameState.Win) won = true;
                else if (state == GameState.PrepareGame || state == GameState.RegenLevel) won = false;
                if (won) return null;
                if (level != game.currentLevel)
                {
                    level = game.currentLevel;
                    levelTrack = HomeScreen.DifficultyOf(level) != LevelDifficulty.Normal ? Hard : Stars;
                }
                return levelTrack;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWatching()
        {
            var go = new GameObject("Música do jogo (vigia)") { hideFlags = HideFlags.HideInHierarchy };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
        }
    }
}
