#nullable enable
using StarMark.Core.Ai;

namespace StarMark.UI.Services;

/// <summary>
/// 带「哪来的」标注的总结回执（片393·P-337 ㉜ 第四刀「总结缓存」）：
/// <see cref="FromCache"/>＝这句是缓存里端出来的（没发模型、没烧 token、没过预算闸）——
/// 对话面拿它挂「重新总结」钮（不想要旧句，一按按新口径重生成并覆盖缓存）。
/// </summary>
public sealed record SummaryServing(SummaryOutcome Outcome, bool FromCache);
