#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using StarMark.Abstractions;
using StarMark.Core.Widgets;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 「布局与数据快照」(#53) 的存储契约测试：
/// 快照带组件数据（快捷入口 / 待办·随记 / 条目格查询）并完整往返 /
/// **不可变**（同 Id 二次追加永不覆盖，与 SaveLayout 的就地覆盖相对）/
/// 名称自动去重 / 新点在前排序 / Summary 计数。
/// </summary>
public sealed class WidgetSnapshotTests : IDisposable
{
    private readonly string _path;

    public WidgetSnapshotTests()
    {
        _path = Path.Combine(Path.GetTempPath(), $"starmark_snapshots_test_{Guid.NewGuid():N}.json");
    }

    public void Dispose() { try { File.Delete(_path); } catch { } }

    private WidgetStorage Store() => new(_path);

    [Fact]
    public void Snapshot_CarriesData_AndRoundTrips()
    {
        var store = Store();
        var snap = new WidgetSnapshot
        {
            Name = "上线前",
            CreatedAt = 1_000,
            Entries =
            {
                new WidgetSnapshotEntry
                {
                    Kind = WidgetKind.QuickLaunch, Index = 0,
                    X = 100, Y = 120, Width = 320, Height = 460, Topmost = true,
                    Links = { new LinkItem { Id = 7, Title = "GitHub", Uri = "https://github.com", CreatedAt = 50 } },
                },
                new WidgetSnapshotEntry
                {
                    Kind = WidgetKind.Todo, Index = 0,
                    X = 440, Y = 120, Width = 300, Height = 400,
                    LocalItems =
                    {
                        new SnapshotLocalItem { Type = ItemType.Todo, Title = "买牛奶", ExtraJson = """{"done":true,"color":3}""", CreatedAt = 10, UpdatedAt = 20 },
                    },
                },
                new WidgetSnapshotEntry
                {
                    Kind = WidgetKind.TagGrid, Index = 0,
                    GridTag = "工作",
                    Appearance = new WidgetAppearanceOverride { Backdrop = WidgetBackdropKind.Mica },
                },
            },
        };

        var returned = store.AppendSnapshot(snap)!;
        var reloaded = store.FindSnapshot(returned.Id);

        Assert.NotNull(reloaded);
        Assert.Equal("上线前", reloaded!.Name);

        var quick = reloaded.Entries.First(e => e.Kind == WidgetKind.QuickLaunch);
        Assert.True(quick.Topmost);
        var link = Assert.Single(quick.Links);
        Assert.Equal("https://github.com", link.Uri);

        var todo = reloaded.Entries.First(e => e.Kind == WidgetKind.Todo);
        var local = Assert.Single(todo.LocalItems);
        Assert.Equal(ItemType.Todo, local.Type);
        Assert.Equal("买牛奶", local.Title);
        Assert.Contains("\"done\":true", local.ExtraJson);

        var tag = reloaded.Entries.First(e => e.Kind == WidgetKind.TagGrid);
        Assert.Equal("工作", tag.GridTag);
        Assert.Equal(WidgetBackdropKind.Mica, tag.Appearance?.Backdrop);
    }

    [Fact]
    public void Append_IsImmutable_NeverOverwritesSameId()
    {
        var store = Store();
        // 与 SaveLayout 的关键区别：SaveLayout 按 Id 就地覆盖；快照点是不可变历史。
        var first = new WidgetSnapshot { Name = "点一", CreatedAt = 100 };
        store.AppendSnapshot(first);

        // 复用同一 Id 再追加：不得替换既有点，而是生成新 Id 后并存。
        var second = new WidgetSnapshot { Id = first.Id, Name = "点二", CreatedAt = 200 };
        store.AppendSnapshot(second);

        var all = store.GetSnapshots();
        Assert.Equal(2, all.Count);
        Assert.DoesNotContain(all, s => s.Id == first.Id && s.Name == "点二");
        Assert.Contains(all, s => s.Name == "点一");
        Assert.Contains(all, s => s.Name == "点二");
        Assert.NotEqual(first.Id, second.Id);   // 冲突 Id 被重新生成
    }

    [Fact]
    public void Append_DedupsNames()
    {
        var store = Store();
        store.AppendSnapshot(new WidgetSnapshot { Name = "备份", CreatedAt = 1 });
        var second = store.AppendSnapshot(new WidgetSnapshot { Name = "备份", CreatedAt = 2 })!;
        var third = store.AppendSnapshot(new WidgetSnapshot { Name = "备份", CreatedAt = 3 })!;

        Assert.Equal("备份", store.GetSnapshots().First(s => s.CreatedAt == 1).Name);
        Assert.Equal("备份 (2)", second.Name);
        Assert.Equal("备份 (3)", third.Name);
    }

    [Fact]
    public void GetSnapshots_OrdersNewestFirst()
    {
        var store = Store();
        store.AppendSnapshot(new WidgetSnapshot { Name = "旧", CreatedAt = 10 });
        store.AppendSnapshot(new WidgetSnapshot { Name = "新", CreatedAt = 30 });
        store.AppendSnapshot(new WidgetSnapshot { Name = "中", CreatedAt = 20 });

        var names = store.GetSnapshots().Select(s => s.Name).ToList();
        Assert.Equal(new[] { "新", "中", "旧" }, names);
    }

    [Fact]
    public void DeleteSnapshot_RemovesOnlyTarget()
    {
        var store = Store();
        var a = store.AppendSnapshot(new WidgetSnapshot { Name = "A", CreatedAt = 1 })!;
        store.AppendSnapshot(new WidgetSnapshot { Name = "B", CreatedAt = 2 });

        Assert.True(store.DeleteSnapshot(a.Id));
        Assert.False(store.DeleteSnapshot(a.Id));   // 二次删除失败
        var rest = Assert.Single(store.GetSnapshots());
        Assert.Equal("B", rest.Name);
    }

    [Fact]
    public void Summary_CountsWidgetsLocalAndLinks()
    {
        var snap = new WidgetSnapshot
        {
            Entries =
            {
                new WidgetSnapshotEntry
                {
                    Kind = WidgetKind.QuickLaunch,
                    Links = { new LinkItem { Uri = "https://a" }, new LinkItem { Uri = "https://b" } },
                },
                new WidgetSnapshotEntry
                {
                    Kind = WidgetKind.Todo,
                    LocalItems = { new SnapshotLocalItem { Type = ItemType.Todo, Title = "x" }, new SnapshotLocalItem { Type = ItemType.Note, Title = "y" } },
                },
            },
        };
        Assert.Equal("2 个组件 · 2 条待办/随记 · 2 个入口", snap.Summary.Render());
        Assert.Equal("空快照", new WidgetSnapshot().Summary.Render());
    }

    /// <summary>
    /// 契约护栏（DX）：Summary 三插槽各取自**不同**投影——widgets=Entries.Count、local=Σ LocalItems.Count、
    /// links=Σ Links.Count（<c>WidgetSnapshot.cs:125-127</c>）。既有 <see cref="Summary_CountsWidgetsLocalAndLinks"/>
    /// 喂的是全等 2/2/2（QuickLaunch 条目出 2 个 link、Todo 条目出 2 个 local），三值恰好相等 → 若把 local/links
    /// 两插槽表达式**对调**、把某个 Σ **退化**成单条目计数、或误用 Entries.Count 去填第三插槽，输出仍是
    /// "2 · 2 · 2" 而**测不到**（承 DR 输入归一碰撞 / DM 同刻平局 同族「等值掩盖跨源错位」透镜）。本用例刻意让
    /// 三值**互异**（widgets=2 / local=5 / links=3）且 local、links 各**跨两个条目**求和（证明是 Σ 而非单条目捷径），
    /// 把每个插槽钉死到其唯一来源——任何对调/退化都会翻转数字使本断言即红。
    /// </summary>
    [Fact]
    public void Summary_DistinctCounts_PinEachSlotToItsOwnProjection()
    {
        var snap = new WidgetSnapshot
        {
            Entries =
            {
                new WidgetSnapshotEntry
                {
                    Kind = WidgetKind.QuickLaunch,
                    Links = { new LinkItem(), new LinkItem() },                                            // +2 link
                    LocalItems = { new SnapshotLocalItem(), new SnapshotLocalItem(), new SnapshotLocalItem() }, // +3 local
                },
                new WidgetSnapshotEntry
                {
                    Kind = WidgetKind.Todo,
                    Links = { new LinkItem() },                                                            // Σ link = 2+1 = 3
                    LocalItems = { new SnapshotLocalItem(), new SnapshotLocalItem() },                     // Σ local = 3+2 = 5
                },
            },
        };

        // widgets=2、local=5、links=3 —— 三插槽互异，任何跨插槽对调 / Σ→单条目退化都会改变输出串。
        Assert.Equal("2 个组件 · 5 条待办/随记 · 3 个入口", snap.Summary.Render());
    }

    /// <summary>WI-67 片5：快照那颗出口同样交「键＋三颗裸实参」。与 DX 那几格同一条轴（三颗计数各钉其源投影），
    /// 只是本格⛔ 比字符串而<b>比键与实参数组</b> ⇒ 换成先拼成品串、或把三颗数并成一颗，都当场红。</summary>
    [Fact]
    public void Summary_HandsKeyAndThreeBareArgs()
    {
        Assert.Equal("widget.snapshot.summaryEmpty", new WidgetSnapshot().Summary.Key);

        var snap = new WidgetSnapshot
        {
            Entries =
            {
                new WidgetSnapshotEntry
                {
                    Links = { new LinkItem(), new LinkItem(), new LinkItem() },
                    LocalItems = { new SnapshotLocalItem(), new SnapshotLocalItem() },
                },
            },
        };
        Assert.Equal("widget.snapshot.summaryBody", snap.Summary.Key);
        Assert.Equal(new object?[] { "1", "2", "3" }, snap.Summary.Args);
    }

    [Fact]
    public void MakeUniqueName_AppendsSuffix()
    {
        var existing = new[] { new WidgetSnapshot { Name = "快照" } };
        Assert.Equal("别的", WidgetSnapshotCollection.MakeUniqueName(existing, "别的"));
        Assert.Equal("快照 (2)", WidgetSnapshotCollection.MakeUniqueName(existing, "快照"));
    }

    [Fact]
    public void MakeUniqueName_BlankDesired_ReturnsNeutralBlank()
    {
        // DR 原判"空白兜底真臂从未在任一重载上走过"。批次 WI-67 片6（✅P-200 他裁 (A)）起那一臂<b>换了形态</b>：
        // 兜底词⛔ 进库（那是会被冻在 widgets.json 里的界面语言内容），空白一律原样交回空串＝中性形状，
        // 屏幕上那句「未命名快照」由 <see cref="WidgetDisplayName"/> 现算（证人见 WidgetDisplayNameTests）。
        Assert.Equal("", WidgetSnapshotCollection.MakeUniqueName([], ""));
        // 两重载逻辑近同，唯"这一档的兜底词"应各自分化 ⇒ 这里钉的是<b>快照侧交回空串</b>而非布局侧的任何字面量。
        Assert.Equal("", WidgetSnapshotCollection.MakeUniqueName(new[] { new WidgetSnapshot { Name = "未命名快照" } }, "  "));
    }

    [Fact]
    public void EmptySnapshots_AreOmittedFromJson()
    {
        // Normalize 会把 null 归一化为空列表；无快照时字段按 WhenWritingNull 不落盘，
        // 保证给只认旧结构的消费者零噪音。
        var json = JsonSerializer.Serialize(new WidgetStoreData());
        Assert.DoesNotContain("Snapshots", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Layouts", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Snapshot_PreservesFaithfulLocalItemFields()
    {
        // #53 V1：快照须忠实带走标签/置顶/隐藏/笔记/子标题/URI/描述，跨实例还原才不丢用户状态。
        var store = Store();
        var snap = new WidgetSnapshot
        {
            Name = "忠实",
            CreatedAt = 5,
            Entries =
            {
                new WidgetSnapshotEntry
                {
                    Kind = WidgetKind.Todo,
                    LocalItems =
                    {
                        new SnapshotLocalItem
                        {
                            Type = ItemType.Todo, Title = "t",
                            Subtitle = "副", Uri = "u", Description = "d", Notes = "n",
                            Tags = new() { "甲", "乙" },
                            Hidden = true, Pinned = true,
                            ExtraJson = """{"done":true}""",
                        },
                    },
                },
            },
        };

        var reloaded = store.FindSnapshot(store.AppendSnapshot(snap)!.Id);
        var it = Assert.Single(Assert.Single(reloaded!.Entries).LocalItems);
        Assert.Equal("副", it.Subtitle);
        Assert.Equal("u", it.Uri);
        Assert.Equal("d", it.Description);
        Assert.Equal("n", it.Notes);
        Assert.Equal(new[] { "甲", "乙" }, it.Tags);
        Assert.True(it.Hidden);
        Assert.True(it.Pinned);
        Assert.Contains("\"done\":true", it.ExtraJson);
    }

    [Fact]
    public void Normalize_GuardsNullLinksAndLocalItems()
    {
        // 显式 null（OneDrive 截断 / 手改 JSON 反序列化会覆盖初始化器）经 Normalize 兜底成空集合，
        // 否则 Summary / 捕获 / 应用路径上的 .Count 与 foreach 会 NRE。
        var snap = new WidgetSnapshot
        {
            Name = "脏",
            CreatedAt = 1,
            Entries = { new WidgetSnapshotEntry { Kind = WidgetKind.Todo, Links = null!, LocalItems = null! } },
        };

        var norm = WidgetSnapshotCollection.Normalize(new[] { snap });
        var e = Assert.Single(norm.Single().Entries);
        Assert.NotNull(e.Links);
        Assert.Empty(e.Links);
        Assert.NotNull(e.LocalItems);
        Assert.Empty(e.LocalItems);
        Assert.Contains("1 个组件", snap.Summary.Render());
    }

    [Fact]
    public void Normalize_RegeneratesDuplicateIds_SoDeleteAndFindStaySingleValued()
    {
        // 手改 JSON／合并备份可能把同一颗 Id 写进多条快照；FindSnapshot/DeleteSnapshot 按 Id
        // 只认第一条，不重派 Id 时删掉一条后同 Id 仍在，界面/落盘像「删了又回来」。
        var first = new WidgetSnapshot { Id = "same", Name = "先", CreatedAt = 2 };
        var second = new WidgetSnapshot { Id = "same", Name = "后", CreatedAt = 1 };
        var third = new WidgetSnapshot { Id = "same", Name = "再", CreatedAt = 0 };

        var norm = WidgetSnapshotCollection.Normalize(new[] { first, second, third });

        Assert.Equal(3, norm.Select(s => s.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.All(norm, s => Assert.False(string.IsNullOrWhiteSpace(s.Id)));
        Assert.Equal("same", norm.Single(s => s.Name == "先").Id);
    }

    // ───────── DM：Normalize 的两处「从未被进入」输出分支——同刻名序平局臂 + 空名那条归一臂 ─────────
    // 既有排序/去重测（GetSnapshots_OrdersNewestFirst 10/30/20、Append_DedupsNames 1/2/3、Append_IsImmutable 100/200）
    // 的时间戳两两不同，故 :165 的 .ThenBy(Name, OrdinalIgnoreCase) 平局臂一次都未走；且所有构造快照皆带非空名，
    // 空名那一臂一次未进。这里直调纯 Normalize 钉两处。
    // ⚠ 批次 WI-67 片6（✅P-200 他裁 (A)）改了空名那一臂的<b>产物</b>：⛔ 兜底成「未命名快照」，改存<b>空串</b>＝中性形状
    //   （屏幕上那一句与 (2) 那颗序号由 <see cref="WidgetDisplayName"/> 现算，证人见 WidgetDisplayNameTests）。

    [Fact]
    public void Normalize_OrdersEqualCreatedAtByName_CaseInsensitive()
    {
        // 三条同一 CreatedAt → 主次键全等，落位完全由平局臂 ThenBy(Name, OrdinalIgnoreCase) 决定。
        // 名字刻意混大小写：OrdinalIgnoreCase 升序得 a<B<C；若误改 Ordinal（码点序）则 B<C<a、断言即炸——
        // 与 DJ 的 TryPathFromUri 同款「刻意选择从未被区分性触发」透镜。
        var snapshots = new[]
        {
            new WidgetSnapshot { Name = "C", CreatedAt = 5 },
            new WidgetSnapshot { Name = "B", CreatedAt = 5 },
            new WidgetSnapshot { Name = "a", CreatedAt = 5 },
        };

        var names = WidgetSnapshotCollection.Normalize(snapshots).Select(s => s.Name).ToList();

        Assert.Equal(new[] { "a", "B", "C" }, names);
    }

    [Fact]
    public void Normalize_KeepsBlankNamesNeutral_AndNeverNumbersThemInStore()
    {
        // 空白 / 空名经归一臂一律留<b>空串</b>：⛔ 在这里写「未命名快照」，也⛔ 在这里编 (2)（✅P-200 他裁 (A)）。
        // 库里两行空白是合法的＝"这两颗都没起名"；屏幕上把它们念成两句不同的话是显示侧那颗主人的事。
        var snapshots = new[]
        {
            new WidgetSnapshot { Name = "   ", CreatedAt = 7 },
            new WidgetSnapshot { Name = "", CreatedAt = 7 },
        };

        var names = WidgetSnapshotCollection.Normalize(snapshots).Select(s => s.Name).ToList();

        Assert.Equal(new[] { "", "" }, names);
    }

    [Fact]
    public void Normalize_Deduplication_PreservesLiteralNumberedName_WhenItComesLaterInInput()
    {
        // 与 WidgetLayoutCollection 同一策略（:169 注释承诺）：名字去重不能让先出现的重名 "A"
        // 抢走后面本来就名为 "A (2)" 的快照的名字。
        var first = new WidgetSnapshot { Name = "A", CreatedAt = 3 };
        var second = new WidgetSnapshot { Name = "A", CreatedAt = 2 };
        var literal = new WidgetSnapshot { Name = "A (2)", CreatedAt = 1 };

        var normalized = WidgetSnapshotCollection.Normalize(new[] { first, second, literal });

        Assert.Equal(new[] { "A", "A (3)", "A (2)" }, normalized.Select(s => s.Name).ToArray());
        Assert.Equal("A (2)", literal.Name);
    }

    [Fact]
    public void Normalize_FiltersNullElementsFromEntryLinksAndLocalItems()
    {
        var parsed = JsonSerializer.Deserialize<WidgetSnapshot>(
            """{"Id":"x","Name":"s","Entries":[{"Links":[null],"LocalItems":[null]}]}""")!;

        var entry = Assert.Single(WidgetSnapshotCollection.Normalize(new[] { parsed })).Entries[0];

        Assert.Empty(entry.Links);
        Assert.Empty(entry.LocalItems);
    }

    [Fact]
    public void Normalize_FiltersNullElementsFromCalcHistoryWorldClockAndCountdowns()
    {
        var parsed = JsonSerializer.Deserialize<WidgetSnapshot>(
            """{"Id":"x","Name":"s","Entries":[{"CalcHistory":[null],"WorldClockZones":[null],"Countdowns":[null]}]}""")!;

        var entry = Assert.Single(WidgetSnapshotCollection.Normalize(new[] { parsed })).Entries[0];

        Assert.NotNull(entry.CalcHistory);
        Assert.Empty(entry.CalcHistory);
        Assert.NotNull(entry.WorldClockZones);
        Assert.Empty(entry.WorldClockZones);
        Assert.NotNull(entry.Countdowns);
        Assert.Empty(entry.Countdowns);
    }

    [Fact]
    public void Normalize_FiltersNullAndBlankTagsOnLocalItems()
    {
        var parsed = JsonSerializer.Deserialize<WidgetSnapshot>(
            """{"Id":"x","Name":"s","Entries":[{"LocalItems":[{"Title":"t","Tags":["ok",null,"   "]}]}]}""")!;

        var item = Assert.Single(Assert.Single(WidgetSnapshotCollection.Normalize(new[] { parsed })).Entries).LocalItems[0];

        Assert.Equal(new[] { "ok" }, item.Tags);
    }
}
