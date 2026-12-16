using UnityEngine;

namespace RoyalAves.EditorTools
{
    /// Toca sons nas janelas do editor, fora do Play: um objeto escondido com várias fontes de áudio, para os sons tocarem
    /// por cima um do outro como no jogo.
    public static class EditorSoundPlayer
    {
        const string RootName = "Sons das janelas do editor";
        const int Voices = 12;
        static GameObject root;
        static AudioSource[] voices;
        static int next;

        public static void Play(AudioClip clip, float volume) => Play(clip, volume, 1f);

        /// "pitch": 1 = normal (um pouquinho diferente a cada toque evita o som repetido igual).
        public static void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            if (root == null || voices == null || voices[0] == null)
            {
                foreach (var old in Resources.FindObjectsOfTypeAll<GameObject>())      // sobra de antes de uma recompilação
                    if (old != null && old.name == RootName && old.hideFlags == HideFlags.HideAndDontSave) Object.DestroyImmediate(old);
                root = new GameObject(RootName) { hideFlags = HideFlags.HideAndDontSave };
                voices = new AudioSource[Voices];
                for (var i = 0; i < Voices; i++)
                {
                    var voice = root.AddComponent<AudioSource>();
                    voice.playOnAwake = false; voice.spatialBlend = 0f; voice.bypassEffects = true; voice.bypassListenerEffects = true; voice.bypassReverbZones = true; voice.ignoreListenerPause = true;
                    voices[i] = voice;
                }
            }
            var free = voices[next % Voices];
            for (var i = 0; i < Voices; i++) { var voice = voices[(next + i) % Voices]; if (!voice.isPlaying) { free = voice; break; } }
            next = (System.Array.IndexOf(voices, free) + 1) % Voices;
            free.Stop(); free.clip = clip; free.volume = Mathf.Clamp01(volume); free.pitch = pitch; free.Play();
        }
    }
}
