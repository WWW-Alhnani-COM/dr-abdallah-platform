using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170012_SupportTickets")]
public sealed class SupportTickets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("support_tickets",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                reference_number = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                subject = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                assigned_doctor_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_support_tickets", x => x.id);
                table.ForeignKey("fk_support_tickets_AspNetUsers_student_id", x => x.student_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("fk_support_tickets_AspNetUsers_assigned_doctor_id", x => x.assigned_doctor_id, "AspNetUsers", "Id", onDelete: ReferentialAction.SetNull);
            });
        migrationBuilder.CreateTable("support_messages",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                sender_id = table.Column<Guid>(type: "uuid", nullable: false),
                sender_role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                body = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_support_messages", x => x.id);
                table.ForeignKey("fk_support_messages_support_tickets_ticket_id", x => x.ticket_id, "support_tickets", "id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("fk_support_messages_AspNetUsers_sender_id", x => x.sender_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateTable("support_attachments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                message_id = table.Column<Guid>(type: "uuid", nullable: false),
                uploaded_by = table.Column<Guid>(type: "uuid", nullable: false),
                file_name = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                length = table.Column<long>(type: "bigint", nullable: false),
                content = table.Column<byte[]>(type: "bytea", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_support_attachments", x => x.id);
                table.ForeignKey("fk_support_attachments_support_tickets_ticket_id", x => x.ticket_id, "support_tickets", "id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("fk_support_attachments_support_messages_message_id", x => x.message_id, "support_messages", "id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("fk_support_attachments_AspNetUsers_uploaded_by", x => x.uploaded_by, "AspNetUsers", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("ix_support_tickets_reference_number", "support_tickets", "reference_number", unique: true);
        migrationBuilder.CreateIndex("ix_support_tickets_student_id_updated_at", "support_tickets", new[] { "student_id", "updated_at" });
        migrationBuilder.CreateIndex("ix_support_tickets_status_updated_at", "support_tickets", new[] { "status", "updated_at" });
        migrationBuilder.CreateIndex("ix_support_messages_ticket_id_created_at", "support_messages", new[] { "ticket_id", "created_at" });
        migrationBuilder.CreateIndex("ix_support_attachments_ticket_id_message_id", "support_attachments", new[] { "ticket_id", "message_id" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("support_attachments");
        migrationBuilder.DropTable("support_messages");
        migrationBuilder.DropTable("support_tickets");
    }
}
