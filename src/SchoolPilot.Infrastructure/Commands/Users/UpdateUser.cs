using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Helpers;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class UpdateUser
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid TargetUserId { get; set; }

            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid CallerAffiliationId { get; set; }

            [Required]
            public UpdateUserModel User { get; set; }
        }

        [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
        public class UpdateUserModel
        {
            [MaxLength(100)]
            public string? FirstName { get; set; }

            [MaxLength(100)]
            public string? LastName { get; set; }

            [EmailAddress]
            [MaxLength(64)]
            public string? Email { get; set; }

            public Gender? Gender { get; set; }

            public DateTime? DateOfBirth { get; set; }

            public PhoneNumberModel? PhoneNumber { get; set; }

            public AddressModel? Address { get; set; }
        }

        [UsedImplicitly]
        public class AddressModel
        {
            [MaxLength(100)]
            public string? AddressLine1 { get; set; }

            [MaxLength(100)]
            public string? AddressLine2 { get; set; }

            [MaxLength(100)]
            public string? City { get; set; }

            [MaxLength(100)]
            public string? Lga { get; set; }

            public string? State { get; set; }

            [MaxLength(10)]
            public string? ZipCode { get; set; }

            [MaxLength(3)]
            public string? Country { get; set; }
        }

        [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
        public class PhoneNumberModel
        {
            [MaxLength(14)]
            public string? Number { get; set; }

            [MaxLength(5)]
            public string? Extension { get; set; }

            public PhoneType? PhoneType { get; set; }

            [MaxLength(3)]
            public string? Country { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid UserId { get; set; }
            public Guid AffiliationId { get; set; }

            public Result(string errorMessage, string propertyName) : base(errorMessage) { }
            public Result(string errorMessage) { }
            public Result(HttpStatusCode status) : base(status) { }
            public Result(Guid userId, Guid affiliationId)
            {
                UserId = userId;
                AffiliationId = affiliationId;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _readWriteContext;

            public const string UserNotFound = "User could not be found.";
            public const string EmailAlreadyExist = "Email already exists for another user.";
            public const string NoFieldsProvided = "No fields were provided for update.";

            public Handler(ReadWriteSchoolPilotContext readWriteContext)
            {
                _readWriteContext = readWriteContext;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var incoming = request.User;

                if (incoming == null)
                {
                    return new Result(NoFieldsProvided);
                }

                var affiliation = await _readWriteContext.UserAffiliations
                    .Include(a => a.User)
                    .Include(a => a.MobilePhone)
                    .Include(a => a.Address)
                    .FirstOrDefaultAsync(a =>
                        a.Id == request.TargetUserId &&
                        a.AccountId == request.AccountId &&
                        !a.IsDeprecated,
                        cancellationToken);

                if (affiliation == null)
                {
                    return new Result(UserNotFound);
                }

                var user = affiliation.User;
                if (user == null)
                {
                    Logger.Warn(
                        "UpdateUser: affiliation {AffiliationId} has no linked User record.",
                        affiliation.Id);
                    return new Result(UserNotFound);
                }

                var anyChange = false;

                var emailChanged = false;
                if (!string.IsNullOrWhiteSpace(incoming.Email))
                {
                    var incomingEmail = incoming.Email.Trim();
                    if (!string.Equals(incomingEmail, user.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        var emailTaken = await _readWriteContext.Users
                            .AnyAsync(u =>
                                u.Id != user.Id &&
                                u.Email == incomingEmail &&
                                !u.IsDeprecated,
                                cancellationToken);

                        if (emailTaken)
                        {
                            return new Result(EmailAlreadyExist, nameof(incoming.Email));
                        }

                        emailChanged = true;
                    }
                }

                if (!string.IsNullOrWhiteSpace(incoming.FirstName) &&
                    user.FirstName != incoming.FirstName)
                {
                    user.FirstName = incoming.FirstName;
                    anyChange = true;
                }

                if (!string.IsNullOrWhiteSpace(incoming.LastName) &&
                    user.LastName != incoming.LastName)
                {
                    user.LastName = incoming.LastName;
                    anyChange = true;
                }

                if (emailChanged)
                {
                    user.Email = incoming.Email!.Trim();
                    anyChange = true;
                }

                if (!string.IsNullOrWhiteSpace(incoming.FirstName) &&
                    affiliation.FirstName != incoming.FirstName)
                {
                    affiliation.FirstName = incoming.FirstName;
                    anyChange = true;
                }

                if (!string.IsNullOrWhiteSpace(incoming.LastName) &&
                    affiliation.LastName != incoming.LastName)
                {
                    affiliation.LastName = incoming.LastName;
                    anyChange = true;
                }

                if (emailChanged && affiliation.Email != user.Email)
                {
                    affiliation.Email = user.Email;
                    anyChange = true;
                }

                if (incoming.Gender.HasValue && affiliation.Gender != incoming.Gender)
                {
                    affiliation.Gender = incoming.Gender;
                    anyChange = true;
                }

                if (incoming.Address != null)
                {
                    if (affiliation.Address == null)
                    {
                        var hasAnyAddressField =
                            !string.IsNullOrWhiteSpace(incoming.Address.AddressLine1) ||
                            !string.IsNullOrWhiteSpace(incoming.Address.AddressLine2) ||
                            !string.IsNullOrWhiteSpace(incoming.Address.City) ||
                            !string.IsNullOrWhiteSpace(incoming.Address.Lga) ||
                            !string.IsNullOrWhiteSpace(incoming.Address.State) ||
                            !string.IsNullOrWhiteSpace(incoming.Address.ZipCode) ||
                            !string.IsNullOrWhiteSpace(incoming.Address.Country);

                        if (hasAnyAddressField)
                        {
                            var newAddress = new Address
                            {
                                Id = SequentialGuid.Create(),
                                AccountId = request.AccountId,
                                AddressLine1 = incoming.Address.AddressLine1 ?? string.Empty,
                                AddressLine2 = incoming.Address.AddressLine2,
                                City = incoming.Address.City,
                                Lga = incoming.Address.Lga,
                                State = incoming.Address.State ?? string.Empty,
                                Country = incoming.Address.Country ?? Countries.Nigeria,
                            };
                            _readWriteContext.Addresses.Add(newAddress);
                            affiliation.Address = newAddress;
                            affiliation.Address_Id = newAddress.Id;
                            anyChange = true;
                        }
                    }
                    else
                    {
                        var addr = affiliation.Address;

                        if (incoming.Address.AddressLine1 != null && addr.AddressLine1 != incoming.Address.AddressLine1)
                        { addr.AddressLine1 = incoming.Address.AddressLine1; anyChange = true; }

                        if (incoming.Address.AddressLine2 != null && addr.AddressLine2 != incoming.Address.AddressLine2)
                        { addr.AddressLine2 = incoming.Address.AddressLine2; anyChange = true; }

                        if (incoming.Address.City != null && addr.City != incoming.Address.City)
                        { addr.City = incoming.Address.City; anyChange = true; }

                        if (incoming.Address.Lga != null && addr.Lga != incoming.Address.Lga)
                        { addr.Lga = incoming.Address.Lga; anyChange = true; }

                        if (incoming.Address.State != null && addr.State != incoming.Address.State)
                        { addr.State = incoming.Address.State; anyChange = true; }

                        if (incoming.Address.Country != null && addr.Country != incoming.Address.Country)
                        { addr.Country = incoming.Address.Country; anyChange = true; }

                    }
                }

                if (incoming.PhoneNumber != null)
                {
                    var phoneModel = incoming.PhoneNumber;

                    if (affiliation.MobilePhone == null)
                    {
                        if (!string.IsNullOrWhiteSpace(phoneModel.Number))
                        {
                            var newPhone = new PhoneNumber
                            {
                                Id = SequentialGuid.Create(),
                                AccountId = request.AccountId,
                                Number = phoneModel.Number,
                                Extension = phoneModel.Extension ?? string.Empty,
                                Type = phoneModel.PhoneType ?? PhoneType.Mobile,
                                Country = phoneModel.Country ?? Countries.Nigeria,
                            };
                            _readWriteContext.PhoneNumbers.Add(newPhone);
                            affiliation.MobilePhone = newPhone;
                            affiliation.MobilePhone_Id = newPhone.Id;
                            anyChange = true;
                        }
                    }
                    else
                    {
                        var phone = affiliation.MobilePhone;

                        if (phoneModel.Number != null && phone.Number != phoneModel.Number)
                        { phone.Number = phoneModel.Number; anyChange = true; }

                        if (phoneModel.Extension != null && phone.Extension != phoneModel.Extension)
                        { phone.Extension = phoneModel.Extension; anyChange = true; }

                        if (phoneModel.PhoneType.HasValue && phone.Type != phoneModel.PhoneType.Value)
                        { phone.Type = phoneModel.PhoneType.Value; anyChange = true; }

                        if (phoneModel.Country != null && phone.Country != phoneModel.Country)
                        { phone.Country = phoneModel.Country; anyChange = true; }
                    }
                }

                if (!anyChange)
                {
                    return new Result(user.Id, affiliation.Id);
                }

                var activityLog = new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = user.Id,
                    DomainId = affiliation.SchoolId ?? Guid.Empty,
                    DomainType = ActivityDomainType.User,
                    EntityType = ActivityEntityType.User,
                    EntityId = affiliation.Id,
                    ActionId = (int)ActivityLogUserAction.UpdateUser,
                    EntityName = $"{affiliation.FirstName} {affiliation.LastName}",
                };
                _readWriteContext.ActivityLogs.Add(activityLog);

                try
                {
                    await _readWriteContext.SaveChangesAsync(cancellationToken);
                    return new Result(user.Id, affiliation.Id);
                }
                catch (DbUpdateException ex)
                {
                    Logger.Error(ex, "Error updating user {UserId}", user.Id);
                    return new Result($"Error updating user: {ex.InnerException?.Message}");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Unexpected error updating user {UserId}", user.Id);
                    return new Result("An unexpected error occurred while updating the user");
                }
            }
        }
    }
}