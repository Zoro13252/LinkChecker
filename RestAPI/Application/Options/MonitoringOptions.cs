namespace RestAPI.Application.Options
{
    // Link monitoring settings ("Monitoring" section in appsettings.json)
    public class MonitoringOptions
    {
        public const string SectionName = "Monitoring";

        // Interval between full link checks, seconds
        public int CheckIntervalSeconds { get; set; } = 30;

        // Minutes to wait before repeating an alert for the same link
        public int AlertCooldownMinutes { get; set; } = 15;

        // Timeout for a single HTTP check, seconds
        public int RequestTimeoutSeconds { get; set; } = 15;
    }
}
