#nullable enable
using System;
using System.Linq;
using System.Text.Json.Nodes;
using StarMark.Abstractions;
using StarMark.Abstractions.Clipboard;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 剪贴板历史条目 ↔ 统一 <see cref="Item"/> 的映射与 extra_json 状态读写契约（批次 IA）。
/// <para>钉的是三件事：① 落库形状（type/source/键/正文放 Description ⇒ 第二行才进得了 FTS）；
/// ② 截断必须留可交代的确切长度（UI 要说"共 N 字"）；③ 坏 extra_json 只能回落默认值，
/// 绝不能把"记一条历史"这条日常路径炸掉。</para>
/// </summary>
public sealed class ClipboardEntryTests
{
    private static readonly DateTimeOffset T = DateTimeOffset.UnixEpoch.AddSeconds(1_700_000_000);

    private static Item Build(string raw, string? app = "chrome")
        => ClipboardEntry.Build(raw, app, ClipboardEntry.FormatText, T);

    [Fact]
    public void Build_UniformItemShape_TypeSourceUriAndTimes()
    {
        var item = Build("hello world");

        Assert.Equal(ItemType.Clipboard, item.Type);            // 复用既有成员，不新增枚举值（EV 钉值契约）
        Assert.Equal(ItemSources.Clipboard, item.Source);       // 与 Ditto 的历史区分开：source 不同、type 相同
        Assert.StartsWith(ClipboardPolicy.SourceIdPrefix, item.SourceId);
        Assert.Equal(ClipboardPolicy.BuildSourceId("hello world"), item.SourceId);
        Assert.Equal(string.Empty, item.Uri);                   // 本地内容：点击=复制回剪贴板，没有可打开的 URI
        Assert.Equal(T.ToUnixTimeSeconds(), item.CreatedAt);
        Assert.Equal(T.ToUnixTimeSeconds(), item.UpdatedAt);
        Assert.Null(item.SyncedAt);                             // 本机采集，永不参与来源同步
        Assert.Empty(item.Tags);
    }

    [Fact]
    public void Build_BodyGoesIntoDescription_SoSecondLineIsSearchable()
    {
        // 只塞 Title 会让 search_text（title+description+notes+标签）里没有第二行 ⇒
        // "明明复制过却搜不到"。Ditto 源踩过同一坑，这里把它钉成映射契约。
        var item = Build("第一行\r\n第二行关键词");

        Assert.Contains("第二行关键词", item.Description);
        Assert.Equal("第一行\n第二行关键词", item.Description);   // 正文里 CRLF 已归一成 LF
        Assert.DoesNotContain('\n', item.Title);                // 标题只拿首行，正文保留换行（进 FTS 供搜第二行）
        Assert.Equal("第一行…", item.Title);
    }

    [Fact]
    public void Build_TruncatesBodyAndRecordsExactOriginalLength()
    {
        var original = new string('m', ClipboardPolicy.MaxStoredChars + 1234);
        var item = Build(original);

        Assert.Equal(ClipboardPolicy.MaxStoredChars, item.Description!.Length);
        Assert.True(ClipboardEntry.IsTruncated(item));
        Assert.Equal(original.Length, ClipboardEntry.FullLength(item));      // UI 靠这个说"共 N 字，仅存前 32 KB"
        // 键仍按<b>全文</b>算：两条"前 32 KB 相同、尾部不同"的长文不能互相覆盖
        Assert.Equal(ClipboardPolicy.BuildSourceId(ClipboardPolicy.NormalizeText(original)), item.SourceId);
    }

    [Fact]
    public void Build_NotTruncated_ReportsZeroFullLength()
    {
        var item = Build("正常长度的一段文本");
        Assert.False(ClipboardEntry.IsTruncated(item));
        Assert.Equal(0, ClipboardEntry.FullLength(item));
    }

    [Fact]
    public void Build_SubtitleStaysEmptySoTheDisplaySideSpeaks()
    {
        // ✅P-199（他裁 (A)：库里只存中性形状）：四颗词（「未知来源/N 行/N 字/N+ 字」）由显示侧
        // 对空副标题当场念（ClipboardStoredShapeGateTests 钉三语读数），写侧一颗都不落库——
        // 落库就是把「当初那一门语言」冻进 items.subtitle，那一行会活过用户换语言的那一天。
        var oneLine = Build("abcdefgh", app: "Code");
        Assert.Equal(string.Empty, oneLine.Subtitle);

        var multi = Build("a1\nb2\nc3", app: null);
        Assert.Equal(string.Empty, multi.Subtitle);
    }

    [Fact]
    public void Build_TruncatedMultiLine_RecordsFullLineCountForTheDisplaySide()
    {
        // ✅P-199：截断时 clipLines 与 clipFullLength 同生同清——正文只剩前 32 KB，
        // 显示侧要念「N 行」只能靠这颗中性数键（缺键即回落到数正文，零迁移）。
        var original = string.Join("\n", Enumerable.Range(1, 9).Select(i => new string('m', ClipboardPolicy.MaxStoredChars / 3)));
        var item = Build(original);

        Assert.True(ClipboardEntry.IsTruncated(item));
        Assert.Equal(9, ClipboardEntry.FullLines(item));
        Assert.Equal(original.Length, ClipboardEntry.FullLength(item));
    }

    [Fact]
    public void Build_NotTruncated_ReportsZeroFullLengthAndLines()
    {
        var item = Build("正常长度的一段文本");
        Assert.False(ClipboardEntry.IsTruncated(item));
        Assert.Equal(0, ClipboardEntry.FullLength(item));
        Assert.Equal(0, ClipboardEntry.FullLines(item));       // 没截断就整颗清掉，不留半句假话
    }

    [Fact]
    public void Extras_DefaultsOnFreshEntry()
    {
        var item = Build("some text", app: "firefox");
        Assert.Equal(1, ClipboardEntry.CopyCount(item));
        Assert.Equal("firefox", ClipboardEntry.App(item));
        Assert.Equal(ClipboardEntry.FormatText, ClipboardEntry.Format(item));
    }

    [Fact]
    public void Extras_FilesFormatRoundTrips()
    {
        var item = ClipboardEntry.Build("C:\\a.txt\nC:\\b.txt", "explorer", ClipboardEntry.FormatFiles, T);
        Assert.Equal(ClipboardEntry.FormatFiles, ClipboardEntry.Format(item));
        Assert.Equal("explorer", ClipboardEntry.App(item));
    }

    [Fact]
    public void MergeForReplay_BumpsCountKeepsForeignKeys_AndClearsStaleTruncation()
    {
        var oldTruncated = Build(new string('k', ClipboardPolicy.MaxStoredChars + 50));   // 之前存过一条超长
        Assert.True(ClipboardEntry.IsTruncated(oldTruncated));

        // 手动塞一个"别人"的键，模拟以后可能出现的扩展字段：合并必须原样带过去
        var obj = JsonNode.Parse(oldTruncated.ExtraJson!)!.AsObject();
        obj["mine"] = 42;
        oldTruncated.ExtraJson = obj.ToJsonString();

        var freshShort = Build("重新复制的短文本", app: "edge");
        var merged = ClipboardEntry.MergeForReplay(oldTruncated.ExtraJson, freshShort, copyCount: 7);
        var probe = new Item { ExtraJson = merged };

        Assert.Equal(7, ClipboardEntry.CopyCount(probe));
        Assert.Equal("edge", ClipboardEntry.App(probe));                                   // 来源刷新到最后一次
        Assert.False(ClipboardEntry.IsTruncated(probe));                                   // 旧截断标记必须清掉
        Assert.Equal(0, ClipboardEntry.FullLength(probe));
        Assert.Equal(0, ClipboardEntry.FullLines(probe));                                  // 截断前行数跟着同清（✅P-199）
        Assert.Equal(42, JsonNode.Parse(merged)![ "mine"]!.GetValue<int>());               // 未知键不被抹掉
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]                                    // 数组不是对象：必须走兜底而不是抛
    [InlineData("{\"clipCopyCount\":\"很多\"}")]          // 类型错乱
    [InlineData("{\"clipTruncated\":\"yes\"}")]
    public void Extras_CorruptJson_FallsBackToDefaultsWithoutThrowing(string? json)
    {
        var item = new Item { Type = ItemType.Clipboard, Source = ItemSources.Clipboard, ExtraJson = json };

        Assert.Equal(1, ClipboardEntry.CopyCount(item));
        Assert.Equal(ClipboardEntry.FormatText, ClipboardEntry.Format(item));
        Assert.Null(ClipboardEntry.App(item));
        Assert.False(ClipboardEntry.IsTruncated(item));
        Assert.Equal(0, ClipboardEntry.FullLength(item));
    }

    [Fact]
    public void CopyCount_NonPositiveStoredValueReadsAsOne()
    {
        // 手工把次数写成 0 或负数（坏备份）不能让条目在"按次数排序"上变成无穷小
        Assert.Equal(1, ClipboardEntry.CopyCount(new Item { ExtraJson = "{\"clipCopyCount\":0}" }));
        Assert.Equal(1, ClipboardEntry.CopyCount(new Item { ExtraJson = "{\"clipCopyCount\":-3}" }));
        Assert.Equal(9, ClipboardEntry.CopyCount(new Item { ExtraJson = "{\"clipCopyCount\":9}" }));
    }

    [Fact]
    public void Build_TitleNeverExceedsBudget_EvenWithControlChars()
    {
        var item = Build(string.Join("", Enumerable.Repeat("a\t", ClipboardPolicy.MaxTitleChars * 3)));
        Assert.True(item.Title.Length <= ClipboardPolicy.MaxTitleChars,
            $"标题 {item.Title.Length} 超出预算 {ClipboardPolicy.MaxTitleChars}");
    }

    // ────────── ✅P-307 第二刀・乙：clipDropFiles 认领名单（行与物化件同生同死） ──────────

    [Fact]
    public void WithDropFilesOf_And_DropFileNamesOf_RoundTrip()
    {
        var extra = ClipboardEntry.WithDropFilesOf(Build("一段文字").ExtraJson,
            new[] { "9f2a3b8c4d5e_报告.pdf", "0123456789ab_附注.txt" });

        Assert.Equal(new[] { "9f2a3b8c4d5e_报告.pdf", "0123456789ab_附注.txt" },
            ClipboardEntry.DropFileNamesOf(extra));
    }

    [Fact]
    public void WithDropFilesOf_EmptyOrNullList_RemovesTheKeyEntirely()
    {
        // "认领了零件"与"没有这颗键"在删除侧是同一个行为：留空数组只是让 extra 里多一行没意义的括号。
        var claimed = ClipboardEntry.WithDropFilesOf(Build("一段文字").ExtraJson, new[] { "9f2a3b8c4d5e_报告.pdf" });

        Assert.DoesNotContain("clipDropFiles", ClipboardEntry.WithDropFilesOf(claimed, Array.Empty<string>()),
            StringComparison.Ordinal);
        Assert.DoesNotContain("clipDropFiles", ClipboardEntry.WithDropFilesOf(claimed, null),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("{\"clipDropFiles\":\"9f2a3b8c4d5e_单数.pdf\"}")]     // 键不是数组
    [InlineData("{\"clipDropFiles\":[]}")]                              // 空数组＝没有认领
    public void DropFileNamesOf_UnreadableJson_ReadsAsNoClaims(string? json)
        => Assert.Empty(ClipboardEntry.DropFileNamesOf(json));

    [Fact]
    public void DropFileNamesOf_MixedGarbageEntries_KeepsOnlyReadableStrings()
    {
        // 名单是备份文件里用户可改的文本：数组里混着数、布尔、空串、空白的一律跳过——
        // 读崩了最多"少删几件"（归对账数），不能把删除链炸断。
        var json = "{\"clipDropFiles\":[42, true, \"9f2a3b8c4d5e_报告.pdf\", \"\", \"   \"]}";

        Assert.Equal(new[] { "9f2a3b8c4d5e_报告.pdf" }, ClipboardEntry.DropFileNamesOf(json));
    }

    [Fact]
    public void MergeForReplay_UnionsOldAndNewClaims_WithoutDuplicates()
    {
        var old = Build("同一批拖进来的路径");
        old.ExtraJson = ClipboardEntry.WithDropFilesOf(old.ExtraJson, new[] { "9f2a3b8c4d5e_旧件.pdf" });

        var fresh = Build("同一批拖进来的路径", app: "edge");
        fresh.ExtraJson = ClipboardEntry.WithDropFilesOf(fresh.ExtraJson,
            new[] { "0123456789ab_新件.docx", "9f2a3b8c4d5e_旧件.pdf" });   // 旧件又认领了一遍＝重复

        var merged = ClipboardEntry.MergeForReplay(old.ExtraJson, fresh, copyCount: 2);

        // 旧行先、新认领后、重复不并两次：名单丢掉任何一边，物化出去的件当场变孤儿，
        // 而"名单还在"的那半句谎话会一路带到删除侧。
        Assert.Equal(new[] { "9f2a3b8c4d5e_旧件.pdf", "0123456789ab_新件.docx" },
            ClipboardEntry.DropFileNamesOf(merged));
    }

    [Fact]
    public void MergeForReplay_WithoutNewClaims_KeepsTheOldOnes()
    {
        var old = Build("只认领过一次的路径");
        old.ExtraJson = ClipboardEntry.WithDropFilesOf(old.ExtraJson, new[] { "9f2a3b8c4d5e_件.pdf" });

        var merged = ClipboardEntry.MergeForReplay(old.ExtraJson, Build("只认领过一次的路径"), copyCount: 2);

        Assert.Equal(new[] { "9f2a3b8c4d5e_件.pdf" }, ClipboardEntry.DropFileNamesOf(merged));
    }

    [Theory]
    [InlineData("{\"clipFormat\":\"image\",\"clipFile\":123,\"clipThumb\":true}")]     // 类型错乱（手改/坏备份）
    [InlineData("{\"clipFormat\":\"image\",\"clipFile\":\"   \",\"clipThumb\":[]}")]   // 空白名 / 数组
    public void MergeForReplay_WrongTypedOrBlankStoredNames_AreReplacedByTheDrafts(string oldExtraJson)
    {
        // 同图再复制走 MergeForReplay → Write，里面那两句 node[clipFile]?.GetValue<string>() 对旧行的坏值不设防：
        // 类型错乱（数字/布尔/数组）直接抛 InvalidOperationException，把"记一条历史"这条日常路径炸掉
        // （采集轮次 ERROR、这一张图此后每次复制都记不上）；空白名被原样留着、读取侧又读成 null。
        // 判据与读取侧 NameOf 同一口径：读不出非空白名字＝没有名字，换成这次草稿的候选名。
        var sid = ClipboardPolicy.BuildImageSourceId(new byte[] { 1, 2, 3 });
        var draft = ClipboardEntry.BuildImage(sid,
            new ClipboardEntry.ImageMeta(ClipAssets.MainNameOf(sid, T), ClipAssets.ThumbNameOf(sid, T), 64, 48, 1024),
            "Code", T);

        var merged = ClipboardEntry.MergeForReplay(oldExtraJson, draft, copyCount: 2);
        var probe = new Item { ExtraJson = merged };

        Assert.Equal(ClipboardEntry.FileName(draft), ClipboardEntry.FileName(probe));
        Assert.Equal(ClipboardEntry.ThumbFileName(draft), ClipboardEntry.ThumbFileName(probe));
        Assert.Equal(2, ClipboardEntry.CopyCount(probe));
    }
}
