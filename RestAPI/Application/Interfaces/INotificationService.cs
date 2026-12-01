namespace RestAPI.Application.Interfaces
{
    // Sends notifications to all enabled channels (Telegram, email, ...)
    public interface INotificationService
    {
        // Arbitrary message
        Task<bool> SendAsync(string message, CancellationToken ct = default);

        // Alert about an unavailable link: URL + status code + error
        Task<bool> SendAlertAsync(string url, int statusCode, string? error = null, CancellationToken ct = default);
    }
}
