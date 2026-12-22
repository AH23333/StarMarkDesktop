#nullable enable
using System;
using System.IO;
using Microsoft.Data.Sqlite;
using StarMark.Integrations.Ditto;
using Xunit;

namespace StarMark.Tests;

public sealed class DittoDatabaseReaderPathTests
{
    [Fact]
    public void SemicolonInPath_DoesNotBreakReadOnlyConnection()
    {
        var path = Path.Combine(Path.GetTempPath(), $"starmark_ditto_semi_{Guid.NewGuid():N};name.db");
        try
        {
            using (var raw = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                raw.Open();
                using var cmd = raw.CreateCommand();
                cmd.CommandText = @"
                    CREATE TABLE Main(lID INTEGER PRIMARY KEY, lDate INTEGER, mText TEXT, bIsGroup INTEGER);
                    CREATE TABLE Data(lID INTEGER PRIMARY KEY, lParentID INTEGER, strClipBoardFormat TEXT, ooData BLOB);
                    INSERT INTO Main(lID, lDate, mText, bIsGroup) VALUES(1, 1700000000, 'hello', 0);";
                cmd.ExecuteNonQuery();
            }

            using var reader = new DittoDatabaseReader(path);

            Assert.True(reader.IsOpen);
            var clips = reader.ReadRecent(10);
            var clip = Assert.Single(clips);
            Assert.Equal("hello", clip.Text);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { "", "-wal", "-shm" })
                if (File.Exists(path + suffix)) File.Delete(path + suffix);
        }
    }
}