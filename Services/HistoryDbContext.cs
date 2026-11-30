using Microsoft.EntityFrameworkCore;
using Understander.Models;

namespace Understander.Services;

public sealed class HistoryDbContext : DbContext
{
    private readonly string _dbPath;

    public HistoryDbContext(string dbPath)
    {
        _dbPath = dbPath;
    }

    public DbSet<HistoryRecord> HistoryRecords => Set<HistoryRecord>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlite($"Data Source={_dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HistoryRecord>(entity =>
        {
            // Keep the existing sqlite-net-pcl schema compatible with EF Core.
            entity.ToTable("HistoryRecord");
            entity.HasKey(record => record.Id);
            entity.Property(record => record.Id).ValueGeneratedOnAdd();
            entity.Property(record => record.Source).IsRequired();
            entity.Property(record => record.Result).IsRequired();
            entity.Property(record => record.Pair).IsRequired();
            entity.Property(record => record.Date).IsRequired();
            entity.Ignore(record => record.DateParsed);
        });
    }
}