namespace AgentApp.Interfaces;
public class IChatClientService
{
  Task<HttpResponseMessage> GetResponseAsync(string userInput);
}
