

using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Schools
{
    public class SubjectStreams : IEntity
    {
        public Guid Id { get; set; }

        public Guid SubjectId { get; set; }
        public StreamType? StreamType { get; set; }

        public bool IsCommon { get; set; }
    }
}
