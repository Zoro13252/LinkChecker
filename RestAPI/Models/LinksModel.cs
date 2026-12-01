namespace RestAPI.Models
{
    public class LinksModel
    {
        public int Id { get; set; }
        public string Link { get; set; } = string.Empty;

        // Когда ссылка добавлена
        public DateTime CreatedAt { get; set; }

        // Когда последний раз проверяли (null — ещё ни разу)
        public DateTime? LastCheckedAt { get; set; }

        // Статус-код последней проверки (0 — нет ответа, null — ещё не проверяли)
        public int? LastStatusCode { get; set; }

        // Участвует ли ссылка в фоновой проверке
        public bool IsActive { get; set; } = true;
    }
}
