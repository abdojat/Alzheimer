using System;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Alzheimer.Client.Networking
{
    // Same SignalR socket as the game. Keep the account session in memory
    // across scenes, never in the seat credential, PlayerPrefs or diagnostics.
    public sealed partial class NetworkManager
    {
        private string _accountToken;
        private string _accountServer;
        public string AccountName { get; private set; }
        public event Action<string> SocialChanged;

        public void JoinInvitation(string id)
        {
            if (BeginLobbyOperation(LobbyOperation.Joining))
                _ = InvokeLobbyAsync("JoinInviteV1", new object[] { id });
        }

        // Called on Unity's main thread. JToken avoids reflection-only DTOs in IL2CPP.
        internal async Task<JToken> SocialAsync(string method, params object[] arguments)
        {
            var generation = Volatile.Read(ref _generation);
            try
            {
                var result = await InvokeAsync<JToken>(method, arguments);
                if (generation != Volatile.Read(ref _generation)) throw new OperationCanceledException();
                if (method == "SignInV1")
                {
                    _accountToken = result.Value<string>("token");
                    AccountName = result.Value<string>("name");
                    _accountServer = _serverUrl;
                }
                else if (method == "SignOutV1") ClearAccount();
                return result;
            }
            catch (Exception ex)
            {
                if (generation == Volatile.Read(ref _generation) && ex.Message.Contains("SignInRequired"))
                {
                    ClearAccount();
                    Notify(SocialChanged, "SignInRequired");
                }
                throw;
            }
        }

        private async Task RestoreAccountAsync()
        {
            if (_serverUrl != _accountServer) { ClearAccount(); Notify(SocialChanged, "SignInRequired"); return; }
            try
            {
                await SocialAsync("RestoreAccountV1", _accountToken);
                Notify(SocialChanged, "refresh");
            }
            catch (Exception) { /* Stale socket or expired session. Gameplay resumes independently. */ }
        }

        private void ClearAccount()
        {
            _accountToken = null;
            AccountName = null;
            _accountServer = null;
        }
    }
}
