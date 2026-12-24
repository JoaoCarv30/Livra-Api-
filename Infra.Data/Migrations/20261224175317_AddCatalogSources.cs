using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CoverImageUrl",
                table: "Book",
                newName: "CoverImageSourceUrl");

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "Publisher",
                type: "text",
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddColumn<string>(
                name: "SourceId",
                table: "Publisher",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CoverImageObjectKey",
                table: "Book",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceId",
                table: "Book",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Isbn10",
                table: "Book",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Isbn13",
                table: "Book",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "Book",
                type: "text",
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "Author",
                type: "text",
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddColumn<string>(
                name: "SourceId",
                table: "Author",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                table: "Publisher");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "Publisher");

            migrationBuilder.DropColumn(
                name: "CoverImageObjectKey",
                table: "Book");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "Book");

            migrationBuilder.DropColumn(
                name: "Isbn10",
                table: "Book");

            migrationBuilder.DropColumn(
                name: "Isbn13",
                table: "Book");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "Book");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "Author");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "Author");

            migrationBuilder.RenameColumn(
                name: "CoverImageSourceUrl",
                table: "Book",
                newName: "CoverImageUrl");
        }
    }
}
