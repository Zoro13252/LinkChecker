using RestAPI.Models;

namespace RestAPI.Application.Interfaces
{
    // Работа со ссылками: добавление, чтение, сохранение результатов проверки
    public interface ILinkService
    {
        Task<BulkAddResult> AddLinksAsync(AddLinksDTO request, CancellationToken ct = default);

        // Все сохранённые ссылки (для ручной проверки)
        Task<List<string>> GetAllLinksAsync(CancellationToken ct = default);

        // Только активные ссылки (для фонового воркера)
        Task<List<LinksModel>> GetActiveLinksAsync(CancellationToken ct = default);

        // Сохраняет LastCheckedAt / LastStatusCode после проверки
        Task SaveCheckResultsAsync(IReadOnlyCollection<CheckResultDto> results, CancellationToken ct = default);
    }
}
