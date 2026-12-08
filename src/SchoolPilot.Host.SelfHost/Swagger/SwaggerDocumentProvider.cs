using Microsoft.AspNetCore.Mvc.ApiExplorer;
using SchoolPilot.Common.Extensions;
using System.Text.RegularExpressions;

namespace SchoolPilot.Host.SelfHost.Swagger
{

    public interface ISwaggerDocumentProvider
    {
        public Dictionary<string, List<string>> DocPageToControllersMapping { get; }

        public List<string> MappedPrefixes { get; }
    }
    public class SwaggerDocumentProvider : ISwaggerDocumentProvider
    {
        private readonly IApiDescriptionGroupCollectionProvider _apiProvider;

        public Dictionary<string, List<string>> DocPageToControllersMapping { get; }

        public List<string> MappedPrefixes { get; }

        ///<summary>
        ///
        /// </summary>
        /// <param name="apiProvider"></param>

        public SwaggerDocumentProvider(IApiDescriptionGroupCollectionProvider apiProvider)
        {
            _apiProvider = apiProvider;

            DocPageToControllersMapping = new(StringComparer.OrdinalIgnoreCase)
            {
                {
                    "DevEndPoints", new List<string>
                    {
                        "api/V1/support-user",
                    }
                },
                {
                    "Caphs", new List<string>
                    {

                    }
                }
            };

            MappedPrefixes = DocPageToControllersMapping.SelectMany(s => s.Value).ToList();

            Configure();
        }

        private void Configure()
        {
            #region Setup Alphabetical Doc Groups
            try
            {
                var controllerCounts = new Dictionary<string, int>();
                var controllerPrefixes = new Dictionary<string, HashSet<string>>();

                //Matches "api/v#/_" or "_/v#"
                const string controllerPrefixRegex = @"(?<prefixCleaned>^(api\/v.\/)(?<name>[^\/]*)|^((?!api)(?<name2>[^\/]*)\/v.))";

                //The first route is of type RouteCollectionRoute, and seems to be what you would expect the outer Routes to contain
                //Since that type has no documentation and is not recognized, casting it to an IEnumerable and then each item to HttpRoute works in place of a supported type
                var endpoints = _apiProvider.ApiDescriptionGroups.Items.First().Items;
                foreach (var route in endpoints)
                {
                    if (route.RelativePath == null)
                    {
                        continue;
                    }

                    var prefixMatch = Regex.Match(route.RelativePath, controllerPrefixRegex);
                    if (prefixMatch != Match.Empty)
                    {
                        var prefix = prefixMatch.Groups["prefixCleaned"].Value;

                        if (MappedPrefixes.Contains(prefix))
                        {
                            continue;
                        }

                        var nameMatch = prefixMatch.Groups["name"];
                        var name = nameMatch.Success ? nameMatch.Value : prefixMatch.Groups["name2"].Value;

                        controllerPrefixes.AddToList(name, prefix);

                        controllerCounts.TryGetValue(name, out var currentCount);
                        controllerCounts[name] = ++currentCount;
                    }
                }

                var controllerGroups = new List<(int RouteCount, List<string> ControllerNames)>();
                const int maxGroupRouteSize = 300;
                var groupRouteSize = 0;
                var groupControllerNames = new List<string>();
                foreach (var controllerCount in controllerCounts.OrderBy(o => o.Key))
                {
                    //If the controller would put the group over max, split into a new group
                    //If this group has not been added to yet, that means this controller itself is too big so put it into the group by itself
                    if (groupRouteSize != 0 && groupRouteSize + controllerCount.Value > maxGroupRouteSize)
                    {
                        controllerGroups.Add((groupRouteSize, groupControllerNames));
                        groupRouteSize = 0;
                        groupControllerNames = new List<string>();
                    }

                    groupRouteSize += controllerCount.Value;
                    groupControllerNames.Add(controllerCount.Key);
                }

                controllerGroups.Add((groupRouteSize, groupControllerNames));

                foreach (var (routeCount, controllerNames) in controllerGroups)
                {
                    var groupPrefixes = new List<string>(controllerNames.Count);
                    string groupName = null;
                    var controllersInfo = controllerNames
                        .OrderBy(o => o)
                        .Select((s, i) => new
                        {
                            Name = s,
                            Index = i
                        })
                        .ToList();

                    foreach (var controllerInfo in controllersInfo)
                    {
                        var pascalName = controllerInfo.Name.ToPascalCase();
                        if (controllerInfo.Index == 0)
                        {
                            groupName = pascalName;
                        }
                        else if (controllerInfo.Index == controllersInfo.Count - 1)
                        {
                            groupName += $" - {pascalName}";
                        }

                        groupPrefixes.AddRange(controllerPrefixes[controllerInfo.Name]);
                    }

                    DocPageToControllersMapping[groupName] = groupPrefixes;
                    MappedPrefixes.AddRange(groupPrefixes);
                }
            }
            catch (Exception e)
            {
                //This is only done in case something breaks, so the whole host does not fail. Below logic falls back to a default
            }

            #endregion
        }
    }
}
