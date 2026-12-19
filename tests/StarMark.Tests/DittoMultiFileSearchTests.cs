#nullable enable
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;
using StarMark.Integrations.Ditto;

namespace StarMark.Tests;

/// <summary>
/// Ditto 文件剪贴板（CF_HDROP）多文件落库回归：文件条目的可检索正文必须覆盖全部文件路径，
/// 而不是只把首个路径塞进 Title、其余路径留在被 ItemRepository 忽略的 SearchText 里。
/// 与内置剪贴板的文件条目（Description＝全部路径逐行）同一口径。
/// </summary>
public sealed class DittoMultiFileSearchTests : IDisposable
{
    private readonly string _dittoDb = Path.Combine(Path.GetTempPath(), $"starmark-ditto-multi-{Guid.NewGuid():N}.db");
    private readonly string _appDb = Path.Combine(Path.GetTempPath(), $"starmark-ditto-multi-app-{Guid.NewGuid():N}.db");

    public DittoMultiFileSearchTests() => CreateDittoDb();

    public void Dispose()
    {
        try { SqliteConnection.ClearAllPools(); } catch { }
        foreach (var p in new[] { _dittoDb, _appDb, _appDb + "-wal", _appDb + "-shm" })
            try { if (File.Exists(p)) File.Delete(p); } catch { }
    }

    [Fact]
    public async Task SecondFileOfMultiFileClip_IsSearchableAfterPersist()
    {
        var factory = new DbConnectionFactory(_appDb);
        new MigrationRunner(factory).EnsureSchema();
        var repo = new ItemRepository(factory);
        var source = new DittoSource(_dittoDb);

        var fetched = await source.FetchAsync(new SyncContext(), CancellationToken.None);
        var clip = Assert.Single(fetched.Items);
        Assert.Contains("SECONDKEYWORD", clip.Description ?? string.Empty);

        await repo.UpsertAsync(fetched.Items, CancellationToken.None);
        var hits = await repo.SearchAsync("SECONDKEYWORD", new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Contains(hits.Items, i => i.SourceId == "ditto:31");
    }

    private void CreateDittoDb()
    {
        using var conn = new SqliteConnection($"Data Source={_dittoDb}");
        conn.Open();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE Main(
                  lID INTEGER PRIMARY KEY AUTOINCREMENT,
                  lDate INTEGER, mText TEXT, lShortCut INTEGER, lDontAutoDelete INTEGER,
                  CRC INTEGER, bIsGroup INTEGER, lParentID INTEGER, QuickPasteText TEXT,
                  clipOrder REAL, clipGroupOrder REAL, globalShortCut INTEGER,
                  lastPasteDate INTEGER, stickyClipOrder REAL, stickyClipGroupOrder REAL,
                  MoveToGroupShortCut INTEGER, GlobalMoveToGroupShortCut INTEGER);
                CREATE TABLE Data(
                  lID INTEGER PRIMARY KEY AUTOINCREMENT,
                  lParentID INTEGER, strClipBoardFormat TEXT, ooData BLOB);
                """;
            cmd.ExecuteNonQuery();

            cmd.CommandText = "INSERT INTO Main (lID, lDate, mText, bIsGroup) VALUES (31, $date, '', 0);";
            cmd.Parameters.AddWithValue("$date", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            cmd.ExecuteNonQuery();

            cmd.CommandText = "INSERT INTO Data (lParentID, strClipBoardFormat, ooData) VALUES (31, 'CF_HDROP', $blob);";
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("$blob", BuildDropFiles(@"C:\Data\FIRSTFILE.txt", @"D:\Other\SECONDKEYWORD.txt"));
            cmd.ExecuteNonQuery();
        }
    }

    private static byte[] BuildDropFiles(params string[] paths)
    {
        var body = Encoding.Unicode.GetBytes(string.Join("\0", paths) + "\0");
        var buffer = new byte[20 + body.Length + 2];
        Array.Copy(body, 0, buffer, 20, body.Length);
        BitConverter.GetBytes(20u).CopyTo(buffer, 0);
        BitConverter.GetBytes(1u).CopyTo(buffer, 16);
        return buffer;
    }
}