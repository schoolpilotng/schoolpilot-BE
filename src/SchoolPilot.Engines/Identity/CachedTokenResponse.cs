using Duende.IdentityModel.Client;
using IdentityModel.Client;

namespace SchoolPilot.Engines.Identity
{
    internal class CachedTokenResponse
    {
        public bool IsError { get; private set; }

        public long ExpiresIn { get; private set; }

        public string RefreshToken { get; private set; }

        public string Error { get; private set; }

        public string ErrorDescription { get; private set; }

        public string AccessToken { get; private set; }

        private CachedTokenResponse(TokenResponse response)
        {
            IsError = response.IsError;
            ExpiresIn = response.ExpiresIn;
            RefreshToken = response.RefreshToken;
            Error = response.Error;
            ErrorDescription = response.HttpErrorReason;
            AccessToken = response.AccessToken;
        }

        public static implicit operator CachedTokenResponse(TokenResponse response)
        {
            return response == null ? null : new CachedTokenResponse(response);
        }
    }
}
