namespace AgentApp.Services
{
    using AgentApp.Configuration;
    using AgentApp.Interfaces;
    using AgentApp.Models;

    public class OpenAIService
    {
        private readonly IHttpClientService _httpClientService;
        private readonly ConfigurationModel _aiSettings;

        public OpenAIService(
            IHttpClientService httpClientService,
            ConfigurationModel aiSettings)
        {
            _httpClientService = httpClientService;
            _aiSettings = aiSettings;
        }

        public async Task<HttpResponseMessage> SendRequestAsync(APIRequestModel requestModel)
        {
            return await _httpClientService.PostAsync("/api/chat", requestModel);
        }

        public async Task<HttpResponseMessage> SendRequestStreamedAsync(APIRequestModel requestModel)
        {
            return await _httpClientService.PostStreamedAsync("/api/chat", requestModel);
        }
    }
}
