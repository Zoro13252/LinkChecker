using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;
using RestAPI.Application.Interfaces;
using RestAPI.Application.Options;

namespace RestAPI.Infrastructure.Email
{
    // Отправка уведомлений по email через SMTP (секция "Email" в appsettings.json)
    public class EmailNotificationService : INotificationChannel
    {
        private readonly EmailOptions _options;
        private readonly ILogger<EmailNotificationService> _logger;

        public EmailNotificationService(
            IOptions<EmailOptions> options,
            ILogger<EmailNotificationService> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public string Name => "Email";

        public bool IsEnabled => _options.Enabled;

        public async Task<bool> SendAsync(string message, CancellationToken ct = default)
        {
            if (!_options.Enabled)
                return false;

            if (string.IsNullOrWhiteSpace(message))
                return false;

            var recipients = _options.ToAddresses
                .Where(address => !string.IsNullOrWhiteSpace(address))
                .Select(address => address.Trim())
                .ToList();

            if (string.IsNullOrWhiteSpace(_options.Host) ||
                string.IsNullOrWhiteSpace(_options.FromAddress) ||
                recipients.Count == 0)
            {
                _logger.LogWarning(
                    "Email-уведомления включены, но Email:Host, Email:FromAddress или Email:ToAddresses не заданы");
                return false;
            }

            // SmtpClient принимает только ASCII-адреса: кириллические похожие буквы
            // (например, «о» вместо «o») приводят к ошибке ещё до отправки.
            if (HasNonAscii(_options.FromAddress) || recipients.Any(HasNonAscii))
            {
                _logger.LogError(
                    "Email-адрес содержит не-ASCII символы. Проверьте, что в адресах только латинские буквы");
                return false;
            }

            try
            {
                using var mail = new MailMessage
                {
                    From = new MailAddress(_options.FromAddress, _options.FromName),
                    Subject = BuildSubject(message),
                    SubjectEncoding = Encoding.UTF8,
                    Body = message,
                    BodyEncoding = Encoding.UTF8,
                    IsBodyHtml = false
                };

                foreach (var recipient in recipients)
                    mail.To.Add(recipient);

                using var smtp = new SmtpClient(_options.Host, _options.Port)
                {
                    EnableSsl = _options.UseSsl,
                    Timeout = (int)TimeSpan
                        .FromSeconds(Math.Max(1, _options.TimeoutSeconds))
                        .TotalMilliseconds,
                    Credentials = string.IsNullOrWhiteSpace(_options.Username)
                        ? CredentialCache.DefaultNetworkCredentials
                        : new NetworkCredential(_options.Username, _options.Password)
                };

                await smtp.SendMailAsync(mail, ct);

                _logger.LogInformation(
                    "Email-уведомление отправлено: {Recipients}",
                    string.Join(", ", recipients));
                return true;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки email-уведомления");
                return false;
            }
        }

        // Тема = префикс + первая строка сообщения (+ URL, если он есть в тексте)
        private string BuildSubject(string message)
        {
            var lines = message.Split(
                '\n',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var title = lines.Length > 0 ? lines[0] : "Уведомление";
            var urlLine = lines.FirstOrDefault(line =>
                line.StartsWith("URL:", StringComparison.OrdinalIgnoreCase));

            var subject = urlLine is null ? title : $"{title} — {urlLine}";
            subject = subject.ReplaceLineEndings(" ");

            var prefix = _options.SubjectPrefix?.Trim();
            if (!string.IsNullOrEmpty(prefix))
                subject = $"{prefix} {subject}";

            return subject.Length > 200 ? subject[..200] : subject;
        }

        // SmtpClient поддерживает только ASCII-адреса
        private static bool HasNonAscii(string value)
        {
            return value.Any(ch => ch > 127);
        }
    }
}
