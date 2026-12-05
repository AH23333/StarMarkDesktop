#nullable enable
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.Clipboard;

namespace StarMark.Integrations.Clipboard;

/// <summary>自动摘抄一帧的裁决结果（片390·P-336 余刀「自动挂」）。跳过各臂互斥、按先到先判。</summary>
public enum ExcerptAttachOutcome
{
    /// <summary>挂上了（item_excerpts 多了一行）。</summary>
    Attached,

    /// <summary>臂没收拢（目标 id ≤ 0）——调用方根本不该到这一步，防御值。</summary>
    SkippedNoTarget,

    /// <summary>不是文本帧（文件清单/图片不挂——摘抄是「关键代码片段」文本）。</summary>
    SkippedNotText,

    /// <summary>目标条目已不在（研究中途被删）。臂收回由调用方（watcher）裁决。</summary>
    SkippedTargetMissing,

    /// <summary>策略门没过（空/过短/敏感形状——<see cref="ClipboardPolicy.ShouldRecord"/> 那道）。</summary>
    SkippedByPolicy,

    /// <summary>超过 <see cref="ExcerptPolicy.MaxChars"/>，拒收不截断。</summary>
    SkippedTooLong,

    /// <summary>同条目已有同段（Ordinal 判）——一段挂过就够。</summary>
    SkippedDuplicate,
}

/// <summary>
/// 「自动挂」的<b>裁决与落库</b>链（片390·P-336 余刀）：剪贴板监听管道（<see cref="ClipboardWatcher"/>）
/// 记下历史之后，把同一帧文本再挂成<b>当前研究条目</b>的摘抄——研究某项目时在别处复制的关键代码
/// 片段自动挂条目（谱丑㉗ 原文的「自动」半边）。
/// <para>
/// 与 Win32 完全解耦（文本与钟都由调用方给），与 <see cref="ClipboardCapture"/> 同一拆法：
/// 真实监听窗口只是「哪一帧到了」的来源，安全闸门集中在这一层与策略层，采集窗口本身没有绕过它的能力。
/// </para>
/// <para>
/// <b>闸门口径＝手贴面（<c>ExcerptActions</c>）的自动化，不是第二套</b>：Trim・空跳过・
/// <see cref="ExcerptPolicy.MaxChars"/> 拒收 ⛔ 截断・重复 Ordinal 判。差异仅在归一：这条路过
/// <see cref="ClipboardPolicy.NormalizeText"/>（CRLF 折 LF——历史路同款），手贴面只 Trim；
/// 两条路存的正文都以 Trim 后的形状落库，跨路重复绝大多数仍能撞上。
/// </para>
/// </summary>
public static class ClipboardExcerpt
{
    /// <summary>
    /// 把一帧文本挂成 <paramref name="itemId"/> 的摘抄。全跳过臂都不抛（后台管道 ⛔ 崩溃面），
    /// 只有仓储腿自身的异常会向外走——由 <see cref="ClipboardWatcher"/> 的轮次兜底接住。
    /// </summary>
    /// <param name="repo">仓储（AddItemExcerptAsync/GetItemExcerptsAsync/GetByIdAsync 三腿）。</param>
    /// <param name="itemId">当前研究条目（臂上的目标）。≤0 视为臂没收拢。</param>
    /// <param name="rawText">这一帧的原始文本（历史路的同一帧）。</param>
    /// <param name="format">这一帧的格式（<see cref="ClipboardEntry.FormatText"/> 才挂）。</param>
    /// <param name="nowUnixSeconds">挂入时刻（秒）——调用方给，测试才能钉 created_at。</param>
    public static async Task<ExcerptAttachOutcome> AttachAsync(
        IItemRepository repo, long itemId, string? rawText, string format,
        long nowUnixSeconds, CancellationToken ct = default)
    {
        if (repo is null) throw new System.ArgumentNullException(nameof(repo));
        if (itemId <= 0) return ExcerptAttachOutcome.SkippedNoTarget;
        if (!string.Equals(format, ClipboardEntry.FormatText, System.StringComparison.Ordinal))
            return ExcerptAttachOutcome.SkippedNotText;

        // 策略门纵深复判：到这里的一帧已被历史路放行过（回声/突发重复/过短/敏感形状/暂停都在
        // 那边先挡），这里再走一遍 ShouldRecord 拿归一文本——「安全闸门集中在策略层」的代价
        // 只是多一次纯函数调用，换来这条腿单测时不需要先伪造一段历史。
        if (!ClipboardPolicy.ShouldRecord(rawText, null, out var text))
            return ExcerptAttachOutcome.SkippedByPolicy;

        // 摘抄是「关键代码片段」不是「整档搬运」——超线拒收 ⛔ 静默截断（与手贴面同一句回执逻辑，
        // 这里是后台路：拒收只进日志，用户翻清单见不到半句比见到整段拒收更糟的形状）。
        if (text.Length > ExcerptPolicy.MaxChars)
            return ExcerptAttachOutcome.SkippedTooLong;

        // 研究对象中途被删：不挂（挂上去就是一行读侧永远查不见的孤儿——无外键是这族表的宽容，
        // 不是这条路的许可），臂收回的裁决留给 watcher（它才知道臂是谁开的）。
        if (await repo.GetByIdAsync(itemId, ct).ConfigureAwait(false) is null)
            return ExcerptAttachOutcome.SkippedTargetMissing;

        // 一段挂过就够——重复帧不另起一行（清单会变成同一段刷屏）。Ordinal 与手贴面同一判。
        var existing = await repo.GetItemExcerptsAsync(itemId, ct).ConfigureAwait(false);
        if (existing.Any(e => e.Content == text))
            return ExcerptAttachOutcome.SkippedDuplicate;

        await repo.AddItemExcerptAsync(itemId, text, nowUnixSeconds, ct).ConfigureAwait(false);
        return ExcerptAttachOutcome.Attached;
    }
}
