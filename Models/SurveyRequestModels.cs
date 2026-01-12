namespace Sagility.Survey.Web.Models
{
    public class StartSurveyRequestVm
    {
        public int SurveyId { get; set; }
        public string UserId { get; set; } = string.Empty;
    }

    public class SaveSectionAnswerRequestVm
    {
        public int QuestionId { get; set; }
        public string AnswerText { get; set; } = string.Empty;
        public int? SelectedOptionId { get; set; }
        public string SelectedOptionIds { get; set; } = string.Empty;
        public int? Rating { get; set; }
    }

    public class SaveSectionRequestVm
    {
        public int SectionId { get; set; }
        public List<SaveSectionAnswerRequestVm> Answers { get; set; } = new();
    }

    public class SaveSectionResultVm
    {
        public bool Ok { get; set; }
        public string Message { get; set; } = string.Empty;
        public int MissingMandatoryCount { get; set; }
    }

    public class StartSurveyResponseVm
    {
        public long ResponseId { get; set; }
    }
}
