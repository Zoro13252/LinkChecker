namespace RestAPI.Application.Interfaces
{
    // Рассылка уведомлений по всем включённым каналам (Telegram, email, ...)
    public interface INotificationService
    {
        // Произвольное сообщение
        Task<bool> SendAsync(string message, CancellationToken ct = default);

        // Алерт о недоступной ссылке: URL + статус-код + ошибка
        Task<bool> SendAlertAsync(string url, int statusCode, string? error = null, CancellationToken ct = default);
    }
}
