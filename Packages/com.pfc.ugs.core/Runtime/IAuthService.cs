using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.UGS.Core
{
    /// <summary>
    /// Interface for authentication services.
    /// </summary>
    public interface IAuthService : IService
    {
        /// <summary>Whether the user is signed in.</summary>
        bool IsSignedIn { get; }

        /// <summary>The current player ID.</summary>
        string PlayerId { get; }

        /// <summary>The current access token.</summary>
        string AccessToken { get; }

        /// <summary>Whether this is a new player (first sign-in).</summary>
        bool IsNewPlayer { get; }

        /// <summary>Sign in anonymously.</summary>
        Task<AuthResult> SignInAnonymouslyAsync(CancellationToken cancellationToken = default);

        /// <summary>Sign out the current user.</summary>
        void SignOut();

        /// <summary>Delete the current account.</summary>
        Task<bool> DeleteAccountAsync(CancellationToken cancellationToken = default);

        /// <summary>Fired when sign-in state changes.</summary>
        event Action<bool> OnSignInStateChanged;

        /// <summary>Fired when session expires.</summary>
        event Action OnSessionExpired;
    }

    /// <summary>
    /// Result of an authentication operation.
    /// </summary>
    public readonly struct AuthResult
    {
        public bool Success { get; }
        public string PlayerId { get; }
        public string Error { get; }
        public bool IsNewPlayer { get; }

        public static AuthResult Succeeded(string playerId, bool isNewPlayer)
            => new AuthResult(true, playerId, null, isNewPlayer);

        public static AuthResult Failed(string error)
            => new AuthResult(false, null, error, false);

        private AuthResult(bool success, string playerId, string error, bool isNewPlayer)
        {
            Success = success;
            PlayerId = playerId;
            Error = error;
            IsNewPlayer = isNewPlayer;
        }
    }
}
