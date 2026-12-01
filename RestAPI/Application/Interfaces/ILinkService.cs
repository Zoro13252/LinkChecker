using RestAPI.Models;

namespace RestAPI.Application.Interfaces
{
    // Link operations: add, read, and persist check results
    public interface ILinkService
    {
        Task<BulkAddResult> AddLinksAsync(AddLinksDTO request, CancellationToken ct = default);

        // All stored links (for manual checks)
        Task<List<string>> GetAllLinksAsync(CancellationToken ct = default);

        // Active links only (for the background worker)
        Task<List<LinksModel>> GetActiveLinksAsync(CancellationToken ct = default);

        // Persists LastCheckedAt / LastStatusCode after a check
        Task SaveCheckResultsAsync(IReadOnlyCollection<CheckResultDto> results, CancellationToken ct = default);
    }
}
