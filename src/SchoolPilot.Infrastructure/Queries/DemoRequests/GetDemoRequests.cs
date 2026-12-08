using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Demo;
using SchoolPilot.Data.Helpers;

namespace SchoolPilot.Infrastructure.Queries.DemoRequests
{
    public static class GetDemoRequests
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            public int Page { get; set; }
            public int PageLength { get; set; }
            public DemoRequestStatus? Status { get; set; }
        }

        public class Result : PagedResult<DemoRequestDto> { }

        public class DemoRequestDto
        {
            public Guid Id { get; set; }
            public DateTime? CreatedOn { get; set; }
            public string SchoolName { get; set; } = default!;
            public string ContactName { get; set; } = default!;
            public string Email { get; set; } = default!;
            public string? Phone { get; set; }

            public SchoolCategory SchoolCategory { get; set; }
            public string SchoolCategoryName { get; set; } = default!;

            public string SchoolSize { get; set; } = default!;
            public string? PreferredTime { get; set; }
            public string? Message { get; set; }
            public DemoRequestStatus Status { get; set; }
            public string StatusLabel { get; set; } = default!;
            public DateTime? ContactedOn { get; set; }
            public string? AdminNotes { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _db;

            public Handler(ReadSchoolPilotContext db)
            {
                _db = db;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var query = _db.DemoRequests.AsNoTracking();

                if (request.Status.HasValue)
                {
                    query = query.Where(d => d.Status == request.Status.Value);
                }

                var projected = query
                    .OrderByDescending(d => d.CreatedOn)
                    .Select(d => new DemoRequestDto
                    {
                        Id = d.Id,
                        CreatedOn = d.CreatedOn,
                        SchoolName = d.SchoolName,
                        ContactName = d.ContactName,
                        Email = d.Email,
                        Phone = d.Phone,
                        SchoolCategory = d.SchoolCategory,
                        SchoolSize = d.SchoolSize,
                        PreferredTime = d.PreferredTime,
                        Message = d.Message,
                        Status = d.Status,
                        ContactedOn = d.ContactedOn,
                        AdminNotes = d.AdminNotes,
                    });

                var paged = await projected.ToPageResultsAsync(request);

                foreach (var row in paged.Items)
                {
                    row.StatusLabel = row.Status.ToString();
                    row.SchoolCategoryName = row.SchoolCategory.GetEnumDescription();
                }

                return new Result
                {
                    Items = paged.Items,
                    ItemCount = paged.ItemCount,
                    PageLength = paged.PageLength,
                    CurrentPage = paged.CurrentPage,
                    PageCount = paged.PageCount,
                };
            }
        }
    }
}