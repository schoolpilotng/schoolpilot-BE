

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using SchoolPilot.Common.Constants;
using System.Net;
using System.Security.Claims;

namespace SchoolPilot.Api.Filters
{
    /// <summary>
    ///  Attribute which allows a controller or action to require strict client credentials authentication
    /// </summary>

    public class StrictClientCredentialAuthorizeFilterAttribute : TypeFilterAttribute
    {
        public StrictClientCredentialAuthorizeFilterAttribute(params string[] clientIds) : base(typeof(StrictClientCredentialAuthorizeFilter))
        {
            Arguments = [clientIds];
        }
    }

    /// <summary>
    ///     Use this to ensure an endpoint can only be used by a specific client. UserAuthorizeFilterAttribute allows multiple
    ///     clients to access an endpoint,
    ///     with this attribute being used in conjunction to decrease the scope.
    ///     Do not use the attribute without UserAuthorizeFilterAttribute also applying, as it will ensure the proper scope and
    ///     sub are set.
    /// </summary>

    public class StrictClientCredentialAuthorizeFilter : IAsyncAuthorizationFilter
    {
        public IConfiguration _configuration { get; set; }

        /// <summary>
        ///     The client id of an application that is allowed to make a request.
        /// </summary>
        private readonly string[] _clientIds;


        /// <summary>
        /// Constructor for strict access for an endpoint
        /// </summary>
        /// <param name="configuration></param>
        /// <param name="clientIds">Client Id of another application. Value passed in should also be in AuthorizedClients app setting.</param>
        public StrictClientCredentialAuthorizeFilter(IConfiguration configuration,params string[] clientIds)
        {
            _configuration = configuration;
            _clientIds = clientIds;
        }

        private bool HandleVerification(AuthorizationFilterContext context)
        {
            var environment = _configuration["App:Environment"];
            if (environment != EnvironmentConstants.Production && environment != EnvironmentConstants.Staging)
            {
                return true;
            }

            if (context.HttpContext.User?.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
            {
                return false;
            }

            var clientId = identity.Claims.SingleOrDefault(x => x.Type == "client_id");
            //We only need to check the client id as UserAuthorizeFilterAttribute would have handled the other checks needed.
            return clientId != null
                   && _clientIds.Contains(clientId.Value);
        }

        public Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var success = HandleVerification(context);
            if (!success)
            {
                context.Result = new UnauthorizedObjectResult("Invalid user credential or client is not authorized to use this endpoint. If this endpoint requires authentication then consider checking if token within the Authorization header is valid and has not expired.");
            }

            return Task.CompletedTask;
        }
    }

}
