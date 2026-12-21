# База данных: подробное объяснение

База называется `letovowiki`. Схема — `db/schema.sql` (получена из миграции). Ниже — свои таблицы; таблицы Identity (`AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`) создаются автоматически и в проекте не используются напрямую.

## AspNetUsers — пользователи

| Поле | Тип | Ограничения | Зачем |
|---|---|---|---|
| `Id` | text | PK | Идентификатор (GUID в строке), задаётся Identity |
| `UserName` | varchar(256) | уникальный индекс по `NormalizedUserName` | Логин; в проекте равен email |
| `Email`, `NormalizedEmail` | varchar(256) | индекс | Нормализованный (верхний регистр) вариант нужен для регистронезависимого поиска |
| `EmailConfirmed` | boolean | NOT NULL | Подтверждён ли email; без этого вход запрещён |
| `PasswordHash` | text | null | **Хэш**, не пароль. У служебной учётной записи редакции — NULL, войти нельзя |
| `SecurityStamp`, `ConcurrencyStamp` | text | | Служебные: инвалидация сессий и защита от конфликтов правок |
| `LockoutEnd`, `LockoutEnabled`, `AccessFailedCount` | | | Блокировка после 5 неверных паролей |
| **`DisplayName`** | varchar(100) | NOT NULL | Имя автора, показываемое на сайте |
| **`Bio`** | varchar(1000) | null | «О себе» в профиле |
| **`CreatedAt`** | timestamptz | NOT NULL | Дата регистрации (UTC) |

Жирным выделены поля, добавленные нами в `ApplicationUser`. Остальные — из `IdentityUser`.

## AspNetRoles и AspNetUserRoles — роли

`AspNetRoles(Id, Name, NormalizedName)` — справочник ролей `User`, `Moderator` (создаются сидером). `AspNetUserRoles(UserId, RoleId)` — связь **многие-ко-многим** между пользователями и ролями; составной первичный ключ `(UserId, RoleId)` запрещает дубликаты. Роль выдаётся при регистрации по домену email.

## Categories — категории

| Поле | Тип | Ограничения |
|---|---|---|
| `Id` | integer | PK, identity (автоинкремент) |
| `Name` | varchar(100) | NOT NULL, UNIQUE |
| `Slug` | varchar(100) | NOT NULL, UNIQUE — часть URL (`?category=science`) |
| `Description` | varchar(500) | null |

Одна таблица категорий обслуживает и статьи, и мероприятия — не нужно дублировать справочник.

## Articles — статьи

| Поле | Тип | Ограничения | Зачем |
|---|---|---|---|
| `Id` | integer | PK, identity | |
| `Title` | varchar(200) | NOT NULL, CHECK (`length(trim(Title)) > 0`) | Заголовок; check не даёт сохранить заголовок из одних пробелов даже в обход приложения |
| `Slug` | varchar(220) | NOT NULL, UNIQUE | Адрес `/articles/{slug}`; уникален, чтобы URL однозначно указывал на статью |
| `Summary` | varchar(500) | NOT NULL | Краткое описание для карточек |
| `Content` | text | NOT NULL | Текст без ограничения длины (валидация на 50 000 — в форме) |
| `Status` | integer | NOT NULL, default 0 | Статус модерации: 0 Draft, 1 Pending, 2 Published, 3 Rejected |
| `ModerationNote` | varchar(500) | null | Комментарий модератора (заполняется при отклонении) |
| `CreatedAt` | timestamptz | NOT NULL | UTC |
| `UpdatedAt` | timestamptz | null | Заполняется при правке |
| `CategoryId` | integer | FK → Categories(Id), RESTRICT, NOT NULL | |
| `AuthorId` | text | FK → AspNetUsers(Id), RESTRICT, NOT NULL | |

Индексы: уникальный по `Slug`; `(Status, CreatedAt)` — лента опубликованных; по `CategoryId` и `AuthorId` — их EF создаёт автоматически для внешних ключей (ускоряют JOIN и `GROUP BY`).

## Events — мероприятия

То же, что `Articles`, но вместо `Summary/Content`: `Description` (text), `Location` varchar(200) null, `EventDate` **date** (календарный день без времени). Дополнительный индекс по `EventDate` для группировки по месяцам. Название сущности в C# — `SchoolEvent`, потому что `Event` — ключевое слово языка.

## Связи

Все связи «один-ко-многим», все внешние ключи — `ON DELETE RESTRICT`.

| Связь | One | Many | Смысл |
|---|---|---|---|
| Пользователь → статьи | `AspNetUsers` | `Articles.AuthorId` | Автор написал много статей; статья имеет ровно одного автора |
| Пользователь → мероприятия | `AspNetUsers` | `Events.AuthorId` | то же |
| Категория → статьи | `Categories` | `Articles.CategoryId` | В категории много статей; статья — в одной категории |
| Категория → мероприятия | `Categories` | `Events.CategoryId` | то же |

В EF Core сторона Many хранит внешний ключ (`Article.CategoryId`) и навигацию на «один» (`Article.Category`); сторона One хранит коллекцию (`Category.Articles`). Настройка: `HasOne(a => a.Category).WithMany(c => c.Articles).HasForeignKey(a => a.CategoryId).OnDelete(DeleteBehavior.Restrict)`.

**Почему RESTRICT, а не CASCADE.** С CASCADE удаление категории или аккаунта молча уничтожило бы все материалы. Для вики потеря знаний хуже, чем отказ в удалении: база вернёт ошибку, и модератор сначала перенесёт материалы.

## Нормализация

- 1НФ: все поля атомарны (нет списков в одной ячейке).
- 2НФ/3НФ: данные категории и автора хранятся один раз и подтягиваются по ключу; в статье нет «имени категории» или «имени автора».
- Единственное осознанное «нарушение» — `Slug`, производная от заголовка. Он хранится, а не вычисляется, потому что URL не должен меняться при правке заголовка.
