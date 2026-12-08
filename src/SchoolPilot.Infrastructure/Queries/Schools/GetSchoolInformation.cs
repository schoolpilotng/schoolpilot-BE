using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetSchoolInformation
    {
        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public SchoolInformationDto School { get; set; }
            public string Message { get; set; }

            public Result(string errorMessage) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(HttpStatusCode status, SchoolInformationDto school, string message) : base(status)
            {
                School = school;
                Message = message;
            }
        }

        public class SchoolInformationDto
        {
            public Guid Id { get; set; }
            public string SchoolName { get; set; }
            public string? SchoolEmail { get; set; }
            public string? PrincipalName { get; set; }
            public int? YearofEstablishment { get; set; }
            public DateTime? CurrentTermStartDate { get; set; }
            public DateTime? CurrentTermEndDate { get; set; }

            public DateTime? NextTermBegins { get; set; }
            public SchoolTerms? CurrentTerm { get; set; }
            public SchoolSessions? CurrentSession { get; set; }
            public SchoolCategory? SchoolCategory { get; set; }
            public SchoolType? SchoolType { get; set; }
            public SchoolStatus? SchoolStatus { get; set; }

            public string ShortCode { get; set; }
            public string? SchoolMotto { get; set; }
            public string? ContactPersonEmail { get; set; }
            public PhoneNumberDto? ContactPersonPhone { get; set; }
            public AddressDto? SchoolAddress { get; set; }
            public bool HasEnrolledStudents { get; set; }

            public int EnrolledStudentCount { get; set; }

            public StreamSelectionStart StreamSelectionStart { get; set; }
        }

        public class PhoneNumberDto
        {
            public Guid Id { get; set; }
            public string Number { get; set; }
            public string? Extension { get; set; }

            public PhoneType? PhoneType { get; set; }

            public string? country { get; set; }
        }

        public class AddressDto
        {
            public Guid Id { get; set; }
            public string AddressLine1 { get; set; }
            public string Lga {  get; set; }
            public string State { get; set; }
            public string Country { get; set; }
            public string FullAddress { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                try
                {
                    var school = await _readContext.Schools
                        .Include(s => s.SchoolPrimaryAdress)
                        .FirstOrDefaultAsync(s => 
                        s.AccountId == request.AccountId
                            && !s.IsDeprecated, cancellationToken);

                    if (school == null)
                    {
                        return new Result("School not found");
                    }

                    var enrolledStudentCount = await _readContext.Students
                        .CountAsync(s =>
                            s.SchoolId == school.Id &&
                            s.AccountId == request.AccountId &&
                            s.Status == StudentStatus.Active &&
                            !s.IsDeprecated,
                            cancellationToken);

                    var schoolLocation = await _readContext.SchoolLocations
                        .Where(x => x.SchoolId == school.Id && x.AccountId == school.AccountId).ToListAsync();

                    AddressDto? addressDto = null;
                    foreach(var loc in schoolLocation)
                    {
                        var address = _readContext.Addresses.Where(x => x.Id == loc.Address_Id 
                        && x.AccountId == loc.AccountId).FirstOrDefault();

                        if (address != null)
                        {
                            var fullAddress = $"{address.AddressLine1}";
                            if (!string.IsNullOrWhiteSpace(address.AddressLine2))
                                fullAddress += $", {address.AddressLine2}";
                            if (!string.IsNullOrWhiteSpace(address.City))
                                fullAddress += $", {address.City}";
                            if (!string.IsNullOrWhiteSpace(address.State))
                                fullAddress += $", {address.State}";
                            if (!string.IsNullOrWhiteSpace(address.Lga))
                                fullAddress += $", {address.Lga}";
                            if (!string.IsNullOrWhiteSpace(address.Country))
                                fullAddress += $", {address.Country}";

                            addressDto = new AddressDto
                            {
                                Id = address.Id,
                                AddressLine1 = address.AddressLine1,
                                State = address.State,
                                Lga = address.Lga,
                                Country = address.Country,
                                FullAddress = fullAddress
                            };
                        }
                    }

                    var schoolDto = new SchoolInformationDto
                    {
                        Id = school.Id,
                        SchoolName = school.SchoolName,
                        SchoolEmail = school.SchoolEmail,
                        ShortCode = school.ShortCode,
                        PrincipalName = school.PrincipalName,
                        YearofEstablishment = school.YearofEstablishment,
                        CurrentTermStartDate = school.CurrentTermStartDate,
                        CurrentTermEndDate = school.CurrentTermEndDate,
                        NextTermBegins = school.NextTermBegins,
                        CurrentTerm = school.CurrentTerm,
                        CurrentSession = school.CurrentSessions,
                        SchoolCategory = school.SchoolCategory,
                        SchoolType = school.SchoolType,
                        SchoolStatus = school.SchoolStatus,
                        SchoolMotto = school.SchoolMotto,
                        StreamSelectionStart = school.StreamSelectionStart,
                        SchoolAddress = addressDto,
                        EnrolledStudentCount = enrolledStudentCount,
                        HasEnrolledStudents = enrolledStudentCount > 0,
                    };

                    return new Result(HttpStatusCode.OK, schoolDto, "School information retrieved successfully");
                }
                catch (Exception ex)
                {
                    return new Result($"An error occurred while retrieving school information: {ex.Message}");
                }
            }
        }
    }
}