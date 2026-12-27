namespace AgentApp.Services;

//Example User Input 1: Estimate a simple Employee Management System. Features:1. Login,2. Employee CRUD. Hourly rate: 800.
    
using System.Net.Http.Json;
using System.Text.Json;
using AgentApp.Configuration;
using AgentApp.Models;
using AgentApp.Providers.OllamaHttp;
using AgentApp.Providers.OllamaHttp.Models;
using AgentApp.Tools;

public sealed class OllamaHttpFeatureWiseEstimation
{
    private readonly OllamaHttpChatClientService _ollamaHttpChatClientService;
    private readonly ToolRegistry _toolRegistry;
    private readonly ConfigurationModel _aiSettings;
    private readonly AgentConfiguration _agentSettings;

    public OllamaHttpFeatureWiseEstimation(
        OllamaHttpChatClientService ollamaHttpChatClientService,
        ToolRegistry toolRegistry,
        ConfigurationModel aiSettings,
        AgentConfiguration agentSettings)
    {
        _ollamaHttpChatClientService = ollamaHttpChatClientService;
        _toolRegistry = toolRegistry;
        _aiSettings = aiSettings;
        _agentSettings = agentSettings;
    }

    public async Task RunAsync()
    {
        Console.WriteLine("\n==============================================");
        Console.WriteLine("Welcome to Feature Wise project estimation.");
        Console.WriteLine("==============================================");
        Console.WriteLine("\nPlease provide the project details for estimation. (Type 'exit' to quit.)");

        var conversation = new List<APIMessageModel>();

        while (true)
        {
            Console.Write("You : ");
            var userInput = Console.ReadLine();

            if (userInput is null)
                break;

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
            List<APIMessageModel> messages =
            [
                new APIMessageModel
                {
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

                        Return the result as valid JSON only using this structure:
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
                        - Return only JSON, without Markdown fences or explanations.
                        - All hour values must be numbers.
                        - Do not include totalHours in the JSON.
                        - Do not invent features the user did not request.
                        - Do not calculate totals or costs; the application calculates them.
                        - Do not provide internal reasoning.
                        """
                }
            ];

            messages.AddRange(conversation);
            var response = await HandleRequestResponseAsync(userInput, messages);
            conversation = messages.Skip(1).ToList();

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

    private async Task<string> HandleRequestResponseAsync(
        string userInput,
        List<APIMessageModel> messages)
    {
        messages.Add(new APIMessageModel { Role = "user", Content = userInput });

        for (int i = 0; i < _agentSettings.MaxIterations; i++)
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
                        Temperature = 0.7,
                        NumPredict = 1024
                    }
            };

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
                    var toolResponse = _toolRegistry.ExecuteTool(function.Name, function.Arguments);

                    Console.WriteLine($"C# Result: {toolResponse}");
                    Console.WriteLine("====================================");

                    // Add the tool response to the messages list for context.
                    messages.Add(new APIMessageModel
                    {
                        Role = "tool",
                        ToolName = function.Name,
                        Content = $"Tool '{function.Name}' executed with response: {toolResponse}"
                    });
                }
                continue; // Continue to the next iteration to allow the AI to process the tool response.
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
