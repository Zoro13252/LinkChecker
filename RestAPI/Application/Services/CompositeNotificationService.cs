using System.Text;
using RestAPI.Application.Interfaces;

namespace RestAPI.Application.Services
{
    // Рассылает уведомление во все включённые каналы (Telegram, email, ...).
    // Возвращает true, если сообщение ушло хотя бы в один канал.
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

        // Понятный текст алерта: URL + статус-код + ошибка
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
