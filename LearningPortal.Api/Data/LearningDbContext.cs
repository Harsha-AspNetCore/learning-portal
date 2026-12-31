using Microsoft.EntityFrameworkCore;

// The Learning Portal's database. The Functions project compiles this same file, so both apps share one model.
public class LearningDbContext(DbContextOptions<LearningDbContext> options) : DbContext(options)
{
    public DbSet<Instructor> Instructors => Set<Instructor>();

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<Lesson> Lessons => Set<Lesson>();

    public DbSet<Student> Students => Set<Student>();

    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    public DbSet<CourseFile> CourseFiles => Set<CourseFile>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Instructor>(instructor =>
        {
            instructor.Property(i => i.Name).HasMaxLength(100);
            instructor.HasData(SampleData.Instructors());
        });

        modelBuilder.Entity<Course>(course =>
        {
            course.Property(c => c.Title).HasMaxLength(100);
            course.Property(c => c.Summary).HasMaxLength(400);
            course.Property(c => c.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
            course.HasOne(c => c.Instructor)
                .WithMany()
                .HasForeignKey(c => c.InstructorId)
                .IsRequired(false);
            course.HasMany(c => c.Lessons)
                .WithOne()
                .HasForeignKey(l => l.CourseId);
            course.HasData(SampleData.Courses());
        });

        modelBuilder.Entity<Lesson>(lesson =>
        {
            lesson.Property(l => l.Title).HasMaxLength(150);
            lesson.HasData(SampleData.Lessons());
        });

        modelBuilder.Entity<Student>(student =>
        {
            student.Property(s => s.Name).HasMaxLength(100);
            student.Property(s => s.Email).HasMaxLength(200);
            student.Property(s => s.ObjectId).HasMaxLength(64);
            student.HasIndex(s => s.ObjectId)
                .IsUnique()
                .HasFilter("[ObjectId] IS NOT NULL");
        });

        modelBuilder.Entity<Enrollment>(enrollment =>
        {
            // Hi-lo: EF Core reserves blocks of ids from the EnrollmentIds sequence,
            // so an enrollment gets its id as soon as it's added, ahead of the save.
            enrollment.Property(e => e.Id).UseHiLo("EnrollmentIds");
            enrollment.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
        });

        modelBuilder.Entity<IdempotencyRecord>(record =>
        {
            record.HasKey(r => new { r.StudentId, r.Key });
            record.Property(r => r.Key).HasMaxLength(64);
            record.Property(r => r.RequestHash).HasMaxLength(64);
        });

        modelBuilder.Entity<CourseFile>(file =>
        {
            file.Property(f => f.BlobName).HasMaxLength(400);
            file.Property(f => f.FileName).HasMaxLength(200);
            file.Property(f => f.ContentType).HasMaxLength(100);
            file.HasIndex(f => f.BlobName).IsUnique();
            file.HasIndex(f => f.CourseId);
        });

        modelBuilder.Entity<LessonProgress>(progress =>
        {
            progress.HasIndex(p => new { p.EnrollmentId, p.LessonId }).IsUnique();
        });

        modelBuilder.Entity<OutboxMessage>(message =>
        {
            message.Property(m => m.Type).HasMaxLength(100);
            message.Property(m => m.TraceParent).HasMaxLength(100);
            message.HasIndex(m => new { m.SentAt, m.CreatedAt });
        });
    }
}
