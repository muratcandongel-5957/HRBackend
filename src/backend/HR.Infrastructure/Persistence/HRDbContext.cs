using Microsoft.EntityFrameworkCore;

namespace HR.Infrastructure.Persistence;

public sealed class HRDbContext(DbContextOptions<HRDbContext> options) : DbContext(options)
{
    public DbSet<ReceivedMessage> ReceivedMessages => Set<ReceivedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var message = modelBuilder.Entity<ReceivedMessage>();
        message.ToTable("ReceivedMessages", "infra");
        message.HasKey(x => x.Id);
        message.Property(x => x.Content).HasMaxLength(500).IsRequired();
        message.HasIndex(x => x.ReceivedAt);
    }
}
