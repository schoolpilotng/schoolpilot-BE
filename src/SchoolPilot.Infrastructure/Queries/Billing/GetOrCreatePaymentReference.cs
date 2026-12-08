

using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Billing;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Billing
{
    public static class GetOrCreatePaymentReference
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public string ReferenceCode { get; set; } = string.Empty;
            public DateTime IssuedOn { get; set; }

            public Result() : base(HttpStatusCode.OK) { }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadWriteSchoolPilotContext _writeContext;
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(
                ReadWriteSchoolPilotContext writeContext,
                ReadSchoolPilotContext readContext)
            {
                _writeContext = writeContext;
                _readContext = readContext;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(s =>
                        s.AccountId == request.AccountId && !s.IsDeprecated,
                        ct);

                if (school == null)
                    return new Result { ReferenceCode = "", Message = "No active school found" };

                var existing = await _readContext.PaymentReferences
                    .Where(r =>
                        r.AccountId == request.AccountId &&
                        !r.IsDeprecated &&
                        (r.ExpiresOn == null || r.ExpiresOn > DateTime.UtcNow))
                    .OrderByDescending(r => r.IssuedOn)
                    .FirstOrDefaultAsync(ct);

                if (existing != null)
                {
                    return new Result
                    {
                        ReferenceCode = existing.Code,
                        IssuedOn = existing.IssuedOn,
                    };
                }

                var code = GenerateReferenceCode(school);

                var reference = new PaymentReference
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    SchoolId = school.Id,
                    Code = code,
                    IssuedOn = DateTime.UtcNow,
                };

                await _writeContext.PaymentReferences.AddAsync(reference, ct);
                await _writeContext.SaveChangesAsync(ct);

                Logger.Info($"Issued payment reference {code} for AccountId {request.AccountId}");

                return new Result
                {
                    ReferenceCode = code,
                    IssuedOn = reference.IssuedOn,
                };
            }

            private static string GenerateReferenceCode(BaseSchool school)
            {
                var seed = string.IsNullOrWhiteSpace(school.ShortCode)
                    ? new string((school.SchoolName ?? "SCHOOL")
                        .Where(char.IsLetterOrDigit)
                        .Take(5)
                        .ToArray())
                    : school.ShortCode;

                var prefix = seed.ToUpperInvariant().PadRight(5, 'X');

                const string alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
                var rng = new Random();
                var suffix = new string(
                    Enumerable.Range(0, 4)
                        .Select(_ => alphabet[rng.Next(alphabet.Length)])
                        .ToArray());

                return $"SCH-{prefix}-{suffix}";
            }
        }
    }
}
