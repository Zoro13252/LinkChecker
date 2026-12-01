using RestAPI.Models;

namespace RestAPI.Application.Interfaces
{
    // Проверка доступности ссылок
    public interface ILinkChecker
    {
        Task<CheckResultDto> CheckAsync(string url, CancellationToken ct = default);

        Task<List<CheckResultDto>> CheckManyAsync(IEnumerable<string> urls, CancellationToken ct = default);
    }
}
