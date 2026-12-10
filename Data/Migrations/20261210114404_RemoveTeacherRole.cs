using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LetovoWiki.Data.Migrations
{
    /// <summary>
    /// Удаление роли Teacher. Схема не меняется, только данные.
    /// Тем, у кого была роль Teacher, сначала выдаётся User, чтобы никто не остался без роли.
    /// </summary>
    public partial class RemoveTeacherRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
                SELECT ur."UserId", u."Id"
                FROM "AspNetUserRoles" AS ur
                JOIN "AspNetRoles" AS t ON t."Id" = ur."RoleId" AND t."NormalizedName" = 'TEACHER'
                JOIN "AspNetRoles" AS u ON u."NormalizedName" = 'USER'
                ON CONFLICT DO NOTHING;
                """);

            // Связи с Teacher в AspNetUserRoles удаляются каскадно.
            migrationBuilder.Sql("""DELETE FROM "AspNetRoles" WHERE "NormalizedName" = 'TEACHER';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Возвращается только сама роль: кому она была выдана, после удаления уже неизвестно.
            migrationBuilder.Sql("""
                INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName")
                VALUES (gen_random_uuid()::text, 'Teacher', 'TEACHER')
                ON CONFLICT DO NOTHING;
                """);
        }
    }
}
