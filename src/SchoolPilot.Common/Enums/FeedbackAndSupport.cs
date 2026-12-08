

using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum FeedbackAndSupport
    {
        [Description("Feature Suggestion")]
        FeatureSuggestion = 1,

        [Description("Bug/Issue Report")]
        BugReport,

        [Description("Request Feature")]
        FeatureRequest,

        [Description("Compliment")]
        Compliment,

        [Description("Question")]
        Question
    }
}
