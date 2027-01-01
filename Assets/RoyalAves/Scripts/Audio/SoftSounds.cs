// Deixa mais macios os sons que mais se repetem na partida: a quebra das peças num match e a quebra dos bloqueadores.
// Cada grupo toca por uma fonte própria (mesmo mixer, então o liga/desliga dos efeitos vale igual), mais baixa e com um
// filtro que tira o agudo áspero. Os arquivos de som não mudam.
// O som de match tocava uma vez por peça, todas no mesmo instante, e somava: agora peças que quebram juntas tocam uma vez só.
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Audio
{
    public static class SoftSounds
    {
        /// Volume e corte do agudo (Hz; quanto menor, mais abafado) de cada grupo.
        public static float MatchVolume = 0.45f, MatchCutoff = 5000f;
        public static float BreakVolume = 0.5f, BreakCutoff = 5500f;
        /// Peças que quebram dentro deste tempo (s) contam como uma quebra só.
        public static float MatchGap = 0.07f;

        static AudioSource matchVoice, breakVoice;
        static float lastMatch = -10f;

        /// Som de match ou o de bloco genérico do motor: toca macio e devolve true. Qualquer outro som devolve false.
        public static bool TryPlay(SoundBase sound, AudioClip clip)
        {
            if (sound == null || clip == null) return false;
            if (sound.destroy != null && System.Array.IndexOf(sound.destroy, clip) >= 0) { Match(clip); return true; }
            if (clip == sound.block_destroy) { Break(clip, 1f); return true; }
            return false;
        }

        static void Match(AudioClip clip)
        {
            var now = Time.unscaledTime;
            if (now >= lastMatch && now - lastMatch < MatchGap) return;
            var voice = Voice(ref matchVoice, "Som macio: match", MatchCutoff);
            if (voice == null) return;
            lastMatch = now;
            voice.PlayOneShot(clip, MatchVolume);
        }

        /// Quebra (ou batida) de bloqueador.
        public static void Break(AudioClip clip, float volume)
        {
            var voice = clip != null ? Voice(ref breakVoice, "Som macio: quebra", BreakCutoff) : null;
            if (voice != null) voice.PlayOneShot(clip, volume * BreakVolume);
        }

        /// O mesmo filtro para quem precisa de uma fonte própria (tom variado, começo cortado).
        public static void Soften(AudioSource voice)
        {
            if (!voice.TryGetComponent<AudioLowPassFilter>(out var filter)) filter = voice.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = BreakCutoff;
        }

        static AudioSource Voice(ref AudioSource voice, string label, float cutoff)
        {
            var sound = SoundBase.Instance;
            var game = sound != null ? sound.GetComponent<AudioSource>() : null;
            if (game == null) return null;
            if (voice == null)
            {
                voice = new GameObject(label).AddComponent<AudioSource>();
                voice.transform.SetParent(sound.transform, false);
                voice.playOnAwake = false;
                voice.gameObject.AddComponent<AudioLowPassFilter>();
            }
            voice.GetComponent<AudioLowPassFilter>().cutoffFrequency = cutoff;
            voice.outputAudioMixerGroup = game.outputAudioMixerGroup;
            voice.spatialBlend = game.spatialBlend;
            voice.volume = game.volume;
            voice.mute = game.mute;
            return voice;
        }
    }
}
