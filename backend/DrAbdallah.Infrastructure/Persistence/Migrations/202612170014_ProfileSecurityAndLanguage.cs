using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170014_ProfileSecurityAndLanguage")]
public sealed class ProfileSecurityAndLanguage : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "language_code", table: "AspNetUsers", type: "character varying(5)",
            maxLength: 5, nullable: false, defaultValue: "ar");
        migrationBuilder.AddColumn<string>(
            name: "full_name", table: "AspNetUsers", type: "character varying(180)", maxLength: 180, nullable: true);
        migrationBuilder.AddColumn<DateOnly>(
            name: "birth_date", table: "AspNetUsers", type: "date", nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "governorate", table: "AspNetUsers", type: "character varying(120)", maxLength: 120, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "language_code", table: "student_profiles", type: "character varying(5)",
            maxLength: 5, nullable: false, defaultValue: "ar");

        migrationBuilder.CreateTable(
            name: "user_sessions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                session_key_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                device_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                user_agent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                last_activity_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_sessions", x => x.id);
                table.ForeignKey("fk_user_sessions_AspNetUsers_user_id", x => x.user_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "pending_email_changes",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                new_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_pending_email_changes", x => x.id);
                table.ForeignKey("fk_pending_email_changes_AspNetUsers_user_id", x => x.user_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "profile_avatars",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                content = table.Column<byte[]>(type: "bytea", nullable: false),
                content_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                width = table.Column<int>(type: "integer", nullable: false),
                height = table.Column<int>(type: "integer", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_profile_avatars", x => x.id);
                table.ForeignKey("fk_profile_avatars_AspNetUsers_user_id", x => x.user_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("ix_user_sessions_session_key_hash", "user_sessions", "session_key_hash", unique: true);
        migrationBuilder.CreateIndex("ix_user_sessions_user_id_revoked_at_expires_at", "user_sessions", new[] { "user_id", "revoked_at", "expires_at" });
        migrationBuilder.CreateIndex("ix_pending_email_changes_token_hash", "pending_email_changes", "token_hash", unique: true);
        migrationBuilder.CreateIndex("ix_pending_email_changes_user_id", "pending_email_changes", "user_id", unique: true, filter: "\"consumed_at\" IS NULL");
        migrationBuilder.CreateIndex("ix_profile_avatars_user_id", "profile_avatars", "user_id", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("profile_avatars");
        migrationBuilder.DropTable("pending_email_changes");
        migrationBuilder.DropTable("user_sessions");
        migrationBuilder.DropColumn(name: "language_code", table: "student_profiles");
        migrationBuilder.DropColumn(name: "governorate", table: "AspNetUsers");
        migrationBuilder.DropColumn(name: "birth_date", table: "AspNetUsers");
        migrationBuilder.DropColumn(name: "full_name", table: "AspNetUsers");
        migrationBuilder.DropColumn(name: "language_code", table: "AspNetUsers");
    }
}
