namespace AgentApp.Services
{
    using System.Net.Http.Json;
    using AgentApp.Interfaces;
    public class HttpClientService : IHttpClientService
    {
        private readonly HttpClient _httpClient;

        public HttpClientService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<HttpResponseMessage> PostAsync(string url, object requestData)
        {
            var response = await _httpClient.PostAsJsonAsync(url, requestData);
            response.EnsureSuccessStatusCode();
            return response;
        }

        public async Task<HttpResponseMessage> PostStreamedAsync(string url, object requestData)
        {
            // 2. Create HTTP request
            using var httpRequest = new HttpRequestMessage(
                HttpMethod.Post,
                url
            );

            httpRequest.Content = JsonContent.Create(requestData);
            var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead
            );
            try
            {
                response.EnsureSuccessStatusCode();
                return response;
            }
            catch
            {
                response.Dispose();
                throw;
            }
        }

        public async Task<HttpResponseMessage> GetAsync(string url)
        {
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            return response;
        }
    }
}