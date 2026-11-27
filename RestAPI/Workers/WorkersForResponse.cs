using RestAPI.DataBase;
using Microsoft.EntityFrameworkCore;
using RestAPI.Interface;
namespace RestAPI.Workers
{
    public class WorkersForResponse : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly IHttpClientFactory httpClientFactory;
        private readonly ILogger<WorkersForResponse> logger;
        private readonly ISendMessage sendMessage;
        public WorkersForResponse(
            IServiceScopeFactory scopeFactory,
            IHttpClientFactory httpClientFactory,
            ILogger<WorkersForResponse> logger,
            ISendMessage sendMessage)
        {
            this.scopeFactory = scopeFactory;
            this.httpClientFactory = httpClientFactory;
            this.logger = logger;
            this.sendMessage = sendMessage;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {

            // Цикл работает, пока приложение не остановят
            while (!stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation("Запуск фоновой проверки ссылок...");

                try
                {
                    // Создаем область видимости (Scope) для работы с базой данных
                    using var scope = scopeFactory.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<DataBaseContext>();

                    // Достаем ссылки из PostgreSQL
                    var links = await dbContext.Links
                        .Select(l => l.Link)
                        .ToListAsync(stoppingToken);

                    var client = httpClientFactory.CreateClient();

                    foreach (var url in links)
                    {
                        try
                        {
                            using var response = await client.GetAsync(url, stoppingToken);
                            int statusCode = (int)response.StatusCode;
                            logger.LogInformation("URL: {Url} -> Статус: {Status}", url, statusCode);
                            if (statusCode >= 400)
                            {
                                await sendMessage.SendMessageAsync("Error");
                            }
                        }
                        catch (Exception ex)
                        {
                            logger.LogWarning("Ошибка при запросе к {Url}: {Message}", url, ex.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Ошибка в работе воркера");
                }

                // Ждем 30 секунд перед следующей проверкой (не блокируя поток)
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }
}
