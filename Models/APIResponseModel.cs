namespace AgentApp.Models
{
   public class APIResponseModel
   {
       public APIResponseMessageModel? Message { get; set; }
   }
   
   public class APIResponseMessageModel
   {
       public string? Content { get; set; }
   }
}