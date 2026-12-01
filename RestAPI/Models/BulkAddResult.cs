namespace RestAPI.Models
{
    // Result of a bulk link insert
    public class BulkAddResult
    {
        // Number of valid links found in the request
        public int Received { get; set; }

        // Number of links actually stored
        public int Added { get; set; }

        // Number of links that already existed in the database
        public int Skipped { get; set; }
    }
}
