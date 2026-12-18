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

#if CHARTBOOST_ADS
using ChartboostSDK;
#endif
using System.Collections.Generic;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Integrations;
using UnityEngine;
using UnityEngine.Events;
#if GOOGLE_MOBILE_ADS
using System;
using GoogleMobileAds.Api;
using SweetSugar.Scripts.AdsEvents.GoogleRewardedAds;
#endif
#if UNITY_ADS
using UnityEngine.Advertisements;

#endif

namespace SweetSugar.Scripts.AdsEvents
{
    /// <summary>
    /// Ads manager responsible for initialization and showing
    /// </summary>
    public class AdsManager : MonoBehaviour
    {
        public static AdsManager THIS;

        //EDITOR: ads events
        public List<AdEvents> adsEvents = new List<AdEvents>();

        //is unity ads enabled
        public bool enableUnityAds;

        //is admob enabled
        public bool enableGoogleMobileAds;

        //is chartboost enabled
        public bool enableChartboostAds;

        //is levelplay enabled
        public bool enableLevelPlayAds;

        //rewarded zone for Unity ads
        public string rewardedVideoZone;
        //admob stuff
#if GOOGLE_MOBILE_ADS
        public InterstitialAd interstitial;
        private AdRequest requestAdmob;
#endif
        public string admobUIDAndroid;
        public string admobRewardedUIDAndroid;
        public string admobUIDIOS;
        public string admobRewardedUIDIOS;

        [Space(20)] public string androidID;
        public string iOSID;
        public string unityRewardedAndroid;
        public string unityInterstitialAndroid;
        public string unityRewardedIOS;
        public string unityInterstitialIOS;

        private AdManagerScriptable adsSettings;
        private UnityAdsID unityAds;
        
        public UnityEvent OnAdLoadedEvent;
        public UnityEvent OnAdFailedToLoadEvent;
        public UnityEvent OnAdOpeningEvent;
        public UnityEvent OnAdFailedToShowEvent;
        public UnityEvent OnUserEarnedRewardEvent;
        public UnityEvent OnAdClosedEvent;

        private void Awake()
        {
            if (THIS == null) THIS = this;
            else if (THIS != this)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(this);
            adsSettings = Resources.Load<AdManagerScriptable>("Scriptable/AdManagerScriptable");
            adsEvents = new List<AdEvents>(adsSettings.adsEvents);
            adsEvents.ForEach(a => a.calls = 0);
            // Editor/Development Build => IDs de teste do Google; release => IDs reais do AdManagerScriptable.
            admobUIDAndroid = AdmobIds.Pick(adsSettings.admobUIDAndroid, AdmobIds.TestInterstitialAndroid);
            admobUIDIOS = AdmobIds.Pick(adsSettings.admobUIDIOS, AdmobIds.TestInterstitialIOS);
            admobRewardedUIDAndroid = AdmobIds.Pick(adsSettings.admobRewardedUIDAndroid, AdmobIds.TestRewardedAndroid);
            admobRewardedUIDIOS = AdmobIds.Pick(adsSettings.admobRewardedUIDIOS, AdmobIds.TestRewardedIOS);
#if UNITY_ADS //2.1.1
            gameObject.AddComponent<UnityAdsController>();
            enableUnityAds = true;
            unityAds = Resources.Load<UnityAdsID>("Scriptable/UnityAdsID");
            androidID = unityAds.androidID;
            iOSID = unityAds.iOSID;
            unityInterstitialAndroid = unityAds.unityInterstitialAndroid;
            unityInterstitialIOS = unityAds.unityInterstitialiOS;
            unityRewardedAndroid = unityAds.unityRewardedAndroid;
            unityRewardedIOS = unityAds.unityRewardediOS;
#if UNITY_ANDROID || UNITY_IOS
            UnityAdsController.Instance.InitAds();
#endif
#else
            enableUnityAds = false;
#endif

#if CHARTBOOST_ADS //1.6.1
		enableChartboostAds = true;
#else
            enableChartboostAds = false;
#endif

#if LEVELPLAY
            enableLevelPlayAds = true;
            gameObject.AddComponent<LevelPlayIntegration>();
#else
            enableLevelPlayAds = false;
#endif
            
#if GOOGLE_MOBILE_ADS
            enableGoogleMobileAds = true; //1.6.1
            // When true all events raised by GoogleMobileAds will be raised
            // on the Unity main thread. The default value is false.
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
#if UNITY_ANDROID
            MobileAds.Initialize(initStatus => { }); //2.1.6
            //interstitial = new InterstitialAd(admobUIDAndroid);
            LoadInterstitialAd(admobUIDAndroid);
#elif UNITY_IOS
        MobileAds.Initialize(initStatus => { }); //2.1.6
        //interstitial = new InterstitialAd(admobUIDIOS);
             LoadInterstitialAd(admobUIDIOS);
#else
        MobileAds.Initialize(initStatus => { }); //2.1.6
		//interstitial = new InterstitialAd (admobUIDAndroid);
             LoadInterstitialAd(admobUIDAndroid);
#endif

            // Create an empty ad request.
            //requestAdmob = new AdRequest.Builder().AddExtra ("npa", npaValue.ToString ()).Build();
            requestAdmob = new AdRequest();
            /*// Load the interstitial with the request.
            interstitial.LoadAd(requestAdmob);
            interstitial.OnAdLoaded += HandleInterstitialLoaded;
            interstitial.OnAdFailedToLoad += HandleInterstitialFailedToLoad;*/
#else
            enableGoogleMobileAds = false; //1.6.1
#endif
        }
#if GOOGLE_MOBILE_ADS

        private AdRequest CreateAdRequest()
        {
            //return new AdRequest.Builder().AddExtra ("npa", npaValue.ToString ()).Build();
            return new AdRequest();
        }
        
        // Correio Mágico: o intersticial não tentava de novo após falha de carga nem recarregava ao fechar. Agora
        // recarrega ao fechar/falhar a exibição e repete a carga com espera crescente (5, 10, 20, 40, 60 s).
        static readonly float[] InterstitialRetryDelays = { 5f, 10f, 20f, 40f, 60f };
        string interstitialUnitId;
        bool interstitialLoading;
        int interstitialFailedLoads;
        Coroutine interstitialRetry;

        global::System.Collections.IEnumerator RetryInterstitialAfter(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            interstitialRetry = null;
            if (interstitialUnitId != null) LoadInterstitialAd(interstitialUnitId);
        }

        public void LoadInterstitialAd(string _adUnitId)
        {
            // Correio Mágico: uma carga por vez; guarda o ID para as novas tentativas.
            interstitialUnitId = _adUnitId;
            if (interstitialLoading) return;
            if (interstitialRetry != null) { StopCoroutine(interstitialRetry); interstitialRetry = null; }

            // Clean up the old ad before loading a new one.
            if (interstitial != null)
            {
                interstitial.Destroy();
                interstitial = null;
            }

            Debug.Log("Loading the interstitial ad.");
            interstitialLoading = true;

            // send the request to load the ad.
            // Load an interstitial ad
        InterstitialAd.Load(_adUnitId, CreateAdRequest(),
            (InterstitialAd ad, LoadAdError loadError) =>
            {
                interstitialLoading = false;
                if (loadError != null || ad == null)
                {
                    Debug.Log(loadError != null
                        ? "Interstitial ad failed to load with error: " + loadError.GetMessage()
                        : "Interstitial ad failed to load.");
                    if (ad != null) ad.Destroy();
                    // Correio Mágico: nova tentativa com espera crescente.
                    var delay = InterstitialRetryDelays[Mathf.Min(interstitialFailedLoads, InterstitialRetryDelays.Length - 1)];
                    interstitialFailedLoads++;
                    if (this != null && isActiveAndEnabled && interstitialRetry == null)
                        interstitialRetry = StartCoroutine(RetryInterstitialAfter(delay));
                    return;
                }

                Debug.Log("Interstitial ad loaded.");
                interstitialFailedLoads = 0;
                interstitial = ad;

                ad.OnAdFullScreenContentOpened += () =>
                {
                    Debug.Log("Interstitial ad opening.");
                    OnAdOpeningEvent?.Invoke();
                };
                ad.OnAdFullScreenContentClosed += () =>
                {
                    Debug.Log("Interstitial ad closed.");
                    OnAdClosedEvent?.Invoke();
                    // Correio Mágico: já prepara o próximo (antes recarregava no Show e destruía o que estava na tela).
                    if (interstitial == ad && interstitialUnitId != null) LoadInterstitialAd(interstitialUnitId);
                };
                ad.OnAdImpressionRecorded += () =>
                {
                    Debug.Log("Interstitial ad recorded an impression.");
                };
                ad.OnAdClicked += () =>
                {
                    Debug.Log("Interstitial ad recorded a click.");
                };
                ad.OnAdFullScreenContentFailed += (AdError error) =>
                {
                    Debug.Log("Interstitial ad failed to show with error: " +
                              error?.GetMessage());
                    // Correio Mágico: falhou ao exibir, pede outro.
                    if (interstitial == ad && interstitialUnitId != null) LoadInterstitialAd(interstitialUnitId);
                };
                ad.OnAdPaid += (AdValue adValue) =>
                {
                    string msg = string.Format("{0} (currency: {1}, value: {2}",
                                               "Interstitial ad received a paid event.",
                                               adValue.CurrencyCode,
                                               adValue.Value);
                    Debug.Log(msg);
                };
            });
        }
#endif
#if GOOGLE_MOBILE_ADS
        public void HandleInterstitialLoaded(object sender, EventArgs args)
        {
            print("HandleInterstitialLoaded event received.");
        }

        public void HandleInterstitialFailedToLoad(object sender, LoadAdError args)
        {
            print("HandleInterstitialFailedToLoad event received with message: " + args);
        }
#endif

        public bool GetRewardedUnityAdsReady()
        {
#if APPODEAL
            return AppodealIntegration.THIS.IsRewardedLoaded();
#elif LEVELPLAY
            return LevelPlayIntegration.THIS.IsRewardedLoaded();
#elif UNITY_ADS
            return UnityAdsController.Instance != null && UnityAdsController.Instance.isLoaded;
#elif GOOGLE_MOBILE_ADS
            return RewAdmobManager.THIS != null && RewAdmobManager.THIS.IsRewardedAdIsLoaded(); // Correio Mágico: null-guard
#else
            return false;
#endif
        }

        private void OnDisable()
        {
#if GOOGLE_MOBILE_ADS
            if (interstitial != null)
            {
                interstitial.Destroy();
                interstitial = null;
            }

#endif
        }

        public delegate void RewardedShown();

        public static event RewardedShown OnRewardedShown;

        public void ShowRewardedAds()
        {
#if APPODEAL
            Debug.Log("show Rewarded ads video in " + LevelManager.THIS.gameStatus);

            if (GetRewardedUnityAdsReady())
            {
                AppodealIntegration.THIS.ShowRewardedAds();
            }
            else{
                #if UNITY_ADS
                Advertisement.Show(rewardedVideoZone, new ShowOptions
                {
                    resultCallback = result =>
                    {
                        if (result == ShowResult.Finished)
                        {
                            OnRewardedShown?.Invoke();
                            InitScript.Instance.ShowReward();
                        }
                    }
                });
                #endif
            }
#elif LEVELPLAY
            Debug.Log("show LevelPlay Rewarded ads video in " + LevelManager.THIS.gameStatus);
            if (LevelPlayIntegration.THIS != null)
            {
                LevelPlayIntegration.THIS.ShowRewardedAd();
            }
#elif UNITY_ADS
            Debug.Log("show Rewarded ads video in " + LevelManager.THIS.gameStatus);
            ShowVideo();

#elif GOOGLE_MOBILE_ADS //2.2
            bool stillShow = true;

#if UNITY_ADS
            stillShow = !GetRewardedUnityAdsReady ();
#endif
            if (stillShow && RewAdmobManager.THIS != null && InitScript.Instance != null) // Correio Mágico: null-guard
                RewAdmobManager.THIS.ShowRewardedAd(InitScript.Instance.ShowReward);
#endif
        }

        public void CheckAdsEvents(GameState state)
        {
            foreach (var item in adsEvents)
            {
                if (item.gameEvent == state)
                {
                    item.calls++;
                    if (item.calls % item.everyLevel == 0)
                        ShowAdByType(item.adType);
                }
            }
        }

        void ShowAdByType(AdType adType)
        {
            if (adType == AdType.AdmobInterstitial && enableGoogleMobileAds)
                ShowAds(false);
            else if (adType == AdType.UnityAdsInterstitial && enableUnityAds)
                ShowVideo(true);
            else if (adType == AdType.UnityAdsVideo && enableUnityAds)
                ShowVideo(false);
            else if (adType == AdType.ChartboostInterstitial && enableChartboostAds)
                ShowAds(true);
            else if (adType == AdType.Appodeal)
                ShowAds(false);
            else if (adType == AdType.LevelPlayInterstitial && enableLevelPlayAds)
                ShowLevelPlayInterstitial();
        }

        public void ShowVideo(bool isInterstitial = false)
        {
#if UNITY_ADS
            Debug.Log("show Unity ads in " + LevelManager.THIS.gameStatus);

            if (!isInterstitial)
            {
#if UNITY_ANDROID
                UnityAdsController.Instance.ShowAds(unityRewardedAndroid);
#elif UNITY_IOS
                UnityAdsController.Instance.ShowAds(unityRewardedIOS);
#endif
            }
            else
            {
#if UNITY_ANDROID
                UnityAdsController.Instance.ShowAds(unityInterstitialAndroid);
#elif UNITY_IOS
                UnityAdsController.Instance.ShowAds(unityInterstitialIOS);
#endif
            }

#elif GOOGLE_MOBILE_ADS
            Debug.Log("show Admob rewarded video ads in " + LevelManager.THIS.gameStatus);
#endif
        }

        public void ShowLevelPlayInterstitial()
        {
#if LEVELPLAY
            Debug.Log("show LevelPlay Interstitial in " + LevelManager.THIS.gameStatus);
            if (LevelPlayIntegration.THIS != null)
            {
                LevelPlayIntegration.THIS.ShowInterstitial();
            }
#endif
        }

        public void CacheRewarded()
        {
#if APPODEAL
        AppodealIntegration.THIS.RequestRewarded();
#endif
        }


        public void ShowAds(bool chartboost = true)
        {
#if APPODEAL
        if(AppodealIntegration.THIS.IsInterstitialLoaded())
        {
            Debug.Log("show  Interstitial in " + LevelManager.THIS.gameStatus);
            AppodealIntegration.THIS.ShowInterstitial();
        }
#elif LEVELPLAY
            if (LevelPlayIntegration.THIS != null && LevelPlayIntegration.THIS.IsInterstitialLoaded())
            {
                Debug.Log("show LevelPlay Interstitial in " + LevelManager.THIS.gameStatus);
                LevelPlayIntegration.THIS.ShowInterstitial();
            }
#endif
            if (chartboost)
            {
#if CHARTBOOST_ADS
            Debug.Log("show Chartboost Interstitial in " + LevelManager.THIS.gameStatus);

            Chartboost.showInterstitial(CBLocation.Default);
            Chartboost.cacheInterstitial(CBLocation.Default);
#endif
            }
            else
            {
#if GOOGLE_MOBILE_ADS
                Debug.Log("show admob Interstitial in " + LevelManager.THIS.gameStatus);
                if (interstitial != null && interstitial.CanShowAd())
                {
                    Debug.Log("Showing interstitial ad.");
                    interstitial.Show();
                    // Correio Mágico: o próximo é carregado quando este fecha (OnAdFullScreenContentClosed);
                    // recarregar aqui destruía o anúncio que estava sendo exibido.
                }
                else
                {
                    Debug.LogWarning("Interstitial ad is not ready yet.");
                    // Correio Mágico: sem anúncio pronto (falhou ou venceu), pede outro agora.
                    if (!interstitialLoading && interstitialUnitId != null) LoadInterstitialAd(interstitialUnitId);
                }
#endif
            }
        }

        public static void _OnRewardedShown()
        {
            OnRewardedShown?.Invoke();
        }
    }
}
