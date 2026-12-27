namespace AgentApp.Services;

using System.Net.Http.Json;
using System.Text.Json;
using AgentApp.Models;
using AgentApp.Tools;
public class ProjectEstimationFeatureWise
{
    protected readonly OpenAIService _openAIService;
    protected readonly ProjectEstimationTools _projectEstimationTools;
    protected List<APIMessageModel> _messages = new List<APIMessageModel>();

    protected List<APIMessageModel> _conversation = new List<APIMessageModel>();
    protected readonly ToolRegistry _toolRegistry;
    private const int MaxToolIterations = 5;

    private readonly Configuration.ConfigurationModel _aiSettings;

    public ProjectEstimationFeatureWise(OpenAIService openAIService, ProjectEstimationTools projectEstimationTools, ToolRegistry toolRegistry, Configuration.ConfigurationModel aiSettings)
    {
        _openAIService = openAIService;
        _projectEstimationTools = projectEstimationTools;
        _toolRegistry = toolRegistry;
        _aiSettings = aiSettings;
    }

    public async Task RunAsync()
    {
        Console.WriteLine("\n==============================================");
        Console.WriteLine("Welcome to Feature Wise project estimation.");
        Console.WriteLine("==============================================");
        Console.WriteLine("\nPlease provide the project details for estimation. (Type 'exit' to quit.)");

        while (true)
        {
            Console.Write("You : ");
            var userInput = Console.ReadLine();

            // Ignore empty input and keep the chat loop active.
            if (string.IsNullOrWhiteSpace(userInput))
                continue;

            // End the session when the user enters exit, without regard to letter casing.
            if (userInput.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Goodbye!");
                break;
            }

            // Add System prompt to the messages list for context.
            _messages =
            [
                new APIMessageModel{
                       Role = "system",
                       Content = """
                                 You are a software project estimation assistant.

                                 Analyse the user's software project requirements.
                                 
                                 Break the project into individual features.
                                 
                                 For each feature, estimate:
                                 - Analysis hours
                                 - Development hours
                                 - Testing hours
                                 - Deployment hours
                                 
                                 Return the result as valid JSON only.
                                 
                                 Use this exact JSON structure:
                                 
                                 {
                                   "projectName": "Project name",
                                   "features": [
                                     {
                                       "featureName": "Feature name",
                                       "hourlyRate": 500,
                                       "analysisHours": 2,
                                       "developmentHours": 5,
                                       "testingHours": 2,
                                       "deploymentHours": 1
                                     }
                                   ]
                                 }
                                 
                                 Rules:
                                 - Return only JSON.
                                 - Do not use Markdown code fences.
                                 - All hour values must be numbers.
                                 - Do not include totalHours in the JSON.
                                 - Do not include explanations outside JSON.
                                 - Do not invent features that the user did not request.
                                  
                                  Do not calculate totals or costs yourself, do not display internal reasoning or step by step thoughts..
                                 """
                },
            ];

            var response = await HandleRequestResponseAsync(userInput);

            _conversation = _messages.Skip(1).ToList();
            
            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var estimation = JsonSerializer.Deserialize<ProjectEstimationModel>(response, jsonOptions);

            if (estimation == null)
            {
                throw new InvalidOperationException(
                    "Unable to deserialize project estimation."
                );
            }

            Console.WriteLine("\n========== PROJECT ESTIMATION ==========");

            Console.WriteLine($"Project: {estimation.ProjectName}");
            foreach (var feature in estimation.Features)
            {
                Console.WriteLine($"\nFeature: {feature.FeatureName}");
                Console.WriteLine($"Analysis: {feature.AnalysisHours}");
                Console.WriteLine($"Development: {feature.DevelopmentHours}");
                Console.WriteLine($"Testing: {feature.TestingHours}");
                Console.WriteLine($"Deployment: {feature.DeploymentHours}");
                Console.WriteLine($"Feature Total: {feature.TotalHours}");
                Console.WriteLine($"Feature Cost: ₹{feature.TotalCost:N2}");
            }


            Console.WriteLine("\nTotal Project Hours: " +
                estimation.TotalProjectHours);
            Console.WriteLine($"Total Project Cost: ₹{estimation.TotalProjectCost:N2}");

            Console.WriteLine("========================================");
        }
    }

    private async Task<string> HandleRequestResponseAsync(string userInput)
    {
        _messages.AddRange(_conversation);
        _messages.Add(new APIMessageModel { Role = "user", Content = userInput });

        for (int i = 0; i < MaxToolIterations; i++)
        {
            var requestModel = new APIRequestModel
            {
                Model = _aiSettings.Model,
                Messages = _messages,
                Tools = RegisterTools(),
                Stream = false,
                Think = true,
                Options =
            {
                Temperature = 0.7,
                NumPredict = 1024
            }
            };

            using var response = await _openAIService.SendRequestAsync(requestModel);
            
            var responseModel = await response.Content.ReadFromJsonAsync<APIResponseModel>();
            
            var assistantMessage = responseModel?.Message
                    ?? throw new InvalidOperationException("The AI provider returned no message.");

            if (assistantMessage?.ToolCalls is { Count: > 0 } ToolCalls)
            {
                _messages.Add(assistantMessage);

                foreach (var toolCall in ToolCalls)
                {
                    var function = toolCall.Function
                                ?? throw new InvalidOperationException("The AI provider returned a tool call without a function.");

                    Console.WriteLine("\n========== TOOL EXECUTION ==========");
                    Console.WriteLine($"Tool Name: {function.Name}");
                    Console.WriteLine($"Arguments: {function.Arguments}");


                    var toolResponse = _toolRegistry.ExecuteTool(function.Name, function.Arguments);

                    Console.WriteLine($"C# Result: {toolResponse}");
                    Console.WriteLine("====================================");

                    // Add the tool response to the messages list for context.
                    _messages.Add(new APIMessageModel
                    {
                        Role = "tool",
                        ToolName = function.Name,
                        Content = $"Tool '{function.Name}' executed with response: {toolResponse}"
                    });
                }
                continue; // Continue to the next iteration to allow the AI to process the tool response.
            }

            var answer = assistantMessage?.Content;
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
