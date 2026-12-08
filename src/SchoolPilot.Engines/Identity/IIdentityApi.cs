

using SchoolPilot.Engines.Identity.Models;
using System.Runtime.InteropServices;
using Refit;

namespace SchoolPilot.Engines.Identity
{
    public interface IIdentityApi
    {
        //[Post("/api/v1/invites/service-users/create")]
        //Task<ServiceUserInviteResponse> CreateServiceUserInviteAsync([Body] ServiceUserInviteRequest request, [Header("Authorization")] string authorization);

        [Post("/api/v1/invites/end-users/create")]
        Task<EndUserInviteResponse> CreateEndUserInviteAsync([Body] EndUserInviteRequest request, [Header("Authorization")] string authorization);

        [Post("/api/v1/invites/service-users/accept")]
        Task<AcceptUserInviteResponse> AccceptServiceUserInviteAsync([Body] AcceptUserInviteRequest request, [Header("Authorization")] string authorization);
    }
}
}
