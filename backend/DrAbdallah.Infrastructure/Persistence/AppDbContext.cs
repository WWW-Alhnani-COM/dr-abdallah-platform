using DrAbdallah.Domain.Academic;
using DrAbdallah.Domain.Achievements;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Domain.Students;
using DrAbdallah.Domain.Media;
using DrAbdallah.Domain.Commerce;
using DrAbdallah.Domain.Assessments;
using DrAbdallah.Domain.Notifications;
using DrAbdallah.Domain.Support;
using DrAbdallah.Domain.Identity;
using DrAbdallah.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DrAbdallah.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CoursePlan> CoursePlans => Set<CoursePlan>();
    public DbSet<CoursePlanCourse> CoursePlanCourses => Set<CoursePlanCourse>();
    public DbSet<CourseLesson> CourseLessons => Set<CourseLesson>();
    public DbSet<CourseEntitlement> CourseEntitlements => Set<CourseEntitlement>();
    public DbSet<StudentLessonProgress> StudentLessonProgress => Set<StudentLessonProgress>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<VideoUploadSession> VideoUploadSessions => Set<VideoUploadSession>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    public DbSet<LearningResource> LearningResources => Set<LearningResource>();
    public DbSet<MediaChunk> MediaChunks => Set<MediaChunk>();
    public DbSet<VideoProcessingJob> VideoProcessingJobs => Set<VideoProcessingJob>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PaymentSubmission> PaymentSubmissions => Set<PaymentSubmission>();
    public DbSet<PaymentMethodSetting> PaymentMethodSettings => Set<PaymentMethodSetting>();
    public DbSet<StudentSubscription> StudentSubscriptions => Set<StudentSubscription>();
    public DbSet<PrivateFile> PrivateFiles => Set<PrivateFile>();
    public DbSet<PrivateFileChunk> PrivateFileChunks => Set<PrivateFileChunk>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();
    public DbSet<QuizQuestionOption> QuizQuestionOptions => Set<QuizQuestionOption>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<QuizAttemptQuestion> QuizAttemptQuestions => Set<QuizAttemptQuestion>();
    public DbSet<QuizAnswer> QuizAnswers => Set<QuizAnswer>();
    public DbSet<HomeworkAssignment> HomeworkAssignments => Set<HomeworkAssignment>();
    public DbSet<HomeworkSubmission> HomeworkSubmissions => Set<HomeworkSubmission>();
    public DbSet<HomeworkSubmissionFile> HomeworkSubmissionFiles => Set<HomeworkSubmissionFile>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>();
    public DbSet<SupportAttachment> SupportAttachments => Set<SupportAttachment>();
    public DbSet<BadgeDefinition> BadgeDefinitions => Set<BadgeDefinition>();
    public DbSet<StudentBadgeAward> StudentBadgeAwards => Set<StudentBadgeAward>();
    public DbSet<PublicProfileConsent> PublicProfileConsents => Set<PublicProfileConsent>();
    public DbSet<LeaderboardSnapshot> LeaderboardSnapshots => Set<LeaderboardSnapshot>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<PendingEmailChange> PendingEmailChanges => Set<PendingEmailChange>();
    public DbSet<ProfileAvatar> ProfileAvatars => Set<ProfileAvatar>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>().Property(x => x.LanguageCode).HasColumnName("language_code").HasMaxLength(5).HasDefaultValue("ar").IsRequired();
        builder.Entity<ApplicationUser>().Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(180);
        builder.Entity<ApplicationUser>().Property(x => x.BirthDate).HasColumnName("birth_date");
        builder.Entity<ApplicationUser>().Property(x => x.Governorate).HasColumnName("governorate").HasMaxLength(120);

        builder.Entity<StudentProfile>(entity =>
        {
            entity.ToTable("student_profiles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.GradeId).HasColumnName("grade_id");
            entity.HasOne<Grade>().WithMany().HasForeignKey(x => x.GradeId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(180).IsRequired();
            entity.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
            entity.Property(x => x.BirthDate).HasColumnName("birth_date");
            entity.Property(x => x.Governorate).HasColumnName("governorate").HasMaxLength(120);
            entity.Property(x => x.AvatarStorageKey).HasColumnName("avatar_storage_key").HasMaxLength(500);
            entity.Property(x => x.LanguageCode).HasColumnName("language_code").HasMaxLength(5).HasDefaultValue("ar").IsRequired();
            entity.HasOne<ApplicationUser>().WithOne().HasForeignKey<StudentProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Grade>(entity =>
        {
            entity.ToTable("grades");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.SortOrder).IsUnique();
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
            entity.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(120).IsRequired();
            entity.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(120).IsRequired();
            entity.Property(x => x.SortOrder).HasColumnName("sort_order");
            entity.Property(x => x.IsActive).HasColumnName("is_active");
            entity.HasData(
                new Grade { Id = Guid.Parse("11111111-1111-4111-8111-111111111111"), Code = "grade-1", NameAr = "الصف الأول الثانوي", NameEn = "First Secondary", SortOrder = 1 },
                new Grade { Id = Guid.Parse("22222222-2222-4222-8222-222222222222"), Code = "grade-2", NameAr = "الصف الثاني الثانوي", NameEn = "Second Secondary", SortOrder = 2 },
                new Grade { Id = Guid.Parse("33333333-3333-4333-8333-333333333333"), Code = "grade-3", NameAr = "الصف الثالث الثانوي", NameEn = "Third Secondary", SortOrder = 3 });
        });

        builder.Entity<Course>(entity =>
        {
            entity.ToTable("courses");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.GradeId).HasColumnName("grade_id");
            entity.Property(x => x.OwnerDoctorId).HasColumnName("owner_doctor_id");
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerDoctorId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(x => x.OwnerDoctorId);
            entity.Property(x => x.DescriptionAr).HasColumnName("description_ar");
            entity.Property(x => x.DescriptionEn).HasColumnName("description_en");
            entity.Property(x => x.CoverStorageKey).HasColumnName("cover_storage_key");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => new { x.GradeId, x.Status });
            entity.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(180).IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.IsPurchasable).HasColumnName("is_purchasable");
            entity.Property(x => x.PriceAmount).HasColumnName("price_amount").HasPrecision(12, 2);
            entity.Property(x => x.CurrencyCode).HasColumnName("currency_code").HasMaxLength(3);
            entity.HasOne<Grade>().WithMany().HasForeignKey(x => x.GradeId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CoursePlan>(entity =>
        {
            entity.ToTable("course_plans");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.HasIndex(x => x.PlanCode).IsUnique();
            entity.Property(x => x.PlanCode).HasColumnName("plan_code").HasMaxLength(40).IsRequired();
            entity.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(120).IsRequired();
            entity.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(120).IsRequired();
            entity.Property(x => x.DurationMonths).HasColumnName("duration_months");
            entity.Property(x => x.IsActive).HasColumnName("is_active");
            entity.Property(x => x.PriceAmount).HasColumnName("price_amount").HasPrecision(12, 2);
            entity.Property(x => x.CurrencyCode).HasColumnName("currency_code").HasMaxLength(3);
            entity.ToTable(table => table.HasCheckConstraint("ck_course_plans_duration_months", "duration_months > 0"));
        });

        builder.Entity<CoursePlanCourse>(entity =>
        {
            entity.ToTable("course_plan_courses");
            entity.HasKey(x => new { x.CoursePlanId, x.CourseId });
            entity.Property(x => x.CoursePlanId).HasColumnName("course_plan_id");
            entity.Property(x => x.CourseId).HasColumnName("course_id");
            entity.HasOne<CoursePlan>().WithMany().HasForeignKey(x => x.CoursePlanId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseLesson>(entity =>
        {
            entity.ToTable("course_lessons");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.CourseId).HasColumnName("course_id");
            entity.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(180).IsRequired();
            entity.Property(x => x.DescriptionAr).HasColumnName("description_ar");
            entity.Property(x => x.DescriptionEn).HasColumnName("description_en");
            entity.Property(x => x.SortOrder).HasColumnName("sort_order");
            entity.Property(x => x.IsPublished).HasColumnName("is_published");
            entity.Property(x => x.ActiveVideoAssetId).HasColumnName("active_video_asset_id");
            entity.Property(x => x.ScreenPalVideoId).HasColumnName("screenpal_video_id").HasMaxLength(32);
            entity.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.ActiveVideoAssetId).OnDelete(DeleteBehavior.SetNull);
            entity.Property(x => x.AvailableAt).HasColumnName("available_at");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => new { x.CourseId, x.SortOrder }).IsUnique();
            entity.HasOne(x => x.Course).WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseEntitlement>(entity =>
        {
            entity.ToTable("course_entitlements", table =>
                table.HasCheckConstraint("ck_course_entitlements_source_type", "source_type IN ('course_purchase', 'subscription', 'admin_grant')"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.CourseId).HasColumnName("course_id");
            entity.Property(x => x.SourceType).HasColumnName("source_type").HasMaxLength(32).IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.SourceReferenceId).HasColumnName("source_reference_id");
            entity.Property(x => x.StartsAt).HasColumnName("starts_at");
            entity.Property(x => x.EndsAt).HasColumnName("ends_at");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.StudentId, x.CourseId, x.Status });
            entity.HasIndex(x => new { x.StudentId, x.CourseId, x.SourceType, x.SourceReferenceId }).IsUnique().HasFilter("\"source_reference_id\" IS NOT NULL");
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StudentLessonProgress>(entity =>
        {
            entity.ToTable("student_lesson_progress");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.LessonId).HasColumnName("lesson_id");
            entity.Property(x => x.WatchedSeconds).HasColumnName("watched_seconds");
            entity.Property(x => x.LastPositionSeconds).HasColumnName("last_position_seconds");
            entity.Property(x => x.IsCompleted).HasColumnName("is_completed");
            entity.Property(x => x.LastViewedAt).HasColumnName("last_viewed_at");
            entity.Property(x => x.LastProgressAt).HasColumnName("last_progress_at");
            entity.Property(x => x.CompletedAt).HasColumnName("completed_at");
            entity.HasIndex(x => new { x.StudentId, x.LessonId }).IsUnique();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<CourseLesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
        });


        builder.Entity<VideoUploadSession>(entity =>
        {
            entity.ToTable("video_upload_sessions", table =>
            {
                table.HasCheckConstraint("ck_video_upload_sessions_total_bytes", "total_bytes > 0");
                table.HasCheckConstraint("ck_video_upload_sessions_chunk_size", "chunk_size > 0 AND chunk_size <= 8388608");
                table.HasCheckConstraint("ck_video_upload_sessions_chunk_count", "expected_chunk_count > 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.LessonId).HasColumnName("lesson_id");
            entity.Property(x => x.DoctorId).HasColumnName("doctor_id");
            entity.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(500).IsRequired();
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(160).IsRequired();
            entity.Property(x => x.TotalBytes).HasColumnName("total_bytes");
            entity.Property(x => x.ExpectedSha256).HasColumnName("expected_sha256").HasMaxLength(64);
            entity.Property(x => x.ChunkSize).HasColumnName("chunk_size");
            entity.Property(x => x.ExpectedChunkCount).HasColumnName("expected_chunk_count");
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.SourceAssetId).HasColumnName("source_asset_id");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CompletedAt).HasColumnName("completed_at");
            entity.HasIndex(x => new { x.LessonId, x.Status, x.CreatedAt });
            entity.HasOne<CourseLesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.SourceAssetId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<MediaAsset>(entity =>
        {
            entity.ToTable("media_assets", table =>
            {
                table.HasCheckConstraint("ck_media_assets_kind", "kind IN ('source', 'rendition', 'segment', 'resource')");
                table.HasCheckConstraint("ck_media_assets_byte_length", "byte_length >= 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.LessonId).HasColumnName("lesson_id");
            entity.Property(x => x.ParentAssetId).HasColumnName("parent_asset_id");
            entity.Property(x => x.Version).HasColumnName("version");
            entity.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(20).IsRequired();
            entity.Property(x => x.RenditionHeight).HasColumnName("rendition_height");
            entity.Property(x => x.SegmentIndex).HasColumnName("segment_index");
            entity.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(500).IsRequired();
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(160).IsRequired();
            entity.Property(x => x.ByteLength).HasColumnName("byte_length");
            entity.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.IsPublished).HasColumnName("is_published");
            entity.Property(x => x.ManifestText).HasColumnName("manifest_text").HasColumnType("text");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.LessonId, x.Version, x.Kind });
            entity.HasIndex(x => new { x.ParentAssetId, x.Kind, x.RenditionHeight });
            entity.HasIndex(x => new { x.ParentAssetId, x.SegmentIndex });
            entity.HasOne<CourseLesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.ParentAssetId).OnDelete(DeleteBehavior.Cascade);
        });


        builder.Entity<LearningResource>(entity =>
        {
            entity.ToTable("learning_resources");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.LessonId).HasColumnName("lesson_id");
            entity.Property(x => x.AssetId).HasColumnName("asset_id");
            entity.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(180).IsRequired();
            entity.Property(x => x.DescriptionAr).HasColumnName("description_ar");
            entity.Property(x => x.DescriptionEn).HasColumnName("description_en");
            entity.Property(x => x.SortOrder).HasColumnName("sort_order");
            entity.Property(x => x.IsPublished).HasColumnName("is_published");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => new { x.LessonId, x.SortOrder }).IsUnique();
            entity.HasOne<CourseLesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<MediaChunk>(entity =>
        {
            entity.ToTable("media_chunks", table =>
                table.HasCheckConstraint("ck_media_chunks_single_owner", "(upload_session_id IS NOT NULL AND asset_id IS NULL) OR (upload_session_id IS NULL AND asset_id IS NOT NULL)"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UploadSessionId).HasColumnName("upload_session_id");
            entity.Property(x => x.AssetId).HasColumnName("asset_id");
            entity.Property(x => x.ChunkIndex).HasColumnName("chunk_index");
            entity.Property(x => x.Data).HasColumnName("data").HasColumnType("bytea").IsRequired();
            entity.Property(x => x.ByteLength).HasColumnName("byte_length");
            entity.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.UploadSessionId, x.ChunkIndex }).IsUnique();
            entity.HasIndex(x => new { x.AssetId, x.ChunkIndex }).IsUnique();
            entity.HasOne<VideoUploadSession>().WithMany().HasForeignKey(x => x.UploadSessionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VideoProcessingJob>(entity =>
        {
            entity.ToTable("video_processing_jobs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UploadSessionId).HasColumnName("upload_session_id");
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.Attempts).HasColumnName("attempts");
            entity.Property(x => x.LastError).HasColumnName("last_error");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.StartedAt).HasColumnName("started_at");
            entity.Property(x => x.CompletedAt).HasColumnName("completed_at");
            entity.HasIndex(x => new { x.Status, x.CreatedAt });
            entity.HasIndex(x => x.UploadSessionId).IsUnique();
            entity.HasOne<VideoUploadSession>().WithMany().HasForeignKey(x => x.UploadSessionId).OnDelete(DeleteBehavior.Cascade);
        });


        builder.Entity<PurchaseOrder>(entity =>
        {
            entity.ToTable("purchase_orders", table =>
            {
                table.HasCheckConstraint("ck_purchase_orders_item_type", "item_type IN ('course','plan')");
                table.HasCheckConstraint("ck_purchase_orders_amount", "amount > 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.ItemType).HasColumnName("item_type").HasMaxLength(16).IsRequired();
            entity.Property(x => x.ItemId).HasColumnName("item_id");
            entity.Property(x => x.Amount).HasColumnName("amount").HasPrecision(12, 2);
            entity.Property(x => x.CurrencyCode).HasColumnName("currency_code").HasMaxLength(3).IsRequired();
            entity.Property(x => x.PlanNameArSnapshot).HasColumnName("plan_name_ar_snapshot").HasMaxLength(120);
            entity.Property(x => x.PlanNameEnSnapshot).HasColumnName("plan_name_en_snapshot").HasMaxLength(120);
            entity.Property(x => x.PlanDurationMonthsSnapshot).HasColumnName("plan_duration_months_snapshot");
            entity.Property(x => x.PlanCoursesSnapshot).HasColumnName("plan_courses_snapshot").HasColumnType("jsonb");
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            entity.HasIndex(x => new { x.StudentId, x.CreatedAt });
            entity.HasIndex(x => new { x.Status, x.CreatedAt });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PaymentSubmission>(entity =>
        {
            entity.ToTable("payment_submissions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.OrderId).HasColumnName("order_id");
            entity.Property(x => x.MethodCode).HasColumnName("method_code").HasMaxLength(32).IsRequired();
            entity.Property(x => x.TransferReference).HasColumnName("transfer_reference").HasMaxLength(180).IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.EvidenceFileId).HasColumnName("evidence_file_id");
            entity.Property(x => x.DoctorNote).HasColumnName("doctor_note").HasMaxLength(2000);
            entity.Property(x => x.ReviewedBy).HasColumnName("reviewed_by");
            entity.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.OrderId, x.CreatedAt });
            entity.HasIndex(x => new { x.Status, x.CreatedAt });
            entity.HasIndex(x => x.OrderId).IsUnique()
                .HasFilter("\"status\" IN ('awaiting_evidence', 'pending_review')");
            entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<PrivateFile>().WithMany().HasForeignKey(x => x.EvidenceFileId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedBy).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<PaymentMethodSetting>(entity =>
        {
            entity.ToTable("payment_method_settings", table =>
                table.HasCheckConstraint("ck_payment_method_settings_code", "method_code IN ('instapay','vodafone_cash')"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.MethodCode).HasColumnName("method_code").HasMaxLength(32).IsRequired();
            entity.Property(x => x.DisplayNameAr).HasColumnName("display_name_ar").HasMaxLength(120).IsRequired();
            entity.Property(x => x.DisplayNameEn).HasColumnName("display_name_en").HasMaxLength(120).IsRequired();
            entity.Property(x => x.AccountName).HasColumnName("account_name").HasMaxLength(180);
            entity.Property(x => x.AccountIdentifier).HasColumnName("account_identifier").HasMaxLength(180);
            entity.Property(x => x.InstructionsAr).HasColumnName("instructions_ar");
            entity.Property(x => x.InstructionsEn).HasColumnName("instructions_en");
            entity.Property(x => x.IsEnabled).HasColumnName("is_enabled");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => x.MethodCode).IsUnique();
        });

        builder.Entity<StudentSubscription>(entity =>
        {
            entity.ToTable("student_subscriptions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.CoursePlanId).HasColumnName("course_plan_id");
            entity.Property(x => x.PurchaseOrderId).HasColumnName("purchase_order_id");
            entity.Property(x => x.PlanNameArSnapshot).HasColumnName("plan_name_ar_snapshot").HasMaxLength(120);
            entity.Property(x => x.PlanNameEnSnapshot).HasColumnName("plan_name_en_snapshot").HasMaxLength(120);
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.StartsAt).HasColumnName("starts_at");
            entity.Property(x => x.EndsAt).HasColumnName("ends_at");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.StudentId, x.Status, x.EndsAt });
            entity.HasIndex(x => x.PurchaseOrderId).IsUnique();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<CoursePlan>().WithMany().HasForeignKey(x => x.CoursePlanId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PrivateFile>(entity =>
        {
            entity.ToTable("private_files");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.OwnerUserId).HasColumnName("owner_user_id");
            entity.Property(x => x.Purpose).HasColumnName("purpose").HasMaxLength(40).IsRequired();
            entity.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(120).IsRequired();
            entity.Property(x => x.ByteLength).HasColumnName("byte_length");
            entity.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.OwnerUserId, x.Purpose, x.CreatedAt });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PrivateFileChunk>(entity =>
        {
            entity.ToTable("private_file_chunks");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.FileId).HasColumnName("file_id");
            entity.Property(x => x.ChunkIndex).HasColumnName("chunk_index");
            entity.Property(x => x.Data).HasColumnName("data").HasColumnType("bytea").IsRequired();
            entity.Property(x => x.ByteLength).HasColumnName("byte_length");
            entity.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.FileId, x.ChunkIndex }).IsUnique();
            entity.HasOne<PrivateFile>().WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Cascade);
        });


        builder.Entity<Quiz>(entity =>
        {
            entity.ToTable("quizzes", table =>
            {
                table.HasCheckConstraint("ck_quizzes_time_limit", "time_limit_minutes > 0");
                table.HasCheckConstraint("ck_quizzes_attempt_limit", "attempt_limit > 0");
                table.HasCheckConstraint("ck_quizzes_passing_score", "passing_score_percent >= 0 AND passing_score_percent <= 100");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.CourseId).HasColumnName("course_id");
            entity.Property(x => x.LessonId).HasColumnName("lesson_id");
            entity.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(180).IsRequired();
            entity.Property(x => x.DescriptionAr).HasColumnName("description_ar");
            entity.Property(x => x.DescriptionEn).HasColumnName("description_en");
            entity.Property(x => x.StartsAt).HasColumnName("starts_at");
            entity.Property(x => x.EndsAt).HasColumnName("ends_at");
            entity.Property(x => x.TimeLimitMinutes).HasColumnName("time_limit_minutes");
            entity.Property(x => x.AttemptLimit).HasColumnName("attempt_limit");
            entity.Property(x => x.PassingScorePercent).HasColumnName("passing_score_percent").HasPrecision(5, 2);
            entity.Property(x => x.RandomizeQuestions).HasColumnName("randomize_questions");
            entity.Property(x => x.RevealAnswersAfterSubmission).HasColumnName("reveal_answers_after_submission");
            entity.Property(x => x.ShowResultsImmediately).HasColumnName("show_results_immediately");
            entity.Property(x => x.ResultsReleasedAt).HasColumnName("results_released_at");
            entity.Property(x => x.IsPublished).HasColumnName("is_published");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => new { x.CourseId, x.IsPublished });
            entity.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<CourseLesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<QuizQuestion>(entity =>
        {
            entity.ToTable("quiz_questions", table =>
                table.HasCheckConstraint("ck_quiz_questions_type", "question_type IN ('multiple_choice','true_false','short_answer','manual')"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.QuizId).HasColumnName("quiz_id");
            entity.Property(x => x.QuestionType).HasColumnName("question_type").HasMaxLength(24).IsRequired();
            entity.Property(x => x.TextAr).HasColumnName("text_ar").HasColumnType("text").IsRequired();
            entity.Property(x => x.TextEn).HasColumnName("text_en").HasColumnType("text").IsRequired();
            entity.Property(x => x.CorrectAnswerText).HasColumnName("correct_answer_text");
            entity.Property(x => x.ExplanationAr).HasColumnName("explanation_ar");
            entity.Property(x => x.ExplanationEn).HasColumnName("explanation_en");
            entity.Property(x => x.Score).HasColumnName("score").HasPrecision(8, 2);
            entity.Property(x => x.SortOrder).HasColumnName("sort_order");
            entity.Property(x => x.IsRequired).HasColumnName("is_required");
            entity.HasIndex(x => new { x.QuizId, x.SortOrder }).IsUnique();
            entity.HasOne<Quiz>().WithMany().HasForeignKey(x => x.QuizId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuizQuestionOption>(entity =>
        {
            entity.ToTable("quiz_question_options");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.QuestionId).HasColumnName("question_id");
            entity.Property(x => x.TextAr).HasColumnName("text_ar").HasMaxLength(500).IsRequired();
            entity.Property(x => x.TextEn).HasColumnName("text_en").HasMaxLength(500).IsRequired();
            entity.Property(x => x.IsCorrect).HasColumnName("is_correct");
            entity.Property(x => x.SortOrder).HasColumnName("sort_order");
            entity.HasIndex(x => new { x.QuestionId, x.SortOrder }).IsUnique();
            entity.HasOne<QuizQuestion>().WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuizAttempt>(entity =>
        {
            entity.ToTable("quiz_attempts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.QuizId).HasColumnName("quiz_id");
            entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.AttemptNumber).HasColumnName("attempt_number");
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.StartedAt).HasColumnName("started_at");
            entity.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            entity.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            entity.Property(x => x.GradedAt).HasColumnName("graded_at");
            entity.Property(x => x.Score).HasColumnName("score").HasPrecision(8, 2);
            entity.Property(x => x.MaxScore).HasColumnName("max_score").HasPrecision(8, 2);
            entity.Property(x => x.IsPassed).HasColumnName("is_passed");
            entity.HasIndex(x => new { x.QuizId, x.StudentId, x.AttemptNumber }).IsUnique();
            entity.HasIndex(x => new { x.StudentId, x.Status, x.StartedAt });
            entity.HasOne(x => x.Quiz).WithMany().HasForeignKey(x => x.QuizId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuizAttemptQuestion>(entity =>
        {
            entity.ToTable("quiz_attempt_questions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.AttemptId).HasColumnName("attempt_id");
            entity.Property(x => x.SourceQuestionId).HasColumnName("source_question_id");
            entity.Property(x => x.QuestionType).HasColumnName("question_type").HasMaxLength(24).IsRequired();
            entity.Property(x => x.TextAr).HasColumnName("text_ar").HasColumnType("text").IsRequired();
            entity.Property(x => x.TextEn).HasColumnName("text_en").HasColumnType("text").IsRequired();
            entity.Property(x => x.OptionsSnapshotJson).HasColumnName("options_snapshot_json").HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.CorrectOptionId).HasColumnName("correct_option_id");
            entity.Property(x => x.CorrectAnswerText).HasColumnName("correct_answer_text");
            entity.Property(x => x.ExplanationAr).HasColumnName("explanation_ar");
            entity.Property(x => x.ExplanationEn).HasColumnName("explanation_en");
            entity.Property(x => x.Score).HasColumnName("score").HasPrecision(8, 2);
            entity.Property(x => x.SortOrder).HasColumnName("sort_order");
            entity.Property(x => x.IsRequired).HasColumnName("is_required");
            entity.HasIndex(x => new { x.AttemptId, x.SortOrder }).IsUnique();
            entity.HasOne<QuizAttempt>().WithMany().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuizAnswer>(entity =>
        {
            entity.ToTable("quiz_answers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.AttemptQuestionId).HasColumnName("attempt_question_id");
            entity.Property(x => x.AnswerText).HasColumnName("answer_text");
            entity.Property(x => x.SelectedOptionId).HasColumnName("selected_option_id");
            entity.Property(x => x.AwardedScore).HasColumnName("awarded_score").HasPrecision(8, 2);
            entity.Property(x => x.ManualFeedback).HasColumnName("manual_feedback");
            entity.Property(x => x.IsManuallyGraded).HasColumnName("is_manually_graded");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => x.AttemptQuestionId).IsUnique();
            entity.HasOne<QuizAttemptQuestion>().WithMany().HasForeignKey(x => x.AttemptQuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<HomeworkAssignment>(entity =>
        {
            entity.ToTable("homework_assignments", table =>
            {
                table.HasCheckConstraint("ck_homework_attempt_limit", "attempt_limit > 0");
                table.HasCheckConstraint("ck_homework_max_score", "max_score > 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.CourseId).HasColumnName("course_id");
            entity.Property(x => x.LessonId).HasColumnName("lesson_id");
            entity.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(180).IsRequired();
            entity.Property(x => x.InstructionsAr).HasColumnName("instructions_ar").HasColumnType("text").IsRequired();
            entity.Property(x => x.InstructionsEn).HasColumnName("instructions_en").HasColumnType("text").IsRequired();
            entity.Property(x => x.DueAt).HasColumnName("due_at");
            entity.Property(x => x.AttemptLimit).HasColumnName("attempt_limit");
            entity.Property(x => x.AllowLateSubmission).HasColumnName("allow_late_submission");
            entity.Property(x => x.MaxScore).HasColumnName("max_score").HasPrecision(8, 2);
            entity.Property(x => x.IsPublished).HasColumnName("is_published");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => new { x.CourseId, x.IsPublished });
            entity.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<CourseLesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<HomeworkSubmission>(entity =>
        {
            entity.ToTable("homework_submissions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.AssignmentId).HasColumnName("assignment_id");
            entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.AttemptNumber).HasColumnName("attempt_number");
            entity.Property(x => x.TextContent).HasColumnName("text_content");
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(24).IsRequired();
            entity.Property(x => x.IsLate).HasColumnName("is_late");
            entity.Property(x => x.Score).HasColumnName("score").HasPrecision(8, 2);
            entity.Property(x => x.Feedback).HasColumnName("feedback");
            entity.Property(x => x.ReviewedBy).HasColumnName("reviewed_by");
            entity.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            entity.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            entity.HasIndex(x => new { x.AssignmentId, x.StudentId, x.AttemptNumber }).IsUnique();
            entity.HasIndex(x => new { x.StudentId, x.Status, x.SubmittedAt });
            entity.HasOne(x => x.Assignment).WithMany().HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedBy).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<HomeworkSubmissionFile>(entity =>
        {
            entity.ToTable("homework_submission_files");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.SubmissionId).HasColumnName("submission_id");
            entity.Property(x => x.PrivateFileId).HasColumnName("private_file_id");
            entity.HasIndex(x => new { x.SubmissionId, x.PrivateFileId }).IsUnique();
            entity.HasOne<HomeworkSubmission>().WithMany().HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<PrivateFile>().WithMany().HasForeignKey(x => x.PrivateFileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SupportTicket>(entity =>
        {
            entity.ToTable("support_tickets"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ReferenceNumber).HasColumnName("reference_number").HasMaxLength(24).IsRequired();
            entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(180).IsRequired();
            entity.Property(x => x.Category).HasColumnName("category").HasMaxLength(40).IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(32).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at"); entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.Property(x => x.ClosedAt).HasColumnName("closed_at"); entity.Property(x => x.AssignedDoctorId).HasColumnName("assigned_doctor_id");
            entity.HasIndex(x => x.ReferenceNumber).IsUnique(); entity.HasIndex(x => new { x.StudentId, x.UpdatedAt }); entity.HasIndex(x => new { x.Status, x.UpdatedAt });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AssignedDoctorId).OnDelete(DeleteBehavior.SetNull);
        });
        builder.Entity<SupportMessage>(entity =>
        {
            entity.ToTable("support_messages"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id"); entity.Property(x => x.TicketId).HasColumnName("ticket_id");
            entity.Property(x => x.SenderId).HasColumnName("sender_id"); entity.Property(x => x.SenderRole).HasColumnName("sender_role").HasMaxLength(20).IsRequired();
            entity.Property(x => x.Body).HasColumnName("body").HasColumnType("text").IsRequired(); entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.TicketId, x.CreatedAt });
            entity.HasOne<SupportTicket>().WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<SupportAttachment>(entity =>
        {
            entity.ToTable("support_attachments"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id"); entity.Property(x => x.TicketId).HasColumnName("ticket_id");
            entity.Property(x => x.MessageId).HasColumnName("message_id"); entity.Property(x => x.UploadedBy).HasColumnName("uploaded_by");
            entity.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(180).IsRequired();
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Length).HasColumnName("length"); entity.Property(x => x.Content).HasColumnName("content").IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at"); entity.HasIndex(x => new { x.TicketId, x.MessageId });
            entity.HasOne<SupportTicket>().WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<SupportMessage>().WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UploadedBy).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BadgeDefinition>(entity =>
        {
            entity.ToTable("badge_definitions"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id"); entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(80).IsRequired();
            entity.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(120).IsRequired(); entity.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(120).IsRequired();
            entity.Property(x => x.DescriptionAr).HasColumnName("description_ar").HasMaxLength(500).IsRequired(); entity.Property(x => x.DescriptionEn).HasColumnName("description_en").HasMaxLength(500).IsRequired();
            entity.Property(x => x.Category).HasColumnName("category").HasMaxLength(50).IsRequired(); entity.Property(x => x.RuleType).HasColumnName("rule_type").HasMaxLength(50).IsRequired();
            entity.Property(x => x.Threshold).HasColumnName("threshold"); entity.Property(x => x.IsActive).HasColumnName("is_active");
            entity.HasIndex(x => x.Code).IsUnique();
        });
        builder.Entity<StudentBadgeAward>(entity =>
        {
            entity.ToTable("student_badge_awards"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id"); entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.BadgeCode).HasColumnName("badge_code").HasMaxLength(80).IsRequired();
            entity.Property(x => x.AwardedAt).HasColumnName("awarded_at"); entity.Property(x => x.EvidenceJson).HasColumnName("evidence_json").HasColumnType("jsonb").IsRequired();
            entity.HasIndex(x => new { x.StudentId, x.BadgeCode }).IsUnique();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<BadgeDefinition>().WithMany().HasForeignKey(x => x.BadgeCode).HasPrincipalKey(x => x.Code).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PublicProfileConsent>(entity =>
        {
            entity.ToTable("public_profile_consents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id"); entity.Property(x => x.StudentId).HasColumnName("student_id");
            entity.Property(x => x.PolicyVersion).HasColumnName("policy_version").HasMaxLength(80).IsRequired();
            entity.Property(x => x.DisplayNameAllowed).HasColumnName("display_name_allowed"); entity.Property(x => x.AvatarAllowed).HasColumnName("avatar_allowed");
            entity.Property(x => x.GuardianApprovalVerified).HasColumnName("guardian_approval_verified");
            entity.Property(x => x.GrantedAt).HasColumnName("granted_at"); entity.Property(x => x.WithdrawnAt).HasColumnName("withdrawn_at");
            entity.Property(x => x.WithdrawalReason).HasColumnName("withdrawal_reason").HasMaxLength(120);
            entity.HasIndex(x => new { x.StudentId, x.GrantedAt }); entity.HasIndex(x => new { x.StudentId, x.WithdrawnAt });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<LeaderboardSnapshot>(entity =>
        {
            entity.ToTable("leaderboard_snapshots"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id"); entity.Property(x => x.Category).HasColumnName("category").HasMaxLength(50).IsRequired();
            entity.Property(x => x.PeriodStart).HasColumnName("period_start"); entity.Property(x => x.PeriodEnd).HasColumnName("period_end");
            entity.Property(x => x.StudentId).HasColumnName("student_id"); entity.Property(x => x.MetricValue).HasColumnName("metric_value").HasPrecision(14, 2);
            entity.Property(x => x.Rank).HasColumnName("rank"); entity.Property(x => x.GeneratedAt).HasColumnName("generated_at");
            entity.HasIndex(x => new { x.Category, x.PeriodStart, x.PeriodEnd, x.StudentId }).IsUnique();
            entity.HasIndex(x => new { x.Category, x.PeriodStart, x.PeriodEnd, x.Rank });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("notifications");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.EventKey).HasColumnName("event_key").HasMaxLength(180).IsRequired();
            entity.Property(x => x.Type).HasColumnName("type").HasMaxLength(40).IsRequired();
            entity.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(180).IsRequired();
            entity.Property(x => x.BodyAr).HasColumnName("body_ar").HasMaxLength(2000).IsRequired();
            entity.Property(x => x.BodyEn).HasColumnName("body_en").HasMaxLength(2000).IsRequired();
            entity.Property(x => x.TargetUrl).HasColumnName("target_url").HasMaxLength(500);
            entity.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.ReadAt).HasColumnName("read_at");
            entity.Property(x => x.PushSentAt).HasColumnName("push_sent_at");
            entity.Property(x => x.PushNextAttemptAt).HasColumnName("push_next_attempt_at");
            entity.Property(x => x.PushAttemptCount).HasColumnName("push_attempt_count");
            entity.Property(x => x.PushStatus).HasColumnName("push_status").HasMaxLength(20).IsRequired();
            entity.Property(x => x.PushLastError).HasColumnName("push_last_error").HasMaxLength(500);
            entity.HasIndex(x => new { x.UserId, x.EventKey }).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
            entity.HasIndex(x => new { x.PushStatus, x.PushNextAttemptAt, x.CreatedAt });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<PushSubscription>(entity =>
        {
            entity.ToTable("push_subscriptions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Endpoint).HasColumnName("endpoint").HasMaxLength(2048).IsRequired();
            entity.Property(x => x.P256dh).HasColumnName("p256dh").HasMaxLength(256).IsRequired();
            entity.Property(x => x.Auth).HasColumnName("auth").HasMaxLength(128).IsRequired();
            entity.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(500);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.LastUsedAt).HasColumnName("last_used_at");
            entity.Property(x => x.RevokedAt).HasColumnName("revoked_at");
            entity.HasIndex(x => x.Endpoint).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.RevokedAt });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<UserSession>(entity =>
        {
            entity.ToTable("user_sessions"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.SessionKeyHash).HasColumnName("session_key_hash").HasMaxLength(64).IsRequired();
            entity.Property(x => x.DeviceLabel).HasColumnName("device_label").HasMaxLength(120).IsRequired();
            entity.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(500);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.LastActivityAt).HasColumnName("last_activity_at");
            entity.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            entity.Property(x => x.RevokedAt).HasColumnName("revoked_at");
            entity.HasIndex(x => x.SessionKeyHash).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.RevokedAt, x.ExpiresAt });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<PendingEmailChange>(entity =>
        {
            entity.ToTable("pending_email_changes"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.NewEmail).HasColumnName("new_email").HasMaxLength(256).IsRequired();
            entity.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            entity.Property(x => x.ConsumedAt).HasColumnName("consumed_at");
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => x.UserId).IsUnique().HasFilter("\"consumed_at\" IS NULL");
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<ProfileAvatar>(entity =>
        {
            entity.ToTable("profile_avatars"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Content).HasColumnName("content").IsRequired();
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(50).IsRequired();
            entity.Property(x => x.Width).HasColumnName("width");
            entity.Property(x => x.Height).HasColumnName("height");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AuditEvent>(entity =>
        {
            entity.ToTable("audit_events");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
            entity.Property(x => x.Action).HasColumnName("action").HasMaxLength(120).IsRequired();
            entity.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(80).IsRequired();
            entity.Property(x => x.EntityId).HasColumnName("entity_id");
            entity.Property(x => x.DetailsJson).HasColumnName("details_json").HasColumnType("jsonb");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAt });
        });
    }
}
