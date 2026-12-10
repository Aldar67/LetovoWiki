using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LetovoWiki.Data.Migrations
{
    /// <summary>
    /// Переименование ролей: Student → User, Admin → Moderator. Схема не меняется, только данные.
    /// Id ролей прежние, поэтому связи в AspNetUserRoles сохраняются.
    /// В новой пустой базе строк ещё нет: UPDATE ничего не затронет, а роли создаст DbSeeder.
    /// </summary>
    public partial class RenameRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            Rename(migrationBuilder, "Student", "User");
            Rename(migrationBuilder, "Admin", "Moderator");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            Rename(migrationBuilder, "User", "Student");
            Rename(migrationBuilder, "Moderator", "Admin");
        }

        private static void Rename(MigrationBuilder migrationBuilder, string from, string to) =>
            migrationBuilder.Sql(
                $"""UPDATE "AspNetRoles" SET "Name" = '{to}', "NormalizedName" = '{to.ToUpperInvariant()}' WHERE "NormalizedName" = '{from.ToUpperInvariant()}';""");
    }
}
