using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170011_NotificationsAndWebPush")]
public sealed class NotificationsAndWebPush : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "notifications",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                event_key = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                title_ar = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                title_en = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                body_ar = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                body_en = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                target_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                push_sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                push_next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                push_attempt_count = table.Column<int>(type: "integer", nullable: false),
                push_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                push_last_error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notifications", x => x.id);
                table.ForeignKey("fk_notifications_AspNetUsers_user_id", x => x.user_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("fk_notifications_AspNetUsers_actor_user_id", x => x.actor_user_id, "AspNetUsers", "Id", onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "push_subscriptions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                endpoint = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                p256dh = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                auth = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                user_agent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                last_used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_push_subscriptions", x => x.id);
                table.ForeignKey("fk_push_subscriptions_AspNetUsers_user_id", x => x.user_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("ix_notifications_user_id_event_key", "notifications", new[] { "user_id", "event_key" }, unique: true);
        migrationBuilder.CreateIndex("ix_notifications_user_id_created_at", "notifications", new[] { "user_id", "created_at" });
        migrationBuilder.CreateIndex("ix_notifications_push_status_push_next_attempt_at_created_at", "notifications", new[] { "push_status", "push_next_attempt_at", "created_at" });
        migrationBuilder.CreateIndex("ix_push_subscriptions_endpoint", "push_subscriptions", "endpoint", unique: true);
        migrationBuilder.CreateIndex("ix_push_subscriptions_user_id_revoked_at", "push_subscriptions", new[] { "user_id", "revoked_at" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("push_subscriptions");
        migrationBuilder.DropTable("notifications");
    }
}
