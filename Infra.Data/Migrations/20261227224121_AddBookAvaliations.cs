using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBookAvaliations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AverageRating",
                table: "Book",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BookAvaliations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rating = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookAvaliations", x => x.Id);
                    table.CheckConstraint("CK_BookAvaliations_Rating", "\"Rating\" BETWEEN 0 AND 5");
                    table.ForeignKey(
                        name: "FK_BookAvaliations_Book_BookId",
                        column: x => x.BookId,
                        principalTable: "Book",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BookAvaliations_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BookAvaliations_BookId_UserId",
                table: "BookAvaliations",
                columns: new[] { "BookId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookAvaliations_UserId",
                table: "BookAvaliations",
                column: "UserId");

            migrationBuilder.Sql("""
                CREATE FUNCTION refresh_book_average_rating() RETURNS trigger
                LANGUAGE plpgsql AS $$
                DECLARE
                    affected_books uuid[];
                BEGIN
                    IF TG_OP = 'INSERT' THEN
                        affected_books := ARRAY[NEW."BookId"];
                    ELSIF TG_OP = 'DELETE' THEN
                        affected_books := ARRAY[OLD."BookId"];
                    ELSE
                        affected_books := ARRAY[OLD."BookId", NEW."BookId"];
                    END IF;

                    -- Serialize changes for each book before reading the current ratings.
                    PERFORM 1 FROM "Book"
                    WHERE "Id" = ANY(affected_books)
                    ORDER BY "Id"
                    FOR NO KEY UPDATE;

                    UPDATE "Book" AS book
                    SET "AverageRating" = (
                        SELECT round(avg(avaliation."Rating"), 2)
                        FROM "BookAvaliations" AS avaliation
                        WHERE avaliation."BookId" = book."Id"
                    )
                    WHERE book."Id" = ANY(affected_books);

                    RETURN NULL;
                END;
                $$;

                CREATE TRIGGER refresh_book_average_rating
                AFTER INSERT OR UPDATE OF "BookId", "Rating" OR DELETE ON "BookAvaliations"
                FOR EACH ROW EXECUTE FUNCTION refresh_book_average_rating();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER refresh_book_average_rating ON "BookAvaliations";
                DROP FUNCTION refresh_book_average_rating();
                """);

            migrationBuilder.DropTable(
                name: "BookAvaliations");

            migrationBuilder.DropColumn(
                name: "AverageRating",
                table: "Book");
        }
    }
}
