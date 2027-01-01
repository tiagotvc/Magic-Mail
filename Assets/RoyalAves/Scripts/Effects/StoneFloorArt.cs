// Pedra de chão: substitui a grama (bloco SugarSquare) em todas as fases, menos nas que têm arbusto. O bloco, as duas
// camadas e a contagem da meta continuam os mesmos; muda só o que se vê e o som. Nas fases com arbusto o chão segue
// sendo grama, porque é grama que ele espalha.
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Level;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class StoneFloorArt : ScriptableObject
    {
        public const string ResourcePath = "Blockers/StoneFloorArt";

        [Tooltip("Lajes da camada de cima (8 desenhos).")] public Sprite[] dark;
        [Tooltip("Lajes da camada de baixo (8 desenhos, na mesma ordem).")] public Sprite[] light;
        [Tooltip("Folhas dos pedaços quebrando: 24 quadros por 14 linhas.")] public Texture2D bitsDark;
        public Texture2D bitsLight;
        [Tooltip("Quatro nuvens de poeira lado a lado.")] public Texture2D dust;
        [Tooltip("Ícone da meta.")] public Sprite goal;
        public AudioClip breakSound;
        [Range(0f, 1f)] public float darkVolume = 0.45f, lightVolume = 0.5f;

        static StoneFloorArt instance;
        public static StoneFloorArt Instance => instance != null ? instance : instance = Resources.Load<StoneFloorArt>(ResourcePath);

        /// O chão desta fase é de pedra (sem arbusto) ou continua de grama.
        public static bool UsedIn(LevelData data) => data != null && !BlockerGoals.HasBushGrass(data) && Instance != null;

        // Desenho de cada casa: sorteado uma vez por fase, sem repetir nenhuma das casas vizinhas.
        const int Side = 32;
        static int[] variants;
        static int variantsLevel = int.MinValue;
        public static int Variant(int level, int col, int row)
        {
            if (variants == null || variantsLevel != level)
            {
                var random = new System.Random(level * 7919 + 17);
                variants = new int[Side * Side];
                variantsLevel = level;
                for (var r = 0; r < Side; r++)
                    for (var c = 0; c < Side; c++)
                    {
                        int pick;
                        do pick = random.Next(8);
                        while (c > 0 && variants[r * Side + c - 1] == pick || r > 0 && (variants[(r - 1) * Side + c] == pick ||
                            c > 0 && variants[(r - 1) * Side + c - 1] == pick || c < Side - 1 && variants[(r - 1) * Side + c + 1] == pick));
                        variants[r * Side + c] = pick;
                    }
            }
            return variants[(row & (Side - 1)) * Side + (col & (Side - 1))];
        }

        static AudioSource voiceDark, voiceLight;
        static float lastSound = -10f;
        /// Várias lajes quebrando juntas tocam uma vez só.
        public void PlayBreak(bool isDark)
        {
            var now = Time.realtimeSinceStartup;
            var sound = SweetSugar.Scripts.SoundBase.Instance;
            if (breakSound == null || sound == null || now - lastSound >= 0f && now - lastSound < 0.07f) return;
            lastSound = now;
            var voice = isDark ? voiceDark : voiceLight;
            if (voice == null)
            {
                voice = new GameObject(isDark ? "StoneFloorVoiceDark" : "StoneFloorVoiceLight").AddComponent<AudioSource>();
                voice.transform.SetParent(sound.transform, false);
                voice.playOnAwake = false;
                RoyalAves.Audio.SoftSounds.Soften(voice);
                if (isDark) voiceDark = voice; else voiceLight = voice;
            }
            var game = sound.GetComponent<AudioSource>();
            if (game != null) { voice.outputAudioMixerGroup = game.outputAudioMixerGroup; voice.volume = game.volume; voice.mute = game.mute; }
            voice.pitch = Random.Range(0.95f, 1.05f) * (isDark ? 1.25f : 1.05f);
            voice.PlayOneShot(breakSound, (isDark ? darkVolume : lightVolume) * RoyalAves.Audio.SoftSounds.BreakVolume * Mathf.Clamp01(ParcelSoundEffects.Volume));
        }
    }
}
