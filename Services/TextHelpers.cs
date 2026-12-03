using System.Text;
using System.Text.RegularExpressions;

namespace LetovoWiki.Services;

public static class TextHelpers
{
    private static readonly Dictionary<char, string> Translit = new()
    {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['е'] = "e", ['ё'] = "e", ['ж'] = "zh",
        ['з'] = "z", ['и'] = "i", ['й'] = "y", ['к'] = "k", ['л'] = "l", ['м'] = "m", ['н'] = "n", ['о'] = "o",
        ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t", ['у'] = "u", ['ф'] = "f", ['х'] = "h", ['ц'] = "ts",
        ['ч'] = "ch", ['ш'] = "sh", ['щ'] = "sch", ['ъ'] = "", ['ы'] = "y", ['ь'] = "", ['э'] = "e", ['ю'] = "yu",
        ['я'] = "ya"
    };

    private static readonly System.Globalization.CultureInfo Ru = System.Globalization.CultureInfo.GetCultureInfo("ru-RU");

    public static string RuDate(this DateOnly d) => d.ToString("d MMMM yyyy", Ru);
    public static string RuDate(this DateTime d) => d.ToLocalTime().ToString("d MMMM yyyy", Ru);

    /// <summary>«День Науки 2026!» → «den-nauki-2026».</summary>
    public static string Slugify(string text)
    {
        var sb = new StringBuilder();
        foreach (var ch in text.ToLowerInvariant())
        {
            if (Translit.TryGetValue(ch, out var t)) sb.Append(t);
            else if (ch is >= 'a' and <= 'z' or >= '0' and <= '9') sb.Append(ch);
            else sb.Append('-');
        }
        var slug = Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
        return slug.Length == 0 ? "material" : slug[..Math.Min(slug.Length, 200)].Trim('-');
    }

    /// <summary>Возвращает свободный slug: base, base-2, base-3 ...</summary>
    public static async Task<string> UniqueSlugAsync(string title, Func<string, Task<bool>> exists)
    {
        var baseSlug = Slugify(title);
        var slug = baseSlug;
        for (var i = 2; await exists(slug); i++) slug = $"{baseSlug}-{i}";
        return slug;
    }

    /// <summary>Шаблон для ILIKE: экранирует % и _ из пользовательского ввода.</summary>
    public static string LikePattern(string input) =>
        "%" + input.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}
