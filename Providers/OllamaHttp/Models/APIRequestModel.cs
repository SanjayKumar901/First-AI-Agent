namespace AgentApp.Providers.OllamaHttp.Models
{
  public class APIRequestModel
  {
    public string Model { get; set; } = "";
    public List<APIMessageModel> Messages { get; set; } = [];
    public object[] Tools { get; set; } = [];
    public bool Stream { get; set; } = true;
    public bool Think { get; set; } = false;
    public Options Options { get; set; } = new Options();
  }  

  public class Options
  {
    public double Temperature { get; set; } = 0;
    public int NumPredict { get; set; } = 4096;
  }
}
