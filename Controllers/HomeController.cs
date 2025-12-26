using AzureP33.Models;
using AzureP33.Models.Home;
using AzureP33.Models.Orm;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace AzureP33.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _configuration;

        public HomeController(ILogger<HomeController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<IActionResult> IndexAsync(HomeIndexFormModel? formModel)
        {
            using HttpClient client = new();

            var resp = JsonSerializer.Deserialize<LanguagesResponse>(
                await client.GetStringAsync(
                    @"https://api.translator.azure.cn/languages?api-version=3.0"
                )
            );

            if (resp == null) 
            {
                throw new Exception("LanguagesResponse got NULL result"); 
            }
            HomeIndexViewModel viewModel = new()
            {
                PageTitle = "Перекладач",
                FormModel = formModel?.Action == null ? null : formModel,
                LanguagesResponse = resp
            };

            if (formModel?.Action == "translate")
            {
                if (string.IsNullOrWhiteSpace(formModel.OriginalText))
                {
                    viewModel.ErrorResponse = new TranslatorErrorResponse
                    {
                        Error = new TranslatorError
                        {
                            Code = 400,
                            Message = "Enter text for translation"
                        }
                    };
                }
                else
                {
                    await TranslateText(formModel, viewModel);
                }
            }
            else if (formModel?.Action == "swap")
            {
                (formModel.LangFrom, formModel.LangTo) = (formModel.LangTo, formModel.LangFrom);

                if (!string.IsNullOrWhiteSpace(formModel.TranslatedText))
                {
                    formModel.OriginalText = formModel.TranslatedText;
                    await TranslateText(formModel, viewModel);
                }
            }

            return View(viewModel);
        }

        private async Task TranslateText(HomeIndexFormModel formModel, HomeIndexViewModel viewModel)
        {
            var sec = _configuration.GetSection("Azure")?.GetSection("Translator");
            if (sec == null) throw new Exception("Configuration error");

            string key = sec.GetValue<string>("Key");
            string endpoint = sec.GetValue<string>("Endpoint");
            string location = sec.GetValue<string>("Location");
            string translatorPath = sec.GetValue<string>("TranslatorPath");
            string apiVersion = sec.GetValue<string>("ApiVersion");

            string route = $"{translatorPath}?api-version={apiVersion}&from={formModel.LangFrom}&to={formModel.LangTo}";
            string textToTranslate = formModel.OriginalText;
            object[] body = new object[] { new { Text = textToTranslate } };
            var requestBody = JsonSerializer.Serialize(body);

            using var client2 = new HttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint + route)
            {
                Content = new StringContent(requestBody, Encoding.UTF8, "application/json")
            };
            request.Headers.Add("Ocp-Apim-Subscription-Key", key);
            request.Headers.Add("Ocp-Apim-Subscription-Region", location);

            HttpResponseMessage response = await client2.SendAsync(request);
            string result = await response.Content.ReadAsStringAsync();

            if (!string.IsNullOrEmpty(result) && result[0] == '[')
            {
                viewModel.Items = JsonSerializer.Deserialize<List<TranslatorResponseItem>>(result);
            }
            else
            {
                viewModel.ErrorResponse = JsonSerializer.Deserialize<TranslatorErrorResponse>(result);
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}