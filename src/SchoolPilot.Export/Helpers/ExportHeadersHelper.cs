

using FastMember;
using SchoolPilot.Common.Cache;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Common.Helpers;
using SchoolPilot.Export.Attributes;
using SchoolPilot.Export.Enums;
using SchoolPilot.Export.Interfaces;
using SchoolPilot.Export.Models;
using System.Reflection;
using System.Text.RegularExpressions;

namespace SchoolPilot.Export.Helpers
{
    public class ExportHeadersHelper
    {
        private static readonly Dictionary<Type, string> ExcelTypeFormats;
        private static readonly Dictionary<Type, string> StringTypeFormats;

        static ExportHeadersHelper()
        {
            ExcelTypeFormats = new Dictionary<Type, string>
            {
                {
                    typeof(bool), "\"Yes\";\"Yes\";\"No\";"
                },
                {
                    typeof(int), "##,##0;[Red]\"(\"#,##0\")\""
                },
                {
                    typeof(int?), "##,##0;[Red]\"(\"#,##0\")\""
                },
                {
                    typeof(DateTime), "mm/dd/yyyy"
                },
                {
                    typeof(DateTime?), "mm/dd/yyyy"
                },
                {
                    typeof(string), ""
                }
            };
            StringTypeFormats = new Dictionary<Type, string>
            {
                {
                    typeof(bool), "\"Yes\";\"Yes\";\"No\";"
                },
                {
                    typeof(int), "#,##0;(#,##0)"
                },
                {
                    typeof(int?), "#,##0;(#,##0)"
                },
                {
                    typeof(DateTime), "MM/dd/yyyy"
                },
                {
                    typeof(DateTime?), "MM/dd/yyyy"
                },
                {
                    typeof(string), ""
                }
            };
        }

        private readonly Dictionary<Type, IColumnHeaderInfo[]> _excelTypeHeaders;
        private readonly Regex _phoneNumberRegex;
        private readonly IEntityAccessorCache _accessorCache;

        public ExportHeadersHelper(IEntityAccessorCache accessorCache, params Type[] reportEntityTypes)
        {
            _accessorCache = accessorCache;
            _excelTypeHeaders = reportEntityTypes
                .ToDictionary(k => k, AddHeaders);

            _phoneNumberRegex = new Regex(@"^(\d{3})(\d{3})(\d{4})(\d{1,5})?$", RegexOptions.Compiled);
        }

        private IColumnHeaderInfo[] AddHeaders(Type type)
        {
            var columnHeaders = new List<IColumnHeaderInfo>();
            var accessor = TypeAccessor.Create(type);

            foreach (var propertyTuple in GetProperties(type))
            {
                var property = propertyTuple.Item2;

                var exportHeaderAttribute = property.GetCustomAttributes(true)
                                                    .OfType<ExportHeaderAttribute>()
                                                    .FirstOrDefault();

                //If the export header was not found then we are dealing with a nested export header, which is used with nested lists inside a row.
                if (exportHeaderAttribute == null)
                {
                    var nestedExportHeaderAttribute = property.GetCustomAttributes(true)
                        .OfType<NestedExportHeaderAttribute>()
                        .First();

                    var nestedHeader = new NestedColumnHeaderInfo(propertyTuple.Item1)
                    {
                        NestedColumns = AddHeaders(nestedExportHeaderAttribute.Type),
                        Accessor = accessor,
                        //Use the max value of int so that nested lists are always at the end of the column headers
                        Index = int.MaxValue
                    };

                    columnHeaders.Add(nestedHeader);
                    continue;
                }

                IColumnHeaderInfo columnHeader;

                switch (exportHeaderAttribute)
                {
                    case DynamicExportHeaderAttribute dynamicExportHeaderAttribute:
                        columnHeader = new DynamicColumnHeaderInfo(propertyTuple.Item1)
                        {
                            FilterPropertyNames = dynamicExportHeaderAttribute.FilterPropertyNames
                        };

                        break;
                    case ConditionalFormatExportHeaderAttribute conditionalFormatExportHeaderAttribute:
                        {
                            var conditionalFormattedColumnHeader = new ConditionalFormattedColumnHeaderInfo(propertyTuple.Item1)
                            {
                                ConditionalStringFormat = conditionalFormatExportHeaderAttribute.ConditionalStringFormat,
                                ConditionalDataFormat = conditionalFormatExportHeaderAttribute.ConditionalDataCellFormat,
                                ConditionPropertyName = conditionalFormatExportHeaderAttribute.ConditionalPropertyName
                            };

                            columnHeader = conditionalFormattedColumnHeader;
                            break;
                        }
                    default:
                        columnHeader = new ColumnHeaderInfo(propertyTuple.Item1);
                        break;
                }

                if (exportHeaderAttribute.FilterType != null)
                {
                    columnHeader.FilterAccessor = _accessorCache.GetOrAdd(exportHeaderAttribute.FilterType);
                }

                columnHeader.Index = exportHeaderAttribute.Index;
                columnHeader.HeaderHorizontalAlignment = HorizontalAlignment.Center;
                columnHeader.DataHorizontalAlignment = GetPropertyHorizontalAlignment(property, exportHeaderAttribute);
                columnHeader.Accessor = accessor;
                columnHeader.PropertyName = propertyTuple.Item1;
                columnHeader.PropertyType = propertyTuple.Item2.PropertyType;
                columnHeader.Converter = GetConverter(property, exportHeaderAttribute);
                columnHeader.Width = GetWidth(property);
                columnHeader.DataFormat = GetPropertyDataFormat(property, exportHeaderAttribute);
                columnHeader.AggregateDataFormats = GetPropertyAggregateDataFormat(property, exportHeaderAttribute);
                columnHeader.StringFormat = GetPropertyStringFormat(property, exportHeaderAttribute);
                columnHeader.Title = exportHeaderAttribute.Header ?? property.Name;
                columnHeader.Aggregate = exportHeaderAttribute.Aggregate;
                columnHeader.VisibilityFilterPropertyName = exportHeaderAttribute.VisibilityFilterPropertyName;
                columnHeader.SubTitle = exportHeaderAttribute.SubTitle;
                columnHeader.AggregateFilterParameters = exportHeaderAttribute.AggregateFilterParameters;
                columnHeader.AggregateGroupParameters = exportHeaderAttribute.AggregateGroupParameters;
                columnHeader.HyperlinkHeader = GetHyperlink(property);

                if (columnHeader.Aggregate.ContainsFlag(AggregateType.Count) && columnHeader.Aggregate.ContainsFlag(AggregateType.Sum))
                {
                    throw new Exception("Cannot have a column be both count and sum.");
                }

                //Generate the accessor for the nested object
                if (type != propertyTuple.Item3)
                {
                    columnHeader.SecondaryAccessor = TypeAccessor.Create(propertyTuple.Item3);
                }

                if (exportHeaderAttribute.DataFormat == ExportDataFormat.Currency)
                {
                    columnHeader.Title += "\n($)";
                }
                columnHeaders.Add(columnHeader);
            }

            return columnHeaders.OrderBy(o => o.Index).ToArray();
        }

        private static IEnumerable<(string, PropertyInfo, Type)> GetProperties(Type type)
        {
            foreach (var prop in type.GetProperties())
            {
                //Check if the property is a nested object, so that we can essentially merge headers from the nested object into the base.
                if (!IsSimple(prop.PropertyType))
                {
                    if (Attribute.IsDefined(prop, typeof(NestedExportHeaderAttribute)))
                    {
                        yield return (prop.Name, prop, type);
                    }
                    else
                    {
                        foreach (var propertyInfo in GetProperties(prop.PropertyType))
                        {
                            yield return (prop.Name + "." + propertyInfo.Item1, propertyInfo.Item2, propertyInfo.Item3);
                        }
                    }
                }
                if (Attribute.IsDefined(prop, typeof(ExportHeaderAttribute)))
                {
                    yield return (prop.Name, prop, type);
                }
            }
        }

        /// <summary>
        /// Checks if a type is not a complex object.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        private static bool IsSimple(Type type)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                // nullable type, check if the nested type is simple.
                return IsSimple(type.GetGenericArguments()[0]);
            }
            return type.IsPrimitive
                   || type.IsEnum
                   || type == typeof(DateTime)
                   || type == typeof(Guid)
                   || type == typeof(string)
                   || type == typeof(decimal);
        }

        private Func<IColumnHeaderInfo, object, object, object> GetConverter(PropertyInfo property, ExportHeaderAttribute exportHeaderAttribute)
        {
            if (exportHeaderAttribute == null)
            {
                return null;
            }

            switch (exportHeaderAttribute.DataFormat)
            {
                case ExportDataFormat.Enum:
                    return (columnHeaderInfo, obj, value) =>
                    {
                        if (value is Enum convertedType)
                        {
                            return convertedType.GetEnumDescription();
                        }
                        return value;
                    };
                case ExportDataFormat.FlaggedEnum:
                    return (columnHeaderInfo, obj, value) =>
                    {
                        if (value is Enum convertedType)
                        {
                            var enumType = convertedType.GetType();
                            return convertedType.GetFlaggedDescription(enumType);
                        }

                        return value;
                    };
                case ExportDataFormat.EnumOrNotAvailable:
                    return (columnHeaderInfo, obj, value) =>
                    {
                        switch (value)
                        {
                            case null:
                            case string stringValue when stringValue == string.Empty:
                                return "N/A";
                            case Enum convertedType:
                                return convertedType.GetEnumDescription();
                            default:
                                return value;
                        }
                    };
                case ExportDataFormat.PropertyType:
                //custom will be treated the same as property type for getting their converter,
                //as it is only likely to be used for dates
                case ExportDataFormat.Custom:
                    if (typeof(bool) == property.PropertyType)
                    {
                        return (columnHeaderInfo, obj, value) => Convert.ToInt32(value);
                    }
                    else if (typeof(DateTime?) == property.PropertyType)
                    {
                        return (columnHeaderInfo, obj, value) =>
                        {
                            if (value is DateTime dateTime && dateTime == DateTime.MinValue)
                            {
                                return null;
                            }
                            return value;
                        };
                    }
                    break;
                case ExportDataFormat.DateOrNotAvailable:
                    return (columnHeaderInfo, obj, value) =>
                    {
                        switch (value)
                        {
                            case null:
                            case DateTime dateTime when dateTime == DateTime.MinValue:
                            case string str when str == string.Empty:
                                return "N/A";
                            default:
                                return value;
                        }
                    };
                case ExportDataFormat.PhoneNumber:
                    return (columnHeaderInfo, obj, value) =>
                    {
                        var convertedValue = (string)value;
                        if (string.IsNullOrEmpty(convertedValue))
                        {
                            return value;
                        }

                        var regexedValue = _phoneNumberRegex.Replace(convertedValue,
                            m => $"({m.Groups[1]}) {m.Groups[2]}-{m.Groups[3]}{(m.Groups[4].Success ? " ext " + m.Groups[4].Value : "")}");

                        return regexedValue;
                    };
                case ExportDataFormat.ZipCode:
                    return (columnHeaderInfo, obj, value) =>
                    {
                        var convertedValue = (string)value;
                        if (convertedValue?.Length > 5)
                        {
                            convertedValue = convertedValue.Insert(5, "-");
                        }
                        return convertedValue;
                    };
                case ExportDataFormat.Country:
                    return (columnHeaderInfo, obj, value) =>
                    {
                        var convertedValue = (string)value;
                        if (convertedValue?.Length == 3)
                        {
                            return Countries.GetCountryName(convertedValue);
                        }
                        return Countries.GetCountryName(Countries.Nigeria);
                    };
            }
            return null;
        }

        private static double GetWidth(PropertyInfo property)
        {
            var widthAttribute = property.GetCustomAttributes(true)
                                                .OfType<WidthAttribute>()
                                                .FirstOrDefault();

            return widthAttribute?.Width ?? 0;
        }

        private static ExportHyperlinkHeaderAttribute GetHyperlink(PropertyInfo property)
        {
            return property.GetCustomAttributes(true)
                .OfType<ExportHyperlinkHeaderAttribute>()
                .FirstOrDefault();
        }

        private static string GetPropertyDataFormat(PropertyInfo property, ExportHeaderAttribute exportHeaderAttribute)
        {
            var format = string.Empty;
            if (exportHeaderAttribute == null)
            {
                return format;
            }

            switch (exportHeaderAttribute.DataFormat)
            {
                case ExportDataFormat.Decimal1:
                    format = @"#,##0.0;[Red](#,##0.0)";
                    break;
                case ExportDataFormat.Decimal2:
                case ExportDataFormat.Currency:
                    format = "#,##0.00;[Red]\"(\"#,##0.00\")\"";
                    break;
                case ExportDataFormat.Decimal3:
                    format = @"#,##0.000;[Red](#,##0.000)";
                    break;
                case ExportDataFormat.Decimal4:
                    format = @"#,##0.0000;[Red](#,##0.0000)";
                    break;
                case ExportDataFormat.GeneralNumber:
                    format = @"General;[Red](General)";
                    break;
                case ExportDataFormat.NoZeroNumber:
                    format = "0;-0;;@";
                    break;
                case ExportDataFormat.Time:
                    format = "h:mm AM/PM";
                    break;
                case ExportDataFormat.DateAndTime:
                    format = "MM/dd/yyyy hh:mm tt";
                    break;
                case ExportDataFormat.ZipCode:
                case ExportDataFormat.PhoneNumber:
                case ExportDataFormat.Enum:
                case ExportDataFormat.EnumOrNotAvailable:
                case ExportDataFormat.FlaggedEnum:
                case ExportDataFormat.Country:
                    break;
                case ExportDataFormat.PropertyType:
                case ExportDataFormat.DateOrNotAvailable:
                    ExcelTypeFormats.TryGetValue(property.PropertyType, out format);
                    break;
                case ExportDataFormat.Custom:
                    if (exportHeaderAttribute is ConditionalFormatExportHeaderAttribute customFormatAttribute)
                    {
                        format = customFormatAttribute.DataCellFormat;
                    }
                    else
                    {
                        throw new InvalidOperationException($"ExportDataFormat.Custom is only allowed to be used with {nameof(ConditionalFormatExportHeaderAttribute)}");
                    }
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            return format;
        }

        /// <summary>
        /// Determines the data format for aggregate values.
        /// This is for cases when rounding should change from what the base column values use. e.g. A general number that is averaged, can now have decimals that should be rounded.
        /// </summary>
        /// <param name="property"></param>
        /// <param name="exportHeaderAttribute"></param>
        /// <returns></returns>
        private static Dictionary<AggregateType, string> GetPropertyAggregateDataFormat(PropertyInfo property, ExportHeaderAttribute exportHeaderAttribute)
        {
            if (exportHeaderAttribute == null || exportHeaderAttribute.Aggregate == AggregateType.None)
            {
                return null;
            }

            var formats = new Dictionary<AggregateType, string>();

            //NOTE: AggregatedQueryExtensions.AddAggregates has similar rounding logic for the UI aggregates

            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            var columnHasDecimals = type == typeof(decimal) || type == typeof(double);
            foreach (var aggregateType in exportHeaderAttribute.Aggregate.GetIntFlags().Select(s => (AggregateType)s))
            {
                string format = null;
                switch (aggregateType)
                {
                    //This will always be a whole number
                    //This could set the format as ExcelTypeFormats[typeof(int)], but Count doesn't usually set any format so it can be left blank
                    case AggregateType.Count:
                        break;

                    //An average on a whole number can result in a decimal, but we only round 1 decimal place since the precision is not needed (and it was requested by Product)
                    //A median on a whole number will either be a whole number or be a half, so 1 decimal place is all that is needed
                    case AggregateType.Average when !columnHasDecimals:
                    case AggregateType.Median when !columnHasDecimals:
                        format = @"#,##0.0;[Red](#,##0.0)";
                        break;

                    //Sum will always keep the precision of the column, so the regular format can be used
                    //Average and Median on decimal columns should keep the precision the column has
                    case AggregateType.Sum:
                    case AggregateType.SumIf:
                    case AggregateType.SumIfByGroup:
                    case AggregateType.Average:
                    case AggregateType.Median:
                        break;

                    default:
                        throw new ArgumentOutOfRangeException();
                }

                if (format == null)
                {
                    continue;
                }

                formats[aggregateType] = format;
            }

            return formats;
        }

        private string GetPropertyStringFormat(PropertyInfo property, ExportHeaderAttribute exportHeaderAttribute)
        {
            var format = string.Empty;
            if (exportHeaderAttribute == null)
            {
                return format;
            }

            switch (exportHeaderAttribute.DataFormat)
            {
                case ExportDataFormat.Decimal1:
                    format = "#,0.0;(#,0.0)";
                    break;
                case ExportDataFormat.Decimal2:
                case ExportDataFormat.Currency:
                    format = "#,0.00#;(#,0.00#)";
                    break;
                case ExportDataFormat.Decimal3:
                    format = "#,0.000;(#,0.000)";
                    break;
                case ExportDataFormat.Decimal4:
                    format = "#,0.0000;(#,0.0000)";
                    break;
                case ExportDataFormat.GeneralNumber:
                    format = "G";
                    break;
                case ExportDataFormat.NoZeroNumber:
                    format = "#";
                    break;
                case ExportDataFormat.Time:
                    format = "h:mm tt";
                    break;
                case ExportDataFormat.DateAndTime:
                    format = "MM/dd/yyyy hh:mm tt";
                    break;
                case ExportDataFormat.ZipCode:
                case ExportDataFormat.PhoneNumber:
                case ExportDataFormat.Enum:
                case ExportDataFormat.EnumOrNotAvailable:
                case ExportDataFormat.FlaggedEnum:
                case ExportDataFormat.Country:
                    break;
                case ExportDataFormat.PropertyType:
                case ExportDataFormat.DateOrNotAvailable:
                    StringTypeFormats.TryGetValue(property.PropertyType, out format);
                    break;
                case ExportDataFormat.Custom:
                    if (exportHeaderAttribute is ConditionalFormatExportHeaderAttribute customFormatAttribute)
                    {
                        format = customFormatAttribute.StringFormat;
                    }
                    else
                    {
                        throw new InvalidOperationException($"ExportDataFormat.Custom is only allowed to be used with {nameof(ConditionalFormatExportHeaderAttribute)}");
                    }
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            return format;
        }

        private static HorizontalAlignment GetPropertyHorizontalAlignment(PropertyInfo property, ExportHeaderAttribute exportHeaderAttribute)
        {
            switch (exportHeaderAttribute.DataFormat)
            {
                case ExportDataFormat.PhoneNumber:
                    return HorizontalAlignment.Right;
                case ExportDataFormat.Enum:
                case ExportDataFormat.EnumOrNotAvailable:
                case ExportDataFormat.FlaggedEnum:
                    return HorizontalAlignment.Left;
                case ExportDataFormat.ZipCode:
                    return HorizontalAlignment.Right;
                default:
                    return property.PropertyType == typeof(string) || property.PropertyType == typeof(bool) ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            }
        }

        public IColumnHeaderInfo[] GetHeaders<TModel>() => _excelTypeHeaders[typeof(TModel)];

        public IColumnHeaderInfo[] GetHeaders(Type t) => _excelTypeHeaders[t];
    }
}
