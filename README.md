# First-AI-Agent

Here we using 3 different workflow to communicate using Ollama.
## Workflow  Http vs SDK

`OllamaSharp` .NET SDK/client library for communicating with Ollama using OllamaApiClient through the IChatClient abstraction.

`Ollama.NET` SDK/client library. It is using OllamaClient to communicates with Ollama's Http API, uses Ollama.NET’s OllamaClient.

`Http` direct HTTP API usage to communicate with Ollama, sends requests directly to /api/chat

## Workflow supported packages.

`OllamaSharp SDK` - OllamaSharp , Microsoft.Extensions.AI

`Ollama.NET SDK` - Ollama.NET

`HTTP` (Raw Ollama) - HttpClient,System.Net.Http.Json,Microsoft.Extensions.Http

```All three Ollama approaches communicate with Ollama over HTTP underneath; “raw HTTP” means your code constructs and sends the API requests directly rather than using an Ollama SDK.
```

## Configuration

Set `Agent:Workflow` in `appsettings.json` to select the implementation:

- `OllamaHttpChat` uses the raw Ollama `/api/chat` HTTP API.
- `OllamaSharpChat` uses the OllamaSharp client.
- `OllamaNetChat` uses the Ollama.NET client.
- `OllamaHttpProjectEstimation` uses the raw Ollama `/api/chat` API for project tool-calling.
- `OllamaHttpFeatureWiseEstimation` uses the raw Ollama `/api/chat` API for feature-wise estimation.

All workflows use the configured `AIConfiguration:Model` and `AIConfiguration:BaseUrl`.

`Agent:MaxIterations` limits the tool-calling loop. Start Ollama and make sure the configured model is available before running the app.

```powershell
dotnet run
```
