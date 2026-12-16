using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170009_ActivePaymentSubmissionPerOrder")]
public sealed class ActivePaymentSubmissionPerOrder : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF EXISTS (
                    SELECT 1
                    FROM payment_submissions
                    WHERE status IN ('awaiting_evidence', 'pending_review')
                    GROUP BY order_id
                    HAVING COUNT(*) > 1
                ) THEN
                    RAISE EXCEPTION 'Cannot enforce one active payment submission per order: duplicate active submissions exist. Reconcile payment_submissions before retrying this migration.';
                END IF;
            END $$;

            CREATE UNIQUE INDEX ux_payment_submissions_one_active_per_order
                ON payment_submissions(order_id)
                WHERE status IN ('awaiting_evidence', 'pending_review');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS ux_payment_submissions_one_active_per_order;
            """);
    }
}
