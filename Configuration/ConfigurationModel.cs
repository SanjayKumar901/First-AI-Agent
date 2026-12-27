namespace AgentApp.Configuration
{
    public sealed class ConfigurationModel
    {
        public string Model { get; set; } = "";
        public string BaseUrl { get; set; } = "";
    }

    public sealed class AgentConfiguration
    {
        public string Workflow { get; set; } = "OllamaHttpChat";
        public int MaxIterations { get; set; } = 5;
    }
}
