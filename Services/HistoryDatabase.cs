using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Understander.Models;

namespace Understander.Services;

public class HistoryDatabase
{
    readonly string _dbPath;
    readonly SemaphoreSlim _initializationLock = new(1, 1);
    readonly ILogger<HistoryDatabase> _logger;
    Task? _initializationTask;

    public HistoryDatabase(string dbPath, ILogger<HistoryDatabase> logger)
    {
        _dbPath = dbPath;
        _logger = logger;
        _logger.LogInformation("History database path: {Path}", _dbPath);
    }

    private HistoryDbContext CreateContext()
    {
        return new HistoryDbContext(_dbPath);
    }

    public async Task InitializeAsync()
    {
        Task initialization;
        await _initializationLock.WaitAsync();
        try
        {
            _initializationTask ??= InitializeCoreAsync();
        }
        finally
        {
            _initializationLock.Release();
        }

        initialization = _initializationTask;
        await initialization;
    }

    async Task InitializeCoreAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureCreatedAsync();
        _logger.LogInformation("History database initialized");
    }

    async Task EnsureInitializedAsync()
    {
        try
        {
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "History database initialization failed");
            throw;
        }
    }

    public async Task<List<HistoryRecord>> GetRecordsAsync()
    {
        try
        {
            await EnsureInitializedAsync();
            await using var db = CreateContext();
            var records = await db.HistoryRecords
                .AsNoTracking()
                .OrderByDescending(record => record.Date)
                .ToListAsync();
            _logger.LogInformation("Loaded {Count} history records", records.Count);
            return records;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load history records");
            return new List<HistoryRecord>();
        }
    }

    public async Task<int> InsertRecordAsync(HistoryRecord record)
    {
        try
        {
            await EnsureInitializedAsync();
            await using var db = CreateContext();
            record.Date = DateTime.UtcNow.ToString("o");
            db.HistoryRecords.Add(record);
            var result = await db.SaveChangesAsync();
            _logger.LogInformation("Inserted history record");
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to insert history record");
            return 0;
        }
    }

    public async Task<int> DeleteRecordAsync(HistoryRecord record)
    {
        await EnsureInitializedAsync();
        await using var db = CreateContext();
        db.HistoryRecords.Remove(record);
        return await db.SaveChangesAsync();
    }

    public async Task<int> ClearAllAsync()
    {
        await EnsureInitializedAsync();
        await using var db = CreateContext();
        var records = await db.HistoryRecords.ToListAsync();
        db.HistoryRecords.RemoveRange(records);
        return await db.SaveChangesAsync();
    }
}
