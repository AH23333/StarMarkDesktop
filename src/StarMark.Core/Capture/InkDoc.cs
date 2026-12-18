#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace StarMark.Core.Capture;

/// <summary>
/// 一块面上的笔迹与编辑历史：<b>画、撤销、重做、清空这四件事的唯一状态</b>（方案 §3.4 的 InkDoc）。
/// <para>
/// 它从前顶着"截图那条链的历史"这个名字。改名不是为了好听：整合之后它是<b>两侧唯一认的载体</b>——
/// 截图与贴图用它，画布那几叠笔迹自 S2 起也归在同一个类型下（§3.4：画布每块屏一份 InkDoc，
/// 归属 SurfaceRole.Board，渲放宿主只是它的窗口）。
/// 叫 "History" 会让人以为它只管撤销，而它同时管着"这一面上现在到底有什么"，那才是别人要读的那一半。
/// </para>
/// <para>
/// 存的是<b>整份快照</b>而不是"动作 + 反向动作"。理由有两条：① 反向动作要每种编辑各写一遍
/// （加一条的反向是删、清空的反向是恢复整叠），任何一处写漏就是"撤销后残留半条"；② 标注数量级很小
/// （一次截图不会画过几百条），快照的内存代价可以忽略，而正确性是白送的 ⇒ <see cref="Clear"/> 能撤销回来
/// 这种细节不需要额外代码。
/// </para>
/// <para>
/// 快照有上限（<see cref="StepsFor"/>，按面给）：有界才敢每画一条就存一份，
/// 也才不会在"画一百条又撤销到底"之后还留着整条链的内存。
/// </para>
/// </summary>
public sealed class InkDoc
{
    /// <summary>
    /// 各面的历史步数上限（<b>一张表两臂，不在两个文件里各写一个数</b>）。
    /// <para>截图/贴图：一次截图不会画过几百条，40 步既够又让"画一百条又撤销到底"之后不留整条链的内存。</para>
    /// <para>画布：这是讲解用的板子，一节课远不止 40 笔。从前它自己那一叠没有上限，
    /// 换到这张表上如果沿用 40，症状是"画了 41 条就再也退不回最早那一条"——
    /// <b>把架构统一做成用户能感觉到的能力缩水，就不算统一</b>。快照存的是引用不是像素，
    /// 200 步 × 几百条标注的代价仍在几百 KB 量级。</para>
    /// </summary>
    public static int StepsFor(SurfaceRole role) => role == SurfaceRole.Board ? 200 : 40;

    /// <summary>这一叠的面归属（撤销跨叠比"谁最后落"、渲放按面选合成臂都要问它）。</summary>
    public InkSurface Surface { get; }

    /// <summary>这一叠能记住多少步（来自 <see cref="StepsFor"/>，界面别处不许自己数）。</summary>
    public int Cap { get; }

    public InkDoc(InkSurface surface)
    {
        Surface = surface;
        Cap = StepsFor(surface.Role);
    }

    private readonly List<IReadOnlyList<Annotation>> _states = new() { Array.Empty<Annotation>() };
    private int _at;

    /// <summary>当前该画出来的那一份标注（顺序＝绘制顺序，后画的盖在先画的上面）。</summary>
    public IReadOnlyList<Annotation> Marks => _states[_at];

    public int Count => Marks.Count;
    public bool CanUndo => _at > 0;
    public bool CanRedo => _at < _states.Count - 1;

    /// <summary>
    /// 这一叠里<b>最后落的那一笔</b>是全机第几笔；空叠给 <see cref="InkOrder.None"/>，
    /// 于是它在任何"谁最新"的比较里都排最后（没画过的东西不该被选中当成"最后落的那一笔"）。
    /// <para>跨叠比的就是这个数：§7 要的是"Ctrl+Z 永远撤当前焦点域内最后落的那一笔"，
    /// 而那一笔可能住在板子的某块屏上、也可能住在这张截图/贴图里。</para>
    /// </summary>
    public long LastOrder => Count == 0 ? InkOrder.None : Marks[^1].Order;

    /// <summary>画了一条新标注。<b>重做栈就此作废</b>：撤销两步再画一条，历史在这里分叉，
    /// 留着旧分支会让"前进"把用户刚画的东西换成一条他没选中的旧线。</summary>
    public void Add(Annotation mark)
    {
        var next = Marks.ToList();
        next.Add(mark);
        Push(next);
    }

    /// <summary>清空。算一步，能撤销回来（误点一下不该丢一整页标注）。已经是空的则不入栈——
    /// 否则连点三次清空要撤销三次才回到有标注的状态。</summary>
    public void Clear()
    {
        if (Marks.Count == 0) return;
        Push(Array.Empty<Annotation>());
    }

    /// <summary>
    /// 把第 <paramref name="index"/> 条换成 <paramref name="replacement"/>——移动 / 缩放 / 旋转的落定都走这里。
    /// <para>仍然只是"再存一份快照"：这就是选快照模型的红利，加一类编辑不需要再写一条反向动作
    /// （反向写漏一处，就是"撤销后残留半条"那种只有真机能看见的缺陷）。</para>
    /// <para>下标越界（撤销之后旧下标失效是常态）静默忽略：界面拿的是一份可能已经过期的选中下标，
    /// 这里抛异常等于把一次普通的按键变成崩溃。</para>
    /// </summary>
    public void ReplaceAt(int index, Annotation replacement)
    {
        if (index < 0 || index >= Marks.Count) return;
        var next = Marks.ToList();
        next[index] = replacement;
        Push(next);
    }

    /// <summary>
    /// 把好几条一次换掉——批量选中一组之后挪动 / 方向键微调的落定（P-288 的选择工具）。
    /// <para><b>只算一步</b>：逐条调 <see cref="ReplaceAt"/> 会把"挪一组"拆成 N 步历史，
    /// 撤销一按只收回一条、半组留在原地——"擦一次只撤一次"（<see cref="EndErase"/>）是同一条规矩。</para>
    /// <para>下标越界（撤销之后旧下标失效是常态）逐条静默跳过；一条都没换成则不入栈——
    /// 与 <see cref="Clear"/> 同一口径：一次空操作不该变成一步空历史。</para>
    /// </summary>
    public void ReplaceMany(IReadOnlyList<(int Index, Annotation Mark)> pairs)
    {
        if (pairs.Count == 0) return;
        var next = Marks.ToList();
        var changed = false;
        foreach (var (index, mark) in pairs)
        {
            if (index < 0 || index >= next.Count) continue;
            next[index] = mark;
            changed = true;
        }
        if (changed) Push(next);
    }

    /// <summary>
    /// 把所有标注整体平移（改选区位置/大小之后，标注要跟着画面走，不能留在旧坐标上跑偏）。
    /// <para><b>刻意不制造一步历史</b>：改的是"取景框"，不是任何一条标注——挪一下框就该能撤销的话，
    /// 撤销栈里根本没有存框的几何，弹回去的只有标注，那会是"标注在、框不在"的半吊子状态。
    /// 快照模型下这是安全的：每条 <see cref="Annotation"/> 不可变，换掉的只是当前那一份列表里的元素引用。</para>
    /// </summary>
    public void ShiftAllBy(int dx, int dy)
    {
        if ((dx == 0 && dy == 0) || Count == 0) return;
        _states[_at] = Marks.Select(m => m.MovedBy(dx, dy)).ToList();
    }

    /// <summary>删掉第 <paramref name="index"/> 条（选中后按 Delete）。算一步，能撤销回来。</summary>
    public void RemoveAt(int index)
    {
        if (index < 0 || index >= Marks.Count) return;
        var next = Marks.ToList();
        next.RemoveAt(index);
        Push(next);
    }

    // ── 橡皮擦的合并撤销：一次拖拭（可能擦掉好几条）只算一步 ──

    private IReadOnlyList<Annotation>? _eraseBase;
    private bool _erasing;

    /// <summary>开始一次擦除拖拭：记下拖拭前的快照。</summary>
    public void BeginErase()
    {
        _erasing = true;
        _eraseBase = Marks.ToList();
    }

    /// <summary>擦除进行中：结果＝起点快照减去 <paramref name="removed"/>（引用身份），直接替换当前状态、不入栈。</summary>
    public void ApplyErase(HashSet<Annotation> removed)
    {
        if (!_erasing || _eraseBase is null) return;
        _states[_at] = removed.Count == 0
            ? _eraseBase
            : _eraseBase.Where(m => !removed.Contains(m)).ToList();
    }

    /// <summary>
    /// 结束擦除：什么都没擦掉则恢复；擦掉了就在当前状态前插回旧快照（一次撤销回到擦除前）。
    /// <para><b>擦除也是一次编辑</b>：与 <see cref="Push"/> 同一条规矩——重做栈就此作废（撤销两步再擦一把，
    /// 留着旧分支会让「前进」把刚擦掉的那条连同一批旧线换回来），且插进来的那一份旧快照同样受
    /// <see cref="Cap"/> 约束（否则每擦一次多攒一份，越擦越深）。</para>
    /// </summary>
    public void EndErase()
    {
        if (!_erasing) return;
        var result = Marks;
        _erasing = false;
        if (_eraseBase is null || result.Count == _eraseBase.Count)
        {
            _states[_at] = _eraseBase ?? Array.Empty<Annotation>();
            _eraseBase = null;
            return;
        }
        var redo = _states.Count - _at - 1;
        if (redo > 0) _states.RemoveRange(_at + 1, redo);   // 丢掉作废的重做分支（同 Push）
        _states.Insert(_at, _eraseBase);
        _at++;
        if (_states.Count > Cap)                             // 有界：丢最早那一步（同 Push）
        {
            _states.RemoveAt(0);
            _at--;
        }
        _eraseBase = null;
    }

    /// <summary>退一步。已在最早的状态时返回 false（界面据此灰掉按钮，而不是点了没反应）。</summary>
    public bool Undo()
    {
        if (!CanUndo) return false;
        _at--;
        return true;
    }

    /// <summary>进一步。</summary>
    public bool Redo()
    {
        if (!CanRedo) return false;
        _at++;
        return true;
    }

    /// <summary>
    /// <b>重做会回来的那一笔</b>是全机第几笔；重做栈空、或回来的那一步是空叠时给 <see cref="InkOrder.None"/>。
    /// <para>为什么不是复用 <see cref="LastOrder"/>：撤销之后 <c>LastOrder</c> 说的是"<b>还留着</b>的那一笔"，
    /// 而跨屏挑"该把哪一笔放回去"要的是"哪一叠回来的那笔最新"。多块屏都撤销过的时候用 <c>LastOrder</c>
    /// 会挑中另一块屏——放回去的东西不是用户刚撤掉的那一笔，比什么都不放更糟。</para>
    /// </summary>
    public long NextOrder => CanRedo && _states[_at + 1] is { Count: > 0 } next ? next[^1].Order : InkOrder.None;

    /// <summary>整条历史丢掉（换选区时调用：底图都换了，旧标注摆在新框里没有任何意义）。</summary>
    public void Reset()
    {
        _erasing = false;
        _eraseBase = null;
        _states.Clear();
        _states.Add(Array.Empty<Annotation>());
        _at = 0;
    }

    private void Push(IReadOnlyList<Annotation> state)
    {
        if (_at < _states.Count - 1) _states.RemoveRange(_at + 1, _states.Count - _at - 1);   // 丢掉作废的重做分支
        _states.Add(state);
        if (_states.Count > Cap) _states.RemoveAt(0);                                           // 有界：丢最早那一步
        _at = _states.Count - 1;
    }
}
