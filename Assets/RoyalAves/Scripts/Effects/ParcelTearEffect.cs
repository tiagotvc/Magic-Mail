using System;
using System.Collections;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.System;
using UnityEngine;

namespace RoyalAves.Effects
{
    public sealed class ParcelTearEffect : MonoBehaviour
    {
        public const float Duration = 0.42f;
        const float TensionDuration = 0.08f;
        LevelManager manager;
        AnimateItems barrier;
        Action onComplete;
        SpriteRenderer visual;
        Quaternion restRotation;
        bool cabinet,soft3D;
        float playbackSpeed = 1f;

        public static void Play(SpriteRenderer source, LevelManager manager, Action onComplete, bool cabinet = false, float playbackSpeed = 1f)
        {
            var root = new GameObject("ParcelCompletionFX");
            root.transform.SetParent(source.transform.parent, false);
            root.transform.localPosition = source.transform.localPosition;
            root.transform.localRotation = source.transform.localRotation;
            root.transform.localScale = source.transform.localScale;
            var effect = root.AddComponent<ParcelTearEffect>();
            effect.cabinet = cabinet;
            effect.playbackSpeed = Mathf.Max(0.1f, playbackSpeed);
            effect.Initialize(source, manager, onComplete);
        }

        void Initialize(SpriteRenderer source, LevelManager owner, Action callback)
        {
            manager = owner;
            soft3D=Soft3DElementStyle.Has(source);
            onComplete = callback;
            restRotation = transform.localRotation;
            // Keep the short completion barrier, independent of decorative falling wood.
            barrier = gameObject.AddComponent<AnimateItems>();
            barrier.target = true;
            barrier.linkObjectHash = source.transform.parent.gameObject.GetHashCode();
            manager.animateItems.Add(barrier);
            visual = gameObject.AddComponent<SpriteRenderer>();
            visual.sprite = source.sprite;
            visual.sharedMaterial = source.sharedMaterial;
            visual.color = source.color;
            visual.flipX = source.flipX;
            visual.flipY = source.flipY;
            visual.sortingLayerName = PowerUpEffectOrder.SortingLayer;
            visual.sortingOrder = PowerUpEffectOrder.Value;
            StartCoroutine(Animate());
        }

        static readonly Color[] CrateTones = { WoodShards.WoodDark, WoodShards.WoodLight, WoodShards.WoodCore };

        IEnumerator Animate()
        {
            float elapsed = 0f;
            bool burstStarted = false;
            while (elapsed < Duration)
            {
                elapsed += Time.deltaTime * ParcelFeedbackSettings.Speed * playbackSpeed;
                if (elapsed < TensionDuration)
                {
                    float shake = Mathf.Sin(elapsed / TensionDuration * Mathf.PI * 4f);
                    transform.localRotation = restRotation * Quaternion.Euler(0f, 0f,
                        shake * 1.6f * ParcelFeedbackSettings.Intensity);
                }
                else if (!burstStarted)
                {
                    burstStarted = true;
                    transform.localRotation = restRotation;
                    // Caixa de madeira: quebra em cacos da própria arte (antes eram lascas genéricas, BoxBreakEffect.Burst).
                    var book=BookBlockerArt.Is(visual);
                    if(book){BlockerSounds.Play(BlockerSounds.BookBreak,1f,0.05f);BookBreakEffect.Play(visual);}
                    else if(BoxBreakEffect.IsCrateV2(visual)){BlockerSounds.Play(BlockerSounds.CrateBreak,1f,0.03f);WoodShards.BreakCrate(visual);}
                    else if(BoxBreakEffect.Handles(visual))SpriteShatterEffect.Play(visual);
                    else if(soft3D)Soft3DElementEffect.Burst(visual,new Color(.77f,.43f,.16f));
                    else if (cabinet) FallingBoardDebris.ShatterCabinet(visual);
                    else FallingBoardDebris.ShatterWood(visual, 1);
                    BreakAccent.Play(visual, book ? BookBreakEffect.Tones : CrateTones, cabinet ? 2f : 1f);
                    if (cabinet) ParcelSoundEffects.Play(1);
                    if(!soft3D && !book && !BoxBreakEffect.Handles(visual))ParcelSparkEffect.Play(visual, true);
                    visual.enabled = false;
                }
                yield return null;
            }
            // Objective completion does not wait for chips to reach the bottom of the screen.
            try { onComplete?.Invoke(); }
            finally
            {
                ReleaseBarrier();
                Destroy(gameObject);
            }
        }

        void ReleaseBarrier()
        {
            if (manager != null && barrier != null) manager.animateItems.Remove(barrier);
            barrier = null;
        }

        void OnDestroy()
        {
            // Restarting the field cancels collection and destroys its attached debris.
            ReleaseBarrier();
            onComplete = null;
        }
    }
}
