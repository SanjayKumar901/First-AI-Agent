namespace AgentApp.Providers.OllamaSharp;
using AgentApp.Services;

public sealed class OllamaSharpChatService
{
    private readonly OllamaSharpChatClientService _chatClient;
    private readonly ChatSessionRunner _chatSessionRunner;

    public OllamaSharpChatService(
        OllamaSharpChatClientService chatClient,
        ChatSessionRunner chatSessionRunner)
    {
        _chatClient = chatClient;
        _chatSessionRunner = chatSessionRunner;
    }

    public Task RunAsync() =>
        _chatSessionRunner.RunAsync(_chatClient, "OllamaSharp");
}
