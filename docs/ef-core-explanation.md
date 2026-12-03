# EF Core в LetovoWiki

## Что такое EF Core

Entity Framework Core — ORM: связывает классы C# с таблицами БД. Мы описываем модель классами, а EF Core строит SQL для запросов (`LINQ → SQL`) и для изменений (`SaveChanges → INSERT/UPDATE/DELETE`), следит за изменениями объектов и создаёт миграции.

## Сущности — `Data/Entities.cs`

Обычные классы (POCO): `ApplicationUser`, `Category`, `Article`, `SchoolEvent`.

- Свойство `Id` по соглашению становится первичным ключом.
- `CategoryId` + `Category` — внешний ключ и навигационное свойство. EF сам понимает, что это связь.
- `string Title { get; set; } = ""` — не-nullable строка → колонка `NOT NULL`; `string? Bio` → колонка допускает NULL (включена `Nullable`).
- `IOwnedMaterial` — интерфейс с `AuthorId`; через него одна проверка прав обслуживает и статьи, и мероприятия.

## AppDbContext — `Data/AppDbContext.cs`

```csharp
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
```

- Наследуется от `IdentityDbContext<ApplicationUser>`: в базе сразу появляются таблицы Identity.
- `DbSet<Article> Articles` — «таблица» в коде; запросы строятся от неё: `db.Articles.Where(...)`.
- `OnModelCreating` вызывает `base.OnModelCreating` (иначе Identity не настроится) и `ApplyConfigurationsFromAssembly` — подхватывает все классы `IEntityTypeConfiguration<T>` из `Data/Configurations`.

## Fluent API — `Data/Configurations/`

Каждая сущность — в своём файле. Атрибуты (`[MaxLength]`) в сущностях не используются: так сущности не зависят от деталей хранения, а вся конфигурация БД в одном месте. Что настроено: длины строк, `IsRequired`, уникальные индексы (`HasIndex(...).IsUnique()`), составной индекс `(IsPublished, CreatedAt)`, check-ограничения, связи и `OnDelete(Restrict)`, тип `date` для `EventDate`.

Валидация пользовательского ввода (`[Required]`, `[StringLength]`) вынесена в **модели форм** `ArticleInput` и `EventInput`. Это разные уровни: форма сообщает пользователю «введите заголовок», база защищает целостность независимо от приложения.

## Миграции

Миграция — C#-файл с методами `Up` (применить) и `Down` (откатить). EF сравнивает текущую модель со снимком `AppDbContextModelSnapshot.cs` и генерирует разницу.

```powershell
dotnet ef migrations add AddMyTables --output-dir Data/Migrations   # создать (делает ОДИН участник)
dotnet ef database update                                           # применить к БД
dotnet ef migrations script -o db/schema.sql                        # SQL-скрипт
dotnet ef migrations has-pending-model-changes                      # модель и миграции синхронны?
```

Таблица `__EFMigrationsHistory` в БД хранит список применённых миграций — так EF знает, что уже выполнено.

**Работа вдвоём.** Миграцию создаёт один человек и пушит в GitHub. Второй делает `git pull`, `dotnet tool restore` и запускает приложение (в Development миграции применяются автоматически) или `dotnet ef database update`. Если второй создаст свою миграцию с теми же таблицами, получится конфликт: две миграции пытаются создать одни и те же объекты.

## Подключение

`Program.cs`:

```csharp
builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(connectionString));
```

`UseNpgsql` подключает провайдер PostgreSQL. Строка подключения читается из `ConnectionStrings:Default` (user-secrets). `AddDbContextFactory` также регистрирует scoped-`AppDbContext`, который нужен Identity.

## Seeder — `Data/DbSeeder.cs`

Идемпотентный: перед каждой вставкой проверяет уникальный ключ (`AnyAsync(c => c.Slug == ...)`). Повторный запуск ничего не добавляет. Автор демо-материалов — служебная учётная запись `editorial@letovowiki.invalid` без пароля (домен `.invalid` зарезервирован и не существует), поэтому реальных учеников среди данных нет.

## Ключевые понятия для защиты

- **Tracking vs `AsNoTracking`.** По умолчанию EF отслеживает загруженные объекты, чтобы потом найти изменения. Для чтения (списки) отслеживание не нужно — `AsNoTracking()` быстрее.
- **Отложенное выполнение.** `db.Articles.Where(...)` — это ещё не запрос, а описание. SQL уходит в БД на `ToListAsync()`, `CountAsync()`, `FirstOrDefaultAsync()`.
- **`Include` и проекция.** `Include` подгружает связанные сущности целиком. `Select(a => new { ... })` забирает только нужные колонки — используется в списках.
- **Параметризация.** Значения из C# уходят в SQL как параметры (`@slug`), поэтому SQL-инъекции невозможны.
