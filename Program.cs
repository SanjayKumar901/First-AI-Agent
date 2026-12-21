// See https://aka.ms/new-console-template for more information

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using AgentApp.Configuration;
using AgentApp.Interfaces;
using AgentApp.Services;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json",
        optional: false,
        reloadOnChange: true)
    .Build();

var aiSettings = configuration.GetSection("AI").Get<ConfigurationModel>();

if (aiSettings is null)
{
    Console.WriteLine("Error: The AI configuration section is missing or invalid.");
    return;
}

var services = new ServiceCollection();
services.AddSingleton(aiSettings);
services.AddHttpClient<IHttpClientService, HttpClientService>(client =>
{
    client.BaseAddress = new Uri(aiSettings.BaseUrl);
    client.Timeout = TimeSpan.FromMinutes(5);
});
services.AddTransient<OpenAIService>();
services.AddTransient<ChatService>();

using var serviceProvider = services.BuildServiceProvider();
await serviceProvider.GetRequiredService<ChatService>().RunAsync();