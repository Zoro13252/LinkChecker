namespace RestAPI.Application.Options
{
    // Email notification settings ("Email" section in appsettings.json)
    public class EmailOptions
    {
        public const string SectionName = "Email";

        // Enable the email channel
        public bool Enabled { get; set; }

        // SMTP server
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool UseSsl { get; set; } = true;

        // SMTP credentials (for Gmail: full address and app password)
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        // Sender
        public string FromAddress { get; set; } = string.Empty;
        public string? FromName { get; set; } = "RestAPI";

        // Email recipients
        public List<string> ToAddresses { get; set; } = new();

        // Email subject prefix
        public string SubjectPrefix { get; set; } = "[RestAPI]";

        // Timeout for sending one email, seconds
        public int TimeoutSeconds { get; set; } = 15;
    }
}
