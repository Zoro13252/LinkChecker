namespace RestAPI.Models
{
    // Итог массового добавления ссылок
    public class BulkAddResult
    {
        // Сколько корректных ссылок нашли в запросе
        public int Received { get; set; }

        // Сколько ссылок реально сохранили
        public int Added { get; set; }

        // Сколько ссылок уже были в базе
        public int Skipped { get; set; }
    }
}
