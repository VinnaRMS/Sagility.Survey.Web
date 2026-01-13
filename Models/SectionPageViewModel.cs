namespace Sagility.Survey.Web.Models
{
    public class SectionPageViewModel
    {
        public long ResponseId { get; set; }
        public int SectionId { get; set; }
        public int SectionOrder { get; set; }
        public int TotalSections { get; set; } = 3;  
        public string SectionTitle { get; set; }
        public string SectionDescription { get; set; }
        public bool IsSinglePage { get; set; }

        public int ProgressPercent { get; set; }

        public int FirstUnansweredMandatoryIndex { get; set; } = 0;

        public List<SurveyQuestionVm> Questions { get; set; } = new();
    }
}
