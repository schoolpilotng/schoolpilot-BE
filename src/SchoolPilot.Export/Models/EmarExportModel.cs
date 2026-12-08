//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Net;
//using System.Text;
//using System.Threading.Tasks;

//namespace SchoolPilot.Export.Models
//{
//    public class EmarExportModel
//    {
//        public EmarDetails EmarDetails { get; set; }

//        public EmarPatientInfo PatientInfo { get; set; }

//        public EmarHeaderInfo HeaderInfo { get; set; }

//        public List<EmarMedication> Medications { get; set; }

//        public List<EmarMedicationAction> MedicationActions { get; set; }
//    }

//    public class EmarHeaderInfo
//    {
//        public string Title { get; set; }

//        public string AgencyName { get; set; }

//        public string AgencyAddressLine1 { get; set; }

//        public string AgencyAddressLine2 { get; set; }

//        public string AgencyPhoneNumber { get; set; }

//        public string AgencyFaxNumber { get; set; }

//        public string ProviderNumber { get; set; }
//    }

//    public class EmarPatientInfo
//    {
//        public string Name { get; set; }

//        public string MRN { get; set; }

//        public DateTime DateOfBirth { get; set; }

//        public string PhysicianName { get; set; }

//        public string PhysicianPhone { get; set; }

//        public string Gender { get; set; }

//    }

//    public class EmarMedication
//    {
//        public Guid Id { get; set; }

//        public string Name { get; set; }

//        public string Dosage { get; set; }

//        public string Route { get; set; }

//        public string Indication { get; set; }

//        public string Frequency { get; set; }

//        public DateTime StartDate { get; set; }

//        public DateTime? DiscontinueDate { get; set; }
//    }


//    public class EmarMedicationAction
//    {
//        public Guid MedicationId { get; set; }

//        public DateTime ActionDate { get; set; }

//        public bool IsGivenByFamily { get; set; }

//        public MedicationActionType ActionType { get; set; }

//        public string Comments { get; set; }

//        public Guid ClinicianId { get; set; }

//        public string ClinicianInitials { get; set; }

//        public string ClinicianName { get; set; }

//        public IEnumerable<string> ClinicianCredentials => CredentialFlags.GetDescriptionsAsTextForLongEnum();

//        public Credentials CredentialFlags { get; set; }
//    }

//    public class EmarDetails
//    {
//        public string DateRange { get; set; }

//        public string Legend { get; set; } = "T = Taken, R = Refused, U = Unable to Take";
//    }

//    public enum EmarReportType
//    {
//        Daily,
//        Weekly,
//        Monthly
//    }
//}
