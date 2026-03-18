using Abp.Zero.EntityFrameworkCore;
using TOEIC.Authorization.Roles;
using TOEIC.Authorization.Users;
using TOEIC.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace TOEIC.EntityFrameworkCore;

public class TOEICDbContext : AbpZeroDbContext<Tenant, Role, User, TOEICDbContext>
{
    /* Define a DbSet for each entity of the application */
    public virtual DbSet<AppEntities.Exam> AppExams { get; set; }
    public virtual DbSet<AppEntities.Passage> AppPassages { get; set; }
    public virtual DbSet<AppEntities.Question> AppQuestions { get; set; }
    public virtual DbSet<AppEntities.ExamResult> AppExamResults { get; set; }
    public virtual DbSet<AppEntities.StudentAnswer> AppStudentAnswers { get; set; }

    public TOEICDbContext(DbContextOptions<TOEICDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppEntities.StudentAnswer>()
            .HasOne(sa => sa.Question)
            .WithMany()
            .HasForeignKey(sa => sa.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
            
        modelBuilder.Entity<AppEntities.StudentAnswer>()
            .HasOne(sa => sa.ExamResult)
            .WithMany(er => er.StudentAnswers)
            .HasForeignKey(sa => sa.ExamResultId)
            .OnDelete(DeleteBehavior.Cascade);
            
        modelBuilder.Entity<AppEntities.ExamResult>()
            .HasOne(er => er.Exam)
            .WithMany(e => e.ExamResults)
            .HasForeignKey(er => er.ExamId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
