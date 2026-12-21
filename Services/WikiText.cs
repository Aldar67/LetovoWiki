using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using LetovoWiki.Data;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

namespace LetovoWiki.Services;

/// <summary>
/// Превращает текст статьи в безопасный HTML со ссылками:
///   [[Название статьи]] и [[Название|подпись]] — внутренние ссылки (красная, если такой статьи ещё нет);
///   https://...                                — внешние ссылки.
/// Весь остальной текст HTML-кодируется, поэтому вставить в статью свой HTML/скрипт нельзя.
/// </summary>
public partial class WikiText(IDbContextFactory<AppDbContext> factory)
{
    [GeneratedRegex(@"\[\[([^\[\]|\r\n]{1,200})(?:\|([^\[\]\r\n]{1,200}))?\]\]|https?://[^\s<>""']+")]
    private static partial Regex Token();

    public async Task<MarkupString> RenderAsync(string text)
    {
        var matches = Token().Matches(text);
        var titles = matches.Where(m => m.Groups[1].Success)
            .Select(m => m.Groups[1].Value.Trim().ToLowerInvariant()).Distinct().ToList();
        var known = await FindAsync(titles);

        var html = new StringBuilder();
        var pos = 0;
        foreach (Match m in matches)
        {
            html.Append(WebUtility.HtmlEncode(text[pos..m.Index]));
            pos = m.Index + m.Length;

            if (m.Groups[1].Success) // [[внутренняя ссылка]]
            {
                var title = m.Groups[1].Value.Trim();
                var label = m.Groups[2].Success ? m.Groups[2].Value.Trim() : title;
                html.Append(known.TryGetValue(title.ToLowerInvariant(), out var target)
                    ? $"<a href=\"/{target.Kind}/{Uri.EscapeDataString(target.Slug)}\">{WebUtility.HtmlEncode(label)}</a>"
                    : $"<a class=\"new\" href=\"/articles/new?title={Uri.EscapeDataString(title)}\" title=\"Такой статьи пока нет — создать\">{WebUtility.HtmlEncode(label)}</a>");
            }
            else // внешний адрес; знаки препинания в конце в адрес не входят
            {
                var url = m.Value.TrimEnd('.', ',', ';', ':', '!', '?', ')');
                html.Append($"<a class=\"external\" href=\"{WebUtility.HtmlEncode(url)}\" target=\"_blank\" rel=\"nofollow noopener\">{WebUtility.HtmlEncode(url)}</a>");
                html.Append(WebUtility.HtmlEncode(m.Value[url.Length..]));
            }
        }
        html.Append(WebUtility.HtmlEncode(text[pos..]));
        return new MarkupString(html.ToString());
    }

    /// <summary>Находит опубликованные статьи и мероприятия по названию (без учёта регистра) одним запросом на таблицу.</summary>
    private async Task<Dictionary<string, (string Kind, string Slug)>> FindAsync(List<string> lowerTitles)
    {
        var result = new Dictionary<string, (string, string)>();
        if (lowerTitles.Count == 0) return result;

        await using var db = await factory.CreateDbContextAsync();
        var events = await db.Events.AsNoTracking()
            .Where(e => e.Status == PublicationStatus.Published && lowerTitles.Contains(e.Title.ToLower()))
            .Select(e => new { e.Title, e.Slug }).ToListAsync();
        var articles = await db.Articles.AsNoTracking()
            .Where(a => a.Status == PublicationStatus.Published && lowerTitles.Contains(a.Title.ToLower()))
            .Select(a => new { a.Title, a.Slug }).ToListAsync();

        foreach (var e in events) result[e.Title.ToLowerInvariant()] = ("events", e.Slug);
        foreach (var a in articles) result[a.Title.ToLowerInvariant()] = ("articles", a.Slug); // статья главнее мероприятия
        return result;
    }
}
