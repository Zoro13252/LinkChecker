using Microsoft.Extensions.Options;
using RestAPI.Application.Interfaces;
using RestAPI.Application.Options;
using RestAPI.Models;

namespace RestAPI.Workers
{
    // Фоновый мониторинг: периодически проверяет активные ссылки и шлёт алерты.
    // Работает только через интерфейсы прикладного слоя.
    public class LinkMonitorWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILinkCheckService _linkCheckService;
        private readonly MonitoringOptions _options;
        private readonly ILogger<LinkMonitorWorker> _logger;

        public LinkMonitorWorker(
            IServiceScopeFactory scopeFactory,
            ILinkCheckService linkCheckService,
            IOptions<MonitoringOptions> options,
            ILogger<LinkMonitorWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _linkCheckService = linkCheckService;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var interval = TimeSpan.FromSeconds(Math.Max(1, _options.CheckIntervalSeconds));
            _logger.LogInformation("Мониторинг ссылок запущен. Интервал проверки: {Interval} c.", interval.TotalSeconds);

            // Цикл работает, пока приложение не остановят
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Scope нужен для работы со scoped-сервисами (DbContext)
                    using var scope = _scopeFactory.CreateScope();
                    var linkService = scope.ServiceProvider.GetRequiredService<ILinkService>();

                    var links = await linkService.GetActiveLinksAsync(stoppingToken);
                    _logger.LogInformation("Проверяем ссылок: {Count}", links.Count);

                    var results = new List<CheckResultDto>(links.Count);

                    foreach (var link in links)
                    {
                        results.Add(await _linkCheckService.CheckAndNotifyAsync(link.Link, stoppingToken));
                    }

                    // Сохраняем время проверки и последний статус-код
                    await linkService.SaveCheckResultsAsync(results, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка в работе воркера");
                }

                try
                {
                    await Task.Delay(interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
