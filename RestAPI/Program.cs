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

// Настройки мониторинга из appsettings.json (секция "Monitoring")
builder.Services.Configure<MonitoringOptions>(
    builder.Configuration.GetSection(MonitoringOptions.SectionName));

// Настройки email-уведомлений (секция "Email")
builder.Services.Configure<EmailOptions>(
    builder.Configuration.GetSection(EmailOptions.SectionName));

// HTTP-клиент для проверки ссылок с таймаутом из конфига
var requestTimeoutSeconds = builder.Configuration
    .GetValue<int?>("Monitoring:RequestTimeoutSeconds") ?? 15;

builder.Services.AddHttpClient(HttpLinkChecker.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromSeconds(Math.Max(1, requestTimeoutSeconds));
});

// Интерфейс → реализация
builder.Services.AddScoped<ILinkService, LinkService>();
builder.Services.AddSingleton<ILinkChecker, HttpLinkChecker>();
builder.Services.AddSingleton<ILinkCheckService, LinkCheckService>();

// Каналы уведомлений: Telegram + email (email включается флагом Email:Enabled)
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
