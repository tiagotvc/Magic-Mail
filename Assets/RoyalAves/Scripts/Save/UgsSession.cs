// Login único no Unity Gaming Services, usado pelo save na nuvem (UgsCloudProvider) e pelo ranking online
// (UgsRankingSource). Os dois chamam EnsureSignedInAsync: o primeiro faz o login, o outro espera o mesmo.
//
// Login automático (sem tela, sem digitar nada):
//   Android -> Google Play Games   (símbolo ROYAL_PLAYGAMES, pacote com.google.play.games)
//   iOS     -> Apple Game Center   (símbolo ROYAL_GAMEKIT, pacote com.apple.unityplugin.gamekit)
//   Se a plataforma não estiver configurada ou falhar -> conta anônima (vale só neste aparelho; ao configurar a
//   plataforma a conta passa a seguir o jogador).
// Compila com qualquer um dos pacotes de serviço (Cloud Save ou Leaderboards), que trazem o Authentication.
#if ROYAL_CLOUDSAVE || ROYAL_LEADERBOARDS
using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
#if UNITY_ANDROID && ROYAL_PLAYGAMES
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif
#if UNITY_IOS && ROYAL_GAMEKIT
using Apple.GameKit;
#endif

namespace RoyalAves.Save
{
    public static class UgsSession
    {
        static Task<bool> signingIn;

        public static bool IsSignedIn => UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;

        /// Id do jogador no Unity Authentication (vazio sem login).
        public static string PlayerId => IsSignedIn ? AuthenticationService.Instance.PlayerId : "";

        /// "Google Play Games", "Game Center" ou "" (conta anônima).
        public static string AccountLabel { get; private set; } = "";

        /// Entra na conta se ainda não entrou. Chamadas ao mesmo tempo esperam o mesmo login.
        public static Task<bool> EnsureSignedInAsync()
        {
            if (IsSignedIn) return Task.FromResult(true);
            if (signingIn == null || signingIn.IsCompleted) signingIn = SignInAsync();
            return signingIn;
        }

        static async Task<bool> SignInAsync()
        {
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                    await UnityServices.InitializeAsync();

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    var platform = await PlatformSignInAsync();
                    if (!platform) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                    AccountLabel = platform ? PlatformName : "";
                }
                return AuthenticationService.Instance.IsSignedIn;
            }
            catch (Exception e)
            {
                // Sem internet, projeto não ligado ao Unity Cloud (Edit > Project Settings > Services) etc.
                Debug.LogWarning("Royal Aves: serviços online indisponíveis (" + e.GetType().Name + "): " + e.Message);
                return false;
            }
        }

        // ---------------------------------------------------------------------------------------------

#if UNITY_ANDROID && ROYAL_PLAYGAMES
        const string PlatformName = "Google Play Games";

        static Task<bool> PlatformSignInAsync()
        {
            var done = new TaskCompletionSource<bool>();
            // Sem o Setup do Play Games (Window > Google Play Games > Setup > Android setup, com o XML do Play
            // Console), não há APP_ID no app: ativar o SDK assim derruba o jogo. Nesse caso fica no anônimo.
            if (!GameInfo.ApplicationIdInitialized())
            {
                Debug.LogWarning("Royal Aves: Google Play Games sem Setup (APP_ID); usando conta anônima.");
                return Task.FromResult(false);
            }
            try
            {
                PlayGamesPlatform.Activate();
                PlayGamesPlatform.Instance.Authenticate(status =>
                {
                    if (status != SignInStatus.Success) { done.TrySetResult(false); return; }
                    PlayGamesPlatform.Instance.RequestServerSideAccess(true, async code =>
                    {
                        try
                        {
                            await AuthenticationService.Instance.SignInWithGooglePlayGamesAsync(code);
                            done.TrySetResult(true);
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning("Royal Aves: login do Google Play Games no Unity Authentication falhou: " + e.Message);
                            done.TrySetResult(false);
                        }
                    });
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("Royal Aves: Google Play Games indisponível: " + e.Message);
                done.TrySetResult(false);
            }
            return done.Task;
        }
#elif UNITY_IOS && ROYAL_GAMEKIT
        const string PlatformName = "Game Center";

        static async Task<bool> PlatformSignInAsync()
        {
            try
            {
                if (!GKLocalPlayer.Local.IsAuthenticated) await GKLocalPlayer.Authenticate();
                if (!GKLocalPlayer.Local.IsAuthenticated) return false;
                var items = await GKLocalPlayer.Local.FetchItems();
                await AuthenticationService.Instance.SignInWithAppleGameCenterAsync(
                    Convert.ToBase64String(items.GetSignature()),
                    GKLocalPlayer.Local.TeamPlayerId,
                    items.PublicKeyUrl,
                    Convert.ToBase64String(items.GetSalt()),
                    items.Timestamp);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Royal Aves: login do Game Center falhou: " + e.Message);
                return false;
            }
        }
#else
        const string PlatformName = "";
        static Task<bool> PlatformSignInAsync() => Task.FromResult(false); // editor e plataformas sem login nativo
#endif
    }
}
#endif
