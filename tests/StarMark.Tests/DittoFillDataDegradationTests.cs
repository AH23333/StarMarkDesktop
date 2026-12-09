#nullable enable
using System.Text;
using Microsoft.Data.Sqlite;
using Xunit;
using StarMark.Integrations.Ditto;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// <c>FillData</c> 的单条降级纪律（片429·P-28B′ 的单条分册）：单条附件充实失败时，该条降级为
/// Main 表的原始文本照常交回——<b>不带倒整轮读取，其余条目照常充实</b>；且降级 ⛔ 静默，
/// 必须留一条节流日志痕，否则「附件/文件列表怎么不见了」永远归不了因。
/// <para>自建小库的理由同 <see cref="DittoTextFormatPrecedenceTests"/>：不动共享夹具的计数读数（#160），
/// 这里只需要 reader 实际用到的那几列，外加一行会炸的脏数据。</para>
/// </summary>
public sealed class DittoFillDataDegradationTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"starmark-ditto-fill-{Guid.NewGuid():N}.db");

    public DittoFillDataDegradationTests()
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE Main(lID INTEGER PRIMARY KEY, lDate INTEGER, mText TEXT, bIsGroup INTEGER);
            CREATE TABLE Data(lID INTEGER PRIMARY KEY AUTOINCREMENT,
                              lParentID INTEGER, strClipBoardFormat TEXT, ooData BLOB);
            """;
        cmd.ExecuteNonQuery();
    }

    public void Dispose()
    {
        for (var i = 0; i < 5; i++)
        {
            try { if (File.Exists(_dbPath)) File.Delete(_dbPath); return; }
            catch { Thread.Sleep(100); }
        }
    }

    [Fact]
    public void ABrokenAttachmentRow_DegradesOnlyThatClip_AndKeepsItsMainText()
    {
        // 真实失败形状：ooData 落成了 TEXT（Ditto 旧版/损坏行）——读取器按 byte[] 强转必炸。
        InsertMain(10, "坏附件那条的正文");
        InsertData(10, "CF_UNICODETEXT", "这不是字节");
        InsertMain(11, "好附件那条的正文");
        InsertData(11, "CF_UNICODETEXT", Encoding.Unicode.GetBytes("宽字符正文\0"));

        using var reader = new DittoDatabaseReader(_dbPath);
        var clips = reader.ReadRecent(50);

        Assert.Equal(2, clips.Count);
        var broken = clips.Single(c => c.Id == 10);
        var good = clips.Single(c => c.Id == 11);
        Assert.Equal("坏附件那条的正文", broken.Text);   // 降级＝回 Main 那句：不是空、更不是抛
        Assert.Equal(string.Empty, broken.Format);       // 降级条不带格式旗（充实半途而废，没落半套）
        Assert.Equal("宽字符正文", good.Text);           // 邻条的坏不许带倒这一条
    }

    [Fact]
    public void TheSingleClipCatchIsNoLongerSilent()
    {
        // 片429 形状门（P-54/P-28B′ 单条分册）：单条降级的 catch ⛔ 裸吞——那会让「文件列表不见了」
        // 无声无息；留痕走节流日志（键带 clip 号，一整轮坏附件各吵一次、互不挤占窗口）。
        // 断在写法上，给措辞留活口。
        var code = Code(ReadRepoFile("src/StarMark.Integrations/Ditto/DittoDatabaseReader.cs"));
        Assert.Equal(0, Count(code, "catch { }"));
        Assert.Contains("StarLog.WarnThrottled($\"ditto-fill:", code);
    }

    private void InsertMain(long id, string text)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Main (lID, lDate, mText, bIsGroup) VALUES ($id, $date, $text, 0)";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$date", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        cmd.Parameters.AddWithValue("$text", text);
        cmd.ExecuteNonQuery();
    }

    private void InsertData(long parentId, string format, object payload)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Data (lParentID, strClipBoardFormat, ooData) VALUES ($p, $f, $d)";
        cmd.Parameters.AddWithValue("$p", parentId);
        cmd.Parameters.AddWithValue("$f", format);
        cmd.Parameters.AddWithValue("$d", payload);   // byte[]＝正常 BLOB；string＝落成 TEXT 的脏行
        cmd.ExecuteNonQuery();
    }
}
