using UnityEngine.Scripting;
using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if PFC_UGS && UNITY_SERVICES_CORE && UNITY_SERVICES_AUTH
using Unity.Services.Core;
using Unity.Services.Authentication;
#endif

namespace PFC.UGS.Core
{
    /// <summary>
    /// UGS Authentication service implementation.
    /// </summary>
    [Preserve]
    [Service(typeof(IAuthService))]
    public class UGSAuthService : IAuthService
    {
        public bool IsInitialized { get; private set; }

#if PFC_UGS && UNITY_SERVICES_AUTH
        public bool IsSignedIn => AuthenticationService.Instance.IsSignedIn;
        public string PlayerId => AuthenticationService.Instance.PlayerId;
        public string AccessToken => AuthenticationService.Instance.AccessToken;
#else
        public bool IsSignedIn => _mockSignedIn;
        public string PlayerId => _mockPlayerId;
        public string AccessToken => "";
        private bool _mockSignedIn;
        private string _mockPlayerId;
#endif

        public bool IsNewPlayer { get; private set; }

        public event Action<bool> OnSignInStateChanged;
        public event Action OnSessionExpired;

        public async Task<AuthResult> SignInAnonymouslyAsync(CancellationToken cancellationToken = default)
        {
#if PFC_UGS && UNITY_SERVICES_CORE && UNITY_SERVICES_AUTH
            try
            {
                // Initialize Unity Services if not already
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    // Note: Environment can be configured via Unity Dashboard or by calling
                    // UnityServices.InitializeAsync() with custom options in consuming project
                    await UnityServices.InitializeAsync();
                }

                // Subscribe to events
                AuthenticationService.Instance.SignedIn += HandleSignedIn;
                AuthenticationService.Instance.SignedOut += HandleSignedOut;
                AuthenticationService.Instance.Expired += HandleSessionExpired;

                // Sign in
                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                IsNewPlayer = AuthenticationService.Instance.IsSignedIn &&
                              string.IsNullOrEmpty(AuthenticationService.Instance.PlayerName);
                IsInitialized = true;

                UnityEngine.Debug.Log($"[PFC.UGS] Signed in as {PlayerId} (new player: {IsNewPlayer})");
                return AuthResult.Succeeded(PlayerId, IsNewPlayer);
            }
            catch (AuthenticationException ex)
            {
                UnityEngine.Debug.LogError($"[PFC.UGS] Authentication failed: {ex.Message}");
                return AuthResult.Failed(ex.Message);
            }
            catch (RequestFailedException ex)
            {
                UnityEngine.Debug.LogError($"[PFC.UGS] Request failed: {ex.Message}");
                return AuthResult.Failed(ex.Message);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.UGS] Sign-in failed: {ex.Message}");
                return AuthResult.Failed(ex.Message);
            }
#else
            // Mock sign-in for editor/testing
            _mockSignedIn = true;
            _mockPlayerId = "mock_player_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            IsNewPlayer = true;
            IsInitialized = true;

            UnityEngine.Debug.Log($"[PFC.UGS] Mock sign-in as {_mockPlayerId}");
            OnSignInStateChanged?.Invoke(true);

            return await Task.FromResult(AuthResult.Succeeded(_mockPlayerId, true));
#endif
        }

        public void SignOut()
        {
#if PFC_UGS && UNITY_SERVICES_AUTH
            if (AuthenticationService.Instance.IsSignedIn)
            {
                AuthenticationService.Instance.SignOut();
            }
#else
            _mockSignedIn = false;
            OnSignInStateChanged?.Invoke(false);
#endif
        }

        public async Task<bool> DeleteAccountAsync(CancellationToken cancellationToken = default)
        {
#if PFC_UGS && UNITY_SERVICES_AUTH
            try
            {
                await AuthenticationService.Instance.DeleteAccountAsync();
                UnityEngine.Debug.Log("[PFC.UGS] Account deleted.");
                return true;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.UGS] Failed to delete account: {ex.Message}");
                return false;
            }
#else
            _mockSignedIn = false;
            _mockPlayerId = null;
            return await Task.FromResult(true);
#endif
        }

#if PFC_UGS && UNITY_SERVICES_AUTH
        private void HandleSignedIn()
        {
            UnityEngine.Debug.Log("[PFC.UGS] User signed in.");
            OnSignInStateChanged?.Invoke(true);
        }

        private void HandleSignedOut()
        {
            UnityEngine.Debug.Log("[PFC.UGS] User signed out.");
            OnSignInStateChanged?.Invoke(false);
        }

        private void HandleSessionExpired()
        {
            UnityEngine.Debug.LogWarning("[PFC.UGS] Session expired.");
            OnSessionExpired?.Invoke();
        }
#endif
    }
}
