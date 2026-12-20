#nullable enable
using System;
using System.IO;
using System.Linq;
using Xunit;
using StarMark.Core.Widgets;

namespace StarMark.Tests;

/// <summary>
/// 桌面组件存储测试点（DeskBox 式独立组件窗口的持久化契约，v3 多实例模型）：
/// 首次运行预置（P-66：只给时钟）与"删光后不再回来"的分界 / 实例集合与窗口配置持久化 /
/// 同类型可重复添加多个实例 / 待办·随记·入口增删与排序规范（按实例隔离）/
/// v1 单面板迁移（迁移为多个实例）/ 损坏文件容错 / 原子写入。
/// </summary>
public sealed class WidgetStorageTests : IDisposable
{
    private readonly string _path;

    public WidgetStorageTests()
    {
        _path = Path.Combine(Path.GetTempPath(), $"starmark_widgets_test_{Guid.NewGuid():N}.json");
    }

    public void Dispose() { try { File.Delete(_path); } catch { } }

    private WidgetStorage Store() => new(_path);

    /// <summary>
    /// 起点设为「文件已存在、实例为空」。首启会预置一个时钟（P-66），而多数持久化用例要的起点是
    /// "一位当前没有组件的老用户"，不是首启——直接调 <see cref="Store"/> 的 Load 会带上那只预置时钟，
    /// 断言就得去记一笔无关的偏移。显式铺空态，用例只测自己那件事。
    /// </summary>
    private void StartWithEmptyExistingConfig() => File.WriteAllText(_path, """{ "Version": 3, "Instances": [] }""");

    [Fact]
    public void FirstRun_SeedsOnlyTheClock_AndPersistsItSoIdentityIsStable()
    {
        Assert.False(File.Exists(_path));
        var data = Store().Load();
        Assert.Equal(3, data.Version);
        // P-66（用户裁决）：首启只预置时钟，其余靠新建入口 / 托盘发现。
        Assert.Equal(WidgetStorage.FirstRunKinds, data.Instances.Select(i => i.Kind));
        var clock = Assert.Single(data.Instances);
        Assert.Equal(WidgetStorage.DefaultWidth(WidgetKind.Clock), clock.Width);
        Assert.Equal(WidgetStorage.DefaultHeight(WidgetKind.Clock), clock.Height);
        // 预置必须当场落盘：实例 Id 是随机 Guid，不落则每次 Load 换一个，上层按 Id 管窗口会重复建窗。
        Assert.True(File.Exists(_path), "首启预置未落盘 ⇒ 实例身份每次 Load 都变");
        Assert.Equal(clock.Id, Store().Load().Instances.Single().Id);
        // 未保存过的组件取类型默认尺寸
        Assert.Equal(320, WidgetStorage.DefaultWidth(WidgetKind.QuickLaunch));
        Assert.Equal(460, WidgetStorage.DefaultHeight(WidgetKind.QuickLaunch));
    }

    [Fact]
    public void EmptyButExistingConfig_IsNotReseeded()
    {
        // 用户把组件全删光：文件在、实例为空。这不是首启——再预置就成了"删不掉的组件"。
        StartWithEmptyExistingConfig();
        var store = Store();
        var data = store.Load();
        Assert.Empty(data.Instances);
        store.Save(data);
        Assert.Empty(Store().Load().Instances);   // 存一圈回来仍然为空，Save 侧也不得补种
    }

    [Fact]
    public void Instances_RoundTrip()
    {
        StartWithEmptyExistingConfig();
        var store = Store();
        var data = store.Load();
        var clock = new WidgetInstanceConfig { Kind = WidgetKind.Clock, X = 480, Y = 260, Width = 260, Height = 180, Topmost = true };
        var quick = new WidgetInstanceConfig { Kind = WidgetKind.QuickLaunch };
        data.Instances.Add(clock);
        data.Instances.Add(quick);
        store.Save(data);

        var reloaded = store.Load();
        Assert.Equal(2, reloaded.Instances.Count);
        var clockReloaded = reloaded.Instances.First(i => i.Kind == WidgetKind.Clock);
        Assert.Equal(480, clockReloaded.X);
        Assert.True(clockReloaded.Topmost);
        Assert.Contains(reloaded.Instances, i => i.Kind == WidgetKind.QuickLaunch);
    }

    [Fact]
    public void Instance_PrivacyMode_DefaultsFalseAndRoundTrips()
    {
        var store = Store();
        // 全新实例默认 false（旧实例缺字段零迁移）
        var inst = new WidgetInstanceConfig { Kind = WidgetKind.Todo };
        Assert.False(inst.PrivacyMode);

        var data = store.Load();
        data.Instances.Add(inst);
        store.Save(data);

        var reloaded = store.Load().Instances[0];
        Assert.False(reloaded.PrivacyMode);

        // 开启隐私模式后落盘往返保持 true
        reloaded.PrivacyMode = true;
        var d2 = store.Load();
        d2.Instances[0].PrivacyMode = true;
        store.Save(d2);
        Assert.True(store.Load().Instances[0].PrivacyMode);
    }

    [Fact]
    public void Instances_AllowMultipleOfSameKind()
    {
        StartWithEmptyExistingConfig();
        var store = Store();
        var data = store.Load();
        data.Instances.Add(new WidgetInstanceConfig { Kind = WidgetKind.Todo });
        data.Instances.Add(new WidgetInstanceConfig { Kind = WidgetKind.Todo });
        data.Instances.Add(new WidgetInstanceConfig { Kind = WidgetKind.Clock });
        store.Save(data);

        var reloaded = store.Load();
        Assert.Equal(3, reloaded.Instances.Count);
        Assert.Equal(2, reloaded.Instances.Count(i => i.Kind == WidgetKind.Todo));
        Assert.Single(reloaded.Instances, i => i.Kind == WidgetKind.Clock);
    }

    [Fact]
    public void Todos_PersistSortedAndFiltered()
    {
        StartWithEmptyExistingConfig();
        var store = Store();
        var data = store.Load();
        var inst = new WidgetInstanceConfig { Kind = WidgetKind.Todo };
        inst.Todos.Add(new TodoItem { Id = 1, Text = "done old", Done = true, CreatedAt = 100 });
        inst.Todos.Add(new TodoItem { Id = 2, Text = "open new", CreatedAt = 300 });
        inst.Todos.Add(new TodoItem { Id = 3, Text = "done new", Done = true, CreatedAt = 200 });
        inst.Todos.Add(new TodoItem { Id = 4, Text = "   " }); // 空文本应被剔除
        data.Instances.Add(inst);
        store.Save(data);

        var reloaded = store.Load();
        var rt = reloaded.Instances[0].Todos;
        Assert.Equal(3, rt.Count);
        // 未完成在前（按时间倒序），已完成在后（按时间倒序）
        Assert.Equal("open new", rt[0].Text);
        Assert.Equal("done new", rt[1].Text);
        Assert.Equal("done old", rt[2].Text);
    }

    [Fact]
    public void Notes_PersistNewestFirst()
    {
        StartWithEmptyExistingConfig();
        var store = Store();
        var data = store.Load();
        var inst = new WidgetInstanceConfig { Kind = WidgetKind.QuickNote };
        inst.Notes.Add(new QuickNoteItem { Text = "第一条", CreatedAt = 100 });
        inst.Notes.Add(new QuickNoteItem { Text = "第二条", CreatedAt = 200 });
        data.Instances.Add(inst);
        store.Save(data);

        var reloaded = store.Load();
        Assert.Equal(2, reloaded.Instances[0].Notes.Count);
        Assert.Equal("第二条", reloaded.Instances[0].Notes[0].Text);
    }

    [Fact]
    public void Links_PersistNewestFirstAndDropInvalid()
    {
        StartWithEmptyExistingConfig();
        var store = Store();
        var data = store.Load();
        var inst = new WidgetInstanceConfig { Kind = WidgetKind.QuickLaunch };
        inst.Links.Add(new LinkItem { Title = "a", Uri = "https://a", CreatedAt = 100 });
        inst.Links.Add(new LinkItem { Title = "b", Uri = "https://b", CreatedAt = 200 });
        inst.Links.Add(new LinkItem { Title = "bad", Uri = "   " });
        data.Instances.Add(inst);
        store.Save(data);

        var reloaded = store.Load();
        var rl = reloaded.Instances[0].Links;
        Assert.Equal(2, rl.Count);
        Assert.Equal("https://b", rl[0].Uri);
    }

    [Fact]
    public void LegacyV1_ShowOnStartup_MigratesToTheFiveV1Kinds_AsInstances()
    {
        File.WriteAllText(_path, """
        {
          "Version": 1,
          "Config": { "X": 100, "Y": 200, "Width": 320, "Height": 620, "ShowOnStartup": true },
          "ShowOnStartup": true,
          "Todos": [],
          "Notes": []
        }
        """);
        var data = Store().Load();
        Assert.Equal(3, data.Version);
        // 迁移只认"v1 时代有什么"，不认 AllKinds。本断言原先写的是 AllKinds.Count ⇒ 它不但不拦，
        // 还会在每次新增组件时自动改口说"12 个窗口是对的"（护栏给时间炸弹盖章）。现在钉死成历史清单，
        // 并显式要求 AllKinds 是它的真超集：谁把 AllKinds 写回迁移里，这条立刻红。
        Assert.Equal(WidgetStorage.LegacyV1Kinds, data.Instances.Select(i => i.Kind));
        Assert.All(data.Instances, i => Assert.Contains(i.Kind, WidgetStorage.AllKinds));
        Assert.True(WidgetStorage.LegacyV1Kinds.Count < WidgetStorage.AllKinds.Count,
            "迁移清单必须是全量注册表的真子集，否则这条护栏退化成对拍（重言）拦不住任何东西。");
        // 旧面板位置迁移给快捷启动格实例
        Assert.Equal(100, data.Instances.First(i => i.Kind == WidgetKind.QuickLaunch).X);
        // 遗留字段已清空
        Assert.Null(data.LegacyShowOnStartup);
        Assert.Null(data.LegacyConfig);
    }

    [Fact]
    public void LegacyV1_ShowOnStartupInsideConfig_Migrates()
    {
        // 真实 v1 文件的开关嵌在 Config 内
        File.WriteAllText(_path, """
        {
          "Version": 1,
          "Config": { "X": 100, "Y": 200, "Width": 320, "Height": 620, "ShowOnStartup": true },
          "Todos": [],
          "Notes": []
        }
        """);
        var data = Store().Load();
        Assert.Equal(WidgetStorage.LegacyV1Kinds.Count, data.Instances.Count);
        Assert.Equal(100, data.Instances.First(i => i.Kind == WidgetKind.QuickLaunch).X);
    }

    [Fact]
    public void LegacyV1_ShowOnStartupFalse_StaysEmpty()
    {
        File.WriteAllText(_path, """
        {
          "Version": 1,
          "Config": { "X": 1, "Y": 2, "Width": 320, "Height": 620 },
          "ShowOnStartup": false,
          "Todos": [],
          "Notes": []
        }
        """);
        var data = Store().Load();
        Assert.Empty(data.Instances);
    }

    [Fact]
    public void CorruptedFile_FallsBackToDefaults()
    {
        File.WriteAllText(_path, "{ not valid json !!!");
        var data = Store().Load();
        Assert.Empty(data.Instances);
        Assert.Equal(3, data.Version);
    }

    [Fact]
    public void Save_IsAtomic_LeavesNoTempFile()
    {
        var store = Store();
        store.Save(store.Load());
        store.Save(store.Load()); // 覆盖已有文件
        Assert.True(File.Exists(_path));
        Assert.False(File.Exists(_path + ".tmp"));
    }

    // ── D5：布局需保存每实例自定义配置；应用时"未修改"者跟随当前主题、"已改"者还原自身外观 ──

    [Fact]
    public void Layout_Entry_PersistsPerWidgetAppearanceOverride()
    {
        var store = Store();
        var layout = new WidgetLayout
        {
            Name = "工作",
            Entries =
            {
                // 已改过外观的组件：材质 + 背景色 + 文本缩放
                new WidgetLayoutEntry
                {
                    Kind = WidgetKind.Clock, Index = 0,
                    X = 100, Y = 120, Width = 260, Height = 180,
                    Appearance = new WidgetAppearanceOverride
                    {
                        Backdrop = StarMark.Abstractions.WidgetBackdropKind.Solid,
                        BackgroundColor = "#FFEFEFEF",
                        TextScale = 1.2,
                    },
                },
                // 未改过的组件：Appearance 保持 null → 应用时跟随当前全局主题
                new WidgetLayoutEntry
                {
                    Kind = WidgetKind.Todo, Index = 0,
                    X = 400, Y = 120, Width = 300, Height = 400,
                },
            },
        };
        store.SaveLayout(layout);

        var reloaded = store.FindLayout(layout.Id);
        Assert.NotNull(reloaded);
        Assert.Equal(2, reloaded!.Entries.Count);

        var modified = reloaded.Entries.First(e => e.Kind == WidgetKind.Clock);
        Assert.NotNull(modified.Appearance);
        Assert.Equal(StarMark.Abstractions.WidgetBackdropKind.Solid, modified.Appearance!.Backdrop);
        Assert.Equal("#FFEFEFEF", modified.Appearance.BackgroundColor);
        Assert.Equal(1.2, modified.Appearance.TextScale!.Value, 3);

        var unmodified = reloaded.Entries.First(e => e.Kind == WidgetKind.Todo);
        Assert.Null(unmodified.Appearance);
    }

    // ── #52：布局 = 纯模板（位置 + 尺寸 + 置顶 + 每组件外观配置），结构上绝不承载条目/待办/随记/入口数据 ──

    [Fact]
    public void Layout_Template_CarriesConfig_ButNeverItemData()
    {
        // 回归护栏：将来若有人往 WidgetLayoutEntry 塞条目/筛选字段，本用例即失败。
        // 数据快照属 #53「保存当前布局与数据」，不得混进纯模板。
        var layout = new WidgetLayout
        {
            Name = "模板",
            Entries =
            {
                new WidgetLayoutEntry
                {
                    Kind = WidgetKind.TagGrid, Index = 0,
                    X = 50, Y = 60, Width = 240, Height = 320, Topmost = true,
                    Appearance = new WidgetAppearanceOverride
                    {
                        Backdrop = StarMark.Abstractions.WidgetBackdropKind.Mica,
                    },
                },
            },
        };

        var json = System.Text.Json.JsonSerializer.Serialize(layout);

        // 布局与外观配置在场
        Assert.Contains("\"X\":50", json);
        Assert.Contains("\"Y\":60", json);
        Assert.Contains("\"Topmost\":true", json);
        Assert.Contains("Backdrop", json);

        // 条目数据 / 筛选配置绝不在场
        foreach (var forbidden in new[]
                 { "Todos", "Notes", "Links", "SourceId", "GridTag", "ItemKey", "PrivacyMode", "ChromeMode" })
            Assert.DoesNotContain(forbidden, json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Save_WhenTargetLockedAtMoveTime_DoesNotThrow_AndLeavesNoTemp()
    {
        // 非降级态下（本次 Store 的 Load 未触发降级），Save 的写入/搬移若因目标被独占而失败
        // （OneDrive 同步 / 杀软实时扫描短暂锁定 widgets.json），必须被吞掉不外抛——
        // 它经 WidgetManager.OnUiAsync 在 UI 线程同步内联执行，抛出会直接闪退整个应用。
        // 用 FileShare.None 独占句柄锁住 _path：WriteAllText(.tmp) 成功、File.Move→_path 必抛 IOException。
        StartWithEmptyExistingConfig();
        var store = Store();
        var data = store.Load();                                   // 空态、degraded=false
        data.Instances.Add(new WidgetInstanceConfig { Kind = WidgetKind.Clock });
        using var hold = new FileStream(_path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

        var ex = Record.Exception(() => store.Save(data));         // 关键：Save 不得抛出
        Assert.Null(ex);
        Assert.False(File.Exists(_path + ".tmp"));                 // 失败路径应清理临时文件，不留残渣
    }

    [Fact]
    public void TransientLockAtLoad_BlocksSubsequentSaveFromWipingDiskData()
    {
        // 真实数据丢失场景（R10#1）：widgets.json 已存在且合法，但某一刻被 OneDrive/杀软独占锁定。
        // Load 因 IOException 读不到 → 旧实现吞异常返回空、随后的 Save 会用**空数据覆盖真实配置**，全量组件被抹掉。
        // 修复：读到失败进入降级态 → Save 拒绝落盘（改动丢失远好于全量清空）；某次成功 Load 会自动复位、恢复写入。
        StartWithEmptyExistingConfig();
        var seeded = Store();
        var seed = seeded.Load();
        seed.Instances.Add(new WidgetInstanceConfig { Kind = WidgetKind.Clock, X = 777 });
        seeded.Save(seed);
        var originalText = File.ReadAllText(_path);
        Assert.Contains("777", originalText);

        // 模拟"读到空 → 就地改动 → 保存"的同一实例链路（如 AppendSnapshot：Load()→mutate→Save(data)）。
        var store = Store();
        using (var hold = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var degraded = store.Load();                            // 读到被占用 → 降级、返回空
            Assert.Empty(degraded.Instances);
        }                                                           // 释放锁；store 仍停留在降级态（未再成功 Load）

        var wipingData = WidgetStorage.Normalize(null);            // 相当于那次降级读到的空数据
        var ex = Record.Exception(() => store.Save(wipingData));
        Assert.Null(ex);
        Assert.Equal(originalText, File.ReadAllText(_path));       // 磁盘原样保留，未被空数据抹掉

        // 成功 Load 复位后，同一实例的 Save 应恢复正常落盘（证明拒绝只是临时保护、不是永久锁死）。
        var healed = store.Load();
        Assert.Single(healed.Instances);
        healed.Instances[0].X = 999;
        store.Save(healed);
        Assert.Contains("999", File.ReadAllText(_path));           // 写入已恢复
    }

    // ── AQ-1：instances 数组含显式 null 元素不得把整份组件持久化反向锁死 ──

    [Fact]
    public void Normalize_DropsNullInstanceElements()
    {
        // 兄弟集合（Todos/Notes/Links、Layouts/Snapshots）都滤 null，唯独实例数组的元素没滤。
        // 旧实现在 foreach 里对 null 元素取 inst.Todos 抛 NRE。
        var data = WidgetStorage.Normalize(null);
        data.Instances.Add(null!);
        data.Instances.Add(new WidgetInstanceConfig { Kind = WidgetKind.Todo });

        var ex = Record.Exception(() => WidgetStorage.Normalize(data));
        Assert.Null(ex);                    // 旧实现此处 NRE
        Assert.Single(data.Instances);      // null 元素被剔除，合法实例保留
        Assert.NotNull(data.Instances[0]);
    }

    [Fact]
    public void NullInstanceElement_LoadDoesNotThrow_AndKeepsPersistenceUsable()
    {
        // 端到端：坏写入/手改/OneDrive 截断让 widgets.json 的 instances 含显式 null。
        // 旧实现 NRE 落在 Load 的 try 内、被 catch-all 当作「临时占用」→ _loadDegraded 永久置位，
        // 后续每次 Save 被静默跳过（持久化整体锁死），且每次 Load 恒返回空。
        File.WriteAllText(_path, """{ "Version": 3, "Instances": [ null ] }""");
        var store = Store();

        var data = store.Load();                                    // 不得抛
        Assert.Empty(data.Instances);                              // null 被剔除，且未误入降级态

        data.Instances.Add(new WidgetInstanceConfig { Kind = WidgetKind.Clock, X = 999 });
        store.Save(data);                                           // 若降级位被误置，这里会被跳过
        Assert.Contains("999", File.ReadAllText(_path));            // 证明持久化仍可用
    }

    // ── DO：v2→v3 全局内容路由（:456-458）+ 非 QuickLaunch 类型的 WindowConfig 真实几何路由（:444-448 `? w` 真臂）──
    //     既有 v1 迁移测的 Todos/Notes 恒为 []，路由臂虽被进入却从未校验输出值——
    //     把 inst.Todos 误接成 data.Notes（灌进错误实例）当前全测无感；v1 仅给 QuickLaunch 塞 WindowConfig，
    //     非 QuickLaunch 类型取到真实 cfg 的那条 `? w` 真臂也从未走过（v1 里其余类型一律走 `new WidgetConfig()` 默认）。

    [Fact]
    public void LegacyV2_GlobalContent_RoutesToMatchingInstanceAndClearsLegacy()
    {
        // 模拟一位停在 v2 的用户升级：Enabled（整数枚举）+ 仅 Todo 有真实 WindowConfig + 全局 Todos/Notes/Links 各非空。
        // 期望：每类全局内容只归并进「同类型首个实例」，其余实例各留空（互不覆盖）；Todo 拿到迁移的真实几何。
        File.WriteAllText(_path, """
        {
          "Version": 2,
          "Enabled": [1, 2, 0],
          "WindowConfigs": { "Todo": { "X": 50, "Y": 60, "Width": 320, "Height": 480, "Topmost": true } },
          "Todos": [ { "Text": "买牛奶", "Done": false, "CreatedAt": 100 } ],
          "Notes": [ { "Text": "随记甲", "CreatedAt": 200 } ],
          "Links": [ { "Title": "GH", "Uri": "https://gh", "CreatedAt": 300 } ]
        }
        """);
        var data = Store().Load();

        Assert.Equal(3, data.Version);
        Assert.Equal(3, data.Instances.Count);

        var todo = data.Instances.First(i => i.Kind == WidgetKind.Todo);
        Assert.Equal("买牛奶", Assert.Single(todo.Todos).Text);     // 全局 Todos → Todo 实例
        Assert.Empty(todo.Notes);                                   // 未误收 Notes
        Assert.Empty(todo.Links);
        Assert.Equal(50, todo.X);                                   // WindowConfigs["Todo"] 真实几何迁移（非 QuickLaunch 的 `? w` 真臂）
        Assert.Equal(480, todo.Height);
        Assert.True(todo.Topmost);

        var note = data.Instances.First(i => i.Kind == WidgetKind.QuickNote);
        Assert.Equal("随记甲", Assert.Single(note.Notes).Text);     // 全局 Notes → QuickNote 实例，非 Todo
        Assert.Empty(note.Todos);
        Assert.Equal(120, note.X);                                  // 无 WindowConfig → new WidgetConfig() 默认回退

        var link = data.Instances.First(i => i.Kind == WidgetKind.QuickLaunch);
        Assert.Equal("https://gh", Assert.Single(link.Links).Uri);  // 全局 Links → QuickLaunch 实例
        Assert.Empty(link.Todos);
        Assert.Empty(link.Notes);

        // 迁移后 v2 遗留全局字段清空、不再落盘
        Assert.Null(data.Enabled);
        Assert.Null(data.WindowConfigs);
        Assert.Null(data.Todos);
        Assert.Null(data.Notes);
        Assert.Null(data.Links);
    }

    // ── P-16：四个 CRUD 封装按实情报数——降级闩/写盘失败下不再拿 null/true 冒充成功 ──
    // 旧实现四条出口恒报成功：SaveLayout/AppendSnapshot 吞掉 Save 的 false 照样交回「已存好的对象」，
    // Delete* 删完缓存就 return true——盘上一字未动，重启后一切照旧；上层据此报「已保存/已删除」全是谎报。

    [Fact]
    public void SaveLayout_UnderDegradedLatch_ReturnsNull_NotAFakeName()
    {
        // FileShare.None 独占：Load 读不到 → 降级 → Save 被拒。旧实现仍交回 "工作" 冒充已保存。
        StartWithEmptyExistingConfig();
        var store = Store();
        string? fake;
        using (var hold = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Empty(store.GetLayouts());                       // 读到被占用 → 降级、返回空
            fake = store.SaveLayout(new WidgetLayout
            {
                Name = "工作",
                Entries = { new WidgetLayoutEntry { Kind = WidgetKind.Clock, X = 1, Y = 2, Width = 3, Height = 4 } },
            });
        }
        Assert.Null(fake);                                          // 没写进磁盘就不许说存成了
        // 盘上确实没有：另起一颗新 Store 直读磁盘——旧实例的缓存指着自己刚 mutate 过的对象，
        // 照它读就是假「已存」；中文键名也会被 JSON 转义成 \uXXXX，⛔ 拿裸文本 Contains 断言。
        Assert.Empty(Store().GetLayouts());
    }

    [Fact]
    public void AppendSnapshot_UnderDegradedLatch_ReturnsNull_NotAFakeSnapshot()
    {
        StartWithEmptyExistingConfig();
        var store = Store();
        WidgetSnapshot? fake;
        using (var hold = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Empty(store.GetSnapshots());                     // 读到被占用 → 降级、返回空
            fake = store.AppendSnapshot(new WidgetSnapshot { Name = "上线前", CreatedAt = 1 });
        }
        Assert.Null(fake);
        Assert.Empty(Store().GetSnapshots());                       // 新实例直读磁盘，盘上确实没有
    }

    [Fact]
    public void DeleteLayout_WhenWriteFails_ReturnsFalse_AndDiskKeepsIt()
    {
        // FileShare.Read：Load 读得到（非降级）、Save 的搬移必失败——模拟 OneDrive/杀软短锁 widgets.json。
        // 旧实现删完缓存 return true，用户看着「已删除」，重启后布局原样回来。
        StartWithEmptyExistingConfig();
        var seeder = Store();
        var layout = new WidgetLayout
        {
            Name = "要删的",
            Entries = { new WidgetLayoutEntry { Kind = WidgetKind.Clock, X = 1, Y = 2, Width = 3, Height = 4 } },
        };
        Assert.Equal("要删的", seeder.SaveLayout(layout));          // 种子落盘
        Assert.Single(seeder.GetLayouts());

        var store = Store();
        using (var hold = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.False(store.DeleteLayout(layout.Id));            // 旧实现恒 true
        }
        // 盘上还在＝重启后它会回来。⛔ 读 store 自己：Save 失败时缓存仍指内存里那份「已删」对象。
        Assert.Equal(layout.Id, Assert.Single(Store().GetLayouts()).Id);
        Assert.False(File.Exists(_path + ".tmp"));                  // 失败路径不留残渣
    }

    [Fact]
    public void DeleteSnapshot_WhenWriteFails_ReturnsFalse_AndDiskKeepsIt()
    {
        StartWithEmptyExistingConfig();
        var seeder = Store();
        var snap = new WidgetSnapshot { Name = "回不去的点", CreatedAt = 1 };
        Assert.NotNull(seeder.AppendSnapshot(snap));                // 种子落盘
        Assert.Single(seeder.GetSnapshots());

        var store = Store();
        using (var hold = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.False(store.DeleteSnapshot(snap.Id));            // 旧实现恒 true
        }
        Assert.Equal(snap.Id, Assert.Single(Store().GetSnapshots()).Id);
        Assert.False(File.Exists(_path + ".tmp"));                  // 失败路径不留残渣
    }

    [Fact]
    public void Normalize_DropsNullElementsFromInstanceNestedLists()
    {
        var parsed = System.Text.Json.JsonSerializer.Deserialize<WidgetStoreData>(
            """{"Version":3,"Instances":[{"Kind":0,"CalcHistory":[null],"WorldClockZones":[null],"Countdowns":[null],"Alarms":[null]}]}""")!;

        var inst = Assert.Single(WidgetStorage.Normalize(parsed).Instances);

        Assert.Empty(inst.CalcHistory!);
        Assert.Empty(inst.WorldClockZones!);
        Assert.Empty(inst.Countdowns!);
        Assert.Empty(inst.Alarms!);
    }

    [Fact]
    public void Normalize_FillsBlankAndDeduplicatesInstanceIds()
    {
        var parsed = System.Text.Json.JsonSerializer.Deserialize<WidgetStoreData>(
            """{"Version":3,"Instances":[{"Id":null,"Kind":3},{"Id":"same","Kind":0},{"Id":"same","Kind":1}]}""")!;

        var result = WidgetStorage.Normalize(parsed);

        Assert.Equal(3, result.Instances.Count);
        Assert.All(result.Instances, i => Assert.False(string.IsNullOrWhiteSpace(i.Id)));
        Assert.Equal(3, result.Instances.Select(i => i.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(result.Instances, i => i.Id == "same");
    }
}

