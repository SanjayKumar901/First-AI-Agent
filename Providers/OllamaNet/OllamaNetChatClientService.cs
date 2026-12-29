namespace AgentApp.Providers.OllamaNet;

using AgentApp.Configuration;
using AgentApp.Interfaces;
using AgentApp.Models;
using Ollama.Core;
using Ollama.Core.Models;

public sealed class OllamaNetChatClientService : IChatClientService
{
    private readonly OllamaClient _client;
    private readonly ConfigurationModel _settings;

    public OllamaNetChatClientService(ConfigurationModel settings)
    {
        _settings = settings;
        _client = new OllamaClient(settings.BaseUrl);
    }

    public async Task<string> GetResponseAsync(
        IReadOnlyList<ChatTurn> messages,
        CancellationToken cancellationToken = default)
    {
        var history = new ChatMessageHistory(
            messages.Select(message =>
                new ChatMessage(new ChatMessageRole(message.Role), message.Content)));

        var response = await _client.ChatCompletionAsync(
            _settings.Model,
            history,
            cancellationToken);
            

        return response.Message?.Content
            ?? throw new InvalidOperationException("Ollama.NET returned no chat message.");
    }
}
