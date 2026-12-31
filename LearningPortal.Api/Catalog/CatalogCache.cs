using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

// The catalog, cache-aside, with HybridCache: each replica's memory first, then Redis, then SQL.
public sealed class CatalogCache(HybridCache cache, LearningDbContext db, IOptions<CatalogOptions> catalogOptions)
{
    public const string Tag = "catalog";

    // Every change through our API removes the entry at once, so the expiry only matters for other changes.
    // The local layer's expiry is the longest time that another replica can show an old catalog.
    private static readonly HybridCacheEntryOptions Options = new()
    {
        Expiration = TimeSpan.FromMinutes(10),
        LocalCacheExpiration = TimeSpan.FromMinutes(1)
    };

    public async ValueTask<List<CourseSummary>> GetPageAsync(int page, CancellationToken cancellationToken)
    {
        return await cache.GetOrCreateAsync(
            $"catalog:page:{page}",
            async token =>
            {
                return await CatalogQueries.GetPublishedPageAsync(db, page, catalogOptions.Value.PageSize, token);
            },
            Options,
            tags: [Tag],
            cancellationToken: cancellationToken);
    }

    // One tag removes every page of the catalog, without knowing their keys.
    public async Task InvalidateAsync(CancellationToken cancellationToken)
    {
        await cache.RemoveByTagAsync(Tag, cancellationToken);
    }
}
