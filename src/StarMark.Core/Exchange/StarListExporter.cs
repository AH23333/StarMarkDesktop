#nullable enable
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;

namespace StarMark.Core.Exchange;

/// <summary>
/// ⑪清单导出（P-324·片362 第一刀＋片363 第二刀）——star 清单的 markdown 渲染与 HTML 渲染。
/// <para>
/// 与 <see cref="StarExchangeService"/>（㉝交换格式）的分工：交换档<b>给机器</b>——结构化 JSON，
/// 为的是换工具/换机器时数据不丢；清单<b>给人</b>——markdown 阅读形（贴进 README/博客即渲染）＋
/// HTML 自包含形（双击浏览器直接打开・发给不用 markdown 的人），为的是「我的 star 清单分享出去能读」。
/// 同一份读数两种受众，两刀同族「数据走出去」但格式各自独立。
/// </para>
/// <para>
/// 标题与计数语言中性（<c>GitHub Stars</c>）零 i18n 键：清单的读者语言不可知，
/// 中性词最稳——分享出去的文档不该预设读者与作者同语言。
/// </para>
/// </summary>
public sealed class StarListExporter
{
    private readonly IItemRepository _repo;

    public StarListExporter(IItemRepository repo)
    {
        _repo = repo;
    }

    /// <summary>
    /// 生成 star 清单 markdown。范围＝在册 star（type=githubstar・hidden=0・stale 滤），
    /// 按「最近 star」排（starredAt 缺退 updated_at——与主界面同排序口径）。
    /// <para>
    /// <b>stale 行不进清单</b>（内存滤・浏览 SQL 无此档过滤）：分享清单分享的是「值得看的」，
    /// 一条已失联的死链发出去，读者点开是 404——清单的信誉比全量更重要。
    /// 隐藏行同理（IncludeHidden=false）：藏起来的是自己的浏览面，不该替用户公开。
    /// 纪念行天然排除（type 过滤）：分享的是「在着的」清单，不是墓园名录。
    /// </para>
    /// </summary>
    public async Task<string> ExportMarkdownAsync(CancellationToken ct = default)
    {
        var live = await GetLiveStarsAsync(ct);

        var sb = new StringBuilder();
        sb.Append("# GitHub Stars (").Append(live.Count).Append(')').AppendLine();
        foreach (var star in live)
        {
            sb.Append("- [").Append(EscapeLinkText(star.Title)).Append("](").Append(star.Uri).Append(')');
            var description = SanitizeDescription(star.Subtitle);
            if (description.Length > 0)
                sb.Append(" — ").Append(description);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /// <summary>
    /// 生成 star 清单 HTML（片363·P-324 第二刀）——同一份读数另一种输出：
    /// markdown 贴进 README/博客才成样，HTML 是<b>完全独立可看</b>的（发给不用 markdown 的人・
    /// 双击浏览器直接打开）。单文件零外链零脚本：内嵌样式＋系统字体栈——分享物自包含，
    /// 依赖外网字体/样式表的清单在离线/被墙环境打开是另一副惨样。
    /// </summary>
    public async Task<string> ExportHtmlAsync(CancellationToken ct = default)
    {
        var live = await GetLiveStarsAsync(ct);

        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html>").AppendLine()
          .Append("<html lang=\"en\">").AppendLine()
          .Append("<head>").AppendLine()
          .Append("<meta charset=\"utf-8\">").AppendLine()
          .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">").AppendLine()
          .Append("<title>GitHub Stars</title>").AppendLine()
          .Append("<style>").AppendLine()
          .Append("body{font-family:-apple-system,'Segoe UI',sans-serif;max-width:720px;margin:2rem auto;padding:0 1rem;color:#1a1a1a}").AppendLine()
          .Append("h1{font-size:1.5rem}").AppendLine()
          .Append("ul{list-style:none;padding:0}").AppendLine()
          .Append("li{padding:.35rem 0;border-bottom:1px solid #eee}").AppendLine()
          .Append("a{color:#0969da;text-decoration:none}").AppendLine()
          .Append("a:hover{text-decoration:underline}").AppendLine()
          .Append(".desc{color:#666}").AppendLine()
          .Append("</style>").AppendLine()
          .Append("</head>").AppendLine()
          .Append("<body>").AppendLine()
          .Append("<h1>GitHub Stars (").Append(live.Count).Append(")</h1>").AppendLine()
          .Append("<ul>").AppendLine();
        foreach (var star in live)
        {
            sb.Append("<li><a href=\"").Append(EscapeHtml(star.Uri)).Append("\">")
              .Append(EscapeHtml(star.Title)).Append("</a>");
            var description = SanitizeDescription(star.Subtitle);
            if (description.Length > 0)
                sb.Append(" <span class=\"desc\">— ").Append(EscapeHtml(description)).Append("</span>");
            sb.Append("</li>").AppendLine();
        }
        sb.Append("</ul>").AppendLine()
          .Append("</body>").AppendLine()
          .Append("</html>").AppendLine();
        return sb.ToString();
    }

    /// <summary>
    /// 两种输出的同一份读数：在册 star・hidden 不公开・stale 内存滤・「最近 star」排。
    /// Sort="starred" 是浏览模式现成排序腿（COALESCE(extra_json StarredAt, updated_at) DESC）——
    /// 与主界面「最近 Star」同口径，清单顺序与用户在应用里看到的顺序一致。
    /// </summary>
    private async Task<List<Item>> GetLiveStarsAsync(CancellationToken ct)
    {
        var stars = await _repo.GetAllAsync(new BrowseFilter
        {
            TypeFilter = "githubstar",
            IncludeHidden = false,
            Limit = int.MaxValue,   // 清单＝全量带走，⛔ 浏览默认 500 截断
            Sort = "starred",
        }, ct);
        return stars.Where(s => !s.Stale).ToList();
    }

    /// <summary>HTML 文本转义：description/title 里的 <c>&lt;script&gt;</c> 不转义＝注入与渲染破坏（清单是发出去给人打开的文件）；<c>&amp;</c> 必须第一个换（先换别的会把它造出来）。</summary>
    private static string EscapeHtml(string text)
        => text.Replace("&", "&amp;").Replace("<", "&lt;")
               .Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>链接文本转义：title 里的 <c>[</c>/<c>]</c> 会截断 markdown 链接文本（<c>]</c> 是文本段的结束符）——前置反斜杠挡掉。</summary>
    private static string EscapeLinkText(string text)
        => text.Replace("[", "\\[").Replace("]", "\\]");

    /// <summary>描述清洗：换行折成空格（列表项里的换行会把一条 star 劈成两条列表项）＋方括号转义（描述里链接形文本不该变成真链接）。</summary>
    private static string SanitizeDescription(string subtitle)
        => subtitle.Trim().Replace("\r", " ").Replace("\n", " ")
            .Replace("[", "\\[").Replace("]", "\\]");
}
