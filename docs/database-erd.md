# LetovoWiki — ER-модель базы данных

Статус: **соответствует миграции `AddMyTables`** (проверено: `dotnet ef migrations has-pending-model-changes` — изменений нет). `db/schema.sql` получен из EF Core командой `dotnet ef migrations script`, а не написан вручную. Подробный разбор каждого поля — в [database-explanation.md](database-explanation.md).

## Принцип

Таблиц Identity создаётся несколько, но *своих* всего три: `Categories`, `Articles`, `Events`. Пользователь — это `AspNetUsers` (расширен классом `ApplicationUser`). Отдельные таблицы «Авторы», «Профили», «Домены» не нужны:

- профиль автора = строка `AspNetUsers` + его статьи/мероприятия;
- роли (User/Moderator) уже есть в Identity (`AspNetRoles`, `AspNetUserRoles`);
- разрешённые email-домены хранятся в конфигурации (`Registration:AllowedDomains`), а не в БД — добавить домен учителей = одна строка в `appsettings.json`, код не меняется.

## ER-диаграмма

```mermaid
erDiagram
    AspNetUsers ||--o{ Articles : "пишет (AuthorId)"
    AspNetUsers ||--o{ Events : "создаёт (AuthorId)"
    Categories  ||--o{ Articles : "содержит (CategoryId)"
    Categories  ||--o{ Events : "содержит (CategoryId)"
    AspNetUsers ||--o{ AspNetUserRoles : "имеет"
    AspNetRoles ||--o{ AspNetUserRoles : "назначена"

    AspNetUsers {
        text Id PK
        varchar(256) UserName UK "NormalizedUserName"
        varchar(256) Email "NormalizedEmail, уникальность через Identity"
        boolean EmailConfirmed
        text PasswordHash "хэш PBKDF2, не пароль"
        varchar(100) DisplayName "ApplicationUser"
        varchar(1000) Bio "ApplicationUser, null"
        timestamptz CreatedAt "ApplicationUser"
    }
    AspNetRoles {
        text Id PK
        varchar(256) Name UK "User, Moderator"
    }
    AspNetUserRoles {
        text UserId PK, FK
        text RoleId PK, FK
    }
    Categories {
        integer Id PK "identity"
        varchar(100) Name UK
        varchar(100) Slug UK
        varchar(500) Description "null"
    }
    Articles {
        integer Id PK "identity"
        varchar(200) Title
        varchar(220) Slug UK
        varchar(500) Summary
        text Content
        integer CategoryId FK "RESTRICT"
        text AuthorId FK "RESTRICT"
        integer Status "0 Draft, 1 Pending, 2 Published, 3 Rejected"
        varchar(500) ModerationNote "null"
        timestamptz CreatedAt
        timestamptz UpdatedAt "null"
    }
    Events {
        integer Id PK "identity"
        varchar(200) Title
        varchar(220) Slug UK
        text Description
        varchar(200) Location "null"
        date EventDate
        integer CategoryId FK "RESTRICT"
        text AuthorId FK "RESTRICT"
        integer Status "0 Draft, 1 Pending, 2 Published, 3 Rejected"
        varchar(500) ModerationNote "null"
        timestamptz CreatedAt
        timestamptz UpdatedAt "null"
    }
```

(`AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims` создаются Identity автоматически; в диаграмму не вынесены, чтобы не засорять её.)

## Связи

| Связь | One | Many | Зачем | EF Core |
|---|---|---|---|---|
| Пользователь → Статьи | `ApplicationUser` | `Article` | Авторство; на нём строятся проверка «редактировать можно только своё», профиль автора, топ-5 | `Article.AuthorId` + `Article.Author`; `ApplicationUser.Articles`; `HasOne(...).WithMany(...).HasForeignKey(...)` |
| Пользователь → Мероприятия | `ApplicationUser` | `SchoolEvent` | То же для мероприятий | аналогично |
| Категория → Статьи | `Category` | `Article` | Группировка и фильтр, статистика №1 | `Article.CategoryId` + `Category.Articles` |
| Категория → Мероприятия | `Category` | `SchoolEvent` | Одни и те же категории для обоих типов материалов (не две таблицы категорий) | `SchoolEvent.CategoryId` |

Все FK — `ON DELETE RESTRICT`: нельзя удалить категорию, пока в ней есть материалы, и нельзя удалить пользователя-автора вместе с его материалами (для школьной вики потеря контента при удалении аккаунта хуже, чем отказ в удалении).

## Ограничения и индексы

- `Categories.Name`, `Categories.Slug` — уникальные.
- `Articles.Slug`, `Events.Slug` — уникальные (человекочитаемый URL `/articles/moya-statya`).
- Индексы по FK: `Articles(CategoryId)`, `Articles(AuthorId)`, `Events(CategoryId)`, `Events(AuthorId)` — для JOIN/GROUP BY статистики и профиля автора.
- `Events(EventDate)` — для группировки по месяцам и сортировки.
- Составной индекс `Articles(Status, CreatedAt)` — лента опубликованных (Status = 2).
- Обязательные поля `NOT NULL`: заголовок, контент, категория, автор, даты создания.

## Решения, которые нужно уметь объяснить

1. **Почему `SchoolEvent`, а не `Event`?** `Event` — ключевое слово C#. Таблица в БД называется `Events`.
2. **Почему не одна таблица `Materials` с полем `Type`?** У статьи и мероприятия разные поля (дата и место только у мероприятия); общая таблица дала бы много NULL.
3. **Почему домены не в БД?** Первый этап — один домен; конфигурация проще, а расширение не требует миграций.
4. **Почему `timestamptz` для `CreatedAt`, а `date` для `EventDate`?** Момент создания — точное время, Npgsql принимает для `timestamptz` только UTC, поэтому храним UTC. Мероприятие привязано к календарному дню, часовой пояс тут не нужен; `DateOnly` ↔ `date` избавляет от ошибок сдвига дат.
5. **Подтверждение email:** `RequireConfirmedEmail = true`; домен проверяется при регистрации *и* ссылка подтверждения доказывает владение ящиком.
