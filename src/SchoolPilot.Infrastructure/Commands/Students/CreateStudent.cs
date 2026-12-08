
using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Attributes;
using SchoolPilot.Infrastructure.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Commands.Students
{
    public static class CreateStudent
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            [Required]
            public StudentModel Student { get; set; }

            public Guid? PhotoAssetId { get; set; }
        }

        [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
        public class StudentModel
        {
            [Required]
            [MaxLength(100)]
            public string FirstName { get; set; }

            [Required]
            [MaxLength(100)]
            public string LastName { get; set; }

            public DateTime? DateOfBirth { get; set; }

            [Required]
            public Gender Gender { get; set; }

            [Required]
            public Guid ClassRoomId { get; set; }

            public StreamType? SeniorClassStream { get; set; }

            public ReligiousSubjects ReligiousSubject { get; set; }
            public LanguageSubjects LanguageSubject { get; set; }

            [Required]
            public StudentAddressModel Address { get; set; }

            public Guid StudentLocation { get; set; }
        }

        [UsedImplicitly]
        public class StudentAddressModel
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

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid StudentId { get; set; }
            public string Message { get; set; }        

            public Result(string errorMessage, string propertyName) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(string errorMessage) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(HttpStatusCode status) : base(status)
            {
                Message = status.ToString();
            }

            public Result(Guid studentId, string message) : base(HttpStatusCode.Created)
            {
                StudentId = studentId;
                Message = message;
            }
        }


        public class StudentChanges
        {
            [ActivityLogDetails("First Name")]
            public string FirstName { get; set; }

            [ActivityLogDetails("Last Name")]
            public string LastName { get; set; }

            [ActivityLogDetails("Date of Birth")]
            public DateTime? DateOfBirth { get; set; }

            [ActivityLogDetails("Gender")]
            public Gender Gender { get; set; }

            [ActivityLogDetails((int)SubEntityType.Address)]
            public StudentAddressChanges Address { get; set; }

            [ActivityLogDetails("School Location")]
            public Guid StudentLocation { get; set; }

            [ActivityLogDetails("Stream")]
            public StreamType? SeniorClassStream { get; set; }
        }

        public class StudentAddressChanges
        {
            public Guid Id { get; set; }

            [ActivityLogDetails("Address Line 1")]
            public string AddressLine1 { get; set; }

            [ActivityLogDetails("State")]
            public string? State { get; set; }

            [ActivityLogDetails("LGA")]
            public string? Lga { get; set; }

            [ActivityLogDetails("Country")]
            public string Country { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly IMapper _mapper;
            private readonly ReadWriteSchoolPilotContext _readWriteContext;
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IMethodExecutionHelper _executionHelper;
            private readonly IActivityLogHelper _activityLogHelper;
            private readonly IStudentNumberGenerator _studentNumberGenerator;

            public Handler(IMapper mapper, ReadWriteSchoolPilotContext readWriteContext,
                ReadSchoolPilotContext readContext, IMethodExecutionHelper executionHelper, IActivityLogHelper activityLogHelper, IStudentNumberGenerator studentNumberGenerator)
            {
                _mapper = mapper;
                _readWriteContext = readWriteContext;
                _readContext = readContext;
                _executionHelper = executionHelper;
                _activityLogHelper = activityLogHelper;
                _studentNumberGenerator = studentNumberGenerator;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(s => s.AccountId == request.AccountId && !s.IsDeprecated, cancellationToken);

                if (school == null)
                {
                    Logger.Error($"No active school found for AccountId {request.AccountId}");
                    return new Result("No school found for the specified account", nameof(request.AccountId));
                }

                var locationId = request.Student.StudentLocation;
                var validLocation = await _readContext.SchoolLocations
                    .AnyAsync(l => l.SchoolId == school.Id && l.Id == locationId && !l.IsDeprecated, cancellationToken);
                if (!validLocation)
                {
                    Logger.Error($"Invalid location ID {locationId} for SchoolId {school.Id}");
                    return new Result("The specified location is invalid or not associated with the school", nameof(request.Student.StudentLocation));
                }

                var classRoom = await _readContext.Classes
                    .FirstOrDefaultAsync(c =>
                        c.Id == request.Student.ClassRoomId &&
                        c.AccountId == request.AccountId &&
                        !c.IsDeprecated,
                        cancellationToken);

                if (classRoom == null)
                {
                    return new Result("Invalid class selected", nameof(request.Student.ClassRoomId));
                }

                var isSenior = classRoom.ClassLevel == SchoolLevel.SeniorSecondary;

                if (isSenior && request.Student.SeniorClassStream == null)
                {
                    return new Result(
                        "Stream is required for Senior Secondary students",
                        nameof(request.Student.SeniorClassStream));
                }

                if (!isSenior && request.Student.SeniorClassStream != null)
                {
                    return new Result(
                        "Stream is not applicable to this class",
                        nameof(request.Student.SeniorClassStream));
                }

                if (isSenior && !Enum.IsDefined(typeof(StreamType), request.Student.SeniorClassStream!.Value))
                {
                    return new Result(
                        "Invalid stream selected",
                        nameof(request.Student.SeniorClassStream));
                }

                if (request.PhotoAssetId.HasValue)
                {
                    var photoAsset = await _readWriteContext.StoredFilesMetadatas
                        .FirstOrDefaultAsync(x =>
                            x.Id == request.PhotoAssetId.Value &&
                            x.AccountId == request.AccountId &&
                            !x.IsDeprecated,
                            cancellationToken);

                    if (photoAsset == null)
                    {
                        return new Result("Invalid photo asset ID", nameof(request.PhotoAssetId));
                    }
                }

                var studentUniqueId = await _studentNumberGenerator.GenerateAsync(school.Id, cancellationToken);


                var address = _mapper.Map<Address>(request.Student.Address);
                address.Id = SequentialGuid.Create();
                address.AccountId = request.AccountId;
                await _readWriteContext.Addresses.AddAsync(address, cancellationToken);

                var student = _mapper.Map<Student>(request.Student);
                student.Id = SequentialGuid.Create();
                student.AccountId = request.AccountId;
                student.SchoolId = school.Id;
                student.SchoolLocationId = locationId;
                student.StudentAddress_Id = address.Id;
                student.Status = StudentStatus.Active;
                student.SeniorClassStream = isSenior ? request.Student.SeniorClassStream : null;
                student.StudentUniqueId = studentUniqueId;

                if (request.PhotoAssetId.HasValue)
                {
                    student.PhotoAssetId = request.PhotoAssetId.Value;
                }


                await _readWriteContext.Students.AddAsync(student, cancellationToken);

                await StudentClassHistoryHelper.RecordInitialEnrolmentAsync(
                    _readWriteContext,
                    request.AccountId,
                    student.Id,
                    student.ClassRoomId,
                    school.CurrentSessions,
                    school.CurrentTerm,
                    "Initial enrolment",
                    cancellationToken);


                var activityLog = new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = request.UserId,
                    DomainId = student.Id,
                    DomainType = ActivityDomainType.Student,
                    EntityId = student.Id,
                    EntityType = ActivityEntityType.Student,
                    ActionId = (int)ActivityLogStudentAction.CreateStudent,
                    EntityName = $"{request.Student.FirstName} {request.Student.LastName}",
                };

                await _readWriteContext.ActivityLogs.AddAsync(activityLog, cancellationToken);

                var addressChanges = _mapper.Map<StudentAddressChanges>(address);
                addressChanges.Id = address.Id;
                var studentChanges = _mapper.Map<StudentChanges>(request.Student);
                studentChanges.Address = addressChanges;

                List<ActivityLogDetails> activityLogDetails = new List<ActivityLogDetails>();
                    activityLogDetails = _activityLogHelper.GenerateActivityLogDetails(
                        activityLog.Id,
                        activityLog.AccountId,
                        null,      
                        studentChanges
                    );
                if (activityLogDetails.Any())
                {
                    await _readWriteContext.ActivityLogDetails.AddRangeAsync(activityLogDetails, cancellationToken);
                }

                try
                {
                    if (await _readWriteContext.SaveChangesAsync(cancellationToken) > 0)
                    {
                        Logger.Info($"Student created successfully with UserId {student.Id} for SchoolId {school.Id}");
                        return new Result(student.Id, $"Student {request.Student.FirstName} {request.Student.LastName} created successfully");
                    }

                    Logger.Error("Failed to save student record");
                    return new Result("Failed to save student record");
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
        }
    }
}
