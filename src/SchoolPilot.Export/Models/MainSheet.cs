

namespace SchoolPilot.Export.Models
{
    /// <summary>
    /// The main sheet of an excel file that has multiple sheet.
    /// This one will have the filter parameters at the top of the sheet, and its <see cref="TEntityData"/> will define the file's name. 
    /// </summary>
    /// <typeparam name="TEntityData"></typeparam>
    public class MainSheet<TEntityData>
    {
        public ICollection<TEntityData> Items { get; set; }

        public ICollection<Sheet> AdditionalSheets { get; set; }
    }

    public class SheetTables<TEntityData>
    {
        public ICollection<TEntityData> Items { get; set; }

        public ICollection<List<SheetTable>> Collection { get; set; }
    }

    /// <summary>
    /// The additional sheets defined when using a excel file with multiple sheets
    /// </summary>
    public class Sheet
    {
        /// <summary>
        /// The type of entity object used in the collection.
        /// Used to get the headers used in this sheet.
        /// </summary>
        public Type EntityType { get; set; }
        public ICollection<object> Collection { get; set; }
    }


    public class SheetTable
    {
        /// <summary>
        /// The type of entity object used in the collection.
        /// Used to get the headers used in this sheet.
        /// </summary>
        public Type EntityType { get; set; }

        public ICollection<object> Collection { get; set; }
    }
}
