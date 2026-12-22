namespace AgentApp.Services
{
    using System.Net.Http.Json;
    using System.Text.Json;
    using AgentApp.Configuration;
    using AgentApp.Models;

    /// <summary>
    /// Coordinates console interaction, conversation history, and streamed or non-streamed chat requests.
    /// </summary>
    public class ChatService
    {
        /// <summary>Service used to send chat requests to the configured AI provider.</summary>
        private readonly OpenAIService _openAIService;

        /// <summary>Application settings that determine the AI model and provider configuration.</summary>
        private readonly ConfigurationModel _aiSettings;

        /// <summary>Conversation history containing system, user, and assistant messages.</summary>
        public List<APIMessageModel> _conversationHistory  = [];

        public List<APIMessageModel> _messages  = [];

        /// <summary>
        /// Initializes a new instance of the <see cref="ChatService"/> class.
        /// </summary>
        /// <param name="openAIService">The service used to send chat requests.</param>
        /// <param name="aiSettings">The AI model configuration settings.</param>
        public ChatService(OpenAIService openAIService, ConfigurationModel aiSettings)
        {
            _openAIService = openAIService;
            _aiSettings = aiSettings;
        }

        /// <summary>
        /// Starts the interactive console chat loop and processes user prompts until the user exits.
        /// </summary>
        /// <returns>A task that represents the asynchronous chat session.</returns>
        public async Task RunAsync()
        {
            // Display the application banner and usage instructions.
            Console.WriteLine("============================================================================");
            Console.WriteLine("My Second Claude Agent App with streaming.");
            Console.WriteLine("============================================================================");
            Console.WriteLine("Enter your prompt (type 'exit' to quit):");

            _conversationHistory = new List<APIMessageModel>();

            // Continue prompting the user until an exit command is entered.
            while (true)
            {
                Console.Write("You: ");

                var input = Console.ReadLine();

                // Ignore empty input and keep the chat loop active.
                if (string.IsNullOrWhiteSpace(input))
                    continue;

                // End the session when the user enters exit, without regard to letter casing.
                if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Goodbye!");
                    break;
                }

                try
                {
                    _messages = new List<APIMessageModel>();
                    Console.WriteLine("\nAI Thinking...\n");

                    // Optional non-streamed request implementation kept for reference.
                    #region Without streaming response

                    // _messages.Add(new APIMessageModel
                    // {
                    //     Role = "system",
                    //     Content = "Answer the user's request directly and concisely. " +
                    //               "Do not echo the user's question or include input/output, question/answer, or other labels unless the user explicitly asks for them."
                    // });                    

                    //var answer = await handleWithoutStreamingResponse(input);

                    #endregion

                    // Active streamed response implementation.
                    #region With streaming response

                    // Add a concise-response system instruction to guide the model.
                    _messages.Add(new APIMessageModel
                    {
                        Role = "system",
                        Content = "Answer the user's request directly and concisely. " +
                                  "Do not echo the user's question or include input/output, question/answer, or other labels unless the user explicitly asks for them."
                    });

                    // Send the request and display response chunks as they arrive.
                    var answer = await handleWithStreamingResponse(input);

                    #endregion

                    // Optional role-specific prompt configuration for a freelance estimation agent.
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

                    // Preserve the user and assistant response in conversation history only,
                    // the user input is added once got successful response form the API.
                    _conversationHistory.Add(new APIMessageModel
                    {
                        Role = "user",
                        Content = input
                    });
                    
                    _conversationHistory.Add(new APIMessageModel
                    {
                        Role = "assistant",
                        Content = answer
                    });
                    
                    // foreach (var msg in _messages)
                    // {
                    //     Console.WriteLine($"[{msg.Role}]: {msg.Content}");
                    // }
                    // Console.WriteLine("\n----------------------------------------------------------------\n");
                    // foreach (var msg in _conversationHistory)
                    // {
                    //     Console.WriteLine($"[{msg.Role}]: {msg.Content}");
                    // }
                }
                // Report service connectivity problems and suggest a likely local cause.
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"Ollama connection error: {ex.Message}");
                    Console.WriteLine("Please check whether Ollama is running.\n");
                }
                // Report requests that exceed the configured timeout.
                catch (TaskCanceledException)
                {
                    Console.WriteLine("Request timed out. Try a shorter question.\n");
                }
                // Report unexpected chat or parsing failures.
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}\n");
                }
            }
        }

        /// <summary>
        /// Sends a streamed chat request, prints response chunks to the console, and collects the complete answer.
        /// </summary>
        /// <param name="input">The user's chat prompt.</param>
        /// <returns>The complete assistant response assembled from streamed content.</returns>
        /// <exception cref="Exception">Thrown when the provider returns an error in a streamed response.</exception>
        private async Task<string> handleWithStreamingResponse(string input)
        {
            // Include previous conversation history in the current request.
            _messages.AddRange(_conversationHistory); 

            // Add the current user prompt to the conversation history.
            _messages.Add(new APIMessageModel
            {
                Role = "user",
                Content = input
            });

            // Configure a chat request using the selected model and enable streaming.
            var requestModel = new APIRequestModel
            {
                Model = _aiSettings.Model,
                Messages = _messages,
                Stream = true,
                Think = true
            };

            // Send the request and open the provider's streamed HTTP response.
            using var response = await _openAIService.SendRequestStreamedAsync(requestModel);
            using var stream = await response.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(stream);
            var responseText = new System.Text.StringBuilder();

            // Initialize the response display section.
            Console.WriteLine("Response:");
            Console.WriteLine("--------------------------------");

            // Read and process each streamed JSON line until completion or end of stream.
            while (true)
            {
                string? line = await reader.ReadLineAsync();

                // A null line indicates that the streamed response has ended.
                if (line == null)
                    break;

                // Streaming responses may contain empty lines between JSON records.
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                // Parse each line as a separate JSON document.
                using JsonDocument json = JsonDocument.Parse(line);

                JsonElement root = json.RootElement;

                // Stop processing and surface provider error messages when present.
                if (root.TryGetProperty("error", out var error))
                {
                    throw new Exception(error.GetString());
                }

                // Extract and display assistant content chunks when present.
                if (root.TryGetProperty("message", out var message))
                {
                    if (message.TryGetProperty("content", out var content))
                    {
                        var text = content.GetString() ?? string.Empty;
                        Console.Write(text);
                        responseText.Append(text);
                    }
                }

                // Stop reading when Ollama marks the streamed response as complete.
                if (root.TryGetProperty("done", out var done)
                    && done.GetBoolean())
                {
                    break;
                }
            }

            // Finish the response display and return the assembled text.
            Console.WriteLine("\n\nResponse completed!");
            return responseText.ToString();
        }

        /// <summary>
        /// Sends a non-streamed chat request and prints the complete provider response.
        /// </summary>
        /// <param name="input">The user's chat prompt.</param>
        /// <returns>The assistant response returned by the provider.</returns>
        private async Task<string> handleWithoutStreamingResponse(string input)
        {
            // Add the current user prompt to the conversation history.
            _messages.Add(new APIMessageModel
            {
                Role = "user",
                Content = input
            });

            // Configure a chat request using the selected model and disable streaming.
            var requestModel = new APIRequestModel
            {
                Model = _aiSettings.Model,
                Messages = _messages,
                Stream = false,
                Think = true
            };

            // Send the request and deserialize the complete JSON response.
            using var response = await _openAIService.SendRequestAsync(requestModel);
            var responseModel = await response.Content.ReadFromJsonAsync<APIResponseModel>();
            var answer = responseModel?.Message?.Content ?? "No response received.";

            // Display the complete response and return it for conversation history.
            Console.WriteLine($"\nAI: {answer}\n");
            return answer;
        }
    }
}
