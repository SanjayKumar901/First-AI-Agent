namespace AgentApp.Models;
public class FeatureEstimationModel
{
    public string FeatureName { get; set; } = string.Empty;

    public double HourlyRate { get; set; } 

    public double AnalysisHours { get; set; }

    public double DevelopmentHours { get; set; }

    public double TestingHours { get; set; }

    public double DeploymentHours { get; set; }

    public double TotalHours =>
        AnalysisHours +
        DevelopmentHours +
        TestingHours +
        DeploymentHours;

    public double TotalCost => TotalHours * HourlyRate;
}
