#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.Core.Widgets;

/// <summary>
/// 研究队列（P-312 第一刀·引擎）：把一颗 GitHub star「一键变研究待办」的入队服务。
/// <para>队列<b>不是一张新表</b>：研究待办就是统一条目模型里的 Todo（source=local），
/// 带着一条 <see cref="LocalItemState.GetResearchStarId"/> 研究链（extra_json.research＝被研究 star 的条目 id）。
/// 「队列在不在」由那条链定义，因此待办组件那套（完成态/颜色/截止/附件）对它天然可用——
/// 这正是十强序里「待办行附件链刚全通正好接上」的那一刀。</para>
/// <para>入队幂等：<see cref="EnqueueAsync"/> 前先查 <see cref="IsQueued"/>，同一颗 star 已有
/// <b>未完成</b>的研究待办就不重复建（返回 null）；完成过的算「研究过了」，可以再入队开新一轮。</para>
/// </summary>
public sealed class ResearchQueueService
{
    /// <summary>
    /// 研究队列的虚拟实例 id（source_id 编码成 <c>research|localId</c>）。
    /// 待办组件按 <see cref="LocalItemState.DecodeInstanceId"/> 认领自己的条目，研究待办挂到这个
    /// 虚拟实例名下就不会混进任何桌面组件的列表；将来队列视图/进度组件（十强⑱）按同一实例名取。
    /// </summary>
    public const string InstanceId = "research";

    private readonly IItemRepository _repo;

    public ResearchQueueService(IItemRepository repo)
    {
        _repo = repo;
    }

    /// <summary>
    /// 查重判据（纯函数）：这颗 star 是否已有一条<b>未完成</b>的研究待办。
    /// 完成的不算在队（「研究过了」＝那一轮结束了）；已完成与未完成都由 <see cref="LocalItemState.IsDone"/> 说了算。
    /// </summary>
    public static bool IsQueued(IReadOnlyList<Item> researchTodos, long starId)
        => researchTodos.Any(t => !LocalItemState.IsDone(t) && LocalItemState.GetResearchStarId(t) == starId);

    /// <summary>
    /// 把一颗 star 入队（一键变「研究 {star}」待办）。已在队列（未完成的研究待办存在）返回 null；
    /// 非 star 条目（书签/文件/待办本身）一律返回 null——研究队列的入口只有 star。
    /// <para>活动记 <see cref="ActivityKind.ItemAdd"/>（用户主动动作＝#51 那笔绿的，与组件「新增待办」同款、
    /// 且由 <c>UpsertLocalItemAsync</c> 落在写条目的同一事务里）。</para>
    /// </summary>
    public async Task<Item?> EnqueueAsync(Item star, CancellationToken ct = default)
    {
        if (star is null || star.Type != ItemType.GitHubStar || star.Id <= 0) return null;

        var todos = await _repo.GetResearchTodosAsync(ct);
        if (IsQueued(todos, star.Id)) return null;

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var todo = new Item
        {
            Type = ItemType.Todo,
            Source = ItemSources.Local,
            SourceId = LocalItemState.EncodeSourceId(InstanceId, WidgetStorage.NewId()),
            Title = Locale.Fmt("widget.todo.researchTitleFmt", star.Title.Trim()),
            // repo 的地址与一句话简介原样带上：待办打开就是去 GitHub 看，简介让队列视图不用回条目表就能交代「这是什么」。
            Uri = star.Uri,
            Description = star.Description,
            CreatedAt = now,
            UpdatedAt = now,
        };
        LocalItemState.SetResearchStarId(todo, star.Id);
        await _repo.UpsertLocalItemAsync(todo, ct, ActivityKind.ItemAdd);
        return todo;
    }
}
