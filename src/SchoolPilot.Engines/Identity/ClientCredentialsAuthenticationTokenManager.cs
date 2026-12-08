

using Duende.IdentityModel.Client;
using NLog;
using Nito.AsyncEx;

namespace SchoolPilot.Engines.Identity
{
    public class ClientCredentialsAuthenticationTokenManager : IDisposable
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly AsyncLock _mutex;
        private readonly TokenClient _tokenClient;
        private readonly HttpMessageInvoker _messageInvoker;
        private readonly TimeSpan _tokenExpirationBuffer;
        private CachedTokenResponse _tokenResponse;
        private DateTime _tokenExpiration;

        public string TokenRequestUri { get; private set; }
        public string ClientId { get; private set; }

        /// <summary>
        ///     Initializes a <see cref="ClientCredentialsAuthenticationTokenManager" /> with the given Token Request
        ///     URI and Client Credentials.
        /// </summary>
        /// <param name="tokenRequestUri">
        ///     The full URL from which request Client Credentials granted OAuth tokens.
        /// </param>
        /// <param name="clientSecret">The Client Secret to use when requesting tokens.</param>
        /// <param name="clientId">The Client ID to use when requesting tokens.</param>
        /// <param name="tokenExpirationBufferInMinutes">
        ///     How many minutes before a token expires to discard that token and request a new one.
        /// </param>
        public ClientCredentialsAuthenticationTokenManager(string tokenRequestUri,
                                                           string clientId,
                                                           string clientSecret,
                                                           int tokenExpirationBufferInMinutes = 2)
        {
            if (!Uri.IsWellFormedUriString(tokenRequestUri, UriKind.Absolute))
            {
                throw new ArgumentException("Token Request URI must be a well-formed URI string.", "tokenRequestUri");
            }

            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new ArgumentException("Client ID must be a non-null, non-empty string", "clientId");
            }

            if (string.IsNullOrWhiteSpace(clientSecret))
            {
                throw new ArgumentException("Client Secret must be a non-null, non-empty string", "clientSecret");
            }

            if (tokenExpirationBufferInMinutes < 0)
            {
                throw new ArgumentOutOfRangeException(
                    "tokenExpirationBufferInMinutes",
                    tokenExpirationBufferInMinutes,
                    "Token Expiration Buffer must be at least zero.");
            }

            _mutex = new AsyncLock();
            TokenRequestUri = tokenRequestUri;
            ClientId = clientId;
            _messageInvoker = new HttpMessageInvoker(new HttpClientHandler(), true);
            _tokenClient = new TokenClient(_messageInvoker, new TokenClientOptions
            {
                Address = tokenRequestUri,
                ClientId = clientId,
                ClientSecret = clientSecret
            });
            _tokenExpirationBuffer = TimeSpan.FromMinutes(tokenExpirationBufferInMinutes);
        }

        /// <summary>
        ///     Retrieves a Client Credentials-granted OAuth token as an asynchronous operation.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel this operation.</param>
        /// <returns>
        ///     The task object representing the asynchronous operation, whose result is the access token.
        /// </returns>
        public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
        {
            Logger.Debug("Received request for access token ('{0}'@'{1}')", ClientId, TokenRequestUri);

            Logger.Debug("Waiting for mutex lock ('{0}'@'{1}')", ClientId, TokenRequestUri);
            using (await _mutex.LockAsync(cancellationToken))
            {
                Logger.Debug("Acquired mutex lock ('{0}'@'{1}')", ClientId, TokenRequestUri);

                await UpdateTokenInMutexLockAsync(cancellationToken);

                var token = _tokenResponse.AccessToken;

                if (token == null)
                {
                    Logger.Error("Unexpected null access token in token response ('{0}'@'{1}')",
                        ClientId, TokenRequestUri);
                    return null;
                }

                Logger.Debug($"Found access token in token response ('{ClientId}'@'{TokenRequestUri}')");
                return token;
            }
        }

        /// <summary>
        ///     Resets the Client Credentials-granted OAuth token represented by <paramref name="invalidAccessToken" />
        ///     as an asynchronous operation.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel this operation.</param>
        /// <param name="invalidAccessToken">The access token that caused an authorization failure</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        /// <remarks>
        ///     If <paramref name="invalidAccessToken" /> is no longer valid (e.g. another retry event has already
        ///     reset and requested a new token), the request is silently ignored with the assumption that a retry will
        ///     retrieve the new token.
        /// </remarks>
        public async Task UpdateTokenAfterAuthorizationFailureAsync(CancellationToken cancellationToken,
                                                                    string invalidAccessToken)
        {
            Logger.Info($"Received request to update token after authorization failure ('{ClientId}'@'{TokenRequestUri}')");

            if (invalidAccessToken == null)
            {
                Logger.Error($"Invalid token update request; the given access token is null ('{ClientId}'@'{TokenRequestUri}')");
                return;
            }

            Logger.Debug("Waiting for mutex lock ('{0}'@'{1}')", ClientId, TokenRequestUri);
            using (await _mutex.LockAsync(cancellationToken))
            {
                Logger.Debug("Acquired mutex lock ('{0}'@'{1}')", ClientId, TokenRequestUri);

                if (invalidAccessToken != _tokenResponse?.AccessToken)
                {
                    Logger.Info(
                        $"Ignoring token update request since the given access token is no longer current ('{ClientId}'@'{TokenRequestUri}')"
                    );
                    return;
                }

                Logger.Info($"Forcing token update ('{ClientId}'@'{TokenRequestUri}')");

                _tokenResponse = null;
                await UpdateTokenInMutexLockAsync(cancellationToken);
            }
        }

        private async Task UpdateTokenInMutexLockAsync(CancellationToken cancellationToken)
        {
            if (_tokenResponse == null || _tokenResponse.IsError || string.IsNullOrWhiteSpace(_tokenResponse.AccessToken))
            {
                Logger.Info($"Performing initial or out-of-band token update ('{ClientId}'@'{TokenRequestUri}')");
                _tokenResponse = await _tokenClient.RequestClientCredentialsTokenAsync(
                    scope: "trusted",
                    cancellationToken: cancellationToken);
                _tokenExpiration = DateTime.UtcNow + TimeSpan.FromSeconds(_tokenResponse.ExpiresIn);
            }
            else if (DateTime.UtcNow > _tokenExpiration - _tokenExpirationBuffer)
            {
                if (string.IsNullOrWhiteSpace(_tokenResponse.RefreshToken))
                {
                    Logger.Info($"Updating token ('{ClientId}'@'{TokenRequestUri}')");
                    _tokenResponse = await _tokenClient.RequestClientCredentialsTokenAsync(
                        scope: "trusted",
                        cancellationToken: cancellationToken);
                }
                else
                {
                    Logger.Info($"Refreshing token ('{ClientId}'@'{TokenRequestUri}')");
                    _tokenResponse = await _tokenClient.RequestRefreshTokenAsync(
                        _tokenResponse.RefreshToken, cancellationToken: cancellationToken);
                }
                _tokenExpiration = DateTime.UtcNow + TimeSpan.FromSeconds(_tokenResponse.ExpiresIn);
            }

            if (_tokenResponse.IsError)
            {
                Logger.Error($"Error requesting token: '{_tokenResponse.Error}', '{_tokenResponse.ErrorDescription}' ('{ClientId}'@'{TokenRequestUri}')");
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _messageInvoker.Dispose();
        }
    }
}
