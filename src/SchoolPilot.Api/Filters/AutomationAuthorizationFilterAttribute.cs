

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text;

namespace SchoolPilot.Api.Filters
{
    public class AutomationAuthorizationFilterAttribute() : TypeFilterAttribute(typeof(AutomationAuthorizationFilter));

    public class AutomationAuthorizationFilter : IAuthorizationFilter
    {
        private List<string> _users;

        private readonly IConfiguration _configuration;

        public AutomationAuthorizationFilter(IConfiguration configuration)
        {
            _configuration = configuration;
        } 

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var success = HandleVerification(context);
            if (success)
            {
                context.Result = new UnauthorizedObjectResult("Invalid user credential or client is not authorized to use this endpoint. If this endpoint requires authentication then consider checking if token within the Authorization header is valid and has not expired.");
            }
        }

        private bool HandleVerification(AuthorizationFilterContext actionContext)
        {
            if (_users == null)
            {
                var automationAdmin = _configuration["AutomationAdmin"];
                var users = Encoding.UTF8.GetString(Convert.FromBase64String(automationAdmin));
                _users = new List<string>();
                _users.AddRange(users.Split(';'));
            }

            var auth = actionContext.HttpContext.Request.Headers.Authorization.ToString().Split(' ');

            if (auth.Length != 2)
            {
                return false;
            }

            if (string.Equals(auth[0], "basic", StringComparison.InvariantCultureIgnoreCase))
            {
                var credentials = Encoding.UTF8.GetString(Convert.FromBase64String(auth[1]));
                return _users.Any(x => x == credentials);
            }

            return false;
        }
    }
}
