using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestAPI.DataBase;
using RestAPI.Interface;
using RestAPI.Models;
using RestAPI.Services;


namespace RestAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class GetController : ControllerBase
    {
        private readonly DataBaseContext context;
        public GetController(DataBaseContext context)
        {
            this.context = context;
        }

        [HttpPost("bulk")]
        public async Task<IActionResult> AddBulk([FromBody] AddLinksDTO request)
        {
            // 1. Собираем все "сырые" строки
            var raw = new List<string>();
            if (!string.IsNullOrWhiteSpace(request.RawText))
                raw.Add(request.RawText);
            if (request.Links != null)
                raw.AddRange(request.Links);

            // 2. Парсим
            var urls = raw.SelectMany(LinkParser1.Parse).ToList();

            if (urls.Count == 0)
                return BadRequest(new { message = "Не найдено ни одной корректной ссылки" });

            // 3. (опционально) отсекаем уже существующие
            var existing = await context.Links
                .Where(l => urls.Contains(l.Link))
                .Select(l => l.Link)
                .ToListAsync();

            var toInsert = urls
                .Where(u => !existing.Contains(u, StringComparer.OrdinalIgnoreCase))
                .Select(u => new LinksModel { Link = u })
                .ToList();

            // 4. Сохраняем пачкой
            if (toInsert.Count > 0)
            {
                context.Links.AddRange(toInsert);
                await context.SaveChangesAsync();
            }

            return Ok(new
            {
                received = urls.Count,
                added = toInsert.Count,
                skipped = urls.Count - toInsert.Count
            });
        }

        [HttpGet("checkUrl")]
        public async Task<List<CheckResultDto>> CheckUrl()
        {
            var linksList = await context.Links.Select(l => l.Link).ToListAsync();
            var result = await ResponseSecondService.checkResultDtos(linksList);
            return result;
        }

        [HttpPost("test-tg")]
        public async Task<IActionResult> TestTelegram([FromServices] ISendMessage sendMessage, string text)
        {
            var result = await sendMessage.SendMessageAsync(text);
            return result ? Ok("Отправлено") : BadRequest("Ошибка отправки");
        }



    }
}
