

using SchoolPilot.Common.Interfaces;

namespace SchoolPilot.Infrastructure.Helpers
{
    public interface IResultHelper
    {
        void AssignClassPositions<T>(List<T> students)
            where T : IClassRankable;
    }

    public class ResultHelper : IResultHelper
    {
        public void AssignClassPositions<T>(List<T> students)
            where T : IClassRankable
        {
            var ordered = students
                .OrderByDescending(s => s.Average)
                .ThenBy(s => s.StudentName)
                .ToList();

            int currentPosition = 0;
            decimal? previousAverage = null;
            int rankCounter = 0;

            foreach (var student in ordered)
            {
                rankCounter++;

                if (previousAverage == null || student.Average != previousAverage)
                {
                    currentPosition = rankCounter;
                }

                student.Position = currentPosition;
                student.PositionText = ToOrdinal(currentPosition);

                previousAverage = student.Average;
            }
        }

        private string ToOrdinal(int number)
        {
            if (number <= 0) return number.ToString();

            if (number % 100 is 11 or 12 or 13)
                return number + "th";

            return (number % 10) switch
            {
                1 => number + "st",
                2 => number + "nd",
                3 => number + "rd",
                _ => number + "th"
            };
        }
    }
}
