using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using RestAPI.Application.Interfaces;
using RestAPI.Application.Options;
using RestAPI.Models;

namespace RestAPI.Application.Services
{
    // Проверка ссылки + отправка алерта с защитой от спама (cooldown)
    public class LinkCheckService : ILinkCheckService
    {
        private readonly ILinkChecker _linkChecker;
        private readonly INotificationService _notification;
        private readonly MonitoringOptions _options;
        private readonly ILogger<LinkCheckService> _logger;

        // Время последнего алерта по каждой ссылке (живёт в памяти процесса)
        private readonly ConcurrentDictionary<string, DateTime> _lastAlert =
            new(StringComparer.OrdinalIgnoreCase);

        public LinkCheckService(
            ILinkChecker linkChecker,
            INotificationService notification,
            IOptions<MonitoringOptions> options,
            ILogger<LinkCheckService> logger)
        {
            _linkChecker = linkChecker;
            _notification = notification;
            _options = options.Value;
            _logger = logger;
        }

        // Проверяет ссылку и, если она недоступна, отправляет алерт (не чаще cooldown)
        public async Task<CheckResultDto> CheckAndNotifyAsync(string url, CancellationToken ct = default)
        {
            var result = await _linkChecker.CheckAsync(url, ct);

            if (IsUnavailable(result))
            {
                await NotifyIfCooldownPassedAsync(result, ct);
            }
            else
            {
                // Ссылка снова работает — сбрасываем cooldown,
                // чтобы следующее падение сразу дало алерт
                _lastAlert.TryRemove(url, out _);
            }

            return result;
        }

        // Ссылка считается упавшей при статусе >= 400 или при ошибке сети (0)
        private static bool IsUnavailable(CheckResultDto result)
        {
            return result.StatusCode is null or 0 or >= 400;
        }

        private async Task NotifyIfCooldownPassedAsync(CheckResultDto result, CancellationToken ct)
        {
            var cooldown = TimeSpan.FromMinutes(Math.Max(0, _options.AlertCooldownMinutes));
            var now = DateTime.UtcNow;

            // Cooldown = 0 означает «не ограничивать»
            if (cooldown > TimeSpan.Zero &&
                _lastAlert.TryGetValue(result.Link, out var lastTime) &&
                now - lastTime < cooldown)
            {
                _logger.LogDebug("Алерт по {Url} пропущен: cooldown ещё не истёк", result.Link);
                return;
            }

            var sent = await _notification.SendAlertAsync(
                result.Link,
                result.StatusCode ?? 0,
                result.Error,
                ct);

            if (sent)
            {
                _lastAlert[result.Link] = now;
            }
            else
            {
                // Не запоминаем время — попробуем отправить на следующем цикле
                _logger.LogWarning("Не удалось отправить алерт по {Url}", result.Link);
            }
        }
    }
}
