
namespace SchoolPilot.Common.Extensions
{
    public static class DictionaryExtensions
    {
        public static TV GetAndRemoveOrDefault<TK, TV>(this IDictionary<TK, TV> instance, TK key, TV defaultValue)
        {
            if (!instance.TryGetValue(key, out var value) || value == null)
            {
                return defaultValue;
            }
            instance.Remove(key);
            return value;
        }

        public static TV GetAndRemove<TK, TV>(this IDictionary<TK, TV> instance, TK key)
        {
            var value = instance[key];
            instance.Remove(key);
            return value;
        }

        public static TV GetOrDefault<TK, TV>(this IDictionary<TK, TV> instance, TK key)
        {
            instance.TryGetValue(key, out var value);
            if (EqualityComparer<TV>.Default.Equals(value, default(TV)))
            {
                return default(TV);
            }
            return value;
        }

        public static void AddToList<TKey, TValue, TCollectionItem>(this IDictionary<TKey, TValue> dictionary, TKey key, TCollectionItem item)
            where TValue : class, ICollection<TCollectionItem>, new()
        {
            var collection = dictionary.GetOrDefault(key) ?? new TValue();
            collection.Add(item);
            dictionary[key] = collection;
        }

        public static void AddManyToList<TKey, TValue, TCollectionItem>(this IDictionary<TKey, TValue> dictionary, TKey key, ICollection<TCollectionItem> items)
            where TValue : class, ICollection<TCollectionItem>, new()
        {
            var collection = dictionary.GetOrDefault(key) ?? new TValue();
            foreach (var item in items)
            {
                collection.Add(item);
            }
            dictionary[key] = collection;
        }

        public static TV GetOrDefault<TK, TV>(this IDictionary<TK, TV> instance, TK key, TV defaultValue)
        {
            if (!instance.TryGetValue(key, out var value))
            {
                return defaultValue;
            }
            var type = typeof(TV);
            if (!type.IsValueType && EqualityComparer<TV>.Default.Equals(value, default(TV)))
            {
                return defaultValue;
            }
            return value;
        }

        public static TV Get<TK, TV>(this IDictionary<TK, TV> instance, TK key)
        {
            instance.TryGetValue(key, out var value);
            return value;
        }

        public static bool IsNotNullOrEmpty<TK, TV>(this Dictionary<TK, TV> dictionary)
        {
            return dictionary != null && dictionary.Count > 0;
        }

        public static bool IsTrue(this Dictionary<string, object> dictionary, string key)
        {
            return dictionary.GetOrDefault(key)?.ToString().ToLower() == "true";
        }

        public static void AddOrSet<TK>(this Dictionary<TK, int> instance, TK key, int additionValue)
        {
            if (instance.TryGetValue(key, out int value))
            {
                instance[key] = value + additionValue;
            }
            else
            {
                instance[key] = additionValue;
            }
        }

        public static void AddFromDictionary<TK, TV>(this Dictionary<TK, TV> source, Dictionary<TK, TV> dictionaryToAdd)
        {
            foreach (var keyValue in dictionaryToAdd)
            {
                source[keyValue.Key] = keyValue.Value;
            }
        }
    }
}
