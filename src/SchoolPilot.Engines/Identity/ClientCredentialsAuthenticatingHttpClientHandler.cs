using NLog;
using System.Net.Http.Headers;
using System.Net;
using System.Net.Http;
using Polly;
using Polly.Retry;
using Polly.Wrap;

namespace SchoolPilot.Engines.Identity
{
    /// <summary>
    ///     An <see cref="HttpClientHandler" /> that intercepts HTTP requests to retrieve and insert Client
    ///     Credentials-granted OAuth tokens into each request's <see cref="HttpRequestHeaders.Authorization" />
    ///     header.
    /// </summary>
    public sealed class ClientCredentialsAuthenticatingHttpClientHandler : HttpClientHandler
    {
        private const string ContextRequestKey = "Request";
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private static bool IsAuthenticationFailure(HttpStatusCode statusCode)
        {
            return statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden;
        }

        private readonly ClientCredentialsAuthenticationTokenManager _tokenManager;
        private readonly AsyncRetryPolicy<HttpResponseMessage> _executionPolicy;

        /// <summary>
        ///     Initializes a <see cref="ClientCredentialsAuthenticatingHttpClientHandler" /> with the given Client
        ///     Credentials token manager.
        /// </summary>
        /// <param name="tokenManager">
        ///     The token manager used to retrieve Client Credentials-granted OAuth tokens.
        /// </param>
        /// <param name="retriesAllowedPerSend">
        ///     The number of times to retry requesting a token and resending authenticated requests after
        ///     authentication failures on requests received by this handler. This does not apply to token requests.
        /// </param>
        /// <remarks>
        ///     Token requests dispatched by this handler (as opposed to authenticated API requests received by this
        ///     handler) are never retried. As such, <paramref name="retriesAllowedPerSend" /> does not apply to token
        ///     requests and any errors that occur during or in response to them are considered failures immediately.
        /// </remarks>
        public ClientCredentialsAuthenticatingHttpClientHandler(
            ClientCredentialsAuthenticationTokenManager tokenManager,
            int retriesAllowedPerSend = 1)
        {
            if (retriesAllowedPerSend < 0)
            {
                throw new ArgumentOutOfRangeException(
                    "retriesAllowedPerSend",
                    retriesAllowedPerSend,
                    "Retries Allowed Per Sent must be at least zero.");
            }

            _tokenManager = tokenManager;

            _executionPolicy = Policy<HttpResponseMessage>
                .HandleResult(response => IsAuthenticationFailure(response.StatusCode))
                .RetryAsync(retriesAllowedPerSend, OnRequestRetryAsync);
        }

        private async Task OnRequestRetryAsync(DelegateResult<HttpResponseMessage> result, int i, Context context)
        {
            Logger.Warn(
                $"Unexpected early token invalidation for execution '{context.CorrelationId}'; requesting token update ('{_tokenManager.ClientId}'@'{_tokenManager.TokenRequestUri}')"
            );

            var request = (HttpRequestMessage)context[ContextRequestKey];
            await _tokenManager.UpdateTokenAfterAuthorizationFailureAsync(CancellationToken.None, request.Headers.Authorization.Parameter);

            Logger.Debug(
                $"Token manager finished token update for execution '{context.CorrelationId}' ('{_tokenManager.ClientId}'@'{_tokenManager.TokenRequestUri}')"
            );
        }

        /// <summary>
        ///     Adds a Client Credentials-granted OAuth token to the given HTTP request message and sends it as an
        ///     asynchronous operation.
        /// </summary>
        /// <param name="request">The HTTP request to add a token for and send.</param>
        /// <param name="cancellationToken">A cancellation token to cancel this operation.</param>
        /// <returns>
        ///     The task object representing the asynchronous operation, whose result is the message in response to the
        ///     given request.
        /// </returns>
        /// <remarks>
        /// <para>
        ///     If no token has been requested yet, or the current token has (or is about to be) expired, this will
        ///     request a token using the Token Request URI and Client Credentials given when this handler was
        ///     initialized.
        /// </para>
        /// <para>
        ///     If the given request fails with a <see cref="HttpStatusCode.Unauthorized" /> (401) or
        ///     <see cref="HttpStatusCode.Forbidden" /> (403) status code, a new token will be requested and the given
        ///     request will be resent. This retry behavior occurs as many times as specified when this handler was
        ///     initialized.
        /// </para>
        /// <para>
        ///     If <paramref name="request" />'s <see cref="HttpRequestHeaders.Authorization" /> is <c>null</c>, no
        ///     token will be provided and the request will be sent unauthenticated.
        /// </para>
        /// </remarks>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                                                                     CancellationToken cancellationToken)
        {
            return await _executionPolicy.ExecuteAsync(
                ExecuteSendAsync,
                new Context("SendAsync") { { ContextRequestKey, request } },
                cancellationToken);
        }

        private async Task<HttpResponseMessage> ExecuteSendAsync(Context context, CancellationToken cancellationToken)
        {
            Logger.Info($"Starting API request execution for execution '{context.CorrelationId}' ('{_tokenManager.ClientId}'@'{_tokenManager.TokenRequestUri}')");

            var request = (HttpRequestMessage)context[ContextRequestKey];

            var isUsingClient = false;
            var authenticationHeader = request.Headers.Authorization;
            if (authenticationHeader != null && string.IsNullOrEmpty(authenticationHeader.Parameter))
            {
                isUsingClient = true;
                Logger.Debug(
                    $"Found auhorization header for execution '{context.CorrelationId}'; retrieving token from manager ('{_tokenManager.ClientId}'@'{_tokenManager.TokenRequestUri}')"
                );
                var token = await _tokenManager.GetAccessTokenAsync(cancellationToken);
                Logger.Debug($"Retrieved token for execution '{context.CorrelationId}' ('{_tokenManager.ClientId}'@'{_tokenManager.TokenRequestUri}')");
                request.Headers.Authorization = new AuthenticationHeaderValue(authenticationHeader.Scheme, token);
            }

            HttpResponseMessage message;

            // made a change here with reagrds to preview
            if (isUsingClient)
            {
                Logger.Debug(string.Format("Sending API request for execution '{0}' ('{1}'@'{2}')",
                    context.CorrelationId, _tokenManager.ClientId, _tokenManager.TokenRequestUri));

                message = await base.SendAsync(request, cancellationToken);

                Logger.Info(string.Format("Got '{0}' status code response for execution '{1}' ('{2}'@'{3}')",
                    message.StatusCode, context.CorrelationId, _tokenManager.ClientId, _tokenManager.TokenRequestUri));
            }
            else
            {
                Logger.Debug("Sending API request for execution '{0}' ('{1}')",
                    context.CorrelationId, authenticationHeader?.Parameter);
                message = await base.SendAsync(request, cancellationToken);
                Logger.Info("Got '{0}' status code response for execution '{1}' ('{2}')",
                    message.StatusCode, context.CorrelationId, authenticationHeader?.Parameter);
                //We are only logging the result's content for when we are dealing with a request which already had an auth token.
                if (!message.IsSuccessStatusCode)
                {
                    Logger.Info("Response for execution '{1}' ('{2}')",
                        context.CorrelationId, await message.Content.ReadAsStringAsync());
                }
            }

            return message;
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tokenManager.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
