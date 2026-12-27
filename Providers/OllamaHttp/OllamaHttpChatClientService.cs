namespace AgentApp.Providers.OllamaHttp
{
    using AgentApp.Providers.OllamaHttp.Models;

    public sealed class OllamaHttpChatClientService
    {
        private readonly IHttpClientService _httpClientService;

        public OllamaHttpChatClientService(IHttpClientService httpClientService)
        {
            _httpClientService = httpClientService;
        }

        public async Task<HttpResponseMessage> SendRequestAsync(APIRequestModel requestModel)
        {
            return await _httpClientService.PostAsync("api/chat", requestModel);
        }

        public async Task<HttpResponseMessage> SendRequestStreamedAsync(APIRequestModel requestModel)
        {
            return await _httpClientService.PostStreamedAsync("api/chat", requestModel);
        }
    }
}
