using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence;

public sealed class TaskManagerDbContext(DbContextOptions<TaskManagerDbContext> options) : DbContext(options)
{
    private const int StatusColumnMaxLength = 20;

    public DbSet<User> Users                         => Set<User>();
    public DbSet<TaskItem> Tasks                     => Set<TaskItem>();
    public DbSet<TaskStatusChange> TaskStatusChanges => Set<TaskStatusChange>();

    protected override void ConfigureConventions(ModelConfigurationBuilder conventions)
        => conventions.Properties<TaskItemStatus>().HaveConversion<string>().HaveMaxLength(StatusColumnMaxLength);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(userEntity =>
        {
            userEntity.ToTable("Users");
            userEntity.Property(user => user.Email).HasMaxLength(User.MaxEmailLength).IsRequired();
            userEntity.HasIndex(user => user.Email).IsUnique();
            userEntity.Property(user => user.FullName).HasMaxLength(User.MaxFullNameLength).IsRequired();
            userEntity.Property(user => user.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<TaskItem>(taskEntity =>
        {
            taskEntity.ToTable("Tasks");
            taskEntity.Property(task => task.Title).HasMaxLength(TaskItem.MaxTitleLength).IsRequired();
            taskEntity.Property(task => task.Description).HasMaxLength(TaskItem.MaxDescriptionLength);
            taskEntity.HasIndex(task => new { task.UserId, task.Status });
            taskEntity.HasIndex(task => new { task.UserId, task.DueDate });

            taskEntity.HasOne<User>()
                .WithMany()
                .HasForeignKey(task => task.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            taskEntity.HasMany(task => task.StatusChanges)
                .WithOne()
                .HasForeignKey(statusChange => statusChange.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TaskStatusChange>(statusChangeEntity =>
        {
            statusChangeEntity.ToTable("TaskStatusChanges");
            statusChangeEntity.Property(statusChange => statusChange.Id).ValueGeneratedNever();
            statusChangeEntity.HasIndex(statusChange => new { statusChange.TaskId, statusChange.ChangedAtUtc });
            statusChangeEntity.HasIndex(statusChange => statusChange.TaskId)
                .IsUnique()
                .HasFilter("[IsCurrent] = 1")
                .HasDatabaseName("IX_TaskStatusChanges_OneCurrentPerTask");
        });

        HideDeletedRowsOfEveryAuditableEntity(modelBuilder);
    }

    private static void HideDeletedRowsOfEveryAuditableEntity(ModelBuilder modelBuilder)
    {
        var auditableEntityTypes = modelBuilder.Model.GetEntityTypes()
            .Select(entityType => entityType.ClrType)
            .Where(entityClass => typeof(AuditableEntity).IsAssignableFrom(entityClass));

        foreach (var entityClass in auditableEntityTypes)
            modelBuilder.Entity(entityClass).HasQueryFilter(IsActiveFilterFor(entityClass));
    }

    private static LambdaExpression IsActiveFilterFor(Type entityClass)
    {
        var entity = Expression.Parameter(entityClass, "entity");
        return Expression.Lambda(Expression.Property(entity, nameof(AuditableEntity.IsActive)), entity);
    }
}
