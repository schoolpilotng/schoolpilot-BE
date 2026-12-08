

namespace SchoolPilot.Common.Interfaces
{
    public interface IClassRankable
    {
        string StudentName { get; }
        decimal Average { get; }

        int? Position { get; set; }
        string PositionText { get; set; }
    }
}
