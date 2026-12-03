using System.ComponentModel.DataAnnotations;
using LetovoWiki.Data;

namespace LetovoWiki.Services;

/// <summary>Краткое представление статьи или мероприятия для карточек и списков (без тяжёлого текста).</summary>
/// <param name="Kind">"articles" или "events" — часть URL.</param>
public record MaterialCard(
    string Kind, string Slug, string Title, string Summary,
    string CategoryName, string CategorySlug,
    string AuthorId, string AuthorName,
    DateOnly Date, bool IsPublished, string? Location = null);

public record CategoryItem(int Id, string Name, string Slug, string? Description, int ArticleCount, int EventCount);

/// <summary>Модель формы статьи. Валидация живёт здесь, а не в сущности: форма и БД — разные уровни.</summary>
public class ArticleInput
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Введите заголовок"), StringLength(200, MinimumLength = 3, ErrorMessage = "От 3 до 200 символов")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Введите краткое описание"), StringLength(500, ErrorMessage = "Не более 500 символов")]
    public string Summary { get; set; } = "";

    [Required(ErrorMessage = "Введите текст статьи"), StringLength(50000, MinimumLength = 20, ErrorMessage = "От 20 до 50 000 символов")]
    public string Content { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Выберите категорию")]
    public int CategoryId { get; set; }

    public bool IsPublished { get; set; } = true;

    public static ArticleInput From(Article a) => new()
    {
        Id = a.Id, Title = a.Title, Summary = a.Summary, Content = a.Content,
        CategoryId = a.CategoryId, IsPublished = a.IsPublished
    };
}

public class EventInput
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Введите название"), StringLength(200, MinimumLength = 3, ErrorMessage = "От 3 до 200 символов")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Введите описание"), StringLength(20000, MinimumLength = 10, ErrorMessage = "От 10 до 20 000 символов")]
    public string Description { get; set; } = "";

    [StringLength(200, ErrorMessage = "Не более 200 символов")]
    public string? Location { get; set; }

    public DateOnly EventDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Range(1, int.MaxValue, ErrorMessage = "Выберите категорию")]
    public int CategoryId { get; set; }

    public bool IsPublished { get; set; } = true;

    public static EventInput From(SchoolEvent e) => new()
    {
        Id = e.Id, Title = e.Title, Description = e.Description, Location = e.Location,
        EventDate = e.EventDate, CategoryId = e.CategoryId, IsPublished = e.IsPublished
    };
}
