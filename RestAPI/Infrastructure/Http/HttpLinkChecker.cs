using RestAPI.Application.Interfaces;
using RestAPI.Models;

namespace RestAPI.Infrastructure.Http
{
    // HTTP link availability checks (IHttpClientFactory, no statics)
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

        // Checks one link. Network errors do not throw;
        // they are returned as StatusCode = 0 plus the error text.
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
                    Link = url, // Return the original link
                    StatusCode = statusCode
                };
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // App shutdown — not a link error
                throw;
            }
            catch (Exception ex)
            {
                // Site unavailable (DNS, timeout, etc.) — do not break the loop
                _logger.LogWarning("Ошибка при запросе к {Url}: {Message}", url, ex.Message);

                return new CheckResultDto
                {
                    Link = url,
                    StatusCode = 0,
                    Error = ex.Message
                };
            }
        }

        // Checks a list of links sequentially
        public async Task<List<CheckResultDto>> CheckManyAsync(IEnumerable<string> urls, CancellationToken ct = default)
        {
            var results = new List<CheckResultDto>();

            foreach (var url in urls)
            {
                results.Add(await CheckAsync(url, ct));
            }

            return results;
        }

        // Force https:// when the URL has no scheme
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
