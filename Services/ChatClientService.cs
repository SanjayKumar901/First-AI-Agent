using AgentApp.Configuration;
using AgentApp.Interfaces;

namespace AgentApp.Services;

public class ChatClientService
{
    private readonly IChatClientService _chatClientService;
    private readonly ConfigurationModel _aiSettings;
    public ChatClientService(IChatClientService chatClientService, ConfigurationModel aiSettings)
    {
        _chatClientService = chatClientService;
        _aiSettings = aiSettings;
    }

    public async Task RunAsync()
    {
        Console.WriteLine("\n Welcome to IChatClient : OllamaApiClient, using Ollama : llama3.2");
    } 
}
