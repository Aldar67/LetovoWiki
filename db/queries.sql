-- LetovoWiki: три запроса для статистики (страница /statistics).
-- Те же запросы реализованы на LINQ в Components/Pages/Statistics.razor.
-- Запускать в pgAdmin (Query Tool) в базе letovowiki.

-- 1. Количество опубликованных статей по категориям (включая категории без статей).
--    Функция страницы: «Статьи по категориям».
SELECT c."Name"      AS category,
       COUNT(a."Id") AS articles
FROM "Categories" AS c
LEFT JOIN "Articles" AS a
       ON a."CategoryId" = c."Id" AND a."IsPublished"
GROUP BY c."Id", c."Name"
ORDER BY articles DESC, c."Name";

-- 2. Количество прошедших мероприятий по месяцам.
--    Функция страницы: «Прошедшие мероприятия по месяцам».
SELECT date_part('year',  e."EventDate")::int AS year,
       date_part('month', e."EventDate")::int AS month,
       COUNT(*)                               AS events
FROM "Events" AS e
WHERE e."IsPublished" AND e."EventDate" < CURRENT_DATE
GROUP BY 1, 2
ORDER BY 1, 2;

-- 3. Топ-5 авторов по числу опубликованных материалов (статьи + мероприятия).
--    Функция страницы: «Топ-5 авторов».
SELECT u."Id",
       u."DisplayName"                    AS author,
       COALESCE(a.cnt, 0) + COALESCE(e.cnt, 0) AS total
FROM "AspNetUsers" AS u
LEFT JOIN (SELECT "AuthorId", COUNT(*) AS cnt FROM "Articles" WHERE "IsPublished" GROUP BY "AuthorId") AS a
       ON a."AuthorId" = u."Id"
LEFT JOIN (SELECT "AuthorId", COUNT(*) AS cnt FROM "Events"   WHERE "IsPublished" GROUP BY "AuthorId") AS e
       ON e."AuthorId" = u."Id"
WHERE COALESCE(a.cnt, 0) + COALESCE(e.cnt, 0) > 0
ORDER BY total DESC, author
LIMIT 5;
