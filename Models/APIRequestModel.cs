namespace AgentApp.Models
{
  public class APIRequestModel
  {
    public string Model { get; set; } = "";
    public List<APIMessageModel> Messages { get; set; } = [];
    public bool Stream { get; set; } = true;
    public bool Think { get; set; } = false;
  }  
}
