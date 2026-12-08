

namespace SchoolPilot.Export.Enums
{
    [Flags]
    public enum CellType
    {
        None = 0,

        //If the key depends on another value in the row
        //Example: Each row is for a certain payer type and thus the key is "value + payer type"
        RowData = 1 << 0,

        //If the key should be on the columns aggregate field
        //Example: The total amount instead of each row's amount
        Aggregate = 1 << 1,

        //If the key should use the column's header cell. Really is only used when there is no aggregate row but that is what is wanted
        //Example: Reference the Level of Care column instead of a specific row's level of care.
        Header = 1 << 2
    }
}
