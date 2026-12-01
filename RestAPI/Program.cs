using Microsoft.EntityFrameworkCore;
using RestAPI.Application.Interfaces;
using RestAPI.Application.Options;
using RestAPI.Application.Services;
using RestAPI.Infrastructure.Data;
using RestAPI.Infrastructure.Email;
using RestAPI.Infrastructure.Http;
using RestAPI.Infrastructure.Telegram;
using RestAPI.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<DataBaseContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DataBase")));

// Monitoring settings from appsettings.json ("Monitoring" section)
builder.Services.Configure<MonitoringOptions>(
    builder.Configuration.GetSection(MonitoringOptions.SectionName));

// Email notification settings ("Email" section)
builder.Services.Configure<EmailOptions>(
    builder.Configuration.GetSection(EmailOptions.SectionName));

// HTTP client for link checks, timeout taken from config
var requestTimeoutSeconds = builder.Configuration
    .GetValue<int?>("Monitoring:RequestTimeoutSeconds") ?? 15;

builder.Services.AddHttpClient(HttpLinkChecker.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromSeconds(Math.Max(1, requestTimeoutSeconds));
});

// Interface → implementation
builder.Services.AddScoped<ILinkService, LinkService>();
builder.Services.AddSingleton<ILinkChecker, HttpLinkChecker>();
builder.Services.AddSingleton<ILinkCheckService, LinkCheckService>();

// Notification channels: Telegram + email (email is toggled by Email:Enabled)
builder.Services.AddSingleton<INotificationChannel, TelegramNotificationService>();
builder.Services.AddSingleton<INotificationChannel, EmailNotificationService>();
builder.Services.AddSingleton<INotificationService, CompositeNotificationService>();

builder.Services.AddHostedService<LinkMonitorWorker>();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(); 
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
