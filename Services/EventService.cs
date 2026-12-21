using System.Security.Claims;
using LetovoWiki.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace LetovoWiki.Services;

public class EventService(IDbContextFactory<AppDbContext> factory, IAuthorizationService auth)
{
    public async Task<List<MaterialCard>> ListAsync(string? search = null, string? categorySlug = null, int take = 50)
    {
        await using var db = await factory.CreateDbContextAsync();
        var query = db.Events.AsNoTracking().Where(e => e.Status == PublicationStatus.Published);

        if (!string.IsNullOrWhiteSpace(categorySlug))
            query = query.Where(e => e.Category.Slug == categorySlug);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var like = TextHelpers.LikePattern(search);
            query = query.Where(e => EF.Functions.ILike(e.Title, like) || EF.Functions.ILike(e.Description, like));
        }
        return await ToCardsAsync(query.OrderByDescending(e => e.EventDate).Take(take));
    }

    public async Task<List<MaterialCard>> ListByAuthorAsync(string authorId, bool includeDrafts)
    {
        await using var db = await factory.CreateDbContextAsync();
        var query = db.Events.AsNoTracking()
            .Where(e => e.AuthorId == authorId && (includeDrafts || e.Status == PublicationStatus.Published));
        return await ToCardsAsync(query.OrderByDescending(e => e.EventDate));
    }

    private static async Task<List<MaterialCard>> ToCardsAsync(IQueryable<SchoolEvent> query)
    {
        var rows = await query.Select(e => new
        {
            e.Slug, e.Title, e.Description, CategoryName = e.Category.Name, CategorySlug = e.Category.Slug,
            e.Id, e.AuthorId, AuthorName = e.Author.DisplayName, e.EventDate, e.Status, e.Location
        }).ToListAsync();

        return rows.Select(r => new MaterialCard("events", r.Slug, r.Title,
            r.Description.Length > 200 ? r.Description[..200] + "…" : r.Description,
            r.CategoryName, r.CategorySlug, r.AuthorId, r.AuthorName, r.EventDate, r.Status, r.Location, r.Id)).ToList();
    }

    public async Task<SchoolEvent?> GetBySlugAsync(string slug, ClaimsPrincipal user)
    {
        await using var db = await factory.CreateDbContextAsync();
        var item = await db.Events.AsNoTracking()
            .Include(e => e.Category).Include(e => e.Author)
            .FirstOrDefaultAsync(e => e.Slug == slug);
        if (item is { Status: not PublicationStatus.Published } && !await CanEditAsync(user, item)) return null;
        return item;
    }

    public async Task<bool> CanEditAsync(ClaimsPrincipal user, SchoolEvent item) =>
        (await auth.AuthorizeAsync(user, item, MaterialOperations.Edit)).Succeeded;

    public async Task<string> SaveAsync(EventInput input, ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new UnauthorizedAccessException("Требуется вход в систему.");
        await using var db = await factory.CreateDbContextAsync();

        SchoolEvent item;
        if (input.Id is null)
        {
            item = new SchoolEvent
            {
                AuthorId = userId,
                Slug = await TextHelpers.UniqueSlugAsync(input.Title, s => db.Events.AnyAsync(e => e.Slug == s))
            };
            db.Events.Add(item);
        }
        else
        {
            item = await db.Events.FirstOrDefaultAsync(e => e.Id == input.Id)
                   ?? throw new KeyNotFoundException("Мероприятие не найдено.");
            if (!await CanEditAsync(user, item))
                throw new UnauthorizedAccessException("Нельзя редактировать чужое мероприятие.");
            item.UpdatedAt = DateTime.UtcNow;
        }

        item.Title = input.Title.Trim();
        item.Description = input.Description.Trim();
        item.Location = string.IsNullOrWhiteSpace(input.Location) ? null : input.Location.Trim();
        item.EventDate = input.EventDate;
        item.CategoryId = input.CategoryId;
        PublicationRules.Apply(item, input.Id is null, input.Status, input.ModerationNote, user.IsInRole("Moderator"));

        await db.SaveChangesAsync();
        return item.Slug;
    }

    public async Task DeleteAsync(int id, ClaimsPrincipal user)
    {
        await using var db = await factory.CreateDbContextAsync();
        var item = await db.Events.FirstOrDefaultAsync(e => e.Id == id)
                   ?? throw new KeyNotFoundException("Мероприятие не найдено.");
        if (!await CanEditAsync(user, item))
            throw new UnauthorizedAccessException("Нельзя удалить чужое мероприятие.");
        db.Events.Remove(item);
        await db.SaveChangesAsync();
    }
}
