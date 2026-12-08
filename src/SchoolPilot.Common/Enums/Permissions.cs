

using SchoolPilot.Common.Attributes;
using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum ParentPermission
    {
        // Administration Permissions
        [AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit, PermissionActions.Delete)]
        [PermissionDependency(PermissionActions.Add, PermissionActions.View, PermissionActions.Edit)]
        [PermissionDependency(PermissionActions.Edit, PermissionActions.View, PermissionActions.Add)]
        [PermissionDependency(PermissionActions.Delete, PermissionActions.View)]
        [Description("Users")]
        Users = 1,

        [AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit, PermissionActions.Delete)]
        [PermissionDependency(PermissionActions.Add, PermissionActions.View, PermissionActions.Edit)]
        [PermissionDependency(PermissionActions.Edit, PermissionActions.View, PermissionActions.Add)]
        [PermissionDependency(PermissionActions.Delete, PermissionActions.View)]
        [Description("Students")]
        Students = 2,

        [AvailableActions(PermissionActions.View, PermissionActions.Publish)]
        [PermissionDependency(PermissionActions.View)]
        [PermissionDependency(PermissionActions.Publish)]
        [Description("Result Hub")]
        Results = 3,

        //[AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit, PermissionActions.Delete)]
        //[PermissionDependency(PermissionActions.Add, PermissionActions.View, PermissionActions.Edit)]
        //[PermissionDependency(PermissionActions.Edit, PermissionActions.View, PermissionActions.Add)]
        //[PermissionDependency(PermissionActions.Delete, PermissionActions.View)]
        //[Description("Courses & Subjects")]
        //Courses = 3,

        //[AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit, PermissionActions.Delete)]
        //[PermissionDependency(PermissionActions.Add, PermissionActions.View, PermissionActions.Edit)]
        //[PermissionDependency(PermissionActions.Edit, PermissionActions.View, PermissionActions.Add)]
        //[PermissionDependency(PermissionActions.Delete, PermissionActions.View)]
        //[Description("Classes & Sections")]
        //Classes = 4,

        //[AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit)]
        //[PermissionDependency(PermissionActions.Add, PermissionActions.View, PermissionActions.Edit)]
        //[PermissionDependency(PermissionActions.Edit, PermissionActions.View, PermissionActions.Add)]
        //[Description("Attendance")]
        //Attendance = 5,

        //[AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit, PermissionActions.Delete, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Add, PermissionActions.View, PermissionActions.Edit)]
        //[PermissionDependency(PermissionActions.Edit, PermissionActions.View, PermissionActions.Add)]
        //[PermissionDependency(PermissionActions.Delete, PermissionActions.View)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Exams & Grades")]
        //Exams = 6,

        //[AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit)]
        //[PermissionDependency(PermissionActions.Add, PermissionActions.View, PermissionActions.Edit)]
        //[PermissionDependency(PermissionActions.Edit, PermissionActions.View, PermissionActions.Add)]
        //[PermissionDependency(PermissionActions.Delete, PermissionActions.View)]
        //[Description("Timetable")]
        //Timetable = 7,

        //[AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit, PermissionActions.Delete)]
        //[PermissionDependency(PermissionActions.Add, PermissionActions.View, PermissionActions.Edit)]
        //[PermissionDependency(PermissionActions.Edit, PermissionActions.View, PermissionActions.Add)]
        //[PermissionDependency(PermissionActions.Delete, PermissionActions.View)]
        //[Description("Assignments")]
        //Assignments = 8,

        //[AvailableActions(PermissionActions.View)]  // Parents can only view (no add/edit/delete)
        //[Description("Parent Portal")]
        //ParentPortal = 9,

        //[AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit, PermissionActions.Export)]
        //[Description("Fee Management")]
        //Fees = 11,

        //[AvailableActions(PermissionActions.View, PermissionActions.Add, PermissionActions.Edit, PermissionActions.Delete)]
        //[Description("Library")]
        //Library = 12,

        //// Report Permissions
        //[AvailableActions(PermissionActions.View, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Students Report")]
        //StudentsReport = 13,

        //[AvailableActions(PermissionActions.View, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Staff Reports")]
        //StaffReports = 14,

        //[AvailableActions(PermissionActions.View, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Academic Reports")]
        //AcademicReports = 15,

        //[AvailableActions(PermissionActions.View, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Finance Reports")]
        //FinanceReports = 16,

        //[AvailableActions(PermissionActions.View, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Library Reports")]
        //LibraryReports = 17,

        //[AvailableActions(PermissionActions.View, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Admission Reports")]
        //AdmissionReports = 18,

        //[AvailableActions(PermissionActions.View, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Administrative Reports")]
        //AdministrativeReports = 19,

        //[AvailableActions(PermissionActions.View, PermissionActions.Export)]
        //[PermissionDependency(PermissionActions.Export, PermissionActions.View)]
        //[Description("Events & Activities Reports")]
        //EventsAndActivitiesReports = 20,
    }

    public enum PermissionActions
    {
        [Description("View")]
        View = 1,
        [Description("Add")]
        Add = 2,
        [Description("Edit")]
        Edit = 3,
        [Description("Delete")]
        Delete = 4,
        [Description("Export")]
        Export = 8,
        [Description("Pulish Result")]
        Publish = 6,
    }

    public enum ReadonlyPermissionActions
    {
        [Description("View")]
        View = 1,
        [Description("Export")]
        Export = 8,

        //// Billing Only Permission Actions
        //[Description("Export ANSI")]
        //ExportAnsi = 6,
    }

}
