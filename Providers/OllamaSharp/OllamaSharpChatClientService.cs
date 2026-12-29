using AgentApp.Configuration;
using AgentApp.Interfaces;
using AgentApp.Models;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace AgentApp.Providers.OllamaSharp;

public sealed class OllamaSharpChatClientService : IChatClientService, IDisposable
{
    private readonly IChatClient _chatClient;

    public OllamaSharpChatClientService(ConfigurationModel settings)
    {
        _chatClient = new OllamaApiClient(new Uri(settings.BaseUrl), settings.Model);
    }

    public async Task<string> GetResponseAsync(
        IReadOnlyList<ChatTurn> messages,
        CancellationToken cancellationToken = default)
    {
        var chatMessages = messages.Select(message =>
            new ChatMessage(ToChatRole(message.Role), message.Content));


        var response = await _chatClient.GetResponseAsync(
            chatMessages,
            cancellationToken: cancellationToken);

        return response.Text;
    }

    public void Dispose() => _chatClient.Dispose();

    private static ChatRole ToChatRole(string role) =>
        role.ToLowerInvariant() switch
        {
            "system" => ChatRole.System,
            "user" => ChatRole.User,
            "assistant" => ChatRole.Assistant,
            _ => throw new ArgumentOutOfRangeException(
                nameof(role), role, "Only system, user, and assistant roles are supported.")
        };
}
