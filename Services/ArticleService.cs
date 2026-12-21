using System.Security.Claims;
using LetovoWiki.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace LetovoWiki.Services;

public class ArticleService(IDbContextFactory<AppDbContext> factory, IAuthorizationService auth)
{
    public async Task<List<MaterialCard>> ListAsync(string? search = null, string? categorySlug = null, int take = 50)
    {
        await using var db = await factory.CreateDbContextAsync();
        var query = db.Articles.AsNoTracking().Where(a => a.Status == PublicationStatus.Published);

        if (!string.IsNullOrWhiteSpace(categorySlug))
            query = query.Where(a => a.Category.Slug == categorySlug);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var like = TextHelpers.LikePattern(search);
            query = query.Where(a => EF.Functions.ILike(a.Title, like) || EF.Functions.ILike(a.Summary, like));
        }
        return await ToCardsAsync(query.OrderByDescending(a => a.CreatedAt).Take(take));
    }

    /// <summary>Материалы одного автора. Черновики видны только если includeDrafts = true (владелец/админ).</summary>
    public async Task<List<MaterialCard>> ListByAuthorAsync(string authorId, bool includeDrafts)
    {
        await using var db = await factory.CreateDbContextAsync();
        var query = db.Articles.AsNoTracking()
            .Where(a => a.AuthorId == authorId && (includeDrafts || a.Status == PublicationStatus.Published));
        return await ToCardsAsync(query.OrderByDescending(a => a.CreatedAt));
    }

    private static async Task<List<MaterialCard>> ToCardsAsync(IQueryable<Article> query)
    {
        var rows = await query.Select(a => new
        {
            a.Slug, a.Title, a.Summary, CategoryName = a.Category.Name, CategorySlug = a.Category.Slug,
            a.Id, a.AuthorId, AuthorName = a.Author.DisplayName, a.CreatedAt, a.Status
        }).ToListAsync();

        return rows.Select(r => new MaterialCard("articles", r.Slug, r.Title, r.Summary, r.CategoryName, r.CategorySlug,
            r.AuthorId, r.AuthorName, DateOnly.FromDateTime(r.CreatedAt), r.Status, Id: r.Id)).ToList();
    }

    /// <summary>Статья по slug. Черновик возвращается только автору и модератору.</summary>
    public async Task<Article?> GetBySlugAsync(string slug, ClaimsPrincipal user)
    {
        await using var db = await factory.CreateDbContextAsync();
        var article = await db.Articles.AsNoTracking()
            .Include(a => a.Category).Include(a => a.Author)
            .FirstOrDefaultAsync(a => a.Slug == slug);
        if (article is { Status: not PublicationStatus.Published } && !await CanEditAsync(user, article)) return null;
        return article;
    }

    public async Task<bool> CanEditAsync(ClaimsPrincipal user, Article article) =>
        (await auth.AuthorizeAsync(user, article, MaterialOperations.Edit)).Succeeded;

    /// <summary>
    /// Создаёт статью (Id == null) или обновляет существующую. Возвращает slug.
    /// Правила смены статуса (см. ТЗ): автор не может сам опубликовать или отклонить,
    /// уже опубликованное при правке остаётся опубликованным, ModerationNote от автора игнорируется.
    /// </summary>
    public async Task<string> SaveAsync(ArticleInput input, ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new UnauthorizedAccessException("Требуется вход в систему.");
        await using var db = await factory.CreateDbContextAsync();

        Article article;
        if (input.Id is null)
        {
            article = new Article
            {
                AuthorId = userId,
                Slug = await TextHelpers.UniqueSlugAsync(input.Title, s => db.Articles.AnyAsync(a => a.Slug == s))
            };
            db.Articles.Add(article);
        }
        else
        {
            article = await db.Articles.FirstOrDefaultAsync(a => a.Id == input.Id)
                      ?? throw new KeyNotFoundException("Статья не найдена.");
            if (!await CanEditAsync(user, article))
                throw new UnauthorizedAccessException("Нельзя редактировать чужую статью.");
            article.UpdatedAt = DateTime.UtcNow;
        }

        article.Title = input.Title.Trim();
        article.Summary = input.Summary.Trim();
        article.Content = input.Content.Trim();
        article.CategoryId = input.CategoryId;
        PublicationRules.Apply(article, input.Id is null, input.Status, input.ModerationNote, user.IsInRole("Moderator"));

        await db.SaveChangesAsync();
        return article.Slug;
    }

    public async Task DeleteAsync(int id, ClaimsPrincipal user)
    {
        await using var db = await factory.CreateDbContextAsync();
        var article = await db.Articles.FirstOrDefaultAsync(a => a.Id == id)
                      ?? throw new KeyNotFoundException("Статья не найдена.");
        if (!await CanEditAsync(user, article))
            throw new UnauthorizedAccessException("Нельзя удалить чужую статью.");
        db.Articles.Remove(article);
        await db.SaveChangesAsync();
    }
}
