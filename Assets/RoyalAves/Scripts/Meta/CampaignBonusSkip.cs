using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.System;
using UnityEngine;

namespace RoyalAves.Meta
{
    // The real bonus still calculates every point; skipping only fast-forwards its presentation.
    // Shows the original Sweet Sugar "Tap to Skip" text; a tap anywhere (LevelManager.MouseDown) fast-forwards.
    // The text is removed before the victory modal opens.
    public sealed class CampaignBonusSkip : MonoBehaviour
    {
        // Short grace period so the touch of the last move does not skip the bonus by accident.
        public const float RevealDelay=.5f;
        public const float FinishSpeed=16f;
        LevelManager owner;
        SweetSugar.Scripts.Level.LevelData data;
        GameObject hint;
        AudioSource effectsAudio;
        bool previousMute;
        float began, previousScale;
        bool completed, restored;
        public bool Requested { get; private set; }
        public bool ButtonVisible => hint!=null && hint.activeInHierarchy;

        public static CampaignBonusSkip Begin(LevelManager manager)
        {
            var existing=FindFirstObjectByType<CampaignBonusSkip>();
            if(existing!=null)return existing;
            var view=new GameObject("Pular bônus final").AddComponent<CampaignBonusSkip>();
            view.owner=manager;view.data=manager.levelData;view.began=Time.unscaledTime;
            var prefab=Resources.Load<GameObject>("Prefabs/TapToSkip");
            if(prefab!=null && MenuReference.THIS!=null)
            {
                view.hint=Instantiate(prefab,MenuReference.THIS.transform);
                view.hint.SetActive(false);
            }
            return view;
        }

        public void RequestSkip()
        {
            if(completed || Requested || owner==null || owner.levelData!=data ||
                owner.gameStatus!=GameState.PreWinAnimations || Time.unscaledTime-began<RevealDelay)return;
            Requested=true;previousScale=Time.timeScale;
            if(hint!=null)hint.SetActive(false);
            effectsAudio=SweetSugar.Scripts.SoundBase.Instance!=null?SweetSugar.Scripts.SoundBase.Instance.GetComponent<AudioSource>():null;
            if(effectsAudio!=null){previousMute=effectsAudio.mute;effectsAudio.Stop();effectsAudio.mute=true;}
            Time.timeScale=FinishSpeed;
        }
        void Update()
        {
            if(owner==null || owner.levelData!=data || owner.gameStatus!=GameState.PreWinAnimations){Complete();return;}
            if(!Requested && hint!=null && !hint.activeSelf && Time.unscaledTime-began>=RevealDelay)hint.SetActive(true);
        }
        // LevelManager.Update resets Time.timeScale every frame outside of Playing; reapply after it.
        void LateUpdate()
        {
            if(Requested && !completed)Time.timeScale=FinishSpeed;
        }
        void Restore()
        {
            if(restored)return;restored=true;
            if(Requested)Time.timeScale=previousScale;
            if(effectsAudio!=null){effectsAudio.Stop();effectsAudio.mute=previousMute;}
            if(hint!=null)Destroy(hint);
        }
        public void Complete()
        {
            if(completed)return;completed=true;Restore();
            gameObject.SetActive(false);Destroy(gameObject);
        }
        void OnDestroy()=>Restore();
    }
}
