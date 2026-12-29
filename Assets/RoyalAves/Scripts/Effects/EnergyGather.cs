// Energia acumulando: riscos claros e finos que vêm de fora para dentro, sem parar, em volta de um ponto.
// O mesmo desenho serve para a light ball sozinha (LightBallLaserV2) e para a união de duas (LightBallDuo):
// aqui fica só o roteiro de cada risco; quem desenha é o efeito dono, com os sprites dele.
using UnityEngine;

namespace RoyalAves.Effects
{
    public static class EnergyGather
    {
        /// Quantos riscos ao mesmo tempo.
        public static int Count = 26;
        /// De onde saem e até onde chegam, em casas a partir do centro.
        public static float Outer = 2.9f, Inner = 0.5f;
        /// Tempo de viagem de cada risco (segundos).
        public static float Seconds = 0.26f;
        /// Comprimento e espessura de cada risco, em casas.
        public static float Length = 1.5f, Width = 0.27f;
        public static float Alpha = 1f;
        /// Cor do risco (amarelo-dourado forte, que lê sobre o tabuleiro claro) e do miolo; CoreWidth = espessura do miolo em relação ao risco.
        public static Color Tint = new Color(1f, 0.62f, 0f), Core = new Color(1f, 0.97f, 0.72f);
        public static float CoreWidth = 0.38f;

        /// Risco "i" no instante "time": ângulo (radianos), distância do centro até a ponta de dentro (casas),
        /// comprimento (casas) e força (0..1). Cada risco nasce num ângulo novo a cada viagem.
        public static void Streak(int i, float time, out float angle, out float distance, out float length, out float alpha)
        {
            var period = Mathf.Max(0.05f, Seconds) * (0.8f + 0.5f * Hash(i, 1));
            var at = Mathf.Max(0f, time) / period + Hash(i, 2);
            var cycle = Mathf.FloorToInt(at);
            var u = at - cycle;
            angle = (i + Hash(i, cycle * 7 + 3)) / Mathf.Max(1, Count) * Mathf.PI * 2f;
            var outer = Outer * (0.75f + 0.35f * Hash(i, cycle * 5 + 4));
            distance = Mathf.Lerp(outer, Inner, u * (0.45f + 0.55f * u));      // acelera chegando
            length = Length * (0.6f + 0.6f * Hash(i, cycle * 3 + 5)) * (0.5f + 0.9f * u);
            alpha = Alpha * Mathf.Clamp01(u / 0.2f) * Mathf.Clamp01((1f - u) / 0.25f);
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
    }
}
