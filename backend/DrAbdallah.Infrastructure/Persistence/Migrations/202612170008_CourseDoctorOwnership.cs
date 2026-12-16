using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170008_CourseDoctorOwnership")]
public sealed class CourseDoctorOwnership : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE courses
                ADD COLUMN owner_doctor_id uuid NULL
                REFERENCES "AspNetUsers"("Id") ON DELETE SET NULL;

            -- Preserve existing course access only when the database has exactly one
            -- Doctor account. With multiple doctors, legacy courses remain unassigned
            -- and fail closed until an explicit ownership decision is made.
            DO $$
            DECLARE
                doctor_count integer;
                only_doctor_id uuid;
            BEGIN
                SELECT COUNT(*) INTO doctor_count
                FROM "AspNetUsers" u
                INNER JOIN "AspNetUserRoles" ur ON ur."UserId" = u."Id"
                INNER JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                WHERE r."NormalizedName" = 'DOCTOR';

                IF doctor_count = 1 THEN
                    SELECT u."Id" INTO only_doctor_id
                    FROM "AspNetUsers" u
                    INNER JOIN "AspNetUserRoles" ur ON ur."UserId" = u."Id"
                    INNER JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                    WHERE r."NormalizedName" = 'DOCTOR';

                    UPDATE courses SET owner_doctor_id = only_doctor_id
                    WHERE owner_doctor_id IS NULL;
                END IF;
            END $$;

            CREATE INDEX ix_courses_owner_doctor_id ON courses(owner_doctor_id);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS ix_courses_owner_doctor_id;
            ALTER TABLE courses DROP COLUMN IF EXISTS owner_doctor_id;
            """);
    }
}
