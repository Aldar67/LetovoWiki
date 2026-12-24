# LetovoWiki

Школьная вики Летово: статьи и мероприятия с категориями, поиском, личным кабинетом
и модерацией перед публикацией. Интерфейс в духе Википедии — боковое меню, вкладки
«Статья / Править», списки вместо карточек.

Рабочая версия: https://letovowiki.tagirka.space

## Возможности

- **Статьи и мероприятия** — категории, поиск, страницы авторов, сводная статистика.
- **Вики-ссылки в тексте** — `[[Название статьи]]`, `[[Название|текст ссылки]]` и обычные
  `https://…`; ссылка на несуществующий материал красная и ведёт на его создание.
- **Аккаунты** — ASP.NET Core Identity, вход по cookie, роли `User` и `Moderator`.
  Регистрация разрешена только с доменов из `Registration:AllowedDomains`
  (сейчас `student.letovo.ru`).
- **Права** — править и удалять материал может только его автор или модератор;
  проверка выполняется на сервере.
- **Модерация** — материал сохраняется черновиком, автор отправляет его на проверку,
  модератор одобряет или отклоняет с причиной в очереди `/moderation`.
  Публично видны только материалы со статусом `Published`.

## Стек

- .NET 10, Blazor Web App (Interactive Server)
- EF Core 10 + Npgsql, PostgreSQL
- ASP.NET Core Identity
- Свой CSS в `wwwroot/app.css`, без Bootstrap и JS-фреймворков

Подробнее: [docs/architecture.md](docs/architecture.md).

## Запуск для разработки

Нужны .NET SDK 10, PostgreSQL и Git.

```powershell
git clone git@github.com:Aldar67/LetovoWiki.git
cd LetovoWiki
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=letovowiki;Username=postgres;Password=ВАШ_ПАРОЛЬ"
dotnet run
```

Строка подключения хранится в `dotnet user-secrets` и в репозиторий не попадает.
В режиме Development при старте применяются миграции и добавляются демо-данные
(`DbSeeder`). Приложение откроется на `http://localhost:5146` или `https://localhost:7015`.

Применить миграции вручную:

```powershell
dotnet ef database update
```

## Запуск в Docker

Нужен только Docker с Compose:

```bash
docker compose up --build -d
```

Сайт откроется на http://localhost:8080. Compose поднимает PostgreSQL 17 и приложение;
данные БД хранятся в volume `pgdata`. Пароль задаётся переменной `DB_PASSWORD`
(по умолчанию `letovowiki`). В контейнере включён режим Development, поэтому миграции
и демо-данные применяются при старте автоматически.

Остановить: `docker compose down`; остановить и удалить данные: `docker compose down -v`.

## Настройка

`appsettings.json`:

```json
"Registration": {
  "AllowedDomains": {
    "student.letovo.ru": "User"
  }
}
```

Ключ — домен email, значение — роль, которая выдаётся при регистрации. Чтобы открыть
регистрацию учителям, добавьте строку с их доменом.

Роль `Moderator` назначается вручную: пользователь в `AspNetUsers`, роль в `AspNetRoles`,
строка в `AspNetUserRoles`. Письма сейчас не отправляются, подтверждение email отключено;
`SmtpEmailSender` включается секцией `Smtp` (`Host`, `Port`, `User`, `Password`, `From`)
и на реальном сервере не проверялся.

## Структура

```
Program.cs          регистрация сервисов, конвейер запросов, выход
Data/               сущности, AppDbContext, Fluent API, сидер, миграции
Services/           статьи, мероприятия, категории, профили, модерация, права, почта
Components/
  Layout/           MainLayout, NavMenu
  Pages/            страницы: главная, списки, просмотр, редакторы, кабинет, статистика, поиск
  Account/          вход, регистрация, подтверждение email (статический SSR)
  Shared/           переиспользуемые компоненты
db/                 schema.sql, queries.sql
docs/               архитектура, схема БД, EF Core, сравнение LINQ и SQL, гайд проекта
```

Зависимости направлены в одну сторону: `Components → Services → Data`.

## Страницы

| Путь | Назначение |
|---|---|
| `/` | Главная |
| `/articles`, `/articles/{slug}` | Список и просмотр статей |
| `/articles/new`, `/articles/{slug}/edit` | Создание и правка статьи |
| `/events`, `/events/{slug}` | Список и просмотр мероприятий |
| `/categories` | Категории |
| `/search` | Поиск |
| `/statistics` | Статистика |
| `/authors/{id}` | Профиль автора |
| `/dashboard` | Личный кабинет |
| `/moderation` | Очередь модерации (только `Moderator`) |
| `/account/login`, `/account/register` | Вход и регистрация |

## Документация

- [docs/project-guide.md](docs/project-guide.md) — первый запуск, карта проекта, работа в паре
- [docs/architecture.md](docs/architecture.md) — архитектура, безопасность, компромиссы
- [docs/database-explanation.md](docs/database-explanation.md) — объяснение схемы БД
- [docs/database-erd.md](docs/database-erd.md) — ER-диаграмма
- [docs/ef-core-explanation.md](docs/ef-core-explanation.md) — как устроен EF Core в проекте
- [docs/linq-sql-comparison.md](docs/linq-sql-comparison.md) — LINQ и тот же запрос на SQL
