using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Xunit;

public sealed class PortalSnapshotStoreTests
{
    [Fact]
    public async Task StoreAsync_PersistsEachPortalPageIndependently_AndDeduplicatesOnlySamePage()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UmiMomDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new UmiMomDbContext(options);
        await db.Database.EnsureCreatedAsync();

        using var pageOne = JsonDocument.Parse("""
        {
          "source":"SabaWorkPortal",
          "tables":{
            "مالی.اقلام_اسناد_حسابداری":{
              "page":1,"pageSize":2,"totalRows":3,"totalPages":2,
              "rows":[{"Id":1},{"Id":2}]
            }
          }
        }
        """);
        using var pageTwo = JsonDocument.Parse("""
        {
          "source":"SabaWorkPortal",
          "tables":{
            "مالی.اقلام_اسناد_حسابداری":{
              "page":2,"pageSize":2,"totalRows":3,"totalPages":2,
              "rows":[{"Id":3}]
            }
          }
        }
        """);

        var first = await UmiMomPortalSnapshotStore.StoreAsync(db, pageOne.RootElement, CancellationToken.None);
        var second = await UmiMomPortalSnapshotStore.StoreAsync(db, pageTwo.RootElement, CancellationToken.None);
        var repeatedFirst = await UmiMomPortalSnapshotStore.StoreAsync(db, pageOne.RootElement, CancellationToken.None);

        Assert.Equal(1, first.SavedTables);
        Assert.Equal(1, second.SavedTables);
        Assert.Equal(1, repeatedFirst.UnchangedTables);
        Assert.Equal(0, repeatedFirst.SavedTables);

        var stored = await db.ExternalDataSnapshots.AsNoTracking()
            .OrderBy(x => x.TargetKey)
            .ToListAsync();
        Assert.Equal(2, stored.Count);
        Assert.Equal("مالی.اقلام_اسناد_حسابداری#page:1", stored[0].TargetKey);
        Assert.Equal("مالی.اقلام_اسناد_حسابداری#page:2", stored[1].TargetKey);
        Assert.All(stored, item => Assert.Equal("مالی.اقلام_اسناد_حسابداری", item.SourceTable));
        Assert.Equal(new[] { 2, 1 }, stored.Select(x => x.RowCount).ToArray());
    }
}
