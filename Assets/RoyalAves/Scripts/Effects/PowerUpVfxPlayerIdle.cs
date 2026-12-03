// Brilho permanente da color bomb parada no tabuleiro: raios de várias cores e o halo amarelo quente (o mesmo da flecha).
// Fica ligado o tempo todo, atrás das peças; quando a color bomb é usada, a carga mágica (LightBallEffect) assume.
// Parte do PowerUpVfxPlayer (mesmo pool, mesmos materiais), mas fora da lista de efeitos ativos: não conta no limite
// "maxActive" e não é derrubado por outros efeitos.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed partial class PowerUpVfxPlayer
    {
        [Serializable]
        public sealed class IdleGlowSettings
        {
            [Tooltip("Força geral do brilho parado (0 = desligado).")]
            [Range(0f, 1.5f)] public float strength = 0f;      // era 0,5: os raios saíram; o talismã agora tem fumaça mágica (jewelShine)
            [Tooltip("Comprimento dos raios parados, em relação aos da ativação.")]
            [Range(0.2f, 1.5f)] public float rayLength = 0.6f;
            [Tooltip("Tamanho do clarão quente atrás da color bomb parada, em relação ao da ativação.")]
            [Range(0.2f, 1.5f)] public float haloSize = 0.75f;
            [Tooltip("Espera antes de acender (deixa o salto de chegada acontecer primeiro).")]
            [Min(0)] public float delay = 0.2f;
            [Min(0.05f)] public float fadeIn = 0.45f;
            [Tooltip("Desenha o brilho atrás das peças do tabuleiro (camada e ordem abaixo). Desligado, fica por cima delas.")]
            public bool behindPieces = true;
            public string sortingLayer = "Default";
            public int sortingOrder = 1;
        }

        [Header("Color bomb parada: brilho permanente")]
        public IdleGlowSettings idleGlow = new IdleGlowSettings();

        /// Controle do brilho permanente de uma color bomb.
        public sealed class IdleGlow
        {
            internal bool stopped;
            public bool Alive { get; internal set; }
            public void Stop() => stopped = true;
        }

        readonly List<Effect> idleEffects = new List<Effect>();

        /// Liga o brilho permanente em volta de "follow" (o desenho da color bomb). behind = false: por cima das peças (preview).
        public IdleGlow PlayLightBallIdle(Transform follow, float cell, bool behind = true)
        {
            if (follow == null) return null;
            var handle = new IdleGlow { Alive = true };
            var effect = new LightBallIdleEffect { player = this, follow = follow, cell = cell, handle = handle, behind = behind };
            effect.Begin();
            idleEffects.Add(effect);
            effect.Evaluate(0f);
            return handle;
        }

        void TickIdle(float dt)
        {
            for (var i = idleEffects.Count - 1; i >= 0; i--)
            {
                var effect = idleEffects[i];
                effect.age += dt;
                if (effect.age >= effect.duration) { effect.Release(); idleEffects.RemoveAt(i); continue; }
                effect.Evaluate(effect.age);
            }
        }

        void StopIdle()
        {
            foreach (var effect in idleEffects) effect.Release();
            idleEffects.Clear();
        }

        /// Labareda em arco: fita curva colada num círculo, grossa no meio e pontuda nas duas pontas, com o meio saltando para fora.
        static void Crescent(Ribbon ribbon, Vector3 center, float radius, float mid, float span, float width, float bulge, Color core, Color tip, float alpha)
        {
            for (var k = 0; k <= RibbonSegments; k++)
            {
                var q = k / (float)RibbonSegments;
                var angle = mid + (q - 0.5f) * span;
                var swell = Mathf.Sin(Mathf.PI * q);
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                var point = center + direction * (radius + bulge * swell);
                var half = direction * (width * Mathf.Pow(swell, 0.8f) * (0.45f + 0.55f * q) * 0.5f);
                ribbon.v[2 * k] = point - half; ribbon.v[2 * k + 1] = point + half;
                var col = Color.Lerp(tip, core, swell);
                col.a = Mathf.Clamp01(alpha * Mathf.Pow(swell, 0.6f));
                ribbon.c[2 * k] = col; ribbon.c[2 * k + 1] = col;
            }
            ribbon.mesh.vertices = ribbon.v; ribbon.mesh.colors = ribbon.c;
        }

        sealed class LightBallIdleEffect : Effect
        {
            public Transform follow; public float cell; public IdleGlow handle; public bool behind;
            LightBallSettings s; IdleGlowSettings g;
            SpriteRenderer source, rimTight, rimWide, warmHalo;
            SpriteRenderer[] rainbow;
            // Pedra Arcana: correntes de energia que escapam pela borda e estrelinhas nos encontros das fissuras
            ArcaneSettings a; bool stone; Ribbon[] wisps; SpriteRenderer[] stars; ArcaneStone stoneView;
            Vector3 center;
            float endAt = -1f;
            const float FadeOut = 0.2f;

            public override void Begin()
            {
                s = player.lightBall; g = player.idleGlow;
                duration = float.MaxValue;
                center = follow.position;
                source = follow.GetComponent<SpriteRenderer>();
                rainbow = new SpriteRenderer[s.rainbowRays * 2];
                for (var i = 0; i < rainbow.Length; i++) rainbow[i] = Add(GlowDot, -6);
                warmHalo = Add(GlowDot, -6);
                rimWide = Add(RimHaloWide, -5);
                rimTight = Add(RimHalo, -5);
                if (behind && g.behindPieces)
                    foreach (var sr in sprites) { sr.sortingLayerName = g.sortingLayer; sr.sortingOrder = g.sortingOrder; }
                a = player.arcane; stone = ArcaneStone.Ready && ArcaneStone.IsStone(source);
                stoneView = stone ? follow.GetComponentInParent<ArcaneStone>() : null;
                wisps = new Ribbon[stone ? a.wisps : 0];
                for (var i = 0; i < wisps.Length; i++) wisps[i] = player.MakeRibbon("Corrente da pedra", 3, objects);
                stars = new SpriteRenderer[stone ? a.sparkles : 0];
                for (var i = 0; i < stars.Length; i++) stars[i] = Add(CrossStar, 4);
            }

            protected override void OnRelease() { handle.Alive = false; }

            public override void Evaluate(float t)
            {
                var alive = follow != null && follow.gameObject.activeInHierarchy && (source == null || source.enabled);
                if (alive) center = follow.position;
                if ((!alive || handle.stopped) && endAt < 0f) endAt = t;
                if (endAt >= 0f && t - endAt >= FadeOut) { duration = age; handle.Alive = false; }

                var p = player;
                var fade = Smooth((t - g.delay) / g.fadeIn) * (endAt < 0f ? 1f : 1f - Smooth((t - endAt) / FadeOut));
                var I = g.strength * fade;
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
                var hdr = p.Hdr; var warm = 1f + 0.5f * (hdr - 1f);

                // halo amarelo quente colado na borda e clarão quente atrás
                var rimRadius = RoundRadius(source, cell * 0.43f);
                var glowTint = stone ? a.idleHalo : s.warmGlow; var flare = stoneView != null ? stoneView.Flare * a.flareStrength : 0f; var glowGain = stone ? a.idleHaloStrength * (0.12f + 0.88f * flare) : 1f; var rays = stone ? a.idleRays : 1f;
                Place(rimTight, center, rimRadius * 4f, rimRadius * 4f, A(X(Color.Lerp(glowTint, Color.white, 0.35f), hdr), 0.85f * glowGain * I * (0.85f + 0.15f * pulse)));
                Place(rimWide, center, rimRadius * 4f, rimRadius * 4f, A(X(glowTint, warm), s.warmGlowAlpha * glowGain * I));
                var warmSize = s.warmGlowSize * g.haloSize * cell * (0.9f + 0.1f * pulse);
                Place(warmHalo, center, warmSize, warmSize, A(Color.Lerp(glowTint, Color.white, 0.25f), 0.55f * s.warmGlowAlpha * glowGain * I));

                // raios de várias cores girando devagar e pulsando
                var count = rainbow.Length / 2;
                for (var j = 0; j < count; j++)
                {
                    var angle = (j + 0.5f) / count * Mathf.PI * 2f + t * s.rainbowSpin * Mathf.Deg2Rad;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    var tint = Color.HSVToRGB(Mathf.Repeat(j / (float)count + 0.04f * t, 1f), 0.82f, 1f);
                    var beat = 0.78f + 0.22f * Mathf.Sin(t * 2.6f + j * 1.7f);
                    var length = s.rainbowLength * g.rayLength * cell * (0.6f + 0.4f * Hash(j, 611)) * beat;
                    var width = s.rainbowWidth * cell * (0.7f + 0.6f * Hash(j, 612));
                    var at = center + direction * (rimRadius * 0.8f + length * 0.5f);
                    PlaceStreak(rainbow[2 * j], at, direction, length, width, A(tint, 0.6f * s.rainbowAlpha * rays * I));
                    PlaceStreak(rainbow[2 * j + 1], at, direction, length * 0.8f, width * 0.26f, A(X(Color.Lerp(tint, Color.white, 0.6f), warm), 0.75f * s.rainbowAlpha * rays * I * beat));
                }

                // Pedra Arcana, no pulso forte: labaredas finas de energia saem pela borda, crescem para fora e somem
                var flarePhase = stoneView != null ? stoneView.FlarePhase : 1f;
                var flareIndex = stoneView != null ? stoneView.FlareIndex : 0;
                for (var j = 0; j < wisps.Length; j++)
                {
                    var w = Mathf.Clamp01((flarePhase - 0.16f * Hash(j, 921 + flareIndex)) / 0.8f);
                    var shown = flarePhase >= 1f ? 0f : Mathf.Pow(Mathf.Sin(Mathf.PI * w), 0.8f);
                    var side = Hash(j, 924 + flareIndex) > 0.5f ? 1f : -1f;
                    var mid = (j + Hash(j, 923 + flareIndex * 3)) / wisps.Length * Mathf.PI * 2f + side * 0.45f * w;
                    var reach = rimRadius * (0.98f + 0.08f * Hash(j, 925 + flareIndex) + 0.16f * w);
                    var span = (35f + 40f * Hash(j, 926 + flareIndex)) * Mathf.Deg2Rad * (0.5f + 0.5f * shown) * side;
                    var tone = j % 3 == 2 ? a.wispPink : a.wispColor;
                    Crescent(wisps[j], center, reach, mid, span, cell * a.wispWidth * (0.6f + 0.8f * Hash(j, 927 + flareIndex)) * shown, rimRadius * 0.07f,
                        X(Color.Lerp(tone, Color.white, 0.55f), hdr), tone, a.wispAlpha * fade * shown);
                }
                // estrelinhas acendendo nos encontros das fissuras durante o pulso
                var halfArt = source != null && source.sprite != null ? source.sprite.bounds.extents.x : 2f;
                for (var k = 0; k < stars.Length; k++)
                {
                    var phase = flarePhase >= 1f ? 0f : Mathf.Clamp01((flarePhase - 0.08f - 0.5f * Hash(k, 931 + flareIndex)) / 0.3f);
                    var spot = ArcaneStone.Junctions[Mathf.FloorToInt(Hash(k, 933 + flareIndex * 7) * ArcaneStone.Junctions.Length) % ArcaneStone.Junctions.Length];
                    var at = alive ? follow.TransformPoint(new Vector3(spot.x * halfArt, spot.y * halfArt, 0f)) : center;
                    var twinkle = Mathf.Sin(Mathf.PI * phase);
                    Place(stars[k], at, cell * 0.4f * twinkle, cell * 0.4f * twinkle, A(X(Color.white, hdr), fade * twinkle), 45f * phase);
                }
            }
        }
    }
}
