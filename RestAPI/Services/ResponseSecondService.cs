using RestAPI.Models;

namespace RestAPI.Services
{
    public class ResponseSecondService
    {
        private static readonly HttpClient client = new HttpClient();
        public static async Task<List<CheckResultDto>> checkResultDtos(List<string> list)
        {
            List<CheckResultDto> checkResultDtos = new List<CheckResultDto>();
            foreach(var item in list)
            {

                // 1. Принудительно добавляем https://, если протокола нет
                string validUrl = item;
                if (!validUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                    !validUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    validUrl = "https://" + validUrl;
                }

                try
                {
                    // 2. Делаем запрос по исправленной ссылке
                    using HttpResponseMessage response = await client.GetAsync(validUrl);
                    int statusNumber = (int)response.StatusCode;

                    checkResultDtos.Add(new CheckResultDto
                    {
                        Link = item, // Сохраняем оригинальную ссылку для ответа
                        StatusCode = statusNumber
                    });
                }
                catch (Exception ex)
                {
                    // Если сайт недоступен (например, нет DNS или таймаут), 
                    // обрабатываем ошибку, чтобы цикл не прерывался
                    checkResultDtos.Add(new CheckResultDto
                    {
                        Link = item,
                        StatusCode = 0, // или другое обозначение ошибки
                        Error = ex.Message
                    });
                }
            }

            return checkResultDtos;
        }
    }
}
