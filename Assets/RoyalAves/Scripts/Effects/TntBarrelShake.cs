// Barril TNT prestes a explodir: balança de um lado para o outro, cada vez mais forte, enquanto a sequência de uso
// (ItemDestroyAnimation) o faz inflar. Mexe só no giro do desenho; a escala e a posição são da sequência.
// Só visual: não decide nada do jogo.
using SweetSugar.Scripts.Items;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class TntBarrelShake : MonoBehaviour
    {
        /// Inclinação máxima para cada lado, em graus, e quantas idas e voltas por segundo.
        public static float Angle = 9f;
        public static float Speed = 7f;
        /// Tempo, em segundos, para o balanço chegar à força total.
        public static float Ramp = 0.35f;
        /// Tempo do barril balançando e inflando antes de explodir, em segundos (a janela de preview usa este valor).
        public static float ArmSeconds = 0.9f;

        /// Inclinação do barril, em graus, "time" segundos depois de começar a balançar.
        public static float AngleAt(float time) =>
            Angle * Mathf.SmoothStep(0.35f, 1f, time / Mathf.Max(0.01f, Ramp)) * Mathf.Sin(time * Speed * Mathf.PI * 2f);

        /// Quanto o barril infla em u (0-1) do tempo de armar: a mesma curva da sequência de uso do jogo.
        public static float SwellAt(float u)
        {
            var grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(u / 0.38f), 3f);
            var swell = Mathf.Clamp01((u - 0.68f) / 0.32f);
            return 1f + 0.16f * grow + 0.16f * swell * swell;
        }

        ItemPackage bomb;
        Transform view;
        Quaternion rest;
        float time;
        bool shaking;

        public static void Attach(ItemPackage bomb)
        {
            if (bomb == null) return;
            var shake = bomb.GetComponent<TntBarrelShake>();
            if (shake == null) shake = bomb.gameObject.AddComponent<TntBarrelShake>();
            shake.Restore();
            shake.bomb = bomb;
        }

        void LateUpdate()
        {
            if (bomb == null) return;
            var renderer = bomb.GetSpriteRenderer();
            var arming = bomb.destroying && renderer != null && renderer.enabled && TntBox.Barrel && TntBox.IsRest(renderer.sprite);
            if (!arming) { Restore(); return; }
            if (!shaking) { shaking = true; view = renderer.transform; rest = view.localRotation; time = 0f; }
            time += Time.deltaTime;
            view.localRotation = rest * Quaternion.Euler(0f, 0f, AngleAt(time));
        }

        void Restore()
        {
            if (shaking && view != null) view.localRotation = rest;
            shaking = false; view = null;
        }

        void OnDisable() => Restore();
    }
}
