using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170010_PlanOrderSnapshots")]
public sealed class PlanOrderSnapshots : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE purchase_orders
                ADD COLUMN plan_snapshot_json jsonb NULL;

            COMMENT ON COLUMN purchase_orders.plan_snapshot_json IS
                'Immutable checkout snapshot for plan orders: code, localized names, duration, amount, currency, and course IDs. Legacy orders remain NULL because their historical terms cannot be reconstructed safely.';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE purchase_orders
                DROP COLUMN IF EXISTS plan_snapshot_json;
            """);
    }
}
