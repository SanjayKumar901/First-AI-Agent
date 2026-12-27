// See https://aka.ms/new-console-template for more information

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using AgentApp.Configuration;
using AgentApp.Interfaces;
using AgentApp.Services;
using AgentApp.Tools;
using OllamaSharp;
using Microsoft.Extensions.AI;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json",
        optional: false,
        reloadOnChange: true)
    .Build();

var aiSettings = configuration.GetSection("AIConfiguration").Get<ConfigurationModel>();

if (aiSettings is null)
{
    Console.WriteLine("Error: The AI configuration section is missing or invalid.");
    return;
}

var services = new ServiceCollection();
services.AddSingleton(aiSettings);

#region AgentApp using HttpRequest.
// services.AddHttpClient<IHttpClientService, HttpClientService>(client =>
// {
//     client.BaseAddress = new Uri(aiSettings.BaseUrl);
//     client.Timeout = TimeSpan.FromMinutes(10);
// });
// services.AddTransient<OpenAIService>();
// services.AddTransient<ChatService>();
// services.AddTransient<ProjectEstimationService>();
// services.AddTransient<ProjectEstimationFeatureWise>();
// services.AddTransient<ProjectEstimationTools>();
// services.AddTransient<ToolRegistry>();

// using var serviceProvider = services.BuildServiceProvider();

// await serviceProvider.GetRequiredService<ChatService>().RunAsync(); // Simple chat service for testing (Http based)
// //await serviceProvider.GetRequiredService<ProjectEstimationService>().RunAsync();  // Project estimation service for the AI agent (Http based)
// //await serviceProvider.GetRequiredService<ProjectEstimationFeatureWise>().RunAsync();  // Project estimation feature-wise service for the AI agent (Http based)

#endregion

#region Agent App using IChatClient (Microsoft.extenstion.ai)
using var serviceProvider = services.BuildServiceProvider();
IChatClient chatClient = new OllamaApiClient(
    new Uri("http://localhost:11434"),
    "llama3.2"
);

Console.WriteLine("Connected to Ollama API at http://localhost:11434 using model 'llama3.2'.");
var response = await chatClient.GetResponseAsync(
    "Explain dependency injection in C#"
);

Console.WriteLine(response);

#endregion