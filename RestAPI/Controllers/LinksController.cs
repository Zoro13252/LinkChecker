using Microsoft.AspNetCore.Mvc;
using RestAPI.Application.Interfaces;
using RestAPI.Models;

namespace RestAPI.Controllers
{
    // Тонкий контроллер: только приём запроса и вызов сервисов через интерфейсы
    [ApiController]
    [Route("links")]
    public class LinksController : ControllerBase
    {
        private readonly ILinkService _linkService;
        private readonly ILinkChecker _linkChecker;
        private readonly INotificationService _notification;
        private readonly IEnumerable<INotificationChannel> _channels;

        public LinksController(
            ILinkService linkService,
            ILinkChecker linkChecker,
            INotificationService notification,
            IEnumerable<INotificationChannel> channels)
        {
            _linkService = linkService;
            _linkChecker = linkChecker;
            _notification = notification;
            _channels = channels;
        }

        [HttpPost("bulk")]
        public async Task<IActionResult> AddBulk([FromBody] AddLinksDTO request, CancellationToken ct)
        {
            var result = await _linkService.AddLinksAsync(request, ct);

            if (result.Received == 0)
                return BadRequest(new { message = "Не найдено ни одной корректной ссылки" });

            return Ok(result);
        }

        [HttpGet("check")]
        public async Task<List<CheckResultDto>> CheckAll(CancellationToken ct)
        {
            var links = await _linkService.GetAllLinksAsync(ct);
            return await _linkChecker.CheckManyAsync(links, ct);
        }

        [HttpPost("test-tg")]
        public Task<IActionResult> TestTelegram([FromQuery] string text, CancellationToken ct)
        {
            return SendTestToChannelAsync("Telegram", text, ct);
        }

        [HttpPost("test-email")]
        public Task<IActionResult> TestEmail([FromQuery] string text, CancellationToken ct)
        {
            return SendTestToChannelAsync("Email", text, ct);
        }

        // Тест всех включённых каналов сразу
        [HttpPost("test-notify")]
        public async Task<IActionResult> TestNotify([FromQuery] string text, CancellationToken ct)
        {
            var sent = await _notification.SendAsync(text, ct);
            return sent ? Ok("Отправлено") : BadRequest("Ошибка отправки");
        }

        // Отправляет тестовое сообщение в конкретный канал по имени
        private async Task<IActionResult> SendTestToChannelAsync(
            string channelName,
            string text,
            CancellationToken ct)
        {
            var channel = _channels.FirstOrDefault(c =>
                string.Equals(c.Name, channelName, StringComparison.OrdinalIgnoreCase));

            if (channel is null)
                return BadRequest($"Канал {channelName} не зарегистрирован");

            if (!channel.IsEnabled)
                return BadRequest($"Канал {channelName} отключён");

            var sent = await channel.SendAsync(text, ct);
            return sent ? Ok("Отправлено") : BadRequest("Ошибка отправки");
        }
    }
}
