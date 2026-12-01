using System.Text;
using RestAPI.Application.Interfaces;

namespace RestAPI.Application.Services
{
    // Sends a notification to every enabled channel (Telegram, email, ...).
    // Returns true if at least one channel delivered the message.
    public class CompositeNotificationService : INotificationService
    {
        private readonly IReadOnlyList<INotificationChannel> _channels;
        private readonly ILogger<CompositeNotificationService> _logger;

        public CompositeNotificationService(
            IEnumerable<INotificationChannel> channels,
            ILogger<CompositeNotificationService> logger)
        {
            _channels = channels.Where(channel => channel.IsEnabled).ToList();
            _logger = logger;
        }

        public async Task<bool> SendAsync(string message, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(message))
                return false;

            if (_channels.Count == 0)
            {
                _logger.LogWarning("Нет включённых каналов уведомлений");
                return false;
            }

            var anySent = false;

            foreach (var channel in _channels)
            {
                try
                {
                    var sent = await channel.SendAsync(message, ct);

                    if (sent)
                    {
                        anySent = true;
                    }
                    else
                    {
                        _logger.LogWarning(
                            "Канал {Channel} не отправил уведомление",
                            channel.Name);
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка канала уведомлений {Channel}", channel.Name);
                }
            }

            return anySent;
        }

        public Task<bool> SendAlertAsync(
            string url,
            int statusCode,
            string? error = null,
            CancellationToken ct = default)
        {
            return SendAsync(BuildAlertText(url, statusCode, error), ct);
        }

        // Human-readable alert text: URL + status code + error
        private static string BuildAlertText(string url, int statusCode, string? error)
        {
            var sb = new StringBuilder();
            sb.AppendLine("⚠️ Ссылка недоступна");
            sb.AppendLine($"URL: {url}");
            sb.AppendLine(statusCode <= 0
                ? "Статус: нет ответа"
                : $"Статус: {statusCode}");

            if (!string.IsNullOrWhiteSpace(error))
                sb.AppendLine($"Ошибка: {error}");

            sb.Append($"Время (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}");

            return sb.ToString();
        }
    }
}
