namespace RestAPI.Application.Options
{
    // Настройки мониторинга ссылок (секция "Monitoring" в appsettings.json)
    public class MonitoringOptions
    {
        public const string SectionName = "Monitoring";

        // Интервал между проверками всех ссылок, секунды
        public int CheckIntervalSeconds { get; set; } = 30;

        // Сколько минут не повторять алерт по одной и той же ссылке
        public int AlertCooldownMinutes { get; set; } = 15;

        // Таймаут одного HTTP-запроса при проверке, секунды
        public int RequestTimeoutSeconds { get; set; } = 15;
    }
}
