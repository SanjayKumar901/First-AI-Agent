using AgentApp.Configuration;
using AgentApp.Providers.OllamaHttp;
using AgentApp.Providers.OllamaNet;
using AgentApp.Providers.OllamaSharp;
using AgentApp.Services;
using AgentApp.Tools;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var aiSettings = configuration.GetSection("AIConfiguration").Get<ConfigurationModel>()
    ?? throw new InvalidOperationException("The AIConfiguration section is missing.");
var agentSettings = configuration.GetSection("Agent").Get<AgentConfiguration>()
    ?? throw new InvalidOperationException("The Agent section is missing.");

if (!Uri.TryCreate(aiSettings.BaseUrl, UriKind.Absolute, out var baseUri))
{
    throw new InvalidOperationException("AIConfiguration:BaseUrl must be an absolute URL.");
}

if (string.IsNullOrWhiteSpace(aiSettings.Model))
{
    throw new InvalidOperationException("AIConfiguration:Model must be configured.");
}

if (agentSettings.MaxIterations < 1)
{
    throw new InvalidOperationException("Agent:MaxIterations must be greater than zero.");
}

var services = new ServiceCollection();
services.AddSingleton(aiSettings);
services.AddSingleton(agentSettings);
void AddOllamaHttpClient()
{
    services.AddHttpClient<IHttpClientService, HttpClientService>(client =>
    {
        client.BaseAddress = baseUri;
        client.Timeout = TimeSpan.FromMinutes(10);
    });
    services.AddTransient<OllamaHttpChatClientService>();
    services.AddTransient<OllamaHttpChatService>();
}

void AddEstimationTools()
{
    services.AddSingleton<ProjectEstimationTools>();
    services.AddTransient<OllamaHttpProjectEstimationService>();
    services.AddTransient<OllamaHttpFeatureWiseEstimationService>();
    services.AddSingleton<ToolRegistry>();
}

void AddOllamaSharpClient()
{
    services.AddSingleton<OllamaSharpChatClientService>();
    services.AddTransient<ChatSessionRunner>();
    services.AddTransient<OllamaSharpChatService>(); 
}

void AddOllamaNetClient()
{
    services.AddSingleton<OllamaNetChatClientService>();
    services.AddTransient<ChatSessionRunner>();
    services.AddTransient<OllamaNetChatService>(); 
}

async Task RunWorkflow(Func<IServiceProvider, Task> run)
{
    using var serviceProvider = services.BuildServiceProvider();
    await run(serviceProvider);
}

switch (agentSettings.Workflow.Trim().ToLowerInvariant())
{
    case "ollamahttpchat":  //It will use OllamaHttp
        AddOllamaHttpClient();
        await RunWorkflow(provider =>
            provider.GetRequiredService<OllamaHttpChatService>().RunAsync());
        break;

    case "ollamahttpprojectestimation": //It will use OllamaHttp
        AddOllamaHttpClient();
        AddEstimationTools();
        await RunWorkflow(provider =>
            provider.GetRequiredService<OllamaHttpProjectEstimationService>().RunAsync());
        break;

    case "ollamahttpfeaturewiseestimation": //It will use OllamaHttp
        AddOllamaHttpClient();
        AddEstimationTools();
        await RunWorkflow(provider =>
            provider.GetRequiredService<OllamaHttpFeatureWiseEstimationService>().RunAsync());
        break;

    case "ollamasharpchat":  //It will use OllamaSharp
        AddOllamaSharpClient();
        await RunWorkflow(provider =>
            provider.GetRequiredService<OllamaSharpChatService>().RunAsync());
        break;

    case "ollamanetchat":  // It will use OllamaNet
        AddOllamaNetClient();
        await RunWorkflow(provider =>
            provider.GetRequiredService<OllamaNetChatService>().RunAsync());
        break;

    default:
        throw new InvalidOperationException(
            "Agent:Workflow must be 'OllamaHttpChat', 'OllamaHttpProjectEstimation', " +
            "'OllamaHttpFeatureWiseEstimation', 'OllamaSharpChat', or 'OllamaNetChat'.");
}
