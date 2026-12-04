#nullable enable
using System;
using System.Globalization;
using System.IO;

namespace StarMark.Abstractions;

/// <summary>
/// README 离线快照档库的<b>落点与命名口径</b>（片381·P-335 ㉖「离线快照资料馆」第一刀）。
/// 「看得见的文件」族（口径同 <see cref="Clipboard.ClipAssets"/>）：目录对用户直接可见、
/// 会进备份，一处算错症状就散成「档找不回/两颗 repo 抢同一个档」。命名与路径只住这一份。
/// <para>
/// IO（落盘、stat、开档）留在调用方（快照器 <c>StarMark.Core.Sync.ReadmeArchiver</c> 与
/// 菜单 <c>ReadmeSnapshotActions</c>）：这里只吃数字拼字符串，能逐值断言。
/// </para>
/// </summary>
public static class ReadmeArchive
{
    /// <summary>档库目录名，挂在数据根（与 clip/、boards/ 同一棵根）下。</summary>
    public const string FolderName = "readme-archive";

    /// <summary>档的扩展名：README 原文就是 Markdown（raw 回执字节直存，不加工）。</summary>
    public const string Extension = ".md";

    /// <summary>
    /// 测试/诊断用的目录改道（口径同 <see cref="Clipboard.ClipAssets.FolderOverride"/>）：
    /// 快照器（写侧）与菜单（读/开侧）必须读同一个字段——两边各留一份 override 时，
    /// 测试里改了写侧、读侧照旧指向用户目录，症状是「拉了永远开不到，而用户的档库里悄悄长出测试档」。
    /// </summary>
    public static string? FolderOverride;

    /// <summary>
    /// 档库目录的绝对路径：凡是拼快照路径的地方都问它，不许自己 Combine 一遍。
    /// 根与 clip/ 同一棵（<see cref="Clipboard.ClipAssets.DefaultStorageRoot"/>：
    /// 有改道信号跟着走，没有则 %LOCALAPPDATA%\StarMark——同一棵根同一套约定）。
    /// </summary>
    public static string Folder => FolderOverride ?? Path.Combine(Clipboard.ClipAssets.DefaultStorageRoot, FolderName);

    /// <summary>
    /// 单份快照的体积上限（片383·恢复侧的防御线）。20 MB 与图片那一族同值而<b>各住各处</b>：
    /// 拉取侧（GitHub raw）不设这道线——那半边是我们与服务器之间的对话，不是不可信输入；
    /// 恢复侧面对的是<b>任意构造的备份包</b>，这颗线挡的是伪造包那一路（真 README 是文本，
    /// 远在这条线下方）。超线的份按「没动」如实报数，⛔ 静默吞掉。
    /// </summary>
    public const long MaxFileBytes = 20L * 1024 * 1024;

    /// <summary>半途件的后缀（恢复侧先写它再同卷改名，与画板那条原子性同族）。</summary>
    public const string TempSuffix = ".tmp";

    /// <summary>
    /// 这颗名字是不是档库里我们自己的形状：ASCII 数字串＋<c>.md</c>（Ordinal，大小写敏感——
    /// <see cref="PathFor"/> 只产这个形状）。恢复侧拿它当第一道闸：带目录的、带 <c>..</c> 的、
    /// <c>.tmp</c> 的、扩展名大小写不对的一概不认——包里的条目名是不可信输入。
    /// </summary>
    public static bool IsArchiveFileName(string? name)
    {
        if (name is null) return false;
        if (!name.EndsWith(Extension, StringComparison.Ordinal)) return false;
        var digits = name.Length - Extension.Length;
        if (digits == 0) return false;
        for (var i = 0; i < digits; i++)
            if (name[i] < '0' || name[i] > '9') return false;
        return true;
    }

    /// <summary>
    /// 条目 id → 档的绝对路径：<c>{档库}\{条目 id}.md</c>。档名只含条目 id（long 的十进制——
    /// 我们自己的库写出的数字，无路径注入面，不像 clip 名来自用户可改的备份文本还要验字符集）。
    /// <para>
    /// 为什么用 id 而不用 owner/repo 名：档跟<b>条目</b>走，不跟名字走——仓库改名后
    /// （同步把 extra_json 的全名刷成新的）按名拼路径的档当场变孤儿，按 id 永远指同一份。
    /// 名字对浏览档库的用户不友好（一串数字），这半句诚实记着：将来「资料馆」要漂亮档名，
    /// 是「改名走账＋盘上重命名」的一颗后续刀，⛔ 在这里半件。
    /// </para>
    /// </summary>
    public static string PathFor(long itemId)
        => Path.Combine(Folder, itemId.ToString(CultureInfo.InvariantCulture) + Extension);
}
