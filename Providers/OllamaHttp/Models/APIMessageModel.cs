

namespace AgentApp.Providers.OllamaHttp.Models
{
  using System.Text.Json;
  using System.Text.Json.Serialization;
  
  public class APIMessageModel
  {
    public string Role { get; set; } = "";
    public string Content { get; set; } = "";
    [JsonPropertyName("tool_calls")]
    public List<ToolCall>? ToolCalls { get; set; }
    [JsonPropertyName("tool_name")]
    public string? ToolName { get; set; } = null;
  }  

  public class ToolCall
  {
    public FunctionCall? Function { get; set; }
  }

  public class FunctionCall
  {
    public string Name { get; set; } = "";
    public JsonElement Arguments { get; set; }
  }
}
