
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
    }
}
