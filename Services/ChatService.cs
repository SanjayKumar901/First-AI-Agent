namespace AgentApp.Services
{
    using System.Net.Http.Json;
    using System.Text.Json;
    using AgentApp.Configuration;
    using AgentApp.Models;

    public class ChatService
    {
        private readonly OpenAIService _openAIService;
        private readonly ConfigurationModel _aiSettings;
        public List<APIMessageModel> _messages = [];

        public ChatService(OpenAIService openAIService, ConfigurationModel aiSettings)
        {
            _openAIService = openAIService;
            _aiSettings = aiSettings;
        }

        public async Task RunAsync()
        {
            Console.WriteLine("============================================================================");
            Console.WriteLine("My Second Claude Agent App with streaming.");
            Console.WriteLine("============================================================================");
            Console.WriteLine("Enter your prompt (type 'exit' to quit):");

            while (true)
            {
                Console.Write("You: ");

                var input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Goodbye!");
                    break;
                }

                try
                {
                    Console.WriteLine("\nAI Thinking...\n");

                    #region Without streaming response

                    // _messages.Add(new APIMessageModel
                    // {
                    //     Role = "system",
                    //     Content = "Answer the user's request directly and concisely. " +
                    //               "Do not echo the user's question or include input/output, question/answer, or other labels unless the user explicitly asks for them."
                    // });                    

                    //var answer = await handleWithoutStreamingResponse(input);

                    #endregion

                    #region With streaming response

                    _messages.Add(new APIMessageModel
                    {
                        Role = "system",
                        Content = "Answer the user's request directly and concisely. " +
                                  "Do not echo the user's question or include input/output, question/answer, or other labels unless the user explicitly asks for them."
                    });

                    var answer = await handleWithStreamingResponse(input);

                    #endregion

                    #region with System Instructions and AI Roles : Our project is the Freelance Project Estimation Agent.

                    // _messages.Add(new APIMessageModel
                    // {
                    //     Role = "system",
                    //     Content = """
                    //             You are an experienced .NET and Angular
                    //             software project estimation expert.
                
                    //             Your responsibilities:
                    //             1. Understand client requirements.
                    //             2. Identify project features.
                    //             3. Break features into development tasks.
                    //             4. Estimate development hours.
                    //             5. Identify missing requirements.
                    //             6. Explain your assumptions.
                
                    //             Always provide clear and structured answers.
                    //             Do not invent requirements.
                    //             If information is missing, ask questions.
                    //             """,
                    // });

                    // var answer = await handleWithStreamingResponse(input);

                    #endregion

                    _messages.Add(new APIMessageModel
                    {
                        Role = "assistant",
                        Content = answer
                    });
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"Ollama connection error: {ex.Message}");
                    Console.WriteLine("Please check whether Ollama is running.\n");
                }
                catch (TaskCanceledException)
                {
                    Console.WriteLine("Request timed out. Try a shorter question.\n");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}\n");
                }
            }
        }

        private async Task<string> handleWithStreamingResponse(string input)
        {
            _messages.Add(new APIMessageModel
            {
                Role = "user",
                Content = input
            });

            var requestModel = new APIRequestModel
            {
                Model = _aiSettings.Model,
                Messages = _messages,
                Stream = true //Ensure streaming is enable for this request  
            };

            using var response = await _openAIService.SendRequestStreamedAsync(requestModel);
            using var stream = await response.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(stream);
            var responseText = new System.Text.StringBuilder();
            Console.WriteLine("Response:");
            Console.WriteLine("--------------------------------");
            while (true)
            {
                string? line = await reader.ReadLineAsync();

                if (line == null)
                    break;

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                using JsonDocument json = JsonDocument.Parse(line);

                JsonElement root = json.RootElement;

                if (root.TryGetProperty("error", out var error))
                {
                    throw new Exception(error.GetString());
                }

                if (root.TryGetProperty("message", out var message))
                {
                    if (message.TryGetProperty("content", out var content))
                    {
                        var text = content.GetString() ?? string.Empty;
                        Console.Write(text);
                        responseText.Append(text);
                    }
                }

                if (root.TryGetProperty("done", out var done)
                    && done.GetBoolean())
                {
                    break;
                }
            }

            Console.WriteLine("\n\nResponse completed!");
            return responseText.ToString();
        }

        private async Task<string> handleWithoutStreamingResponse(string input)
        {
            _messages.Add(new APIMessageModel
            {
                Role = "user",
                Content = input
            });

            var requestModel = new APIRequestModel
            {
                Model = _aiSettings.Model,
                Messages = _messages,
                Stream = false //Ensure streaming is disabled for this request  
            };

            using var response = await _openAIService.SendRequestAsync(requestModel);
            var responseModel = await response.Content.ReadFromJsonAsync<APIResponseModel>();
            var answer = responseModel?.Message?.Content ?? "No response received.";

            Console.WriteLine($"\nAI: {answer}\n");
            return answer;
        }
    }
}
