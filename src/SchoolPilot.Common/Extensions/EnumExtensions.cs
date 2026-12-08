

using SchoolPilot.Common.Attributes;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Helpers;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;

namespace SchoolPilot.Common.Extensions
{
    public static class EnumExtensions
    {
        private static readonly Dictionary<Enum, DescriptionAttribute> EnumDescriptions;

        private static readonly HashSet<Enum> ExcludedEnumsFromDescriptions;

        static EnumExtensions()
        {
            var result = EnumExtensionHelper.GetEnumDescriptions();
            EnumDescriptions = result.Descriptions;
            ExcludedEnumsFromDescriptions = result.ExcludedEnums;
        }

        [DebuggerStepThrough]
        public static string GetDescription<TEnum>(this int value) where TEnum : struct, Enum
        {
            return EnumConverter<TEnum>.FromInt32(value).GetDescription();
        }

        [DebuggerStepThrough]
        public static string GetDescription<TEnum>(this long value) where TEnum : struct, Enum
        {
            return EnumConverter<TEnum>.FromInt64(value).GetDescription();
        }

        [DebuggerStepThrough]
        public static string GetDescription<TEnum>(this TEnum value) where TEnum : struct, Enum
        {
            return value.GetMetadata().Description;
        }

        public static string GetDescriptionOrDefault<TEnum>(this TEnum? value, string defaultDescription = "") where TEnum : struct, Enum
        {
            return value?.GetMetadata().Description ?? defaultDescription;
        }

        [DebuggerStepThrough]
        public static string GetEnumDescription<TEnum>(this TEnum value) where TEnum : Enum
        {
            return value?.GetMetadata().Description;
        }

        public static string GetEnumDescriptionOrEmpty<TEnum>(this TEnum? value) where TEnum : struct, Enum
        {
            return value.HasValue ? value.Value.GetEnumDescription() : "";
        }

        private static DescriptionAttribute GetMetadata<TEnum>(this TEnum value) where TEnum : Enum
        {
            if (!EnumDescriptions.TryGetValue(value, out var metadata))
            {
                var field = value.GetType().GetField(value.ToString());
                var attribute = field?.GetCustomAttributes(typeof(DescriptionAttribute), false)
                                     .FirstOrDefault() as DescriptionAttribute;

                if (attribute != null)
                {
                    metadata = attribute;
                }
                else
                {
                    var description = value.ToString();
                    metadata = new DescriptionAttribute(description != "0" ? description : "");
                }

                if (metadata.Description != ""
                    && metadata.Description != "None"
                    && !ExcludedEnumsFromDescriptions.Contains(value))
                {
                    EnumDescriptions[value] = metadata;
                }
            }

            return metadata;
        }

        public static T CombineFlags<T>(this IEnumerable<T> flags) where T : struct, Enum
        {
            long lValue = 0;
            foreach (T flag in flags)
            {
                long lFlag = Convert.ToInt64(flag);
                lValue |= lFlag;
            }
            return (T)Enum.ToObject(typeof(T), lValue);
        }

        public static IEnumerable<string> GetDescriptionsAsText<TEnum>(this TEnum value) where TEnum : struct, Enum
        {
            return GetFlags(value).Select(GetDescription);
        }

        public static IEnumerable<string> GetDescriptionsAsTextForLongEnum<TEnum>(this TEnum value) where TEnum : struct, Enum
        {
            return GetFlagsFromLongEnums(value).Select(GetDescription);
        }

        public static IEnumerable<EnumValueModel> GetValues<TEnum>()
            where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            var enumType = typeof(TEnum);
            var underlyingType = Enum.GetUnderlyingType(enumType);
            var isInt = underlyingType == typeof(int);

            foreach (TEnum value in Enum.GetValues(enumType))
            {
                var fieldInfo = enumType.GetField(value.ToString());
                if (fieldInfo == null)
                    continue;

                if (fieldInfo.GetCustomAttribute<ExcludeEnumValueAttribute>() != null)
                    continue;

                var descriptionAttr = fieldInfo.GetCustomAttribute<DescriptionAttribute>();
                var name = descriptionAttr?.Description ?? value.ToString();

                yield return new EnumValueModel
                {
                    Name = name,
                    Value = isInt ? (object)Convert.ToInt32(value)
                                  : Convert.ToInt64(value).ToString()
                };
            }
        }
        public static IEnumerable<EnumValueModel> Alphabetize<TEnum>(this IEnumerable<EnumValueModel> values, List<TEnum?> wrapperEnums) where TEnum : struct, Enum
        {
            var alphabetizeList = new List<EnumValueModel>();
            var enumValueModels = values.OrderBy(x => x.Name).ToList();

            EnumValueModel startEnumValue = null;
            if (wrapperEnums != null && wrapperEnums[0].HasValue)
            {
                var startItem = GetDescription((TEnum)wrapperEnums[0]);
                startEnumValue = enumValueModels.FirstOrDefault(x => x.Name == startItem);
            }

            EnumValueModel endEnumValue = null;
            if (wrapperEnums != null && wrapperEnums[1].HasValue)
            {
                var endItem = GetDescription((TEnum)wrapperEnums[1]);
                endEnumValue = enumValueModels.FirstOrDefault(x => x.Name == endItem);
            }

            if (startEnumValue != null)
            {
                alphabetizeList.Add(startEnumValue);
            }

            foreach (var enumValueModel in enumValueModels)
            {
                if (startEnumValue != null && startEnumValue.Name == enumValueModel.Name)
                {
                    continue;
                }

                if (endEnumValue != null && endEnumValue.Name == enumValueModel.Name)
                {
                    continue;
                }

                alphabetizeList.Add(enumValueModel);
            }

            if (endEnumValue != null)
            {
                alphabetizeList.Add(endEnumValue);
            }

            return alphabetizeList;
        }

        public static IEnumerable<TEnum> GetFlags<TEnum>(TEnum input) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return FindFlags(EnumConverter<TEnum>.ToInt32(input)).Cast<TEnum>();
        }

        [DebuggerStepThrough]
        public static IEnumerable<TEnum> GetFlagsFromLongEnums<TEnum>(TEnum input) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return FindFlags(EnumConverter<TEnum>.ToLong(input)).Cast<TEnum>();
        }

        [DebuggerStepThrough]
        public static IEnumerable<int> GetIntFlags<TEnum>(this TEnum input) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return FindFlags(EnumConverter<TEnum>.ToInt32(input));
        }

        [DebuggerStepThrough]
        public static IEnumerable<long> GetLongFlags<TEnum>(this TEnum input) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return FindFlags(EnumConverter<TEnum>.ToLong(input));
        }

        [DebuggerStepThrough]
        public static IEnumerable<string> GetLongFlagsAsString<TEnum>(this TEnum input) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return FindFlags(EnumConverter<TEnum>.ToLong(input)).Select(s => s.ToString()).IsNullOrEmpty() ?
                new[] { "0" } : FindFlags(EnumConverter<TEnum>.ToLong(input)).Select(s => s.ToString());
        }

        public static bool ContainsFlag<TEnum>(this TEnum combined, TEnum flag) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            var combinedInt = EnumConverter<TEnum>.ToInt32(combined);
            var flagInt = EnumConverter<TEnum>.ToInt32(flag);
            return (combinedInt & flagInt) == flagInt;
        }

        public static bool ContainsLongFlag<TEnum>(this TEnum combined, TEnum flag) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            var combinedLong = EnumConverter<TEnum>.ToLong(combined);
            var flagLong = EnumConverter<TEnum>.ToLong(flag);
            return (combinedLong & flagLong) == flagLong;
        }

        public static bool IsAlone<TEnum>(this TEnum input) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            var value = EnumConverter<TEnum>.ToInt32(input);
            return IsPowerOfTwo(value);
        }

        private static bool IsPowerOfTwo(int x)
        {
            return (x != 0) && ((x & (x - 1)) == 0);
        }

        public static IEnumerable<int> FindFlags(int flags)
        {
            for (int shift = 0, potentialFlag = 1;
                potentialFlag <= flags && shift < 31;
                shift += 1, potentialFlag = 1 << shift)
            {
                if ((flags & potentialFlag) == potentialFlag)
                {
                    yield return potentialFlag;
                }
            }
        }

        public static IEnumerable<long> FindFlags(long flags)
        {
            var potentialFlag = 1L;
            for (var shift = 0;
                potentialFlag <= flags && shift < 63;
                shift += 1, potentialFlag = 1L << shift)
            {
                if ((flags & potentialFlag) == potentialFlag)
                {
                    yield return potentialFlag;
                }
            }
        }

        public static TEnum Max<TEnum>(TEnum input, TEnum other) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return EnumConverter<TEnum>.FromInt32((Math.Max(EnumConverter<TEnum>.ToInt32(input), EnumConverter<TEnum>.ToInt32(other))));
        }

        public static string GetNumericString<TEnum>(this TEnum source) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return EnumConverter<TEnum>.ToInt32(source).ToString();
        }

        public static string GetNumericStringOrDefault<TEnum>(this TEnum? source, TEnum defaultValue) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return EnumConverter<TEnum>.ToInt32(source ?? defaultValue).ToString();
        }

        public static RepeatOnDay ToRepeatEnum(this DayOfWeek target)
        {
            return (RepeatOnDay)Math.Pow(2, (int)target);
        }

        public static TEnumFlagged ToFlaggedEnum<TEnum, TEnumFlagged>(this TEnum target, bool adjustEnum = false)
            where TEnum : struct, Enum
            where TEnumFlagged : struct, Enum
        {
            var targetIntValue = EnumConverter<TEnum>.ToInt32(target);

            if (targetIntValue == 0 && Enum.IsDefined(typeof(TEnumFlagged), 0))
            {
                return EnumConverter<TEnumFlagged>.FromInt32(0);
            }

            if (adjustEnum)
            {
                targetIntValue--;
            }

            var pow = (int)Math.Pow(2, targetIntValue);
            return EnumConverter<TEnumFlagged>.FromInt32(pow);
        }

        public static Expression<Func<TSource, int>> DescriptionOrder<TSource, TEnum>(this Expression<Func<TSource, TEnum>> source)
            where TEnum : struct, Enum
        {
            var enumType = typeof(TEnum);
            if (!enumType.IsEnum)
            {
                throw new InvalidOperationException();
            }

            var body = ((TEnum[])Enum.GetValues(enumType))
                .OrderBy(value => value.GetDescription())
                .Select((value, ordinal) => new
                {
                    value,
                    ordinal
                })
                .Reverse()
                .Aggregate((Expression)null, (next, item) => next == null
                    ? (Expression)
                    Expression.Constant(item.ordinal)
                    : Expression.Condition(
                        Expression.Equal(source.Body, Expression.Constant(item.value)),
                        Expression.Constant(item.ordinal),
                        next));

            return Expression.Lambda<Func<TSource, int>>(body, "enumOrder", source.Parameters);
        }

        public static Expression<Func<TSource, int>> DescriptionOrder<TSource, TEnum>(this Expression<Func<TSource, TEnum?>> source)
            where TEnum : struct, Enum
        {
            var enumType = typeof(TEnum);
            if (!enumType.IsEnum)
            {
                throw new InvalidOperationException();
            }

            var values = ((TEnum[])Enum.GetValues(enumType))
                .OrderBy(value => value.GetDescription())
                .Select((value, ordinal) => new
                {
                    value = (TEnum?)value,
                    ordinal = ordinal + 1       
                })
                .ToList();

            values.Reverse();

            values.Add(new
            {
                value = (TEnum?)null,
                ordinal = 0
            });

            var body = values
                .Aggregate((Expression)null, (next, item) => next == null
                    ? (Expression)
                    Expression.Constant(item.ordinal)
                    : Expression.Condition(
                        Expression.Equal(source.Body, Expression.Constant(item.value, typeof(TEnum?))),
                        Expression.Constant(item.ordinal),
                        next));

            return Expression.Lambda<Func<TSource, int>>(body, "enumOrder", source.Parameters);
        }

        public static Expression<Func<TSource, int>> DescriptionFlaggedOrder<TSource, TEnum>(this Expression<Func<TSource, TEnum>> source)
            where TEnum : struct, Enum
        {
            var enumType = typeof(TEnum);
            if (!enumType.IsEnum)
            {
                throw new InvalidOperationException();
            }

            var underlyingEnumType = enumType.GetEnumUnderlyingType();
            var body = GetAllEnums<TEnum>()
                .OrderBy(value => underlyingEnumType == typeof(long) ? value.ConcatenateFlaggedLongEnum() : value.ConcatenateFlaggedEnum())
                .Select((value, ordinal) => new
                {
                    value,
                    ordinal
                })
                .Reverse()
                .Aggregate((Expression)null, (next, item) => next == null
                   ? (Expression)
                   Expression.Constant(item.ordinal)
                   : Expression.Condition(
                       Expression.Equal(source.Body, Expression.Constant(item.value)),
                       Expression.Constant(item.ordinal),
                       next));

            return Expression.Lambda<Func<TSource, int>>(body, source.Parameters[0]);
        }

        public static Expression<Func<TSource, int>> DescriptionFlaggedOrder<TSource, TEnum>(this Expression<Func<TSource, TEnum?>> source)
            where TEnum : struct, Enum
        {
            var enumType = typeof(TEnum);
            if (!enumType.IsEnum)
            {
                throw new InvalidOperationException();
            }

            var underlyingEnumType = enumType.GetEnumUnderlyingType();
            var values = GetAllEnums<TEnum>()
                .OrderBy(value => underlyingEnumType == typeof(long) ? value.ConcatenateFlaggedLongEnum() : value.ConcatenateFlaggedEnum())
                .Select((value, ordinal) => new
                {
                    value = (TEnum?)value,
                    ordinal = ordinal + 1       
                })
                .Reverse()
                .ToList();

            values.Add(new
            {
                value = (TEnum?)null,
                ordinal = 0
            });

            var body = values.Aggregate((Expression)null, (next, item) => next == null
               ? (Expression)
               Expression.Constant(item.ordinal)
               : Expression.Condition(
                   Expression.Equal(source.Body, Expression.Constant(item.value, typeof(TEnum?))),
                   Expression.Constant(item.ordinal),
                   next));

            return Expression.Lambda<Func<TSource, int>>(body, source.Parameters[0]);
        }

        public static Expression EnumDescriptionOrder<T>(Type propertyType, Type underlyingType, MemberExpression memberExpression, bool isFlagged, bool isNullable)
        {
            if (!underlyingType.IsEnum)
            {
                throw new InvalidOperationException();
            }

            var values = Enum.GetValues(underlyingType).Cast<object>().ToList();
            var expressionType = typeof(T);
            Expression body;

            if (isFlagged)
            {
                var zeroFlag = Enum.Parse(underlyingType, "0");
                var zeroConstant = Expression.Constant(Convert.ChangeType(0, expressionType));

                var orderedValues = values
                    .Where(w => zeroFlag.ToString() != w.ToString())
                    .OrderByDescending(o => ((Enum)o).GetEnumDescription())
                    .Select((value, ordinal) => new
                    {
                        typedValue = Convert.ChangeType(value, expressionType),
                        value = expressionType == typeof(long) ? Convert.ToInt64(value) : Convert.ToInt32(value),
                        orderedFlagValue = Convert.ChangeType(Math.Pow(2, ordinal), expressionType)
                    })
                    .ToList();

                Expression aggregateExpression = null;
                for (var j = orderedValues.Count - 1; j >= 0; j--)
                {
                    var currentOrderedFlag = orderedValues[j];
                    dynamic lowerFlagsValue = expressionType == typeof(long) ? 0L : 0;

                    for (var k = j - 1; k >= 0; k--)
                    {
                        var lowerFlag = orderedValues[k];
                        lowerFlagsValue += lowerFlag.value;
                    }

                    var typedMemberExpression = Expression.Convert(memberExpression, expressionType);

                    var currentActualFlagConstant = Expression.Constant(currentOrderedFlag.typedValue, expressionType);
                    var hasCurrentFlagExpression = Expression.And(currentActualFlagConstant, typedMemberExpression);

                    var lowerFlagsConstant = Expression.Constant(Convert.ChangeType(Enum.Parse(underlyingType, lowerFlagsValue.ToString()), expressionType), expressionType);
                    var hasLowerFlagsExpression = Expression.And(lowerFlagsConstant, typedMemberExpression);

                    var orderedExpression =

                        Expression.Condition(Expression.Equal(hasCurrentFlagExpression, zeroConstant),

                            Expression.Condition(Expression.Equal(hasLowerFlagsExpression, zeroConstant),

                                zeroConstant,

                                Expression.Constant(currentOrderedFlag.orderedFlagValue)
                            ),

                            Expression.Constant(Convert.ChangeType(1, expressionType))
                        );

                    if (aggregateExpression == null)
                    {
                        aggregateExpression = orderedExpression;
                    }
                    else
                    {
                        aggregateExpression = Expression.Add(aggregateExpression, orderedExpression);
                    }
                }

                if (aggregateExpression == null)
                {
                    return memberExpression;
                }

                if (isNullable)
                {
                    aggregateExpression =
                        Expression.Condition(Expression.Equal(Expression.Constant(null, propertyType), memberExpression),
                            zeroConstant,
                            aggregateExpression);
                }

                body = aggregateExpression;
            }
            else
            {
                var orderedValues = values
                    .OrderBy(value => ((Enum)value).GetEnumDescription())
                    .Select((value, ordinal) => new
                    {
                        value = Convert.ChangeType(value, underlyingType),
                        ordinal = Convert.ChangeType(ordinal + 1, expressionType)        
                    })
                    .Reverse()
                    .ToList();

                if (isNullable)
                {
                    orderedValues.Add(new
                    {
                        value = (object)null,
                        ordinal = Convert.ChangeType(0, expressionType)
                    });
                }

                body = orderedValues.Aggregate((Expression)null, (next, item) => next == null
                   ? (Expression)
                   Expression.Constant(Convert.ChangeType(item.ordinal, expressionType))
                   : Expression.Condition(
                       Expression.Equal(memberExpression, Expression.Constant(item.value, propertyType)),
                       Expression.Constant(Convert.ChangeType(item.ordinal, expressionType)),
                       next));
            }

            return body;
        }


        public static TAttribute GetAttribute<TEnum, TAttribute>(this TEnum value)
            where TEnum : struct, Enum
            where TAttribute : Attribute
        {
            return typeof(TEnum).GetField(value.ToString()).GetCustomAttribute<TAttribute>();
        }

        public static string ConcatenateFlaggedEnum<TEnum>(this TEnum input, string separator = ", ")
            where TEnum : struct, Enum
        {
            var flags = input.GetIntFlags().Select(f => ((TEnum)Enum.Parse(typeof(TEnum), f.ToString())).GetDescription())
                .OrderBy(o => o)
                .ToList();

            return string.Join(separator, flags);
        }

        public static string ConcatenateFlaggedLongEnum<TEnum>(this TEnum input, string separator = ", ")
            where TEnum : struct, Enum
        {
            var flags = input.GetLongFlags().Select(f => ((TEnum)Enum.Parse(typeof(TEnum), f.ToString())).GetDescription())
                .OrderBy(o => o)
                .ToList();

            return string.Join(separator, flags);
        }

        private static List<T> GetAllEnums<T>()
            where T : Enum
        {
            var values = Enum.GetValues(typeof(T)).Cast<int>().ToArray();

            if (!typeof(T).GetCustomAttributes(typeof(FlagsAttribute), false).Any())
            {
                return values.Cast<T>().ToList();
            }

            var valuesInverted = values.Select(v => ~v).ToArray();
            var max = 0;
            for (var i = 0; i < values.Length; i++)
            {
                max |= values[i];
            }

            var result = new List<T>();
            for (var i = 0; i <= max; i++)
            {
                var unaccountedBits = i;
                for (var j = 0; j < valuesInverted.Length; j++)
                {
                    unaccountedBits &= valuesInverted[j];
                    if (unaccountedBits == 0)
                    {
                        result.Add((T)(object)i);
                        break;
                    }
                }
            }

            try
            {
                if (string.IsNullOrEmpty(Enum.GetName(typeof(T), (T)(object)0)))
                {
                    result.Remove((T)(object)0);
                }
            }
            catch
            {
                result.Remove((T)(object)0);
            }

            return result;
        }

        public static TEnum Parse<TEnum>(string target) where TEnum : struct, Enum
        {
            Enum.TryParse(target, out TEnum result);
            return result;
        }

        public static TEnum ParseDescription<TEnum>(string description, bool caseSensitive = true) where TEnum : struct, Enum
        {
            var values = Enum.GetValues(typeof(TEnum));
            if (caseSensitive)
            {
                foreach (var item in values)
                {
                    if (((TEnum)item).GetDescription().Equals(description))
                    {
                        return (TEnum)item;
                    }
                }
            }
            else
            {
                var descriptionLower = description.ToLower();
                foreach (var item in values)
                {
                    if (((TEnum)item).GetDescription().ToLower().Equals(descriptionLower))
                    {
                        return (TEnum)item;
                    }
                }
            }
            throw new ArgumentOutOfRangeException();
        }

        public static TEnum ChangeFlagState<TEnum>(this TEnum value, bool state, TEnum flag) where TEnum : struct, Enum
        {
            var enumBaseValue = EnumConverter<TEnum>.ToInt32(value);
            var bitToChange = EnumConverter<TEnum>.ToInt32(flag);
            if (state)
            {
                enumBaseValue |= bitToChange;
            }
            else
            {
                enumBaseValue &= ~bitToChange;
            }
            return EnumConverter<TEnum>.FromInt32(enumBaseValue);
        }

        public static string GetFlaggedDescription(this Enum enumValue, Type enumType)
        {
            var enumValues = Enum.GetValues(enumType).Cast<Enum>()
                .Where(w => enumValue.HasFlag(w)).ToList();

            if (enumValues.Count > 1)
            {
                var enumDefault = (Enum)Activator.CreateInstance(enumType);
                enumValues.Remove(enumDefault);
            }

            return string.Join(", ", enumValues.Select(s => s.GetEnumDescription()));
        }

        public class EnumValueModel
        {
            public string Name { get; set; }

            public object Value { get; set; }
        }

        public static string GetName<TEnum>(this TEnum value) where TEnum : struct, Enum
        {
            return Enum.GetName(typeof(TEnum), value);
        }

        public static List<TAttribute> GetMultiAttributes<TEnum, TAttribute>() 
            where TEnum : struct, Enum 
            where TAttribute : Attribute
        {
            var customAttributes = new List<TAttribute>();

            var values = Enum.GetValues(typeof(TEnum)).Cast<TEnum>();

            foreach (var value in values)
            {
                var field = typeof(TEnum).GetField(value.GetName());

                if (field != null)
                {
                    customAttributes.AddRange(field.GetCustomAttributes<TAttribute>().ToList());
                }
            }

            return customAttributes;
        }


        public static bool TryParse(Type enumType, string stringValue, out object enumValue)
        {
            try
            {
                enumValue = Enum.Parse(enumType, stringValue);
                return true;
            }
            catch (Exception)
            {
                enumValue = null;
                return false;
            }
        }

    }
}

public static class EnumConverter<TEnum> where TEnum : struct, IConvertible
{
    public static readonly Func<int, TEnum> FromInt32 = GenerateMethod<int, TEnum>();
    public static readonly Func<long, TEnum> FromInt64 = GenerateMethod<long, TEnum>();
    public static readonly Func<TEnum, int> ToInt32 = GenerateMethod<TEnum, int>();
    public static readonly Func<TEnum, long> ToLong = GenerateMethod<TEnum, long>();

    private static Func<TFrom, TTo> GenerateMethod<TFrom, TTo>()
    {
        var parameter = Expression.Parameter(typeof(TFrom));
        var convert = Expression.Convert(parameter, typeof(TTo));
        return Expression.Lambda<Func<TFrom, TTo>>(convert, parameter).Compile();
    }
}

