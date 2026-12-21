using Microsoft.AspNetCore.Identity;

namespace LetovoWiki.Data;

/// <summary>Материал, у которого есть автор. Нужен для проверки «редактировать можно только своё».</summary>
public interface IOwnedMaterial
{
    string AuthorId { get; }
}

/// <summary>Материал с жизненным циклом модерации. Нужен для общих серверных правил смены статуса.</summary>
public interface IModeratable
{
    PublicationStatus Status { get; set; }
    string? ModerationNote { get; set; }
}

/// <summary>Пользователь. Таблица AspNetUsers = поля Identity + поля ниже.</summary>
public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public string? Bio { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Article> Articles { get; set; } = [];
    public List<SchoolEvent> Events { get; set; } = [];
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string? Description { get; set; }

    public List<Article> Articles { get; set; } = [];
    public List<SchoolEvent> Events { get; set; } = [];
}

public class Article : IOwnedMaterial, IModeratable
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Content { get; set; } = "";
    /// <summary>Статус модерации: публикуется только после одобрения модератором.</summary>
    public PublicationStatus Status { get; set; } = PublicationStatus.Draft;

    /// <summary>Комментарий модератора (заполняется при отклонении).</summary>
    public string? ModerationNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public string AuthorId { get; set; } = "";
    public ApplicationUser Author { get; set; } = null!;
}

/// <summary>Мероприятие. Назван SchoolEvent, потому что Event — ключевое слово C#; таблица называется Events.</summary>
public class SchoolEvent : IOwnedMaterial, IModeratable
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Location { get; set; }
    public DateOnly EventDate { get; set; }

    /// <summary>Статус модерации: публикуется только после одобрения модератором.</summary>
    public PublicationStatus Status { get; set; } = PublicationStatus.Draft;

    /// <summary>Комментарий модератора (заполняется при отклонении).</summary>
    public string? ModerationNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public string AuthorId { get; set; } = "";
    public ApplicationUser Author { get; set; } = null!;
}
