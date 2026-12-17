using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612160007_AssessmentsAndHomework")]
public sealed class AssessmentsAndHomework : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE quizzes (
                id uuid PRIMARY KEY,
                course_id uuid NOT NULL REFERENCES courses(id) ON DELETE CASCADE,
                lesson_id uuid NULL REFERENCES course_lessons(id) ON DELETE SET NULL,
                title_ar varchar(180) NOT NULL,
                title_en varchar(180) NOT NULL,
                description_ar text,
                description_en text,
                starts_at timestamptz,
                ends_at timestamptz,
                time_limit_minutes integer NOT NULL CHECK (time_limit_minutes > 0),
                attempt_limit integer NOT NULL CHECK (attempt_limit > 0),
                passing_score_percent numeric(5,2) NOT NULL CHECK (passing_score_percent >= 0 AND passing_score_percent <= 100),
                randomize_questions boolean NOT NULL DEFAULT false,
                reveal_answers_after_submission boolean NOT NULL DEFAULT false,
                show_results_immediately boolean NOT NULL DEFAULT true,
                results_released_at timestamptz,
                is_published boolean NOT NULL DEFAULT false,
                created_at timestamptz NOT NULL,
                updated_at timestamptz NOT NULL,
                CONSTRAINT ck_quizzes_availability CHECK (ends_at IS NULL OR starts_at IS NULL OR ends_at > starts_at)
            );
            CREATE INDEX ix_quizzes_course_published ON quizzes(course_id, is_published);

            CREATE TABLE quiz_questions (
                id uuid PRIMARY KEY,
                quiz_id uuid NOT NULL REFERENCES quizzes(id) ON DELETE CASCADE,
                question_type varchar(24) NOT NULL CHECK (question_type IN ('multiple_choice','true_false','short_answer','manual')),
                text_ar text NOT NULL,
                text_en text NOT NULL,
                correct_answer_text text,
                explanation_ar text,
                explanation_en text,
                score numeric(8,2) NOT NULL CHECK (score > 0),
                sort_order integer NOT NULL CHECK (sort_order >= 0),
                is_required boolean NOT NULL DEFAULT true,
                CONSTRAINT uq_quiz_questions_quiz_sort UNIQUE(quiz_id, sort_order)
            );

            CREATE TABLE quiz_question_options (
                id uuid PRIMARY KEY,
                question_id uuid NOT NULL REFERENCES quiz_questions(id) ON DELETE CASCADE,
                text_ar varchar(500) NOT NULL,
                text_en varchar(500) NOT NULL,
                is_correct boolean NOT NULL DEFAULT false,
                sort_order integer NOT NULL CHECK (sort_order >= 0),
                CONSTRAINT uq_quiz_question_options_sort UNIQUE(question_id, sort_order)
            );

            CREATE TABLE quiz_attempts (
                id uuid PRIMARY KEY,
                quiz_id uuid NOT NULL REFERENCES quizzes(id) ON DELETE CASCADE,
                student_id uuid NOT NULL REFERENCES "AspNetUsers"("Id") ON DELETE CASCADE,
                attempt_number integer NOT NULL CHECK (attempt_number > 0),
                status varchar(24) NOT NULL,
                started_at timestamptz NOT NULL,
                expires_at timestamptz NOT NULL,
                submitted_at timestamptz,
                graded_at timestamptz,
                score numeric(8,2),
                max_score numeric(8,2) NOT NULL CHECK (max_score > 0),
                is_passed boolean,
                CONSTRAINT uq_quiz_attempts_number UNIQUE(quiz_id, student_id, attempt_number)
            );
            CREATE INDEX ix_quiz_attempts_student_status_started ON quiz_attempts(student_id, status, started_at);

            CREATE TABLE quiz_attempt_questions (
                id uuid PRIMARY KEY,
                attempt_id uuid NOT NULL REFERENCES quiz_attempts(id) ON DELETE CASCADE,
                source_question_id uuid NOT NULL,
                question_type varchar(24) NOT NULL,
                text_ar text NOT NULL,
                text_en text NOT NULL,
                options_snapshot_json jsonb NOT NULL DEFAULT '[]'::jsonb,
                correct_option_id uuid,
                correct_answer_text text,
                explanation_ar text,
                explanation_en text,
                score numeric(8,2) NOT NULL,
                sort_order integer NOT NULL,
                is_required boolean NOT NULL DEFAULT true,
                CONSTRAINT uq_quiz_attempt_questions_sort UNIQUE(attempt_id, sort_order)
            );

            CREATE TABLE quiz_answers (
                id uuid PRIMARY KEY,
                attempt_question_id uuid NOT NULL UNIQUE REFERENCES quiz_attempt_questions(id) ON DELETE CASCADE,
                answer_text text,
                selected_option_id uuid,
                awarded_score numeric(8,2),
                manual_feedback text,
                is_manually_graded boolean NOT NULL DEFAULT false,
                updated_at timestamptz NOT NULL
            );

            CREATE TABLE homework_assignments (
                id uuid PRIMARY KEY,
                course_id uuid NOT NULL REFERENCES courses(id) ON DELETE CASCADE,
                lesson_id uuid NULL REFERENCES course_lessons(id) ON DELETE SET NULL,
                title_ar varchar(180) NOT NULL,
                title_en varchar(180) NOT NULL,
                instructions_ar text NOT NULL,
                instructions_en text NOT NULL,
                due_at timestamptz,
                attempt_limit integer NOT NULL CHECK (attempt_limit > 0),
                allow_late_submission boolean NOT NULL DEFAULT false,
                max_score numeric(8,2) NOT NULL CHECK (max_score > 0),
                is_published boolean NOT NULL DEFAULT false,
                created_at timestamptz NOT NULL,
                updated_at timestamptz NOT NULL
            );
            CREATE INDEX ix_homework_assignments_course_published ON homework_assignments(course_id, is_published);

            CREATE TABLE homework_submissions (
                id uuid PRIMARY KEY,
                assignment_id uuid NOT NULL REFERENCES homework_assignments(id) ON DELETE CASCADE,
                student_id uuid NOT NULL REFERENCES "AspNetUsers"("Id") ON DELETE CASCADE,
                attempt_number integer NOT NULL CHECK (attempt_number > 0),
                text_content text,
                status varchar(24) NOT NULL,
                is_late boolean NOT NULL DEFAULT false,
                score numeric(8,2),
                feedback text,
                reviewed_by uuid NULL REFERENCES "AspNetUsers"("Id") ON DELETE SET NULL,
                submitted_at timestamptz NOT NULL,
                reviewed_at timestamptz,
                CONSTRAINT uq_homework_submissions_attempt UNIQUE(assignment_id, student_id, attempt_number)
            );
            CREATE INDEX ix_homework_submissions_student_status_submitted ON homework_submissions(student_id, status, submitted_at);

            CREATE TABLE homework_submission_files (
                id uuid PRIMARY KEY,
                submission_id uuid NOT NULL REFERENCES homework_submissions(id) ON DELETE CASCADE,
                private_file_id uuid NOT NULL REFERENCES private_files(id) ON DELETE CASCADE,
                CONSTRAINT uq_homework_submission_files_file UNIQUE(submission_id, private_file_id)
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TABLE IF EXISTS homework_submission_files;
            DROP TABLE IF EXISTS homework_submissions;
            DROP TABLE IF EXISTS homework_assignments;
            DROP TABLE IF EXISTS quiz_answers;
            DROP TABLE IF EXISTS quiz_attempt_questions;
            DROP TABLE IF EXISTS quiz_attempts;
            DROP TABLE IF EXISTS quiz_question_options;
            DROP TABLE IF EXISTS quiz_questions;
            DROP TABLE IF EXISTS quizzes;
            """);
    }
}
