using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public class UpdateSchoolInformation
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public Guid SchoolId { get; set; }

            public string? ShortCode { get; set; }

            public string SchoolName { get; set; }

            public string SchoolEmail { get; set; }

            public string? PrincipalName { get; set; }

            public DateTime? CurrentTermStartDate { get; set; }

            public DateTime? CurrentTermEndDate { get; set; }

            public DateTime? NextTermBegins { get; set; }

            public int? YearofEstablishment { get; set; }

            public SchoolTerms? CurrentTerm { get; set; }

            public SchoolSessions? CurrentSessions { get; set; }

            public SchoolCategory? SchoolCategory { get; set; }

            public SchoolType? SchoolType { get; set; }

            public Guid? ContactPersonPhoneId { get; set; }

            public string? SchoolMotto { get; set; }

            public string? ContactPersonEmail { get; set; }

            public Guid? LogoAssetId { get; set; }

            public AddressModel? SchoolAddress { get; set; }
        }

        public class AddressModel
        {
            public Guid? AddressId { get; set; }
            public string AddressLine1 { get; set; }
            public string? AddressLine2 { get; set; }
            public string? City { get; set; }
            public string State { get; set; }
            public string? ZipCode { get; set; }
            public string Country { get; set; }
        }

        public class Result : BasicActionResult
        {
            public string Message { get; set; }
            public Guid SchoolId { get; set; }

            public Result(string errorMessage) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(HttpStatusCode status, string message, Guid schoolId) : base(status)
            {
                Message = message;
                SchoolId = schoolId;
            }

            public Result(HttpStatusCode status, string message) : base(status)
            {
                Message = message;
            }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                try
                {
                    var school = await _context.Schools
                        .Include(s => s.SchoolPrimaryAdress)
                        .FirstOrDefaultAsync(s => s.Id == request.SchoolId
                            && s.AccountId == request.AccountId
                            && !s.IsDeprecated, cancellationToken);

                    if (school == null)
                    {
                        Logger.Error($"School not found with ID: {request.SchoolId} for AccountId: {request.AccountId}");
                        return new Result("School not found");
                    }

                    var changes = new List<string>();

                    if (!string.IsNullOrWhiteSpace(request.SchoolName) && school.SchoolName != request.SchoolName)
                    {
                        changes.Add($"School Name: '{school.SchoolName}' → '{request.SchoolName}'");
                        school.SchoolName = request.SchoolName;
                    }

                    if (!string.IsNullOrWhiteSpace(request.SchoolEmail) && school.SchoolEmail != request.SchoolEmail)
                    {
                        changes.Add($"School Email: '{school.SchoolEmail}' → '{request.SchoolEmail}'");
                        school.SchoolEmail = request.SchoolEmail;
                    }

                    if (!string.IsNullOrWhiteSpace(request.ShortCode) && school.ShortCode != request.ShortCode)
                    {
                        changes.Add($"School Short Code: '{school.ShortCode}' → '{request.ShortCode}'");
                        school.ShortCode = request.ShortCode;
                    }

                    if (!string.IsNullOrWhiteSpace(request.PrincipalName) && school.PrincipalName != request.PrincipalName)
                    {
                        changes.Add($"Principal Name: '{school.PrincipalName}' → '{request.PrincipalName}'");
                        school.PrincipalName = request.PrincipalName;
                    }

                    if (request.YearofEstablishment.HasValue && school.YearofEstablishment != request.YearofEstablishment)
                    {
                        changes.Add($"Year of Establishment: '{school.YearofEstablishment}' → '{request.YearofEstablishment}'");
                        school.YearofEstablishment = request.YearofEstablishment;
                    }

                    if (request.CurrentTermStartDate.HasValue && school.CurrentTermStartDate != request.CurrentTermStartDate)
                    {
                        changes.Add($"Current Term Start Date: '{school.CurrentTermStartDate}' → '{request.CurrentTermStartDate}'");
                        school.CurrentTermStartDate = request.CurrentTermStartDate;
                    }

                    if (request.CurrentTermEndDate.HasValue && school.CurrentTermEndDate != request.CurrentTermEndDate)
                    {
                        changes.Add($"Current Term End Date: '{school.CurrentTermEndDate}' → '{request.CurrentTermEndDate}'");
                        school.CurrentTermEndDate = request.CurrentTermEndDate;
                    }

                    if (request.NextTermBegins.HasValue && school.NextTermBegins != request.NextTermBegins)
                    {
                        changes.Add($"Next Term Begins: '{school.NextTermBegins}' → '{request.NextTermBegins}'");
                        school.NextTermBegins = request.NextTermBegins;
                    }

                    if (request.CurrentTerm.HasValue && school.CurrentTerm != request.CurrentTerm)
                    {
                        changes.Add($"Current Term: '{school.CurrentTerm}' → '{request.CurrentTerm}'");
                        school.CurrentTerm = request.CurrentTerm;
                    }

                    if (request.CurrentSessions.HasValue && school.CurrentSessions != request.CurrentSessions)
                    {
                        changes.Add($"Current Session: '{school.CurrentSessions}' → '{request.CurrentSessions}'");
                        school.CurrentSessions = request.CurrentSessions;
                    }

                    if (request.SchoolCategory.HasValue && school.SchoolCategory != request.SchoolCategory)
                    {
                        changes.Add($"School Category: '{school.SchoolCategory}' → '{request.SchoolCategory}'");
                        school.SchoolCategory = request.SchoolCategory.Value;
                    }

                    if (request.SchoolType.HasValue && school.SchoolType != request.SchoolType)
                    {
                        changes.Add($"School Type: '{school.SchoolType}' → '{request.SchoolType}'");
                        school.SchoolType = request.SchoolType.Value;
                    }

                    if (!string.IsNullOrWhiteSpace(request.SchoolMotto) && school.SchoolMotto != request.SchoolMotto)
                    {
                        changes.Add($"School Motto: '{school.SchoolMotto}' → '{request.SchoolMotto}'");
                        school.SchoolMotto = request.SchoolMotto;
                    }

                    if (request.SchoolAddress != null)
                    {
                        if (school.SchoolPrimaryAdress_Id.HasValue && request.SchoolAddress.AddressId.HasValue
                            && school.SchoolPrimaryAdress_Id == request.SchoolAddress.AddressId)
                        {
                            var existingAddress = await _context.Addresses
                                .FirstOrDefaultAsync(a => a.Id == school.SchoolPrimaryAdress_Id, cancellationToken);

                            if (existingAddress != null)
                            {
                                var addressChanges = new List<string>();

                                if (!string.IsNullOrWhiteSpace(request.SchoolAddress.AddressLine1)
                                    && existingAddress.AddressLine1 != request.SchoolAddress.AddressLine1)
                                {
                                    addressChanges.Add($"Address Line 1: '{existingAddress.AddressLine1}' → '{request.SchoolAddress.AddressLine1}'");
                                    existingAddress.AddressLine1 = request.SchoolAddress.AddressLine1;
                                }

                                if (!string.IsNullOrWhiteSpace(request.SchoolAddress.AddressLine2)
                                    && existingAddress.AddressLine2 != request.SchoolAddress.AddressLine2)
                                {
                                    addressChanges.Add($"Address Line 2: '{existingAddress.AddressLine2}' → '{request.SchoolAddress.AddressLine2}'");
                                    existingAddress.AddressLine2 = request.SchoolAddress.AddressLine2;
                                }

                                if (!string.IsNullOrWhiteSpace(request.SchoolAddress.City)
                                    && existingAddress.City != request.SchoolAddress.City)
                                {
                                    addressChanges.Add($"City: '{existingAddress.City}' → '{request.SchoolAddress.City}'");
                                    existingAddress.City = request.SchoolAddress.City;
                                }

                                if (!string.IsNullOrWhiteSpace(request.SchoolAddress.State)
                                    && existingAddress.State != request.SchoolAddress.State)
                                {
                                    addressChanges.Add($"State: '{existingAddress.State}' → '{request.SchoolAddress.State}'");
                                    existingAddress.State = request.SchoolAddress.State;
                                }

                                if (!string.IsNullOrWhiteSpace(request.SchoolAddress.Country)
                                    && existingAddress.Country != request.SchoolAddress.Country)
                                {
                                    addressChanges.Add($"Country: '{existingAddress.Country}' → '{request.SchoolAddress.Country}'");
                                    existingAddress.Country = request.SchoolAddress.Country;
                                }

                                if (addressChanges.Any())
                                {
                                    changes.Add($"Address Updated: {string.Join(", ", addressChanges)}");
                                }
                            }
                        }
                        else if (request.SchoolAddress.AddressId.HasValue)
                        {
                            var newAddress = await _context.Addresses
                                .FirstOrDefaultAsync(a => a.Id == request.SchoolAddress.AddressId.Value
                                    && a.AccountId == request.AccountId, cancellationToken);

                            if (newAddress != null)
                            {
                                changes.Add($"School Address: Changed to existing address ID {newAddress.Id}");
                                school.SchoolPrimaryAdress = newAddress;
                                school.SchoolPrimaryAdress_Id = newAddress.Id;
                            }
                            else
                            {
                                return new Result("Specified address not found");
                            }
                        }
                        else
                        {
                            var newAddress = new Address
                            {
                                Id = SequentialGuid.Create(),
                                AccountId = request.AccountId,
                                AddressLine1 = request.SchoolAddress.AddressLine1,
                                AddressLine2 = request.SchoolAddress.AddressLine2,
                                City = request.SchoolAddress.City,
                                State = request.SchoolAddress.State,
                                Country = request.SchoolAddress.Country,
                            };

                            await _context.Addresses.AddAsync(newAddress, cancellationToken);
                            changes.Add($"School Address: New address created - {request.SchoolAddress.AddressLine1}, {request.SchoolAddress.State}");
                            school.SchoolPrimaryAdress = newAddress;
                            school.SchoolPrimaryAdress_Id = newAddress.Id;
                        }
                    }

                    if (request.LogoAssetId.HasValue && school.LogoAssetId != request.LogoAssetId)
                    {
                        var logoAsset = await _context.StoredFilesMetadatas
                            .FirstOrDefaultAsync(l => l.Id == request.LogoAssetId.Value
                                && l.AccountId == request.AccountId, cancellationToken);

                        if (logoAsset == null)
                        {
                            return new Result("Logo asset not found");
                        }

                        changes.Add($"Logo: Updated to asset ID {request.LogoAssetId}");
                        school.LogoAssetId = request.LogoAssetId;
                    }

                    school.ModifiedOn = DateTime.UtcNow;

                    if (changes.Any())
                    {
                        var activityLog = new ActivityLog
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            UserId = request.UserId,
                            DomainId = school.Id,
                            DomainType = ActivityDomainType.School,
                            EntityId = school.Id,
                            EntityType = ActivityEntityType.School,
                            ActionId = (int)ActivityLogSchoolAction.UpdateSchool,
                            EntityName = school.SchoolName,
                            ExtraDetails = $"School information updated. Changes: {string.Join("; ", changes)}"
                        };

                        await _context.ActivityLogs.AddAsync(activityLog, cancellationToken);

                        Logger.Info($"School information updated for SchoolId: {school.Id} by UserId: {request.UserId}. Changes: {string.Join(", ", changes)}");
                    }
                    else
                    {
                        Logger.Info($"No changes detected for SchoolId: {school.Id}");
                        return new Result(HttpStatusCode.OK, "No changes were made to the school information", school.Id);
                    }

                    await _context.SaveChangesAsync(cancellationToken);

                    return new Result(HttpStatusCode.OK, "School information updated successfully", school.Id);
                }
                catch (DbUpdateException ex)
                {
                    Logger.Error(ex, "Database error while updating school information");
                    return new Result($"Database error: {ex.InnerException?.Message ?? ex.Message}");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Unexpected error while updating school information");
                    return new Result($"An unexpected error occurred: {ex.Message}");
                }
            }
        }
    }
}
