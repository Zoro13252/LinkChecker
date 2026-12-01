namespace RestAPI.Application.Interfaces
{
    // A single notification delivery channel (Telegram, email, etc.)
    public interface INotificationChannel
    {
        // Channel name used in logs and test endpoints
        string Name { get; }

        // Whether the channel is currently enabled
        bool IsEnabled { get; }

        // Sends an arbitrary message. false means delivery failed.
        Task<bool> SendAsync(string message, CancellationToken ct = default);
    }
}
