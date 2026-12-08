

using SchoolPilot.Common.Attributes;
using SchoolPilot.Common.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SchoolPilot.Common.Extensions
{
    public static class SortedRequestExtensions
    {
        public static string FindSortingAndOrder<T>(this ISortedRequest request, bool addUniqueSort = false)
        {
            var resultSortBy = string.Empty;
            string uniqueSort = null;

            var findDefault = string.IsNullOrWhiteSpace(request.SortBy);
            foreach (var propertyInfo in typeof(T).GetProperties())
            {
                var sortable = propertyInfo.GetCustomAttribute<SortableAttribute>();
                if (sortable == null)
                {
                    continue;
                }

                if (addUniqueSort && sortable.IsUnique)
                {
                    if (uniqueSort != null)
                    {
                        throw new ValidationException();
                    }

                    uniqueSort = sortable.Columns;

                    if (resultSortBy != string.Empty)
                    {
                        continue;
                    }
                }

                if (findDefault)
                {
                    if (sortable.IsDefault)
                    {
                        resultSortBy = sortable.Columns;
                        if (!addUniqueSort)
                        {
                            break;
                        }
                    }

                    continue;
                }

                if (propertyInfo.Name.Equals(request.SortBy, StringComparison.OrdinalIgnoreCase))
                {
                    resultSortBy = sortable.Columns;
                    if (!addUniqueSort)
                    {
                        break;
                    }
                }
            }

            if (addUniqueSort)
            {
                if (uniqueSort == null)
                {
                    throw new ValidationException();
                }

                resultSortBy += resultSortBy == string.Empty ? uniqueSort : "," + uniqueSort;
            }

            return string.Join(",", resultSortBy.Split(',').Select(s => s + " " + request.Order));
        }
    }
}
