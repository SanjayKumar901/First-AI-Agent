namespace AgentApp.Interfaces;

using AgentApp.Models;

public interface IChatClientService
{
    Task<string> GetResponseAsync(
        IReadOnlyList<ChatTurn> messages,
        CancellationToken cancellationToken = default);
}
