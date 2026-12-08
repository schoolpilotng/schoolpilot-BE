using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace SchoolPilot.Host.SelfHost.Swagger
{
    internal static class OperationFilterContextExtensions
    {
        public static IEnumerable<T> GetControllerAndActionAttributes<T>(this OperationFilterContext context) where T : Attribute
        {
            var controllerAttributes = context.MethodInfo.DeclaringType?.GetTypeInfo().GetCustomAttributes<T>() ?? Array.Empty<T>();
            var actionAttributes = context.MethodInfo.GetCustomAttributes<T>() ?? Array.Empty<T>();

            var result = new List<T>(controllerAttributes);
            result.AddRange(actionAttributes);
            return result;
        }
    }
}
