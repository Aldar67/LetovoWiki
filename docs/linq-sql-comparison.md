# LINQ и SQL: сравнение трёх запросов

Страница `/statistics` (`Components/Pages/Statistics.razor`) выполняет три запроса на LINQ. Рукописный SQL — `db/queries.sql`. SQL ниже под заголовком «Генерирует EF Core» — **реально записанный в лог** (в Development включено логирование `Microsoft.EntityFrameworkCore.Database.Command` в `appsettings.Development.json`); имена параметров и алиасов приведены как в логе.

Все три запроса асинхронные (`ToListAsync`), группировка и подсчёт выполняются в PostgreSQL: в память приходит только итоговая таблица (по строке на категорию/месяц/автора), а не все статьи.

## 1. Статьи по категориям

**LINQ**
```csharp
byCategory = await db.Categories
    .OrderByDescending(c => c.Articles.Count(a => a.IsPublished)).ThenBy(c => c.Name)
    .Select(c => new CategoryStat(c.Name, c.Articles.Count(a => a.IsPublished)))
    .ToListAsync();
```

**Генерирует EF Core**
```sql
SELECT c."Name", (
    SELECT count(*)::int
    FROM "Articles" AS a0
    WHERE c."Id" = a0."CategoryId" AND a0."IsPublished")
FROM "Categories" AS c
ORDER BY (
    SELECT count(*)::int
    FROM "Articles" AS a
    WHERE c."Id" = a."CategoryId" AND a."IsPublished") DESC, c."Name"
```

**Мой SQL** — `LEFT JOIN` + `GROUP BY`. **Различие:** EF использует коррелированный подзапрос для каждой категории, я — соединение с группировкой. Результат одинаков (категории без статей дают 0 в обоих), планы разные; на нашем объёме разницы нет. EF повторяет подзапрос в `ORDER BY`, потому что в LINQ сортировка записана отдельно от проекции; PostgreSQL обычно вычисляет его один раз. `::int` — приведение, потому что `count(*)` в PostgreSQL возвращает `bigint`, а в C# мы ждём `int`.

## 2. Прошедшие мероприятия по месяцам

**LINQ**
```csharp
var today = DateOnly.FromDateTime(DateTime.UtcNow);
byMonth = await db.Events
    .Where(e => e.IsPublished && e.EventDate < today)
    .GroupBy(e => new { e.EventDate.Year, e.EventDate.Month })
    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
    .Select(g => new MonthStat(g.Key.Year, g.Key.Month, g.Count()))
    .ToListAsync();
```

**Генерирует EF Core**
```sql
SELECT e0."Year", e0."Month", count(*)::int
FROM (
    SELECT date_part('year', e."EventDate")::int AS "Year", date_part('month', e."EventDate")::int AS "Month"
    FROM "Events" AS e
    WHERE e."IsPublished" AND e."EventDate" < @today
) AS e0
GROUP BY e0."Year", e0."Month"
ORDER BY e0."Year", e0."Month"
```

**Мой SQL** — без вложенного запроса, группировка по номерам колонок `GROUP BY 1, 2`, дата отсечения `CURRENT_DATE`. **Различия:** (1) EF оборачивает выборку в подзапрос, чтобы сгруппировать по вычисленным `Year`/`Month`; (2) вместо `CURRENT_DATE` — параметр `@today`: дата берётся на стороне приложения (UTC), и значение передаётся безопасно параметром. `e.EventDate.Year` Npgsql переводит в `date_part('year', ...)`.

## 3. Топ-5 авторов

**LINQ**
```csharp
topAuthors = await db.Users
    .Select(u => new { u.Id, u.DisplayName,
        Total = u.Articles.Count(a => a.IsPublished) + u.Events.Count(e => e.IsPublished) })
    .Where(x => x.Total > 0)
    .OrderByDescending(x => x.Total).ThenBy(x => x.DisplayName)
    .Take(5)
    .Select(x => new AuthorStat(x.Id, x.DisplayName, x.Total))
    .ToListAsync();
```

**Генерирует EF Core** (сокращённо: подзапросы `count(*)` по `Articles` и `Events` повторяются в `SELECT`, `WHERE` и `ORDER BY`)
```sql
SELECT a."Id", a."DisplayName", (
    SELECT count(*)::int FROM "Articles" AS a2 WHERE a."Id" = a2."AuthorId" AND a2."IsPublished") + (
    SELECT count(*)::int FROM "Events" AS e1 WHERE a."Id" = e1."AuthorId" AND e1."IsPublished")
FROM "AspNetUsers" AS a
WHERE (...те же два подзапроса...) > 0
ORDER BY (...те же два подзапроса...) DESC, a."DisplayName"
LIMIT @p
```

**Мой SQL** — два агрегирующих подзапроса, соединённых `LEFT JOIN` с пользователями. **Различия:** EF считает коррелированными подзапросами и повторяет их трижды (в списке, фильтре и сортировке); мой SQL группирует каждую таблицу один раз. Результат тот же.

**Что пошло не так при разработке (компромисс).** Первый вариант — `Articles.Select(AuthorId).Concat(Events.Select(AuthorId)).GroupBy(...).Join(Users)` — EF Core 10 **не смог перевести в SQL** (`InvalidOperationException: The LINQ expression ... could not be translated`). Выбран эквивалентный вариант с подзапросами. Ещё одна ловушка: `Where(x => x.Total > 0)` нельзя писать после проекции в `record` через конструктор — EF не «видит» через него свойства; поэтому используется анонимный тип, а `AuthorStat` создаётся последним `Select`.

## Как проверить самим

1. Запустите приложение в Development и откройте `/statistics`.
2. В консоли `dotnet run` найдите строки `Executed DbCommand` — это SQL EF Core.
3. Откройте `db/queries.sql` в pgAdmin (Query Tool на базе `letovowiki`) и выполните запросы по очереди; сравните результаты с таблицами на странице.

> Примечание: `db/queries.sql` написан вручную; SQL EF Core проверен запуском приложения, а сам файл `queries.sql` в pgAdmin я не выполнял — прогоните его и сверьте цифры.
