namespace AgentApp.Models;

public class ProjectEstimationModel
{
    public string ProjectName { get; set; } = string.Empty;

    public double HourlyRate { get; set; }

    public List<FeatureEstimationModel> Features { get; set; } = [];

    public double TotalAnalysisHours =>
        Features.Sum(x => x.AnalysisHours);

    public double TotalDevelopmentHours =>
        Features.Sum(x => x.DevelopmentHours);

    public double TotalTestingHours =>
        Features.Sum(x => x.TestingHours);

    public double TotalDeploymentHours =>
        Features.Sum(x => x.DeploymentHours);

    public double TotalProjectHours =>
        Features.Sum(x => x.TotalHours);

    public double TotalProjectCost =>
        Features.Sum(x => x.TotalCost);
}
