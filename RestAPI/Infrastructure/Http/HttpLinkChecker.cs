using RestAPI.Application.Interfaces;
using RestAPI.Models;

namespace RestAPI.Infrastructure.Http
{
    // Проверка доступности ссылок через HTTP (IHttpClientFactory, без статики)
    public class HttpLinkChecker : ILinkChecker
    {
        public const string HttpClientName = "LinkChecker";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<HttpLinkChecker> _logger;

        public HttpLinkChecker(IHttpClientFactory httpClientFactory, ILogger<HttpLinkChecker> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        // Проверяет одну ссылку. Ошибка сети не бросает исключение,
        // а возвращается как StatusCode = 0 + текст ошибки.
        public async Task<CheckResultDto> CheckAsync(string url, CancellationToken ct = default)
        {
            var validUrl = NormalizeUrl(url);

            try
            {
                var client = _httpClientFactory.CreateClient(HttpClientName);
                using var response = await client.GetAsync(validUrl, ct);

                var statusCode = (int)response.StatusCode;
                _logger.LogInformation("URL: {Url} -> Статус: {Status}", url, statusCode);

                return new CheckResultDto
                {
                    Link = url, // Возвращаем оригинальную ссылку
                    StatusCode = statusCode
                };
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Остановка приложения — не считаем это ошибкой ссылки
                throw;
            }
            catch (Exception ex)
            {
                // Сайт недоступен (нет DNS, таймаут и т.п.) — цикл не прерываем
                _logger.LogWarning("Ошибка при запросе к {Url}: {Message}", url, ex.Message);

                return new CheckResultDto
                {
                    Link = url,
                    StatusCode = 0,
                    Error = ex.Message
                };
            }
        }

        // Проверяет список ссылок последовательно
        public async Task<List<CheckResultDto>> CheckManyAsync(IEnumerable<string> urls, CancellationToken ct = default)
        {
            var results = new List<CheckResultDto>();

            foreach (var url in urls)
            {
                results.Add(await CheckAsync(url, ct));
            }

            return results;
        }

        // Принудительно добавляем https://, если протокола нет
        private static string NormalizeUrl(string url)
        {
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return "https://" + url;
            }

            return url;
        }
    }
}
