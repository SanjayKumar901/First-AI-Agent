using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using AgentApp.Configuration;
using AgentApp.Providers.OllamaHttp;
using AgentApp.Providers.OllamaHttp.Models;

namespace AgentApp.Services;

public sealed class OllamaHttpChatService
{
    private readonly OllamaHttpChatClientService _ollamaHttpChatClientService;
    private readonly ConfigurationModel _aiSettings;

    public OllamaHttpChatService(
        OllamaHttpChatClientService ollamaHttpChatClientService,
        ConfigurationModel aiSettings)
    {
        _ollamaHttpChatClientService = ollamaHttpChatClientService;
        _aiSettings = aiSettings;
    }

    public async Task RunAsync()
    {
        Console.WriteLine("============================================================================");
        Console.WriteLine("Ollama HTTP chat (type 'exit' to quit)");
        Console.WriteLine("============================================================================");

        var conversationHistory = new List<APIMessageModel>();

        while (true)
        {
            Console.Write("\nYou: ");
            var input = Console.ReadLine();

            if (input is null)
                break;

            if (string.IsNullOrWhiteSpace(input))
                continue;

            if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Goodbye!");
                break;
            }

            var messages = new List<APIMessageModel>();
            string answer;
            try
            {
                #region Without streaming response

                // To compare with streaming, comment out the active streaming region
                // and uncomment this block.
                //
                // messages.Add(new APIMessageModel
                // {
                //     Role = "system",
                //     Content = "Answer the user's request directly and concisely. " +
                //               "Do not echo the user's question or include input/output, question/answer, or other labels unless the user explicitly asks for them."
                // });
                // answer = await HandleWithoutStreamingResponseAsync(
                //     input, messages, conversationHistory);

                #endregion

                #region With streaming response

                messages.Add(new APIMessageModel
                {
                    Role = "system",
                    Content = "Answer the user's request directly and concisely. " +
                              "Do not echo the user's question or include input/output, question/answer, or other labels unless the user explicitly asks for them."
                });
                answer = await HandleWithStreamingResponseAsync(
                    input, messages, conversationHistory);

                #endregion

                #region With System Instructions and AI Roles

                // For the freelance project-estimation experiment, replace the
                // active system message above with this role-specific instruction.
                //
                // messages.Add(new APIMessageModel
                // {
                //     Role = "system",
                //     Content = """
                //         You are an experienced .NET and Angular project estimation expert.
                //
                //         Understand the client's requirements, identify requested features,
                //         break them into development tasks, estimate hours, and state assumptions.
                //         Do not invent requirements. Ask questions when key information is missing.
                //         Return a clear, structured answer.
                //         """
                // });
                // answer = await HandleWithStreamingResponseAsync(
                //     input, messages, conversationHistory);

                #endregion

                conversationHistory.Add(new APIMessageModel
                {
                    Role = "user",
                    Content = input
                });
                conversationHistory.Add(new APIMessageModel
                {
                    Role = "assistant",
                    Content = answer
                });
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"\nOllama connection error: {ex.Message}\n");
            }
            catch (TaskCanceledException)
            {
                Console.WriteLine("\nThe request timed out. Try again.\n");
            }
        }
    }

    private async Task<string> HandleWithoutStreamingResponseAsync(
        string input,
        List<APIMessageModel> messages,
        List<APIMessageModel> conversationHistory)
    {
        var requestMessages = CreateRequestMessages(input, messages, conversationHistory);
        var request = new APIRequestModel
        {
            Model = _aiSettings.Model,
            Messages = requestMessages,
            Stream = false,
            Think = true
        };

        using var response = await _ollamaHttpChatClientService.SendRequestAsync(request);
        var responseModel = await response.Content.ReadFromJsonAsync<APIResponseModel>();
        var answer = responseModel?.Message?.Content;

        if (string.IsNullOrWhiteSpace(answer))
            throw new InvalidOperationException("Ollama returned an empty chat response.");

        Console.WriteLine($"AI: {answer}\n");
        return answer;
    }

    private async Task<string> HandleWithStreamingResponseAsync(
        string input,
        List<APIMessageModel> messages,
        List<APIMessageModel> conversationHistory)
    {
        var requestMessages = CreateRequestMessages(input, messages, conversationHistory);
        var request = new APIRequestModel
        {
            Model = _aiSettings.Model,
            Messages = requestMessages,
            Stream = true,
            Think = true
        };

        using var response = await _ollamaHttpChatClientService.SendRequestStreamedAsync(request);
        await using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);
        var responseText = new StringBuilder();

        Console.WriteLine("\nAI:");
        while (await reader.ReadLineAsync() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            using var json = JsonDocument.Parse(line);
            var root = json.RootElement;

            if (root.TryGetProperty("error", out var error))
                throw new InvalidOperationException(error.GetString() ?? "Ollama returned an error.");

            if (root.TryGetProperty("message", out var message)
                && message.TryGetProperty("content", out var content))
            {
                var text = content.GetString() ?? string.Empty;
                Console.Write(text);
                responseText.Append(text);
            }

            if (root.TryGetProperty("done", out var done) && done.GetBoolean())
                break;
        }

        if (responseText.Length == 0)
            throw new InvalidOperationException("Ollama returned an empty chat response.");

        return responseText.ToString();
    }

    private static List<APIMessageModel> CreateRequestMessages(
        string input,
        List<APIMessageModel> messages,
        List<APIMessageModel> conversationHistory)
    {
        var requestMessages = new List<APIMessageModel>(messages);
        requestMessages.AddRange(conversationHistory);
        requestMessages.Add(new APIMessageModel { Role = "user", Content = input });
        return requestMessages;
    }
}
