
namespace SchoolPilot.Export.Models
{
    public class GroupDetails<TEntityData, TKey>
    {
        public Func<TEntityData, TKey> GroupByFunction { get; set; }

        public Func<TEntityData, string> GetGroupName { get; set; }

        public GroupDetails(Func<TEntityData, TKey> groupBy, Func<TEntityData, string> getGroupName)
        {
            GroupByFunction = groupBy;
            GetGroupName = getGroupName;
        }
    }
}
