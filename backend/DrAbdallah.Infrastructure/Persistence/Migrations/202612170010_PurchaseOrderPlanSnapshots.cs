using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170010_PurchaseOrderPlanSnapshots")]
public sealed class PurchaseOrderPlanSnapshots : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "plan_name_ar_snapshot", table: "purchase_orders",
            type: "character varying(120)", maxLength: 120, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "plan_name_en_snapshot", table: "purchase_orders",
            type: "character varying(120)", maxLength: 120, nullable: true);
        migrationBuilder.AddColumn<int>(
            name: "plan_duration_months_snapshot", table: "purchase_orders",
            type: "integer", nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "plan_courses_snapshot", table: "purchase_orders",
            type: "jsonb", nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "plan_name_ar_snapshot", table: "student_subscriptions",
            type: "character varying(120)", maxLength: 120, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "plan_name_en_snapshot", table: "student_subscriptions",
            type: "character varying(120)", maxLength: 120, nullable: true);

        migrationBuilder.Sql("""
            UPDATE purchase_orders AS purchase_order
            SET plan_name_ar_snapshot = plan.name_ar,
                plan_name_en_snapshot = plan.name_en,
                plan_duration_months_snapshot = plan.duration_months,
                plan_courses_snapshot = COALESCE((
                    SELECT jsonb_agg(
                        jsonb_build_object('id', course.id, 'titleAr', course.title_ar, 'titleEn', course.title_en)
                        ORDER BY course.title_ar, course.id)
                    FROM course_plan_courses AS plan_course
                    INNER JOIN courses AS course ON course.id = plan_course.course_id
                    WHERE plan_course.course_plan_id = plan.id
                ), '[]'::jsonb)
            FROM course_plans AS plan
            WHERE purchase_order.item_type = 'plan'
              AND purchase_order.item_id = plan.id;

            UPDATE student_subscriptions AS subscription
            SET plan_name_ar_snapshot = plan.name_ar,
                plan_name_en_snapshot = plan.name_en
            FROM course_plans AS plan
            WHERE subscription.course_plan_id = plan.id;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "plan_courses_snapshot", table: "purchase_orders");
        migrationBuilder.DropColumn(name: "plan_duration_months_snapshot", table: "purchase_orders");
        migrationBuilder.DropColumn(name: "plan_name_en_snapshot", table: "purchase_orders");
        migrationBuilder.DropColumn(name: "plan_name_ar_snapshot", table: "purchase_orders");
        migrationBuilder.DropColumn(name: "plan_name_en_snapshot", table: "student_subscriptions");
        migrationBuilder.DropColumn(name: "plan_name_ar_snapshot", table: "student_subscriptions");
    }
}
