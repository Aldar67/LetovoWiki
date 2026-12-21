using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LetovoWiki.Data;

/// <summary>
/// Начальные данные. Идемпотентен: каждая запись проверяется по уникальному ключу (slug / имя / email),
/// поэтому повторный запуск ничего не дублирует.
/// Данные демонстрационные; автор — служебная учётная запись без пароля (войти под ней нельзя).
/// </summary>
public static class DbSeeder
{
    public static readonly string[] Roles = ["User", "Moderator"];
    private const string EditorialEmail = "editorial@letovowiki.invalid"; // .invalid — зарезервированный несуществующий домен

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var editor = await userManager.FindByEmailAsync(EditorialEmail);
        if (editor is null)
        {
            editor = new ApplicationUser
            {
                UserName = EditorialEmail, Email = EditorialEmail, EmailConfirmed = true,
                DisplayName = "Редакция LetovoWiki", Bio = "Служебная учётная запись для демонстрационных материалов."
            };
            var result = await userManager.CreateAsync(editor); // без пароля
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        var categories = new (string Name, string Slug, string Description)[]
        {
            ("Учёба", "study", "Предметы, олимпиады, проекты и советы по учёбе"),
            ("Школьная жизнь", "school-life", "Традиции, клубы и повседневная жизнь школы"),
            ("Наука", "science", "Исследования, лаборатории и научные конференции"),
            ("Спорт", "sports", "Секции, соревнования и турниры"),
            ("Творчество", "arts", "Театр, музыка, дизайн и фестивали"),
        };
        foreach (var (name, slug, description) in categories)
            if (!await db.Categories.AnyAsync(c => c.Slug == slug))
                db.Categories.Add(new Category { Name = name, Slug = slug, Description = description });
        await db.SaveChangesAsync();

        var cat = await db.Categories.ToDictionaryAsync(c => c.Slug, c => c.Id);

        var articles = new (string Slug, string Title, string Summary, string Content, string Category)[]
        {
            ("kak-pisat-statyu-v-wiki", "Как писать статью в LetovoWiki",
                "Короткое руководство для новых авторов.",
                "Выберите категорию, придумайте понятный заголовок и напишите краткое описание — оно показывается в списках.\n\nТекст разбивайте на абзацы. Черновик можно сохранить, а затем отправить статью на модерацию.\n\nРедактировать и удалять материал может только его автор или модератор.",
                "school-life"),
            ("podgotovka-k-olimpiade", "Подготовка к олимпиаде: план на месяц",
                "Как распределить время и не выгореть.",
                "Разделите подготовку на недели: теория, задачи средней сложности, пробные туры, разбор ошибок.\n\nВедите журнал ошибок — записывайте, где именно потеряли баллы, и возвращайтесь к этим темам.\n\nНе забывайте про отдых: перед туром важнее выспаться, чем решить ещё одну задачу.",
                "study"),
            ("proektnaya-rabota-s-chego-nachat", "Проектная работа: с чего начать",
                "Выбор темы, научного руководителя и формата защиты.",
                "Начните с вопроса, который вам действительно интересен. Сформулируйте гипотезу и определите, как её можно проверить.\n\nНайдите руководителя заранее и согласуйте с ним план работы по этапам.\n\nГотовьте защиту с самого начала: фиксируйте результаты и источники.",
                "science"),
            ("spravka-po-vike", "Справка по LetovoWiki",
                "Как устроена вики и как ссылаться на другие материалы.",
                "LetovoWiki — вики школы. Начните с материалов: [[Как писать статью в LetovoWiki]].\n\nПолезное для учёбы: [[Подготовка к олимпиаде: план на месяц]] и [[Проектная работа: с чего начать]]. О внеучебной жизни — [[Клубы и секции: как выбрать|про клубы и секции]].\n\nО мероприятиях: [[День знаний]], [[Научная конференция школьников]].\n\nСсылка на несуществующую статью выглядит красной: [[Статья, которой пока нет]]. Нажмите на неё, чтобы создать.\n\nВнешняя ссылка: https://ru.wikipedia.org",
                "school-life"),
            ("klubnaya-zhizn", "Клубы и секции: как выбрать",
                "Обзор того, на что стоит обратить внимание при выборе кружка.",
                "Сходите на пробное занятие в два-три клуба. Оцените нагрузку и совместимость с расписанием.\n\nСпросите участников, чем клуб занимается в течение года и есть ли выступления или соревнования.\n\nНе бойтесь сменить клуб, если он не подошёл.",
                "school-life"),
        };
        foreach (var a in articles)
            if (!await db.Articles.AnyAsync(x => x.Slug == a.Slug))
                db.Articles.Add(new Article
                {
                    Slug = a.Slug, Title = a.Title, Summary = a.Summary, Content = a.Content,
                    CategoryId = cat[a.Category], AuthorId = editor.Id, Status = PublicationStatus.Published
                });

        var events = new (string Slug, string Title, string Description, string? Location, DateOnly Date, string Category)[]
        {
            ("den-znaniy-2026", "День знаний",
                "Торжественная линейка и знакомство с новыми одноклассниками.", "Главный двор", new(2026, 9, 1), "school-life"),
            ("osenniy-kross", "Осенний кросс",
                "Забег на 3 км для учеников всех классов. Участвовали команды от каждого класса.", "Школьный парк", new(2026, 9, 26), "sports"),
            ("nauchnaya-konferenciya", "Научная конференция школьников",
                "Защита исследовательских проектов перед жюри из преподавателей.", "Актовый зал", new(2026, 10, 17), "science"),
            ("festival-tvorchestva", "Фестиваль творчества",
                "Концерт, выставка работ и театральные постановки.", "Актовый зал", new(2026, 11, 7), "arts"),
            ("turnir-po-shahmatam", "Турнир по шахматам",
                "Открытый турнир по швейцарской системе, семь туров.", "Библиотека", new(2026, 11, 21), "sports"),
        };
        foreach (var e in events)
            if (!await db.Events.AnyAsync(x => x.Slug == e.Slug))
                db.Events.Add(new SchoolEvent
                {
                    Slug = e.Slug, Title = e.Title, Description = e.Description, Location = e.Location,
                    EventDate = e.Date, CategoryId = cat[e.Category], AuthorId = editor.Id, Status = PublicationStatus.Published
                });

        await db.SaveChangesAsync();
    }
}
