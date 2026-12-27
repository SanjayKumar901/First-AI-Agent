namespace AgentApp.Providers.OllamaHttp
{
    public interface IHttpClientService
    {
        Task<HttpResponseMessage> PostAsync(string url, object requestData);
        Task<HttpResponseMessage> PostStreamedAsync(string url, object requestData);
        Task<HttpResponseMessage> GetAsync(string url);
    }
}