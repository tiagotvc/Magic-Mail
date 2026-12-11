// Sons dos power-ups de uso (Martelo do Trovão, Rompe Tormenta, Cajado Arcano e Ferradura Magnética).
// Quem toca é o próprio efeito (PowerUpVfxPlayer), então valem no jogo e na janela de preview.
// Os clipes ficam em Resources/Audio/Boosters.
using System.Collections.Generic;
using SweetSugar.Scripts;
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class BoosterSounds
    {
        const string Folder = "Audio/Boosters/";
        public const string ThorCharge = "thor_charge", ThorStrike = "thor_strike", AxeSwing = "axe_swing", AxeHit = "axe_hit",
            StaffCast = "staff_cast", StaffHit = "staff_hit", Magnet = "magnet_shuffle", ComboWhirl = "combo_whirl", StaffBeam = "staff_beam", AxeAura = "axe_aura", AxeImpact = "axe_impact", StaffCharge = "staff_charge";

        /// Fora do jogo (janela de preview) não há a fonte de som do jogo: quem toca é quem preencher isto.
        public static System.Action<AudioClip, float> PreviewSound;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        /// gap: tempo mínimo entre dois toques do mesmo som (várias peças atingidas quase juntas não empilham).
        public static void Play(string clip, float volume = 1f, float gap = 0.05f)
        {
            var now = Time.realtimeSinceStartup;
            if (lastPlayed.TryGetValue(clip, out var last) && now - last >= 0f && now - last < gap) return;
            if (!clips.TryGetValue(clip, out var audio) || audio == null) clips[clip] = audio = Resources.Load<AudioClip>(Folder + clip);
            if (audio == null) return;
            lastPlayed[clip] = now;
            if (!Application.isPlaying) { PreviewSound?.Invoke(audio, volume); return; }
            var sound = SoundBase.Instance;
            var source = sound != null ? sound.GetComponent<AudioSource>() : null;
            if (source != null) source.PlayOneShot(audio, volume * Mathf.Clamp01(ParcelSoundEffects.Volume));
        }
    }
}
