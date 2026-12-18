// // ©2015 - Present Candy Smith
// // All rights reserved
// // Redistribution of this software is strictly not allowed.
// // Copy of this software can be obtained from unity asset store only.
// // THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// // IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// // FITNESS FOR A PARTICULAR PURPOSE AND NON-INFRINGEMENT. IN NO EVENT SHALL THE
// // AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// // LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// // OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// // THE SOFTWARE.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
using SweetSugar.Scripts.AdsEvents;
#endif

//2.2
namespace SweetSugar.Scripts.AdsEvents.GoogleRewardedAds
{
    public class RewAdmobManager : MonoBehaviour
    {
        public static RewAdmobManager THIS;
        #if GOOGLE_MOBILE_ADS
    private RewardedAd rewardBasedVideo;
    private Action resultCallback;

    public UnityEvent OnAdFailedToLoadEvent;
    public UnityEvent OnAdOpeningEvent;
    public UnityEvent OnAdFailedToShowEvent;
    public UnityEvent OnUserEarnedRewardEvent;
    public UnityEvent OnAdClosedEvent;
    
    int npaValue = -1;

    // Correio Mágico: o template carregava o vídeo premiado uma vez só (sem nova tentativa após falha e sem recarregar
    // depois de exibido), e os botões "x2" ficavam desligados. Agora: recarrega ao fechar/falhar a exibição e tenta
    // de novo após falha de carga com espera crescente (5, 10, 20, 40, 60 s). Retornos do SDK passam pela fila abaixo
    // para rodar na thread principal.
    static readonly float[] RetryDelays = { 5f, 10f, 20f, 40f, 60f };
    readonly Queue<Action> mainThread = new Queue<Action>();
    bool started, loading;
    int failedLoads;
    float retryAt = -1f;

    void Post(Action action)
    {
        lock (mainThread) mainThread.Enqueue(action);
    }

    void Update()
    {
        while (true)
        {
            Action next;
            lock (mainThread)
            {
                if (mainThread.Count == 0) break;
                next = mainThread.Dequeue();
            }
            try { next?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        if (retryAt >= 0f && Time.unscaledTime >= retryAt)
        {
            retryAt = -1f;
            RequestRewardBasedVideo();
        }
        // rede de segurança (a cada 5 s): sem anúncio, ou com anúncio vencido fora da tela, sem carga em andamento e
        // sem nova tentativa marcada, pede outro
        else if (started && !loading && retryAt < 0f && !showing && Time.unscaledTime >= nextHealthCheck)
        {
            nextHealthCheck = Time.unscaledTime + 5f;
            if (rewardBasedVideo == null || !rewardBasedVideo.CanShowAd()) RequestRewardBasedVideo();
        }
    }

    bool showing;
    float nextHealthCheck;

    void ScheduleRetry(float delay)
    {
        if (retryAt < 0f || Time.unscaledTime + delay < retryAt) retryAt = Time.unscaledTime + delay;
    }

    private void OnDestroy()
    {
        if (THIS != this) return;
        THIS = null;
        if (rewardBasedVideo != null) { rewardBasedVideo.Destroy(); rewardBasedVideo = null; }
    }

    private void Awake()
    {
        if (THIS == null)
            THIS = this;
        else if (THIS != this)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(this);
    }

    private AdRequest CreateAdRequest()
    {
        //return new AdRequest.Builder().AddExtra ("npa", npaValue.ToString ()).Build();
        return new AdRequest();
    }
    
    public void Start()
    {
        npaValue = PlayerPrefs.GetInt ("npa", 0);
        started = true;
        RequestRewardBasedVideo();
    }

    private void RequestRewardBasedVideo()
    {
        if (loading) return;
        // Correio Mágico: AdsManager ainda não existe (ordem de inicialização): tenta de novo em 2 s.
        var ads = AdsManager.THIS;
        if (ads == null) { ScheduleRetry(2f); return; }
#if UNITY_ANDROID
        string adUnitId = ads.admobRewardedUIDAndroid;
#elif UNITY_IPHONE
        string adUnitId = ads.admobRewardedUIDIOS;
#else
            string adUnitId = "unexpected_platform";
#endif

        // Correio Mágico: descarta o anúncio anterior (exibido ou vencido) antes de pedir outro.
        if (rewardBasedVideo != null)
        {
            rewardBasedVideo.Destroy();
            rewardBasedVideo = null;
        }
        loading = true;

          // create new rewarded ad instance
        RewardedAd.Load(adUnitId, CreateAdRequest(),
            (RewardedAd ad, LoadAdError loadError) => Post(() => OnRewardedLoaded(ad, loadError)));
    }

    void OnRewardedLoaded(RewardedAd ad, LoadAdError loadError)
    {
        loading = false;
        if (loadError != null || ad == null)
        {
            Debug.Log(loadError != null
                ? "Rewarded ad failed to load with error: " + loadError.GetMessage()
                : "Rewarded ad failed to load.");
            if (ad != null) ad.Destroy();
            var delay = RetryDelays[Mathf.Min(failedLoads, RetryDelays.Length - 1)];
            failedLoads++;
            ScheduleRetry(delay);
            OnAdFailedToLoadEvent?.Invoke();
            return;
        }

        Debug.Log("Rewarded ad loaded.");
        failedLoads = 0;
        retryAt = -1f;
        if (rewardBasedVideo != null && rewardBasedVideo != ad) rewardBasedVideo.Destroy();
        rewardBasedVideo = ad;

        ad.OnAdFullScreenContentOpened += () => Post(() =>
        {
            Debug.Log("Rewarded ad opening.");
            OnAdOpeningEvent?.Invoke();
        });
        ad.OnAdFullScreenContentClosed += () => Post(() =>
        {
            Debug.Log("Rewarded ad closed.");
            showing = false;
            OnAdClosedEvent?.Invoke();
            if (rewardBasedVideo == ad) RequestRewardBasedVideo(); // já prepara o próximo
        });
        ad.OnAdImpressionRecorded += () =>
        {
            Debug.Log("Rewarded ad recorded an impression.");
        };
        ad.OnAdClicked += () =>
        {
            Debug.Log("Rewarded ad recorded a click.");
        };
        ad.OnAdFullScreenContentFailed += (AdError error) => Post(() =>
        {
            Debug.Log("Rewarded ad failed to show with error: " + error?.GetMessage());
            showing = false;
            OnAdFailedToShowEvent?.Invoke();
            if (rewardBasedVideo == ad) RequestRewardBasedVideo();
        });
        ad.OnAdPaid += (AdValue adValue) =>
        {
            string msg = string.Format("{0} (currency: {1}, value: {2}",
                                       "Rewarded ad received a paid event.",
                                       adValue.CurrencyCode,
                                       adValue.Value);
            Debug.Log(msg);
        };
    }

    public bool IsRewardedAdIsLoaded()
    {
        return rewardBasedVideo != null && rewardBasedVideo.CanShowAd();
    }

    public void ShowRewardedAd(Action resultCallback)
    {
        if (rewardBasedVideo == null || !IsRewardedAdIsLoaded())
        {
            Debug.Log("Rewarded ad is not ready yet.");
            // Correio Mágico: sem exibir não há prêmio; só pede outro anúncio (o vencido é descartado).
            if (!loading) { retryAt = -1f; RequestRewardBasedVideo(); }
            return;
        }

        // Correio Mágico: o prêmio roda na thread principal (mexe em PlayerPrefs e UI).
        showing = true;
        rewardBasedVideo.Show((Reward reward) => Post(() =>
        {
            Debug.Log("Rewarded ad granted a reward: " + (reward != null ? reward.Amount : 0));
            OnUserEarnedRewardEvent?.Invoke();
            resultCallback?.Invoke();
        }));
    }

    public void HandleRewardBasedVideoLoaded(object sender, EventArgs args)
    {
        MonoBehaviour.print("HandleRewardBasedVideoLoaded event received");
    }

    public void HandleRewardBasedVideoFailedToLoad(object sender, LoadAdError args)
    {
        MonoBehaviour.print(
            "HandleRewardBasedVideoFailedToLoad event received with message: "
                             + args);
        this.RequestRewardBasedVideo();

    }

    public void HandleRewardBasedVideoOpened(object sender, EventArgs args)
    {
        MonoBehaviour.print("HandleRewardBasedVideoOpened event received");
    }

    public void HandleRewardBasedVideoStarted(object sender, EventArgs args)
    {
        MonoBehaviour.print("HandleRewardBasedVideoStarted event received");
    }

    public void HandleRewardBasedVideoClosed(object sender, EventArgs args)
    {
        MonoBehaviour.print("HandleRewardBasedVideoClosed event received");
        this.RequestRewardBasedVideo();
    }

    public void HandleRewardBasedVideoRewarded(object sender, Reward args)
    {
        string type = args.Type;
        double amount = args.Amount;
        MonoBehaviour.print(
            "HandleRewardBasedVideoRewarded event received for "
                        + amount.ToString() + " " + type);
        if (resultCallback != null) resultCallback();
        this.RequestRewardBasedVideo();

    }

    public void HandleRewardBasedVideoLeftApplication(object sender, EventArgs args)
    {
        MonoBehaviour.print("HandleRewardBasedVideoLeftApplication event received");
    }
        #endif
    }
}
