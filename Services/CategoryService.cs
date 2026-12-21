using LetovoWiki.Data;
using Microsoft.EntityFrameworkCore;

namespace LetovoWiki.Services;

public class CategoryService(IDbContextFactory<AppDbContext> factory)
{
    /// <summary>Все категории с количеством опубликованных статей и мероприятий.</summary>
    public async Task<List<CategoryItem>> ListAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new CategoryItem(c.Id, c.Name, c.Slug, c.Description,
                c.Articles.Count(a => a.Status == PublicationStatus.Published),
                c.Events.Count(e => e.Status == PublicationStatus.Published)))
            .ToListAsync();
    }
}
