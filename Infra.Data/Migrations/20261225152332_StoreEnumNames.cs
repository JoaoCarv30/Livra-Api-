using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infra.Data.Migrations
{
    /// <inheritdoc />
    public partial class StoreEnumNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "UserBook" ALTER COLUMN "ReadingStatus" TYPE text
                USING CASE "ReadingStatus"
                    WHEN 0 THEN 'WantToRead'
                    WHEN 1 THEN 'Reading'
                    WHEN 2 THEN 'Finished'
                    WHEN 3 THEN 'Paused'
                    WHEN 4 THEN 'Abandoned'
                END;

                ALTER TABLE "Post" ALTER COLUMN "Type" TYPE text
                USING CASE "Type"
                    WHEN 0 THEN 'Review'
                    WHEN 1 THEN 'ReadingCompleted'
                    WHEN 2 THEN 'Discussion'
                    WHEN 3 THEN 'Recommendation'
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "UserBook" ALTER COLUMN "ReadingStatus" TYPE integer
                USING CASE "ReadingStatus"
                    WHEN 'WantToRead' THEN 0
                    WHEN 'Reading' THEN 1
                    WHEN 'Finished' THEN 2
                    WHEN 'Paused' THEN 3
                    WHEN 'Abandoned' THEN 4
                END;

                ALTER TABLE "Post" ALTER COLUMN "Type" TYPE integer
                USING CASE "Type"
                    WHEN 'Review' THEN 0
                    WHEN 'ReadingCompleted' THEN 1
                    WHEN 'Discussion' THEN 2
                    WHEN 'Recommendation' THEN 3
                END;
                """);
        }
    }
}
