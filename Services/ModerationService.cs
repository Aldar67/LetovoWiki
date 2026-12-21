using System.Security.Claims;
using LetovoWiki.Data;
using Microsoft.EntityFrameworkCore;

namespace LetovoWiki.Services;

/// <summary>
/// Очередь модерации: непроверенные материалы видит только роль Moderator,
/// одобрение публикует материал, отклонение требует причины.
/// </summary>
public class ModerationService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<(List<MaterialCard> Articles, List<MaterialCard> Events)> ListPendingAsync(ClaimsPrincipal user)
    {
        RequireModerator(user);
        await using var db = await factory.CreateDbContextAsync();

        var articles = await db.Articles.AsNoTracking()
            .Where(a => a.Status == PublicationStatus.Pending)
            .OrderBy(a => a.CreatedAt) // старые первыми — дольше всего ждут проверки
            .Select(a => new
            {
                a.Id, a.Slug, a.Title, a.Summary, CategoryName = a.Category.Name, CategorySlug = a.Category.Slug,
                a.AuthorId, AuthorName = a.Author.DisplayName, a.CreatedAt
            })
            .ToListAsync();

        var events = await db.Events.AsNoTracking()
            .Where(e => e.Status == PublicationStatus.Pending)
            .OrderBy(e => e.CreatedAt)
            .Select(e => new
            {
                e.Id, e.Slug, e.Title, e.Description, CategoryName = e.Category.Name, CategorySlug = e.Category.Slug,
                e.AuthorId, AuthorName = e.Author.DisplayName, e.CreatedAt, e.Location
            })
            .ToListAsync();

        return (articles.Select(r => new MaterialCard("articles", r.Slug, r.Title, r.Summary,
                r.CategoryName, r.CategorySlug, r.AuthorId, r.AuthorName,
                DateOnly.FromDateTime(r.CreatedAt), PublicationStatus.Pending, Id: r.Id)).ToList(),
            events.Select(r => new MaterialCard("events", r.Slug, r.Title,
                r.Description.Length > 200 ? r.Description[..200] + "…" : r.Description,
                r.CategoryName, r.CategorySlug, r.AuthorId, r.AuthorName,
                DateOnly.FromDateTime(r.CreatedAt), PublicationStatus.Pending, r.Location, r.Id)).ToList());
    }

    /// <summary>Одобряет материал: <paramref name="kind"/> — "articles" или "events".</summary>
    public async Task ApproveAsync(string kind, int id, ClaimsPrincipal user)
    {
        RequireModerator(user);
        await using var db = await factory.CreateDbContextAsync();
        var material = await FindAsync(db, kind, id) ?? throw new KeyNotFoundException("Материал не найден.");
        material.Status = PublicationStatus.Published;
        material.ModerationNote = null;
        await db.SaveChangesAsync();
    }

    /// <summary>Отклоняет материал с обязательной причиной (до 500 символов).</summary>
    public async Task RejectAsync(string kind, int id, string note, ClaimsPrincipal user)
    {
        RequireModerator(user);
        var trimmed = note.Trim();
        if (trimmed.Length == 0)
            throw new ArgumentException("Укажите причину отклонения.", nameof(note));
        if (trimmed.Length > 500)
            throw new ArgumentException("Причина отклонения — не более 500 символов.", nameof(note));

        await using var db = await factory.CreateDbContextAsync();
        var material = await FindAsync(db, kind, id) ?? throw new KeyNotFoundException("Материал не найден.");
        material.Status = PublicationStatus.Rejected;
        material.ModerationNote = trimmed;
        await db.SaveChangesAsync();
    }

    private static async Task<IModeratable?> FindAsync(AppDbContext db, string kind, int id) => kind switch
    {
        "articles" => await db.Articles.FirstOrDefaultAsync(a => a.Id == id),
        "events" => await db.Events.FirstOrDefaultAsync(e => e.Id == id),
        _ => null
    };

    private static void RequireModerator(ClaimsPrincipal user)
    {
        if (!user.IsInRole("Moderator"))
            throw new UnauthorizedAccessException("Доступно только модераторам.");
    }
}

/// <summary>
/// Серверные правила смены статуса при сохранении материала (проверять только здесь, не в форме).
/// Модератор задаёт статус как в форме; автор ходит по кругу Draft ⇄ Pending,
/// опубликованное при правке остаётся опубликованным, а его ModerationNote автор изменить не может.
/// </summary>
public static class PublicationRules
{
    public static void Apply(IModeratable material, bool isNew, PublicationStatus requested,
        string? requestedNote, bool isModerator)
    {
        if (isModerator)
        {
            material.Status = requested;
            material.ModerationNote = requested == PublicationStatus.Rejected ? TrimNote(requestedNote) : null;
            return;
        }

        // Автор: requestedNote игнорируется. Самому опубликовать или отклонить нельзя.
        var wantsDraft = requested == PublicationStatus.Draft;
        material.Status = (isNew, material.Status) switch
        {
            (true, _) => wantsDraft ? PublicationStatus.Draft : PublicationStatus.Pending,
            (false, PublicationStatus.Published) => wantsDraft ? PublicationStatus.Draft : PublicationStatus.Published,
            _ => wantsDraft ? PublicationStatus.Draft : PublicationStatus.Pending
        };
        if (material.Status == PublicationStatus.Pending)
            material.ModerationNote = null; // старая причина отклонения больше не актуальна
    }

    private static string? TrimNote(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}
