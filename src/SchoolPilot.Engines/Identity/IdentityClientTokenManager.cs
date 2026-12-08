

using Duende.IdentityModel.Client;
using NLog;
using SchoolPilot.Engines.Identity.Models;


namespace SchoolPilot.Engines.Identity
{
    public interface IIdentityClientTokenManager : IDisposable
    {
        /// <summary>
        ///     Retrieves a Client Credentials-granted OIDC token
        /// </summary>
        /// <returns>
        ///     Access Token
        /// </returns>
        Task<string> GetAccessTokenAsync();

        /// <summary>
        ///     Retrieves a Client Credentials-granted OIDC token
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel this operation.</param>
        /// <returns>
        ///     Access Token
        /// </returns>
        Task<string> GetAccessTokenAsync(CancellationToken cancellationToken);

        /// <summary>
        ///     Resets the Client Credentials-granted OIDC token represented by <paramref name="invalidAccessToken" />
        /// </summary>
        /// <param name="invalidAccessToken">The access token that caused an authorization failure</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        /// <remarks>
        ///     If <paramref name="invalidAccessToken" /> is no longer valid (e.g. another retry event has already
        ///     reset and requested a new token), the request is silently ignored with the assumption that a retry will
        ///     retrieve the new token.
        /// </remarks>
        Task UpdateTokenAfterAuthorizationFailureAsync(string invalidAccessToken);

        /// <summary>
        ///     Resets the Client Credentials-granted OIDC token represented by <paramref name="invalidAccessToken" />
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel this operation.</param>
        /// <param name="invalidAccessToken">The access token that caused an authorization failure</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        /// <remarks>
        ///     If <paramref name="invalidAccessToken" /> is no longer valid (e.g. another retry event has already
        ///     reset and requested a new token), the request is silently ignored with the assumption that a retry will
        ///     retrieve the new token.
        /// </remarks>
        Task UpdateTokenAfterAuthorizationFailureAsync(string invalidAccessToken, CancellationToken cancellationToken);

        Task<TokenResponse> GetAccountTokenResponseAsync(string subjectId, string password);
        bool ValidateTokenExpiration(DateTime tokenExpiration);
    }

    public class IdentityClientTokenManager : IIdentityClientTokenManager
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly TokenClient _tokenClient;
        private readonly HttpMessageInvoker _messageInvoker;
        private readonly TimeSpan _tokenExpirationBuffer;
        private static readonly Random Random = new Random();
        private readonly int _tokenExpirationSplay;

        private TokenResponse _tokenResponse;
        private DateTime _tokenExpiration;

        private readonly string _tokenRequestUri;
        private readonly string _clientId;

        /// <summary>
        ///     Initializes a <see cref="IdentityClientTokenManager" /> with the given Token Request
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
        /// <param name="tokenExpirationSplayInMinutes">Splay time added before tokenExpirationBufferInMinutes</param>
        /// 
        public IdentityClientTokenManager(string tokenRequestUri,
                                                string clientId,
                                                string clientSecret,
                                                int tokenExpirationBufferInMinutes = 2,
                                                int tokenExpirationSplayInMinutes = 5)
        {
            if (!Uri.IsWellFormedUriString(tokenRequestUri, UriKind.Absolute))
            {
                throw new ArgumentException("Token Request URI must be a well-formed URI string.", nameof(tokenRequestUri));
            }

            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new ArgumentException("Client ID must be a non-null, non-empty string", nameof(clientId));
            }

            if (string.IsNullOrWhiteSpace(clientSecret))
            {
                throw new ArgumentException("Client Secret must be a non-null, non-empty string", nameof(clientSecret));
            }

            if (tokenExpirationBufferInMinutes < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tokenExpirationBufferInMinutes),
                    tokenExpirationBufferInMinutes,
                    "Token Expiration Buffer must be at least zero.");
            }

            _tokenRequestUri = tokenRequestUri;
            _clientId = clientId;
            _messageInvoker = new HttpMessageInvoker(new HttpClientHandler(), true);
            _tokenClient = new TokenClient(_messageInvoker, new TokenClientOptions
            {
                Address = tokenRequestUri,
                ClientId = clientId,
                ClientSecret = clientSecret
            });
            _tokenExpirationBuffer = TimeSpan.FromMinutes(tokenExpirationBufferInMinutes);
            _tokenExpirationSplay = tokenExpirationSplayInMinutes;
        }

        public Task<string> GetAccessTokenAsync()
        {
            return GetAccessTokenAsync(CancellationToken.None);
        }

        public async Task<TokenResponse> GetAccountTokenResponseAsync(string subjectId, string password)
        {
            var response = await _tokenClient.RequestPasswordTokenAsync(subjectId, password, "openid");
            if (response != null && !string.IsNullOrEmpty(response.AccessToken))
            {
                return response;
            }
            Logger.Error("Failed to get access token. SubjectId:{0}", subjectId);
            return null;
        }

        public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
        {
            Logger.Debug("Received request for access token ('{0}'@'{1}')", _clientId, _tokenRequestUri);

            await UpdateTokenAsync(cancellationToken);

            var token = _tokenResponse.AccessToken;

            if (token == null)
            {
                Logger.Error("Unexpected null access token in token response ('{0}'@'{1}')",
                    _clientId, _tokenRequestUri);
                return null;
            }

            Logger.Debug($"Found access token in token response ('{_clientId}'@'{_tokenRequestUri}')");
            var identityToken = new IdentityAccessToken
            {
                Token = token,
                TokenType = _tokenResponse.TokenType
            };
            return identityToken.ToString();

        }

        public Task UpdateTokenAfterAuthorizationFailureAsync(string invalidAccessToken)
        {
            return UpdateTokenAfterAuthorizationFailureAsync(invalidAccessToken, CancellationToken.None);
        }

        public async Task UpdateTokenAfterAuthorizationFailureAsync(string invalidAccessToken, CancellationToken cancellationToken)
        {
            Logger.Info($"Received request to update token after authorization failure ('{_clientId}'@'{_tokenRequestUri}')");

            if (invalidAccessToken == null)
            {
                Logger.Error($"Invalid token update request; the given access token is null ('{_clientId}'@'{_tokenRequestUri}')");
                return;
            }

            if (invalidAccessToken != _tokenResponse.AccessToken)
            {
                Logger.Info(
                    $"Ignoring token update request since the given access token is no longer current ('{_clientId}'@'{_tokenRequestUri}')"
                );
                return;
            }

            Logger.Info($"Forcing token update ('{_clientId}'@'{_tokenRequestUri}')");

            _tokenResponse = null;
            await UpdateTokenAsync(cancellationToken);
        }

        public bool ValidateTokenExpiration(DateTime tokenExpiration)
        {
            var splayAmount = TimeSpan.FromMinutes(Random.Next(0, _tokenExpirationSplay));
            var expirationBuffer = _tokenExpirationBuffer + splayAmount;
            return DateTime.UtcNow <= tokenExpiration - expirationBuffer;
        }

        private async Task UpdateTokenAsync(CancellationToken cancellationToken)
        {
            if (_tokenResponse == null || _tokenResponse.IsError || string.IsNullOrWhiteSpace(_tokenResponse.AccessToken))
            {
                Logger.Info($"Performing initial or out-of-band token update ('{_clientId}'@'{_tokenRequestUri}')");
                _tokenResponse = await _tokenClient.RequestClientCredentialsTokenAsync(
                    scope: "trusted",
                    cancellationToken: cancellationToken);
                _tokenExpiration = DateTime.UtcNow + TimeSpan.FromSeconds(_tokenResponse.ExpiresIn);
            }
            else if (!ValidateTokenExpiration(_tokenExpiration))
            {
                if (string.IsNullOrWhiteSpace(_tokenResponse.RefreshToken))
                {
                    Logger.Info($"Updating token ('{_clientId}'@'{_tokenRequestUri}')");
                    _tokenResponse = await _tokenClient.RequestClientCredentialsTokenAsync(
                        scope: "trusted",
                        cancellationToken: cancellationToken);
                }
                else
                {
                    Logger.Info($"Refreshing token ('{_clientId}'@'{_tokenRequestUri}')");
                    _tokenResponse = await _tokenClient.RequestRefreshTokenAsync(
                        _tokenResponse.RefreshToken, cancellationToken: cancellationToken);
                }

                _tokenExpiration = DateTime.UtcNow + TimeSpan.FromSeconds(_tokenResponse.ExpiresIn);
            }

            if (_tokenResponse.IsError)
            {
                Logger.Error($"Error requesting token: '{_tokenResponse.Error}', '{_tokenResponse.HttpErrorReason}' ('{_clientId}'@'{_tokenRequestUri}')");
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _messageInvoker.Dispose();
        }
    }
}
