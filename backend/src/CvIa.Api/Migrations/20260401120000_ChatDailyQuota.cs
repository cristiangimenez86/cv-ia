using CvIa.Infrastructure.Rag.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CvIa.Api.Migrations;

[DbContext(typeof(RagDbContext))]
[Migration("20260401120000_ChatDailyQuota")]
public sealed class ChatDailyQuota : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            CREATE TABLE chat_daily_quota (
                id integer PRIMARY KEY CHECK (id = 1),
                utc_day date NOT NULL,
                requests integer NOT NULL CHECK (requests > 0)
            )
            """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP TABLE chat_daily_quota");
}
