

using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Common.Attributes;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Common.Helpers;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Attributes;
using SchoolPilot.Infrastructure.Commands.Subjects;
using SchoolPilot.Infrastructure.Helpers;
using SchoolPilot.Mailing.Interfaces;
using SchoolPilot.Mailing.Models;
using SchoolPilot.Mailing.print.Models;
using System.ComponentModel.DataAnnotations;
using PhoneNumber = SchoolPilot.Data.Entities.PhoneNumber;
using SchoolTerms = SchoolPilot.Common.Enums.SchoolTerms;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class CreateSchoolAccount
    {

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        public class Request : IRequest<Result>
        {
            [Required]
            [MaxLength(100)]
            public string Name { get; set; }

            public string OwnersFirstName { get; set; }

            public string OwnersLastName { get; set; }

            public UserTitleExtension OwnersTitle { get; set; }

            [RequireNotEmpty]
            public List<SchoolModel> Schools { get; set; }

            [Required]
            public UserModel InitialUser {  get; set; }

            public bool IsTestingAgency { get; set; }

            [Required]
            [Range(1, 10)]
            [NotNull]
            public TimeZones? InitialUserTimeZone { get; set; }
        }

        [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
        public class SchoolModel
        {
            [Required]
            [MaxLength(100)]
            public string SchoolName {  set; get; }

            public string SchoolEmail { set; get; }

            public SchoolType SchoolType { get; set; }

            public SchoolStatus SchoolStatus { get; set; }

            public SchoolCategory SchoolCategory { get; set; }

            public SchoolOwnership SchoolOwnership { get; set; }

            public SchoolTerms CurrentTerm { get; set; }

            public SchoolSessions CurrentSessions { get; set; }

            public DateTime? CurrentTermStartDate { get; set; }

            public DateTime? CurrentTermEndDate { get; set; }

            public StreamSelectionStart StreamSelectionStart { get; set; }

            [RequireNotEmpty]
            public List<LocationModel> SchoolLocation { get; set; }
        }

        [UsedImplicitly]
        public class AddressModelWithRequiredFields
        {
            [MaxLength(100)]
            [Required(ErrorMessage = "Address Line 1 is required")]
            public string AddressLine1 { get; set; }

            [MaxLength(100)]
            public string AddressLine2 { get; set; }

            [Required(ErrorMessage = "Country is required")]
            public string State { get; set; }

            [Required(ErrorMessage = "Lga is required")]
            public string Lga { get; set; }

            [MaxLength(3)]
            [Required(ErrorMessage = "Country is required")]
            public string Country { get; set; }

            public AddressModelWithRequiredFields()
            {
                Country = Countries.Nigeria;
            }
        }

        [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
        public class PhoneNumberModel
        {
            [MaxLength(14)]
            [RegexValidationIf(nameof(Country), Countries.Nigeria, "^[0-9]{11}$", ErrorMessage = "Enter a valid 11-digit phone number.")]
            public string Number { get; set; }

            [MaxLength(5)]
            public string Extension { get; set; }

            public PhoneType Type { get; set; }

            [MaxLength(3)]
            public string Country { get; set; }
            public PhoneNumberModel()
            {
                Country = Countries.Nigeria;
            }
        }
        public class UserModel
        {
            [Required(ErrorMessage = "Email is required")]
            [MaxLength(64)]
            public string Email { get; set; }

            [Required]
            [MaxLength(100)]
            public string FirstName { get; set; }

            [Required]
            [MaxLength(100)]
            public string LastName { get; set; }

            public string Password { get; set; }
        }

        public class LocationModel
        {
            [Required]
            [MaxLength(100)]
            public string Name { get; set; }

            [RequireNonDefault]
            public AddressModelWithRequiredFields Address { get; set; }

            public TimeZones TimeZone { get; set; }

            public bool IsMainLocation { get; set; }
        }

        public class Result
        {
            public Guid Id { get; set; }

            public List<SchoolResult> Schools { get; set; }

            public string ErrorMessage { get; set; }
        }

        public class SchoolResult
        {
            public Guid Id { get; set; }
            public string Name { get; set; }

            public List<LocationResult> Locations { get; set; }

            public SchoolResult()
            {
                Locations = new List<LocationResult>();
            }
        }

        public class LocationResult
        {
            public Guid Id { get; set; }

            public string Name { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly IMapper _mapper;
            private readonly ReadWriteSchoolPilotContext _readWriteContext;
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IPermissionMapper _permissionMapper;
            private readonly IMethodExecutionHelper _executionHelper;
            private readonly IPasswordHasher _passwordHasher;
            private readonly IEmailService _emailService;

            public Handler(IMapper mapper, ReadWriteSchoolPilotContext readWriteContext, ReadSchoolPilotContext readContext, 
                IPermissionMapper permissionMapper, IMethodExecutionHelper executionHelper, IPasswordHasher passwordHasher,
                IEmailService emailService)
            {
                _mapper = mapper;
                _readWriteContext = readWriteContext;
                _readContext = readContext;
                _permissionMapper = permissionMapper;
                _executionHelper = executionHelper;
                _passwordHasher = passwordHasher;
                _emailService = emailService;
            }

            public async Task<Result> Handle(Request message, CancellationToken cancellationToken)
            {
                var result = new Result();

                if (message.Schools == null || message.Schools.Count != 1)
                {
                    result.ErrorMessage = "Exactly one school must be provided.";
                    return result;
                }
                var schoolLoc = message.Schools[0];
                if (schoolLoc.SchoolLocation == null || schoolLoc.SchoolLocation.Count != 1)
                {
                    result.ErrorMessage = "Exactly one location must be provided per school.";
                    return result;
                }


                var account = new Account
                {
                    Id = SequentialGuid.Create(),
                    Name = message.Name,
                    SchooOwnerFirstName = message.OwnersFirstName,
                    SchoolOwnerLastName = message.OwnersLastName,
                    OwnerTitle = message.OwnersTitle,
                    Flags = message.IsTestingAgency ? AccountMiscFlags.IsTestingAccount : AccountMiscFlags.None
                };

                var schoolResults = new List<SchoolResult>();
                _readWriteContext.Accounts.Add(account);
                var agencyLocations = new List<SchoolLocation>();


                var schoolIds = new List<Guid>();

                if (message.Schools == null || !message.Schools.Any())
                {
                    result.ErrorMessage = "No schools provided";
                    return result;
                }

                foreach (var provider in message.Schools)
                {
                    var schoolProvider = _mapper.Map<BaseSchool>(provider);
                    schoolProvider.AccountId = account.Id;
                    schoolProvider.Id = SequentialGuid.Create();

                    schoolIds.Add(schoolProvider.Id);


                    var schoolSettings = new SchoolSetting
                    {
                        AccountId = account.Id,
                        SchoolId = schoolProvider.Id,
                        TasksToBypass = TasksToBypass.None,
                    };

                    _readWriteContext.SchoolSettings.Add(schoolSettings);

                    var locationResults = new List<LocationResult>();

                    foreach (var locationModel in provider.SchoolLocation)
                    {
                        var location = _mapper.Map<SchoolLocation>(locationModel);
                        agencyLocations.Add(location);
                        location.Id = SequentialGuid.Create();
                        location.AccountId = account.Id;
                        location.SchoolId = schoolProvider.Id;
                        location.School = schoolProvider;

                        if(locationModel.Address != null)
                        {
                            var address = new Address
                            {
                                Id = SequentialGuid.Create(),
                                AccountId = account.Id,
                                AddressLine1 = locationModel.Address.AddressLine1,
                                AddressLine2 = locationModel.Address.AddressLine2,
                                State = locationModel.Address.State,
                                Country = locationModel.Address.Country,
                                Lga = locationModel.Address.Lga,
                            };

                            _readWriteContext.Addresses.Add(address);
                            location.Address = address;
                            location.Address_Id = address.Id;
                        }


                        _readWriteContext.SchoolLocations.Add(location);

                        locationResults.Add(new LocationResult
                        {
                            Id = location.Id,
                            Name = location.Name
                        });
                    }
                    schoolResults.Add(new SchoolResult
                    {
                        Id = schoolProvider.Id,
                        Name = schoolProvider.SchoolName,
                        Locations = locationResults
                    });

                    _readWriteContext.Schools.Add(schoolProvider);

                    #region Activity Log

                    var activityLog = new ActivityLog
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = account.Id,
                        UserId = Guid.Empty,
                        DomainId = account.Id,
                        DomainType = ActivityDomainType.School,
                        EntityType = ActivityEntityType.Student,
                        EntityId = account.Id,
                        ActionId = (int)ActivityLogStudentAction.CreateStudent,
                        EntityName = account.Name,
                    };

                    _readWriteContext.ActivityLogs.Add(activityLog);

                    #endregion

                    var failureResult = await CreateUser(message, account, schoolProvider, agencyLocations);

                    if (failureResult != null)
                    {
                        return failureResult;
                    }
                }

                try
                {
                    var saveResult = await _readWriteContext.SaveChangesAsync(cancellationToken);
                    if (saveResult > 0)
                    {
                        var accountIdCopy = account.Id;

                        _executionHelper.ExecuteOnAnything<CreateDefaultSubjectAssessments.Handler>(x =>
                            x.Handle(new CreateDefaultSubjectAssessments.Command
                            {
                                AccountId = accountIdCopy
                            }, cancellationToken));

                        var userId = await _readWriteContext.Users
                            .Where(u => u.Email == message.InitialUser.Email)
                            .Select(u => u.Id)
                            .FirstOrDefaultAsync(cancellationToken);

                        if (userId == Guid.Empty)
                        {
                            Logger.Error($"Failed to find created user with email: {message.InitialUser.Email}");
                            result.ErrorMessage = "Could not locate created user";
                            return result;
                        }

                        var defaultSchools = schoolResults.Select(s => new UpsertDefaultSchools.DefaultSchoolModel
                        {
                            Id = s.Id,
                            IsDefault = true
                        }).ToList();

                        _executionHelper.ExecuteOnAnything<UpsertDefaultSchools.Handler>(x =>
                            x.Handle(new UpsertDefaultSchools.Command
                            {
                                AccountId = accountIdCopy,
                                UserId = userId,
                                DefaultSchools = defaultSchools
                            }, cancellationToken));

                        _executionHelper.ExecuteOnAnything<CreateOrUpdateAssessmentTypeConfig.Handler>(x => x.Handle(new CreateOrUpdateAssessmentTypeConfig.Request
                        {
                            AccountId = accountIdCopy,
                            UserId= userId,
                            Configs = new List<CreateOrUpdateAssessmentTypeConfig.AssessmentTypeConfigDto>
                            {
                                new() {AssessmentType = AssessmentType.Test, MaxScore = 30},
                                new() {AssessmentType = AssessmentType.Exam, MaxScore = 70}
                            }
                        }, cancellationToken));

                        result.Id = account.Id;
                        result.Schools = schoolResults;
                        return result;
                    }
                }
                catch (DbEntityValidationException e)
                {
                    Logger.Error(e, e.Format());
                }
                catch (DbUpdateException e)
                {
                    result.ErrorMessage = e.Format();
                    Logger.Error(e, result.ErrorMessage);
                    return result;
                }

                result.ErrorMessage = "Could not create School Account";
                return result;
            }
            private async Task<Result> CreateUser(Request message, Account agency, BaseSchool school, List<SchoolLocation> agencyLocations)
            {
                var userId = await (from user in _readWriteContext.Users
                                    where user.Email == message.InitialUser.Email
                                    select user.Id).SingleOrDefaultAsync();

                if(userId != default(Guid))
                {
                    var userAffExists = (from aff in _readWriteContext.UserAffiliations
                                         where aff.User.Id == userId
                                         && aff.Account.Id == agency.Id
                                         && !aff.IsDeprecated
                                         select aff).Any();

                    if (userAffExists)
                    {
                        throw new DbUpdateException("UserAffiliation already exists");
                    }
                }

                if(userId == default(Guid))
                {
                    var hashedPassword = _passwordHasher.HashPassword(message.InitialUser.Password);

                    var user = new User
                    {
                        LoginId = SequentialGuid.Create(),
                        Email = message.InitialUser.Email,
                        FirstName = message.InitialUser.FirstName,
                        LastName = message.InitialUser.LastName,
                        Password = hashedPassword,
                        Role = UserRole.Admin,
                        InviteId = string.Empty,
                        MustChangePassword = true,
                        Id = SequentialGuid.Create(),
                    };

                    _readWriteContext.Users.Add(user);
                    userId = user.Id;

                    try
                    {
                        var emailRequest = new Email
                        {
                            To = new List<string> { message.InitialUser.Email },
                            Subject = $"Welcome to {agency.Name} on SchoolPilot",
                            TemplateName = "SchoolUserWelcome",
                            Model = new SchoolUserWelcomeEmailModel
                            {
                                FirstName = message.InitialUser.FirstName,
                                LastName = message.InitialUser.LastName,
                                Email = message.InitialUser.Email,
                                SchoolName = agency.Name,
                                TemporaryPassword = message.InitialUser.Password,
                                LoginUrl = "https://app.schoolpilot.app/login",
                                SupportEmail = "support@schoolpilot.app",
                            }
                        };

                        await _emailService.SendEmailAsync(emailRequest);
                        Logger.Info("Welcome email sent to {Email}", message.InitialUser.Email);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "Failed to send welcome email to {Email}", message.InitialUser.Email);
                    }
                }


                var userAffiliation = new UserAffiliation
                {
                    Id = SequentialGuid.Create(),
                    AccountId = agency.Id,
                    UserId = userId,
                    FirstName = message.InitialUser.FirstName,
                    LastName = message.InitialUser.LastName,
                    Email = message.InitialUser.Email,
                    SchoolId = school.Id,
                    Status = UserStatus.Active,
                    MobilePhone = new PhoneNumber
                    {
                        AccountId = agency.Id,
                        Extension = string.Empty,
                        Number = string.Empty,
                        Type = PhoneType.Mobile,
                    }
                };

                _readWriteContext.UserAffiliations.Add(userAffiliation);

                var newRole = new UserAffiliationRole
                {
                    Id = SequentialGuid.Create(),
                    UserAffiliationId = userAffiliation.Id,
                    Role = UserRole.Admin,
                    IsDefault = false
                };

                _readWriteContext.UserAffiliationRoles.Add(newRole);

                AddPermissions(agency, userAffiliation);

                var timeAttribute = message.InitialUserTimeZone.Value.GetAttribute<TimeZones, TimeZoneAttribute>();
                var userTimeZone = timeAttribute.GetTimeZone();
                var today = userTimeZone.GetNow();
                var userAffiliationHistory = new UserAffiliationHistory
                {
                    AccountId = agency.Id,
                    UserAffiliationId = userAffiliation.Id,
                    Status = UserStatus.Active,
                    StartDate = today,
                    Comments = "Create Account"
                };

                _readWriteContext.UserAffiliationsHistories.Add(userAffiliationHistory);
                foreach (var location in agencyLocations)
                {
                    _readWriteContext.UserLocations.Add(new UserLocation
                    {
                        AccountId = agency.Id,
                        AgencyLocationId = location.Id,
                        UserId = userId
                    });
                }

                return null;
            }

            private void AddPermissions(Account account, UserAffiliation userAffiliation)
            {
                var principle = new Principle
                {
                    AccountId = account.Id,
                    Id = SequentialGuid.Create()
                };

                var permissions = _permissionMapper.GetPermissionList()
                    .Select(s => new Permission
                    {
                        AccountId = account.Id,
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
                    AccountId = account.Id,
                    UserAffiliationId = userAffiliation.Id,
                    ExpirationDate = DateTimeExtensions.MaxDate,
                    IsActive = true,
                });

                var readOnlyPrinciple = new Principle
                {
                    AccountId = account.Id,
                    Id = SequentialGuid.Create(),
                    PermissionType = PermissionAccessType.Readonly
                };

                var readonlyActions = Enum.GetValues(typeof(ReadonlyPermissionActions)).Cast<PermissionActions>();

                var readonlyPermissions = _permissionMapper.GetPermissionList()
                    .Select(s => new Permission
                    {
                        AccountId = account.Id,
                        Action = (int)s.Action,
                        Resource = s.Resource,
                        ResourceType = (int)s.ResourceType,
                        Value = readonlyActions.Contains(s.Action) ? PermissionValue.Granted : PermissionValue.Denied,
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
            if (x == null || y == null)
            {
                return false;
            }

            return x.PrincipleId == y.PrincipleId && x.Resource == y.Resource && x.ResourceType == y.ResourceType && x.Action == y.Action;
        }

        public int GetHashCode(Permission obj)
        {
            return obj.PrincipleId.GetHashCode() ^ (obj.Resource.GetHashCode() * obj.ResourceType.GetHashCode() + obj.Action.GetHashCode());
        }
    }

}
