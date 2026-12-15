// Aquecimento da bomba: na primeira explosão da sessão o jogo gerava, no mesmo quadro, as texturas desenhadas em código
// (anéis e raios de 512x512, ~110 ms cada uma no editor), carregava o som da explosão e criava ~150 objetos de sprite para o
// pool. Isso dava uma travadinha na primeira bomba. Aqui tudo é preparado quando a fase entra em jogo: a conta dos pixels
// roda fora da thread principal (Task), e só o envio da textura, o som e os objetos do pool ficam no quadro, em pedaços.
// Não muda nada no visual nem no comportamento dos efeitos.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        /// Quantos objetos de sprite o pool deve ter prontos (a explosão da bomba usa até ~150 de uma vez).
        const int PrewarmPoolSize = 160;
        const int PrewarmPoolPerFrame = 40;
        const string ExplosionSoundPath = "Audio/explosao-som";

        static AudioClip prewarmedExplosion;   // mantém o som carregado; o ItemDestroyAnimation pega o mesmo pelo Resources.Load
        bool prewarming;

        // Usados pelo Procedural: em modo "capturando" ele só anota qual desenho foi pedido; depois usa os pixels prontos.
        // (Lambdas sem captura são a mesma instância a cada chamada, por isso servem de chave. Se não forem, o Procedural
        // apenas calcula na hora, como antes.)
        static bool capturingProcedural;
        static Func<float, float, float> capturedAlpha;
        static int capturedSize;
        static readonly Dictionary<Func<float, float, float>, Color[]> preparedPixels = new Dictionary<Func<float, float, float>, Color[]>();

        static Color[] ProceduralPixels(int n, Func<float, float, float> alpha)
        {
            var pixels = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                    pixels[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)));
            return pixels;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void HookPrewarm()
        {
            LevelManager.OnEnterGame -= PrewarmOnEnterGame;
            LevelManager.OnEnterGame += PrewarmOnEnterGame;
        }

        static void PrewarmOnEnterGame()
        {
            var p = PowerUpVfx.Player;
            if (p != null && p.isActiveAndEnabled && !p.prewarming) p.StartCoroutine(p.Prewarm());
        }

        /// Gera antes as texturas da bomba, carrega o som da explosão e enche o pool. Pode ser chamado mais de uma vez:
        /// o que já existe é pulado.
        public IEnumerator Prewarm()
        {
            prewarming = true;
            try
            {
                if (prewarmedExplosion == null) prewarmedExplosion = Resources.Load<AudioClip>(ExplosionSoundPath);
                if (prewarmedExplosion != null && prewarmedExplosion.loadState == AudioDataLoadState.Unloaded) prewarmedExplosion.LoadAudioData();
                yield return null;

                foreach (var make in PrewarmSprites)
                {
                    capturingProcedural = true; capturedAlpha = null;
                    Sprite existing;
                    try { existing = make(); }
                    finally { capturingProcedural = false; }
                    if (existing != null || capturedAlpha == null) continue;      // já existia

                    var alpha = capturedAlpha; var n = capturedSize;
                    var task = Task.Run(() => ProceduralPixels(n, alpha));
                    while (!task.IsCompleted) yield return null;
                    if (task.Status == TaskStatus.RanToCompletion) preparedPixels[alpha] = task.Result;

                    var sprite = make();                                          // agora só SetPixels/Apply com os pixels prontos
                    preparedPixels.Remove(alpha);
                    if (sprite != null && additive != null) MaterialFor(sprite.texture);
                    yield return null;
                }
                if (RibbonProfile != null) yield return null;

                while (pool.Count < PrewarmPoolSize)
                {
                    for (var i = 0; i < PrewarmPoolPerFrame && pool.Count < PrewarmPoolSize; i++) pool.Push(CreatePooledRenderer());
                    yield return null;
                }
            }
            finally { prewarming = false; capturingProcedural = false; }
        }

        // Tudo que a bomba usa (explosão, bomba parada, armar e explosão dupla). As da explosão primeiro.
        static readonly Func<Sprite>[] PrewarmSprites =
        {
            () => BombRaysGlow, () => BombRaysLine, () => BombRingMagenta, () => BombRingGold, () => BombRingLine,
            () => BombDisc, () => BombCoreWhite, () => GlowDot, () => FlameBlob, () => CrossStar,
        };

        /// Mesmo objeto que o Rent cria quando o pool está vazio, já desligado e dentro do pool.
        SpriteRenderer CreatePooledRenderer()
        {
            if (poolRoot == null) { poolRoot = new GameObject("Pool").transform; poolRoot.SetParent(transform, false); }
            var go = new GameObject("VFX");
            go.transform.SetParent(poolRoot, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (defaultMaterial == null) defaultMaterial = sr.sharedMaterial;
            go.SetActive(false);
            return sr;
        }
    }
}
