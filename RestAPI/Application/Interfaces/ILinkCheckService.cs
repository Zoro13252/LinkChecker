using RestAPI.Models;

namespace RestAPI.Application.Interfaces
{
    // Checks a link and sends an alert (with spam protection)
    public interface ILinkCheckService
    {
        Task<CheckResultDto> CheckAndNotifyAsync(string url, CancellationToken ct = default);
    }
}
