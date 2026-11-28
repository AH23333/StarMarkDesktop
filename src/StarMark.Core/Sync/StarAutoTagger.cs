#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;

namespace StarMark.Core.Sync;

/// <summary>
/// GitHub Star 自动打标器（片300·P-311 第一刀：④自动标签的本地启发式半刀；
/// 片301·P-311 第二刀：墓碑＋设置开关）。
/// P-308 十强开发序④的引擎刀：<b>只动零标签条目</b>（设置开关在 UI 层挂线处读，
/// 引擎自身不掺设置）。description 关键词启发式与 GLM 语义分类＝额度恢复后的升级刀，见 P-257。
/// <para>
/// 打什么：<see cref="TagsOf"/> 纯函数从 <see cref="GitHubStarExtra.TryRead"/> 解出的元信息里
/// 现读现判——主语言一颗（小写归一）＋官方 topics 前 <see cref="MaxTopicTags"/> 颗。
/// 全部来自 GitHub 官方元数据（每轮同步被 <c>UpsertOne</c> 刷进 extra_json），<b>零 API、零猜测</b>：
/// 不等 P-257 的语义分类额度，正是账本「本地启发式先走」的那一刀。标签词始终英文小写（✅P-210）。
/// </para>
/// <para>
/// 打谁：<b>只有"一个标签都没有"的条目</b>（<see cref="IItemRepository.GetUntaggedAsync"/> 的
/// SQL 下推）。零标签＝「还没整理过」，动它没有越界；一旦用户或 AI 整理过（哪怕只剩一颗），
/// 引擎就再也碰它——不与用户品味比大小，也天然幂等（打过的下一轮不再出现在候选里）。
/// </para>
/// <para>
/// <b>墓碑</b>（片301）：<see cref="IItemRepository.ApplyAutoTagsAsync"/> 真挂上就同事务记一行
/// auto_tag_tombstones（「引擎替这条做过主」）。候选再拿 <see cref="IItemRepository.GetAutoTagTombstonesAsync"/>
/// 做减法：被自动打过、标签又被清空的条目<b>不再自动打回</b>——用户删过就是表过态。
/// 手动整理不受墓碑影响（浏览页「待整理」照常显示，用户仍可手打任何标签）。
/// </para>
/// <para>
/// 怎么写：<see cref="IItemRepository.ApplyAutoTagsAsync"/>——同一批量核心的无活动变体
/// （#51：后台引擎不记活动事件，几千笔「修改」会一口刷穿 500 条活动环形缓冲），
/// 1 连接 1 事务、NOCASE 复用标签行、整批通知一次。
/// </para>
/// <para>
/// <b>触发时机</b>＝同步完成后（<c>SyncCompleted</c>）与启动延迟一发，同 <see cref="StarHealthAuditor"/>
/// 的挂线口径：extra_json 刚被那轮同步刷过，元数据最鲜；启动那一发覆盖「上一版二进制留下的
/// 零标签存量」。<b>重入＝跳过</b>（同巡检器口径）：打标幂等且下轮同步/下次启动都会再触发，
/// 排队白付一段等待，跳过的一发不丢任何东西。
/// </para>
/// </summary>
public sealed class StarAutoTagger
{
    /// <summary>一轮最多考虑这么多条零标签候选（<b>唯一出处</b>）。打标是纯本地操作，
    /// 上限防的不是 API 而是单轮写入规模：超过的下一轮同步后自然续上（幂等渐进）。</summary>
    public const int MaxCandidatesPerRun = 5000;

    /// <summary>每个条目最多从官方 topics 里取这么多颗（不含主语言那颗）。
    /// 语言 1＋topics 5 落在「分类的甜点区」：再多对收纳是噪音，对筛选是冗余。</summary>
    public const int MaxTopicTags = 5;

    private readonly IItemRepository _repository;
    /// <summary>重入闸：Wait(0) 抢不到＝上一轮还在跑，本轮跳过（幂等重放语义，见类注）。</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    public StarAutoTagger(IItemRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <summary>
    /// 跑一轮自动打标。返回 <c>false</c>＝上一轮没收尾、这一轮被跳过（不是失败——打标幂等，
    /// 下一轮同步/下一次启动都会再触发）。<b>除入口取消外不抛</b>：两个触发点都是
    /// fire-and-forget，异常在这里收编成日志，绝不许把进程里别的活带走（同巡检器口径）。
    /// </summary>
    public async Task<bool> RunAsync(CancellationToken ct)
    {
        if (!await _gate.WaitAsync(0, ct))
        {
            StarLog.Info("star.autotag：上一轮打标尚未收尾，本轮跳过（下一轮同步会再触发）");
            return false;
        }
        try
        {
            await RunCoreAsync(ct);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task RunCoreAsync(CancellationToken ct)
    {
        try
        {
            var candidates = await _repository.GetUntaggedAsync(
                new[] { ItemType.GitHubStar }, MaxCandidatesPerRun, ct);
            // 墓碑减法（片301·P-311 第二刀）：被自动打过、标签又被清空的条目不再打回——
            // 用户删过就是表过态。只减引擎候选：浏览页的「待整理」照常显示它们（手动整理入口不关）。
            var tombstones = await _repository.GetAutoTagTombstonesAsync(ct);
            var fresh = tombstones.Count == 0 ? candidates : candidates.Where(c => !tombstones.Contains(c.Id)).ToList();
            if (fresh.Count == 0) return;            // 候选都在墓碑上（或本来就没有）：零语句收工
            if (fresh.Count != candidates.Count)
                StarLog.Info($"star.autotag：本轮候选 {candidates.Count} 条，墓碑筛掉 {candidates.Count - fresh.Count} 条（用户删过自动标）");

            var assignments = new List<ItemTagAssignment>(fresh.Count);
            foreach (var item in fresh)
            {
                var tags = TagsOf(GitHubStarExtra.TryRead(item));
                if (tags.Count > 0)
                    assignments.Add(new ItemTagAssignment(item.Id, tags));
            }
            if (assignments.Count == 0) return;        // 候选都在（元数据缺语言与 topics）：同样安静收工

            var applied = await _repository.ApplyAutoTagsAsync(assignments, ct);
            StarLog.Info($"star.autotag：本轮候选 {fresh.Count} 条，打上 {applied} 条（零标签·官方元数据·无活动流水）");
        }
        catch (OperationCanceledException) { throw; }  // 入口取消照原样上抛（闸在 finally 里放行）
        catch (Exception ex)
        {
            StarLog.Warn("star.autotag：本轮打标失败（下一轮同步会再触发，不带走其它活）：" + ex.Message);
        }
    }

    /// <summary>
    /// 判据（纯函数・测试直测）：从 Star 元信息里判这个条目该自动打上哪些标签。
    /// <para>主语言一颗，Trim 后小写归一（<c>TypeScript</c>→<c>typescript</c>，✅P-210 标签词
    /// 始终英文小写）；官方 topics 按原顺序取前 <see cref="MaxTopicTags"/> 颗，同样 Trim＋小写；
    /// 两路撞名（OrdinalIgnoreCase）只留一颗。没有元信息、或判出来是空的，一律回<b>空表</b>——
    /// 空表在 <see cref="RunCoreAsync"/> 里就是不碰这条。</para>
    /// </summary>
    public static IReadOnlyList<string> TagsOf(GitHubStarMeta? meta)
    {
        if (meta is null) return Array.Empty<string>();
        var tags = new List<string>(MaxTopicTags + 1);

        var language = meta.Language?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(language)) tags.Add(language);

        int topicsTaken = 0;
        foreach (var raw in meta.Topics)
        {
            if (topicsTaken >= MaxTopicTags) break;                         // topics 自己封顶 5 颗，与语言在不在无关
            var topic = raw?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(topic)) continue;                       // 空白 topic（手改坏档）跳过
            if (tags.Any(has => string.Equals(has, topic, StringComparison.OrdinalIgnoreCase))) continue;
            tags.Add(topic);
            topicsTaken++;
        }
        return tags;
    }
}
