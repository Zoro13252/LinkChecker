namespace RestAPI.Models
{
    public class CheckResultDto
    {
        public string Link { get; set; } = string.Empty;
        public int? StatusCode { get; set; }
        public string? Error { get; set; }


    }
}
