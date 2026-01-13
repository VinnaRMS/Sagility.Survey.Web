using Microsoft.AspNetCore.Mvc;
using Sagility.Survey.Web.Models;
using System.Diagnostics;

namespace Sagility.Survey.Web.Controllers
{
    public class SurveyController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public SurveyController(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        // Simple landing page: shows a "Start Survey" button
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // POST: Start survey -> calls API /api/Survey/start and redirects to Section 1
        [HttpPost]
        public async Task<IActionResult> Start()
        {
            var client = _httpClientFactory.CreateClient("SurveyApiClient");

            var request = new StartSurveyRequestVm
            {
                SurveyId = 2,         
                UserId = "EMP001"    
            };

            var response = await client.PostAsJsonAsync("/api/Survey/start", request);
            if (!response.IsSuccessStatusCode)
            {
                ViewBag.Error = "Unable to start survey. Please try again.";
                return View("Index");
            }

            var startResult = await response.Content.ReadFromJsonAsync<StartSurveyResponseVm>();
            if (startResult == null || startResult.ResponseId <= 0)
            {
                ViewBag.Error = "Invalid start response from API.";
                return View("Index");
            }

            // redirect to first section
            return RedirectToAction("Section", new { responseId = startResult.ResponseId, sectionOrder = 1 });
        }

        // GET: Display a section by order
        [HttpGet]
        public async Task<IActionResult> Section(long responseId, int sectionOrder)
        {
            var client = _httpClientFactory.CreateClient("SurveyApiClient");

            var response = await client.GetAsync($"/api/Survey/responses/{responseId}/sections/{sectionOrder}");
            if (!response.IsSuccessStatusCode)
            {
                ViewBag.Error = "Unable to load section.";
                return View("Error");
            }

            var section = await response.Content.ReadFromJsonAsync<SectionForResponseVm>();
            if (section == null)
            {
                ViewBag.Error = "Section not found.";
                return View("Error");
            }

            var vm = new SectionPageViewModel
            {
                ResponseId = section.ResponseId,
                SectionId = section.SectionId,
                SectionOrder = section.SectionOrder,
                SectionTitle = section.SectionTitle,
                SectionDescription = section.SectionDescription,
                IsSinglePage = section.IsSinglePage,
                ProgressPercent = section.Progress?.ProgressPercent ?? 0,
                Questions = section.Questions,
                TotalSections = 3 
            };

            return View(vm);
        }

        // POST: Save section answers and navigate to next section or complete
        [HttpPost]
        public async Task<IActionResult> SaveSection(SectionPageViewModel posted)
        {
            var navDirection = Request.Form["navDirection"].ToString(); 
            var client = _httpClientFactory.CreateClient("SurveyApiClient");

            // 1) Re-load the section definition from the API
            var section = await client.GetFromJsonAsync<SectionForResponseVm>(
                $"/api/Survey/responses/{posted.ResponseId}/sections/{posted.SectionOrder}");

            if (section == null)
            {
                ViewBag.Error = "Unable to load section.";
                var errorModel = new ErrorViewModel
                {
                    RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
                };
                return View("Error", errorModel);
            }

            // 2) Build the view model we will re-display if validation fails
            var vm = new SectionPageViewModel
            {
                ResponseId = section.ResponseId,
                SectionId = section.SectionId,
                SectionOrder = section.SectionOrder,
                SectionTitle = section.SectionTitle,
                SectionDescription = section.SectionDescription,
                IsSinglePage = section.IsSinglePage,
                ProgressPercent = section.Progress?.ProgressPercent ?? 0,
                TotalSections = posted.TotalSections,
                Questions = section.Questions,
                FirstUnansweredMandatoryIndex = 0
            };

            var answers = new List<SaveSectionAnswerRequestVm>();
            int missingMandatory = 0;
            int? firstMissingIndex = null;

            // 3) Read answers from the form and do mandatory validation
            for (int i = 0; i < vm.Questions.Count; i++)
            {
                var q = vm.Questions[i];
                var answer = new SaveSectionAnswerRequestVm
                {
                    QuestionId = q.QuestionId
                };

                bool answered = false;

                if (q.QuestionType == "SingleSelect")
                {
                    var raw = Request.Form[$"single_{q.QuestionId}"].ToString();
                    if (!string.IsNullOrWhiteSpace(raw) && int.TryParse(raw, out var optId))
                    {
                        answered = true;
                        answer.SelectedOptionId = optId;
                        q.SelectedOptionId = optId; 
                    }
                }
                else if (q.QuestionType == "MultiSelect")
                {
                    var ids = Request.Form[$"multi_{q.QuestionId}_ids"].ToString();
                    if (!string.IsNullOrWhiteSpace(ids))
                    {
                        answered = true;
                        answer.SelectedOptionIds = ids;
                        q.SelectedOptionIds = ids;
                    }
                }
                else if (q.QuestionType == "LongAnswer")
                {
                    var text = Request.Form[$"long_{q.QuestionId}"].ToString();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        answered = true;
                        answer.AnswerText = text;
                        q.AnswerText = text;
                    }
                }
                else if (q.QuestionType == "StarRating")
                {
                    var raw = Request.Form[$"star_{q.QuestionId}"].ToString();
                    if (!string.IsNullOrWhiteSpace(raw) && int.TryParse(raw, out var rating))
                    {
                        answered = true;
                        answer.Rating = rating;
                        q.Rating = rating;
                    }
                }

                if (q.IsMandatory && !answered)
                {
                    missingMandatory++;
                    if (firstMissingIndex == null)
                    {
                        firstMissingIndex = i;
                    }
                }

                answers.Add(answer);
            }

            // 4) If any mandatory question is missing, re-show same page with answers intact
            if (missingMandatory > 0)
            {
                ViewBag.Error = $"{missingMandatory} mandatory question(s) must be answered before you can continue.";
                vm.FirstUnansweredMandatoryIndex = firstMissingIndex ?? 0;
                return View("Section", vm);
            }

            // 5) Call API only after validation passes
            var payload = new SaveSectionRequestVm
            {
                SectionId = vm.SectionId,
                Answers = answers
            };

            var response = await client.PostAsJsonAsync(
                $"/api/Survey/responses/{vm.ResponseId}/sections", payload);

            if (!response.IsSuccessStatusCode)
            {
                ViewBag.Error = "Failed to save section.";
                return View("Section", vm);
            }

            var result = await response.Content.ReadFromJsonAsync<SaveSectionResultVm>();
            if (result == null || !result.Ok)
            {
                ViewBag.Error = result?.Message ?? "Validation error while saving section.";
                return View("Section", vm);
            }

            // 6) Navigation after successful save
            if (navDirection == "prev" && vm.SectionOrder > 1)
            {
                var prevOrder = vm.SectionOrder - 1;
                return RedirectToAction("Section", new
                {
                    responseId = vm.ResponseId,
                    sectionOrder = prevOrder
                });
            }

            if (navDirection == "next")
            {
                if (vm.SectionOrder < vm.TotalSections)
                {
                    var nextOrder = vm.SectionOrder + 1;
                    return RedirectToAction("Section", new
                    {
                        responseId = vm.ResponseId,
                        sectionOrder = nextOrder
                    });
                }

                // Last section, "Submit Survey"
                await client.PostAsync($"/api/Survey/responses/{vm.ResponseId}/complete", null);
                return RedirectToAction("Completed");
            }

            // Fallback: reload same section
            return RedirectToAction("Section", new
            {
                responseId = vm.ResponseId,
                sectionOrder = vm.SectionOrder
            });
        }

        [HttpGet]
        public IActionResult Completed()
        {
            return View();
        }
    }
}
