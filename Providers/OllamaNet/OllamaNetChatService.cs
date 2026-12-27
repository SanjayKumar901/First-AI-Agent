using AgentApp.Services;

namespace AgentApp.Providers.OllamaNet;

public sealed class OllamaNetChatService
{
    private readonly OllamaNetChatClientService _chatClient;
    private readonly ChatSessionRunner _chatSessionRunner;

    public OllamaNetChatService(
        OllamaNetChatClientService chatClient,
        ChatSessionRunner chatSessionRunner)
    {
        _chatClient = chatClient;
        _chatSessionRunner = chatSessionRunner;
    }

    public Task RunAsync() =>
        _chatSessionRunner.RunAsync(_chatClient, "Ollama.NET");
}
