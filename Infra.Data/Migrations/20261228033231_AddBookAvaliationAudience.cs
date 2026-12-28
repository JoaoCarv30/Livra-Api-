using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBookAvaliationAudience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Audience",
                table: "BookAvaliations",
                type: "text",
                nullable: false,
                defaultValue: "Public");

            migrationBuilder.AddColumn<bool>(
                name: "HasSpoiler",
                table: "BookAvaliations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_BookAvaliations_Audience",
                table: "BookAvaliations",
                sql: "\"Audience\" IN ('Public', 'FriendsOnly', 'Private')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_BookAvaliations_Audience",
                table: "BookAvaliations");

            migrationBuilder.DropColumn(
                name: "Audience",
                table: "BookAvaliations");

            migrationBuilder.DropColumn(
                name: "HasSpoiler",
                table: "BookAvaliations");
        }
    }
}
