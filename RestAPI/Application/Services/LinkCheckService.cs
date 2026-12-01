using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using RestAPI.Application.Interfaces;
using RestAPI.Application.Options;
using RestAPI.Models;

namespace RestAPI.Application.Services
{
    // Link check + alert delivery with spam protection (cooldown)
    public class LinkCheckService : ILinkCheckService
    {
        private readonly ILinkChecker _linkChecker;
        private readonly INotificationService _notification;
        private readonly MonitoringOptions _options;
        private readonly ILogger<LinkCheckService> _logger;

        // Last alert time per link (kept in process memory)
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

        // Checks a link and alerts if it is unavailable (no more often than the cooldown)
        public async Task<CheckResultDto> CheckAndNotifyAsync(string url, CancellationToken ct = default)
        {
            var result = await _linkChecker.CheckAsync(url, ct);

            if (IsUnavailable(result))
            {
                await NotifyIfCooldownPassedAsync(result, ct);
            }
            else
            {
                // The link works again — reset the cooldown
                // so the next failure alerts immediately
                _lastAlert.TryRemove(url, out _);
            }

            return result;
        }

        // A link is considered down on status >= 400 or a network error (0)
        private static bool IsUnavailable(CheckResultDto result)
        {
            return result.StatusCode is null or 0 or >= 400;
        }

        private async Task NotifyIfCooldownPassedAsync(CheckResultDto result, CancellationToken ct)
        {
            var cooldown = TimeSpan.FromMinutes(Math.Max(0, _options.AlertCooldownMinutes));
            var now = DateTime.UtcNow;

            // Cooldown = 0 means "no limit"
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
                // Do not record the time — retry on the next cycle
                _logger.LogWarning("Не удалось отправить алерт по {Url}", result.Link);
            }
        }
    }
}
