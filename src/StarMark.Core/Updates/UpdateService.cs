#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Abstractions.Updates;

namespace StarMark.Core.Updates;

/// <summary>
/// 检查更新要留下的那几格状态（宿主是设置页那份档；接口放 Core 好让服务能被逐字测试）。
/// <para>
/// <b>读一次、算完、整批写一次</b>（<see cref="Write"/>）：这几格说的是同一件事——"上次查的结果"。
/// 一格一次写盘就是"改了 A 没改 B"这类半套状态的来源（同一族：自动备份的开关与间隔一次落盘、
/// 设置页整档保存收敛 P-43）。
/// </para>
/// <para>
/// <b>结局存的是名字而不是序号</b>（见 <see cref="UpdateVerdict"/> 的宿主）：枚举顺序哪天动了，
/// 旧档里的数字会被解释成另一个结局，而"上次检查说的是什么"一旦串味，用户看到的是一句没发生过的事
/// （ItemType 那批立过的规矩）。
/// </para>
/// </summary>
public interface IUpdateStateStore
{
    /// <summary>当前状态（从没检查过时各格都是 null）。</summary>
    UpdateState Read();

    /// <summary>整批写回。</summary>
    void Write(UpdateState state);
}

/// <param name="AutoCheckEnabled">自动检查的总开关（关掉之后程序永不自己上网问）。</param>
/// <param name="LastProbeUtc">上一次"真的拿到对方答复"的时刻；null＝从没问过。
/// 离线／超时<b>不更新它</b>，所以一联网就会自己补问，不需要人动手。</param>
/// <param name="LastVerdict">上一次的结局（null＝从没检查过）。界面打开时照着它说话，不为此发请求。</param>
/// <param name="LastRemoteTag">上一次问到的远端标签（配合上一格拼出那句话）。</param>
/// <param name="AnnouncedTag">已经为哪一版出过声。<b>只记标签、不记时间</b>：记住的是"这一版通知过了"。</param>
/// <param name="LastPublishedUtc">上一次问到的那一版<b>是什么时候发布的</b>（批次 VZ）。
/// <para>它与 <see cref="LastRemoteTag"/> <b>同生同死</b>（同一次写入、同一个"counts as probed"条件）：
/// 单独存一个时刻没有意义，它的用处只在"给这一版的清单定一个参照"，而那件事必须与标签配成一对才成立。</para>
/// <para>它进档而 <see cref="UpdateReport.Notes"/> 不进档，不是双标：这是一个<b>固定宽度的瞬间</b>，
/// 不会冒充别的东西、也不会随时间变得不真实（"这一版发布于那天"永远为真）；
/// 而一段外部自由文本会在下一版发布后继续冒充"这一版的说明"。</para></param>
/// <param name="ShowChangelogEnabled">更新完成后要不要把"这一版改了什么"摆到他眼前（片280，默认开）。
/// <para>它只管"弹不弹"，<b>记账不停</b>：<see cref="LastRunVersion"/> 在它关着时照盖——
/// 否则他哪天把开关打开，收到的是一张迟到好几版的卡，而正文说的早已不是他刚装的那一版。</para></param>
/// <param name="LastRunVersion">上一场跑的是哪一版（片280）。它是"这次启动是不是刚更新过"那条比对的基线：
/// 与本机版本不同 ⇒ 更新过了。<b>只记本机事实</b>，与上面几格同一条边界——不记任何远端给的文本；
/// 它也不是"设置"：值由程序在每一场收尾时盖章（值不同才写），人不编辑它。</param>
public sealed record UpdateState(
    bool AutoCheckEnabled,
    DateTimeOffset? LastProbeUtc = null,
    UpdateVerdict? LastVerdict = null,
    string? LastRemoteTag = null,
    string? AnnouncedTag = null,
    DateTimeOffset? LastPublishedUtc = null,
    bool ShowChangelogEnabled = true,
    string? LastRunVersion = null);

/// <summary>
/// 一次检查的完整答复。<see cref="Text"/> 是给界面与日志用的那一句（出自 <see cref="UpdatePolicy.Describe"/>），
/// <see cref="PageUrl"/> 是界面那颗「打开下载页」要用的地址——<b>由 Core 按配置里的仓库拼出来</b>，
/// 不是远端回的那条 <c>html_url</c>（理由见 <see cref="UpdatePolicy.ReleasePageUrl"/>）。
/// </summary>
/// <param name="Notes">这一版说明的<b>可读文本</b>（已过 <see cref="ReleaseNotes.Clean"/>）。
/// <para>两种 null 都要分得清：<b>不是"有新版"那一格就没有</b>（在"已经最新"那一格摊开下一版的改动，
/// 读的人会以为那些改动已经在自己机器上），而"有新版但对方没写说明"也是 null——后者界面要收起那一格，
/// 不能摆一个点开是空的折叠区。</para>
/// <para><b>它只活在这一次答复里，绝不进设置档</b>（<see cref="UpdateState"/> 没有对应那一格）：
/// 一段外部服务器说了算、长度不定的自由文本一旦落盘，就会被自动备份与同步一起带走，
/// 并且在新版发布之后继续冒充"这一版的说明"。代价是重启程序后这一格空着——那是可以接受的，
/// 因为重新问一次的出口就在同一张卡上（「立即检查」）。有闸门钉着这条边界。</param>
/// <param name="PublishedUtc">问到的那一版<b>是什么时候发布的</b>（null＝对方没给，或这是从档里重算的那一份里没有）。
/// 它存在的理由只有一个：装的那一刻要把清单上的生成时间与它比一下（<see cref="ManifestFreshness"/>）。
/// 与 <see cref="Notes"/> 不同，这一格<b>会</b>进设置档——它必须与那个标签配成一对才作数（见 <see cref="UpdateState.LastPublishedUtc"/>）。</param>
public sealed record UpdateReport(
    UpdateVerdict Verdict, string? RemoteTag, string PageUrl,
    DateTimeOffset CheckedUtc, bool Announced, LocMessage Text, string? Notes = null,
    DateTimeOffset? PublishedUtc = null);

/// <summary>
/// 更新完成之后的那张说明卡（片280）。
/// <para><see cref="Body"/> 由 <b>Core 组好</b>——三路各有各的出处：问到且远端最新就是本机这一版 ⇒
/// 收敛过的说明正文（套 <c>common.rawValue</c> 那道数据门，机器文本照原样交）；问到但对方没写 ⇒
/// 表里那句 <c>upd.changelog.noNotes</c>；没问到（离线／又出了更新的版）⇒ <c>upd.changelog.fetchMissed</c>。
/// 调度那一层只递不动：它再拼一次就有了第二份正文出处（<see cref="ReleaseNotes"/> 只此一家的口径）。</para>
/// <para><see cref="PageUrl"/> 与 <see cref="UpdateReport.PageUrl"/> 同一条边界：
/// 本程序按配置里的仓库拼，远端回的连接串一个字节都不参与。</para>
/// </summary>
/// <param name="VersionText">本机现在跑的这一版（"已更新到 {0}"的那个 {0}）。</param>
public sealed record PostUpdateChangelog(string VersionText, LocMessage Body, string PageUrl);

/// <summary>
/// 检查更新的编排：<b>问 → 判 → 记 → （只在必要时）出声</b>（批次 UE）。
/// <para>
/// 三条设计上的取舍都写在这儿，免得下次被"顺手优化"掉：
/// ① <b>只读，不下载不替换</b>。这条线唯一往磁盘上写的东西是上面那几格状态；
///    "就地装新版"要覆盖正在运行的程序目录，前置条件（发布管线＋资产哈希）都还没落地，
///    已登记在 <c>docs/待决策事项.md</c>。
/// ② <b>同一时刻只允许一发在飞</b>（<see cref="CheckAsync"/> 复用未完成的那次）。
///    没有这条，连点"现在检查"会并发好几个请求——匿名配额每小时 60 次，
///    自己就能把自己打到 <see cref="UpdateVerdict.RateLimited"/>，然后用户看到的是"这功能老失败"。
/// ③ <b>失败不静默也不吵</b>：结局一律写进状态（设置页那张卡看得见、说得清原因），
///    但只有"确实有新版且这一版还没提醒过"才弹右下角的卡。
/// </para>
/// </summary>
public sealed class UpdateService
{
    private readonly IReleaseSource _source;
    private readonly IUpdateStateStore _state;
    private readonly Func<string?> _localVersion;
    private readonly Func<string?> _environment;
    private readonly Clock _now;

    private Task<UpdateReport>? _inFlight;
    private readonly object _gate = new();

    /// <summary>
    /// 状态档那一把"读→算→写"的整段锁（片280）。检查那一发、两颗开关、收尾盖章四路都会改<b>同一份档</b>，
    /// 各改各的就会把对方刚写的那格盖掉——半套状态（"改了 A 丢了 B"）是这条线上最隐蔽的坏法，
    /// 而它只在两条线真正并发之后才出现。锁内不放 await。
    /// </summary>
    private readonly object _stateGate = new();

    /// <summary>取当前时刻的缝（测试里给固定值；默认走 UTC 系统时钟）。</summary>
    public delegate DateTimeOffset Clock();

    public UpdateService(IReleaseSource source, IUpdateStateStore state,
        Func<string?>? localVersion = null, Func<string?>? environment = null, Clock? now = null)
    {
        _source = source;
        _state = state;
        _localVersion = localVersion ?? (() =>
            AppVersion.TryReadLocal(out var v) ? AppVersion.Describe(v) : null);
        _environment = environment ?? (() => Environment.GetEnvironmentVariable(UpdatePolicy.RepositoryEnvironmentVariable));
        _now = now ?? (() => DateTimeOffset.UtcNow);
    }

    /// <summary>
    /// 自动检查开关。设置页按一下就当场生效：开着＝下一次到点就查（不必重启），
    /// 关掉＝从此一次网也不上（"看着关了其实还在问"是最难发现的不诚实）。
    /// </summary>
    public bool AutoCheckEnabled
    {
        get => _state.Read().AutoCheckEnabled;
        set
        {
            lock (_stateGate)
            {
                var current = _state.Read();
                _state.Write(current with { AutoCheckEnabled = value });
            }
        }
    }

    /// <summary>
    /// 「更新完成后弹说明卡」那颗开关（片280）。默认开：这张卡说的是他<b>刚拿到手</b>的东西，
    /// 与"有新版"那种打断不同；关掉＝从此更新完安安静静，但记账（<see cref="UpdateState.LastRunVersion"/>）照走。
    /// </summary>
    public bool ShowChangelogEnabled
    {
        get => _state.Read().ShowChangelogEnabled;
        set
        {
            lock (_stateGate)
            {
                var current = _state.Read();
                _state.Write(current with { ShowChangelogEnabled = value });
            }
        }
    }

    /// <summary>
    /// 上次留下的那条答复（只为界面显示；<b>不联网</b>——打开设置页不该顺手发一个请求）。
    /// <para>这一份是从档里重算的，所以 <see cref="UpdateReport.Notes"/> 必然是 null：正文不落盘。
    /// 界面那一格"这一版的更新说明"因此只在真的问过一次的会话里出现。</para>
    /// </summary>
    public UpdateReport? LastReport()
    {
        var stored = _state.Read();
        if (stored.LastVerdict is not { } verdict) return null;
        var release = stored.LastRemoteTag is { Length: > 0 } tag
            ? new RemoteRelease(tag, null, false, stored.LastPublishedUtc) : null;
        // 这一份没有 Notes 那一格可填：正文不落盘，档里也没有它（见 UpdateReport.Notes）。
        // 发布时刻<b>有</b>：它跟标签是一对，装的那一步要靠它判清单的年纪。
        return new UpdateReport(verdict, stored.LastRemoteTag, PageUrl(stored.LastRemoteTag),
            stored.LastProbeUtc ?? DateTimeOffset.MinValue, Announced: false,
            UpdatePolicy.Describe(verdict, release, LocalText()),
            PublishedUtc: stored.LastPublishedUtc);
    }

    /// <summary>发布页地址：只认配置里那个仓库，远端回的连接串一个字节都不参与（见 <see cref="UpdatePolicy.ReleasePageUrl"/>）。</summary>
    public string PageUrl(string? remoteTag)
        => UpdatePolicy.ReleasePageUrl(UpdatePolicy.RepositoryOf(_environment()), remoteTag);

    /// <summary>到点且开关开着才问一次；回来是 null 表示"这次不该问"（不是失败）。</summary>
    public async Task<UpdateReport?> TryAutoProbeAsync(CancellationToken ct = default)
    {
        var stored = _state.Read();
        if (!UpdatePolicy.ShouldAutoProbe(stored.AutoCheckEnabled, stored.LastProbeUtc, _now())) return null;
        return await CheckAsync(manual: false, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// 问一次并把结果记下。<paramref name="manual"/>＝他点了"现在检查"：
    /// 手动检查<b>绕过节奏</b>（他要立刻知道答案），但仍照样只在"有新版"时弹卡——
    /// 手动那一发他自己已经在看了，再弹一张卡是叠噪。
    /// </summary>
    public Task<UpdateReport> CheckAsync(bool manual, CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (_inFlight is { } running && !running.IsCompleted) return running;
            _inFlight = RunAsync(manual, ct);
            return _inFlight;
        }
    }

    private async Task<UpdateReport> RunAsync(bool manual, CancellationToken ct)
    {
        var local = LocalText();
        var repository = UpdatePolicy.RepositoryOf(_environment());
        ReleaseProbeResult probe;
        try
        {
            probe = await _source.ProbeAsync(repository, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // 取消不是"检查失败"：不写状态、不出声，原样交回（P-55 那条"取消不许被兜底吞掉"同一口径）
            throw;
        }
        catch (Exception ex)
        {
            // 抓取器本该自己分类；真漏出来的一种按"连不上"处理并写下类型——
            // 静默当成失败会让下一次又是同一句话，而这里要的是"说得出为什么没查到"。
            StarLog.Warn($"[更新] 检查异常（按连不上处理）：{ex.GetType().Name} {ex.Message}");
            probe = new ReleaseProbeResult(ReleaseProbeStatus.NotReachable, null, ex.GetType().Name);
        }

        var verdict = UpdatePolicy.Classify(probe, local);
        var now = _now();
        var release = probe.Release;
        bool showCard;
        // 状态那一段"读→算→写"整段占着 _stateGate：检查、两颗开关、收尾盖章改的是同一份档，
        // 各改各的会把对方刚写的那格盖掉（半套状态，见 _stateGate 那段理由）。
        lock (_stateGate)
        {
            var stored = _state.Read();

            // 这一版值不值得"告诉他"（第一次见到这个标签的新版）。
            var tells = UpdatePolicy.ShouldAnnounce(verdict, release?.Tag, stored.AnnouncedTag);
            // 弹卡只给自动那一发：手动那一发他正盯着屏幕，结果已经在他点的那下里了，再弹一张是叠噪。
            showCard = tells && !manual;
            // 但两种都算"已经告诉他了"，一起把标签记下来——否则手动查完 1.1.0，第二天开机还会为同一版弹一次卡。
            var recordAnnounced = tells && release is not null;

            // 「问过」这件事只在真的拿到对方答复时才记（见 UpdatePolicy.CountsAsProbed 那段理由）
            var updated = stored with
            {
                LastProbeUtc = UpdatePolicy.CountsAsProbed(verdict) ? now : stored.LastProbeUtc,
                LastVerdict = UpdatePolicy.CountsAsProbed(verdict) ? verdict : stored.LastVerdict,
                LastRemoteTag = UpdatePolicy.CountsAsProbed(verdict) ? release?.Tag : stored.LastRemoteTag,
                // 与标签同一条件写入：只留一个的话就会出现"标签是新的、发布时刻是旧的"那种配对错误，
                // 而那个错恰好会喂给清单新鲜度那道算术一个假参照。
                LastPublishedUtc = UpdatePolicy.CountsAsProbed(verdict) ? release?.PublishedUtc : stored.LastPublishedUtc,
                AnnouncedTag = recordAnnounced ? release!.Tag : stored.AnnouncedTag,
            };
            _state.Write(updated);
        }

        var text = UpdatePolicy.Describe(verdict, release, local);
        // 说明文字只有"确实有一版更新"这一格才给：在"已经最新"那一格摊开这一版的改动，
        // 读的人会以为那些改动已经在自己机器上了（与那颗下载按钮同一判据，不在两处各判一次）。
        var notes = UpdatePolicy.HasDownloadableRelease(verdict) ? ReleaseNotes.Clean(release?.Body) : null;
        StarLog.Info($"[更新] {verdict}：{text}（问的仓库 {repository}，本机 {local ?? AppVersion.Unknown}"
            + (release is null ? "" : $"，远端 {release.Tag}")
            + (probe.Detail is null ? "" : $"，对方补话：{probe.Detail}") + "）");
        return new UpdateReport(verdict, release?.Tag, UpdatePolicy.ReleasePageUrl(repository, release?.Tag),
            now, showCard, text, notes, release?.PublishedUtc);
    }

    private string? LocalText()
        => AppVersion.TryParse(_localVersion(), out var v) ? AppVersion.Describe(v) : null;

    /// <summary>
    /// 更新完成之后的那张说明卡（片280）：上一场记下的版本与这一场不同 ⇒ 这次启动是"刚更新过"，
    /// 把这一版改了什么摆到他眼前；取不到正文时<b>卡照出、链接照给</b>——"没拿到说明"与"没更新"是两件事。
    /// <para>无论走不走得下去，<b>这一场的版本号都要盖章</b>（<c>finally</c>）：章是下一次比对的基线，
    /// 漏盖的下场是每一场启动都被当成"刚更新过"，那是这条功能唯一会烦人的形状。
    /// 开关关着也照盖——关的是"弹"，不是"记账"（见 <see cref="UpdateState.ShowChangelogEnabled"/>）。</para>
    /// <para>本机版本读不到时直接回 null、不盖章：无从判"这一场是不是更新过"，也就无从盖起。</para>
    /// </summary>
    public async Task<PostUpdateChangelog?> ChangelogAfterUpdateAsync(CancellationToken ct = default)
    {
        var local = LocalText();
        if (local is null) return null;
        var canceled = false;
        try
        {
            var stored = _state.Read();
            if (!UpdatePolicy.ShouldShowChangelog(stored.ShowChangelogEnabled, stored.LastRunVersion, local))
                return null;

            var repository = UpdatePolicy.RepositoryOf(_environment());
            ReleaseProbeResult probe;
            try
            {
                probe = await _source.ProbeAsync(repository, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // 取消不是"没拿到"：原样交回，不许被兜底吞掉（P-55 那条口径）
                throw;
            }
            catch (Exception ex)
            {
                StarLog.Warn($"[更新] 更新后取说明异常（按没拿到处理）：{ex.GetType().Name} {ex.Message}");
                probe = new ReleaseProbeResult(ReleaseProbeStatus.NotReachable, null, ex.GetType().Name);
            }

            // 版本匹配守卫：远端最新＝本机这一版，正文说的才是"这一版"；远端又往前走了（或没问到），
            // 拿到的正文说的就是别的版——冒充比空着更糟（UpdateReport.Notes 那条理由的同一面）。
            if (probe.Release is { } release
                && AppVersion.TryParse(release.Tag, out var remote)
                && AppVersion.TryParse(local, out var current)
                && AppVersion.Compare(remote, current) == 0)
            {
                var cleaned = ReleaseNotes.Clean(release.Body);
                return new PostUpdateChangelog(local,
                    cleaned is { } notes ? LocMessage.Of("common.rawValue", notes)
                        : LocMessage.Of("upd.changelog.noNotes"),
                    UpdatePolicy.ReleasePageUrl(repository, release.Tag));
            }

            StarLog.Info($"[更新] 没拿到这一版（{local}）的说明，卡上只给发布页");
            return new PostUpdateChangelog(local, LocMessage.Of("upd.changelog.fetchMissed"),
                UpdatePolicy.ReleasePageUrl(repository, local));
        }
        catch (OperationCanceledException)
        {
            // 取消不是"这一场已经看过说明卡"：不盖章，下次启动还能补上刚更新这一版的说明。
            canceled = true;
            throw;
        }
        finally
        {
            if (!canceled) StampLastRunVersion(local);
        }
    }

    /// <summary>把"这一场跑的是哪一版"盖进档里（值没变就不写盘）。</summary>
    private void StampLastRunVersion(string versionText)
    {
        lock (_stateGate)
        {
            var current = _state.Read();
            if (string.Equals(current.LastRunVersion, versionText, StringComparison.Ordinal)) return;
            _state.Write(current with { LastRunVersion = versionText });
        }
    }
}
