namespace RestAPI.Interface
{
    public interface ISendMessage
    {
        Task<bool> SendMessageAsync(string messageText);
    }
}
