
namespace AgentApp.Services
{
     /* Input
    Estimate a simple Employee Management System.

    Features:
    1. Login
    2. Employee CRUD

    Hourly rate: 800.
    */
    
    using System.Net.Http.Json;
    using AgentApp.Configuration;
    using AgentApp.Models;
    using AgentApp.Tools;

    public class ProjectEstimationService
    {
        /// <summary>Service used to send chat requests to the configured AI provider.</summary>
        private readonly OpenAIService _openAIService;

        /// <summary>Application settings that determine the AI model and provider configuration.</summary>
        private readonly ConfigurationModel _aiSettings;
        private readonly ToolRegistry _toolRegistry;

        private const int MaxToolIterations = 5;

        /// <summary>Conversation history containing system, user, and assistant messages.</summary>
        public List<APIMessageModel> _conversationHistory = [];

        public List<APIMessageModel> _messages = [];

        public ProjectEstimationService(
            OpenAIService openAIService,
            ConfigurationModel aiSettings,
            ToolRegistry toolRegistry)
        {
            _openAIService = openAIService;
            _aiSettings = aiSettings;
            _toolRegistry = toolRegistry;
        }

        public async Task RunAsync()
        {
            Console.WriteLine("============================================================================");
            Console.WriteLine("Welcome to the Project Estimation Service!");
            Console.WriteLine("============================================================================");
            Console.WriteLine("Please enter your project requirements (type 'exit' to quit):");

            _conversationHistory = new List<APIMessageModel>();

            while (true)
            {
                Console.Write("You : ");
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

                _messages =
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
                string aiResponse = await HandleRequestResponseAsync(input);

                _conversationHistory = _messages.Skip(1).ToList();

                Console.WriteLine($"AI: {aiResponse}");
            }
        }

        private async Task<string> HandleRequestResponseAsync(string input)
        {
            _messages.AddRange(_conversationHistory);
            _messages.Add(new APIMessageModel
            {
                Role = "user",
                Content = input
            });

            for (var iteration = 0; iteration < MaxToolIterations; iteration++)
            {
                var requestModel = new APIRequestModel
                {
                    Model = _aiSettings.Model,
                    Messages = _messages,
                    Tools = RegisterTools(),
                    Stream = false,
                    Think = true,
                    Options = new Options
                    {
                        Temperature = 0,
                        NumPredict = 1024
                    }
                };

                Console.WriteLine("\nSending request to AI provider...\n");

                using var response = await _openAIService.SendRequestAsync(requestModel);
                var responseModel = await response.Content.ReadFromJsonAsync<APIResponseModel>();
                var assistantMessage = responseModel?.Message
                    ?? throw new InvalidOperationException("The AI provider returned no message.");

                if (assistantMessage.ToolCalls is { Count: > 0 } toolCalls)
                {
                    _messages.Add(assistantMessage);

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
                        _messages.Add(new APIMessageModel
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

                _messages.Add(assistantMessage);
                return answer;
            }

            throw new InvalidOperationException(
                $"The AI provider exceeded the limit of {MaxToolIterations} tool-call iterations.");
        }

        private object[] RegisterTools()
        {
            // ----------------------------------
            // 3. REGISTER TOOL WITH QWEN3
            // ----------------------------------

            object[] availableTools =
            {
                new
                {
                    type = "function",
                    function = new
                    {
                        name = "calculate_development_cost",
                        description = "Calculate project cost using total hours and hourly rate in rupees.",
                        parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                totalHours = new
                                {
                                    type = "number",
                                    description = "Total project hours"
                                },
                                hourlyRate = new
                                {
                                    type = "number",
                                    description = "Hourly rate in rupees"
                                }
                            },
                            required = new[]
                            {
                                "totalHours",
                                "hourlyRate"
                            }
                        }
                    }
                },
                new
                {
                    type = "function",
                    function = new
                    {
                        name = "calculate_project_hours",
                        description = "Calculate total project hours using analysis, development, testing and deployment hours.",
                        parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                analysisHours = new { type = "number" },
                                developmentHours = new { type = "number" },
                                testingHours = new { type = "number" },
                                deploymentHours = new { type = "number" }
                            },
                            required = new[]
                            {
                                "analysisHours",
                                "developmentHours",
                                "testingHours",
                                "deploymentHours"
                            }
                        }
                    }
                }
            };

            return availableTools;
        }
    }
}

