using AzureP33.Models.Orm;

namespace AzureP33.Controllers
{
    internal class TranslatorError : ErrorData
    {
        public int Code { get; set; }
        public string Message { get; set; }
    }
}