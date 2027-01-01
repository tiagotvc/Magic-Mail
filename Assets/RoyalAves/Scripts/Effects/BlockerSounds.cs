// Sons dos bloqueadores (Resources/Audio/Blockers). No jogo tocam pela fonte de som do jogo, no volume dos efeitos;
// fora do jogo (janela Royal Magic/Blockers) quem toca é quem preencher PreviewSound.
using System.Collections.Generic;
using RoyalAves.Audio;
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class BlockerSounds
    {
        const string Folder = "Audio/Blockers/";
        public const string BushCut = "bush_cut", BushClear = "bush_clear";
        public const string BambooGrind = "bamboo_grind", BambooDone = "bamboo_done";
        public const string FoliageRustle = "foliage_rustle", FoliageBreak = "foliage_break";
        public const string HiveBee = "hive_bee", HiveVisit = "hive_visit", HiveArrive = "hive_arrive";
        public const string CrateTouch = "crate_touch", CratePlank = "crate_plank", CrateIron = "crate_iron", CrateBreak = "crate_break";
        public const string BookBreak = "book_break";
        public const string PotionTouch = "potion_touch", PotionBreak = "potion_break";
        public const string PortalPass = "portal_pass";
        public const string SlimePop = "slime_pop";
        public const string RuneTouch = "rune_touch", RuneBreak = "rune_break";
        public const string VaseTouch = "vase_touch", VaseCrack = "vase_crack", VaseBreak = "vase_break";

        public static System.Action<AudioClip, float> PreviewSound;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        /// gap: tempo mínimo entre dois toques do mesmo som (vários bloqueadores atingidos quase juntos não empilham).
        public static void Play(string clip, float volume = 1f, float gap = 0.05f)
        {
            var now = Time.realtimeSinceStartup;
            if (lastPlayed.TryGetValue(clip, out var last) && now - last >= 0f && now - last < gap) return;
            if (!clips.TryGetValue(clip, out var audio) || audio == null) clips[clip] = audio = Resources.Load<AudioClip>(Folder + clip);
            if (audio == null) return;
            lastPlayed[clip] = now;
            // a passagem pelo portal não é quebra: segue no volume dela
            var soft = clip != PortalPass;
            if (!Application.isPlaying) { PreviewSound?.Invoke(audio, soft ? volume * SoftSounds.BreakVolume : volume); return; }
            if (soft) { SoftSounds.Break(audio, volume * Mathf.Clamp01(ParcelSoundEffects.Volume)); return; }
            var sound = SoundBase.Instance;
            var source = sound != null ? sound.GetComponent<AudioSource>() : null;
            if (source != null) source.PlayOneShot(audio, volume * Mathf.Clamp01(ParcelSoundEffects.Volume));
        }
    }
}
