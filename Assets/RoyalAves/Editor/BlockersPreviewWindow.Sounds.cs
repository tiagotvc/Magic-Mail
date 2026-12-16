// Royal Magic/Blockers: sons dos bloqueadores que só existem neste preview (pergaminho e vela, escultura de unicórnio,
// sarcófago). Tocam pela EditorSoundPlayer, fora do Play, cada um com o seu volume no painel.
//
// Sintetizados no Unity (sem download), em Resources/Audio/Blockers: scroll_flare (chama azul acendendo no golpe),
// scroll_burn (papel estalando e chiando enquanto entra na chama), sheet_burn (folha solta queimando), rod_poof (a vara
// sumindo), candle_out (a vela apagando, "fff"), light_chime (o tabuleiro clareando), unicorn_chisel (cinzel na pedra),
// chain_snap (corrente partindo e elos caindo), sand_break (areia quebrando, qualquer areia). Reaproveitados do projeto: Audio/ChestWhoosh (tampa do sarcófago voando),
// Audio/Blockers/spirit_out (o gato múmia subindo) e Audio/pedra-quebrando (a escultura e a base do sarcófago se
// desfazendo). Gravados (CC0, Kenney e freesound, fontes em Audio/Blockers/CREDITS.txt): rune_stone_* (pedra rúnica)
// e hg_* (ampulheta).
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public sealed partial class BlockersPreviewWindow
    {
        public const string SndFlare = "Audio/Blockers/scroll_flare", SndBurn = "Audio/Blockers/scroll_burn", SndSheetBurn = "Audio/Blockers/sheet_burn";
        public const string SndRodPoof = "Audio/Blockers/rod_poof", SndCandleOut = "Audio/Blockers/candle_out", SndLightChime = "Audio/Blockers/light_chime";
        public const string SndChisel = "Audio/Blockers/unicorn_chisel", SndChain = "Audio/Blockers/chain_snap";
        public const string SndLid = "Audio/ChestWhoosh", SndCat = "Audio/Blockers/spirit_out", SndCrumble = "Audio/pedra-quebrando";

        /// Desliga os sons (as fotos do preview montam a cena chamando os golpes e não devem tocar nada).
        public static bool MuteSfx;

        // ---- volumes (valem até a próxima recompilação)
        static float VolFlare = 0.8f, VolBurn = 0.7f, VolSheetBurn = 0.6f, VolRodPoof = 0.8f, VolCandleOut = 0.8f, VolLightChime = 0.5f;
        static float VolChisel = 0.8f, VolUnicornBurst = 0.7f;
        static float VolChain = 0.8f, VolLid = 0.7f, VolCat = 0.6f, VolCrumble = 0.8f;

        static void Sfx(string path, float volume, float pitch = 1f)
        {
            if (MuteSfx || volume <= 0f) return;
            EditorSoundPlayer.Play(Resources.Load<AudioClip>(path), volume, pitch);
        }

        /// Areia quebrando (qualquer areia: a da camada de baixo, a do unicórnio, a do pergaminho). Várias quebrando juntas
        /// tocam uma vez só (no máximo um toque a cada SandBreakGap s), cada toque num tom um pouquinho diferente.
        public const string SndSandBreak = "Audio/Blockers/sand_break";
        static float VolSandBreak = 0.45f, SandBreakGap = 0.07f;
        static double lastSandBreak = -10.0;
        static void SandBreakSound()
        {
            var now = EditorApplication.timeSinceStartup;
            if (now - lastSandBreak < SandBreakGap) return;
            lastSandBreak = now;
            Sfx(SndSandBreak, VolSandBreak, Random.Range(0.9f, 1.1f));
        }

        /// Slider de volume com botão para ouvir o som sozinho.
        static float SfxSlider(string label, float volume, string path)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                volume = EditorGUILayout.Slider(label, volume, 0f, 1f);
                if (GUILayout.Button("▶", GUILayout.Width(24f))) Sfx(path, Mathf.Max(0.01f, volume));
            }
            return volume;
        }

        void ScrollSoundSliders()
        {
            EditorGUILayout.LabelField("Sons", EditorStyles.boldLabel);
            VolFlare = SfxSlider("Chama azul (golpe)", VolFlare, SndFlare);
            VolBurn = SfxSlider("Papel queimando", VolBurn, SndBurn);
            VolSheetBurn = SfxSlider("Folha solta queimando", VolSheetBurn, SndSheetBurn);
            VolRodPoof = SfxSlider("Vara sumindo", VolRodPoof, SndRodPoof);
            VolCandleOut = SfxSlider("Vela apagando", VolCandleOut, SndCandleOut);
            VolLightChime = SfxSlider("Tabuleiro clareando", VolLightChime, SndLightChime);
        }

        void UnicornSoundSliders()
        {
            EditorGUILayout.LabelField("Sons", EditorStyles.boldLabel);
            VolChisel = SfxSlider("Cinzel (golpe)", VolChisel, SndChisel);
            VolUnicornBurst = SfxSlider("Virando areia", VolUnicornBurst, SndCrumble);
        }

        // ---- ampulheta (Special): gravações CC0 mixadas (fontes em Audio/Blockers/CREDITS.txt)
        public const string SndHgDrain = "Audio/Blockers/hg_drain", SndHgChime = "Audio/Blockers/hg_chime", SndHgBurst = "Audio/Blockers/hg_burst";
        static float VolHgDrain = 0.6f, VolHgChime = 0.5f, VolHgBurst = 0.7f;
        /// Tom da areia escorrendo por cor (vermelho, azul, amarelo, verde, roxo).
        static readonly float[] HgDrainPitch = { 0.92f, 1.0f, 1.08f, 0.96f, 1.04f };

        // ---- esteiras (Special): belt_move (zumbido deslizando no passo de 0,45 s, brilho e "toc" no fim) e plate_turn
        // (zumbido girando, tiquinhos de engrenagem no giro de 0,65 s e clique de trava). Sintetizados no Unity.
        public const string SndBeltMove = "Audio/Blockers/belt_move", SndPlateTurn = "Audio/Blockers/plate_turn";
        static float VolBeltMove = 0.6f, VolPlateTurn = 0.6f;

        void ConveyorSoundSliders(bool belt)
        {
            EditorGUILayout.LabelField("Sons", EditorStyles.boldLabel);
            if (belt) VolBeltMove = SfxSlider("Esteira reta andando", VolBeltMove, SndBeltMove);
            VolPlateTurn = SfxSlider("Esteira circular girando", VolPlateTurn, SndPlateTurn);
        }

        void SarcophagusSoundSliders()
        {
            EditorGUILayout.LabelField("Sons", EditorStyles.boldLabel);
            VolChain = SfxSlider("Corrente partindo", VolChain, SndChain);
            VolLid = SfxSlider("Tampa voando", VolLid, SndLid);
            VolCat = SfxSlider("Gato subindo", VolCat, SndCat);
            VolCrumble = SfxSlider("Base se desfazendo", VolCrumble, SndCrumble);
        }
    }
}
