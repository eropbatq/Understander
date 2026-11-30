using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Understander.Models;

namespace Understander.Services;

public class HistoryDatabase
{
    readonly string _dbPath;
    readonly SemaphoreSlim _initializationLock = new(1, 1);
    Task? _initializationTask;

    public HistoryDatabase(string dbPath)
    {
        _dbPath = dbPath;
        Debug.WriteLine($"[HistoryDB] Path: {_dbPath}");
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
        Debug.WriteLine("[HistoryDB] EF Core database initialized");
    }

    async Task EnsureInitializedAsync()
    {
        try
        {
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[HistoryDB] Initialization error: {ex}");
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
            Debug.WriteLine($"[HistoryDB] Loaded {records.Count} records");
            return records;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[HistoryDB] GetRecords error: {ex.Message}");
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
            Debug.WriteLine($"[HistoryDB] Inserted record: {record.Source[..Math.Min(30, record.Source.Length)]}... -> {record.Result[..Math.Min(30, record.Result.Length)]}");
            return result;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[HistoryDB] Insert error: {ex.Message}");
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
