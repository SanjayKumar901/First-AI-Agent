
namespace AgentApp.Services
{
    //Example User Input 1: Estimate a simple Employee Management System. Features:1. Login,2. Employee CRUD. Hourly rate: 800.
    
    using System.Net.Http.Json;
    using AgentApp.Configuration;
    using AgentApp.Providers.OllamaHttp;
    using AgentApp.Providers.OllamaHttp.Models;
    using AgentApp.Tools;

    public sealed class OllamaHttpProjectEstimation
    {
        /// <summary>Service used to send chat requests to the configured AI provider.</summary>
        private readonly OllamaHttpChatClientService _ollamaHttpChatClientService;

        /// <summary>Application settings that determine the AI model and provider configuration.</summary>
        private readonly ConfigurationModel _aiSettings;
        private readonly AgentConfiguration _agentSettings;
        private readonly ToolRegistry _toolRegistry;

        /// <summary>Conversation history containing system, user, and assistant messages.</summary>
        private List<APIMessageModel> _conversationHistory = [];

        public OllamaHttpProjectEstimation(
            OllamaHttpChatClientService ollamaHttpChatClientService,
            ConfigurationModel aiSettings,
            AgentConfiguration agentSettings,
            ToolRegistry toolRegistry)
        {
            _ollamaHttpChatClientService = ollamaHttpChatClientService;
            _aiSettings = aiSettings;
            _agentSettings = agentSettings;
            _toolRegistry = toolRegistry;
        }

        public async Task RunAsync()
        {
            Console.WriteLine("============================================================================");
            Console.WriteLine("Welcome to the Project Estimation Service!");
            Console.WriteLine("============================================================================");
            Console.WriteLine("Please enter your project requirements (type 'exit' to quit):");

            _conversationHistory = [];

            while (true)
            {                
                Console.Write("You : ");
                var input = Console.ReadLine();

                if (input is null)
                    break;

                // Ignore empty input and keep the chat loop active.
                if (string.IsNullOrWhiteSpace(input))
                    continue;

                // End the session when the user enters exit, without regard to letter casing.
                if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Goodbye!");
                    break;
                }

                List<APIMessageModel> messages =
                [
                    new APIMessageModel{
                           Role = "system",
                           Content = """
                                     You are a project estimation assistant.

                                     You have access to two tools:
                                     1. calculate_project_hours
                                     2. calculate_development_cost

                                      When asked to estimate a project:
                                      - Estimate analysis, development, testing and deployment hours.
                                      - Call calculate_project_hours.
                                      - Use its returned result to call calculate_development_cost.
                                      - Use the actual tool results in your final response.
                                      
                                      Do not calculate totals or costs yourself, do not display internal reasoning or step by step thoughts..
                                     """
                    },
                ];


                // Call the AI service to get a response
                string aiResponse = await HandleRequestResponseAsync(input, messages);

                _conversationHistory = messages.Skip(1).ToList();

                Console.WriteLine($"AI: {aiResponse}");
            }
        }

        private async Task<string> HandleRequestResponseAsync(
            string input,
            List<APIMessageModel> messages)
        {
            messages.AddRange(_conversationHistory);
            messages.Add(new APIMessageModel
            {
                Role = "user",
                Content = input
            });

            for (var iteration = 0; iteration < _agentSettings.MaxIterations; iteration++)
            {
                var requestModel = new APIRequestModel
                {
                    Model = _aiSettings.Model,
                    Messages = messages,
                    Tools = _toolRegistry.GetToolDefinitions(),
                    Stream = false,
                    Think = true,
                    Options = new Options
                    {
                        Temperature = 0,
                        NumPredict = 1024
                    }
                };

                Console.WriteLine("\nSending request to AI provider...\n");

                using var response = await _ollamaHttpChatClientService.SendRequestAsync(requestModel);
                var responseModel = await response.Content.ReadFromJsonAsync<APIResponseModel>();
                var assistantMessage = responseModel?.Message
                    ?? throw new InvalidOperationException("The AI provider returned no message.");

                if (assistantMessage.ToolCalls is { Count: > 0 } toolCalls)
                {
                    messages.Add(assistantMessage);

                    foreach (var toolCall in toolCalls)
                    {
                        var function = toolCall.Function
                            ?? throw new InvalidOperationException("The AI provider returned a tool call without a function.");

                        Console.WriteLine("\n========== TOOL EXECUTION ==========");
                        Console.WriteLine($"Tool Name: {function.Name}");
                        Console.WriteLine($"Arguments: {function.Arguments}");

                        var result = _toolRegistry.ExecuteTool(function.Name, function.Arguments);

                        Console.WriteLine($"C# Result: {result}");
                        Console.WriteLine("====================================");
                        messages.Add(new APIMessageModel
                        {
                            Role = "tool",
                            ToolName = function.Name,
                            Content = result
                        });
                    }

                    continue;
                }

                var answer = assistantMessage.Content;
                if (string.IsNullOrWhiteSpace(answer))
                {
                    throw new InvalidOperationException(
                        "The AI provider returned neither assistant content nor a tool call.");
                }

                messages.Add(assistantMessage);
                return answer;
            }

            throw new InvalidOperationException(
                $"The AI provider exceeded the configured limit of {_agentSettings.MaxIterations} tool-call iterations.");
        }
    }
}

