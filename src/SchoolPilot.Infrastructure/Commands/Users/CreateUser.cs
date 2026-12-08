using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using NLog;
using NodaTime;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Common.Helpers;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Helpers;
using SchoolPilot.Mailing.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class CreateUser
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid AffiliationId { get; set; }

            [JsonIgnore]
            public Guid? UserId { get; set; }

            [Required]
            public StaffModel Staff { get; set; }
        }

        [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
        public class StaffModel
        {
            [Required]
            [MaxLength(100)]
            public string FirstName { get; set; }

            [Required]
            [MaxLength(100)]
            public string LastName { get; set; }

            [Required]
            [EmailAddress]
            [MaxLength(64)]
            public string Email { get; set; }

            [Required]
            public Gender Gender { get; set; }

            [Required]
            public UserRole Role { get; set; }

            [Required]
            public AddressModel Address { get; set; }

            [Required]
            public PhoneNumberModel Phone { get; set; }

            public Guid? ProfilePictureId { get; set; }

            public List<LocationModel> UserLocations { get; set; }
        }

        public class LocationModel
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
            public bool IsPrimaryLocation { get; set; }
        }

        [UsedImplicitly]
        public class AddressModel
        {
            [MaxLength(100)]
            [Required]
            public string AddressLine1 { get; set; }

            [Required]
            public string State { get; set; }

            [MaxLength(100)]
            public string? Lga { get; set; }

            [MaxLength(3)]
            [Required]
            public string Country { get; set; }
        }

        [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
        public class PhoneNumberModel
        {
            [MaxLength(14)]
            [Required]
            public string Number { get; set; }

            [MaxLength(5)]
            public string Extension { get; set; }

            [Required]
            public PhoneType PhoneType { get; set; }

            [MaxLength(3)]
            public string Country { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid UserId { get; set; }

            public Result(string errorMessage, string propertyName)
                : base(errorMessage) { }

            public Result(string errorMessage)
                : base(errorMessage) { }

            public Result(HttpStatusCode status)
                : base(status) { }

            public Result(Guid userId)
                : base(HttpStatusCode.OK)
            {
                UserId = userId;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly IMapper _mapper;
            private readonly ReadWriteSchoolPilotContext _readWriteContext;
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IMethodExecutionHelper _executionHelper;
            private readonly IConfiguration _configuration;
            private readonly IEmailService _emailService;
            private readonly IPasswordHasher _passwordHasher;
            private readonly IPermissionMapper _permissionMapper;
            private readonly DateTimeZone _timeZone = DateTimeZoneProviders.Tzdb["Africa/Lagos"];

            public const string InvalidLocation = "Invalid user location(s).";
            public const string SchoolNotFound = "School could not be found.";
            public const string EmailAlreadyExist = "Email already exists for this account.";
            public const string BadEmailAddress = "Invalid email address.";
            public const string UserAffiliationAlreadyExists = "This email address has been added for another user. Update the email address and try again.";
            public const string InvalidPhoto = "Invalid or inaccessible profile picture.";

            public Handler(
                IMapper mapper,
                ReadWriteSchoolPilotContext readWriteContext,
                ReadSchoolPilotContext readContext,
                IMethodExecutionHelper executionHelper,
                IConfiguration configuration,
                IEmailService emailService,
                IPasswordHasher passwordHasher,
                IPermissionMapper permissionMapper)
            {
                _mapper = mapper;
                _readWriteContext = readWriteContext;
                _readContext = readContext;
                _executionHelper = executionHelper;
                _configuration = configuration;
                _emailService = emailService;
                _passwordHasher = passwordHasher;
                _permissionMapper = permissionMapper;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var schoolExists = await _readContext.Schools
                    .FirstOrDefaultAsync(s => s.AccountId == request.AccountId, cancellationToken);

                if (schoolExists == null)
                {
                    return new Result(SchoolNotFound);
                }

                if (request.Staff.ProfilePictureId.HasValue)
                {
                    var photoAsset = await _readWriteContext.StoredFilesMetadatas
                        .FirstOrDefaultAsync(x =>
                            x.Id == request.Staff.ProfilePictureId.Value &&
                            x.AccountId == request.AccountId &&
                            !x.IsDeprecated,
                            cancellationToken);

                    if (photoAsset == null)
                    {
                        Logger.Warn(
                            $"CreateUser: invalid profile picture asset " +
                            $"{request.Staff.ProfilePictureId} for Account {request.AccountId}");
                        return new Result(InvalidPhoto, nameof(request.Staff.ProfilePictureId));
                    }
                }

                var existingUser = await _readContext.Users
                    .Include(u => u.Affiliations)
                    .ThenInclude(a => a.Roles)
                    .FirstOrDefaultAsync(u => u.Email == request.Staff.Email, cancellationToken);

                User schoolPilotUser;
                UserAffiliation userAffiliation;

                if (existingUser != null)
                {
                    schoolPilotUser = existingUser;

                    var existingAffiliation = existingUser.Affiliations
                        .FirstOrDefault(a =>
                            a.SchoolId == schoolExists.Id &&
                            a.AccountId == request.AccountId &&
                            a.UserId == request.UserId);

                    if (existingAffiliation != null)
                    {
                        var hasSameRole = existingAffiliation.Roles
                            .Any(r => r.Role == request.Staff.Role);

                        if (hasSameRole)
                        {
                            return new Result($"User already has the {request.Staff.Role} role in this school");
                        }

                        var newRole = new UserAffiliationRole
                        {
                            Id = SequentialGuid.Create(),
                            UserAffiliationId = existingAffiliation.Id,
                            Role = request.Staff.Role,
                            IsDefault = false
                        };

                        _readWriteContext.UserAffiliationRoles.Add(newRole);
                        userAffiliation = existingAffiliation;

                        if (request.Staff.ProfilePictureId.HasValue)
                        {
                            userAffiliation.ProfilePictureId = request.Staff.ProfilePictureId.Value;
                        }
                    }
                    else
                    {
                        userAffiliation = new UserAffiliation
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            UserId = existingUser.Id,
                            FirstName = request.Staff.FirstName,
                            LastName = request.Staff.LastName,
                            Gender = request.Staff.Gender,
                            Email = request.Staff.Email,
                            Status = UserStatus.Active,
                            SchoolId = schoolExists.Id,

                            ProfilePictureId = request.Staff.ProfilePictureId,
                        };

                        _readWriteContext.UserAffiliations.Add(userAffiliation);

                        var newrole = new UserAffiliationRole
                        {
                            Id = SequentialGuid.Create(),
                            UserAffiliationId = userAffiliation.Id,
                            Role = request.Staff.Role,
                            IsDefault = true
                        };
                        _readWriteContext.UserAffiliationRoles.Add(newrole);

                        if (request.Staff.Address != null)
                        {
                            var address = _mapper.Map<Address>(request.Staff.Address);
                            address.Id = SequentialGuid.Create();
                            address.AccountId = request.AccountId;
                            _readWriteContext.Addresses.Add(address);
                            userAffiliation.Address = address;
                            userAffiliation.Address_Id = address.Id;
                        }

                        if (request.Staff.Phone != null)
                        {
                            var phone = new PhoneNumber
                            {
                                Id = SequentialGuid.Create(),
                                AccountId = request.AccountId,
                                Number = request.Staff.Phone.Number,
                                Extension = request.Staff.Phone.Extension,
                                Type = request.Staff.Phone.PhoneType,
                                Country = request.Staff.Phone.Country ?? Countries.Nigeria
                            };
                            _readWriteContext.PhoneNumbers.Add(phone);

                            if (request.Staff.Phone.PhoneType == PhoneType.Mobile)
                            {
                                userAffiliation.MobilePhone = phone;
                                userAffiliation.MobilePhone_Id = phone.Id;
                            }
                        }
                    }
                }
                else
                {
                    var defaultPassword = _configuration.GetValue<string>("Auth:DefaultPassword") ?? "2025!";
                    var hashedPassword = _passwordHasher.HashPassword(defaultPassword);

                    schoolPilotUser = new User
                    {
                        Id = SequentialGuid.Create(),
                        LoginId = SequentialGuid.Create(),
                        Email = request.Staff.Email,
                        Password = hashedPassword,
                        FirstName = request.Staff.FirstName,
                        LastName = request.Staff.LastName,
                        InviteId = string.Empty,
                        Role = request.Staff.Role,
                        IsDeprecated = false,
                        MustChangePassword = true
                    };

                    _readWriteContext.Users.Add(schoolPilotUser);

                    userAffiliation = new UserAffiliation
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = request.AccountId,
                        UserId = schoolPilotUser.Id,
                        FirstName = request.Staff.FirstName,
                        LastName = request.Staff.LastName,
                        Gender = request.Staff.Gender,
                        Email = request.Staff.Email,
                        Status = UserStatus.Active,
                        SchoolId = schoolExists.Id,

                        ProfilePictureId = request.Staff.ProfilePictureId,
                    };

                    _readWriteContext.UserAffiliations.Add(userAffiliation);

                    var role = new UserAffiliationRole
                    {
                        Id = SequentialGuid.Create(),
                        UserAffiliationId = userAffiliation.Id,
                        Role = request.Staff.Role,
                        IsDefault = true
                    };
                    _readWriteContext.UserAffiliationRoles.Add(role);

                    if (request.Staff.Address != null)
                    {
                        var address = _mapper.Map<Address>(request.Staff.Address);
                        address.Id = SequentialGuid.Create();
                        address.AccountId = request.AccountId;
                        await _readWriteContext.Addresses.AddAsync(address, cancellationToken);
                        userAffiliation.Address = address;
                        userAffiliation.Address_Id = address.Id;
                    }

                    if (request.Staff.Phone != null)
                    {
                        var phone = new PhoneNumber
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            Number = request.Staff.Phone.Number,
                            Extension = request.Staff.Phone.Extension,
                            Type = request.Staff.Phone.PhoneType,
                            Country = request.Staff.Phone.Country ?? Countries.Nigeria
                        };
                        _readWriteContext.PhoneNumbers.Add(phone);

                        if (request.Staff.Phone.PhoneType == PhoneType.Mobile)
                        {
                            userAffiliation.MobilePhone = phone;
                            userAffiliation.MobilePhone_Id = phone.Id;
                        }
                    }
                }

                var creatorUserLocations = await (
                    from userLoc in _readContext.UserLocations
                        .Where(w => w.AccountId == request.AccountId && w.UserId == request.UserId)
                    join loc in _readContext.SchoolLocations on userLoc.AgencyLocationId equals loc.Id
                    where !loc.IsDeprecated
                    select userLoc.AgencyLocationId
                ).ToListAsync();

                var invalidLocations = request.Staff.UserLocations
                    .Select(x => x.Id)
                    .Except(creatorUserLocations)
                    .ToList();

                if (invalidLocations.Any())
                {
                    return new Result(InvalidLocation, nameof(request.Staff.UserLocations));
                }

                var requestingUser = await (
                    from aff in _readContext.UserAffiliations
                    where aff.Id == request.AffiliationId
                          && aff.AccountId == request.AccountId
                          && !aff.IsDeprecated
                    select new
                    {
                        aff.Account,
                        aff.User,
                    }
                ).SingleAsync();

                var userLocationIds = request.Staff.UserLocations.Select(l => l.Id).ToList();

                var existingUserLocations = await _readContext.UserLocations
                    .Where(ul =>
                        ul.UserId == schoolPilotUser.Id &&
                        ul.AccountId == request.AccountId &&
                        userLocationIds.Contains(ul.AgencyLocationId))
                    .Select(ul => ul.AgencyLocationId)
                    .ToListAsync(cancellationToken);

                var newUserLocations = request.Staff.UserLocations
                    .DistinctBy(x => x.Id)
                    .Where(x => !existingUserLocations.Contains(x.Id))
                    .Select(x => new UserLocation
                    {
                        AccountId = requestingUser.Account.Id,
                        AgencyLocationId = x.Id,
                        UserId = schoolPilotUser.Id,
                        IsPrimaryLocation = x.IsPrimaryLocation
                    });

                if (newUserLocations.Any())
                {
                    _readWriteContext.UserLocations.AddRange(newUserLocations);
                }

                var activityLog = new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = schoolPilotUser.Id,
                    DomainId = schoolExists.Id,
                    DomainType = ActivityDomainType.User,
                    EntityType = ActivityEntityType.User,
                    EntityId = userAffiliation.Id,
                    ActionId = (int)ActivityLogUserAction.CreateUser,
                    EntityName = $"{request.Staff.FirstName} {request.Staff.LastName}",
                };
                _readWriteContext.ActivityLogs.Add(activityLog);

                AddPermissions(request.AccountId, userAffiliation);

                try
                {
                    if (await _readWriteContext.SaveChangesAsync(cancellationToken) > 0)
                    {
                        return new Result(userAffiliation.Id);
                    }

                    return new Result("Failed to save staff record");
                }
                catch (DbUpdateException ex)
                {
                    Logger.Error(ex, "Error creating staff");
                    return new Result($"Error creating user {ex.InnerException?.Message}");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Unexpected error creating staff");
                    return new Result("An unexpected error occurred while creating user");
                }
            }

            private void AddPermissions(Guid accountId, UserAffiliation userAffiliation)
            {
                var principle = new Principle
                {
                    AccountId = accountId,
                    Id = SequentialGuid.Create()
                };

                var permissions = _permissionMapper.GetPermissionList()
                    .Select(s => new Permission
                    {
                        AccountId = accountId,
                        Action = (int)s.Action,
                        Resource = s.Resource,
                        ResourceType = (int)s.ResourceType,
                        Value = 0,
                        PrincipleId = principle.Id,
                    })
                    .Distinct(new DistinctPermissionComparer())
                    .ToList();

                _readWriteContext.Principles.Add(principle);
                _readWriteContext.Permissions.AddRange(permissions);
                _readWriteContext.UserPrinciples.Add(new UserPrinciple
                {
                    PrincipleId = principle.Id,
                    AccountId = accountId,
                    UserAffiliationId = userAffiliation.Id,
                    ExpirationDate = DateTimeExtensions.MaxDate,
                    IsActive = true,
                });

                var readOnlyPrinciple = new Principle
                {
                    AccountId = accountId,
                    Id = SequentialGuid.Create(),
                    PermissionType = PermissionAccessType.Readonly
                };

                var readonlyActions = Enum.GetValues(typeof(ReadonlyPermissionActions))
                    .Cast<PermissionActions>();

                var readonlyPermissions = _permissionMapper.GetPermissionList()
                    .Select(s => new Permission
                    {
                        AccountId = accountId,
                        Action = (int)s.Action,
                        Resource = s.Resource,
                        ResourceType = (int)s.ResourceType,
                        Value = readonlyActions.Contains(s.Action)
                            ? PermissionValue.Granted
                            : PermissionValue.Denied,
                        PrincipleId = readOnlyPrinciple.Id,
                    })
                    .Distinct(new DistinctPermissionComparer())
                    .ToList();

                _readWriteContext.Principles.Add(readOnlyPrinciple);
                _readWriteContext.Permissions.AddRange(readonlyPermissions);
            }
        }
    }

    internal class DistinctPermissionComparer : IEqualityComparer<Permission>
    {
        public bool Equals(Permission x, Permission y)
        {
            if (x == null || y == null) return false;
            return x.PrincipleId == y.PrincipleId
                && x.Resource == y.Resource
                && x.ResourceType == y.ResourceType
                && x.Action == y.Action;
        }

        public int GetHashCode(Permission obj)
        {
            return obj.PrincipleId.GetHashCode()
                ^ (obj.Resource.GetHashCode() * obj.ResourceType.GetHashCode() + obj.Action.GetHashCode());
        }
    }
}