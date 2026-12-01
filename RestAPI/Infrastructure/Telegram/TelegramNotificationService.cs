using RestAPI.Application.Interfaces;
using TL;
using WTelegram;

namespace RestAPI.Infrastructure.Telegram
{
    // Отправка уведомлений в Telegram через WTelegramClient (userbot).
    // Реализуем IDisposable, чтобы корректно закрыть соединение при остановке приложения.
    public class TelegramNotificationService : INotificationChannel, IDisposable
    {
        private readonly IConfiguration _configuration;

        // Семафор гарантирует, что два потока не начнут логиниться одновременно
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private Client? _client;
        private string _currentConfigSignature = string.Empty;

        public TelegramNotificationService(IConfiguration configuration)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        public string Name => "Telegram";

        public bool IsEnabled => true;

        private string? ConfigProvider(string what)
        {
            return what switch
            {
                "api_id" => _configuration["Connect:API-ID"],
                "api_hash" => _configuration["Connect:API-Hash"],
                "phone_number" => _configuration["Connect:Phone-Number"],
                "device_model" => "PC 64bit",
                "system_version" => "Windows 10",
                "app_version" => "4.16.8 x64",
                "lang_code" => "ru",
                "system_lang_code" => "ru-RU",
                "verification_code" => AskConsole("Введите код подтверждения из Telegram: "),
                "password" => AskConsole("Введите ваш Облачный пароль (2FA): "),
                _ => null
            };
        }

        private static string? AskConsole(string prompt)
        {
            Console.Write($"\n{prompt}");
            return Console.ReadLine()?.Trim();
        }

        // Метод возвращает закешированный клиент или создает новый, если изменился appsettings.json
        private async Task<Client> GetOrCreateClientAsync()
        {
            await _semaphore.WaitAsync();
            try
            {
                // Формируем "слепок" текущих настроек из appsettings.json
                var newSignature = $"{_configuration["Connect:API-ID"]}|{_configuration["Connect:API-Hash"]}|{_configuration["Connect:Phone-Number"]}";

                // Если клиент уже есть, но пользователь поменял настройки в файле — пересоздаем
                if (_client != null && _currentConfigSignature != newSignature)
                {
                    Console.WriteLine("Настройки Telegram в appsettings.json изменились. Переподключение...");
                    _client.Dispose();
                    _client = null;
                }

                // Создаем и авторизуем клиент только один раз
                if (_client == null)
                {
                    Helpers.Log = (level, message) =>
                    {
                        if (level >= 3) Console.WriteLine($"[{level}] {message}");
                    };

                    _client = new Client(ConfigProvider);
                    var user = await _client.LoginUserIfNeeded();
                    _currentConfigSignature = newSignature;

                    Console.WriteLine($"Успешный вход в Telegram: {user.first_name} {user.last_name} (ID: {user.id})");
                }

                return _client;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async Task<bool> SendAsync(string message, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                Console.WriteLine("Не задан текст сообщения.");
                return false;
            }

            var username = _configuration["Connect:Username"]?.TrimStart('@');

            if (string.IsNullOrWhiteSpace(username))
            {
                Console.WriteLine("В appsettings.json не задан Connect:Username.");
                return false;
            }

            try
            {
                // Берем готовый закешированный клиент (не используем using, чтобы не закрыть его!)
                var client = await GetOrCreateClientAsync();

                var resolved = await client.Contacts_ResolveUsername(username);

                if (resolved.User != null)
                {
                    InputPeer peer = resolved.User;
                    await client.SendMessageAsync(peer, message);
                    Console.WriteLine($"Сообщение успешно отправлено для {username}!");
                    return true;
                }

                Console.WriteLine($"Пользователь {username} не найден.");
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при отправке сообщения: {ex.Message}");

                // Если соединение разорвалось, сбрасываем кеш, чтобы при следующей попытке переподключиться
                _client?.Dispose();
                _client = null;

                return false;
            }
        }

        public void Dispose()
        {
            _client?.Dispose();
            _semaphore.Dispose();
        }
    }
}
