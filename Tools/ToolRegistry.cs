
namespace AgentApp.Tools
{
    using System.Text.Json;

    public class ToolRegistry
    {
        private readonly ProjectEstimationTools _tools;

        public ToolRegistry(ProjectEstimationTools tools)
        {
            _tools = tools;
        }

        public string ExecuteTool(string toolName, JsonElement arguments)
        {
            switch (toolName)
            {
                case "calculate_project_hours":

                    double analysis = arguments
                        .GetProperty("analysisHours").GetDouble();

                    double development = arguments
                        .GetProperty("developmentHours").GetDouble();

                    double testing = arguments
                        .GetProperty("testingHours").GetDouble();

                    double deployment = arguments
                        .GetProperty("deploymentHours").GetDouble();

                    return _tools.CalculateProjectHours(analysis, development, testing, deployment).ToString(System.Globalization.CultureInfo.InvariantCulture);

                case "calculate_development_cost":

                    double hours = arguments
                        .GetProperty("totalHours").GetDouble();

                    double rate = arguments
                        .GetProperty("hourlyRate").GetDouble();

                    return _tools.CalculateDevelopmentCost(hours, rate).ToString(System.Globalization.CultureInfo.InvariantCulture);

                default:
                    throw new NotSupportedException(
                        $"Tool '{toolName}' is not registered."
                    );
            }
        }

        public object[] GetToolDefinitions() =>
        [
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
                            totalHours = new { type = "number", description = "Total project hours" },
                            hourlyRate = new { type = "number", description = "Hourly rate in rupees" }
                        },
                        required = new[] { "totalHours", "hourlyRate" }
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
        ];
    }
}
