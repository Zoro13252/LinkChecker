using RestAPI.Models;

namespace RestAPI.Application.Interfaces
{
    // Проверка ссылки с отправкой алерта (и защитой от спама)
    public interface ILinkCheckService
    {
        Task<CheckResultDto> CheckAndNotifyAsync(string url, CancellationToken ct = default);
    }
}
