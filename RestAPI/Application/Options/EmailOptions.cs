namespace RestAPI.Application.Options
{
    // Настройки email-уведомлений (секция "Email" в appsettings.json)
    public class EmailOptions
    {
        public const string SectionName = "Email";

        // Включить канал email
        public bool Enabled { get; set; }

        // SMTP-сервер
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool UseSsl { get; set; } = true;

        // Учётные данные SMTP (для Gmail — полный адрес и пароль приложения)
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        // Отправитель
        public string FromAddress { get; set; } = string.Empty;
        public string? FromName { get; set; } = "RestAPI";

        // Получатели письма
        public List<string> ToAddresses { get; set; } = new();

        // Префикс темы письма
        public string SubjectPrefix { get; set; } = "[RestAPI]";

        // Таймаут отправки одного письма, секунды
        public int TimeoutSeconds { get; set; } = 15;
    }
}
