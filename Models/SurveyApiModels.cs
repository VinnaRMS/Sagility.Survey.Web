namespace Sagility.Survey.Web.Models
{
    public class SurveyQuestionOptionVm
    {
        public int OptionId { get; set; }
        public int QuestionId { get; set; }
        public string OptionText { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class SurveyQuestionVm
    {
        public int QuestionId { get; set; }
        public int SectionId { get; set; }
        public string QuestionText { get; set; }
        public string QuestionType { get; set; }   // SingleSelect, MultiSelect, LongAnswer, StarRating
        public bool IsMandatory { get; set; }
        public int DisplayOrder { get; set; }
        public int? MaxLength { get; set; }
        public int? RatingMin { get; set; }
        public int? RatingMax { get; set; }
        public List<SurveyQuestionOptionVm> Options { get; set; } = new();

        // Current answer values for the user 
        public int? SelectedOptionId { get; set; }              // SingleSelect
        public string SelectedOptionIds { get; set; } = string.Empty;     // MultiSelect (comma-separated)
        public string AnswerText { get; set; } = string.Empty;            // LongAnswer
        public int? Rating { get; set; }                        // StarRating
    }

    public class SurveyProgressVm
    {
        public int TotalQuestions { get; set; }
        public int AnsweredQuestions { get; set; }
        public int ProgressPercent { get; set; }
    }

    public class SectionForResponseVm
    {
        public long ResponseId { get; set; }
        public int SectionId { get; set; }
        public string SectionTitle { get; set; }
        public string SectionDescription { get; set; }
        public int SectionOrder { get; set; }
        public bool IsSinglePage { get; set; }
        public List<SurveyQuestionVm> Questions { get; set; } = new();
        public SurveyProgressVm Progress { get; set; } = new();
    }
}
