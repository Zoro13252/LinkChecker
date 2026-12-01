namespace RestAPI.Application.Interfaces
{
    // Один канал доставки уведомлений (Telegram, email и т.п.)
    public interface INotificationChannel
    {
        // Имя канала для логов и тестовых endpoint'ов
        string Name { get; }

        // Включён ли канал в данный момент
        bool IsEnabled { get; }

        // Отправка произвольного сообщения. false — отправить не удалось.
        Task<bool> SendAsync(string message, CancellationToken ct = default);
    }
}
