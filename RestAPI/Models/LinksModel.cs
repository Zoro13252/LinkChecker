namespace RestAPI.Models
{
    public class LinksModel
    {
        public int Id { get; set; }
        public string Link { get; set; } = string.Empty;

        // When the link was added
        public DateTime CreatedAt { get; set; }

        // Last check time (null — never checked)
        public DateTime? LastCheckedAt { get; set; }

        // Last check status code (0 — no response, null — not checked yet)
        public int? LastStatusCode { get; set; }

        // Whether the link is included in background checks
        public bool IsActive { get; set; } = true;
    }
}
