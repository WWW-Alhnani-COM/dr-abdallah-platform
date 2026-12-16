using DrAbdallah.Domain.Academic;
using DrAbdallah.Infrastructure.Identity;
using DrAbdallah.Domain.Students;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DrAbdallah.Infrastructure.Persistence;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CoursePlan> CoursePlans => Set<CoursePlan>();
    public DbSet<CoursePlanCourse> CoursePlanCourses => Set<CoursePlanCourse>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<StudentProfile>(entity =>
        {
            entity.ToTable("student_profiles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.GradeId).HasColumnName("grade_id");
            entity.HasOne<Grade>().WithMany().HasForeignKey(x => x.GradeId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(180).IsRequired();
            entity.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
            entity.Property(x => x.BirthDate).HasColumnName("birth_date");
            entity.Property(x => x.Governorate).HasColumnName("governorate").HasMaxLength(120);
            entity.Property(x => x.AvatarStorageKey).HasColumnName("avatar_storage_key").HasMaxLength(500);
            entity.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<StudentProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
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
            entity.HasOne<Grade>().WithMany().HasForeignKey(x => x.GradeId)
                .OnDelete(DeleteBehavior.Restrict);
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
            entity.ToTable(table => table.HasCheckConstraint(
                "ck_course_plans_duration_months", "duration_months > 0"));
        });

        builder.Entity<CoursePlanCourse>(entity =>
        {
            entity.ToTable("course_plan_courses");
            entity.HasKey(x => new { x.CoursePlanId, x.CourseId });
            entity.Property(x => x.CoursePlanId).HasColumnName("course_plan_id");
            entity.Property(x => x.CourseId).HasColumnName("course_id");
            entity.HasOne<CoursePlan>().WithMany()
                .HasForeignKey(x => x.CoursePlanId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Course>().WithMany()
                .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
