namespace AgentApp.Tools;

public class ProjectEstimationTools
{
    public double CalculateProjectHours(
        double analysisHours,
        double developmentHours,
        double testingHours,
        double deploymentHours)
    {
        return analysisHours
             + developmentHours
             + testingHours
             + deploymentHours;
    }

    public double CalculateDevelopmentCost(
        double totalHours,
        double hourlyRate)
    {
        return totalHours * hourlyRate;
    }
}
