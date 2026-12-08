using Newtonsoft.Json.Linq;
using NLog;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Infrastructure.Attributes;
using SchoolPilot.Infrastructure.SimpleHelpers;
using SchoolPilot.Common.Extensions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SchoolPilot.Data.Helpers;
using System.Collections;

namespace SchoolPilot.Infrastructure.Helpers
{
    public interface IActivityLogHelper
    {
        List<ActivityLogDetails> GenerateActivityLogDetails<T>(
            Guid activityLogId,
            Guid accountId,
            T oldObject,
            T newObject,
            params KeyValuePair<string, Func<CustomFormattingData<T>, (string DisplayName, string NewValue, string OldValue)?>>[] customFormattings)
            where T : class;
    }

    public class ActivityLogHelper : IActivityLogHelper
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyDetails>> ClassPropertiesTypeMappings = new();

        public List<ActivityLogDetails> GenerateActivityLogDetails<T>(
            Guid activityLogId,
            Guid accountId,
            T oldObject,
            T newObject,
            params KeyValuePair<string, Func<CustomFormattingData<T>, (string DisplayName, string NewValue, string OldValue)?>>[] customFormattings)
            where T : class
        {
            try
            {
                var propertiesTypeMapping = GetOrAddPropertiesTypeMapping<T>();
                var activityLogDetailsList = new List<ActivityLogDetails>();
                var dataChanges = ObjectDiffPatch.GenerateDiff(oldObject, newObject);

                if (dataChanges.AreEqual)
                {
                    Logger.Info("No changes detected between old and new objects.");
                    return activityLogDetailsList;
                }

                var fieldChanges = new List<ActivityLogDetailsInfo>();
                if (newObject != null)
                {
                    var oldValues = dataChanges.OldValues?.Properties()?.ToDictionary(k => k.Name, v => v.Value) ?? new Dictionary<string, JToken>();
                    fieldChanges = dataChanges.NewValues.Properties()
                        .Select(s => new ActivityLogDetailsInfo
                        {
                            Name = s.Name,
                            Key = s.Name,
                            ParentId = activityLogId,
                            ParentNewObject = newObject,
                            ParentOldObject = oldObject,
                            NewValue = s.Value,
                            OldValue = oldValues.TryGetValue(s.Name, out var oldToken) ? oldToken : null
                        })
                        .ToList();
                }
                else
                {
                    fieldChanges = dataChanges.OldValues.Properties()
                        .Select(s => new ActivityLogDetailsInfo
                        {
                            Name = s.Name,
                            Key = s.Name,
                            ParentId = activityLogId,
                            ParentNewObject = null,
                            ParentOldObject = oldObject,
                            OldValue = s.Value
                        })
                        .ToList();
                }

                while (fieldChanges.Any())
                {
                    var fieldChange = fieldChanges.First();
                    fieldChanges.RemoveAt(0);

                    if (!propertiesTypeMapping.TryGetValue(fieldChange.Key, out var propertyInformation))
                    {
                        Logger.Warn($"Property {fieldChange.Key} not found in type mapping for {typeof(T).Name}. Skipping.");
                        continue;
                    }

                    var activityLogDetails = new ActivityLogDetails
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = accountId,
                        ActivityLogId = activityLogId,
                        EntryType = fieldChange.IsListElement ? EntryType.Field | EntryType.List : EntryType.Field,
                        ParentId = fieldChange.ParentId,
                        SubEntityType = propertyInformation.Attribute?.SubEntityType
                    };

                    if (propertyInformation.Attribute?.IsHidden ?? false)
                    {
                        activityLogDetails.EntryType |= EntryType.Hidden;
                    }

                    var displayName = propertyInformation.Attribute?.DisplayName ?? fieldChange.Name;
                    if (fieldChange.IsListElement)
                    {
                        displayName += $" #{fieldChange.Name}";
                    }

                    string newValueString = null;
                    string oldValueString = null;
                    var propertyType = propertyInformation.Info.PropertyType;

                    if (fieldChange.NewValue is JObject || fieldChange.OldValue is JObject)
                    {
                        var prefix = fieldChange.Key + ".";
                        var thisNewObject = fieldChange.IsListElement
                            ? fieldChange.ParentNewObject
                            : fieldChange.ParentNewObject == null
                                ? null
                                : propertyInformation.Info.GetValue(fieldChange.ParentNewObject);
                        var thisOldObject = fieldChange.IsListElement
                            ? fieldChange.ParentOldObject
                            : fieldChange.ParentOldObject == null
                                ? null
                                : propertyInformation.Info.GetValue(fieldChange.ParentOldObject);

                        if ((propertyType.GetInterfaces().Contains(typeof(ICollection)) || propertyType.IsArray) && !fieldChange.IsListElement)
                        {
                            activityLogDetails.EntryType = EntryType.List;
                            activityLogDetails.ActionType = ActionType.Updated;

                            var thisNewObjectList = (IList?)thisNewObject;
                            var thisOldObjectList = (IList?)thisOldObject;
                            var newSubProperties = (fieldChange.NewValue as JObject)?.Properties().ToList() ?? new List<JProperty>();
                            var oldSubProperties = (fieldChange.OldValue as JObject)?.Properties().ToList() ?? new List<JProperty>();

                            var newListCount = newSubProperties.FirstOrDefault(f => f.Name == ObjectDiffPatch.PREFIX_ARRAY_SIZE);
                            var oldListCount = oldSubProperties.FirstOrDefault(f => f.Name == ObjectDiffPatch.PREFIX_ARRAY_SIZE);
                            newSubProperties.Remove(newListCount);
                            oldSubProperties.Remove(oldListCount);

                            newValueString = newListCount?.Value?.ToString() ?? "0";
                            oldValueString = oldListCount?.Value?.ToString() ?? "0";

                            var listFieldChanges = new List<ActivityLogDetailsInfo>();
                            foreach (var newSubProperty in newSubProperties)
                            {
                                var oldSubProperty = oldSubProperties.FirstOrDefault(f => f.Name == newSubProperty.Name);
                                oldSubProperties.Remove(oldSubProperty);
                                var index = int.Parse(newSubProperty.Name);
                                listFieldChanges.Add(new ActivityLogDetailsInfo
                                {
                                    Name = $"{index + 1}",
                                    Key = fieldChange.Key,
                                    ParentId = activityLogDetails.Id,
                                    ParentNewObject = thisNewObjectList?[index],
                                    ParentOldObject = oldSubProperty != null ? thisOldObjectList?[index] : null,
                                    NewValue = newSubProperty.Value,
                                    OldValue = oldSubProperty?.Value,
                                    IsListElement = true
                                });
                            }

                            foreach (var oldSubProperty in oldSubProperties)
                            {
                                var index = int.Parse(oldSubProperty.Name);
                                listFieldChanges.Add(new ActivityLogDetailsInfo
                                {
                                    Name = $"{index + 1}",
                                    Key = fieldChange.Key,
                                    ParentId = activityLogDetails.Id,
                                    ParentNewObject = null,
                                    ParentOldObject = thisOldObjectList?[index],
                                    NewValue = null,
                                    OldValue = oldSubProperty.Value,
                                    IsListElement = true
                                });
                            }

                            fieldChanges.AddRange(listFieldChanges);
                        }
                        else if (propertyType.IsClass && propertyType != typeof(string))
                        {
                            activityLogDetails.EntryType = fieldChange.IsListElement ? EntryType.SubEntity | EntryType.List : EntryType.SubEntity;

                            var newSubProperties = (fieldChange.NewValue as JObject)?.Properties().ToList() ?? new List<JProperty>();
                            var oldSubProperties = (fieldChange.OldValue as JObject)?.Properties().ToList() ?? new List<JProperty>();

                            var subEntityIdValue = newSubProperties.FirstOrDefault(f => f.Name == "Id")?.Value?.ToString()
                                ?? oldSubProperties.FirstOrDefault(f => f.Name == "Id")?.Value?.ToString()
                                ?? (thisNewObject ?? thisOldObject)?.GetType().GetProperty("Id")?.GetValue(thisNewObject ?? thisOldObject)?.ToString();

                            if (Guid.TryParse(subEntityIdValue, out var subEntityId))
                            {
                                activityLogDetails.SubEntityId = subEntityId;
                            }

                            newSubProperties = newSubProperties.Where(w => w.Name != "Id").ToList();
                            oldSubProperties = oldSubProperties.Where(w => w.Name != "Id").ToList();

                            if (!newSubProperties.Any() && !oldSubProperties.Any())
                            {
                                continue;
                            }

                            if (propertyInformation.Attribute?.IsSingleField ?? false)
                            {
                                activityLogDetails.EntryType |= EntryType.Field;
                                if (newSubProperties.Any())
                                {
                                    var singleField = newSubProperties.First();
                                    fieldChange.Key = prefix + singleField.Name;
                                    fieldChange.NewValue = singleField.Value;
                                }
                                if (oldSubProperties.Any())
                                {
                                    var singleField = oldSubProperties.First();
                                    fieldChange.Key = prefix + singleField.Name;
                                    fieldChange.OldValue = singleField.Value;
                                }

                                if (!propertiesTypeMapping.TryGetValue(fieldChange.Key, out propertyInformation))
                                {
                                    Logger.Warn($"Sub-property {fieldChange.Key} not found in type mapping. Skipping.");
                                    continue;
                                }
                            }
                            else
                            {
                                var subFieldChanges = new List<ActivityLogDetailsInfo>();
                                if (newSubProperties.Any())
                                {
                                    var hasChange = oldSubProperties.Any(f => !f.Value.IsNullOrEmpty());
                                    activityLogDetails.ActionType = hasChange ? ActionType.Updated : ActionType.Added;

                                    foreach (var newSubProperty in newSubProperties)
                                    {
                                        var oldValue = oldSubProperties.FirstOrDefault(f => f.Name == newSubProperty.Name)?.Value;
                                        subFieldChanges.Add(new ActivityLogDetailsInfo
                                        {
                                            Name = newSubProperty.Name,
                                            Key = prefix + newSubProperty.Name,
                                            ParentId = activityLogDetails.Id,
                                            ParentNewObject = thisNewObject,
                                            ParentOldObject = thisOldObject,
                                            NewValue = newSubProperty.Value,
                                            OldValue = oldValue
                                        });
                                    }
                                }
                                else
                                {
                                    activityLogDetails.ActionType = ActionType.Removed;
                                    foreach (var oldSubProperty in oldSubProperties)
                                    {
                                        subFieldChanges.Add(new ActivityLogDetailsInfo
                                        {
                                            Name = oldSubProperty.Name,
                                            Key = prefix + oldSubProperty.Name,
                                            ParentId = activityLogDetails.Id,
                                            ParentNewObject = thisNewObject,
                                            ParentOldObject = thisOldObject,
                                            NewValue = null,
                                            OldValue = oldSubProperty.Value
                                        });
                                    }
                                }

                                fieldChanges.AddRange(subFieldChanges);
                            }
                        }
                        else
                        {
                            Logger.Warn($"{typeof(T).Name} {fieldChange.Key} is an object but not a class or list. Skipping.");
                            continue;
                        }
                    }

                    if (!activityLogDetails.EntryType.ContainsFlag(EntryType.Field))
                    {
                        if (activityLogDetails.ActionType == default)
                        {
                            activityLogDetails.ActionType = newObject != null ? ActionType.Added : ActionType.Removed;
                        }

                        switch (activityLogDetails.ActionType)
                        {
                            case ActionType.Added:
                                newValueString = "Added";
                                oldValueString = "none";
                                break;
                            case ActionType.Removed:
                                newValueString = "none";
                                oldValueString = "Removed";
                                break;
                            case ActionType.Updated:
                                newValueString = "Updated";
                                oldValueString = "Updated";
                                break;
                        }
                    }

                    if (activityLogDetails.EntryType.ContainsFlag(EntryType.Field))
                    {
                        newValueString = fieldChange.NewValue?.ToString();
                        oldValueString = fieldChange.OldValue?.ToString();

                        if (string.IsNullOrEmpty(newValueString) && string.IsNullOrEmpty(oldValueString))
                        {
                            continue;
                        }

                        var matchingCustomFormatting = customFormattings.FirstOrDefault(f => f.Key == fieldChange.Key);
                        if (!string.IsNullOrEmpty(matchingCustomFormatting.Key))
                        {
                            var customResults = matchingCustomFormatting.Value(new CustomFormattingData<T>
                            {
                                OldValue = oldValueString,
                                NewValue = newValueString,
                                NewObject = newObject,
                                OldObject = oldObject
                            });

                            if (!customResults.HasValue)
                            {
                                continue;
                            }

                            displayName = customResults.Value.DisplayName ?? displayName;
                            newValueString = customResults.Value.NewValue ?? newValueString;
                            oldValueString = customResults.Value.OldValue ?? oldValueString;
                        }
                        else
                        {
                            var underlyingType = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
                            if (underlyingType.IsEnum)
                            {
                                if (underlyingType.GetCustomAttributes<FlagsAttribute>().Any())
                                {
                                    activityLogDetails.EntryType |= EntryType.FlaggedEnum;
                                    if (!string.IsNullOrEmpty(newValueString) && Enum.TryParse(underlyingType, newValueString, out var newEnumValue))
                                    {
                                        newValueString = ((Enum)newEnumValue).GetFlaggedDescription(underlyingType);
                                    }
                                    if (!string.IsNullOrEmpty(oldValueString) && Enum.TryParse(underlyingType, oldValueString, out var oldEnumValue))
                                    {
                                        oldValueString = ((Enum)oldEnumValue).GetFlaggedDescription(underlyingType);
                                    }
                                }
                                else
                                {
                                    if (!string.IsNullOrEmpty(newValueString) && Enum.TryParse(underlyingType, newValueString, out var newEnumValue))
                                    {
                                        newValueString = ((Enum)newEnumValue).GetEnumDescription();
                                    }
                                    if (!string.IsNullOrEmpty(oldValueString) && Enum.TryParse(underlyingType, oldValueString, out var oldEnumValue))
                                    {
                                        oldValueString = ((Enum)oldEnumValue).GetEnumDescription();
                                    }
                                }
                            }
                            else if (underlyingType == typeof(bool))
                            {
                                newValueString = newValueString == "True" ? "Yes" : newValueString == "False" ? "No" : newValueString;
                                oldValueString = oldValueString == "True" ? "Yes" : oldValueString == "False" ? "No" : oldValueString;
                            }
                            else if (underlyingType == typeof(DateTime))
                            {
                                if (!string.IsNullOrEmpty(newValueString) && DateTime.TryParse(newValueString, out var newDate))
                                {
                                    newValueString = newDate.ToString("d");
                                }
                                if (!string.IsNullOrEmpty(oldValueString) && DateTime.TryParse(oldValueString, out var oldDate))
                                {
                                    oldValueString = oldDate.ToString("d");
                                }
                            }
                            else if (underlyingType == typeof(TimeSpan))
                            {
                                if (!string.IsNullOrEmpty(newValueString) && TimeSpan.TryParse(newValueString, out var newTime))
                                {
                                    newValueString = DateTime.Today.Add(newTime).ToString("hh:mm tt");
                                }
                                if (!string.IsNullOrEmpty(oldValueString) && TimeSpan.TryParse(oldValueString, out var oldTime))
                                {
                                    oldValueString = DateTime.Today.Add(oldTime).ToString("hh:mm tt");
                                }
                            }
                            else if (underlyingType == typeof(Guid))
                            {
                                continue;
                            }
                        }

                        newValueString ??= propertyInformation.Attribute?.NullDefaultValue ?? "none";
                        oldValueString ??= propertyInformation.Attribute?.NullDefaultValue ?? "none";

                        activityLogDetails.ActionType = !string.IsNullOrEmpty(oldValueString) && !string.IsNullOrEmpty(newValueString) ? ActionType.Updated :
                            !string.IsNullOrEmpty(newValueString) ? ActionType.Added : ActionType.Removed;
                    }

                    activityLogDetails.PropertyDisplayName = displayName;
                    activityLogDetails.NewValue = newValueString;
                    activityLogDetails.OldValue = oldValueString;
                    activityLogDetailsList.Add(activityLogDetails);
                }

                return activityLogDetailsList;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Failed to generate activity log details for {typeof(T).Name}");
                throw new InvalidOperationException("Failed to generate activity log details.", ex);
            }
        }

        private static Dictionary<string, PropertyDetails> GetOrAddPropertiesTypeMapping<T>() where T : class
        {
            var type = typeof(T);
            if (ClassPropertiesTypeMappings.TryGetValue(type, out var propertyMappings))
            {
                return propertyMappings;
            }

            var mapping = new List<(string Name, PropertyDetails PropertyDetails)>();
            var processedTypes = new HashSet<Type>();
            var propertiesToProcess = new Queue<(Type Type, string Prefix)>();
            propertiesToProcess.Enqueue((type, string.Empty));

            while (propertiesToProcess.Any())
            {
                var (currentType, prefix) = propertiesToProcess.Dequeue();

                if (!processedTypes.Add(currentType))
                {
                    continue;            
                }

                var properties = currentType.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .Select(s => (
                        Name: string.IsNullOrEmpty(prefix) ? s.Name : $"{prefix}{s.Name}",
                        PropertyDetails: new PropertyDetails
                        {
                            Info = s,
                            Attribute = s.GetCustomAttribute<ActivityLogDetailsAttribute>() ?? new ActivityLogDetailsAttribute
                            {
                                IsSingleField = true,
                                DisplayName = s.Name
                            }
                        }));

                mapping.AddRange(properties);

                var subClassProperties = properties
                    .Where(p => p.PropertyDetails.Info.PropertyType.IsClass && p.PropertyDetails.Info.PropertyType != typeof(string))
                    .ToList();

                foreach (var subClassProperty in subClassProperties)
                {
                    var subType = subClassProperty.PropertyDetails.Info.PropertyType;
                    var interfaces = subType.GetInterfaces();
                    if (interfaces.Contains(typeof(ICollection)) || interfaces.Contains(typeof(IEnumerable)) || subType.IsArray)
                    {
                        subType = subType.GetGenericArguments().SingleOrDefault() ?? subType.GetElementType() ?? subType;
                    }

                    if (!processedTypes.Contains(subType))
                    {
                        propertiesToProcess.Enqueue((subType, $"{subClassProperty.Name}."));
                    }
                }
            }

            propertyMappings = mapping.ToDictionary(k => k.Name, v => v.PropertyDetails);
            if (!ClassPropertiesTypeMappings.TryAdd(type, propertyMappings))
            {
                ClassPropertiesTypeMappings.TryGetValue(type, out propertyMappings);
            }

            return propertyMappings;
        }
    }

    public static class JsonExtensions
    {
        public static bool IsNullOrEmpty(this JToken token)
        {
            return token == null ||
                   token.Type == JTokenType.Null ||
                   (token.Type == JTokenType.Array && !token.HasValues) ||
                   (token.Type == JTokenType.Object && !token.HasValues) ||
                   (token.Type == JTokenType.String && token.ToString() == string.Empty);
        }
    }

    public class CustomFormattingData<T>
    {
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public T OldObject { get; set; }
        public T NewObject { get; set; }
    }

    public class PropertyDetails
    {
        public PropertyInfo Info { get; set; }
        public ActivityLogDetailsAttribute Attribute { get; set; }
    }

    public class ActivityLogDetailsInfo
    {
        public string Name { get; set; }
        public string Key { get; set; }
        public Guid ParentId { get; set; }
        public object ParentNewObject { get; set; }
        public object ParentOldObject { get; set; }
        public JToken NewValue { get; set; }
        public JToken OldValue { get; set; }
        public bool IsListElement { get; set; }
    }
}