
using FastMember;
using System.Collections.Concurrent;

namespace SchoolPilot.Common.Cache
{
    public interface IEntityAccessorCache
    {
        TypeAccessor GetOrAdd<T>();
        TypeAccessor GetOrAdd(Type type);
    }

    public class EntityAccessorCache : IEntityAccessorCache
    {
        private readonly ConcurrentDictionary<Type, TypeAccessor> _accessors;

        public EntityAccessorCache()
        {
            _accessors = new ConcurrentDictionary<Type, TypeAccessor>();
        }

        public TypeAccessor GetOrAdd<T>()
        {
            return GetOrAdd(typeof(T));
        }

        public TypeAccessor GetOrAdd(Type type)
        {
            return _accessors.GetOrAdd(type, TypeAccessor.Create);
        }
    }
}
