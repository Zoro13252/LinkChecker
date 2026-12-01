using RestAPI.Models;

namespace RestAPI.Application.Interfaces
{
    // Link availability checks
    public interface ILinkChecker
    {
        Task<CheckResultDto> CheckAsync(string url, CancellationToken ct = default);

        Task<List<CheckResultDto>> CheckManyAsync(IEnumerable<string> urls, CancellationToken ct = default);
    }
}
