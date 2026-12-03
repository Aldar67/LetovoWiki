using Microsoft.Extensions.Options;

namespace LetovoWiki.Services;

/// <summary>Настройки из appsettings.json → "Registration". Ключ — email-домен, значение — роль Identity.</summary>
public class RegistrationOptions
{
    public Dictionary<string, string> AllowedDomains { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Решает, можно ли регистрироваться с данным email и какую роль выдать.
/// Чтобы добавить домен учителей, достаточно добавить строку в конфигурацию — код менять не нужно.
/// </summary>
public class RegistrationPolicy(IOptions<RegistrationOptions> options)
{
    private readonly Dictionary<string, string> _domains =
        new(options.Value.AllowedDomains, StringComparer.OrdinalIgnoreCase);

    public IEnumerable<string> Domains => _domains.Keys;

    public bool TryGetRole(string? email, out string role)
    {
        role = "";
        var at = email?.LastIndexOf('@') ?? -1;
        if (email is null || at <= 0 || at == email.Length - 1) return false;
        return _domains.TryGetValue(email[(at + 1)..].Trim(), out role!);
    }
}
