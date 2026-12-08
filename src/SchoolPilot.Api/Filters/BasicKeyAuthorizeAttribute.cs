

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;

namespace SchoolPilot.Api.Filters
{
    public class BasicKeyAuthorizeAttribute() : TypeFilterAttribute(typeof(BasicKeyAuthorizeAttribute));

    public class BasicKeyAuthorize : IAuthorizationFilter
    {
        private readonly IConfiguration _configuration;

        public BasicKeyAuthorize(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void OnAuthorization(AuthorizationFilterContext filterContext)
        {
            var apiKey = _configuration["WepApiKey"];
            if(!VerifyKey(filterContext, apiKey))
            {
                filterContext.Result = new UnauthorizedResult();
            }
        }

        private static bool VerifyKey(AuthorizationFilterContext filterContext, string apiKey)
        {
            if(filterContext.HttpContext.Request.Headers.TryGetValue("api_key", out var values))
            {
                return values.ToString() == apiKey;
            }

            // TODO: Removinmg case seems like a terrible idea as it makes it easier to guess a key
            var apiKeyPair = filterContext.HttpContext.Request.Query.FirstOrDefault(x => x.Key == "api_key");
            return apiKeyPair.Key != null && apiKeyPair.Value.ToString().Equals(apiKey, StringComparison.CurrentCultureIgnoreCase);
        }
    }
}
