using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum ConductRating
    {
        [Description("Excellent – Exemplary behaviour and discipline")]
        Excellent = 1,

        [Description("Very Good – Consistently well-behaved")]
        VeryGood = 2,

        [Description("Good – Generally well-behaved")]
        Good = 3,

        [Description("Fair – Occasionally needs correction")]
        Fair = 4,

        [Description("Needs Improvement – Frequently requires correction")]
        NeedsImprovement = 5
    }

    public enum AttitudeRating
    {
        [Description("Enthusiastic – Highly engaged and eager to learn")]
        Enthusiastic = 1,

        [Description("Attentive – Listens carefully and follows lessons")]
        Attentive = 2,

        [Description("Participative – Actively contributes in class")]
        Participative = 3,

        [Description("Reserved – Quiet; contributes when prompted")]
        Reserved = 4,

        [Description("Needs Encouragement – Requires prompting to engage")]
        NeedsEncouragement = 5
    }

    public enum InterestRating
    {
        [Description("All Subjects – Shows interest across all subjects")]
        AllSubjects = 1,

        [Description("Sciences – Strong interest in science subjects")]
        Sciences = 2,

        [Description("Arts – Strong interest in arts and humanities")]
        Arts = 3,

        [Description("Reading – Enjoys reading and literature")]
        Reading = 4,

        [Description("Sports and Games – Enjoys physical activities")]
        SportsAndGames = 5,

        [Description("Music and Drama – Enjoys creative and performing arts")]
        MusicAndDrama = 6,

        [Description("Needs Direction – Interest not yet clearly identified")]
        NeedsDirection = 7
    }
}