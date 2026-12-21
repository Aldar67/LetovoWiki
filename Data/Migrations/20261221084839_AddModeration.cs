using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LetovoWiki.Data.Migrations
{
    /// <summary>
    /// Модерация перед публикацией: bool IsPublished заменяется на int Status
    /// (0 Draft, 1 Pending, 2 Published, 3 Rejected) + комментарий модератора ModerationNote.
    /// Backfill: всё, что было опубликовано (IsPublished = true), остаётся опубликованным (Status = 2).
    /// </summary>
    public partial class AddModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Articles_IsPublished_CreatedAt",
                table: "Articles");

            migrationBuilder.AddColumn<string>(
                name: "ModerationNote",
                table: "Events",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Events",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ModerationNote",
                table: "Articles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Articles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Backfill: опубликованное остаётся опубликованным, остальное становится черновиком (0 по умолчанию).
            migrationBuilder.Sql("""
                UPDATE "Articles" SET "Status" = 2 WHERE "IsPublished";
                UPDATE "Events" SET "Status" = 2 WHERE "IsPublished";
                """);

            migrationBuilder.DropColumn(
                name: "IsPublished",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "IsPublished",
                table: "Articles");

            migrationBuilder.CreateIndex(
                name: "IX_Articles_Status_CreatedAt",
                table: "Articles",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Articles_Status_CreatedAt",
                table: "Articles");

            migrationBuilder.AddColumn<bool>(
                name: "IsPublished",
                table: "Events",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublished",
                table: "Articles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Обратный backfill: опубликованным (Status = 2) возвращается признак «опубликовано».
            migrationBuilder.Sql("""
                UPDATE "Articles" SET "IsPublished" = ("Status" = 2);
                UPDATE "Events" SET "IsPublished" = ("Status" = 2);
                """);

            migrationBuilder.DropColumn(
                name: "ModerationNote",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "ModerationNote",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Articles");

            migrationBuilder.CreateIndex(
                name: "IX_Articles_IsPublished_CreatedAt",
                table: "Articles",
                columns: new[] { "IsPublished", "CreatedAt" });
        }
    }
}
