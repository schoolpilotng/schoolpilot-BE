using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Attributes;
using SchoolPilot.Infrastructure.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Commands.Students
{
    public static class UpdateStudent
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            [Required]
            public Guid Id { get; set; }

            public Guid? GuardianId { get; set; }

            public GuardianStudentRelationship GuardianRelationship { get; set; }

            [Required]
            public string FirstName { get; set; }

            [Required]
            public string LastName { get; set; }

            public DateTime? DateOfBirth { get; set; }

            [Required]
            public Gender Gender { get; set; }

            [Required]
            public StudentStatus Status { get; set; }

            [Required]
            public Guid ClassRoomId { get; set; }

            public StreamType? SeniorClassStream { get; set; }

            public StudentAddressModel Address { get; set; }

            public string? Notes { get; set; }

            public Guid? PhotoAssetId { get; set; }
        }

        [UsedImplicitly]
        public class StudentAddressModel
        {
            [MaxLength(100)]
            public string AddressLine1 { get; set; }

            public string State { get; set; }

            [MaxLength(3)]
            public string Country { get; set; }

            public string Lga { get; set; }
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

            public Result(Guid studentId, string message) : base(HttpStatusCode.OK)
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

            [ActivityLogDetails("Status")]
            public StudentStatus Status { get; set; }

            [ActivityLogDetails("Class")]
            public Guid ClassRoomId { get; set; }

            [ActivityLogDetails("Stream")]
            public StreamType? StreamType { get; set; }

            [ActivityLogDetails((int)SubEntityType.Address)]
            public StudentAddressChanges Address { get; set; }

            [ActivityLogDetails("Notes")]
            public string Notes { get; set; }

            [ActivityLogDetails("Photo")]
            public Guid? PhotoAssetId { get; set; }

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
            public string Lga { get; set; }

            [ActivityLogDetails("Country")]
            public string Country { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly IMapper _mapper;
            private readonly ReadWriteSchoolPilotContext _readWriteContext;
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IActivityLogHelper _activityLogHelper;

            public Handler(IMapper mapper, ReadWriteSchoolPilotContext readWriteContext,
                ReadSchoolPilotContext readContext, IActivityLogHelper activityLogHelper)
            {
                _mapper = mapper;
                _readWriteContext = readWriteContext;
                _readContext = readContext;
                _activityLogHelper = activityLogHelper;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var student = await _readWriteContext.Students
                    .Include(s => s.StudentAddress)       
                    .Include(s => s.StudentClassRoom)         
                    .FirstOrDefaultAsync(s =>
                        s.Id == request.Id &&
                        s.AccountId == request.AccountId &&
                        !s.IsDeprecated,
                        cancellationToken);

                if (student == null)
                {
                    Logger.Error($"Student not found with Id {request.Id} for AccountId {request.AccountId}");
                    return new Result("Student not found", nameof(request.Id));
                }

                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(s => s.AccountId == request.AccountId && !s.IsDeprecated, cancellationToken);

                if (school == null)
                {
                    Logger.Error($"No active school found for AccountId {request.AccountId}");
                    return new Result("No school found for the specified account", nameof(request.AccountId));
                }

                var classRoom = await _readContext.Classes
                    .FirstOrDefaultAsync(c =>
                        c.Id == request.ClassRoomId &&
                        c.AccountId == request.AccountId &&
                        !c.IsDeprecated,
                        cancellationToken);

                if (classRoom == null)
                {
                    return new Result("Invalid class selected", nameof(request.ClassRoomId));
                }

                var isSenior = classRoom.ClassLevel == SchoolLevel.SeniorSecondary;

                if (isSenior && request.SeniorClassStream == null)
                {
                    return new Result(
                        "Stream is required for Senior Secondary students",
                        nameof(request.SeniorClassStream));
                }

                if (!isSenior && request.SeniorClassStream != null)
                {
                    return new Result(
                        "Stream is not applicable to this class",
                        nameof(request.SeniorClassStream));
                }

                if (isSenior && !Enum.IsDefined(typeof(StreamType), request.SeniorClassStream!.Value))
                {
                    return new Result(
                        "Invalid stream selected",
                        nameof(request.SeniorClassStream));
                }

                var newStream = isSenior ? request.SeniorClassStream : null;

                var oldStudentChanges = new StudentChanges
                {
                    FirstName = student.FirstName,
                    LastName = student.LastName,
                    DateOfBirth = student.DateOfBirth,
                    Gender = student.Gender,
                    Status = student.Status,
                    ClassRoomId = student.ClassRoomId,
                    SeniorClassStream = student.SeniorClassStream,
                    Address = student.StudentAddress != null
                    ? new StudentAddressChanges 
                    {
                        Id = student.StudentAddress.Id,
                        AddressLine1 = student.StudentAddress.AddressLine1,
                        State = student.StudentAddress.State,
                        Country = student.StudentAddress.Country,
                        Lga = student.StudentAddress.Lga,
                    } : null,
                    PhotoAssetId = student.PhotoAssetId,
                };

                student.FirstName = request.FirstName;
                student.LastName = request.LastName;
                student.DateOfBirth = request.DateOfBirth ?? DateTime.MinValue;
                student.Gender = request.Gender;
                student.Status = request.Status;
                student.ClassRoomId = request.ClassRoomId;
                student.SeniorClassStream = newStream;

                if (request.PhotoAssetId != null)
                {
                    student.PhotoAssetId = request.PhotoAssetId;
                }

                if (request.GuardianId != null)
                {
                    var guardian = await _readContext.UserAffiliations
                    .FirstOrDefaultAsync(s => s.AccountId == request.AccountId && s.UserId == request.GuardianId && !s.IsDeprecated, cancellationToken);

                    if(guardian != null)
                    {
                        student.GuardianId = guardian.Id;
                        student.GuardianRelationship = request.GuardianRelationship;
                    }
                    else
                    {
                        return new Result("Guardian does not exist");
                    }
                }

                if (request.Address != null)
                {
                    if (student.StudentAddress != null)       
                    {
                        student.StudentAddress.AddressLine1 = request.Address.AddressLine1;
                        student.StudentAddress.State = request.Address.State;
                        student.StudentAddress.Lga = request.Address.Lga;
                        student.StudentAddress.Country = request.Address.Country;
                    }
                    else
                    {
                        var newAddress = new Address
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            AddressLine1 = request.Address.AddressLine1,
                            State = request.Address.State,
                            Lga = request.Address.Lga,
                            Country = request.Address.Country,
                        };
                        await _readWriteContext.Addresses.AddAsync(newAddress, cancellationToken);
                        student.StudentAddress_Id = newAddress.Id;
                        student.StudentAddress = newAddress;    
                    }
                }

                var activityLog = new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = request.UserId,
                    DomainId = student.Id,
                    DomainType = ActivityDomainType.Student,
                    EntityId = student.Id,
                    EntityType = ActivityEntityType.Student,
                    ActionId = (int)ActivityLogStudentAction.UpdateStudent,
                    EntityName = $"{student.FirstName} {student.LastName}",
                };

                await _readWriteContext.ActivityLogs.AddAsync(activityLog, cancellationToken);

                var newStudentChanges = new StudentChanges
                {
                    FirstName = student.FirstName,
                    LastName = student.LastName,
                    DateOfBirth = student.DateOfBirth,
                    Gender = student.Gender,
                    Status = student.Status,
                    ClassRoomId = student.ClassRoomId,
                    SeniorClassStream = student.SeniorClassStream,
                    Address = student.StudentAddress != null
                    ? new StudentAddressChanges 
                    {
                        Id = student.StudentAddress.Id,
                        AddressLine1 = student.StudentAddress.AddressLine1,
                        State = student.StudentAddress.State,
                        Country = student.StudentAddress.Country
                    } : null,
                };

                var activityLogDetails = _activityLogHelper.GenerateActivityLogDetails(
                    activityLog.Id,
                    activityLog.AccountId,
                    oldStudentChanges,
                    newStudentChanges
                );

                if (activityLogDetails.Any())
                {
                    await _readWriteContext.ActivityLogDetails.AddRangeAsync(activityLogDetails, cancellationToken);
                }

                try
                {
                    if (await _readWriteContext.SaveChangesAsync(cancellationToken) > 0)
                    {
                        Logger.Info($"Student updated successfully with Id {student.Id}");
                        return new Result(student.Id, $"Student {student.FirstName} {student.LastName} updated successfully");
                    }

                    Logger.Error("Failed to save student record");
                    return new Result("Failed to save student record");
                }
                catch (DbUpdateException ex)
                {
                    Logger.Error(ex, "Error updating student");
                    return new Result($"Error updating student: {ex.InnerException?.Message}");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Unexpected error updating student");
                    return new Result("An unexpected error occurred while updating student");
                }
            }
        }
    }
}