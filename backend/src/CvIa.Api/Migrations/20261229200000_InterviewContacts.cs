using CvIa.Infrastructure.Rag.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CvIa.Api.Migrations;

[DbContext(typeof(RagDbContext))]
[Migration("20261229200000_InterviewContacts")]
public sealed class InterviewContacts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            CREATE TABLE interview_contacts (
                id uuid PRIMARY KEY,
                created_at timestamptz NOT NULL,
                lang text NOT NULL,
                name text NOT NULL,
                email text NOT NULL,
                company text NOT NULL,
                role text NOT NULL,
                message text NOT NULL,
                conversation text NOT NULL,
                emailed_at timestamptz,
                next_attempt_at timestamptz NOT NULL,
                attempts integer NOT NULL DEFAULT 0
            );
            CREATE INDEX ix_interview_contacts_created_at ON interview_contacts (created_at);
            """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP TABLE interview_contacts");
}
