
using Newtonsoft.Json;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace SchoolPilot.Data.Interfaces
{
    public interface IFilterableByLocation
    {
        [JsonIgnore]
        Guid AccountId { get; set; }

        [JsonIgnore]
        Guid UserId { get; set; }

        List<Guid> LocationIds { get; set; }

        List<Guid> DefaultLocationIds { get; set; }
    }

    public class FilterableByLocation : IFilterableByLocation
    {
        public Guid AccountId { get; set; }

        public Guid UserId { get; set; }

        public List<Guid> LocationIds { get; set; }

        public List<Guid> DefaultLocationIds { get; set; }

        public async Task<List<Guid>> GetUserLocationIdsAsync(SchoolPilotContext SchoolPilotContext)
        {
            if (!LocationIds.IsNullOrEmpty())
            {
                return await (from userLocation in SchoolPilotContext.UserLocations
                              where userLocation.AccountId == AccountId
                                    && userLocation.UserId == UserId

                              join location in SchoolPilotContext.SchoolLocations on userLocation.AgencyLocationId equals location.Id
                              //join provider in SchoolPilotContext.Providers on location.ProviderId equals provider.Id
                              where !location.IsDeprecated
                                    && DefaultLocationIds.Contains(location.Id)
                                    && LocationIds.Contains(location.Id)
                                    //&& !provider.IsDeprecated
                              select userLocation.AgencyLocationId
                    ).ToListAsync();
            }

            return DefaultLocationIds;
        }
    }
}
