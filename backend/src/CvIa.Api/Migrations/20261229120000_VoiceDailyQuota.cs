using CvIa.Infrastructure.Rag.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CvIa.Api.Migrations;

[DbContext(typeof(RagDbContext))]
[Migration("20261229120000_VoiceDailyQuota")]
public sealed class VoiceDailyQuota : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            CREATE TABLE voice_daily_quota (
                id integer PRIMARY KEY CHECK (id = 1),
                utc_day date NOT NULL,
                seconds integer NOT NULL CHECK (seconds >= 0)
            )
            """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP TABLE voice_daily_quota");
}
