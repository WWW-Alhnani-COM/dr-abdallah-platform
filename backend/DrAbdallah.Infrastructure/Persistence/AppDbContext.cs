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
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.Property(x => x.FullName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(32);
            entity.Property(x => x.Governorate).HasMaxLength(120);
            entity.Property(x => x.AvatarStorageKey).HasMaxLength(500);
            entity.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<StudentProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Grade>(entity =>
        {
            entity.ToTable("grades");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.SortOrder).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.NameAr).HasMaxLength(120).IsRequired();
            entity.Property(x => x.NameEn).HasMaxLength(120).IsRequired();
        });

        builder.Entity<Course>(entity =>
        {
            entity.ToTable("courses");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => new { x.GradeId, x.Status });
            entity.Property(x => x.Slug).HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleAr).HasMaxLength(180).IsRequired();
            entity.Property(x => x.TitleEn).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(24).IsRequired();
            entity.HasOne<Grade>().WithMany().HasForeignKey(x => x.GradeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CoursePlan>(entity =>
        {
            entity.ToTable("course_plans");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.PlanCode).IsUnique();
            entity.Property(x => x.PlanCode).HasMaxLength(40).IsRequired();
            entity.Property(x => x.NameAr).HasMaxLength(120).IsRequired();
            entity.Property(x => x.NameEn).HasMaxLength(120).IsRequired();
            entity.ToTable(table => table.HasCheckConstraint(
                "ck_course_plans_duration_months", "duration_months > 0"));
        });

        builder.Entity<CoursePlanCourse>(entity =>
        {
            entity.ToTable("course_plan_courses");
            entity.HasKey(x => new { x.CoursePlanId, x.CourseId });
            entity.HasOne<CoursePlan>().WithMany()
                .HasForeignKey(x => x.CoursePlanId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Course>().WithMany()
                .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
