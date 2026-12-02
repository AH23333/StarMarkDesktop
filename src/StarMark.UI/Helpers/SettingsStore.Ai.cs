#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using StarMark.Abstractions;
using StarMark.Abstractions.Ai;
using StarMark.Abstractions.Feed;
using StarMark.Abstractions.I18n;
using StarMark.Core.Ai;
using StarMark.Core.Feed;
using StarMark.Abstractions.Trending;
using StarMark.Core.Hotkeys;
using StarMark.Core.Performance;
using StarMark.Integrations.Weather;
using StarMark.UI.Services;   // 热键注册投影要问"此刻的会话态"（架构方案 §6.1，投影只有这一处）

namespace StarMark.UI.Helpers;

/// <summary>
/// SettingsStore 的这一段——AI 助手那组：配置、额度计划、分类规则与即时助手。
/// <para>按访问面拆出来的 partial：<b>不持有任何状态</b>——字段与构造都住在主文件里，这里只放"同一件事的那几条出口"，好让主文件回到能一眼看完的尺寸。</para>
/// </summary>
public sealed partial class SettingsStore
{

    /// <summary>读出 AI 通道配置。<b>档位序号认不出来时退回默认而不是抛</b>：这一格是用户可手改的
    /// JSON 数字，写错一个数字不该让设置页打不开。
    /// <para>Key 那一格与 github.json 的 PAT 同一口径（P-89，与 P-30 同刀）：密文→解密；
    /// <b>明文→原样可用</b>（旧版明文档的回落），且明文档在这一次读取里当场升级改写成密文档。</para></summary>
    public AiSettings LoadAiSettings()
    {
        var d = Load();
        var storedKey = d?.AiApiKey;
        if (d is not null && !string.IsNullOrEmpty(storedKey) && !SecretProtector.IsCipher(storedKey))
        {
            // 首读透明升级：明文档当场改写成密文档（写盘失败由 SaveCore 记日志并回传 LastWriteError，
            // 这里不拦读取——档还在明文里，下次读取再试）。
            d.AiApiKey = SecretProtector.Protect(storedKey);
            Save(d);
        }
        var kind = d?.AiProvider is int raw && Enum.IsDefined(typeof(AiProviderKind), raw)
            ? (AiProviderKind)raw
            : AiProviderKind.Ollama;
        return new AiSettings(
            Enabled: d?.AiEnabled == true,
            Provider: kind,
            Model: d?.AiModel,
            ApiKey: SecretProtector.Unprotect(storedKey),
            OllamaBaseUrl: d?.AiOllamaBaseUrl,
            BaseUrl: d?.AiBaseUrl,
            ClassifyModel: d?.AiClassifyModel);
    }

    /// <summary>整组一次写入。<b>刻意不提供"只改一个字段"的写法</b>：这一组字段互相才有意义
    /// （通道换了，Key 与地址的必填性跟着变），分开写会出现"Ollama 却带着 https 校验"的中间态。
    /// <para>注意：全组语义意味着<b>调用方交回来的必须是自己读到的完整一份</b>——界面少一格，
    /// 保存时就会把那一格清零（"改了没落盘"最难自查的一种）。「分类模型」现在有输入格了，
    /// 但它必须由 <see cref="ReadAiSettings"/> 一并读回来，不许在保存路径上补第二个事实源。</para>
    /// <para>Key 落盘前过 <see cref="SecretProtector"/>（P-89）：交进来的必须是明文（界面读出的
    /// 就是明文），封好才写档——这里做的是「明文→密文」那半条，⛔ 不接受已封好的串，
    /// 封两遍会把「解不开」写进档里。</para></summary>
    public void SaveAiSettings(AiSettings settings)
    {
        var d = Load() ?? new SettingsData();
        d.AiEnabled = settings.Enabled;
        d.AiProvider = (int)settings.Provider;
        d.AiModel = string.IsNullOrWhiteSpace(settings.Model) ? null : settings.Model.Trim();
        d.AiApiKey = string.IsNullOrWhiteSpace(settings.ApiKey) ? null : SecretProtector.Protect(settings.ApiKey.Trim());
        d.AiOllamaBaseUrl = string.IsNullOrWhiteSpace(settings.OllamaBaseUrl) ? null : settings.OllamaBaseUrl.Trim();
        d.AiBaseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl) ? null : settings.BaseUrl.Trim();
        d.AiClassifyModel = string.IsNullOrWhiteSpace(settings.ClassifyModel) ? null : settings.ClassifyModel.Trim();
        Save(d);
    }

    /// <summary>读出还没应用的整理方案。读不出来按"没有方案"处理：<b>这一栏只是缓存性质，
    /// 坏了不该让设置页打不开</b>（真正的数据——条目与标签——都在库里，没写进来过）。</summary>
    public ClassifyPlan LoadAiPlan()
    {
        var json = Load()?.AiPendingPlanJson;
        if (string.IsNullOrWhiteSpace(json)) return ClassifyPlan.Empty;
        try
        {
            var plan = JsonSerializer.Deserialize<AiPlanRow>(json);
            if (plan is null) return ClassifyPlan.Empty;
            var proposals = new List<TagProposal>();
            foreach (var row in plan.Items ?? new List<AiProposalRow>())
            {
                if (row is not { Id: > 0 } || row.Tags is not { Count: > 0 } tags) continue;
                var clean = TagText.Sanitize(tags);          // 存档里的标签再过一次闸门：那是用户可以手改的文件
                if (clean.Count > 0) proposals.Add(new TagProposal(row.Id, clean));
            }
            return new ClassifyPlan(proposals, plan.At == default ? DateTimeOffset.UtcNow : plan.At);
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI] 待应用的整理方案读不出，按没有方案处理：{ex.Message}");
            return ClassifyPlan.Empty;
        }
    }

    public void SaveAiPlan(ClassifyPlan plan)
    {
        var d = Load() ?? new SettingsData();
        if (plan.IsEmpty) d.AiPendingPlanJson = null;
        else d.AiPendingPlanJson = JsonSerializer.Serialize(new AiPlanRow
        {
            At = plan.CreatedAt,
            Items = plan.Proposals.Select(proposal => new AiProposalRow
            {
                Id = proposal.Id,
                Tags = proposal.Tags.ToList(),
            }).ToList(),
        });
        Save(d);
    }

    public void ClearAiPlan()
    {
        var d = Load() ?? new SettingsData();
        d.AiPendingPlanJson = null;
        Save(d);
    }

    /// <summary>读「整批撤销」的记录（P-90）。坏档按"没有记录"处理不抛——<b>这一格只是撤销的路标，
    /// 不是数据本身</b>：条目与标签都在库里，记录读不出时最坏结果是撤销按钮不现身，库一个字不少。</summary>
    public ClassifyPlan LoadAiUndoRecord()
    {
        var json = Load()?.AiUndoRecordJson;
        if (string.IsNullOrWhiteSpace(json)) return ClassifyPlan.Empty;
        try
        {
            var record = JsonSerializer.Deserialize<AiPlanRow>(json);
            if (record is null) return ClassifyPlan.Empty;
            var proposals = new List<TagProposal>();
            foreach (var row in record.Items ?? new List<AiProposalRow>())
            {
                if (row is not { Id: > 0 } || row.Tags is not { Count: > 0 } tags) continue;
                var clean = TagText.Sanitize(tags);          // 存档里的标签再过一次闸门：那是用户可以手改的文件
                if (clean.Count > 0) proposals.Add(new TagProposal(row.Id, clean));
            }
            return new ClassifyPlan(proposals, record.At == default ? DateTimeOffset.UtcNow : record.At);
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI] 整批撤销的记录读不出，按没有记录处理：{ex.Message}");
            return ClassifyPlan.Empty;
        }
    }

    public void SaveAiUndoRecord(ClassifyPlan record)
    {
        var d = Load() ?? new SettingsData();
        // 空记录＝清格：撤销记录没有"存一份空的"的道理（撤完这格就该回 None）
        if (record.IsEmpty) d.AiUndoRecordJson = null;
        else d.AiUndoRecordJson = JsonSerializer.Serialize(new AiPlanRow
        {
            At = record.CreatedAt,
            Items = record.Proposals.Select(proposal => new AiProposalRow
            {
                Id = proposal.Id,
                Tags = proposal.Tags.ToList(),
            }).ToList(),
        });
        Save(d);
    }

    public void ClearAiUndoRecord()
    {
        var d = Load() ?? new SettingsData();
        d.AiUndoRecordJson = null;
        Save(d);
    }

    /// <summary>读预算档位。三格都容错（这文件用户可以手改）：预算数字认不出来回默认、
    /// 熔断位 null 按"没过"、预警线越界同样回默认，<b>都不抛</b>。<b>读出的值一律过一遍
    /// <see cref="AiBudget.WithMonthlyTokens"/> 与 <see cref="AiBudget.WithWarnRatio"/></b>——
    /// 手改成 1 token 的档位在语义上不该等于"关了 AI"，手改成 5 的"预警比例"更不该等于"预警永远不响"。
    /// <para>消毒放在<b>读取</b>而不是展示：显示侧与判额侧读的是同一个实例属性，
    /// 只有一边消毒就会出现"面板写 80%、裁决按 5 倍预算"的分岔。</para></summary>
    public AiBudget LoadAiBudget()
    {
        var d = Load();
        var budget = new AiBudget(AiBudget.DefaultMonthlyTokens, d?.AiBudgetPaused == true);
        if (d?.AiTokenBudget is { } tokens) budget = budget.WithMonthlyTokens(tokens);
        return d?.AiWarnRatio is { } ratio ? budget.WithWarnRatio(ratio) : budget;
    }

    /// <summary>预算整组写入（额度 + 熔断位 + 预警线）。<b>不给"只改一位"的写法</b>：
    /// 把"改额度"与"消熔断"分开调，会造出"额度升到天上、熔断位还亮着"的鬼状态——
    /// 用户在面板上调了额、功能照旧被拒，且找不到按钮解释这件事。</summary>
    public void SaveAiBudget(AiBudget budget)
    {
        var d = Load() ?? new SettingsData();
        d.AiTokenBudget = budget.MonthlyTokenBudget;
        d.AiBudgetPaused = budget.PausedByBudget;
        d.AiWarnRatio = budget.WarnRatioOverride;   // null＝留空＝走默认；坏值在 Load 与 WithWarnRatio 两处都已消毒
        Save(d);
    }

    /// <summary>读单批超时。<b>坏值回默认，并把"为什么不采纳"一起交出去</b>：这一格同样是用户可手改的
    /// JSON 数字，静默按 0 秒执行等于每批一发出就超时，比回默认难查得多（界面上那句原因由调用方说）。</summary>
    public (int Seconds, LocMessage? Reason) LoadAiBatchTimeout()
    {
        var stored = Load()?.AiBatchTimeoutSeconds;
        var seconds = ClassifyRunner.NormalizeTimeoutSeconds(stored);
        if (stored is null || stored == seconds) return (seconds, null);
        // 那句话贴到 `AiTimeoutNoteText` 上（屏幕上的一格）⇒ 交身份⛔ 交成品字：成品字换语言没人重贴。
        return (seconds, LocMessage.Of("settings.ai.timeoutStoredOutOfRange", stored,
            ClassifyRunner.MinTimeoutSeconds, ClassifyRunner.MaxTimeoutSeconds, seconds));
    }

    /// <summary>写单批超时。<b>越界写成"没设"而不是把坏值存进去</b>：存一个下轮还要消毒的数，
    /// 等于把同一个判断留给读侧和写侧各做一次。</summary>
    public void SaveAiBatchTimeout(int? seconds)
    {
        var d = Load() ?? new SettingsData();
        d.AiBatchTimeoutSeconds = ClassifyRunner.NormalizeTimeoutSeconds(seconds) == seconds ? seconds : null;
        Save(d);
    }

    /// <summary>整理规则的原文（解析与"坏 JSON 出声"归 <c>ClassifyRules.Merged</c> 与用量面板，
    /// store 不做二次校验——存档格式的认知不该漏到持久层去）。</summary>
    public string? LoadAiClassifyRulesJson() => Load()?.AiClassifyRulesJson;

    public void SaveAiClassifyRulesJson(string? json)
    {
        var d = Load() ?? new SettingsData();
        d.AiClassifyRulesJson = string.IsNullOrWhiteSpace(json) ? null : json;
        Save(d);
    }

    /// <summary>收藏即时分类开关（§19 O5）。默认 false；setter 留给 3b 的 UI（本轮先支持手改生效）。</summary>
    public bool LoadAiInstantEnabled() => Load()?.AiInstantClassify == true;

    public void SaveAiInstantEnabled(bool enabled)
    {
        var d = Load() ?? new SettingsData();
        d.AiInstantClassify = enabled;
        Save(d);
    }

    /// <summary>
    /// GitHub Star 自动标签总开关（片301·P-311 第二刀）。<b>缺省＝开</b>（<c>null</c> 表没表过态＝引擎
    /// 照跑，第一刀起它就是随同步自跑的）：加开关是为了让用户能关掉，不是顺手改掉既有行为。
    /// 读法刻意与 <see cref="LoadAiInstantEnabled"/> 相反（那颗 <c>== true</c> 默认关）——两颗的
    /// 默认值各随各的"开关出现之前"的行为，不共用一种读法。
    /// </summary>
    public bool LoadAutoTagEnabled() => Load()?.AutoTagEnabled != false;

    public void SaveAutoTagEnabled(bool enabled)
    {
        var d = Load() ?? new SettingsData();
        d.AutoTagEnabled = enabled;
        Save(d);
    }

    /// <summary>
    /// star 自动打标的 AI 语义分类腿开关（片356·P-311 第四刀）。<b>默认关</b>（<c>== true</c>，
    /// 读法同 <see cref="LoadAiInstantEnabled"/>、与 <see cref="LoadAutoTagEnabled"/> 刻意相反）：
    /// 本地腿（零成本）缺省开是"零成本的后台收纳"，这颗一发就是 token——AI 花钱的事
    /// 不替用户默认打开，两颗的默认值各随各的"开关出现之前"的行为。
    /// </summary>
    public bool LoadAiStarClassifyEnabled() => Load()?.AiStarClassify == true;

    public void SaveAiStarClassifyEnabled(bool enabled)
    {
        var d = Load() ?? new SettingsData();
        d.AiStarClassify = enabled;
        Save(d);
    }

    /// <summary>方案的落盘形状。<b>不直接序列化 <see cref="ClassifyPlan"/> 本身</b>：那会让记录类型的
    /// 内部结构变成存档格式，将来给方案加一个字段就会读到旧档里的 null 集合。</summary>
    private sealed class AiPlanRow
    {
        public DateTimeOffset At { get; set; }
        public List<AiProposalRow>? Items { get; set; }
    }

    private sealed class AiProposalRow
    {
        public long Id { get; set; }
        public List<string>? Tags { get; set; }
    }
}
