using LetovoWiki.Data;
using Microsoft.EntityFrameworkCore;

namespace LetovoWiki.Services;

/// <summary>Публичный профиль автора. Email и прочие приватные поля намеренно не включены.</summary>
public record AuthorProfile(string Id, string DisplayName, string? Bio, DateTime CreatedAt, int ArticleCount, int EventCount);

public class ProfileService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<AuthorProfile?> GetAsync(string id)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Users.AsNoTracking().Where(u => u.Id == id)
            .Select(u => new AuthorProfile(u.Id, u.DisplayName, u.Bio, u.CreatedAt,
                u.Articles.Count(a => a.Status == PublicationStatus.Published),
                u.Events.Count(e => e.Status == PublicationStatus.Published)))
            .FirstOrDefaultAsync();
    }

    public async Task UpdateAsync(string id, string displayName, string? bio)
    {
        await using var db = await factory.CreateDbContextAsync();
        var user = await db.Users.FirstAsync(u => u.Id == id);
        user.DisplayName = displayName.Trim();
        user.Bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
        await db.SaveChangesAsync();
    }
}
