

namespace SchoolPilot.Common.Attributes
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true)]
    public class SortableAttribute : Attribute
    {
        public string Columns { get; set; }

        public bool IsDefault { get; set; }

        /// <summary>
        /// The fields that should be appended to every sort option, to guarantee that the sort order is consistent
        ///  for multiple calls with the same column(s) sorted.
        /// </summary>
        public bool IsUnique { get; set; }

        public int SortOrder { get; set; }

        //This is the order in which the fields will be set in the query model Select.
        //This is used when a model needs to sort an enum, as that value will be injected into the model.
        public int? BindOrder { get; set; }

        public bool IsInvertedOrder { get; set; }

        public bool IsAlphanumeric { get; set; }

        public SortableAttribute(string columns, int sortOrder = 0, int bindOrder = -1)
        {
            Columns = columns;
            SortOrder = sortOrder;
            if (bindOrder != -1)
            {
                BindOrder = bindOrder;
            }
        }

        public SortableAttribute(int bindOrder)
        {
            BindOrder = bindOrder;
        }
    }
}
