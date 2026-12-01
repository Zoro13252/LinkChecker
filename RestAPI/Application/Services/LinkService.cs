using Microsoft.EntityFrameworkCore;
using RestAPI.Application.Interfaces;
using RestAPI.Infrastructure.Data;
using RestAPI.Models;

namespace RestAPI.Application.Services
{
    // Link business logic: add, read, and persist metadata
    public class LinkService : ILinkService
    {
        private readonly DataBaseContext _context;

        public LinkService(DataBaseContext context)
        {
            _context = context;
        }

        // Parses the input text/list and stores only new links
        public async Task<BulkAddResult> AddLinksAsync(AddLinksDTO request, CancellationToken ct = default)
        {
            // 1. Collect all raw strings
            var raw = new List<string>();
            if (!string.IsNullOrWhiteSpace(request.RawText))
                raw.Add(request.RawText);
            if (request.Links != null)
                raw.AddRange(request.Links);

            // 2. Parse
            var urls = raw.SelectMany(LinkParser1.Parse).ToList();

            if (urls.Count == 0)
                return new BulkAddResult();

            // 3. Skip links that already exist in the database
            var existing = await _context.Links
                .Where(l => urls.Contains(l.Link))
                .Select(l => l.Link)
                .ToListAsync(ct);

            var toInsert = urls
                .Where(u => !existing.Contains(u, StringComparer.OrdinalIgnoreCase))
                .Select(u => new LinksModel
                {
                    Link = u,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                })
                .ToList();

            // 4. Save in one batch
            if (toInsert.Count > 0)
            {
                _context.Links.AddRange(toInsert);
                await _context.SaveChangesAsync(ct);
            }

            return new BulkAddResult
            {
                Received = urls.Count,
                Added = toInsert.Count,
                Skipped = urls.Count - toInsert.Count
            };
        }

        // All stored links (for manual checks)
        public Task<List<string>> GetAllLinksAsync(CancellationToken ct = default)
        {
            return _context.Links
                .Select(l => l.Link)
                .ToListAsync(ct);
        }

        // Active links only (for the background worker)
        public Task<List<LinksModel>> GetActiveLinksAsync(CancellationToken ct = default)
        {
            return _context.Links
                .Where(l => l.IsActive)
                .ToListAsync(ct);
        }

        // Persists check results: check time and last status code
        public async Task SaveCheckResultsAsync(
            IReadOnlyCollection<CheckResultDto> results,
            CancellationToken ct = default)
        {
            if (results.Count == 0)
                return;

            var byUrl = new Dictionary<string, CheckResultDto>(StringComparer.OrdinalIgnoreCase);
            foreach (var result in results)
                byUrl[result.Link] = result;

            var urls = byUrl.Keys.ToList();

            var links = await _context.Links
                .Where(l => urls.Contains(l.Link))
                .ToListAsync(ct);

            var checkedAt = DateTime.UtcNow;

            foreach (var link in links)
            {
                if (!byUrl.TryGetValue(link.Link, out var result))
                    continue;

                link.LastCheckedAt = checkedAt;
                link.LastStatusCode = result.StatusCode;
            }

            await _context.SaveChangesAsync(ct);
        }
    }
}
