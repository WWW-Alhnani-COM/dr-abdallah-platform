using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612160006_CommerceAndManualPayments")]
public sealed class CommerceAndManualPayments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE courses
                ADD COLUMN is_purchasable boolean NOT NULL DEFAULT false,
                ADD COLUMN price_amount numeric(12,2) NULL,
                ADD COLUMN currency_code varchar(3) NULL;
            ALTER TABLE courses ADD CONSTRAINT ck_courses_price_configuration
                CHECK ((price_amount IS NULL AND currency_code IS NULL) OR
                       (price_amount > 0 AND currency_code ~ '^[A-Z]{3}$'));

            ALTER TABLE course_plans
                ADD COLUMN price_amount numeric(12,2) NULL,
                ADD COLUMN currency_code varchar(3) NULL;
            ALTER TABLE course_plans ADD CONSTRAINT ck_course_plans_price_configuration
                CHECK ((price_amount IS NULL AND currency_code IS NULL) OR
                       (price_amount > 0 AND currency_code ~ '^[A-Z]{3}$'));

            ALTER TABLE course_entitlements ADD COLUMN source_reference_id uuid NULL;
            CREATE UNIQUE INDEX ux_course_entitlements_source_reference ON course_entitlements(student_id, course_id, source_type, source_reference_id) WHERE source_reference_id IS NOT NULL;

            CREATE TABLE private_files (
                id uuid PRIMARY KEY,
                owner_user_id uuid NOT NULL REFERENCES "AspNetUsers"("Id") ON DELETE CASCADE,
                purpose varchar(40) NOT NULL CHECK (purpose IN ('payment_evidence','homework_submission','support_attachment','student_avatar')),
                file_name varchar(255) NOT NULL,
                content_type varchar(120) NOT NULL,
                byte_length bigint NOT NULL CHECK (byte_length > 0),
                sha256 varchar(64) NOT NULL,
                status varchar(24) NOT NULL,
                created_at timestamptz NOT NULL
            );
            CREATE INDEX ix_private_files_owner_purpose_created ON private_files(owner_user_id, purpose, created_at);

            CREATE TABLE private_file_chunks (
                id uuid PRIMARY KEY,
                file_id uuid NOT NULL REFERENCES private_files(id) ON DELETE CASCADE,
                chunk_index integer NOT NULL CHECK (chunk_index >= 0),
                data bytea NOT NULL,
                byte_length integer NOT NULL CHECK (byte_length > 0),
                sha256 varchar(64) NOT NULL,
                created_at timestamptz NOT NULL,
                CONSTRAINT uq_private_file_chunks_file_index UNIQUE(file_id, chunk_index)
            );

            CREATE TABLE purchase_orders (
                id uuid PRIMARY KEY,
                student_id uuid NOT NULL REFERENCES "AspNetUsers"("Id") ON DELETE CASCADE,
                item_type varchar(16) NOT NULL CHECK (item_type IN ('course','plan')),
                item_id uuid NOT NULL,
                amount numeric(12,2) NOT NULL CHECK (amount > 0),
                currency_code varchar(3) NOT NULL CHECK (currency_code ~ '^[A-Z]{3}$'),
                status varchar(24) NOT NULL,
                created_at timestamptz NOT NULL,
                updated_at timestamptz NOT NULL,
                approved_at timestamptz
            );
            CREATE INDEX ix_purchase_orders_student_created ON purchase_orders(student_id, created_at);
            CREATE INDEX ix_purchase_orders_status_created ON purchase_orders(status, created_at);

            CREATE TABLE payment_method_settings (
                id uuid PRIMARY KEY,
                method_code varchar(32) NOT NULL UNIQUE CHECK (method_code IN ('instapay','vodafone_cash')),
                display_name_ar varchar(120) NOT NULL,
                display_name_en varchar(120) NOT NULL,
                account_name varchar(180),
                account_identifier varchar(180),
                instructions_ar text,
                instructions_en text,
                is_enabled boolean NOT NULL DEFAULT false,
                updated_at timestamptz NOT NULL
            );

            CREATE TABLE payment_submissions (
                id uuid PRIMARY KEY,
                order_id uuid NOT NULL REFERENCES purchase_orders(id) ON DELETE CASCADE,
                method_code varchar(32) NOT NULL CHECK (method_code IN ('instapay','vodafone_cash')),
                transfer_reference varchar(180) NOT NULL,
                status varchar(24) NOT NULL,
                evidence_file_id uuid NULL REFERENCES private_files(id) ON DELETE SET NULL,
                doctor_note varchar(2000),
                reviewed_by uuid NULL REFERENCES "AspNetUsers"("Id") ON DELETE SET NULL,
                reviewed_at timestamptz,
                created_at timestamptz NOT NULL
            );
            CREATE INDEX ix_payment_submissions_order_created ON payment_submissions(order_id, created_at);
            CREATE INDEX ix_payment_submissions_status_created ON payment_submissions(status, created_at);

            CREATE TABLE student_subscriptions (
                id uuid PRIMARY KEY,
                student_id uuid NOT NULL REFERENCES "AspNetUsers"("Id") ON DELETE CASCADE,
                course_plan_id uuid NOT NULL REFERENCES course_plans(id) ON DELETE RESTRICT,
                purchase_order_id uuid NOT NULL UNIQUE REFERENCES purchase_orders(id) ON DELETE RESTRICT,
                status varchar(24) NOT NULL,
                starts_at timestamptz NOT NULL,
                ends_at timestamptz NOT NULL,
                created_at timestamptz NOT NULL,
                CONSTRAINT ck_student_subscriptions_period CHECK (ends_at > starts_at)
            );
            CREATE INDEX ix_student_subscriptions_student_status_ends ON student_subscriptions(student_id, status, ends_at);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TABLE IF EXISTS student_subscriptions;
            DROP TABLE IF EXISTS payment_submissions;
            DROP TABLE IF EXISTS payment_method_settings;
            DROP TABLE IF EXISTS purchase_orders;
            DROP TABLE IF EXISTS private_file_chunks;
            DROP TABLE IF EXISTS private_files;
            ALTER TABLE course_entitlements DROP COLUMN IF EXISTS source_reference_id;
            ALTER TABLE course_plans DROP CONSTRAINT IF EXISTS ck_course_plans_price_configuration;
            ALTER TABLE course_plans DROP COLUMN IF EXISTS price_amount, DROP COLUMN IF EXISTS currency_code;
            ALTER TABLE courses DROP CONSTRAINT IF EXISTS ck_courses_price_configuration;
            ALTER TABLE courses DROP COLUMN IF EXISTS is_purchasable, DROP COLUMN IF EXISTS price_amount, DROP COLUMN IF EXISTS currency_code;
            """);
    }
}
