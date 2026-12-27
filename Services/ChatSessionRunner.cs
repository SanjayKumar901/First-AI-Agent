namespace AgentApp.Services
{
    using AgentApp.Interfaces;
    using AgentApp.Models;

    /// <summary>
    /// Coordinates the console chat loop and keeps history for the current session.
    /// </summary>
    public sealed class ChatSessionRunner
    {
        public async Task RunAsync(IChatClientService chatClientService, string clientName)
        {
            Console.WriteLine("============================================================================");
            Console.WriteLine($"{clientName} chat (type 'exit' to quit)");
            Console.WriteLine("============================================================================");

            var history = new List<ChatTurn>
            {
                new("system", "Answer the user's request directly and concisely.")
            };

            while (true)
            {
                Console.Write("\nYou: ");
                var input = Console.ReadLine();

                if (input is null)
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Goodbye!");
                    break;
                }

                var requestMessages = new List<ChatTurn>(history)
                {
                    new("user", input)
                };
                Console.WriteLine("\nAI Thinking...\n");

                try
                {
                    var answer = await chatClientService.GetResponseAsync(requestMessages);
                    Console.WriteLine($"AI: {answer}\n");
                    history.Add(requestMessages[^1]);
                    history.Add(new ChatTurn("assistant", answer));
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"Ollama connection error: {ex.Message}\n");
                }
                catch (TaskCanceledException)
                {
                    Console.WriteLine("The request timed out. Try again.\n");
                }
            }
        }
    }
}
