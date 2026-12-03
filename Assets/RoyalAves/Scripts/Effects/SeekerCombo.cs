// Combinação do seeker com outro power-up (seeker + bomba, seeker + line cleaner): os dois voam até o alvo girando um
// em volta do outro, com rastro de giro (motion blur), e o efeito do parceiro dispara direto na chegada.
// Aqui ficam os números e o desenho desse giro, usados pelo voo do jogo (MarmaladeFly) e pela janela de preview.
// Só visual: não decide nada do jogo.
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class SeekerCombo
    {
        /// Voltas por segundo de um em volta do outro.
        public static float RevsPerSecond = 4.2f;
        /// Raio da órbita, em alturas do desenho do seeker (a órbita é achatada, como vista meio de cima).
        public static float RadiusX = 0.34f, RadiusY = 0.13f;
        /// Espera antes de sair voando (os dois já girando), em segundos.
        public static float WindUpSeconds = 0.1f;
        /// O voo da dupla dura este tanto a mais que o do seeker sozinho, para o giro aparecer.
        public static float FlightTimeScale = 1.35f;
        /// Rastro de giro: distância entre uma cópia e a seguinte (radianos de órbita) e opacidade da primeira.
        public static float GhostStep = 0.42f, GhostAlpha = 0.4f;
        public const int Ghosts = 3;

        /// Posição de quem orbita, a partir do centro (o parceiro fica no ponto oposto). depth > 0 = na frente.
        public static Vector3 Orbit(float angle, float size, out float depth)
        {
            depth = Mathf.Sin(angle);
            return new Vector3(Mathf.Cos(angle) * size * RadiusX, depth * size * RadiusY, 0f);
        }

        /// Rastro de giro (motion blur): cópias do desenho nos pontos da órbita por onde ele acabou de passar, cada vez mais
        /// apagadas. sign: 1 para quem orbita, -1 para o parceiro. amount: abertura da órbita (0 = sem rastro).
        public static void Blur(SpriteRenderer source, ref SpriteRenderer[] ghosts, float angle, float size, float sign, float amount)
        {
            if (source == null) return;
            if (ghosts == null || ghosts.Length != Ghosts || ghosts[0] == null)
            {
                ghosts = new SpriteRenderer[Ghosts];
                for (var i = 0; i < Ghosts; i++)
                {
                    var go = new GameObject("Rastro de giro " + (i + 1)) { hideFlags = HideFlags.DontSave };
                    go.layer = source.gameObject.layer;
                    go.transform.SetParent(source.transform.parent, false);
                    ghosts[i] = go.AddComponent<SpriteRenderer>();
                }
            }
            for (var i = 0; i < Ghosts; i++)
            {
                var ghost = ghosts[i];
                ghost.enabled = source.enabled && amount > 0.01f;
                if (!ghost.enabled) continue;
                ghost.sprite = source.sprite; ghost.sharedMaterial = source.sharedMaterial;
                ghost.flipX = source.flipX; ghost.flipY = source.flipY;
                ghost.transform.localPosition = Orbit(angle - (i + 1) * GhostStep, size, out _) * (sign * amount);
                ghost.transform.localRotation = source.transform.localRotation;
                ghost.transform.localScale = source.transform.localScale;
                var color = source.color; color.a *= GhostAlpha * (1f - i / (float)Ghosts) * Mathf.Clamp01(amount);
                ghost.color = color;
                ghost.sortingLayerID = source.sortingLayerID; ghost.sortingOrder = source.sortingOrder - 1;
                ghost.maskInteraction = source.maskInteraction;
            }
        }

        public static void Clear(ref SpriteRenderer[] ghosts)
        {
            if (ghosts == null) return;
            foreach (var ghost in ghosts)
                if (ghost != null) { if (Application.isPlaying) Object.Destroy(ghost.gameObject); else Object.DestroyImmediate(ghost.gameObject); }
            ghosts = null;
        }
    }
}
