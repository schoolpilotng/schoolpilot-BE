

using SchoolPilot.Data.Context;

namespace SchoolPilot.Export.Interfaces
{
    public interface IFilter
    {
        ReadSchoolPilotContext SchoolPilotContext { get; set; }

        Task<IEnumerable<string>> FormatAsync();
    }

    public interface ICanRepeatRowLabelsFilter
    {
        bool RepeatRowLabels { get; set; }
    }
}
