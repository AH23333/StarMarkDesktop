# 开发交接 · Phase C 片135（托盘「贴图组」五键真机收回・覆盖账严格复称）

更新时刻：2026-10-29 00:50（本机）

## 一、这一片做了什么

- <b>真机腿</b>：收片134 交接档「二、欠着与边界」里那两条——p128 五颗托盘键用第二路收回自量（expect 三档 15 行判据全中・CHECK 12/12×3・三语各 18 步），顺带把 #1102 点名的 p128 <c>idle128.ps1</c> 那颗 <c>{0:N1}</c> 潜伏雷先修再跑。账本 ✅P-194 节内插块＋报告 §五百一十七＋本档，同批落地；坑表本批零新增。
- <b>读树腿的形状</b>：staging 逐字复用片128 那副；新腿＝PostMessage 自家托盘窗（<c>TRAY_CALLBACK 0x8001</c>＋<c>WM_RBUTTONUP 0x0205</c>）开菜单 → <c>MN_GETHMENU</c> 全量 32 行 dump → <c>GetSubMenu</c> 结构降两层（父行＝唯一带子菜单的顶行・零文本匹配）→ Esc＋<c>WM_EXITMENULOOP</c> 零点击收单（滞留即 exit 17 拒报成功——卡死的 <c>TrackPopupMenuEx</c> 会堵死 F4／F5）；三态翻面＝F4（0x73）／F5（0x74）两颗全局热键＋pins 复称与行让位当见证。
- <b>量到的</b>：五键 × 三语逐字（<c>pin.groupHide</c>『隐藏这一组／Hide this group／このグループを隠す』・<c>pin.groupShow</c>『显示这一组／Show this group／このグループを表示』・<c>pin.groupThroughOff</c>『这组忽略鼠标／Ignore the mouse for this group／このグループをマウス無視』・<c>pin.groupThroughOn</c>『取消这组忽略鼠标／Stop ignoring the mouse for this group／このグループのマウス無視を解除』・<c>pin.groupClose</c> 渲染关行『关闭这组（1 张）／Close this group (1 pins)／このグループを閉じる（1 枚）』）＋四颗旁证（托盘父行渲染・组行渲染・<c>pin.group.name</c> 渲染・提示卡 <c>pin.card.groupedBody</c> 正文）。正本 <c>D:\StarMarkTmp\p128\run135-zh.txt</c>／<c>run135-en.txt</c>／<c>run135-ja.txt</c>。
- <b>覆盖账严格复称</b>：名册 35 颗——片125 实翻 3＝20・片128 实翻 1（<c>pin.groupLabel</c>）＝21・片131 实翻 3＝24・本片 +4＝<b>28／未见 7</b>；账本沿用「26／未见 9」虚高 2，病根＝片128 报告「20 → 23」（把不在名册的 <c>pin.card.groupedBody</c>／<c>pin.group.name</c> 也计入）；历史原文照旧不动。

## 二、欠着与边界

- <b>capture.card 挂账 7 颗照旧</b>（categoryOcr／copiedBody／copiedTitle／copyFailedTitle／disabledTitle／encodeFailed／failedTitle）：宿主在截图／识字那一路＝点验单⑥那一族。
- <b>观感点验照旧归他</b>（⛔ 替他点头）；归他的还有 #744（WI-82 Phase B 剩余）。
- <b>p128 仪器</b>：idle 尺已按 #1102 修成 <c>{0:F1}</c>；读树腿与 staging 腿三语全绿，正本可用。

## 三、收口读数（本批）

- 文档四闸门＝通过 23／失败 0（改前改后各一回，正本 <c>D:\StarMarkTmp\p128\docgates135.txt</c>）；账本计数器四串＝<b>264／139／125／0</b>・VERDICT OK（插块 ⛔ 立新号故四串不动）。
- 零泄漏核对：CLIPWIT pre==post（三语 TEXTLEN=5 TEXTSHA=2AE09E7F1A7A20A9）・PICS pre==post 各 9 颗（PICS-GUARD 相等=True×3）・收摊三跑各「台上还剩 0 颗 StarMark.UI」。
- 提交：本批只文档腿这一颗；照旧<b>未推</b>（未推 304），⛔ push。

## 四、仪器那一笔（⛔ 产品结论，只欠我自己）

- zh『这组忽略鼠标』是『取消这组忽略鼠标』的子串 ⇒ 菜单行判定一律行集精确匹配，包含式会假命中。
- 负见证在空读数上会空真 ⇒ 判定带非空守卫（读空时负见证不许算中）。
- 读数档名全带 135 后缀，⛔ 覆写片128 旧档；门 0 连趟未过时守门器只静候重试，⛔ 抢跑。

## 五、片136 接续抽验（2026-10-29，七键仍未收回）

- 接手核对：本轮起手与测试结束均为 `main`／`fb98c167b5760f4b842bacf6e71c330bd3c4e879`，工作树当时干净；另一个 StarMark 会话最近六次续接均失败且无工具调用，查询时无活动轮次、排队或后台代理。这不代表其全部历史无人接手。
- 本轮明确构建：`dotnet build StarMark.sln -c Debug -p:Platform=x64 --no-restore`，0 警告／0 错误，48.51 秒；随后运行下列定向命令，68 通过／0 失败／0 跳过。未跑全量或变异台架，未改产品源码。
- 沙盒：数据库与设置分别通过 `STARMARK_DB_PATH`、`STARMARK_SETTINGS_PATH` 指向 `D:\StarMarkTmp\p136`；剪贴板文字／图片采集、自动备份、开机加载组件、本地搜索及自动更新检查关闭。仅在此沙盒切换三语，启动 PID 8144；关闭主窗后进程已退出，同名 `StarMark.UI` 进程数为 0。
- 无选区抽验：英文 `Ctrl+S`、中文 `Enter`、日文 `Ctrl+C` 各一组，都在仍存活的遮罩上读到 `ErrorText`；原始 UIA 正本为 `D:\StarMarkTmp\p136\keyboard-evidence.json`。这只是三组样本，不是三语乘三键九格全覆盖，也不属于上面七颗 `capture.card` 的新增覆盖。
- 拖框前置未通过：三次 SDK `drag` 跨两次截图会话均未形成有效选区，重观察与点击也未使选区成立；尚无证据区分产品、自动化输入或环境原因，不能归因于用户干扰。本轮未进入复制／存图／OCR 的成功出口；未做剪贴板与真实图片目录的前后见证，不宣称已证实零泄漏。
- 七键前置分开记：`copiedTitle`／`copiedBody` 需有效像素编码并写入剪贴板成功；`categoryOcr` 由截图编辑器的 OCR 出口传入。`disabledTitle` 虽有服务闸门，但关闭总开关后托盘三入口被滤掉、对应热键不注册，普通入口不能据此造出该卡，排队／竞态未验证。`encodeFailed` 只对应编码函数因非正尺寸或短缓冲返回 `null`；实际编码异常重新抛出，走 `copyFailedTitle` 加异常正文，不能混算。`failedTitle` 的抓屏、监视器、建窗或裁图故障均未实造。
- 分支证据：`src/StarMark.UI/Services/ScreenshotService.cs`、`src/StarMark.UI/Views/CaptureOverlayWindow.Actions.cs`、`src/StarMark.Integrations/Capture/GdiScreenCapture.cs`、`src/StarMark.UI/MainWindow.Tray.cs`、`src/StarMark.UI/Helpers/SettingsStore.Hotkeys.cs`。以上是源码前置，不是故障分支已上屏的证明。
- 本轮严格覆盖仍为 28／35，未见 7；下一步先取得可靠的有效选区，再补复制与 OCR 真机证据。此次仅向本交接追加读数，未提交、未推送，HEAD 与未推 304 不变；前文片135读数保留原批次归属。

定向命令（在 StarMarkDesktop 根目录）：

```text
dotnet test tests/StarMark.Tests/StarMark.Tests.csproj -c Debug -p:Platform=x64 --no-build --no-restore --filter "FullyQualifiedName~CaptureGeometryTests|FullyQualifiedName~CaptureNoticeWiringGateTests|FullyQualifiedName~CaptureReasonGateTests" --logger "trx;LogFileName=capture-regression136.trx" --results-directory "D:/StarMarkTmp/p136"
```

结果正本：`D:\StarMarkTmp\p136\capture-regression136.trx`。本轮 `--no-build` 使用的是上述本轮成功构建后的同一棵源码，不能将这个前提省略后套用于旧产物。

## 六、片137 接续（2026-10-29・拖框释放终点＋空正文修复＋copyFailedTitle 三语收回）

- 接手核对：起手与收口均为 `main`／`fb98c167b5760f4b842bacf6e71c330bd3c4e879`；查询会话列表时另两颗 StarMark 会话（「StarMarkDesktop前端代码审查报告」「深度自检项目代码」）皆 `cold`・无活动轮次、无排队、无后台代理，本仓工作树只有本会话这一族改动。这不代表其全部历史无人接手。
- <b>拖框释放终点（产品腿）</b>：`src/StarMark.UI/Views/CaptureOverlayWindow.Pointer.cs` 那颗 `Root_PointerReleased` 从前清 `_awaitingRelease` 时用的是<b>最后一次移动事件</b>留下的预览——仪器正本 `D:\StarMarkTmp\p137\pointer-events.txt` 现读 PRESS／MOVE＝(594,625) 而 RELEASE＝(938,828)、`_selection` 仍 0×0。修法＝把归一化／夹回本屏／候选微抖动／画选区那一段抽成 `UpdateRegionDrag`，移动与松开<b>共用同一颗</b>，松开前先按本次释放坐标结算一次。两枚接线证人 `RegionReleaseAppliesItsOwnPositionBeforeConfirmation`／`RegionMoveAndReleaseShareClippingAndCandidateJitterRules` 先红（`release-red.trx`＝2 格全红），撤掉四行临时诊断后 `dotnet build StarMark.sln -c Debug -p:Platform=x64 --no-restore` 0 警告／0 错误 28.99 秒，定向 110 通过／0 失败／0 跳过（正本 `D:\StarMarkTmp\p137\capture-regression137.trx`）。真机正／反向拖框各 344 × 203，`Ctrl+S` 实际落盘两张：`StarMark 2026-10-29 110606.png`（824 字节・344×203・sha256 `2f086c1112a07dae3e0aab0b9022eed7c0ff538ef988bbb90f5636e5188a8a7c`）与 `StarMark 2026-10-29 110753.png`（124434 字节・1200×877・sha256 `a0cbca11c1459c64347c1a35eabc568d3af7ba095abab5913693925d196a0465`）。<b>后一张是微拖后真的保存成功，⛔ 记成「无选区拒绝」的正件</b>；那颗候选点击／微抖动的行为仍未判定。
- <b>失败卡正文空白（产品腿）</b>：独占剪贴板时 `Clipboard.SetContent` 抛的是 HRESULT `0x800401D0` 的 COMException 而 <c>Message</c> 为空，旧 `ReasonOf` 把别人的异常一律塞进 `common.rawValue` ⇒ 卡只剩标题（缺陷图 `D:\StarMarkTmp\p137\copy-failed-ja.png`・324×89・正文那一行什么都没有）。`src/StarMark.Abstractions/Capture/CaptureFailureException.cs` 的 `ReasonOf` 就地收三档：自家异常原样递 `Reason`・`0x800401D0` 交新键 `capture.clipboard.cannotOpen`・其余正文空白交新键 `capture.error.noMessage` 并带 `0x{HResult:X8}`，非空正文照旧走 `common.rawValue`。两颗新键⛔ 进那 35 颗分母。`ScreenshotService.CopyPixelsAsync` 与 `OcrService.TryCopyText` 两出口同批改用 `ReasonOf`，OCR 那颗 `out` 从 `string?` 换成 `LocMessage?` ⇒ 换语言重贴时嵌套那句跟着换。九格先红（`clipboard-reason-red.trx`＝9 格全红），solution 构建 0 警告／0 错误 64.94 秒后定向 133 通过／1 失败——那颗红是 `DialogWordGateTests` 旧计数 `rawValue` 5 颗（迁移后实际 4 颗），精确改 4 并补钉 `ReasonOf` 一颗，⛔ 放宽判据；改口后 `clipboard-reason-green-v2.trx`＝<b>134 通过／0 失败／0 跳过</b>。首跑那颗红留在 `clipboard-reason-green.trx` 里，⛔ 用文件名抹掉它。
- <b>真机腿（三语 × 两出口）</b>：图片复制失败卡与「识字成功→写剪贴板失败」卡都在屏幕上真的贴过并被独立读回——`copy-failed-ja-fixed-v4.png`（324×107）・`copy-failed-zh-fixed.png`（324×90）・`copy-failed-en-fixed.png`（324×90）；`ocr-copy-failed-en-fixed.png`（324×124）・`ocr-copy-failed-zh-fixed.png`（324×107）・`ocr-copy-failed-ja-fixed.png`（324×143）。OCR 那三发实认 66／28／37 字（en／zh／ja），只算「那句正文真的上屏」，⛔ 当识别准确率验收。日志逐条对齐：11:52:10／11:52:56／11:53:43 三发各有 `[Ocr] 写入剪贴板失败`＋完整本地化句子＋提示卡矩形；11:40:49／11:41:56／11:43:39／11:45:03 四发是图片出口。UI 读数正本 `D:\StarMarkTmp\p137\ui-evidence.json`＝20 条・标识 20 颗不重复・每条那颗 `image` 现读都在盘上。
- <b>覆盖账严格复称</b>：名册仍 35 颗——片136 收尾 28／未见 7；本片 `capture.card.categoryOcr` +1＝29、`capture.card.copyFailedTitle` +1＝<b>30／未见 5</b>（`copiedTitle`／`copiedBody`／`disabledTitle`／`encodeFailed`／`failedTitle`）。历史原文照旧不动。
- <b>零泄漏核对</b>：`clipboard-pre.json` 现读 6 颗格式；本片五把独占（`clipboard-hold-ja-fixed-v3`／`-v4`／`clipboard-hold-zh-fixed`／`clipboard-hold-en-fixed`／`clipboard-hold-ocr-fixed`）每把 `before == after` 且都等于 pre，stdout 全部 `HELD … CLOSED`・退出码 0；收摊再拍 `clipboard-post.json`＝6 颗格式・与 pre <b>逐颗摘要相等</b>。OCR 那一把改用 `hold-process` 模式（等 PID 16720 自己退出才松手），理由＝`OcrPipeline.ReadAsync` 全程没有超时上限，45 秒定长锁可能在识别还没写完时先释放、让下一次写覆盖用户原剪贴板。沙盒数据库／设置分别走 `STARMARK_DB_PATH`／`STARMARK_SETTINGS_PATH` 指 `D:\StarMarkTmp\p137`，四把写／删开关照旧关着；`Alt+F4` 正常退出（日志「===== StarMark 进程退出 pid=16720 =====」），收口 `Get-CimInstance` 现读 `StarMark.UI.exe` 进程数＝<b>0</b>，沙盒设置现读 `UiLanguageCode=ja`。
- <b>行尾三族（⛔ 拿 `git diff` 当尺）</b>：`numstat`＝交接档 19/0・`CaptureFailureException.cs` 9/7・`UiStrings.cs` 4/0・`OcrService.cs` 2/2・`ScreenshotService.cs` 1/1・`CaptureOverlayWindow.Pointer.cs` 8/0・`CaptureReasonGateTests.cs` 54/0・`DialogWordGateTests.cs` 2/1・`TwoStageCaptureTests.cs` 38/0。盘上现读（CRLF／LF-only／孤CR）：`CaptureFailureException.cs` 33/0/0（改前 31/0/0）・`UiStrings.cs` 0/3400/0（改前 0/3396/0）・`OcrService.cs` 0/113/0（改前同）・`ScreenshotService.cs` 379/0/0（改前同）・`CaptureOverlayWindow.Pointer.cs` 0/489/0（改前 0/481/0）・`CaptureReasonGateTests.cs` 243/0/0（改前 189/0/0）・`DialogWordGateTests.cs` 0/314/0・`TwoStageCaptureTests.cs` 0/341/0（后两颗改前未记）。本档只追加，删除列＝0。`git diff --check` 对报告那 14 行报 trailing whitespace＝那颗档在 HEAD 里按<b>字节</b>存（blob 现读 CRLF 21626・孤CR 55828・LF-only 24），每一行 CRLF 都被那颗尺读成行尾空白——片135 那次提交同形 24 行（`git diff --check HEAD~1 HEAD -- docs/开发进度报告.md`），⛔ 归责我这一批；交接档那颗走换行归一（HEAD blob＝LF 28・CRLF 0），同一条 `--check` 对它零命中。
- <b>文档四闸门</b>＝通过 23／失败 0／跳过 0 <b>五回全中</b>（追加交接前 `D:\StarMarkTmp\p137\docgates137.trx`・追加交接后 `docgates137-post.trx`・追加报告 §五百一十八后 `docgates137-report.trx`・收口最后一跑 `docgates137-final.trx`・两处改口之后再对盘上最终形状跑一回 `docgates137-close.trx`），filter 原文沿用 `D:\StarMarkTmp\p128\docgates135.py` 那四颗 `LedgerPointerGateTests`／`LedgerStatusNarrationGateTests`／`LivingSourcePointerGateTests`／`FrozenTreePointerGateTests`，⛔ 从「23」倒推身份；五跑都用 `--no-build`，前提＝本轮 solution 构建已成功。
- <b>报告腿</b>：`docs/开发进度报告.md` §五百一十八纯追加（节间一颗 `\r\n\r\n`・`numstat`＝14/0・字节 2846183→2855562・CRLF 21626→21640・LF-only 24 与孤CR 55828 一字未动・sha256 `af8f493095c1306b876e1a84223daaa77425e20aa135afe4fbbf06a697dbb2ef`）。账本 `docs/待决策事项.md` 本批一字未动（现读 1790877 字节・CRLF 8469・LF-only 96・孤CR 13390・sha256 `5d03532a863efa2119393ca80994c126c526109cd8123a83970cd25aa96542ad`＝片135 落盘后那颗），本批新立 0／结案 0 ⇒ 计数器四串⛔ 重跑、⛔ 报新数。
- <b>欠着与边界</b>：`copiedTitle`／`copiedBody` 要真写成功才能收，而本片全程占着剪贴板＝一次都写不进去（⛔ 为收两颗键去覆用户手上的东西）；`disabledTitle` 关总开关后托盘三入口被滤掉、对应热键不注册，普通入口造不出那张卡；`encodeFailed` 只对应 `EncodePngAsync` 因非正尺寸／短缓冲返回 `null`，真编码异常重新抛出走 `copyFailedTitle`；`failedTitle` 的抓屏／监视器／建窗／裁图故障均未实造。观感点验照旧归他，#744（WI-82 Phase B 剩余）也归他。
- <b>提交</b>：本批＝产品五档＋测试三档＋本交接档，照旧<b>未提交、未推送</b>（未推 304＝本轮 `git rev-list --count origin/main..HEAD` 现读），⛔ push。

## 七、片137 仪器那一笔（⛔ 产品结论，只欠我自己）

- <b>观察范围会替我造出「没上屏」的假象</b>：主窗不压住右下角那块时，`get_window_state` 连着三跑只回主窗；把主窗拖到 originX465／originY309 之后，同一颗失败出口立刻带回独立提示卡窗（id 787836・标题随语言变）。所以「SDK 没返回那张卡」⛔ 等于「产品没贴上屏幕」——产品侧的凭据是日志里那颗矩形（`1580,1077 324x107` 一族），缺席的枚举只说明我的观察范围不够。本条未查 SDK 内部实现，⛔ 把它写成 SDK 缺陷。
- <b>按图标位置猜那颗按钮＝会点错</b>：我先按像素猜「识字」，实际点中「贴图」（日志 `[Pin] Pinned：366 × 79`），已 `Alt+F4` 收掉那一颗、该发⛔ 计入 OCR 证据。改法＝先现读 `CaptureOverlayWindow.ToolBar.cs` 的入列顺序（copy→save→ocr，`_pinned` 分支还会多插一颗组按钮），再按那颗顺序定位。
- <b>仪器报错不等于动作没发生</b>：`node_repl` 两次把 `await nodeRepl` 读成 `awaitnodeRepl` 抛 ReferenceError，而 `Ctrl+C` 与 `get_window_state` 其实已经跑完、状态里就有那张卡。⛔ 重放复制（那会再点一次产品出口），改在下一 cell 取<b>已捕获</b>的 `state.screenshots` 单独 save＋emit。
- <b>独占锁的时长要由被等那件事的上限定</b：OCR 链没有超时上限 ⇒ 定长 45 秒的锁是拿我的预算去赌产品的耗时；改成等目标进程退出才释放，锁的边界就跟着真实生命周期走。
- <b>读数档名全带 137 后缀</b>，⛔ 覆写片128／片136 旧档；`--no-build` 那一句的前提（本轮已成功构建同一棵树）要一起写，⛔ 摘掉前提套旧产物。

## 八、片137 补刀（他点头放开剪贴板之后・copiedTitle／copiedBody 三语收回・覆盖账 30→32／未见 5→3）

- <b>这一发为什么归他点头</b>：`copiedTitle`／`copiedBody` 是剩下五颗里唯一「普通操作就能收到」的一对，但它要求截图<b>真的写进剪贴板成功一次</b>＝顶掉他手上那 6 颗格式（含 Chromium 两颗内部格式＋文字＋图片），而探针只存 sha256 摘要、⛔ 落正文＝顶掉之后我没法还原。我把这一格交给他选，他选的是「<b>允许真写一次（推荐）</b>」那一颗（我给的问题句逐字＝「要不要做这一发？」）。⇒ 这一笔是<b>他批准的覆写</b>，⛔ 写成「零泄漏」，也⛔ 外推成「他批准我以后任何覆写」。
- <b>量到的</b>：同一块选区 401 × 59 三语各一发，卡都是 324×90・都落在 `1580,1094`。逐字——ja「スクリーンショット · コピーしました」／「401 × 59 をクリップボードにコピーしました」（日志 12:17:36.9001234）・zh「截图 · 已复制」／「401 × 59 的画面已进剪贴板」（12:18:19.7153280）・en「Capture · Copied」／「401 × 59 is on the clipboard」（12:18:49.6369264）。图片正本 `D:\StarMarkTmp\p137\copied-ja.png`／`copied-zh.png`／`copied-en.png` 三张各自独立读回，日志三行三发一一对上；UI 正本 `ui-evidence.json`＝<b>23 条・标识 23 颗不重复・每条 `image` 现读都在盘上</b>。
- <b>覆盖账（本节为准）</b>：名册 35 颗——「六」那一节收尾是 30／未见 5（那是当时那一拍的读数，原文照旧不动），本节 +2＝<b>32／未见 3</b>，剩 `capture.card.disabledTitle`／`encodeFailed`／`failedTitle`。那三颗的前置照旧写在「二、欠着与边界」与「六」最后那颗 bullet 里（关总开关后托盘三入口被滤＋热键不注册／`EncodePngAsync` 返回 `null` 才叫编码失败／抓屏・监视器・建窗・裁图故障未实造）。
- <b>剪贴板这一笔的账</b>：点头之前先拍 `clipboard-pre2.json`＝6 颗格式・与本片起手那份 `clipboard-pre.json` <b>逐颗摘要相等</b>；三发真写之后 `clipboard-after-copied.json`＝6 颗格式＝`DataObject`＋`Preferred DropEffect`＋CF_BITMAP(2) 401×59・1 位面・32bpp・widthBytes 1604＋`Ole Private Data`＋CF_DIB(8) 94688 字节（sha256 `a06a355d…bdd0fd02`）＋CF_DIBV5(17) 94772 字节（sha256 `7eb24d9f…c9c31fb2`）。⇒ 他原来那 6 颗（13／Chromium RFH token／Chromium URL／16／1／7）<b>确认已被这张 PNG 顶掉</b>，这条就是那句「⛔ 为收两颗键去覆用户手上的东西」被解开之后的样子。
- <b>仪器那一笔（两颗，⛔ 产品结论）</b>：① 旧探针 `clipboard_probe.py` 那颗 `snapshot()` <b>只认 HGLOBAL</b>，而真写之后剪贴板里那颗 CF_BITMAP（format 2）⛔ 是 HGLOBAL ⇒ 当场 `RuntimeError: Format 2 is not readable as HGLOBAL`・退出码 1、证据档⛔ 落（那颗「输出档已存在即拒跑」＋「崩在写盘之前」的形状救了我一次：⛔ 留下半截假证据）。另造 `clipboard_probe2-137.py`＝逐格式先试 HGLOBAL 摘要、试不到再按 GDI 对象读宽高／位面／位深／widthBytes，⛔ 把「我这把尺读不到」写成「屏幕上／剪贴板里没有」。② 沙盒主窗 origin 621,465 时提示卡整块落在窗内 ⇒ `get_window_state(main)` 一次就带回独立卡窗（id 1705358），与「七」那颗观察范围同一族——那颗尺的射程由窗口位置决定，⛔ 由「没返回」推「没上屏」。
- <b>收口</b>：沙盒这颗 PID 16156（`STARMARK_DB_PATH`／`STARMARK_SETTINGS_PATH` 指 `D:\StarMarkTmp\p137`）`Alt+F4` 正常退出・`list_windows` 现读该 app 窗口 0 颗・`Get-CimInstance` 现读 `StarMark.UI.exe` 进程数＝<b>0</b>；文档四闸门在补刀之后再跑一回＝通过 23／失败 0／跳过 0（正本 `D:\StarMarkTmp\p137\docgates137-copied.trx`）；HEAD 仍 `fb98c167b5760f4b842bacf6e71c330bd3c4e879`・未推 304・<b>⛔ 提交、⛔ push</b>。

## 九、片137 补丁门腿（临时改产品码造出那三颗故障分支・收完就地还原并复称）

- <b>为什么只能这么量</b>：`encodeFailed`／`disabledTitle`／`failedTitle` 三颗按「六」与「二」的口径普通操作摆不出来（编码函数只有非正尺寸／短缓冲才交 `null`・关总开关后热键不注册且托盘三入口被滤・抓屏／监视器／建窗／裁图故障没实造过）。这一腿用<b>临时补丁构建</b>把那一支的门强行打开，只为量「那句词能不能上屏」。<b>⛔ 这一腿⛔ 证真实可达性</b>：那三颗在真实操作里走不走得到，照旧登记未验证，⛔ 把补丁门读数写进发布说明。
- <b>三臂的形状与读数</b>（每臂三语各一张卡・九张图全部本地独立读回・日志逐发对上）：
  · <b>encodeFailed</b>＝在 `GdiScreenCapture.EncodePngAsync` 首行之后插一颗魔数臂（`width == 401 && height == 59` 直接交 `null`），走的是真实那颗「编码器交 `null`」的同一个返回口，只是触发条件是我塞的。选区 401 × 59（UIA `SizeText` 现读同值）⇒ 卡 324×90／324×90／324×90：en「Capture · Copy failed／The image couldn't be encoded」（12:24:40.7584132）・zh「截图 · 复制失败／把画面编成图片时失败」（12:25:36.5077925）・ja「スクリーンショット · コピーに失敗しました／画像をエンコードできませんでした」（12:26:02.0460110）。正本 `encode-failed-{en,zh,ja}-patched.png`・那一跑装配 `StarMark.Integrations.dll` sha256 前缀 `03d6bec3`（构建时刻 12:23:03）。
  · <b>disabledTitle</b>＝在 `ScreenshotService.Start` 那颗 `CaptureGate.BlockOf(...)` 之后加一颗环境变量臂（`STARMARK_P137_FORCE=disabled` 时把结果强改成 `CaptureBlock.Disabled`），下面那句 `Report` 与 `CaptureGate.ReasonFor` 一个字没动。卡 324×143／107／107：ja「スクリーンショット · スクリーンショット機能はオフです／先に設定 → 拡張機能 で「スクリーンショット（キャプチャ／貼り付け／文字起こし）」をオンにしてください」（12:28:23.2149612）・en「Capture · Screen capture is turned off／First turn on Screenshot (capture / pin / OCR) in Settings → Extensions」（12:28:46.2306903）・zh「截图 · 截屏功能已关闭／要先在 设置 → 拓展功能 里打开「截屏（截图 / 贴图 / 识字）」」（12:29:06.8153461）。正本 `disabled-{ja,en,zh}-patched.png`。
  · <b>failedTitle</b>＝把那颗 `if (!captured.Ok || captured.Frame is not { } frame)` 多挂一条 `|| STARMARK_P137_FORCE == "grabfail"`。<b>⚠ 这一臂的正文⛔ 等于真实抓屏故障的正文</b>：`Grab()` 其实成功了、`captured.Error` 是 `null`，所以那句走的是兜底那颗 `capture.grab.noFrame`＝zh「系统没有返回画面」／en「The system returned no image」／ja「システムが画像を返しませんでした」；真实故障时那句由抓屏器自己交「键＋实参」。卡 324×90／90／109（12:29:46.2888499／12:30:09.2559235／12:30:32.5669296）。正本 `failed-{zh,en,ja}-patched.png`。
- <b>覆盖账怎么记（⛔ 与真实读数同账）</b>：名册 35 颗——真实操作收到的仍是 <b>32 颗</b>；这三颗记成「<b>补丁门已上屏・真实可达性未验证</b>」，⛔ 写「35／未见 0」。下一手要翻这一格，得先把那三支的真实入口做出来（或在点验单上明写「只能靠补丁门量」），⛔ 拿这一腿当结案。
- <b>还原复称（这一腿最重要的一颗闸）</b>：跑完三臂就地把两颗档改回去——`GdiScreenCapture.cs` 盘上现读 sha256 `bfb1bec138b4c292574e6a0a15e3446c9638f653125e12929cfde799dc067657`＝补丁前基线<b>逐字节相等</b>（CRLF 259→258・LF-only 0・孤CR 0）；`ScreenshotService.cs` sha256 `d4fb4aa7ac928778874ef04cc5557da9532ee64e023a6d10dad02a4e55a46e3e`＝补丁前基线相等（CRLF 381→379）。残留扫描：`TEMP-P137`／`STARMARK_P137_FORCE`／`block137` 在 `src/**/*.cs` ripgrep <b>零命中</b>（⚠ 第一回我用递归 `grep -rn` 扫 `src tests tools`，被 `bin`／`obj` 里的生成副本拖到超时——那颗尺⛔ 会自己筛构建目录，改用带 glob 的尺）。还原后重建 solution＝0 警告／0 错误 29.78 秒，定向证人 `restored-137.trx`＝<b>134 通过／0 失败／0 跳过</b>（两档 `git diff --numstat` 回到本批其余改动之内）。
- <b>沙盒三跑</b>：PID 12628（魔数臂）／11108（`disabled`）／7808（`grabfail`），数据库与设置仍指 `D:\StarMarkTmp\p137`，四把写／删开关照旧关着；三跑都 `Alt+F4` 正常退出、`list_windows` 现读该 app 窗口 0 颗、`Get-Process StarMark.UI` 计数 0。UI 正本 `ui-evidence.json`＝<b>32 条・标识全不重复・每条 `image` 现读都在盘上</b>（其中 9 条带 `-patched` 尾缀＝这一腿）。
- <b>仪器那一笔</b>：① 提示卡那颗复用窗只在<b>主窗压住右下角那块</b>时才被 `get_window_state` 带回来——本腿先把主窗拖到 originX825／663 与 744／444 再按 F1，九发一次都没漏；② 按钮一律按 UIA 身份点（`ID: SettingsButton`／`ID: LanguageSelect` 现读那颗 index 再点），语言弹层按那颗 200×180 独立窗的截图像素选行，⛔ 再按图标位置猜；③ 一次 `computer.click` 落在 (1103,20) 实际打开了「使用说明」弹层（那颗 `？`），Esc 收掉后改用元素身份——像素猜按钮这件事本批犯过两次，第二次才改成现读。

## 十、片137 可达性腿（把「键未摘而开关已关」那一格从⛔ 量过翻成量到了）

- <b>为什么这一腿值得单独跑</b>：「九」把 `disabledTitle` 记成「补丁门已上屏・真实可达性未验证」，而「能不能不靠补丁走到那一支」这件事本批一直⛔ 量过——账本里那颗欠项写的就是「开关改动那一拍会不会留下『键未摘而开关已关』的窗口・⛔ 量过」。这一格用还原后的构建就能量，⛔ 留在「未验证」里＝把我的懒惰写成产品的边界。
- <b>读数（正本 `D:\StarMarkTmp\p137\reachability137-读数.txt`）</b>：宿主＝本批还原后重建的那颗装配（`StarMark.UI.exe` mtime 12:34:06・PID 4084・<b>⛔ 任何环境变量门</b>）。① 基线：按 F1 ⇒ `get_window_state` 带回 `WinUI Desktop` 遮罩（键在册）。② 在 设置 → 拓展功能 把那颗截屏开关关掉（取法＝现读 UIA：`ID: CaptureStatusText` 那颗<b>前面</b>那颗 `切换开关`，⛔ 按像素猜），状态句当场转成「オフ：切り出しを開始する 3 つのキーはシステムに登録されず（F1、F3、未割り当て は前面のウィンドウに戻ります）、トレイの 3 項目も消えます。既にデスクトップに貼った画像は無傷で…」。③ <b>再按 F1 ⇒ `get_window_state` 只回 `StarMark` 一颗窗</b>：遮罩没起、提示卡也没出；日志 12:38:17～12:39:05 那三行「设置已保存」之间<b>一颗 `[Screenshot]` 都没有</b>＝`Start()` 根本没被叫到。④ 再开回来：状态句转「オン：切り取り F1・貼り画像 F3・文字認識 未割り当て（これは現在本当に効いているキー割り当て…）」⇒ F1 遮罩再次起（<b>双向都活</b>，⛔ 只量一个方向就下结论）。
- <b>判语（⛔ 产品结论，只欠我自己那一半）</b>：`CaptureGate.RegistersHotkey` 与 `ShowsTrayItem` 是<b>同一颗判据、两个读者</b>，而两个读者都在设置保存那一拍现投影 ⇒ <b>稳态下 `capture.card.disabledTitle` 没有入口</b>，那句词只能靠补丁门量到。这一格从此前的「⛔ 量过」翻成「<b>量到了・结论＝无入口</b>」；「九」那句「真实可达性未验证」对这颗键而言现在有了具体形状＝<b>已量到无入口</b>，⛔ 再写成一句空欠项。
- <b>要翻这一格得先定产品取向（归他）</b>：要么给一条「关着也注册」的哑键——设计注释明确反对（F1／F3 是裸功能键，替一个关掉的功能继续占着＝所有软件永久失去 Help／截图键，比「按了没反应」更糟）；要么就像现在这样把解释留在设置页那颗状态句里（它已经把「去哪打开・哪些键会还给系统」讲清）。我这一腿⛔ 替他裁这一条，只把「有没有入口」这件事量成读数。
- <b>沙盒还原</b>：`CaptureEnabled` 现读 `True`（关掉又开回来了）、`EnableTray=False`、`MinimizeToTray=False`、`UiLanguageCode=ja`；PID 4084 `Alt+F4` 正常退出、`Get-Process StarMark.UI` 计数 0。产品源码这一腿<b>一个字没动</b>（`git status` 仍只有本批那 10 颗改动），文档四闸门＝通过 23／失败 0／跳过 0（正本 `D:\StarMarkTmp\p137\docgates137-reachability.trx`）。

## 十一、片137 账本回写（那颗「⛔ 量过」的欠项现在有形状了）

- <b>动了哪一档</b>：`docs/待决策事项.md` 里 <c>P-194</c> 那一节的那颗子行「顺手挖到的一格欠项」之后，<b>就地插一颗同形子行</b>（`  · ` 起首・一行），写「片137 把那一格量到了」＋四件事：基线 F1 起遮罩・关掉开关后 <c>CaptureStatusText</c> 那句当场转・再按 F1 屏幕上什么都没发生（日志连一颗 <c>[Screenshot]</c> 都没有）・再开回来又起（双向）。结论收窄成「<b>稳态与改动那一拍都没有入口</b>」，并把「要把它变成用户真能看见的一句话」显式交成产品取向（哑键 vs. 设置页状态句），⛔ 我替这一格裁。
- <b>插法的闸门</b>：锚＝那颗子行句尾的原文（现读整档 <b>恰一颗</b>）＋锚后两颗字节必须是 <c>CRLF</c>；插入体由 <c>D:\StarMarkTmp\p137\ledger137-insert.md</c> 那份 LF 草稿转成 CRLF 后<b>按字节</b>拼（⛔ 文本模式重写整档——那颗档三族行尾并存：CRLF 8469・LF-only 96・孤CR 13390）。复称＝改后 CRLF 8470（＋1）・LF-only 96（等）・孤CR 13390（等）・`git diff --numstat`＝<b>1／0</b>（只增不减）・锚仍恰一颗・新行恰一颗；新档 sha256 `ca4916bafe2fc835e12f926f3de4c1c3979ab34fab5ce8fa5f68efb0e239099b`。
- <b>本笔新立 0／结案 0</b> ⇒ 账本计数器四串⛔ 重跑也⛔ 报新数（那颗尺的读数归它自己的批次）；文档四闸门＝通过 23／失败 0／跳过 0（正本 <c>D:\StarMarkTmp\p137\docgates137-ledger.trx</c>・那一跑读的是盘上最终形状，含本节与报告那四条追加）。⛔ 提交、⛔ push（未推 304・HEAD `fb98c167b5760f4b842bacf6e71c330bd3c4e879`）。

## 十二、片137 编码臂腿（把「普通操作走不到」从一句我相信落成一把会红的尺）

- <b>这一腿问的是什么</b>：「九」把 `encodeFailed`／`failedTitle` 记成「补丁门已上屏・真实可达性未验证」，「十」把 `disabledTitle` 量成了「稳态与改动那一拍都没有入口」。剩下这两颗⛔ 是真机能摆的（摆出来要拆掉一道守卫），所以这一腿换成<b>读码＋证人尺</b>：先追清「到底有哪几处会把像素交给那颗编码器」，再把这件事钉成有人改坏就红。
- <b>读码追到的调用点（三处・⛔ 两处）</b>：`CaptureOverlayWindow.Actions.cs` 那颗 `Commit(CommitAction.Copy)` 交 `final.Width, final.Height`（`FinalPixels()` 三条返回路）、`ScreenshotService.CopySelectionAsync` 交 `crop.Width, crop.Height`（`TryCrop` 的裁块）、以及<b>先前一直没算进来的一颗</b>＝`CanvasService.SnapshotToClipboard` 交 `shot.Width, shot.Height`（画布快照・category 是 `settings.extend.canvasTitle`）。三处的宽高与缓冲各由这些守卫兜着：`AnnotationPainter.Render` 的 `if (width <= 0 || height <= 0) throw new CaptureFailureException(LocMessage.Of("capture.canvas.badSize", width, height));`、`BitmapTransform.Crop` 的 `if (w <= 0 || h <= 0) throw ... "capture.geom.cropEmpty"`、`LayeredCanvasWindow` 构造函数那颗 `if (boundsPhys.Width <= 0 || boundsPhys.Height <= 0)`（`Width`／`Height` 是 get-only・建完就⛔ 会变），缓冲则一律由被问的那颗档自己按 `width * height * 4` 现配（`GdiScreenCapture` 那两处分配点），截图态的宽高下限另有 `MinSelectionSide = 3` 与 `Intersect` 那句 `if (right <= left || bottom <= top) return null;`。⇒ <b>结论：`encodeFailed` 结构不可达</b>，它是防御枝而⛔ 一条有人能走到的路。
- <b>落的两把证人</b>（`tests/StarMark.Tests/CaptureReasonGateTests.cs`・定向集从 134 变 <b>136</b>）：`EncodeFailureArmCallSitesAreTheThreeGuardedOnes`（用 `SourceGate.ReadRepoUnder("src")` 现读「哪几颗档里有 `CopyPixelsAsync(`」并把那颗<b>档名集合</b>钉成三颗，再逐颗钉上面那些守卫原文）＋`TheEncodeFailureRulerItselfBitesOnAKnownShape`（⛔ 死尺：注入一颗已知调用形状必须命中、注释里那颗冒充的串必须被抹掉、被问的七颗档现读都⛔ 像空档）。
- <b>变异臂两颗（新尺首跑全绿⛔ 算证过）</b>：M1＝把 `AnnotationPainter.Render` 那颗 `badSize` 守卫从盘上删掉 ⇒ 红的正中 `EncodeFailureArmCallSitesAreTheThreeGuardedOnes`，另一颗照绿（维度分得开・正本 `D:\StarMarkTmp\p137\encode-arm-m1.trx`）；M2＝在 `OcrService.cs` 里加一颗假调用点 ⇒ 同一颗尺红在 `Assert.Equal() Failure: Collections differ`（集合那一维真的在数・正本 `encode-arm-m2.trx`）。正件首跑 `encode-arm-green.trx`＝2／0，两臂还原重建后 `encode-arm-final.trx`＝<b>136／0／0</b>。
- ⚠ <b>这一腿最痛的一课（还原判据＝sha 逐字节相等）</b>：M2 的落地脚本用 `ob[:-1] + decoy + "}\n"` 拼档尾，多塞出一颗 `}`；还原时只按原样删掉 decoy ⇒ 盘上 sha 停在 `f92269e2…` 而⛔ 等于基线 `d18fd367…`，靠<b>改前先记 sha・改后再复称</b>当场抓回（补一刀去掉那颗多余括号才回到基线）。M1 更阴：删掉守卫后把同一行插回 `var output = ...` 之前，句子一字不差、功能等价，但守卫的<b>顺序</b>变了 ⇒ sha `431afd4f…` ⛔ 等于基线 `7f9c4a43…`，最后用 `git show HEAD:` 的字节写回才对上。⇒ 「看起来一样」「能编译」「测试全绿」三样都⛔ 是还原的凭据，<b>只有 sha 相等是</b>；变异臂的还原腿一律「改前记 sha → 改 → 跑 → 还原 → 复称必须等于那颗记下的数」。
- <b>`failedTitle` 那一颗的读数形状（⛔ 真机・⛔ 补丁）</b>：它的三条出口都是<b>需要外部故障</b>那一类——`GdiScreenCapture.CaptureVirtualScreen` 有八颗失败返回（`capture.grab.zeroSize`／`tooLarge`／`noScreenDc`／`noMemoryDc`／`noBitmap`／`blitFailed`／`readPixelsFailed`／`failed`）、`WindowInterop.ListMonitors()` 交回空表、以及建 `CaptureOverlayWindow` 抛异常那一条。正常桌面会话里用户操作⛔ 能叫到它们（拔屏／分辨率切换／GDI 资源耗尽才算），本机⛔ 实造 ⇒ 这颗键的"真实可达"记成「<b>代码上可达・需外部故障・⛔ 本机实造</b>」，而「九」那张补丁卡量到的正文是兜底那颗 `capture.grab.noFrame`（`Grab()` 其实成功、`Error` 为 `null`），两件事⛔ 混写。
- <b>覆盖账照旧口径</b>：真实操作收到 <b>32</b> 颗；`encodeFailed`＝结构不可达（现在有一把尺守着）、`disabledTitle`＝已量到无入口、`failedTitle`＝可达但需外部故障——三颗都⛔ 算「真实上屏过」，补丁门那九张卡单独记档。
- <b>收口</b>：solution 重建 0 警告／0 错误 40.43 秒；`git status` 仍只有本批那 11 颗改动（`AnnotationPainter.cs` 与 `OcrService.cs` 都回到各自基线字节）；文档四闸门＝通过 23／失败 0／跳过 0（正本 `D:\StarMarkTmp\p137\docgates137-encodearm.trx`）；HEAD 仍 `fb98c167b5760f4b842bacf6e71c330bd3c4e879`・未推 304・⛔ 提交 ⛔ push。

## 十三、片138 选区判据腿（「太小」那句为什么从没响过——答案是一颗参数递错了）

- <b>这一腿干了什么</b>：把片137 挂着的那句"`capture.select.tooSmall` 整条账本命中 0 次"从"仪器摆不出"翻成<b>产品缺陷＋已修</b>（✅P-264），并顺手判掉同一枝里那句"候选微抖动仍未判定"。
- <b>破局那一发手势长什么样（下一手要复现照这个来）</b>：⛔ 需要亚像素控制——只要<b>横向拖一条</b>（起点与终点同一行）就得到一条高 0 的选区。仪器换算现读：主窗/遮罩那颗截图 1228×768 对应物理 1920×1200 ⇒ 图像 1 px＝物理 1.5625 px，所以图像 (400,400)→(464,400) 就是物理 (625,625) 起点、100×0 那一条（产品自己的角标把这两个数念了出来，⛔ 我算的第二真源）。
- <b>修完之后哪里变了</b>：不对称细条（一边 ≥3、一边 <3）在<b>松开那一拍</b>就被 `ShowError` 挡下并挂角标；两边都 <3 仍走"按在候选上＝确认候选／按在空白＝静默清掉"那一枝（注释里那句分工照旧成立，真机读回 `SizeText`＝候选窗自己的尺寸）。提交那一拍（`Actions.cs`）现在也真会拒——两颗读者一字未动，是判据学会了看选区自己。
- <b>⛔ 别再把"全量全绿"当这一格的凭据</b>：这一格坏在<b>读者怎么递参</b>，而单测一直按契约递对的参数 ⇒ 6615 全绿与它⛔ 相关。新钉的那颗 `TwoStageCaptureTests.BothSelectionGatesHandTheMonitorAndTheGuardMeasuresTheSelection` 才是这一维的证人；改这两行调用点必红。
- <b>两颗仪器雷（本批现场踩到，下一手先读这两条）</b>：
  · <b>绿的那棵树⛔ 等于屏幕上那棵树</b>：改完 Core 只跑 `dotnet test` 会绿（它测自己那份拷贝），而 UI 输出树里那颗 `StarMark.Core.dll` 还是旧的（本批现读 `49ba83ae`・12:54 ↔ 已修 `c622f0ac`・13:24）⇒ 起沙盒前必须整解决方案重编，并<b>逐颗比 UI 输出树里那颗依赖 dll 的 sha == src 输出那颗</b>。同族第四犯（前三次见名册 435／480／799）。
  · <b>`list_windows` 会漏掉遮罩那扇窗</b>：F1 之后 SDK 只回主窗，我差点判成"热键没生效"；用 `EnumWindows` 现读那颗 pid 的可见顶层窗才看到 1920×1200 那一扇（hwnd 每跑都变，取号⛔ 猜）。⇒ 量遮罩之前先 EnumWindows 拿 hwnd，再 `get_window`＋`get_window_state`（坐标输入之前必须先取一次 state，否则 SDK 直接拒）。
- <b>还欠的（⛔ 假装收完）</b>：① `capture.select.offscreen` 仍⛔ 真机量到——它的前置是"与整块屏完全不相交"，而释放前选区已被 `Intersect(…, _monitor)` 夹回本屏 ⇒ 代码上可达・真机摆不出・⛔ 本机实造，与 `encodeFailed` 同格处置；② 多屏那一途（跨屏拖选、每屏各起一扇遮罩）本批⛔ 碰——本机只有一块 DISPLAY1；③ 那两句的<b>观感</b>（措辞那颗「的」与"松开就响"的手感）归他点验，我⛔ 改语言表原文。
- <b>本批读数</b>：先红 `toosmall137-red.trx` 3／1 → 改后 `toosmall137-green.trx` 112／0／0；解决方案重编 0 警告／0 错误 33.09 秒；账本计数尺双跑 264/139/125 → 265/140/125（VERDICT OK）；沙盒三跑 pid 3060／5232／20008 全部 `Alt+F4` 退出、进程数 0、窗口数 0；读数正本 `D:\StarMarkTmp\p137\toosmall139-读数.txt`。

- <b>全量收口</b>：`dotnet test StarMark.sln -c Debug -p:Platform=x64 --no-restore` ＝ <b>6617 通过／0 失败／0 跳过</b>（16 m 56 s・正本 `D:\StarMarkTmp\p137\fullclose138.trx`），基线 6615（片137 收口那颗）⇒ 差 +2 恰＝本批两颗新证人。⚠ 顺序：全量跑在文档三档最后追加<b>之前</b>，文档那一维由四闸门 23 格在追加之后单独复称（`docgates138-close.trx`）——下一手要拿"全量＋文档改动同一棵树"的读数，得再跑一次全量。

- <b>修完之后那颗正向对照（⛔ 让「改了判据」停在「没把正常操作一起改坏」这一步）</b>：同一具沙盒（pid 6436・已修那颗 `StarMark.Core.dll`）再走一发正常拖框：图像 (300,250)→(500,400)＝200×150 图像像素＝物理 313×234，`Ctrl+S` 之后日志 `[截图] 已存图：313 × 234` ＋ `[提示卡] 已贴上屏幕：截图 · 已存图（1580,1077 324x107）`，而落盘那颗 PNG 的 IHDR 现读<b>313 × 234</b>（两颗通道各数一次：日志那句与档头字节）。⇒ 正常选区照旧交得出去・缩放换算与产品自己念出来的数对上（图像 1 px＝物理 1.5625 px）。⚠ 另两格本具沙盒⛔ 摆得出：跨屏「大半在屏外」那一档（本机只有一块 DISPLAY1，指针出不了屏）与贴图态那条细条（要走 `Commit` 那颗 `!_pinned` 分支，本批⛔ 量）⇒ 照旧登记⛔ 真机读数，⛔ 拿单测绿顶掉。正本 `D:\StarMarkTmp\p138\regress-normal-selection-读数.txt`。

- <b>贴图态那一腿的半格读数（⛔ 把仪器的 limit 写成产品的错）</b>：F3 起贴图模式遮罩→拖一条正常框→松手，日志「[贴图] 已钉住：313 × 234（共 1 张，上限 12 张）」＋「贴图 · 已钉住」卡上屏，`EnumWindows` 现读那扇贴图窗矩形＝<b>(469,391) 313×234</b>＝释放那一块的原样（图像 300→469・250→391）⇒ 松手即钉那一途按 placement 精确落位，本批改的那颗守卫⛔ 伤到它（贴图态走 `!_pinned` 另一颗门）。另半格⛔ 判定：贴图 body 上「未拿笔拖动＝移动整张」（`Pin.cs` 与 `Pointer.cs` 两处注释都这么声明）我两发 drag （快・慢各一发）之后贴图矩形两次现读⛔ 动、截图里也⛔ 有笔迹——但<b>⛔ 就此判产品</b>：那扇窗是我用 `EnumWindows` 拿到的 hwnd 手工绑给 SDK 的（`list_windows` 认不到它，见上「两颗仪器雷」第二条），随后同一扇窗上 `click` 先报 `call get_window_state before issuing coordinate input`、显式带 `screenshotId` 又报 `unknown screenshotId` ⇒ <b>我那两发输入到底有没有落到这扇窗⛔ 证成</b>。已排除两条：贴图窗 exstyle＝`0x80`（只 TOOLWINDOW・⛔ WS_EX_TRANSPARENT）⇒ ⛔ 鼠标穿透；截图⛔ 有笔迹 ⇒ ⛔ 默认亮了笔。⇒ 这一格照旧登记⛔ 真机读数（观感类，归他点验最省），⛔ 立缺陷、⛔ 进发布说明。可复用一条：<b>手工 `get_window(hwnd)` 绑来的窗可以读、⛔ 可靠写</b>——要往某扇窗打坐标，先问它在不在 SDK 的注册表里（＝`list_windows` 认得它吗）。正本 `D:\StarMarkTmp\p138\pinmode138-读数.txt`。

## 十四、片138 可访问名腿（截图工具条那 16 颗按钮第一次念得出自己是谁・✅P-265）

- <b>为什么会撞上</b>：想量 PU（标注越框被裁）就得"按名字指到那颗画笔"，而 UIA 树里工具条 16 颗全是裸「按钮」——图标做 `Content`、只挂了 `ToolTip`。⇒ 下一手⛔ 想按名字点工具条，先确认这颗已办（本批）。
- <b>改了什么（只一行＋一颗 using）</b>：`CaptureOverlayWindow.ToolBar.cs` 的 `IconButton` 里，挂完 `ToolTipService.ToolTipProperty` 之后，把<b>同一颗</b> `tip` 再挂一次 `AutomationProperties.NameProperty`。⇒ 名字与悬停说明⛔ 两份文案；走 `LocText` 那份名单，换语言跟着重贴（真机 zh 跑念出的就是 zh 整句）。
- <b>下一手要接着办的两格（都在本档别处也挂了号）</b>：① 其余代码建的图标按钮（画布工具条、设置页那几排）同病嫌疑——现读口径＝`grep -rn "AutomationProperties" src/StarMark.UI --include=*.cs`（改前零命中），办之前先量"哪几排在 UIA 里念不出"，⛔ 凭档名猜；② PU 那一格要真机判，得<b>先按一次弹层把它关掉再画</b>（点工具那颗会开颜色／粗细栏，第一发按下被 light-dismiss 吞掉），且⛔ 把 Ctrl+S 排在补画之前（提交会关窗，hwnd 当场失效）。
- <b>仪器课（本腿三颗，都已进名册）</b>：`SourceGate.Code(x)` 收的是<b>文件正文</b>⛔ 路径（我把路径递进去，断言扫了那颗路径串，红得⛔ 代表产品）；变异臂还原只认 sha 逐字节（`12dc6cf5b81cf0c7…` 前后相等才算）；整解决方案重编＋比对 UI 输出树里那颗依赖 dll 的 sha，才允许起沙盒。
- <b>读数</b>：0 警告／0 错误 16.51 秒・定向 23／0（`a11y138-green2.trx`）・变异臂 1／22（`a11y138-mut.trx`）・真机前后各一跑（改前树＝裸「按钮」×16，改后＝16 颗各有整句名）・沙盒两跑退出后 `StarMark.UI` 进程数 0。正本 `D:\StarMarkTmp\p138\a11y138-读数.txt`。

## 十五、片139 画板工具条那一排（✅P-265 普查交回的第二宿主・两处各一行・真机 29 颗念得出）

- <b>普查怎么做的（下一手照这个口径，⛔ 起窗猜）</b>：现读代码里所有「用代码造出来的按钮」的 `Content` 是什么——带文本的（`MainWindow.Status.cs` 那颗、`BoardWindow.cs` 那五颗 `Word(...)`）名字白送；纯图标的才要办。结果只剩画板那两排：`CanvasToolbarWindow.xaml.cs` 的 `BuildShapeButtons`（五颗图形）与那一排色点（`Content` 是一颗圆 `Border`）。
- <b>已一并办到的（⛔ 再去找第二出口）</b>：截图那三排选择栏（图形栏／颜色点／粗细点）在 `CaptureOverlayWindow.Pickers.cs` 里，走的是<b>同一颗</b> `IconButton` 工厂 ⇒ ✅P-265 那一行已经覆盖它们。
- <b>改法与那颗坑</b>（<b>本节这条已被片140 改口</b>：这颗窗口⛔ 挂 `LocText.SetMessage`，那版被自家闸门 `CanvasBarWordGateTests` 全档禁掉；现在写的是「两处各登记键＋没渲染的实参，取词落在 `Refresh` 体内」）；图形那句的实参里嵌着工具名 ⇒ <b>必须交没渲染的那颗 `LocMessage`</b>，交成品字符串就是「换语言它一个字都⛔ 动」（✅WI-36／✅P-181 同一条口径，本批是它第三次咬人）。
- <b>真机口径</b>：改后 29 颗逐颗念得出（正本 `D:\StarMarkTmp\p138\canvas-a11y-139-读数.txt`）；改前那一半在片140 <b>补上了，而且⛔ 动 HEAD 树</b>：把取词那一行就地摘掉重编＝改前那一版的形状，UIA 现读 29 颗里恰 11 颗名字空（五颗图形＋六颗色点）；还原重编＝0 颗空 ⇒ 两半各有一跑、同一把尺。
- <b>起画布的前置（省下一手一次空跑）</b>：沙盒那颗 `CanvasEnabled` 默认在<b>副本</b>里是 false，不改它 Ctrl+Alt+D 只会回一句「屏幕画布已关闭」（那颗键是 `canvas.notice.boardClosedTitle`／`boardClosedBody`，本批顺带量到它真上屏说话）；改的是 `D:\StarMarkTmp\p137\settings.json`，他真设置档⛔ 动。
- <b>还欠的</b>：任务 #13（PU 那一格・⛔ 本具仪器在标注阶段建不起一笔，「撤销」三跑都照旧 disabled，正本 `D:\StarMarkTmp\p138\pu138-读数.txt`）・任务 #16（画板那块「写闸拒了」面板的三语逐字・只改沙盒副本里那颗 `board.loaded` 的回话，⛔ 动产品源码）。

## 十六、片140 画板工具条那一排的机制改口＋前后复称（自家闸门否掉第一版・同一把尺改前后各一跑・活口换语言四跑）

- <b>改口</b>：第十五节那两行 `LocText.SetMessage(button, 名字属性, …)` 被 `CanvasBarWordGateTests` 按整档禁掉 ⇒ ⛔ 放宽闸门，按它指出的机制重写：建条时登记「键＋没渲染的实参」两颗，取词落在 `Refresh` 体内那一发 `AutomationProperties.SetName(button, message.Render())`（这颗窗口的重贴节拍已经是 `Locale.Changed += Refresh`）。
- <b>证人跟着改口・两臂各红一颗</b>：登记颗数恰二・全档那颗名字调用恰一・且<b>必须落在 `Refresh` 体内</b>。臂一＝摘掉取词那一行 ⇒ 1 失败／23 通过；臂二＝把同一行挪进构造期（全档颗数照旧一颗）⇒ 也红，红在体内那一颗。两跑后按字节还原（sha 逐位相同・numstat 删除列 0）。
- <b>仪器那一笔（省下一手一次空跑）</b>：这扇窗用 Windows 自带的 UIA 客户端程序集就能读（PowerShell `Add-Type`），⛔ 装任何第三方件；两个坑：①画板工具条是 `WS_EX_TOOLWINDOW`（扩展样式 0x88）⇒ Computer Use 的名册不带它（`list_windows` 只回主窗、`get_window` 报句柄失效）；②UIA 自己报的句柄≠`EnumWindows` 那颗（现读 1574402 对 0x180602），拿后者 `FromHandle` 必抛 `ElementNotAvailable` ⇒ 先按 RawViewWalker 遍历桌面 children、用类名 `WinUIDesktopWin32WindowClass` ＋名字认出那扇窗再下钻。换语言那一发同理：按 `AutomationId=LanguageSelect` 认那颗组合框，<b>按序号</b>选条目（把中文词写在命令行会被 PS 5.1 按 ANSI 拆）。
- <b>读数</b>：改前（就地摘掉取词那一行重编）＝29 颗里恰 11 颗名字空（五颗图形＋六颗色点），还原重编＝0 颗空；活口 zh→en→ja→zh 四跑每次 29 颗一颗不落，英文态条子自己变宽 1099×90 → 1302×106。定向 103／0／0・整解决方案重编 0 警告／0 错误・沙盒退出后窗口 0 进程 0・正本 `D:\StarMarkTmp\p139\canvas-a11y-140-读数.txt`。
- <b>还欠的</b>：任务 #13（PU 那一格・⛔ 本具仪器在标注阶段建不起一笔）・任务 #16（画板那块「写闸拒了」面板三语逐字）・任务 #17（`canvas.notice.boardClosedTitle`／`boardClosedBody` 三语逐字・零补丁，把沙盒副本那颗 `CanvasEnabled` 折回 false 就走到）。

- <b>片140 收口读数</b>：`dotnet test` 带 `--logger` 那一跑（trx 名 `fullclose140b.trx`）＝ 失败 0／通过 6619／总计 6619（474.8 秒・trx 逐颗清点 Passed 6619／Failed 0／NotExecuted 0／Skipped 0），正本 `D:\StarMarkTmp\p140\fullclose140b.trx`。⚠ <b>两半分开记</b>：这一跑的读数出自<b>写下本条之前</b>的那棵树（代码已定稿、文档还没有这一条）；本条落盘后重跑的是<b>文档闸门那一档</b>，颗数与结果记在 `D:\StarMarkTmp\p139\canvas-a11y-140-读数.txt` 档尾，⛔ 把「全量 0 红」说成覆盖了改文档之后的树。

## 十七、片140 零补丁收「屏幕画布已关闭」三语逐字（任务 #17 结案・成对判据自己算・提示窗正文住在子 bridge 窗）

- 走法：把我那副本 `CanvasEnabled` 折回 false（三语各起一颗设置副本，⛔ 动他真档）→ 一发 Ctrl+Alt+D → 后台 watcher 盯那颗提示窗<b>可见性 False→True 那一翻</b>就抓 UIA 正文（那颗提示 10 秒自己消失、分两次工具调用一定扑空）。
- 三语逐字已收（见报告第五百二十三那条，正文与 `UiStrings.cs` 现读渲染<b>九格全对</b>；两臂验尺：跨语言比⇒3 红、换实参⇒1 红）。顺带收到那颗提示自己的第三行 `card.hint.plain`（三语各一颗，停留秒数那颗槽填的是 `KeepSeconds`＝10）。
- 仪器那一笔：①顶层句柄 `FromHandle` 对提示窗只回一颗空 Pane，正文在子窗 `Microsoft.UI.Content.DesktopChildSiteBridge` 上；②本机 python 的 `SendInput`（键）打不动那颗全局热键——`rc=1`、`sizeof(INPUT)` 修成 40、前台已确认、两侧都 Medium，而 Computer Use 同一发打得动 ⇒ 这条⛔ 是产品结论，是<b>我这具仪器的边界</b>，任务 #19 起手前先解决它。
- 收口：三跑各退出后进程数 0・`StarMark*` 计数 0・⛔ 改产品源码⛔ 动真设置档・正本 `D:\StarMarkTmp\p140\boardclosed-140-读数.txt`。
- <b>还欠的</b>：任务 #13／#19（PU 那一格——真鼠标注入这条新腿先要过 `SendInput` 那颗）、任务 #16（画板「写闸拒了」面板三语逐字・只改沙盒装配里那颗 `board.loaded` 的回话）。

## 十八、片140 画板「写闸拒了」面板三语逐字（任务 #16 结案・临时补丁门只改装配副本・九格成对）

- 走法（下一手照这个）：`patch_bridge_gate.py patch` 只把<b>装配副本</b> `Assets/Boards/board-bridge.js` 那句 `board.loaded` 回话改成 `elements: writable + 1` ⇒ 宿主三颗数对不上；`board_leg.py` 用 `STARMARK_START_BOARD=last` 起画板窗（托盘那一条 `OpenBoardsWindowAsync`，⛔ 另起主人）；额度＝`BoardPolicy.ArmRetryBudget = 1` ⇒ 拒两次就开口。跑完 `restore`，sha 逐位复称相等。
- 三语逐字已收（三串 × 三语＝9 格全对，正本 `D:\StarMarkTmp\p140\stuck-screen-140.json`；机制与读数正文见报告第五百二十四）。
- ⚠ 一颗⛔ 写成缺陷的读数：UIA 树里那三行各重列 5 次（连 web 侧五颗按钮一起重）＝同一子树被多个宿主层重列，屏幕上只有一颗面板（截图为证）⇒ 「树里数到几颗」⛔ 等于「屏幕上有几颗」。
- 仪器那一笔：①这扇窗的 XAML 正文只有 Computer Use 那把 UIA 尺读得到，我这侧 .NET Framework 客户端读顶层与子 bridge 都只回空 Pane；②沙盒日志目录跟着设置副本的数据根走（`StarLog.LogDirectory` ← `RedirectedDataRoot()`）⇒ 换副本目录就要换找日志的地方，『没日志』先怀疑自己的指针。
- <b>还欠的</b>：任务 #13／#19（PU 那一格——先过 `SendInput`(键) 那颗边界）、观感点验与 #744 归他。

## 十九、片140 PU（标注越出选区）那一格量到了（任务 #13／#19 结案・真鼠标＋UIA 按名字 armed・两半各一把尺）

- 换掉的两个零件：①注入<b>鼠标</b>走我这侧 `SendInput`（绝对坐标＋`MOUSEEVENTF_VIRTUALDESK`，按下→逐步移动→放开，完事把光标还回原处）——片138 那句「分层遮罩上按下／放开递不到」⛔ 再当通则用，这次三发三中；②armed 那颗笔改 <b>UIA 按名字前缀 Invoke</b>（`uia_press.ps1 -PrefixCodepoints 753b,7b14`），⛔ 摸坐标点图标。
- 判据两半：屏幕上＝沿预测线逐列问<b>暗红</b>（遮罩把框外那半压到约 60% 亮度：(139,10,21) vs 笔色 (232,17,35)），命中 202 列、上下平移 60 像素的两条对照带各 0 列；导出＝同选区两跑逐像素差 151 颗，全在框内那一段（x149..199／y49..61），两颗都 200×150 ⇒ 越出去那半不进导出（按「导出＝选区那块」的既有口径）。
- ⚠ 两颗差点写错的判词（都靠对照救回）：①第一版按「亮红」数框外 ⇒ 报「0 颗＝没画」；②单看一张时框内那颗 y125..138 的红块被当成笔画，两跑相同才认出是背景。⇒ 读数册里把「我认的是哪副颜色」写清。
- 结论：批次 PU 那句「标注可以越出选区」在输入与显示两半成立，只有导出按设计裁掉 ⇒ ⛔ 新缺陷、⛔ 新 P 号；越出去那半只以暗红出现这一观感归他点验。
- <b>还欠的</b>：只剩归他的两格（观感点验・#744）与 push 授权；仪器边界那两条（`SendInput`(键) 打不动全局热键・画板窗 XAML 只有 Computer Use 那把 UIA 尺读得到）已记进片140 仪器课。

## 二十、片141 主窗六颗念不出名字的控件（✅P-266・屏幕级普查尺立案・LocText 新添 NameKey）

- <b>这把尺下一批接着用</b>：`unnamed_census`（桌面 RawView＋按 rect 去重＋两把筛子各报颗数）与 `names_check`（按 AutomationId 逐颗念出 Name）都在 p141；改前 6／改后 0 两份读数与三语活口读数在同一颗读数册里。
- <b>机制</b>：`LocText.NameKey` 落点写死 <c>AutomationProperties.NameProperty</c>，取词只有 `Paste` 那一处，摘键走 `Drop`（⛔ 只清字留着注册项）。⚠ 那颗档是 <b>CRLF</b>、`MainWindow.xaml` 是 <b>LF-only</b>——变异臂的锚点两颗都要按各自行尾写，颗数守卫要问的是「⛔ 混进第二族」而⛔「那一族颗数相等」（我这两条各误挡一次）。
- <b>一颗增量教训</b>：`dotnet build StarMark.sln` 报「成功」而那颗新测试档⛔ 进装配（筛子跑出来是「没有匹配的用例」）⇒ 新加测试档后必须 `--list-tests` 数一颗，或定向跑那一颗名字；绿 build⛔ 等于新档编译进去了。
- <b>还欠的</b>：设置八页那 13 颗 Name（下一批）；归他的两格（观感点验・#744）与 push 授权。
## 二十一、片142 设置页十八颗念不出名字的控件借名落地（✅P-267・三语活口复称・一把旧普查尺改口）

- <b>这一批做了什么</b>：`SettingsPage.xaml` 里 18 颗可交互元素（六颗有名字的下拉・七根滑杆・三颗无名下拉・两颗 NumberBox）
  各在自己那一行尾部借到<b>该行标题已在用的那颗键</b>（`LocText.NameKey`），整批⛔ 新增表行・⛔ 新增行（numstat 18／18）。
  新证人 `SettingsNameKeyGateTests`（逐颗配对＋整页颗数 18＋本页⛔ 字面 AutomationProperties.Name）；
  两臂变异各红在该管那一维并逐字节还原。
- <b>真机怎么复称的</b>：沙盒＋主窗最大化，zh／en／ja 三跑各 rows=292・unnamed=33・infinite_dropped=35，
  那 18 颗（加 AI 页两颗＝20）三语各自念话、配不上对 0・空名 0・三语同形 0；
  两根自定义预算滑杆靠把性能模式选到「自定义」当场摆出来⇒ 本批⛔ 留「现场摆不出」那一格。
- <b>⚠ 一把旧尺改口（读下一批之前先看这条）</b>：片141 那两把普查尺对 ±∞ rect 会把<b>上一颗元素的 rect</b> 带进落盘、
  再被去重吞掉真命中（实测 327＝292＋35）⇒ 那份「念不出名字」清单<b>只漏报⛔ 误报</b>；
  「主窗六颗→0」那条另由逐颗打印 Name 的正尺撑账，⛔ 受影响。后继尺自报漏掉颗数。
- <b>还欠的</b>：屏幕上剩那 <b>33</b> 颗行按钮（热键页 16＋组件页 17，主人是行模板）＝下一刀，
  开工前先现读那一族的模板与行模型交不交出「标题的那颗键」；归他的两格（观感点验・#744）与 push 授权。

- <b>批末收口（片142）</b>：全量 6624／6624・账本计数器 268／143／125（VERDICT OK）・证人档改口后复跑六档 118 格全绿・HEAD fb98c16・未推 304・⛔ commit／⛔ push・StarMark 进程 0。
## 二十二、片143 代码建的那 33 颗 Expander 抬头借名落地（✅P-268・八页归零・新立 P-269）

- <b>这一批做了什么</b>：新增一颗扩展方法（<code>src/StarMark.UI/Helpers/ExpanderTitleName.cs</code>）把
  Expander 的可访问名交给 <code>LocText.NameKey</code>，热键页与组件页两颗建造处各改<b>结尾那一行</b>
  （<code>}.TitleNamed(抬头那颗键)</code>）⇒ 八张设置页"念不出名字的可交互元素"从 <b>33 颗</b>降到 <b>0</b>，
  三语（zh／en／ja）各 rows=290・unnamed=0・infinite_dropped=35。整批⛔ 新增表行・⛔ 第二份文案・⛔ 动行数
  （两颗建造档 numstat 各 1／1，行数 546／234 一字不动）。
- <b>⚠ 记下一把尺的射程</b>：那颗行号棘轮只问"端点在不在文件里"。第一版插了 4~5 行，它报的数从 32 <b>掉到 31</b>
  而⛔ 涨红＝另有几颗号漂到别的正文上却照旧存在。⇒ 换成"⛔ 动行数"的形状，两档先还原（sha 逐字节对过本轮记录的改前值）再落。
  下一批要往<b>有行号引用</b>的档里加行之前，先问这一句。
- 证人三格 <code>tests/StarMark.Tests/ExpanderNameKeyGateTests.cs</code>（配对・两颗宿主・全仓那颗 SetNameKey 只一处）
  ＋变异臂两臂各红在该管那一维，还原后逐字节相等。邻域 10 档 168 格全绿。
- <b>新立 P-269（开放）</b>：设置页「更新说明」那颗 XAML Expander 挂着 <code>LocText.Key</code>，按取词落点的候选顺序
  会贴中它的 <b>Content</b>（同有 Header）⇒ 抬头念不念得出／正文有没有被那句顶掉，<b>欠真机读数</b>；
  这一批试了一发「立即检查」，那一发没带回可读正文、元素在 UIA 树外 ⇒ 三个问句一条都答不了。点验单在 P-269 那条里，
  ⛔ 没有读数就改形状。
- <b>还欠的</b>：归他的两格（观感点验・#744）与 push 授权；批末收口颗数见下面那条。

- <b>批末收口（片143）</b>：全量 6627／6627・账本计数器 270／144／126（VERDICT OK）・真机三语各 rows=290・unnamed=0・infinite_dropped=35・HEAD fb98c16・未推 304・⛔ commit／⛔ push・StarMark 进程 0。批内两颗改口记在报告第五百二十八那颗收口读数里（开放项⛔ 戴✅・账本正文⛔ 写带点命名空间）。下一格＝P-269（那颗 XAML Expander 的落点，欠真机读数・点验单在账本里）。
## 二十三、片144 取色格并轨——两个宿主共用取色器（白衬与读数撤净・1 红学费）

- <b>这一批做了什么</b>：六档手术（cut144：WidgetAppearanceEditor 拆 HSV 十六步・SettingsPage.xaml・SettingsPage.xaml.cs・SettingsPageViewModel・MainWindow.Theme・WidgetAppearance）把取色格并轨——口径「两个宿主共用取色器」；白衬与它的读数已灭（点选反馈改由高亮排＋方图指示），hex 拼写四臂逐字钉（含高位补零）。证人 AccentPaneGateTests。
- <b>⚠ 1 红学费</b>：首跑 6628 格 1 红（23 m 28 s，作废）＝活档指针落空普查超基线（32＞31）⇒ fix_fallen 按 P-256 ③ 三处删号留锚（替换体带正文原句・不含换行・断言不引入新指针）；二跑 6628／6628（17 m 26 s）。
- <b>账本</b>：无新立条目；收口计数器切片重建＝270／144／126。
- <b>还欠的</b>：归他的两格（观感点验・#744）与 push 授权。

- <b>批末收口（片144）</b>：全量 6628／6628・账本计数器 270／144／126（切片重建 VERDICT OK）・HEAD 35645ff・未推 307・⛔ commit／⛔ push。
## 二十四、片145 P-269 就地改判结案＋新立 P-270（三坑交账）

- <b>这一批做了什么</b>：P-269 就地翻✅结案（改判段 1→5 行）；新立 P-270（结案脸）＝三坑交账，第三坑落在 SettingsPage.xaml——两颗行号指针按 P-256 ③ 删号留锚。+24 格全绿（6652／6652・10 m 19 s）。
- <b>色线口径</b>：「主题色只改背景」两次用户裁决（2026-10-30）钉住这一带——自加卡片背板被否并撤净（ControlSurface・卡片 brush 全仓 0 次，守卫钉住）。
- <b>还欠的</b>：归他的两格（观感点验・#744）与 push 授权。

- <b>批末收口（片145）</b>：全量 6652／6652・账本计数器 271／146／125（切片 VERDICT OK）・HEAD 35645ff・未推 307・⛔ commit／⛔ push。
## 二十五、片146 新立 P-271（六步真机点验）＋账本两处删号留锚

- <b>这一批做了什么</b>：新立 P-271（结案脸）＝六步真机点验单落账；账本两处删号留锚（备份信封块＋✅P-117 那行，P-256 ③ 口径）。+32 格全绿（6684／6684・11 m 27 s）。
- <b>还欠的</b>：归他的两格（观感点验・#744）与 push 授权。

- <b>批末收口（片146）</b>：全量 6684／6684・账本计数器 272／147／125（切片 VERDICT OK）・HEAD 35645ff・未推 307・⛔ commit／⛔ push。
## 二十六、片147 新立 P-272（ja-JP 那门课）＋BoardWindow 删号留锚

- <b>这一批做了什么</b>：新立 P-272（结案脸）＝ja-JP 那门课交账；账本指向 BoardWindow 的那批行号指针按 P-256 ③ 删号留锚。+8 格全绿（6692／6692・14 m 55 s）。
- <b>还欠的</b>：归他的两格（观感点验・#744）与 push 授权。

- <b>批末收口（片147）</b>：全量 6692／6692・账本计数器 273／148／125（切片 VERDICT OK）・HEAD 35645ff・未推 307・⛔ commit／⛔ push。
## 二十七、片148 接深夜断头：image.insert 三入口落账（P-273・P-274・P-275）＋p149 双树假红课（#1104）

- <b>这一批做了什么</b>：接深夜（19:07–19:41）image.insert 的断头——形状一刀未动、只把账走平：九红重钉（edit149_gates，⛔ 放宽一条判据）・账本 1328 换锚（删号留锚，活档行号棘轮 31↔31）・manifest 刷新（board-bridge.js 21660 字节・sha256 前缀 469a9c75・excalidraw.min.js 4878772 字节・140 档）。构建 0 错误（1 m 12 s）。
- <b>三条入口</b>：截图浮条（capture.bar.board）／卡片菜单（card.menu.toBoard）／右键镜像——都在用户明确点那一下之后才递；新键七颗、按 P-212 口径摘孤儿键两颗（boards.pinAction／boards.pinnedBody）。
- <b>⚠ 仪器课（#1104）</b>：裸 dotnet test 钻进 bin\Debug 陈树＝974 格 8 假红（比新树少 45 格，新证人档没装进去）；-p:Platform=x64 的新树才是真读数（boards 口径 1019 格 4 红・全量 9 红）⇒ 手术后邻域 314／314（64.8 s）・全量 6692／6692（1006.5 s＝16 m 46 s）。
- <b>账本三颗新立（全开放）</b>：P-273＝画板前台全局键位共存（默认两套键位现读不相交；欠的那一臂＝画板前台且无截图会话时按 F1／F3／F4／F5，问 StarMark 动作起没起、画布有没有同时做事——(b) 为真才接会话态摘挂，为假就地结案）；P-274＝改口条（宿主注入 image 那条路真机是通的，坏读数出在夹具少一颗 id；「要他拍」取消）；P-275＝收尾立（欠三条入口的真机走查）。
- <b>本收口批的修口与裁决</b>：P-275 的 16 m 45 s 改 16 m 46 s（对齐 trx Times 1006.5 s）、尾句改「⛔ push＋分码腿／文档腿两笔提交」；工作树账本纯 CRLF（零游离），HEAD blob 里那批游离 \r（crcrlf 6710・lone_cr 6680・lone_lf 96）是片130 前的旧账——文档腿提交顺带洗净（numstat 预读 8935／8625）。
- <b>还欠的</b>：P-273 那一臂真机（问法在上面）・P-275 三链真机走查・归他的两格（观感点验・#744）与 push 授权。

- <b>批末收口（片148）</b>：全量 6692／6692（16 m 46 s）・邻域 314／314（64.8 s）・账本计数器 276／148／128（VERDICT OK）・真开放 P-273／P-274／P-275・HEAD 35645ff・未推 307・本批收口后分码腿／文档腿两笔提交（⛔ push）・StarMark 进程 0。
## 二十八、片150 P-275 真机三链走查收官：image.insert 四通道读数齐＋坑表 #1105

- <b>这一批做了什么</b>：P-275 欠的真机走查补齐——沙盒 bin6（HEAD 74c1f85 建物含三链终码）＋空根 data6，每跑第 0 道（他人实例 0＋GetLastInputInfo）后动 SendInput／UIA；三条入口（卡上菜单／右键镜像／截图浮条）各按四通道（屏幕位图／盘上 scene 往返／日志／成功卡）收数；读数正本 bin/WI99/p150_walk_readings.txt（证据帧在 D:\StarMarkTmp\p150\・⛔ 提交）；账本 P-275 就地结案（276／149／127 VERDICT OK・docgates 四尺 PASS）。
- <b>三链读数一句话版</b>：链一＋链二——测试图 160×100 经『放到画板上』两入口上画布，magenta=13076・bbox 落画布正中（两颗同位叠放），scene 1802→3359 B／files 带 id＋dataURL，两发 insert.posted bytes=422＋scene.saved，成功沉默；链三——托盘菜单（rows=31・index=5）→拖框 672×422→toBoard，第三颗 (376,209) 视口正中盖住前两颗（magenta 13076→1288，残余＝捕获区自带缩略图切片），insert.posted bytes=21449，成功卡『截图 · 已放上画板』『672 × 422 的画面已放上画板』。
- <b>仪器课（#1105＋一颗只登记）</b>：①SetForegroundWindow 返回 True≠真到前台——链一首截经 Boards rect 截到主窗缩略图（z 序假象）；取证口径＝SetFG→GetForegroundWindow 验回执→再截（坑表 #1105）。②浮条 toBoard UIA 名字前缀命中的是内层图标元素（27×23）无 InvokePattern——改真点击元素中心 (1010,742)（P-265 若指外层按钮则两说不矛盾，只记读数）。
- <b>还欠的</b>：P-273 那一臂（画板前台且无截图会话时按 F1／F3／F4／F5：问 (a) StarMark 动作起没起（应当起）(b) 画布有没有同时做事——(b) 为真才接会话态摘挂，为假就地结案）・P-274 改口条・归他的两格（观感点验・#744）与 push 授权。

- <b>批末收口（片150）</b>：走查零码改・账本计数器 276／149／127（VERDICT OK・docgates 四尺 PASS）・真开放 P-273／P-274・HEAD 74c1f85（文档腿提交前一刻）・未推 309・本批文档腿一笔提交・⛔ push。
## 二十九、片151 ✅P-276：画板导出 PNG → 贴桌面（同一发两种下落）＋坑表 #1106

- 沙盒：`D:\StarMarkTmp\p151\bin`＝本工作树 `dotnet build -p:Platform=x64` 产物<b>整份新拷</b>（⛔ 复用上一批 bin5——名册 435 那一族"沙盒产物树随 build 更新＝重跑测的还是旧二进制"）；数据根 `data`（拷自 p146\data5）；第 0 道＝他人实例 0 颗＋`GetLastInputInfo` 1244 s；PID 5664；收摊 REMAIN=0、EnumWindows 现读 StarMark/Boards 标题窗 0 颗。
- 三读一句话版：读一＝那一行上第五颗按钮在场且排在 PNG 与 SVG 之间（ja 念「デスクトップに貼り付け」・左界 1010→775 px・与引擎工具条各在一层）；读二＝点它 → 桌面正中起贴图窗＋`boards.pin.sent bytes=9989 w=400 h=180` 一颗＋导出目录零颗＋「打开所在文件夹」照旧点不亮；读三＝再点「PNG として出力」→ `boards.export.saved kind=png bytes=9989` 一颗＋目录恰好一颗＋贴图名册没多第二张＋那句落点回到 `exportSavedBody`。
- 本批唯一要紧的一格：那颗落点位清在 `ReportExport`（三条下落的共同收口处）而⛔ 清在成功那一支；证人三面钉死。
- **坑表 #1106**：往 `switch` 的枚举里加一臂，第一件事是问 `default:` 现在替谁干活。截图浮条「放上画板」第一版接在 switch 外面，而那颗 switch 的 `default:` 是「钉到桌面」——点一次得到两张落点（画板一张＋桌面一张）。全绿时是坏的：台架不覆盖 UI 分派，抓到它只靠"写完照读一遍那张表"。口径：能落成"每一臂各有自己的 case"就⛔ 让任何一臂住在 default 里，正件逐字钉 `case CommitAction.Board:` 在场。
- **只登记（⛔ 进坑表编号的一课）**：Computer Use 返回图的尺寸⛔ 等于显示尺寸——按显示坐标 (1305,78) 递点击报 `coordinate is outside the current target window bounds`，现读返回图 1255×768（显示 1792×1024，系数 0.700）。口径＝坐标一律按<b>当场那颗返回图</b>的 width/height 换算后再递。
## 三十、片151 第二腿 ✅P-277：快画快照 → 画板（深析 §四 八格全落）＋一条"注释⛔ 替读数背书"

- 沙盒：同一副 p151 树（本工作树 build 产物整份新拷）。Ctrl+Alt+D 起画布（canvas.toggle 默认绑法）→ 点「マウス透過」收穿透 → 真鼠标拖两笔 → UIA Invoke 那颗「キャンバス」。收摊点「✕ 終了」→ Stop-Process REMAIN=0 → EnumWindows 现读 0 颗 StarMark/Canvas 标题窗。
- 四通道：条子 rect (192,20)-(1727,126)（宽 1535／屏 1920・✕ 出口右界 1717・新按钮 rect 1341,30 94×32 夹在貼り付け与画像保存之间）；日志 insert.posted bytes=25447 w=457 h=357；盘上那块板 2514→37444・rolled=True；屏幕上那块板多出一张"红叉叠真实桌面"，玻璃上两笔原样在。
- **一颗尺的形状**：数装配里的字符串要按被数那一物的形状认——方法名在 #Strings 堆里是 UTF-8，字符串字面量是 UTF-16。拿 UTF-16 去数 <code>SnapshotToBoard</code> 得 0，据此会误判"新代码没进装配"；两头各数一遍才说"在不在"。
- 一颗只登记：真鼠标点击那颗按钮⛔ 动、日志零行，UIA Invoke 当场中（P-265／#1105 同族）。取证先走 Invoke。
## 三十一、片151 第三腿 ✅P-273：引擎快捷键整张表抄完・F1～F5 一颗也没有（八格全落）

- 取证路：STARMARK_START_BOARD=new 起一块空板 → 点画板窗右下角那颗「?」（UIA 里无名 ⇒ 按返回图坐标 (0.973,0.955) 点）→ 帮助框「キーボードショートカット」三屏滚到底逐颗抄 → 收摊 Stop-Process REMAIN=0、EnumWindows 0 颗。
- 结论：函数键只有 PgUp／PgDn；F1～F5 一颗也没有 ⇒ 那一臂读数为假 ⇒ 按该条自己写的收口口径结案，⛔ 建"画板前台摘全局键"那台机器。
- 顺带：面板里「画像を挿入」的键帽 9 是灰的＝引擎自标不可用，与 tools:{image:false} 源码读数在屏幕上对上；宿主注入那一路照走 ⇒ 两件事⛔ 互相牵连（P-274 改判又多一个通道）。
- 一颗⛔ 翻前案的仪器读数：WebView2 里<b>引擎自己的 DOM 节点在 UIA 树上无名</b>（宿主那六颗按钮反倒有名）⇒ 凡要点引擎内部控件，只能按<b>返回图坐标</b>递，⛔ element_index；这与 #1105（SetFG True≠真前台）同一族——可见⛔ 等于可寻。
## 三十二、片152 ✅P-278：第六族翻案（第三条链活着・六格归零・四颗数字框名量尽）＋坑表 #1107

- 沙盒：同一副 p151 树（本工作树 build 产物整份新拷两次・第二次为线程档那一发实验）。第 0 道＝他人实例 0 颗、IDLE_SEC=201.4；PID 28132(ja)→26828(en)→1704(en)；日志走沙盒数据根 D:\StarMarkTmp\p151\data\logs（他那颗真日志目录最新仍是 20261027＝⛔ 被碰）。
- 取证腿：settings.json 里 UiLanguageCode 切 en → 重启 → sweep.ps1 逐档（tabs 八格／nav 六页／all 全部顶层窗）现读每个元素自己的 Name，按 CJK 判红；osAids 那五颗（SystemMenuBar／Minimize／Maximize／Close／Item 1）另桶＝Windows 自己的字，⛔ 记在应用账上。
- 正件（链跟自表走）：ja 档 [ポップアップ] 一颗；反件（链⛔ 管到的）：四颗 NumberBox 名里 最小/最大 一字不改，且是在 thread=True procList=en-US 那一拍之后复称的。
- **坑表 #1107**：⚠ 分类器的形状⛔ 是事实——同一把 CJK 尺在 ja 档报 71～117 颗"残留"，其实那一屏本来就该是日文（0x4E00–0x9FFF 把汉字一并算进去）。换语言档复称之前先问"这一档里 CJK 本来该是几颗"，并且给那一档另找一颗<b>只属于该语言</b>的形状当正件（这里是片假名那颗），⛔ 拿中日同形那颗（[垂直]）充数。同一族还有一发：GetProcessPreferredUILanguages 按三参声明 ⇒ 读回 0 颗，据此几乎写下"表是空的"；那颗 API 的真签名是四参，0 是我的仪器坏。
- 一颗闸门形状：撤下的实验⛔ 只留判词——Assert.DoesNotContain("SetThreadPreferredUILanguages") 与 WI-34 对 ResourceContext 的处置同形（死路连"试一下"的死代码都不留）。
## 三十三、片153 ✅P-279＋P-280：待办那一行的两处屏幕读数（截止列冻在装载・行名念整份记录）＋坑表 #1108（UIA 根窗的孩子⛔ 是全集）

- 沙盒：同一副 p151 树，本轮三次整份新拷（修前／Fix A／Fix A＋B）。第 0 道＝他人实例 0 颗、IDLE_SEC=201.4；PID 27828→2600→21468→27736；收摊 REMAIN=0、EnumWindows ENUM_ROWS=0。
- 夹具：`D:\StarMarkTmp\p153\seed153.py` 往沙盒 widgets.json 加一颗 Kind 1 待办组件、库里插三条本地待办（截止 −2／0／+1 天，`extra_json` 的 `due` 走 `LocalItemState` 那颗键）；改前那份留 `widgets.json.pre-p153.bak`。⛔ 动他的真库与真设置；这颗夹具⛔ 清掉，留给下一把复称同一族（P-280 那四处的点验单直接用得上）。
- 就地切档的腿：`switch153.ps1`（UIA 打开设置页 → `LanguageSelect` 那颗 `ExpandCollapse` → 选中「日本語」）。⛔ 重启进程去读——重启会把"重算"与"重新装载"混成一件事，那一发证⛔ 了换语言那一刻的行为。
- **坑表 #1108**：可达性普查⛔ 拿 `AutomationElement.RootElement` 的孩子当全集。组件窗是 `WS_EX_TOOLWINDOW`（Win32 现读 `ex=128`），控制视图与<b>原始视图</b>两路都数不到它，主窗的 `Descendants` 里 `ControlType.Window` 也是 0 颗——而进程日志写着「桌面组件恢复（2 个实例）」并提交了首个组合窗。入口＝`EnumWindows` 按 pid 收 hwnd → `AutomationElement.FromHandle(hwnd)`。同一族第二次记（名册旧那条是 Computer Use SDK 的窗枚举），差别在这回连 UIA 自己的原始视图也聋。
- 一颗形状的账（仪器编码）：PowerShell 默认 OEM 码页重定向出来的读数档里，日文正文是坏字节——同一发读数用 `[Console]::OutputEncoding=UTF8` 再收一次才可逐字引用；报"改口了"之前先问"我这那份文件能不能解码"。
- 尺的口径：`bin/WI61b2/spoken_61b2.py` 两列从此共用 `code_lines()`（跳行注释），念键那一列从前不跳 ⇒ 四档各多算一颗；期望全部交命令行（`--expect=50/12 --policy=14`），⛔ 把跑次-specific 的数焊回档里。
- 两颗假修法各留一颗反件：容器 Style 里的 `AutomationProperties.Name` Setter（真机＝无效，`DoesNotContain` 钉住）、覆写 `TodoRow.ToString()`（会连带改掉日志里那份整行 dump）。正件住模板根 `{x:Bind Text}`。
## 三十五、片154 ✅P-281：设置页那一栏的布局行名（同一次访问里换语言停在上一门）＋一颗"没拷树就复称"的坑

- 沙盒：p151 树，本轮两次整份新拷；PID 28152；收摊 REMAIN=0。夹具 `D:\StarMarkTmp\p154\seed154.py`＝widgets.json 的 Layouts/Snapshots 各加一颗 <code>Name:""</code>（让派生名上场），改前留 `widgets.json.pre-p154.bak`。
- 腿（三条脚本各一件事）：`opentab154.ps1` 开设置页并选栏 → `tab154.ps1 -Aid TabGeneral/TabWidgets` <b>按 AutomationId</b> 选栏（名字是本地化的，切档后就⛔ 认得了）→ `switch154.ps1` 只动那颗下拉 → `dumpmain154.ps1` 只读⛔ 导航。⚠ 在已经开着设置页时再点 `SettingsButton`＝把页切回主窗，那一发表现为 `NO_LANGUAGE_COMBO`。
- 正件：修前栏目头 `レイアウト方案` 而那一行 `Unnamed layout`（同发其余全日文＝对照形状）；修后同一发行念 `無名のレイアウト`。⛔ 重启、⛔ 重新导航那一页，否则"重算"与"重装"混成一件事。
- **坑（⛔ 占号轴，与 #1108 同批不同事）**：修前那一发其实跑的是<b>上一份装配</b>——我只编译没 `cp` 到沙盒树就复称，差点把"改了⛔ 生效"记进正本。硬动作：**复称链固定成 build → cp → launch → 读**，缺一环就⛔ 报"修后照旧"。
- 第三格（快照页）⛔ 屏幕读数、由结构答：`SnapshotPage` 构造函数与 `OnNavigatedTo` 各 `BuildRows();`，而全仓⛔ 一处 `NavigationCacheMode` ⇒ 每次进入重建；这颗结构事实由证人里那条"全层⛔ 出现 NavigationCacheMode"钉住（开了缓存就红）。⚠ 沙盒里两次想从设置页直接跳「快照」那一格都没成（页面开着时 `NavSnapshotItem` ⛔ 在树里），所以这一格⛔ 写成读数。
## 三十六、片155 ✅P-282：条目格那几行的标题冻在装载那一刻（同进程就地切档・修后读到 画像）

- 沙盒：p151 树，整份新拷一次（复称链 build→cp→launch→读，⛔ 再断一环）；PID 5552；收摊 REMAIN=0。
- 夹具 <code>D:\StarMarkTmp\p155\seed155.py</code>：widgets.json 加一颗 Kind 6（剪贴板格）＋库里插一行 <code>type='clipboard'／source='clipboard'／title=''</code> 且 <code>extra_json</code> 标 <code>clipFormat=image, clipWidth=640, clipHeight=360, clipBytes=45000, clipApp=p155-fixture</code>。⛔ 动真剪贴板、⛔ 开采集器——念的活在这一格，库里那条只是记录。改前那份＝<code>widgets.json.pre-p155.bak</code>。
- 前后读数：修前 <code>WidgetTitle</code> 已念「クリップボード」而行念 <code>Image</code>（同拍待办窗三行已是 <code>明日／今日／2日超過</code>＝对照形状）；修后同一发行念 <code>画像</code>。⚠ 副标题三列同形 ⇒ 它不改口⛔ 是证据（同一条 MapRows 重念过两颗）。
- 一颗形状的账（这一族⛔ 进 LocText 名单时怎么写守卫）：条目行与活动行同为"行数不定、随数据重建"，但重念法不同——活动行模型自带 <code>Repaste()</code>，条目行要回源头（<code>MapRows</code> 一颗把两处映射并起来，装载与重念共用）。落点必走 <code>ApplyRows</code>（按 id 最小差异），⛔ Clear 重建：常驻桌面的一格换语言闪白是新造的一条坏。
- 活动流那一支早退时必须 <code>_lastItems = Array.Empty&lt;Item&gt;()</code>：两种格共用一套 <code>Items</code> 语义，留着上一模式那份会在换语言那一刻被插回屏上（这颗清场由证人计数钉住）。
## 三十七、片156 ✅P-283：快捷搜索那一格的结果行（三处映射并成一颗主人・按索引替换）＋坑表 #1109／#1110

- 形状与前三批同一族（行模型持成品字），只是宿主换成那颗<b>每格自建 VM</b> 的组件：三条搜索路径各写一份映射 ⇒ 本批并成一颗 <code>RowOf</code>＋<code>PushRow</code> 记账 <code>_rowsSource</code>，对外 <code>ReresolveDisplay()</code> 按索引替换（⛔ <code>Clear()</code>：吃掉选中位置；⛔ 再发起搜索：那一趟含 Everything 实时源）。视图一对挂摘手臂（挂＝构造／摘＝<code>Unloaded</code>）。
- 取证腿：沙盒数据根 <code>D:\StarMarkTmp\p151\data</code>（沿用片151 那棵树，复称链 build→cp→launch→读）；widgets.json 加 Kind 4 与 Kind 9 两颗组件，改前那份留 <code>widgets.json.pre-p156.bak</code>；库里 seeded 那颗空标题图片行沿用片155 那颗（id 10）。正本 <code>bin/WI99/p156_quicksearch_row_readings.txt</code>。
- 下一把（第五处＝速览「常看条目」那一列）的欠项写在 P-280：先造一条<b>能进那一列</b>的行——⚠ 先前那句「画板行把它挤出去」归因错了，现读＝那一列开头有道「uri 空即跳过」的筛子，而新写的图片行标题＝宽高串、uri＝那张 PNG 的地址（只有宽或高缺时标题才回空串）⇒ 夹具要照新形状造：<code>uri</code> 指一颗<b>真实存在</b>的 PNG（缺文件会被启动对账打上"图已不在"那一档，屏上念的就⛔ 是这一族要问的字）、标题留空、来源应用名也⛔ 带（那样副标题那一槽念的是会变口的键）⇒ 同一发同时问两颗。再问同一发就地切档改不改口；在那之前⛔ 写成缺陷、⛔ 顺手照前四处改。
- **坑表 #1109**：待裁清单里那颗宿主的<b>名字</b>也是抄写通路——上一批把①的后半写成「搜索那一页・VM 是单例」，本批逐调用点现读：两颗显示出口在那颗页的 VM 里 0 处命中，宿主其实是快捷搜索那一格（每格自建 VM）。**Why**：归属词是从上一批的叙述抄的，⛔ 从代码读；错一格会把下一批的取证腿领去开不该开的窗，本批就因为先数那颗页多花一趟。**How to apply**：清单里"哪一屏／哪一格／哪颗 VM"这类词，落笔与接手时各用一次调用点普查现读；发现上一批写错就地更正并同批记坑。
- **坑表 #1110**：搜索类取证的<b>两颗前置</b>——直接插库的行进不了全文索引（那颗搜索走 <code>items_fts</code> 的 <code>MATCH</code>），要 <code>VALUES('rebuild')</code>；写进输入框后那颗框的回读值报空，而结果真出来了。**Why**：两者都会把"夹具／注入没生效"读成"应用坏了"。**How to apply**：插库后先 rebuild 再取证；判断"有没有输进去"⛔ 问那颗框自己的 Value，要问被问对象（结果列表有没有行数）。

## 三十八、片157 ✅P-284＋P-280 摘牌：速览「常看条目」那一列（一颗画法・重贴补第四拍）＋坑表 #1113／#1114／#1115／#1116

- 形状与前四格同一族，但宿主是<b>code-behind 自己折行</b>的那一族（⛔ 是 VM 里的行模型）：装载那一拍把两颗显示出口当场折进 <code>Button</code> 里的一块面板，而重贴那一拍只做日期／月历／热榜三件事 ⇒ 栏头改口、行照旧。修法＝抽一颗 <code>PaintItems()</code> 给装载与重贴共用，并把上一轮取回的那份持在 <code>_lastRecent</code>（换语言那一刻按那一份重铺，⛔ 再打库）。
- ⚠ 这一批⛔ 动订阅：那颗档早就是 <code>Locale.Changed</code> 的主人，只往现成 handler 里加一拍 ⇒ 那颗分母尺与两族名单颗数⛔ 变（55|24|31|17）。以后判断"这批要不要补分母"先问<b>有没有新挂一颗手臂</b>，⛔ 问"这批是不是同一族"。
- 夹具形状这一格是现读换来的（⛔ 沿用上一批那颗行）：那一列有道「uri 空即跳过」的筛子＋新行标题＝宽高串 ⇒ 旧形状进不来、新形状问不到。下一把若要量<b>别的</b>宿主上同一族，照这条问三件事：那道筛子拦不拦、那颗槽在真实形状里到底会不会变口、以及那一行会不会被别的规则改写成第三种话（"图已不在"那一档）。
- **坑表 #1113**：沙盒启动⛔ 手写。那颗改道信号是<b>两颗环境变量</b>（settings・db），仓边／仪器目录早有现成的启动档带着它们；我这次自己写了一发 <code>Start-Process</code>，漏了 ⇒ 进程读他真目录并把 <code>settings.json</code> 写回真档（语言被改成 en・已按原值改回 zh・原值证据＝那进程自己在真日志写的 zh-CN）。**Why**：⛔ 带改道信号＝⛔ 是"这次运气好没写坏"，而是<b>整个会话都在他的真数据上跑</b>。**How to apply**：任何真机取证一律走那颗 fail-closed 的启动档（目标⛔ 在仪器根下→拒・两颗档不在场→拒・启动后在沙盒日志里读不到"自己那一跑 pid 的会话行"→杀掉再拒）；正件＝沙盒日志里那一行，⛔ 是"窗口起来了"。
- **坑表 #1114**：计数证人⛔ 让"声明那一颗"混进数。<code>Assert.Equal(2, Count(view, "_lastRecent = new List&lt;Item&gt;();"))</code> 现读 3＝字段声明也写了同一种字面。**Why**：那颗计数问的是"两支清场都在"，被声明顶高一位就永远看不出少写一支。**How to apply**：给那颗数的字面留一种<b>只有那两支用得上的形状</b>（这里把声明改成 <code>Array.Empty&lt;Item&gt;()</code>），并<b>把多的那一颗单独钉住</b>（同批加一颗断言钉声明那一句）。
- **坑表 #1115**：注释里⛔ 重打被尺扫描的字面量。为解释"类型名要写全"，我把 <code>new SearchResultItem(</code> 原样写进 XML 注释，而那颗按字面找构造点的尺读<b>整档原文、⛔ 抹注释</b> ⇒ 当场多出一颗"实参只有 1 段"的假构造点，把尺染红。**Why**：注释对读者是解释，对那把尺是正文。**How to apply**：要指那串字面就换成"类型名＋左括号"这种⛔ 构成同一形状的写法；新加解释后先跑<b>那把被解释的尺</b>，别等全量。
- **坑表 #1116**：⛔ 拿代码注释当盘上的事实。读 <code>WidgetStorage.Load</code> 看到那颗 Save 只写在"档不在场"那一支，就该推"普通启动⛔ 写 widgets.json"——而他真目录那颗档的 mtime 明明动了。两发对照实验（沙盒连起两次、⛔ 点任何东西）量到 <b>mtime 动、size 与 sha256 不动</b> ⇒ 结论＝应用自己会按原字节重写，"重写"与"改内容"是两件事。**How to apply**：推论与盘不符时，以盘为准并<b>造一发不需要精密控制的对照</b>；报"我没改他东西"要分两层：内容层（sha）与在场层（mtime）。

## 三十九、片158 ✅P-196 裁・结案（⛔ 动代码的裁决腿）＋坑表 #1117

- 这一批的产出＝<b>一句话裁决</b>：胶水键族"机制一份"已由片116 落地并钉住（`LocMessage.Fold`＋`LocFoldGateTests`），剩下的"表里三行要不要并成一行"是<b>产品语气</b>——按"⛔ 扰正常使用"那条界裁成⛔ 并，本条摘牌。并键的代价现读给死：英文界面 `settings.ai.usage.featureJoin` 用分号、`trending.notice.join` 用逗号，日文用顿号 vs 分号 ⇒ 并了就会改屏幕上看得见的标点。
- ⚠ 裁决⛔ 等于把话写死：那颗 `TheGlueKeysThemselvesAreNotMergedByThisBatch`（住在 `LocFoldGateTests`）今天仍钉着"这三行没并"＝哪天有人顺手并了，它会红并逼他回来改这条裁决（⛔ 靠正文里那句话守）。
- 下一把的入口⛔ 在本条：普查那条线（P-194）今天三层现读 <b>12 档／50 处</b>，逐颗定性里剩下的"上屏而⛔ 重贴"那一族才是活口子（RSS 页那行 tooltip 的<b>实参</b>是当场念成的成品字＝外层会重贴、内层⛔ 会＝半句旧话）。跑法照 P-280 那五格的样板：先一发真机读数定裁，再决定改哪一层。
- **坑表 #1117**：数"同形有几颗"⛔ 按名字 grep，要先问<b>正文那颗数的是哪一维</b>。表里名字带 `join` 的 6 行 vs 本条登记的 3 颗——差的 3 行交的是裸标点（⛔ 带槽），还有 `ocr.body.join` 是 `{0}{1}`（无标点）。**Why**：按名字数会把"形状⛔ 同"的行算进来，再拿那个数去说"登记时数错了"＝改动一条本来正确的正文。**How to apply**：给那一族写死形状判据（两颗槽・三列只换那颗标点），并在正文里把形状与颗数一同留下；颗数差只是线索，结论要读产那句话的那把尺。

## 四十、片159 P-194 定裁腿：RSS 行 tooltip 实参真机三拍（B/C 皆整句新语＝「该路径无法复现」）＋坑表 #1118／#1119／#1120

- 定裁结论：P-194「上屏而⛔ 重贴」的活口子里，RSS 页那行 tooltip 的实参是当场念成的成品字（外层会重贴・内层不会＝「半句旧话」候选）。真机三拍（沙盒 bin159・正本 <code>D:\StarMarkTmp\p159\reading159.txt</code>）：A（zh 基线）第3读＝『https://example.invalid/probe-a.xml　收藏会放进「RSS订阅 / ProbeFeedA」』；B（切 English 回 RSS）第1读＝『Bookmarks that go into “RSS subscriptions / ProbeFeedA”: https://example.invalid/probe-a.xml』；C（切 日本語 回 RSS）第1读＝『https://example.invalid/probe-a.xml　保存先「RSS購読 / ProbeFeedA」』——B/C 皆整句新语 ⇒ 真实用户路径（设置页切换→返回→回 RSS）上「半句旧话」走不出页重建关，登记「该路径无法复现」。
- 修码批入口（不在本条）：结论句「修码批改按其余 20 档调用点逐颗读数再定」——P-194 落地口径五条别绕（改回型＝全仓调用点同批改・机器事实走实参⛔ 抄进句子・一把尺⛔ 够），跑法照 P-280 那五格的样板：先一发真机读数定裁，再决定改哪一层。
- ⚠ 一起笔事故与找回：变异台架还原步求值序截断清零 UiStrings.cs ⇒ git checkout 回收 ⇒ qoder 会话未提交 4 颗键失踪 ⇒ 码腿 125fb17 后 HEAD 断裂；fixup 44246f2 从 qoder 转录按时间戳取 Edit 原文放回（插入行一律取转录原文⛔ 手抄・top.themeTip ⛔ 复活），复称 wiring 93/93・五尺 26/26・全量 6707/6707（x64）。
- **坑表 #1118**：还原步「开 wb 在前・读在后」的求值序＝当场清零源档——<code>io.open(path, 'wb').write(io.open(path, 'rb').read()...)</code> 先截断再读 ⇒ 读回空・写回空。**Why**：同一表达式里两个打开步，求值序与书写直觉相反；「sha 还原一致=False」那行要当事故读；回收＝销毁工作树未提交态（git checkout 让未提交的 4 颗键一并失踪）。**How to apply**：写回一律「先整读进变量・后开 wb 落盘」；事故后先拿转录／残留盘点差集再回收；找回从转录按时间戳取 Edit 原文、锚行在场恰一次后插回。
- **坑表 #1119**：write 工具落盘的 .ps1 无 BOM＝PS 5.1 按系统 ANSI 码页解（老账 253 ③「401」的同款真因）。**Why**：write 工具落盘不带 BOM；「脚本能起」与「CJK 串解对」之间没有报错。**How to apply**：新写／改写每颗 .ps1 落盘后读头三字节验 EF BB BF，不在场就字节保真补上再跑。
- **坑表 #1120**：tooltip 弹层认属⛔ 按窗类或进程名猜——按 pid 收窄（GetWindowThreadProcessId）再数；开启前置＝真前台＋先真实一步挪出主窗＋真实一步落点。**Why**：PointerEntered 是边界事件，「光标在矩形内」≠「已触发」；弹层窗类 PopupWindowSiteBridge 与宿主同 pid 异 hwnd。**How to apply**：hovername 先真实一步挪出主窗再传送近元素、落点也走真实一步；收窗枚举按 pid==目标收窄＋IsWindowVisible 过滤。

## 四十一、片160 P-194 修码批：三层念键残余 12 档／50 处逐颗定性＝零必修・P-194 翻牌就地结案（零源码零测试）

- 修码批结论：两把普查尺同跑同得三层 50 处／12 档（正本 bin/WI61b2/spoken_160.txt 与 bin/WI65/spoken_160.txt）；12 档逐颗读到调用点与消费者，零必修，全部有归属（账本 P-194 节片160 那一块逐条给依据）——只进日志 14／重建路 12／宿主已接线 16／每实例自愈 5／计数键 1／现念表＋证人 1／他条账上（P-172）1。
- 判据模式＝WI-65a 读码批口径：结构判据（挂/摘成对、每次打开重建、每秒重算）＋既有证人（订阅配对族、重建计数、签名边界）＋片153-159 已落盘真机读数（✅P-279／✅P-282／✅P-283／✅P-284／片159 三拍）；零新探针。
- 仪器一笔：code 那把尺（bin/WI65/spoken_65.py）那句 assert 把登记年基线焊在表达式里——命令行给对期望也红，与自身「期望由命令行给」契约相冲（#438 同族）；就地修成「无期望才要求基线」，复跑全绿；raw 尺原件⛔ 动。
- 收口读数：账本计数器 285／162／123 VERDICT OK（✅ +1＝P-194 翻牌）・五道文档闸门 26/26（x64）。
- 下一刀：本链余开放 P-189（剩 節分——立春要第二处读数・码腿无需真机；春分／秋分已落＝片115）与 P-192（结案入口卡环境读数＝Ditto 副标题三语／无 OCR 包机器／造不出的防御臂＝非本机可动）；#575 三语覆盘需真机。⛔ commit（片160 文档腿未领）、push（未推 313）。

## 四十二、片161 ✅P-189 節分落齐：三颗全落就地结案（官制年表 2020–2027・立春行互证 8/8・表外宁缺）

- 取数：官方暦要項八个年页（2020–2027）直读＋单元格级验证；正本 D:\StarMarkTmp\p161\fetch161.txt；两处读数＝節分行正本・立春行经官方规则「立春が定まれば節分もその前日として定まる」互证 8/8；官方只到 2027 ⇒ 表外一律不出（⛔ 寿星公式外推）。
- 落点：RuleKind.JapanSetsubun＋八行年表＋TryJapanSetsubunDay（表外 false）＋日文清单一行＋键 glance.festival.setsubun＋可达性棘轮 51→52；证人三颗（年表逐行／表外不出／立春行互证）。
- 读数：定向 74／74・docgates 26/26（x64）・全量 6716／6716（x64・19 m 7 s）・计数器 285／163／122 VERDICT OK。
- 下一刀：本链后台可动项清零——余开放 P-192（非本机可动＝Ditto 副标题、无 OCR 包机器、造不出的防御臂）与 #575（三语覆盘需真机＝用户占机）；待用户裁决或释放机器。⛔ commit（片161 文档腿未领）、push（未推 314）。

## 四十三、片162 P-192 结案入口①量到：授权装 Ditto・装机路径 bug 修掉・三语真机读数（未结案）

- 装机：winget 3.25.113.0；库 %APPDATA%\Ditto\Ditto.db（一次现值原样重设零损失触发落行）。
- 修复：候选表领头改装机现形（Ditto 目录下 Ditto.db・两根目录）＋旧形照留；FindDbPath 取第一存在；三档注释改口；证人 Candidates_LeadWithTheShapeTodaysInstallerActuallyWrites；定向九族 68／68（x64）。
- 三语读数：zh『Ditto 剪贴板』／en『Ditto clipboard』／ja『Ditto クリップボード』・每跑同步 1 秒・剪贴板伪根计数 (1)・副标题命中恰 1；正本 D:\StarMarkTmp\p162\measure_zh.txt／measure_en.txt／measure_ja.txt。
- 剪贴板纪律：真剪贴板内容一字未进证据档（长度＋sha256 前缀 49・76f51a2ea66c・三跑同值）。
- 读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p162\docgates162.txt）・计数器 285／163／122 VERDICT OK（0 立 0 结）；P-192 ⛔ 翻牌（剩 ⑴⑵⑶ 三臂皆非本机可动）。
- 下一刀：余开放 P-192 三防御臂与 #575（三语覆盘需真机＝用户占机）。⛔ commit（片162 未领）、push（未推 316）。

## 四十四、片163 #575 三语覆盘收官：速览那一屏三语真机逐字全绿・透窗污染堵死・热榜双原因格挂账

- 三跑：zh 29 步／28.8 s・en 28 步／28.1 s・ja 42 步／52.6 s（freshStart 各起・Profile-{zh,en,ja}・库零行・Kind=9 @60,60 320x400）；标题／节令行／观测集／导航／CAL 行廓三语各正；正本 D:\StarMarkTmp\p163\ev\readout163_zh.txt／readout163_en.txt／readout163_ja.txt。
- 透窗污染堵死：初跑 8 格假阳性（6/7/12/13/19/20/27/28）⇒ parkmain 挪主窗 (-2400,-2400)（rect≠组件矩形过滤）＋backing163 垫 RGB(38,38,39) 实底窗（z 序紧贴・⛔ 抢前台）⇒ 假阳性归零・三语全绿；仪器顺修两 bug（补 BOM＝#1119 同款再犯・$h/$H 改 $bh）・烟测 v2 全绿（EnumWindows 按 pid 验 rect・杀后 IsWindow=False）；坑表 #1121／#1122。
- 热榜双原因格挂账（报告 §四百九十九 ①②③ 同例・归他・真机才判）：两腿各 200（github_trending 1.99 s・api_search 0.87 s）＋库可写＝现场造不出；P-189／P-196 账本补记已落；报告 §四百九十七 ① 20 号就地更正 21 号（官制年表 2027 春分＝3 月 21 日・实测 d21 亮 d20 ⛔）。
- 读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p163\docgates163.txt）・计数器 285／163／122 VERDICT OK（0 立 0 结）・本批零码腿。
- 下一刀：余开放 P-192（⑴⑵⑶ 皆非本机可动）。⛔ commit（片163 未领）、push（未推 318）・HEAD 0d44830。

## 四十五、片164 浪一结案腿①：产品取舍七颗「批次内已决」欠账翻牌（P-74/75/76/77/78/79/81・连落 20 刀第 1 刀）

- 三浪排已授权（commit 逐刀自动・⛔ push 照旧）：本刀把正文已载终断而从未 ✅ 的七颗产品取舍翻牌——P-74/75/76/77/78/79/81；各节重开条件留册・正文一字未动；点验四证人全过（DittoDbLocationTests・零 TimestampConverter 残留・TryCopyText・MyPictures 两处）。
- 读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p164\docgates164.txt）・计数器 285／170／115 VERDICT OK（✅+7）・零码腿。
- 下一刀：片165 浪一结案腿②（P-87/88/91/92/94/96/100）。⛔ push（未推 319）・HEAD b549b6f。

## 四十六、片165 浪一结案腿②：AI/RSS/性能取舍七颗「已决」欠账翻牌（P-87/88/91/92/94/96/100・连落 20 刀第 2 刀）

- 七颗「已决」从未 ✅ 的欠账翻牌——P-87/88/91/92/94/96/100；各节重开条件留册・正文一字未动；点验三证人全过（SourcesAreFetchedConcurrentlyButBounded・GetCollectedRssLinksAsync 三处贯通・MaxParallel=4）。
- 读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p164\docgates165.txt）・计数器 285／177／108 VERDICT OK（✅+7）・零码腿。
- 下一刀：片166 浪一结案腿③（P-83/84/97/106/107/110/111）。⛔ push（未推 320）・HEAD 7f2d313。

## 四十七、片166 浪一结案腿③：标注/屏幕取舍七颗「已决」欠账翻牌（P-83/84/97/106/107/110/111・连落 20 刀第 3 刀）

- 七颗「已决」从未 ✅ 的欠账翻牌——P-83/84/97/106/107/110/111；各节重开条件留册・正文一字未动；点验三证人全过（RotatedTextBoundsCoverEveryPixelItPaints 五角度・GdiTextDrawer.DrawRotated・CursorCircleRadiusDip 读写链贯通）。
- 读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p164\docgates166.txt）・计数器 285／184／101 VERDICT OK（✅+7）・零码腿。
- 下一刀：片167 浪一结案腿④（P-104/109/113/114/115/124/156）。⛔ push（未推 321）・HEAD 540ee56。

## 四十八、片167 浪一结案腿④：作废/改判/说明书七颗欠账翻牌（P-104/109/113/114/115/124/156・连落 20 刀第 4 刀）

- 七颗作废/改判/已落地而从未 ✅ 的欠账翻牌——P-104/109/113/114/115/124/156；各节重开/翻案条件留册・正文一字未动；点验四证人全过（PinWindow 机制零残留・ClampNotice・NormalizeTimeoutSeconds・丢弃回报重载守门）。
- 读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p164\docgates167.txt）・计数器 285／191／94 VERDICT OK（✅+7）・零码腿。
- 下一刀：片168 浪一结案腿⑤（P-62b/66/101/108/61）。⛔ push（未推 322）・HEAD a236929。

## 四十九、片168 浪一结案腿⑤收官：已闭环/定案/改判残尾五颗翻牌（P-61/62b/66/101/108・连落 20 刀第 5 刀）

- 五颗已闭环/已定案/改判结案欠账翻牌——P-61/62b/66/101/108；各节重开/验收条件留册・正文一字未动；点验五证人全过（三笔历史 commit 85a0f9a・27bbc8a・8ae41f0＋TrayWidgetMenuTests／首启种子两测试／targets 覆盖／提权守门测试・src 零 DPAPI）。
- 浪一（结案腿）至此收官：33 颗已决欠账经片164–168 五刀全数翻牌・计数器 285／196／89 VERDICT OK（✅+5 本刀）。读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p164\docgates168.txt）。
- 下一刀：片169 转浪二码修腿第 1 刀（P-3 ActivityKind 兜底色）。⛔ push（未推 323）・HEAD b8d250e。

## 五十、片169 浪二码修腿①：P-3 ActivityKind 未映射缺中性兜底色——按 (B) 口径落地（连落 20 刀第 6 刀）

- 活动归类 switch 兜底臂「其余全算增」改归中性 Neutral（灰）——11 档全显枚举、不新增 ActivityKind 成员、三色一分未动；转换器中性档解析 SystemFillColorNeutralBrush、外层回落同改中性。
- 守门：ActivityNeutralFallbackGateTests 三例（全显枚举／兜底不冒充增／三色不动）3/3；UI 编译 0 警 0 错（x64）；docgates 26/26（正本 D:\StarMarkTmp\p164\docgates169.txt）；计数器 285／197／88 VERDICT OK（✅+1）。
- 下一刀：片170 浪二码修腿②（P-13 StarLog CR/LF 剥离）。⛔ push（未推 324）・HEAD 2616c7f。

## 五十一、片170 浪二腿②：P-13 StarLog CR/LF 日志伪造翻牌（连落 20 刀第 7 刀）

- P-13 读节发现已是 CD 批（2026-09-21・02a8edd）按 (A1) 落地的存量——标题没翻＝「改掉了没回写」欠账；点验四证人（commit 在链・SanitizeMessage／StackTail 在仓・InternalsVisibleTo 在册・StarLogTests 13 例）全过后翻牌结案，正文一字未动。
- 读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p164\docgates170.txt）・计数器 285／198／87 VERDICT OK（✅+1）・零码腿。
- 下一刀：片171 浪二码修腿（P-15 AddTagAsync 标签首尾空白）。⛔ push（未推 325）・HEAD 414dc76。

## 五十二、片171 浪二码修腿③：P-15 AddTagAsync 归一守卫落地（连落 20 刀第 8 刀）

- AddTagAsync 顶部加兄弟路径同口径守卫：全空白＝拒（false＝没变化・不广播）、带首尾空白折净名再落库；签名不动・UI 现路径零行为变化（TagEditor 本就 trim 拒空）・守的是未来非 UI 直调者。
- 守门：StateWriteRowTests 补两例（空白名折净名＋同挂报没变化／全空白 no-op 且 tags 表零行）；标签族定向 46/46（x64）；docgates 26/26（正本 D:\StarMarkTmp\p164\docgates171.txt）；计数器 285／199／86 VERDICT OK（✅+1）。
- 挤落修复：R7 快照表两颗行号指针被本刀插行挤落（落空棘轮 30→32 红）→ 删号留锚（P-15/P-40 两行）回 30。
- 下一刀：片172 浪二码修腿④（P-20 ParseDropFiles 符号翻转）。⛔ push（未推 326）・HEAD bacd5cd。

## 五十三、片172 浪二码修腿④：P-20 符号翻转翻牌（连落 20 刀第 9 刀）

- P-13 先例再现：R7 盘点已判前提消失——解析体随批次 IC（`b1e486c`）搬家＋pFiles 先在 uint 域夹住再强转 int，符号翻转与上界两路皆死；守门测（uint.MaxValue→空表不抛等三例）同册；解析族定向 31/31（x64）。
- 残渣（pFiles<20 读头部垃圾串）有界不抛・维持 CS 判定不动；本刀零码改零测改・正文一字未动；docgates 26/26（正本 D:\StarMarkTmp\p164\docgates172.txt）；计数器 285／200／85 VERDICT OK（✅+1）。
- 下一刀：片173 浪二码修腿⑤（P-27 代理对护栏）。⛔ push（未推 327）・HEAD e598dd3。

## 五十四、片173 浪二码修腿⑤：P-27 代理对截断护栏收口（连落 20 刀第 10 刀）

- 旧账五处全闭环（SB/SC 合流 TextTrim・RV 删托盘通知出口・ETag 明示绕行）；本刀补收横向复现三颗漏网：标签收口・整理行体・超长正文截断改道 TextTrim.Cut/Ellipsize（三处单行替换・零行移）。
- 守门：TextTrimTests 补改道宿主行为测两例（行体/标签/正文截断退一格・截后必无未配对代理）；定向五类 162/162（x64）；docgates 26/26（正本 D:\StarMarkTmp\p164\docgates173.txt）；计数器 285／201／84 VERDICT OK（✅+1）。
- 下一刀：片174 浪二码修腿⑥（P-39/P-55 HttpClient 超时同根）。⛔ push（未推 328）・HEAD b03a7dc。

## 五十五、片174 浪二码修腿⑥：P-39/P-55 超时与可取消双翻牌（连落 20 刀第 11 刀）

- 同根两颗（Timeout 不设＋同步不可取消）两半皆已落地：GZ `fced27c`（自建分支 20 秒）＋HF `839bbcf`（顶栏取消入口・取消与失败分开报・取消轮回滚 ETag 检查点・删第二条不可取消同步路径）；守门定向 11/11（x64）；本刀零码改零测改・只补标题记账滞后。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates174.txt）；计数器 285／203／82 VERDICT OK（✅+2）。
- 下一刀：片175 浪二码修腿⑦（P-50 Downloads 目录）。⛔ push（未推 329）・HEAD e5cb9a8。

## 五十六、片175 浪二码修腿⑦：P-50 下载目录两段归宿翻牌（连落 20 刀第 12 刀）

- 两段归宿：HA `c35ac63` 按 (B) 落地（OneDrive 三形态＋AddIfUsable）→ VQ `4038e15` 按用户裁决把「索引进库」整条链拆掉（Everything 只留实时搜索・三件套卡片移除）；守门 StaleFileRowGateTests 钉拆后形状・定向 24/24（x64）；本刀零码改零测改。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates175.txt）；计数器 285／204／81 VERDICT OK（✅+1）。
- 下一刀：片176 浪二码修腿⑧（P-53 设置写盘失败隐身）。⛔ push（未推 330）・HEAD 73bb1df。

## 五十七、片176 浪二码修腿⑧：P-53 设置写盘失败隐身翻牌（连落 20 刀第 13 刀）

- 随 HC `d04fcdf` 落地：LastWriteError（成功复位・同锁）→ 保存二选一（Info 复位／HasSaveError＋语言键红字常驻标题下方）；死代码绑活；不阻止关页不弹模态；日志不再谎报。词闸门定向 9/9（x64）；本刀零码改零测改。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates176.txt）；计数器 285／205／80 VERDICT OK（✅+1）。
- 下一刀：片177 浪二码修腿⑨（P-103 单实例残留）。⛔ push（未推 331）・HEAD 073ad53。

## 五十八、片177 浪二码修腿⑨：P-103 单实例残留窄缝翻牌（连落 20 刀第 14 刀）

- 取向 (C) 已定在册且由现役代码实现：窄缝分支带原因退出并落日志（宁可一次「双击没反应」也不结束还在显示东西的进程）；绊线行「但按标题没能唤起它的窗口」在役＝重开条件第一现场已在岗；判定逻辑 InstanceHandoffTests 定向 14/14（x64）；单实例整体＝互斥体（b010498）＋属主校验＋残留回收三臂。重开条件不撤：日志出现那一行 ⇒ 落 (A)；伴随「组件在但点不到」⇒ 升级 (B)+(A)。本刀零码改零测改。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates177.txt）；计数器 285／206／79 VERDICT OK（✅+1）。
- 下一刀：片178 浪二码修腿⑩（P-121）。⛔ push（未推 332）・HEAD 7fc010b。

## 五十九、片178 浪二码修腿⑩：P-121 剩余半边 AI 请求超时翻牌（连落 20 刀第 15 刀）

- 扩展仓 `e1015f9`：三 chat 路径挂 180 s 请求超时（与桌面 180 s/批 同数对齐）；超时 ⇒ AiTimeoutError（ai.timeout・按失败处理）；暂停 ⇒ AbortError 透传照旧优雅暂停；Ollama 超时不再误报「无法连接」。扩展侧五格新测・npm test 150/150（+5）・tsc 通过。reconcileStars 半已闭（UN・`28c9e31`）⇒ 两半皆闭整体结案。
- 坑与修：扩展仓用户预暂存的 README/package.json 首提被裹挟（6 档）——软重置拆开重提为恰 4 档・用户两档回暂存区原状；该仓 git status 首列 M＝已暂存，add 前必须先看有没有别人的暂存。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates178.txt）；计数器 285／207／78 VERDICT OK（✅+1）。
- 下一刀：片179 浪二码修腿⑪（P-125）。⛔ push（未推 333）・HEAD f8e5f99。

## 六十、片179 浪二码修腿⑪：P-125 第四条阈值无数据出口翻牌（连落 20 刀第 16 刀）

- 按默认处置 A（先不记）结案：schema 零 new_tags・ClassifyRunner newTags 内存即弃・冒烟工具第四条如实「本档测不到」——三证在册；账本定向 16/16（x64）。重开条件不撤：aiusage 报出前三条任何越线（尤其 estimated 占比 > 50%）⇒ 按 C 落一列，不用 B。本刀零码改零测改。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates179.txt）；计数器 285／208／77 VERDICT OK（✅+1）。
- 下一刀：片180 浪二码修腿⑫（P-129）。⛔ push（未推 334）・HEAD 73bfe8f。

## 六十一、片180 浪二码修腿⑫：P-129 判据能力边界翻牌（连落 20 刀第 17 刀）

- 按默认处置结案（不付编译器级成本）：① NumberText 类注释互指在册；② FloatHoleGateTests 钉可判定半边（地板断言 ≥800・实测 1287 孔 0 违规）；③ 升级条件不撤：真查出分岔 ⇒ 升级活缺陷再谈类型级检查。「变量名那一格」仍是边界（SG2 台架量过全绿），默认不为其付 Roslyn 成本。数字闸门三套定向 56/56（x64）；本刀零码改零测改。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates180.txt）；计数器 285／209／76 VERDICT OK（✅+1）。
- 下一刀：片181 浪二码修腿⑬（P-171・浪二最后一颗）。⛔ push（未推 335）・HEAD 773d134。

## 六十二、片181 浪二码修腿⑬（浪二收官）：P-171 文案写死条数翻牌（连落 20 刀第 18 刀）

- P-171 选项 C 兑现：证人 TheCaptureToggleSentencesNameTheSameCountTheGateLists——从发起框选判据现场数名单，托盘配对表与状态行实参同一份；短句与开关两句数词逐语相符、占位符逐语零起连续；⛔ 不把 3 抄进判据（#289 口径）。反向台架两格各红一次。canvasInShotNote 半边已删数（表里无数字）无需证人。重开条件在册：入口增删 ⇒ 证人红 ⇒ 句子与数词表人手同步改；B 路线落地 ⇒ 证人按新机制改写。
- I18nWiringGateTests 定向 94／94（x64・证人前 93）；本刀只加一颗测试・零产品码改。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates181.txt）；计数器 285／210／75 VERDICT OK（✅+1）。
- 下一刀：片182 浪三①（C/D 类挂账注＋20 刀对账收尾）。⛔ push（未推 336）・HEAD 28c834c。

## 六十三、片182 浪三①：C 类挂账注 11 颗（连落 20 刀第 19 刀）

- C 类 11 颗逐颗挂账注已插各节标题行后（P-24/46/85/90/95/98/99/102/112/145/153）——等待条件逐颗转述、重开/翻案条件原样在册、题行不翻牌；引擎新加 NOTES 腿（不翻牌插注・同一套五词形/第N行/占位符/仓档名自检）。
- D 类批量盘点：余开放 75＝C 类 11＋⛔挡 4（P-56/170/172/192）＋既有积压 60（长期/架构/性能/产品/热榜/i18n 铺开）——普查正本 D:\StarMarkTmp\p164\open_census.txt；P-51/P-52 维持原状待拍板。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates182.txt）；计数器 285／210／75 VERDICT OK（0 立 0 结）；census 30。
- 下一刀：片183 浪三②（20 刀对账收官）。⛔ push（未推 337）・HEAD 18318e1。

## 六十四、片183 浪三②收官：20 刀对账全绿（连落 20 刀第 20 刀・收官）

- 对账器 recon183 十四验项全 PASS（正本 D:\StarMarkTmp\p164\recon183.txt）：20 笔 commit（164–182 十九笔在链按序＋本刀一笔）／报告节 §550–§五六九恰 20／交接节 §四十五–§六十四恰 20／翻牌 47/47 逐锚 ✅ 在位（浪一 33＋浪二 14・原锚归零）／挂账注 11/11 未翻／算术 163+47=210・122−47=75（起点 §549 在册・标题恒 285）／docgates 逐刀档在盘／census 30 恒定。
- 三浪合账：浪一 33 翻牌（5 刀）／浪二 14 颗码修或翻牌（13 刀・含扩展仓 e1015f9）／浪三 11 注＋对账（2 刀）；余开放 75 三层账在册（C 11 注／⛔挡 4／积压 60）・P-51/P-52 待拍板・C 类逐颗等用户/真机。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates183.txt）；计数器 285／210／75 VERDICT OK（0 立 0 结）。
- 连落 20 刀收官（下一批另立）。⛔ push（未推 338）・HEAD b16ab58。

## 六十五、片184 P-51/P-52 记账滞后翻牌（用户拍板收两颗）

- P-51 ✅：body 随 HB（`5b33cfd`）＋BK 改判（`ee8a589`：总开关＋间隔 6／24／72／168 小时）早已落地・标题补 ✅；P-52 ✅：body 随 GY（`38c5304`：`preemptPrevious`・后台索引不被前台键入取消）落地・标题补 ✅——两颗正文一字未动・配套测试在册。
- P-52 真机验收项留正文：开启本地磁盘搜索后看「索引进库」条目数与目录内文件数量级相符。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates184.txt）；计数器 285／212／73 VERDICT OK（✅+2）；census 30。
- 下一刀：B 类码修批开批分诊（tags= 无真机标记的候选约 13 颗逐颗读体定批）。⛔ push（未推 339）・HEAD 22b211e。

## 六十六、片185 B 类码修批分诊腿：四颗记账滞后翻牌（P-12/P-49/P-54/P-56）

- 分诊结论（13 颗候选逐颗读体）：记账滞后翻牌 4 颗（本刀：P-12/P-49 前提消失・P-54/P-56 落地未翻）＋真码修待拍板 6 颗（P-8 (A)／P-9 (A)／P-16 (A)／P-22 (B)／P-31 (A)+(C)／P-38 (A)——正文各带建议）＋产品拍板 2 颗（P-4／P-58）＋不动留痕 4 颗（P-23/P-120/P-126/P-139）＋挂账维持 1 颗（P-112 片182 注准确）。
- 翻牌 4 颗：P-12/P-49 前提消失（GQ `03e78d6`・R7 盘点在册）・P-54（HD `bc1e847`）・P-56（HG `b17e242`）——正文一字未动。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates185.txt）；计数器 285／216／69 VERDICT OK（✅+4）；census 30。
- 下一刀：等用户对 6 颗真码修逐颗拍板（P-8/P-9/P-16/P-22/P-31/P-38）后分刀落。⛔ push（未推 340）・HEAD 6798e5b。

## 六十七、片186 真码修批第 1/6 刀：P-22 (B) 搜索去重键对齐存储层 BINARY 不变式

- 修法：统一搜索合并去重单比较器拆双集合——file 键（file:// 归一本地路径）忽略大小写不变（Windows 路径口径）；其余 URI 与 source|source_id 回退键改 Ordinal 对齐存储层 BINARY；库里仅路径大小写不同的两条 http 行不再被搜索吞一条。
- 证人测 3 条：http 大小写兄弟都活・file 大小写塌一・真同条 http 仍去重；SearchServiceTests 定向 16/16（x64）。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates186.txt）；计数器 285／217／68 VERDICT OK（✅+1）；census 30。
- 下一刀：片187＝P-8 (A) 语言筛选 SQL 语言比较归一。⛔ push（未推 341）・HEAD 9a5ca05。

## 六十八、片187 真码修批第 2/6 刀：P-8 (A) 语言筛选 SQL 比较与下拉归一值三处口径对齐

- 修法：关键词搜索腿＋浏览腿两处 SQL 语言比较由 BINARY 原样相等改 trim + NOCASE——库里原样存的非规范大小写语言串不再被下拉归一值筛成 0 结果；与内存兜底三处口径一致；type 闸门与本地文件豁免原样保留。
- 证人测 2 条：搜索腿归一值命中非规范大小写存量（护栏：别的语言照旧筛掉）・浏览腿大小写＋空白变体命中；相关三套件定向 64/64（x64）。
- LivingSourcePointer 落空棘轮 30→28（#1020 第五次）：两串 P-33 旧号（ItemRepository.Search.cs:66-67）反撞非空＝本就没对着所句处，删号留锚（锚念 var innerTail = relevanceFirst）；正本 D:\StarMarkTmp\p164\diffcensus187.txt。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates187.txt）；计数器 285／218／67 VERDICT OK（✅+1）；census 28。
- 下一刀：片188＝P-9 (A) 备份还原计数诚实化（两 Import 回传实命中行数・虚报改告警）。⛔ push（未推 342）・HEAD 773487c。

## 六十九、片188 真码修批第 3/6 刀：P-9 (A) 备份还原计数诚实化——两 Import 回传实命中・虚报改告警

- 修法：用户状态/条目-标签关联两个 Import 回传实命中数（接口 Task 改 Task<long>），RestoreResult 按实命中填、实命中小于提供数时 StarLog.Warn 还原告警；关联按「对上了（含已在）」数——幂等重跑不算失配；UPDATE/INSERT 写入语义一字未动。
- 证人测 3 条：两 Import 回传实命中（0 行如实回 0・幂等重跑不假 0）・用户状态键漂移照实少报・关联键漂移照实少报；BackupServiceTests 定向 26/26（x64）。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates188.txt）；计数器 285／219／66 VERDICT OK（✅+1）；census 28。
- 下一刀：片189＝P-16 (A) WidgetStorage.Save→bool＋四封装透传失败＋UI 失败提示。⛔ push（未推 343）・HEAD ec8a5ae。

## 七十、片189 真码修批第 4/6 刀：P-16 (A) WidgetStorage 四封装透传未落盘＋UI 失败提示——null/false 不再冒充成功

- 修法：四个 CRUD 封装按 Save 实情报数（存布局/追加快照没落盘交回 null・删布局/删快照透传落盘结果）；Manager 五条存删出口先清后记「没写进磁盘」那句身份；三页四宿主凭它分辨「没有内容」与「没写进磁盘」，后者明说「改动未保存」；表添三键。
- 证人测 4 条＋接线闸门 3 条（四封装透传・五出口清记与四宿主计数・表三键恰一行且四列齐）；Widget 全滤定向 280/280（x64）。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates189.txt）；计数器 285／220／65 VERDICT OK（✅+1）；census 28。
- 顺手收两笔：账本 P-200 三颗 MakeUniqueName 调用点指针行移改对（census 29→28）；片173 漏挪的 EllipsisFamily 名单补记（AiClassify.cs 挪进改道名单・8→9 家・8/8 绿）。
- 下一刀：片190＝P-38 (A) SourceSyncResult 三态＋展示层着色（SyncCoordinator）。⛔ push（未推 344）・HEAD 54d51c5。

## 七十一、片190 真码修批第 5/6 刀：P-38 (A) SourceSyncResult 三态＋展示层着色——「不可用」不再与「同步成功」同形

- 修法：「不可用」照旧记 `Success=true`，第三态另立门户——`SourceSyncResult` 增 `Skipped` 旗与现算 `Status`（成功/跳过/失败三分，不落库不存档）；协调器双读数 `FailedCount`/`SkippedCount` 各走各的挑行手臂，跳过源逐颗列名，「为什么没参与」复用既有「源不可用」键；状态页着色三分：全绿照旧・有败照旧红・无败有跳走中性灰卡（表添一键「部分源未参与本轮同步」）。
- 证人测 3 条＋接线闸门 4 条（`Status` 现算不存档・跳过旗只在不可用分支抬・灰卡只在无败有跳时接线・表键三列互异零槽）；定向 274/274・全量 6747/6747（x64）。
- docgates 26/26（正本 D:\StarMarkTmp\p164\docgates190.txt）；计数器 285／221／64 VERDICT OK（✅+1）；census 28。
- 顺手收两笔：账本 13 颗行号指针行移改对（census 29→28）；交接档工作树行尾回掣 CRLF（片189 补记脚本写飞成 LF・仓库 blob 无恙）。
- 下一刀：片191＝P-31 (A)+(C) 写事务 `BEGIN IMMEDIATE`＋重入闸门（DbConnectionFactory＋事务点）。⛔ push（未推 345）・HEAD b1ff80e。

## 七十二、片191 真码修批第 6/6 刀（收口）：P-31 (A)+(C) 写事务 `BEGIN IMMEDIATE`＋同步重入排队闸门

- 修法 (A)：`DbConnectionFactory` 增 `ImmediateTxn` 与 `BeginImmediate`——18 处写事务从 deferred `BeginTransaction()` 换 `BEGIN IMMEDIATE`，删 19 行「开事务后手工挂 `conn.Transaction`」旁路；写锁在 `BEGIN` 那一拍占住——`SQLITE_BUSY_SNAPSHOT`(517) 的「读后升级」窗口根除，`busy_timeout` 只管真等待。
- 修法 (C)：`SyncAllAsync` 装排队闸门 `SemaphoreSlim(1,1)`——门口 `ThrowIfCancellationRequested()` 回绝已取消令牌（`OperationCanceledException` 本型与「闸没等到」的 `TaskCanceledException` 分口径）、闸被占留排队日志、`WaitAsync` 排队・`try/finally Release`；体抽 `SyncAllCoreAsync`。
- 证人测 6 条＋被牵动 3 测随行；定向 280/280・全量 6753/6753（x64）；docgates 26/26（正本 D:\StarMarkTmp\p164\docgates191.txt）；计数器 285／222／63 VERDICT OK（✅+1）；census 27。
- 顺手：账本 7 处行号指针 +29 改对；对账表旧区间反撞非空＝#1020 第六次（census 28→27）。
- 下一刀：真码修批六刀收口。对账表那片冻结快照攒了本批六刀的行移，下一轮对账刷新优先；其余挂账照账本名册。⛔ push（未推 346）・HEAD b1c29f1。

## 七十三、片192 对账刷新轮：对账表 33 行按六刀后真身整片重定位——落空棘轮 27→26（真修）

- 上节预告的行移欠账一次结清（码零改动）：只读探针先对拍旧文正本（REGION-MATCH 33/33）并逐行读码核对 33 行新引用才落笔；六颗改判行缀「⇒ ✅ 结案，见本条」与已翻主条对齐（P-8/P-11/P-16/P-22/P-31/P-38）、三颗 R7 快照旧号删号留锚、P-57/P-58 两行整行改写、其余 22 颗逐颗改号（正本 D:\StarMarkTmp\p164\diffcensus192.txt：33 行改号全表＋改盘脚印断言）。
- LivingSourcePointer 落空棘轮 27→26＝真修（码零改动，两读数间唯一变量＝对账表本身，⛔ 归进 #1020 那族「巧合」）；基线按读数改小 27→26（⛔ 手打）。
- 读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p164\docgates192.txt）；计数器 285／222／63 VERDICT OK（±0）；census 26；全量 6753/6753（x64・码零改动）。
- 下一刀：还原 qoder 的片193 工作面（WIP 快照 15 档 sha256 核对还原）；其余挂账照账本名册。⛔ push（未推 347）・HEAD e51a472。

## 七十四、片193 P-32 站点①：托盘窗口类"每轮重注册＋类里留着第一份绑实例的委托"（＋坑表 #1123／#1124／#1125）

- 接手第一步照旧是<b>现读编号轴</b>：这颗仓在我上一批之后被别的会话推了 36 颗提交（片151～190），报告／交接／坑表三套号全换了，我那三批的账也已由他们落账并放回我那次截断事故走丢的四颗键。
- 站点①修法＝<b>沿用仓里已修好的同一族形状</b>（`ClipboardWatcher.EnsureClassRegistered` 那一套：类别只注册一次・委托静态保活・派发看静态目标），⛔ 另开第二套机制、⛔ 走 `GWL_USERDATA`。站点②（`DittoSource` 假异步・吞 `ct`）仍开放，下一把若要接：那一改的射程是"按键路径可取消"，要先定"UI 线程⛔ 等"的判据长什么样（⛔ 顺手把 ReadAsync 改成 Task.Run 就算修好）。
- 真机还欠那一格（写进 P-32 的点验单，⛔ 写进发布说明）：`设置→一般→常驻托盘` 关→开一次，再右键托盘图标看菜单；本批证到的是机制根因（派发归属），⛔ 是屏幕上那颗菜单。
- **坑表 #1123**：三套编号轴（报告节号／交接节号／坑表号）会<b>被并行会话整体换掉</b>——本批动笔前现读到的是 五百七十六・七十一・#1122，而本会话记忆里那三批还是 五百四十二・三十七・#1117。**Why**：⛔ 现读就按记忆往下编号，会撞号或跳号，而撞号＝两份正文互相顶掉，比⛔ 写更坏。**How to apply**：每次接手先跑一把"三套轴各最大几颗"的只读探针（三行 grep 就够），再决定这一批叫什么。
- **坑表 #1124**：冒烟／探针那类"打印一个数"的尺也要<b>配一发变异</b>。本批 `tray` 那一跑第一次打印"第二轮实例收到 1 次"——那还⛔ 是证据；把派发改回"第一颗实例占着不放"（等价旧行为）后同一发读到 <b>0 次</b>并非零退出，才算证到它会说"不"。**Why**：只在修后跑一次的探针，分不清"修好了"与"探针永远报 ok"。**How to apply**：任何新落地的运行时探针，当批跑一次"坏形状"对照，并把两发的数字与退出码一起记进正本；还原一律整档写回原字节＋sha 核对。
- **坑表 #1125**：⛔ 在测试里另抄一份互操作 struct。本批那颗前提尺一开始自带一份 `WNDCLASSEX` 复刻，漏了尾颗 `hIconSm` ⇒ `cbSize` 报小了 8 字节，结果<b>第一次注册就失败</b>（atom==0），读数看上去像"Win32 前提不成立"、其实是尺自己坏了。**Why**：复刻的形状一旦与被问对象⛔ 同，测的就⛔ 是它。**How to apply**：能用被问对象自己的类型与入口就用它（本仓 `NativeMethods` 对测试装配可见＝`InternalsVisibleTo` 早有）；红在"我以为会绿的那一步"时，先怀疑尺的形状再怀疑世界。

- ⚠ 两条本批自查：① <b>片158 给 P-196 写的状态正文当时挂在 ✅P-284 那块里</b>（追加落到了档尾、题行没跟着搬），本批搬回；往活档"某一条目"补正文，锚要取那颗条目的<b>行尾</b>，⛔ 取整档档尾（那颗计数器与那颗指针尺都⛔ 看得见这种错位＝静默）。② 沙盒夹具里带<b>日期</b>的那几行会随日历变老：待办三行的截止是 10-31 播的绝对刻度，11-02 再扫就读成 昨日／2日超過／4日超過——⛔ 回归失效，但期望表必须跟着重播；每支 UPDATE 打完都要报 <code>rowcount</code>（第一次播错列＝改了 0 行而⛔ 报错）。**坑表 #1126**：活档条目"补正文"要按<b>条目行尾</b>落点（⛔ 档尾）；**#1127**：写库的 UPDATE 必须报 rowcount，"这条语句跑了"⛔ 等于"那几行改了"。

- 〔并轨补记〕本批＝qoder「片191（Tray）」移植到合并线＝片193；其坑表 #1123-#1127 已按其正文落进踩坑记录（批次标 片193・2026-11-02）。合并线读数：docgates 26/26（x64・正本 D:\StarMarkTmp\p164\docgates193.txt）・census 26・计数器 285/222/63・全量 6755/6755・⛔ push（未推 1）。
- 下一刀：片194＝P-32 站点②（Ditto 令牌下传＋两出口统一 Task.Run＋取消上抛）——三颗改档（DittoDatabaseReader・DittoSource・LivingSourcePointerGateTests）在 WIP 快照、DittoCancellationGateTests 在 staging 待放回，账本 P-20/P-26 改口、P-32 题✅＋Ditto bullets、对账表 R7 行、P-256 档尾〔片194 追加〕同批落。⛔ push（未推 1）。

## 七十五、片194 P-32 站点②：Ditto 那颗源「Task 形・同步体・令牌走到门口就被扔掉」——两处都有据＋棘轮第七次改小

- 接手第一步照旧现读编号轴：报告到五百七十九、交接到七十四、坑表到 #1127；本批＝qoder「片193（Ditto）」移植到合并线＝<b>片194</b>，正文只改刀号・本行换我方轴，仪器目录与台架正本照其时间线保名（`bench193`・`p157`＝其号・⛔ 改名）。
- 站点②的<b>账本原话先被现读否掉一半</b>：那句"实时搜索逐按键内联在 <b>UI 线程</b>调用 `SearchAsync`"早已不成立——`SearchService` 那颗实时源派发是 `Task.Run(() => s.SearchAsync(…), ct)`，注释自己就点着"Ditto/书签源同理是同步文件 I/O…留在调用线程上时一次键入就是一次整窗无响应"；`FetchAsync` 那一腿也是源内 `Task.Run`。真剩下两件事＝<b>令牌被扔掉</b>（调用方 `WaitAsync(ct)` 解了等，那轮 Ditto 全表 `LIKE '%…%'` 扫描＋每颗 clip 一颗 `Data` 点查照跑完＝逐按键各留一条在跑的整表扫描）・<b>两颗公共出口形状不一</b>（`Fetch` 自己 offload、`Search` 靠别人替它 offload）。
- 修法＝<b>沿用仓里那一族现成形状</b>（循环边界 `ct.ThrowIfCancellationRequested()`：`SyncCoordinator`／`ItemRepository.Local`／`RssPageViewModel`；上抛那道 `catch (OperationCanceledException) { throw; }`：本仓二十来处）：两颗公共出口统一 `Task.Run(…, ct)`・令牌下传进 `ReadRecent`／`Search` 的两颗循环（逐行取回＋逐颗补附件各一道）・门口先回绝（⛔ 再付"枚举进程＋读别的进程模块"那笔探测税）・<b>那颗"查询失败就交空表"的兜错前面各加一道上抛</b>——否则被掐掉的一次读降级成空表，`SyncCoordinator` 记成 `Success=true, PulledCount=0`＝正是 P-26/P-28 点名的那一族（本批⛔ 动那两条账，只把"取消"这条路分出去）。
- 有据＝两把尺＋一臂对照：源码尺 `DittoCancellationGateTests.BothPublicExitsLeaveTheCallingThreadAndHandTheTokenToTheQuery`／`TheReaderCarriesTheTokenIntoBothLoopsAndLetsCancellationEscape`・运行时尺 `Reader_HandsBackCancellation_InsteadOfAnEmptyTable`（两形）／`Reader_StillReads_WhenNobodyCancels`／`BothSourceExits_HandTheCancellationBack`＋对照臂 `BothSourceExits_StillReturnRows_WhenNothingCancels`。两臂变异各真红一次（正本 `bench193.py`／`bench193.txt`，还原后 sha 与原始一致）：<b>A 摘掉 `ReadRecent` 那道上抛⇒红 2 颗</b>（运行时读到"空表"＋源码尺计数）・<b>B 把 `SearchAsync` 退回同步体＋`Task.FromResult`⇒红 1 颗</b>（源码尺）。⚠ B 臂下运行时那颗照旧绿＝xUnit 的 `ThrowsAnyAsync` 连同步抛出一起收 ⇒ "有没有离开调用线程"这一维<b>只由源码尺管</b>，账本里明写它⛔ 能用运行时读作证。
- 活档连带三处：账本 P-32 题行转 ✅（不带 ✅ 那颗数 <b>64→63</b>・标题 285／带 ✅ 222・VERDICT OK）・P-26 那串被本批平移压进空行的旧号<b>删号留锚</b>・P-20 注记与对账表那格里"该文件现 187 行／211-219"两句一并改口（棘轮 27→26，来历记在 P-256 档尾〔片193 追加〕，正本 D:\StarMarkTmp\p157\fallen_probe157.py）。
- **坑表 #1128**：往活源档<b>加行</b>会让一颗"越档尾＝落空"的死指针<b>反撞非空</b>＝从"报红"升格成"说谎"。本批 Ditto 两档加行 ⇒ `DittoDatabaseReader.cs` 那两串旧区间不再被棘轮点名，而它压着的正文与 `ParseDropFiles` 毫不相干；同一批另一串却被平移压进空行＝真落空。两颗都只能靠<b>逐颗现读</b>点名（只读尺 D:\StarMarkTmp\p157\fallen_probe157.py），处置一律删号留锚。棘轮只问端点在不在，它天生看不见"落在无关正文上"这副脸（#1020 第七次）。
- **坑表 #1129**：红名提取器⛔ 认 xUnit 那一行 `[xUnit.net 00:00:01.29]     类.名 [FAIL]` ⇒ 台架报"RED・红名=[]"。汇总行只给颗数，<b>归责要靠点名</b>：本批靠两份 `.out` 正本手工重抽才对上（A 红 2・B 红 1，与汇总行逐颗相等）。＝仪器的<b>报错分支</b>第二次没被走过（名册 734 那一族）。
- **坑表 #1130**：中途崩掉的台架会让<b>上一跑的读数冒充本次</b>。那颗 log 原本攒到批末一次写，脚本在臂与臂之间抛了 `TypeError` ⇒ 我读到的"RED 2 颗"其实是上一跑的档；靠 mtime（档 11:24:56 vs 本次 11:28:55）才抓住。改法＝起手覆盖旧档＋<b>读数逐条 flush 落盘</b>＋批末再补一行"BENCH DONE"，看盘第一颗问mtime。
- **坑表 #1131**：here-doc 递 python <b>又折掉一层反斜杠</b>——写进账本那条仪器路径里的 `\f` 被解成 0x0C，活档出现"p157allen_probe157.py"这种断口。字节扫（FF／NUL／CR／LF 四颗）当场抓到并就地补回。规矩照旧：往活档递反斜杠一律 `chr(92)` 拼或 r-string，<b>写完立刻按字节扫</b>（同一族第八次）。
- **坑表 #1132**：新落一把运行时尺之前先问<b>"这一维到底由谁作证"</b>。本批那条"离开调用线程"的维度，运行时腿<b>结构上量不到</b>（同步抛出与故障任务在 `ThrowsAnyAsync` 里同形）⇒ 只能由源码尺管；这句话现在写在账本与测试卷首，⛔ 日后拿那颗绿去充"真机也验过 offload"。

- 〔并轨补记〕本批＝qoder「片193（Ditto）」移植到合并线＝片194；其坑表 #1128-#1132 已按其正文落进踩坑记录（批次标 片194・2026-11-02）。其「棘轮 27→26・〔片193 追加〕・计数器 285/222/63・文档尺 35/35」等读数属其时间线；合并线对应＝26→24・〔片194 追加〕・285/223/62・docgates 26/26（那步 27→26＝我片192 对账刷新轮先落过）。合并线读数：Ditto 一族 36/36・census 24・全量 6763/6763（24.8 min・x64）・⛔ push（未推 1）。
- 下一刀：片195＝qoder「片194（P-48）」移植＝真机读数定裁的纯文档批——每键重绘只有一发采样宽・列表只 realize 12 张，读数三件（最坏一次 UIA 读 16~27 ms・realize 12 张・帧差 t=333 那一发 24/120）＋翻案阈值三格写进账本 P-48，⛔ 只写「看着不卡」（坑表 #1133-#1137）；不碰码、免全量。

## 七十六、片195 P-48 真机读数定裁：每键重绘只有一发采样宽・列表只 realize 12 张（＋坑表 #1133～#1137）

- 接手第一步照旧现读编号轴：报告到五百八十、交接到七十五、坑表到 #1132；本批＝qoder「片194（P-48）」移植到合并线＝<b>片195</b>（纯文档批・码零改动・免全量），正文只改刀号・本行换我方轴，仪器目录与读数正本照其时间线保名（`p194`＝其号・`readings194`＝其正本・`seed194.py` 其造・⛔ 改名）。
- 这一刀的产出是<b>“不动”，但要把“不动”量出来</b>：读数三件（最坏一次 UIA 读 16~27 ms・realize 12 张・帧差 t=333 那一发 24/120）＋翻案阈值三格写进账本 P-48，⛔ 只写“看着不卡”。
- 借这一批把“屏幕计数尺⛔ 靠猜”立住：<code>ItemCard.xaml</code> 没有 <code>AutomationProperties</code> ⇒ 先跑 ControlType 直方图认形状（Button 101・Text 77・Pane 6…），再决定按什么数卡；帧差尺另配一颗<b>有卡／无卡</b>正件对照（19/120），否则 0 读数分不清“没动”与“看不见”。
- **坑表 #1133**：帧取样要盖住<b>被测量的窗口</b>。第一版只在 +150／+230／+930 ms 取样，报 0/400＝看着像“没有闪烁”——真相是合并窗 150 ms ＋搜索＋重绑落在 T0+~330 ms，三发全在窗外。改成一发 60 ms 的时间序列才拿到那一发。<b>How to apply:</b> 时间类判据先确认取样窗覆盖被测量的整段，再用“结果集真会变”的正件对照验尺不聋。
- **坑表 #1134**：<code>AutomationElement.Get(i)</code> <b>是 1-based</b>。我用 0-based 循环 ⇒ 交出 188 行<b>全空</b>读数（CT／NAME／RID 皆空）＝仪器聋，⛔ 是被测者空。改 <code>foreach ($e in $all)</code> 直接迭代。<b>How to apply:</b> 任何“逐颗读 UIA”的新尺，第一跑要先看到已知存在的元素（如 <code>SearchBox</code>）非空。
- **坑表 #1135**：从 PowerShell 5.1 订阅 UIA <code>StructureChanged</code> 收不到任何事件（计数器恒 0），而 <code>RemoveAutomationEventHandler</code> 也⛔ 是 <code>AutomationElement</code> 的方法 ⇒ 这条路<b>现场摆不出</b>。脚本自己报了 <code>INSTRUMENT_DEAF_ABORT_READINGS_INVALID</code> 并作废全部读数。<b>How to apply:</b> 换测量学（帧差＋忙碌下限），并把“臂摆不出”显式写成一行读数，⛔ 留一句“以后再说”。
- **坑表 #1136**：这套 WinUI3 栈里 <code>$e.Current.RuntimeId</code> 读回 <b>null</b>（<code>.GetType()</code> 抛 InvokeMethodOnNull）⇒ “同一颗卡换了容器没有”⛔ 能用身份量。要问容器生命周期，只能改问可见扰动窗口或 UI 线程忙碌下限。
- **坑表 #1137**：<code>.ps1</code> 里写 CJK 查询（无 BOM）被 PS 5.1 按 ANSI 解 ⇒ 送到应用的是坏码 ⇒ 搜索<b>合法地 0 命中</b>、realized=0，看着像“应用搜不到”。同一族第三犯（#1108／#1121）。<b>How to apply:</b> 屏幕探针一律 ASCII-only，要中文语料就写进 seed 库里那条。

- 〔并轨补记〕本批＝qoder「片194（P-48）」移植到合并线＝片195（纯文档批）；其坑表 #1133-#1137 已按其正文落进踩坑记录（批次标 片195・2026-11-03）。合并线读数：census 24（±0）・计数器 285/223/62 VERDICT OK・docgates 26/26・全量免跑（承片194 6763/6763・码零改动）・⛔ push（未推 3）。
- 下一刀：片196＝L4《file:// UNC 凭据泄漏》实现批（决策方 2026-11-03 定案＝cb0533e：LaunchGuard 增本地性判定与 IsSafeShellSelectTarget 双闸串联・门测八颗・⛔ 占 P 号・计数器 ⛔ 动）；其后片197＝qoder「片195（P-64）」码五档移植。

## 七十七、片196 决策 L4：UNC 凭据泄漏落地

- 接手第一步照旧现读编号轴：账本档尾 📌 决策笔（L4・cb0533e）＋决策正本 docs/决策-L4-UNC凭据泄漏.md——门测八颗表就是验收表，正本「状态」已改「已实现（片196）」。
- 这一刀动了三颗码档：LaunchGuard.cs（IsLocalOnlyPath＋档头销账）、ItemCardActions.cs（IsShellSelectTarget 三闸串联）、LaunchGuardTests.cs（+8）；全量 6771/6771（gate196.txt・testfull196.out 在 p194）。
- ⛔ 把 IsLocalOnlyPath 的 URI 分支当用户路径判据：真实链路里它收到的是 TryExistingPath 还原后的路径（两斜杠 file://C:/x 走 raw 格＝盘符形态照旧放行）；URI 分支拒 host「C」是纵深防御按决策表 host 规则的字面执行（坑表 #1138）。
- 🔶 同面未动：打开/预览/拖出/失联扫描四处仍可触 UNC 读（决策正本只圈「打开位置」）——要收先回决策方正本另立条目，⛔ 接手顺手收。
- 下一刀：片197＝qoder「片195（P-64）」码五档移植＋报文 §583/交接七十八（期全量 6776）。

## 七十八、片197 P-64：「这一行没写进去」得当面说出来——抛异常那一支接上 0 行那一支的同一颗出口

- 接手第一步照旧现读编号轴：报告到五百八十三、坑表到 #1138；本批＝qoder「片195（P-64）」移植到合并线＝片197（四刀最后一刀），其快照 docs 止于 P-48 批 ⇒ 本篇由我新写；快照六档 sha256 逐一过 manifest_final.txt。
- 这一刀动了五颗码档＋一颗新测档：StateWriteNotice（+WriteFailed・与 RowGone 分立）、UiStrings（+state.writeFailed 三语两槽）、HiddenPageViewModel／ItemCardActions（四颗「单行状态写」宿主的 catch 接 ShowError——先当面说、再记日志）、新档 HiddenRestoreNoticeGateTests（5 颗・挂 LocaleGlobal 串行集）；门测 5/5・全量 6776/6776（gate197.txt・testfull197.out 在 p194）。
- ⚠ 修法没落「常驻状态位」那形：四颗宿主全接 0 行那一支早有的右下角提示条（同一颗 ShowError）——⛔ 同一颗失败在两处宿主各一副样式；账本 P-64 题行转 ✅（片197 落），「属 UI 装配内改动、不可机检」那半句已过期（5 颗门测就是机检）。
- ⚠ ItemCardActions 快照基线早于片196：只取其三颗 catch 增量，L4 三闸（IsLocalOnlyPath→拒引号→磁盘存在）与 OpenLocation 内联注①②③原样保留——读这档时 ⛔ 拿快照对整档 diff；HiddenPageViewModel／UiStrings 与快照字节相同（3482／512405），SmokeTest 免移植。
- 下一刀：四刀移植线到此收口——无排队刀；P-4/P-58/P-9(B)/C 类挂账/P-112 归用户定夺。⛔ push（未推 5）。

## 七十九、片198 P-4 定案 (B)＋P-24 确认 (A)：两颗题行齐翻 ✅（用户裁决批）

- 接手第一步照旧现读编号轴：报告到五百八十四、坑表到 #1138（#1139 已排队随片199 落）；本批＝用户裁决批（原话「p4：B，其他均允许，你现在就可以真机测试」·2026-11-03）。
- P-4＝(B) 维持现状：参数原序保留即最终口径，同一资源仅参数顺序不同的两条被接受为两行；证人测 <code>Normalize_PreservesQueryParamOrder</code> 钉保序（谁排序谁红）；翻案条件＝真机读到裂行证据再按 (A) 配全库 source_id 重算迁移。P-24＝(A) 确认：保留字按普通词字面匹配、空格词隐式 AND、不实现布尔算符即最终口径（码零改动・BC-2 已配测）。
- 读数：门测 UriNormalizerTests 37/37・全量 6777/6777・census 24・计数器 285/226/59（两题行齐翻：带 ✅ 224→226／不带 61→59）・docgates 26/26。
- ⚠ 仪器坑 #1139（排队）：cmd「echo EXITCODE=%ERRORLEVEL%&gt;&gt; file」的「0&gt;&gt;」绑 fd 0 重定向，EXITCODE 行不落档（197/198 同病）——判绿认汇总行「已通过! 失败: 0」，修法「&gt;&gt;file echo …」前置重定向。
- ⚠ 工作树里已躺着 199 的码（趁 198 套跑预落）：<code>BackupRepository.cs</code> 两处 Normalize＋<code>BackupServiceTests.cs</code> 证人测④⑤——接手 199 时那两档是<b>已改未测</b>态，先跑 gate199 再动账本。
- 下一刀：片199＝P-9(B)（期全量 6779）；其后片200＝P-58 信封上浮（设计定案在册）・片201＝P-145 (A) 验签钉哈希；真机批授权已给（P-112＋P-32 托盘点验＋P-46 (A) 取证＋P-85/95/102 观感截图）。⛔ push（未推 6）。

## 八十、片199 P-9 (B)：还原侧查找键与条目写入口径归一（证人测④⑤・坑表 #1139 落）

- 接手第一步照旧现读编号轴：报告到五百八十五、坑表到 #1139；本批＝P-9 (B) 根因修（用户裁决原话「其他均允许」·2026-11-03——覆盖 11-01 只授权 (A) 那笔）。
- 码两处：<code>ImportUserStateAsync</code> @sid 先 <code>Normalize</code>（<code>BackupRepository.cs:143</code>）・<code>ImportItemTagLinksAsync</code> INSERT 与 probe 共用同一颗归一 sid（<code>:219</code>）——两把尺子同一颗键；非 http(s) 键原样透传。证人测④⑤用 www.github.com→github.com 漂移键：先自证写侧归一前提（<code>item.SourceId</code> 断言）再断言还原命中（修前 0）＋幂等重跑不假 0。
- 读数：门测 28/28（gate199.txt）・全量 6779/6779（testfull199.out）・census 24・计数器 285/226/59（±0・不翻题行——P-9 片188 已 ✅，本批只补 (B) bullet）・docgates 26/26（docgates199.txt）。
- 坑表 #1139：cmd「echo EXITCODE=%ERRORLEVEL%&gt;&gt; file」的「0&gt;&gt;」绑 fd 0——EXITCODE 行不落档（197/198 同病）；判绿认汇总行「已通过! 失败: 0」；修法「&gt;&gt;file echo …」前置重定向（testfull199.cmd 起启用）。
- 下一刀：片200＝P-58 信封上浮（设计定案在册：<code>FetchResult</code> 信封・GitHubClient <code>LastFetchTruncated</code>・UiStrings <code>top.syncDoneTruncated/top.syncTruncatedTitle/sync.src.truncated</code> 三语・InfoBar 截断走 Informational・<code>SyncCheckpointOrderGateTests:28</code> 锚随签改）；其后片201＝P-145 (A) 验签钉哈希；真机批（P-112＋P-32 托盘点验＋P-46 (A) 取证＋P-85/95/102 观感截图）授权已给。⛔ push（未推 7）。

## 八十一、片200 P-58：Truncated 信封上浮——超限那轮从日志抬到汇总句与灰卡（对账刷新轮 census 24→21）

- 接手第一步照旧现读编号轴：报告到五百八十六、坑表到 #1139；本批＝P-58 信封上浮（P-57 (A) 落码时截断只到日志，本批整链抬到界面），P-58 题行随本批翻 ✅。
- 生产面：<code>IItemSource.FetchAsync</code> 回执＝<code>FetchResult</code> 信封（载荷＋<code>Truncated</code> 旗・<code>Full()</code> 给本地源）；<code>GitHubClient.LastFetchTruncated</code>（<code>GetAllStarredAsync</code> 内收旗・truncated 臂复位检查点后举旗＋Warn）；<code>GitHubSource</code> 同一拍读走；Ditto／Everything／Bookmarks 交 <code>Full</code>；<code>SyncSummary</code> 三链（top.syncPartial＞top.syncDoneTruncated＞top.syncDone）＋<code>TruncatedCount</code>／<code>TruncatedLines()</code>＋灰卡合订 <code>SkippedOrTruncatedLines()</code>（<code>lineJoin</code> 全 src 一处取词——主窗自取会红 ReasonWord ②，本批已收）；UiStrings 三键（<code>top.syncDoneTruncated</code> 3 槽英文 label 形・<code>top.syncTruncatedTitle</code>／<code>sync.src.truncated</code> 0 槽）。
- 测面：TriState 10 Facts（含行为④⑤与灰卡形状③两颗新钉）、ReasonWord 15 键、CheckpointOrder／StaleFileRow 锚随签改、测桩/调用 15 处信封化（LazyClient 假源补 <code>Assert.False(fetch.Truncated)</code>）。
- 读数：gate200 325/325・gate200b 57/57・全量 6783/6783（testfull200.out・EXITCODE=0）・census 21（对账刷新轮 #1020 第八次：四串换号・三串自然愈合・p164/diffcensus200.txt・闸基线 24→21）・计数器 285/227/58（P-58 翻 ✅）・docgates 26/26（docgates200.txt）。
- 下一刀：片201＝P-145 (A) 下载验签钉哈希（安装器 Everything-1.4.1.1028.x64-Setup.exe・便携包 1024 双钉 SHA-256・SDK 滚动走 WinVerifyTrust＋Subject 含 voidtools）；其后真机批（P-112＋P-32 托盘点验＋P-46 (A) 取证＋P-85/95/102 观感截图）。⛔ push（未推 8）。

## 八十二、片201 P-145 (A)：Everything 下载点验——两包钉 SHA-256＋SDK 验 voidtools 签名，三臂 fail 一律删净降级

- 接手第一步照旧现读编号轴：报告到五百八十七、坑表到 #1140；本批＝P-145 (A) 下载点验（P-29 纵深缺口里「未校验原生 DLL 就地加载」那半），P-145 题行未翻——重开条件里真机配合（装／不装 Everything 各跑一遍）那半留真机批。
- 生产面：新档 <code>EverythingDownloadTrust</code>——<code>InstallerSha256</code>（874e87dc…8149）／<code>PortableZipSha256</code>（4be08517…e8f5）双钉常量（2026-11-03 官网实测・升级版本号时随 URL 一起换钉）；<code>VerifySha256</code>（大小写不敏感・兜安装器臂非原子直写截断）；<code>IsAuthenticodeTrusted</code>（WinVerifyTrust・UI_NONE＋REVOKE_NONE・VERIFY 后 CLOSE 收状态句柄）；<code>IsVoidtoolsSigned</code>（链验过＋Subject 含 voidtools）；internal <code>TryGetSignerSubject</code>（CryptographicException→null）。<code>EverythingQueryQueue</code> 三臂：安装器臂哈希不过＝删包＋false（验在 Process.Start 前）；SDK 臂验签不过＝删 DLL 与 zip（留缓存＝下次 File.Exists 跳过验签・必须删净）＋false；便携包臂缓存同验・不过＝删包＋null。三臂 fail 全走「删净＋日志＋降级」。
- 测面：<code>EverythingDownloadTrustTests</code> 十二格（行为六＋形状六；正件＝coreclr.dll 内嵌签——notepad 是 catalog 签名文件模式不认；形状钉：双钉 64-hex・哈希/URL 全 src 单出处・三验点在位・WinVerifyTrust 声明恰一处）。
- 途中坑：WinVerifyTrust 第三参＝WINTRUST_DATA（内含 union choice 指到 FILE_INFO）⛔ 直传 FILE_INFO——直传则错误码随内存布局漂移且照常返回（三探针同错・坑表 #1140）；正件夹具用内嵌 Authenticode 的（coreclr.dll），System32 系列多为 catalog 签名。
- 读数：gate201 67/67・全量 6795/6795（testfull201.out・EXITCODE=0・16 m 36 s＝6783＋12）・census 21（census_post201.txt・零指针改动）・计数器 285/227/58 VERDICT OK（P-145 账本子节不进计数器）・docgates 26/26（docgates201.txt）。
- 下一刀：真机批（P-145 真机配合：装／不装 Everything 各跑一遍＋P-112 截屏开关＋P-32 托盘点验＋P-46 (A) 取证＋P-85/95/102 观感截图）。⛔ push（未推 9）。

## 八十三、片202 真机批收口：六题行齐翻（P-85/95/98/102/105/112）＋P-145 两腿三真缺陷交修批＋新登记 P-285～P-288（坑表 #1141～#1149）

- 接手第一步照旧现读编号轴：报告到五百八十七、交接到八十二、坑表到 #1140；本批＝真机批收口（零码改・纯文档批・全量免跑承片201 6795/6795）。
- 观感四颗（P-95 纯图标／P-85 抗锯齿／P-102 缩放把手／P-98 Snipaste 手感）用户裁决「符合预期」齐翻 ✅；P-105「工具条不会缩小・当前效果就可以」⇒ (A) 现状收口（⚠ 正文 fit 那句与真机现读的出入照实记档・不充当重开）；P-112「不收」转正式口径。
- P-145 两腿读数全对（真 DLL 验签=0・CN=voidtools PTY LTD・zip 非 PE 正常・装好那腿端到端查询通・用户机三件哈希与备份一致）＋三真缺陷交修批：①验签握锁 0x80092003 假阴性（先松手再验）②同锁 File.Delete 被吞＝「已删」说谎（删除核销）③EnableAsync 丢 SDK 臂结果（接回去向）；题行仍不翻——(A) 运维口径归用户。
- 新登记 P-285～P-288：Boards 顶栏遮挡（建议收菜单）・BoardsEnabled 关不关画板窗（读码坐实）・语言不跟随画板（订阅链通・断点待定位）・Snipaste 口径钉死＋显式「选择」工具＋工具条视觉精修。
- 坑表 #1141～#1149 九枚落踩坑记录（验签握锁假阴性＋同锁删除说谎／EnableAsync 丢弃／Win11 XAML 任务栏 RawViewWalker＋溢出浮层／auto-hide 唤栏 ~0.9 s／主窗隐藏 rect=∞／WinRT 前台静默／#32768 UIA 0 项／PS int 先算后拼／无 BOM CJK 码点 -join）。
- 读数：docgates202 26/26・census 21（±0）・计数器 289/233/56 VERDICT OK（带 ✅ 227→233・新立 4）。⛔ push（未推 11）。
- 下一刀：三缺陷修批（P-145 链路三处）→ 画板批（P-285～P-288）；P-145 题行翻不翻归用户拍板。

## 八十四、片203 P-145 三真缺陷修批：先松手再验＋删除核销＋EnableAsync 两臂接回就绪（坑 #1141/#1142 落地）

- 接手第一步照旧现读编号轴：报告到五百八十八、交接到八十三、坑表到 #1149；本批＝三缺陷修批（码改两档：<code>EverythingDownloadTrust</code> 新 TryDelete・<code>EverythingQueryQueue</code> SDK/安装器/便携包三臂＋EnableAsync）。
- ①先松手再验：块形 using 收干净写句柄与 ZipArchive 读锁再验签（原先 using var 跨验签＝0x80092003 假阴性・删 zip 从未真成过）；②删除核销：TryDelete（Delete 后 File.Exists 复核）三臂失败路径全走它、真实结果进日志；③EnableAsync 块体化＋<code>sdkReady && ownedRunning</code> 合取・未就绪打 Warn（设置页调用方本就吃 Failed 态，零 UI 改动）。
- 测面 <code>EverythingDownloadTrustTests</code> 12→16 格（行为⑦＋形状⑤′⑦⑧⑨）；读数：gate203 71/71・全量 6799/6799（＝6795＋4・18 m 28 s）・docgates203 26/26・census 21（±0）・计数器 289/233/56 VERDICT OK（持平）。⛔ push（未推 12）。
- 下一刀：画板批（P-285～P-288 一族）；P-145 题行翻不翻仍归用户拍板。

## 八十五、片204 画板批：P-285 收合钮＋P-286 关开关逐窗收＋P-287 发侧读数日志（开放）＋P-288 核对注（开放）＋P-289 倒置判据新立同批结案（坑 #1150）

- 接手第一步照旧现读编号轴：报告到五百八十九、交接到八十四、坑表到 #1149；本批＝画板批（码改五档＋闸门四档；新立 P-289 同批结案）。
- ①P-285：BuildStage「⋯」收合钮默认收起・点翻板（U+22EF 语言中立・色尺 18/13/13・六 add 顺序不动）；②P-286：名册 CloseAll（锁开窗集合快照、逐扇 Close＝各自关窗协商・单扇失败记 Warn）＋开关变更处理在刷托盘后挂「关＝逐扇收」；③P-287：ReapplyAppearance 加 <code>boards.lang.push code=…</code> 发侧读数日志（有而没换＝桥/引擎・缺＝宿主）；条目保持开放待真机；④P-288：activeTool=selection 待 bundle 快证；两建议归后续批；条目保持开放；⑤P-289：读档判据倒置修（is { } d && … == true）＋闸门整形钉死（禁项读抹注释后代码）。
- 测面四闸：BoardsSettings（加强＋新 Fact）・BoardAppearance（改名＋新 Fact）・BoardWindowBridge（新 Fact）・BoardWord（色尺 18/13/13）；读数：gate204 1142/1142・全量 6802/6802・docgates204 26/26・census 21（±0）・计数器 290/236/54 VERDICT OK。⛔ push（未推 13）。
- 下一刀：用户手测三步（P-285 观感／P-286 关开关收窗／P-287 真机切语言读日志定界）→ 按读数定 P-287 断点或结案。

## 八十六、片205 画板批：深浅色真因修（页侧粘性 props・坑 #1151）＋P-287 换语言链双修（开放待复测）＋P-290 同板去重新立同批结案＋P-285 侧查注（归片206）

- 接手第一步照旧现读编号轴：报告到五百九十、交接到八十五、坑表到 #1150、账本到 P-289；本批＝画板批（码改四档＋闸门两档；新立 P-290 同批结案）。
- ①深浅色真因：页侧每一发外观消息只带自己那一颗键、从 baseProps() 重拼一挂 props——后发抹先发（末挂只剩 langCode ⇒ 恒浅色）；修＝粘性档 stickyProps 整份并挂（board-bridge.js 双份同步＋manifest 条目更新）。
- ②P-287 双修（待复测）：Locale 多播改逐户喊逐户兜（抛户留痕 <code>locale.changed.subscriber.threw</code>・根因另立一案）；画板窗入口读数 <code>boards.locale.tap</code>＋三颗重贴逐颗兜（<code>boards.locale.paste.threw</code>）。复测三层日志定界：链抛痕／入口读数／发侧读数。
- ③P-290：同板连点两下＝双引擎冷启卡顿＋双写同一档；名册先查后起（lock (_open)・FirstOrDefault・Activate＋dedupe 留痕）；新起⛔ 去重。
- ④P-285 侧查注（归片206）：菜单 DOM 读数齐（main-menu-trigger・dropdown-menu-group・dropdown-menu-item base・portal 挂 body＝MutationObserver）；注入落点＝桥侧＋两颗新协议名（export.request／scale.request）。
- 测面：BoardAppearance 三新 Fact＋I18nContract 一行为 Fact（OneThrowingSubscriberMustNotSilenceTheRestOfTheChain）；读数：gate205 1188/1188・全量 6806/6806・docgates205 26/26・census 21（±0）・计数器 291/237/54 VERDICT OK。⛔ push（未推 14）。
- 下一刀：用户复测四步（深色开板／切语言读三层日志／同板连点／看 134604 笔迹）→ 按读数定 P-287 翻牌或续修；片206＝菜单注入重做（协议名＋桥 MutationObserver）。

## 八十七、片206 画板批：P-285 重做结案（五动作搬进引擎主菜单・协议进 10／出 8）＋P-287 真机复测翻牌＋P-291 装载路活态新立同批修结案＋P-292 代码关窗协商新立同批修结案（坑 #1152）

- 接手第一步照旧现读编号轴：报告到五百九十一、交接到八十六、坑表到 #1151、账本到 P-290；本批＝画板批（码改六档＋测试面六档；新立 P-291／P-292 同批结案）。
- ①P-285 重做：五颗动作搬进引擎主菜单（扳手钮底下・组题 StarMark）——桥侧 MutationObserver 兜挂点＋标记属性查重＋五项序 png→pin→svg→scale→background＋点完替用户合扳手钮；宿主四颗新 case＋PushMenuLabels 六键整推（半份＝菜单冻在旧话上）；协议进 8→10／出 7→8（export.request〔必带 kind〕／scale.request 进向・menu.set 出向）；色尺 18/13/13→12/7/7；侧查注挂点（⛔ body portal・按需挂应用 DOM）／方向两处就地更正。
- ②P-287 翻牌 ✅：真机开着画板就地切语言、画布跟着换（片205 双修后链路通）；三层定界日志口径留档。
- ③P-291：深色开旧板仍白＝装载那一拍只递一颗参、缺了「缺键拿哪一份 appState 兜」那颗第二参（引擎按自家恒 light 默认补）；修＝现读活 appState 递进去；装载路那一行未另立闸、归下一批画板闸补钉。
- ④P-292（坑 #1152）：WinUI 代码调 Window.Close() 不响 AppWindow.Closing（两套关窗各响各的钟）——关开关那条臂静默关窗；修＝BeginCloseFlush 公共身体＋CloseThroughNegotiation（桥活＝与按×同一副・桥死直接关）＋名册逐扇改道；LeaveAnyway 注释因果链被证伪（行为碰巧无恙・归下批读码对齐）。
- 测面六档：BoardWindowBridgeGate（TheBarRow 整格换成 TheEngineMainMenu 九格＋NeverInvent 四新 case＋ThePanelSpeaks 签名＋TheExportLands ④⑤＋TheTwoExportKnobs ⑧＋排序错误消息修）・BoardBridgeProtocol（名单 10/8＋③ kind 化＋新 TheMenuRequestFamily）・BoardWordGate（色尺 12/7/7＋两 token 各 2→1＋doc 段）・BoardPinExitGate（TheFifthExitIsWiredAtAllThreePlaces 重写）・BoardsSettingsGate（CloseAll 体钉改道）・BoardLinkGate（⑦重写：八颗数组＋头注三行整段＋idle 只剩 paste.query）。
- 读数：gate206 1189/1189（2 m 3 s）・全量 6807/6807（17 m 29 s）・docgates206 26/26（p206/docgates206.txt）・census 26→21（五颗旧指针顶漂＝删号留锚就地更正）・计数器 293/240/53 VERDICT OK（题行 291→293・结案 237→240・开放 54→53）。⛔ push（未推 15）。
- 下一刀：用户手测三步（深色开旧板／关开关看那一问／引擎菜单五动作观感）；P-288 两愿、P-291 装载路补钉、LeaveAnyway 注释对齐归后续批。

## 八十八、片207 画板＋截图批：P-285 白条残余收进（folder.request 进 11・menu.set 扩十键・注入项双类内芯就地修）＋P-288 两愿落地结案（显式「选择」工具・组选组动组删・工具条精修）＋P-292 LeaveAnyway 注释读码对齐（坑 #1153 全量假红）

- 接手第一步照旧现读编号轴：报告到五百九十三、交接到八十八、坑表到 #1153、账本到 P-292；本批两腿（画板腿＝P-285 白条残余；截图腿＝P-288 两愿）＋P-292 读码对齐；码改 15 档＋测试面 10 档＋新档 1。
- 画板腿（P-285 白条残余）：右上角那一行白条整块退役——「打开所在文件夹」收进引擎主菜单第六颗动作项（folder.request・Inbound 10→11・资格 folderEnabled 只认 _exportPath 真落盘的那一份），两行读数（status／hidden）做成只读行挂同一组（空话＝整行收起）；menu.set 六键→十键整推；注入项就地修双类 dropdown-menu-item dropdown-menu-item-base＋__text 内芯（真机量到的黑字小号脸）。
- 截图腿建议一（显式「选择」工具）：工具条 BarRow 首位新「选择」钮（UI-only _selectTool・⛔ AnnotationTool 枚举加名・与 SetTool 互斥・光标 Arrow）；点选单条／拖框圈一组（band 三件套・主选 hits[^1]）；组拖每帧整块重画＋节流、松手 ReplaceMany 一步历史（组删／方向键组臂同口径）；Esc 三级（组→单→无）；与「点住即拖」并存——选择态点回文字那条＝松手进文字编辑；多选提示条 capture.selectionTipMany 三语在表。
- 截图腿建议二（工具条精修）：BarNormal 0x00 透明（悬停态走 WinUI 默认模板 PointerOver＝绕开 PointerEntered += 封锁）、CornerRadius 4、Separator Height 15 居中、按钮 Padding 5,3,5,3、BarRow Spacing 3——不改语义不增按钮。
- P-292 读码对齐（行为不动）：LeaveAnyway doc 注释改口——那一记 Close() 走代码关窗直通路、⛔ 不路过 OnAppWindowClosing 那口钟（#1152 平台事实），「第二拦」无从谈起；旧注因果链已证伪、只对齐口径；闸门只钉方法体、doc 改口不破钉。
- 测试面：新档 CaptureSelectToolGateTests（11 格）＋InkDocTests／CaptureGeometryTests 各 +2＋CaptureOverlayGateTests／PinEditTests／TwoStageCaptureTests 锚点消歧＋CaptureReasonGateTests 宿主计数钉 4（批量与单条共用 ShowResizeFailed）＋CaptureNoticeWiring resizeFailed 恰 1 恢复＋画板腿四档随协议 11／8・menu.set 十键整形。
- 读数：build207 0 错 0 警；gate207 1189/1189；gate207cap 545/545（17 m 10 s・过滤器补 CaptureNoticeWiring）；全量 6822/6822（22 m 22 s・TEMP 重定向 D 盘后）；docgates207 26/26；census 21；计数器 293/241/52 VERDICT OK（结案 240→241・开放 53→52）。
- 下一刀：用户手测四步（①画板右上角无白条＋引擎主菜单六项含「打开所在文件夹」；②截图链选择钮点选／拖框圈组／组拖组删；③Esc 三级退选＋多选提示条；④工具条观感）；P-291 装载路那一行补钉仍归后续批。⛔ push（未推 16）。

## 八十九、片208 画布侧对标批：P-288 画布「选择」工具（CanvasService.Select.cs 新分段・点选/框选/组拖一步历史・选中框只进提交缓冲・逐边裁剪）＋画布工具条图标化（BarGlyphs 共库 17・Iconize 窄路・取词表 7 退役 7 新增）＋旋转把手修复（TryBeginGrab 把手先测・坑 #1154 MethodBody 切片带签名行）

- 接手第一步照旧现读编号轴：报告到五百九十四、交接到八十九、坑表到 #1154、账本到 P-292；本批单腿＝P-288 画布侧（「选择」＋工具条图标化）＋旋转把手顺带修；码改 18 档＋新档 2（CanvasService.Select.cs・CanvasSelectGateTests.cs）。
- 画布「选择」：UI-only _selectTool 一盏灯（⛔ CanvasTool 枚举加名）＋选中集按实例存＋橡皮筋 _bandTo；点选问 AnnotationPainter.HitTest（容差 8）・命中已选组＝拖整组・空白拖＝框选；组拖节流重烤持久层（墨跟手走）・松手 ReplaceMany 一步历史；空框取消（余像连同脏区由 DropSelection 收——先清 _bandTo 会滞留一帧）；选中框与橡皮筋只画提交缓冲（持久层之上・光晕之前）＝快照/存图/贴图不带；画进 clip 四条边各自求交（⛔ box∩clip 再画交边——clip 常只盖中间会画假线漏真边）；Undo/Redo/ClearAll 先 DropSelection 兜陈旧实例；Esc 第一级认选中那组（CloseWorkInProgress）。
- 图标化：BarGlyphs 共库 5 形状＋12 动作记号（17 glyph・两宿主共用）；XAML 动作钮全换记号・Iconize 一条窄路贴面＋登记无障碍名（每颗只交键）・免挂说明只 Board/Curtain/Halo/Pin 四颗；取词表 7 退役 7 新增（canvas.btn.{toBoard,undo,redo,clear,halo,copy,exit} 退役・canvas.bar.tip.{select,clear,copy,save,exit}＋canvas.status.{select,selectThrough} 新进・board/through/curtain/save 仍在岗）。
- 旋转把手（截图链）：TryBeginGrab 先测选中条把手再落全档命中——按把手那一按就是旋转，不再被全档命中截走；证人 TheHeldMarksHandlesWinThePressBeforeTheFullHitTest（gaterotate 94/94 先行）。
- 闸门面：新档 CanvasSelectGateTests（14 格）＋CanvasBarWordGateTests 事实②③重写（下界 20・免挂四颗）＋CanvasWiringGateTests 名单扩 10＋TwoStageCaptureTests Iconize 钉＋CaptureOverlayGateTests 共库 5→17＋CaptureSelectToolGateTests 把手 Fact＋RssPluralGateTests BeVerb 16→17（新英文行 {0} is active＝按钮名固定格⛔ 随槽变）；坑 #1154＝MethodBody 切片带签名行（“第一句必须是 X”先跳开括号——InnerBody helper・SourceGate 本体不动）。
- 读数：build208 0 错 6 警（存量分析器警非本批引入）；gaterotate 94/94；gate208 157/157；全量 6837/6837（testfull208b.out・14 m 3 s・TEMP 重定向 D 盘）；docgates208 26/26；census 21（P-111 行内号换号 175-177→195-197 后回基线）；计数器 293/241/52 VERDICT OK。
- 下一刀：用户手测五步（①画布「选择」钮点选/框选/组拖・Esc 或再点取消；②Ctrl+Z 一步整组回原位；③图标化工具条＋状态行「选择中…」；④选中状态下存图/复制产物不带蓝框；⑤截图链旋转把手那一按就是旋转）；P-291 装载路那一行补钉仍归后续批。⛔ push（未推 17）。

## 九十、片209 P-291 装载路补钉批：片206 修了 applyBoardLoad 兜底递活态 appState 那一行、当批未立闸——本批补上（BoardAppearanceGateTests 新格 TheLoadFallsBackToTheLiveAppStateForKeysTheSceneFileDoesNotCarry・三钉：兜底行取引擎现读恰 1・第二参递进去恰 1・单参形状禁回），产品码零改动纯闸批

- 接手第一步照旧现读编号轴：报告到五百九十五、交接到九十、坑表到 #1154（本批零动）、账本到 P-292；本批单腿＝P-291 装载路补钉（账本 P-291 条目「归下一批画板闸补钉」那句的下一批＝本批，已落地）。顺带记档：P-288 画布侧用户手测通过（选择／图标化／切语言／截图链四绿；Ctrl+Alt+U 键位与存图落点两问均系既有设计——画布全局撤销键＝Ctrl+Alt+U ⛔ Ctrl+Z・存图不弹框直落图片库 StarMark Screenshots 名册）。
- 补的钉：单参形状 L.loadFromBlob(blob) 悄悄回来时从前全仓无一格会红（片206 修了行为、当批未立闸）；现在三钉齐——var live = API && API.getAppState ? API.getAppState() : null; 恰 1（⛔ 宿主另拼假活态）、L.loadFromBlob(blob, live) 恰 1、单参形状禁回（回来＝P-291 根因原样复活）。档里自己的键由场景档赢＝引擎侧行为，闸外；桥双份同步照旧有闸（BoardSceneStoreGateTests ⑦，本批零改动照绿）。
- 读数：gate209 190/190（Board 族十档过滤）；全量 6838/6838（testfull209.out・21 m 4 s・EXITCODE=0・TEMP 重定向 D 盘）＝6837＋1（新格）；产品码零改动、坑表零动（无新坑）。
- 下一刀：无排队刀——账本开放条目逐颗核对后按用户定夺。⛔ push（未推 18）。

## 九十一、片210 账本翻牌批：52 颗开放条目全数拍板——翻 11 颗（B组 6＋P-46＋P-1/60/86/99）、30 颗拍板注记、新立 P-293/P-294，纯文档批

- 接手第一步照旧现读编号轴：报告到五百九十六、交接到九十一、坑表到 #1154（本批零动）、账本到 P-294；计数器现读＝295/252/43（bin/WI37C/count_ledger.py 现跑・VERDICT OK）。
- 拍板结果全在账本（每颗条目头一颗〔片210〕注记）：工程刀队列（已授权/已拍板）＝P-30+89 DPAPI（优先）→ C 组性能批（P-45/43/48/23/36/47）→ P-28B′＋P-44 → P-26A → P-25+57A → P-34B → P-59 加「📋」档 → P-5 落地 → P-6A → P-7A → P-126 先A；功能刀队列＝P-293 GLM 真测链路（P-30 先行）→ P-294 AI 仪表盘 → P-63 剪贴板浮层 → P-80 贴图保留 → P-82 语言选择器 → P-93 拖放回执（性能批后・参考 deskbox）→ P-120 扩展仓修（已授权）；P-46 维持现行、(B) 否决，已翻牌。
- 读数：docgates210 26/26；census 21（＝基线）；计数器 295/252/43 VERDICT OK；坑表零动（无新坑）；产品码零改动。
- 下一刀：P-30+89 DPAPI 封装（A 案已备好：明文回落＋首读透明升级＋机检判据）。⛔ push（未推 19）。

## 九十二、片211 P-30+89 落地：github.json 的 PAT 与 settings.json 的 AI Key 走同一颗 DPAPI 封装（SecretProtector・明文回落＋首读透明升级・解不开当「没配」）

- 接手第一步照旧现读编号轴：报告到五百九十七、交接到九十二、坑表到 #1154（本批零动）、账本到 P-294；计数器现读＝295/254/41（bin/WI37C/count_ledger.py 现跑・VERDICT OK）。
- 事实源：src/StarMark.Abstractions/SecretProtector.cs（「dpapi1:」哨兵・Protect/Unprotect/IsCipher）＋GitHubOptions.Save 影子副本落密文・Load 回落＋升级＋SettingsStore.Ai.cs 的 SaveAiSettings/LoadAiSettings 同口径；包＝System.Security.Cryptography.ProtectedData 9.0.0（Abstractions）；证人＝SecretAtRestGateTests 8 测（含「影子副本逐格对账」「封装出口恰一对」两颗源码闸）。
- 存量档语义：旧明文档首读当场升级为密文档（不丢同档字段）；跨机器/跨账号拷档解不开→当没配（重填）；真档升级在应用下次读取时自动发生，无需手动迁移。
- 读数：全量 6846/6846（基线 6838＋新 8）；docgates211 26/26；census 21（＝基线）；坑表零动（无新坑）；产品码＝5 文件（新增 SecretProtector.cs／SecretAtRestGateTests.cs；改 Abstractions.csproj／GitHubOptions.cs／SettingsStore.Ai.cs）。
- 下一刀：C 组性能批（P-45/43/48/23/36/47，均已授权）。⛔ push（未推 20）。

## 九十三、片212 C 组性能批落地：备份全链可取消、四源可用性三态一把尺、GitHubClient 所有权反转、主窗搜索增量同步（P-45/23/36/47/48 翻牌）

- 接手第一步照旧现读编号轴：报告到五百九十八、交接到九十三、坑表到 #1154（本批零动）、账本到 P-294；计数器现读＝295/259/36（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK）。

- 事实源：BackupRepository/MigrationRunner（CancellationToken 透传＋「先查再写」放 try 外＋zip 臂 temp+Move 原子形）＋BackupService/BackupEnvelope＋BackupCancelGateTests；SourceAvailabilityText（三态单把尺）＋IItemSource.AvailabilityKind 默认成员＋四源覆写＋SourceAvailabilityTextTests/DiagnosticsServiceTests；GitHubClient（_ownsHttp＋构造缺席才加）＋GitHubClientTests/GitHubSourceLazyClientTests；SearchPageViewModel（SyncByReference 深比增量・键退 Uri）＋SearchResultsMinimalDiffGateTests/SearchTypingMergeTests。

- 行为语义：备份取消不删完好旧档（先查再写＋原子落盘），取消回执分两档（没写出档／半档已删）；注入的 HttpClient 归建它的一方（GitHubClient 只收自建那只）；搜索结果 reuse 判据＝深比防 stale、Everything 虚拟条目 Id=0 所以键退 Uri；四源可用性经 AvailabilityKind 三态一把尺对齐。

- 闸测须知（再动须同步）：BackupCancelGateTests 断言恰 2 处 TryDeletePartial＋恰 2 处先查再写＋repo ≥8 处取消检查；SearchTypingMergeTests 钉死 RunSearchAsync(bool append) 签名＋Query.Trim()（194/194 保持）；DiagWordGate 三 kind 行在 SourceAvailabilityText 内自洽；ClipboardBackupAttachmentGateTests 数 BackupService.cs 里方法名出现次数（注释也不许写方法全名）；census 新基线 20（片212 21→20・出典在 LivingSourcePointerGateTests para＋账本 P-256 追加）。

- 读数：全量 6865/6865（基线 6846＋新 19）；docgates212 26/26（47/47）；census 20（＝新基线）；坑表零动（无新坑）；产品码＝18 src＋8 tests（新增 BackupCancelGateTests／SearchResultsMinimalDiffGateTests・改 6）＋四活档（本批账本含两颗指针修与 P-256 追加）。

- 下一刀：P-28B′＋P-44（队列次位）。⛔ push（未推 20）。

## 九十四、片213 源读失败分级（SourceReadException）、DataChangeHub interests 分发、速览复制链接不点写（P-28B′/P-44/P-26/P-295 翻牌）

- 接手第一步照旧现读编号轴：报告到五百九十九、交接到九十四、坑表到 #1155、账本到 P-295；计数器现读＝296/263/33（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK）。

- 事实源：src/StarMark.Abstractions/IItemSource.cs 尾部 SourceReadException（message＋inner 两 ctor）＋DittoDatabaseReader（busy_timeout=5000・连接 Dispose 后置 null・两颗查询吞空改抛）＋BrowserBookmarksSource.FetchAsync（attempted/failed/lastError 计数・全败才抛・部分失败跳过＋Warn）＋SyncCoordinator（catch SourceReadException 排 GitHubApiException 后・ErrorKind=Read・sync.src.read zh/en/ja）＋新 SourceReadFailureGateTests；DataChangeKind [Flags]（None/Items/Settings/All）＋Subscribe(callback, interests) hub 侧过滤（默认 All）＋Notify(kind) 必填＋25 处调用站点＋DataChangeHubTests 重写 8 测；ItemCardActions.CopyUri(vm)——GlanceWidget 的 Card_CopyRequested 改走它、XAML 接线不动＋新 ClipboardCopyLinkGateTests。

- 行为语义：「读失败」（库坏/被独占）与「还没写完/未配置」分级——后者照旧宽松交空；书签源全败才抛、部分失败跳过；速览点「复制链接」只复制不点写，点卡片本体仍 ReuseAsync；hub 按 interests 分发——DataChangeReloader 默认订 Items、GlanceWidget 唯一 interests All 全收、Canvas 热榜速览开关唯一 Notify(Settings) 源。

- 闸测须知（再动须同步）：DittoCancellationGateTests 已改口（result.Clear 计 0・throw new SourceReadException 计 2）；SourceReadFailureGateTests 形状闸（busy_timeout 恰 1・吞空 Clear 恰 0・改抛恰 2・catch 次序 github<read<blanket）；DataChangeHubTests 钉 Subscribe 过滤/默认 All/Notify 必填；StateWriteRowTests/StateWriteRowGateTests/BackupCancelGateTests 字面串随 Notify 签名；SyncReasonWordGateTests NewKeys 16（含 sync.src.read・计数 12）；ClipboardCopyLinkGateTests 钉「Card_CopyRequested 不许再接回 ReuseAsync」；census 新基线 19（片213 20→19・出典在 LivingSourcePointerGateTests 片213 para＋账本 P-256 报备）。

- 读数：全量 6880/6880（基线 6865＋新 15・20 m 42 s）；docgates213 47/47（EXITCODE=0）；census 19（＝片213 新基线）；坑表 +1（#1155 PS 5.1 UTF8 WriteAllText 带 BOM）；产品码＝16 src＋9 tests（新增 SourceReadFailureGateTests／ClipboardCopyLinkGateTests・改 7）＋四活档。

- 下一刀：片214＝P-5B/P-6A/P-25+57A/P-7A/P-34B（队列次位）。⛔ push（未推 22）。

## 九十五、片214 GitHub 取真 starred_at、collected 改读 synced_at、剪贴板第 5 档、撤销回挂标签与置顶（P-6A/P-34B/P-59/P-7A/P-25＋57A/P-126A 七颗翻牌）

- 接手第一步照旧现读编号轴：报告到六百、交接到九十五、坑表到 #1156、账本到 P-295（本轮无新立账・七颗翻牌 ✅：P-6/P-7/P-25/P-34/P-57/P-59/P-126）；计数器现读＝296/270/26（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK）。

- 事实源：GitHubClient.GetStarredPageAsync（请求级 Accept: application/vnd.github.star+json・[{starred_at, repo}] 信封・缺 repo 抛 GitHubApiException・StarredAtRaw）＋GitHubSource.MapToItem（ParseUnixTime(repo.StarredAtRaw) ?? now・弃 pushed_at 代理）＋UiStrings sort.starred/starredTip＋IItemSource.Sort 口径注释；ItemRepository upsert ON CONFLICT 臂不刷 synced_at＋Items/Search 两处 COALESCE(i.synced_at, i.created_at) DESC＋InsightsService.AnchorDate (Item, clock) 读 SyncedAt ?? CreatedAt；MainWindow.xaml SourceClipboard＋SetSourceButtonsHighlight 第 5 对＋SearchPageViewModel 两映射（"clipboard" => ItemType.Clipboard・浏览模式同口透传）＋source.clipboardTip；TodoWidgetViewModel.UndoDeleteAsync（AddTagAsync 逐个回挂＋SetPinnedAsync・按 RETURNING 盖回 id）＋新档 LocalItemUndoRoundTripTests＋TodoWriterWiringGateTests 新 Fact。

- 行为语义：「最近 Star」按用户点 Star 时刻排序（换 media type 令 ETag 换血→首轮全量重拉一次属预期）；「最近收藏」与新增趋势按本地入库时刻（首见钉住・存量行尖峰随 14 天窗口滚出）；来源段第 5 档「📋」摘出剪贴板；待办删除→撤销回挂标签与置顶；5000 封顶轮复位 ETag＋带条数 Warn＋灰卡「没拉全」名单＝截断全链可见。

- 闸测须知（再动须同步）：GitHubTruthInLabelingGateTests 现五环（标签↔数据两向都拦）；GitHubCancelSafetyTests/GitHubClientPagingTests 假桩信封用 $$$""" 裸串（CS9007 坑 #1156）；LivingSourcePointerGateTests RewrittenAnchors 65 颗两颗换新锚（starred_at 真值来自／application/vnd.github.star+json）；I18nWiringGateTests 提示键 9（source.clipboardTip）；TodoWriterWiringGateTests 撤销闸用 SourceGate.Between 截段（多行 lambda 表达式体⛔ MethodBody）；census 基线 19 保平（出典 LivingSourcePointerGateTests 片213 para 不动）。

- 读数：build 0 错；全量 6890/6890（片213 6880→6890・24 m 36 s）；docgates214 47/47（EXITCODE=0）；census 19（保平）；计数器 296/270/26 VERDICT OK（七颗翻牌・未标记 33→26）；坑表 +1（#1156）。

- 下一刀：片215＝P-5B stale 位（v7 版本化迁移 ALTER TABLE items ADD COLUMN stale INTEGER NOT NULL DEFAULT 0＋ColumnExists 幂等守卫＋CurrentVersion 6→7；VQ 模板「先报条数再删、删完重扫」；可对账源＝书签族（真全量），GitHub(5000 顶)/Ditto(MaxSync=500)/Everything(分页) ⛔；stale 位写入者只有扫描按钮与同步对账）。⛔ push（未推 22）。

## 九十六、片215 stale 位软删对账：Schema v7 双轨迁移・双门对账・灰卡・一键清（P-5 一颗翻牌）

- 接手第一步照旧现读编号轴：报告到六百零一、交接到九十六、坑表到 #1157、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-5）；计数器现读＝296/271/25（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 26→25）。

- 事实源：`ItemRepository.Stale.cs`（与同目录其余 `ItemRepository.*.cs` 是同一个类 partial——按 SQLite 访问面分文件，不是一个新抽象层；`ReconcileStaleAsync`/`CountStaleAsync`/`DeleteStaleAsync`）；`MigrationRunner`（`CurrentVersion` 7・`MigrateV7`・`ColumnExists` 幂等）；`Schema.sql`（新库直带 stale 列）；`SyncCoordinator.cs:107` 对账双门（`source.SupportsStaleReconciliation && !fetch.Truncated`）・`IItemSource.cs:87` 默认 false・`BrowserBookmarksSource.cs:69` 唯一 opt-in；`ItemCardViewModel` `IsStale`（:299）/`StaleTip`（:303）＋`BoolToOpacityConverter`（0.55）；`SettingsPageViewModel.StaleBookmarks.cs`（`RefreshStaleBookmarksAsync` 计数/重扫・`CleanStaleBookmarksAsync` 报条数→确认→删→重扫）；7 颗新 i18n 键（6 颗 settings.extend.stale*＋`card.tip.stale`）。

- 行为语义：浏览器删书签→下一轮同步该行标灰（tooltip「这条在来源清单里已经不在…」）・搜索照旧搜得着；书签在浏览器里恢复→下一轮同步清位回正常；GitHub（5000 顶）／Ditto（`MaxSync`）／Everything（分页）一律不进对账（双门拦）——「这次没出现」在截断源那里不等于「上游删了」；local 的 RSS 收藏书签永不被对账置位（作用域排除）；设置卡清理先居中报条数、确认框明说标签与笔记会一并删、删完重扫；`stale` 位写入者只有对账与一键清两个，`UpsertOne` 永不写这列。

- 闸测须知（再动须同步）：`StaleBookmarkGateTests` 十事实（`staleNote` 键==0 反拦——说明行刻意没有，谁加回来先撞 `SettingsNoteTrimGateTests` 长度再撞这里）；`SyncWriteTxnGateTests` 写事务总钉 20；`RssPluralGateTests` 冻结 94（{0} 后禁相邻裸复数名词——staleCount 走 label 形先例）；`SettingsDataWordGateTests` `SetMessage` 总钉 19；`SettingsNoteTrimGateTests` 697 字/41 行（预算 700・`ZhCapPerNote`=26）；`MigrationRunnerTests` 老库测试须走 DROP COLUMN 模拟（坑 #1157）；`SyncCoordinatorTests` `FakeSource` 两钮（`TruncatedFlag`/`Reconciles`）；census 基线 19 保平。

- 读数：build 0 错；全量 6911/6911（片214 6890→6911・23 m 39 s）；docgates215 47/47；census 19；计数器 296/271/25 VERDICT OK；坑表 #1157 止。

- 下一刀：真机验两批——片214 三项（P-6A 带 Token ETag 换血・P-59 来源段第 5 档「📋」・P-7A 删除待办后撤销回挂标签与置顶）＋片215 一项（浏览器删书签→同步→卡片变灰→设置卡计数＋一键清全链）；之后的刀待拍。⛔ push（未推 23）。

## 九十七、片216 队列清理第一刀：热榜六颗点验翻牌＋P-139 收口（七颗翻牌・零码改）

- 接手第一步照旧现读编号轴：报告到六百零二、交接到九十七、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・七颗翻牌 ✅：P-67/P-68/P-69/P-70/P-71/P-72/P-139）；计数器现读＝296/278/18（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 25→18）。

- 队列清理总口径（用户指示「继续，我暂不测试，你清空队列后我统一测试」）：未标记 18 颗分诊——落刀队列：P-43（widgets 半边：PersistBounds/EndCoordinatedMove/ApplyGeometryCore 循环内落盘・牵 P-16/P-40 时序）、P-63（全局热键唤起剪贴板选择器浮层・默认键先问用户）、P-80（贴图跨会话持久化：PNG 落盘＋元数据＋启动重建・上限 12 张）、P-82（识字识别语言选择器：候选取自 AvailableRecognizerLanguages・默认用户配置语言・按截图/识字分别记住・空文案带当前语言）、P-93（拖放回执・落地口径在册・deskbox 路径待用户）、P-120（扩展仓 classify.ts 截断加可见提示・仓路径待定位）、P-170（选项 A：语言写入点补取证日志・零行为改动）、P-293（GLM 远程 API 真测链路・P-30 DPAPI 前置已随片211 落地・key 落盘沿 P-89 口径）、P-168/169/172/192（i18n 大工单按批）；挂起队列：P-2（Everything FL 真机）、P-73（热榜两行观感・蓝图 §10 ⑩）、P-90（GLM 真测后再感受）、P-147（用户离线备份私钥）、P-153（两处藏条观感一句话）、P-294（仪表盘细案待拍板）。

- 本刀点验锚（供复核，全部在仓）：`App.xaml.cs` 热榜 DI（`GetSyncStateAsync`/`SetSyncStateAsync`・`trending:` 前缀）；`Integrations/Trending/TrendingFetcher`（tokenProvider 现取）；`MainWindow.ApplyTrendingNavVisibility`；`SettingsPageViewModel.Canvas.cs` 的 `AskTrendingGlanceAsync`；`SettingsStore.Feeds.cs` 的 `LoadTrendingEnabled`（`Load() is { } d && d.TrendingEnabled == true`＝默认关）；`TrendingService` 的 `IsSameLocalDay`；`BackupEnvelope.cs` 的 `BackupPayload`（items/userState/tags/itemTags/widgetsJson 五样）；批次 KK `22bfa74`（热榜语言下拉摘除）；`SettingsStore.Performance.cs` 的 `LoadWidgetsLoadOnStartup`/`SaveWidgetsLoadOnStartup`；`WidgetManager.Lifecycle.cs` 的 `ShowNow`。

- 读数：docgates216 47/47；census 19；flipcheck PASS（加行 14 行 0 禁词・whole 128 同态）；计数器 296/278/18 VERDICT OK。

- 下一刀：队列清理第二刀＝P-82 识字「识别语言」选择器（实现口径＝重开条件行：候选取自 `AvailableRecognizerLanguages`、默认仍是用户配置语言、按截图/识字分别记住、「这块画面里没有认出文字」文案改带当前语言）；P-293 GLM 远程 API 随后（P-89 注记在册：key 落盘沿 P-30 DPAPI 口径）。⛔ push（未推 24）。

## 九十八、片217 队列清理第二刀：P-82 识字「识别语言」选择器落地（两流两槽・显式语言关自动换语言・死码拆除）

- 接手第一步照旧现读编号轴：报告到六百零三、交接到九十八、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-82）；计数器现读＝296/279/17（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 18→17）。

- P-82 实现锚（供复核，全部在仓）：`OcrPipeline.ReadAsync` 的 `language is null && OcrImagePrep.ShouldRetryWithOtherLanguage` 闸（显式语言关自动换语言）；`SettingsStore.Capture` 的 `LoadCaptureOcrLanguage`／`SaveCaptureOcrLanguage`／`LoadScreenOcrLanguage`／`SaveScreenOcrLanguage`＋`OcrLanguageOrNone` 在场校验（写入侧只修剪）；`CaptureOverlayWindow.Actions` 的 `OcrLanguage` 选槽判据（`_mode == CaptureMode.Ocr` 走识字槽，其余走截图槽）；`CaptureOverlayWindow.Pickers` 的 `ToggleOcrLanguagePicker`（工具条右键・`GroupChip` 新增 selected 参）；`MainWindow.Tray` 的 `OcrLanguageMenu`／`RunOcrLanguageCommand`（900..999 号段・999 封顶避开 `PinGrouping` TagBase・越界忽略这一次点击）；`OcrText.ResultProblem(text, language)` 双句（新键 `ocr.text.noTextBy`）；死码 `CopyTextFromSelectionAsync` 已拆（`ocr.card.category` 的正主在 `Pin.cs` 贴图右键菜单）。

- 真机统一测清单（P-82 项，随片214/215/216 那批一起测）：① F1 截图→工具条「识字」右键弹语言栏（跟随系统＋语言包逐颗・当前项亮蓝）；② 选一门后识字→提示卡「按 <语言> 识别」报所选语言；③ 显式语言认空区域→文案带该语言且不再自动换语言重试；④ 贴图工具条右键同栏（与截图流共用截图槽）；⑤ 托盘「识字」→「识字识别语言」子菜单勾选态与生效（只改识字槽）；⑥ 两条入口互不覆盖（截图槽/识字槽分开记住）；⑦ capture 总开关关→托盘直认行与语言子菜单一起消失。

- 读数：build 0 错 0 警；定向 245/245；全量 6913/6913（13 m 09 s）；docgates217 47/47；census 19；flipcheck PASS（加行 2 行 0 禁词・whole 128 同态）；计数器 296/279/17 VERDICT OK。

- 下一刀：队列清理第三刀＝P-80 贴图跨会话持久化（拍板在册：每张 PNG 落盘＋元数据＋启动重建・上限 12 张）；随后 P-170 取证日志（选项 A・零行为改动）→P-43 widgets 半边→P-293 GLM 远程 API（key 落盘沿 P-30 DPAPI 口径）。⛔ push（未推 25）。

## 九十九、片218 队列清理第三刀：P-80 贴图跨会话持久化落地（每张＝PNG＋一行元数据・启动重建・退出不再是没了）

- 接手第一步照旧现读编号轴：报告到六百零四、交接到九十九、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-80）；计数器现读＝296/280/16（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 17→16）。

- P-80 实现锚（供复核，全部在仓）：`PinStore`（七格 PinRecord・Load 三态・Save tmp→Move・降级拒写・Normalize 不截量）；`PinManager` 持久化区（Store/Records/PngWriting/PngPending/_restoring/_shutdown/_persistFailNoticed 七字段＋PersistNew/Upsert/QueuePinPng/WritePinPngFileAsync/ReportPersistFailure/DropPersisted/RestorePersisted/RestoreOne/UnionMonitorBounds/PruneOrphanPngs 十方法）；Pin 档五正门尾钩＋五 getter（Zoom/Opacity/PinContent/ContentWidth/ContentHeight）＋`ApplyPersistedState`；Selection 档的 Rebake 尾钩；Pointer 档的 Root_PointerReleased 钩；MainWindow 的 ExitApp 首行 `EnterShutdown`＋组件恢复后单独 enqueue `RestorePersisted`；UiStrings 两新键 `pin.card.persistFailedTitle`/`pin.card.persistFailedBody`（三列）。已知残留竞态在册：in-flight PNG 写完成于关窗删除那一拍之后→孤儿 PNG→下次启动 `PruneOrphanPngs` 收走。

- 真机统一测清单（P-80 项，随片214–217 那批一起测）：① F3 贴一张→退出应用→重启→按原位/缩放/透明度回来；② 收起（F4/双击）的贴图重启后照旧收着回来（托盘可唤回）；③ 穿透贴图重启后照旧穿透；④ 拖动/缩放/调透明度后退出重启→最后状态回来；⑤ 关掉一张→重启→那张不回来（记录与 PNG 都摘了）；⑥ pins 目录里 pins.json 与 pin-*.png 一一对应；⑦ 落盘失败 toast（把存档目录设只读）本会话只弹一次其后节流；⑧ 上限 12 张贴满重启→12 张回来、第 13 张的记录不删（关掉一张再重启→它回来）。

- 读数：build 0 错 0 警（7 警全在未触碰旧档，非本刀引入）；定向 313/313；全量 6935/6935（12 m 22 s）；docgates218 47/47（翻牌后复测）；census 19；flipcheck PASS（加行 2 行 0 禁词・whole-档 128 同态）；计数器 296/280/16 VERDICT OK。

- 下一刀：队列清理第四刀＝P-170 取证日志（选项 A・零行为改动）→P-43 widgets 半边→P-293 GLM 远程 API（key 落盘沿 P-30 DPAPI 口径）→P-63 默认键先问。⛔ push（未推 26）。

## 一百、片219 队列清理第四刀：P-170 语言写入取证落地（选项 A・零行为改动・拿到读数之前不猜因）

- 接手第一步照旧现读编号轴：报告到六百零五、交接到一百、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-170）；计数器现读＝296/281/15（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 16→15）。

- P-170 实现锚（供复核，全部在仓）：SettingsPage 的 I18n 分部那一手（LanguageSelect_SelectionChanged）守卫后两行取证——「写入取证」＝旧值 LoadUiLanguageCode→新值・SelectedIndex・增删项计数・IsLoaded（先于 SetUiLanguageCode）；「生效取证」＝Locale.TrySet 回值（后于写入）；零行为改动（TrySet 回值接进变量・读旧值走既有读路径）；闸门证人＝I18nWiringGateTests.LanguageWritesCarryForensicEvidence（三序两态＋SetUiLanguageCode 全仓名册恰两处：定义＋这一手）。

- 真机统一测清单（P-170 项，随片214–218 那批一起测）：① 进设置页动那颗语言下拉→日志里两行取证（写入：旧→新・状态；生效：TrySet 回值）当场可查；② 账本那笔沙盒 zh→en 写入若再现→按取证行判「谁在什么状态下写什么」，再定 B 护栏要不要；③ 沙盒（STARMARK_DB_PATH 重定向）与真机两份日志对照答「是否只在沙盒发生」；④ 改完语言退出重启→设置档与界面语言一致（P-168 族回归）。

- 读数：build 0 错（7 警全旧档既有，非本刀引入）；定向 318/318（十四族闸，`gates219.txt`）；全量 6936/6936（13 m 11 s，`full219.txt`）；docgates219 47/47（翻牌后复测）；census 19；flipcheck PASS（加行 2 行 0 禁词・whole-档 128 同态）；计数器 296/281/15 VERDICT OK。

- 下一刀：队列清理第五刀＝P-43 widgets 半边→P-293 GLM 远程 API（key 落盘沿 P-30 DPAPI 口径）→P-63 默认键先问→P-93。⛔ push（未推 27）。

## 一百零一、片220 队列清理第五刀：P-43 widgets 半边收口（套布局/还原快照建新实例不再循环整档写读）

- 接手第一步照旧现读编号轴：报告到六百零六、交接到一百零一、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-43）；计数器现读＝296/282/14（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 15→14）。

- P-43 实现锚（供复核，全部在仓）：WidgetManager.Layout 的 ApplyGeometryCore——循环里不再 _storage.Save/_storage.Load，新建实例只进待落盘存档（data.Instances.Add）＋ShowInternal(inst.Id, data)；WidgetManager.Lifecycle 的 ShowInternal/ShowNow 增可选 pendingData（默认 null 走原读盘路径，其余调用点零改动）；落盘由三个调用方收尾（套布局/还原快照 dataRestore/启动恢复）。闸门证人＝WidgetGeometryPersistGateTests.LayoutApplyNeverTouchesTheDiskInsideTheLoop。

- 真机统一测清单（P-43 widgets 项，随片214–219 那批一起测）：① 套一套「条目多于在册实例」的布局（或快照）→缺失的实例当场新建上屏、外观按布局/快照带出；② 套完立刻重启→摆位/外观/内容与套用时一致（收尾一次落盘没丢）；③ 套用后再 Ctrl+拖动→协同移动照旧一次落盘；④ 还原快照后各组件数据（待办/随记/入口）照旧回位（ApplySnapshotAsync 映射半边未动）。

- 读数：build 0 错（7 警全旧档既有，非本刀引入）；定向 282/282（Widget 族，`gates220.txt`）；全量 6937/6937（15 m 38 s，`full220.txt`）；docgates220 47/47（翻牌后复测）；census 19；flipcheck PASS（加行 2 行 0 禁词・whole-档 128 同态）；计数器 296/282/14 VERDICT OK。

- 下一刀：队列清理第六刀＝P-293 GLM 远程 API（key 落盘沿 P-30 DPAPI 口径）→P-63 默认键先问→P-93。⛔ push（未推 28）。

## 一百零二、片221 队列清理第六刀：P-293 远程 GLM 真测链路收口（真测全绿・ListsModel :latest 误补已修）

- 接手第一步照旧现读编号轴：报告到六百零七、交接到一百零二、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-293）；计数器现读＝296/283/13（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 14→13）。

- P-293 实现锚（供复核，全部在仓）：远程通道＝OpenAiCompatibleProvider＋AiGateway.Of；key 落盘＝SettingsStore.Ai→SecretProtector DPAPI（片211）；本刀改动＝AiWire.ListsModel（Abstractions：先按原样精确对一次，:latest 宽容只留无标签名兜底）＋AiLayerTests.RemoteColonlessNamesMatchExactlyBeforeTagTolerance（4 例）。真测 harness 在仓外（GlmProbe console 工程，⛔ 进仓），可照片221 报告那段重建。

- 统一测清单（P-293 项）：设置页 AI 栏启用远程模式——Provider 选 OpenAI 兼容・BaseUrl 填 open.bigmodel.cn/api/paas/v4・Model 填 glm-5.3-flash（glm-4-flash 已退役）・ApiKey 填那颗 .env 里的值；点「测试连接」看 probe 绿（应报「模型在服务侧列表里」）；再跑一次真实「整理/摘要」看中文往返与耗时；顺手确认 key 落盘后设置档里是 DPAPI 哨兵而非明文。

- 读数：build 0 错；定向 967/967（Ai 超集闸，`gates221.txt`）＋新 Theory 4/4；全量 6941/6941（12 m 58 s，`full221.txt`）；docgates221 47/47（翻牌后复测）；census 19；flipcheck PASS（加行 2 行 0 禁词）；计数器 296/283/13 VERDICT OK。

- 下一刀：队列清理第七刀＝P-63 默认键先问（动工前先问用户默认键方案）→P-93。⛔ push（未推 29）。

## 一百零三、片222 队列清理第七刀：P-93 拖放回执落地（三岔当面说・同槽覆盖・不用秒表）

- 接手第一步照旧现读编号轴：报告到六百零八、交接到一百零三、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-93）；计数器现读＝296/284/12（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 13→12）。

- P-93 实现锚（供复核，全部在仓）：回执槽＝WidgetWindow.QuickLaunchDrop 的 SetupQuickLaunchDrop（回执 Border＋TextBlock 与遮罩同树建一次）＋SayDropReceipt（LocText.SetMessage・同槽覆盖）＋ReceiptFor（三岔翻译一处）；数据面＝WidgetManager.QuickLaunch 的 LauncherAddOutcome record＋AddPathsToLauncherAsync 回程换结局三件套＋LauncherInstanceExistsAsync（只在净增 0 那趟探一次）＋AddLinkWithOutcomeAsync（单链接三支同一份判据）；选择器出口（QuickLaunchWidget.AddPickedAsync）机械适配；五句回执话＝UiStrings 的 widget.drop.receipt.*（三语）。

- 统一测清单（P-93 项）：往快捷启动拖一批新文件→窗内见「已添加 N 个」；原样再拖一次→「N 个都已经在快捷启动里」；拖一批已在的＋一批新的→回执说净增数；拖不动（实例没了／拿不到路径）看原因句；顺手看回执槽不遮入口、后一次覆盖前一次。

- 读数：build 0 错；定向 179/179（五族，`gates222.txt`）；RssPlural 24/24；全量 6944/6944（11 m 30 s，`full222.txt`）；docgates222 47/47（翻牌后复测）；census 19；flipcheck PASS（加行 2 行 0 禁词）；计数器 296/284/12 VERDICT OK。

- 下一刀：队列清理第八刀＝P-120（动工前先读账本拍板行定形状）。两颗用户裁决项在队：P-63 默认键、P-294 仪表盘细案——随统一测问用户。⛔ push（未推 30）。

## 一百零四、片223 队列清理第八刀：P-120 扩展仓截断可见提示（第 2001 条起不再静默跳过）

- 接手第一步照旧现读编号轴：报告到六百零九、交接到一百零四、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-120）；计数器现读＝296/285/11（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 12→11）。

- 扩展仓已定位：`D:\Visual Studio Code\Something\StarMark`（wxt＋vitest）。P-120 落点（供复核，全部在扩展仓）：`src/core/ai/classify.ts`（ClassifyResult.truncated＋runClassifyLoop 截断计数＋读侧正规化＋导入补 0）、`src/entrypoints/options/panels/AiPanel.tsx`（完成通知追加＋常驻 warn-text 提示）、`src/core/locales/{zh-CN,en,ja}.json`（opt.ai.clsTruncated）；测＝classify.test.ts 新 describe 两格；commit `7ab89b6`（未推 2・该仓用户预暂存的 README/package.json 已按 pathspec 绕开）。

- 统一测清单（P-120 项・扩展侧）：扩展页塞 2001 条可见条目跑一轮 AI 整理——看完成通知与 state 行下方常驻提示都报「另有 1 条未参与本轮」；再跑一轮 51 条确认无误报提示；三语各看一眼词条。

- 读数：扩展 `npm test` 152/152（+2）・`tsc --noEmit` 0 错；桌面零码改零测改；docgates223 47/47；census 19；flipcheck PASS（加行 2 行 0 禁词）；计数器 296/285/11 VERDICT OK。

- 下一刀：队列清理第九刀＝i18n 按批（P-168／169／172／192，动工前先读各条拍板行定批形状）。两颗用户裁决项在队：P-63 默认键、P-294 仪表盘细案——随统一测问用户。⛔ push（桌面未推 31・扩展未推 2）。

## 一百零五、片224 队列清理第九刀：P-63 剪贴板选择器浮层（默认 Ctrl+Alt+V，对标 Win+V）

- 接手第一步照旧现读编号轴：报告到六百一十、交接到一百零五、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-63）；计数器现读＝296/286/10（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 11→10）。

- P-63 落点（供复核）：`src/StarMark.Core/Hotkeys/HotkeyActions.cs`（const＋All()＋CategoryOf＋DisplayMessage case）、`src/StarMark.Core/Hotkeys/HotkeyBindings.cs`（VK_V＋Defaults 条目）、`src/StarMark.Abstractions/I18n/UiStrings.cs`（三颗词条）、`src/StarMark.UI/Views/ClipboardSelectorWindow.xaml(.cs)`（新窗）、`src/StarMark.UI/App.xaml.cs`（handler 注册・主界面族后）；测＝`tests/StarMark.Tests/ClipboardSelectorGateTests.cs`（+7）。账本 5405 行那颗指向 HotkeyActions 的旧指针已按新行位修回（census 19 保形）。

- 统一测清单（P-63 项・真机）：按 Ctrl+Alt+V 唤起浮层（Win+V 系统行为不受影响）；输入即筛、↑↓ 选择、回车复制并收起、点一条复制并收起；Esc／点到别处收起；复制失败时窗口留着亮原因；设置页改绑后旧键不再占；主窗剪贴板页与浮层数据同源（同一只 LoadCommand）。

- 读数：build224 0 错；gates224 374/374；全量 6951/6951（基线 6944＋7）；docgates224 47/47；census 19；flipcheck PASS（加行 2 行 0 禁词）；计数器 296/286/10 VERDICT OK。

- 下一刀：队列清理第十刀＝P-294 AI 请求仪表盘（用户裁决已到手：设置页 AI 栏新卡＝最近请求明细＋汇总读数＋按天趋势小图，三项全选；动工前先读账本拍板行与 AI 请求链路定数据源）。其后 i18n 按批（P-168／169／172／192）→P-172→P-192。⛔ push（桌面未推 32・扩展未推 2）。

## 一百零六、片225 队列清理第十刀：P-294 设置页 AI 仪表盘（全期汇总＋按日趋势条＋最近请求明细）

- 接手第一步照旧现读编号轴：报告到六百一十一、交接到一百零六、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-294）；计数器现读＝296/287/9（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 10→9）。

- P-294 落点（供复核，全部在仓）：`src/StarMark.Abstractions/IAiUsageRepository.cs`（RecentAsync＋ByDaySinceAsync＋AiUsageDay record＋AiDashboardSnapshot record＋AiUsageTrend.LastDays 纯函数）、`src/StarMark.Data/AiUsageRepository.cs`（两读实现）、`src/StarMark.UI/Services/AiClassifyService.cs`（DashboardSnapshotAsync 一次读齐）、`src/StarMark.UI/Views/SettingsPage.AiDashboard.cs`（新档：卡装配＋行类「键＋实参」Repaste）、`src/StarMark.UI/Views/SettingsPage.xaml`（AI 栏卡列新卡三段）、`SettingsPage.Ai.cs`／`SettingsPage.xaml.cs`（接线：进栏初始化＋整理跑完跟一拍）、`src/StarMark.Abstractions/I18n/UiStrings.cs`（10 颗 settings.ai.dashboard.* 三语）；测＝`tests/StarMark.Tests/AiDashboardGateTests.cs`（新 9）＋`AiUsageTests`（+5）＋`I18nContractTests`（rowTokens 名册登记）。账本 7028 行那颗指向 SettingsPage.Ai.cs 的旧指针已随翻牌按新行位修回（census 19 保形）。

- 统一测清单（P-294 项・真机）：进设置页 AI 栏看仪表盘卡三段——全期汇总行（次数／token／估算条数／最近一条时刻）、近两星期按日趋势条（条高随量、hover 看日／token／次数）、最近请求明细（时刻／功能与模型／进出台 token／估算标记）；跑一次真实整理后不重启、回设置页看明细与趋势跟新；空账本看空态句；三语各扫一眼。

- 读数：build225 0 错；定向（~AiUsage|~AiDashboard）30/30；gates225 首跑 1819/3（~GateTests 1822 例）・修毕；全量两跑：首跑 6963/2（I18nContractTests 两红・修毕）・复跑 6965/6965（基线 6951＋14）；docgates225 23/23（四类・翻牌后复测；六类宽口径 35/35）；census 19；flipcheck PASS（加行 2 行 0 禁词・回改与 HEAD 同态）；计数器 296/287/9 VERDICT OK。

- 下一刀：队列清理第十一刀＝i18n 按批（账本 P-168／P-169／P-172／P-192 四颗，动工前先读各条拍板行定批形状与先后）。真机验收随统一测（P-63 浮层清单照旧＋P-294 仪表盘三段）。⛔ push（桌面未推 33・扩展未推 2）。

## 一百零七、片226 队列清理第十一刀：i18n 四账收官（P-168 ⑦ A/B 实测＋P-172 翻牌＋P-169 收官注记）

- 接手第一步照旧现读编号轴：报告到六百一十二、交接到一百零七、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-172）；计数器现读＝296/288/8（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 9→8）。

- i18n 四账现状（供复核）：P-168＝⑦ 三条件齐（①RY/RZ✅②A/B 数字落账＝收益≈0：包体 +107 字节、启动中位 1.12 vs 0.925 秒淹没在 0.80–1.69 秒跑间极差里、内存 ≈1 MB；③产品口径归他——「英文／日文系统首启要不要继续自动跟系统语」，现状跟；开关一开则 `CurrentUICulture.Name` 恒空串→自动探测失效→落中文默认，已表态用户不受影响）——本条不翻牌只等 ③；P-169＝内容清单全✅＋17 句清零＋收官注记（不翻牌・尾巴留统一测）；P-172＝题行翻牌 ✅（末刀＝批次 WI-31 补录）；P-192＝代码侧无量可挖，三臂（pngStillBad/canceled・badSize/shortBuffer・noLanguagePack）归他点验。本轮改动落点只有两档：docs/待决策事项.md（三处：⑦ 补录／P-169 收官注记／P-172 题行翻牌）＋tests/StarMark.Tests/I18nWiringGateTests.cs（段头注释改锚・零例数变化）；A/B 产物与探针 CSV 在 D:\StarMarkTmp\p226\（临时・不进仓）。

- docgates 宽口径基线勘正＝**34/34**（片225 报 35 系笔误；六类静态例数 4+3+13+3+8+3＝34・静态运行双证）；四类 23/23 照旧为准。

- 统一测清单（本轮入账的尾巴）：⑦ 若产品拍板「不再跟系统语」→ 改 `StarMark.UI.csproj` 的 `InvariantGlobalization`（现注释在 PropertyGroup 尾）＋重跑 A/B 冒烟；P-169 尾巴：AI 组行（要真 AI 跑）、托盘菜单、安装器向导（纯 Win32・UIA 够不着）、同步中关窗卡；P-192 三臂读数（无 OCR 语言包的机器／损坏 png 两防御臂）。

- 读数：publish A/B 双绿；定向 I18nWiringGateTests 95/95；全量 6965/6965（19 m 24 s）；docgates 四类 23/23・宽 34/34；census 19；计数器 296/288/8 VERDICT OK。

- 下一刀：队列已清——等用户三件裁决（⑦ 条件③ 产品口径／P-192 三臂点验／统一测排期），期间可接新指示。⛔ push（桌面未推 34・扩展未推 2）。

## 一百零八、片227 队列清理第十二刀：P-168 翻牌（⑦ 随用户拍板「语言首次启动自动跟系统语」永久关死）

- 接手第一步照旧现读编号轴：报告到六百一十三、交接到一百零八、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-168）；计数器现读＝296/289/7（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・未标记 8→7）。

- ⑦ 结案口径（供复核）：用户拍板「语言首次启动自动跟系统语」⇒ `InvariantGlobalization` 永久不开、系统语自动探测原样保留（英文／日文 Windows 新装首启自动跟系统语＝已交付行为，改动它要产品明示）；csproj 注释更正缓到下次真动 csproj 的批。账本落点＝P-168 尾两处（⑦ 结案段＋题行翻牌尾注）；本刀零代码零测试改动，docgates 34/34（宽口径・含 census 19）收口、不跑全量。

- 队列状态：可动项全清。开放头行剩七颗：P-2／P-73／P-90／P-147／P-153（用户裁决／长期记录）＋P-169（不翻牌・尾巴＝AI 组行・托盘菜单・安装器向导・同步中关窗卡，留统一测）＋P-192（⑴ pngStillBad／canceled・⑵ badSize／shortBuffer 防御臂・⑶ noLanguagePack 要一台没装 OCR 包的机器——三臂本机造不出，归他点验・⛔ 进发布说明直到点验）。

- 下一刀：等统一测排期或新指示。⛔ push（桌面未推 35・扩展未推 2）。

## 一百零九、片228 P-192 ⑶ 收官：noLanguagePack 三语真机读数（用户授权「卸本机 OCR→测→装回」）

- 接手第一步照旧现读编号轴：报告到六百一十四、交接到一百零九、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・P-192 追加片228 块＝14 行）；计数器现读＝296/289/7（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・本批加减 0/0）。

- P-192 ⑶ 口径（供复核）：用户授权「卸本机 OCR→测→装回」⇒ 探针（仓外・D:\StarMarkTmp\p228\OcrProbe・走 Locale.TrySet→AvailableLanguages→OcrPipeline.ReadAsync 真链）拿到无包窗口的三语 noLanguagePack 逐字读数，⇄ UiStrings 三列逐字相等（readout228.py 7/7）；四包 dism 装回全 code=0・装后复测与卸前基线逐字一致。正本全在 D:\StarMarkTmp\p228\（读数档＋能力侧档案＋复算尺）。capability 正名＝`Language.OCR~~~<tag>~0.0.1.0`（⛔ LanguageFeatures.OCR*／TextRecognition*，本机查全空）；FOD 装回每颗 22-25 分钟且 WU 下载阶段零进度条＝「像卡死」的常态，客户端死了 TiWorker 照样接着装完。

- P-192 剩余：⑴ pngStillBad／canceled（本机造不出）・⑵ badSize／shortBuffer（防御臂）两臂四颗照旧登记未验证・⛔ 进发布说明（名册 465 族口径）；翻牌与否归用户裁。⑶ 已收＝三语文案＋设置路径指引均验过。

- 队列状态：开放头行剩七颗照旧——P-2／P-73／P-90／P-147／P-153（用户裁决／长期记录）＋P-169（不翻牌・尾巴＝AI 组行・托盘菜单・安装器向导・同步中关窗卡，留统一测）＋P-192（剩 ⑴⑵ 两臂未验证尾巴）。等统一测排期或新指示。⛔ push（桌面未推 36・扩展未推 2）。

## 一百一十、片229 队列清理第十三刀：P-192 翻牌（三臂可测项全量到・用户裁决结案）

- 接手第一步照旧现读编号轴：报告到六百一十五、交接到一百一十、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-192）；计数器现读＝296/290/6（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行剩六颗）。

- P-192 结案口径（供复核）：用户裁决「翻牌结案」⇒ 三臂可测项全量到（① 片162・② 片121/123・③ 片228）；⑴⑵ 四颗 by-design 不可触发＝登记未验证收口（⛔ 进发布说明・名册 465 族）＝哪天自然出现时看提示语言对不对即可。题行翻牌照 ✅P-168 范式（✅ 前缀＋尾注・历史不倒改）。

- 队列状态：开放头行剩六颗——P-2／P-73／P-90／P-147／P-153（用户裁决／长期记录）＋P-169（不翻牌・尾巴＝AI 组行・托盘菜单・安装器向导・同步中关窗卡，留统一测）。账本可动项全清，等统一测排期或新指示。

- 下一刀：等统一测排期或新指示。⛔ push（桌面未推 37・扩展未推 2）。

## 一百一十一、片230 P-2 真机腿收官：本地磁盘搜索 C′ 三臂全过（用户授权真机跑腿・裁决翻牌）

- 接手第一步照旧现读编号轴：报告到六百一十六、交接到一百一十一、坑表到 #1157（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-2）；计数器现读＝296/291/5（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行剩五颗）。

- P-2 结案口径（供复核）：用户授权真机跑腿＋裁决「翻牌结案」⇒ C′ 三臂全过——开＝自带实例接管默认实例（对提权 Lite 优雅降级）／搜＝秒出全盘文件结果（手滑那笔 0 命中 GetLastError=0 恰证 IPC 真走通）／关＝即时剔除・引擎留存无异常；FL 时代四格清单随设计迁 C′（✅P-41）作废（勘误只进新段・历史行不倒改）。用户的 Everything Lite 与其服务全程未动・设置回腿前原状。跑的构建＝当日 HEAD 43b8b48 的 Release win-x64（build=2026-11-07 17:31）。

- 队列状态：开放头行剩五颗——P-73／P-90／P-153（用户裁决／等真机一句话）＋P-147（私钥备份风险・长期记录）＋P-169（界面语言全量铺工单・用户已放行＝下一刀开工）。

- 下一刀：P-169 开工——按普查读数 406（XAML 可见属性）＋175（C# 界面字面量・下界）分六批铺表推进；175 那半动手时以「该文件全数过一遍」为准，不拿 175 承诺。⛔ push（桌面未推 38・扩展未推 2）。
## 一百一十二、片231 P-169 统一测开跑：腿①②三语全过・安装器两颗编好・库落点事故如实落账

- 接手第一步照旧现读编号轴：报告到六百一十七、交接到一百一十二、坑表到 #1158（本轮新增 1：沙盒腿两 env 必齐）、账本到 P-295（本轮无新立账・无翻牌——P-169 片231 补录只记读数与器材）；计数器现读＝296/291/5（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行仍五颗）。

- 修复注记（只修结构・内容不倒改）：上节（一百一十一＝片230）落账时标题行被吞——「## 」前缀＋节题＋编号轴弹头丢失，只剩「一百一十一、坑表到 #1157…」半截；本批按报告 §616 同题机械复原标题与弹头前缀，节内其余行一字未动。同节「下一刀：P-169 开工——按普查读数 406＋175 分六批铺表推进」那行是抄旧模板带进来的陈旧话（六批铺表早已全兑现＝片226 收官注记），按「勘误只进新段」不倒改，以本节队列状态为准。

- 片231 口径（供复核）：P-169 四尾巴＝AI 组行・托盘菜单・安装器向导・同步中关窗卡。腿①（AI 组行）＋腿②（同步中关窗卡）三语真机全过（读数在 P-169 片231 补录①②）；③托盘④安装器点验单已交用户（安装器两颗：as-shipped＋picker，全在 D:\StarMarkTmp\p169\out\）。事故：两腿 runner 漏设 STARMARK_DB_PATH ⇒ 库落真实库（59 真实标题外发 GLM・三趟例行同步打在真实库・无标签落盘・无 stale 误标・真实 settings/github 未动）；用户裁决「不重跑、如实落账」；两 runner 已补 env（坑表 #1158）。

- 队列状态：开放头行仍五颗——P-73／P-90／P-153（用户裁决／等真机一句话）＋P-147（私钥备份风险・长期记录）＋P-169（不翻牌・剩 ③托盘④安装器两条人眼尾巴——点验单已交，等读数）。

- 下一刀：等用户 ③④ 人眼读数回来定 P-169 翻牌；或新指示。⛔ push（桌面未推 39・扩展未推 2）。
## 一百一十三、片232 队列清理第十四刀：P-169 翻牌（四尾巴读数全收・用户裁决结案）

- 接手第一步照旧现读编号轴：报告到六百一十八、交接到一百一十三、坑表到 #1158（本轮无新增）、账本到 P-295（本轮无新立账・一颗翻牌 ✅：P-169）；计数器现读＝296/292/4（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行剩四颗）。

- P-169 结案口径（供复核）：用户裁决「翻牌结案」⇒ 四尾巴全收（①腿①②腿②片231 三语全过＋③托盘④安装器点验单随用户裁决收讫）；内容侧片226 收官注记早已全兑现。题行翻牌照 ✅P-2 范式（✅ 前缀＋尾注・历史不倒改）。

- 队列状态：开放头行剩四颗——P-73／P-90／P-153（用户裁决／等真机一句话）＋P-147（私钥备份风险・长期记录）。账本可动项全清。同会话接续开工：用户指示两条新线——①AI 分类省 token（保质量前提下降本）②AI 链路韧性（客户端断联／服务商断联／额度不够的优雅处理）——下一刀登记新账后动工。

- 下一刀：登记＋调研两条新线（AI 分类 token 降本・AI 链路韧性），先读现链路再立方案；用户已放行连续开发。⛔ push（桌面未推 40・扩展未推 2）。
## 一百一十四、片233 立账两颗：P-296（AI 分类省 token）＋P-297（AI 链路韧性）

- 接手第一步照旧现读编号轴：报告到六百一十九、交接到一百一十四、坑表到 #1158（本轮无新增）、账本到 P-297（本轮新立 2：P-296／P-297）；计数器现读＝298/292/6（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行六颗：P-73／P-90／P-147／P-153／P-296／P-297）。

- P-296 口径：AI 分类省 token 只走「行级去重」——发给模型的行完全相同的条目并成一行问一遍、标签扇出全体同款；质量判据＝同款拿到的标签与不去重时逐字一致（恒等式非近似）。批加大／系统段再瘦／结果缓存三条分叉已否并记档内。

- P-297 口径：批内重试（可重试型每批最多三试・退避 Retry-After 优先、上限 60s、默认 5s/15s）＋连续两批全败熔断＋致命型即停（未配置/Key 拒/模型名不对/额度耗尽/协议不认）＋额度耗尽独立分型（402 或 429 带余额字样 ⇒ QuotaExhausted）。叫停语义零改动。文案债（ai.failure.rateLimited 承诺了不存在的重试）随落地刀补真。

- 下一刀：P-297 落地（AiFailures／AiResults／AiHttp／AiProviders／ClassifyRunner／UiStrings／AiChannelWordGateTests／AiClassifyTests／AiLayerTests），随后 P-296 落地。⛔ push（桌面未推 40・扩展未推 2）。

## 一百一十五、片234：P-297 落地（AI 链路韧性——批内重试/退避/熔断＋额度耗尽独立分型）

- 接手第一步照旧现读编号轴：报告到六百二十、交接到一百一十五、坑表到 #1159、账本到 P-297（P-297 落地未翻牌）；计数器现读＝298/292/6（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行六颗：P-73／P-90／P-147／P-153／P-296／P-297）。

- 本刀七源码＋三测试：AiFailures（QuotaExhausted 分型＋IsRetryable 分界）・AiResults（AiReply.RetryAfterSeconds 尾参）・AiHttp（RetryAfterOf 只认秒数形态・原样交不夹上限）・AiProviders（两 Read 传参）・ClassifyRunner（批内三试・退避・熔断・SkippedBatches/AbortReason・wait 尾参可注入）・UiStrings（三键三语：quotaExhausted/aborted 新・rateLimited 改口还债）・AiClassifyService（FirstError 优先 AbortReason）；测试 AiLayerTests（+8 例）／AiClassifyTests（重写 1＋新增 6）／AiChannelWordGateTests（roster 52・签名钉随 record 进化・carriesDetail 加 QuotaExhausted）。

- 判据六条全钉：瞬时失败一试救回・三试全败不扩轮・连败熔断零调用・Retry-After 被读被尊重有上限・退避中叫停照收・限流文案与实现一致（坑 #1159 还债）。真机观感归用户统一测，翻牌随用户裁决。

- 下一刀：片235 P-296 落地（ClassifyPrompt 行级去重纯函数＋AiClassifyService 接线＋状态行「去重后 M 条」新 settings.ai 键＋AiWordGateTests roster 71→72/73）。⛔ push（桌面未推 41・扩展未推 2）。

## 一百一十六、片235：P-296 落地（AI 分类省 token——同款条目行级去重・只问一遍・标签扇出）

- 接手第一步照旧现读编号轴：报告到六百二十一、交接到一百一十六、坑表到 #1160、账本到 P-297（P-296/P-297 均落地未翻牌）；计数器现读＝298/292/6（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行六颗：P-73／P-90／P-147／P-153／P-296／P-297）。

- 本刀三源码＋一文档键：AiClassify.cs（ClassifyPrompt 加 DedupedItems record＋DistinctByLine＋FanOut 两颗纯函数）・AiClassifyService.cs（OrganiseAsync：Split 后 DistinctByLine・代表者进批・两处 Merge 前 FanOut〔检查点那处也扇出〕・状态行 planPlain/planRuled 传 deduped 可空尾参）・SettingsPage.Ai.cs（预估段同刀去重）；UiStrings.cs 新键 settings.ai.service.deduped 三语（初名 dedupedNote 踩说明族预算射程・坑 #1160 改名）＋planPlain/planRuled 各加槽。

- 测试三档：AiClassifyTests 新增 4（三胞胎一行／ItemLine 非 Title〔40 字截断后同行〕／零重复恒等／95 同款 ⇒ 2 行 1 批）／AiWordGateTests roster 71→72／AiSettingsWiringGateTests 新钉 DedupSitsBetweenSplitAndEveryMergeAndTheEstimateSeesItToo（执行＋预估两处同刀・两处 FanOut・预估漏刀＝「弹窗说 15K 实际花 40K」马甲回来即红）。

- 判据四条全钉：①同款标签恒等（ItemLine 一字不差・扇出复制）；②去重量如实上报（deduped 可空半句）；③零重复零差（每组一条・扇出恒等）；④批数/token 预估跟去重后行数（预估段同刀・wiring 钉守）。真机观感归用户统一测，翻牌随用户裁决。

- 下一刀：用户放行连续开发——code review 本片或深度测试（候选：去重与 O2 规则先后次的再核・Estimate 与实际 token 的抽样对账）。⛔ push（桌面未推 41・扩展未推 2）。

## 一百一十七、片236：用户真机首崩诊断＋止血（后台 GC 与 XAML 线程竞态・改阻塞式）

- 接手第一步照旧现读编号轴：报告到六百二十二、交接到一百一十七、坑表到 #1161、账本到 P-297（P-296/P-297 均落地未翻牌）；计数器现读＝298/292/6（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行六颗：P-73/P-90/P-147/P-153/P-296/P-297）。

- 崩溃取证链：事件日志 coreclr 0xc0000005 → dump 崩溃线程栈（MemoryReclaimer.OnTick → Trim → GC.Collect(2, Forced, blocking:false)）→ 崩溃偏移 0x371a84 符号解析＝WalkExternalTrackerObjects（trackerobjectmanager.cpp:249）→ dotnet/runtime#93059 同族（GC ↔ WinUI3 tracker 交互竞态）。根因＝后台 GC 扫 WinRT 追踪链表与 XAML 线程（改语言触发的解绑/重建大潮）并发竞态 ⇒ 访问违例硬崩；与片234/235 AI 改动无因果。

- 止血一档：MemoryReclaimer.cs Trim 的 GC.Collect 改 blocking:true（坑 #1161）——STW 期间 XAML 线程同停・竞态窗口消除；样本=1 不深改。若复现：下一手候选＝升 .NET 9.0.x runtime patch 或去掉 Reclaimer 强推 GC（与用户对齐再动）。

- 下一刀：Debug 构建重建后交用户继续真机测试（清单在案：P-296 去重半句/孪生标签、P-297 断网熔断/停止语义、P-153 三选一、P-73 看一眼、P-90 用后感受）；测完收裁决翻牌。⛔ push（桌面未推 42・扩展未推 2）。

## 一百一十八、片237：卡顿深修（MemoryReclaimer 强推 GC 移除——零收益门禁每 15 s 一发 STW）

- 接手第一步照旧现读编号轴：报告到六百二十二、交接到一百一十七、坑表到 #1161、账本到 P-297（P-296/P-297 均落地未翻牌）；计数器现读＝298/292/6（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行六颗：P-73/P-90/P-147/P-153/P-296/P-297）。

- 卡顿取证：片236 止血后用户报「点啥都卡」；日志钉「UI 线程阻塞 1000ms→1500ms」＝UI 线程自干活。两读数钉死根因：①托管堆全天 3-7 MB（工作集 366-776 MB 几乎全原生）⇒ 强制 Gen2 零收益；②三档预算恒低于原生基线 ⇒ Trim 每 15 s 必触发 ⇒ blocking:true＝每 15 s 一发 STW 上脸（blocking:false＝坑 #1161 竞态硬崩）——两个 blocking 档都不对，错的是「强推」本身。

- 处置：MemoryReclaimer.Trim 的 GC.Collect＋WaitForPendingFinalizers 整对移除（坑 #1162）；托管堆交 GC 自管；门禁只做参与者通知与诊断。全 src 唯一一发 GC.Collect 清零；Trim 无其他调用方。

- 下一刀：片238 圆角 0 档修复（用户报「圆角拖到最小反而回到默认圆角」——SetRoundedWindowRegion 的 ≤0 分支调 DWMWCP_ROUND・改 DONOTROUND＋source-gate 闸门）。⛔ push（桌面未推 47・扩展未推 2）。

## 一百一十九、片238：圆角 0 档修复（SetRoundedWindowRegion 直角分支——DWMWCP_ROUND 改 DONOTROUND）

- 接手第一步照旧现读编号轴：报告到六百二十三、交接到一百一十八、坑表到 #1162、账本到 P-297（P-296/P-297 均落地未翻牌）；计数器现读＝298/292/6（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行六颗：P-73/P-90/P-147/P-153/P-296/P-297）。

- 取证：用户报「圆角拖到最小反而回到默认圆角」；全链排查（编辑器 wRadius=v 直写／EditAppearanceAsync／SaveInstanceAppearanceAsync／JSON 序列化 WhenWritingNull 保 0／WidgetStorage.Normalize／退出 PersistBoundsFor／OnUiAsync）全对 0 干净——0→null 假说推翻；widgets.json 佐证＝全档无 Appearance 键（用户取消了编辑器）。真凶＝SetRoundedWindowRegion 的 ≤0 分支调 DWMWCP_ROUND——SetWindowRgn 移除区域后 DWM 用系统默认半径重新圆化。

- 修复：≤0 分支 DWMWCP_ROUND→DWMWCP_DONOTROUND（坑 #1163）＋doc 注释改单义；新增 WidgetCornerZeroGateTests source-gate（直角分支 0×DWMWCP_ROUND・1×DONOTROUND・含清区域那记；整方法反空转计数）。调用面三处核毕——唯 ApplyRoundedWindow（radius 0..48）走 ≤0 分支，另两处恒 10 不受影响。

- 下一刀：片239 用户裁决落账（P-153 定 (A) 保持现状＋P-73 保持现状・结案翻牌）→ P-90 实现（整批撤销 AI 整理）；全量 6983 待用户真机测完再跑。⛔ push（桌面未推 48・扩展未推 2）。
## 一百二十、片239：用户三条裁决落账——P-153 定 (A)＋P-73 保持现状（两颗翻牌）・P-90 改判「要做」

- 接手第一步照旧现读编号轴：报告到六百二十四、交接到一百一十九、坑表到 #1163、账本到 P-297（P-296/P-297 均落地未翻牌）；计数器翻牌前现读＝298/292/6（仓根跑 bin/WI37C/count_ledger.py 现跑・VERDICT OK・开放头行六颗：P-73/P-90/P-147/P-153/P-296/P-297）。

- 用户三条裁决收讫：P-153 定 (A) 保持现状（随记多行框与天气逐时两处的条都保持藏掉）；P-73 保持现状（Star＋书签两行语义正确・不按 URI 展示层合并）——两颗结案翻牌（题行 ✅＋尾注・节尾结案段・历史不倒改）；P-90 要做（整批撤销 AI 整理・从「暂不做」改判）。

- 读数：docgates 六类宽口径 34/34（翻牌后复测）・计数器 298/294/4（本批加减＝结案 2・开放头行剩 P-90/P-147/P-296/P-297 四颗）。

- 下一刀：P-90 实现（先读 P-90 条目全貌再立方案）；全量 6983 待用户真机测完（片237 卡顿＋片238 圆角观感归用户测）再跑。⛔ push（桌面未推 49・扩展未推 2）。
## 一百二十一、片240：P-90「整批撤销这次 AI 整理」落地＋结案翻牌

- 接手第一步照旧现读编号轴：报告到六百二十五、交接到一百二十、坑表到 #1163、账本到 P-297（开放四颗 P-90/P-147/P-296/P-297・P-296/P-297 均落地未翻牌）；计数器接手现读＝298/294/4（仓根跑 bin/WI37C/count_ledger.py・VERDICT OK）。

- P-90 落地四层＋结案翻牌：①仓储（`IItemRepository.cs`＋`ItemRepository.Tags.cs`）——`TagItemsOutcome`（ChangedItems＋真新挂差集）/`TagItemsRecordedAsync`（留档出口）/`UntagItemsAsync`（一次连接事务・只摘列出的・宽容语义・全批无可摘零写语句）；`TagItemsAsync` 重构薄壳＋`TagItemsCoreAsync` 判据单源。②存档——`SettingsData` 新独立格 `AiUndoRecordJson`（与 `AiPendingPlanJson` 分格防误清连坐）・三出口（Load 坏档回空不抛/Save 空记录＝清格/Clear）。③服务（`AiClassifyService.cs`）——ApplyAsync 记差集并单槽累积（同条目并集・CreatedAt 保首次）・即时分类刻意不记・`UndoRecordCount` 唯一可见性出口・`UndoLastOrganiseAsync`＝摘＋清记录。④UI——`SettingsPage.xaml` 按钮行五列＋`AiUndoButton`・`SettingsPage.Ai.cs` 三刷新点＋确认默认取消＋`ShowWriteFailed` 收口・`UiStrings.cs` 六键三语（roster 72→77）。翻牌：✅P-90 题行尾断换「片240 已做：…」・片240 结案注入册（历史注原样）。

- 语义三钉：撤销记录＝「真的新挂的差集」（应用前就有的同名标签不进・撤销保得住手打的）；差集在写入事务内算（⛔ 调用方再读现状自己算＝第二事实源）；单程票（撤销清记录・再应用重新记录）。新重开条件＝真机点名「整批太粗」⇒ 按批次号细分。

- 测试：`AiUndoTests` 真库 10 例＋`AiUndoWiringGateTests` source-gate 六格（测试工程 ⛔ 引 UI 工程既有口径）＋`AiWordGateTests` roster 77/rawValue 门回 9。坑 **#1164**（census 棘轮：往被活档行号指针指着的源档插行＝端点滑进空白行必红・本批 SettingsPage.xaml 插两行顶偏 P-169 census 里 BackupRow 那颗・已换锚回 19・修法换锚不挪号——片222 那次挪号本批又漂即是证）。

- 读数：撤销五族定向 47/47・宽口径（词表契约＋docgates＋性能）99/99・UI 工程编译 0 警告 0 错误（后台跑・杀旧 pid 1292 重启新构建 **pid 37724** 交付真机）・计数器 **298/295/3 VERDICT OK**（本批加减＝结案 1・开放头行剩 P-147/P-296/P-297 三颗）。

- 下一刀：等用户真机测（撤销按钮出现/整批摘回/保手打标签・片237 卡顿＋片238 圆角 0 档真直角＋P-296/P-297 观感）⇒ 测完收 P-296/P-297 裁决＋跑全量 6983。⛔ push（桌面未推 50・扩展未推 2）。

## 一百二十二、片241：tree 页「展开更多」卡顿修复（全量 Clear 重建改增量分帧）

- 接手第一步照旧现读编号轴：报告到六百二十六、交接到一百二十一、坑表到 #1164、账本到 P-297（开放三颗 P-147/P-296/P-297）；计数器接手现读＝298/295/3（仓根跑 bin/WI37C/count_ledger.py・VERDICT OK）。

- 用户报「还是有卡顿感，主要是主窗口的按钮」。日志钉主现场＝tree 页「展开更多」：单击后 UI 阻塞 1031→2000ms（自耗 CPU 1422ms・80 张已加载）——RenderItems 每点一次都清场全量重建已加载卡片（每张 ItemCard ≈20ms）。坑 **#1165**：全量 Clear 重建是 O(已加载) 反模式・TryEnqueue 延后一帧≠分帧（50 张同回合还是 1s）。

- 修复三件套（FolderTreePage.xaml.cs）：①增量游标（rendered 追 loaded・取数从游标起 HydrateRange(node, rendered, take)・连点共用游标）；②每回合封顶（CardRenderBatch=5・回合间让出 UI 线程・点击时按钮文案即时换新）；③整树代次作废（RebuildTree 递增 _treeEpoch・旧闭包滞留批次比对 bornEpoch 自毙）。按钮建/删/文案抽独立帮手；RenderBatch 包 try/catch。新 FolderTreeRenderGateTests 五格 source-gate（⛔ Children.Clear・封顶 ≤8・增量游标・代次自毙・⛔ TryEnqueue(RenderItems) 老路）。

- 诊断腿存档（片242 素材）：主窗顶栏按钮处理器全轻（六族全核）；「材质诊断风暴」（5s 59 条 ApplyBackdrop）集中在设置页操作期间非常驻刷；**16:11 两轮等待型阻塞（阻塞 1453/1172ms・CPU 仅 16/15ms・settings 页）样本少待追——等待型＝同步等锁/同步 IO 嫌疑**。

- 读数：分帧 gate 定向 5/5・宽口径 151/151・UI 编译 0 警告 0 错误（45.67s）・新构建 pid 33700 交付真机（17:07:12 起）・计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放头行剩 P-147/P-296/P-297 三颗）。

- 下一刀：用户复报「打开设置时尤其卡」——追设置页打开路径（OpenSettingsPage→SettingsPage 装载链）找那轮 1.4s 等待型阻塞的等待点。⛔ push（桌面未推 50・扩展未推 2）。

## 一百二十三、片242：打开设置页卡顿修复——去抖保存链双份材质刷新＋装载回灌触发保存＋语言 zh→zh 写盘三刀清（坑 #1166）

- 接手第一步照旧现读编号轴：报告到六百二十七、交接到一百二十二、坑表到 #1165、账本到 P-297（开放三颗 P-147/P-296/P-297）；计数器接手现读＝298/295/3（仓根跑 bin/WI37C/count_ledger.py・VERDICT OK）。

- 日志三证定位：①打开设置页后 ~374ms（350ms 去抖到期）发一轮「设置已保存」——用户一个字没改；②同窗 5s 内 backdrop ApplyBackdrop 59 条（≈一轮保存×双份×主窗+12 组件窗・每条 3 个 DWM 跨进程互操作・全在 UI 线程）；③16:11 两轮「阻塞 1453/1172ms・CPU 仅 16/15ms」等待型＝DWM 互操作跨进程等待指纹。坑 **#1166**：保存即生效挂保存出口后 Tick ⛔ 再直调同款（那是把同一轮刷新翻倍）；装载抑制必须罩到 Loaded；值没变写入＝装载回填取证照记写盘跳过。

- 修复三刀（SettingsPage.xaml.cs＋SettingsPage.I18n.cs）：①BuildAutoSaveTimer.Tick 删直调「主窗＋全部组件窗」材质刷新两行（ViewModel.Save 尾部已带同款・SaveCommand 唯一出口全覆盖）；②装载抑制解除点从 LoadFromStoreSilently 的 finally 挪到 Page_Loaded 开头（ctor→Loaded 间一切变化都是装载回灌）；③语言下拉值没变早退（取证日志保留・P-170 口径）。

- 过程注：OpenSettingsPage 无缓存导航（每次进设置页全量 new・ctor 重链全在 UI 线程）——ctor 链本次不动（RefreshBackups 有意同步・件数钉死・注释写明）；SettingsPage.xaml.cs 删过行且账本多颗行号指针指着 ⇒ census 必跑（坑 #1164 规矩）未落空。测试：新 SettingsOpenJankGateTests 四格 source-gate・宽口径 **155/155**（含 census＋片241 分帧 gate）・UI 编译 0 警告 0 错误（64.60s）・新构建 **pid 48192** 交付真机（17:30:28 起）・计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放头行剩 P-147/P-296/P-297 三颗）。

- 下一刀：等用户真机测（打开设置是否还卡＋片241 展开更多顺滑度＋片240 撤销＋片237/238 观感）⇒ 测完收 P-296/P-297 裁决＋跑全量 6983。若打开设置仍卡，下一手候选＝SettingsPage ctor 重链瘦身（导航缓存 NavigationCacheMode 或 ctor 重活后置）。⛔ push（桌面未推 51・扩展未推 2）。

## 一百二十四、片243：全面性能审查三刀——StarLog 后台写盘队列＋启动组件恢复分帧＋Present() 分步插桩（坑 #1167）

- 全天日志普查（四代构建会话）钉住三处全局浪费：①StarLog 每条＝UI 线程同步 open-append-close＋全局锁（打开设置页一轮 60+ 条）；②启动 12 颗组件窗同一 UI 回合连建（1.7-2.1s・每轮启动必报）；③托盘恢复/热键呼出三例等待型（1.2-1.8s・CPU≈0・16:11×2＋17:27）走 Present() 零读数。坑 **#1167**：后台队列化日志时读方不许碰内容句柄（刷盘线程撞共享锁整批被吞・首轮风暴测 143/200）；day-file 缓存只在同一目录内有效（换目录不作废＝首批写向已删路径被吞・单跑 200/200・组合跑稳定 199/200 才咬出）；断言全局静态（DirectoryOverride）的行为测必须 DisableParallelization 独占跑。

- 三刀：①StarLog.cs 后台队列（调用线程只入队・StarLog-Flush 攒批≤256 一次开-写-关・ProcessExit→FlushNow 保尾・AppendCore 换目录即作废缓存）；②RestoreOnStartupAsync/ApplyLayoutAsync 分帧（一颗一拍 UI 回合・数据/建窗/落盘全留 UI 回合・ApplyGeometryEntryCore 单条目帮手同源——同步版/分帧版/快照不另写第二份匹配实现・布局/逐个/回退三路全覆盖）；③Present() 五步差值计时（单步≥100ms・全程≥500ms 才记・快路径零日志）——用户下次从托盘/热键呼出若仍卡，[呈现] 读数直接留名是哪步在等。

- 新构建 pid 39024（18:35:28 起）读数：分帧生效——12 颗逐拍建窗（每颗 32-65ms・桌面组件恢复 602ms）・日志后台队列在跑。**组合帧突发仍 1860ms**（12 窗首次合成一批落地）——恢复回合切开了、合成没切开；下一刀候选＝首组合帧分摊（错峰 Reveal 或合成循环插拍）＋设置页导航缓存（NavigationCacheMode/ctor 重活后置，等用户测完「打开设置还卡不卡」再动）。

- 测试与账：LogFlushQueueGateTests 五格＋StartupRestoreSliceGateTests 四格＋PresentStepTraceGateTests 两格；宽口径 **167/167**；census 抓到 StarLog.cs:34 落空已换锚（待决策事项.md:2830→「StarLog.cs 的 CurrentLogFile」・census 回 19）；UI 编译 0 警告 0 错（68.39s）；计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放头行剩 P-147/P-296/P-297）。下一刀：用户复现托盘恢复读 [呈现] 各步读数钉死等待源；启动组合帧分摊；全量 6983 待用户测完再跑。⛔ push（桌面未推 52・扩展未推 2）。

## 一百二十五、片244：首组合帧分摊＋材质值指纹——分帧补完两刀（坑 #1168）

- 片243 分帧真机复盘（pid 39024）：**回合切开≠合成切开**——12 颗逐拍建窗（每颗 32-65ms）但首组合帧仍 +726ms 一批落地・本轮阻塞 1860ms（UI 自耗 CPU 1657ms＝12 颗首帧布局+渲染）・「点亮后 UI 让出 +1663ms」；保存链值一分没变仍全量重挂（「此前 5s 内同类 35 条未记」＝13 扇窗×3 个 DWM 互操作在 UI 线程）。坑 **#1168**：分摊合成必须给 Reveal 之间插真墙钟延迟（攒批判据是墙钟间隔不是回合边界）；材质重挂按值指纹在唯一咽喉（ApplyBackdrop・组件/主窗两入口共享）跳过，跳过条件含 ReferenceEquals(window.SystemBackdrop, state.Tint)——背衬被外部摘挂指纹即刻失效。
- 两刀：①WidgetStartupPolicy.RevealIntervalMs=80——RestoreOnStartupAsync 回退路径与 ApplyLayoutSlicedAsync（启动布局/设置页应用布局共用）每颗 Reveal 后接 Task.Delay；②ApplyBackdrop 两腿（实色 None/背衬材质）各记 (材质/明暗/成色) 指纹，成色已折叠染料・逐窗底色・纯色不透明度，值未变即零互操作跳过（命中留节流日志可数）。
- 新构建 pid 46592（19:26:27 起）读数：组合帧 **+21ms**（原 +726）・Show 框 **+11ms**（原 +1663）・**启动全程零卡顿告警**・12 颗逐颗点亮（恢复 3572ms 全程可交互）・指纹命中日志已见（None/Solid 两处「值未变」）。
- 测试与账：StartupRestoreSliceGateTests 扩两格＋新 BackdropFingerprintGateTests 六格；宽口径 **175/175**；census 基线 19 未涨・指针门全绿；UI 编译 0 警 0 错（42.31s）；计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放头行剩 P-147/P-296/P-297）。下一刀候选：设置页导航缓存（等用户实测「打开设置还卡不卡」）・[呈现] 读数等托盘恢复复现・全量 6983 待用户测完再跑。⛔ push（桌面未推 53・扩展未推 2）。

## 一百二十六、片245：设置页导航缓存——「打开设置仍卡」一刀（坑 #1169）

- 片244 交付后用户实测（pid 46592）：启动「陆续亮起」✓，但 19:42:10 点设置→UI 线程阻塞 ~1500ms（自耗 828ms・tree→settings）；再进又是全新 ctor（「页面已加载=False」）＝每次进页重解析 131KB SettingsPage.xaml（18 TabViewItem）＋ctor/OnNavigatedTo 双跑 LoadHealthAsync 与三族行构建。坑 **#1169**：无 NavigationCacheMode 的页每次导航全新构造——XAML 解析是进页成本大头；缓存就绪形状（OnNavigatedTo 刷新＋OnNavigatedFrom 清场）的页一行 Required 即可；双跑初始化删 ctor 份留 OnNavigatedTo 份（首建直贴 VM 值的 LoadFromStoreSilently 例外留在 BuildAccentPane 前）。
- 三刀：①SettingsPage.xaml 根节点 NavigationCacheMode="Required"（2nd+ 进页零 ctor 零解析・新鲜度由 OnNavigatedTo 每次进页 LoadFromStore 保）；②ctor 去重（删 LoadHealthAsync＋三族行构建）；③新 SettingsOpenTrace 分步取证（Step 100ms/Total 300ms・快路径零日志・首建表与进页表分开——「首建全程」应只一次、「进页刷新全程」每次导航一条）。
- 测试与账：新 SettingsOpenCacheGateTests 五格；定向 9/9；census 顶漂当场抓红（ctor 插行顶漂两颗 SettingsPage.xaml.cs 行号指针・一颗落空 20↔19→按坑 #1164 换锚回 19・该族 13/13）；宽口径 **180/180**；UI 编译 0 警 0 错；新构建 pid 17504 交付（20:34:28 起・第二次开设置页秒开待实测）。计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放 P-147/P-296/P-297）。下一刀候选：全量 6983 待用户实测后跑・[呈现] 读数等托盘恢复复现・LocText.ReapplyAll 切语言三发 COMException 记观察项（被片205 兜底接住）。⛔ push（桌面未推 0・扩展未推 0）。

## 一百二十七、片246：换语言重贴逐颗兜底——一颗断线元素不再让整批停在旧语言（坑 #1170）

- pid 46592・19:42 段：开设置页连切三次语言，每次同发 LocText.ReapplyAll COMException（片205 逐户兜底接住・切换本身成功）；ReapplyAll 循环内没有逐颗兜底——Live 名单一颗已断线元素（窗已关/树已拆・弱引用仍指得到）一抛，foreach 断链：后面注册项整批停在旧语言・每次断在同一颗。坑 **#1170**：逐户兜底的粒度止于户；遍历注册名单的循环要逐颗兜底＋断线当场逐出＋丢弃留名（有界一行），根因按点名名单另立一案。
- 刀法：ReapplyAll 两轮（Live＋WindowTitles）各逐颗 try/catch；抛了按注册项身份（ReferenceEquals）当场逐出；仅真有丢弃发一行 StarLog.Warn（×颗数・Take(3) 封顶）；死引用照旧快照前先清。
- 测试与账：新 LocTextReapplyResilienceGateTests 五格；定向 5/5；census 19 未涨；宽口径 **185/185**；UI 编译 0 警 0 错；新构建 pid 1816 交付（21:14:22 起・含 245＋246 两刀）。计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放 P-147/P-296/P-297）。下一刀候选：新构建上实测——开设置两次验 245 缓存（第二次应秒开・「首建全程」一次「进页刷新全程」多次）＋开设置切语言验 246（COMException WARN 应消失或换成一行点名）＋揪着已拆元素的那处按点名另立一案；全量 6983 待用户测完再跑。⛔ push（桌面未推 1・扩展未推 0）。

## 一百二十八、片247：装机差异≠枚举故障——浏览器未安装不再每轮同步 WARN 一遍（坑 #1171）

- 本机没装 Chrome：书签同步每轮 DiscoverProfiles 都对不存在的 User Data EnumerateDirectories→DirectoryNotFoundException→WARN 同一句，全天 8 条全是装机差异被当故障的噪声。坑 **#1171**：「源缺席」与「源故障」是两类事实——可用性/提示/对账各有既定语义，谁也不需要这条 WARN；枚举外部目录先判 Directory.Exists，缺席走静默快路径。
- 刀法：DiscoverProfiles 枚举前 if (!Directory.Exists(userData)) return list;——只交 Default、不枚举、不记日志；在场照旧枚举；真枚举失败仍 catch＋WARN；排序稳定不动。
- 测试与账：新 BrowserProfileAbsenceGateTests 五格；定向 16/16；census 19 未涨；宽口径 **190/190**；UI 编译 0 警 0 错；新构建 pid 22832 交付（21:41:19 起・含 245＋246＋247）。计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放 P-147/P-296/P-297）。下一刀候选：①用户实测三刀（开设置两次验 245・开着设置切语言验 246・跑一轮书签同步看 chrome WARN 是否消失验 247）；②媒体会话 COMException 0x80070015（ERROR_NOT_READY・Music 轮询播放器刚关那一拍・双发要查双轮询根因）；③全量 6983 待用户测完再跑。⛔ push（桌面未推 2・扩展未推 0）。

## 一百二十九、片248：播放器退出那一拍的瞬态不再两连发 ERROR——COMException 0x80070015 降级节流 INFO（坑 #1172）

- Music 轮询 SMTC：播放器关闭/切换瞬间会话在拆（ERROR_NOT_READY），TryGetMediaPropertiesAsync 抛 COMException 0x80070015；拆除事件风暴置脏位补跑→每关一次两连发 ERROR＋堆栈（全天 7 条）。坑 **#1172**：「源刚消失那一拍」是生命周期瞬态不是读取故障——按 HRESULT 精确匹配降级节流 INFO（先例 0x800401D0），不许一律吞（别的 HRESULT 才是故障）；双发来源的脏位补跑刻意保留（「切歌不刷新」那课的修复）。
- 刀法：ReadSnapshotAsync catch 对 0x80070015 → InfoThrottled（key=media.session.notready・首条留痕・窗口合并）＋快照保持；其余照旧 ERROR。
- 测试与账：新 MediaSessionNotReadyGateTests 五格；定向 5/5；census 19 未涨；宽口径 **195/195**；UI 编译 OutDir 旁路 0 错误（1 警＝Integrations 存量 SYSLIB0057・EverythingDownloadTrust.cs:122・全量重编才显现・观察项另立）；新构建不交付（app 22832 在用・用户明示不开应用——下次构建带上）。计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放 P-147/P-296/P-297）。下一刀候选：①SYSLIB0057 存量警（X509CertificateLoader 迁移・小刀）；②用户实测（等 app 空闲换新构建后：开设置两次验 245・开着设置切语言验 246・书签同步验 247・开关播放器看 ERROR 换节流 INFO 验 248）；③全量 6983 待用户测完再跑。⛔ push（桌面未推 3・扩展未推 0）。

## 一百三十、片249：SYSLIB0057 定向压制——全量重编回到 0 警告 0 错误（坑 #1173）

- 片248 的 OutDir 旁路全量重编照出全仓唯一警（SYSLIB0057・EverythingDownloadTrust.cs:122 CreateFromSignedFile 过时；此前 0 警全是增量口径）。坑 **#1173**：迁移前先查接棒 API 落没落地——LoadCertificateFromSignedFile 要 .NET 10、本仓 net9 直接迁移 CS0117；压制要定向（disable/restore 只裹一行・恰一处・TFM 升 10 换 loader 拆压制）；顺手收掉裸 new X509Certificate2 漏的句柄。
- 刀法：pragma 只裹那一行（注释写明 .NET 10 落地点）；using var signer 收证书；CryptographicException→null 不动。
- 测试与账：EverythingDownloadTrustTests 补形状⑩⑪⑫；定向 19/19；census 19 未涨；宽口径 **214/214**（信任族纳入宽口径）；UI OutDir 旁路全量重编 **0 警告 0 错误**（片248 探针 1 警归零）；新构建不交付（app 22832 在用）。计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放 P-147/P-296/P-297）。下一刀候选：①用户实测四刀（等 app 空闲换新构建后：开设置两次/开着设置切语言/书签同步/开关播放器）；②全量 6983 待用户测完再跑；③TFM net10 升级（长期・loader 换装＋压制拆除在本片注释里）。⛔ push（桌面未推 3・扩展未推 0）。

## 一百三十一、片250：射域网首捞三红——片240 欠账回写＋片245 绊线重读重设＋片246 单槽零分配（坑 #1174）

- 全量 6983 等用户空闲，先跑四刀射域网（314 格・书签/Music/Media/Everything/Locale/I18n/Sync/Stale・22 族精确类名）——首跑三红可复现。坑 **#1174**：①片246 的懒惰分配破「重贴不等于重建」钝钉（gate 不在宽口径里・从没跑过）；②片245 的页缓存踩响绊线（gate 注释明写：红＝先重读这一族再改判据）；③片240 的第 21 处 BeginImmediate 没回写计数钉（它的网里没有这颗 gate）——改共享不变量要回写钉它的 gate，找钉子不能只靠自家的网。
- 刀法：①丢弃名单改类级预分配单槽 DroppedNames（进方法先 Clear・方法体零 new・单槽只随 Locale.Changed 在 UI 线程跑不抢）；②重读后绊线重设两层（.cs 层含注释零字面量——两颗注释改口「页缓存＝Required」；xaml 层恰一档＝SettingsPage.xaml）；③计数 20→21 补片240 出处。另：a11y 正门锁着**有案底不重开**（§282 已结案「机制不可得」・探针留守报警器等框架修好自动翻案）。
- 测试与账：LocTextReapplyResilienceGateTests 换锚＋补第六格（单槽・现六格）；定向五族 143/143；射域网 314/314 收口；census 19 未涨；UI OutDir 旁路全量重编 0 警 0 错（app 22832 在用）。计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放 P-147/P-296/P-297）。下一刀候选：①用户实测五刀（等 app 空闲跑 bin\WI37C\ship_latest.ps1 换新构建：开设置两次验 245・开着设置切语言验 246・书签同步验 247・开关播放器验 248・信任族静默验 249）；②全量 6983 待用户测完再跑；③揪着已拆元素不放的那处（等 246 点名行出证据后另立一案）。⛔ push（桌面未推 5・扩展未推 0）。

## 一百三十二、片251：卡片交互五路＋设置页失联重扫的「磁盘事实」全部离 UI 线程（坑 #1175）

- 立项证据：23:01:32（pid 22832）一次 1594ms UI 线程阻塞・自耗 47ms CPU——低 CPU・秒级卡＝在等盘不是在算（冷盘/SMB 经典签名）。坑 **#1175**：六处「磁盘事实」同步跑 UI 线程——LauncherEx 两问、OpenLocation/CopyUri、拖拽起手、预览三处、设置页失联重扫（2000 行）。
- 刀法：六处全部 await Task.Run 纯线程切割（零行为变化）；await 续体回 UI 线程——Directory.Exists 判别也进 Task.Run 体内；拖拽改 deferral-first＋方法体内 local async function（gate 锚不动）；ShowArchive 改 async；Process.Start 留 UI 线程（保守）。**零 gate 改动**：钉子预先核对——StaleFileRowGate 的「DisplayPath(uri, ExistsOnDisk)).Render())」用整句包进 Task.Run 保住括号序列，LocalPathResolutionGate 七宿主锚全部原签名。
- 测试与账：射域定向网 24 族 468/468；docgates 54/54（26＋16＋12）；census 19 持平（源档 860）；UI OutDir 旁路全量重编 0 警 0 错（**普通编译在 app 从主输出运行时必锁＝MSB3027，旁路是唯一口径；全量窗口要给足 >600s**）。计数器 **298/295/3 VERDICT OK**（本批加减＝0・开放 P-147/P-296/P-297）。下一刀候选：①用户实测（等 app 空闲跑 bin\WI37C\ship_latest.ps1 换新构建——注释已更新为含 245-251 七刀；开设置两次验 245・开着设置切语言验 246・书签同步验 247・开关播放器验 248・信任族静默验 249・射域三红复验 250・冷盘点文件卡顿验 251）；②全量 6983 待用户测完再跑；③揪着已拆元素不放的那处（等 246 点名行出证据后另立一案）。⛔ push（桌面未推 6・扩展未推 0）。

## 一百三十三、片252：全量首跑三红＝棘轮漂移欠账，三 gate 跟手清账（坑 #1176）

- 全量首跑 7050/7053・红 3（17m36s・总数 7053）——全是历片欠账：AiLayerGate 名册漏记片240 的 AiUndoRecordJson；WidgetGeometryPersistGate/WidgetStartupPolicy 钉着片243 分帧前的旧形状。坑 **#1176**：新刀加新 gate 不回头改钉旧形状的旧 gate＋三族不在定向射域＝红挂七片才暴露。
- 修法（锚跟手・判据不动）：名册补项 14→15；geometry gate 三体齐看（单步＋两循环编排体不许碰盘・反空转钉「分帧版复用单步」）；startup gate 锚换 ApplyLayoutSlicedAsync。三族＋两邻居定向 47/47・**全量复跑 7053/7053**（12m50s）——**全量新基线 7053**。测试编 0 错・6 警＝未触碰档既有基线。
- 课与账：全量间隔越长欠账越深——以后动 widget/AI/启动形状的刀，射域记得带上这三族；改钉形状时 grep 全测试目录新旧名对照。计数器 **298/295/3 VERDICT OK**（加减＝0・开放 P-147/P-296/P-297）。⛔ push（桌面未推 0・扩展未推 0）。下一刀候选：①揪着已拆元素不放的那处（等 246 点名行证据）；②片246 断线根因（等真机证据）；③TFM net10（长期）。

## 一百三十四、片253：启动「显示排空」刻度——785 ms 无主空档归因探针（观测・零行为改动）

- 动机：新装启动必报 1500/1375 ms CPU 卡顿，QuickLaunch 窗显→QuickNote 构建之间 785 ms 空档、已知刻度只解释 ~80 ms——~700 ms 无主 CPU；Measure 型刻度只能从回调内部起表，**回调开始之前的队列等待量不到**。
- 改动（纯观测）：StartupProfile 新 API Elapsed(label, fromTimestamp)（起表在派发侧・停表在回调被调度到・NoteCheckpoint 照推・[耗时] 唯一族）；ApplyLayoutSlicedAsync 每颗间隔睡完插「组件显示排空 {Kind}」刻度（「派发；延迟」钉子原样保住・回退路不插＝最小刀）；新 gate 两道：StartupRestoreSliceGate ⑦＋StartupProfileTests 的 Elapsed 契约。坑 **#1177**：PS 5.1 Select-String -Path 配 ** 不递归不报错只给空——差点误判「[耗时] 无直写厂」，换 Get-ChildItem -Recurse 翻盘。
- 验证：六族定向 71/71・UI OutDir 探针 0 警 0 错（2m46s）・全量 **7055/7055**（19m05s）——**全量新基线 7055**（上轮 7053＋净 2）。计数器 298/295/3 VERDICT OK。⛔ push（桌面未推 0・扩展未推 0）。
- 下一刀候选：①**收数**：换装重启（ship_latest.ps1 已 BOM・换装归用户空闲窗口）后读「组件显示排空」读数归因 785 ms——读数大＝首帧合成压队，读数小＝空档在别处（下一颗派发/主窗首渲染）；②揪着已拆元素不放（等 246 点名行证据）；③P-296/P-297 翻牌＝用户跑一轮 AI 分类；④TFM net10（长期）。

## 一百三十五、片254：排空刻度补进恢复回退路＋[恢复路] 自报行——插桩先验路（坑 #1178）

- 动机：片253 换装实测翻案——布局路刻度零出＋「组件显示排空」串在二进制里 ⇒ 用户走的是回退路（无默认布局），「走布局路」的推断错了；738 ms 空档（QuickLaunch 12.863→QuickNote 13.602）＝回退路下一颗派发的排队等待。
- 改动：Lifecycle 两分支 [恢复路] 自报行＋回退循环排空刻度（StartupProfile.Elapsed 同款・起表在派发侧）；⑦ 扩两路断言；P-134 定位行 census 换号重指 120→121（一落零愈・自造自收・净±0・正本 bin/WI37C/diffcensus254.txt）；census 尺来历段补片254 段。坑 **#1178**：插桩先验路——负结果也是结果。
- 验证：六族定向 71/71・UI 探针 0 警 0 错（57.64s）・全量首跑红 1（census 19→20）→ 复称尺定位一落 → 换号重指 → docgates 26/26 → 全量 **7055/7055**（21m14s）。计数器 298/295/3 VERDICT OK。⛔ push（桌面未推 1・扩展未推 0）。
- 下一刀候选：①**收数**：ship_latest.ps1 换装（停 26716）后 dig 新启动段读「[恢复路]」自报行＋「组件显示排空」读数归因 738 ms——读数大＝首帧合成压队，读数小＝空档在别处；②揪着已拆元素不放（等 246 点名行证据）；③P-296/P-297 翻牌＝用户跑一轮 AI 分类；④TFM net10（长期）。

## 一百三十六、片255：GLM 真测全链路跑批——P-296 真测翻牌・P-298 新立（坑 #1179）・P-297 分型真形状补记

- 动机：用户令「你用glm那个api自己跑一遍试试」并示「你自行继续」——AI 分类用 GLM 真 API 走 app 自己的管线跑一轮真库（P-296/P-297 的真机证据），随后收口落账。
- 通道：bin/WI37C/AiProbe（一次性控制台工程引 app 五 DLL・Private=false・运行布局＝app bin 整拷＋原生库拍平＋删 deps.json・⛔ 进仓）→ AiClassifyService.OrganiseAsync(100)；settings 已配 GLM（glm-4.5-air・Key 加密落盘・Ollama 旧配置 qwen3:0.6b 可 UI 一键换回）。
- 读数：候选 59→规则 46→去重 3→10 条 1 批（7.2 s）——out=400 恰满＝思考截断伪装拒绝（坑 #1179・P-298 四叉待裁：地板/公式・thinking 参数・finish_reason 分型・计量补口）；方案 54 条在盘待用户 Settings → AI 预览应用；ai_usage 首行 805 token；429 code 1113「余额不足」真命中 QuotaExhausted 收词（P-297 补记不翻・重试节奏未观测）。账面：P-296 真测翻牌・P-298 新立・计数器 299/296/3。
- 验证：docgates 26/26（落账前后两遍）・全量 **7055/7055**（21m25s）。⛔ push（桌面未推 1＝片255・扩展未推 0）。
- 下一刀候选：①P-298 裁决后的落地刀（探针正本与读数在 bin/WI37C/probe_glm_classify.py）；②738 ms 空档归因（片254 已埋桩：新装启动日志 dig「[恢复路]」自报行＋「组件显示排空」刻度・dig_startup_254.py 可复用）；③揪着已拆元素不放（等 246 点名行证据）；④TFM net10（长期）。

## 一百三十七、片256：738ms 家族空档归因收口——排空探针结构性失明（坑 #1180）・首颗实睡 412/552ms・恢复本质 UI-CPU-bound（P-299 新立）

- 动机：交接在案的下一刀候选②——片254 埋的桩（[恢复路] 自报＋排空刻度）已在两次新桩启动段（16:16/17:33）落了数，挖出来归因 738ms 家族空档。
- 收数与归因：[恢复路] 自报均「回退」；排空 24/24 全 0——读码发现恢复编排整个跑在 UI 线程（「组件恢复任务返回（UI 队列）」Mark 落线程#2＝续体回 UI 的铁证・Task.Delay 永不同步完成）⇒ OnUiAsync 全走 HasThreadAccess 短路 ⇒ 排空恒 0 是构造不是观测（坑 #1180）；真量在墙钟差：首颗 Task.Delay(80) 实睡 412/552ms・12 颗合计超睡 ~1.1-1.7s＝UI 线程在延迟窗口里消化「刚亮那颗窗的收尾活儿」（整场 ~90% CPU・17:33 恢复段空闲仅 ~380ms）⇒ 恢复本质 UI-CPU-bound；80ms 节奏几乎免费，砍它省不出墙钟还会退回首帧一批落地老病（片244）。非线程池压队、非合成压队。
- 账面：P-299 新立（甲接受／乙减每窗 UI 活〔大工程〕／丙修探针〔小刀〕・待裁）；坑 #1180；报告 §642。零产品码：纯收数＋落账。
- 验证：docgates 26/26（落账前后两遍）・计数器 300/296/4 VERDICT OK（开放 P-147/P-297/P-298/P-299）・全量 **7055/7055**（24m59s）。⛔ push（桌面未推 1＝片256・扩展未推 0）。
- 下一刀候选：①P-298 裁决后的落地刀（思考型 token 地板・探针正本 bin/WI37C/probe_glm_classify.py）；②P-299 裁决（甲乙丙）；③揪着已拆元素不放（等 246 点名行证据）；④TFM net10（长期）。

## 一百三十八、片257：P-299 走甲翻牌收口＋P-298 顺延补记——零码刀，长期项 TFM net10 开工摸底

- 动机：用户裁决「api我暂时无法充值，等额度恢复再继续，p299先收口，先开长期项」。
- P-299 收口（走甲）：翻牌即收——738ms 家族空档的账记到「每窗 ~280ms UI 活 ×12」，乙（减每窗 UI 活）不立项、丙（修探针）搁置（需真积压读数再按丙案另立）、80ms 节奏保留。P-298 顺延：四叉裁决、落地刀与真端点验证等 API 额度恢复，开放不弃（探针 bin/WI37C/probe_glm_classify.py 留架）。
- TFM net10 摸底（片258 迁移前清点）：本机 SDK 只有 9.0.310/9.0.317（无 .NET 10・默认 9.0.317・无 global.json・壳无提权）；9 个自有 csproj 全 net9.0-windows10.0.19041.0（Abstractions/Core/Data/Integrations/UI/Updater/Tests/SmokeTest/UpdateSigner）；UI 挂 Microsoft.WindowsAppSDK 2.4.0＋WindowsAppSDKSelfContained=true；ship_latest.ps1 硬编码 net9.0 输出路径（迁移后同步改）；MyDll.csproj（tools/InnoSetup6/Examples）系第三方示例不在迁移面。**阻塞＝.NET 10 SDK 未装**——winget 机装需管理员（壳无提权），备选 dotnet-install 用户目录装（命令带 DOTNET_ROOT/PATH 前缀）。
- 验证：docgates 26/26（落账前后两遍）・计数器 300/297/3 VERDICT OK（开放 P-147/P-297/P-298）・全量基线 **7055/7055 维持**（零码・full_net_256 在案）。⛔ push（桌面未推 1＝片257・扩展未推 0）。
- 下一刀候选：①TFM net10 迁移（装 .NET 10 SDK → 9 csproj net9.0-→net10.0- → restore/build 修断 → docgates＋全量 → ship_latest.ps1 改 net10 路径换装＋启动日志验 12 颗 → 落账）；②P-298 额度恢复后四叉裁决；③揪着已拆元素不放（等 246 点名行证据）。

## 一百三十九、片258：TFM net9→net10 迁移——SDK10 用户目录装・9 csproj 换轨・全量 7055/7055・换装实测 .NET 10 运行时（坑 #1181/#1182）
- 动机：片257 用户裁决「先开长期项」——TFM net10 迁移开工。
- SDK：dotnet-install.ps1 免提权装用户目录 %LOCALAPPDATA%\Microsoft\dotnet（SDK 10.0.403・packs 10.0.14）；PATH 里的系统 dotnet 仍是 SDK 9.0.317——net10 命令一律 & "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" 或 DOTNET_ROOT/PATH 前缀。
- 迁移：9 csproj net9.0-→net10.0-（tfm_258.py 二进制替换保 BOM/行尾）；ship_latest.ps1 补丁（exe 路径＋DOTNET_ROOT/PATH 头）；坑 #1181 X509 loader 预约落空全回滚（net10.0.14 ref 包实测缺席・压制保留・注释改口径）；坑 #1182 全量 58 红＝C 盘 %TEMP% 满盘环境死（TEMP 改道 D 盘零代码复跑归零）。
- 结果：五面编译 0 警 0 错（Tests 0 错 6 旧警）；全量 **7055/7055（13m51s・full_net_258b.trx）**；换装 pid 12720——12 实例恢复 ✅・会话零 ERROR/WARN・实测加载 .NET 10.0.14 运行时；用户级 DOTNET_ROOT 已落（框架依赖 exe 的 apphost 靠它找用户目录运行时——机器级装 .NET 10 后可撤）。
- 验证：docgates 26/26（落账前后两遍）・计数器 300/297/3 VERDICT OK（开放 P-147/P-297/P-298）。
- 下一刀候选：①P-298 额度恢复后四叉裁决（probe_glm_classify.py 留架・AiProbe 的 csproj 引 net9 DLL 路径——复活前先 net10 化）；②揪 246 点名行证据；③C 盘清理（余量 ~2-3GB 偏紧・NuGet 缓存 2.23GB 在 C）或 NUGET_PACKAGES 迁 D；④机器级 .NET 10 SDK/runtime 装机（提权）后撤用户级 DOTNET_ROOT；⑤X509 loader 等真落地 pack 版本再换（坑 #1181 顺延）。

## 一百四十、片259：P-297 两处 UI 修复——AI 通道问题横幅（FirstFailure 分型）＋仪表盘趋势图柱底对齐・活档两指针重锚（坑 #1183）・全量 7056/7056
- 动机：用户实测 P-297 报两处——①AI 区文字说明过多、额度状态全是小字无显著提示 ②仪表盘「按天趋势」柱状图天数标号与柱子齐平（渲染错位）。
- 刀面：横幅三件套（AiChannelProblemBanner/ShowAiChannelProblem×2/HideAiChannelProblem＋三接线＝Organise 后 Show・Probe 后 Ok?Hide:Show・PersistAiAndShow 尾 Hide）＋FirstFailure 分型透传（ClassifyRunReport 第 10 位→OrganiseOutcome 第 11 位→UI・熔断时与念出那句同批）＋趋势图 TrackHeight 底对齐（AiTrendBar ctor 第 5 参＝DashboardBarPeakHeight 44 单源）；测试＋1 Fact＋3 断言＋门③改口；活档两颗指针按点名语义重锚（坑 #1183：87/117/131→125/162/198・465-467→599-602・census 21→19・fallen_259.py 留 bin\WI37C）。
- 判据沉淀：横幅只升致命型（限流/超时瞬时态不挂）・横幅只显既有句子零新增词条・横幅会话内不持久化改配置即收・横幅与状态行同一批分型。
- 结果：Tests 0 错 6 旧警・UI 0/0；全量 **7056/7056（25m1s・full_net_259b.trx）**；docgates 26/26 两遍；计数器 300/297/3 VERDICT OK（开放 P-147/P-297/P-298）。
- 下一刀候选：①P-297 换装后用户实测翻牌（额度耗尽态可直接实测 QuotaExhausted 横幅）；②P-298 额度恢复后四叉裁决（AiProbe 复活前先 net10 化・csproj 引 net9 DLL 路径）；③P-147 等用户离线备份私钥后降级留痕；④揪 246 点名行证据；⑤C 盘清理（余量 ~1GB 偏紧・NuGet 缓存 2.23GB 在 C）。

## 一百四十一、片260：P-297 走甲翻牌收口（用户裁决「正常，翻牌」）——AI 链路韧性四臂全数落地验证・零码刀
- 动机：片259 换装（pid 22068・net10）后用户实测两处 UI 修复（AI 卡问题横幅・趋势图柱底对齐）报「正常」——P-297 翻牌。
- 收口链：片233 立账→片234 四臂落地→片255 GLM 真端点分型坐实→片259 横幅显著化＋趋势图对齐收尾；判据①-⑥ 全数在案（AiClassifyTests・AiLayerTests・AiLayerGateTests・AiChannelWordGateTests 钉）；额度耗尽态真机直读 QuotaExhausted 横幅；限流重试节奏真机未触发（测试已钉・异读另立不重开）。
- 验证：docgates 26/26 两遍・计数器 300/298/2 VERDICT OK（开放 P-147/P-298）・全量基线 7056/7056 维持（零码）。
- 下一刀候选：①P-298 额度恢复后四叉裁决（探针正本 bin\WI37C\probe_glm_classify.py 留架・AiProbe 复活前先 net10 化）；②P-147 等用户离线备份私钥后降级留痕；③揪 246 点名行证据；④C 盘清理（余量 ~1GB・NuGet 缓存 2.23GB 在 C）。

## 一百四十二、片261：片246 尾巴真机验证收口（用户裁决「就这样翻牌」）——5 切语言零异常零点名 WARN・根因案不立等自然复现・零码刀
- 动机：片246 留的尾巴「揪着已拆元素的那处按点名行另立一案」等真机证据——用户裁决测完翻牌。
- 验证：pid 14808 新会话连切语言（zh→en→ja→跟随系统→zh・5 次写入取证 4 次真切）——零异常・零 COMException・零点名 WARN（TrySet=False 一次＝有效 locale 未变・良性）；片246 验收口径「COMException 应消失或换成一行点名」达成。
- 收口：根因案**不立**——新会话无死元素（原现场是攒出来的），WARN 文案自带立案指引，真出现时按名单现立案，无观察损失；热键 Ctrl+Alt+P 1409 每启稳定复现＝本机他程序占用（画布画笔热键本机失效・app 优雅降级），占用者待查非码病。
- 验证：docgates 26/26 两遍・计数器 300/298/2 VERDICT OK（开放 P-147/P-298）・全量基线 7056/7056 维持（零码）。
- 下一刀候选：①P-298 额度恢复后四叉裁决（AiProbe 留架・复活前先 net10 化）；②P-147 等用户离线备份私钥后降级留痕；③热键 Ctrl+Alt+P 占用者定位（环境小事）；④C 盘清理跟进（用户清理中・现读 C 3.55GB/D 14.32GB）。

## 一百四十三、片262：发版 v1.0.5——422 提交一版发齐（net10 换轨・AI 韧性・语言重贴）・发版脚本 DPAPI 解封一坑当场修
- 动机：用户指示「先发一版 release」＋「还有 push」——v1.0.4 以来 422 提交攒成 v1.0.5 一版发齐。
- 做了什么：版本号 1.0.5＋发布说明（commit 1cbcebe・发布说明主角 net10 换轨〔.NET 10 运行时前置警告〕・AI 韧性・语言重贴）；四颗产物全链（zip 82,309,650/manifest 551 颗/sig/setup 58,720,984・私钥签名）；tag v1.0.5＋main＋tag 已推；GitHub Release 已公开（四颗 sha256 对账）：https://github.com/AH23333/StarMarkDesktop/releases/tag/v1.0.5
- 一坑当场修（#1184）：publish-release.ps1 首跑 401＝DPAPI 密文当 Bearer（片211 换封装没数全读方）——脚本加解封段（dpapi1: 哨兵→Unprotect・明文回落・解不开拒发）＋凭据闸两钉（dpapi1: 在场・Unprotect 真调用）；**发版环境起法**：脚本内裸 dotnet＝SDK 9，须子壳前置 DOTNET_ROOT/PATH=%LOCALAPPDATA%\Microsoft\dotnet 再跑 release-package.ps1。
- 验证：发版闸门 37/37・docgates 26/26 两遍・计数器 300/298/2 VERDICT OK（开放 P-147/P-298）・产品码零改动全量基线 7056/7056 维持（a17c45f 起产品码一致）。
- 下一刀候选：①真机装着的 v1.0.4 走一次「立即更新」升 v1.0.5 实路验证（先装 .NET 10 运行时再更新那条路只有真机能点）；②P-298 额度恢复后四叉裁决（AiProbe 留架・复活前先 net10 化）；③P-147 等用户离线备份私钥后降级留痕（**v1.0.5 清单已用私钥签过——备份更迫切但不阻塞**）；④热键 Ctrl+Alt+P 占用者定位（环境小事）。

## 一百四十四、片263：应用图标重绘定稿「星群」——一颗孤星换一群星，闸门从形状钉升级为语义钉
- 动机：用户裁决「当前 icon 太丑，还是一颗五角星太俗套，配不上功能这么丰富的项目」——第一轮纯渲染升级不够，换设计本身。
- 做了什么：三方向打样（icon_variants.mjs：A 星标书签/B 星群/C 流星）用户定稿 **B 星群**；scripts/make-app-icon.mjs 全重写烤入（通用 polySDF・布局常量一处・小档简化「主星＋SAT1」＋粗细补偿・托盘纯金剪影）；StarMark.ico 58.1KB・StarMarkTray.ico 12.5KB 重生成；AppIconGateTests 重钉 7→8（主星几何改读生成器常量・新增星群成员在场钉〔SAT1/SAT2/DOT1/DOT2 正心精确金・连线七成处金压蓝・*_SMALL 在场〕・小档贴画谷免测只限被星芒盘盖住那一条・probedValleys≥4 兜底）。
- 一坑当场修（#1185）：打样脚本把场景工厂当场景传——NaN 进 Buffer.from 截零，产出「alpha 全对 RGB 全零」的黑图；修＝render(size, make(size))；探针工具分通道打印是揪出它的关键（bin/WI37C/probe_px.py）。
- 自检工具：icon_selfcheck.py 探针更新为星群读数（主星心/双星芒心/双星点心精确金・连线段 R>B・16px SAT1 在场・金覆盖率）；新增 ascii_png.py（任意 PNG→ASCII）・probe_px.py（任意 PNG 四通道探针）・icon_variants.mjs（打样器，留作下次换稿用）。
- 验证：图标闸门 8/8・全量 **7057/7057** 新基线（38m45s）・换装真机 pid 25948；预览在 assets/app/preview/（tile/tray×16/32/256）。
- 下一刀候选：①真机 v1.0.4→v1.0.5「立即更新」实路验证；②P-298 额度恢复后四叉裁决（AiProbe 复活前先 net10 化）；③P-147 等用户离线备份私钥（v1.0.5 清单已用私钥签过——更迫切）；④热键 Ctrl+Alt+P 占用者定位（环境小事）。

## 一百四十五、片264：README 重写为正规项目风格——过期事实全刷新・门面四段新立（下载安装/贡献/致谢/Star History）
- 动机：用户裁决「更新readme，要有正规项目的风格」——旧 README 是 v1.0.2 时代的事实（badges .NET 9.0/静态 version-1.0.1・前置 .NET 9・publish 示例 v1.0.2），发完 v1.0.5 该对齐了。
- 做了什么：hero 段（居中 docs/images/icon-256.png 头图〔新跟踪・拷自 assets/app/preview/tile-256.png〕＋tagline＋动态 badges〔release/downloads/.NET 10/平台/架构/MIT〕）；新立四段：下载安装（.NET 10 Desktop Runtime 前置・setup.exe・升级两段式）・参与贡献（全量绿+闸门+账本文化三要求）・致谢（Everything/Ditto/Open-Meteo/Ollama/SQLite FTS5/Inno Setup/WinUI 3）・Star History；「快速开始」与「构建·测试·发布」合并为「从源码构建」四小节；目录锚点全重排。
- 事实核对（防 README 变第二出处说假话）：互斥体名 Local\StarMark.Desktop.SingleInstance（App.xaml.cs:32）・STARMARK_DB_PATH/SETTINGS_PATH（UserDataPaths.cs:26/29）・docs/发布说明/ 在案・16 条文档链接全部真实存在；README 无闸门钉（测试内 "README" 命中 8 文件全是巧合样本：readme.md 测试数据/?tab=readme URL），可放手改。
- 验证：纯 docs 零产品码——全量基线 7057/7057 维持不重跑（片262 零码先例）；docgates 26/26（落账前后）・计数器 300/298/2 VERDICT OK（开放 P-147/P-298）。
- 下一刀候选：①真机 v1.0.4→v1.0.5「立即更新」实路验证；②P-298 额度恢复后四叉裁决（AiProbe 复活前先 net10 化）；③P-147 等用户离线备份私钥（v1.0.5 清单已用私钥签过——更迫切）；④热键 Ctrl+Alt+P 占用者定位（环境小事）。

## 一百四十六、片265：关掉本地磁盘搜索/退出时收走自带 Everything——无托盘隐藏进程不再白留内存（形状⑬新钉・7058/7058 新基线）
- 用户报的缺陷：关掉「本地磁盘搜索」开关后 Everything 进程还在；并要求排查其他功能同类泄漏（工具型软件低内存）。根因两处：开关关臂只翻 Enabled 不收进程；退出链（ExitApp）也不收。
- 修法：EverythingSource.StopOwnedEverything()（public static・EverythingQueryQueue.cs 用户管理面）——只按主模块路径匹配 OwnedExePath 收自带那只（用户自装不碰・跨 IL 读不到主模块跳过＝宁漏勿误）、Kill＋WaitForExit(2000)、收完 ForgetRunning 清 IsRunning 粘性、日志报已停/未停。接线三处：开关关臂 Task.Run 收（离 UI 线程）；ExitApp 停采集后摘托盘前收；EnableAsync／EnsureReadyAsync 各加 if (!_options.Enabled) StopOwnedEverything() 竞态闸（准备途中被关就地收）。
- 顺手修：PrepareLocalDiskSearch 续写闸 if (!LocalDiskSearchEnabled) return（防关臂文案被 in-flight 准备覆写）；退出收尾日志链句补「停自带搜索」。
- 防回退：形状⑬ TheOwnedEngineIsCollectedOnToggleOffAndOnExit（EverythingDownloadTrustTests）——钉体＋三处接线＋竞态闸计数==2（数整档・EnsureReadyAsync 表达式体体抽取数不了）。
- 摸排结论：全仓唯一功能自有常驻后台进程＝自带 Everything，其余 Process.Start 全是用户点发/交接型；ClipboardWatcher 开关链对称——无同类需修。
- 活档行号指针预防：MainWindow.xaml.cs 被活档念的行号三处全在插入点之前（另两处本就超界已坠落）——零坠落零新立，FallenPointerBaseline=19 不动。
- 验证：docgates 26/26（落账前后）・计数器 300/298/2 VERDICT OK（开放 P-147/P-298）・全量 7058/7058 新基线（21 分钟）。
- 下一刀候选：①真机 v1.0.4→v1.0.5「立即更新」实路验证；②P-298 额度恢复后四叉裁决（AiProbe 复活前先 net10 化）；③P-147 等用户离线备份私钥（v1.0.5 清单已用私钥签过——更迫切）；④热键 Ctrl+Alt+P 占用者定位（环境小事）。

## 一百四十七、片266：发版 v1.0.6（星群图标＋Everything 收走）＋本机更新——四颗全链・基线 7058/7058 维持
- v1.0.6 已公开：https://github.com/AH23333/StarMarkDesktop/releases/tag/v1.0.6 ——zip 82,445,701／manifest 551 颗／sig 71／setup 58,886,580（sha256 8dcb9296…），tag→db595d4；版本号唯一出处 Directory.Build.props，发布说明单出处 docs\发布说明\v1.0.6.md。
- 发版命令链（SDK10 环境前缀＋TEMP 改道 D）：commit 版本行→push→tag v1.0.6→push→release-package.ps1（一颗脚本全链产四颗）→publish-release.ps1 -Tag v1.0.6（草稿→传→对账→公开）。
- 发版闸门口径：ReleasePackagingGateTests＋InstallerGateTests 两族 37 颗（片262 同）；把 InstallerI18nGateTests 也滤进来是 43——数字对不上先查滤面再疑代码。
- 本机已更新：ship_latest 换装 pid 22756・1.0.6+db595d4・12 组件恢复零异常；app 上一次会话（pid 25948・旧构建）20:08 正常退出。
- 环境判明一条（不立项）：Everything pid 5128 是用户自装 Everything 的服务实例（Session 0・D:\Everything搜索工具）——StopOwnedEverything 按 OwnedExePath 路径匹配天然不碰它；查 Everything 归属先看 Session（Session 0＝服务）再看路径可读性（提权读不到≠自带）。
- 验证：发版闸门 37/37・docgates 26/26（落账前后）・计数器 300/298/2 VERDICT OK（开放 P-147/P-298）・全量基线 7058/7058 维持（产品码零改动不重跑）。
- 下一刀候选：①真机「立即更新」实路验证（本机现跑 1.0.6 Debug——下一版发布时可让装着 setup 的机器走真更新链）；②P-298 额度恢复后四叉裁决（AiProbe 复活前先 net10 化）；③P-147 等用户离线备份私钥（v1.0.6 清单已再次用私钥签过——更迫切）；④热键 Ctrl+Alt+P 占用者定位（环境小事）。

## 一百四十八、片267：Bailu 备胎接入＋P-298 真端点读数——bailu-2.7-free 实为隐藏思考模型・丙臂第二家坐实
- Bailu 备胎用法（GLM 额度尽时）：`AiProbe --bailu`（环境变量 `BAILU_API_KEY`・模型 bailu-2.7-free・基址 bailucode.com/openapi/v1・GLM 路原样）；python 探针 `probe_bailu_classify.py` 必须带浏览器 UA（平台在 Cloudflare 后・Python-urllib 被 403 error 1010 拦・坑 #1187）；Key 纪律：只进环境变量与 SecretProtector・不落日志/提交・凭据备忘在仓外。
- AiProbe net10 化已复活（不再需要「复活前先 net10 化」前置）：TFM/HintPath net10・`GenerateDependencyFile=false`（坑 #1186：Private=false 引用不进 deps.json/TPA・有 deps.json 时默认 ALC 不探 app 目录——摘 deps.json 走 app-dir 全量回退）・`runtimes\win-x64\native` 原生库平根一次・运行布局 robocopy 从 app net10 bin 铺（清理后重铺过・~310MB）。
- 核心读数：**bailu-2.7-free 是隐藏思考模型**——三档忠实探针（10@400／24@672／56@1568）全档 finish_reason=length・completion 与 reasoning_tokens 双恰满・content 零字；app 实跑批被误分型 BadResponse「choices 里没有正文」（真因截断）；思考消耗只在 usage 计量可见・reasoning_content 不暴露。
- P-298 四叉现况（裁决归用户）：甲地板单独不成立（1568 照样零正文）・丙证据最厚（两家可见＋误分型有案）・丁盲区复现（失败批 Bailu 侧烧 400 token 不入账）・乙 Bailu 未测。
- 现场状态：settings.json AI 段已被 AiProbe 改指 Bailu（原 glm-4.5-air 覆盖・GLM 额度尽）——用户 in-app 真测可直用；AiProbe 实跑落了一颗 54 条规则方案在盘（未应用・预览后自行应用）。
- 验证：docgates 26/26（落账后）・计数器 300/298/2 VERDICT OK（开放 P-147/P-298）・全量基线 7058/7058 维持（零产品码不重跑）。
- 下一刀候选：①P-298 四叉裁决＋落地刀（丙 finish_reason=length 透传分型证据最厚・可与甲/丁合批）；②真机「立即更新」实路验证；③P-147 等用户离线备份私钥（更迫切）；④热键 Ctrl+Alt+P 占用者定位（环境小事）。

## 一百四十九、片268：P-298 落地刀（甲丙丁合批）——截断三态分型＋地板 2400＋真 usage 随 Fail 入账・四判据全过线・基线 7073/7073
- 分型口径（本轮新家法）：空正文＋length＝Fail(Truncated)（致命型：跳重试・熔断断后续）；非空＋length＝Success 留提案＋finishReason=length（轮汇总念「有 N 批没答完」）；答完＝零差。「不给标签」（空标签行/全 missing）・截断・BadResponse 三句话可分辨——片267「截断误读协议不配」从此有分型挡着。
- 批帽公式：Math.Clamp(批数×28, 2400, 4000)——地板 2400＝探针校准值（10 条批梯子 800-2000 全切断・2400 首见 stop・completion 1713）；批上限 80 的今天每批都落地板；帽＝天花板非成本。
- 账本口径：§20.1 改口「空截断批真 usage 随 Fail 入账」（Usage is {} 照记）；§20.5 预估侧零改动（dry estTokens~2376 与片255 同读数）。
- 器械：AiProbe outcome 行加 truncated=；新 --peek 诊断档（打印答复原文・不落盘不记账）；check_usage_298.py 查账本与在盘方案。运行布局重铺照坑 #1186（robocopy app bin→out\＋native 平根）。
- 观察不立项：Bailu 同 prompt 两轮答复非确定（out=503 vs 1373）・管线判读均正确；编译存量 6 警在三个未碰测试档。
- 验证：编译 0 错（6 警存量）・AI 定向 215/215・docgates 26/26・计数器 300/298/2 VERDICT OK（开放 P-147/P-298）・全量 **7073/7073 新基线**（7058＋15・21m14s）。本刀无新坑。
- 下一刀候选：①P-298 翻牌（留用户）；②乙臂 thinking 参数（Bailu 认不认 thinking.type=disabled 未测・另立刀）；③真机「立即更新」实路验证；④P-147 等用户离线备份私钥（更迫切）；⑤热键 Ctrl+Alt+P 占用者定位（环境小事）。

## 一百五十、片269：P-147/P-298 翻牌×2＋P-300 新立同刀落地（升帽重试）——乙臂探针关案・4000 梯子 3/3・基线 7075/7075
- 重试分界（本轮新家法·P-300）：Truncated＝致命型不动（同帽重试再撞同墙・P-297 分界零改动），但**帽没到天花板时升帽一发**——cap<4000 ⇒ 推到 4000 立即重发不退避；升帽后仍截断收口（报文念 4000 那顶帽）；升帽后撞可重试型照退避档，总试数仍夹 MaxAttemptsPerBatch=3。帽计算住 OneWithRetryAsync（OneAsync 只管"按这顶帽发一次"）。
- 并账口径：升帽救回的批带**两发总账**（AiUsage.Combine・撞墙那发真 usage〔P-298 丁〕并进 Usage・任一侧估算整笔按估算）——§20.1 一行不缺段；升帽后仍截断的批照旧真 usage 随 Fail。§20.5 预估零改动（升帽不进预估——只在真撞墙后发生）。
- 探针正本（bin/WI37C/）：probe_bailu_thinking.py（乙臂三臂 A/B1/B2・Bailu 认两形不生效＝乙关案）・probe_bailu_retry.py（4000 梯子 3/3 过线＝升帽读数依据）。
- 验证：编译 0 错（6 警存量）・AI 定向 1040/1040・全量 **7075/7075 新基线**（7073−1＋3・25m42s）・docgates 26/26（落账后）・计数器 301/300/1 VERDICT OK（开放 P-300）。本刀无新坑。
- 开放账面：开放只剩 P-300（升帽重试・落地待 app 下次整理自然验证后翻牌）。下一刀候选：①P-300 翻牌（app 实跑读数到手后）；②真机「立即更新」实路验证；③热键 Ctrl+Alt+P 占用者定位（环境小事）；④发版 v1.0.7（若要带 P-298/P-300 修复发装setup 机）；⑤src 下带空格 bin\ X64/obj\ X64 残目录清理。

## 一百五十一、片270：P-300 实弹读数关案（升帽活体＋并账行）＋src 残目录清理完收——appbin 滞后纠偏・坑 #1189/#1190
- **P-300 实弹读数**：升帽 16:29:42 活体（StarLog `[AI] 第 1 批被 2400 输出帽切断零正文，升帽到 4000 重发`）＋重发成功整轮 Ok（failed=0 truncated=0）＋并账行 ai_usage in=3280/out=2742/est=0（2400 撞墙＋342 救回・两发并一笔）——四判据全过，**翻牌留用户**。P-297 退避同日 16:04:12 活体（旧码轮・Unknown 5 秒重试救回）——两代重试法同日各自留痕。
- **appbin 滞后坑（#1189 上半）**：全量 dotnet test 验的是 tests 树（Core 自 bin 14:11），UI 不重编则 appbin 停旧编——探针 robocopy appbin 前必须验装（时间戳/尺寸对 tests 树＋UTF-16LE 字节验串）。
- 残目录清理⑤收口：34 删 0 败（空格 X64 ×8・Any CPU/arm64 各×8・U+2018 弯引号 ×10）・ReadErrors=0。**Verify*/UG*/UH*/UL* 老拷贝山未清**（9-10 月・UI 每份 258 项・不属本刀 mandate・待用户另立刀）。
- 验证：UI 重编 0 警 0 错・AiProbe 重编 0 错・新码实跑 3 轮升帽兑现・账本 26 行 66736 token。docgates/计数器零改动（零产品码）。
- 开放账面：开放 P-300 翻牌（读数已到手・等用户）。下一刀候选：①P-300 翻牌（用户裁决）；②真机「立即更新」实路验证；③热键 Ctrl+Alt+P 占用者定位；④发版 v1.0.7（带 P-298/P-300 修复）；⑤Verify*/UG*/UH*/UL* 老拷贝山清理（另立刀・待用户）。

## 一百五十二、片271：P-300 翻牌收口（用户裁决「翻牌结案」）——开放账面清零・零码刀
- 翻牌：P-300——实弹四判据在案（片270：升帽 16:29:42・救回整轮 Ok・并账 ai_usage in=3280/out=2742/est=0・真报）＋判例全量 7075/7075（片269）＋P-297 分界同日活体无回归（16:04:12）。待决策事项 301 颗全数 ✅・**开放清零**。
- 验证：docgates 26/26（落账后）・计数器 **301/301/0 VERDICT OK（开放清零）**・零产品码全量基线 7075/7075 维持不重跑。
- 下一刀候选：①真机「立即更新」实路验证；②发版 v1.0.7（带 P-297/P-298/P-300 修复发装 setup 机）；③热键 Ctrl+Alt+P 占用者定位（环境小事）；④Verify*/UG*/UH*/UL* 老拷贝山清理（9-10 月・另立刀・待用户）。

## 一百五十三、片272：发版 v1.0.7（AI 稳健性链三连修复发装）＋真机「立即更新」实路＋热键 Ctrl+Alt+P 结案＋老拷贝山清理＋DeskBox v1.6.2 学习——授权红线发现・P-301 新立（用户裁决全仓 MIT→GPL-3.0）
- 发版链：v1.0.6→v1.0.7（Directory.Build.props・commit 34a23a2・积 7 提交）——zip 82,451,762／update-manifest.json 102,812（551 颗）／sig 71／setup 58,867,382（sha256 ac88e3d52dddab26e257cd6c8f5ecd4d3dd2a497765f5e98b36a0d4c97f4a945）；Release 公开 github.com/AH23333/StarMarkDesktop/releases/tag/v1.0.7；发布说明单出处 docs\发布说明\v1.0.7.md（主角＝AI 分类稳健性三连 P-297/P-298/P-300）。
- 真机「立即更新」实路（首条真网络整链）：17:25:13 NewerAvailable v1.0.7→17:26:38 审包通过（清单是今天签的）→17:26:39 交给更新器→17:26:40 换装成功（旧树挪 StarMark_old・已清）・结局 Success・新版本自己起来→17:27:01 UpToDate；换装后 ProductVersion 1.0.7+34a23a26（PID 1416）。
- 热键 Ctrl+Alt+P 结案：占用者＝自家画布荧光笔热键（CanvasPen＝Ctrl+Alt+P・HotkeyBindings 默认表）——同机两份 StarMark 并跑时后起那份注册不上自家键；非外部程序，零码结案。
- 老拷贝山：Verify*/UG*/UH*/UL*（9-10 月・bin 直下）886 删・40.46 GB（bin\WI37C\cleanup_mountain_272.ps1・前缀匹配＋30 天新鲜度守卫）；别前缀（GcA/GcB/SY*/SZ*/TB*/TC*/UF*/UI3/UJ*/UK2/UM*/UN*/VO1 等）未清＝下刀候选。
- DeskBox v1.6.2＋借鉴文档 v4：上游 v1.6.2（2026-11-25・e7d35931・429 提交 10 版本）重新 clone 重学；授权红线＝v3 借鉴（v1.5.2 时代）搬 GPL-3.0 码进 MIT 仓・派生面（移植/照搬级）至少 11 处（清单与时间线正本＝docs\DeskBox桌面组件借鉴与优化意见.md v4「授权红线」节）；用户裁决（四选一之③）＝StarMark 整体改 GPL-3.0 ⇒ P-301 新立保持开放（执行刀：LICENSE 换轨＋README/发版链对齐＋11 派生面署名）；v4 纪律：学思路、不搬码。
- 验证：四产物对账＋publish-release API 对账＋真机整链换装在案；发版时点零产品码——全量基线 7075/7075 维持（片269）；docgates 26/26（落账后）・计数器 **302/301/1 VERDICT OK（开放 P-301）**。本刀新坑 #1191。

## 一百五十四、片273：画板主题设置落地（跟随系统/浅色/深色・与主窗分家）——存储/回灌/推送全链八档＋三钉重锚・全量基线 7077/7077
- 分家口径：板的主题自己存自己读——SettingsData.BoardTheme（int?・null=跟随系统）＋LoadBoardTheme/SaveBoardTheme；推送点唯一＝SettingsPageViewModel.Boards 的 OnBoardThemeIndexChanged（先落盘再 BoardsWindows.ReapplyAppearance 当帧叫醒已开的板・_suppressBoardThemeApply 守卫回灌）；MainWindow.RefreshAppearance 不再推板；BoardWindow.ReapplyAppearance 读自家存储；下拉复用 ThemeOptions・新键 settings.extend.boardsThemeTitle 三语。
- 三钉重锚（射程兑现型红）：LocOptionTemplate 跨档计数 17→18（第 18 处＝画板主题下拉・先例链 15→16→17→18）・LogOnly 名册 71→72＋Safe 档 37→38（72 行实体＝「画板主题」Safe 兜底标签・先例链 WI-81→片20→片273）・NameKey 普查名单第 20 颗（BoardThemeSelect・借行标题键・首轮红 20≠19 修名单不修总数）。
- 活档指针回写：bump_pointers_273.py 9 组换号（SettingsPage.xaml +10・SettingsPageViewModel.cs +5・UiStrings.cs +1・落空基线 19 一颗不动）＋bump_bare_273.py 账本 6622 行同句两颗裸号重指（1280→1290・1319→1329）。
- 验证：UI 编译 0 警 0 错（Debug x64）・定向滤 1794/1794・全量 **7077/7077 新基线**（7075＋2 判例・9m47s）・docgates 26/26（落账后）・计数器 **302/301/1 VERDICT OK（开放 P-301）**。
- 下一刀候选：①P-301 执行刀（LICENSE→GPL-3.0＋README/发版链对齐＋11 派生面署名）；②画板主题真机观感（设置页三档・已开板当帧换肤・随用户）；③拷贝山别前缀旧目录清理（GcA/GcB/SY*/SZ*/TB*/TC*/UF*/UI3/UJ*/UK2/UM*/UN*/VO1 等・另立刀・待用户）；④DeskBox 1.6.x 思路级候选（更新器 UX・内存修剪节律・P2-2 进程外隔离触发参照）。

## 一百五十五、片274：P-301 执行刀落地——全仓授权换轨 MIT→GPL-3.0（LICENSE/README/发版链/署名四刀齐落）＋新判例钉换轨・全量基线 7078/7078
- LICENSE＝GPL-3.0 正本（35,823 字节・纯 ASCII・674 行 CRLF）；README badge/License 段/致谢/「派生组件署名（GPL-3.0）」清段列 11 面・全量基线数 7,057→7,078；发版链三处：csproj publish Content（CopyToPublishDirectory・避开 AppIcon 恰 3 钉）＋publish-tree.ps1 产物树 LICENSE 守卫＋StarMark.iss LicenseFile={#SourceDir}\LICENSE 首装许可页（ISCC 编译期断缺）；实跑 publish 验证 LICENSE 进树同字节（SHA256 230184f60bae2fea…）。
- 11 处派生面署名（10 档头注就地扩行零加行・census 保平）：WidgetSnapCalculator・WidgetZOrderPolicy・WidgetDescriptor（三面）・GlanceCalendar・WeatherCode・WidgetLayerService・HotkeyService・WidgetContentFactory・MusicPlaybackMode・WidgetBackdropKind.Solid；正本改口：借鉴文档 v4 三处＋组件功能扩展实现详解.md。
- 新判例 InstallerGateTests.TheLicenseTravelsWithEveryShippedCopyOfTheTree 五钉：LICENSE 正身・csproj 装载恰 1・publish-tree 守卫同行查拒・.iss LicenseFile 恰 1・README 不再称 MIT。
- 验证：UI 编译 0 警 0 错・定向滤 72/72・全量 **7078/7078 新基线**（首跑 1 红＝#1182 族〔C 盘 0.2GB〕・单跑绿・TEMP 改道 D 盘复跑全绿 8m46s）・docgates 26/26（落账后）・计数器 302/302/0 VERDICT OK（P-301 翻牌）。
- 下一版发版注记：v1.0.8 发布说明须提授权换轨（zip/更新清单自动多一颗 LICENSE・551→552・更新链零码改动自动随树分发）。
- 环境报备：C 盘余量 0.2GB——建议清理（满载全量 flaky 风险常态化）。
- 下一刀候选：①画板主题真机观感（设置页三档・已开板当帧换肤・随用户）；②拷贝山别前缀旧目录清理（GcA/GcB/SY*/SZ*/TB*/TC*/UF*/UI3/UJ*/UK2/UM*/UN*/VO1 等・另立刀・待用户）；③DeskBox 1.6.x 思路级候选（更新器 UX・内存修剪节律・P2-2 进程外隔离触发参照）；④v1.0.8 发版（AI 稳健性链已装・发布说明提换轨）。

## 一百五十六、片275：Something 根目录整顿（用户批评「仓外落款」收口）＋拷贝山别前缀旧目录清理（交接 §155 候选②收口）——332 目录 13.93GB・保留判定（正本库⛔ 删）・零产品码
- 根目录整顿：45 散文件＋4 临时目录（约 216MB・.tmp-webview2-profile 204MB 先杀 6 个占锁 WebView2 残留进程）清；4 个白露 API 探针脚本归位 bin\WI37C\bailu-probes（密钥运行时读）；新规矩＝AI 工作档只进 bin\WI37C（gitignored）或系统 temp・仓外零落款。
- 拷贝山别前缀：332 目录・23,026 文件・13.93GB 删（GcA/GcB/SY*/SZ*/TB*/TC*/UF/UI3/UJ*/UK2/UM*/UN*/VO1・嵌在 src\*\bin・最新文件 2026-10-03・cleanup_mountain_275.ps1・文件级 30 天守卫・零失败零残留）；删前验两活档旧前缀代码 token＝0（闸门无险）・历史引用 39 处照留为历史叙述。
- 保留判定：仓根 WI 系列＝深析活档读数正本库（bin/WI83/86/90/98/99・2.14GB）＋四账引用 WI91/WI99 ⛔ 删；D:\StarMarkTmp\tmp266＝本日 P-297/P-300 探针正本（probe_run_r11-r18）⛔ 删；刀外另案待议＝bin\sandbox（starmark.db 测试沙盒）・V 系列十目录（~0GB）。
- 验证：git 状态净・仓内 bin 对账 2.45GB/29,861 文件・docgates 26/26（落账后）・计数器 302/302/0 维持・全量基线 7078/7078 维持不重跑（零产品码）。
- 下一刀候选：①画板主题真机观感（设置页三档・已开板当帧换肤・随用户）；②DeskBox 1.6.x 思路级候选（更新器 UX・内存修剪节律・P2-2 进程外隔离触发参照）；③v1.0.8 发版（AI 稳健性链已装・发布说明提换轨）；④bin\sandbox＋V 系列旧刀目录另案清理（待议）；⑤C 盘清理报备（余量 0.2GB・比 #1153 时 1.2GB 更紧・根治归用户）。

## 一百五十七、片276：AI 分类升级——Bailu 非免费模型真库全量重打＋清理不需要的标签（用户授权操作真库）——bailu-2.8・彩排先行・分块提问器・零产品码
- 横评定模：五模型 75 条等距抽样（AiProbe --sample・零库写入・记账照走）——**bailu-2.8 唯一可用**（9.5s・60/75・短英文词风）；bailu-apex-2.7/bailu-auto/bailu-2.6/yuyu-air 全批空正文失败（隐藏思考烧尽输出帽）。
- 手术设计：全量重建零保留锚——**先问完 AI 再动库**（AI 失败＝零写入）；目录档 catalog_276.txt 40 颗英文短词；彩排先行（VACUUM INTO 快照＋STARMARK_DB_PATH 重定向＋--rehearsal〔跳进程守卫・不备份・不写真设置〕）；**分块提问器** 40 条一块（80 条批在思考模型上随机截断・产品 2400→4000 抬帽三试救不回・块败对半递归＋致命即停＋截断补问——零产品码）。
- 真库手术（09:19・app 先退出・用户授权）：24 计划块实跑 28 块（4 次截断全被对半拆分救回）・503s；五步＝备份 db-backup-276\*.20261127-091947.bak（db+wal+shm+settings.json）→摘旧 908 条 2011 挂接（一次事务＋FTS 重建）→应用 926 条→清孤儿 879 tags 行（DELETE FROM tags WHERE NOT EXISTS——产品无此路径・手术刀）→换轨 bailu-2.8＋清 59 条过时挂起方案；收尾 tags.name 归一全小写（NOCASE 语义不变）。
- 真库终态：**926/967=95.8%** 打上（bookmark 730/760・githubstar 195/196・file 1/3）・**40 标签全小写全英文・0 孤儿**・头部 learn 173/tool 160/res 133/ai 112/code 87・FTS 1093 行全量・旧病灶（浏览器文件夹词・GitHub topics・4 测试标签）全灭；浏览器收藏夹文件全程不碰。
- 回滚路径：db-backup-276 备份——摘旧/应用分属两事务、UI 内撤销不复原旧标签，回滚只认备份。
- 验证：AiProbe 0 警 0 错・docgates 26/26（落账后）・计数器 302/302/0 维持・全量 7078/7078 维持不重跑（零产品码）。本刀新坑 #1192（STARMARK_DB_PATH 重定向时 settings.json 跟 DB 目录走・彩排目录缺设置档报「AI 功能没有开启」假象）。
- 下一刀候选：①真机观感（app 重开看标签栏/筛选/新模型分类入口・随用户）；②v1.0.8 发版（AI 稳健性链已装・发布说明提授权换轨〔zip/清单多一颗 LICENSE・551→552〕）；③DeskBox 1.6.x 思路级候选（更新器 UX・内存修剪节律・P2-2 进程外隔离触发参照）；④bin\sandbox＋V 系列旧刀目录另案清理（待议）；⑤C 盘清理报备（余量 0.2GB・根治归用户）。

## 一百五十八、片276（续）：「选标签后无法清除且会崩溃」取证定案——0xc000027b mini dump 手工解析＋R2R v16 自研符号化——崩溃＝CoreMessaging/AppWindow 消息 E_FAIL×2（零托管帧）・「无法清除」＝云移位 UX bug（独立）
- 复现结论：七轮 UI 自动化（含真鼠标真取消 chip）零崩溃——「点标签必崩」不成立；「无法清除」复现成立＝独立真 bug：筛选栏出现→标签云下移约 30-35px（376→411）→点偏落空；TagsPage 另缺 TryEnqueue 延迟（对照 SearchPage.xaml.cs:133-147/FolderTreePage.xaml.cs:76-84・坑 #36・未修）。
- 崩溃栈定案（mini dump 手工解析・无 cdb/SOS——python 直解异常流/线程表/栈扫描）：主线程 0x557c：KERNELBASE RaiseFailFastException ← combase ← CoreMessagingXP+0x97de6×2（E_FAIL×2＝stowed×2）← Windowing.Core.dll（AppWindow 消息）← CoreMessagingXP+0x57d10×4（dispatcher 泵）← user32 泵 ← 启动链（XAML・WinUI）← **StarMark.UI.dll+0xad30f＝Program.Main**（自研符号化）← CoreLib ← coreclr/hostfxr——**消息处理段零托管帧零 XAML 控件帧**；时序＝09:42:15 刚关 12 组件窗→09:43:10 崩→指向窗口销毁后 CoreMessaging/WinAppSDK 层状态不一致（环境层）。
- 自研 R2R v16 符号化（r2rmap_276.py・零现成工具）：NI 头→15 节表→MethodDefEntryPoints＝NativeArray（nativeformatreader.h 变长整数＋块位图树）→RUNTIME_FUNCTION[id].BeginAddress＋#~ 表解名——8,262/8,737 方法映射・rf 9,352 条覆盖 [0x9f810,0x1e4543)；×6「0x37fc04 嵌套帧」翻案＝#Blob 流签名指针栈残留（新坑 #1193 栈扫描假帧・#1194 hex 量级误读）。
- 验证：零产品码零测试码・docgates 26/26（落账后）・计数器 **303/302/1 VERDICT OK（开放 P-302）**・全量 7078/7078 维持不重跑。
- 下一刀候选：①P-302 裁决（云移位 UX 修复＋TagsPage 延迟补齐＋崩溃缓解〔退出链/窗口销毁顺序〕是否动产品码——待用户）；②「关主窗退出链」真鼠标复现候选（用户在用机器・待窗口期）；③真机观感（app 重开看标签栏/筛选・随用户）；④v1.0.8 发版（AI 稳健性链已装・发布说明提授权换轨）；⑤C 盘清理报备（余量 0.2GB・根治归用户）。
## 一百五十九、片277：P-302 甲执行刀——「选标签后无法清除」根修（标签页常驻状态条・三态零漂移）＋TagsPage TryEnqueue 延迟补齐＋TagChipDeferralGateTests 三页同款判例——全量 7082/7082 新基线
- 根修（甲①）：TagsPage Row 0 筛选栏 Visibility 折叠＝云移位病根（30-35px・点偏落空）→ 常驻状态条（槽位恒占・MinHeight=36・chips/空态提示同槽切换・EmptyHintText 上移入槽・Invert 转换器照旧）；repro_277.ps1 真鼠标 6/6：select/chip 清除/清除键三态漂移全 0px・chip ✕ 与清除键真清除验证・零崩溃。
- 延迟补齐（甲②）：RemoveFilterChip_Click/ClearFilters_Click → DispatcherQueue.GetForCurrentThread()?.TryEnqueue 延迟（坑 #36 同族・对照 SearchPage/FolderTreePage 同款）＋补 using Microsoft.UI.Dispatching（缺它 CS0176）。
- 新判例：TagChipDeferralGateTests 4 判例（三页同款对照 Theory×3＋状态条形状 Fact×1）。
- 验证：全量 7082/7082 新基线（7078＋4）・docgates 26/26（落账后）・计数器 303/302/1 VERDICT OK（开放 P-302）・新坑 #1195（UIA 真鼠标三坑）。
- 下一刀候选：①P-302 乙（MainWindow 退出链/窗口销毁顺序加固・崩溃缓解——用户已裁决依次＝甲后开乙）；②「关主窗退出链」真鼠标复现（用户在用机器・待窗口期）；③v1.0.8 发版（AI 稳健性链已装・GPL-3.0 换轨已落）。

## 一百六十、片278：P-302 乙执行刀——崩溃缓解（组件窗订阅双路摘除＋主窗退出链泵一拍 150ms）＋ExitChainHardeningGateTests 2 判例——真机关窗冒烟干净退 0・全量 7084/7084 新基线
- 缓解①：WidgetWindow 双关闭路摘 AppWindow 事件订阅——匿名 lambda 升格命名（OnAppWindowVisibilityChanged/OnAppWindowClosing）＋DetachAppWindowEvents 三摘（Changed 两颗＋Closing 一颗）；Shutdown 路与 WidgetWindow_Closed 路都摘到（减订阅幂等安全・半死窗口不再被拆毁消息找到）。
- 缓解②：MainWindow 的 ExitApp 在 ShutdownAllAsync 后、ApplyClipboardHistory 前插 await Task.Delay(150) 泵一拍（XAML 树仍完整时消化队列里的 AppWindow 拆毁消息）；根因在 WinAppSDK 环境层（零托管帧・报告 §663 定案）——产品码只能缓解不能根治。
- 新判例：ExitChainHardeningGateTests 2 判例（双关闭路摘订阅形状＋ExitApp 顺序链）。
- 真机冒烟：smoke_278.ps1（备份真机设置→翻 MinimizeToTray→WM_CLOSE 真关主窗→ExitApp 全链干净退 0・零新 dump→设置原字节还原 fc 比对无差异）；坑 #1196（真机 MinimizeToTray 开着时 ✕＝藏托盘・首跑「进程不退」误判一课）。
- 验证：全量 7084/7084 新基线（7082＋2）・docgates 26/26・计数器 303/303/0 VERDICT OK（P-302 就地翻牌收口）。
- 下一刀候选：①「关主窗退出链」真鼠标复现（用户在用机器・待窗口期・验证缓解效果）；②v1.0.8 发版（AI 稳健性链＋GPL-3.0 换轨＋甲乙修复已齐）。

## 一百六十一、片279：DeskBox v1.6.2 三主题源码级深挖（用户指示续学）——更新器 UX／内存修剪节律／进程外隔离——借鉴文档 v5・零产品码
- 学习口径：用户指示「继续学习 DeskBox」→ v4 候选三主题全学（三路并行源码探读）；上游仍 e7d35931（无新版可追）・v5 增量＝机制与参数层＋StarMark 逐条对照（已等效/不适用/可借鉴候选三分）。
- 主题一（更新器）：DeskBox 定论 24h/失败 2h/冷却 30min・墙钟截止点醒后重算防睡眠漂移・计费网络失败开放只拦静默自动下载・自动下载五条件门・更新日志版本号变化触发＋finally 无条件盖章；StarMark 防睡眠漂移/失败分型/验签已等效或更强（1h 巡查＋24h 墙钟 UTC・网络类失败不算问过・有签名）；真缺口＝更新完成自动弹更新日志（候选头名・高优先・基础件齐备）。
- 主题二（内存）：v5 最重要的分野＝DeskBox 修剪工作集路（SetProcessWorkingSetSize(-1,-1)・页移 standby）vs StarMark 真关窗路（WidgetReclaimPolicy 按类型表态）；StarMark 暂无「窗口不能关但内存要还」场景・维持不引入；参数基线备查（30s 隐藏宽限/20s 跨路去重/episode 二修 5 分钟兜底/80MB floor/240+260MB 双门槛/增长回跳 clamp(baseline×25%, 32-128MB)/内存优先级 Low=2）；四条通用教训＝清理不推进 UI 重布局 Epoch（早年回灌 ~60MB）・遮挡感知收窗・稳态装饰≠瞬态工作・两侧隐藏窗驱逐同族（StarMark 类型表态更精细・维持）。
- 主题三（隔离）：DeskBox 同镜像多角色（--settings/--studio/--mcp）＋Rust 代理（文件对话框进程外・AppHangB1 风险・stdin EOF 看门狗・退出码契约）＋管道三重鉴权（用户 DACL＋中完整性标签＋pid/StartTime 身份门）；P2-2 维持暂缓・触发条件具象化＝StarMark 三处进程内选择器（已吃过提权 E_FAIL 连挂 4 次）出现挂死/AppHang 现场才进程外化；更新器交棒两侧同构互相印证。
- v5 候选清单（供裁决・学习刀不立项）：①更新日志自动弹（高）②自动下载＋计费网络（中）③全屏遮挡感知收窗（低）④选择器进程外化（触发式）。
- 验证：零产品码・全量 7084/7084 维持不重跑（片276 先例）・docgates 26/26（落账后）・计数器 303/303/0 维持。
- 下一刀候选：①v5 候选清单裁决（更新日志自动弹高优先）；②「关主窗退出链」真鼠标复现（用户在用机器・待窗口期）；③v1.0.8 发版（AI 稳健性链＋GPL-3.0 换轨＋甲乙修复已齐）。

## 一百六十二、片280：更新完成自动弹更新说明卡（借鉴文档 v5 候选①头名）——判据三道闸＋正文三路＋finally 盖章＋10s 先于首查・全量 7101 新基线
- 裁决：片279 v5 候选清单头名・用户拍板即执行。九产品档＋四门/测档落码（UpdateService／UpdatePolicy／SettingsStore 两档／UpdateScheduler／App／SettingsPage／SettingsPageViewModel.Updates／UiStrings＋UpdateCheckTests／UpdateNotesWiring／LogOnlyWord／NoticeCard）。
- 机制要点（接手人视角）：判据三道闸（UpdatePolicy.ShouldShowChangelog）＝开关关／上一场没记过（新装存量都不补弹）／同版一律不弹・任一版本号读不懂不猜；正文三路全在 Core（ChangelogAfterUpdateAsync：版本匹配守卫→ReleaseNotes.Clean 非空交 common.rawValue／空退 upd.changelog.noNotes／不匹配没问到退 upd.changelog.fetchMissed＋本机版发布页）・调度只递不重算；每场 finally 盖 LastRunVersion（StampLastRunVersion 值同不写・关开关也盖——关的是「弹」不是「记账」）；本机版本读不懂＝回 null 不盖章；ChangelogCardDelay=10s 早于 FirstProbeDelay 20s（提示卡整仓单窗先到先得・排首查后会被「有新版」顶掉）；开关行在自动检查行后・UiStrings 四键三语（settings.general.showChangelog／upd.changelog.title／noNotes／fetchMissed）。
- 指针腿：真棘轮＝两活档 census 19（census_280.py 复刻 LivingSourcePointerGateTests.FallenPointers・盘上与 HEAD 两遍对跑）；本批 20 颗换号（3 颗新落空＋17 处静默错位・bump_pointers_280.py 先断言 HEAD 旧行内容=盘上新行 20 颗全过才换）・census_225 的四账 148＝历史叙述存量非棘轮（报告族「照旧 ⛔ 删历史证据・⛔ 修」裁决在案）・#1020 冻结叙述不动；换号后 19/19・新落空 0・愈掉 0。
- 事故与仪器课：判例首跑红 1＝RemoteRelease 五位参正文误装 Name 位（期望 common.rawValue 实得 noNotes・自造自收当轮修）；增量 build「0 警」假读数再现——全量重编露 6 颗 xUnit 分析器警＝HEAD 存量（HEAD worktree 现编同款・片144–200 老档）非本批・不另立坑。
- 验证：build 0 错误・docgates 26/26・定向更新族 273/273・全量 **7101/7101 新基线**（7084＋17・正本 bin/WI37C/full_280.txt）・census 19 保平（diffcensus280.txt）・计数器 303/303/0（落账后 304/304/0）。
- 下一刀候选：①片281 全屏遮挡感知收窗（v5 候选③）；②「关主窗退出链」真鼠标复现（待用户机器窗口期）；③v1.0.8 发版（更新说明卡链＋AI 稳健性链＋GPL-3.0 换轨＋甲乙修复已齐）。

## 一百六十三、片281：全屏遮挡感知收窗（v5 候选③）——整屏被盖按隐藏同款 5 分钟宽限收可见组件窗・遮挡结束分帧复原・2s 常转轮询・真机全链验完・全量 7157 新基线
- 裁决：片279 v5 候选③・片280 遗留点名・用户拍板即执行。七产品档＋三测档落码（Core 判据纯函数 DesktopOcclusionPolicy：三规则/桌面壳四类/排除名单超集・WidgetReclaimPolicy.InvisibleFor 两钟 max・UI 互操作 DesktopOcclusionInterop：CLOAKED/自家窗/通知态 3|4/分层 alpha・WidgetManager.Occlusion：轮询/评估/标解/分帧复原・WidgetManager 主档两字段・Lifecycle 八处含三清・WidgetWindow 遮挡钟＋DesktopOcclusionPolicyTests 34 例/DesktopOcclusionWiringGateTests 11 Fact/WidgetReclaimPolicyTests +11 例）。
- 机制要点（接手人视角）：2s 常转轮询（WinEvent 钩不搬——P-302 后不新增原生钩机器）；可见窗遮挡钟与隐藏钟各记各的・巡查取 max・负钟不夹；收窗双分支 persist（隐藏 false〔几何已落盘〕/遮挡 true〔没落过盘必写〕）＋复原册 id→屏 key；遮挡结束只复原「那块屏已露出来」的・另一屏还盖着继续等；三清＝用户整群动作（隐藏整群/开机加载关/退出）压过复原债；前台自家窗/桌面壳＝空集短路；独占全屏/演示 3|4 直接标（不含 BUSY）；遮挡段不引 WidgetReclaimPolicy（判据只在巡查一处问）。
- 仪器课三笔（当轮自造自收）：①Assert.Equal(HashSet, IReadOnlySet) 撞引用相等重载——IReadOnlySet 是更好转换目标・单元素集改 Assert.Equal(单值, Assert.Single(集))；②lambda 体方法（表达式体套 OnUiAsync）的方法体截取用 Span(Between) 前后锚——MethodBody 表达式体分支会在第一颗内层分号截断；③EnumWindows 委托是 (IntPtr, IntPtr) 双参——单参 lambda CS1593 全仓 XamlCompiler 级联红（WMC0001/WMC0010 假象）。
- 深度测试（真机・Debug exe・2026-11-27・用户在场配合）：链②遮挡全绿——检测 ≤2s（12 颗标遮挡计宽限）・5:00 整判（6 收 6 不收・remaining 再排 +3 秒那轮恰好出现）・私有内存 341→185 MB（约 26 MB/颗）・撤遮挡 ≤4s 分帧复原 6 颗・12 颗全回存档位・widgets.json 整轮零漂移（fc 字节同）・托盘退出干净；链①更新说明卡复验（片280 feature）——首见不弹/同版不弹/换版弹卡（档改 1.0.6→+10s 整「已更新到 1.0.7」・版本匹配守卫用真发布说明）/记账不停（1.0.6→1.0.7）；settings 三件套备份/fc/恢复全 SAME（坑 #1196 口径）。
- 验证：build 0 错误・docgates 26/26・定向 8 类 158/158・全量 **7157/7157 新基线**（7101＋56 恰对账：34＋11＋11・正本 bin/WI37C/full_281.txt）・census 19/19 保平（diffcensus281.txt・新落空 1 颗三组换号〔bump_pointers_281.py 锚内容断言全过〕）・计数器 304/304/0（落账后 305/305/0）。
- 下一刀候选：①「关主窗退出链」真鼠标复现（待用户机器窗口期・验证片278 缓解效果）；②v1.0.8 发版（用户裁决暂缓中——遮挡收窗＋更新说明卡链＋AI 稳健性链＋GPL-3.0 换轨＋甲乙修复已齐）；③自动下载＋计费网络（v5 候选②・随发版节奏议）。

## 一百六十四、片281 后续：「关主窗退出链」真鼠标复现 PASS——P-302 全收口（乙缓解真机验证）＋遮挡链野外自证・零码
- 用户拍板「现在就做」：真机 Debug exe（三件套临时翻 MinimizeToTray=false＋WidgetsLoadOnStartup=true・备份/还原 fc SAME）→12 颗组件窗全在场（原始崩溃条件）→真鼠标点 ✕（AttachThreadInput 抢前台＋WindowFromPoint 点位安全门＋GetCursorPos 到位复核）→ExitApp 链 **0.37 秒干净退 code 0**（「退出：开始收尾」→「进程退出」）・零 dump・零 WER・零事件日志错误——乙缓解（双关闭路摘 AppWindow 订阅＋ExitApp 150ms 泵）真机过关；P-302 至此全收口（根因仍在 WinAppSDK 环境层・报告 §663 定案不变）。
- 实证：用户 12 颗组件 widgets.json 逐实例查证全部 Topmost=true（z 序转储 [TOPMOST,TOOL] ×12 一致・非产品 bug）・遮挡链野外自证（本轮回退网格布局・用户前台最大化 Zed 时 1 秒内 12 颗齐标「所在屏被整屏窗口盖住，开始计宽限」）——「z 序不模拟」既定立场在 topmost 组件上同样成立。
- 仪器课三笔：PS `@(a + b - 23, c)` 数组元素含算术不加括号运行期炸「Object[] 不包含 op_Subtraction」（词法 Tokenize 看不出分组・每元素加括号）；委托回调 pipeline 输出被吞二犯（EnumWindows z 序转储全丢——收集进 List 回来再印）；SetCursorPos 越屏静默钳制（点前 GetCursorPos 复核到位否则中止）。
- 复现器械：bin/WI37C/repro_exitchain_281.ps1（gitignored・5 迭代）——三件套字节保真翻设置（BOM 保持）・DWMWA_CAPTION_BUTTON_BOUNDS 关闭键点位・真鼠标注入・全链日志抽查。
- 验证：零产品码零测试码（片276 零码先例）・基线 7157/7157 维持・docgates 26/26（落账后）・计数器 305/305/0 维持（无新 P）。
- 下一刀候选更新：① v1.0.8 发版（用户暂缓中——遮挡收窗＋更新说明卡链＋AI 稳健性链＋GPL-3.0 换轨＋甲乙修复已齐＋退出链真机验证完）；② 自动下载＋计费网络（v5 候选②・随发版节奏议）。

## 一百六十五、片282：DeskBox v1.6.2「把文件放入组件」源码级深挖——借鉴文档 v6・零码
- 用户指示「学习 DeskBox 把文件放入组件・仔细对比」：单主题四路线源码精读（文件盒子整盒导入／待办行附件／剪贴板历史入件／自定义组件投放区）＋StarMark 逐条对照；上游 e7d35931（v1.6.2）无新版本；v5 候选清算先记账（更新说明卡✅片280・遮挡收窗✅片281・自动下载待议・选择器进程外化触发式）。
- 机器层收获（参数全录借鉴文档 v6）：意图引擎三域×五靶×七意图＋修饰键 Drop 时刻重算＋右键选择菜单；虚拟文件物化（FILEGROUPDESCRIPTORW＋FileContents・IStream 先试 HGLOBAL 兜底〔合并 mask 被 DV_E_FORMATETC 拒→浏览器拖放静默无效〕・count 钳制・FL-09 空壳治理）；盘感知暂存预算（−512MB 安全保留/兜 2GB）；MOTW（ZoneId=3＋HostUrl 防安全降级・失败不断导入）；魔数扩展名修复十二格式；入件异常分类学（取消带完成集按部分成功报／SourceCleanup 完成＋警告防重复重试）；格内四行为单一分类（XAML/OLE/壳描述三路共享）；WinUI 路由＋原生 OLE 双路（FileContents 不出现在 DataPackageView・双路共享同一引擎）。
- 对照结论：StarMark 唯一拖放面＝QuickLaunch（只写索引绝不动盘・整批登记＋P-93 回执）；真缺口＝虚拟文件（浏览器拖图内容字节丢弃只留网址・Outlook 附件无面可落）；**待办附件路线与统一条目底子天然契合**（待办已走 items 表：GetBySourceAsync(Local, Todo)/UpsertLocalItemAsync）＝v6 头名候选。
- v6 候选清单（供裁决・不擅自立项）：①待办行文件附件（高・附件挂条目不挂组件・Linked/Copy 双模式・删除只清托管副本）②剪贴板组件拖入面（中）③虚拟文件物化链（中・需原生 OLE 接收口）④修饰键意图语义（低・触发式）⑤文件盒子整盒导入（不立项・§7.1 立场维持）。
- 验证：零产品码・基线 7157/7157 维持・docgates 26/26（落账后）・计数器 305/305/0 维持（无新 P）。
- 下一刀候选：①v6 候选清单供裁决（头名＝待办行文件附件）②v1.0.8 发版（用户暂缓中）③自动下载＋计费网络（随发版节奏议）。

## 一百六十六、片283：v6 候选裁决立项——P-305／P-306／P-307 三颗新立（开放・待实现）
- 用户裁决「能立的就都立」：①待办行文件附件→P-305（高）②剪贴板组件拖入面→P-306（中）③虚拟文件物化链→P-307（中・实现面随前两者落地时议・需原生 OLE 接收口）；④修饰键意图语义维持触发式（触发未 fired）⑤文件盒子整盒导入维持不立项（§7.1）。
- 体例：三颗均无 ✅＝开放条目（计数器「开放→✅ 就地翻牌」生命周期首次整批启用）・无「本批落地」行（⛔ 进 LedgerStatusNarration 现时段射程）・追加段零 `.cs:行号` 指针（LIVING 档口径）。
- 验证：零产品码・基线 7157/7157 维持・docgates 26/26（落账后）・计数器 305→308/308/0 VERDICT OK（marked 305・unmarked 3・状态不一 0）・census 19/19 保平。
- 下一刀候选：P-305 实现刀（头名・待用户点名开工）／P-306（排其后）／P-307（随前两者落地议实现面）／v1.0.8 发版（用户暂缓中）。

## 一百六十七、片284：P-305 待办行文件附件落地收口——行级拖放入件・Linked/Copy 双模式（设置开关）・回形针行内入口・七红全自造自收
- 落法＝六件套：模型（TodoAttachment record＋LocalItemState extra_json・corrupt 容错・空清单删键）／判据（TodoAttachmentPolicy：NeedsForcedCopy 临时/缓存强制 Copy・IsUnder 托管树九脸）／存储（TodoAttachmentStorage：per-item 托管目录・RecycleManagedCopy 走回收站・护栏自带）／开关（SettingsStore.TodoAttachments＋设置页 widgets 页新卡 ToggleSwitch）／入件面（TodoWidget 行根拖放四件套＋回形针按钮＋DropReceipt 槽〔失败优先〕＋现建菜单）／VM（AttachCount・_attachments 字典〔明细不进 record〕・AddDroppedFilesAsync〔Linked 默认〕・RemoveAttachmentAsync〔双清〕）。
- 关键口径：附件挂 items 不挂组件（「统一条目」护城河）・Linked 默认不动用户文件・开关切 Copy・对源侧不报 Move・回执失败优先（Failed>0 先报）・删除护栏在 RecycleManagedCopy 自身（IsUnder 本条目托管目录才动）・行标签代替 Note 键（躲 26 字/700 预算族）・UiStrings 10 新键三语（widget.todo.attach* 8＋settings.widgets.todoAttach* 2）。
- SourceGate 器械课三坑当轮全收：①锚撞——锚须全文唯一（定义＋调用点撞锚→「void 方法名」前缀锚）；②表达式体截断——`=> GuardAsync(async () => { … })` 多行 MethodBody 截在 lambda 首语句（UndoReattaches 同因）→一律 Between 前后锚切；③ScreenWords 续行——多行 StarLog 合成续行无日志头被咬→多段消息必须单行；另 StarLog.Warn 无 2 参重载（Error(msg, ex) 有）。
- 指针腿：全量首跑红 7 之一＝活档指针棘轮 20↔19——设置页插卡平移把 WI-67 片10 那颗 SettingsPage.xaml 旧号顶进空行（#1020 族・旧号早已漂到别处非空行上・本批只是让它现形）→复称尺对拍（HEAD 19/盘上 20・差集恰那颗）→换号重指 ScoreGradeText 绑定真身（现读 1419）→复称 19/19 差集空＝净±0 自造自收；正本 bin/WI37C/diffcensus284.txt（改前对拍 diffcensus284-pre.txt）・尺 census_284.py。
- 验证：build 0/0・全量首跑 7198 红 7→修 7→**7198/7198 全绿新基线**（基线 7157＋新测试 41）・docgates 26/26・census 19/19・计数器 308/308/0 VERDICT OK（P-305 翻牌后 marked 306・unmarked 2）。⛔ push（一事一授权）。
- 下一刀候选：P-306 剪贴板组件拖入面（待用户点名开工）／P-307 虚拟文件物化链（实现面随 P-305/P-306 落地时议・第一个吃它的面〔待办行〕已成形）／v1.0.8 发版（用户暂缓中）。

## 一百六十八、片285：P-306 剪贴板组件拖入面落地收口——文件/文本拖入剪贴板格即记一条历史・ClipboardCapture 两独口（ImportDroppedTextAsync/ImportDroppedFilesAsync）・ClipDropReceipt 一处翻译・四红全自造自收
- 落法＝三件套：入件口（ClipboardWatcher.cs 内 ClipboardCapture 两独口・插在 CaptureAsync 与 CaptureImageAsync 之间・约 +38 行：arg-null throw→ShouldRecord(raw, null, out)→Build(FormatText/FormatFiles)→RecordClipboardAsync(draft, ct, maxEntries)・files 滤空白路径 join("\n") 同门・均返回 Item?）／挂接面（新 WidgetWindow.ClipboardGridDrop.cs〔172 行〕：gate `_kind != WidgetKind.Clipboard || _repo is null` 早退・四件挂 DragEnter 证词/DragOver Copy＋caption/Drop 双口・maxEntries 落库时现读 SettingsStore.LoadClipboardTextMaxEntries()・无定时器无 deferral 照 QuickLaunch 先例・ctor L190 一行挂接）／回执（ClipDropReceipt(bool recorded, LocMessage success) 一处翻译・被拒句只住这・noPaths 复用 widget.drop.receipt.noPaths〔键数 7→6〕）。
- 口径：拖入＝只记历史・⛔ 写系统剪贴板；⛔ 受采集开关/Paused 限制（显式动作）；RecordClipboardAsync 自动广播刷新格；UiStrings 6 新键三语插在 UiStrings.cs:2867（widget.drop.receipt.failed 后）。
- 器械课四笔：①rejected 两支各问＝corpus 计 2 撞单句口径→回执收口一处翻译（ReceiptFor 先例）；②动 Locale 的门必须 [Collection("LocaleGlobal")]——没进＝并行互踩 98 红灾（Locale 是全局可变静态・xUnit 并行域里所有动它的门同 collection 串行）；③RssPlural Tight 正则咬英文 `({0} paths)`——计数句用 label 形（`{0} dropped paths` 收 d 不收 s）；④census B 侧读 HEAD 源＝少一行的对拍面・换号要选 HEAD 态与盘上态都落得住的行号（首尾端点两读都得非空行）。
- 验证：build 0 错误（6 警告全既有测试档）・全量 **7216/7216 全绿新基线**（基线 7198＋新测试 18：ClipboardCaptureTests +5・新 ClipboardDropWiringGateTests 13）・docgates 26/26（正本 bin/WI37C/docgates_285.trx）・census 19/19 保平（正本 diffcensus285.txt・pre 本 diffcensus285-pre.txt・尺 census_285.py・一落零愈→换号重指 HideTemporary 368-377→复称 19/19 差集空）・计数器 308/308/0 VERDICT OK（P-306 翻牌后 marked 307・unmarked 1）。⛔ push（一事一授权）。
- 下一刀候选：P-307 虚拟文件物化链（实现面随落地时议・第二个吃它的面〔剪贴板〕已成形）／v1.0.8 发版（用户暂缓中）。

## 一百六十九、片286：P-307 实现面方案成形（零码・供裁决）——两消费面已成开议・B 案最小原生口推荐・决策点四颗待用户裁决
- 开议依据：P-307 账本「实现面随 P-305/P-306 落地时议」——两消费面已成（P-305 待办行＋P-306 剪贴板）・零码轮只成形方案。
- 方案六段（全录账本 P-307 段）：三面分级接入（待办行第一刀＝唯一有 per-item 托管目录・剪贴板第二刀〔落点随议〕・QuickLaunch 不吃〔只写索引立场〕）／接收口两案（A＝全接管三面门全重写・**B＝最小原生口推荐**：只处理 WinUI 看不见的 FileGroupDescriptorW/FileContents・先 spike 验 HWND 共存〔DeskBox 三千行级 NativeDropTarget 共存法要源码级确认〕）／稳健机器全套（预算 −512MB/64MB 底线/2GB 兜・MOTW ZoneId=3＋HostUrl 失败不断导入・十二格式魔数・count 钳制 4096・空壳治理）／切层三层（Core 判据／Integrations 互操作／UI COM 接收口——WindowInterop.GetHwnd 现成・全仓零 OLE 插座实证）／GPL 红线（互操作声明走 Microsoft 文档公开形状・⛔ 抄参考仓）／排期（spike 随时先行・主刀与发版先后待裁决）。
- 零码轮纪律三笔：账本追加段零 `.cs:行号` 指针（LIVING 档口径）・叙述门射程先证后落（LedgerStatusNarrationGateTests 豁免②＝题行无 ✅ 本尺不碰・开放条目追加安全）・状态行改写不翻牌（方案已成＋决策点四颗待裁决・marked 307 unmarked 1 维持）。
- 验证：零产品码零测试码（片276 先例）・基线 7216/7216 维持不重跑・docgates 26/26（落账后）・计数器 308/308/0 维持・census 19/19 维持（档尾追加不移指针行）。⛔ push（一事一授权）。
- 下一刀候选：用户裁决决策点四颗（①接收口 A/B 案②稳健机器③切层④排期——B 案 spike 零产品码可随时先行）／v1.0.8 发版（用户暂缓中）。

## 一百七十、片287：P-307 B 案 spike 四问定谳（零码沙盒）——①醒②无懒注册③bridge 全链送达④不共存→B 案改「独占 sink＋重派」形
- spike 构成：探针 spike307（WinAppSDK・三 exp 状态机 ExpC 处女态/ExpA wrapper+虚拟拖/ExpB wrapper+真文件拖）＋独立拖源 dragdrv（外进程＝与浏览器拖源同构・自包含 publish 独立目录・光标处 4×4 可见 WS_POPUP capture 窗・10Hz SendInput 摆动・3s 自限）——零产品码沙盒 bin/WI37C/spike307〔gitignored〕・两本日志＝探针 spike307-log.txt＋%TEMP%/spike307-dragdrv.log。
- 四问定谳：①循环醒（QCD 三轮 50/57/48 次・约 16Hz・DoDragDrop 均 hr=0x00040100〔DRAGDROP_S_DROP〕正常返回）②XAML 无懒注册（sawLazyProp=False・全进程窗口静止・ExpC 处女态 XAML enter+1/over+49 照常触发＝走非 RegisterDragDrop 的 fallback 通道・Drop 未触发且 effect=0＝合成拖 artifact 疑点留真浏览器拖 30 秒手动验证）③bridge 座虚拟文件全链送达（ExpA wrapper@bridge DragEnter#1 formats=[FileGroupDescriptorW FileContents CF_UNICODETEXT]・over=56・drop=1・effect=1・top/InputSite 零调用・WindowFromPoint 落点恒 bridge＝唯一座）④不共存（ExpA/B 占座时 XAML enter=+0 全静默＝座互斥・无原 target 可捕获→「捕获→包装→委托」链结构性不成立）。
- B 案改形（决策点①形状更新）：独占 sink＋重派——占 bridge 座自挂 IDropTarget 独占・全格式自处理（FileGroupDescriptorW/FileContents 与 StorageItems/Text 同一条路）・XAML 事件不再可达须由 sink 重派到应用逻辑补偿（产品影响＝占桥后 P-305/P-306 两面的 XAML drop 亦走重派补偿）。
- ole32 拖动循环经验模型：循环只认拖源线程自己队列的输入（WM_TIMER/WM_QUIT/线程定时器/PostThreadMessage 全不 dispatch・ESC 键注入不醒）・醒循环三要件＝capture＋按钮按下＋输入路由到源线程；诊断陷阱三笔：GetQueueStatus/GetCapture 是 per-thread API（读错线程恒 0）・SetCapture 返回值＝前 capture HWND（bool 编组误读）・GetCurrentThreadId 住 kernel32 不住 user32。
- 验证：零产品码零测试码（片286/276 先例）・基线 7216/7216 维持不重跑・账本 P-307 段追加 spike 定谳块（零 `.cs:行号` 指针＝LIVING 档口径・状态行改写不翻牌）・docgates 26/26（落账后）・计数器 308/308/0 维持（marked 307・unmarked 1）・census 19/19 维持（档尾追加不移指针行）。⛔ push（一事一授权）。
- 下一刀候选：用户裁决决策点四颗（①接收口「独占 sink＋重派」形②稳健机器③切层④排期——主刀〔待办行第一刀〕与 v1.0.8 发版先后待议）／真浏览器拖 30 秒手动验证留后续／v1.0.8 发版（用户暂缓中）。

## 一百七十一、片288：P-307 spike 轮10 物化 round-trip＋轮11 真浏览器全链——①真 Chromium 格式集实录②处女态真源 XAML Drop 触发（合成 artifact 收口）③座互斥真源复证④真源 70 字节 PNG 跨进程 IStream 抽取成功・descriptor lindex=−1 定谳
- 轮10（物化链 round-trip）：探针升级＝Native 三 P/Invoke（TYMED_ISTREAM=4・CreateStreamOnHGlobal・ReleaseStgMedium）＋合成源 3 颗静态文件＋IStream FileContents＋lieCount ctor（谎报 7 实 3）＋Extractor（IStream 先试 HGLOBAL 兜底・count 钳制 cap 4096・exp 链四段）；轮10b 全绿：ExpA 3 颗全 via=IStream match=True＋textOk=True＝**跨进程 IStream tymed=0x4 round-trip 成功**・ExpD rawCount=7 fit=3 CLAMPED＝count 钳制实证（决策点②参数）；CS0162 抓 HGLOBAL 泄漏一颗（ReadText 全路径 return 致 ReleaseStgMedium 不可达→result 变量式）；轮10a 外来 #32768 菜单窗抢 capture＝环境干扰非回归。
- 轮11（真浏览器全链・msedge InPrivate 自动拖・ExpE 处女态→ExpF 占座）：真 Chromium 格式集实录（**FileGroupDescriptorW＋FileContents 真出现**＋text-x-moz-url/UniformResourceLocatorW/HTML Format 等 14 格式・hasStorageItems=True＝WinUI 映射 StorageItems）；ExpE XAML enter=+1/over=+10/**drop=+1**（两轮一致）→ExpC 合成拖 drop=+0 定谳**合成 artifact**非通道限制＝「独占 sink＋重派」数据腿成立；座互斥真源复证（ExpF 占座 XAML 全静默・wrapper@bridge drop=1）；真源抽取＝descriptor GlobalSize=596 rawCount=1・file#0 download.png via=IStream read=70（PNG magic）dump 成功。
- descriptor lindex 定谳：CFSTR_FILEDESCRIPTORW canonical lindex=−1——Chromium GetData 严格拒 lindex=0（DV_E_FORMATETC）・QueryGetData 宽松放行→修法 −1 先试 0 兜底・合成源同步双收（EnumFormatEtc 出 −1 范式形）。
- 真窗口自动化经验（五轮迭代・值回票价）：4s 冷启动不够＋首击只激活不进内容（WM_MOUSEACTIVATE 吞 click）→6500ms＋激活预击；探针被 Edge 盖（11b）／被用户 Electron 聊天窗盖（11c・Chrome_RenderWidgetHostHWND 撞类名・后验 pid=ZCode.exe）→探针停 Edge 下方条带＋**测试窗口按序置顶**（用户指示・探针与 Edge 先后 HWND_TOPMOST）＋**路径预检门**（21 点采样・外来窗口 ABORT 不注入）。
- 验证：零产品码零测试码（片287/276 先例）・基线 7216/7216 维持不重跑・账本 P-307 段追加轮10/11 定谳块（零 `.cs:行号` 指针＝LIVING 档口径・状态行改写不翻牌）・docgates 26/26（落账后）・计数器 308/308/0 维持（marked 307・unmarked 1）・census 19/19 维持（档尾追加不移指针行）。⛔ push（一事一授权）。
- 下一刀候选：用户裁决决策点四颗（①接收口「独占 sink＋重派」形②稳健机器〔count 钳制已实证〕③切层④排期——主刀〔待办行第一刀〕与 v1.0.8 发版先后待议）／v1.0.8 发版（用户暂缓中）。

## 一百七十二、片289：P-307 轮12 XAML 路映射定谳（决定性・零产品码沙盒）——WinUI 自动物化虚拟文件为可读 StorageItems＝「独占 sink」形作废・真缺口改 StorageFile 空路径物化・方案修正供裁决
- 实验（轮12・ExpE Drop 真读・deferral＋逐读隔离）：GetStorageItemsAsync count=1・file#0 name=[download.png]・path=[]（空＝无盘上物化・OpenReadAsync 走 FileContents 流）・size=70・first16=[89 50 4E 47…]（PNG magic・与轮11 原生 IStream 抽取逐字节一致＝两路交叉验证同一颗虚拟文件）・GetTextAsync/GetUriAsync 全通（data URI 全文 118 字符）。
- 根前提重估：借鉴文档 v6「FileContents 在 WinUI DataPackageView 根本不出现＝双路并存根因」在 WinUI 3 XAML 对浏览器拖场景证伪——AvailableFormats 直列 FileGroupDescriptorW/FileContents 原名＋StorageItems 映射可读全文；spike 先验证后动刀的价值兑现：避免按错误前提建原生机器。
- 主刀形状修正（供裁决）：①「独占 sink＋重派」形作废——浏览器拖已由 WinUI 映射・P-305 行拖今天就收得到 StorageItems（轮11 原生路实证保留为记录不进主刀）；真缺口＝StorageFile path=[]（P-305/P-306 取 item.Path 得空串＝空路径附件悬空）→物化腿改形「空路径 StorageFile→OpenReadAsync 读内容→落托管树→拿真路径→回 AddDroppedFilesAsync 既有链」；②稳健机器——暂存预算/MOTW/魔数/空壳治理保留・count 钳制作废（不再自解析 descriptor）；③切层——Core 判据＋UI 物化服务・Integrations Win32 层大幅缩水；④排期不变；适用面注记＝Chromium 拖图实证・Outlook 等其他源理论通无实证。
- 验证：零产品码零测试码（片288/287/276 先例）・基线 7216/7216 维持不重跑・账本 P-307 段追加轮12 定谳块（零 `.cs:行号` 指针＝LIVING 档口径・状态行改写不翻牌）・docgates 26/26（落账后）・计数器 308/308/0 维持（marked 307・unmarked 1）・census 19/19 维持（档尾追加不移指针行）。⛔ push（一事一授权）。
- 下一刀候选：用户裁决修正后的主刀形状（①物化入口 OpenReadAsync②稳健机器〔count 钳制作废余保留〕③切层〔Integrations 缩水〕④排期——主刀〔待办行第一刀〕与 v1.0.8 发版先后待议）／v1.0.8 发版（用户暂缓中）。

## 一百七十三、片290：P-307 主刀第一刀（待办行）落地——空路径 StorageFile 物化腿五件套・全量 7256/7256 新基线
- 落法＝五件套：①Core 新 TodoVirtualFilePolicy（ResolveStagingBudgetBytes 预算四级：null→2GB 兜/≤64MB→0 拒/≤512MB→free−64MB/else free−512MB＋TryInferExtension 十二格式魔数〔png/jpg/gif〔87a・89a〕/bmp/ico〔图标・光标〕/tif〔小端・大端〕/webp/avif〔avif・avis〕/heic〔六品牌〕/pdf・未知不瞎猜〕＋BuildZoneIdentifierContent〔ZoneId=3＋HostUrl・剥 CR/LF 防注入〕）；②UI 新 TodoVirtualFileMaterializer（MaterializeAsync 预算一次定盘〔DriveInfo 查 %TEMP% 盘〕・逐文件隔离・整批全灭删空目录＋TryStageAsync：OpenReadAsync→Size 预检拒收→钳预算流抄→头 64 字节截获→缺扩展名魔数补 File.Move→catch 删半截＋DiscardStaged 暂存件用完即清・只删真空目录＋SafeFileNameOf 防路径逃逸/UniquePathIn「 (2)」式后缀）；③TodoAttachmentStorage 新 TryMarkInternetZone（写 path:Zone.Identifier・UTF-8 无 BOM・失败记日志返 false 不断导入）；④VM AddDroppedFilesAsync 加 materializedStaging 可选参（CopyIn 后托管副本标 MOTW＋暂存件清尾）；⑤Row_Drop 分流（非空 Path 直进／空路径 StorageFile 收集→物化→并入 paths＋HashSet 记号→outcome 折算 Offered/Failed 各 +staged.Failed＝沉默失败纪律）。
- 承重选择：物化落点 %TEMP%\StarMark\todo-drops\<guid>\＝躺临时根＝NeedsForcedCopy 自动接管（Copy 入托管树既有链一行不改）；MOTW 标托管副本而非暂存原件（ADS 不随 File.Copy 走）；一集合双职责（MOTW 记号＋清尾依据・不删用户真 temp 文件）；物化失败折 outcome 不连坐；补名失败不弃件；HostUrl 永远写（拖源取不回 URL→通用标记 starmark://drag-drop/virtual）。
- 测面（+40）：TodoVirtualFilePolicyTests 35 例（预算边界 8＋魔数 23＋MOTW 内容 4）＋TodoVirtualFileWiringGateTests 5 门（Row_Drop 分流折算／Materializer 预算钳制与空壳治理／VM MOTW 落托管副本＋清暂存／Storage MOTW 判据在 Core＋参数钉死／DiscardStaged 只删真空目录——测试工程 ⛔ 引用 StarMark.UI＝扫源码接线门 house pattern）。
- 验证：build 0 错误 0 警告（bin/WI37C/build_290.log）・全量 **7256/7256 新基线**（基线 7216＋新测试 40・4m25s・bin/WI37C/full_290.trx）・账本 P-307 段片290 块（零 `.cs:行号` 指针＝LIVING 档口径・状态行改写不翻牌）・docgates 26/26（落账后）・计数器 308/308/0 维持（marked 307・unmarked 1）・census 19/19 差集空（bin/WI37C/diffcensus290.txt）。⛔ push（一事一授权）。
- 下一刀候选：第二刀（剪贴板・物化落点〔新托管根形〕随刀议）待用户点名／v1.0.8 发版（用户暂缓中）。

## 一百七十四、片291：P-307 主刀第二刀（剪贴板）落地——方案丙两腿（甲图片直进图片桶＋乙非图片物化 clip-drops）・全量 7330/7330 新基线・P-307 就地翻牌结案
- 落法：甲＝ClipboardImageStore 新 TryReadBytesAsPngAsync（共用核心：PNG 透传・其余 WinRT 转码・超 MaxImageBytes 拒・复用 clip.img.overCap・pngStillBad 兜底；路径侧保留 stat 预检＋MissingFileClause 锚）＋ClipboardCapture 新 ImportDroppedImageAsync（null png 抛 ArgumentNullException→ShouldRecordImage→BuildImageSourceId→共享尾段；甲被门拒〔尺寸/超限〕→落乙当普通文件记不弃件）＋共享尾段 WriteImageEntryAsync（建条→落库→MainExists 早退→缩略图→写对・logOrigin 采集传 frame.Container／拖入传原始名〔空则「拖入图片」〕）；乙＝Abstractions 新 ClipDropAssets（FolderName="clip-drops"・HashPrefixChars=12・MaxOriginalNameChars=80・MaxFileNameChars=120・HashOf＝SHA256 前 6 字节小写 hex・SanitizeOriginalName・FileNameOf/TempNameOf〔+.tmp〕/IsSafeFileName/FullPathOf 不安全→null）＋Integrations 新 ClipboardDropFileStore（TryWriteAsync 先 .tmp 再 Move・同内容同原始名幂等不重写・TryDelete 幂等・不安全名拒删）＋ClipboardEntry 认腿（DropFileNamesOf 防御解析/WithDropFilesOf 空→移除键/Write 第 9 参并集去重旧先新后/MergeForReplay 传 DropFileNamesOf(draft.ExtraJson)）＋ItemRepository.Local.cs 删除链（TryDeleteClipFiles 删认领件・ClipDropClaimClause・轮转三元读＋无条件删・Clear 两次收认领件）＋UI 分流（Drop 按 Path 空否分 realPaths/virtualFiles・ImportVirtualFilesAsync 预算沿用第一刀 TodoVirtualFilePolicy/声明体积预检/读帽断流/魔数嗅探→甲或乙・物化件与真实路径同一行真实在前・ComposeDropReceipt 没记成先说图片其次路径最后每行各自键・行没落上 TryDelete 当场收回认领件・MOTW 尽力标物化件失败只记日志不断拖）。
- 文案：UiStrings 两新键三语（widget.clipdrop.receipt.images/virtualFailed）＋clip.img.pngStillBad 接线（键行已备・宿主侧用点 10→11）。
- 承重：乙确定性名＝<内容哈希前 12 位>_<洗过的原始名>——幂等前提＝同内容且同原始名（多认领混拖边界已知接受）；取消抛 TaskCanceledException 不混 failed 计数（用户分得清「取消」与「没记成」）。
- 测面（+74）：ClipDropAssetsTests 36＋ClipboardDropFileStoreTests 7＋ClipboardEntryTests +11＋ClipboardCaptureTests +3＋ClipboardImageCaptureTests +4＋ClipboardCopyImageTests +4＋ClipboardAssetDeletionTests +4＋ClipboardDropWiringGateTests +5。
- 验证：build 0 错误 0 警告（bin/WI37C/build_291b.log）・全量 **7330/7330 新基线**（基线 7256＋新测试 74・4m31s・bin/WI37C/full_291.trx）・账本 P-307 段片291 块＋就地翻牌（预写「落地后就地翻牌结案」兑现・marked 308・unmarked 0）・docgates 26/26（落账后）・census 只 A 0 颗・只 B 1 颗（账本两颗漂移指针换号重指真身：旧号 606→681・61/92→62/93・同段 503→577）・顺手清 6 条历史 xUnit 分析器警告（BoardBackupChainGateTests/SyncTriStateGateTests/SettingsTabHighlightGateTests・语义不变）。⛔ push（一事一授权）。
- 下一刀候选：clip-drops 乙遗留四件（启动对账/孤儿统计/占用页/备份恢复・已拍板文档化不实现・待点名才动）／v1.0.8 发版（用户暂缓中）。

## 一百七十五、片292：P-307 乙遗留四件（clip-drops）补齐——照 clip-images house pattern 配齐启动对账/孤儿统计/占用页/备份恢复・四分叉全「甲」・全量 7379/7379 新基线
- 落法：①启动对账＝ClipDropAssets 增 DropFootprint/Summarize（.tmp 临时件件数与字节分开交）＋Integrations 新 ClipboardDropAudit（RunAsync：盘上 clip-drops 对历史认领名册・孤儿只记日志不动文件）＋ItemRepository 新 GetClipboardDropClaimsAsync（纯读不写库・IItemRepository 接口同步立）＋App 启动拍两族一前一后各自失败各自兜；②孤儿统计＝ClipboardDropAudit.ScanAsync 供占用页（RunAsync 对账・ScanAsync 统计同款分工）；③占用页＝分叉二甲同卡加行：VM 新 ClipboardDropUsage（占用/路径/孤儿三段一起交・drop.usage.line 收）＋「重新统计」「清理孤儿」两钮与图片行共用（任何一族有孤儿或临时件按钮就能按・CleanupConfirmBody 工厂双族复用）；④备份恢复＝BackupContainer drops/ 段（WriteAsync 六元组加 Drops/DropBytes・DropPrefix・ExtractDropsAsync 单件上限 MaxDropEntryBytes）＋BackupEnvelope drops 段＋BackupService carries 三族并・dropNote 三态（包带 drops→dropCarried・.json 载体→dropManifestOnly・.zip 打不开或无 sourcePath→silent）・restoredMerge/Replace 第 5 槽 5 实参＋SettingsPage.Backup exportedWith 第 7 槽（drops 臂）・carriesDrops 问键嵌套段。
- 四分叉全「甲」：①对账纯读不写库；②占用页同卡加行共用两钮；③备份开关复用 BackupClipboardImagesEnabled（includeImages/includeImagesNote 措辞三列改「附件」口径）；④恢复单条上限 2GB＝TodoVirtualFilePolicy.FallbackBudgetBytes 同出处同量纲。
- 文案：UiStrings 19 新键三语（drop.usage.* 占用行族＋settings.data.backup drops 段族）＋includeImages/includeImagesNote 改词两颗。
- 测面（+49）：新 ClipboardDropReconcileTests 15＋新 ClipboardDropOrphanCleanupTests 12＋新 ClipboardDropBackupAttachmentTests 11＋新 ClipboardDropWordGateTests 11（两节词门）；既有门改针八处——BoardBackupChainGateTests・BackupWordGateTests・SettingsDataWordGateTests・ClipboardCleanupBodyWordGateTests・I18nContractTests・ClipboardBackupAttachmentGateTests・ClipboardImageSettingsGateTests・行为档 drops 档＝Arm 第 4 槽。
- 验证：build 0 错误 0 警告（bin/WI37C）・全量 **7379/7379 全绿新基线**（基线 7330＋新测试 49・bin/WI37C/full_292.trx）・账本 P-307 段片292 块（零 `.cs:行号` 指针＝LIVING 档口径）・docgates 26/26（bin/WI37C/docgates_292.trx）・census 只 A 0 颗・只 B 0 颗・计数器 308/308/0 VERDICT OK。⛔ push（一事一授权）。
- 下一刀候选：无点名候选／v1.0.8 发版（用户暂缓中）。

## 一百七十六、片293：发版 v1.0.8——抬号＋发布说明＋打包四颗＋GitHub Release 公开・三账「暂不发版」口径补记刷新
- 发版链（先例＝片272・v1.0.7）：①抬号＝Directory.Build.props（版本唯一出处）1.0.7→1.0.8＋发布说明 docs/发布说明/v1.0.8.md（照 v1.0.7 模板・v1.0.7..HEAD 22 提交主角清单：三拖放＋组件治理＋更新说明卡＋GPL 换轨＋已知边界段）＝commit 9788738（消息照 34a23a2 先例「版本号 1.0.8 ＋ 发布说明…」）；②验证全套＝build 0/0・全量 7379/7379（bin/WI37C/full_293.trx）・docgates 26/26・census 只 A/只 B 0 颗・计数器 308/308/0 OK；③tag v1.0.8→push main（4780a1b..9788738）＋tag 同上远端；④打包＝release-package.ps1 产四颗（zip 82,641,274＋update-manifest.json 102,960〔552 颗文件〕＋sig 71〔ECDSA-P256-SHA256〕＋setup 59,006,099）——踩坑一处：PATH 裸 dotnet＝SDK 9.0.317 不认 net10（NETSDK1045）・前置 %LOCALAPPDATA%\Microsoft\dotnet（SDK 10）重跑即通；⑤发布＝publish-release.ps1 -Tag v1.0.8（草稿→四颗上传→API 读回对账 sha256→才公开・正文远端逐字一致不发 PATCH）＝https://github.com/AH23333/StarMarkDesktop/releases/tag/v1.0.8——装机的下一发检查即可见・更新装完自动弹更新说明卡（片280 能力首实战）。
- 补记（本片主职）：账本 P-307 状态行「暂不发版」刷新为已发口径＋P-307 段加片293 补记 bullet；P-30x 各片日志块里六处「暂不发版（用户裁决・v1.0.8 压后）」是各片当时快照・按 append-only 家法不逐条改史（以状态行为准）；本档片292「下一刀候选」由本片接管。
- 验证：docgates 26/26（落账后）・census 只 A 0 颗・只 B 0 颗・计数器 308/308/0 VERDICT OK（无新 P・无翻牌）。⛔ push（一事一授权）。
- 下一刀候选：无点名候选（GitHub star 项目管理新方向发散中・待用户圈选）／DeskBox 余项两颗（更新自动下载待议・选择器进程外化触发式）。

## 一百七十七、片294：GitHub star 项目管理特色方向总谱立账（P-308 新立）——两轮发散合并成谱甲~癸十组 23 向・待圈选
- 缘起：用户裁定「你的所有方案都很好，都记下，再多想想还能不能有更多」——首轮 13 向（甲~丁・上轮对话）＋补轮 10 向（戊~癸・本片）合并成谱＝账本新立 P-308（开放・待圈选点名后逐项另立执行刀）。
- 补轮新向（戊~癸・10 向）：⑭供应链/安全告警（repo 接管/license 变化/安全公告）⑮star 卫生体检（fork 链归并/功能重叠/一键清理报告）⑯star 习惯统计/时间线（语言分布/topic 词云/月度曲线・本地 SQLite 现成）⑰开工链（一键 clone＋本地目录关联/打开 VS Code/GitHub Desktop）⑱桌面组件化 star 流（今日 star 摘要/release 提醒/研究队列进度组件——组件生态独有差异化）⑲每周 digest 周报（本地生成 markdown）⑳相似项目发现（topic/语义相似）㉑自然语言检索（「那个 Rust 终端模拟器」・P-257 同源）㉒浏览器插件（GitHub 页面反向上行・远期）㉓多账号/组织 star 聚合（远期）。
- 优先级判断（非裁决）：①死链巡检＞④自动标签＞⑦研究队列；⑱组件化 star 流＝DeskBox 类工具没有的差异化底牌。
- 验证：docgates 26/26（落账后）・census 只 A 0 颗・只 B 0 颗・计数器 309/309/0 VERDICT OK（P-308 新立一颗・无翻牌）。⛔ push（一事一授权）。
- 下一刀候选：P-308 待用户圈选点名（圈中后另立执行刀）／两笔未推提交（e4d4193＋本片）待 push 授权。

## 一百七十八、片295：P-308 总谱三补轮——24/25 两颗入谱立子组＋丑寅卯三组 11 向续谱＋横切注记＝甲~卯十四组 36 向
- 缘起：用户裁定「都可以，都记入，继续想」——上轮谱外候选 ㉔ 规则引擎/㉕ Ctrl+K 命令面板入谱立子组（自动化与操作底座）；续发散再添三组：丑·条目纵深 7 向（㉖ 离线快照资料馆〔404 也不怕〕㉗ 摘抄关联〔剪贴板/画板联动〕㉘ issue/PR/gist/discussion 收藏〔GitHub 自身 repo 级 star 有・issue 级收藏无＝真缺口〕㉙ 版本锚定笔记㉚ 生命周期状态机〔全新→研究过/在用/归档/放弃〕㉛ 对比研究〔选型场景・与⑮体检联动〕㉜ AI 摘要/问答〔P-257 同源〕）＋寅·数据主权与多端 3 向（㉝ 交换格式㉞ unstar 软删除〔本地留「曾 star」・笔记不丢〕㉟ 私有仓同步后端〔用户自己的 GitHub 私有仓做同步通道・零服务器多端〕）＋卯·发现增量 1 向（㊱ topic 雷达〔trending 过滤〕）＋横切注记（GitHub API 限额治理：token 5000 次/时预算调度・甲/己/卯组共同前置・错峰＋缓存＋ETag）。
- 亮点判断：㉘ issue 收藏＝GitHub 产品自身缺口的真痛点・㉟ 私有仓同步＝零服务器多端数据主权・㉔ 规则引擎＝把巡检/提醒/待办串成自动链的串场核心。
- 验证：docgates 26/26（落账后）・census 只 A 0 颗・只 B 0 颗・计数器 309/309/0 VERDICT OK（无新 P・谱内 append・头行计数随改 23→36）。⛔ push（一事一授权）。
- 下一刀候选：P-308 待用户圈选点名（36 向菜单已齐・建议先圈小刀先走）／三笔未推提交（e4d4193＋bb34431＋本片）待 push 授权。

## 一百七十九、片296：P-308 排序裁决落账——排序权下放（用户授权「按你认为对当前项目价值最大的进行排序，然后依次开发」）＝十强开发序定谳＋依次开发开闸
- 十强开发序：①死链/改名/归档巡检（flagship・强迫元数据落库解锁 ④②③⑤⑮⑯ 级联・sync＋活动流基建现成——按 repo id 匹配抓改名・缺列分型死链/archived）＞㉕Ctrl+K 命令面板＞④自动标签＞⑦研究队列＞③变化提醒＞②活跃度画像＞⑯习惯统计＞㉘issue 收藏＞⑮卫生体检＞㉔规则引擎；十强后分层＝主权基础→检索纵深→资料化→增量发现→组件化星流→多端→开工链→互通→安全告警→远期（正本＝账本 P-308 排序裁决段）。
- 裁决口径：横切注记（API 限额治理）随①首刀起步逐片长；每个方向动工时另立 P 项（照 P-305/306/307 先例）——①的立项刀即 P-309。
- 验证：docgates 26/26（落账后）・census 只 A 0 颗・只 B 0 颗・计数器 309/309/0 VERDICT OK（无新 P・P-308 内 append）。⛔ push（一事一授权）。
- 下一刀候选：P-309 立项（①死链/改名/归档巡检第一刀——元数据落库＋repo id 匹配改名跟随＋缺列分型＋archived 标记＋活动流入账）／四笔未推提交（e4d4193＋bb34431＋cfb68d2＋本片）待 push 授权。

## 一百八十、片297：P-309 立项第一刀——GitHub Star 死链/改名/归档巡检引擎（分型落库・不出界面）
- 引擎全链（P-308 十强之首①动工・正本＝账本 P-309）：StarHealth 五档枚举（Unknown/Alive/Archived/Unstarred/Dead・数值即落库值）＋items.health v8 迁移列（双轨：Schema.sql 出生＋MigrateV8 补旧库・ColumnExists 守卫・CurrentVersion=8）；探针按 repo id（GET /repositories/{id}・改名免疫——旧名探 404 会把改名误判死；200 带回当前全名＝改名侦测真值腿・第一刀只记日志）；在册行零探针本地分型（归档位每轮 sync 被 upsert 刷进 extra_json・现读现判 Alive/Archived）；失联行探针分型 200=Unstarred・404=Dead・Unavailable（403/429/5xx/断网/超时）不认领保留旧值下轮再探；探针预算 50/轮（API 限额治理第一颗闸）・Unstarred/Dead 终态不重探；items.health 唯一写入者＝StarHealthAuditor（SetStarHealthBatchAsync・id+(source,type) SQL 自卫・一批一事务）；挂线＝SyncCompleted＋启动延迟 30 秒一发・未配 Token 一颗不探・重入=跳过；#51 收束不变（巡检走 health 列不走活动流）。
- 新测试 26 例：StarHealthAuditTests 15（判据矩阵・在册零探针分型・探针三态・预算封顶跨轮补・重入跳过・读写面作用域自卫）＋GitHubClientTests 探针段 9（200 带全名/404/403・429・5xx 归 Unavailable・未配 Token 与非法 id 不发请求・网络层异常上抛归巡检收编）＋MigrationRunnerTests v8 段 2（旧库补列・新库双轨）。
- 两颗形状门随 v8 推进：StaleBookmarkGateTests 的 CurrentVersion 钉子 7→8、SyncWriteTxnGateTests 的 BeginImmediate 计数 21→22（巡检批写也是写事务）。
- 验证：build 0 警告 0 错误・全量 7405/7405（新基线＝7379＋26）・full_297.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗・计数器 310/310/2 VERDICT OK（P-309 新立・unmarked 2＝P-308+P-309 均开放）。⛔ push（一事一授权）。
- 下一刀候选：片298＝①的界面出面（health 徽标/过滤卡/统计・改名侦测浮界面・Dead/Unstarred 批量处置入口）／五笔未推提交（e4d4193＋bb34431＋cfb68d2＋36d2a3b＋本片）待 push 授权。

## 一百八十一、片298：P-309 第二刀——巡检界面出面（徽标/tooltip/设置页读数卡/探针确证一键清）
- 读链贯通：ItemRepository 六处读面＋Search 一处补列（`i.stale` 后补 `i.health`）・MapItem 末位防御式读（没带 health 的 SELECT〔快照/本机/备份〕自动落 Unknown）・Item.Health 模型位（Stale 后）・SearchResultsMinimalDiffGateTests 字段名单＋Health。
- 巡检徽标（ItemCard 标题行 📌 后那枚 chip・x:Bind 三属性）：三档分型签 card.health.archived/unstarred/dead（说得出事的三档才出面・Alive/Unknown 零负担）＋归档档 tooltip card.tip.healthArchived；失联两档 tooltip 由 StaleTip 分型化承担（card.tip.staleUnstarred/staleDead・默认臂仍 card.tip.stale・书签族永远落默认臂）；SameDisplayContent 判等清单带 Health（位变＝换卡重渲染）。
- 设置页「GitHub Star 巡检」卡（SettingsPageViewModel.StarHealth 新分部档）：四桶读数（GetStarHealthCountsAsync・SUM CASE・枚举值全经参数⛔ SQL 字面量）＋探针确证一键清（DeleteProbedStaleStarsAsync・BeginImmediate・DELETE 卫 source+type+stale+health IN (Unstarred,Dead)・removed>0 才 Notify・「待探明」不掺＝成因没探清就删是把「说不清」当「没问题」）；说明行可见性（HasStarHealthNotice）与按钮可见性（HasProbedStaleStars）刻意分离（StaleBookmarks 同一教训）；数失败复用 settings.extend.staleCountFailed（同一句话同一语义⛔ 分家）；构造里 fire-and-forget RefreshStarHealthAsync 挂进页（读数失败不挡页面出来）。
- 新测试 9 例：StarHealthUiGateTests 6（词门・范式＝ClipboardDropWordGateTests・含「CountFailed ⛔ 另立」反向钉）＋StarHealthAuditTests 追加 3（计数四桶/一键清只动探针确证行/读链带 health）；门随刀推进：BeginImmediate 计数 22→23（一键清也是写事务）・StaleBookmarkGateTests 补 health 列钉（六处读面＋Search＋MapItem 末位）・该门 card.tip.stale 钉子改钉 switch 默认臂（分型化后 Locale.T 包住整个 switch）。
- 验证：build 0 警告 0 错误・全量 7414/7414（新基线＝7405＋9）・full_298b.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗・计数器 310/310/2 VERDICT OK；账本那颗 UiStrings 行号指针换逐字锚（本刀加 10 键把它顶成空行・census 回 19）。⛔ push（一事一授权）。
- 下一刀候选：改名侦测浮界面／health 过滤卡（全局工具栏五源按钮只对 star 有意义・挂哪待议）／Dead/Unstarred 批量处置软删除挂接（㉞）／（横切）限额治理错峰与缓存；六笔未推提交（e4d4193＋bb34431＋cfb68d2＋36d2a3b＋7f9a255＋本片）待 push 授权。

## 一百八十二、片299：P-310 立项第一刀——㉕ Ctrl+K 命令面板（十强第二位・用户裁「依次」转场・11 命令直达）
- 设计裁决六件（正本＝账本 P-310）：纯命令面板（⛔ 掺条目搜索——搜索框常驻一格之遥）；窗口内 Ctrl+K（KeyboardAccelerator 挂 RootGrid・⛔ 全局热键抢系统组合）；主窗内浮层（RowSpan 6・透明遮罩点击关・⛔ 独立窗口）；命令名全复用现有键（nav.* 八颗＋tray.settings＋top.sync＋top.themeLabel・面板自身只添 palette.placeholder/empty/hint 三键）；注册表纯数据（CommandPaletteCommands 唯一出处）＋执行器唯一 switch（RunPaletteCommand 住 MainWindow.CommandPalette 分部・全部交回已有路由 NavigateTo/OpenSettingsPage/DoSyncAsync/CycleTheme）；热榜/RSS 命令可见性跟 NavItem 同进退（P-54 口径）；主题循环抽 CycleTheme() 单一出处（ThemeButton_Click 转发）。
- 新档三件：CommandPaletteCommands.cs（命令清单・UI 根目录）＋MainWindow.CommandPalette.cs（开关/过滤/执行分部）＋tests 侧 CommandPaletteGateTests.cs；改 MainWindow.xaml（加速键＋浮层）・MainWindow.Theme.cs（CycleTheme 抽取）・UiStrings.cs（3 新键）・I18nWiringGateTests（主窗键数门 26→28 正文・2→3 占位・带批注）。
- 验证：build 0 警告 0 错误・全量 7421/7421（新基线＝7414＋7）・full_299b.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗・计数器 311/311/3 VERDICT OK（P-310 新立）；账本那颗 MainWindow.xaml 行号指针换逐字锚（浮层顶漂・census 回 19）。⛔ push（一事一授权）。
- 下一刀候选：命令可配置化（设置热键栏那族）／命令集扩充（快照/备份/画板/组件入口）／最近使用排序／模糊匹配；七笔未推提交（e4d4193＋bb34431＋cfb68d2＋36d2a3b＋7f9a255＋a94cd59＋本片）待 push 授权。

## 一百八十三、片300：P-311 立项第一刀——④自动标签：GitHub star 本地启发式打标引擎（十强第三位・零标签作用域・无活动批量写）
- 设计裁决（正本＝账本 P-311）：判据纯函数 TagsOf（主语言一颗 Trim 小写・官方 topics 前 5 颗・撞名去重・判不出回空表——数据全来自 extra_json 官方元信息经 GitHubStarExtra.TryRead 唯一入口，零 API 零猜测不等 P-257 额度・✅P-210 标签词英文小写）；只动零标签条目（GetUntaggedAsync SQL 下推——零标签＝未整理动不越界・整理过永不再碰不与用户品味比大小・天然幂等；tombstone 等界面刀）；写半边单独开门 ApplyAutoTagsAsync（TagItemsAsync 无活动变体・核心参数化 logActivity・活动口径是调用方身份非选项签名说死・#51 几千笔修改会刷穿 500 条活动环形缓冲）；触发同巡检器（SyncCompleted＋启动延迟 30 秒一发・重入＝跳过闸 SemaphoreSlim Wait(0)）；本刀不出界面不出开关（同 P-309 第一刀先例・MaxCandidatesPerRun 5000 渐进）。
- 新档两件：StarAutoTagger.cs（Core.Sync・判据纯函数直测）＋tests 侧 StarAutoTaggerTests.cs；改 IItemRepository.cs（ApplyAutoTagsAsync 声明）・ItemRepository.Tags.cs（核心 logActivity 参数化・两既有包装传 true 语义不变・新面传 false）・App.xaml.cs（DI＋3.2e 双触发挂线）。
- 验证：build 0 警告 0 错误・新测 12/12・全量 **7433/7433（新基线＝7421＋12）**・full_300.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 312/312/4 VERDICT OK（P-311 新立）。⛔ push（一事一授权）。
- 下一刀候选：设置开关＋tombstone（删自动标不再打回）＋打标来源说明卡／ItemCard 自动标徽标／description 关键词启发式／GLM 语义分类接升级（P-257 额度恢复后走 AiClassifyService 预览确认闸门）；八笔未推提交（前七笔＋本片）待 push 授权。

## 一百八十四、片301：P-311 第二刀——④自动标签：墓碑表（v9）＋设置页开关（缺省开・打开补跑）
- 设计裁决（正本＝账本 P-311 第二刀块）：墓碑＝独立表 auto_tag_tombstones（Schema v9・建表非加列——同步 upsert 不碰・items 列清单不动・删除残留无害）语义「自动打过＋又清空→不再打回」；墓碑记在 ApplyAutoTagsAsync 核心事务内（markAutoTagged 第 4 参・三包装分流：手动 true/false、引擎 false/true——拆事务外有「标签挂了墓碑没记」窗口）；墓碑只减引擎候选（浏览页待整理照常・手动整理不受影响・GetAutoTagTombstonesAsync 读面只在引擎侧）；开关缺省＝开（引擎在开关前就自跑・加开关为关掉非改行为・口径同 AutoBackupEnabled・读法 != false 刻意与 AiInstant 的 == true 相反）；打开当场补跑一发（关掉不发・已打标签是数据非开关状态・App.Services 取引擎 fire-and-forget）＋回灌 suppress 闸（进设置页≠表态）；说明行按片298 先例刻意不要（70 字长句被说明门双拦〔逐条 26・总账 720>700〕后按纪律删——标题＋开关已表意・UiGate 钉 DoesNotContain 不许长回）。
- 新档两件：SettingsPageViewModel.AutoTag.cs（开关 ObservableProperty＋suppress＋补跑）＋tests 侧 StarAutoTagUiGateTests.cs（5 例：词面/XAML＋无说明行钉/存取缺省开/suppress 闸/双触发 Count==2）；改 Schema.sql（墓碑表）・MigrationRunner.cs（v9・CurrentVersion 9）・ItemRepository.Tags.cs（markAutoTagged＋步骤⑤½ 同事务墓碑＋读面）・IItemRepository.cs・StarAutoTagger.cs（候选墓碑减法）・SettingsStore(.Ai).cs（AutoTagEnabled 缺省开）・SettingsPageViewModel.cs（回灌三行）・SettingsPage.xaml（Extend 栏卡）・UiStrings.cs（1 键三语）・App.xaml.cs（双触发过开关）・StarAutoTaggerTests（+3 墓碑例）・MigrationRunnerTests（+2 v9 例）・StaleBookmarkGateTests（钉子 8→9）・LogOnlyWordGateTests（名册 74→75・Safe 档 39→40）。
- 验证：build 0 警告 0 错误・新测 10/10（含定向 44/44＋修复轮 65/65）・全量 **7443/7443（新基线＝7433＋10）**・full_301.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平・中途账本 BackupRow 表 2 颗行号指针被回灌 +5 行顶落空当场换锚回平）・计数器 312/312/4 不变（P-311 不新立）。⛔ push（一事一授权）。
- 下一刀：按 P-309「两刀收完整即转场」先例转场十强第四位⑦研究队列（P-312 立项・引擎刀先行）；九笔未推提交（前八笔＋本片）待 push 授权。

## 一百八十五、片302：P-312 立项第一刀——⑦研究队列：repo 一键变「研究」待办引擎（十强第四位・虚拟实例隔离・入队幂等以未完成为界）
- 设计裁决（正本＝账本 P-312）：队列不是新表——研究待办＝统一条目模型 Todo（source=local）＋extra_json.research 研究链（指回 star 条目 id），「队列在不在」由链定义（待办组件那套完成态/颜色/截止/附件天然可用＝「附件链刚全通正好接上」）；虚拟实例 research（source_id 编码 research|localId・不混进任何桌面组件列表・将来队列视图/进度组件按同一实例名取）；入队幂等以「未完成」为界（IsQueued 只数未完成——完成＝研究过了可再入队开新一轮・重复入队 null 零新增零活动）；入口只有 star（非 GitHubStar 一律 null・判据在签名收口处说死）；star 的 Uri/Description 原样带上（打开就是去 GitHub 看・数据不丢）＋活动记 ItemAdd（#51 绿的一笔・UpsertLocalItemAsync 同事务）；读面 json_extract SQL 下推（ExtraJsonGuard.Safe 护坏 JSON・含已完成・created_at 倒排）＋标题词 widget.todo.researchTitleFmt 三语只走表（✅P-210）。
- 新档三件：ResearchQueueService.cs（Core.Widgets）＋ItemRepository.Research.cs（Data 分部）＋tests 侧 ResearchQueueTests.cs；改 LocalItemState.cs（research 键读写/删键清除/corrupt 容错）・IItemRepository.cs（读面声明）・UiStrings.cs（1 键三语）・App.xaml.cs（DI 注册）。
- 验证：build 0 警告 0 错误・新测 15/15（判据 5＋键 3＋真库 5＋词面 2）・全量 **7458/7458（新基线＝7443＋15）**・full_302.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 313/313/5 VERDICT OK（P-312 新立）。⛔ push（一事一授权）。
- 下一刀候选：界面刀＝star 卡「加入研究队列」按钮＋已在队列态＋研究队列视图；十强第五位③变化提醒（P-309 巡检数据自然延伸）排后。十笔未推提交（前九笔＋本片）待 push 授权。

## 一百八十六、片303：P-312 第二刀——⑦研究队列：star 卡「加入研究队列」入口＋全局通知栏回执
- 设计裁决（正本＝账本 P-312 第二刀块）：判据 CanEnqueueResearch（Id>0 且 GitHubStar 且非启动器模式——虚拟行〔热榜候选 Id=0〕与启动器模式不写主库，入队会把没落库的候选当 star 研究一遍）；入口挂 ItemCard ContextFlyout Tags 项后（key card.menu.toResearch・Click 转 ItemResearchActions・Visibility 绑判据走 BoolToVis——热榜/搜索/文件夹等所有复用 star 卡的页面一次全通）；动作层护栏再问一次判据（入口将来多一条——快捷键/命令面板——判据不许少一道）→ GetByIdAsync 取真 star（null/非 GitHubStar 安静退出＝刚被同步删掉的行）→ 服务入队（幂等在服务层・重复返 null）；回执落点＝主窗全局通知栏 SyncInfoBar（star 卡跨页面复用，回执挂任何一页都会「在别的页点了看不见」・全局那行唯一永远可见）——MainWindow.Status.cs 新公开薄包装 ShowResearchNotice(Severity, LocMessage, int)（内容照旧走 ShowInfoBar「键＋实参进注册项」纪律・不另开第二条路）；回执三态：成了 Success「已加入研究队列：{repo}」／已在队列 Informational「已在研究队列中：{repo}」／异常 Warning「加入研究队列失败」（StarLog.Error 记底）。
- 新档两件：ItemResearchActions.cs（UI.Helpers・照 TrendingItemActions 式样）＋tests 侧 ItemResearchUiGateTests.cs（5 例：词面三语含占位/XAML 接线＋抹注释后无屏幕字面量/handler 只转发/判据逐字/动作链三环＋回执三键有人问＋护栏再问/主窗公开入口薄包装逐字）；改 ItemCard.xaml（菜单项）・ItemCard.xaml.cs（handler）・ItemCardViewModel.cs（判据属性）・MainWindow.Status.cs（公开薄包装）・UiStrings.cs（4 键三语——入口 1＋回执 3）。
- 验证：build 0 错误（首轮 ItemResearchActions 缺 DI using 一发修复）・新测 5/5（首轮 2 例断言口径修：XAML 前缀是 local: 非 i18n:・入口键由卡面消费非 Action 消费）・全量 **7463/7463（新基线＝7458＋5）**・full303.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 313/313/5 不变（P-312 不新立）。⛔ push（一事一授权）。
- 下一刀候选：已在队列态点亮（读面 GetResearchTodosAsync 已备・入口刀未接）／研究队列视图（Navigation 页或组件・⑱合流待议）／「本周」due 默认（视图刀议）；十强第五位③变化提醒（P-313 立项）排后。十一笔未推提交（前十笔＋本片）待 push 授权。

## 一百八十七、片304：P-313 立项第一刀——③变化提醒：已 star 项目的 release 观察引擎（十强第五位·基线独立表·轮转公平·首见不发）
- 设计裁决（正本＝账本 P-313）：基线住独立表 star_release_baselines（Schema v10・建表先例同 v9 墓碑——extra_json 每轮同步被 upsert 整体重写，基线放那儿活不过一轮同步）；查面按 repo id 的 /repositories/{id}/releases/latest（与①巡检探针同前缀——改名不失联）；404 是合法答案（仓库没发过 release：基线记空串刷轮转，与「没查过」〔null〕两义分开——之后查到有 tag＝「从没发过→发了第一个」的真新事件）；Unavailable 不认领不写基线（写了就把「没问成」当成「问过没有」）；首见不发（刚认识不是它变了——否则上线第一天几千颗全是「新版本」）；轮转公平（没查过的先・查过的按 checked_at 最久优先・预算 50/轮裁进读面 LIMIT＝API 限额治理第二颗闸）；失联行不进候选（①巡检管生死）；本刀不出界面（变化只记日志——活动流 ItemAdd/ItemModify 族钉死用户路径〔#51〕，引擎入账要另立 Kind＝下一刀）；挂线 SyncCompleted＋启动延迟一发・重入跳过闸（三巡检器同构）。
- 新档三件：ReleaseAuditor.cs（Core.Sync・骨架照 StarHealthAuditor・单颗异常收编不连坐）＋ReleaseWatch.cs（Abstractions・三态/回执/读模型・KnownTag null/空串/非空三义）＋ItemRepository.Releases.cs（Data 分部・轮转 ORDER BY 写进 SQL・upsert 单行即落）；改 Schema.sql（基线表）・MigrationRunner.cs（v10・CurrentVersion 9→10）・GitHubClient.cs（GetLatestReleaseAsync＋回模型）・IItemRepository.cs（两面声明）・App.xaml.cs（3.2f DI＋双触发）。
- 验证：build 0 错误・新测 13/13（ReleaseWatchTests 11＋MigrationRunnerTests +2；首轮 StaleRows 例红——UpsertAsync 不落 stale 列，改 ReconcileStaleAsync 造失联后绿）・全量 **7476/7476（新基线＝7463＋13）**・full304b.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平——历史段一颗 App.xaml.cs 行号指针被本批 DI 区新增行顶漂，按片301 BackupRow 先例换裸路径锚回平）・计数器 314/314/6 VERDICT OK（P-313 新立）。⛔ push（一事一授权）。
- 下一刀候选：活动流入账（ActivityKind 追加新档＋最近活动格三色）／通知与 Release 提醒组件／新事件查询读面；十强第六位②活跃度画像排后。十二笔未推提交（前十一笔＋本片）待 push 授权。

## 一百八十八、片305：P-313 第二刀——③变化提醒：release 新事件活动流入账（ActivityKind.ReleaseSeen 第三族·三色显式中性·快照列齐全）
- 设计裁决（正本＝账本 P-313 第二刀块）：引擎发现事件另立第三族 Kind——ItemAdd 族钉死「用户交互路径写入」（#51）、StarAdd 族是「来源同步专属」，引擎「看见了一件值得记的事」两族都不是；ActivityKind.ReleaseSeen 追加枚举末位（＝11・只许追加⛔改名重排・存储 ToString().ToLowerInvariant()＝releaseseen・读取忽略大小写，历史行不受波及）；tag 变＝活动流一行（ReleaseAuditor released 分支 LogActivityAsync——itemKey 用 ActivityRecord「source:source_id」口径 github:repo-{id}・标题/URI 是快照〔主体将来消失仍念得出点得开〕；首见/没变/没发过＝零活动）；三色显式归中性灰（ChangeOf 新臂 ReleaseSeen => Neutral・⛔ 冒充增删改〔P-3 口径〕——这臂刻意：ActivityNeutralFallbackGateTests 那颗门要求枚举每档点名，掉进 `_ =>` 的只许是「枚举里还没有的」）；KindMessageOf 显式交键（⛔ 落进 `_ =>` 兜底——那颗念「删除条目」，这一档不是删除）——新键 activity.kind.releaseSeen 三语（发布了新版本／New release published／新しいバージョンを公開）；ReleaseWatchRow 补 Uri 列（读面 SQL 带 i.uri——活动入账「可打开的 URI 快照」从候选行带，读面补列不观察器回查）。
- 改档六件（无新档）：Activity.cs（ActivityKind 追加 ReleaseSeen）・ReleaseWatch.cs（ReleaseWatchRow.Uri）・ItemRepository.Releases.cs（读面带 uri 列）・ReleaseAuditor.cs（released 分支入账＋类注更新）・ActivityItemViewModel.cs（KindMessageOf 显式交键＋ChangeOf 显式归中性）・UiStrings.cs（activity.kind.releaseSeen 三语）；测试面改 ReleaseWatchTests（+3：tag 变＝活动流一行〔身份/来源键/标题快照/URI 快照逐列点名〕/首见・没发过・没变＝零活动/枚举末位钉死 11・releaseseen・ItemModify 钉 10）＋TemplateRowWordGateTests（词门推进：KindKeys 12・`=> LocMessage.Of("activity.kind.` 两处计数 11→12・EachRowSaysItDifferentlyInEachLanguage 新键一行）；ActivityNeutralFallbackGateTests 既有门未改一行（新档显式进 ChangeOf 后原样全绿——改前那颗门就要求点名，发现即修在写码轮内）。
- 验证：build 0 错误・定向 60/60（ReleaseWatch＋TemplateRow＋ActivityNeutralFallback＋ActivityRepository）・全量 **7480/7480（新基线＝7476＋4）**・slice305_full.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 314/314/6 VERDICT OK（P-313 仍开放・不新立）。⛔ push（一事一授权）。
- 下一刀候选：通知与 Release 提醒组件（变化现在只在活动流里躺着——推送那一刀未动工）／新事件查询读面（界面用）／「首见基线预热」开关待议；十强第六位②活跃度画像（P-314 立项）排后。十三笔未推提交（前十二笔＋本片）待 push 授权。

## 一百八十九、片306：P-313 第三刀——③变化提醒：通知半刀（NewReleasesSeen 聚合事件·App 挂线转主线程·主窗全局通知栏）
- 设计裁决（正本＝账本 P-313 第三刀块）：观察器只交清单不念句子（ReleaseAuditor 公开 NewReleasesSeen＝IReadOnlyList<string> 标题清单——观察器住 Core 零 UI 依赖，「挂在哪/念什么」归订阅方）；一轮聚合成一发（⛔ 逐颗轰炸通知栏）・整轮跑完账已落才发（try 尾部——半轮收编不发：活动流是正账〔片305 已入账〕，通知是易失的锦上添花）・首见/没发过/不认领轮零通知；App 挂线转主线程（事件在后台线程触发・DispatcherQueue.TryEnqueue 回 UI 线再碰）＋单发念得出是哪颗 repo（release.notice.single「{0} 发布了新版本」）・多发只报颗数（release.notice.multi「{0} 颗 star 发布了新版本」）——两键三语各带 {0}；落点＝主窗全局通知栏（MainWindow.ShowReleaseNotice 新公开薄包装・与 ShowResearchNotice 同款纪律：只包 severity/标题/自动关闭・内容照旧走 ShowInfoBar「键＋实参进注册项」那一条路・Informational・8 秒自关）。
- 改档四件：ReleaseAuditor.cs（事件＋releasedTitles 清单＋收尾一发）・App.xaml.cs（3.2f 区订阅＋转主线程＋两键分流）・MainWindow.Status.cs（ShowReleaseNotice 薄包装）・UiStrings.cs（两键三语）；NEW tests 侧 ReleaseNoticeUiGateTests.cs（5 例：词面三语含占位/观察器只交清单整轮一发/App 挂线转主线程＋两键有人问/主窗薄包装逐字/语料键恰问一次〔表自己不算〕）＋ReleaseWatchTests +2（tag 变＝事件一发清单只带变了那颗〔首见轮零通知〕/404・5xx 零通知）。
- 验证：build 0 错误（首轮测试工程漏闭括号一发修复）・定向 61/61（首轮 1 例红——自造「观察器零汉字」断言把 StarLog 日志行误当屏幕字・删越界断言回平：既有门从没要求观察器零汉字・语料门已钉两键唯一出处）・全量 **7487/7487（新基线＝7480＋7）**・slice306_full.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 314/314/6 VERDICT OK（P-313 仍开放・不新立）。⛔ push（一事一授权）。
- 下一刀候选：Release 提醒组件（⑰桌面组件化星流族・远期）／新事件查询读面（组件/界面用）／「首见基线预热」开关待议；③核心承诺（活动流＋提醒）已全落——按「依次」可转场十强第六位②活跃度画像（P-314 立项）。十四笔未推提交（前十三笔＋本片）待 push 授权。

## 一百九十、片307：P-314 立项第一刀——②活跃度画像：PushedAt 落库＋活跃度分型纯函数（十强第六位·画像现算不落库）
- 设计裁决（正本＝账本 P-314）：last commit 信号＝PushedAt 落库（同步面・零 API 成本——payload 里本来就有此前在映射层被丢；GitHubStarMeta 追加 PushedAt〔Unix 秒〕随 extra_json 每轮同步整写自动保鲜；缺/坏回 null・⛔ 借 now 填充——「不知道」≠「刚刚还活着」）；画像现算不落库（分型是「读数」不是「变化判据」——基线表要锚〔片304 先例〕画像要鲜，存派生值反而 stale）；六档分型 Unknown/Active（90 天）/Slowing（一年）/Dormant（一年外）/Zombie（star 后零 push・7 天宽限——同日 push 是时序撞车不是僵尸）/Archived（归档盖一切——push 可能是删库前清尾），阈值与宽限常量公开唯一出处；僵尸判据要锚点（starredAt 缺的老行走窗格档不猜）；本刀不出界面（徽标/过滤/画像卡＝下一刀）。
- 新档两件：RepoActivity.cs（Abstractions・六档枚举＋RepoActivityProfile 分型纯函数〔四参 Classify＋Item 直读面走 GitHubStarExtra.TryRead〕）＋tests 侧 RepoActivityProfileTests.cs（8 例）；改 ItemModel.cs（GitHubStarMeta.PushedAt）・GitHubSource.cs（MapToItem 带上 PushedAt＝ParseUnixTime〔缺/坏 null〕）。
- 验证：build 0 错误（首轮两发修复：DateTimeOffset 命名空间笔误＋僵尸宽限外一秒那例注释算错档〔393 天＞365＝沉寂非放缓〕）・新测 8/8・全量 **7495/7495（新基线＝7487＋8）**・slice307_full.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 315/315/7 VERDICT OK（P-314 新立）。⛔ push（一事一授权）。
- 下一刀候选：画像界面（star 卡徽标/过滤卡/画像卡）；「最近 release」信号入画像（baselines 的 published_at 现成）；star 时刻快照对比（star 时 stars 快照未存・要加 meta 字段）；十强第七位⑯习惯统计（P-315 立项）排后。十五笔未推提交（前十四笔＋本片）待 push 授权。

## 一百九十一、片308：深度测试（用户点名）——三刀新码对抗性深探：未来锚缺陷坐实并修复＋取消/空标题/重入三面耐久
- 深探范围（片305/306/307 三刀新码）：基线全量复跑 7495/7495 绿（deep_base.trx・HEAD 态稳定无 flaky）后才下探针；方法论＝断言按**期望行为**写（非现状）——红了＝暴露问题→修→绿＝回归钉。
- **真缺陷坐实并修复（分型器）**：探针「starredAt 在未来（坏数据）＋pushed 200 天前」修前被判 **Zombie**（Expected: Slowing / Actual: Zombie）——未来锚几乎把任意 pushed_at 都盖进僵尸宽限窗，会把还在动的仓整批误判僵尸；修＝Classify 僵尸臂加护栏「starred ≤ now 才信锚」（未来锚走窗格档）——「僵尸」是重结论，坏锚点不许下重结论（与「缺锚不猜」同一铁律）。修后探针转绿＋分型器 12/12。
- 观察器深探 3 例：中途取消半轮耐久（前颗变化入账・后颗扣门收编——活动行/基线保留不回滚・事件整轮没收尾不发・RunAsync 返 true）・空标题坏行照入账且事件清单带空串（通知侧空标题自然落 multi 分流）・重入跳过不发且放闸后恰一发；ReleaseWatch 19/19。
- 台架缺陷顺手修：取消测试首轮把两问全扣门（前颗根本没落账・断言空集合抓个正着）——GatedForIdHandler（只对目标 id 扣门・其余立刻应答）。
- 新测 7 例（分型器 4＋观察器 3）：偏斜极值安全（未来 pushed 负 age＝活跃・pre-epoch 沉寂・MaxValue 不溢出）／宽限左边界同秒仍僵尸／未来锚护栏／非 star 带 extra_json 回 Unknown；取消耐久／空标题入账／重入与事件交织。
- 验证：build 0 错误・新测 7/7・全量 **7502/7502（新基线＝7495＋7）**・deep_full.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 315/315/7 VERDICT OK（P-314 仍开放）。⛔ push（一事一授权）。
- 下一刀候选：画像界面（star 卡徽标/过滤卡/画像卡）／「最近 release」信号入画像／star 时刻快照对比；十强第七位⑯习惯统计（P-315 立项）排后。十六笔未推提交（前十五笔＋本片）待 push 授权。

## 一百九十二、片309：P-314 第二刀——②活跃度画像界面出面：star 卡标题行第二枚小签（僵尸/沉寂两档才出现·口径同巡检徽标）
- 设计裁决（正本＝账本 P-314 第二刀块）：哪几档出面＝只有「值得说」的两档——Zombie（star 后零提交）与 Dormant（一年没提交）；Active/Slowing 不出（常态全员挂签＝噪音・正常卡零徽标口径同 P-309 巡检徽标）・Unknown 闭嘴・Archived 不出画像签（归档由巡检徽标说——同一句话不出两个出处）；分型时机＝卡片构造时算一次（每张卡一次 extra_json 解析・口径同 IsClipboardImageRow〔P-199：判据不许写在绑定路径上〕）・分型与阈值唯一出处仍是 RepoActivityProfile（VM 只调一次 Classify・⛔ 抄阈值）；tooltip 两档都给（这一枚是成因的唯一解释，与巡检徽标不同——失联两档有整卡 tooltip 承接）。
- 落地：改 ItemCardViewModel（Activity 构造时算＋HasActivityBadge 门＋ActivityBadgeText/Tip 两出口）・ItemCard.xaml（巡检徽标那枚后同款 Border・三颗绑定）・UiStrings（card.activity.zombie/dormant＋card.tip.activityZombie/activityDormant 四键三语〔中/英/日〕）；NEW tests 侧 RepoActivityUiGateTests.cs（4 例：键三语在表／VM 只经 switch 取词＋小签门 `Activity is RepoActivity.Zombie or RepoActivity.Dormant`＋XAML 零屏幕字／绑定接线／分型器唯一出处〔VM 构造时一次 Classify・阈值 ⛔ 抄・分型器 ⛔ 碰库〕）——照 StarHealthUiGateTests 骨架。
- 验证：build 0 错误（一次过）・定向 22/22（新门 4＋巡检门 6＋分型器 12）・全量 **7506/7506（新基线＝7502＋4）**・slice309_full.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 315/315/7 VERDICT OK（P-314 仍开放）。⛔ push（一事一授权）。
- 下一刀候选：画像过滤卡（只看僵尸/沉寂）／「最近 release」信号入画像／star 时刻快照对比；十强第七位⑯习惯统计（P-315 立项）排后。十七笔未推提交（前十六笔＋本片）待 push 授权。

## 一百九十三、片310：P-314 第三刀——②活跃度画像总览出面：Star 活跃度直方图入健康度报告（档名词单源 ActivityNames·质量序排布·第四处连接号）
- 设计裁决（正本＝账本 P-314 第三刀块）：宿主＝健康度报告（P2-6 那扇门——直方图与语言 Top 同族：整表读＋本地聚合＋零网络，不另立页面）；档名词唯一主人＝NEW `Abstractions\I18n\ActivityNames.cs`（六档 switch→activity.name.* 六键三语）——小签与健康直方图念同一批词，片309 的 card.activity.zombie/dormant 两键退役收编（门反钉：旧键回来即红）；tooltip 两句仍归卡片族（名词共用、解释各归各）。直方图口径：只数 GitHubStar 行・分型走 RepoActivityProfile（现算・阈值唯一出处）・复用 parsed 那份 extra_json・零档不出现・质量序排布（活跃→放缓→沉寂→僵尸→归档→未知——枚举声明序念出来是倒的）。健康行装配：外壳 health.stat.activity＋格 health.activity.item＋连接号 health.join.list（第四处 LocJoin）・整行键＋实参・取词推迟到 Paint 那一拍。
- 落地：改 HealthReport.cs（ActivityStat＋ActivityHistogram）・InsightsService.cs（直方图现算＋ActivityDisplayOrder）・UiStrings.cs（activity.name.* 六键＋健康两键・退役 card.activity.* 两键）・ItemCardViewModel.cs（小签字改走 ActivityNames）・SettingsPageViewModel.Health.cs（ActivityLine）・SettingsPage.xaml（统计列第五行）；InsightsServiceTests +3・RepoActivityUiGateTests 重构 8 例・I18nContractTests 名单 +1（health.activity.item 三列同形，理由已写）・I18nWiringGateTests 连接号证人 3→4。
- 验证：定向 42/42 一次过→全量首轮两门红（I18nContract 名单漏新键＋连接号证人计数——都是新键的合法推进）→修两门→定向 126/126→全量 **7513/7513（新基线＝7506＋7）**・slice310_full2.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 315/315/7 VERDICT OK（P-314 仍开放）。⛔ push（一事一授权）。
- 下一刀候选：「最近 release」信号入画像；star 时刻快照对比；画像过滤入口（直方图行点进清单）待议；十强第七位⑯习惯统计（P-315 立项）排后。十八笔未推提交（前十七笔＋本片）待 push 授权。

## 一百九十四、片311：P-314 第四刀——「最近 release」信号入画像：僵尸臂例外（渲染 SELECT 第 20 号位现联基线表・窗格档不托底・坏数据三不）
- 设计裁决（正本＝账本 P-314 第四刀块）：语义唯一条——star 后发过 release（starred < published ≤ now）→ 不是僵尸（发版是仓主人回来的动静，「star 后零动静」被证伪，走窗格档）；窗格档不托底（档的句子说的是 push，拿 release 龄抬档＝档文字撒谎）；坏数据三不（未来 published 不信〔未来锚护栏同一铁律〕・缺/没查过＝没证据不救〔「查过且没有」与「还没查」都归 null〕・归档照盖一切）。数据通路＝读路径现联不搬家：基线表仍是唯一出处，渲染 SELECT 第 20 号位加关联子查询（ISO 8601 文本经 strftime 现转 Unix 秒・坏文本自动 NULL），MapItem 防御式水合同 18/19 两列口径；Item.LatestReleaseAt（long?・非落库列）；七处齐带（Items.cs 六＋Search.cs 一・词门节 C 钉数）。Classify 第 5 参（缺省 null 源兼容），卡小签与健康直方图同一输入不分家。widget 行本就轻量无 ExtraJson，零改。
- 落地：改 RepoActivity.cs・ItemModel.cs・ItemRepository.Items.cs（六处）・ItemRepository.Search.cs（一处）・ItemRepository.Activity.cs（MapItem）・InsightsService.cs；测试 +8（分型器例外族 4＋真库数据通路 2〔ISO 三路转换＋三态 null〕＋直方图被救仓 1＋词门节 C 1）；账本 P-257 段 InsightsService 指针 197→198 跟平移（活档指针棘轮：本刀 +1 行把老指针挪上空行，号跟内容走，fallen 回 19）。
- 验证：build 0 错误一次过・定向 92/92 一次过→全量首轮 1 红（LivingSourcePointer fallen 19→20＝指针平移）→号跟 198→docgates 26/26→全量 **7521/7521（新基线＝7513＋8）**・slice311_full2.trx・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 315/315/7 VERDICT OK（P-314 仍开放）。⛔ push（一事一授权）。
- 下一刀候选：star 时刻快照对比（要加 meta 字段）；画像过滤入口（直方图行点进清单；分型现算不落库＝SQL 过滤要么复刻阈值要么内存后滤，待议）；十强第七位⑯习惯统计（P-315 立项）排后。十九笔未推提交（前十八笔＋本片）待 push 授权。

## 一百九十五、片312：P-314 第五刀——④「star 时刻快照对比」存储刀：star 首见快照锚进 extra_json（StarFirstSeen.Ensure·写一次永不改·映射层禁写·老行回填）
- 设计裁决（正本＝账本 P-314 第五刀块）：锚拍语义＝StarMark 首见（真实 star 时刻的历史 GitHub 不给，starred 列表 API 只回当前值；UI 将来念这颗读数 ⛔ 说「自收藏起」，真话是「自首见起」）。存储＝extra_json meta 两字段（GitHubStarMeta.FirstSeenStars＋FirstSeenAt 成对写，TryRead 自动带出零改）。写一次永不改：唯一写入者＝同步 upsert（StarFirstSeen.Ensure 住 UpsertOne・EnsureLanguage 之后注入），冲突臂整写 extra_json 时原样照搬旧锚（语义同 synced_at conflict 臂不刷 P-34B）；映射层 ⛔ 落快照（它不知道旧行里有没有锚）——接线源门钉死。三不与回填：payload 没给 stars 那轮不落下轮再试；老行首轮拿到 stars 的那拍回填（FirstSeenAt 区分回填拍与入库拍，存量库也能用）；坏 JSON 安静不抛；构造方漏给 extra_json ⛔ 连带丢锚（起一颗只装快照的对象），坏新串仍不硬塞。
- 落地：NEW src\StarMark.Abstractions\StarFirstSeen.cs（外科手术 JSON 范式同 EnsureLanguage）・ItemModel.cs（meta 两字段）・ItemRepository.cs（UpsertOne 预读 SELECT 加 extra_json 第 4 号位＋GitHubStar 卫条件注入）；测试 +12（StarFirstSeenTests NEW：纯函数 7＋接线源门 2〔全库 Ensure 调用点唯一＝ItemRepository.cs・GitHubSource.cs 禁现快照字段名〕；ItemRepositoryTests +3：真库首见锚一轮落二轮现值涨锚不动／缺 stars 缓落下轮补／非星行不碰）。
- 验证：build 0 错误（两轮修：UpsertOne 编辑残留双闭括号＋测试缺 using Abstractions）・定向 56/56 一次过・docgates 26/26→全量 **7533/7533（新基线＝7521＋12）**・full_312.trx・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 315/315/7 VERDICT OK（P-314 仍开放）。⛔ push（一事一授权）。
- 下一刀候选：快照对比读出面（锚已落库，剩首见 vs 现值的涨跌念法＝UI/文案刀，三语键＋I18nContract 豁免表照片310 路数）；画像过滤入口（直方图行点进清单；分型现算不落库＝SQL 过滤要么复刻阈值要么内存后滤，待议）；十强第七位⑯习惯统计（P-315 立项）排后。二十笔未推提交（前十九笔＋本片）待 push 授权。

## 一百九十六、片313：P-314 第六刀——④「star 时刻快照对比」上屏：星数行 tooltip（DescribeDelta 判据与句子住快照主人・Δ≠0 才有话・活档指针复称 ItemCard.xaml 215→248）
- 设计裁决（正本＝账本 P-314 第六刀块）：宿主＝星数行 tooltip（零视觉噪音，卡面不添行不添签）；Δ≠0 才有话（Δ=0 时星数行本身就是全部事实——「值得说」口径同小签只出僵尸/沉寂两档）；句子进表 card.tip.starsFirstSeen 三语三槽（zh「首见」≠ja「初見」→豁免表零改；念这句 ⛔ 说「自收藏起」，真话是「自首见起」）；判据与句子唯一出处＝StarFirstSeen.DescribeDelta（快照的主人自己说对比句，缺端回 null 不硬造半句，带符号涨跌主人侧拼）；VM 构造时解一次 extra_json（P-199 口径），表达式属性现取念当下语言。
- 落地：StarFirstSeen.cs（DescribeDelta）・UiStrings.cs（新键）・ItemCardViewModel.cs（_firstSeenStars＋StarsFirstSeenTip）・ItemCard.xaml（星数行挂 tooltip）；StarFirstSeenTests +5（涨/跌/Δ=0 无话/缺端无话/大数分组）・RepoActivityUiGateTests 节 D NEW +3。
- 验证：build 0 错误一次过・定向 152/152 一次过→全量首轮 1 红（LivingSourcePointer fallen 19→23＝ItemCard.xaml 加一行把账本四颗 215 指针顶上空行；身份正文实读在 248，号停在旧位早漂——门只抓空行的盲区）→按片10 追记口径四处复称 215→248→docgates 26/26→全量 **7541/7541（新基线＝7533＋8）**・full_313b.trx・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 315/315/7 VERDICT OK（P-314 仍开放）。✅ push 授权（「我全部授权」）。
- 下一刀候选：画像过滤入口（直方图行点进清单；分型现算不落库＝SQL 过滤要么复刻阈值要么内存后滤，待议）；十强第七位⑯习惯统计（P-315 立项）排后；甲组四信号至此全落且④已上屏（last commit✓/最近 release✓/僵尸识别✓/快照对比✓）。

## 一百九十七、片314：P-314 第七刀——画像过滤入口：健康报告活跃度行点进那一档清单（内存后滤单遍同钟・ContentDialog 一次性宿主・C 盘根治 NuGet 缓存迁 D・P-314 收口）
- 设计裁决（正本＝账本 P-314 第七刀块）：入口＝活跃度行改签（ActivityLine/LocJoin 整句退役→「标签＋档名签 HyperlinkButton・ItemsRepeater」，签用 health.activity.item＋ActivityNames 同一批词；无星空态 health.stat.none）；**内存后滤**（「待议」项裁决）＝单遍分型・同一只钟（activityNowSec）——直方图计数与清单名单构造上相等，两处各算一遍＝「签上 3 颗点进去 4 颗」跨秒分家；设置侧 ⛔ 再碰分型器/阈值/查库（SQL 过滤要么复刻阈值〔第二份会各自改坏的口径〕要么内存后滤，选后滤）；名单宿主＝ContentDialog（主窗口上下文・不进导航栈・一次性界面 ⛔ 挂 Locale.Changed——关掉重开即新语言句・CloseButtonText＝dialog.close 现成键）；行＝Subtitle fallback Title＋「★ 星数 · 最后提交 日期」（PushedAt 非 null 才念・产出侧消毒 IsRepresentableUnixSec）；档内 StarsCount 降序→Title 字典序（排布确定性交报告）。
- 落地：HealthReport.cs（ActivityRepo/ActivityGroup/ActivityGroups）・InsightsService.cs（单遍收组＋消毒＋排序）・UiStrings.cs（health.stat.activity 改无槽标签形＋listTitle〔英文列 label 形「Repositories: {0} ({1})」避开 RssPlural Tight 禁形〕＋rowMeta 两新键）・SettingsPageViewModel.Health.cs（ActivityChips＋BuildActivityRows＋两 record）・SettingsPage.xaml（ActivityRepoRowTemplate＋签行）・NEW SettingsPage.Health.cs（OnActivityChipClick→ShowActivityListAsync）；InsightsServiceTests +3・RepoActivityUiGateTests 节 B 重写＋节 E NEW +3・I18nWiringGateTests 连接号证人 4→3；**C 盘根治（用户令）**＝.nuget\packages 1.9GB 迁 D（bin/nuget-packages）＋用户变量 NUGET_PACKAGES（C 盘 2.1→4.1GB）＋BuildConfigGateTests 改按 NuGet 解析次序认变量。
- 验证：build 0 错误（一轮修：Item 星数是 StarsCount 非 Stars・vm BuildActivityRows 漏改一处）・定向 173/173（修夹具后；测试期望序首版写反＝同星并列按标题字典序）→全量首轮 3 红（RssPlural 94→95＝新键英文列首版撞 Tight 形／BuildConfigGate＝迁包后门读不到默认位／LivingSourcePointer 19→21＝两颗叙述性落空：片314 插行顶空 458/459 历史号＋片313 三账复称叙述写着「档名:旧号」连写形〔三账落在全量后，尺当时没看见〕）→三处修（英文列 label 形・门认 NUGET_PACKAGES・号与档名隔开）→定向 216/216→全量 **7547/7547（新基线＝7541＋6）**・full_314b.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 315/315/7 VERDICT OK（P-314 收口✅）。✅ push 授权（「我全部授权」）。
- 下一刀候选：P-314 至此收口（七刀全落）；十强第七位⑯习惯统计（P-315 立项）排后（合流与否待议）；注意 NUGET_PACKAGES 已设用户变量——本会话后续 build/test 命令仍须内联 $env:NUGET_PACKAGES（setx 不影响已开进程）。

## 一百九十八、片315：P-315 新立·⑯习惯统计第一刀——star 习惯引擎（月度曲线按真 star 时刻＋topic 频次全量有序・三道体检・诚实计数・不出界面）
- 设计裁决（正本＝账本 P-315 块）：⑯＝「己·数据洞察」原型（语言分布/topic 词云/月度 star 曲线，数据全在本地 SQLite 现成——GitHubStarMeta 的三列早随同步落着），纯本地快赢・十强第七位；第一刀不出界面（P-309/P-313 先例）：纯引擎＋深度测试先钉「算得出・坏数据不崩」。口径三钉：月度曲线答「什么时候在 GitHub 上 star 的」（StarredAt 真 star 时刻，与 NewTrend 答「什么时候进本工具的库」〔入库锚 P-34B〕是两个问题 ⛔ 互抄）；分桶按本机时区墙上年月・零值补齐到 max(今月,最晚数据月)（「哪个月没 star」本身就是读数，缺零格谎报密度；全员缺料曲线整体为空 ⛔ 全零轴充场面）；语言分布 ⛔ 重算（健康报告 LanguageTop 已是唯一出处，习惯代码源门钉死不出现那颗词）；topic 频次表 Ordinal・Trim・空与 null 词条跳过・不截断（Top N 界面念的时候切）・频次降序→字典序。
- starred_at 三道体检（不过＝计 StarsWithoutTime 缺口 ⛔ 借别的时刻填充——「不知道」与「那个月 star 过」是两回事）：①早于 2008-01-01Z（GitHub 上线）＝不可能的过去（毫秒错位/脏数据）；②晚于 DateTimeOffset 可表示上限＝越界 long（界用 MinValue/MaxValue 的 ToUnixTimeSeconds 计算形 ⛔ 字面量两处各改各的）；③「未来」只容 48h 钟差（star 是已发生事件——与分型器「未来 pushed_at 仍算活着」两种语义 ⛔ 互抄）。诚实计数：TotalStars/StarsWithoutTime 让界面将来能说「X 颗没有 star 时间未计入曲线」；单遍收口一条一解析（口径同 InsightsService 的 parsed）；只数 GitHubStar 行；stale/hidden 由调用方定（引擎零政策・与健康报告同一输入同一口径）。
- 落地：NEW `Abstractions\Insights\HabitReport.cs`（MonthCount/TopicStat/HabitReport 三模型）・NEW `Core\Insights\HabitService.cs`（BuildHabitReport 纯函数：单遍・三道体检・零值补齐・topic 全量有序）・NEW `tests\StarMark.Tests\HabitServiceTests.cs`（深度测试 13 例：月桶零补齐〔期望桶测试内同款换算现算・时区无关〕／月界逐秒分桶／未来超容拒・钟差容＋构造性对账／不可能时刻族全计缺口曲线保持空／空输入空报告／topic 序／空 null 词条跳・不截断／非星行排除／坏 JSON 不崩／topic 与时间体检独立／确定性两次同出／源门两颗：一条只解析一次〔剥整行注释数实现处〕＋习惯代码零语言口径〔剥注释后不出现那颗词〕）。
- 验证：build 0 错误（一轮修：is 常量模式不认 ToUnixTimeSeconds 计算形〔CS9135〕改普通比较）・定向 13/13（两轮修测试期望：钟差例任何时区与 normal 例同落一桶 Count=2 非 1・源门数 TryRead 须先剥整行注释——注释里提设计、代码里落实现）→全量 **7560/7560（新基线＝7547＋13）**・full_315.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 316/316/7 VERDICT OK（P-315 新立）。✅ push 授权（「我全部授权」）。
- 下一刀候选：⑯ 界面刀——语言分布（直接读健康报告那份）＋topic 词云＋月度曲线面板（宿主与词形待议）；㉘issue 收藏・⑮体检・㉔规则引擎排后。

## 一百九十九、片316：P-315 第二刀——⑯ 习惯统计界面出面：健康页「Star 习惯」卡（月度曲线按真 star 时间·话题前 10·缺口诚实句·一次拉取两份报告·P-315 收口）
- 设计裁决（正本＝账本 P-315 第二刀块）：宿主＝健康页新卡（评分卡与诊断卡之间）——与「近 14 天新增」的入库趋势同页不同卡（曲线按 GitHub 真 star 时间，与入库锚〔P-34B〕两回事，混一张卡两种「时间线」互相冒充）；语言分布 ⛔ 不在这卡（唯一界面出处仍是统计列那行——LanguageTop 的家在健康报告）。一次拉取两份报告：LoadHealthAsync 那一段聚合里同一份 items 顺带跑 HabitService（零多付一遍整表读），两份报告同一只钟。月度曲线：引擎零值补齐过的月格全部照录（零格也是读数，⛔ 界面再筛——筛了谎报密度），行式「yyyy-MM ▬ 计数」（条宽按最大值归一、与趋势柱同款进 UI 前定型，ScrollViewer 兜长跨度）。话题线念前 10（全量在引擎，Top N 这一层切；「 · 」语言中性分隔同 LanguageTop 口径 ⛔ 第三颗分隔符键）。缺口诚实句：StarsWithoutTime＞0 才占位（0 缺口＝没有值得说的事，同「Δ≠0 才有话」口径）。换语言节拍：行与条宽不随语言变（一次成型）；话题线＋缺口句存「键＋实参」推迟到 Paint 那一拍；订阅与摘掉成对挂设置页那颗成对块。
- 落地：NEW `SettingsPageViewModel.Habit.cs`（习惯一族显示属性＋事实槽＋RefreshHabitView／PaintHabitReadouts＋HabitMonthBar）・`SettingsPageViewModel.Health.cs`（LoadHealthAsync 一段聚合两份报告）・`UiStrings.cs`（五键三语，noTime 英文列 label 形避 RssPlural Tight 禁形）・`SettingsPage.xaml`（新卡：LocText 三静态键＋六颗绑定，XAML 零屏幕字，空态复用 health.stat.none）・`SettingsPage.xaml.cs`（订阅成对）；LocaleSubscriptionPairGate 分母 58|25|33|17→61|26|35|17（挂 +1／摘 +2 ⛔ 新开一档）・ThemeAccentWordGate 证人 4→5（曲线条与趋势柱同族）；NEW `HabitUiGateTests.cs`（7 例）。
- 验证：build 0 错误（一次过）・定向 169/169（一轮修：语言分布那例剥 /// 漏 // 整行注释——LanguageTop 在行注释里被数着）→全量首轮 2 红（LocaleSubscriptionPair 分母＋ThemeAccentWord 证人——新订阅对/新画笔引用的合法推进）→两门改期望留史→定向 32/32→全量 **7566/7566（新基线＝7560＋6）**・full_316b.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 316/316/7 VERDICT OK（P-315 收口✅）。✅ push 授权（「我全部授权」）。
- 下一刀候选：十强下一位㉘issue 收藏（P-317 立项候选，合流与否待议）；⑮体检・㉔规则引擎排后。

## 二百、片317：P-317 第一刀——㉘ issue 收藏引擎落地：URL 解析＋三态查询＋issue_bookmarks 存储（GitHub 真缺口·不出界面）
- 设计裁决（正本＝账本 P-317 块）：收藏模型＝挂 repo 条目的子实体（条目纵深族㉖㉗㉘同族）——**不进 items 表**（⛔ 新 ItemType：主网格是「条目」宇宙，issue 是 repo 的资料纵深）；独立表 `issue_bookmarks`（v11・墓碑/基线同族：无外键、残留行无害、同步 upsert 不碰）。业务键 (item_id, kind, number)：同一 issue 收一次、重复收藏＝幂等刷新（现况读数刷新・collected_at 首收不刷——首见语义）。kind 以 URL 入口为准（/issues/{n}→issue・/pull/{n}→pr・/pull/{n}/files 也认・⛔ 回执猜改判）；查询＝探针族三态（Ok/NotFound/Unavailable・404 是合法答案・半截/坏回执不认领・owner/repo 过 GitHubRepoId.Normalize 安全边界）；url 存规范形。
- 落地：NEW `src/StarMark.Abstractions/IssueBookmark.cs`（IssueBookmarkKind＋IssueBookmarkKinds 存库短名〔issue/pr〕＋IssueRef＋IssueUrlParser 纯函数＋IssueBookmark 模型＋IssueApiStatus/Result）・NEW `src/StarMark.Data/ItemRepository.Issues.cs`（Add 幂等刷新／Get 按编号序／Remove 两态）；GitHubClient.GetIssueAsync（GET /repos/{owner}/{repo}/issues/{number}・PR 同端点应答）＋GitHubIssueApiModel；Schema.sql＋MigrateV11 双落（CurrentVersion 10→11）；IItemRepository 三方法；NEW `tests/StarMark.Tests/IssueBookmarkTests.cs`（19 例：解析六＋三态七＋真库六）；MigrationRunnerTests v11 双轨两例；StaleBookmarkGate 证人串 CurrentVersion 10→11 留史。
- 验证：build 0 错 0 警（一次过）・定向 36/36→全量首轮 1 红（StaleBookmarkGate 证人串——版本推进的合法改动）→改期望留史→全量 **7587/7587（新基线＝7566＋21）**・full_317b.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 317/317/7 VERDICT OK（P-317 新立）。✅ push 授权（「我全部授权」）。
- 下一刀候选：P-317 第二刀界面（收藏入口・贴 URL・收藏清单展示・宿主与词形待议）；⑮体检・㉔规则引擎排后。

## 二百零一、片318：P-317 第二刀——㉘ issue 收藏界面出面：卡片右键入口＋CenteredDialog 管理面（收藏清单·贴 URL 收藏·六臂内联回执·issue/PR 收藏闭环）
- 设计裁决（正本＝账本 P-317 第二刀块）：入口＝star 卡右键菜单「issue 收藏」（研究队列同位先例）；判据 `CanBookmarkIssues`＝CanEnqueueResearch 镜像（Id＞0・GitHubStar・非启动器——虚拟行没有主库行可挂收藏）。宿主＝CenteredDialog.ShowContentAsync（⛔ ContentDialog：卡片发的弹窗一律外部居中窗口〔EditNote/EditTags/Preview 先例〕——按主题着色・可拖动・dedupeKey `issue-bookmarks:{id}` 防重；ContentDialog 是设置页上下文的宿主）。管理面形＝收藏清单（#编号＋标题省略号＋状态签＋点击开规范形网址〔LauncherEx.TryOpenAsync・带协议闸门〕＋✕ 移除）＋空态句＋贴 URL 收藏区（TextBox hint＋收藏钮/Enter 双入口）＋回执内联在对话框（管理面开着窗反馈在眼前；主窗全局通知栏留给「点了菜单就完事」的研究队列）。收藏流程六臂回执：解析失败＝badUrl；解析成功先过归属检查（IssueRef 的 owner/repo vs 条目身份 GitHubRepoId.Normalize(副标题)・OrdinalIgnoreCase・比不出回落放行——护栏不是闸门）不匹配＝foreign；GetIssueAsync 三态：Ok→AddIssueBookmarkAsync 幂等 upsert＋added/refreshed 两句（按内存清单查 (kind,number) 分新旧——引擎幂等、句子分新旧）／NotFound＝notFound（404 合法答案）／Unavailable＝unavailable（⛔ 收藏）。一次性界面 ⛔ Locale.Changed（关掉重开即新语言句——不碰 LocaleSubscriptionPair 分母）；键名 issue.*（不挂 card.*——收藏是纵深・将来详情页/命令面板复用同一面不必搬键名）。
- 落地：UiStrings.cs（13 键三语：card.menu.issueBookmarks＋issue.list.* 11＋issue.state.open/closed）・ItemCard.xaml（菜单项 toResearch 之后）・ItemCard.xaml.cs（Menu_IssueBookmarks→IssueBookmarkActions.ManageAsync(XamlRoot, vm)）・ItemCardViewModel.cs（CanBookmarkIssues）・NEW `src/StarMark.UI/Helpers/IssueBookmarkActions.cs`（自包含 Helper：判据护栏再问一次・App.Services 拿 client/repository・清单构建・六臂回执・StarLog 兜底——坏数据不驱动崩报告）・NEW `tests/StarMark.Tests/IssueBookmarkUiGateTests.cs`（词门 10 例：键 13 三语／键名命名族／菜单三件套＋判据三段逐段点名／handler 直呼 Helper＋护栏／CenteredDialog 宿主＋dedupeKey／归属检查在 API 前・Comparer／三态两臂分句・先问后落・幂等在引擎 ⛔ 自写 SQL／LauncherEx 开链＋删后刷清单／一次性界面／状态签映射〔closed 精确匹配・空不虚报〕）。
- 验证：build 0 错 0 警（一次过）・定向 31/31 一次过（引擎 19＋MigrationRunner v11 双轨 2＋词门 10）→全量 **7597/7597 一次过（新基线＝7587＋10）**・full_318a.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 317/317/7 VERDICT OK（P-317 仍开放——余下 discussion/gist/PR merged/孤儿清扫）。✅ push 授权（「我全部授权」）。
- 下一刀候选：P-317 余下（discussion 收藏〔GraphQL〕・gist 收藏・PR merged 追问・孤儿清扫）或收口评估；十强余位⑮体检・㉔规则引擎排后。

## 二百零二、片319：P-317 第三刀——㉘ PR merged 追问（pulls 端点）：closed 的 PR「合并了还是被拒了」两种结局两句话（fail-open・State 值域扩 merged・nullable bool 半截守卫）
- 设计裁决（正本＝账本 P-317 第三刀块）：**追问不换门**——GetIssueAsync 仍是唯一主查询（issues 端点・PR 同端点应答・kind 以 URL 入口为准，第一刀钉子不动）；merged 是 closed PR 的**补问**：`GET /repos/{full}/pulls/{number}`（open 的 PR 不问——open 必未合并，问也是白付配额）。**fail-open**：追问失败（NotFound/Unavailable/未配 Token）不拦收藏——主体信息（title/state/author）已到手，merged 是锦上添花；收藏照落、State 存 issues 端点原值；追问成功且 merged＝true → State 存 **"merged"**（pulls 端点 merged:true 的规范形——第一刀「存 GitHub 原文」的值域注释随刀更新留史）。**半截守卫**：GitHubPullApiModel 的 merged 用 nullable bool——缺失＝null＝Unavailable 不认领（缺失与显式 false 不可分，不区分会把半截回执读成「没合并」，被拒的假话比不说更糟）。**幂等刷新零新代码**：重复收藏重跑追问——后来才合并的 PR 再收一次就把 merged 刷出来。UI 状态签三臂：closed→已关闭・merged→已合并・弃元臂→开放（空不虚报）；新键 issue.state.merged 三语。
- 落地：IssueBookmark.cs（PullMergeApiResult＋State 注释更新）・GitHubClient.cs（GetPullMergeAsync＋GitHubPullApiModel）・IssueBookmarkActions.cs（追问接线＋三臂 switch）・UiStrings.cs（issue.state.merged）・IssueBookmarkTests.cs 节 B2 六例（Ok 两格真值・pulls 路径・半截缺 merged・404・5xx・未配不发请求・坏 JSON）・IssueBookmarkUiGateTests.cs（键 14＋三臂逐臂点名＋节 E 追问接线：只问 closed 的 PR・fail-open 形〔只有 Ok 且 merged 才改写・无第二分支无 return〕・先问后落）。
- 验证：build 0 错 0 警（一次过）・定向首轮 1 红（词门状态签断言写错形——旧两臂形找裸 "open" 字面量，新三臂的开放是弃元臂）→改断言留史→定向 38/38（引擎 25＋MigrationRunner v11 双轨 2＋词门 11）→全量 **7604/7604 一次过（新基线＝7597＋7）**・full_319a.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 317/317/7 VERDICT OK（P-317 仍开放——余下 discussion/gist/孤儿清扫）。✅ push 授权（「我全部授权」）。
- 下一刀候选：P-317 余下（discussion 收藏〔GraphQL〕・gist 收藏・孤儿清扫）或收口评估；⑮体检・㉔规则引擎排后。

## 二百零三、片320：P-317 第四刀——㉘ 孤儿清扫（同步收尾顺带清挂空行）＋v12 根修：items 表 AUTOINCREMENT 重建（裸 rowid 复用翻案・「只发不复用」钉死三张卫星表前提）
- 设计裁决（正本＝账本 P-317 第四刀块）：**判据一条**＝item_id 在 items 查无此行（条目硬删后的残留行）；stale 条目仍在 items（标灰＝失联 ⛔ 删除）不陪绑。**时机＝同步收尾**：删条目任意时刻发生、清点是全库动作——跟既有周期节律走（手动＋定时都有）⛔ 另起 timer；全源跑完后扫一遍、源全跳过也照扫（打扫与源产出无关）。**失败不连坐**：真取消（顶层令牌）上抛；其余异常记日志不染红整轮——同步既定产出（载荷/检查点/失联对账）已全部落库；swept＞0 记 Info。
- 发现与根修（定向首轮红例实锤）：items.id 是 `INTEGER PRIMARY KEY` **裸 rowid** ⛔ AUTOINCREMENT——删掉最大 id 后下一条 INSERT 复用该号，孤儿行（item_id=2）在同轮同步里挂上复用 id 的新条目、清扫判据被销毁（孤儿在清扫跑之前已变「活」）；v9 墓碑・v10 基线踩同一前提。根修＝**v12 迁移**：items 表重建为 `INTEGER PRIMARY KEY AUTOINCREMENT`（sqlite_sequence 记住发过的最大号＝「只发不复用」的官方机制），三张卫星表（收藏/墓碑/基线）前提一次钉死；SQLite ⛔ ALTER 加 AUTOINCREMENT ⇒ 标准重建：事务外 `PRAGMA foreign_keys=OFF`（⛔ 在事务里关——DROP 父表的隐式级联会把 item_tags/notes 的 ON DELETE CASCADE 全删光）→ BeginImmediate→建 items_v12 二十列拷行→DROP/RENAME→补 5 索引＋3 FTS 触发器→FTS `rebuild` 自愈→sqlite_sequence 水位播种（活行最大 id 与全部卫星引用 MAX(item_id) 一并抬杠——迁移前用过又删的号无据可查，连卫星行都删干净的号无行能被挂错＝窗口关死）→finally 恢复 FK ON；新库守卫＝sqlite_master DDL 已含 AUTOINCREMENT 即跳过重建（version=1 跑全链的新库不走重建）。
- 落地：IItemRepository.cs（SweepOrphanIssueBookmarksAsync 进接口）・ItemRepository.Issues.cs（实现〔DELETE WHERE item_id NOT IN items・NOT IN NULL 陷阱注释〕＋类头「唯一写入者」补清扫）・SyncCoordinator.cs（类头职责补一行＋收尾接线：OCE 上抛・宽 catch 记 StarLog.Error 不连坐）・Schema.sql（items.id → AUTOINCREMENT）・MigrationRunner.cs（CurrentVersion=12＋MigrateV12 整表重建＋ItemsIndexesAndFtsTriggersDdl 常量＝Schema.sql 同款原文）・StaleBookmarkGateTests.cs（CurrentVersion 证人 11→12 留史）・MigrationRunnerTests.cs（v12 双轨两例：存量库迁移重建——退形裸 rowid 建库→迁移→行/用户状态原样・seq 被卫星引用抬到 5・删 6 再插得 7 ⛔ 复用・FTS MATCH 活着・幂等二跑；新库出身——DDL 含 AUTOINCREMENT・删 2 后自增得 3）・IssueBookmarkTests.cs（节 C2 真库三例：孤儿被清〔读得出→扫没→幂等 0〕・活条目收藏不陪绑・stale 不清）・SyncCoordinatorTests.cs（接线两例：同步顺带扫掉孤儿＋全源跳过也照扫）。
- 验证：build 0 错 0 警（两次均一次过：v12 落地后＋写事务证人改后期）・定向首轮 **1 红 73 绿＝发现**（SyncAll_SweepsOrphanedIssueBookmarksAtTheEnd——裸 rowid 前提翻案→v12 根修）→v12 后定向 76/76（含原红例靠不复用转绿＋v12 双轨两例）→全量首轮 2 红 7609（写事务证人 23→24〔MigrateV12 的 BeginImmediate＝合法第 24 处写事务，留史改期望〕＋活指针 census 19→20〔账本 1555 那颗 MigrationRunner.cs 的行号引因头部插行落空——按片86 口径换方法名锚止漂，fallen 回 19〕）→留史改期望→全量 **7611/7611 一次过（新基线＝7604＋7：节 C2 真库三＋接线两＋v12 双轨两）**・full_320b.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 317/317/7 VERDICT OK。✅ push 授权（「我全部授权」）。
- 下一刀候选：P-317 余下（discussion 收藏〔GraphQL・与 REST 不同族〕・gist 收藏〔顶层实体不挂 repo・宿主待议〕）或收口评估；⑮体检・㉔规则引擎排后。

## 二百零四、片321：P-317 第五刀——㉘ discussion 收藏（GraphQL-only）：GitHubClient 第一条 GraphQL 通道（NOT_FOUND 住 body・isAnswered null＝合法未知・State 值域扩 answered・kind 徽标）
- 设计裁决（正本＝账本 P-317 第五刀块）：**族裁决（真 API 实锤）**——REST `/repos/{full}/discussions/{n}` 404 不存在（docs 无该页）⇒ **GraphQL-only**：`POST /graphql` 查 `repository(owner,name){ discussion(number){ title closed isAnswered author{login} } }`；GitHubClient 第一条 GraphQL 通道、只这一条查询，⛔ 顺手建通用 GraphQL 层（名册 348「越权扩大射程」）。**NOT_FOUND 形**：GraphQL 的 404 语义住在 body——HTTP 200＋`errors[].type:"NOT_FOUND"`＋`data.repository.discussion:null`（贴错编号/已删/仓库不可见/仓库不存在同 arm，与 REST 404 同一句话）；回执 camelCase——REST 那套 snake_case JsonOpts ⛔ 复用。**isAnswered 语义（与 merged 的 nullable 分开记账）**：null＝还没答案＝**合法未知**（实测 next.js 开放讨论 null 与 false 并存），⛔ 当半截、照收 Ok；merged 那颗 nullable 是「半截不认领」，两颗语义相反注释各记各的——只有显式 true 开 answered 臂。**State 规范形**：isAnswered=true→"answered"（优先——已选定答案比 closed 更具体的结局，同 merged 先例）・closed=true→"closed"・closed=false→"open"；closed 缺失（schema Boolean! 竟缺＝半截）→Unavailable。**零 schema 改动**：URL 第三段 `discussions`→Kind.Discussion・存库短名 "discussion"・CanonicalUrl 扩臂；v11 kind TEXT 现成，CurrentVersion 保持 12；未配 Token 不发请求（GraphQL 必须认证）。**状态签四臂**：answered→已解决・merged→已合并・closed→已关闭・弃元→开放（空不虚报）；新键 issue.state.answered 三语。**kind 徽标（既有缺口的诚实修）**：清单三族视觉不可分→非主族标出身（PR→「PR」・讨论→「讨论」），issue 主族不标（主族默认）；新键 issue.kind.pr・issue.kind.discussion 三语。六臂回执全复用；merged 追问只对 PR（既有闸门不动）。
- 落地：IssueBookmark.cs（Kind.Discussion＋短名 discussion〔ToStorage/FromStorage 三臂〕＋CanonicalUrl discussions 臂＋解析器第三段＋State 值域注释留史）・GitHubClient.cs（GetDiscussionAsync〔未配/形状不对→Unavailable 不发请求；非 200→Unavailable；坏 JSON catch→Unavailable；Ok 判据＝title 非空且 Closed.HasValue；NOT_FOUND 证据在 errors〕＋GraphQL camelCase JsonOpts〔WhenWritingNull〕＋DiscussionQuery 常量＋信封模型五颗〔envelope/data/repo/error/discussion——Author 复用 GitHubUserApiModel〕）・IssueBookmarkActions.cs（主查询按 kind 分发〔discussion→GetDiscussionAsync，其余→GetIssueAsync——kind 以 URL 入口为准的钉子不动〕＋状态签四臂＋kind 徽标）・UiStrings.cs（issue.state.answered／issue.kind.pr／issue.kind.discussion 三键三语）・IssueBookmarkTests.cs（节 A discussion 解析＋ToStorage 往返・rejects 名单 discussion 翻案；节 B3 GraphQL 九例；节 C kind 三族隔行〔集合判据〕・Row 助手 Url 三臂）・IssueBookmarkUiGateTests.cs（键 14→17・Fourteen→Seventeen・状态签 ThreeArms→FourArms・节 F 两例：GraphQL 分发先问后落＋kind 徽标点名而 issue 主族不标）。
- 验证：build 0 错 0 警（三次均一次过）・定向首轮 54/55（1 红＝同编号三族次序断言过拟——查询只 ORDER BY number、tiebreak 是索引扫描副产品，测试改集合判据留史〔次序不是承诺面〕）→定向 55/55（新增十三例全绿：引擎十一＋词门节 F 两）→全量首轮 2 红 7622 绿＝两发现（活指针 census 19→20〔P-6 老文字的行号引因 GitHubClient 头部插行落空——按片86 口径换方法名锚止漂回 19〕＋I18n ja=zh 名册少一颗〔issue.kind.pr 三语同形＝PR 全球通用缩写，补理由入册留史〕）→修后全量 **7624/7624 一次过（新基线＝7611＋13）**・full_321b.trx・docgates 26/26・census 只 A 0 颗・只 B 0 颗（fallen 19 持平）・计数器 317/317/7 VERDICT OK。✅ push 授权（「我全部授权」）。
- 下一刀候选：P-317 余下（gist 收藏〔顶层实体不挂 repo・宿主待议〕）或收口评估；⑮体检・㉔规则引擎排后。

## 二百零五、片322：P-317 收口评估——㉘ issue 收藏五刀兑现盘点＋gist 切出另立 P-318（顶层实体三处不搭挂靠模型·宿主待议）
- 收口评估（正本＝账本 P-317 收口评估段＋P-318 块）：十强⑧的立项承诺「研究某项目时遇到的那些值得长期追的 issue/PR，GitHub 没有任何『收藏这颗 issue』的动作」——五刀全落兑现（引擎/界面/PR merged 追问/孤儿清扫含 v12 根修/discussion GraphQL）；issue/PR/discussion 三族闭环：贴 URL→解析定门→归属检查→三态查询→状态签四臂→幂等刷新→挂空行清扫，全链有证人钉着。
- gist 切出裁决：gist 在「收藏」这个用户动词上与 issue 同族，但结构上是**顶层实体**——P-317 的挂靠模型 (item_id, kind, number) 对它三处不成立（无 repo 宿主可挂〔条目卡是 repo 卡〕・编号是 hash 不是数字・URL 域 gist.github.com 不走 repo 路径），塞进 P-317＝为凑族而扭曲模型；且宿主（哪里贴 URL/清单长在哪）是产品级决定→按「宿主待议」切出另立 **P-318**，P-317 按三族闭环收口翻牌 ✅。
- P-318 立项（顶层实体收藏・宿主三候选待用户拍板）：(A) 全局收纳面（主窗一处不挂卡的入口＋清单——最贴结构但要新开界面宿主）／(B) 复用既有宿主（命令面板/快捷键入口贴 URL，清单与健康页或设置页同层）／(C) 不做（gist 更像片段/剪贴板宇宙，真需求出现再动工——裁不做即闭票）；⛔(D) 挂 repo 条目卡（无从属关系＝假纵深，排除项防将来绕回）。已知事实文档背书未实测（URL 形 {user}/{hash} 可省 user・REST GET /gists/{id} 在册〔片321 教训：动工前真机补探测〕・description 可空＝无名 gist 常见・secret 只 owner 可见＝别人的 secret 链接 404 与不存在同 arm）；存储形状跟着宿主走（独立表还是新来源），⛔ 抢跑。
- 验证：纯记账刀（零代码零测试改动）——census 只 A 0 只 B 0（fallen 19 持平）・计数器 **318/318/7 VERDICT OK**（P-317 翻牌 ✅＋P-318 新立）・docgates 26/26・全量 **7624/7624**（full_322a.trx，基线不动）。✅ push 授权（「我全部授权」）。
- 下一刀候选：十强第九位⑮卫生体检（P-318 宿主拍板前 ⛔ 动工）・㉔规则引擎排后；P-318 等用户拍宿主。

## 二百零六、片323：⑮ star 卫生体检·第一刀——fork/上游两腿落库＋fork 链归并判据（P-319 立项动工·引擎半刀不出界面）
- 转场：㉘ issue 收藏五刀收口（片322）＋P-318 gist 宿主拍板「先挂着」→按十强序转场第九位⑮卫生体检（排序裁决定位＝「巡检数据上长出来的清理工具」）。⑮承诺三件：fork 链归并／功能重叠提示／重复清理一键报告；本刀只做第一件的引擎半刀。
- 落地六件（正本＝账本 P-319 块）：payload 两腿（GitHubStarApiModel.Fork/Parent＋新模型 GitHubRepoParentApiModel）・meta 两腿（GitHubStarMeta.Fork/ParentFullName——extra_json 吸
- 未实测口径：starred 列表对 fork 是否内嵌 parent 对象——按文档在、未实测；缺了走「数据不足」优雅降级，动界面刀前照片321 前置探测先例真机补一轮。
- 验证：build 0/0 一次过；定向 33/33（新 14 首轮全绿）；全量 **7638/7638 一次过（新基线＝7624＋14）**・full_323a.trx；docgates 26/26；census 只 A 0 只 B 0（fallen 19 持平）；计数器 318/318/7 V
- 下一刀候选：P-319 第二刀（归并候选读出出面——读模型接仓库查询＋界面/处置入口）或重叠提示引擎（topic/language 聚簇）；㉔规则引擎排后；P-318 等用户拍宿主。

## 二百零七、片324：⑮ star 卫生体检·第二刀——归并候选读出面（仓库瘦查询＋TryReadJson＋FromJson 现算＋设置页体检卡只报数）＋顺手修片298 巡检卡漏贴字缺陷
- 范围裁定（正本＝账本 P-319 落地段）：读出面＝仓库瘦查询＋字符串版解析入口＋FromJson 现算＋设置页体检卡（只报候选对数）；**不带处置**——归并动作语义＝产品裁决留后续刀，卡连按钮都没有（词门钉死）；体检只取在册行（stale=0——失联行归巡检）；SQL ⛔ 解析 JSON，仓库只交 extra_json 原文、解析只在 FromJson 一处。
- 顺手修（前置探查实锤）：片298 巡检卡状态行 StarHealthStatusText 从落卡起只有 x:Name 没人贴字——巡检四桶读数从未上过屏；本刀补贴字路由并双门钉死（StarHealthUiGateTests 加贴字例＋StarHygieneUiGateTests 同款例）。
- 关键坑（差点犯）：SetMessage 路由必须在 `_suppressSave` 早退**之前**——首贴那拍正在装载抑制窗口内，放后面就永远首拍空白（与 EyeRest/Extension/Data/Update 组同拍）。
- 落地九件：IItemRepository 签名＋NEW ItemRepository.Hygiene.cs（仓库读）・StarHygiene.cs（JsonRow＋FindForkMergesFromJson・坏行跳过）・GitHubStarExtra.TryReadJson 字符串版（TryRead(Item) 收口为委托）・NEW SettingsPageViewModel.StarHygiene.cs（数失败复用 staleCountFailed ⛔ 另立）・SettingsPageViewModel.cs 挂 fire-and-forget・UiStrings.cs 两键三语・SettingsPage.xaml 体检卡（无按钮）・SettingsPage.xaml.cs 双路由（体检新贴＋巡检补贴）・测试三件（体检节 C/D 十一例〔含真库 fixture 两例〕＋NEW StarHygieneUiGateTests 四例＋StarHealthUiGateTests 贴字例＋贴字门计数 20→22）。
- 验证：build 0/0 一次过；定向首轮 26/26→全量首轮 1 红（贴字门计数 20→22＝合法推进）→留史改期望→全量 **7652/7652 一次过（新基线＝7638＋14）**・full_324b.trx；docgates 26/26；census 只 A 0 只 B 0（fallen 19 持平）；计数器 319/319/8 VERDICT OK。
- 下一刀候选：P-319 第三刀——归并处置面（须用户裁决归并语义：留哪颗/unstar 还是本地删）或功能重叠提示引擎（topic/language 聚簇）；㉔规则引擎排后；P-318 等用户拍宿主。

## 二百零八、片325：⑮ star 卫生体检·第三刀——功能重叠提示引擎（topic/language 聚簇・「已 star 五个终端模拟器」的判据核・照片323 引擎半刀先例不出界面）
- 设计裁决（正本＝账本 P-319 落地段）：topic 是「功能」信号、language 是辅助信号，两 kind 各自聚簇互不掺和；只报簇（Kind＋Key＋ItemIds）⛔ 排序 ⛔ 处置；阈值参数默认 3——立项句「五个」是修辞不是阈值（2 颗同 topic 泛撞太常见）；阈值归调用方，引擎不设下限不裁「哪些 key 值得报」（hacktoberfest 泛滥 topic 的取舍是界面刀的事）。
- 落地两件（全在 StarHygiene.cs＋StarHygieneTests.cs，读出面零改动——复用第二刀 GetStarHygieneRowsAsync 那条）：引擎（StarHygieneOverlapKind/StarOverlapRow/OverlapFinding/FindOverlaps/FindOverlapsFromJson＋私有 ParseHygieneRows 共用解析段——两 FromJson 同走 TryReadJson 唯一入口，FindForkMergesFromJson 签名语义不变）＋测试十二例（节 E 内核九：大小写不敏感・同 topic 混写同簇・重复 topic 计一次・默认阈值三两臂・空清单不抛等；节 F FromJson 三：原文现算・坏行跳过・空集不抛；ItemIds 全集合判据——次序不是承诺面）。
- 判据细节：OrdinalIgnoreCase（GitHub 名大小写不敏感，同 fork 归并先例）；同一行重复 topic 只计一次（坏数据不许虚增簇数）；白空 topic/null 语言跳过（数据不足不假装）。
- 验证：build 0/0 一次过；定向 31/31；全量 **7664/7664 一次过（新基线＝7652＋12）**・full_325a.trx；docgates 26/26；census 只 A 0 只 B 0（fallen 19 持平）；计数器 319/319/8 VERDICT OK。
- 下一刀候选：P-319 两判据的界面出面（重叠提示卡：宿主/词形/泛 topic 取舍待议）或归并处置面（须用户裁决归并语义）；重复清理报告＝第三件承诺未动工；㉔规则引擎排后；P-318 等用户拍宿主。

## 二百零九、片326：⑮ star 卫生体检·第四刀——重叠提示界面出面（用户拍板三裁：每簇一行・hacktoberfest 黑名单・分 kind 两键）
- 设计裁决（正本＝账本 P-319 落地段）：**每簇一行**（ItemsControl 行模板没有稳定 x:Name 走不进 LocText 换语言重贴名单 ⇒ 折中＝多簇折 `common.rawValue`＋`LocLines` 进单颗 TextBlock，视觉仍每簇一行、零新机制——照拖放回执 ComposeDropReceipt 先例）；**滤噪**＝黑名单只收 hacktoberfest（引擎中立不裁 key 的片325 裁决不动摇，取舍住 VM 界面侧）；**定序**＝簇大小降序＋同大小 key OrdinalIgnoreCase 字母序（引擎不排序，序住界面）；**词形**分 kind 两键三语（英文 star(s) 括号形照 pair(s) 先例绕 Tight 复数门）；全显不截断、行不带按钮不可点（只报不处置延续）。
- 落地五件：VM 分部（StarOverlapStatus/HasStarOverlapNotice/ComposeOverlapNotice——滤噪定序美化三件事＋RefreshStarHygieneAsync 同批 rows 顺手聚簇零第二次查询・0 簇 null 不显示・数失败置 null）＋SettingsPage.xaml 第三颗 StarOverlapStatusText＋xaml.cs 贴字路由（`_suppressSave` 早退之前）＋UiStrings 两键三语＋词门（StarHygieneUiGateTests 键 2→4＋滤噪定序折行新例含两颗反钉〔⛔ 另立透传折行键・⛔ 黑名单塞回引擎〕＋贴字段数 22→23）。
- 顺手对账两颗（各红一次）：① 片326 体检卡加行平移 SettingsPage.xaml ⇒ 账本 P-203 结案段念 `SettingsPage.xaml` 的那颗 `:1419` 旧号被挤落空（fallen 19→20・只读复称尺 bin/WI37C/tmp/fallen_census_326.py 点名）⇒ 删号留锚（改念 `x:Bind ViewModel.ScoreGradeText` 逐字串＋更正注）；② 英文 `{0} stars`×2 中 RssPlural Tight 门（96↔94）⇒ star(s) 改口。
- 验证：build 0/0；定向 52/52→全量首轮 2 红（各有来历）→改口后全量 **7665/7665 一次过（新基线＝7664＋1）**・full_326b.trx；docgates 26/26；census 只 A 0 只 B 0（fallen 19 复原）；计数器 319/319/8 VERDICT OK。
- 下一刀候选：P-319 归并处置面（须用户裁决归并语义：留哪颗/unstar 还是本地删）或重复清理一键报告（先澄清范围：纯报告还是带一键动作）；㉔规则引擎排后；P-318 等用户拍宿主。

## 二百一十、片327：⑮ star 卫生体检·第五刀——重复清理报告＋一键清理（用户拍板三裁：报告＋一键清理・一次列表全呈上・每对人工选）
- 设计裁决（正本＝账本 P-319 落地段）：**报告＋一键清理**（带动作）＋归并语义＝**每对人工选**（App 只提供入口与工具，⛔ 替用户扔东西——与「引擎中立」裁决同构）＋弹窗形状＝**一次列表全呈上**（用户三问三选，弃「三键逐对串行」备选）；真清理必然动 GitHub 账号——「清理只本地删不 unstar＝下轮同步原样拉回」，执行唯一腿＝GitHubClient 的 SetStarredAsync（热榜 Star 同 API・已有测试七例）；unstar 后**本地行不动**（巡检闭环收尾：下轮同步→已取消星桶→巡检卡一键清，全现成）＋会话内过滤名单垫窗口期（不落库・同步前重启会重现＝回执交代「再点一次即可」）；单对失败不带走整批（try 在循环内）；全跳过也回执（零也是数）。
- 落地五件：NEW StarMergeCleanDialog（Helpers——每对三颗 RadioButton：跳过〔默认〕/留 fork/留上游・ShowContentAsync 承载〔去重键 clean-star-merges〕・Esc/关闭＝null 一项不动・弹窗只收选择不执行・高度按对数 clamp）＋VM 分部扩（_lastMergeFindings 滤后候选＋_mergeUnstarredNames 会话过滤名单＋HasMergePairs 按钮可见性＋CleanStarMergesCommand——执行/回执三数/重数全在 VM・⛔ 本地删行三反钉）＋SettingsPage.xaml 清理入口按钮（Grid 两列照巡检卡 cleanMissing 先例・i18n:LocText.Key 贴词＋x:Bind Command＋HasMergePairs 可见性・零 code-behind＝贴字段数 23 不动）＋UiStrings 八键三语（mergeCleanOpen/Title/Body/KeepFork/KeepUpstream/Skip/Go/Done——英文 star(s)/pair(s) 括号形绕 Tight 门）＋词门重钉（片324「只报数不处置」两颗反钉〔卡块⛔ Button・VM ⛔ RelayCommand〕改口：⭕ 恰一颗入口按钮三条绑线点名＋恰一条命令；新例 MergeClean_ListAllPairs_EachPairHandPicked_LocalRowsUntouched：RadioButton 在场・默认全跳过・⛔ mergeCleanAll 一键全清键・执行唯一腿 SetStarredAsync 点名・failed++ 单对记账・本地行不动三反钉〔DeleteBySourceId/DeleteProbedStaleStars/DeleteLocalItem〕・取消 null 一项不动）。
- 前置探测（真库只读）：196 颗在册 githubstar・0 fork 键（meta 全是第一刀前旧腿）⇒ 零候选＝合法空态不阻塞〔**片328 更正**：这颗「0」是 probe 口径 bug——查的是小写 `fork` 而库键是 PascalCase `Fork`，实为 **190/196 颗带 Fork 键**；fork=true 仅 1 颗（tabris17/traynard・ParentFullName=null——starred list API 不内嵌 parent，真机实锤）〕；unstar API 腿现成（GitHubClient 的 SetStarredAsync・热榜先例）；**词门界标自误一颗**——新例首轮把截取界标改成「starOverlapLanguage 键」，但重叠行键本就不在 XAML（VM 现算），改回原「第一颗闭合 Border」界标即绿（界标只认 XAML 里真有的字符串）。
- 验证：build 0/0；定向首轮 77 例 1 红（上述自误）→77/77→全量 **7666/7666 一次过（新基线＝7665＋1）**・full_327a.trx；docgates 26/26；census 只 A 0 只 B 0（fallen 19 持平）；计数器 319/319/8 VERDICT OK。
- 下一刀候选：⑮三件承诺齐（P-319 仅余真机实测挂账：parent 臂真值＋清理面真候选，等下次真机同步）→十强收官位㉔规则引擎（或按需插队）；P-318 等用户拍宿主。

## 二百一十一、片328：⑮ star 卫生体检·真机走查收口＋修正三刀（弹窗被盖按钮灰死锁 UX 缺陷修复／starred payload 不内嵌 parent 实锤＋补拉刀／probe 口径更正）
- 真机走查（片327 五刀上真机・九条链全过）：①体检读数 1 对 ✓②清理按钮现形 ✓③弹窗内容全对（对名/三选/默认跳过）✓④单选互斥（PIL diff 证实）✓⑤Esc 取消无 toast ✓⑥提交路径（假仓库 404→failed=1→InfoBar 回执与 mergeCleanDone 三语模板吻合）✓⑦命令结束按钮恢复白（maxv 255 vs 灰态 159）✧⑧删临时对重进设置页回 0 对＋按钮 Collapsed ✓⑨库回归 196 颗原数 ✓——临时候选对用独特 source_id INSERT 造、验完 DELETE、先备份库。
- 真机抓出三处（本刀全修）：
  - **①弹窗被盖按钮灰死锁（UX 缺陷实锤）**：dialog_esc 走查脚本 SetForegroundWindow(主窗) 把弹窗压到主窗后（弹窗没关）→命令挂 await ShowAsync→RelayCommand 默认 CanExecute=false→按钮灰死锁→CenteredDialog「置顶已有窗口」的找回通道被灰挡死（只能 Alt+Tab）。**修复**＝`[RelayCommand(AllowConcurrentExecutions = true)]`——重入那一发被 `_openByKey` dedupe 顶回已有弹窗并立刻返回 Cancelled→干净退出不重复开窗（安全论证记 XML doc；真机复现路径 SetForegroundWindow+SW_RESTORE 弹回验证过内容状态保持）。
  - **②starred payload 不内嵌 parent（文档口径与实机不符・实锤）**：真库 190/196 颗带 Fork 键、唯一 fork=true 行（tabris17/traynard）ParentFullName=null——fork 位真带、parent 臂在 starred 腿断供是常态，P-319 归并判据「上游全名」那腿永久空转。**补拉刀三件**：`GitHubClient.GetRepoParentAsync`（GET `/repos/{repo}`・`GitHubRepoId.Normalize` 防注入〔同 SetStarredAsync 先例〕・三态 null：404/429/5xx/坏 JSON/fork=false 复验不采信/未配 Token/形状不合法・网络层异常上抛〔口径同 ProbeRepoAsync〕）＋`GitHubSource.FetchAsync` 循环补拉（**parentFetchBudget=10 颗/轮**——防「收藏全是 fork」的账号把每轮同步打成几十上百请求打限流；fork=true 且 Parent.FullName 空才拉；304 轮零条天然不触发；失败静默＝「不知道」语义不变、下轮接着试）＋`MapToItem` 第三参 `parentOverride`（补拉结果优先于 payload・映射层仍只一处写 meta〔不另起第二个写点〕・空串归 null——meta 里「上游缺」只有 null 一种形状）。
  - **③probe 口径 bug 更正**：片323/327「0 fork 键」系 probe 查小写 `fork` 而库键是 PascalCase `Fork`——实为 **190/196 颗带 Fork 键**；三账旧句已加更正注（史实原样＋更正钉新口径）。
- 测试（＋18）：NEW `GitHubParentFetchTests` 三节——GetRepoParentAsync 三态七例（成功/fork 位复验不采信/200 缺 parent/非成功态 Theory 四参/坏 JSON 不抛/未配 Token 零发送/形状不合法零发送）＋MapToItem override 四例（override 进 meta/payload 兜底白拿/override 优先/fork 门连 override 一起丢）＋FetchAsync 补拉四例（fork 无 parent 走 /repos 补拉落 meta/404 静默保持 null/非 fork 零单仓调用/12 颗 fork 只发 10 发＝预算上限）＋`StarHygieneUiGateTests` attribute 计数改口（`[RelayCommand]`→`[RelayCommand` 前缀计数＋`AllowConcurrentExecutions` 逐字断言——测试工程 ⛔ 引用 StarMark.UI 故走 SourceGate 文本门）。
- 验证：build 0/0；全量 **7684/7684 一次过（新基线＝7666＋18）**；docgates 26/26；census 只 A 0 只 B 0（fallen 19 持平）；计数器 319/319/8 VERDICT OK。
- 下一刀候选：⑮收官（真机实测挂账全清）→十强收官位㉔规则引擎（开刀前问方向）；P-318 等用户拍宿主。

## 二百一十二、片329：⑭ 跨源规则引擎·第一刀——引擎半刀（P-320 立项动工·评估器＋引擎＋台账＋设置页回执）
- 转场：⑮三件承诺＋真机走查收口（片328）→按十强序进场收官位⑭规则引擎（立项句「同步收藏时按语言/主题等条件自动打标签、建待办」）；用户三裁（question 拍板）：引擎半刀（RuleEditorView＝下一刀・规则暂只能手改库）／动作集 add_tag＋add_todo／同步后自动＋手动全量（同一发 RunAsync）。
- 落地（正本＝账本 P-320 块）：数据面两入口（ApplyRuleTagsAsync 免墓碑变体＋GetRuleScopeItemsAsync 候选面 hidden=0 AND stale=0・接口注释正本）＋NEW RuleRepository（Data 独立小仓不进 IItemRepository：GetEnabledRulesAsync 坏 JSON 跳过／GetSucceededRunKeysAsync 只查 ok／AddRunsAsync 一连接一事务）＋NEW RuleEvaluator（Core\Rules 纯函数：九算符＋AND/OR・空组=false・数据不足/类型不匹配=false 不抛・OrdinalIgnoreCase・now/now-Nd 锚・**ne 加 Comparable 类型对齐门**——「不等」与「比不了」两回事，防「title ne 123」写错值对全库判 true）＋NEW RuleEngine（每轮全量评估＋rule_runs 台账防重：ok 不再触发・error 下轮重试・删标签不回打〔免墓碑＋台账合围〕・SemaphoreSlim 重入跳过・除入口取消外不抛・MaxScopeItems=5000・add_tag 先收集后批量・add_todo＝EnqueueAsync 非 star 空转成功）＋挂线 3.2g（DI 两行＋SyncCompleted＋启动延迟 30s・照 3.2d/e/f 三先例）＋UI（NEW SettingsPageViewModel.Rules 五态回执 done/skipped/none/unavailable/failed＋设置页规则引擎卡＋词表三语 7 键＋贴字路由 `_suppressSave` 早退之前）。
- 预算裁决一颗：rulesNote 说明行被 SettingsNoteTrim 700 字预算拦下（716>700）→按片301 自动标签卡先例整行删（「加一条得先说清哪一条该被挤掉」）——UiStrings 7 键、词门反钉 ⛔ 长回卡与表，「随同步自动跑」由回执交代。
- 测试（＋37）：NEW RuleEvaluatorTests 21（九算符・AND/OR・空组・now 锚・JsonElement 归一・ne 类型不匹配 false）＋NEW RuleEngineTests 10（真库临时库：免墓碑＋台账防重・删标签不回打・幂等空转照记 ok・add_todo 一轮一次・非 star 空转成功・hidden/stale 出作用域・空组零触发・未知动作 error 重试・坏 JSON 不杀好规则・零规则安静）＋NEW RulesUiGateTests 6（7 键三语・机器事实键槽位・XAML 卡块截取＋rulesNote 反钉・VM 恰一命令 LocMessage 属性＋SetMessage 门・挂线门 DI 两行＋SyncCompleted＋ruleEngine.RunAsync 恰 2 处）＋四门计数 dated 推进（词门 23→24・stale 6→8/health 6→7・BeginImmediate 24→25〔AddRunsAsync 台账批写〕・latest_release_at 6→7〔Items.cs〕）。
- 验证：build 0/0；定向 137/137（五颗被踩门全修：I18nWiring rulesNote「下一版」承诺删・SettingsNoteTrim 预算・StaleBookmark・SyncWriteTxn・RepoActivity）；全量 **7721/7721 一次过（新基线＝7684＋37）**；docgates 34/34；census 只 A 0 只 B 0；计数器 320/320/9 VERDICT OK。
- 下一刀候选：RuleEditorView（⑭第二刀——开刀前 question 问方向/宿主/词形）；P-318 等用户拍宿主。

## 二百一十三、片330：⑭ 跨源规则引擎·第二刀——规则编辑器（P-320 RuleEditorView 落地·列表＋JSON・完整增删改）
- 转场：⑭第一刀（片329）余下项进场；用户三裁（question 拍板）：宿主＝独立窗口（不碰设置页 700 字预算与贴字段数 24 门）／形状＝列表＋JSON（嵌套 AND/OR 表单罩不住・JSON 是诚实形状）／范围＝完整增删改（RuleRepository 补 CRUD 腿）。
- 落地（正本＝账本 P-320 落地段）：RuleRepository 补四腿（`RuleRowRecord` 原文往返——编辑器要修的恰是那段 JSON 本身＋`ListRulesAsync` 含停用与坏 JSON 行照列〔与引擎读面相反口径：坏行恰是要修的那行〕＋`AddRuleAsync` 单 INSERT・priority=0・last_insert_rowid 同连接＋`UpdateRuleAsync` IMMEDIATE：改条件/动作同事务清该规则 rule_runs〔**台账跟着规则走**：防重拦同一份规则的重复触发・⛔ 拦用户改规则；只改名/启停不清〕＋`DeleteRuleAsync` IMMEDIATE：先删 runs 再删 rules〔FK 每连接 ON 不清必撞〕）＋NEW `RuleEditorView`（代码构建窗照 WidgetAppearanceEditor 骨架但**保留原生窗框**——JSON 编辑要缩放；static `Window? _open` 名册去重；窗口标题复用 rulesTitle〔同一件东西一个名字〕；保存前解析门与仓储同一套 JsonSerializerOptions——坏 JSON ⛔ 落库；坏关窗确认〔AppWindow.Closing 先拦 e.Cancel→ConfirmAsync 确认丢弃→真关・Esc 同路〕；删行确认；`Locale.Changed` 成对挂摘〔回执「键＋实参」按信箱重贴・⛔ 回库〕；ThemeManager.Apply＋TrackForThemeSync）＋VM +`OpenRuleEditorCommand`（只开门 ⛔ 复制编辑逻辑・编辑器自拿同一颗 DI 单例）＋SettingsPage.xaml 规则卡水平两按钮（立即运行＋管理规则…・零 code-behind）＋词表三语 19 键（rulesManage＋rules.editor.* 18——机器事实键 badJson/saveFailed/deleteFailed/loadFailed 各一槽）。
- 测试（＋17）：NEW `RuleRepositoryCrudTests` 8（真库：原文往返/排序/停用坏 JSON 照列/新 id 不重/改 JSON 只清该规则台账/改名启停不清/删连台账/缺 id 不抛）＋NEW `RuleEditorViewGateTests` 9（18 键三语逐颗・槽位・标题复用反钉〔⛔ rules.editor.windowTitle 二份措辞〕・仓储四腿点名・清台账判据源码形状・解析门同配・订阅成对与重贴禁项〔⛔ ListRulesAsync 回库〕・名册去重/脏确认/Esc・新卡安全空组模板）＋四门 dated 推进（RulesUiGate 键 7→8・按钮 1→2・命令 1→2；SyncWriteTxnGate BeginImmediate 25→**27**〔UpdateRuleAsync＋DeleteRuleAsync〕；LocaleSubscriptionPairGate 61|26|35|17→**63|27|36|18**〔新档 RuleEditorView.cs 一整档〕；I18nWiringGate 名册 16→17 档＋per-owner 块）＋I18nContract 中日同形豁免名单 +2（rules.editor.conditions「条件（JSON）」・rules.editor.save「保存」——日文照汉字写同族）。
- 顺手账：`待决策事项.md` 两颗指向健康趋势柱的 `SettingsPage.xaml` 行号指针（原 1368）被规则卡加行顶漂（census 19→21）→按口径换锚 1547（`Rectangle … AccentFillColorDefaultBrush`）回 19。
- 验证：build 0/0；定向 130/130＋词门连坐批 81/81（LivingSourcePointer 换锚后 13/13）；全量 **7738/7738 一次过（新基线＝7721＋17）**；docgates 34/34；census 只 A 0 只 B 0（fallen 19 保平）；计数器 320/320/9 VERDICT OK。
- 下一刀候选：真机走查规则卡＋编辑器（⑭ 收口前的维护期观察）；P-318 gist 宿主等用户拍板。

## 二百一十四、片331：⑭ 规则编辑器打磨刀——UI/UX 真伤与纸伤（P-320 延续·空态行挂树＋八颗修）
- 转场：用户拍板「继续，注意 UI/UX」——三步走依次全做：①编辑器打磨刀（本刀）→②真机走查→③全局 UI/UX 巡检（各成刀）；纸伤全修＋走读自查不设限。
- 真伤（走读自查撞见）：空态行（rules.editor.empty 那行指路话）建了、RefreshEmptyHint 也切了它的可见性，**却从没挂进可视树**——清单空时用户看见一片空白，「点新增建第一条」永远出不了屏；修＝listHost.Children.Add(emptyHint)＋顶部留白，门里立反钉（只切可见性不挂树＝切的是一棵不在屏上的树）。
- 八颗纸伤：①新卡「删除」钮语义歧义——未落库那张卡的钮按下去只是丢草稿，词与事不符→新键 rules.editor.discard（丢弃这张/破棄/Discard this・编辑器键 18→19），保存成功同颗钮改口「删除」；②Ctrl＋S 保存**焦点所在**那张卡（FocusedCard 沿可视树上溯认卡根・⛔ 猜「最后一张」）；③出错聚焦——缺名→名称框・坏 JSON→出错的那段（FirstJsonError 多带一颗框出来）；④回执分色——错误 Critical 红・成功 Success 绿（MainWindow.Status 同款刷子）・窗口级坏消息也走红；⑤防双击双写——SaveBtn 禁到 finally（新卡连按两下＝两行 INSERT）；⑥改字清成功族旧回执（「已保存」停在屏上＝谎报现状；错误族留着指路）；⑦JSON 框 Tab＝插两空格，Ctrl/Shift＋Tab 仍走焦点路（⛔ 把人锁死在框里）；⑧窗口地板——AppWindow 无原生最小尺寸，Changed 里缩穿 560×420（按缩放折算）钳回。
- 测试（＋5）：RuleEditorViewGateTests 五颗新 fact（空态行挂树反钉/丢弃语义改口/Ctrl＋S 与 Tab 缩进/回执分色＋聚焦＋防双击/窗地板）＋Keys 18→19（补 discard）。
- 验证：build 0/0（第一把红＝GetFocusedElement 返回 object 非 DependencyObject，as 一收即解；其余 31 错全是 XamlCompiler 连带）；定向六门连坐 158/158；全量 **7743/7743 一次过（新基线＝7738＋5）**；docgates 34/34；census 只 A 0 只 B 0；count 320/320/9 VERDICT OK。
- 下一刀：②真机走查规则卡＋编辑器（launch app・UIA 探针实走）；③全局 UI/UX 巡检；P-318 gist 宿主等用户拍板。

## 二百一十五、片332：⑭ 规则编辑器·真机走查（P-320 三步走第②步·六脚本全绿·十一项实证清单·零新伤）
- 转场：片331 打磨刀末项进场——三步走第②步：规则卡＋编辑器上真机（launch exe・UIA 探针实走）。
- 走查技术：无 pwsh→PS 5.1 纯 ASCII 脚本＋UTF-8 字串字典（ReadAllLines(UTF8) 绕 PS5.1 Set-Content CJK 坑）＋UIAutomationClient/Types（按钮 InvokePattern・页签 SelectionItemPattern・勾选 TogglePattern・编辑框 ValuePattern）＋SendKeys；备份先行（真库 starmark.db＋settings.json→db-backup-332・bin\WI37C 工作档不进 git）；测试规则禁用态保存（30s 启动延迟内引擎不会带它跑）・走完即删・真库回原态。
- 实证清单（六脚本 a–g・十一项全绿）：①⚙→拓展功能→规则卡（标题「跨源规则引擎」＋「立即运行」＋「管理规则…」）②编辑器独立顶层窗（标题＋原生窗框 Min/Max/Close 在）③**空态行挂树修复实证**（空清单指路话 offscreen=False——片331 真伤上真机）④新增规则→新卡三 Edit（空名/条件模板含 logic/动作「[]」）⑤**「丢弃这张」语义实证**（新卡钮词）⑥**Tab 缩进实证**（条件 JSON 框插两空格・探针后还原模板）⑦**Ctrl＋S 保存实证**（焦点在卡内 ^s→INSERT→「已保存。」回执上屏）⑧**保存后同颗钮改口「删除」实证**（词随事走）⑨删除→确认框「确定」→**空态回场实证**（删最后一条指路话回屏——挂树修复反向验证）＋Esc 干净关窗⑩**坏 JSON 红回执＋焦点跟错实证**（条件改 `{"logic":`→^s→「条件或动作不是合法 JSON：Expected depth to be zero…」全文上屏＋focused element 恰是坏条件框）⑪**脏关窗确认实证**（填名不保存→窗口 Close 钮→「有没保存的改动」弹框→「确定」→丢弃关窗・整链零落库）。
- 走查例外一颗・非产品伤：332f 尾脚本只在编辑器子树搜脏确认框而 miss（对话框宿主窗范围）→332g 全窗遍历＋Close 钮路实证全绿；Esc 干净路 d 步已证，脏确认与 Esc 汇合同一 ConfirmCloseAsync（SourceGate 有钉）。
- 零残留双验：走查前后 rules/rule_runs 均 0（测试规则删除闭环・脏卡整链不落库）；真库回原态。
- 零新伤：走查没抓到新的 UI 缺陷——③全局 UI/UX 巡检照计划进场。
- 下一刀候选：③全局 UI/UX 巡检（开刀前 question 问范围）；P-318 gist 宿主等用户拍板。

## 二百一十六、片333：⑭ 全局 UI/UX 巡检（P-320 三步走第③步·走读实锤五颗伤全修·用户实测反馈分诊·段二清单立·⑭主线收官）
- 转场：片332 真机走查零新伤收口——三步走第③步进场：全局走读巡检 UI/UX；P-320 本刀收官翻牌 ✅。
- **五颗伤（走读实锤·全修）**：F-1 PreviewHost 回执中英混排——UiStrings **16 新 preview 键**＋ShowFallback 签名扩可选 openText（LocMessage?）＋**9 调用点**全走 LocMessage.Of＋机器事实（路径·文件名·zip 清单行）走 common.rawValue＋zip 头行/省略行走 Locale.Fmt＋ShowText/ShowWeb 走 LocText.SetMessage（I18nContract 中日同形豁免 +2・EnglishLeftoverGate 新 fact＝ThePreviewReceiptsHoldNoChineseLiteralAtAll・Keys 名册 42→**62**）；F-2 主题钮 tooltip 三句写死→theme.tip.follow/light/dark 3 键＋LocText.SetToolTipKey 挂进重贴名单；F-3 BoardWindow 窗题写死英文（旧读 "StarMark Boards"）→boards.windowTitle（StarMark 画板/Boards/ボード）＋LocText.SetWindowTitle（BoardWord 门⑤名册 33→**34 颗**・改名 ThirtyThree→ThirtyFour・门⑦窗题 zh 列开口子——窗题与目录名两概念在 zh 撞形・目录名身份口径一颗没松）；F-4 CanvasHotkeyPanelWindow 快捷键名字列 DisplayMessage 串直排→LocText.SetMessage（DisplayMessage ?? common.rawValue 兜底）；D-1 AI 两应用入口（AiApplyAll_Click/AiApplyGroup_Click）无共享闩→`_aiApplying`＋ApplyAsync 体内闩（538 进・563 出・AiSettingsWiringGate 新 fact＝BothApplyEntriesShareOneLatchSoConcurrentRunsCannotClobberThePendingPlan）。
- **修后两红各有来历（全量首轮 7745 中 2 红）**：①RssPlural 候选 94→95＝zip 头行英文列 "{2} entries" 犯「计数邻复数」形→按家族正修法改 label 形 "entries: {2}"（**冻结 94 ⛔ 改大**——变多＝新句犯同一件事）；②TestPointer 抓到 BoardWindow 注释里门⑤旧名引用（本批改名 ThirtyFour 后落空）→引用跟名。
- **首跑插曲**：全量 build 被 MSB3026 文件锁挡——锁源＝运行中 app・**进程名＝StarMark.UI**（⛔ 杀 StarMark 名——查无此进程）；杀对名重 build 0/0。
- **用户实测反馈分诊（question・1-12 点）**：九过（1/2/3/4/5/6/8/10/12——含 120x30 地板正常读）＋两红（**点7 RSS 删除无确认**・**点9 三颗小组件没看到**）＋一黄（**点11 大部分弹窗不能 Esc 关**）；另有 C（「Ctrl K」悬停字排查）/D（快捷键设置覆盖）/A（顶栏按钮样式统一・齿轮 emoji 换图标）/E（命令面板背景＋键盘滚动跟随）/B（star 曲线改 GitHub 热力墙）。**段二 bug 优先序（用户拍板）**：C→点9→点11→点7→D→A→E；B→**P-321 后置**（新立・修完段二再说）。
- **验证**：build 0 错 0 警；定向九族 257/257→修红后 69/69；全量 **7745/7745 一次过（新基线＝7743＋2 新 fact）**；docgates 34/34（**六类显名滤镜**——宽口径 `~Ledger` 会咬到方法名含 Ledger 的 8 颗杂音〔Rule/Ai 族〕共 42・⛔ 用）；census 只 A 0 只 B 0；count 复称 **321/321・312 结／9 开** VERDICT OK（测试时点 320/320/9→P-320 翻牌＋P-321 新立）。
- 下一刀候选：**段二 bug 序**＝C「Ctrl K」悬停字排查→点9 小组件去向→点11 Esc 普查→点7 RSS 删除确认→D 快捷键设置覆盖→A 顶栏按钮样式统一→E 命令面板背景＋键盘滚动跟随；P-321 热力墙后置；P-318 gist 宿主等用户拍板。

## 二百一十七、片334：段二第一刀——C「Ctrl+K」悬停字排查与修复（RootGrid 加速键自动 tooltip・行号中性编辑教训）
- 转场：段二 bug 序（§二百一十六）第一项 C 进场——用户反馈「悬停看到多余的 Ctrl K 字样」。
- **排查链（静态全空转）**：全仓无「Ctrl K」上屏句——词表（含 Ctrl 的句只有 Ctrl+Z/Y/S/C/Enter/Alt 正当键提示家族）・XAML 直写只有注释・HotkeyDisplay 恒全形「Ctrl + Alt + K」・HotkeyBindings 默认表无裸 Ctrl+K（画布批全 Ctrl+Alt+字母）・tooltip 组装点无一拼手势・palette 三句干净。空转正因＝那行字**运行时框架生成**，源码 grep 不到。
- **正身（框架行为实锤・微软文档「Usability affordances」节）**：挂了 KeyboardAccelerator 的控件悬停时**默认自动亮出键组 tooltip**（*By default, when keyboard accelerators are declared, all controls … present the corresponding key combinations in a tooltip*；开关＝KeyboardAcceleratorPlacementMode＝Auto|Hidden）。本 app 唯一加速键＝Ctrl+K 挂整面 RootGrid（Window 不是 UIElement 挂不上）——主窗随处悬停（命中没被上层控件吃掉的地方）蹦一颗多余「Ctrl+K」＝报障正身。
- **修法**：RootGrid＋`KeyboardAcceleratorPlacementMode="Hidden"`（框架自己的开关：只藏自动 tooltip，加速键照常）＋注释记账；CommandPaletteGateTests 新 fact＝TheRootGridAcceleratorSuppressesTheAutoTooltipTheFrameworkPopsOnHover。
- **一红有来历**：初版编辑令 MainWindow.xaml 全档下移 5 行→LivingSourcePointer 落空棘轮 19→**20** 红（`MainWindow.xaml:127-137` 区间指针尾端落上原 132 行的空行——Fallen 判据＝超界或端点空行）；正修＝**行号中性**：改动压回原 11–14 四行内（属性并入 11 行・说明并进原三行注释），15 行以下逐字复位→棘轮回 19 绿。顺带口径：该档 census/Read＝LF 切＝315 行・PS 5.1 Get-Content 报 295（编码怪癖——⛔ 拿它数行）。
- **验证**：build 0/0；定向 CommandPaletteGateTests 8/8（7＋1 新）＋新 fact 单验 1/1；全量首轮 1 红（上段）→复跑 **7746/7746 一次过（新基线＝7745＋1 新 fact）**。
- 下一刀候选：段二序第二项＝点9「三颗小组件没看到」排查；余队＝点11 Esc 普查→点7 RSS 删除确认→D 快捷键设置覆盖→A 顶栏按钮样式统一→E 命令面板背景＋键盘滚动跟随；P-321 热力墙后置；P-318 gist 宿主等用户拍板。

## 二百一十八、片335：段二第二项——点9「三颗小组件没看到」全链排查收口（走查洗清・用户复测四步全过・P-322 新立）＋用户实测反馈原话补录＋标签页筛选条撤槽复原（P-302 甲①撤销・用户裁决）
- 转场：段二 bug 序（§二百一十六）第二项点9 进场；排查中用户三连问（A 项咋没修・标签栏上方空白・文件类型按钮太小）引出原话补录与新报障分诊。
- **点9 排查实录（只读取证・未动用户任何档）**：①家族全貌——WidgetKind 17 种（WidgetStorage 枚举）・三入口（托盘「桌面组件」子菜单・顶栏「组件」菜单・设置页）；②走查洗清——widgets.json 逐日首场日志在册 **12 颗恒定**（10/1→11/28 每天钉住）＝11/27-28 走查没删过组件；③「没看到的三颗」正身＝**五种新组件从未启用**（计算器/世界时钟/倒计时/番茄钟/系统监控・全部历史日志零痕迹＝从未建实例非被删）＋「显示组件」只显示在册实例不会替用户新建；④时钟（Clock）实例 10/3 起在册・当晚 19:28 尚在・19:56 用户开显示时已不在（20:03 内存回收日志反推 19:58:56「隐藏组件」时恰 11 颗窗）＝用户自己会话内被拨掉・内容全空（0 待办/0 随记/0 链接）＝**零数据损失**；⑤DefaultLayoutId 空＋唯一布局「1」成员空＝「布局排除」病因排除；⑥显示链路无恙（当晚 11 颗窗全部正常亮起・日志逐一可查）。
- **用户复测四步全过**（勾时钟→出现・勾计算器/世界时钟→出现・显示组件→全在・取消勾选→消失）→**点9 就地结案（非 bug）**；顺手实锤的真风险＝取消勾选删实例连同内容零确认零提示→**P-322 新立**（用户拍板「立」・与点7 同族后置）。
- **用户实测反馈原话补录（片333 分诊丢了细节・本刀逐字入账）**：「1正常灰掉，2正常『没有结果』提示，3最多能缩小到大约120x30像素，此时剩下最小化/最大化/关闭三个按钮可交互，4正常有确认框，5正常有确认框，6正常提示『没能添加：地址是空的』，7无确认，8正常，9没看到，10正常，11测试点太多，但大部分都不能esc关弹窗，12测试点太多，但暂无发现问题；另外，主窗口顶部的『同步』『+』『？』『齿轮』『主题』等按钮样式不一致，大小不一致，位置不居中，设置按钮甚至是emoji；star习惯的月度曲线建议改为类似github提交频次墙那种形式，按颜色深浅表示数字大小；当前经常会在主窗口的某个区域弹出『ctrl K』的悬停字，你需要找一下是什么问题；当前添加的一些额外功能的快捷键无法在设置中找到和配置；ctrl+k的功能弹窗背景完全纯色，容易被底部文字干扰，且在使用上下的方向键选择到被遮挡的功能时，并没有自动移动，导致我还得用鼠标往下滑」。A 项细节正名＝**同步/+/?/齿轮/主题 五钮样式不一致・大小不一致・位置不居中・设置按钮是 emoji**（比「齿轮 emoji 换图标」的压缩标签丰富）；E 项细节正名＝**背景纯色易被底部文字干扰＋方向键选到被遮挡项不自动滚动跟随**。
- **标签页空白条（用户新报障「标签栏上方多了一块空白区域」・猜是标签过滤 bug 没修好）**：猜对了一半——正身＝P-302 甲①常驻状态条的空档态缺口：常驻槽在「有标签无筛选」时空态提示为 null（提示只在零标签时有字・TagsPageViewModel 的 EmptyHint 只认 Tags.Count==0）＝**纯空白 36px＋10 条**；波及面仅 TagsPage（MinHeight=36 常驻槽全仓独此一处）。**用户裁决「恢复原样不是让你恢复bug啊，只是UI要恢复」**→撤槽保修：Row 0 筛选条回原形（无筛选整条折叠・原形边距・Visibility 绑 HasActiveFilter），空态提示回云下方旧位（浏览态显示・筛选态隐藏・原注释原边距）；**甲② TryEnqueue 延迟与防崩全保留**（TagChipDeferralGateTests 三页同款 Theory 钉着），门事实重钉新形状＝TheTagsStripCollapsesWhenNoFilterIsSelected（原 TheTagsStripKeepsItsSlotWhenTheFilterToggles 退役）。
- **样式批节奏（用户拍板）**：A 顶栏按钮统一＋「文件类型/过滤条件按钮太小不显眼」（新报障・FontSize=12 Padding=8,4 混在工具栏）**按原段二序**——段二清完（点11→点7→D）再回来一起修。
- **验证**：build 0 错误 0 警告；定向 TagChipDeferralGateTests 4/4（Theory×3 延迟全保留＋新 Fact）；全量 **7746/7746**（基线维持・测试数不变＝重写非新增）；docgates 34/34；census 只 A 0 只 B 0；count **322/322・312 结／10 开 VERDICT OK**（P-322 新立）。
- 下一刀候选：段二序第三项＝点11 弹窗 Esc 普查；余队＝点7 RSS 删除确认→D 快捷键设置覆盖→A 顶栏按钮样式统一（原话细节已补录）＋文件类型按钮加大→E 命令面板背景＋键盘滚动跟随；P-321 热力墙后置；P-322 与点7 同族并刀候议；P-318 gist 宿主等用户拍板。

## 二百一十九、片336：段二第三项——点11 弹窗 Esc 普查（全仓弹窗面盘点・ConfirmAsync 刚开哑键实锤）＋一条腿根治：四颗弹窗工厂 Esc 统一交窗根 PreviewKeyDown 隧道（行号中性 16+/16-・新门 DialogEscGateTests 2 fact）
- 转场：段二 bug 序（§二百一十六）第三项点11 进场——用户实测原话「11测试点太多，但大部分都不能esc关弹窗」。
- **普查结论（先盘面再动手）**：全仓弹窗面六路——①自制底座 CenteredDialog 四颗工厂＝46 处调用点（弹窗主体）；②ContentDialog 仅存两处（GuideUi／SettingsPage.Health）DefaultButton=Close＝Esc 原生可关；③组件外观编辑器窗根 KeyDown 已通；④命令面板 Esc 挂输入框（开即聚焦＝主路通）；⑤截图标注层全无键盘＝全屏工作台非弹窗，⛔ 进本刀；⑥右键菜单/浮出＝WinUI 轻消失原生可关。
- **实锤**：ConfirmAsync 的 Esc 绑在 primary 按钮的 KeyDown 上、初始焦点程序化却在 cancel——弹窗刚开按 Esc 是哑的（点11「大部分」的正身：确认框是全仓删除/危险动作统一入口，颗颗哑）；PromptAsync 同族半哑（Esc 只挂输入框・Tab 进按钮够不着）；MessageAsync 脆（挂「知道了」按钮）；ShowContentAsync 已挂窗根但是冒泡版（子元素先吃键就截半路）。
- **修法（一条腿・行号中性）**：四工厂统一把 Esc 交 MountCore 挂在窗根的 PreviewKeyDown 隧道（隧道事件焦点在哪都先到根・子元素吞不掉）；Mount 透传 onEsc；旧子元素挂法全撤（box 只留 Enter・ok 只留 Enter・primary.KeyDown 整行删）；焦点纪律同批钉住＝确认框仍先聚焦 cancel・无按钮内容弹窗退回聚焦内容（无焦点窗收不到键盘事件隧道钩也哑）。CenteredDialog 档活档指针五颗（66／134／184／238／517・134/184 指空行＝落空存量）全程原位——16 插入／16 删除零净移逐颗复核。
- **新门**：DialogEscGateTests 2 fact＝①腿只一份（签名＋透传＋隧道钩字面・整档 Escape 字面恰一颗）；②四工厂各带 onEsc 实参点名＋grid.KeyDown／primary.KeyDown 计零＋焦点纪律。DialogWordGateTests 八门预核不破（只钉形参/贴词/窗高・不动按键路径）。
- **验证**：build 0/0；定向 DialogEsc＋DialogWord 10/10；全量 **7748/7748**（新基线＝7746＋2）；docgates 34/34；census 只 A 0 只 B 0；count **322/322・312 结／10 开 VERDICT OK**（维持）。
- 下一刀候选：段二序第四项＝点7 RSS 删除无确认；余队＝D 快捷键设置覆盖→A 顶栏按钮样式统一＋文件类型按钮加大→E 命令面板背景＋键盘滚动跟随；P-321 热力墙后置；P-322 与点7 同族并刀候议（开刀前 question 问形状）；P-318 gist 宿主等用户拍板。

## 二百二十、片337：段二第四项——点7 RSS 删除无确认修复（RssDelete_Click 前置 ConfirmAsync・文案两新键・缓存连坐实锤入句・新门 RssPageWiring ＋1 fact）
- 转场：段二 bug 序（§二百一十六）第四项点7 进场——用户实测原话「7无确认」。
- **实锤**：RssDelete_Click 点「删除」立即删源零确认；连带伤害＝RssPageViewModel.DropCachesOfDeletedSources 在删源后进 RSS 页时清掉该源全部缓存条目（误点一下＝整栏内容蒸发・已收藏进库不受影响）；XAML 889 行删除按钮 `Tag="{Binding}"` 直挂行对象。
- **修法（pattern 参照 DeleteEngine_Click・一颗腿不另造弹窗）**：RssDelete_Click 改 async 前置 CenteredDialog.ConfirmAsync——title＝settings.extend.rssDeleteTitle・body＝settings.extend.rssDeleteBody（含 {0} 源名＋「删除后缓存条目一并清掉・已收藏进库不受影响」＝缓存连坐明说）・按钮 dialog.delete/dialog.cancel・owner: App.MainWindow・dedupeKey "rss-source-delete"（连点防重）；`if (!confirm) return;` 后删流程体原样（Remove/Persist/EmptyHint/RefreshRssEnabled/RssStatus）。确认框走片336 根级 Esc 隧道＝刚开按 Esc 即关（点7 与点11 交叉验证）。
- **词表 +2 行指针预核**：UiStrings 四颗活档行号指针全活（1242／2114／2122／2867）；新键插 rss 家族区（rssRemoved 后）＝+2 下移・四颗新落点（原 1240/2112/2120/2865）逐行验过全非空＝零落空转换（census 无感）。SettingsPage.Rss.cs 的 51-53 区间指针在改动区上方不受波及；RssPageWiringGateTests 新 fact 挂档尾＝190 行旧指针不涉。
- **新门**：RssPageWiringGateTests ＋1 fact＝DeletingASourceAsksBeforeItPersistsTheLoss（ConfirmAsync＋两新键 Of＋if (!confirm) return＋顺序先问后删 IndexOf 钉＋RefreshRssEnabled 3 颗防弹窗顺走导航重算）；SettingsExtendWordGateTests Keys 32→34（＋rssDeleteTitle/rssDeleteBody 逐颗点名）＋ArgKeys ＋rssDeleteBody 1 槽＋fact⑤ 颗数钉 32→34。
- **验证**：build 0 错误 0 警告；定向 RssPageWiring＋SettingsExtendWord 两族全绿；全量 **7749/7749**（新基线＝7748＋1 新 fact）；docgates 34/34；census 只 A 0 只 B 0；count **322/322・312 结／10 开 VERDICT OK**（维持）。
- 下一刀候选：段二序第五项＝D 快捷键设置覆盖；余队＝A 顶栏按钮样式统一＋文件类型按钮加大→E 命令面板背景＋键盘滚动跟随；P-321 热力墙后置；P-322 与点7 同族候议（question 问形状）；P-318 gist 宿主等用户拍板。

## 二百二十一、片338：P-322 一刀收口——取消勾选组件删实例零确认修复（用户拍板三选一「删除／只隐藏不删除／取消」・第五弹窗工厂 ConfirmThreeWayAsync・两路勾选同门・设置页单实例移除同批・新门 WidgetDisableConfirm 4 fact・点7 并刀如约）
- 转场：片337 点7 收口后 question 拍板——P-322 趁热修（与点7 同族）・形状＝加第三选项。
- **实锤**：顶栏「组件」菜单（MainWindow.Menu.cs）与托盘子菜单（MainWindow.Tray.cs）取消勾选＝`SetEnabledAsync(kind,false)` 立删该类全部实例连内容（widgets.json 落盘・零确认）；设置页每实例「移除」＝`RemoveAsync(id)` 同族直删（SettingsPage.Widgets.cs）。
- **修法**：①CenteredDialog 第五工厂 `ConfirmThreeWayAsync`（次钮必点名・焦点先落取消・Esc 走片336 根级隧道・dedupeKey 去重・返回 HostedDialogResult）；②MainWindow 新 `ToggleWidgetsKindAsync(kind, item?)`＝Menu/Tray 两路同门（启用不经确认；Committed→真删・Secondary→HideKindAsync 只隐藏内容保留・Cancelled→不动＋菜单项 IsChecked 回拨真实状态）；③设置页 `ConfirmRemoveInstanceAsync`（ConfirmAsync 两选一・dedupeKey 按实例去重・先问后删）。
- **词表 +5（三语）**：widget.disableConfirmTitle/Body/HideInstead＋settings.widgets.removeConfirmTitle/Body；插入点在四颗 UiStrings 活指针下方或已验非空落点＝census 零转换。
- **新门与联动**：WidgetDisableConfirmGateTests 4 fact（先问后删顺序・两路同门・旧直通反钉・第五工厂纪律）；DialogEscGateTests fact② 四→五工厂改名＋第五 Mount 行点名；DialogWordGateTests fact① 四→五改名＋颗数联动（title 6→7・必选 message 2→3・primary/cancel 3→4・窗高 60 公式 2→3）；WidgetAppearanceWordGateTests 工厂默认字门联动（`LocMessage.Of("dialog.` 钉 5→7＝第五工厂 primary/cancel 两颗默认入计）。
- **验证**：build 0/0；全量第一把红 1 颗＝WidgetAppearanceWordGateTests.TheDialogFactorysOwnVerbsComeFromTheTable（第五工厂两颗默认字入计后旧钉 5 未跟・Expected 5 Actual 7），门钉 5→7 修正后全量 **7753/7753**（新基线＝7749＋4 新 fact）；docgates 34/34；census 只 A 0 只 B 0；count **322/322・313 结／9 开 VERDICT OK**（P-322 翻牌 ✅）。
- **余下（待用户裁决）**：组件窗自身三路 RemoveAsync（标题栏 ✕＝OnAppWindowClosing 转移除・CloseButton・窗内右键「移除此组件」）零确认直删——同族但语义不同（按 ✕ 的预期是「关掉」还是「删掉」：加确认／改隐藏／维持直删三选待拍板）。
- 下一刀候选：段二序第五项＝D 快捷键设置覆盖；余队＝A 顶栏按钮样式统一＋文件类型按钮加大→E 命令面板背景＋键盘滚动跟随；P-321 热力墙后置；组件窗 ✕ 语义 question；P-318 gist 宿主等用户拍板。

## 二百二十二、片339：段二第五项 D「快捷键设置覆盖」——Ctrl+K 命令面板进设置页可改绑（palette.toggle 窗内键・hub 分派同路・动态加速键三件套・新节 D 两 fact）＋全仓快捷键普查（全局全可改・表外唯一窗内键收编・控件内微键不入表清单）
- 转场：question 拍板——D＝「Ctrl+K 进设置页可改绑，且检查其他快捷键」；组件窗 ✕＝「改隐藏」两刀分做（片340 排队）。
- 普查（「检查其他快捷键」的正身）：全局热键全部已进设置页可改绑（All 驱动逐行渲染・合并表读写闭环）；表外唯一窗内键＝命令面板 Ctrl+K（本刀收编）；控件内微键不入热键表（Ctrl+Enter 搜索/随记・Ctrl+S 规则编辑器・Esc/方向键族＝控件私有键位非全局动作）；RegisterHotKey 无第二注册路径；总开关只挡注册不挡显示。
- 修法（hub 路线）：①Core：palette.toggle 进动作目录（常量＋All＋CategoryOf 归 Main＋DisplayMessage 走新键 hotkey.act.palette.toggle）＋出厂默认 Ctrl+K＋新判据 IsInWindowOnly（窗内键身份只此一颗）；②投影：GetRegisterableHotkeyBindings 先滤窗内键再走两道总开关闸＋SettingsStore 新命名出口 GetPaletteGesture（MainWindow 分部 ⛔ 读合并表字面——CanvasSwitch 投影闸钉死・窗内键出处只此一家）；③分派：HotkeyService 新公共入口 InvokeAsync（＝抽出的 RunActionAsync・DispatchAsync 重构共用同一条分派路——处理器/兜底/异常口径只此一份）；④App：RegisterHandler 登记处理器（TogglePalette 转 public）＋ApplyBindings 之后启动挂载（处理器登记完＝首按有人接）；⑤MainWindow.CommandPalette：动态加速键三件套（RefreshPaletteAccelerator 按合并表重挂〔重挂先摘旧〕・SuspendPaletteAccelerator 摘・MapInWindowModifiers 映射〔Alt→Menu・剥 NoRepeat〕）＋XAML 静态加速键块撤（六行换六行・行号中性）；⑥设置页三挂钩（录制先摘・录完按盘上那份重挂〔新键要等保存〕・保存后按新表重挂）；⑦词表三语 +1。
- 门：CommandPaletteGateTests fact② 改钉动态形状（GetPaletteGesture 命名出口・IsEmpty return・重挂先摘・InvokeAsync 分派）＋fact③ Between 锚改 RowDefinitions＋新节 D 两 fact（目录/默认/词表逐颗；IsInWindowOnly 滤投影＋挂钩计数钉〔摘 1 重挂 2〕）。
- 验证：build 0/0；定向 137/137；全量首轮 1 红（ClipboardSelector 默认键的 Alt 被编辑误丢・Ctrl+Alt+V 变 Ctrl+V・ClipboardSelectorGate 老钉当场抓获）复原后 **7755/7755 一次过（新基线＝7753＋2 新 fact）**；docgates 34/34；census 只 A 0 只 B 0；count **322/322・313 结／9 开 VERDICT OK**（维持）。
- 下一刀候选：片340＝组件窗 ✕ 改隐藏（用户已拍板「改隐藏」・右键「移除此组件」才真删）；余队＝A 顶栏按钮样式统一＋文件类型按钮加大→E 命令面板背景＋键盘滚动跟随；P-321 热力墙后置；P-318 gist 宿主等用户拍板。

## 二百二十三、片340：片338 余下项收口——组件窗 ✕ 改隐藏（用户拍板・眼睛按钮撤除 ✕ 兼任・孤儿键 removeTip 摘除・新门 WidgetCloseToHideGate 5 fact・I18nWiring 联动 21→20）
- 转场：片339 收口后按拍板开刀；细化 question 拍板＝撤掉眼睛按钮（✕ 兼任隐藏——两颗同功能按钮留一颗）。
- 实锤：标题栏 ✕（CloseButton_Click）与系统关闭路（OnAppWindowClosing）都直走 RemoveAsync＝顺手点一下 ✕ 就是这一整颗组件连内容从 widgets.json 蒸发（零确认・待办/随记/快捷入口全挂实例上随删随没）；与片338 修掉的取消勾选同族，但按 ✕ 的用户预期是「关掉」不是「删掉」。
- 修法（隐藏走既有机制・⛔ 另起出口）：①Chrome 两路 RemoveAsync→HideTemporaryAsync（实例保留・几何落盘・宽限期后可回收＝与「全部隐藏」同一套机制）；②眼睛按钮撤干净（XAML 节点＋HideButton_Click）；③✕ 提示条换 hideTip（文案三语改「隐藏（右键菜单可移除）」）＋removeTip 孤儿键摘除（摘前核过 UiStrings 活档行号指针全在删行上方＝零波及）；④真删入口维持＝右键「移除此组件」＋设置页（各挂片338 确认框）；⑤Lifecycle 段 doc 注释同步。
- 新门：WidgetCloseToHideGateTests 5 fact＝①✕ 隐藏（HideTemporaryAsync 点名・RemoveAsync 反钉）；②系统关闭路同改（_shuttingDown 直通排在 Cancel 前＝退出链不截・e.Cancel 钉）；③眼睛撤干净（xaml＋Chrome 双反钉）；④右键真删维持（removeOne＋RemoveAsync）；⑤tooltip 换键＋removeTip 摘除（xaml/UiStrings 反钉＋运行时 TryGet 双向）。I18nWiringGateTests ToolTipKey 联动 21→20。
- 验证：build 0/0（首跑 MSB3026＝App 22048 锁输出 DLL，停 App 再建・测毕重启）；定向七族 166/166；全量首轮 1 红（I18nWiring 21→20 预期联动）修正后 **7760/7760（新基线＝7755＋5 新 fact）**；docgates 34/34；census 只 A 0 只 B 0；count **322/322・313 结／9 开 VERDICT OK**（维持）。
- 下一刀候选：段二余队＝A 顶栏按钮样式统一＋文件类型按钮加大→E 命令面板背景＋键盘滚动跟随；P-321 热力墙后置；P-318 gist 宿主等用户拍板。

## 二百二十四、片341：段二样式批 A——顶栏五钮统一图标钮（用户拍板「全部统一为图标钮」・emoji ？/⚙ 退役・垂直居中・FileKindButton 完全同规格・新门 TopBarButtonUniformGate 3 fact・主窗计数联动 Key 28→27／ToolTipKey 9→12）
- 转场：片340 收口后开样式批第一刀；细化 question 拍板＝五钮「全部统一为图标钮」・FileKindButton「完全同规格」。
- 实锤（用户实测原话）：「主窗口顶部的『同步』『+』『？』『齿轮』『主题』等按钮样式不一致，大小不一致，位置不居中，设置按钮甚至是emoji」＋「文件类型/过滤条件按钮太小不显眼」——五钮三种形态混搭（同步＝文字钮・主题/组件＝FontIcon・？/⚙＝裸字符）＋TopBarButtons 缺垂直居中＋FileKindButton 12 号 8,4 混在 14 号工具栏。
- 修法：①五钮统一 FontIcon 14 号＋SecondaryButton（同步 E72C〔ProgressRing 保留〕・主题 E895・组件 E710・？→E897・⚙→E713）；②TopBarButtons 补 VerticalAlignment=Center；③悬停说明与可访问名双挂键补齐（同步 top.sync・主题 top.themeLabel・？＝top.guideTip 复用同键〔WidgetsButton 先例〕・设置新键 top.settingsTip 三语）；④emoji Content=？/⚙ 退役；⑤FileKindButton FontSize 12→14・Padding 8,4→12,6（代码侧 SetKey 文字逻辑不动）。
- 门联动：MainBarNameKeyGateTests 六→八（+GuideButton/SettingsButton・NameKey 计数 6→8・三语名单 +top.settingsTip）；I18nWiringGateTests FirstMilestone 主窗计数联动（Key 28→27〔SyncButton 文字撤〕・ToolTipKey 9→12〔三颗图标钮补挂〕）；新门 TopBarButtonUniformGateTests 3 fact（五钮逐颗点名＋emoji 双反钉＋垂直居中＋FileKindButton 同规格）。
- 词表指针预核：top.settingsTip 插 top 家族区（searchLangLabel 后）＝UiStrings +1・四颗活档指针（1242/2114/2122/2867）静默错位新落点（原 1241/2113/2121/2866）逐行验过全非空＝零落空转换。
- 验证：build 0/0；定向八族 150/150 一次过；全量 **7763/7763 一次过（新基线＝7760＋3 新 fact）**；docgates 34/34；census 只 A 0 只 B 0；count **322/322・313 结／9 开 VERDICT OK**（维持）。
- 下一刀候选：E 命令面板背景纯色易被底部文字干扰＋方向键选到被遮挡项不自动滚动跟随；P-321 热力墙后置；P-318 gist 宿主等用户拍板。

## 二百二十五、片342：段二样式批 E——命令面板背景不透明化（Layer 半透明刷→Solid 基底刷・反钉限 PalettePanel 块不误伤 TopBar）＋键盘选中滚动跟随（↑↓/过滤收窄三处 ScrollIntoView・节 E 新 fact・全量 7764 新基线・段二样式批全清）
- 转场：片341（段二 A）收口后按队列走段二最后一颗 E。
- 实锤（用户实测原话）：「命令面板背景纯色易被底部文字干扰」＋「方向键选被遮挡项不自动滚动跟随」——①PalettePanel 背景 LayerFillColorDefaultBrush（半透明层刷・浮层盖主窗内容时底下文字透出；TopBar 那颗同刷在窗口底上无害）；②↑↓ 只改 SelectedIndex 不调 ScrollIntoView＝选中行在视口外走，Enter 执行一行用户看不见的命令；过滤收窄后选中回 0 但视口停在滚动底部（同病）。
- 修法：①PalettePanel Background 换 SolidBackgroundFillColorBaseBrush（不透明基底刷・零透过）；②↑↓ 两臂各补 ScrollIntoView(PaletteList.SelectedItem)；③FilterPalette 收窄回第一行后补 ScrollIntoView(_paletteRows[0])（视口跟着回顶）。
- 门：CommandPaletteGateTests 新增节 E（ThePanelBackdropIsOpaqueAndKeyboardSelectionFollowsTheViewport 1 fact）——PalettePanel 块 Between 切块正钉 Solid 刷＋反钉 Layer 刷（反钉限块内・TopBar 合法住户不误伤）；ScrollIntoView 计数＝KeyDown 2＋Filter 1；门头注释补节 E 行。
- 验证：build 0/0；定向四族 112/112 一次过；全量 **7764/7764 一次过（新基线＝7763＋1 新 fact）**；docgates 34/34；census 只 A 0 只 B 0；count **322/322・313 结／9 开 VERDICT OK**（维持）。
- 段二样式批至此全清：点11✓片336・点7✓片337・P-322✓片338・D✓片339・片340✓・A✓片341・E✓片342。
- 下一刀候选：段二全清——段三样式批方向等用户拍板；P-321 热力墙后置；P-318 gist 宿主等用户拍板。

## 二百二十六、片343：主题切换崩溃处置——坑 #1161 族样本=2 四路并进：取证＋复现实验（80 切不死）＋防抖缓解（ScheduleAppearanceReapply 400ms 续期窗・新门 3 fact・全量 7767 新基线）＋dump 自动收集（WER LocalDumps）＋runtime patch 排查（runtime#93059 转单＝无修可升）
- 转场：片342 收口后用户报「starmark在更改主题色时突然崩溃」——段三暂缓，先处置崩溃。
- 实锤（用户实测原话）：「starmark在更改主题色时突然崩溃」——事件日志 1026＝AccessViolationException at WinRT.IObjectReference.Finalize()（GC 终结器臂・0xc0000005・13:39:28）；App 日志复原 1.1 秒内 Light→Dark 连切两次 RequestedTheme 全树重建叠加后崩；WER 无 dump。
- 定性：坑 #1161 族样本=2（.NET 9→10 两代都崩・上次修的是 Reclaimer 强推臂〔#1162〕・这次 GC 自然臂）；runtime#93059 dotnet/runtime 侧关闭转 cswinrt＝runtime patch 无修可升（④跳过・10.0.14 已较新）。
- ②防抖缓解（主刀・MainWindow.Theme.cs 三件套）：_appearanceReapplyTimer（单实例 null 起）＋ScheduleAppearanceReapply()（public 续期式 Stop/Start）＋BuildAppearanceReapplyTimer()（400ms Tick：RefreshAppearance＋ApplyTitleBarButtonColors＋ApplyThemeToAllAsync(_themePref)）；ApplyThemePreference/RefreshThemeIcon 两臂改走防抖（轻活落盘/图标/QuickSwitched 立即）；保存链主窗重刷直调改走防抖（开洞＝防抖白做）；启动路径⛔ 防抖（构造链＋ActualThemeChanged 直调保持・首帧主题同步定）；滑杆预览 350+400＝750ms 可接受。
- ①复现实验：UIA 脚本（bin 内 repro343.ps1・gitignored）80 切均存活＝偶发不可稳定复现，缓解优先。脚本坑三枚在案（PS 变量后冒号解析错・ComboBox 锚须 AndCondition ControlType・UIA 引用失效每轮重抓）。
- ③dump 自动收集：HKCU LocalDumps 配 StarMark.UI.exe（DumpFolder＝%LOCALAPPDATA%\StarMark\dumps・DumpType=2 full・DumpCount=5）——样本=3 再崩即有现场。
- 门：新档 ThemeReapplyDebounceGateTests（3 fact：A 三件套在场且 Tick 承担全部重活；B 两臂全走防抖且轻活立即；C 保存链不开洞＋启动路径保持 3 处同步直调）；旧门改钉 4 处（ThemeAccentWordGateTests 两 fact＋SettingsSave fact・AccentResourceSyncGateTests 保存链 fact——直调钉全换防抖钉）。
- 验证：build 0/0；定向五门 115/115；全量首跑 4 失败（旧门钉着改前直调）→改钉后 **7767/7767 一次过（新基线＝7764＋3 新 fact）**；docgates 34/34；census 只 A 0 只 B 0；count 322/322・313 结／9 开 VERDICT OK（维持）。
- 档：MainWindow.Theme.cs・SettingsPageViewModel.cs・ThemeReapplyDebounceGateTests.cs（新）・ThemeAccentWordGateTests.cs・AccentResourceSyncGateTests.cs。
- 下一刀候选：段三＝P-321 热力墙（现状已摸清）＋P-318 gist 宿主等拍板。

## 二百二十七、片344：段三首刀——P-321 star 月度条形列表→GitHub 式热力墙（行=年・列=12月・色深=数・四档色阶・起点前格隐去・HabitUiGateTests 节 F 新 fact・全量 7768 新基线）
- 转场：片343 崩溃处置收口后按用户拍板开段三首刀 P-321。
- 裁决（账本 P-321 块）：条形列表读性弱→GitHub 式热力墙：行=年、列=12 月、色深=数；引擎零改动（MonthlyStars 补零读数不动），纯念法层换形。
- VM：HabitMonthBars→HabitHeatRows（GroupBy 年分行=展示形状・数据聚合仍住引擎）；每年 12 格（Range(1,12)・起点前缺格 BuildEmptyHeatCell 隐去——「还没开始用」⛔ 念成「零 star」）；色阶 HeatOpacity 四档 0.3/0.5/0.75/1.0 按 max 归一＋零格 0.08 淡底；tooltip「yyyy-MM · n」语言中性一次成型。
- XAML：ItemsControl 嵌套双模板——年行（标签 36 宽）＋格（12×12 圆角小方・Accent 填充・Opacity/ToolTip/HasData 三 x:Bind）。
- 文案值改（键不动）：habit.monthly→「月度 star 热力墙」・habit.noTime「未计入热力墙」三语。
- 门：HabitUiGateTests——节 B 绑定名改钉 HabitHeatRows；节 C 条宽钉摘除；节 E GroupBy 反钉放行展示分组（TryRead 反钉保留）；新节 F 一 fact（年分行＋12 格＋隐去格＋四档＋零格 0.08＋tooltip＋双模板接线＋旧模板/模型反钉——反钉用 DataType/class/List 精确形，HabitMonthBar 是 HasHabitMonthBars 子串防误伤）。
- 验证：build 0/0；定向五门 141/141 一次过；全量 **7768/7768 一次过（新基线＝7767＋1 新 fact・4m15s）**；docgates 34/34；census 只 A 0 只 B 0；count 322/322・313 结／9 开 VERDICT OK（维持）。
- 档：SettingsPageViewModel.Habit.cs・SettingsPage.xaml・UiStrings.cs・HabitUiGateTests.cs。
- 下一刀候选：P-318 gist 宿主等拍板；⑯ 词云等账本下一候选。

## 二百二十八、片345：P-318 gist 收藏第一刀（引擎半刀）——GistUrlParser 单腿 hash＋GetGistAsync REST 三态＋gist_bookmarks 表 v13＋ItemRepository.Gists partial＋GistBookmarkTests 三面 19 fact（全量 7787 新基线）
- 转场：片344 收口后按自主拍板开 P-318（用户全权授权自行清空任务队列）。
- 拍板（账本 P-318 块）：宿主=(B) 复用既有宿主（命令面板贴 URL 入口＋设置页清单卡・第二刀）；存储=独立表 gist_bookmarks（⛔ 进 items——star 仓库宇宙）；url 规范形=hash 形；不设 state 列；GistApiStatus 新建不复用 IssueApiStatus。
- 探测实锤修正：octocat 老 gist id=20 位 hex（账本「32/8」口径修正放宽 8-40 hex）；files 字典 filename 腿；`user: null` 怪癖不建模；description 可空。
- 引擎面：GistBookmark.cs（新）——GistRef 单腿（user 段丢弃・owner 正身来自回执）＋GistUrlParser（gist.github.com 域〔www/大写 host〕・1-2 段・8-40 hex・大写规范小写・拒绝族不猜近亲）＋GistApiStatus（Ok/NotFound/Unavailable・404 含别人 secret gist 同 arm）＋GistApiResult（FileNames Ordinal 确定序）＋GistBookmark class；GitHubClient.GetGistAsync——REST GET /gists/{id} 三态任何 HTTP 不抛・半截守卫=缺 id（description 可空当不了正身）＋GitHubGistApiModel/GitHubGistFileApiModel。
- 存储面：Schema.sql v13 段（gist_id TEXT PRIMARY KEY・可空腿诚实空・file_names JSON 数组・collected_at 首收不刷・无外键・同步 upsert 不碰・无孤儿可扫无清扫臂）；MigrationRunner CurrentVersion 12→13（MigrateV13 幂等 CREATE IF NOT EXISTS）；ItemRepository.Gists.cs（新 partial：Add upsert ON CONFLICT(gist_id) 刷新现况不刷身世／Get 首收降序+gist_id 兜底／Remove 幂等 bool；JSON 序列化住 Data 层・坏 JSON 读回空集合防御式收）。
- 门：GistBookmarkTests（新・19 fact 照 IssueBookmarkTests 三面）——节 A 解析器 5・节 B 脚本 handler 三态 8（description null=Ok 非半截・缺 id=半截・未配 Token 不发请求）・节 C temp 真库 6（往返/身世/幂等/不误伤/诚实 null/空集合）；旧钉改钉：StaleBookmarkGateTests CurrentVersion 12→13（货币值随发版走）。
- 验证：build 0/0；定向五族 94/94 一次过；全量 **7787/7787 一次过（新基线＝7768＋19 新 fact・5m48s）**；docgates 34/34；census 只 A 0 只 B 0；count 322/322・313 结／9 开 VERDICT OK（维持）。
- 档：GistBookmark.cs（新）・GitHubClient.cs・Schema.sql・MigrationRunner.cs・ItemRepository.Gists.cs（新）・GistBookmarkTests.cs（新）・StaleBookmarkGateTests.cs（改钉）。
- 下一刀候选：片346=P-318 第二刀（命令面板入口＋设置页清单卡＋词门）——引擎面已全绿。

## 二百二十九、片346：P-318 gist 收藏第二刀（界面刀・全案收口）——两入口一面（命令面板 gist.palette＋设置页 gist 卡・ManageAsync 同面・dedupeKey "gist-bookmarks"）＋gist.* 13 键三语＋GistBookmarkUiGateTests 9 fact（全量 7796 新基线）＋活档指针换锚（健康柱 1547→1559 两处）
- 转场：片345 引擎半刀全绿后开第二刀（界面刀）——P-318 全案收口。
- 两入口一面：命令面板 gist.palette（\uE71D・MainWindow.CommandPalette case）＋设置页 GitHub 卡后 gist 卡（GistManageButton_Click→ManageAsync(Content.XamlRoot)）——同开 GistBookmarkActions.ManageAsync(XamlRoot?)（xamlRoot null 护栏＋StarLog.Error 兜底）→ShowManagerAsync（CenteredDialog.ShowContentAsync・dedupeKey "gist-bookmarks" 防重开・cancelText dialog.close）。
- 清单面：ScrollViewer（MaxHeight 264）行清单＋URL 框/收藏钮 Grid＋回执内联；AddFromBoxAsync——TryParse→badUrl 回执・wasThere 先记→GetGistAsync 三态（NotFound→notFound・!=Ok→unavailable・Ok→AddGistBookmarkAsync〔url 规范形 hash 形・CollectedAt=UtcNow Unix 秒〕）→added/refreshed 分流；BuildRow——HyperlinkButton 描述或 gist.unnamed 占位・secret 徽标（IsPublic?null:sign）・✕ E711 删行・LauncherEx.TryOpenAsync 开链；一次性界面 ⛔ Locale.Changed（首开烘成品字＝issue 面同口径）。
- 词：UiStrings gist.* 13 键三语（palette/list.title/list.empty/list.hint/list.add/list.added/list.refreshed/list.badUrl/list.notFound/list.unavailable/unnamed/sign.secret/card.note・插 issue 家族区尾）。
- 接线：IItemRepository gist 三方法声明（Add/Get/Remove——UI 走接口・首 build CS1061×4 后补）；CommandPaletteCommands＋CommandPaletteGateTests CommandKeys 11→12（「十二颗」）。
- 门：GistBookmarkUiGateTests（新・9 fact 照 IssueBookmarkUiGateTests 骨架）——节 A 十三键三语＋namespace 分家（gist.card.note 住 XAML 不住 Helper・首跑失败后修）・节 B 两入口接线・节 C CenteredDialog/dedupeKey/三态先问后落・节 D 一次性界面/无名占位/secret 徽标。
- 验证：build 0/0；定向七类 217/217；全量首跑 1 失败＝活档落空指针 census 19→21（设置页 gist 卡 13 行把账本钉的健康柱指针顶到空白行・census_346.py 复刻同判据定位＝账本 7458/7473 两处）→换号 1547→1559（片346 换锚・片330 换锚史保留）后全量 **7796/7796 一次过（新基线＝7787＋9 新 fact・5m22s）**；docgates 34/34；census 只 A 0 只 B 0；count 322/322・313 结／9 开 VERDICT OK（维持）。
- 档：GistBookmarkActions.cs（新）・UiStrings.cs・CommandPaletteCommands.cs・MainWindow.CommandPalette.cs・SettingsPage.xaml・SettingsPage.xaml.cs・IItemRepository.cs・CommandPaletteGateTests.cs・GistBookmarkUiGateTests.cs（新）・待决策事项.md（换锚两处）。
- P-318 全案收口（两刀合璧：片345 引擎半刀＋片346 界面刀）。
- 下一刀候选：⑯ 词云（habit.topics 现念前 10 纯文字→词云）・㉔ 规则引擎等账本开放项。

## 二百三十、片347：⑯ 话题词云——高频话题整行→词云（前 10 颗词条・WrapPanel 流式换行・字号=频次四档 12/14/16/18・tooltip「topic · n」中性一次成型・habit.topics 键不动值改走 LocText・HabitUiGateTests 节 G 新 fact・全量 7797 新基线）
- 转场：片346 P-318 收口后按队列开 ⑯ 词云（habit.topics 现念前 10 纯文字→词云）。
- 形状：字号即权重——TopicFontSize 按最大频次归一分四档（12/14/16/18・比例尺与热力墙色阶同一条 0.1/0.3/0.6・max=0 兜底 12）；词条＝topic 名 TextBlock（FontSize x:Bind）＋tooltip「topic · n」语言中性（同热力墙格口径）；local:WrapPanel 流式换行（自写面板先例：TagEditor/SearchWidget）；N=10 维持。
- 一次成型：topic 名与 tooltip 不随语言变——换语言那一拍 ⛔ 重建词云行（PaintHabitReadouts 只重念缺口句）；habit.topics 从「VM 现念」搬进「LocText 静态句」（键不动值改：「高频话题：{0}」→「高频话题」三语）——标签换语言由 LocText 名单重贴；旧话题整句与事实槽全退役（HabitTopicLine/_habitTopicFact）。
- 空态：零词条＝「（无）」（health.stat.none 复用・⛔ 另立）；HasHabitTopics/HasNoHabitTopics 同一拍互斥置位（x:Bind 没有取反算子——热力墙同口径）。
- 门：HabitUiGateTests——LocTextKeys 三→四（＋habit.topics）・VmRenderedKeys 两→一（habit.noTime）・节 B 绑定六→八・节 C 钉 Take(10)＋TopicFontSize 分档；新节 G 一 fact（四档＋max 兜底＋词条模型三腿＋tooltip 中性＋Paint 反钉＋XAML 模板/WrapPanel＋旧整行形退役反钉）。
- 验证：build 0/0；定向 21/21 一次过（HabitUiGateTests 8＋HabitServiceTests 13）；全量 **7797/7797 一次过（新基线＝7796＋1 新 fact・7m02s）**；docgates 34/34；census 只 A 0 只 B 0；count 322/322・313 结／9 开 VERDICT OK（维持）。
- 档：SettingsPageViewModel.Habit.cs（词云行＋TopicFontSize＋HabitTopicChip 模型・旧整行退役）・SettingsPage.xaml（词云块）・UiStrings.cs（habit.topics 值改）・HabitUiGateTests.cs（改钉＋节 G）。
- 下一刀候选：㉔ 规则引擎等账本开放项。

## 二百三十一、片348：账本状态回灌——P-318/P-321 已完成而账本状态行未翻转（片344–347 四片连跑的回灌断点）・题行翻 ✅＋拍板/落地/验证回灌＋hash 口径实探更正注・count 315 结/7 开・全量 7797 复验（docs-only 零产品代码）
- 病因：四片连跑（段三样式批＋P-318 两刀＋词云），工作实证全记两账，但待决策事项.md 两块状态行没跟着翻——P-318 仍「⏳开放（宿主待议）」、P-321 仍「📋待办」；叙述门防「已结案写成还开着」，这次是反向幻影（活干完牌没翻）。
- 门查前置：叙述门开放词族（照旧开放/照旧 ⛔ 闭/照旧未闭/仍开放/还开着）零触碰；P-319 状态行「P-318 等用户拍宿主」史句不在词族＝保留；LedgerPointerGate 只查文件在不在（下限 200）不钉两块原文。
- P-318 七刀：题行翻 ✅（标题补收口注记）＋hash 实探更正注（「32 位/8 位」→8-40 位 hex・octocat 老 gist id=20 位实锤）＋宿主候选段补拍板注（宿主=(B) 复用既有宿主・存储=独立表 gist_bookmarks ⛔ 进 items・url 规范形=hash 形・不设 state 列・GistApiStatus 新建不复用 IssueApiStatus）＋片345 落地/验证两条（引擎三面 19 fact・全量 7787）＋片346 落地/验证两条（两入口一面 9 fact・全量 7796）＋状态行 ⏳开放→✅结案。
- P-321 三刀：题行翻 ✅（标题补「片344 一刀落地收口」）＋片344 落地/验证两条（热力墙：行=年・列=12月・四档色阶按最大值归一・数据起点前格隐去・tooltip 中性・节 F 门・全量 7768）＋状态行 📋待办→✅结案。
- 验证：count 322/322・**315 结/7 开** VERDICT OK（313 结/9 开→翻牌两颗）；census 只 A 0 只 B 0（落空 19 持平）；docgates 34/34（叙述门把翻过的牌读走＝回灌生效证人）；全量 **7797/7797 复验通过**（零产品代码改动）。
- 档：docs/待决策事项.md（P-318 七刀＋P-321 三刀）＋两账本节。
- 下一刀候选：7 开 P 项逐颗评估＋十强后分层（主权基础㉝⑪㉞→检索纵深⑤⑥㉛㉙㉚→资料化㉖㉗㉜→增量发现㊱→组件化星流⑱⑲）。

## 二百三十二、片349：真实开放项排查——7 开 P 项逐颗分诊：P-319 假开翻牌（状态行片328 已「✅结案」而题行牌没翻＝反向断点第三例）＋P-310「11 命令」补片346 增注・count 316 结/6 开・五颗真开余下清点与下一刀排程（⑰ Release 提醒组件第一）
- 分诊：P-319＝假开（状态行片328 已结案・题行牌没翻）→题行翻 ✅＋「余下事项另开」句补更正注（㉔已立 P-320 片333 结案・P-318 已片345/346 收口片348 回灌——两句余下均已闭环）；P-308＝总谱伞真开保持；P-309/311/312/313＝四颗真开；P-310＝真开但「11 命令」被片346 超期（gist.palette・12 颗）→补〔片346 增补〕注。
- 余下清点：P-309 ①巡检余「改名浮面/过滤卡/错峰缓存」・P-311 ④余「description/GLM 升级刀」・P-312 ⑦余「视图」・P-313 ③余「⑰ Release 提醒组件」。
- 排程（自主拍板）：⑰ Release 提醒组件第一（③ 链四刀全落・第五刀自然收尾・组件先例现成）→P-312 ⑦视图→P-309 错峰缓存小刀＋改名浮面/过滤卡→P-310 可配置化→P-311 GLM 升级刀殿后→十强后分层。
- 验证：count 322/322・**316 结/6 开** VERDICT OK；census 只 A 0 只 B 0（19 持平）；docgates 34/34；全量 7797/7797 复验（docs-only）。
- 档：docs/待决策事项.md（P-319 翻牌＋更正注・P-310 增注）＋两账本节。
- 下一刀候选：⑰ Release 提醒组件（P-313 ③变化提醒链第五刀收尾）。

## 二百三十三、片350：⑰ Release 提醒组件（P-313 ③变化提醒链第五刀收尾）——形状拍板 Option A 复用 ItemGridWidget（ItemGridMode 第五模式 Release・零新订阅⇒两颗重门零改）・读面按 kind 过滤（GetActivityByKindAsync・WHERE kind・写入侧小写口径）・事件行 Release 模式专属可点开（Tag 编译期绑定＋URI 快照）・两键三语・全量 7797→7802（新门 5 例）・census 顶漂两颗按先例换锚回平 19
- 形状：WidgetKind.Release=17（只许追加）四件套全落（枚举/描述符 🚀 300×400/回收表 Reclaimable/工厂委托）；ItemGridMode.Release 第五模式走 LoadAsync 独立分支 GetActivityByKindAsync(ReleaseSeen, 200)→ApplyEvents；ctor/空态判据改并集 `is Activity or Release`；EventRow_Tapped 判 `Mode != Release` 即返（最近活动格照旧仅展示・#51 口径）；空态 widget.release.empty・组件名 widget.kind.release（zh 不带「格」）。
- 门：NEW ReleaseWidgetUiGateTests 5 例；WidgetFactoryGateTests 序列补 Release=17 钉；WidgetReclaimPolicyTests 可收名单补 Release（只读清单从库现算）；I18nWiringGateTests 事件流早退清 `_lastItems` 计数 1→2（活动＋Release 两条早退支各清各的——首轮定向 1 红即此，改门平）。
- 换锚两颗（census 19→21→19）：MakeUniqueName 证据行 WidgetStorage 裸路径＋（原 798・片350 枚举插行顶漂换锚）；图标证据行 ItemGridWidgetViewModel 删号留锚（MapRows 的 ItemCardPolicy.GlyphOf 那处）。
- 验证：build 0 错误；定向 263/263；全量 7802/7802（slice350_full2.trx）；docgates 34/34；census 只 A 0 只 B 0；count 322/322・316 结/6 开（P-313 照旧开放・余下「首见基线预热」开关）。
- 档：src 十档＋tests 三档（两改一新增）＋docs/待决策事项.md（P-313 第五刀段＋状态行⑤注＋两颗换锚）＋两账本节。
- 下一刀候选：P-312 ⑦研究队列视图（排程第二位）→P-309 ①巡检余下→P-310 可配置化→P-311 GLM 升级刀→十强后分层。

## 二百三十四、片351：⑦研究队列视图（P-312 第三刀收尾）——主窗导航新页 ResearchPage（视图＝页非组件：侧栏常驻入口 E721＋命令面板 nav.research 臂＋PageGuides 说明行三入口齐接）・页面族形状照活动页（ctor 取 VM・导航拍现读・摘订阅）・完成路径复用待办家族（现取库行 SetDone＋Upsert・activity null 不记活动）・进度行含已完成空队列不念・空态句族门收编 research（loadFailed 七宿主→八）・全量 7802→7813（新门 5 例＋族门收编 6 颗）
- 形状：视图＝主窗导航新页（引擎刀「将来队列视图按同一实例名取」——⑰桌面组件族远期另算）；侧栏 NavigationViewItem 常驻（⛔ 学热榜/RSS 开关藏入口——空态那句「去 star 卡右键入队」说清下一步）；页面族照活动页——ctor 取 VM（DI transient）・EmptyHint/Progress 双贴走 PropertyChanged＋LocText.SetMessage（「没话了」也走门・传 null 摘重贴名单）・OnNavigatedTo 按导航拍 LoadCommand 现读（入队入口在别页・⛔ 订广播去抖）・OnNavigatedFrom 摘订阅（OnEmptyHintChanged/OnProgressChanged 双对挂摘）。
- 完成路径：Toggle 先 GetByIdAsync 现取库行（⛔ 按页面影子整行写回盖掉别处改动）→LocalItemState.SetDone→UpsertLocalItemAsync（activity 缺省 null＝不记活动・TodoWidget.ToggleAsync 同款）→改行态＋UpdateProgress；失败 StarLog.Error＋重装载。读面 GetResearchTodosAsync 含已完成（「队列进度要数『研究过了』的」）；「已研究 {0} / 共 {1}」两参；空队列不念进度行；行快照＝入队那一刻（Title/Description/Uri・#51 同族）。
- 词面：nav.research（研究队列／Research／研究キュー・ja 与 card.menu.toResearch 术语统一）＋page.research.empty（空态带「去哪入队」）＋page.research.progress 三键三语；guide.page.research 三键（PageGuides research 行——GuideGate 按「可导航页数＝说明条数」对总账自动收）。
- 门：NEW ResearchPageUiGateTests 5 例（入口三接线＋说明行/词面三语含占位/页面族形状/VM 读写两路/键恰问一次）；三颗既有门按家族收编——CommandPaletteGateTests CommandKeys 11→12（nav.research）・EmptyHintWordGateTests（Vms/Hosts 收 research・loadFailed 七宿主→八・SliceKeys 7→9・进度行＝族内唯一带槽行单独立断言＋6 颗 InlineData・方法名 SevenHosts→EightHosts）・I18nWiringGateTests 主窗正文键 27→28（NavResearchItem 挂键——首轮定向 1 红即此，改门平；全量首轮另 3 红＝族门未收编，改页 handler 拆双订阅配族名后入族即平）。
- 验证：build 0 错误；定向 170/170；全量 7813/7813（p351-full2.trx・新基线＝7802＋5 新门＋6 族门收编）；docgates 34/34；census 只 A 0 只 B 0（19 持平）；count 322/322・316 结/6 开（P-312 照旧开放——余 ⑱进度组件〔远期〕与 due 默认两小件）。
- 档：src 十档（三新：ResearchPageViewModel.cs/ResearchPage.xaml/ResearchPage.xaml.cs・七改：MainWindow.xaml/MainWindow.Nav.cs/CommandPaletteCommands.cs/MainWindow.CommandPalette.cs/PageGuides.cs/UiStrings.cs/App.xaml.cs）＋tests 四档（一新增三改）＋docs/待决策事项.md（P-312 第三刀段＋余下/状态行改写）＋两账本节。
- 下一刀候选：P-309 ①巡检余下（错峰缓存引擎小刀先行→改名浮面/过滤卡界面刀）→P-310 可配置化→P-311 GLM 升级刀→十强后分层。

## 二百三十五、片352：P-309 错峰缓存引擎小刀——（横切）GitHub API 限额治理首颗落地：release 观察器挂 ETag 条件请求（基线表 etag 列 v14・If-None-Match 原样回传・304 回新第三态 NotModified・零配额〔GitHub 不计 304〕・基线内容按 ETag 语义原样只触摸轮转锚）＋两臂错峰三分钟（StaggerDelay 唯一出处＝引擎・挂线只引用）・健康探针裁决不挂（终态不重探＝缓存零价值）・全量 7813→7823（新门 4＋行为段 6）
- 缓存选面（为什么挂在 release 观察器）：全仓唯一常跑轮询面——每颗每轮都要问、「没变化」是常态、304 不计配额，这臂是轮转轮询的省配额主力；健康探针的重复只发生在上一轮 Unavailable 的行上（终态不重探・问成那轮已落终态），没有可复用的 200 回执＝缓存零价值，裁决不挂。
- 缓存链：Schema v14 双轨（star_release_baselines.etag・ColumnExists 幂等守卫・存量行 NULL＝没缓存就全量问）→行读模型 KnownEtag（有基线行未必有锚——那轮回执没给）→观察器递给 GetLatestReleaseAsync（先例＝同步首页 CachedETag・P1-4，区别在锚住基线表跨轮持久、不挂客户端内存）→304 回 NotModified 只触摸轮转锚（仓储新面 TouchReleaseBaselineCheckedAtAsync・SET 清单只有 checked_at——⛔ 整写基线代替触摸＝抹掉 200 那轮的 name/published_at 快照〔304 回执不带它们〕）；200/404 回执采集（404 也带锚：「还是没有」这个答案本身可缓存）・Unavailable 不采集・tag 变那轮照采新锚（旧锚不换＝变化被 304 永远遮住）。
- 错峰：ReleaseAuditor.StaggerDelay＝TimeSpan.FromMinutes(3)（策略归引擎・挂线两臂只引用）——同步收尾那一拍＝同步分页＋巡检探针在同段拍里烧配额，观察器同拍再叠＝三家挤尖，错开拉平峰值（5000/时是全窗预算；观察是耐心轮转・晚几分钟零损失——事件时效由通知栏兜底）；自动打标器/规则引擎零 API 纯本地不掺和。
- 签名改形（防静默清锚）：GetLatestReleaseAsync（repoId, ifNoneMatch, ct——全仓唯一调用方是观察器）；SetReleaseBaselineAsync 加必填 etag 参数（唯一生产写入者是引擎・忘传＝编译红——可选参数会把「忘了带锚」静默成「锚没了」）；汇总日志加「ETag 省发 N」计数。
- 门与行为：ReleaseWatchTests ETag 段 4 例（生命周期四轮〔无锚首问→304 锚含引号原样回传答案原样零活动→200 换锚发活动→新锚回传〕・304 触摸真把锚动〔古董基线 checked_at 100 对照 5xx 未触摸的候选排序〕・回执没给锚＝下一轮全量问・NotModified 钉枚举末位 3）＋MigrationRunnerTests v14 段 2＋StaleBookmarkGateTests CurrentVersion 13→14＋NEW ReleaseEtagGateTests 4 例（客户端条件臂・观察器锚进锚出与触摸・挂线两臂错峰・触摸不许整写）＋ItemRepositoryTests 三处调用点随必填参数推进。
- 验证：build 0 警告 0 错误；定向六家 111/111（首跑静默＝TFM 短名 net10.0 落空〔本工程 net10.0-windows10.0.19041.0〕・全名即平）；全量 7823/7823（slice352-full.trx・新基线＝7813＋10）；docgates 34/34；census 只 A 0 只 B 0（19 持平）；count 322/322・316 结/6 开 VERDICT OK（P-309 照旧开放——余改名浮面/过滤卡/软删除/预算调度）。
- 档：src 八档（ReleaseWatch.cs/IItemRepository.cs/GitHubClient.cs/ItemRepository.Releases.cs/Schema.sql/MigrationRunner.cs/ReleaseAuditor.cs/App.xaml.cs）＋tests 五档（一新增四改）＋docs/待决策事项.md（P-308 横切注记补首颗已落＋P-309 错峰缓存段＋余下/状态行改写）＋两账本节。
- 下一刀候选：P-309 改名浮面/过滤卡界面刀→P-310 可配置化→P-311 GLM 升级刀→十强后分层。

## 二百三十六、片353：P-309 改名浮面/过滤卡界面刀——改名侦测从日志浮到活动流（ActivityKind 追加 RepoRenamed 值 12・照 ReleaseSeen 先例：itemKey「source:source_id」口径・title 快照「旧→新」・uri 指当前全名仓库页）＋主窗工具栏全局第二颗维度下拉 HealthCombo（语言下拉同族同式・五项・三档 tier 名复用 card.health.*・存活档另立 health.filter.alive・Unknown 不进・SQL type 闸门）＋枚举配套全家桶（末位钉前移・两 switch 加臂・TemplateRow 推 13・i18n 5 键）（全量 7823→7832）
- 改名浮面（为什么走活动行而⛔ 回写行）：行 title/uri 由 upsert 刷新是同步的列——失联行 extra_json 停在取消星那一刻是设计（巡检不抢同步的列）；改过名的时效现场在活动流（探针 200 带回当前全名・OrdinalIgnoreCase 比对库内不一致即 LogActivityAsync 一行〔StarHealthAuditor 改名块〕——itemKey 口径・title「旧→新」・uri 当前全名仓库页：行不在了也念得出点得开）；每行至多侦测一次（200 落 Unstarred 终态不重探・404 不进改名腿）；通知不掺（被侦测行全是失联行）；日志照记。
- 过滤链：HealthCombo（MainWindow.xaml・LanguageCombo 后同族位・SelectedIndex 初值 0 照 SortCombo）→ HealthOptions 五项（MainWindow.Search.cs・全部 Value=null 不过滤＋三档复用 card.health.*＋存活另立新键——徽标从不出 Alive・身份住 LocOption.Value 枚举值）→ MainViewModel.CurrentHealthFilter（StarHealth?・[ObservableProperty]）＋HealthFilterChanged 事件 → FolderTreePageViewModel 构造订阅重载树（语言下拉同式）→ BrowseFilter.HealthFilter（Abstractions）→ GetAllAsync where 加 type＋health 闸门与参数（两处 HasValue/Value 形——同方法两处 is-pattern 同名 var＝CS0128 同作用域撞名）→ 来源切「文件」时与语言下拉同灰；搜索页浏览臂不带 health（语言先例）。
- 枚举配套：ReleaseWatchTests 末位钉改 RepoRenamed=12・ReleaseSeen 前移 11（改既有例非新增）；KindMessageOf/ChangeOf 两 switch 加臂（显示映射中性）；TemplateRowWordGate 三数推 13＋Theory 加行；i18n 三语新键 5（activity.kind.repoRenamed／health.filter.all／health.filter.alive／health.filter.tip／top.healthFilterLabel）；HealthCombo 挂 LocText.NameKey=top.healthFilterLabel（片341 图标钮同族——名字走键不写死）。
- 门与行为：StarHealthAuditTests +3（改名入账一行〔Assert.Single 带 filtering 参数——xUnit2031 教训：⛔ Where 前滤〕／同名零活动／终态后不重探〔Ok helper 加 fullName 参〕）＋ItemRepositoryTests +1（三档逐档＋书签染同号被 type 闸门挡＋null 全回）＋StarHealthUiGateTests 节 C +4（三语键反向钉另立／工具栏接线与枚举身份与 Unknown 禁入／浏览链订阅与 SQL 闸／改名活动显示映射中性）；门推进五家：MainBarNameKey（名册添 HealthCombo・NameKey 计数 8→9）・StaleBookmark（i.health 计数 7→8）・CalcWord（LocOptionTemplate 全仓 18→19）・ReleaseWatch（末位钉改名）・I18nWiring（ToolTipKey 12→13・PlaceholderKey 3→4）。
- 验证：build 0 警告 0 错误；定向 408/408（首轮 1 红＝MainBarNameKey 射程兑现）；全量 7832/7832（p353-full.trx・新基线＝7823＋9：StarHealthAudit 3＋ItemRepository 1＋StarHealthUiGate 4＋Theory +1 case・首轮 2 红＝StaleBookmark/CalcWord 射程兑现推门即平）；docgates 34/34；census 只 A 0 只 B 0（19 持平）；count 322/322・316 结/6 开 VERDICT OK（P-309 照旧开放——余软删除/预算调度）。
- 档：src 十档（Activity.cs/IItemRepository.cs/UiStrings.cs/StarHealthAuditor.cs/ItemRepository.Items.cs/MainViewModel.cs/FolderTreePageViewModel.cs/MainWindow.xaml/MainWindow.Search.cs/ActivityItemViewModel.cs）＋tests 九档（StarHealthAuditTests/ItemRepositoryTests/StarHealthUiGateTests/TemplateRowWordGateTests/ReleaseWatchTests/I18nWiringGateTests/MainBarNameKeyGateTests/StaleBookmarkGateTests/CalcWordGateTests）＋docs/待决策事项.md（P-309 片353 段＋余下/状态行改写）＋两账本节。
- 下一刀候选：P-310 可配置化→P-311 GLM 升级刀→十强后分层。

## 二百三十七、片354：P-310 命令可配置化刀——面板 12 命令各长一颗可改绑窗内直达键（动作族 palette.run:＋命令键・默认无出厂手势＝绑了才进设置热键栏）＋窗内键族泛化（IsInWindowOnly 扩族・⛔ RegisterHotKey 抢系统键）＋名字零新词面键（命令键即词表键・归 Main 组）＋执行回唯一 switch（RunPaletteCommand public＋可见性闸）＋加速键重建泛化（一族 List・GetInWindowGestures 唯一出口・GetPaletteGesture 撤）（全量 7832→7836）
- 直达键族：HotkeyActions 加 palette.run: 前缀族（private 常量防 CanvasWiring 反射门＋PaletteRun/IsPaletteRunAction/PaletteCommandOf 三函数）；IsInWindowOnly 扩族＝投影层既有滤点自动跟上；All() 第二可选参收键串——测试/其余 10+ 无参调用方不含＝零改动不破（GuideGate/AnnotationSession/HotkeyBinding EveryAction 皆无参先验过）。
- 执行与加速键：App.xaml.cs foreach CommandPaletteCommands.All 注册 RegisterHandler(PaletteRun(key))→MainWindow.RunPaletteCommand（public＋IsPaletteCommandKeyVisible 闸——trending/rss 藏时直达键⛔ 执行）；RefreshPaletteAccelerator 改一族 List（遍历 GetInWindowGestures 逐颗挂 InvokeAsync・Suspend 遍历摘）；GetInWindowGestures＝SettingsStore 唯一命名出口（单颗旧面 GetPaletteGesture 撤——两处出处＝重建读漏一族）。
- 门与测试：CommandPaletteGateTests 节 F +4＋节 B/C/D 形状推；GistBookmarkUiGateTests 签名锚推 public；HotkeyBindingTests 不另立存亡例（Merge_KeepsSavedActionsThatDefaultsDoNotHave＝LayoutApply 同形先例已钉「saved 无默认键保活」）；LivingSourcePointer 片354 para＋FallenPointerBaseline 19→18（账本 P-256 片354 追加同批）。
- 验证：build 0 警告 0 错误；定向 275/275；全量 7836/7836（p354-full.trx・新基线＝7832＋4：CommandPaletteGateTests 节 F）；docgates 34/34；census 只 A 0 只 B 0（落空 19→18＝SettingsPage.Hotkeys 建行插注释平移两落一愈・三处删号留锚）；count 322/322・316 结/6 开 VERDICT OK。
- 闸测须知（再动须同步）：BareShorthand 正则收 <c> 包裹的「:N」与「N～M」两副——活档登记段写旧号别用那形状（本批 P-256 追加首写「:100」即撞 36↔35，改散文「里那颗 100 号」即平）；GistBookmark 门签名锚＝public void RunPaletteCommand(string key)；census 新基线 18（片354 19→18・出典在 LivingSourcePointerGateTests 片354 para＋账本 P-256 片354 追加）。
- 档：src 六档（HotkeyActions.cs/CommandPaletteCommands.cs/SettingsStore.Hotkeys.cs/MainWindow.CommandPalette.cs/App.xaml.cs/SettingsPage.Hotkeys.cs）＋tests 三档（CommandPaletteGateTests.cs/GistBookmarkUiGateTests.cs/LivingSourcePointerGateTests.cs）＋docs/待决策事项.md（P-310 片354 段＋余下/状态行改写＋P-256 片354 追加＋三处删号留锚）＋两账本节。
- 下一刀候选：P-311 GLM 升级刀→十强后分层。
## 二百三十八、片355：P-311 description 关键词启发式刀——自动打标第三路信号落地：判据词表 AutoTagKeyword 28 条判 24 颗标签（词表序＝置信度序・复数/时态刻意不折算〔databases≠database〕・词边界 client≠cli・连字符当分隔符〔command-line 与 command line 同命中〕）＋封顶 MaxDescriptionTags 2 颗（语言 1＋topics 5＋description 2・跨路撞名不补位）＋description 从行上列传（简介正身＝items 行 description 列・同步 upsert 保鲜・不进 extra_json）＋meta 缺/坏不压（TryRead null 简介照判）＋作用域/墓碑/开关/无活动全不动（全量 7836→7843）
- 词表与匹配：AutoTagKeywords（Core.Sync 新档）＝Defaults 28 条唯一出处（同标签双词条：command line＋cli 判 cli・web server＋http server 判 web-server・regex＋regular expression 判 regex・static analysis 与 static site 各判各的；不收：git/docker/kubernetes/browser/api/sdk/framework/game 单词）；Tokenize 非字母数字切词＋小写归一（连字符当分隔符）；Match 词组连续段匹配、命中按词表序取前 maxTags 颗、同标签去重。
- 接线：StarAutoTagger.MaxDescriptionTags＝2；TagsOf 第二可选参 description 缺省 null（既有调用方零改动）；RunCoreAsync 传 item.Description——GetUntaggedAsync SELECT 已带 description 列零 SQL 改动；GitHubStarMeta 无 Description 字段（extra_json 不带简介）＝行上列与 extra_json 两路独立信号各判各的。
- 测试须知：StarAutoTaggerTests 22 例（+7）；「terminal emulator」判两颗（terminal 与 emulator 都在词表）——写预期先查词表别凭直觉；GLM 探针（probe_glm_quota354）：模型清点 200・13 颗在列・真补全 429 code 1113 余额不足——升级刀继续等额度。
- 验证：build 0 警告 0 错误；定向 22/22；全量 7843/7843（p355-full.trx・新基线＝7836＋7）；docgates 34/34；census 只 A 0 只 B 0（落空 18 保平）；count 322/322・316 结/6 开 VERDICT OK。
- 档：src 两档（AutoTagKeywords 新档/StarAutoTagger）＋tests 一档（StarAutoTaggerTests）＋docs/待决策事项.md（P-311 第三刀段＋余下/状态行改写）＋两账本节。
- 下一刀候选：P-311 GLM 升级刀（额度恢复后）→十强后分层。

## 二百三十九、片356：P-311 AI 语义分类升级刀——Bailu 通道接上（GLM 弃用・额度无限用户拍板）：AiHttp 补复合 User-Agent（Chrome 串＋StarMarkDesktop/1.0・EnsureUserAgent 只补不覆盖——裸 UA 被 Cloudflare 403/1010 拦）＋重入闸进 OrganiseAsync 入口＋OrganiseAsync 拆壳（scope/skipItemsWithPendingProposals・本体改名 OrganiseCoreAsync）＋新 AutoClassifyStarsAsync（StarsOnly・静默回调）＋开关 AiStarClassify 默认关落 Extend 卡第二行（打开不补跑）＋双触发先本地后 AI（await 串行省 token）（全量 7843→7850）
- 通道：Bailu（base bailucode.com/openapi/v1・OpenAI 兼容）——bailu-2.6 唯一验过的分类模型（响应 45-80s・ClassifyRunner DefaultTimeoutSeconds=180 够用）；2.7-free 今日失效・2.7/2.8 网关 503・auto 烧尽；GLM 仍尽（429 code 1113）弃用不再等。app 侧配置＝AI 栏 OpenAiCompatible 形＋base＋model bailu-2.6＋key。
- 接线：AiHttp.DefaultUserAgent＋EnsureUserAgent 挂 PostAsync/GetAsync（调用方已给 UA 不覆盖）；AiClassifyService 重入闸（Interlocked.CompareExchange・撞上回 settings.ai.service.organiseBusy 句）＋OrganiseAsync 外壳（scope＝ItemType[]?・skipItemsWithPendingProposals＝LoadPending().Proposals ids 过滤已进预览的条目不重烧）＋StarsOnly＋AutoClassifyStarsAsync（StarLog.Info）；SettingsStore AiStarClassify 属性＋Load/SaveAiStarClassifyEnabled（== true 默认关・同 AiInstantClassify 口径）；VM _autoTagAiEnabled（x:Bind TwoWay・OnChanged 只存档 ⛔ 补跑・共用 suppress 闸・装载 Safe 回读「Star AI 分类」）；App.xaml.cs 3.2e 双触发先本地腿后 AI 腿（await 串行＝AI 只收本地判剩下的）。
- 测试须知：UA 断言必须抓线上原始字节（raw TCP 桩——.NET 把已知 UA 头分段存、Headers 集合拼回会看到逗号；Cloudflare 看到什么才作数）；AiSettingsWiringGateTests 两钉已改指 OrganiseCoreAsync（片356 拆壳・钉跟体走）；LogOnlyWord 名册 76（Safe 档 41）——宿主档新加 Safe 回读兜底要补史；「打开不补跑」是刻意与本地腿相反（AI 花钱・静默烧 token 配不上用户没看着）。
- 验证：build 0 警告 0 错误；定向 191/191（首轮 189/191＝UA 测试抓法错重写即平）；全量 7850/7850（p356-full.trx・新基线＝7843＋7・首轮 1 红＝LogOnlyWord 总数钉补史调尺即平）；docgates 34/34；census 只 A 0 只 B 0（A=18 B=18）；count 322/322・316 结/6 开 VERDICT OK。
- 档：src 九档（AiHttp/AiClassifyService/SettingsStore/SettingsStore.Ai/SettingsPageViewModel.AutoTag/SettingsPageViewModel/SettingsPage.xaml/UiStrings/App.xaml.cs）＋tests 六档（AiHttpUserAgentTests 新档/StarAutoTagUiGateTests/AiLayerGateTests/AiWordGateTests/AiSettingsWiringGateTests/LogOnlyWordGateTests）＋docs/待决策事项.md（P-311 第四刀段＋余下/状态行改写）＋两账本节。
- 下一刀候选：P-311 打标来源徽标。

## 二百四十、片357：P-311 第五刀打标来源徽标——「自动」pill 上卡（P-311 五刀全落收口结案）：判据＝新列 items.auto_tagged（Schema v15・非读墓碑表——墓碑只说「引擎打过」・用户清空又手打会误显；新列＝「标签还是引擎放的那套没被手动动过」）＋置位「动过一次就以用户为准」（唯 ApplyAutoTagsAsync 经核心步骤⑤¾ 置 1・SetItemTagsAsync/AddTagAsync/RemoveTagAsync/UntagItemsAsync 全路径清 0・AI 确认走 TagItemsAsync 清 0＝无徽标）＋8 处渲染 SELECT 尾加列＋MapItem 防御读＋备份不携带＋存量补 0 不倒推墓碑（全量 7850→7864）
- 接线：Schema.sql items 表 health 列改逗号尾＋auto_tagged 列；MigrationRunner v15（MigrateV15・ColumnExists 守卫幂等）；ItemModel.AutoTagged（Health 后 Notes 前）；MapItem 渲染臂尾防御读（FieldCount/IsDBNull 双门——老二进制库读新 SELECT 不崩）；Items 七处＋Search 一处 SELECT 尾加（latest_release_at 之后；Local/Research/Snapshots 侧 ⛔ 加——只到 tag_names・位置序错位灾难）；ItemRepository.Tags.cs 一置四清（核心 markAutoTagged 参数化 AddWithValue・三包装同句清・UntagItemsAsync 分块清）；ItemCardViewModel HasAutoTagBadge（AutoTagged 且有标签）＋文案/悬停三元组＋SameDisplayContent 补腿防同卡重贴漏刷新；ItemCard.xaml 第三枚徽标 pill（同 Activity 徽标样式）；UiStrings 2 键三语（card.badge.autoTag／card.tip.autoTag）。
- 测试须知：StaleBookmarkGateTests CurrentVersion 钉串已 15（迁移新刀要改钉）；SearchResultsMinimalDiffGateTests 渲染名册带 AutoTagged（新 SELECT 字段要报名册）；AutoTagBadgeGateTests 判据单源反钉 GetAutoTagTombstones（「读墓碑」方案回潮即红）；MapItem 后移会顶落活账旧行号指针——动 MapItem 前先想 census（本批 P-24 旧号被顶落空・就地改号回平）。
- 验证：build 0 警告 0 错误；定向 75/75；全量 7864/7864（p357-full.trx・新基线＝7850＋14・首轮 1 红＝FallenPointer 18↔19 改号即平）；docgates 34/34；census 只 A 0 只 B 0（A=18 B=18）；count 322/322・317 结/5 开 VERDICT OK（P-311 本批翻牌）。
- 档：src 十档（Schema.sql/MigrationRunner/ItemModel/ItemRepository.Activity/ItemRepository.Items/ItemRepository.Search/ItemRepository.Tags/ItemCardViewModel/ItemCard.xaml/UiStrings）＋tests 五档（MigrationRunnerTests/StaleBookmarkGateTests/StarAutoTaggerTests/SearchResultsMinimalDiffGateTests/AutoTagBadgeGateTests 新档）＋docs/待决策事项.md（P-311 第五刀段＋余下/状态行改写＋题行翻 ✅＋P-24 两颗指针改号）＋两账本节。
- 下一刀候选：P-309 余下（软删除㉞＋预算调度）→P-308/310/312/313。

## 二百四十一、片358：P-309 第五刀软删除㉞——「留作纪念」键上卡（类型翻转・零迁移刀）：判据＝类型翻转非新列非删行（ItemType.StarMemorial=7・只许追加⛔ 重排・⛔ 手动创建——只经巡检卡那颗键翻转而来；Dead/Unstarred 确证行 UPDATE type='starmemorial'・notes/tags/health/stale 全不动；理由＝全仓 star 作用域 SQL 全带 type='githubstar'——类型一换对账/巡检/计数/卫生/统计/release 观察/自动打标候选全部自动出域＝对账口径单列零 SQL 清扫）＋复活全链零新代码（重新 star→同轮 UpsertOne conflict 臂 type=excluded.type 翻回→同轮 ReconcileStaleAsync 清 stale→SyncCompleted 巡检在册分型现读现判刷 Alive/Archived・conflict 臂不含 notes＝笔记标签全程不丢）＋巡检卡第二键「留作纪念」（Grid *,Auto,Auto・保守的路排前・与硬清同一可见性）＋仓储新面 SoftDeleteProbedStaleStarsAsync（BeginImmediate・作用域自卫同硬清・类型值经参数）＋「先留着」复用 cleanRowsKeep＋新键 6 颗三语＋GlyphOf 加臂 🕯️（与 ⭐ 分开——行还在星没了）＋零迁移刀（CurrentVersion 仍 15・Schema 无 memorial 字样）（全量 7864→7874）
- 接线：ItemModel.ItemType 追加 StarMemorial=7（XML doc 记复活链）；IItemRepository/ItemRepository.Health 新面 SoftDeleteProbedStaleStarsAsync（UPDATE type=@memorial・source='github' AND type='githubstar' AND stale=1 AND health IN (Unstarred,Dead)・>0 才 Notify）；SettingsPageViewModel.StarHealth 新命令 SoftDeleteStarHealthAsync（照 CleanStarHealthAsync 拍板形・dedupeKey "softdelete-star-health"）；SettingsPage.xaml 巡检卡三列 Grid 双键（软删除键 Column=1 在前・硬清 Column=2 殿后）；UiStrings 6 键三语（starHealthSoftDelete 族）；ItemCardPolicy.GlyphOf 加 ItemType.StarMemorial => "🕯️" 臂。
- 测试须知：SyncWriteTxnGateTests BeginImmediate 计数已 28（新写事务要回写计数）；EnumWireContractTests ItemType 冻结表已含 7（新枚举值要接两处：冻结 Theory 行＋无缺口数组）；ItemTypeGlyphGateTests 新类型必须给独立图标（落兜底「•」即红）且不许与既有图标撞名；StarHealthUiGateTests 节 D 反向钉「先留着」⛔ 另立与 schema ⛔ memorial；纪念行读路径＝MapItem Enum.TryParse ignoreCase 兜底降级 Bookmark（既有行为）・SearchPageViewModel type switch `_ => null` default 兜底——新 ItemType 值这两腿零改动即安全。
- 验证：build 0 警告 0 错误；定向 40/40＋修红后 82/82；全量首轮 4 红（全是指位闸门该红：写事务计数 27↔28＋枚举冻结＋图标两门）・修后 7874/7874（p358-full.trx・新基线＝7864＋10）；docgates 34/34；census 只 A 0 只 B 0（A=18 B=18）；count 322/322・317 结/5 开 VERDICT OK。
- 档：src 七档（ItemModel/IItemRepository/ItemRepository.Health/SettingsPageViewModel.StarHealth/SettingsPage.xaml/UiStrings/ItemCardPolicy）＋tests 五档（StarHealthAuditTests/StarHealthUiGateTests/EnumWireContractTests/ItemTypeGlyphGateTests/SyncWriteTxnGateTests）＋docs/待决策事项.md（P-309 第五刀三段＋余下/状态行改写＋P-308 谱㉞ 加片358 已落标）＋两账本节。
- 下一刀候选：P-309 第六刀预算调度（X-RateLimit-Remaining/Reset 头解析＋配额感知调度）→P-309 结案→P-308/310/312/313。

## 二百四十二、片359：P-309 第六刀预算调度——X-RateLimit 遥测＋配额感知让路（P-309 六刀全落收口结案）：判据＝遥测三件套（GitHubRateLimit.cs 新档住 Integrations：Snapshot readonly record struct〔值拷贝不再被追改〕＋RateLimit 状态类〔lock 线程安全・头缺席/坏值⛔ 动旧读数——304 常不带配额头，「这拍没读到」写成「回满」＝让路引擎失明〕＋Policy 纯函数）＋判据矩阵（null→跑〔没遥测不设卡〕；wanted≤0→跑；now≥Reset→跑〔小时窗重置〕；Remaining≥wanted＋底仓 200→跑；其余→整轮让路一颗不发）＋单一咽喉（GitHubClient 三私有包装 SendCoreAsync/GetCoreAsync/PostCoreAsync・_http 三动词各恰一处全在包装内・每条响应过 UpdateFrom・10 处直发点全改走）＋两台引擎挂接 log-only（巡检＝预算裁剪后问判据・紧张 toProbe 清空〔失联行留 Unknown〕；观察＝候选取出后问・紧张 return〔checked_at 不刷＝候选照旧排最前〕；重置时刻念 DateTimeText.MonthDayClock）＋零 UI/i18n/迁移（全量 7874→7893）
- 接线：GitHubRateLimit 挂在 GitHubClient.RateLimit（DI 单例客户端随三家共享）；测试预载法＝探一颗库外 repo（如 999）的响应带 X-RateLimit 头把遥测摆到位，再 RunAsync 验让路/回满——ProbeScriptHandler 与 ReleaseScriptHandler 都按 /repositories/{id} 解析，库外 id 无害。
- 测试须知：形状门 GitHubRateLimitTests.ClientShape 钉 _http.SendAsync(/GetAsync(/PostAsync( 各恰 1＋RateLimit.UpdateFrom( 恰 3——GitHubClient 新增请求腿⛔ 直发 _http（绕过咽喉＝不产遥测＝门红），走三包装；让路日志⛔ 内插日期格式（:HH:mm 等）——日期格式判据唯一主人在 DateTimeText.cs（DisplayDateFormatGate 会咬）；两台引擎让路径都只 log＋跳过，不写任何库面（Unknown/checked_at 原样＝下轮自然重排）。
- 验证：build 0 警告 0 错误；定向 67/67；全量首轮 1 红（DisplayDateFormatGate 内插 :HH:mm）→改走 DateTimeText.MonthDayClock 修绿・7893/7893（p359-full.trx・新基线＝7874＋19）；docgates 34/34；census 只 A 0 只 B 0；count 322/322・317 结/5 开 VERDICT OK。
- 档：src 四档（GitHubRateLimit 新档/GitHubClient 三咽喉/StarHealthAuditor/ReleaseAuditor）＋tests 三档（GitHubRateLimitTests 新档/StarHealthAuditTests/ReleaseWatchTests 加例）＋docs/待决策事项.md（P-309 第六刀三段＋题行翻 ✅＋状态行结案＋P-308 谱横切注记收官标）＋两账本节。
- 下一刀候选：P-309 已结案（六刀全落・横切限额治理收官）→P-308/310/312/313。

## 二百四十三、片360：P-323 第一刀㉝交换格式——星族可交换 JSON 引擎半刀（十强后分层·主权基础首刀・不出界面）：判据＝交换≠备份（备份＝回滚点〔全库快照・PascalCase・校验和〕；交换＝可移植面〔星族身份＋内容＋标签笔记・camelCase・无校验和〕——信封字段无重叠面，拿错一眼可辨）＋契约钉在模型上（[JsonPropertyName] 显式钉・⛔ 靠序列化选项传播——对外契约 v1 不可撤回）＋v1 只收星族两型（githubstar＋starmemorial——纪念行笔记标签同样是用户数据；书签/待办/剪藏留 v2）＋只带拿走后仍有意义的面（health/stale/ExtraJson 本体/description/stars_count 不带；starredAt/language 解出平铺）＋隐藏行照收（IncludeHidden=true・Limit=int.MaxValue——浏览默认 500 会悄悄丢行）＋纪念行走 TryReadJson（Item 版 TryRead 带 GitHubStar 门会挡纪念行；字符串版前提「SQL 写死 source＋type」正合引擎 TypeFilter 形）＋null 缺席・tags 永写（WhenWritingNull；空标签写 []——缺席被误读成「没有标签栏」）＋引擎止于产 JSON 文本（写文件/选路径归界面刀）
- 接线：StarExchangeService（Core\Exchange）ctor 注 IItemRepository；ExportAsync 产 JSON 文本——星族两型各一次 GetAllAsync（TypeFilter/IncludeHidden=true/Limit=int.MaxValue/Sort=recent）拼合；GitHubStarExtra.TryReadJson 是 starredAt/language 唯一解析入口。
- 测试须知：ExchangeEnvelope/ExchangeItem 字段名全钉 [JsonPropertyName]（camelCase 契约）——加字段＝升 version 2＋导入器按版本认；新类型收录同理先升版本；测试反序列化默认选项即认（契约不随调用方选项走）。
- 验证：build 0 警告 0 错误；定向 7/7；全量一次过 7900/7900（p360-full.trx・新基线＝7893＋7）；docgates 34/34；census 只 A 0 只 B 0；count 323/323・318 结/5 开 VERDICT OK（P-323 新立）。
- 档：src 两新档（Exchange\ExchangeEnvelope.cs＋Exchange\StarExchangeService.cs）＋tests 一新档（StarExchangeTests.cs）＋docs/待决策事项.md（P-323 新立块＋P-308 谱㉝ 已落标）＋两账本节。
- 下一刀候选：P-323 界面刀（导出入口：设置页按钮＋SaveFileDialog）或 P-308 谱分层续推（⑪清单导出）。

## 二百四十四、片361：P-323 第二刀㉝交换格式导出入口——设置页备份卡第四颗按钮（引擎→picker→写盘→回执全链・不出新卡）：判据＝宿主＝备份卡按钮行（备份与交换同卡不同职责〔回滚点 vs 可移植面〕・tooltip 说清「不是又一种备份」・状态行与忙碌位共用 IsBackupBusy）＋选择器双路（普通权限 FileSavePicker〔.json〕；提权/宿主不可用退回 CenteredDialog.PromptAsync——复用备份区三键 exportTo/pathExample/export・⛔ 另立第二措辞；手输无扩展名补 .json）＋回执走 BackupStatus（成功带路径/失败带异常消息・数据走实参；几 MB 不设取消钮）＋词表三语 5 键（exchange/exchangeTip/exchangeFileLabel/exchangeExported/exchangeExportFailed）
- 接线：SettingsPage.xaml.cs 构造取 _exchange（App.Services.GetRequiredService・DI 单例与 _backup 同款形）；ExportExchange_Click＝闩前闸→RequestExchangePathAsync（双路）→_exchange.ExportAsync()→File.WriteAllTextAsync→回执→finally 释放；picker 标签 LocMessage.Of("settings.data.exchangeFileLabel").Render()（FileTypeChoices 要字符串・✅CarrierLabel 同款合规出口）。
- 测试须知：BackupWordGate `.Render()` 计数 4→5＋`.Render(), new[] {` 2→3（第五颗来历在门注释）——SettingsPage.Backup.cs 新增 .Render() 调用先看这颗门；活档历史段行号指针被本批加行顶漂时按片350 先例删号留锚（保史实不换新号）。
- 验证：build 0 警告 0 错误；定向 12/12；全量首轮 2 红（census 棘轮＋BackupWordGate 计数）→修后 27/27→7905/7905（p361-full.trx・新基线＝7900＋5）；docgates 34/34；census 只 A 0 只 B 0；count 323/323・318 结/5 开 VERDICT OK。
- 档：src 五档（SettingsPage.xaml/xaml.cs/Backup.cs/App.xaml.cs/UiStrings.cs）＋tests 一新档（ExchangeExportUiGateTests.cs 5 例）＋BackupWordGateTests 推门＋docs/待决策事项.md（P-323 第二刀段＋历史段删号留锚）＋两账本节。
- 下一刀候选：P-323 收口评估（⑬导入器是否本 P 范围——互通族另一向・或另立）或 P-308 谱分层续推（⑪清单导出）。

## 二百四十五、片362：P-324 第一刀⑪清单导出——star 清单 markdown 引擎半刀（丁分享族・不出界面）：判据＝与㉝分工（交换给机器〔结构化 JSON〕・清单给人〔markdown 阅读形〕）＋范围＝在册 star「值得看」面（stale 内存滤——死链不发〔清单信誉比全量重要〕・hidden 不公开・纪念 type 天然排除）＋排序＝「最近 star」（Sort="starred" 现成腿・与主界面同口径）＋行形（`- [title](uri) — desc`・空描述无尾巴・方括号转义・换行折空格）＋标题语言中性（`# GitHub Stars (N)` 零 i18n 键）＋HTML 归第二刀＋引擎止于产文本
- 接线：StarListExporter（Core\Exchange）ctor 注 IItemRepository；ExportMarkdownAsync＝GetAllAsync（TypeFilter="githubstar"/IncludeHidden=false/Limit=int.MaxValue/Sort="starred"）→内存滤 Stale→StringBuilder 拼行（EscapeLinkText/SanitizeDescription 两清洗纯函数）。
- 测试须知：stale 造法＝ReconcileStaleAsync 对账撤下（StarHealthAuditTests 同款）；清单标题/行全语言中性零键——将来加分组/笔记面时先过「读者语言不可知」这关（分享文档 ⛔ 预设读者与作者同语言）。
- 验证：build 0 警告 0 错误；定向 7/7；全量一次过 7912/7912（p362-full.trx・新基线＝7905＋7）；docgates 34/34；census 只 A 0 只 B 0；count 324/324・318 结/6 开 VERDICT OK（P-324 新立）。
- 档：src 一新档（Exchange\StarListExporter.cs）＋tests 一新档（StarListExporterTests.cs 7 例）＋docs/待决策事项.md（P-324 新立块＋P-308 谱⑪ 已落标）＋两账本节。
- 下一刀候选：P-324 第二刀（HTML 渲染＋导出入口——收口⑪清单页全链）。

## 二百四十六、片363：P-324 第二刀⑪清单导出——HTML 渲染＋导出入口（收口⑪全链・P-324 结案）：判据＝HTML 同一份读数另一种输出（共用私有读数 GetLiveStarsAsync——排除与排序口径一处共享不分叉）＋单文件自包含（内嵌 CSS＋系统字体栈・零外链零脚本）＋HTML 转义（`<script>` 不转义＝注入——清单是发出去给人打开的文件；`&` 第一个换）＋入口＝备份卡第五颗按钮「导出清单…」（与交换档同卡不同受众・tooltip 说清两份各给谁）＋格式在保存框里选（FileTypeChoices .md/.html 双下拉平级）＋按扩展名分流引擎（.html 走网页・其余 markdown 默认）＋提权兜底复用备份区三键＋手输无扩展名补 .md＋回执走 BackupStatus（数据走实参✅P-178）＋忙碌位共用
- 接线：StarListExporter 加 ExportHtmlAsync（DOCTYPE/viewport/内嵌 style/`<li><a>` 行形・EscapeHtml 四字符转义）＋GetLiveStarsAsync 私有读数（markdown/HTML 共用）；SettingsPage 备份卡第五颗按钮（list/listTip 键）→ExportList_Click（闩→RequestListPathAsync→按扩展名分流→WriteAllTextAsync→回执）；picker 双格式（listMarkdownLabel/listHtmlLabel）＋提权兜底 PromptAsync（exportTo/pathExample/export 三键复用）；App.Services DI 注册 StarListExporter＋SettingsPage 构造 `_list` 取件；UiStrings 6 键三语（list/listTip/listMarkdownLabel/listHtmlLabel/listExported/listExportFailed）。
- 测试须知：HTML 例只罩渲染层独有面（读数口径已被 markdown 例罩住——共用同一私有读数法）；HTML 转义例抓「`<script>` 全转成实体」（注入挡）；BackupWordGate 新口径＝`.Render()` 恰 7（ex 恰 2＋`.Render(), new[] {` 恰 5〔第六/七颗＝清单 picker 双格式标签〕）——UI 新增取词点先看这颗门。
- 验证：build 0 警告 0 错误；定向 31/31；全量一次过 7922/7922（p363-full.trx・新基线＝7912＋10）；docgates 34/34；census 只 A 0 只 B 0；count 324/324・319 结/5 开 VERDICT OK（P-324 结案）。
- 档：StarListExporter.cs（ExportHtmlAsync＋重构）＋SettingsPage.xaml/SettingsPage.xaml.cs/SettingsPage.Backup.cs＋App.xaml.cs＋UiStrings.cs（6 键）＋tests 三档（ListExportUiGateTests 新 5 例・StarListExporterTests 推 12 例・BackupWordGateTests 推门）＋docs/待决策事项.md（P-324 结案块＋谱⑪ 全落标）＋两账本节。
- 下一刀候选：P-323 收口评估（⑬导入器是否本 P 范围——互通族另一向・或另立 P 项）或 P-310 命令面板余下（命令集扩充/最近使用排序/模糊匹配）。

## 二百四十七、片364：P-323 第三刀㉝交换格式导入引擎——读侧半刀（收口评估裁决「导入器归本 P」・不出界面）：判据＝收口评估（谱㉝「换机器数据不丢」没有读侧断头；契约 v1 出手不可撤回，读侧是最强验证〔round-trip〕；谱⑬＝外部源导入不同族）＋已有行跳过保本地（死照不覆盖活行——UpsertOne 冲突臂整写 extra_json・跳过幂等无害）＋校验 fail-fast（坏 JSON/非本格式同臂・版本带号・损坏带序号・校验圈在落库前〔All-or-Nothing〕）＋ExtraJson 重建（StarredAt/Language 放回——「最近 star」排序才活着；FullName/Owner/Repo 从 title 拆 Split('/', 2)；SyncedAt=导入拍〔P-34B 首见口径〕）＋标签走 SetItemTagsAsync（RETURNING id 回填）＋时刻原样带回
- 接线：StarExchangeService.ImportAsync(json)→ExchangeImportResult(Imported, Skipped)：Deserialize<ExchangeEnvelope>（JsonOptions）→NotOurs/BadVersion/Corrupt 三校验臂（BackupFormatException・LocMessage 键 exchangeImportNotOurs/BadVersion/Corrupt）→known 集（两族 GetAllAsync・IncludeHidden・全量）→校验圈（TryParseType 认串不认数・sourceId 缺拒）→未见行 ToItem 重建（meta 序列化回 ExtraJson）→UpsertAsync＋逐行 SetItemTagsAsync。
- 测试须知：round-trip 用第二座真库（SecondDbAsync helper）＝「换机器」最小仿真；目标库种行 ⛔ 用绑死第一库的 SeedAndGetAsync（片364 首轮红即此坑——种错库 skip 判据全空）；TitleTruncation 门抓 `.Title[..]` 切片形——拆 owner/repo 用 Split('/', 2)，⛔ 标题切片。
- 验证：build 0 警告 0 错误；定向首轮 1 红（种错库）→修后 113/113；全量首轮 1 红（TitleTruncation 门）→修后全量 7928/7928（p364-full.trx・新基线＝7922＋6）；docgates 34/34；census 只 A 0 只 B 0；count 324/324・319 结/5 开 VERDICT OK。
- 档：StarExchangeService.cs（ImportAsync＋ExchangeImportResult＋TryParseType＋ToItem）＋UiStrings.cs（3 键三语）＋tests/StarExchangeTests.cs（推至 13 例）＋docs/待决策事项.md（P-323 第三刀段＋题行改平＋谱㉝ 落标更新）＋两账本节。
- 下一刀候选：P-323 第四刀（导入入口——备份卡「导入交换档…」按钮：FileOpenPicker＋提权兜底＋回执 Imported/Skipped・收口 P-323 全链）。

## 二百四十八、片365：P-323 第四刀㉝交换格式导入入口——备份卡「导入交换档…」第六颗按钮（引擎→picker→读档→ImportAsync→回执全链・四刀全落收口结案）：判据＝宿主＝备份卡第六颗（「导出交换档」与「导出清单」之间——两向成对相邻；tooltip 先打招呼「已有的不动」——回执 Skipped 读数才不吓人）＋选择器双路（FileOpenPicker 只列 .json；提权退 PromptAsync 复用 importFrom/import 两键；手输不补扩展名——指向的是已存在的文件，与导出侧方向相反）＋回执走 BackupStatus（exchangeImported 带 Imported/Skipped 双读数——「已有的不碰」⛔ 静默吞掉；fail-fast 三张脸 ex.Reason 原样上屏 ⛔ 再包失败键；意外臂 exchangeImportFailed）＋英文列 label 形（回执初稿「{0} entries」「{1} were」被 RssPlural 两把尺同咬——{0}=1 读「1 entries」语法也确实错；改「名词摆数字前・单复数同形」⛔ 推门钉子）＋BackupWordGate 不推（预判兑现：零新取词点）
- 接线：ImportExchange_Click（闩→RequestExchangeImportPathAsync→File.ReadAllTextAsync→_exchange.ImportAsync→回执双读数；BackupFormatException 臂 ex.Reason 直赋 BackupStatus）＋RequestExchangeImportPathAsync（FileOpenPicker.FileTypeFilter.Add(".json")；提权/宿主不可用退 PromptAsync・placeholder 给刚导出的那个位置）。
- 测试须知：回执英文列写「{0} 名词」形会被 RssPluralGateTests 两把尺同咬（Tight 尺抓槽后 s 尾词・BeVerb 尺抓槽后 be/have）——新写回执一律 label 形（名词摆数字前）；打开侧 picker 无 FileTypeChoices（那是保存侧的），只有 FileTypeFilter。
- 验证：build 0 警告 0 错误；定向 31/31 一次过；全量首轮 2 红（RssPlural 两尺）→修后定向 123/123→全量 7932/7932（p365-full.trx・新基线＝7928＋4）；docgates 34/34；census 只 A 0 只 B 0；count 324/324・320 结/4 开 VERDICT OK（P-323 结案）。
- 档：SettingsPage.xaml（第六颗按钮）＋SettingsPage.Backup.cs（ImportExchange_Click＋RequestExchangeImportPathAsync）＋UiStrings.cs（4 键三语）＋tests/ExchangeImportUiGateTests.cs（新・4 例）＋docs/待决策事项.md（P-323 结案块：题行改平＋第四刀段＋状态行结案＋谱㉝ 结案标）＋两账本节。
- 下一刀候选：P-310 命令面板余下（命令集扩充/最近使用排序/模糊匹配）／P-312 状态行收口评估／P-320 结案余挂账 RuleEditorView（⑭规则编辑界面・开刀前 question 问方向）。

## 二百四十九、片366：P-310 第三刀㉕命令面板命令集扩充——画板双入口＋组件面板开关（12→15 命令・三刀全落收口结案）：判据＝收口评估（候选四件逐颗裁决：画板✓收两颗〔⛔ 只收续上＝「新开」只剩托盘一条路〕；组件面板✓收一颗〔widget.menuToggleAll 键面自明・menuShowAll 那两颗在面板孤行丢语境〕；快照/备份✗裁〔跳页已覆盖・动作无主窗谓词〕；最近使用✗裁〔注册表序＝可学习的固定位置〕；模糊匹配✗裁〔15 条清单包含匹配已即打即中〕）＋可见性闸推一格（boards 双臂 LoadBoardsEnabled——「假入口」裁决同款・面板与直达键两路共用）＋执行全交回已有出口（OpenBoardsWindowAsync 两臂＋ToggleAllAsync）＋i18n 零新键（三命令名全复用现有键）
- 接线：CommandPaletteCommands 加 tray.boards（E70F）/tray.boardsNew（E710）/widget.menuToggleAll（E7B7）＋IsPaletteCommandKeyVisible 加 `"tray.boards" or "tray.boardsNew" => _settings.LoadBoardsEnabled()`＋RunPaletteCommand 加三 case（OpenBoardsWindowAsync resumeLast true/false・_widgetManager.ToggleAllAsync）。
- 测试须知：面板命令清单加条＝CommandPaletteGateTests 的 CommandKeys 名单同步 +1（节 A 计数断言 `Count(reg, "new(\"")` 与节 B case 遍历都从名单派生）；可见性闸新臂要节 G 式逐字钉（不然开关关掉时面板留「点得出却没板可开」的假入口）。
- 验证：build 0 警告 0 错误；定向 191/191 一次过；全量 7933/7933（p366-full.trx・新基线＝7932＋1）；docgates 34/34；census 只 A 0 只 B 0；count 324/324・321 结/3 开 VERDICT OK（P-310 结案）。
- 档：CommandPaletteCommands.cs＋MainWindow.CommandPalette.cs＋tests/CommandPaletteGateTests.cs（CommandKeys＋3・节 G）＋docs/待决策事项.md（P-310 结案块：题行改平＋第三刀段＋状态行结案＋谱㉕ 落标）＋两账本节。
- 下一刀候选：P-312 状态行收口评估（⑦研究队列——余 ⑱进度组件〔远期〕与 due 默认〔待议〕）／P-313「首见基线预热」开关（待议）评估收口。

## 二百五十、片367：P-312＋P-313 双收口评估结案（纯文档片・清空任务队列兑现——唯余 P-308 总谱永开）：判据＝P-312 余下三件逐颗裁决（⑱进度组件✗裁出本 P——辛·组件族独立向・做时另立 P 项；「本周」due 默认✗维持不默认＝终裁——待办家族语义＝截止用户自己定；入口按钮图片预览✗裁——微件级装饰・菜单文字自明・行快照保持文本）＋P-313「首见基线预热」开关✗裁不做（首见不发本就是缺省行为〔第一刀设计裁决〕・预算轮转 50/轮「没查过的先」自动预热全库・加开关引入「预热中/完成」状态面无真实诉求・①巡检同构从未需要预热开关）＋谱落标补全（甲①②③＋丙⑦ 四行——①＝P-309 六刀全落片359 收口・②＝P-314 收口・③＝P-313 结案・⑦＝P-312 结案：谱甲乙丙三组十强向全部有主有落）
- 接线：零代码改动（纯文档收口评估片——片348 回灌翻牌先例）。
- 测试须知：纯文档片不豁免验证——三账改动后 count/docgates/census 照跑（文档门对账本敏感）；全量持平跑一遍兜底（p367-full.trx・7933/7933）。
- 验证：build 0 警告 0 错误；全量 7933/7933（持平・p367-full.trx）；docgates 34/34；census 只 A 0 只 B 0；count 324/324・323 结/1 开 VERDICT OK（P-312/P-313 双结案）。
- 档：docs/待决策事项.md（P-312/P-313 两结案块：题行改平＋收口评估段＋结案状态行・原进行中行 append-only 注记化；谱甲①②③＋丙⑦ 落标四行）＋两账本节。
- 下一刀候选：清空兑现后转谱面评估（谱丁分享族⑫⑬/卯㊱/丑组㉖-㉜ 未落向）或 RuleEditorView（⑭规则编辑界面）——开刀前 question 问方向。

## 二百五十一、片368：P-325 新立第一刀⑥「被遗忘的 star」——打开埋点落库＋最久未打开排序档（检索纵深层首向・Schema v16）：判据＝访问史不落活动表（滚动清理＋无「打开」Kind）→ items.last_opened_at INTEGER 直列（NULL＝从未打开＝最被遗忘・存量补列不猜・同步不碰）＋埋点＝ItemCardActions.Open 真 URI 臂唯一主人（fire-and-forget・点开即访问・catch 收编）＋写面三不（不碰 updated_at/不 Notify/不记活动）＋forgotten 排序档双腿同名臂（浏览＋搜索・两腿同档同序・置顶永远在前）＋随机翻牌裁归⑰/⑱组件族「今日 star 摘要」另立刀
- 接线：Schema.sql（建表尾加列）＋MigrationRunner（CurrentVersion 16＋MigrateV16 ColumnExists 幂等）＋IItemRepository/ItemRepository.Items（TouchOpenedAsync 写面）＋两条排序 switch 加 "forgotten" 臂＋ItemCardActions 真 URI 臂埋点＋MainWindow.Search SortOptions 第 6 档（tipKey 具名）＋UiStrings 2 键（sort.forgotten/sort.forgottenTip）。
- 测试须知：CurrentVersion 抬号要推两颗钉——StaleBookmarkGate 的裸串钉（`public const int CurrentVersion = 16` 逐字）＋I18nWiringGate 的排序档配对账（`LocOption.T("sort.` 计数・tipKey 计数）；可空列断 NULL 用 ScalarRaw 判 DBNull（Scalar<T> 的 Convert.ChangeType 吃不下 DBNull）。
- 验证：build 0 警告 0 错误；定向首轮 2 红（配对账钉＋DBNull）→修后 188/188；全量首轮 1 红（CurrentVersion 裸串钉）→修后 7945/7945（p368-full2.trx・新基线＝7933＋12）；docgates 34/34；census 只 A 0 只 B 0；count 325/325・323 结 2 开 VERDICT OK（P-325 新立）。
- 档：数据面五档＋UI 面三档＋两个新测档（ForgottenStarTests/ForgottenSortUiGateTests）＋三个推门测档（MigrationRunnerTests/I18nWiringGateTests/StaleBookmarkGateTests）＋docs/待决策事项.md（P-325 新立块＋谱乙⑥ 落标）＋两账本节。
- 下一刀候选：P-325 余下评估（「今日 star 摘要」组件或健康报告读数卡）或收口；检索纵深层续向（⑤搜索债主线/㉛㉙㉚）。

## 二百五十二、片369：P-325 收口评估结案（纯文档片・⑥全谱归宿落定）：判据＝余下两件逐颗裁决（「今日 star 摘要」组件✗裁出——谱⑱头牌〔「每天翻一颗被遗忘的」住⑱不在⑥〕・动工⑱时另立 P・last_opened_at 数据锚已备・编号澄清：WidgetKind=17 枚举号≠谱向号⑱；健康报告读数卡✗裁出——「多久没看」习惯读数属谱⑯子面・排序档直达已兑现⑥本体・读数卡是重复镜子・做⑯时另立）＋⑥两半归宿全落（排序半全链落地・翻牌半裁归谱⑱数据锚已备）
- 接线：零代码改动（纯文档收口评估片）。
- 测试须知：纯文档片不豁免验证——三账改动后 count/docgates/census 照跑；全量持平兜底。
- 验证：build 0 警告 0 错误；全量 7945/7945（持平・p369-full.trx）；docgates 34/34；census 只 A 0 只 B 0；count 325/325・324 结/1 开 VERDICT OK（P-325 结案）。
- 档：docs/待决策事项.md（P-325 结案块＋谱乙⑥ 落标全落）＋两账本节。
- 下一刀候选：检索纵深续向——⑤搜索债主线（大刀）或丑组小刀（㉙/㉚）；谱⑱「今日 star 摘要」组件为组件族候选。

## 二百五十三、片370：P-326 新立即结（⑤「描述/topics 进全文索引」一刀收口・topics 全量进 FTS）：判据＝探面发现债已大半自愈（description 早已在拼接口径・topics 前 10 颗经标签路径已进 FTS——真缺口＝Take(10) 截断〔GitHub topics 上限 20 颗〕）＋索引面与展示面两面分离（展示面标签维持 Take(10)・索引面全量追加进 searchText・映射层 ⛔ 动・重复进索引无害）＋存量行零迁移（同步每轮 upsert 整写自愈・stale 不重写）
- 接线：ItemRepository.cs 的 UpsertOne 拼接处加 GitHubStar 臂——读 GitHubStarExtra.TryReadJson(item.ExtraJson)?.Topics 全量追加进 searchText（在 CJK 展开之前）；展示面标签路径（GitHubSource 的 Take(10)）不动。
- 测试须知：TopicIndexTests 是真库测（temp db＋EnsureSchema＋UpsertAsync）——星行构造形照 ForgottenStarTests 模板；第 15 颗可搜＝Take(10) 之外命中即证索引面全量；description 回归钉守住⑤另一半。
- 验证：build 0 警告 0 错误；定向首轮 3/3 绿（零修红）；全量首轮 7948/7948（p370-full.trx・新基线＝7945＋3）；docgates 34/34；census 只 A 0 只 B 0；count 326/326・325 结/1 开 VERDICT OK（P-326 新立即结）。
- 档：ItemRepository.cs（拼接处 GitHubStar 臂）＋NEW TopicIndexTests.cs＋docs/待决策事项.md（P-326 块＋谱乙⑤ 落标全落）＋两账本节。
- 下一刀候选：检索纵深续向——丑组小刀（㉙/㉚/㉛）或谱⑱「今日 star 摘要」组件（组件族候选・数据锚已备）。

## 二百五十四、片371：P-327 ㉚「生命周期状态机」第一刀：判据＝状态本体三件套（items.lifecycle TEXT 列 v17 双轨出生〔Schema.sql 建表尾＋MigrateV17 ColumnExists 幂等・CurrentVersion 17〕＋LifecycleState 四值白名单冻结〔studied/using/archived/dropped・写面收口・白名单外与 null 同臂清 NULL〕＋NULL＝未设缺省即「全新」）＋「标记为」子菜单五项（四值＋清除・显隐判据＝ShowsLibraryActions・值只从常量来⛔ 裸串）＋第四枚徽标（即时出/收不等重载・徽标字与菜单项同词在词表四键）＋双防线反馈（RowGone〔P-40〕＋WriteFailed 先当面说再记日志——HiddenRestoreNoticeGate 门钉 3→4）＋备份链路（UserStateRecord 第 6 参带默认 null 天然兼容旧档・导出 WHERE 加 lifecycle 臂・导入 UPDATE 加列）＋活动口径（ItemModify 黄・写面不记活动）
- 接线：v17 三度实证套路——MigrateV17＋调度行＋Schema.sql 建表尾＋CurrentVersion 抬号＋MigrationRunnerTests 双例＋StaleBookmarkGate 裸串钉同步；渲染面 8 处 SELECT 扩列（replaceAll 形）；MapItem 22 号位防御式读（FieldCount 守卫・没带的读路径自动落 null）；ItemCardActions 用 word 形（与隐藏/置顶/笔记三宿主同形——HiddenRestoreNoticeGate 罩单行状态写一颗不落）。
- 测试须知：LifecycleTests 真库测（temp db＋EnsureSchema＋ItemRepository・构造形照 ForgottenStarTests 模板）；LifecycleGateTests 是 SourceGate（测试工程 ⛔ 引用 StarMark.UI・范式照 ForgottenSortUiGateTests）；导出 WHERE 语义＝只导「有用户状态可丢」的行（hidden≠0 OR pinned≠0 OR notes≠'' OR lifecycle IS NOT NULL——没标过的行不进导出）。
- 验证：build 0 警告 0 错误；定向首轮 52/52 绿零修红；全量首轮两红修毕（HiddenRestoreNoticeGate 计数钉随第四宿主 3→4〔非修门是补接线〕＋活档两颗 Items.cs 历史行号指针落空换散形〔census 回 18 对齐〕）；全量 7962/7962（p371-full2.trx・新基线＝7948＋14）；docgates 34/34；census 只 A 0 只 B 0；count 327/327・326 结/1 开 VERDICT OK（P-327 第一刀立账）。
- 档：Schema.sql/MigrationRunner.cs/ItemModel.cs/IItemRepository.cs/ItemRepository.Activity.cs/ItemRepository.Items.cs/ItemRepository.Search.cs/BackupContracts.cs/BackupRepository.cs/ItemCard.xaml/ItemCard.xaml.cs/ItemCardViewModel.cs/ItemCardActions.cs/UiStrings.cs＋NEW LifecycleTests.cs/LifecycleGateTests.cs＋MigrationRunnerTests.cs/StaleBookmarkGateTests.cs/HiddenRestoreNoticeGateTests.cs＋docs/待决策事项.md（P-327 块＋谱丑㉚ 落标＋两颗历史指针换散形）＋报告 **§七百五十九**＋本节。
- 下一刀候选：P-327 第二刀（lifecycle 过滤腿——BrowseFilter.Lifecycle＋浏览/搜索两腿 WHERE＋过滤下拉档）或检索纵深续向（㉛对比研究/㉙版本锚定笔记）；谱⑱「今日 star 摘要」组件候选。

## 二百五十五、片372：P-327 ㉚「生命周期状态机」第二刀（两刀全落结案）：判据＝Unlabeled 读面哨兵（LifecycleState.Unlabeled＝下拉「全新（未标注）」档身份〔lifecycle IS NULL〕・不进 All 白名单・IsValid 恒 false——写面收不到它，防「未标注」变第五个真值・单旋钮优于双属性）＋⛔ type 闸门（与语言/健康腿不同：lifecycle 面向所有真入库条目〔片371 裁决〕——两腿谓词不带 star 闸门・LifecycleCombo 不随 file 源禁用）＋浏览腿（GetAllAsync WHERE：Unlabeled→IS NULL／四值→@lifecycle）＋搜索腿双参形（@lc IS NULL OR i.lifecycle = @lc OR (@lc_unl = 1 AND i.lifecycle IS NULL)——Unlabeled 时 @lc 照绑哨兵串非 NULL〔防第一臂整臂放行〕・谓词进 CTE〔P-49 那条链〕）＋合并侧虚拟行钉一道（四值臂 null 恒不匹配自动排除・Unlabeled 臂 i.Id > 0 再钉〔虚拟行 Id=0〕）＋WithFetchWindow 手抄清单带 Lifecycle（漏抄＝深页静默少一批）＋传播形（单一事实源 MainViewModel.CurrentLifecycleFilter＋event・FolderTreePage 订阅＋BrowseFilter・SearchPage 副本 CurrentLifecycle〔语言下拉同款〕＋关键词腿＋浏览腿・SearchService 退化标签浏览同样转发）＋工具栏第六颗下拉（LifecycleCombo 三键・六档〔全部＋四值档名词复用词表四键＋Unlabeled〕・「数据项＋模板」口径）
- 接线：哨兵单旋钮套路——读面专值不进写面白名单（IsValid false 双保险）；谓词双参形（@lc 照绑哨兵串＋@lc_unl 旗标——「绑 null 会整臂放行」那一坑写在绑定注释里）；合并侧后过滤三态（四值臂自动排除虚拟行/Unlabeled 臂 Id>0 钉/无过滤不动）；门钉随新下拉抬的四处同抬（I18nWiring 占位・悬停・MainBarNameKey 名单＋计数＋trilingual・CalcWordGate 共用主人计数）。
- 测试须知：LifecycleFilterTests 真库测双腿（构造形照 LifecycleTests 模板）；⛔ type 闸门那例用文件行带 lifecycle 证「全部来源」视图下可见（照抄语言/健康的 star 闸门当场红）；LifecycleGateTests 节 G 的 DoesNotContain 反钉（LifecycleCombo.IsEnabled 不许出现＝通用维度错当 star 维度当场红）；活档插行前先想行号指针（本片四颗新落空：SearchService.cs 两颗＋MainViewModel.cs 两颗——全按片371 散形口径换掉）。
- 验证：build 0 警告 0 错误；定向首轮 144/144 绿零修红；全量首轮两红修毕（CalcWordGate 共用主人计数随新下拉 19→20＋census 22↔18 四颗新落空指针换散形——非修门是补接线）；全量 7975/7975（p372-full2.trx・新基线＝7962＋13）；docgates 34/34；census 只 A 0 只 B 0；count 327/327・326 结/1 开 VERDICT OK（P-327 两刀全落结案）。
- 档：ItemModel.cs/IItemRepository.cs/IItemSource.cs/ItemRepository.Items.cs/ItemRepository.Search.cs/SearchService.cs/MainViewModel.cs/FolderTreePageViewModel.cs/SearchPageViewModel.cs/MainWindow.xaml/MainWindow.Search.cs/UiStrings.cs＋NEW LifecycleFilterTests.cs/LifecycleGateTests.cs＋I18nWiringGateTests.cs/MainBarNameKeyGateTests.cs/CalcWordGateTests.cs＋docs/待决策事项.md（P-327 块两刀全落结案形＋谱丑㉚ 落标＋四颗历史指针换散形）＋报告 **§七百六十**＋本节。
- 下一刀候选：检索纵深续向（㉛对比研究〔缺 license 数据面＝数据＋UI 双新刀〕/㉙版本锚定笔记）；谱⑰＝庚开工链/谱⑱「今日 star 摘要」组件候选（lifecycle 数据锚已备）。

## 二百五十六、片373：P-328 ㉛「对比研究」第一刀（license 数据面全链）：判据＝真缺口定位（对比卡三根腿〔语言/活跃度/license〕前两根全在库，license 全库零捕获——starred payload 自带 license 引用、映射层此前被丢・fork/parent 的 P-319 同款「payload 自带被丢」族）＋meta 形而非 v18 列（license 是显示读数不是查询键——对比卡并排显示不做 license 过滤/排序；extra_json 通道零 schema 改动零备份改动〔ExportItemsAsync 整带 extra_json〕）＋两腿一属性分层（LicenseSpdxId＋LicenseName 原样落 meta；显示取舍 LicenseDisplay 住数据模型层〔Abstractions 可测・⛔ 搬进 UI〕）＋映射层不裁・显示层裁（GitHub 对无标准 license 的 repo 回 spdx_id="NOASSERTION"——映射层原样透传〔裁在映射层＝丢原文〕；LicenseDisplay 取舍＝SPDX 优先〔跳 NOASSERTION〕→退化 name〔跳「Other」零信息名〕→空串〔卡片行整行收掉〕）＋SPDX 标识不加词不翻译（MIT/Apache-2.0 是法定名词——零 i18n 新键零门钉抬）＋卡片显示宿主＝Stars 行同款淡色行（构造时算好缓存、绑定路径不重解 extra_json；首见快照与 license 合成一次 TryRead）＋存量行回填口径（upsert 冲突臂整写 extra_json——starred 列表再变那轮起随行带；304 轮零条不回填——同 PushedAt/Fork 既有口径）
- 接线：payload 自带字段收编套路——ApiModel 加引用腿（snake_case 反序列化自动收）→ meta 两腿透传（空串归 null 口径同 ParentFullName）→ 显示取舍住模型层（LicenseDisplay 计算属性）→ 卡片 VM ctor 一次解析双读数缓存（口径同 _firstSeenStars）→ XAML bind＋显隐门成对；LicenseGateTests 的分层反钉三连（取舍不许在 UI 第二份〔NOASSERTION/Other 反钉〕＋映射层无显示取舍〔MethodBody 反钉〕＋TryRead 计数＝1〔getter 重解当场红〕）。
- 测试须知：LicenseDisplay 单测住 GitHubSourceTests（meta 是映射产物，同族归档）；LicenseGateTests 是 SourceGate（Markup 非 SourceGate 成员——XAML 直接 ReadRepoFile，各类自带私有 helper 才是 Markup）；Code() 抹注释后禁项断言才准（注释里引用 NOASSERTION 讲为什么不算违规——#123 口径）。
- 验证：build 0 警告 0 错误；定向首轮 36/36 绿零修红；全量首轮 7988/7988 绿零修红（新基线＝7975＋13）・p373-full.trx。
- 档：GitHubClient.cs/ItemModel.cs/GitHubSource.cs/ItemCardViewModel.cs/ItemCard.xaml＋GitHubSourceTests.cs 扩＋NEW LicenseGateTests.cs＋docs/待决策事项.md（P-328 块新立〔第一刀立账・进行中〕＋谱丑㉛ 落标）＋报告 **§七百六十一**＋本节。
- 下一刀候选：P-328 第二刀（并排对比卡 UI——多选交互模型＋对比视图另片）或㉙版本锚定笔记；谱⑱「今日 star 摘要」组件候选。

## 二百五十七、片374：P-328 ㉛「对比研究」第二刀（并排对比卡全链）：判据＝入口＝卡片菜单 toggle・菜单字 Opening 现贴（「加入对比/移出对比」一颗 MenuFlyoutItem〔CanCompare＝issue 收藏镜像：只认真入库 star 行〕；在篮状态两次开菜单之间随时会变〔工具栏清空/对比面 ✕〕——静态字必然撒谎，「现在点会发生什么」不可发现的 toggle 等于没有）＋选择篮住 Abstractions・选择态唯一一份（CompareBasket 纯逻辑：三态 Toggle{Added,Removed,Full}/上限 4/Remove/Clear——UI 外可测；MainViewModel〔DI 单例〕持唯一一份，对比面/菜单/工具栏全读它；事件只能在声明类内触发→三个包装方法出口〔空转护栏：不在篮不空发事件〕）＋上限 4・篮满拒绝＝Full 三态回执（选型场景「两三候选带一颗备胎」够用，再多列并排读不动〔横向滚动是坏对比〕；⛔ 假装成功）＋工具栏双键字面（0→compare.button、>0→compare.buttonCount——FileKindButton 先例・主人在 code-behind〔RefreshCompareButton〕・订阅 CompareSelectionChanged 保同步；NameKey/ToolTipKey 双挂键）＋对比面宿主＝CenteredDialog（⛔ ContentDialog・EditNote/issue 收藏先例；dedupeKey:"compare" 防连点；<2 项念 compare.hint〔只列一头的「对比卡」不是对比是明细〕；primary＝「清空对比」〔Committed 才清〕；列头 ✕ 移除单颗〔整面重建——列跟着篮走〕；删库行静默清篮不摆空列）＋回执走主窗全局通知栏（ShowCompareNotice 薄包装〔ShowResearchNotice 先例〕——卡片跨页复用，回执挂任何一页都会「在别的页点了看不见」；三态各配 severity：加入=Success 带在篮数/移出=Informational/满=Warning）＋四行读数缺格念「—」（诚实空：语言/活跃度〔RepoActivityProfile.Classify＋ActivityNames 照念〕/license〔LicenseDisplay 第一刀取舍不第二份〕/星数〔NumberText.Grouped〕）＋一次性界面 ⛔ Locale.Changed 订阅（开窗那一刻念成品字——不碰 LocaleSubscriptionPair 分母）
- 接线：跨页共享选择态套路——纯逻辑住 Abstractions（CompareBasket 三态篮・真单测直测）→ VM 单例持唯一一份＋Action 事件＋三包装方法（事件声明类内触发铁律）→ 卡片菜单 Opening 现贴 toggle 字（在篮判据读篮本体 ⛔ 卡片 VM 养镜像）→ 动作全走静态 Actions 助手（CompareActions.Toggle/ShowAsync——自包含规矩）→ 工具栏双键字面（LocText.SetKey 挂键换语言轮得到重贴）→ CenteredDialog.ShowContentAsync 宿主（owner/dedupeKey/三颗按钮文本三 LocMessage・Committed 才清篮）；门钉三处抬（MainBarNameKey 名单/计数/trilingual＋I18nWiring ToolTipKey）。
- 测试须知：CompareBasketTests 是真单测（篮住 Abstractions・测试工程可直接引用）；CompareGateTests 是 SourceGate（接线面）；关系模式后不能带变量指定符（`is > 0 stars` CS1003——`is long stars && stars > 0` 才合法）；HostedDialogResult 是 CenteredDialog 嵌套 enum（同命名空间也要 CenteredDialog. 限定）；XamlCompiler 级联噪音识别术——WMC0001「Unknown type」全是同项目类型时先找 CS 错（本片 CS1003 一颗红引来 37 颗 WMC 假红，修 C# 错即全绿）。
- 验证：build 两修后 0 警告 0 错误；定向 196/196 绿（compare 族＋被抬门＋被碰 XAML 邻门）；全量 8003/8003 绿零修红（新基线＝7988＋15）・p374-full.trx；docgates 34/34；census 只 A 0 只 B 0；count 328/328・326 结/2 开 VERDICT OK（P-328 两刀全落结案）。
- 档：NEW CompareBasket.cs/MainViewModel.cs/UiStrings.cs/NEW CompareActions.cs/MainWindow.Status.cs/ItemCard.xaml/ItemCard.xaml.cs/ItemCardViewModel.cs/MainWindow.xaml/MainWindow.Search.cs/MainWindow.xaml.cs＋MainBarNameKeyGateTests.cs/I18nWiringGateTests.cs＋NEW CompareBasketTests.cs/NEW CompareGateTests.cs＋docs/待决策事项.md（P-328 块两刀全落结案形＋谱丑㉛ 落标）＋报告 **§七百六十二**＋本节。
- 下一刀候选：㉙版本锚定笔记（检索纵深最后一颗）；谱⑯「今日 star 摘要」组件候选（lifecycle/license 数据锚已备——对比腿三根全在库）。

## 二百五十八、片375：P-329 ㉙「版本锚定笔记」一刀全链：判据＝独立表 v18 release_notes 而非 extra_json（笔记是用户手写数据，extra_json 每轮同步被 upsert 整写——手写的东西放那儿活不过一轮同步；UNIQUE(item_id, tag) 业务键・无外键・同步不碰・残留行无害＝issue_bookmarks v11 同族口径）＋锚＝tag 字符串而非基线行外键（star_release_baselines 一颗条目只有一行、随轮转被整写覆盖；笔记要活过覆盖——v2.0 的笔记在基线轮到 v3.0 之后还得在，锚死基线行＝基线一转笔记就丢；tag 与基线 tag 同源〔GitHub tag_name 原文〕，两表互不引用）＋重钉＝更新・无首见语义（用户手写数据「改了就是改了」——note/updated_at 刷新，与收藏族 collected_at 首收不刷不同源；清单序 updated_at 降序〔刚写的不用翻〕・同拍 tag 升序兜底）＋管理面＝IssueBookmarkActions 先例全套（CenteredDialog 宿主・dedupeKey:"version-notes:{id}"・回执内联窗内〔管理面开着窗反馈在眼前〕・一次性界面 ⛔ Locale.Changed・业务 ⛔ 自写 SQL 全走引擎腿）＋基线 tag 预填（诚实空：版本输入框预填巡检已知的最新 tag——GetReleaseBaselineTagAsync＝接口面首条基线读腿；没查过〔无行〕或查过没 release〔tag=''〕都返回 null＝空着不硬凑）＋纯本地数据不问 GitHub（版本笔记不验证「这个版本存不存在」——tag 是用户钉的锚，验证不在钉笔记的必经之路上〔钉的版本可以比 GitHub 还早〕，零 notFound/unavailable 臂零 API 配额）＋added/refreshed 双句按「已在不在」分・全清单 Any 判（重钉的不一定是最近动的那条——updated_at 降序只排最新在前）＋备份链不入（issue_bookmarks/gist_bookmarks 同口径——备份面是 items 宇宙，㉘族共口径既有缺口非本片新回归）
- 接线：卫星表套路第六次复用（墓碑/基线/issue 收藏/gist 收藏/lifecycle 列之后）——模型住 Abstractions（ReleaseNote）→ 迁移双轨（Schema.sql 出生 DDL＋MigrateV18 同句 DDL＋注册行＋CurrentVersion 抬）→ 仓储 partial（ItemRepository.ReleaseNotes.cs 四腿）＋接口腿 → 卡片菜单（CanXxx 镜像判据三段＋MenuFlyoutItem LocText.Key）→ 静态 Actions 助手（ManageAsync 自包含・判据复读・StarLog.Error 护栏）→ 管理面 CenteredDialog；**CurrentVersion 是两颗门的货币钉**（LifecycleGate＋StaleBookmark——每发一版迁移必抬两处，片371 曾 16→17、本片 17→18）。
- 测试须知：ReleaseNoteTests 是真库单测（temp db＋EnsureSchema；v18 建表与版本号断言在此——此前无门钉 CurrentVersion，本片起有了）；VersionNoteUiGateTests 是 SourceGate（迁移链三钉：注册行＋CurrentVersion＋Schema.sql 两处同句 DDL）；**排序测试期望值陷阱**——ORDER BY tag ASC 平拍时 "v1.0" < "v2.0"（字典序），先想清期望再写（本片首轮红即此：SQL 对、期望错）。
- 验证：build 首过 0 警告 0 错误；定向两红修后 144/144 绿（releasenote/vnote 族＋被抬门＋邻门）；全量 8024/8024 绿零修红（新基线＝8003＋21）・p375-full.trx。
- 档：NEW ReleaseNote.cs/MigrationRunner.cs/Schema.sql/NEW ItemRepository.ReleaseNotes.cs/IItemRepository.cs/UiStrings.cs/ItemCardViewModel.cs/ItemCard.xaml/ItemCard.xaml.cs/NEW VersionNoteActions.cs＋LifecycleGateTests.cs/StaleBookmarkGateTests.cs（CurrentVersion 抬）＋NEW ReleaseNoteTests.cs/NEW VersionNoteUiGateTests.cs＋docs/待决策事项.md（P-329 块新立＋谱丑㉙ 落标）＋报告 §七百六十三＋本节。
- 下一刀候选：丑组检索纵深（⑤⑥㉚㉛㉙）全落；谱⑱「今日 star 摘要」组件候选（lifecycle/license/版本笔记数据锚已备）；丑组余㉖离线快照/㉗摘抄关联/㉜AI 摘要。

## 二百五十九、片376：P-330 谱⑱头牌「今日 star 摘要」组件一刀全链：判据＝独立自定义视图而非 ItemGridMode 新值（格族＝列表形，本组件＝单卡摘要形——Glance 同判据；TrayWidgetMenu 容量 100 自适应无压力）＋翻牌＝「第 N 天取第 N 颗」（候选清单按纯遗忘序排定后取候选[今天 % 候选数]——确定性轮转沿遗忘序走・⛔ RANDOM() 每查询洗牌失锚〔P-325 裁决原文〕）＋日锚 DailyStarPick（Day＋ItemId）按实例落 widgets.json（当天内装载/广播复用同一颗〔「每天翻一颗」＝当天不许翻第二颗〕・打开刷 last_opened_at 重排不翻走・换天/行删才重选・多实例各翻各的〔Todos/Notes 判据〕）＋读腿带 last_opened_at 现值（Item 不水合——「上次打开」证据行需要原值・排序侧数据不进读写面〔P-325 口径〕・候选行 23 号位空位防御式读）＋翻牌序刻意不带 pinned DESC（与浏览 forgotten 档分岔——置顶是「常来常往」的反证，置顶且刚打开过的照旧沉底〔测试钉死〕）＋neverOpened 独立键（从未打开值得单独说——空值不是「0 分钟前」〔诚实空〕；上次打开走 Relative 四档）＋Open 后就地 LoadAsync 刷证据行（打开埋点链完整走 ItemCardActions.Open・不广播重载——日锚防翻牌只刷证据行；翻过即沉底＝明天轮转的引擎）＋换语言＝整卡重贴（卡 VM 属性是现算读出口・Locale.Changed 订阅 PasteCard 重贴〔不重建组件〕）
- 接线：组件装配五处同步（WidgetKind 枚举＋WidgetDescriptor.CreateDefaults＋WidgetReclaimPolicy 点名＋WidgetContentFactory.Register＋UiStrings widget.kind.*——门＝WidgetFactoryGate 冻结表＋WidgetReclaimPolicy 名单）；新渲染 SELECT 必同批抬三门计数（StaleBookmarkGate i.stale/i.health・AutoTagBadgeGate i.auto_tagged・RepoActivityUiGate latest_release_at——列面货币门家族：每颗渲染面少一处＝那一页退回「没有」口径）；日锚持久化走 widgets.json 既有通道（WidgetInstanceConfig 新可空字段＋WhenWritingNull＝零迁移）；TRX testName 差集核账术——全量后拿新旧两份 TRX 对 testName 做差集（本片抓回被覆写丢掉的片368 原 5 例）。
- 测试须知：**覆写「NEW」测试档前先查 git log**（ForgottenStarTests 片368 已立——本片按 NEW 覆写丢了 P-325 原 5 例，靠 8024＋18≠8037 差 5 的差集核账才抓回）；**键恰一次分两尺**（.cs 键查语料〔SourceGate.ReadRepoUnder 只收 *.cs〕・XAML 键单读那颗 XAML 计数〔闹钟门先例〕）；**查注释文字必须用原文件**（Code() 抹注释——ReadRepoFile 不经 Code）；Assert.Equal(long 字面量, long?) 实参要 5000L 后缀；真库测试造不出任意 updated_at 用 RawUpdate 直改列。
- 验证：build 首过 0 警告 0 错误；定向修后 73/73 绿（p376-t2.trx）；全量三轮——首轮 8037 中 6 红（货币门待抬）→抬后 8037/8037（p376-full2.trx）→找回原 5 例并舱后 8042/8042 绿零修红（新基线＝8024＋18）・p376-full3.trx。
- 档：WidgetStorage.cs/WidgetDescriptor.cs/WidgetReclaimPolicy.cs/IItemRepository.cs/ItemRepository.Items.cs/UiStrings.cs＋NEW DailyStarWidgetViewModel.cs/NEW DailyStarWidget.xaml/NEW DailyStarWidget.xaml.cs＋WidgetContentFactory.cs＋ForgottenStarTests.cs（扩 8 例＋原 5 例并舱）/NEW DailyStarUiGateTests.cs＋WidgetFactoryGateTests.cs/WidgetReclaimPolicyTests.cs/StaleBookmarkGateTests.cs/AutoTagBadgeGateTests.cs/RepoActivityUiGateTests.cs/I18nWiringGateTests.cs/LocaleSubscriptionPairGateTests.cs＋docs/待决策事项.md（P-330 块新立＋谱辛⑱ 头牌落标）＋报告 §七百六十四＋本节。
- 下一刀候选：谱辛⑱ 余组件（release 提醒组件〔P-313 已落〕/研究队列进度组件）或⑲每周 digest；丑组余㉖离线快照/㉗摘抄关联/㉜AI 摘要。

## 二百六十、片377：P-331 谱⑱「研究队列进度」组件一刀全链：判据＝纯进度摘要卡非格族（研究页是工作台〔入队/勾选/行链接〕，组件只报进度——进度行＋进度条＋去研究页按钮＋空态；自定义控件・Glance/DailyStar 同判据）＋零新读腿（读面＝研究页那条引擎腿 GetResearchTodosAsync〔含已完成——P-312 读面拍板原话「队列进度要数『研究过了』的」〕・总颗数＝清单长・已研究颗数＝LocalItemState.IsDone 现算・⛔ 显示「下一颗待研究」——数据模型无 due 无「下一个」语义〔P-312 终裁 due 不默认〕不发明排序语义）＋零 per-instance 状态（无日锚无草稿・widgets.json 零新字段零迁移・回收表点名 Reclaimable）＋进度行/空态复用 page.research.*（同一句话同一语义不另立——研究页念的就是这一句・组件是第二主人〔同 nav.research 三处问的共享键先例〕・i18n 只 2 新键）＋去研究页＝唤主窗并路由（Present(false) 先把主窗带回眼前〔组件窗在主窗之外〕＋NavigateTo("research") 走侧栏同一条路由——组件不自己渲染工作台）＋数据变更跟刷（DataChangeReloader——入队〔star 卡右键〕与勾选完成都走 UpsertLocalItemAsync 广播）＋换语言＝整卡重贴（显示串现算读出口・Locale.Changed 订阅 PasteCard 重贴〔不重建组件〕）
- 接线：组件装配五处同步照旧（WidgetKind 枚举＋WidgetDescriptor＋WidgetReclaimPolicy 点名＋WidgetContentFactory.Register＋UiStrings widget.kind.*——门＝WidgetFactoryGate 冻结表＋WidgetReclaimPolicy 名单）；本片零新渲染 SELECT——列面货币门家族三门（StaleBookmark/AutoTagBadge/RepoActivityUi）不触发；共享键抬门先例——复用既有键时恰一次门要抬「恰 N 次」并把方法名跟语义走（page.research.* 1→2・改名 FamilyKeys_AreSharedByThePageAndTheProgressWidgetInTheCorpus）；TRX 差集核账取 UnitTest 的 name 属性（testName 属性取不到名）。
- 测试须知：全量 1 红与改动面零交集时先单独复跑该类验飘（PinStoreTests.MutateLoadsChangesAndSavesInOneTrip 单独 9/9 绿＝文件 IO 飘・复跑全量即平）；改名测试方法前先查 src 内 TestPointer 引用（TestPointerGate 只扫 src）；共享键复用前必读两门——恰一次门（要抬）与空态族门（Contains 不拦・但 watched 行数与 RowSlots 断言要过一遍）；⛔ PS 5.1 Add-Content 写 CJK（本批报告一节实测未坏但规程照旧——一律 edit 工具）。
- 验证：build 首过 0 警告 0 错误；定向首轮 222/222 绿（p377-t1.trx）；全量首轮 8049 中 1 红（PinStore 飘）・p377-full.trx→复跑 8049/8049 绿（新基线＝8042＋7）・p377-full2.trx；TRX name 差集：＋8−1 净＋7 零丢片。
- 档：WidgetStorage.cs/WidgetDescriptor.cs/WidgetReclaimPolicy.cs/UiStrings.cs＋NEW ResearchProgressWidgetViewModel.cs/NEW ResearchProgressWidget.xaml/NEW ResearchProgressWidget.xaml.cs＋WidgetContentFactory.cs＋NEW ResearchProgressUiGateTests.cs＋WidgetFactoryGateTests.cs/WidgetReclaimPolicyTests.cs/I18nWiringGateTests.cs/LocaleSubscriptionPairGateTests.cs/ResearchPageUiGateTests.cs＋docs/待决策事项.md（P-331 块新立＋谱辛⑱ 落标〔release 组件补标・⑱整组落定〕）＋报告 §七百六十五＋本节。
- 下一刀候选：⑲每周 digest（本地生成周报导出 markdown）；丑组余㉖离线快照/㉗摘抄关联/㉜AI 摘要。

## 二百六十一、片378：P-332 谱⑲「每周 digest」一刀全链：判据＝窗口＝滚动七天（生成那一刻往回 7×24 小时——⛔ 日历周：周中生成「本周」只盖住两三天，滚动窗任何时候生成恰好盖满七天，「每周」＝每次生成覆盖最近七天）＋零新读腿（动态与新增同出一次 GetActivityAsync〔500＝环形缓冲容量＝一次取回全量〕内存滤窗口・StarAdd 再滤＝新增〔活动流是真值，周报不擅自去重〕・重温推荐＝GetForgottenStarsAsync 前 5 颗〔⑱·P-330 现成纯遗忘序〕・Data 层零改动）＋词面跟随 UI 语言（与清单导出刻意分岔——清单是分享物・读者语言不可知⇒语言中性零键〔P-324 裁决〕；周报是私人读物・读者＝作者自己⇒跟随界面语言・digest.* 11 新键三语）＋事件名唯一主人收成一处（13 臂 switch 从 ActivityItemViewModel 搬进 Abstractions 的 ActivityKindText——周报与活动页念同一批事件名，两处各写一份＝「同一颗事件两个名字」；行模型改取件・13 臂计数门指新家）＋转义收成一处（StarListExporter 三颗私有转义抽成 MarkdownText——格式规则是 markdown 的规矩不是哪个导出器的私事，两份抄本＝改一份漏一份）＋证据行复用 widget.dailystar 两键（「上次打开 {相对}／从未打开过」是关于 star 的通用事实句——同一事实同一句话，⛔ 另立 digest 版措辞）＋入口＝命令面板一颗 digest.weekly（命令名＝窗标题＝保存框类型标签＝markdown 大标题——一颗键五个面孔一颗心・E9D9）＋窗体＝CenteredDialog 预览＋导出＋回执内联（开窗前生成——预览念的就是将要导出的那一份・dedupeKey 防重・一次性界面 ⛔ Locale.Changed〔gist 收藏先例〕）＋导出＝FileSavePicker .md＋提权兜底输入框（兜底四句复用备份区现成键 exportTo/pickerBlocked/pathExample/export——⛔ 另立第二措辞・无扩展名补 .md）＋日期行全走 DateTimeText（日期格式唯一主人・范围行 Day・活动行 Minute〔先换本地〕・证据行 Relative 四档）
- 接线：命令面板三处一条链（CommandPaletteCommands 注册表〔new("digest.weekly", 字形)〕＋RunPaletteCommand case＋DI 单例——CommandKeys 门 17 颗・热键投影自动跟注册表）；映射搬家与转义搬家都是「两消费方收成一处」形（门抬法：臂计数 act→map 指新家＋原处断言取件/同源）；共享键第二主人先例照走（widget.dailystar 两键 1→2——恰一次门抬 2・Digest 门与 DailyStar 门各念各的证据）；一次性界面走 gist 收藏判据（ShowContentAsync＋dedupeKey＋⛔ Locale.Changed——订阅名册不动）。
- 测试须知：**TestPointerGate 规则**——src 注释 ⛔ `StarMark.Tests.Xxx` cref 形（被读成 Tests 类指针・全量才红）；裸类名无点安全；**期望串全部现算**（⛔ 抄成品句——抄来的期望串是「测试在背书昨天的实现」）；真库造窗外/改时序一律 RawUpdate 直改列（at/last_opened_at）；CRLF 坑——正则锚行尾用 `\r?$`（\.cs 源里的多行串含 \r）；键恰一次门数键时把执行 case 数进去（digest.weekly 恰 5：注册表+case+窗标题+picker 标签+markdown H1）；RssPluralGate 两尺新英文必查（{0} 后接标点/结尾即安全）。
- 验证：build 首过 0 警告 0 错误；定向首轮 134 中 2 红（范围行 CRLF＋键计数漏 case）→定向 134/134 绿（p378-t2.trx）；全量首轮 8062 中 1 红（TestPointer cref）→复跑全量 8062/8062 绿（新基线＝8049＋13）・p378-full2.trx；TRX name 差集：＋13 −0 零丢片。
- 档：NEW WeeklyDigestExporter.cs/NEW MarkdownText.cs/NEW ActivityKindText.cs/NEW WeeklyDigestActions.cs＋StarListExporter.cs/ActivityItemViewModel.cs/CommandPaletteCommands.cs/MainWindow.CommandPalette.cs/App.xaml.cs/UiStrings.cs＋NEW WeeklyDigestExporterTests.cs/NEW WeeklyDigestUiGateTests.cs＋TemplateRowWordGateTests.cs/StarHealthUiGateTests.cs/DailyStarUiGateTests.cs/CommandPaletteGateTests.cs＋docs/待决策事项.md（P-332 块新立＋谱辛⑲ 落标〔辛组整组落定〕）＋报告 §七百六十六＋本节。
- 下一刀候选：丑组余㉖离线快照/㉗摘抄关联/㉜AI 摘要（辛组已整组落定）。

## 二百六十二、片379：P-333 类型筛选钮二改「照筛选 chip 同形＋ctor 初贴」：判据＝正身有二而非一（一改只抬字号＝修错了面——真机复测原话「还是不明显」；UIA 实锤：闭态字面从没人初贴〔ApplyFileKinds 只挂 FileKind_Changed/FileKind_Clear_Click・启动＝一颗空白钮——同排 CompareButton 有 RefreshCompareButton ctor 初贴先例〕＋平钮形态混在三颗下拉 chip 排里）＋chip 同形（Grid 两列：FileKindLabel 12 号〔三颗下拉同号〕＋右缘 ▾ FontIcon・MinWidth 108〔健康/生命周期同号〕＋HorizontalContentAlignment Stretch）＋字面宿主＝内层 FileKindLabel 而非钮本体（Content 单值——挂钮本体会把 ▾ 图标顶掉；钮本体保留 ToolTipKey/NameKey 双键・MainBarNameKey 名单零动）＋▾ 码位＝E70D（真机像素实锤：E70E 顶点朝上＝ChevronUp——视觉模型两读「朝上」＋逐像素倾倒上窄下宽；对照组「语言」下拉自带 chevron 上宽下窄＝朝下；本仓 WidgetWindow.Chrome.cs「E70D 展开/E70E 收起」・WidgetWindow.Menu.cs「E70E ChevronUp」既有用法为证——E70D＝下、E70E＝上，与流行记忆相反）
- 接线：ApplyFileKinds 的守卫与 SetKey 随宿主搬家一起改（FileKindButton→FileKindLabel——守卫留旧名＝空白钮换了个静默法）；ctor 初贴贴在 RefreshCompareButton 之后（两颗「随值变字面」的钮同一段落同款先贴）；钮本体的 ToolTipKey/NameKey 不随内容重塑丢（XAML 重塑只动 Content 与尺寸属性）。
- 测试须知：**Segoe 码位坑**——E70D＝ChevronDown、E70E＝ChevronUp（与流行记忆相反）：本仓 WidgetWindow.Chrome.cs/WidgetWindow.Menu.cs 既有用法是第一真值，视觉模型读箭头方向可信（两读皆中），像素倾倒定谳（阈值背景亮度+22・逐行打 span：上宽下窄＝∨）；**build 被运行中实例锁 DLL**＝MSB3021/3027 纯文件锁（零代码错）——先关旧实例再 build，用户在场先问；真机验证三件套＝UIA（AutomationId 找元素・Current.Name 读字面）＋像素倾倒（形状级）＋视觉模型（整排协调性终判）。
- 验证：build 首过 0 警告 0 错误（首轮旧实例锁 DLL・关后全绿）；定向四门 114/114 绿（kind2-gates.trx）；全量 8062/8062 绿（kind2-full.trx・门改名不改名数基线不动）；E70D 勘误后门 3/3（kind2-e70d.trx）＋全量复跑 8062/8062 绿（kind2-final.trx）；真机三重：UIA＋像素＋视觉模型全过。
- 档：MainWindow.xaml/MainWindow.xaml.cs/MainWindow.Search.cs/TopBarButtonUniformGateTests.cs＋docs/待决策事项.md（P-333 块新立）＋报告 §七百六十七＋本节。
- 下一刀候选：用户拍板标签页三向（四列限制→动态布局＋单条目标签删减）先行；丑组余㉖离线快照/㉗摘抄关联/㉜AI 摘要照旧排队。

## 二百六十三、片380：P-334 标签页三向改造「流式标签云＋清理单条目标签」（内含 P-333 三改～五改续案）：判据＝两用户裁决合一（①删减升级成功能：清理单条目标签按钮＋确认弹窗先问后删；②UniformGridLayout 四列→流式 wrap——格子等宽＝短标签被撑满/长标签被挤压）＋Prune 口径（靶子＝非隐藏计数恰 1〔与 GetAllTagsAsync 云显示同尺〕；命中摘全部关联〔含隐藏残留——防「计数 0」幽灵〕；只删 item_tags 不删 tags 行；零计数幽灵不碰；空靶不广播〔P-40 幂等口径〕）＋流式布局自写 NonvirtualizingLayout（工具箱无现成 WrapPanel〔只引 CommunityToolkit.Mvvm〕・标签云几百颗量级非虚拟化无代价；Measure/Arrange 共用 Compute・行首永不换・Spacing 依赖属性 6.0＋置变即 InvalidateMeasure）＋活动不记清理（RemoveTagAsync〔chip ✕〕先例不记 ActivityKind——SetItemTagsAsync 才记 ItemModify）＋四键三语（tags.prune.button/confirmTitle/confirmBody〔颗数占位〕/primary）
- 接线：TagsPage 布局链＝ScrollViewer→StackPanel→〔清理按钮条〔右对齐・BoolToVis・HasSingleItemTags〕→ItemsRepeater（TagCloudWrapLayout・Spacing 6）〕；Prune 走 TagsPageViewModel 委托（SingleItemTagCount＋HasSingleItemTags〔NotifyPropertyChangedFor〕）；确认弹窗＝CenteredDialog.ConfirmAsync（取消/清理双钮居中・先问后删）；item_tags 分块 DELETE（SQLite 变量上限）＋RebuildSearchTextAsync＋清 auto_tagged 位→Notify。
- P-333 续案（三改～五改）：用户插话「类型筛选按钮样式还是不一样」——正身＝身高＋垂直锚（二改只对字号/▾/MinWidth，没人量过高度）：三改补身高（chip 那排 ComboBox 40 vs 钮 30——MinHeight 40）；四改 Top 锚证伪（钮加 Top 纹丝不动——WinUI 内建 DefaultComboBoxStyle 默认样式自带 VerticalAlignment=Top〔SDK 包内模板・非仓内档〕，整排居中轴 Y≈120〔Sources/Compare/Check 全在轴上〕，chip 被默认样式锚到 96 比轴线高 4px——**chip 四颗才是歪的**，模板实读证 chrome 填满元素本体）；五改正解＝chip 四颗（SortCombo/LanguageCombo/HealthCombo/LifecycleCombo）＋FileKindButton 一律显式 VerticalAlignment=Center——真机 UIA 复量五颗 Y=100 H=40 全等落同一轴；门③ Center 断言＋chip 四颗对偶断言防回潮。
- 测试须知：**UIA 布局数据不受窗口遮挡影响**（屏被全屏游戏盖住时 UIA 照量，像素截图才被挡——本片续案全靠 UIA 完成正身）；**WinUI 默认样式是隐形布局变量**——ComboBox 的内建 DefaultComboBoxStyle 自带 VerticalAlignment=Top＋ComboBoxPadding/ComboBoxMinHeight，app 侧无覆盖时全按它走（SDK 包内模板・非仓内档）；chip 按钮 UIA Name 不以「#」开头——标签云逐颗探测先 dump 全按钮名看实际格式再量；CenteredDialog 的 UIA 窗型是 Pane 不是 Window（搜 Pane 才抓得到）；PS 探窗脚本 ⛔ CJK 字面量（PS 5.1 读无 BOM UTF-8＝乱码）——按钮按 x 序定位。
- 验证：build 0 警告 0 错误（多轮）；定向 109/109 绿（tag380-gates.trx——含修掉 XAML 注释里 UniformGridLayout 字面量自咬）；全量 8072/8072 绿＝新基线 8062＋10（tag380-final2.trx；首轮一次偶发 WidgetStorageCacheTests 隔离复跑即过）；P-333 续案：门 3/3（kind5-gates.trx）＋全量 8072/8072（tag380-final3.trx）＋真机 UIA 五颗全等（Y=100 H=40）；真机部分验证：清理按钮找到（真库实有单条目标签）＋确认弹窗全过（实数「将把 643 个只有一个条目的标签…」＋取消/清理双钮居中・取消位关闭回主窗）；余项待补：chips 逐颗检测、每行颗数/宽度方差证流式 wrap、视觉终判（用户腾屏后做）。
- 档：IItemRepository.cs/ItemRepository.Tags.cs/NEW Controls/TagCloudWrapLayout.cs/TagsPage.xaml/TagsPage.xaml.cs/TagsPageViewModel.cs/UiStrings.cs/NEW PruneSingleItemTagsTests.cs/NEW TagCloudWrapGateTests.cs/AutoTagBadgeGateTests.cs/SyncWriteTxnGateTests.cs/MainWindow.xaml/TopBarButtonUniformGateTests.cs（P-333 三改～五改）＋docs/待决策事项.md（P-334 块新立＋P-333 追加续案）＋报告 §七百六十八＋本节。
- 下一刀候选：真机余项补验（流式 wrap 像素证据＋视觉终判＋chip 检测换法）随用户腾屏；丑组余㉖离线快照/㉗摘抄关联/㉜AI 摘要照旧排队。

## 二百六十四、片381：P-335 ㉖「离线快照资料馆」第一刀（引擎＋卡片菜单）：判据＝行是账、档是货（star_readme_snapshots 表 v19 只记本地档状态〔fetched_at 轮转锚/etag 缓存锚/byte_length〕・README 本体落 ReadmeArchive 档库 readme-archive\{item_id}.md・404 不抹旧档——GitHub 挂了/仓库没了也翻得到）＋档名按条目 id 不按 owner/repo 名（名字是展示属性不是身份・repo 改名窗口 404 自愈）＋档不在＝不带 ETag 全量重拉（File.Exists 盖掉行缓存锚——带旧锚 304 救不回已删的货）＋NotFound 分两臂（盘上有档＝只 Touch；无档＝Set(0) 行也记账下轮不白问）＋轮转与单发同一条 per-row 路径（ArchiveRowAsync 返回原始 ReadmeFetchStatus?〔null＝坏 meta〕・轮转五桶计数〔archived/etagHits/noReadme/unavailable/badMeta〕・菜单按 OutcomeOf 收口三态）＋StaggerDelay＝6 分钟（四家不挤同一拍：同步/巡检同拍・release +3・README +6；MaxFetchesPerRun＝50〔API 限额治理第三颗闸〕・在册 githubstar〔stale=0〕按 fetched_at 锚最久先拉・ETag 缓存锚问〔304 零配额〕）＋Touch 带孤儿 INSERT 兜底（byte_length=0——防 File.Exists 命中而行不在的 404 死循环）＋回执三分级（NoReadme→Informational・Failed/OpenFailed→Warning・开成⛔ 另报——ShowSnapshotNotice 薄包装〔ShowCompareNotice 先例〕）＋i18n 四键三语（比菜单三态多一颗 openFailed；card.menu.readmeSnapshot＋readme.snapshot.noReadme/failed/openFailed——键名 readme.* 不挂 card.*〔资料纵深将来复用不搬键名〕）
- 接线：卫星表套路第七次复用（墓碑/基线/issue 收藏/gist 收藏/release_notes/lifecycle 之后）——模型住 Abstractions（ReadmeSnapshot 四件套：四态/Result/Outcome/Row）→ 迁移双轨（Schema.sql 出生 DDL＋MigrateV19 同句 DDL＋注册行＋CurrentVersion 抬号）→ 仓储 partial **新文件非覆写**（ItemRepository.ReadmeSnapshots.cs 四腿）＋接口四腿 → 卡片菜单（CanReadmeSnapshot 镜像判据＋MenuFlyoutItem LocText.Key・版本笔记后）→ 静态 Actions 助手（OpenOrFetchAsync 自包含：档在开档/不在 FetchOneAsync 按需单发）→ ShowSnapshotNotice 薄包装；**CurrentVersion 是四颗货币钉**（LifecycleGateTests/StaleBookmarkGateTests/VersionNoteUiGateTests 节E/ReleaseNoteTests schema_version 断言——第四处此前漏记本片补记，每发一版迁移必抬四处）；轮转器接线照 ReleaseAuditor 观察器形（DI 单例＋同步完成 StaggerDelay 后跑＋启动延迟一发・async void 形订阅 RunAsync 内部收编不抛）。
- 测试须知：**动手前先查同名族旧档**（ItemRepository.Snapshots.cs 是布局数据快照——WidgetSnapshotService 的腿，本片险些整文件覆写，git checkout 恢复＋新代码搬新文件才救回）；**items.type 存小写串非 long**（候选 SQL 误按 long 传 type 当场空集——ItemRepository.Releases.cs 口径：WHERE i.source='github' AND i.type='githubstar' AND i.stale=0）；**测试探针要 JSON 体**（ReadmeScriptHandler 测试模式路径分流：/repositories/ 探针须 JSON 体——空 body 200 会 JsonException；/repos/{owner}/{repo}/readme 记录 Requests/IfNoneMatchSent/AcceptSent）；ReadmeSnapshotRow 是 init 属性类非位置 record——构造须对象初始化器；GitHubClient 按需腿（GetReadmeAsync）走 raw Accept＋If-None-Match，与探针共用容器里那唯一一颗客户端（口径同巡检器/观察器）。
- 验证：build 0 警告 0 错误；全量 8102/8102 绿＝新基线 8072＋30（readme381-final.trx・9m13s）；两起事故与修复（①Snapshots.cs 覆写〔见测试须知〕；②候选 SQL type 串口径〔见测试须知〕）。
- 档：NEW ReadmeSnapshot.cs/NEW ReadmeArchive.cs/IItemRepository.cs/NEW ItemRepository.ReadmeSnapshots.cs/MigrationRunner.cs/Schema.sql/GitHubClient.cs/NEW ReadmeArchiver.cs/ItemCardViewModel.cs/ItemCard.xaml/ItemCard.xaml.cs/NEW ReadmeSnapshotActions.cs/MainWindow.Status.cs/UiStrings.cs/App.xaml.cs＋NEW ReadmeSnapshotTests.cs（17 例真库）/NEW ReadmeSnapshotUiGateTests.cs（13 例门）＋LifecycleGateTests.cs/StaleBookmarkGateTests.cs/VersionNoteUiGateTests.cs/ReleaseNoteTests.cs（CurrentVersion 四钉 18→19）＋docs/待决策事项.md（P-335 块新立〔第一刀立账・进行中〕＋谱丑㉖ 第一刀落标）＋报告 §七百六十九＋本节。
- 下一刀候选：P-335 第二刀＝备份基建联动（BackupContainer 带 readme-archive 前缀——㉖ 谱行「与备份基建联动」的兑现）；顺位㉗摘抄关联（剪贴板/画板基建联动）→㉜AI 摘要；真机余项（片380：流式 wrap 像素证据＋视觉终判＋chip 检测换法）随用户腾屏。

## 二百六十五、片382：片380 真机余项补验全清（零代码改动・纯验证收尾）——chips 检测换法＋流式 wrap 像素证据＋双帧视觉终判＋P-333 五改像素终判
- 接线：零代码改动；App 起后 UIA 手法＝NavTagsItem SelectionItemPattern.Select 进标签页・NavTreeItem 回主页；chips 检测换法＝枚举 ControlType.Text 取「#」前缀字面（FormattedName 模板）＋TreeWalker ControlViewWalker 上溯父 Button 拿矩形——旧法按按钮 UIA Name「#」前缀 0 颗（WinUI Button 不从 StackPanel 内容推导 Name）；离屏 chip（ScrollViewer 视口外）BoundingRectangle＝Infinity——统计须剔除（874 颗中 573 颗离屏）。
- 测试须知：真机验证脚本全 ASCII 无 CJK 字面量（PS 5.1）；UIA 布局数据不受窗口遮挡影响（像素截图受——腾屏拍像素、不腾屏先拿 UIA）；vstrip 像素带扫描在工具栏底色不均时噪声大（firstBrightY 不可靠）——对齐证据用 UIA 矩形全等＋截图视觉终判，像素带只留原始档备查。
- 验证：①wrap 像素证据：视口 301 颗 21 行・每行 11~17 颗不等・chip 宽 46~204px・92 种宽・行内间距全等 6.0px（Spacing=6）・行距全等 30px——四列等宽格「恒 4 颗/1 种宽」双证伪；②chips 换法 874/874 全数拿到；③标签云视觉终判「明显的流式布局・宽度自适应内容・行高一致・行间距均匀」过；④P-333 五改像素终判：修正后二进制真机复量五颗 Y=178 H=40 全等落同一轴＋toolbar 视觉终判「高度一致・边缘大致对齐・观感协调」过。
- 档：docs/待决策事项.md（P-333 续案补验注＋P-334 状态行补验注＋真机余项补验行）＋报告 §七百七十＋本节；证据 bin/WI37C/tag380-*2* 族（chips2/wrap2-stats/tags2/toolbar2-crop/uia2/两帧 vision json）。
- 下一刀候选：P-335 第二刀＝备份基建联动；顺位㉗摘抄关联→㉜AI 摘要。

## 二百六十六、片383：P-335 ㉖「离线快照资料馆」第二刀（备份基建联动）＝P-335 收口（㉖ 整组收口）：判据＝货随包走、账不随包（包带 readme-archive/{item_id}.md 一族 zip 条目；star_readme_snapshots 行不进包——行是轮转账本，换机观察器自重攒、档在轮转自续账）＋导出按载荷条目认领（id>0＋档名形状闸＋ids.Contains 三判据；不限类型——memorial 条目的档也带；孤儿档与 .tmp 不进包；清单元数据字节恒定＝不带 readme 的包与旧版逐字节一致）＋恢复三闸（形状闸 IsArchiveFileName〔Ordinal 手扫 ASCII 数字＋小写 .md——天然挡穿越/子目录/.tmp/大小写〕＋单份 20MB＝ReadmeArchive.MaxFileBytes 自有常量〔挡伪造包；拉取侧无线是与服务器对话的口径差〕＋本机已有同 id 档不覆盖；tmp＋同卷 Move 原子写）＋旧 id→新 id 重映射（导入前拍 readmeClaim 去重名单→导入后建 remap 解包落档；Replace 清库后 AUTOINCREMENT 保证新号必不撞旧号；号不在映射＝skipped）＋回执 arm 序号 {0}items{1}widgets{2}clip{3}boards{4}drops{5}readme（没带就一句不提＝对包内容断言）＋i18n 五新键三语走族闸自守（66 键名单不加——新键由 ReadmeBackupChainTests 自己点名）＋三键改臂（restoredMerge/restoredReplace {4}→{5}・exportedWith {6}→{7}）
- 接线：ReadmeArchive 加 MaxFileBytes/TempSuffix/IsArchiveFileName（档头常量只此一份）；BackupContainer 加 ReadmePrefix（"readme-archive/"——与档库名同串各住各处）＋WriteAsync 8 元组（加 readmeFileNames 参数＋readme 写入段）＋ExtractReadmesAsync（三闸＋idRemap）＋CountReadmeEntries；BackupService 导出臂 PlanReadmeArchives 认领、恢复臂拍 claim→导入→建 remap→Extract→readmeNote（Carried>0 才报）→RestoreResult 三字段（ReadmesRestored/ReadmesSkipped/ReadmesFailed）；SettingsPage.Backup 确认弹窗 CountReadmeEntries＋families 列表循环叠句（保 Stack( 计数 9——闸⑧）＋exportedWith 第 8 实参。
- 测试须知：**留跑的 App 锁输出 DLL**（MSB3027/MSB3021 纯文件锁非编译错——build 前先关 App；用户授权 App 可随时起/关，测毕起新版续攒档）；**SourceGate 锚签名＝守门命门**（WriteAsync 6→8 元组后，锚旧签名的 store 闸〔ClipboardBackupAttachmentGateTests〕命中归零当场红——方法签名动了守门要先跟上：五族世 5 CreateEntry/5 NoCompression）；**源闸断言串按实码抄**（ExtractReadmesAsync 内 ReadmeArchive 引用是全限定形，断言写简写形不命中）；**导入流取新号**（validate→快照→拍 readmeClaim→〔Replace 清库〕→ImportItemsAsync 原地改 Id→建 remap→Extract 族——env.Payload.Items[0].Id 在 RestoreAsync 之后即新号，测试取 newId 用此）；**WriteAsync 调用方全改**（5 处：BackupService 1＋BoardBackupChainGateTests 4——丢弃返回值那处也要改）。
- 验证：build 0 警告 0 错误（首轮 App 锁 DLL・关后全绿）；定向 39/39 绿；全量首轮 8110 中 1 红＝store 闸锚旧签名・修后全量 8110/8110 绿＝新基线 8102＋8（wi37c-383.trx・4m09s）；App 测毕起新版续攒档。
- 档：ReadmeArchive.cs＋BackupContainer.cs＋BackupService.cs＋BackupEnvelope.cs＋UiStrings.cs＋SettingsPage.Backup.cs＋NEW ReadmeBackupChainTests.cs（8 例）＋BoardBackupChainGateTests.cs＋BackupWordGateTests.cs＋ClipboardBackupAttachmentGateTests.cs＋docs/待决策事项.md（P-335 翻牌结案＋谱丑㉖ 注记改口）＋报告 §七百七十一＋本节。
- 下一刀候选：㉗摘抄关联（研究某项目时复制的关键代码片段自动挂条目——剪贴板/画板基建联动）→㉜AI 摘要（P-257 同源等额度）。

## 二百六十七、片384：P-336 ㉗「摘抄关联」第一刀（手贴面）：判据＝多段共存、无 UNIQUE（重复拦截是摘抄面判据・仓储只管存——release_notes 同口径）＋id AUTOINCREMENT 删除后不复用（清单序靠 id・残留行无害・无外键・同步 upsert 不碰）＋判据＝所有真入库行（CanExcerpts＝Id>0 且非启动器模式——书签/文件同挂，谱丑㉗「研究对象不只是 repo」原文口径）＋读剪贴板走 WinRT 前台口径（Clipboard.GetContent 用户令读——全仓第一颗读点；⛔ ClipboardWatcher/AddClipboardFormatListener/ClipboardNative 后台 Win32 监听管道——「自动挂」等后刀拍）＋摘抄上限 MaxChars=10 000（ExcerptPolicy——超线拒收 ⛔ 静默截断）＋复制回先登记回声再写（App.NoteClipboardOwnWrite 先于 SetContent＋Flush——复制链接同款顺序）＋回执内联在摘抄面、一次性界面（⛔ 全局通知栏・⛔ Locale.Changed）＋i18n 九键三语（card.menu.excerpt＋excerpt.list 八键——excerpt.* 不挂 card.*；tooLong 英文 label 形「the character cap is {0}」——Tight 尺抓过「capped at {0} characters」的 P-217 病形）
- 接线：NEW ItemExcerpt.cs（Id/ItemId/Content/CreatedAt）＋NEW ExcerptPolicy.cs（MaxChars=10_000）＋IItemRepository 三腿（AddItemExcerptAsync 返 Task<long>〔last_insert_rowid〕/GetItemExcerptsAsync 按 id DESC 返 IReadOnlyList<ItemExcerpt>/RemoveItemExcerptAsync 双键返 bool）＋NEW ItemRepository.Excerpts.cs（partial——新文件非覆写）＋MigrationRunner（MigrateV20＋CurrentVersion=20）＋Schema.sql 尾表（item_excerpts＋idx_item_excerpts_item〔(item_id, id DESC)〕）；UI：ItemCardViewModel.CanExcerpts＋ItemCard.xaml 菜单项（离线快照后）＋ItemCard.xaml.cs Menu_Excerpt＋NEW ExcerptActions.cs（ManageAsync 护栏重问＋ShowManagerAsync：贴入/清单 BuildRow〔wrap+MaxHeight 72+Clip+tooltip・复制 glyph \uE8C8・✕ \uE711〕/复制回/删除）——CenteredDialog.ShowContentAsync 宿主（owner=WindowInterop.ResolveWindow(xamlRoot, App.MainWindow)・dedupeKey "excerpts:"+Id・width 520 height 420・cancelText dialog.close）。
- 测试须知：**仓储不记活动**（挂/删摘抄不记 ItemModify——release_notes 先例：挂笔记不记活动）；**不进备份载荷**（release_notes/item_excerpts 卫星表族备份口径另拍）；**FTS 不进第一刀**（search_text 口径等下一刀拍）；**App 进程名＝StarMark.UI**（查/关用 Get-Process 'StarMark.UI'——查错名 StarMark 查不到，DLL 锁是它）；**ToolTipService.SetToolTip(control, text)**——⛔ ToolTipService.ToolTip.SetToolTip（CS0117）；**RssPluralGateTests Tight 尺**＝`\{\d\}\s*[A-Za-z]{3,}s\b`（英文列「{0} characters」即中招——新键英文列必过 Tight＋BeVerb 两尺）；**SourceGate**：Code() 剥注释含 ///（DoesNotContain 断言安全）・MethodBody 可抽 expression-bodied 属性；**LocMessage.Of(key)/Of(key, args)** int 实参直接传。
- 验证：build 0 警告 0 错误；定向 79/79 绿；全量首轮 8130 中 1 红＝RssPluralGateTests 全表候选数 94→95（tooLong 英文列犯 P-217 病形）・label 形改口后全量 8130/8130 绿＝新基线 8110＋20（wi37c-384.trx・4m14s）；测毕留跑 App 已关（未重启）。
- 档：NEW ItemExcerpt.cs＋NEW ExcerptPolicy.cs＋IItemRepository.cs＋NEW ItemRepository.Excerpts.cs＋MigrationRunner.cs＋Schema.sql＋ItemCardViewModel.cs＋ItemCard.xaml＋ItemCard.xaml.cs＋NEW ExcerptActions.cs＋UiStrings.cs＋NEW ExcerptTests.cs（8 例）＋NEW ExcerptUiGateTests.cs（12 例）＋LifecycleGateTests.cs/StaleBookmarkGateTests.cs/VersionNoteUiGateTests.cs/ReadmeSnapshotUiGateTests.cs/ReleaseNoteTests.cs（CurrentVersion 五钉 19→20）＋docs/待决策事项.md（P-336 块新立〔第一刀立账・进行中〕＋谱丑㉗ 第一刀落标）＋报告 §七百七十二＋本节。
- 下一刀候选：P-336 余刀＝「自动挂」（剪贴板监听联动——需「正在研究谁」上下文）/摘抄进 FTS/画板联动/摘抄进备份包；顺位㉜AI 摘要（P-257 同源等额度）。

## 二百六十八、片385：P-337 ㉜「AI 摘要」第一刀（一句话总结）：判据＝零新表・不落库（摘要是即时生成物，重生成即新句——缓存是将来另一颗刀〔失效口径联动 P-335 快照变更〕）＋判据＝所有真入库行（CanAiSummary＝Id>0 且非启动器模式——书签/文件同样问得通「这干嘛的」；未配 AI 照常给入口——点开是「还没配好」的回执，⛔ 藏菜单〔发现「有这个功能」比「配好了才能见」重要〕）＋预算闸复用 AiClassifyService 那一道（§20.2 唯一入口——摘要与整理同一份月度额度；BudgetBlockMessage 帮手〔Tripping/Blocked 两态一句话〕抽出共用，批量整理改走它——同一道闸只许有一种说法）＋主模型直发・不走 ForClassify（§19 O6 的另一半——摘要是生成类任务，降级判据是分类专用口子）＋README 快照喂模型＝P-335 兑现点（ReadmeArchive 档在摘 6000 字符一起问；档不在照走；读不动按没有处理——快照是顺风车 ⛔ 把摘要带翻）＋韧性照抄 ClassifyRunner・定值引用不复制数字（首发帽站 MinBatchMaxTokens 地板〔P-298〕・Truncated 升帽 MaxBatchMaxTokens 立即重发一发〔P-300〕・可重试退避最多三发・Retry-After 夹顶〔P-297〕・致命即停・空正文算失败不算成功）＋答复语言跟界面走（AppLanguages.SelfName 点名进系统提示——模型认得「简体中文」远胜 "Chinese"；摘要念给人读，非 P-210 数据词族）＋宿主＝CenteredDialog 两段式（进度环→结果・dedupeKey "aiSummary:{id}"・content 引用调用方持有〔窗口开着翻页〕・IsTextSelectionEnabled=true〔总结拿来贴去别处〕・⛔ Locale.Changed）＋i18n 六键三语（card.menu.aiSummary＋ai.summary.{title,working,blocked,failed,blank}——英文列 {0} 全放句尾过 Tight＋BeVerb 两尺）
- 接线：NEW SummaryPrompt.cs（纯函数：System 提示按 AppLanguages.SelfName 点名答复语言＋User 提示结构化字段〔Id/Title/Uri/Description/ReadmeExcerpt——空段不发〕＋TrimReadme〔空白→null・超 6000 Ellipsize〕・MaxReadmeChars=6000/MaxTitleChars=500/MaxDescriptionChars=1200）＋NEW SummaryRunner.cs（Core・SummaryInput/SummaryOutcome records＋SummarizeAsync：委托注入〔Func<AiRequest, CancellationToken, Task<AiReply>>〕・每一发账 AiUsage.Combine 攒着・Ok 但空白→ai.summary.blank・异常→ai.summary.failed・末发 reply.Explain 收口）＋NEW AiSummaryService.cs（UI・SummarizeAsync：BudgetVerdictAsync→不允 BudgetBlockMessage；settings.Problem()→ai.summary.blocked 嵌句；ReadReadmeExcerpt 经 ReadmeArchive.PathFor＋File.Exists〔IO 错→null＋Warn〕；主模型直发 CompleteAsync〔⛔ ForClassify〕；Locale.Current 跟界面；timeout＝LoadAiBatchTimeout().Seconds；usage 入账 feature="summary"〔UsageFeature const〕CancellationToken.None 口径〔记账不跟取消走〕）＋NEW AiSummaryActions.cs（ShowAsync 护栏复读〔vm.Id<=0/IsLauncherMode/StarLog.Error 兜底〕＋CenteredDialog.ShowContentAsync 宿主〔dedupeKey "aiSummary:"+Id〕・ProgressRing+working→result 两段式）；AiClassifyService.cs（BudgetBlockMessage 新 public static＋OrganiseCoreAsync 内联三元改调它）；ItemCardViewModel.CanAiSummary＋ItemCard.xaml 菜单项（摘抄后）＋ItemCard.xaml.cs Menu_AiSummary＋App.xaml.cs DI 单例（AiClassifyService 后——预算闸按 Tripping 落熔断位，单例才共享同一道闸）；UiStrings.cs 六键三语（ai.summary.* 在 ai.run.aborted 后・card.menu.aiSummary 在 card.menu.excerpt 后）。
- 测试须知：**服务面测试走 SourceGate**（测试工程不引用 StarMark.UI——csproj 只有 Abstractions/Integrations/Data/Core 四引用，构造不了 AiSummaryService/SettingsStore）；运行时例只测 Core（fake 委托直构）；**AiReply positional**＝(Ok, Text, Failure, Detail, Usage, RetryAfterSeconds, FinishReason)——Fail() 不带 Usage，测 Truncated+usage 要 `new AiReply(false, null, kind, Usage: u)` 直构；**AiRequest record 可 `with`**（with { MaxTokens } 升帽）；**LocMessage record**＝(Key, object?[]? Args)＋Of()——断言用 `.Key` 免 locale 依赖；**TestPointer ⛔ `档名:行号` 形**（门扫全量）；**ClassifyRunner 定值全 public**（MinBatchMaxTokens/MaxBatchMaxTokens/MaxAttemptsPerBatch/MaxRetryAfterSeconds 等直接引用）；**P-257 系陈旧误指**（谱丑「P-257 同源等额度」里 P-257 实为面板静音案；AI 栈真身＝P-293~P-300 族——考据已录 P-337 块）。
- 验证：build 0 警告 0 错误（两起编译错：SummaryRunner 缺 using StarMark.Abstractions〔StarLog〕＋reply 声明要提循环外；同因连坐 AiSummaryActions 缺 StarLog using・词门档缺 using StarMark.Core.Ai；xUnit2013 一警改 Assert.Single）；定向 25/25 绿；全量 8155/8155 绿＝新基线 8130＋25（wi37c-385.trx・4m8s）。
- 档：NEW SummaryPrompt.cs＋NEW SummaryRunner.cs＋NEW AiSummaryService.cs＋NEW AiSummaryActions.cs＋AiClassifyService.cs＋ItemCardViewModel.cs＋ItemCard.xaml＋ItemCard.xaml.cs＋App.xaml.cs＋UiStrings.cs＋NEW AiSummaryTests.cs（11 例）＋NEW AiSummaryUiGateTests.cs（14 例）＋docs/待决策事项.md（P-337 块新立〔第一刀立账・进行中〕＋谱丑㉜ 第一刀落标）＋报告 §七百七十三＋本节。
- 下一刀候选：P-337 余刀＝README 问答（多轮对话面・上下文管理）/总结缓存（失效联动 P-335 快照）/摘抄面联动（选中摘抄段进 prompt——㉗/㉜ 合流点）；P-336 余刀＝「自动挂」/摘抄进 FTS/画板联动/摘抄进备份包。

## 二百六十九、片386：P-337 ㉜「AI 摘要」第二刀（README 问答・多轮对话面）：判据＝历史扁平化进单发提示（AiRequest 只有 System＋User 两格〔AiWire 两家 body 都只发 system/user 两条消息〕——往轮＋开场总结＋当前问题全拼进 UserPrompt・⛔ 为问答发明第三种消息形状〔那要动分类共用的 wire，问答不是动它的理由〕）＋上下文口径＝只有成了的轮才进 ChatTurn（失败轮的半截对话喂回模型只会教它接着编；往轮帽 MaxHistoryTurns=4×MaxHistoryChars=1200・老问题让位给新问题；三颗帽合预算≈20 900 稳在 AiRequest.MaxPromptChars 24 000 窗内——本地小模型超窗的表现是「它开始编」）＋诚实纪律钉进系统提示（say so honestly instead of inventing details——答案全靠快照原文，编一个「它支持 X」比「材料里没写」糟糕得多）＋摘要面升级对话面・同入口同 dedupeKey（开场白＝一句话总结＋输入行追问——发现「能问」比多一颗菜单项重要；对话流随新消息滚到底〔ChangeView(ExtentHeight)〕；输入行钉底〔问再长挤不掉输入行〕）＋重入闸 busy（首发没落地/上一问没答完不许再问）＋事件处理器异常收口（Click/KeyDown 是 async void 形状，冒泡＝闪退——AskAsync 内 catch 成回执＋StarLog.Error）＋服务三闸收 RunAsync 一处（预算闸/通道判定/用量入账两条腿共用——各抄一份「同一道闸两种说法」当场还魂）＋韧性同一条发回路（SummaryRunner.SendAsync 抽出：升帽/退避/即停/空正文/异常收口一个主人）＋i18n 三键三语（ai.summary.{askHint,send,thinking}——占位提示/发送/「正在想…」〔问答进度字与开场白「正在总结…」分工〕；英文列无 {0} 槽，RssPlural 候选数 94 不动）
- 接线：SummaryPrompt.cs（AskSystem〔语言点名+诚实纪律+No preamble, no markdown+SelfName〕＋AskUser〔Fields 共用＋Summary:＋「Earlier questions and answers:」Q/A 往轮〔只留最近 4 轮〕＋「Question: 」〕＋Fields() 从 User 抽出共用＋TrimHistoryPiece〔空白→空串・超 1200 Ellipsize〕＋三帽常量 MaxQuestionChars=2000/MaxHistoryTurns=4/MaxHistoryChars=1200）＋SummaryRunner.cs（ChatTurn record＋AskAsync〔历史扁平化・与 SummarizeAsync 同造 request 同发回路〕＋SendAsync 抽出〔input.Id→id 日志两处〕）＋AiSummaryService.cs（SummarizeAsync＋新 AskAsync 都走新私有 RunAsync〔预算闸 BudgetVerdictAsync→BudgetBlockMessage・Problem()→ai.summary.blocked・usage 入账 feature="summary" 三闸一处〕）＋AiSummaryActions.cs 整档重写（StackPanel transcript＋ScrollViewer〔Auto/Disabled〕＋输入行 Grid〔TextBox 占位 LocText.SetPlaceholderKey+ai.summary.askHint・Button ai.summary.send〕＋content 两行〔星/钉底〕；Bubble 局部函数〔问半粗/答常重・IsTextSelectionEnabled=true〕＋PendingRow(labelKey) 局部函数〔ProgressRing 18×18〕——开场白 ai.summary.working・问轮 ai.summary.thinking；ScrollToEnd〔UpdateLayout+ChangeView(ExtentHeight)〕＋SetInputEnabled〔busy 重入闸〕＋AskAsync 局部函数〔空问不发・catch→ai.summary.failed・只 Ok 才 turns.Add〕＋send.Click＋box.KeyDown VirtualKey.Enter）；UiStrings.cs 三键三语（ai.summary.blank 后）。
- 测试须知：**AiReply positional**＝(Ok, Text, Failure, Detail, Usage, RetryAfterSeconds, FinishReason)——Fail() 不带 Usage；**TextTrim.Ellipsize(text, max)** 超长 Cut+「…」（≤max+1）；**帽断言引 ClassifyRunner 定值**（MinBatchMaxTokens/MaxBatchMaxTokens 全 public——数字一处不改两处跟着动）；**占位提示走 LocText 名单**（SetPlaceholderKey——它是标签不是值，名单重贴的射程内）；**片385 既有门断言不能破**（AiSummaryActions 重写后仍全满足：CenteredDialog/dedupeKey "aiSummary:"/ProgressRing/ai.summary.working/ai.summary.title/IsTextSelectionEnabled = true/DoesNotContain ContentDialog・Locale.Changed）。
- 验证：build 0 警告 0 错误；定向 35/35 绿（AiSummaryTests 17＋AiSummaryUiGateTests 18・aiSummary386.trx）；全量 8165/8165 绿＝新基线 8155＋10（wi37c-386.trx・4m36s）。
- 档：SummaryPrompt.cs＋SummaryRunner.cs＋AiSummaryService.cs＋AiSummaryActions.cs＋UiStrings.cs＋AiSummaryTests.cs（6 新例）＋AiSummaryUiGateTests.cs（4 新例・节 G）＋docs/待决策事项.md（P-337 块补第二刀＋谱丑㉜ 注记改口）＋报告 §七百七十四＋本节。
- 下一刀候选：P-337 余刀＝总结缓存（失效联动 P-335 快照）/摘抄面联动（㉗/㉜ 合流点）/问答历史跨会话（关窗即散——有需求再拍）；P-336 余刀＝「自动挂」/摘抄进 FTS/画板联动/摘抄进备份包。

## 二百七十、片387：P-337 ㉜「AI 摘要」第三刀（摘抄面联动＝㉗/㉜ 合流点）：条目挂着的摘抄段（item_excerpts——用户研究这颗时自己抄下来的那句）进摘要/问答的材料。判据＝摘抄段经仓储读腿进材料（IItemRepository.GetItemExcerptsAsync・新挂的在前——README 是仓库的自述，摘抄是用户为什么存这颗的第一手证据，两句合起来「干嘛的」才答得全）＋帽＝MaxExcerpts=3×MaxExcerptChars=1000（超段数帽只取最近 3 段〔老摘抄让位给新摘抄——与往轮同一取舍〕；单段存时可到 1 万字符〔ExcerptPolicy.MaxChars〕，进提示词再截一层并补省略号；合预算≈23 600 稳在 AiRequest.MaxPromptChars 24 000 窗内——本地小模型超窗的表现是「它开始编」）＋空白段跳过・一段不剩整节不发（与字段同纪律）＋摘抄节长在 Fields 里（总结与问答两条腿自动都带——两处各拼一遍就是「帽只有一处跟着动」的起点）＋读不动＝按没有摘抄处理＋Warn（与 README 快照同款顺风车 ⛔ 把摘要整个带翻）＋⛔ 新 i18n 键（摘抄段是喂模型的数据不是屏幕字，RssPlural 冻结候选数 94 不动）
- 接线：SummaryPrompt.cs（MaxExcerpts=3/MaxExcerptChars=1000 常量＋AddExcerpts(lines, input.Excerpts) 节〔空白跳过・超段数帽取最近・TextTrim.Ellipsize(piece, MaxExcerptChars)〕长在 Fields 里〔Description 后・README 前〕＋MaxHistoryChars 预算注改口 ≈23 600）＋SummaryRunner.cs（SummaryInput 加 IReadOnlyList<string>? Excerpts = null 格〔位在 ReadmeExcerpt 与 Language 之间——既有位式构造要跟着改〕）＋AiSummaryService.cs（构造加 IItemRepository? items = null〔DI 单例自动注入〕＋私有 ReadExcerptsAsync〔仓储读腿・OperationCanceled 透传・其他异常→null＋Warn「按没有摘抄处理」〕＋RunAsync 里 await ReadExcerptsAsync(id, ct) 喂进 SummaryInput・using System.Linq）；AiSummaryActions 零改动（摘抄服务侧自读，宿主不掺和）。
- 测试须知：**SourceGate Code() 剥 /// 注释**——断言只能落在代码面（预算句写在注释里＝门扫不到，这是片387 首轮两红之一）；**空白段跳过后重编号**（pieces 收完再编号——DoesNotContain("Excerpt 2:") 这种按「原下标」写的断言会红，跳段后编号是「保留段」的连续号）；**SummaryInput 位式构造**（record 插参后第六位变 Excerpts——测试 helper 的位式 new(...) 与服务的位式构造都要跟）；**摘抄段是数据不是屏幕字**（⛔ 为它加 i18n 键——RssPlural 两尺射程外，候选数 94 不动）。
- 验证：build 0 警告 0 错误；首轮定向 2 红（皆测试侧笔误：注释里的预算句被 Code() 剥掉＋空白段重编号后 DoesNotContain 写反）；改后定向 41/41 绿（AiSummaryTests 20＋AiSummaryUiGateTests 21・aiSummary387.trx）；全量 8171/8171 绿＝新基线 8165＋6（wi37c-387.trx・6m23s）。
- 档：SummaryPrompt.cs＋SummaryRunner.cs＋AiSummaryService.cs＋AiSummaryTests.cs（3 新例）＋AiSummaryUiGateTests.cs（3 新例・节 H＋类头注记）＋docs/待决策事项.md（P-337 块补第三刀＋谱丑㉜ 改口）＋报告 §七百七十五＋本节。
- 下一刀候选：P-337 余刀＝总结缓存（失效联动 P-335 快照）/问答历史跨会话（有需求再拍）；P-336 余刀＝「自动挂」/摘抄进 FTS/画板联动/摘抄进备份包。

## 二百七十一、片388：P-336 ㉗「摘抄关联」第二刀（摘抄进备份包）：item_excerpts 的摘抄行随备份包走——换机不丢。判据＝Excerpts 节可空、⛔ 空表（没挂摘抄写 null——WhenWritingNull 整节不出现，载荷形状与老版本〔没有这一节〕逐字节一致，老档校验和照验照过；不 bump CurrentVersion——Lifecycle 同条兼容路：读侧前向拒绝上限，加节不动上限）＋关联走 (source, source_id) 业务键（行 id 跨机不保真〔AUTOINCREMENT 各库各号〕，恢复侧按载荷序重建行 id——挂抄顺序跨机存续；导入前 UriNormalizer.Normalize〔P-9(B) 同尺——跨归一规则版本的老备份不再静默 0 行〕）＋幂等＝同条目同正文 NOT EXISTS 挡下（同一份备份 Merge 重跑是文档口径的常规操作，重跑不翻倍；幂等挡下的也算「对上了」——P-9 含幂等命中）＋孤儿行不进载荷（JOIN items——主人不跟着走就别带，README 快照认领同口径；Replace 显式清表〔item_excerpts 无外键，ClearItemsAsync 不级联清它——不清的话旧摘抄以孤儿行留库、导入后新旧两代并存〕）＋restore 消息不提摘抄（与 tags 同类——静默恢复＋P-9 log Warn，⛔ 新 i18n 键，RssPlural 冻结候选数 94 不动）
- 接线：BackupContracts.cs（NEW ExcerptRecord〔Source/SourceId/Content/CreatedAt·业务键形〕＋IBackupRepository 三腿：ExportExcerptsAsync/ImportExcerptsAsync 返命中数〔含幂等挡下〕/ClearItemExcerptsAsync）＋BackupEnvelope.cs（BackupPayload.Excerpts 可空节〔JsonPropertyName "excerpts"〕＋RestoreResult.ExcerptsRestored）＋BackupRepository.cs（导出 JOIN items・序＝rowid；导入 INSERT…SELECT＋NOT EXISTS 同条目同正文＋probe 分「幂等挡下」vs「没对上」＋UriNormalizer 先行〔P-9(B)〕；清表 DELETE FROM item_excerpts）＋BackupService.cs（ExportAsync 填节〔>0 才装箱・否则 null〕＋RestoreAsync：可空节有才挂＋P-9 Warn 三连＋Replace 分支 ClearItemExcerptsAsync＋结果 ExcerptsRestored；ValidatePayload 的 Excerpts?.RemoveAll 剔 null/缺业务键/空正文行——⛔ 把 Excerpts 加进 null 拒绝检查〔老备份没有这一节是常态〕）。
- 测试须知：**接口加腿要补假件**（IBackupRepository 加三腿——BackupServiceTests 的 CancelStubRepo 同步补齐，漏了编译期就红）；**写事务清单闸**（SyncWriteTxnGateTests 钉全 src 的 BeginImmediate 计数——新加写事务〔ImportExcerptsAsync〕要按惯例补注记行并改口计数 29→30）；**--no-build 前先重建**（改完测源不重建就 --no-build 跑＝旧 dll 报旧红——本刀踩过）；**表级对账才钉得住孤儿**（活条目查询看不出已删条目的残留行——数表 SELECT COUNT(*) 才钉得住 Replace 清表那颗）。
- 验证：build 0 警告 0 错误；定向 84/84 绿（wi37c-388-dir.trx）；全量首轮 1 红（写事务清单 29→30——正当第 30 处补注记改口）；全量 8176/8176 绿＝新基线 8171＋5（wi37c-388.trx・4m43s）。
- 档：BackupContracts.cs＋BackupEnvelope.cs＋BackupRepository.cs＋BackupService.cs＋BackupServiceTests.cs（5 新例＋CancelStubRepo 三腿）＋SyncWriteTxnGateTests.cs＋docs/待决策事项.md（P-336 块补第二刀＋谱丑㉗ 改口）＋报告 §七百七十六＋本节。
- 下一刀候选：P-336 余刀＝「自动挂」（剪贴板监听联动）/摘抄进 FTS/画板联动・release_notes 进备份包（有需求再拍）；P-337 余刀＝总结缓存（失效联动 P-335 快照）/问答历史跨会话。

## 二百七十二、片389：P-329 ㉙ 余刀「版本笔记进备份包」：release_notes 的手写笔记随备份包走——「v2.0 架构值得学」钉在版本上，换机也在。判据＝ReleaseNotes 节可空、⛔ 空表（没钉笔记写 null——WhenWritingNull 整节不出现，载荷形状与老版本逐字节一致，老档校验和照验照过；不 bump CurrentVersion——与片388 同条兼容路）＋关联走 (source, source_id, tag) 业务键（tag 字符串锚与表同口径〔非基线行外键——基线轮转不牵连〕；导入前 UriNormalizer.Normalize〔P-9(B) 同尺〕）＋冲突裁决＝较新者胜（release_notes 与 item_excerpts 的分野：摘抄追加式 NOT EXISTS 幂等挡下，版本笔记 upsert〔UNIQUE(item_id,tag)・重钉＝更新〕——Merge 时备份的 UpdatedAt 比本地新才覆盖：重跑同一份备份幂等不抖动・旧备份不盖本地后来的手写〔盖掉＝一次「找回旧笔记」顺手弄丢今天刚写的那条〕；被本地较新笔记挡下的也算「对上了」——P-9 含挡下命中）＋孤儿行不进载荷（JOIN items——主人不跟着走就别带，摘抄/README 快照认领同口径；Replace 显式清表〔release_notes 无外键，ClearItemsAsync 不级联清它〕）＋restore 消息不提版本笔记（静默恢复＋P-9 log Warn，⛔ 新 i18n 键，RssPlural 冻结候选数 94 不动）
- 接线：BackupContracts.cs（NEW ReleaseNoteRecord〔Source/SourceId/Tag/Note/UpdatedAt·业务键形〕＋IBackupRepository 三腿：ExportReleaseNotesAsync/ImportReleaseNotesAsync 返命中数〔含较新者胜挡下〕/ClearReleaseNotesAsync）＋BackupEnvelope.cs（BackupPayload.ReleaseNotes 可空节〔JsonPropertyName "releaseNotes"〕＋RestoreResult.ReleaseNotesRestored）＋BackupRepository.cs（导出 JOIN items・序＝updated_at 降序＋tag 兜底；导入 INSERT…SELECT＋ON CONFLICT(item_id,tag) DO UPDATE…WHERE excluded.updated_at > 本地〔较新者胜〕＋probe 分「挡下」vs「没对上」＋UriNormalizer 先行〔P-9(B)〕——SQLite 的 UPSERT 后跟 SELECT 带 WHERE 才消解析歧义；清表 DELETE FROM release_notes）＋BackupService.cs（ExportAsync 填节〔>0 才装箱・否则 null〕＋RestoreAsync：可空节有才挂＋P-9 Warn 四连＋Replace 分支 ClearReleaseNotesAsync＋结果 ReleaseNotesRestored；ValidatePayload 的 ReleaseNotes?.RemoveAll 剔 null/缺业务键/空 tag/空正文行——⛔ 把 ReleaseNotes 加进 null 拒绝检查〔老备份没有这一节是常态〕）。
- 测试须知：**接口加腿要补假件**（IBackupRepository 加三腿——CancelStubRepo 同步补齐，漏了编译期就红）；**写事务清单闸**（SyncWriteTxnGateTests 钉 BeginImmediate 计数——ImportReleaseNotesAsync 补注记行并改口计数 30→31）；**落空指针门**（本刀扩 ValidatePayload 把活档 P-310 BA 条那颗行号指针顶落空——census 18→19 门红；修法＝换逐字锚〔⛔ 在换锚注记里复述旧号——复述＝再被 census 数进去〕，census 回 18；census_388.py 可直接复用：只 A 列表点本批新落空颗）；**较新者胜的两向都要钉**（备份新→覆盖・本地新→挡下，加一条纯增量腿〔本地无行→直插〕）；**表级对账才钉得住孤儿**（Replace 清旧笔记数表 SELECT COUNT(*)）。
- 验证：build 0 警告 0 错误；定向 48/48 绿（wi37c-389-dir.trx）；全量首轮 1 红（落空指针 census 18→19——换逐字锚后回 18）；全量 8182/8182 绿＝新基线 8176＋6（wi37c-389.trx・5m2s）。
- 档：BackupContracts.cs＋BackupEnvelope.cs＋BackupRepository.cs＋BackupService.cs＋BackupServiceTests.cs（6 新例＋CancelStubRepo 三腿）＋SyncWriteTxnGateTests.cs＋docs/待决策事项.md（P-329 块补片389 余刀＋谱丑㉙ 改口・P-336 状态行去 release_notes 余项＋P-310 BA 条换锚）＋报告 §七百七十七＋本节。
- 下一刀候选：P-336 余刀＝「自动挂」（剪贴板监听联动）/摘抄进 FTS/画板联动；P-337 余刀＝总结缓存（失效联动 P-335 快照）/问答历史跨会话。

## 二百七十三、片390：P-336 ㉗ 余刀「自动挂」（剪贴板监听联动）：研究某项目时复制的关键代码片段自动挂条目——谱丑㉗ 原文的「自动」两字兑现。判据＝「正在研究谁」的上下文＝摘抄管理面那颗「复制时自动摘抄」开关（单焦点——arm B 顶掉 arm A・最后令生效；臂 App 级进程内易失〔volatile long・⛔ 落库/落设置〕；Stop〔关剪贴板历史〕收臂＝最保守解释）＋臂只在历史记上那一帧之后问（钩子挂在 CaptureAsync 返回条目后——回声/突发重复/过短/敏感形状/Paused/停用全由历史路一道闸门先挡，两本账共用 ClipboardPolicy.ShouldRecord 纵深复判「历史没记上的复制也不挂摘抄」；贴入路仍 WinRT 前台口径不混）＋裁决链独立成纯链（ClipboardExcerpt.cs：AttachAsync 五参＋ExcerptAttachOutcome 七臂互斥〔Attached/SkippedNoTarget/SkippedNotText/SkippedTargetMissing/SkippedByPolicy/SkippedTooLong/SkippedDuplicate〕——Win32 解耦可单测・ClipboardCapture 同拆法）＋剪贴板历史没开＝臂收拢了但挂不上（Checked 回执分流 IsRunning 照实说 armed/historyOff；⛔ ApplyClipboardHistory/TryStart——⛔ 静默替用户开隐私开关）＋目标条目中途被删＝SkippedTargetMissing→收臂（无外键是表的宽容不是这条路的许可——不挂孤儿摘抄）＋回执路由 App 级全局通知（AutoExcerptAttached 事件→App 订阅→DispatcherQueue→ShowSnapshotNotice 4 秒——自动挂发生时管理面多半已关〔⛔ 回执内联〕；主窗不在只留 watcher 侧日志）＋i18n 六键三语（excerpt.auto.{label,hint,armed,historyOff,disarmed,attached}——attached「已自动摘抄 → {0}」{0} 句尾〔RssPluralGate 冻结候选 94 不动〕）＋MethodBody 断言口径（lambda 单行 `=>` 走表达式路径只回一句——多语句 handler 一律局部函数或单行尾 `{`；switch case 要 MethodBody 须 brace）
- 接线：ClipboardExcerpt.cs（NEW 纯裁决链＋enum 七臂——闸门＝手贴面同套：ShouldRecord 纵深复判〔空/过短<2/敏感形状〕・ExcerptPolicy.MaxChars 拒收⛔截断・重复 Ordinal 判・GetByIdAsync 目标在不在）＋ClipboardWatcher.cs（AutoExcerptItemId volatile long〔0=没收拢〕＋event Action<long,string>? AutoExcerptAttached＋ReadLoopAsync 的 _writeGate 里 CaptureAsync 成功后挂钩〔excerptTarget>0 && image is null && raw is not null〕＋SkippedTargetMissing 分支收臂〔braced case〕＋log＋Stop() 清臂）＋ExcerptActions.cs（管理面顶部 CheckBox「复制时自动摘抄」＋hint 行＋局部函数 ArmAutoExcerpt〔收臂＋IsRunning 分流回执〕/DisarmAutoExcerpt〔只收自己那颗〕——开关块在 Show/ShowText 声明之后〔CS0165〕）＋App.xaml.cs（3.2 后订阅 AutoExcerptAttached→DispatcherQueue.TryEnqueue→MainWindow?.ShowSnapshotNotice——⛔ `_ = TryEnqueue`〔lambda 参数 `_` 遮蔽 discard・CS0029〕）＋UiStrings.cs（excerpt.auto.* 六键三语・excerpt.list.copied 后）＋ExcerptUiGateTests.cs（贴入门改口：断言收窄到 MethodBody(actions, "async Task PasteFromClipboardAsync")——开关路引 watcher＝正当）。
- 测试须知：**lambda 参数遮蔽 discard**（`(_, title) => { _ = ... }` 里 `_` 是参数〔long・事件签名那格〕不是 discard——赋 bool 报 CS0029；修法＝去 `_ =` 或换参数名〔App.xaml.cs 485 行注释记过同坑〕）；**局部函数捕获的确定赋值**（局部函数体引用外层局部〔receipt〕——声明点在赋值之前就 CS0165，开关块搬到 receipt/Show 声明之后消）；**MethodBody 断言口径**（SourceGate：锚行含 `=>` 且非 `=> {` 且不尾 `{`＝表达式路径只回第一句；多语句 handler 一律局部函数〔`void ArmAutoExcerpt()`〕或单行尾 `{`；switch case 要 MethodBody 须 brace）；**改口既有门别整档断言**（ExcerptUiGateTests 的贴入门从「整档无 watcher」收窄到「贴入法体无 watcher」——开关路引 watcher 是本刀正当接线，整档断言误伤）。
- 验证：build 0 警告 0 错误（一起编译错：CS0029〔lambda `_` 遮蔽〕＋CS0165〔receipt 确定赋值〕双双修掉）；定向 30/30 绿（ExcerptAuto 10＋ExcerptAutoUiGate 8＋ExcerptUiGate 12・wi37c-390a.trx）；全量 8200/8200 绿＝新基线 8182＋18（wi37c-390.trx・6m25s）。
- 档：ClipboardExcerpt.cs＋ClipboardWatcher.cs＋ExcerptActions.cs＋App.xaml.cs＋UiStrings.cs＋ExcerptAutoTests.cs（新・10 例）＋ExcerptAutoUiGateTests.cs（新・8 例）＋ExcerptUiGateTests.cs（贴入门改口）＋docs/待决策事项.md（P-336 块补片390 三节＋状态行＋谱丑㉗ 改口）＋报告 §七百七十八＋本节。
- 下一刀候选：P-336 余刀＝摘抄进 FTS（search_text 口径另拍）/画板联动（板↔条目归属未拍）；P-337 余刀＝总结缓存（失效联动 P-335 快照）/问答历史跨会话。

## 二百七十四、片391：P-333 六改「类型筛选钮又比『语言：全部』大了」——正身＝五改那轮「全等」全是 UIA 元素框口径，可见盒从没人量过：WinAppSDK 2.4 的 ComboBox 默认模板元素 40 高但 chrome 只画中间 32（上下各 4px 透明边），Button 模板涂满整个元素——像素扫描实锤：钮可见盒 y=20..60（40px）vs chip 四颗 y=24..56（32px），实差 8px（片382 补验注那轮「像素终判」也是 UIA 复量＋视觉模型粗判「大致对齐」，4px 透明边漏检——用户肉眼是对的）。判据＝MinHeight 40→32（钮可见盒缩到 32・Center 在 40 高的排里正好叠进 chip 的可见带）＋XAML 注释六改段 12 行保行数（活档五颗 MainWindow.xaml 行号指针不挪位——167 那颗正指着 E70D 行）＋门③ 断言改口 32（TopBarButtonUniformGateTests）＋类 doc 补六改变迁史
- 接线：MainWindow.xaml（FileKindButton MinHeight 40→32＋saga 注释段重写为含六改——行数一比一保平，活档那颗指着 E70D 行的行号指针原行原位）＋TopBarButtonUniformGateTests.cs（TheFileKindButtonMatchesTheFilterComboChips 断言 MinHeight 32＋行内注与类 doc 六改段）＋待决策事项.md（P-333 块追加六改续案行）＋报告 §七百七十九＋本节。
- 测试须知：**UIA 元素框≠可见盒**（ComboBox 默认模板元素 40 高但 chrome 只画中间 32——上下各 4px 透明边；Button 涂满整个元素；对齐类终判必须像素扫描可见盒，UIA H/Y 全等不代表看起来等高——片382 那轮视觉模型粗判也漏检）；**XAML 注释改写保行数**（活档行号指针只认「目标行非空」——加行会把指针挪到别的内容上，census 门抓不住〔只抓空行〕但指针就 silently 指错内容了；一比一保行数最稳）；**PrintWindow 直捕**（PW_RENDERFULLCONTENT=2 遮挡也能拍——屏上另窗盖着目标窗时 CopyFromScreen 拍到的是前景窗，PrintWindow 拍的是目标窗本体）；**像素扫描法**（对控件中心列做 y 扫描记亮度跃迁——顶/底边框各是一次 32→53/48→32 跃迁，可见盒上下界即得出）。
- 验证：build 0 警告 0 错误；定向门 3/3 绿（kind6-gates.trx）；修后像素复量五颗可见盒全等 y=21..53・H=32（钮/chip/排序/健康/生命周期五颗同带同高）；全量 8200/8200 绿＝基线不动（wi37c-391.trx・8m18s）。
- 下一刀候选：P-336 余刀＝摘抄进 FTS（search_text 口径另拍）/画板联动（板↔条目归属未拍）；P-337 余刀＝总结缓存（失效联动 P-335 快照）/问答历史跨会话。

## 二百七十五、片392：P-336 余刀「摘抄进 FTS」——摘抄全文进 search_text 第五段（无截断帽・CJK 展开照走），挂/删同事务重建该条目 search_text（挂上即进索引・删掉即出索引・孤儿行口径下重建查无行照常提交——存面不因 FTS 面收窄）；探面新捞两颗雷——①摘抄读取住在 WriteSearchTextAsync 内部（⛔ 调用方传参：单行重建/批量打标/SetItemTags/notes 四路汇这个写口，漏传一路就把摘抄 token 从索引静默抹掉，而摘抄没有同步自愈臂——手动/书签条目不同步，抹了永不回来；走 idx_item_excerpts_item 索引）；②UpsertLocalItemAsync 冲突臂整写 search_text（待办/随记 re-save 每次保存会把挂着的摘抄 token 抹一次——按 (source, source_id) 子查询续接）；再同步臂（UpsertOne・D4 同款）与全表重算（RebuildSearchTextAndIndex——备份还原收尾「先导摘抄后全表重算」）两路同带；实例快照还原（ReplaceLocalItemsForInstanceAsync）删旧插新 id 全换＝旧摘抄成孤儿不跟随（有意・注释口径改口防误「修」）；topics 口径裂缝维持片370 现状不翻（本刀只保摘抄三路全带、不扩 topics 的面）
- 接线：ItemRepository.Excerpts.cs（AddItemExcerptAsync/RemoveItemExcerptAsync 各加 BeginImmediate 事务＋RebuildSearchTextAsync 同事务重建・类 doc 收编 FTS）＋ItemRepository.Tags.cs（WriteSearchTextAsync 内读摘抄拼第五段・RebuildSearchTextAsync/写口 doc 补）＋ItemRepository.cs（UpsertOne existing 读旧值加摘抄 GROUP_CONCAT 列＋拼接段）＋ItemRepository.Local.cs（UpsertLocalItemAsync 摘抄续接）＋MigrationRunner.cs（RebuildSearchTextAndIndex SELECT 摘抄 GROUP_CONCAT 子查询）＋ItemRepository.Snapshots.cs（实例快照注释口径）＋ExcerptTests.cs（节 C 6 例：挂上即搜含 CJK/删掉即不搜/再同步不抹/加标签改笔记不抹/批量打标不抹/本地 re-save 不抹）＋BackupServiceTests.cs（RestoreKeepsExcerptsSearchable 还原后可搜＝全表重算路径端到端）＋SyncWriteTxnGateTests.cs（写事务清单 31→33・挂/删摘抄两笔与 AddTagAsync 同一把 IMMEDIATE 锁语义）＋待决策事项.md（P-336 块补片392 三节＋状态行＋谱丑㉗ 四刀已落＋标题行）＋报告 §七百八十＋本节。
- 测试须知：**search_text 整写路径要枚举全**（rg ExpandForIndex 一把抓拼接点——本刀共六处：UpsertOne/WriteSearchTextAsync/UpsertLocalItemAsync/Snapshots 内联/全表重算/剪贴板收口，前五处是写口、剪贴板走 RebuildSearchTextAsync 自动带）；**新增 BeginImmediate 必回写 SyncWriteTxnGateTests 写事务清单**（片240 落刀没回写被全量网捞出来的先例——坑表 #1174）；**EnsureSchema 先 Schema.sql 后迁移**＝旧库升级路径的重算也能引用新表（item_excerpts 必在）；**StarMark.Data 无 InternalsVisibleTo**（全表重算例走 BackupService 还原真路径端到端，不直呼 internal）。
- 验证：build 0 警告 0 错误；定向 219/219 绿（392-gates.trx）；全量首轮 1 红（SyncWriteTxnGateTests 31→33 按惯例补注记改口・重建后绿）；全量 8207/8207 绿＝新基线 8200＋7（wi37c-392.trx・6m21s）。
- 下一刀候选：P-337 余刀＝总结缓存（失效联动 P-335 快照）/问答历史跨会话；P-336 余刀＝画板联动（板↔条目归属未拍）；谱丑顺位待拍。

## 二百七十六、片393：P-337 余刀「总结缓存」——一句话总结落 summary_caches 卫星表（v21・第 10 张同族表）：失效键＝材料指纹（SummaryPrompt.MaterialKey＝System＋User 提示全文 SHA-256——片385 预记「失效口径＝快照变更」的超集：字段/摘抄/README 摘录/答复语言/提示模板任一变即失效）；命中零 token 零预算（TryServeCachedAsync 在预算闸之前——没发模型就没有「这一发烧多少」可言）；只缓存总结腿（问答每轮是新生成物，缓存它＝把「问过什么」也当材料的一部分，账对不上）；「重新总结」钮只跟命中开场（bypassCache 照发模型・成了照写缓存・指纹与句永远成对）；不进备份包（可再生物：换机/换模型/改提示词都该重生成不该还原）
- 接线：Schema.sql（尾表 summary_caches：item_id PK・summary・material_key・generated_at）＋MigrationRunner.cs（MigrateV21＋注册行＋CurrentVersion=21）＋NEW ItemSummaryCache.cs（模型四格）＋NEW ItemRepository.SummaryCache.cs（partial 两腿 GetItemSummaryCacheAsync/PutItemSummaryCacheAsync・单语句 upsert 不开事务〔SetReadmeSnapshot 先例——写事务清单 33 不动〕）＋IItemRepository.cs（两腿）＋SummaryPrompt.cs（MaterialKey 纯函数）＋NEW SummaryServing.cs（record(Outcome, FromCache)）＋AiSummaryService.cs（BuildInputAsync 抽出——总结/问答/指纹共用一份 SummaryInput；SummarizeAsync 带 bypassCache 参；WriteCacheAsync 顺风车——读/写失败只 Warn「按没有缓存处理」；AskAsync 同路改签名）＋AiSummaryActions.cs（命中即显＋AddRegenerateRow 局部函数——重新总结钮成后不回钮）＋UiStrings.cs（ai.summary.regenerate 三语・RssPlural 候选 94 不动）＋SummaryCacheTests.cs（NEW 4 例真库：往返/缺行 null・整行覆盖指纹成对・无外键孤行存得住・新库 v21）＋AiSummaryTests.cs（＋2 例：指纹稳定小写 hex64・逐边失效含语言）＋AiSummaryUiGateTests.cs（节 I＋4 例）＋CurrentVersion 货币钉七处抬 20→21（LifecycleGate/StaleBookmarkGate/VersionNoteUiGate 节E/ReleaseNoteTests/ReadmeSnapshotUiGateTests/ExcerptUiGateTests/ExcerptTests）＋待决策事项.md（P-337 块补片393 三节＋状态行＋谱丑㉜ 四刀已落＋标题行）＋报告 §七百八十一＋本节。
- 测试须知：**CurrentVersion 货币钉排查用窄正则**（schema_version' -A3 | rg 'Equal\("'——宽正则 Equal\(20 会被 Equal(2000 一族淹了针，本刀第七处 ExcerptTests 的钉就是首轮全量的红才捞出来的）；**给自己的方法起 System 这名＝欠雷**（XML cref 与方法体内命名空间解析两处都会撞——cref 带参消歧、方法体改 using 短名）；**新增 BeginImmediate 必回写 SyncWriteTxnGateTests 写事务清单**（本刀零笔・清单 33 不动）；MigrationRunnerTests 走符号不抬钉。
- 验证：build 0 警告 0 错误（两起编译错同上）；定向 155/155 绿（393-gates.trx・34s）；全量首轮 1 红＝ExcerptTests 第七钉漏改（上述窄正则教训）→修后全量 8217/8217 绿＝新基线 8207＋10（wi37c-393.trx・4m13s）。
- 下一刀候选：P-337 余刀＝问答历史跨会话（关窗即散——谱丑没点名，有需求再拍）；P-336 余刀＝画板联动（板↔条目归属未拍）；谱丑顺位待拍。

## 二百七十七、片394：P-317/P-318 ㉘族余刀「issue/gist 收藏进备份包」——两族收藏随备份包走。判据＝两可空节 issueBookmarks/gistBookmarks（有收藏才装箱・WhenWritingNull 整节不出现＝老档形状兼容；不 bump CurrentVersion——片388/389 同条兼容路）；issue 业务键＝(source, source_id, kind, number)・条目关联走 (source, IFNULL(source_id, ''))（IBackupRepository 同款・恢复后行 id 变）；gist 业务键＝gist_id 单列（file_names JSON 原样随包・坏 JSON 读回空表防御式收）；孤儿行不进载荷（issue 腿 JOIN items——主人不跟着走就别带・摘抄/README 快照认领同口径）；确定性排序保校验和（issue＝source/source_id/kind/number・gist＝collected_at 降序＋gist_id 升序）；冲突裁决＝本地已在 NOT EXISTS 挡下（备份是冻结快照 ⛏ 刷现况——收藏现况刷新走「再收一次」・重跑同份备份幂等・挡下也计「对上了」＝P-9）；probe 分「挡下」与「条目没对上」两态；Replace 显式清两表（两表皆无外键不级联）；ValidatePayload 剔行（issue：null／缺业务键／Kind∉三短名〔IsKnownIssueKind 白名单・⛔ 防御式 FromStorage〕／Number≤0・Url/Title/State null 用 with 重建归空串；gist：缺 GistId・FileNames null 归空表〔init-only 腿 ⛏ 原位改写〕・空白文件名剔）；RestoreResult 两计数（restore 消息不提＝无新 i18n 键）
- 接线：BackupContracts.cs（IssueBookmarkPayload/GistBookmarkPayload 两 record＋六腿）＋BackupEnvelope.cs（payload 两可空节＋RestoreResult 两计数）＋BackupRepository.cs（ExportIssue/ImportIssue/ClearIssue/ExportGist/ImportGist/ClearGist 六腿＋头部 using System.Text.Json＋DeserializeGistFileNames 助手）＋BackupService.cs（ExportAsync 两节装箱〔>0 才装箱〕／Replace 分支两 Clear／导入块两 import＋P-9 Warn×2／ValidatePayload 剔行）＋BackupServiceTests.cs（新 6 例＋CancelStubRepo 六桩腿补齐）＋SyncWriteTxnGateTests.cs（写事务清单 33→35）＋待决策事项.md（P-317 块余刀节＋P-318 块余刀节＋谱丑㉘ 已落注记）＋报告 §七百八十二＋本节。
- 测试须知：**新增 BeginImmediate 必回写 SyncWriteTxnGateTests 写事务清单**（ImportIssue/ImportGist 两笔——坑表 #1174 先例）；**备份载荷加节三件套**＝可空节（WhenWritingNull・空表 ⛔ 装箱）＋Replace 分支显式 Clear（卫星表无外键不级联）＋导入前 UriNormalizer.Normalize（P-9(B) 同尺）；**ValidatePayload 剔行收口＝record init-only 腿 ⛏ 原位改写**（`??=` 赋值编不过——`with` 重建归置）；**活档指针自造三颗的教训**＝改档顶部 using/插注记段都会整档平移行号——复称尺（census_394.py 对 HEAD 与改后各跑一遍点差集）先定位再按口径分岔处置（号还对着真身→换号重指；号早已漂离真身被巧合压非空→删号留锚/只留档名——本批三颗：换号一颗〔复核表 P-36 那处〕・删号留锚一颗〔ImportItemsAsync〕・只留档名一颗〔历史审计注记念闸门档自测串〕）；**复称尺与门读数对不上时先查自己刚改过的档**（注记段插行把别人指向本档的旧号顶进空行——尺跑在改前、门跑在改后，差的那颗就是自己造的）。
- 验证：build 0 警告 0 错误；定向 55/55 绿（394-targeted.trx・35s）；全量首轮 1 红＝活档 census 现读 20（上述三颗自造落空）→修后全量 8223/8223 绿＝新基线 8217＋6（wi37c-394r2.trx・7m35s）；三验齐（count 337/337・census A18/B18 零差〔三落零愈・18 持平＝自造自收〕・docgates 26/26）。
- 下一刀候选：谱丑顺位待拍；P-337 余刀＝问答历史跨会话（关窗即散——谱丑没点名，有需求再拍）；P-336 余刀＝画板联动（板↔条目归属未拍）。

## 二百七十八、片395：P-337 余刀「问答历史跨会话」——成了的问答轮落 ai_chat_turns 卫星表（v22・第 11 张同族表）：一行＝一成了的轮（question＋answer 成对・失败轮不落库——与「只有成了的轮才进上下文」同一口径）；id AUTOINCREMENT 无 UNIQUE（删除后不复用——回放序靠它；同一问可以再问——追问不是重复拦截面）；回放＝全量 id ASC 接回上下文（时间序・回放轮同时进 turns＝跨会话上下文自动接上——表里全量、窗是提示词的事〔MaxHistoryTurns=4 帽只有一处〕）；写轮时机＝AskAsync outcome.Ok 那一刻（服务三腿顺风车：读不动空表＋Warn〔按没有历史处理〕・写不动 0＋Warn〔这轮只活在本会话里〕・清不动 0＋Warn〔行还在库里，下次开窗照回放〕）；「清空对话」钮（记录不能只进不出——输入行第三列・删 DB 行＋移除轮气泡〔turnBubbles 问答成对跟踪含失败轮气泡〕＋清上下文・busy 闸挡中途再清・开场白不是对话轮总结缓存不动）；仓储三腿单语句不开事务（SetReadmeSnapshot/PutItemSummaryCacheAsync 先例——对话轮无 FTS）；FTS 不进（对话不是检索面）；问答历史进备份包留余刀（用户研究记录非可再生物——照摘抄分刀先例）
- 接线：Schema.sql（尾表 ai_chat_turns＋索引 idx_ai_chat_turns_item(item_id, id)）＋MigrationRunner.cs（MigrateV22＋注册行＋CurrentVersion=22）＋NEW AiChatTurn.cs（模型五格）＋NEW ItemRepository.ChatTurns.cs（partial 三腿：AddItemChatTurnAsync 返自增 id・GetItemChatTurnsAsync id ASC 全量・ClearItemChatTurnsAsync 返删除数）＋IItemRepository.cs（三腿）＋AiSummaryService.cs（三服务腿 LoadTurnsAsync/SaveTurnAsync/ClearTurnsAsync——顺风车 catch 吞尽非取消异常）＋AiSummaryActions.cs（turnBubbles 跟踪・输入行第三列「清空对话」・AskAsync 成轮落库・clear.Click 处理器・开窗回放循环）＋UiStrings.cs（ai.summary.clearChat 三语・RssPlural 候选 94 不动）＋NEW AiChatTurnTests.cs（5 例真库：成对往返 id 严格递增・同一问可再问/跨条目隔离/清空只清本条目＋幂等/无外键孤行存得住/v22 建表版本 22）＋AiSummaryUiGateTests.cs（节 J＋4 例：一键三语・服务三腿顺风车短语活在 Warn 代码字符串・回放接线 LoadTurnsAsync＋turns.Add・清空钮第三列＋busy＋turnBubbles）＋CurrentVersion 货币钉八处抬 21→22（Lifecycle/StaleBookmark/VersionNoteUi/ReleaseNote/ReadmeSnapshotUi/ExcerptUiGate/Excerpt/SummaryCache 八类）＋待决策事项.md（P-337 块第五刀三节＋状态行＋谱丑㉜ 注记）＋报告 §七百八十三＋本节。
- 测试须知：**CurrentVersion 货币钉八处清单**（LifecycleGate/StaleBookmarkGate/VersionNoteUiGate/ReleaseNoteTests/ReadmeSnapshotUiGateTests/ExcerptUiGateTests/ExcerptTests/SummaryCacheTests——比片393 七处多出的第八处＝SummaryCacheTests 自己那颗新库版本断言〔表测试也钉货币值〕；MigrationRunnerTests 走符号不抬钉照旧）；**词门断言短语必须活在代码字符串里**（SourceGate 的 CodeOf 剥 /// 注释——Warn 消息字符串里的顺风车短语可断言，写进注释的短语扫不到）；**「清空对话」清的面三件**＝DB 行（DELETE WHERE item_id）＋轮气泡（turnBubbles——含失败轮气泡：清空是「把这段对话收走」成没成都收，但只有成了的轮才进 turns/落库）＋上下文（turns.Clear）——开场白总结的气泡不在名单里；**新增 BeginImmediate 必回写 SyncWriteTxnGateTests 写事务清单**（本刀零笔・清单 35 不动）。
- 验证：build 0 警告 0 错误；定向 145/145 绿（AiChatTurn/AiSummaryUiGate/AiSummary/SummaryCache/货币钉八类）；全量 8232/8232 绿＝新基线 8223＋9（wi37c-395.trx・11m55s）。
- 下一刀候选：P-337 余刀＝问答历史进备份包（用户研究记录非可再生物该随备份走——照摘抄片384→备份片388 分刀先例）；P-336 余刀＝画板联动（板↔条目归属未拍）；谱丑顺位待拍。

## 二百七十九、片396：P-337 余刀「问答历史进备份包」——问答历史随备份包走，㉜ 整组收口（P-337 结案）：aiChatTurns 可空节（有轮才装箱・WhenWritingNull 整节不出现＝老档形状兼容；不 bump CurrentVersion——片388/389/394 同条兼容路）；业务表达＝(Source, SourceId)＋Question/Answer/CreatedAt 五格（行 id 与条目 id 跨机不保真——BackupRepository 类注约定；两半原文＋落轮时刻一起构成「同一轮」的完整身份）；载荷序＝条目业务键＋行 id 升序（行 id 不随包走，但相对序保得住——导入按载荷序落库・新自增 id 按同一顺序发放，回放序〔id 升序＝时间序〕跨机不乱）；孤儿行不进载荷（JOIN items——主人不跟着走就别带）；冲突裁决＝本地已在 NOT EXISTS 挡下（两半原文＋落轮时刻全同——问答历史非可再生物・本地同轮原样留下・重跑幂等〔挡下也计「对上了」＝P-9〕・备份后本地新问照留・同一问可再问〔表无 UNIQUE〕再问的轮时刻必不同不撞挡下键）；probe 分「挡下」与「条目没对上」两态；Replace 显式清表（ai_chat_turns 无外键不级联）；ValidatePayload 剔行（null／缺业务键／空问／空答——成了的轮两半都在，半壳行挂回去也是一轮回放不出来的轮）；RestoreResult 新计数 AiChatTurnsRestored（restore 消息不提＝无新 i18n 键）
- 接线：BackupContracts.cs（AiChatTurnRecord record＋IBackupRepository 三腿）＋BackupEnvelope.cs（aiChatTurns 可空节＋AiChatTurnsRestored 计数）＋BackupRepository.cs（ExportAiChatTurnsAsync：JOIN items 孤儿不进载荷・序＝条目业务键＋行 id 升序／ImportAiChatTurnsAsync：BeginImmediate＋NOT EXISTS 全同键挡下＋probe 两态＋UriNormalizer.Normalize／ClearAiChatTurnsAsync）＋BackupService.cs（ExportAsync 装箱〔没问过写 null ⛔ 空表〕／Replace 分支 Clear／导入块＋P-9 Warn／ValidatePayload 剔行／结果计数）＋BackupServiceTests.cs（6 新例＋CancelStubRepo 三桩腿）＋SyncWriteTxnGateTests.cs（写事务清单 35→36——ImportAiChatTurnsAsync 一笔 BeginImmediate〔坑表 #1174 先例〕）＋待决策事项.md（P-337 块余刀三节＋状态行结案＋谱丑㉜ 改口）＋报告 §七百八十四＋本节。
- 测试须知：**挡下键＝两半原文＋落轮时刻三元全同**（表无 UNIQUE 是「同一问可再问」的许可，但再问的轮 CreatedAt 必不同——挡下键带 CreatedAt 才既保幂等重跑又不误挡真再问）；**载荷序就是回放序**（行 id 不随包走，ImportAiChatTurnsAsync 按载荷序逐行 INSERT、新自增 id 按同一顺序发放——回放按 id ASC 读，故 ExportAiChatTurnsAsync 的 ORDER BY 行 id ASC 不许改）；**回放序断言在 BackupServiceTests 往返例里**（两轮问答回放序跨机不乱——round-trip 钉）；**写事务清单 35→36 已回写**（片395 零笔不动、本刀一笔——新增 BeginImmediate 必回写清单的惯例第三次兑现）。
- 验证：build 0 警 0 错误；定向 61/61 绿（396-gates.trx・BackupServiceTests＋SyncWriteTxnGateTests 全类）；全量 8238/8238 绿＝新基线 8232＋6（wi37c-396.trx）；docgates 26/26；census A18/B18 零差；count 337/337。
- 下一刀候选：P-336 余刀＝画板联动（板↔条目归属未拍）；谱丑顺位待拍（P-308/P-336 两颗开档在账）。

## 二百八十、片397：P-336 ㉗ 余刀「条目画板」——板↔条目归属落 item_boards（v23・第 12 张同族映射表）：UNIQUE(item_id, scene_id)＝幂等锚（INSERT OR IGNORE 重复挂不翻倍）；无自增 id（双键即身份・摘抄同款——解除双键删、清单序靠 created_at）；清单序＝created_at DESC＋scene_id ASC（平局可复算 ⛏ 枚举序）；仓储三腿单语句无事务（ChatTurns 口径）；关键陷阱＝预造 id 传开窗：映射与画布各说各话（BoardsWindows.OpenSceneAsync 缺档静默退回窗 ctor 新板——预造 id 记账对不上真窗；修法＝NEW OpenNewSceneAsync() 返真开窗 BoardId＋null 分支改走它〔「起一块新板并知道它是谁」的唯一入口〕）；「新起一块」先拿真开窗的 id 再落库（顺序铁律——UiGate 用 index 钉死 OpenNewSceneAsync 在 AddItemBoardAsync 前）；缺档板只给解除不给打开（「打开」IsEnabled 按 BoardSceneStore.TryLoad 实话亮灭・board.row.missing 照实说——⛔ 走 OpenSceneAsync 缺档静默新起）；判据 CanBoards＝Id&gt;0 且非启动器模式（全真入库行——板不挑类型・书签/文件研究时画的板同样有处可挂）；「打开」走名册那颗唯一主人（同一块板只开一扇的 dedupe 在那一头）；面＝ItemBoardActions.cs（摘抄镜像：CenteredDialog 宿主・dedupeKey "itemboards:{Id}"・一次性界面 ⛔ Locale.Changed・回执内联）；i18n 七键三语（card.menu.boards＋board.list.{title,empty,new,added}＋board.row.{open,missing}——board.* 命名空间・英文全避 Tight 复数形〔「Boards for {0}」先例形〕・冻结候选 94 不动）；FTS 不进（板自己的字已在板那颗 items 行——这张表只管归属导航）；item_boards 进备份包留余刀（片398——板档已随包 PlanBoardScenes，挂联行是账）
- 接线：Schema.sql（尾表 item_boards＋UNIQUE(item_id, scene_id)＋idx_item_boards_item(item_id, created_at)）＋MigrationRunner.cs（MigrateV23＋注册行＋CurrentVersion=23）＋NEW ItemBoard.cs（模型三格）＋IItemRepository.cs（三腿 AddItemBoardAsync/GetItemBoardsAsync/RemoveItemBoardAsync）＋NEW ItemRepository.Boards.cs（partial 三腿：INSERT OR IGNORE／ORDER BY created_at DESC, scene_id ASC／双键 DELETE 返 bool）＋BoardsWindows.cs（NEW OpenNewSceneAsync() 返 Task&lt;string&gt;＝win.BoardId 交回＋OpenSceneAsync null 分支改走它）＋NEW ItemBoardActions.cs（ManageAsync 判据复读＋StarLog.Error 兜底/ShowManagerAsync〔newButton/list/emptyHint/receipt〕/StartNewAsync 先开窗再落库＋回执 board.list.added{0}＝清单现数/RefreshAsync 每行 BoardSceneStore.TryLoad 算 onDisk/BuildRow 打开钮 IsEnabled=onDisk＋缺档 hint＋✕ 解除/CenteredDialog dedupeKey "itemboards:"+Id・width 520・height 420・cancelText LocMessage.Of("dialog.close")）＋ItemCardViewModel.cs（CanBoards）＋ItemCard.xaml（菜单项「画板」・AI 摘要后）＋ItemCard.xaml.cs（Menu_Boards→ItemBoardActions.ManageAsync）＋UiStrings.cs（七键三语・excerpt.auto.attached 后插）＋NEW ItemBoardTests.cs（7 例真库：往返/UNIQUE 幂等锚挡第二发・首发钟不动/序＋平局/同板挂多条目各回各/双键删错条目不删＋幂等/孤儿行/v23 出生表＋索引＋版本 23）＋NEW ItemBoardUiGateTests.cs（10 例门）＋BoardAppearanceGateTests.cs（旧 null 分支钉改口 `await OpenNewSceneAsync();`——形状随「唯一入口」重构走）＋CurrentVersion 货币钉九处抬 22→23（LifecycleGate/StaleBookmarkGate/VersionNoteUiGate/ReleaseNoteTests/ReadmeSnapshotUiGateTests/ExcerptUiGateTests/ExcerptTests/SummaryCacheTests/AiChatTurnTests——含两处测试方法名 AdvancesTo22→AdvancesTo23〔AiChatTurnTests/SummaryCacheTests〕）＋待决策事项.md（P-336 块第五刀三节＋状态行＋谱丑㉗ 五刀改口＋P-337 标题 ✅）＋报告 §七百八十五＋本节。
- 测试须知：**CurrentVersion 货币钉九处清单**（片395 八处＋本批第九处＝AiChatTurnTests 自己那颗新库版本断言〔片395 新建的类直接钉 22——本刀起入清单〕；MigrationRunnerTests 走符号不抬钉照旧）；**改形状前先 rg 一遍既有 gate 对本档的钉**（BoardAppearanceGateTests 那颗旧 null 分支钉＝预检 rg OpenSceneAsync( 才捞到——gate 钉了旧分支形状，重构形状时 gate 跟着走）；**「新起一块」顺序 index 钉死在 UiGate**（防回改「先落库再开窗」把预造 id 陷阱请回来）；**词门断言短语必须活在代码字符串里**（SourceGate CodeOf 剥 /// 注释——断言短语⛔ 写进注释）；**英文键避开 Tight 复数形**（\{\d\}\s*[A-Za-z]{3,}s\b——「Boards for {0}」安全〔{0} 后置〕・冻结候选 94 不动）；**测试方法名含货币值可改名**（…AdvancesTo22→…AdvancesTo23——rg 一遍确认 docs 无引用再改）。
- 验证：build 0 警 0 错误（1m45s）；定向 125/125 绿（397-gates.trx・12 类：ItemBoard/ItemBoardUiGate/Excerpt/ExcerptUiGate/Lifecycle/ReadmeSnapshotUiGate/ReleaseNote/StaleBookmark/SummaryCache/VersionNoteUiGate/AiChatTurn/BoardAppearanceGate）；全量 8255/8255 绿＝新基线 8238＋17（wi37c-397.trx）；docgates 26/26；census A18/B18 零差；count 337/337。
- 下一刀候选：P-336 余刀＝item_boards 进备份包（片398——板档已随包 PlanBoardScenes，挂联行是账）；谱丑顺位待拍（P-308/P-336 两颗开档在账）。

## 二百八十一、片398：P-336 ㉗ 余刀「item_boards 进备份包」——挂联行随备份包走，㉗ 整组收口（P-336 结案）：itemBoards 可空节（挂过才装箱・WhenWritingNull 整节不出现＝老档形状逐字节兼容・老档校验和照验照过；不 bump CurrentVersion——片388/389/394/396 同条兼容路）；业务表达＝(Source, SourceId, SceneId, CreatedAt) 四格（行 id 与条目 id 跨机不保真——挂哪颗条目由业务键说；SceneId 自己就是业务键〔板 id 同时是板档档名与板那颗 items 行的 Title——跨机不漂〕；CreatedAt 保留挂上那一刻〔挂联时刻跨机存续——摘抄/落轮时刻同款〕）；挡下键＝双键（条目＋SceneId——表自己的 UNIQUE 口径），CreatedAt 不参与（挂联的身份就是双键——本地已挂的照留本地那一刻〔同一块板在两台机器上先后挂同一颗条目是同一件事〕；与片396 全字段挡下分野的根＝那张表无 UNIQUE〔同一问可再问〕、这张表有 UNIQUE〔同一挂联就是一行〕）；冲突裁决＝本地已在挡下（挂联是用户的归属记录非可再生物——重跑同份备份幂等〔挡下也计「对上了」＝P-9 含幂等命中〕・备份之后本地新挂的不被旧快照挤掉）；板档与账各走各的节（板档本体走包里 boards 文件族〔PlanBoardScenes 片146〕、这张表只管「哪块板跟着哪颗条目」那本账——缺了板档的行读侧照实说「盘上没有这块板」只给解除不给打开〔片397 面口径〕，账行不因此拒载）；孤儿行不进载荷（JOIN items——主人不跟着走就别带・摘抄/问答历史同口径）；probe 分「挡下」与「条目没对上」两态；Replace 显式清表（item_boards 无外键不级联——不清则「还原到备份时刻」不精确）；载荷序＝条目业务键＋scene_id 升序（确定性保校验和——双键行本身唯一，序无须再带 created_at）；ValidatePayload 剔行（null／缺业务键〔Source/SourceId/SceneId 任一空白——板 id 空＝那行挂联谁也对不上〕）；RestoreResult 新计数 ItemBoardsRestored（restore 消息不提＝无新 i18n 键・冻结候选 94 不动）。
- 接线：BackupContracts.cs（NEW ItemBoardRecord 四格＋IBackupRepository 三腿：ExportItemBoardsAsync/ImportItemBoardsAsync/ClearItemBoardsAsync）＋BackupEnvelope.cs（BackupPayload.ItemBoards 可空节〔aiChatTurns 后〕＋RestoreResult.ItemBoardsRestored）＋BackupRepository.cs（Export JOIN items 孤儿不进载荷・序＝条目业务键＋scene_id 升序／Import conn.BeginImmediate 一笔＋逐行 INSERT…SELECT…WHERE match AND NOT EXISTS〔挡下键＝双条目＋scene_id〕＋probe EXISTS 两态＋UriNormalizer.Normalize(b.SourceId)〔P-9(B) 同尺〕＋事务内逐行 ct.ThrowIfCancellationRequested／Clear＝DELETE FROM item_boards）＋BackupService.cs 五处（ExportAsync 双导出＋装箱〔>0 才装箱〕／Replace 分支 ClearItemBoardsAsync／导入块＋P-9 Warn〔画板挂联没对上任何条目〕／ValidatePayload 剔行／RestoreResult 双计数 Math.Min）＋BackupServiceTests.cs（6 新例＋CancelStubRepo 三桩腿）＋SyncWriteTxnGateTests.cs（写事务清单 36→37＋断言 37——ImportItemBoardsAsync 一笔 BeginImmediate〔坑表 #1174 先例〕）＋待决策事项.md（P-336 块片398 三节＋标题 ✅ 结案＋状态行收口＋谱丑㉗ 六刀改口）＋报告 §七百八十六＋本节。
- 测试须知：**新增循环后取消检查地板先 rg 一遍**（BackupCancelGateTests 对 BackupRepository 钉 `>=8` 地板形——新 Import 循环那处 ThrowIfCancellationRequested 只增不减・不动）；**IBackupRepository 加腿先数实现者**（全名单＝BackupRepository＋BackupServiceTests 内 CancelStubRepo——本刀桩腿补齐・别漏）；**备份节加在 BackupEnvelope 只加可空**（老档兼容靠 null＋WhenWritingNull——never bump CurrentVersion for 加节）；**挡下键跟表自己的 UNIQUE 口径走**（item_boards 有 UNIQUE＝双键挡下；ai_chat_turns 无 UNIQUE＝全字段挡下——「同一行」的定义在 schema，不在备份层另设）；**词门断言短语必须活在代码字符串里**（SourceGate CodeOf 剥 /// 注释）。
- 验证：build 0 警 0 错误（1m15s）；定向 70/70 绿（398-gates.trx・BackupServiceTests 61＋SyncWriteTxnGateTests 6＋BackupCancelGateTests 3）；全量 8261/8261 绿＝新基线 8255＋6（wi37c-398.trx）；docgates 26/26；census A18/B18 零差；count 337/337。
- 下一刀候选：谱丑顺位待拍（P-308 开档在账；P-336/P-337 已双双结案）。

## 二百八十二、片399：修批——WidgetStorageMutateTests 满载全量「随机红」收敛（坑 #1197）：片398 全量首跑 1 红＝TheSecondMutationSeesWhatTheFirstWrote（第二发 Mutate 返 false）——单类复跑 6/6 绿＋全量重跑 8261/8261 绿＝flaky 定性；根因＝杀软/索引器对刚落盘文件的瞬时锁定撞上 WidgetStorage「诚实 false・降级不落盘」挡下路径（P-16 的正确防御）——生产码零改动，红的是把「期望行为断言」写在环境噪声可达路径上的测试（违反「稳定可机检」红线）。修法＝三颗暴露例（TenInstancesChangeInOneReadAndOneWrite／TheSecondMutationSeesWhatTheFirstWrote／FiveNoOpMutationsReadTheDiskOnce——断言写次数两颗＋断言读次数一颗〔降级后重读会让 DiskReads 多计一次〕，⛔ 只修红过的让 flake 搬家）整个场景包进 RunUntilQuiet 有界重试（4 次尝试・只重试 XunitException〔「探针自身崩」与「断言不成立」分流・非 xUnit 异常照抛〕・Thread.Sleep(100) 背压・第 4 次的红 throw; 原样抛——真回归重试也救不回来，gate 回归力不丢）＋场景自含（WriteRaw 起头）保证重跑有意义。
- 接线：tests\StarMark.Tests\WidgetStorageMutateTests.cs（RunUntilQuiet 助手＋三颗暴露例场景包装＋using System.Threading/Xunit.Sdk）＋坑表 #1197（踩坑记录.md 档尾）＋报告 §七百八十七＋本节。
- 测试须知：**flaky 定性两步走**（先单类复跑排除确定性回归・再全量重跑排除偶发——⛔ 跳步直接重跑全量〔单类红＝真回归〕）；**生产码防御与测试断言的分界**（瞬时 IO 的诚实 false/降级不落盘是 P-16 的正确行为，测试侧考不变量时要么避开噪声可达路径要么有界重试——绝不改生产防御去迁就测试）；**修 flake 要点名整片暴露面**（同类断言里悬在同一噪声路径上的兄弟例一起修，⛔ 只修红过的让 flake 搬家）；**有界重试的回归力**（只重试 XunitException・末次红原样抛＝真回归照样红，只是慢几秒）。
- 验证：build 0 警 0 错（2m58s）；定向 6/6 绿（WidgetStorageMutateTests）；全量 8261/8261 绿（wi37c-399fix.trx・9m7s）；生产码零改动・无新例无改名（全量总数不动）。
- 下一刀候选：查 bug 循环续探（第一轮扫面无恙：TODO/FIXME 零真命中・sync-over-async 两处均档注有意形〔BoardSceneIndex 线程池串行闸・App 启动迁移阻塞〕・async void 全为 WinUI 事件 handler 惯例）。

## 二百八十三、片400：修批——真机日志双杀的「标签云重载 Reset 撞上正在量/排的 ItemsRepeater」收敛（坑 #1198）：StarLog 两轮命中（starmark-20261127／starmark-20261205 跨版本复现・每次两条 1ms 内＝同一颗异常两个观察者〔全局 handler＋AsyncRelayCommand.AwaitAndThrowIfFailed〕）＝TagsPageViewModel.LoadAsync 里 Tags.Clear() 抛 COMException 0x80004005——栈形 ObservableCollection.OnCollectionChanged → ABI.NotifyCollectionChangedEventHandler.NativeDelegateWrapper.Invoke（Reset 经 WinRT 封送递进原生 ItemsRepeater，被正在量/排的那一拍回 E_FAIL）；两次现场都在导航/主题/弹窗收尾的布局抖动窗口内（12/05 那次前台页=tags 连续卡顿告警、紧邻主题/语言切换）；且 Clear 原在 try 外＝异常一抛 IsLoading 永卡 true、标签云已清空（全局拦截兜住进程但页面停在坏态）。修法＝坑 #36 族产线验证过的「延迟到 UI 消息队列末尾」一次点名包齐动云链上全部七个触发点＋LoadAsync 里 Tags.Clear() 挪进 try（残路万一再 E_FAIL 降级成「加载失败」那行＋finally 复位 IsLoading）。
- 接线：src\StarMark.UI\Views\TagsPage.xaml.cs（五处 LoadCommand.Execute〔构造/主题切换/OnNavigatedTo/卡片摘标签后/卡片加标签后〕＋prune 确认流全延迟）＋src\StarMark.UI\ViewModels\TagsPageViewModel.cs（Clear 挪进 try）＋src\StarMark.UI\MainWindow.Search.cs（RefreshCurrentPageForData 的 TagsPage 臂延迟）＋tests\StarMark.Tests\TagCloudReloadDeferralGateTests.cs（NEW・4 例）＋坑表 #1198（踩坑记录.md 档尾）＋报告 §七百八十八＋本节。
- 测试须知：**动 ItemsRepeater 挂的集合先问「这一拍它正在量/排吗」**（导航切换/主题应用/弹窗收尾都是重入窗口——修法是延迟到队列尾，⛔ catch 掉 E_FAIL 当修完）；**单例 VM＋每次导航新建的页＝动同一颗集合的入口比静态读码看到的多**（构造/OnNavigatedTo/主题切换/卡片操作/prune 确认流/数据变更广播一次点名包齐，⛔ 只包撞过的让雷搬家）；**集合改动挪进 try 是坏态止血不是根因修复**（防 IsLoading 永卡＋异常直冲全局拦截，两件配套做）；**测试工程不引用 StarMark.UI**（改 UI 生产码要单独 build UI 工程——全量 build 只编 tests 引用链）。
- 验证：build 0 警 0 错（tests 2m43s＋UI 1m09s）；定向 57/57 绿（wi37c-400-targeted.trx・TagCloudReloadDeferral 4＋TagChipDeferral＋TagCloudWrap＋EmptyHintWord 四族）；docgates 26/26（docgates_400.trx）；全量 8265/8265 绿＝新基线 8261＋4（wi37c-400.trx・5m47s）；census A18/B18 零差；count 337/337（marked 336/unmarked 1）。
- 下一刀候选：查 bug 循环续探（真机日志 ERROR 双例归因收口；后续＝WARN 级聚类〔卡顿告警系统性梳理〕・旧档 11/27 前 ERROR 扫面・真机 dump 目录清点）。

## 二百八十四、片401：查 bug 循环第五轮扫面收口——全信号源清点零新真 bug（docs-only）：62 档真机日志（starmark-20260915→20261205）ERROR 聚类（E 总 5030・修探针档名截断 bug 后 56 形）全定性五桶——①9 月测试宿主噪声（「源 bad 同步失败: boom」「源 slow 拉取超时」夹具形状・Temp 组件测试档读写・SettingsStore 无服务等＝dev 期跑测的测试宿主写进真机日志目录，9 月下旬 E 千级大户全属此桶，非生产 bug）；②已修历史形状（TagsPageViewModel E_FAIL 十连发〔含 starmark-20261014 六连发〕＝片400 同形已修；语言切换 ReapplyAll 两形状〔0x800F1000 Element already child・0x800710DD 窗已关设标题〕＝坑 #1170 逐颗兜底已修且 RefreshSelectionBox 方法已不存在；媒体会话 0x80070015＝坑 #1172 已降节流 INFO；starmark-20260919 0x8001010E 六十九发＝RunOnUiAsync 封送前旧版）；③设计性 ERROR（关其它 Everything 实例失败降级继续・GitHub 令牌过期提示・首启引导没弹下次再给）；④环境一次性（starmark-20261002 XamlParseException 两发＝dev 期坏构建・媒体读 OOM 一发）；⑤用户环境（桌面 .lnk 拒绝访问）。[卡顿] WARN 聚类＝全部落在组件恢复链（材质挂载/首装样式/显示窗口/首个组合帧提交）1.5~2.5 秒 UI 阻塞且「已阻塞/恢复」成对计数，阻塞期 CPU 多在 UI 线程自身＝渲染布局成本——Low 档让出/UI 队列分块等历史性能片已插桩分块，已知性能性状非新 bug。数据目录清点：dumps 空（0 尸体）；backups 断供自 10-19＝用户关了自动备份（近档巡查逐条 INFO「设置里已关闭，不会落盘」证实——调度器正常・开关关闭连目录都不扫的设计口径兑现）；Updater/readme-archive/clip/wbview2/everything/sdk 皆正常。
- 探针面：bin\WI37C\logscan_400b~h.py（聚类/验尸/卡顿/目录/备份取证五族・gitignored）——ERROR 聚类键＝TS/Nms/HEX/N/PATH/组件id 占位归一；教训＝探针把档名截成同前缀会让「每形几档」全不可信（logscan_400 的 109 形按截断档名归档失真，logscan_400b 修后 56 形才是真分布）。
- 测试须知：**ERROR 聚类分拣先修探针自身 bug 再信分布**（两类探针自坑：档名截断成同前缀・needle 前拼「] 」对不上消息段——异常文本在缩进续行上，单行匹配只见消息不见栈）；**近档定性必须回 HEAD 源码对形状**（坑 #1170/#1172 注释里直接引用日志档名与段位——历史修批的注释就是最好的形状账本）；**「没动静」先查开关再怀疑调度**（backups 断供 7 周第一嫌疑是调度坏，巡查日志一句话定性＝用户自己关的）。
- 验证：docs-only 无码改——docgates 26/26 绿（docgates_401.trx）；census A18/B18 零差；count 337/337（marked 336/unmarked 1）；全量基线 8265/8265 不动。
- 下一刀候选：循环收口待新信号——新版本跑起来后的增量日志（12/06 起）、或用户点名方向。

## 二百八十五、片402：内存优化专项——真机画像（近档 1101 起・跨 114 会话）钉死稳态大头＝WinUI3 成帧链的框架账单：组件首个组合帧均 262.5 WS/161.1 私有 → 点亮后 UI 让出均 426.8/323.8（+164.3/+162.7・114/114 会话全在＝结构性；单会话 203/107 → 342/242＝+139 WS・托管堆恒 3-7 MB・零日志＝应用侧无刀可下），三颗嫌疑人逐一排除（贴图 pins 目录不存在＝零贴图；缩略图 clip 仅 20 档 PNG・缩略图边帽 160px 全解码约 1MB；Everything 在独立子进程〔Everything.exe＋Everything.db 162MB〕——[内存] 里程碑量的是 Process.GetCurrentProcess() 主进程，子进程不进这本账）；修法＝一次性工作集修剪双挂点：启动收尾 90 秒静默期后一刀（ScheduleStartupWorkingSetTrim 一次性 Timer・幂等不叠刀）＋主窗隐藏到托盘一刀（OnAppWindowClosing 托盘分支・AppWindow.Hide() 之后先藏后刀），执行体注线（Core 出口 WorkingSetTrimmer・UI 宿主接 WindowInterop.EmptyWorkingSetForCurrentProcess＝K32EmptyWorkingSet P/Invoke・Core 零 Win32——ThreadCpuMsReader 同款注线模式），⛔ 周期修剪（软缺页抖动）——轮询回路与预算回收永不落这把刀；砍前后读数进 StarLog（[内存门禁] 工作集修剪行・NumberText.Fixed1）供下轮画像对账。
- 接线：src\StarMark.Core\Performance\MemoryReclaimer.cs（WorkingSetTrimmer 注线口＋TrimWorkingSetOnce〔Interlocked 重入卫兵・未接线说一次・失败不记账・NumberText.Fixed1 记砍前后读数〕＋ScheduleStartupWorkingSetTrim〔一次性 Timer・幂等〕＋LastWorkingSetTrimAt＋ctor 改 internal 供测试）＋src\StarMark.UI\Helpers\WindowInterop.cs（K32EmptyWorkingSet P/Invoke＋EmptyWorkingSetForCurrentProcess〔Process.GetCurrentProcess() 句柄〕）＋src\StarMark.UI\App.xaml.cs（门禁块接线 WorkingSetTrimmer＋启动 90 秒调度）＋src\StarMark.UI\MainWindow.xaml.cs（OnAppWindowClosing 托盘分支 AppWindow.Hide() 之后 TrimWorkingSetOnce）＋tests\StarMark.Tests\MemoryReclaimerWorkingSetTrimTests.cs（NEW・10 例）＋docs\待决策事项.md（MainWindow 构造指针 64→65——插 using 顶行・片224 先例）＋坑表 #1199（踩坑记录.md 档尾）＋报告 §七百八十九＋本节。
- 测试须知：**改源码插行先跑 census 族**（加一行 using 把 MainWindow 构造从 64 顶到 65＝活档指针落空——docgates 红 25/26 时先查 census 计数 19↔18，探针复刻判据再修指针〔片224 先例〕，⛔ 绕路改判据）；**日志/代码数字格式禁内插孔**（NumberFormatGate 管——走 NumberText.Fixed1/UpTo1）；**满载全量红一片先查机器余量**（full_402b 14 红＝SQLite Error 14＋ERROR_NO_SYSTEM_RESOURCES——内存压力下 testhost IO 失败，定向复跑绿即按坑 #1197 两步法定性瞬态，⛔ 当真回归修）；**测试工程不引用 StarMark.UI**（改 UI 生产码要单独 build UI 工程）；**EmptyWorkingSet 只降物理驻留不动 commit/托管堆**（效果看 [内存门禁] 修剪行的砍前后读数或任务管理器工作集列，⛔ 期待私有字节下降）。
- 验证：build 0 警 0 错（tests＋UI 两个工程）；新例 10/10 绿（trim_402a.trx）；docgates 26/26（docgates_402b.trx）；census A18/B18 零差；count 337/337（marked 336/unmarked 1）；定向 75/75 绿（retry402_14.trx）；全量 8275/8275 绿＝新基线 8265＋10（full_402c.trx）。
- 下一刀候选：内存优化续探——下轮真机画像对「工作集修剪」日志行读数（启动收尾与托盘隐藏两刀各砍多少）；候选向量＝Everything 子进程（Everything.db 162MB）・组件窗每颗约 98 MB 私有・wbview2 目录 72 MB；或用户点名方向。

## 二百八十六、片403：402 双挂点工作集修剪真机读数落袋（零码改）——启动收尾刀 251.5 → 3.6 MB（会话起约 93 秒如约落）・托盘隐藏刀 56.9 → 1.2 MB（WM_CLOSE 即落），两刀各一次时刻正确，机制闭环；片前量死 §285 下一刀候选三条向量：Everything 活进程 WS 仅 3.2 MB（162MB 是磁盘 db・file-backed 按需分页＝没肉）・wbview2 进程树全属 Windows Search（SearchHost）与电脑管家（StarMark 未在跑）・画板 WebView2 本就按需开合（关窗即拆浏览器树・无常态驻留）。

- 接线：无新接线——纯真机读数片；起的是重建后的 Debug x64 构建（旧 exe 12:31 早于源码终稿 12:55＝陈旧，先重建 UI 工程 1 分 47 秒 0 警 0 误再起）；读数正本 bin\WI37C（gitignored）。
- 测试须知：真机起窗用 Start-Process；触发托盘隐藏用优雅 taskkill（发 WM_CLOSE・用户 MinimizeToTray＝藏托盘非退出）；读数毕强退测量实例・原机器态不动；修剪行形状＝「[内存门禁] 工作集修剪（{reason}）：工作集 X → Y MB」，reason 两枚：「启动收尾」（90 秒一次性定时）与「主窗隐藏到托盘」。
- 验证：启动收尾刀 251.5 → 3.6 MB（会话起约 93 秒落）・托盘刀 56.9 → 1.2 MB（关闭即落）；docgates 26/26（docgates_403.trx）；零码改＝全量基线 8275/8275 不动。
- 下一刀候选：①修剪后回弹归因——启动刀后 80 秒 WS 从 3.6 回弹至 56.9 MB（软缺页回读），采样回读者（更新巡查/健康审计/release.watch 轮询）②托盘驻留长时段 WS 基线采样定回弹终值③回弹若无肉可吃，转画板（WebView2）按需开合生命周期护栏测试；或用户点名方向。

## 二百八十七、片404：托盘驻留回弹基线钉死（零码改）——402 双刀后终值 ≈119-139 MB WS／127-141 MB 私有（10 分钟 12 采样：2 分钟回弹到位后横盘・尾段无刀自降 131→119），回弹读者＝错峰启动巡逻套件（更新检查～20s・健康审计～30s・release.watch～3.5min・readme.archive～6.5min）＋剪贴板监听＝功能回读非泄漏，对照无刀时代让出后 340+ WS 永驻＝净省 200+ MB 物理驻留；应用侧托盘驻留再无刀可下，内存优化弧线见平台。

- 接线：无新接线——纯采样片；与 403 同 exe（重建后 Debug x64）再起一实例量毕强退（原机器态不动）；读数正本 bin\WI37C（gitignored）。
- 测试须知：托盘驻留采样用 Get-Process 三列（WorkingSet64/PrivateMemorySize64/HandleCount）每 30-60s 一点、窗 ≥10 分钟才能见横盘与自降段；EmptyWorkingSet 只降物理驻留不动 commit（本片 t=0 私有 124.6 高于 WS 94.1 实锤）；回弹＝巡逻套件软缺页回读非泄漏，⛔ 见回弹就立「泄漏」案。
- 验证：启动刀 228.3→1.6（会话起约 91 秒）・托盘刀 48.1→1.3（WM_CLOSE 即落）；docgates 26/26（docgates_404.trx）；零码改＝全量基线 8275/8275 不动。
- 下一刀候选：内存弧线见平台后余下＝画板（WebView2）按需开合生命周期护栏测试（质量加固非减内存）；或用户点名方向。

## 二百八十八、片405：画板 WebView2 生命周期护栏上线（零码改）——按需开合四条边界从 BoardWindow／BoardsWindows 的类注释升进测试（NEW BoardWebView2LifecycleGateTests 6 例），内存优化弧线（片401-405）全收。

- 接线：NEW tests\StarMark.Tests\BoardWebView2LifecycleGateTests.cs（6 例・全走 SourceGate 扫源码）：①引擎挂点唯一（EnsureCoreWebView2Async 全 src\StarMark.UI 抹注释后只 BoardWindow.cs 一处・CreateWithOptionsAsync 同档唯一）②userDataFolder 改道钉死（wbview2 常量全档唯一・OpenAsync 只从 LocalApplicationData 拼它）③关窗即散四件套（BoardsWindows.Remove／Locale.Changed 摘除／_linkNoticeTimer 停／_web.Close）＋构造对子（NewWeb・Closed 挂・名册 Add）④起窗唯一主人（new BoardWindow() 全 UI 树只 BoardsWindows.cs 两处：续上／新起各一）⑤拆窗不重建（OnProcessFailed 先 _tearingDown・_recovering・重建上限三守卫；= NewWeb() 只构造与 RecoverByRecreatingWeb 两处）⑥订阅先摘再挂（OpenAsync 七事件 −= 先于 +=；OnClosed 摘回三颗）。
- 测试须知：护栏全走 SourceGate（ReadRepoUnder/Code/MethodBody/Count）——测试工程不引用 StarMark.UI 的既定口径；改 BoardWindow／BoardsWindows 结构（改名・搬方法・改订阅形状）会红，红＝守门要先跟上，⛔ 为过门改松判据。
- 验证：build 0 警 0 错（tests 工程）；定向 6/6 绿（boardlife_405a.trx）；docgates 26/26（docgates_405.trx）；全量 8281/8281 绿＝新基线 8275＋6（full_405.trx）。
- 下一刀候选：内存优化弧线全收（片401 归因→片402 双挂点→片403 真机读数→片404 回弹基线→片405 生命周期护栏）；候选＝用户点名方向。

## 二百八十九、片406：修「提权 Everything 僵尸」三面说实话——侧诊断抓到自带 Everything 以管理员常驻两个月（提权宿主 spawn 继承提权・非提权会话读不到其 MainModule → 收走「宁漏勿误」跳过支不计数 → 十几次退出日志低报「已停=0 · 未停=0」＝坏账隐形；CloseOtherEverything 每会话 ERROR「关闭其它 Everything 实例失败（可能无权限，降级继续）」＝同一颗实例第二张脸）；修法三面＝①收走侧 StopOwnedEverything「path is null」分家计数 unverifiable＋日志三字段「已停={stopped} · 未停={missed} · 验不了正身跳过={unverifiable}」②产生侧 EnsureOwnedRunningAsync 拉起前提权自检 WARN（「将继承提权」）③附着侧轮询后 spawned.HasExited 而 IPC 窗口仍在 WARN（附着在一只读不到正身的既有实例）；IsElevated 自 UI 下沉 NEW HostPrivilege.cs（OpenProcessToken＋TokenElevation 单实现位・UI 的 Privilege.cs 只转发・护栏钉 OpenProcessToken 全仓恰一）；warn 不拦——拦了提权会话没本地搜索，真 de-elevation 判为过度工程。

- 接线：src\StarMark.Integrations\HostPrivilege.cs（NEW・提权自检单实现）＋src\StarMark.UI\Helpers\Privilege.cs（IsElevated 改转发 StarMark.Integrations.HostPrivilege.IsElevated()・P/Invoke 全迁走・UI 5 处闸门调用点不动）＋src\StarMark.Integrations\Everything\EverythingQueryQueue.cs（收走分家计数＋产生侧/附着侧两 WARN 三处）＋tests\StarMark.Tests\EverythingElevationHonestyGateTests.cs（NEW・6 例：收走三字段分家计数／产生侧 WARN 先于 spawn／附着侧 WARN／OpenProcessToken 全仓恰一／UI 只转发／单实现位本体）＋坑表 #1200（踩坑记录.md 档尾）＋报告 §七百九十三＋本节。
- 测试须知：**「宁漏勿误」的跳过支必须有自己的计数**（停了/没停/验不了正身三臂互斥，第三臂不计数＝坏账隐形——日志读起来「什么都没发生」实为「发生了我管不了」）；**提权是继承的**（宿主提权跑一次，spawn 的 Everything 提权常驻，之后所有非提权会话都收不走——非提权读提权进程 MainModule 抛 Win32Exception 是 Windows 设计非 bug）；**日志三字段整数内插合法**（已停={stopped} 整数内插不过 NumberFormatGate——Fixed1/UpTo1 只管小数孔）；**真机退出验证先读用户设置**（坑 #1196 三件套：备份在先→flip_406.py 翻 MinimizeToTray=false 走真退出臂→finally 原字节还原・fc 比对）；**改 UI 生产码须单独 build UI 工程**（测试工程不引用 StarMark.UI——本片 Privilege.cs 改后 UI 工程 1m03s 单独重建）。
- 验证：build 0 警告 0 错（tests 46.87s＋UI 1m03.38s）；定向 6/6 绿（elevated_406a.trx）；全量 8287/8287 绿＝新基线 8281＋6（full_406.trx・7m28s）；真机端到端全链——清片403 遗留孤儿 Everything（pid 32284・taskkill /F 硬退绕过收走链实证）→设置备份＋翻 false→起 Debug（pid 13432）→拉起自带 Everything pid 33388（非提权・自带路径）→C′ 快照（自带实例接管=True）→优雅 taskkill→Everything 被收走（CLEAN）→日志三字段首次真机落账「已停=1 · 未停=0 · 验不了正身跳过=0」（16:09:55）・产生/附着两 WARN 正确缺席→设置还原逐字节等（68790=68790）→终态无 StarMark・无 Everything。
- 下一刀候选：用户点名方向；下次起 StarMark 拉起的是非提权 Everything・退出正常收走，若 StarMark 哪天提权跑（如 --resolve-ghost 维护路），日志会先说破「将继承提权」。

## 二百九十、片407：快捷键设置页重构「分节平铺」（方案 A・用户三选一拍板）——双层折叠拆掉：顶栏说明卡横贯全宽，六固定分类各成节卡直接铺行（ColumnFlowPanel 双栏流），命令面板直达自立一类不再寄居「主界面」，组件种类收「桌面组件」父卡折叠 Expander；真机读数＝七节头齐・双栏生效・20 颗组件 Expander 全带名字（组件实 20 类・非设计期估的 12）＋每颗带「（N 项已绑定）」计数头

- 接线：src\StarMark.Core\Hotkeys\HotkeyActions.cs（新 Category.Palette：CategoryOf 拆 PaletteToggle/IsPaletteRunAction→Palette・BuildCategoryOrder 插 Main 后・CategoryTitleKey 加 case）＋src\StarMark.Abstractions\I18n\UiStrings.cs（hotkey.cat.palette＋hotkey.cat.widgetKinds 新键三语・删 settings.hotkeys.mapTitle 表行〔随用法走・⛔ 死键〕・canvas/layout 改词「画布」「布局切换」〔题目撞车改词・键名不动〕）＋src\StarMark.UI\Views\SettingsPage.xaml（TabHotkeys 重构：StackPanel 根・顶栏说明卡横贯全宽＋ColumnFlowPanel 分节区・六节卡 ItemsRepeater x:Name=HotkeySection{Main,Palette,Widgets,Screen,Canvas,Layout}・「桌面组件」父卡 HotkeyWidgetKinds・HotkeySectionLayoutCard 命名 Border）＋src\StarMark.UI\Views\SettingsPage.Hotkeys.cs（BuildHotkeyRows 渲染段重写：六节卡 ItemsSource 复位＋byCat 递行＋布局卡空则 Collapsed・widget 前缀走 BuildCategoryExpander 进 HotkeyWidgetKinds）＋src\StarMark.UI\Helpers\ExpanderTitleName.cs（现读改口 37 颗）。
- 测试须知：护栏兼容三不动——BuildCategoryExpander 原样保留只服务组件种类（ExpanderNameKeyGateTests 的 MethodBody 锚不变）；.TitleNamed( 全仓计数 2 host 不变；BuildHotkeyRows 签名/钉行全保留。CS8602 教训：非空 x:Name 字段一旦被 is not null 问过，分支汇合后空态降 maybe-null——外层守卫须同时点名两颗字段。题目唯一那把尺（SettingsTaxonomyGateTests 的 NoCardTitleIsDuplicated）跨页同名卡也咬——节头词撞别页卡题按尺改词、⛔ 弱化 gate。真机组件实 20 类非设计期估的 12——注释/docs 口径一律按 20 记；快捷键页 4 颗搜索 ComboBox 带 ExpandCollapsePattern，Expander 计数时须排除。
- 验证：build 0 警告 0 错（tests＋UI 双工程）；定向 342/342 绿（hotkeys_407a.trx）；题目闸门 8/8 绿（taxonomy_407.trx）；全量 8292/8292 绿＝基线 8287＋5（full_407b.trx・6m32s）；真机 probe_407.ps1 端到端全绿（uia_407.txt 283 元素正本・shot_407.png 多模态交叉验证无布局异常）；WM_CLOSE 干净退（收走自带 Everything 已停=1・日志退出链完整）＋settings 备份回写 68790 字节对账 PASS。
- 下一刀候选：片408 同步计数（用户点名「star 同步的问题也要记得修」）——UpsertAsync「新增/更新」分家计数＋top.syncDone 报分家数（候选调查已就：IItemRepository 的 UpsertAsync 接口与 Data 层实现・SyncCoordinator 与 StarExchangeService 两个调用点・UiStrings 的 top.syncDone 汇总句）。

## 二百九十一、片408：top.syncDone 分家计数——UpsertAsync「新增/更新」分家回执＋汇总句四槽（片407 用户点名「star 同步的问题也要记得修」）；全量重拉的源每轮把整库再写一遍，旧句「同步完成: {0} 条」念着像每轮新增 N 条——分家后「同步完成: 新增 3 · 更新 2997 · 共 3000 条 · 340ms」才是真话；判据零新 SQL＝UpsertOne 开头那颗 (source, source_id) 存在性读（读到行＝更新臂・没读到＝新增臂），「更新」判「库里已有」不判「内容变了」

- 接线：src\StarMark.Abstractions\IItemRepository.cs（NEW record UpsertResult(Inserted, Updated)＋Total〔接口同档 SearchResult 旁〕・接口签名 Task→Task<UpsertResult>＋doc 改口）＋src\StarMark.Data\ItemRepository.cs（UpsertOne 返回 Task<bool>＝既有行判据・existed 标记・RecordItemAsync/RecordItemsAsync 语句式调用零改动）＋src\StarMark.Data\ItemRepository.Items.cs（UpsertAsync 分家累加返 UpsertResult・空批返 (0,0)）＋src\StarMark.Core\Sync\SyncCoordinator.cs（totalInserted/totalUpdated 跨源累加・SyncSummary 新 TotalInserted/TotalUpdated〔init〕＋TotalUpserted〔=> 两颗之和〕・Message() 第三链四槽 top.syncDone）＋src\StarMark.Abstractions\I18n\UiStrings.cs（top.syncDone 四槽三语「同步完成: 新增 {0} · 更新 {1} · 共 {2} 条 · {3}ms」）＋tests\StarMark.Tests\ItemRepositoryTests.cs（新 5 例：首同步全新增／复拉全更新／混批／空批／同批重复键）＋SyncCoordinatorTests.cs（新 1 例 SyncAll_SplitCounts_FlowIntoSummary）＋I18nWiringGateTests.cs（top.syncDone 锚改四槽）＋LivingSourcePointerGateTests.cs（UpsertOne 锚平移 Task<bool>）＋docs\待决策事项.md（L1042/L1968 两处活档锚同平移）＋报告 §七百九十五。
- 测试须知：**改公开签名先想 LivingSourcePointer**（RewrittenAnchors 65 颗锚要求「源档＋活档」两头 verbatim——UpsertOne 签名一动三处平移：gate 登记处＋待决策事项两处念处；全量首跑就红＝机制本职，平移后 13/13）；**Task→Task<T> 签名改动爆炸半径极小**（测试里 200+ 处语句式 await 调用零改动——返回值可丢弃；真用返回值的只有 SyncCoordinator 一处，且 `var upsert = await _repository.UpsertAsync(syncable, ct);` 仍含 SyncCheckpointOrderGateTests 的字面锚「await _repository.UpsertAsync(syncable, ct)」——顺序 gate 不用动）；**同批重复业务键第二条计「更新」**（它改的确实是第一条刚落的行——UpsertResult.Total 的 doc 口径）；**syncPartial/syncDoneTruncated 两链维持 TotalPulled**（用户拍板：失败/未拉全链的主读数是故障本身，分家数留给 happy path）；「共」＝TotalUpserted（新增＋更新），与 TotalPulled 只在防御性 local 过滤命中时相差（正常来源不产出 local 条目，实际恒等）。
- 验证：build 0 警告 0 错（tests＋UI 双工程）；定向 296/296 绿（split_408a.trx）；全量首跑 8297/8298 红 1（LivingSourcePointer 逮 UpsertOne 签名变更）→锚平移三处→pointer_408b 13/13 绿；全量 8298/8298 绿＝新基线 8292＋6（full_408b.trx・6m44s）。
- 下一刀候选：用户点名方向；三调用方中 StarExchangeService（fresh 全新增）与 BackupRepository.ImportItemsAsync（还原路径）两处语句式调用不需分家读数——若日后导入面要报「新增几条」，回执现成。

## 二百九十二、发版 v1.0.9——抬号＋发布说明＋打包四颗＋GitHub Release 公开：118 提交一版发齐（主线＝「从收 star 到研究 star」・P-308 谱系片294～408 全收）

- 发版链（先例＝片293・v1.0.8）：①抬号＝Directory.Build.props 1.0.8→1.0.9＋发布说明 docs/发布说明/v1.0.9.md（照 v1.0.8 模板・16 条主角＋7 条已知边界）＝commit e1bc735；②验证＝build 0/0（tests＋UI 双工程）・发版闸门 38/38（release-gates-409.trx）・docgates 26/26（docgates-409.trx）・全量基线 8298/8298 维持（产品码自 6d1b931 起零改动）；③tag v1.0.9＋push main＋tag（38cf849..e1bc735・远端验讫 main＝tag＝e1bc735）；④打包四颗＝zip 83,527,761＋update-manifest.json 103,459（555 颗文件・v1.0.8 时 552）＋sig 72（ECDSA-P256-SHA256）＋setup 59,666,143（sha256 bd48069ef0910a7e37341e6a253d360e78dd2052bd28bba217bb5eaa0aef15ff）；⑤发布＝publish-release.ps1 -Tag v1.0.9（草稿→上传→读回对账→公开）＝https://github.com/AH23333/StarMarkDesktop/releases/tag/v1.0.9——装着的程序下一发检查即可见・更新装完自动弹更新说明卡。
- 主角清单：star 巡检（死链/改名/归档/留作纪念）・自动标签（启发式＋AI 语义）・AI 摘要与 README 问答・研究队列・变化提醒・活跃度画像・习惯统计・issue/PR/gist/discussion 收藏・摘抄关联・离线快照资料馆・对比研究/生命周期/版本笔记・卫生体检・交换格式导入导出・清单导出・每周 digest・命令面板・内存优化 200+MB・GitHub API 限额治理・同步回执分家。
- 三账落账：账本 P-337 块尾〔片409 补记〕v1.0.9 已发（账本最尾块＝发版时点最后收口的 P 块・片293 先例同形・零顶漂）＋报告 §七百九十六＋本节。
- 下一刀候选：用户点名方向。

## 二百九十三、片411：vrp 病理扫描全链跑通（findings 3,466 条判读・真问题 1 条修结）＋宣传页 docs/index.html＋.gitignore 补 .vrp/——commit 8e6f483 已推

- vrp 分步链（vrp run 12-worker 并行索引崩 0xC0000005 后改单独跑）：index（30,749 节点・db 落 D:\cbm-cache\StarMarkDesktop.db）→ etl 144.9 s（facts.db 139,747,128 B 落 .vrp/）→ xcheck（code-atlas 索引不新鲜跳过＝非必需）→ s2（六引擎）→ findings 3,466（dead-code 1,486・similar_to 1,199・token-clone 767・security 6・debug-print 5・swallowed-error 2・unused-variable 1）；findings JSON 正本＝bin\WI37C\vrp-findings.json（3.7 MB）＋各步日志 vrp-{index,etl,xcheck,s2,findings}.log。
- 判读结论：vulture 1,486 候选抽验 6 条生产码全误报（不跟踪扩展方法语法/多态/跨工程调用——BeginImmediate 38 处调用・TrendingFetcher 构造函数〔DI〕・CaptureLocalItemsAsync〔快照主路〕・FindLayout〔WidgetManager 三分部〕）；克隆类 1,966 条＝ItemRepository 分部类 CRUD 样板同构＝重构候选非 bug（动则单独立项）；security 6＝subprocess 列表形式无 shell 误报；debug-print/swallowed-error＝脚本正常输出/容错解析；真问题 1＝stage-assets.py 死变量 staged（零引用）已删（py_compile 过）。
- 宣传页＋.vrp ignore＝commit 8e6f483（远端验讫）；GitHub Pages 挂载＝Settings → Pages → Deploy from a branch → main /docs → Save，生效后 https://ah23333.github.io/StarMarkDesktop/（页面零 JS 依赖・图标走相对路径 images/icon-256.png）。
- 坑：PS 5.1 Start-Process -ArgumentList 不给含空格参数自动加引号——含空格 repo 路径须在 ArgumentList 元素内嵌引号（vrp index 两死于 unrecognized arguments 复现）。
- 下一刀候选：用户点名方向；ItemRepository 样板重构需单独立项（8,298 基线在手）。

## 二百九十四、片412：宣传页 v4 高级化（用户两轮反馈：AI 味太重→要有大厂产品感）＋高清全屏截图（用户离开电脑时授权起窗截屏）——本地 commit 待用户亲验后授权 push

- 页面设计令牌（docs/index.html v4・37,784B）：近黑 #08090a 三层背景（bg-raise #0f1011・hover #131416）＋琥珀金 #f2b53d 单强调色＋绿 #4ade80（发布徽章脉冲点）＋紫微光（hero 左上 5% 点缀）；系统字体栈（Segoe UI/PingFang/雅黑）＋ui-monospace 小节眉；动效白名单＝scroll reveal 一次性淡入（IntersectionObserver・threshold .1・600ms cubic-bezier(.16,1,.3,1)）＋nav 滚动毛玻璃化＋卡片 hover 上浮 2px／鼠标位微光——打字机/marquee/星空/3D tilt/数字滚动全删（用户判「AI 味」源头）；prefers-reduced-motion 全降级；胶片噪点 2.2%（SVG feTurbulence data URI・fixed 全页叠加）。
- 页面结构：nav（毛玻璃滚动态）→hero（脉冲徽章 v1.0.9＋渐变 H1「所有收藏，一搜即达。」＋白底黑字 CTA＋mono 元信息行＋截图窗口底部渐隐收尾）→数据源五徽标（GitHub Stars/书签/本地文件/剪贴板/RSS）→Bento 六格（统一搜索大卡含静态结果 mock＋金色选中指示条／快捷键 kbd 列表／桌面组件 2×2 迷你卡／收藏中心／剪贴板历史／本地优先）→工作流三步（01 随手唤出/02 输入即搜/03 回车直达・金色 mono 序号＋hairline 顶边）→stats 四数（19/5+/8,300+/100%・tabular-nums）→隐私两栏（check-list＋mono 路径块「网络请求 → (none)」）→FAQ 五条 details 折叠→巨型星标水印 CTA 收尾（720px 淡金 4.5%）→footer（Built with .NET 10·WinUI 3·SQLite FTS5 行）。
- 截图器械（bin\WI37C\probe_hero.ps1・复用 #1201 前台技法）：SetProcessDPIAware() 前置→settings 备份＋flip MinimizeToTray=false（干净退）→起 Debug exe→UIA 导航（SettingsButton→TabHotkeys）→SW_MAXIMIZE 全屏→Force-Foreground（AttachThreadInput＋GetForegroundWindow 回执）→CopyFromScreen→taskkill WM_CLOSE 干净退（EXIT CLEAN・自带 Everything 随主进程收走）→settings 还原字节对账；**裁剪**：最大化窗口 rect 每边超屏 8px（1936×1216）→按工作区裁 (8,8)→1920×1200 纯净图（本机任务栏自动隐藏・工作区=整屏）→多模态五项验收（设置页＋快捷键页签选中・无窗口外内容・无黑边・内容清晰・无隐私数据）全过→替换 docs/images/screenshot-settings.png（82,562B）。
- 验收链：页面静态三连（node --check 内联 JS・18 类标签配平・严格 UTF-8 校验无 BOM）；截图多模态五项；docgates 26/26（docgates-412.trx）。
- AutoGLM 浏览器渲染验证额度耗尽（No credits left）未走通——autoglm CLI 按 GBK 打印 UTF-8 tab 标题乱码系显示伪影非页面问题（meta charset 前 1024B＋全文件严格 UTF-8 双证）；额度恢复后可跑 verify：打开 file:///D:/Visual%20Studio%20Code/Something/StarMarkDesktop/docs/index.html 截图比对。
- 坑：#1202（全屏截图三件套——SW_MAXIMIZE 窗口 rect 每边超屏 8px 须按工作区裁・自动隐藏任务栏时工作区=整屏・SetProcessDPIAware 须前置防缩放屏降采样）。
- 下一刀候选：用户回电脑亲验 v4＋新截图（Ctrl+F5 强刷 docs/index.html）→满意则授权 push（本地 commit 已就）收口；不满意单点继续调（色板/字号/区块顺序均可单点改）。

## 二百九十五、片413：宣传页素材扩容（用户问「你只会这一张图吗」）——10 张轮拍隐私准入 3 张入画＋页面 v5 画廊区——本地 commit 待用户亲验后授权 push

- 拍摄器械（bin\WI37C\probe_gallery.ps1）：probe_hero 同骨架（DPI aware＋备份 flip MinimizeToTray＋最大化＋前台抢夺）＋八 tab SelectionItemPattern.Select 轮拍（每 tab 2.4s 渲染稳定）＋Ctrl+K keybd_event(0x11+0x4B) 开命令面板＋UIA ValuePattern 往 PaletteInput 写「设」拍过滤态＋Esc(0x1B) 关；10 张全 1920×1200（shot_g_{general,guide,ai,widgets,extend,data,health,hotkeys,palette,palette_filtered}.png）；EXIT CLEAN＋settings 68,794B 对账 PASS。
- 隐私准入裁决（多模态逐张＋「真实用户数据⛔」口径）：hotkeys ✓（既有・screenshot-settings.png）・widgets ✓（通用组件名＋开关/滑块/下拉配置）・palette ✓（全应用命令列表：文件夹/标签/动态/研究队列/隐藏/快照/剪贴板/热榜）・general ✗（GitHub Token 掩码字段＋用户名）・extend ✗（用户 RSS 订阅：IT之家/arXiv）・guide/ai/data/health 未入画（账号/路径风险面）。
- palette 裁剪定界（像素级）：亮像素扫描 x∈[730,1190]——hint 行「↑↓ 选择 · Enter 执行 · Esc 关闭」y=406-419・背景内容 y≥437→面板底 y≈427→裁 (720,72) 480×356（hint 在画・背景不在画）；两次试裁（430 带背景「开启」按钮/378 带背景条）后定界；面板浮层 Margin 0,72・宽 480 居中＝x=720（MainWindow.xaml PaletteOverlay L337-358）。
- 页面 v5：features/workflow 之间画廊区——「Gallery · 界面一览」eyebrow＋「每一屏，都为效率而生。」＋不对称双列 grid 3fr/2fr（widgets 全屏图 .gwin 窗口 mock〔复用 window-bar/dots〕：palette 裁剪图 .gpal 深底卡 bg#202020 贴面板原生色防四角露馅）＋figcaption 图注＋hover 上浮＋860px 单列。
- 素材在盘：docs/images/{icon-256,screenshot-settings(82,562B),screenshot-widgets(93,630B),screenshot-palette(7,177B)}.png；静态三连（JS/19 类标签配平含 figure・figcaption/UTF-8 40,171B）＋四图引用在盘全过；docgates 26/26（docgates-413.trx）。
- 坑：#1203（改环境脚本必须 finally 还原——probe_gallery 首跑 CopyFromScreen 4 参重载不存在崩在首截图，settings flipped＋进程 33376 残留，手工 taskkill＋备份回写救回；老教训「还原写在最前面」同源复现）。
- 下一刀候选：用户亲验 v5 画廊（Ctrl+F5 强刷）→满意授权 push（含 298c7e6＋片413 commit）收口；guide/ai/data/health 四 tab 素材在 bin\WI37C 备着，若需再入画须先过隐私验收。

## 二百九十六、片414：宣传页画廊区升级 v6 轮播（用户「多点图轮换展示＋要设计感」）——素材验收收官干净池 4 张＋Raycast 式轮播（crossfade＋分段切换器＋计数器＋自动轮换＋接管即停＋reduced-motion 降级）＋palette 特写卡 sticky——本地 commit 待用户亲验后授权 push

- 素材验收收官（多模态逐张＋隐私口径）：guide ✓（纯使用说明文档）；ai ✗（API key 掩码旁真实请求记录列表＝使用痕迹）；data ✗（备份列表＋`C:\Users\...` 本地路径）；health ✗（诊断含数据库路径＋收藏健康度真实话题标签云＋月度 star 热力墙）。probe_gallery 10 张全验毕，干净池 4 张：hotkeys/widgets/guide（1920×1200）＋palette 裁剪（480×356）。
- 页面 v6 画廊区（docs/index.html 44,590B）：gallery-grid 1.9fr/1fr——左 Raycast 式大窗口轮播（.g-stage aspect-ratio 16/10 叠层 crossfade・slide 全 absolute＋opacity/visibility 切换〔visibility 延迟 .45s 防隐藏图吃指针/焦点〕・分段切换器 role=tablist/tab＋aria-selected・mono 计数 01/03・窗口标题随图切〔data-title〕・caption 随图切〔data-cap〕・6s 自动轮换・pointerenter/focusin 暂停＋pointerleave/focusout 恢复・tab 点击 gTaken=true 永久停自动〔用户接管优先〕・reduced-motion L449 全局 transition:none 直切＋startAuto 不启动）＋右 palette 特写卡（.gpal-wrap sticky top:24px・比例不同不硬塞轮播）；移动端 860px 单列＋sticky 转 static；轮播含 hotkeys 与 hero 同图＝hero 带 mask 渐隐当氛围装饰、画廊完整窗口框，两处形态不同。
- 素材：docs/images/screenshot-guide.png（100,482B）新增；五图引用在盘全验（settings/widgets/guide/palette/icon-256）。
- 验证：静态三连全过（node --check／20 类标签配平／UTF-8）。⛔ docgates 本轮未跑——用户省电指示「当前没电给你跑」，**来电后补跑 docgates-414**；三账插行/追加位置与片413 同构（该轮 26/26 绿，指针风险同构可控）。
- 下一刀候选：用户亲验 v6 轮播（Ctrl+F5）→满意授权 push（本地积压 298c7e6＋d9c2c25＋片414）收口；来电补 docgates-414。

## 二百九十七、片415：宣传页画廊 v7 发布会舞台化（用户「底部遮罩＋发布会效果而不是光靠截图」）——demo 主界面拍摄 10 张全绿后被判「透明材质透桌面」⛔全删＋已上线素材透出抽验干净＋页面改版（全宽舞台金色聚光 glow＋底部渐隐遮罩根治底部透出＋palette 特写镜头入轮播第 4 张）——本地 commit 待用户亲验后授权 push

- demo 拍摄链（跑成后弃用）：probe_main.ps1（diag_main_tree UIA 诊断修正——导航项＝ControlType.TabItem 非 ListItem・主题切换走标题栏 ThemeButton 一键・热榜开关 settings TrendingEnabled）——STARMARK_DB_PATH 重定向 demo_env（settings.json 跟 DB 目录走＝真档零接触・干净 settings：MinimizeToTray=false＋FirstRunGuideShown=true）→深色 6 张＋ThemeButton 切浅色验色 True＋浅色 3 张＝10 张 1920×1200・EXIT CLEAN。**用户两轮指出「透明效果会暴露底部信息」→判定⛔**：Mica/Acrylic＝桌面合成层采样（真实壁纸/任务栏/其他窗口），demo 环境只隔离应用数据隔离不了合成层——shot_m_* 10 张全删＋demo_env 回写档（settings 1861B＋widgets.json 迁移）清空；probe_main.ps1/diag_main.ps1 留 bin\WI37C 参考（gitignored）。
- 已上线素材透出抽验（用户新口径）：screenshot-widgets.png 底部 15%＋窗口背景多模态验讫——全应用自身 UI・无任务栏/壁纸/其他窗口透出 ✓（设置页卡片满铺型 Mica 露出少）。
- 页面 v7（docs/index.html 44,526B）：画廊全宽舞台化——carousel max-width 1080 居中＋金色聚光 glow（::before z-index:-1・radial-gradient rgba(242,181,61,.055)）＋窗口投影加深；**底部渐隐遮罩**＝.g-stage::after 12% 高 linear-gradient→var(--bg)（发布会渐隐・结构性兜底底部透出＝用户点名的遮罩）＋.no-fade 例外；palette 特写镜头入轮播第 4 张（.g-slide.contain object-fit:contain 深色舞台中央悬浮・JS goSlide 按 contain class 切 no-fade）；gpal-wrap/gpal/gcap 旧双列残留全清；4 tab（桌面组件/使用指南/快捷键/命令面板）＋mono 计数 01/04；860px 移动端残留清理。
- 验证：静态三连全过（node --check／20 类标签配平／UTF-8 44,526B）＋四图引用在盘。⛔ docgates 未跑（省电指示延续・来电补 docgates-414/415）；⛔ push（一事一授权・积压 298c7e6＋d9c2c25＋91c2932＋片415 待用户亲验）。
- 坑：#1204（透明材质截图＝桌面合成层泄漏面——demo 数据隔离≠画面隔离・用户说两次的事第一次就该停）。
- 下一刀候选：用户亲验 v7（Ctrl+F5 强刷 docs/index.html・建议无痕窗防缓存）→满意授权 push 收口；来电补 docgates。

## 二百九十八、片416：宣传页 v8「mockup 展示效果」（用户两连指引「类似 mockup 制作的效果」＋「带透明效果的主题也要用 mockup 效果，不是光靠截图」）——窗口 chrome Windows 化＋hero 悬浮 palette 卡层叠＋透明主题主界面纯 CSS mockup（亚克力 backdrop-filter 模糊自控渐变＝透明质感零截图零泄漏）——本地 commit 待用户亲验后授权 push

- mockup 三件套：①chrome 全 Windows 化（app-ico＋左标题＋右 ─/▢/✕ caption・✕ 悬停红 #c42b1c・删 macOS dots・hero/画廊/亚克力区统一）；②hero 悬浮命令面板卡（.hero-pal absolute＋.pal-card 三层投影＋perspective 倾斜＋hover 抬起＋Ctrl+K mono 角标・palette 从画廊第 4 slide 撤出归 hero〔画廊回 3 tab・gTotal 03・JS stage/no-fade 清理〕・860px 以下隐藏）；③画廊 .gwin 三层深投影＋hover 上浮。
- 透明主题 mockup 区（.acrylic・画廊与工作流之间）：.acrylic-stage 渐变舞台（金/紫/蓝/绿四 radial 光斑＝可控"壁纸"）＋.awin 亚克力窗（backdrop-filter blur(26px) saturate(1.5)・rgba(26,28,34,.55) 半透・inset 顶高光）——blur 实时作用在自控渐变上：透明质感可见、零桌面泄漏（#1204 透明 UI 截图禁令的代码化解法）；窗内 CSS 主界面＝anav 六项真实导航（active 金指示条）＋asearch（Alt Space kbd）＋aresults 四行统一结果（hl 选中＋GitHub/书签/文件/剪贴板四源叙事）；.awin role="img" aria-label 整窗语义化；860px anav 隐藏单列。
- 顺带修：.g-count 引用不存在的 --mono（token 只有 --font-mono）空变量 bug。
- 验证：静态三连全过（node --check／21 类标签配平／UTF-8 53,817B）＋五图在盘。⛔ docgates（省电延续・来电补 414/415/416）；⛔ push（积压 298c7e6＋d9c2c25＋91c2932＋2eeb82b＋片416）。
- 下一刀候选：用户亲验 v8（Ctrl+F5・无痕窗）——重点 hero 层叠构图与亚克力 mockup 质感；满意授权 push；来电补 docgates。

## 二百九十九、片417：真机崩溃修复（用户「调整组件布局时应用卡死后完全崩溃」→「你先查这个问题」）——coreclr AV 取证（事件日志＋WER minidump＋dotnet-dump 故障栈）＋根因＝AppWindow.MoveAndResize 同步重入派发 Changed 的封送风暴＋修法＝手势期「零订阅」摘挂（四手势路径＋协同 peer 同摘同挂＋缩放圆角显式直调）＋形状门 5 例——本地 commit 待用户真机复验后授权 push

- 取证链：事件日志 13:53:29 [.NET Runtime 1023]（coreclr 内部错误・exit 0x80131506）＋13:53:30 [1000] 0xc0000005 @ coreclr.dll（.NET 10.0.1426.52326・用户本地运行时）＋WER minidump 15.6MB（C:\Users\34697\AppData\Local\CrashDumps\StarMark.UI.exe.17532.dmp・故障线程 0x2C18＝UI 线程・**留档勿删**＝修复后复验参照）；dotnet-dump clrstack：DragBar_PointerMoved → AppWindow.MoveAndResize → WinUIEx WindowMessageMonitor.NewWindowProc 同步重入 → AppWindow.Changed → AppWindowChangedEventArgs.FromAbi → 新建 RCW → GC._AddMemoryPressure → AV；widgets.json 崩溃前 1 秒落盘（拖动收尾佐证）；minidump 无托管堆（verifyheap 0 objects）——堆损坏不可查、封送链即崩溃现场；崩溃版＝装机 v1.0.9.0（AppData\Local\Programs\StarMark）。
- 修法（坑 #1205 全文）：手势期「零订阅」——处理器内 early-return 挡不住（封送发生在进处理器之前），只有摘净订阅（CsWinRT 撤原生事件登记）才断 FromAbi/RCW/AddMemoryPressure 链；Suspend/ResumeAppWindowEventsForGesture 幂等成对（_appWindowEventsSuspended＋两订阅摘挂・try/catch 兜死窗）；DragBar/ResizeGrip 起手摘・松手挂（PointerCanceled 两路已路由 Released＝捕获丢失自动收尾）；协同 peer 招募即摘（BeginCoordinatedMove）/收场同挂（ClearCoordinatedMove 兜招募失败与正常收场两路・VisibleWindowsExcept 已过滤 IsDragBusy）；ResizeGrip_PointerMoved 在 MoveAndResize 后显式 ApplyRoundedWindow（圆角不再靠重入事件）。
- 验证：build 0 警告 0 错误（SDK 前置 %LOCALAPPDATA%\Microsoft\dotnet＝10.0.403・默认 9.0.317 报 NETSDK1045）＋NEW WidgetDragEventStormGateTests 5/5 绿＋相关 13 测试类回归 177/177 绿（ExitChain/GeometryPersist/Reclaim 等既有钉形不破）。⛔ docgates（省电指示延续・来电补 414/415/416/417）；⛔ push（一事一授权・积压 298c7e6＋d9c2c25＋91c2932＋2eeb82b＋a70186b＋片417）。
- 坑：#1205（AppWindow.Changed 同步重入封送风暴——高频 MoveAndResize 手势必须零订阅；WER minidump 无托管堆但线程栈足够定位封送链崩溃）。
- 下一刀候选：用户真机复验崩溃修复（新构建装机替换 v1.0.9.0 后重试拖动布局场景——修复在源码・装机版不更新不生效）→复验过回宣传页真实截图路线（用户已清桌面：图标关＋壁纸换→截图禁令解除・「窗口化截全屏」口径・v8 mockup 方向已被用户否决）；来电补 docgates。

## 三百、片418：装机版热修部署（用户「等一下，刚刚又崩了」→「你还是别截图了，我自己截」）——二次崩溃取证（14:54:11 装机 1.0.9.0 无修复・终结器线程 IObjectReference.Finalize→KERNELBASE AV：同风暴两副面孔，上次死在造尸的 coreclr、这次死在收尸的终结器）＋用户裁决热修：外科验证（e1bc735→HEAD src 仅崩溃修复两文件・全在 StarMark.UI 程序集）→Release 构建（1.0.9+e23c91d）→替换单颗装机 dll（原版备份）→冒烟启动 OK——用户自行截图

- 二次 dump 23896 留档（14:54:20・15.4MB・CrashDumps：故障线程 0x40f8 终结器＝GC.RunFinalizers→WinRT.IObjectReference.Finalize・KERNELBASE 0xc0000005 offset 0xc569a）；两次崩溃同一装机版 1.0.9.0（ProductVersion 1.0.9+e1bc735＝v1.0.9 发布 commit・无修复）——零订阅修复掐断造尸源头・两副面孔同治；若用户拖动再崩：新 dump＋终结器栈比对（仍 IObjectReference.Finalize 形状＝另有根源需二次修复）。
- 热修记录：装机 dll 现＝1.0.9+e23c91d（FileVersion 1.0.9.0 不变・哈希 628A4DD05983C9BC・Release 本地构建无 R2R——发布管线 R2R 解释 5.23MB vs 2.19MB・JIT 兜底功能等价・下次发版走管线自动还原）；原版备份 bin/WI37C/hotfix_backup/StarMark.UI.dll.bak（恢复＝拷回）；冒烟：进程活 25s＋主窗「StarMark」出现＋无新 dump＋强制关＝「关即藏托盘」正常行为非崩溃；Updater 无文件哈希校验——热修不破后续自动更新。
- 用户自行截图（口径「窗口化截全屏」・桌面已清：图标关＋壁纸换）；截图交回后换入宣传页真实截图路线（替换 v8 mockup 方向——hero/亚克力区改真图）。
- ⛔ push（一事一授权・积压 298c7e6＋d9c2c25＋91c2932＋2eeb82b＋a70186b＋e23c91d＋本片 docs）。⛔ docgates（省电指示延续・来电补 414/415/416/417/418）。

## 三百零一、片419：WinAppSDK 2.7.0 升级止血真机三连崩（用户裁决「升级 2.7.0＋完整验证」）——三崩终局定因＝XAML 原生 ReferenceTracker 生命周期缺陷族（microsoft-ui-xaml PR#12919「排队的删除照 free 还被引用的对象→终结器 Release 踩雷」Draft・未随任何版本出货＝崩2/崩3 签名；dotnet/runtime PR#115921 已在 .NET 10＝非病因；app 托管代码无罪・零订阅修复保留为真实压力修复）——升级＋全量 8301/8303（两红均 HEAD 既有）＋census 19→18 回平＋冒烟绿——装机版热修（多 DLL）待用户裁决

- 三崩谱系：崩1 13:53 coreclr/GC._AddMemoryPressure（片417 零订阅修复＋装机热修）→崩2 14:54 终结器 IObjectReference.Finalize→**崩3 15:16:23 装机热修后仍崩**（dump 24208・0xc000027b・符号化至 microsoft.ui.xaml.dll trackerobjectmanager.cpp:107）＝「修了还崩」逼出第三轮；GitHub 取证（WalkExternalTrackerObjects 六条）：dotnet/runtime PR#115921 非病因（已在 .NET 10 preview5+）→microsoft-ui-xaml PR#12919（2026-12-01 Draft・未出货・原话「its later Release (IObjectReference.Finalize) crashed」＝崩2 签名）＋PR#12970/#12964（XAML 团队 2026-12 集中修 ReferenceTracker 生命周期）＝框架层系统性病灶；三崩均与主题=Light 保存强相关（崩前 1s/9s）；app 零 GC.AddMemoryPressure 调用（grep 实证）。
- 升级落地：csproj WinAppSDK 2.4.0→2.7.0（2026-11-17 最新稳定・2.5+「Improved cleanup of unreachable native WinUI objects in .NET apps」对症・注释记谱系＋坑 #1206 号）；restore＋Debug build 0 警告 0 错误；输出 Microsoft.UI.Xaml.dll SHA256=0554F662E7ABFBF2472E3EAC4EAB296D15E9A6999EA11842378478E1665749E1＝2.7.0 包 win-x64 二进制全等（旧 2.3.6 不同）；NuGet 解析 microsoft.windowsappsdk.winui 2.7.0；WinUIEx 2.9.3/BuildTools 10.0.26100.4654 不动。
- 验证读数：全量 8303 项 8301 过 2 红（git stash 验证均 HEAD f3842e2 既有・与升级无关）：①LivingSourcePointer census 19↔18（片417 插行把待决策事项 P-123 清单#4 引的 DragResize.cs:186 顶成空行＝落空＋1→本批换锚 `_snapSpacing = (int)Math.Round(WidgetAppearance.SnapSpacing() * scale);`（现居 ：196）＋BannedPointers 38→39＋RewrittenAnchors 65→66＋定向 13/13 绿＋六类活档门 38/38 绿）；②BoardBridgeShapeGate EverySelfGivenCeilingCitesAReadingThatExists——bin/WI98 三份 readings 实测档不在盘上（bin 清理误伤・全仓无副本・⛔ 再生）＝出处核验红待用户裁决（重测生成新读数或另立口径）。冒烟 2.7.0 绿：12s 存活・pid=29468・36 行启动日志全程 INFO（Light 主题路径＝三崩同场景）・零新 dump・按 PID 强杀收尾。
- 取证链配套：WER HKCU LocalDumps\StarMark.UI.exe（DumpType=2 Full・%LOCALAPPDATA%\StarMark\dumps・留 5 份・未实测——配置晚于三崩）；Windows createdump 不认 DOTNET_DbgMiniDumpType（字符串不在 coreclr.dll/createdump.exe 里＝app 内设 env 方案在 Windows 不可靠）；三份旧 dump CrashDumps\StarMark.UI.exe.{17532,23896,24208}.dmp 留档勿删；symres.ps1＋tmp\symbols\ 符号化工具链在 bin\WI37C。
- 装机版现状：StarMark.UI.dll＝1.0.9+e23c91d（哈希前缀 628A4DD05983C9BC・原版备份 bin/WI37C/hotfix_backup/StarMark.UI.dll.bak）——**装机版仍跑 2.4.0 运行时**（本批升级只在仓里）；装机热修待用户裁决：多 DLL 替换（self-contained WinAppSDK 框架 DLL 全套＋StarMark.UI.dll・备份先行）；若 2.7.0 后仍崩＝等 microsoft-ui-xaml #12919 出货再升＋新 Full dump 比对。
- ⛔ push（一事一授权・积压 298c7e6＋d9c2c25＋91c2932＋2eeb82b＋a70186b＋e23c91d＋f3842e2＋本片）。⛔ docgates（省电指示延续・来电补 414/415/416/417/418/419）。

## 三百零二、片420：装机版热修部署 2.7.0（用户裁决「现在热修」）——self-contained 多 DLL 换装：照管线开关本地 publish 平铺 R2R 布局（csproj PublishReadyToRun=true〔Release〕＋RuntimeIdentifier=win-x64＋WindowsAppSDKSelfContained=true）→全树哈希比对（SWAP 322＋NEW 3＋LEFTOVER 1）→备份 322→换装→复验零差异→装机冒烟绿（进程内实证 Xaml 3.3.0.0＋WindowsAppRuntime 2.7 从装机目录加载）

- 布局口径：装机目录＝publish 平铺布局；RID 无关 build 输出直接比＝假清单（native 在 runtimes\ 子树＝NEW 假阳性；marshal.dll/dcompi.dll/DWriteCore.dll/DirectML.dll 等 WinAppSDK 原生 DLL 不带 Microsoft. 前缀＝命名空间正则会漏）——先 `dotnet publish -c Release -r win-x64` 再全树比。
- 换装读数：SWAP 322（WinAppSDK 2.4.0→2.7.0 全套＋app 层 5 颗 StarMark.dll＋pdb＋exe＋pri＋deps.json；WinRT.Runtime/Microsoft.Windows.SDK.NET/e_sqlite3 两版同货哈希全等不动）＋NEW 3（Microsoft.Asg.SemanticIndex.AiFabric.Compatibility.dll・Microsoft.Windows.AI.Search.Experimental.dll・workloads.cpg.json）＋LEFTOVER 1（starmark-tree.json 装机产物不碰）＋Updater\ 子目录全程不碰（自动更新器独立进程）；换装后全树复验零差异。
- 装机版现读：StarMark.UI.dll＝1.0.9+7ae8b6c（FileVersion 1.0.9.0・SHA256 B0E97C93B9A97480A15F58BA6195CB5706969BFB61ECF209054994E65206E90F・5124KB R2R）＋WinUI 3.3.0.0＋WindowsAppRuntime 2.7＝**装机版跑的就是 2.7.0 全套**；冒烟绿：12s 存活・会话行 pid=30508 build=2026-12-07 18:21・36 行启动日志全程 INFO（唯一 WARN＝既有热键 1409）・按 PID 收尾。
- 备份与恢复：换装前 322 颗现装机态备份在 bin/WI37C/hotfix_backup/wi420_2_7_0/（整树拷回＝恢复到 2.4.0 时代装机态）；片418 的单 dll 备份 bin/WI37C/hotfix_backup/StarMark.UI.dll.bak 仍在（v1.0.9 发布版原 dll）。
- 待办：BoardBridge 重测生成新读数（用户裁决「重测」——bin/WI98 三份实测档被清无法再生，重跑同口径基准产出新档换引用）；若装机版再崩＝WER Full dump 落 %LOCALAPPDATA%\StarMark\dumps（配置已就位待实测）＋等 microsoft-ui-xaml #12919 出货再升。
- ⛔ push（一事一授权・积压 298c7e6＋d9c2c25＋91c2932＋2eeb82b＋a70186b＋e23c91d＋f3842e2＋7ae8b6c＋本片）。⛔ docgates（省电指示延续・来电补 414/415/416/417/418/419/420）。

## 三百零三、片421：BoardBridge 重测生成新读数（用户裁决「重测生成新读数」）——重建 harness（bin/WI98/cap_421.py・六命令 cal/ladder/close8mib/idle/digest/clean・内置 CDP WebSocket 客户端免第三方依赖・WM_NULL 探针・尺自检 sha）真机重跑同口径基准→新读数五档落 bin/WI98（readings_421_{ladder_192619,8mib_close_192723,idle_toobig_192813,idle_passing_192905,digest_194754}.txt・全 BAD=0）→BoardPolicy.cs 两处 doc 引用换新档（SceneBytesCeilingBytes doc 块四份＋SceneTextDigestMaxChars doc 块一份・8 MiB 常数值⛔ 动）→EverySelfGivenCeilingCitesAReadingThatExists 回绿→Board* 族 1194/1194＋全量 8303/8303——历史读数（片58/59/61：15.1/45.4/86.7/273.6・182/305/631/1769・拒发 577 等）保留为叙事＋片421 复测注记；侦察漏网的第二颗 offender（SceneTextDigestMaxChars・WI99）一并补测换引用（坑 #1207）
- 现场卫生：测试板 13 颗（档 24 颗含 .bak）＋starmark.db items 行 13 行测后全清（FTS 随触发器自清・用户 7 颗真板完好）；harness 与五档读数正本在 bin/WI98（gitignored）。
- 装机版现状不变（片420）：1.0.9+7ae8b6c＋WinAppSDK 2.7.0 全套；装机再崩＝WER Full dump 落 %LOCALAPPDATA%\StarMark\dumps（配置已就位待实测）→bin/WI37C/symres.ps1 符号化→等 microsoft-ui-xaml #12919 出货再升；三份旧 dump 勿删。
- ⛔ push（一事一授权・积压 298c7e6＋d9c2c25＋91c2932＋2eeb82b＋a70186b＋e23c91d＋f3842e2＋7ae8b6c＋2729c57＋本片）。⛔ docgates（省电指示延续・来电补 414/415/416/417/418/419/420/421）。
- 补跑兑现（同日来电・push 同批）：docgates 六类宽口径 34/34 绿（trx docgates-421.trx・一次覆盖 414~421 补账）；垃圾清理 837.8 MB（bin/WI37C tmp＋.vrp＋shot_*/uia_407/vrp-*/commitmsg 中间产物＋__pycache__＋空 demo_env；器械 .ps1／读数留档／hotfix_backup 全保）；D:\cbm-cache＝跨项目活跃共享缓存（几十个库・持续写入）⛔ 误删。
- 自查续（12-08 用户令「继续自查」）：①docgates-421 首跑踩陈旧 DLL 陷阱（-p:Platform=x64 解析到 bin\x64\Debug 00:43 片413 时代构建——--no-build 静默用旧二进制＝漏片419 新 census 检查的假阴性；新鲜 bin\Debug〔19:41・含 39/66 全检查〕复跑 34/34 绿・trx 同名覆盖＝账内引用不变；坑 #1208）；②bin/WI 引用普查（src+tests 全扫）：78 条唯一引用 73 条遗失＝历次 bin 清理的系统性损伤面（WI99 非孤例・叙事级可留）；其中活约束级 1 颗待裁决：ClassifyRunner.cs:113 MaxBatchMaxTokens 地板 2400 引 bin/WI37C/probe_bailu_floor.py 已失（片421 类 offender・无门罩——补测/注记/立门三选待用户）；③三颗旧 dump（CrashDumps 15MB×3）已不在盘（该目录现仅 QQ/SearchHost 两颗非本仓 dump・⛔ 碰）——三崩根因读数已全录账本不受影响；④bench 垃圾再清 810.7 MB（陈旧 bench 目录 9 颗＋陈旧 bin\x64〔陷阱源头〕＋陈旧 Release；tests bin 只留新鲜 Debug）。

## 三百零四、片422：补测地板复测现役链路三重病变（用户裁决「补测」→「按原计划落账」）——重建 bin/WI37C 探针套件（9 件 .ps1＋3 份数据档・读 settings.json 解密 dpapi1 key・复刻 ClassifyPrompt 形状・key 只进内存与请求头）六轮 ~40 发真打 bailucode.com・bailu-2.8：触发词「WAL」钉死（K2 503 vs K3 200 vs K1 200＝限 CJK 语境・ASCII 免疫・bailu-2.7/bailu-auto 同病〔I2/I3/H5〕・app 真实形状 503 17/17・毒词首打 92s 慢败重复 0.75s 快拒＝疑似负缓存）＋CJK 指令崩塌（单条 CJK 写 6900 字长文 108s）＋帽语义失效（completion=帽报 stop／cap=16 回 200 token）＝地板 2400 现链不可复测→ClassifyRunner.cs 两处 doc 引用换 2026-12-08 复测注记（历史读数保留为旧链叙事・断言值零改动）→build 0/0＋AI 定向 1278/1278＋docgates 34/34——本地 commit 待授权 push（积压 192764a＋本片）
- 读数档（10 份留档 bin\WI37C）：readings_floor_422_{134417,134818}（梯子 5×503＋10×503）＋readings_health_422_134545＋readings_matrix_422_135307＋readings_isolate_422_135741＋readings_bisect_422_140132＋readings_threshold_422_140513（含 20 模型清单）＋readings_final_422_140837＋readings_confound_422_141256＋readings_word_422_141540；探针 9 件（probe_bailu_floor/health/matrix/isolate/bisect/threshold/final/confound/word_422.ps1）＋数据档 3 件（probe_items/benign/words_422.txt）——链路修复后 probe_bailu_floor.ps1 可原样重跑再校地板。
- 链路处置待用户裁决：举报 bailucode／切端点（旧链 bigmodel bailu-2.7-free 的 key 是否仍在未知）／等修复；2400 仍为唯一有效校准（旧链 2026-11-25/26）；装机版现状不变（1.0.9+7ae8b6c＋WinAppSDK 2.7.0 全套・再崩＝WER Full dump 落 %LOCALAPPDATA%\StarMark\dumps→symres.ps1→等 #12919）。
- 坑：#1209（PS 5.1 类型名缩写断裂＋GBK 铁律再踩）＋#1210（bailucode 内容级 503・负缓存计时・阈值二分内容混淆）。
- ⛔ push（一事一授权・积压 192764a＋本片）。

## 三百零五、片423：切链（用户裁决「试试免费api.txt 的」→dashscope/qwen-flash-2025-07-28）——免费候选三轮评测（桌面档五平台候选 ~30 发・读数三份留 bin\WI37C）＋切链三字段（switch_chain_423.ps1・备份 68795B 留 bin\WI37C\settings_backup_before_423.json・dpapi1 加密 blob 463・解密回环验证）＋新链健康复验（models 200 209ms・微型 chat 200 240ms）＋地板梯子五档复测（800-2400 全 200・stop・~1s・405/60 token・10/10 taglines・WAL 毒标题全过＝floor_2400_stop 新链 YES・整梯平坦＝800 即够答完）＋ClassifyRunner.cs 地板 doc 块切链复测注记（断言值零改动）＋桌面档 qianwen 节补 /models 全量 195 款（AutoGLM 无余额回退转储）→build 0/0＋AI 定向 1278/1278＋docgates 34/34——本地 commit 待授权 push
- 评测读数：readings_free_422_20261208_145613.txt（round1：sdu xplt 两款帽烧空/慢烧・bigmodel GLM-4.7 429〔code 1305〕＋GLM-4-Flash-250414 PASS 21.8s・dashscope qwen3-coder-flash PASS 777ms・ark base 被注释链接劫持误判 DEAD）＋readings_free2_422_20261208_150515.txt（round2 官方 base 硬编码：qwen-flash-2025-07-28 PASS 739ms・ark deepseek 单发 PASS 14.3s）＋readings_free3_422_20261208_150943.txt（round3 稳定性：qwen-flash 3/3 ~600-770ms・GLM-4-Flash 2/2 14-25s・ark deepseek 0/2 帽烧空淘汰）。
- 切链读数：settings_backup_before_423.json（68795B）→三字段替换（AiBaseUrl=https://dashscope.aliyuncs.com/compatible-mode/v1・AiModel=qwen-flash-2025-07-28・AiApiKey=dpapi1:〔117 字符 sk-ws- 临时令牌〕）→settings.json 68913B・解密回环 ok；健康复验 readings_health_422_20261208_151816.txt；地板梯子 readings_floor_422_20261208_151831.txt（probe_bailu_floor.ps1 原样重跑・旧链三重病变零复现）。
- ClassifyRunner.cs：MinBatchMaxTokens=2400 地板 doc 块加 2026-12-08 切链复测注记（引 readings_floor_422_20261208_151831.txt・断言值零改动）；片422 三重病变叙事保留为旧链（bailucode）叙事。
- 桌面档补清单（用户插单）：AutoGLM 浏览器代理爬权益页遇服务无余额（"No credits left. Please recharge."・零步零截图）——回退 probe_models_dump_423.ps1 全量拉 /models 195 款转储写进桌面档 qianwen 节（readings_models_423_20261208_153525.json・免费款以权益页为准）；AutoGLM 充值后可重爬补免费名单。
- 坑：#1211（清单档 URL 启发式劫持＋单发过门≠可用＋限流/帽烧空假死形态）。
- ⛔ push（一事一授权・本片）。下一刀候选：dashscope 临时令牌过期时间未知（过期＝整理/摘要报错须换令牌重加密・backup 可回滚）；AutoGLM 充值重爬权益页；装机版共用 settings.json 自动受益。

## 三百零六、片424：深层 bug 挖掘（用户令「继续优化内存/找深层bug」）——三路后台审计（事件订阅零泄漏/原生资源 7 候选/async 竞态 10 候选・候选逐个读码定真伪）＋实锤七修（六文件）：①WriteSearchTextAsync 重建臂补 topics 全量段（旧形状：加标签/改笔记/批量重设把 GitHub topics 第 11+ 颗从 FTS 静默抹掉・只能等下轮同步自愈）②LayeredCanvasWindow.Dispose 换序（DIB 还选在 DC 里 DeleteObject 拒删＝每关一次板漏 ~33MB〔4K〕逐份累积）③画布构造半途收尸（catch→Dispose→rethrow）④OpenBoardHost per-monitor catch 收半成品窗⑤GdiTextDrawer.Measure finally 补反选（量宽一抛漏一支 HFONT）⑥Everything SDK 半载就地卸载（Startup 失败/中途抛出两路）＋⑦剪贴板 PNG 编码流补 Dispose→build 0/0＋定向 238＋全量 8312/8312＋docgates 34/34（trx docgates-424.trx）——本地 commit 待授权 push
- topics 修法＝片392 P-336 摘抄先例复刻：WriteSearchTextAsync 内自读 type/extra_json（与摘抄同一条命令・items 主键一趟・批量路径零额外往返），type='githubstar' 才拼 topics（GitHubStarExtra.TryReadJson・坏 JSON 静默 null 不抛），拼接序对齐 UpsertOne（tags 之后・摘抄之前）；三条重建入口各补一颗回归（TopicIndexTests：SetNoteAsync 单行重建/AddTagAsync/SetItemTagsAsync 批量直调——正是「改成参数就有调用方漏传」那条入口单独钉）。
- 原生修的门＝NEW NativeDisposalGateTests 6 颗（Dispose 换序 IndexOf 序断言/构造收尸/Host catch 收半成品窗/Measure 反选对数 3/Everything 半载卸载 ×2/编码流 using）——P/Invoke 释放序行为面不可单测（GDI 句柄计数进程级・并行测试搅浑），按接线守门族（CaptureReasonGate 等）口径做源码形状断言。
- 登记未修（按严重度排・下片候选）：Everything CSV 日期解析 culture 敏感＋失败静默回落「现在」（数据错乱・EverythingInterop.cs:448/:467・EverythingCsvParseTests 可测）→AutoClassifyStarsAsync 异常可逃 async void（AiUsageRepository 读路径抛＝每次同步后 star 自动分类整腿静默中止・App.xaml.cs:513 vs 同文件 :471 Backfill 有收编＝纪律分叉）→ClockWidget tick 落盘/QuickNoteWidget 保存删除链无收编（OneDrive/杀软文件锁・P-54「失败要看得见」缺口・QuickLaunchWidget 同类做对了）→共享 InfoBar 多计时器竞态（旧计时器提前关掉新消息・MainWindow.Status.cs:257）→TrayHost HMENU 异常路/NIM_ADD 失败不 Dispose（一次性有界）→gist UpdatedAt 无 InvariantCulture（诚实空兜底・口径不一・GitHubClient.cs:690）→TrendingPage 轮换 CTS 不 Dispose（对照 SearchWidgetViewModel 正解）→启动迁移 UI 线程阻塞（App.xaml.cs:369・Task.Run 包装避死锁属症状性写法）/SettingsStore 锁内文件 IO（设计取舍・低危）。
- 三路审计干净区（防重复挖掘）：事件订阅面零确定/疑似泄漏（静态事件挂/摘成对・WinRT AppWindow 命名委托＋双路摘〔P-302〕・DataChangeHub 弱引用订阅模型）；MemoryReclaimer/LruCache/PerformanceSettingsPolicy/UIStallWatchdog/DbConnectionFactory/WidgetStorage（降级闩・250ms 快照缓存・原子写・单调号）/ClipboardImageStore 主体（帽前拒・流式打包・白名单写回）/BackupContainer（附件全流式・画板/快照体积硬顶）全干净；低危观察两枚：WidgetManager 遮蔽计时器 2s 常转不熄（单例宿主不构成泄漏）・App 五个匿名 SyncCompleted lambda 无退订句柄（App 寿命故安全・挪入可重入路径即重复订阅）。
- 坑：#1212（GDI「选入 DC 的对象拒删」一族：DeleteObject 返回 0 无人看＝静默泄漏标准形态；先拆 DC/先反选再删才是真删）。
- ⛔ push（一事一授权・本片）。

## 三百零七、片425：C 路清单按严重度全收（用户令「不 push，继续优化/修复」）——片424 登记未修九修（8 文件＋App 注记）：①EverythingInterop.ParseCsvLine 日期双文化（本机→InvariantCulture〔ISO 形状〕）＋两把尺都失败 StarLog.Warn 出声（原静默回落「现在」・ParseCsvLine src 零调用＝死代码潜伏雷・产品活路径 Query() 走 FILETIME 直读无文化问题）②AiClassifyService.AutoClassifyStarsAsync 整腿 try/catch 收编（挂线两臂：async void 事件订阅＝崩・Task.Run 无观察＝静默死・回空方案＋FirstError=common.rawValue〔异常正文〕・手动入口 OrganiseAsync 直调不受影响）③App.xaml.cs 3.2e 注记改口（AI 腿收编在服务方法自身）④ClockWidget.PersistIfNotifiedAsync try/catch（tick 与启动校准两臂・收编放方法内保 AlarmWiringGateTests:206/211 锚・菜单路 Apply 各管各）⑤QuickNoteWidget Save 双出口收编（SaveAsync 抛＝失败文本留框一个字不丢）＋DeleteNote_Click 改走 DeleteGuardedAsync（原 _ = ViewModel.DeleteAsync 无人看）⑥MainWindow.Status ShowInfoBar 世代号（_infoBarGeneration・每出口 Interlocked.Increment〔含不自动关支〕・ContinueWith 内 Volatile.Read==generation 才关・治 8s 旧计时器提前关 15s 新卡）⑦TrendingPageViewModel.LoadAsync finally 补 cts.Dispose（对齐 SearchWidgetViewModel）⑧GitHubClient 抽 internal ParseGistUpdatedAtUnix（InvariantCulture＋AssumeUniversal|AdjustToUniversal・解不动=诚实 null）⑨TrayHost ShowContextMenu 换 try/finally（DestroyMenu 进 finally・CommandProvider 托管回调会抛＝HMENU 泄漏面）＋Initialize NIM_ADD 失败三段收尸（DestroyIcon/DestroyWindow/清 _current・与 Dispose 同款）→build 0/0（首轮 2 错：cmd 拆显式声明误写 IntPtr・TrackPopupMenuEx P/Invoke 返回 int〔CS1503〕即改）＋定向 233＋全量 8324/8324（首轮 2 红＝两门计数跟正件）＋docgates 34/34（trx docgates-425.trx）——本地 commit 待授权 push
- 测试三路：EverythingCsvParseTests +2（垃圾日期→按导入时刻落账下限断言・ISO 2024-05-01T12:00:00Z→1714564800）＋GitHubClientTests +3（GetGistAsync 走 ScriptedHandler 全链：200 解 updated_at→1296068472〔2011-01-26T19:01:12Z〕・垃圾串→诚实 null Ok・缺字段→null）＋NEW AsyncEscapeGateTests 7 门（九修形状钉・tests 不引用 UI 层＝行为面测不到按接线守门族口径）：Persist 收编与 Apply 各自 catch/QuickNote 旧形状 _ = ViewModel.DeleteAsync 抹注释后全档禁回（注释里引用旧句要用 Code() 否则假红）/AutoClassifyStarsAsync 管线三锚在 try 内＋收编＋空方案回口/InfoBar 世代号三件＋无守卫旧形状 Squash 后禁回/Trending cts.Dispose 在 finally/Tray DestroyMenu 恰一次在 finally＋TrackPopupMenuEx 在 try＋NIM_ADD 三段收尸/Everything 两把尺＋Warn。
- 门跟正件（全量首轮 2 红・非判据有洞）：TrayHostLifecycleGateTests ReferenceEquals(_current,this) 2→3（NIM_ADD 收尸第三支）・AiWordGateTests rawValue 门 9→10（AutoClassifyStarsAsync 回口异常正文走同一道门＝机器事实・门仍只此一道）。
- 登记未修剩项（低危・后续片候选）：DataChangeReloader _ = _reload() 结构性・启动迁移 UI 阻塞（App.xaml.cs:369 Task.Run 包装）・SettingsStore 锁内 IO（设计取舍）・App 五匿名 SyncCompleted lambda 无退订（App 寿命安全）・WidgetManager 遮蔽计时器 2s（单例宿主）。
- 坑：本批无新条（cmd 类型错编译器当场抓・两门计数红是「正件有意改动→门跟正件」常规操作）。
- ⛔ push（一事一授权・本片）。

## 三百零八、片426：登记未修清单清账（用户令「继续」）——一修四裁决：DataChangeReloader.Timer_Tick 丢 Task 旧形状收编（`_ = _reload()` 挂在 DispatcherQueueTimer.Tick＝sync void 上・重载抛＝无观察异常整腿静默死→ReloadGuardedAsync 守卫臂 try/catch＋StarLog.Error・失败只记日志「这一轮界面没刷新；下一次数据变更会再试」）＋四项裁决不修各留论证（①App.xaml.cs:369 启动迁移阻塞＝LocalItemsMigration 幂等闸后一次小 JSON 读＋早退・真修＝启动链全异步化高风险低回报・try/catch＋honest log 已在②五匿名 SyncCompleted lambda＝五引擎 RunAsync 全 try/finally 闸・RunCoreAsync 顶层各有 catch(Exception) 收编一切・OCE-only 上抛＋挂线侧 ct=None 永不真取消＝「不抛」论证闭环实证・lambda 体内其余可抛点在 SettingsStore 读路径已有坏档 .bad 隔离回默认③SettingsStore 锁内 IO＝设计取舍④WidgetManager 遮蔽计时器 2s＝单例宿主）→build 0/0＋定向 8/8（90ms）＋全量 8325/8325（5m57s・新基线＝8324＋1・trx wi37c-426.trx）＋docgates 34/34（14s・trx docgates-426.trx）——本地 commit 待授权 push
- 测试：AsyncEscapeGateTests +1（DataChangeReload_TimerLegIsObservedNotFireAndForget・旧形状 `_ = _reload()` 经 Code() 抹注释后全档禁回・守卫臂 `await _reload();`＋catch＋StarLog.Error 三钉）。
- 登记未修清单全清（片424 十候选＋片425 剩项全部处置完毕）——后续候选回归待决策事项/特性面。
- 坑：本批无新条（五引擎「不抛」论证成立＝RunCoreAsync 顶层 catch-all 实证・非踩坑）。
- ⛔ push（一事一授权・本片）。



## 三百零九、片427：vrp 全管线深挖＋MediaSession 收口（用户令「继续深挖可能的问题，或用 vrp 自行分析项目后找问题」）——vrp 0.2.0 六引擎全跑（ETL 30854 符号/107764 边・findings 3474 条・etl-health healthy 0 违规）＋triage 无产品级实锤（ast-grep/bandit/security 全在 dev 脚本・死码候选假阳性海・P2 克隆热点实读＝列面纪律零漂移・文化敏感解析/动态文件名/克隆漂移论点族全干净）→实锤一簇：GetCurrentSession 四点三裸奔（RefreshSessionOptions 里兜过・OnCurrentSessionChanged/SetPreferredSession 裸奔〔Task 被 _ = 丢弃＝无人观察静默失败＋跳过本轮刷新〕・Seek/Cycle 在 try 外调 ResolveSession 甩异常给 UI 链）→抽 TryGetCurrentSession 助手统一收口＋Seek/Cycle 挪 try→build 0/0＋定向 8/8＋全量 8328/8328（11m18s・新基线＝8325＋3・trx wi37c-427.trx）＋docgates 34/34（32s・trx docgates-427.trx）——本地 commit 待授权 push
- 测试：MediaSessionNotReadyGateTests 5→8（+3 门：助手四钉／WithoutMethod 掘掉助手与 ResolveSession 后全档禁 `.GetCurrentSession()` 裸调用／Seek 与 Cycle 体内 ResolveSession() 必须在 try 之后）。
- vrp 死码候选证伪：356-357（SetPreferredSessionAsync・MusicWidget:143 在调）・603-660 段（TogglePlayPause/Next/Previous/Seek・MusicWidget 全在调）；vrp 基线数字可入账（30854 符号/107764 边/3474 findings/17893 discrepancy）。
- 坑：本批无新条（vrp 工具链顺畅・GetCurrentSession 裸奔属既有代码缺口非工具/流程踩坑）。
- ⛔ push（一事一授权・本片）。



## 三百一十、片428：三族审计扫尾＋OpenMeteoClient/ClipboardWatcher 收口（用户令「继续优化」）——原生注册对称族（KeyboardHookService/HotkeyService/ClipboardNative 全干净・ClipboardWatcher 一件）/GDI 族（GdiScreenCapture/WindowInterop 干净・GdiTextDrawer 片424 已修）/HTTP 族（RssClient/TrendingFetcher/AiHttp 全干净）实读零实锤→实锤两处：OpenMeteoClient 四件（JsonOpts 死字段删〔全仓零引用〕・GetReportAsync/ParseReport 双静默裸 catch 补 Warn〔P-54・与姊妹 SearchCityAsync 对齐〕・构造 `_ownsHttp` 归属旗＝注入的 HttpClient 不再被 Dispose 顺手带走〔与 RssClient._ownsClient/TrendingFetcher._ownsHttp 同口径〕）＋ClipboardWatcher.Dispose 停强释放 _writeGate（fire-and-forget ReadLoopAsync 在途轮撞 ObjectDisposedException→外层 catch 记误导性「剪贴板采集轮次失败」ERROR＝没失败却说失败・闸单消费者无争用泄漏・DI 单例随进程回收）→build 0/0＋定向 92/92（339ms）＋全量 8332/8332（7m10s・新基线＝8328＋4・trx wi37c-428.trx）＋docgates 34/34（trx docgates-428.trx）——本地 commit 待授权 push
- 测试：WeatherTests +3（GetReport_TransportFailure_ReturnsNull＝GetReportAsync 首格行为测／Dispose_LeavesTheInjectedHttpClientUsable＝注入实例在包装器 Dispose 后照常可用〔旧实现当红〕／WeatherFailures_KeepALogLine_EachInTheirOwnCatch＝形状门断两臂 Warn 前缀）＋NEW ClipboardWatcherDisposeGateTests 1 门（Dispose 体内禁 _writeGate.Dispose() 回潮）。
- 对账：全量首轮 1 红＝LivingSourcePointer 棘轮 19↔18——待决策事项 ✅P-39 背景 `OpenMeteoClient.cs:246` 因 ctor 区块重排落在新空行→同指称对账改号 :244（8s 超时行・非新写会漂号・基线 18 守恒）。
- 坑：本批无新条（三族实读零实锤＝纪律确认・PS 5.1 读 CJK 乱码走 Read 工具绕开＝已知坑照章执行）。
- ⛔ push（一事一授权・本片）。



## 三百一十一、片429：未细读备选区审计扫尾＋Ditto FillData/AI Provider 归属旗收口（用户令「继续」）——片428 备选清单全实读（EverythingQueryQueue 718 行・两裁决不修〔DisposeAsync `_gate.Dispose()` 竞态＝shutdown 时机・awaited Task 上游有 catch・非 fire-and-forget 说谎面／重复 `<summary>` 纯装饰〕／PinManager 629 行・干净〔OnUi TryEnqueue 丢返回值不修＝仅 shutdown〕／LayerDirector／OcrService／ScreenOcrReader／BookmarksFileParser／SitemapService〔全仓无此档＝候选勾销〕／WidgetManager.* 家族九档 ~1,800 行全读＝persist 旗・共享计时器・遮挡复原册・OnUiAsync 停摆显式失败纪律全齐）普遍干净→实锤两处收口：DittoDatabaseReader.FillData 裸 `catch { }`（单条附件充实失败静默降级纯文本・与 P-28B′「整读失败上抛有注释」分叉）→`catch (Exception ex)`＋StarLog.WarnThrottled（键 `ditto-fill:{clip.Id}`）；AiProviders 两 provider Dispose 无条件收注入 HttpClient（片428 OpenMeteoClient 同病・构造点全查仅 AiGateway 自建＝潜伏雷）→`_ownsHttp` 归属旗对齐姊妹族＋Dispose 条件化→build 0/0＋定向 113/113（14s）＋全量 8336/8336（5m43s・新基线＝8332＋4・trx wi37c-429.trx）＋docgates 34/34（15s・trx docgates-429.trx）——本地 commit 待授权 push
- 顺手 nit：WidgetManager.GetOtherBounds 裸 `catch { }` 补注释（姊妹 ResolveLiveRect 同模式有注释）；Occlusion 段 `catch { continue; }` 有注释有 2s 自愈轮询＝裁决不修。
- 测试：NEW DittoFillDataDegradationTests 2（真建库坏行行为测＝ooData 落 TEXT 强转必炸・单条降级回 Main 原文・邻条照常充实・降级条不带半套格式旗／形状门断 `catch { }` 归零＋WarnThrottled 在场）＋AiLayerTests +2（DisposingOllama／DisposingOpenAiCompatible_LeavesAnInjectedHttpClientUsable＝注入实例 provider Dispose 后照常可用・旧实现当红）。
- 对账：LivingSourcePointer 棘轮 18 守恒零对账（DittoDatabaseReader :230 附近改动无活指针・docgates 一次过）。
- 坑：本批无新条（备选区实读收敛＝纪律确认）。
- ⛔ push（一事一授权・本片）。



## 三百一十二、片430：AI 面全档深读收官（用户令「继续深入」）——四层 16 档实读全干净零修（编排层 AiClassifyService 505 行〔重入闸/预算持久熔断/checkpoint 注释齐〕・AiSummaryService 338 行〔两腿 OCE rethrow・缓存守卫・成了才落库〕・AiInstantClassifyHook 32 行〔fire-and-forget 有据＝被调方吞尽〕・SettingsPage.Ai ApplyAsync 疑点排除〔pending 剔已应用条目＋_aiApplying 闩〕／引擎层 ClassifyRunner 460 行〔熔断两脸・升帽一次性〔Truncated 不在 IsRetryable〕・P-300 Combine 总账・Retry-After 封顶〕・SummaryRunner 179 行〔单 SendAsync 回路・attempts 有界无死循环〕・SummaryPrompt 179 行〔预算 23.6K/24K・MaterialKey SHA-256〕・ClassifyRules 110 行〔半成品永不命中〕／协议层 AiWire 273 行〔usage null 不是 0・P-293 精确先于 :latest〕・AiFailures 136 行〔P-297/P-298 分型・DeferredDetail 延迟取词〕・AiSettings 140 行〔Problem 唯一入口・0.0.0.0 不放行〕・AiResults 83 行〔FinishReason 非空被切仍 Ok〕・AiClassify 561 行〔四形状解析・char31 拦截・P-296 行级去重判据钉 ItemLine〕・AiClassifyPlan 136 行・AiBudget 86 行〔Tripping/Blocked 分开・账本锚不读墙钟〕／落地层 AiUsageRepository 158 行〔写吞读抛〕）＋扩围三档同判干净（DataChangeHub 140 行〔锁内快照锁外递〕・WidgetSnapshotService 107 行〔批内唯一 sourceId・单事务替换〕・SearchService 253 行〔P-42 两步分页・双比较器去重・TryPathFromUri 防 '#' 误合并〕）→docs-only：build 0/0＋docgates 34/34（trx docgates-430.trx）＋全量 8336/8336 复验（基线不动・trx wi37c-430.trx）——本地 commit 待授权 push
- AI 面审计台账闭合：片428 AiHttp＋片429 AiGateway/AiProviders＋本片 16 档——四层韧性规则（P-296/P-297/P-298/P-300）全链单一出处对得上、无分岔。
- 坑：本批无新条（AI 面全干净＝纪律确认）。
- ⛔ push（一事一授权・本片）。



## 三百一十三、片431：备份链成链深读（用户令「继续开发/修复」）——用户数据最高风险面四档实读全干净零修（BackupService 1158 行〔三硬规则单一出处・快照先于清库・DeleteRefusal 闸・ValidatePayload 全节清形在清库前〔可空节六族同口径・IsKnownIssueKind 白名单〕・LastWriteTimeUtc→DateTimeOffset 带 TimeSpan.Zero・RowsWithoutPicture 取交集⛔减法・WriteWidgetsJson .tmp 原子落盘〕/BackupRepository 944 行〔业务键 (source, IFNULL(source_id,'')) 唯一关联・P-9 计数诚实性 probe 分开幂等/失配・P-9(B) 全链同一把 Normalize 尺子・Clear 族六张无外键表显式清・ReindexAllSearchTextAsync 全表重算钉触发器盲区〕/BackupContainer 532 行〔五族前缀常量唯一出处・先开流后建条目防零字节冒充・.tmp 原子改名・ReadBackStats 以文件本身为准・Extract 三道闸＋已存在不覆盖＋Readme idRemap＋opened 旗〕/SettingsPage.Backup 667 行〔ImportFromPathAsync 唯一共用链・附件计数从包本身数・取消两臂分报・BeginBackupCancelScope try 外疑点排除＝不可能抛〕＝~3,300 行）→docs-only：build 0/0＋docgates 34/34（18s・trx docgates-431.trx）＋全量 8336/8336 复验（基线不动・5m21s・trx wi37c-431.trx）
- 备份链审计台账闭合：硬规则（快照先行/校验和前置/业务键关联/先查再写/原子落盘/计数诚实/防御式解包）在「服务→数据→封装→UI」四层各只有单一出处、无分岔；片424 自查点名 BackupContainer 干净经全档实读复核成立。
- 坑：本批无新条（备份链全干净＝纪律确认）。
- ⛔ push（一事一授权・本片）。



## 三百一十四、片432：Data 层余档深读收官（用户令「继续，不急着 push」）——三档实读全干净零修（ItemRepository.Tags 1004 行〔INNER JOIN 挡孤儿标签・TagItemsCoreAsync 五变体判据单源〔活动与墓碑＝身份非选项〕・差集撤销・墓碑同事务防窗口・auto_tagged 置/清单一出处・SetItemTags 最终状态重建一次・WriteSearchTextAsync 摘抄/topics 在这读非调用方传〔片392/424 教训〕・P-40 全链 0 行＝行不在〕/ItemRepository.Local 754 行〔ReadLocalItem 限定 source='local'・RecordClipboardAsync 幂等累加＋用户状态保留〔UPDATE 集不含 hidden/pinned/notes〕＋分桶判据唯一出处两层兜底＋先读后删＋文件删除在提交之后＋draft.Uri 合并后校正・ReadPrunedDropExtras 外层收窄内层不收・删除三方法 id+source(/type) 条件防误删不可重建条目・对账查询刻意不带行数窗口・json_valid 守卫〕/MigrationRunner 798 行〔降级不倒拨版本号・三种幂等守卫各有注释・RebuildSearchTextAndIndex 两段查取消〔P-36〕・MergeByNormalizedKey hidden/pinned OR 归并＋DBNull.Value 坑注・MigrateV12 防级联〔pragma 事务外设〕＋发号水位 MAX 卫星表＋finally 无条件恢复〕＝~2,556 行）→docs-only：build 0/0（1m08s）＋docgates 34/34（13s・trx docgates-432.trx）＋全量 8336/8336 复验（基线不动・4m15s・trx wi37c-432.trx）
- Data 层审计台账闭合：写入路径纪律模式（先查再写/幂等守卫/P-40/同事务原子/整批一次通知/判据唯一出处）与备份链・AI 面同构；SetNoteAsync 无事务＝观察项不修（桌面单进程无写入竞争面＋search_text 多路自愈）。
- 坑：本批无新条（Data 层全干净＝纪律确认）。
- 本地已积两个未 push commit（片431 abf1f22＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百一十五、片433：GitHubClient.cs 深读（用户令「继续，不要我催」）——GitHub 同步＝外部网络数据进库唯一入口全档实读全干净零修（GitHubClient 实际 1008 行〔普查 928 偏低・勘正〕：三颗配额咽喉 SendCoreAsync/GetCoreAsync/PostCoreAsync 单一出处〔仅有的三颗 _http 直发点・每响应喂 RateLimit 遥测〕・Classify 限流分类〔429 或 403＋Remaining:0→RateLimit〕・GetStarredPageAsync star+json 信封〔P-6A・Accept 挂请求级・信封缺 repo 抛不吞〕＋_perPage Clamp [1,100]〔GitHub 硬上限静默钳〕・GetAllStarredAsync ETag「跑完才成立」复位双臂〔catch 取消臂 P-55＋预算掐断臂 P-57〕＋LastFetchTruncated 入口先收旗〔P-58〕＋按条目数封顶〔AZ-3〕・三态探针族〔Probe 按 /repositories/{id} 改名也探活／release 304 零配额＋tag 缺失＝Unavailable 不采集 ETag／readme raw 形＋空体 200＝半截＋按 owner/repo 端点已实证〕・收藏族半截守卫〔issue title/state・pull nullable merged 缺失不认领・GraphQL 404 住 body errors[].type 证据制＋isAnswered null＝合法未知 vs closed 缺失＝半截・gist id 缺＝Unavailable＋updated_at 解析失败＝null 诚实空〕・GraphQL camelCase 专用 JsonOpts〔⛔ 复用 REST snake_case〕・GitHubRepoId.Normalize 全入口安全边界・P-23 归属旗＋头缺席才加・SyncCredentials 改 Token 不重启・SetStarredAsync 写侧全分支抛＋取消星 404 视为成功）→docs-only：build 0/0（1m26s）＋docgates 34/34（18s・trx docgates-433.trx）＋全量 8336/8336 复验（基线不动・4m43s・trx wi37c-433.trx）——测试收尾擦屁股按用户令执行（TestResults 只留 trx・tmp 1192 件清零〔VBCSCompiler 锁须先 dotnet build-server shutdown 再删〕）——本地 commit 待授权 push
- 观察项不修：SetStarredAsync 加星臂 404 用 GitHubErrorKind.Forbidden 装（:309-311・文案已说清「找不到该仓库」・kind 是次级分类非用户可见面）。
- 坑：本批无新条（GitHub 面全干净＝纪律确认）。
- 本地已积三个未 push commit（片431 abf1f22＋片432 4900498＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百一十六、片434：App.xaml.cs 深读（用户令「继续，不要我催」）——应用入口/DI 装配/单实例交接全档实读全干净零修（App.xaml.cs 实际 1075 行〔普查 997 勘正〕＋顺带核验 AutoBackupScheduler 86 行/ClipboardDropAudit 全档/ClipboardWatcher :582-666 对账段：单实例四条件 resolve-ghost 收残留＋属主校验防前置抢占〔pid＋进程名双验・取不到结论不动别人窗口〕＋交接让锁 ReleaseSingleInstanceForHandoff〔OS 等 Exit 才放句柄・抢先让锁防「两个都没了」〕＋TryClaimMutex AbandonedMutex＝接管・DI 装配纪律〔SettingsStore 单例注册・GitHub 客户端延迟经容器工厂唯一一颗 P-135/P-140・tokenProvider 现取改 Token 不重启・UpdateApplier 取包不带 Token・事件订阅者 VM 单例 vs 无状态 VM transient〕・fire-and-forget 收编全核验〔Everything catch 有注・AutoBackup ProbeAsync 顺带实读收编・AssetAudit/DropAudit RunAsync 顺带实读 ScanAsync 内收编失败回 null 不抛＝「各自失败各自兜」成立・BackfillAsync try/catch・五族同步尾巴引擎文档钉死内部收编・错峰 0/+3/+6 分〕・热键循环闭包捕获〔`_` 遮蔽 discard 坑注两处〕＋关总开关空表不占系统组合键・ApplyClipboardHistory/ApplyEyeRest 返回实际状态非「用户点了开」・RefreshClipboardLimits finally 推・NoteClipboardOwnWrite 像素身份回声〔CF_DIB〕・UnhandledException Handled=true 兜底＋ShowStartupError Win32 MessageBox）→docs-only：build 0/0（1m09s）＋docgates 34/34（13s・trx docgates-434.trx）＋全量 8336/8336 复验（基线不动・4m23s・trx wi37c-434.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 观察项不修：:162-165 缩进漂移 4 行（纯装饰・先例＝片429「重复 summary」不修）＋ShowStartupError 两处裸 catch（兜底路径无可再降级：连日志都写不进时无处可报）＋:369 启动期 sync-over-async 一次性本地条目迁移（幂等有注・窗口建出前阻塞可接受）。
- 坑：本批无新条（应用入口全干净＝纪律确认）。
- 本地已积四个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百一十七、片435：BoardWindow.cs 深读（用户令「继续，不要我催」）——画板窗全档实读全干净零修（BoardWindow 实际 2141 行〔普查 2008 勘正——Measure-Object -Line 漏空行旧坑〕：生命周期「关窗即散」收尾成对〔BoardsWindows.Remove・Locale.Changed 订阅臂摘・_linkNoticeTimer Stop 摘・WebView2 三事件摘——P-198 那把尺〕・BridgeProtocol 八进向消息五颗有主人（bridge.ready/board.loaded/open.external/export.bytes/bridge.reply）＋三颗 not-wired 只落日志 ⛔ 假 allow（paste.query/pin.request/background.request）・Envelope 手拼 JSON 参数值全过 JsonString 转义・写闸重闩〔OnBridgeReady _autosaveArmed=false・这一趟证据由这一趟 board.loaded 重新给——崩之前开过闸 ⛔ 顶这一趟〕＋_exporting 复位〔P-226「按下去要有回音」下游〕・关窗四拍〔OnAppWindowClosing 拦一次＋_closeFlushDone 挡第二拦→BeginCloseFlush AppWindow.Hide 视觉先退场→FlushSnapshotAsync 150ms「让」抬笔链上那一笔〔片32 门槛 20～40ms〕＋landed/refused/same/tookMs 四列 P-222 定界读数→refused 复活臂 AppWindow.Show＋Activate＋_closeRevived 走/留两颗〕・代码关窗 CloseThroughNegotiation 补回协商〔WinUI 代码 Close() ⛔ 响 AppWindow.Closing＝坑表 #1152・两套关窗各响各的钟〕・LeaveAnyway 直通路不再访那口钟〔平台事实・旧注因果链证伪行为碰巧无恙〕・StayOnBoard 三复位〔_closeFlushDone/_tearingDown/_closeRevived——下一次按×重新问〕・FlushForExitAsync 退出拍不拦不贴卡＋返回 done && !_closingRefused〔片61 落地语义：有回音 ⛔ 等于落了地〕・进程失效三档〔OnProcessFailed 先复位 _bridgeReady 防 COM 抛→ReportOnly/ReloadPage〔view null `?.` 短路 ⛔ 贴空承诺〕/RecreateWeb〔_recovering 闩・MaxRecreatePerWindow 上限 givenup→关写闸＋ShowArmStuckNotice＝⛔ 许静默白屏最直一次〕〕・RecoverByRecreatingWeb 换 _stage 孩子 ⛔ 重指 Content〔面板同层保话〕＋index 0 插入＝画布位＋旧 web 已 Closed 态 ⛔ 再 Close〔doc 逐字有据〕・面板两行制 P-257 (C)〔一句一行各有主人・⛔ 回退「面板空着才进」＝片107 永久静默反面〕＋FileOutcomeKeys 单一名单派生两问〔NoticeSaysFileOutcome/CanOpenSavedFolder・NoLandedFileKeys 再排 ⛔ 指不存在的档〕＋六颗按钮三样钉色 ⛔ 跟主题走〔片28「白字画在灰底上＝看不见」每加一颗重量〕・CopySeenSceneAsideAsync screen/loaded 分流〔ScreenSceneIsWorthSaving 判据・scene= 列分岔对账〕＋PickSavePathAsync ClassifyCopyPick 三态〔取消 ⛔ 写・框起不来才退导出目录 P-54〕・安全面〔OnNewWindowRequested 一律 Handled=true P-248・⛔ e.Uri/URL/MIME 进日志 P-13/P-193/P-30・OnNavigationStarting IsOutboundDenyUri 同颗口径・TryInsertImage 四问・UriForPath 唯一拼前缀处 ⛔ 重写〕・:2062 src= 读数＝宿主自 Navigate 的本地资产 URI〔P-222 诊断面〕核验合规・ReapplyAppearance theme.set/lang.set 唯一发送处〔片147 集成矩阵后半・片273 与主窗主题分家〕＋boards.lang.push 发侧读数〔P-287 真机定界〕・OnLocaleChanged 三颗重贴逐颗兜〔一颗抛 ⛔ 带走 lang.set——真机量到的正是这副脸〕）→docs-only：build 0/0（59s）＋docgates 34/34（11s・trx docgates-435.trx）＋全量 8336/8336 复验（基线不动・3m58s・trx wi37c-435.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 无观察项（:2062 src= 读数经核验＝P-222 诊断读数合规，非 P-13/P-30 违例——念的是宿主自己 Navigate 的本地资产 URI，非页面递来的未判定串）。
- 坑：本批无新条（画板窗全干净＝纪律确认）。
- 本地已积五个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百一十八、片436：BoardPolicy.cs 深读（用户令「继续，不要我催」）——画板策略档全档实读全干净零修（BoardPolicy 实际 880 行〔普查 807 勘正——Measure-Object -Line 漏空行旧坑〕：层次纪律三条口径全档贯彻〔⛔ 认框架 enum＝EngineThemeName 收 bool・RecoveryForFailure 收 string・Core 够不到 WebView2／⛔ 自己读环境变量＝ExportsFolder 两棵根由宿主递进・根认改道归 UserDataPaths.ProductsDirectory 唯一主人・改道排在图片目录之前 ⛔ 把取证写进真档／⛔ 上屏话＝目录名是身份 ⛔ 措辞・换语言＝换目录＝用户已有板全孤儿〕・「认不出交 null ⛔ 猜 0」族四处同口径〔CountWritableElements 四档全 null＋isDeleted 滤掉与序列化器 getNonDeletedElements 同吃一碗／CountHiddenEmbeddables 预筛只当加速器 ⛔ 当证人〔读到骨架又读不到 "embeddable"u8 才敢替 0 作证〕／SceneTextDigest 读不到 null 真没字空串两档分开・超 4000 就地截断 ⛔ 省略号・text 吃 originalText 退 text 与引擎 getCharsPerFamily 同口径・frame/magicframe 吃 name／ShouldArmAfterLoad 三颗全等才开闸・任一 null ⛔ 开「读不懂时唯一安全的动作是不写」〕・字节闸门族单一出处〔SceneBytesCeilingBytes 8 MiB 三条正本＋上界 ⛔ 下界口径・InboundDecodedBytesUpperBound ⛔ 扫填充边界多算 2 颗字节・InjectedDataUrlOverCeiling 复用同一颗上限・ImageCeilingsMeasured 闸门＝自给上限必须带盘上真有的正本〕・滚退路三判据两半成对〔DiskAlreadyHolds 内存那份＋BackupRollNeeded 盘上那份〔onDisk null＝读不到就 ⛔ 拿它顶掉唯一退路・P-234 加形状判据＝半颗主档照滚会把还能打开的 .bak 顶成垃圾〕＋LooksLikeSceneDoc 只问首尾 ⛔ 解析〔两颗档拼成一串＝明知而 ⛔ 堵记边界〕＋PickReadableScene 主档优先退路兜底〕・身份与格式族〔NewSceneId 越界抛 ⛔ 静默取模・FormatStamp yyMMdd-HHmmss〔mm 恒分钟月唯 MM 旧课〕・IsSceneId 逐颗字符判 ⛔ TryParse〔「恰好拒」是解析器的口径 ⛔ 我的判据〕・IsSceneFileName/IsBackupFileName 对账三分类〕・行为族〔ClassifyCopyPick 两种 null 一种脸靠「有没有抛」分开〔取消＝什么都不写＝越权防线〕・ShouldRetryArm 额度 1〔真坏掉的运行时多递几次只是把空画布多刷几遍〕・CaptureFor 载档/回写 NEVER ⛔ 包默认 EVENTUALLY〔偷懒不传＝用户一次 Ctrl+Z 把整块板退成空白〕・EngineLangCode ja→ja-JP〔ja 被真机读数否掉〕・RecoveryForFailure 认不出退 ReportOnly〔默认动作必须「什么也 ⛔ 毁」〕・LoadRetryTries 宿主自重试 ⛔ 把「请稍后重试」写在屏幕上 P-54〕）→docs-only：build 0/0（57s）＋docgates 34/34（12s・trx docgates-436.trx）＋全量 8336/8336 复验（基线不动・4m12s・trx wi37c-436.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 坑：本批无新条（画板策略档全干净＝纪律确认）。
- 本地已积六个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百一十九、片437：UiStrings.cs 复核（用户令「继续，不要我催」）——界面文案唯一出处全表结构核验抓到实锤修一处三键（UiStrings 实际 4190 行〔普查 4138 勘正——Measure-Object -Line 漏空行旧坑〕：键账 2553 颗零重复／四列形状正则 2548＋5 颗不规则逐颗人工核〔参数间夹注释 1＋列内 `+` 编译期拼接 4——四列齐・占位符一致全合法〕／占位符三语同集合 2548 颗全表抽验零失配＋5 颗人工核／死键 2553/2553 全引用零死键〔rg -F 带引号整颗匹配全仓〕／ja≡zh 豁免账 98 颗逐颗抽读〔汉字同形词・ASCII 专名・分隔符槽串三类全合理〕／ja 列中文残留系统扫七词一轮三轮二轮：抓到「收藏」3 键 4 处＝日文界面出现中文词〔日语无「收藏」写法正字「収蔵」・同表动作语境标准译法＝「保存」rss.collected「{0}」へ保存しました〕——settings.extend.rssOffStatus「既に收藏した条目は無傷」→「既に保存した条目は無傷」／settings.extend.rssRemoved「これまで收藏された条目は無傷です」→「これまでに保存された条目は無傷です」／guide.page.rss.1「ライブラリに收藏でき、收藏後は」→「ライブラリに保存でき、保存後は」〔三处均无占位符变动・无测试逐字钉住〕・修复后复扫零残留）→code-fix：build 0/0（2m14s）＋docgates 34/34（28s・trx docgates-437.trx）＋全量 8336/8336 复验（基线不动・8m26s・trx wi37c-437.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 观察项不修：「条目」14 处与「項目」并存（合法日语词じょうもく＝条款/項目义・同表选定译法・统一重构超出深读修实锤范围）＋「源」13 处与「ソース」29 处并存（「源」字日语存在・同期/RSS 语境一致选定译法・同上）。
- 坑：本批无新条（表结构纪律完好＝「收藏」残留是迁移期个案非结构坏法）。
- 本地已积七个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百二十、片438：WidgetStorage.cs 深读（用户令「继续，不要我催」）——组件持久化档全档实读零实锤零修（实际 845 行〔rg 数・本片起统计一律 rg——坑 #1213〕）：锁纪律全绿（_gate 全实例方法・Monitor 可重入链 Mutate→Load→firstRun 分支 Save 合法・_idGate 静态独立）；降级闩族 P-16/P-222 全绿（三读分支各带后续动作：不存在→空态可信＋预置当场落盘防 Id 漂移〔注释自知〕；损坏→.bak 留证＋回退允许覆盖；占用→_loadDegraded＋Save 拒写＋WarnThrottled 节流）・缓存只收「完整读到并解析成功」一种结果（三坏分支 _cached=null）・诚实返回族五颗全对齐（SaveLayout null／DeleteLayout false／AppendSnapshot null／DeleteSnapshot false／Save bool）；迁移链 v1→v2→v3 幂等（LegacyV1Kinds 硬编码历史清单 ⛔ AllKinds 教训在档・Legacy 字段迁移后清空不落盘）；原子写 tmp＋File.Move(overwrite) 写搬失败保旧档 catch-all 不外抛（UI 线程内联防闪退）；NewId ms×1000 单调＋回退+1（UNIQUE(source,source_id) 撞号坑在档）；null 语义族全对齐（WorldClockZones/MonitorMetrics null 与空两态「没配过 vs 删光」・Alarms/Countdowns null 无默认值・可空字段全 WhenWritingNull 零迁移）；关键交叉验证：SaveLayout/AppendSnapshot 返回值＝落盘终名成立（WidgetLayoutCollection.Normalize〔WidgetLayout.cs:126〕与 WidgetSnapshotCollection.Normalize〔WidgetSnapshot.cs:181〕均就地改 Name 同引用）；GetConfig 生产零调用仅 SmokeTest 用（非死码不删）；观察项五条不修（Save 每次 new JsonSerializerOptions 微性能／Exists→ReadAllText TOCTOU 窗口删档误降级下次 Load 自愈／catch-all 把 Normalize 非 IO 异常当占用已知已修主源＝实例 null 元素过滤／firstRun Save 失败预置 Id 漂移注释自知／P-10 刻意不限量大注释在档）→docs-only：build 0/0＋docgates 34/34（19s・docgates-438.trx）＋全量 8336/8336 复验（基线不动・5m57s・wi37c-438.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 本片前置独立 commit：坑 #1213（276a20e）——PS 5.1 Get-Content 默认按系统 ANSI(936) 解无 BOM UTF-8 档数行丢 18%（GitHubClient 824 vs 1008・BoardWindow 1706 vs 2141・BackupRepository 853 vs 944・MigrationRunner 682 vs 798・ItemRepository.Local 663 vs 754 五档实锤・字节级定案 CP936 把 UTF-8 三字节 CJK 切双字节对吞 \n 字节＝#697 同根因读侧新面；UiStrings 全 CJK 反而不丢＝丢行取决于行尾字节解码相位而非 CJK 密度）；推号污染（rg 取 max 得 9305 假 max・真实现尾 #1212＝#1191 姊妹面）与坑表档 lone \r 行尾形态（12953 颗・read 工具把它当分行「24557 行」vs rg 11604 行・两套读法行号不可互换・档尾 anchor 以实读字节为准——首试 edit 用 read 显示「.」未中・真档「。」）一并入档。
- 本地已积九个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百二十一、片439：IItemRepository.cs 深读（用户令「继续，不要我催」）——接口契约正本（772 行〔rg 数〕・60+ 成员）全档实读抓到 1 颗结构实锤修：LogActivitiesAsync 孤儿 XML doc 串门（「一次连接写入一批活动事件…」四行 doc 与声明〔档尾 GetInstancesWithLocalItemsAsync 之后〕被 GetLocalItemAsync 完整 doc+声明隔开——孤儿 doc 串门附着 GetLocalItemAsync〔IDE 提示/文档面污染〕＋LogActivitiesAsync 成全接口唯一无 doc 裸奔成员；修＝doc 搬回声明前零行为变化）；深读面全绿：诚实返回族 13 颗 bool 全对齐（false＝合法幂等/条目在不报失败）＋「无行数窗口」四处显式声明＋SQL 下推纪律＋删除自卫族五颗「SQL 同时限定 Id 与 source/type」全一致＋所有权口径（只写索引/只删行绝不碰文件）＋三不纪律（不碰 updated_at/不发 Hub/不记活动）＋首见语义（collected_at 首收不刷・StarFirstSeen 写一次永不改・ReleaseNote 用户手写无首见语义辨析正确）＋单独开门模式（ApplyAutoTags/ApplyRuleTags/TagItems/TagItemsRecorded 同核心多出口变体差异全进注释）＋诚实空族四颗＋BrowseFilter 辨析正确（Language/Health 带 type 闸门 vs Lifecycle ⛔ 闸门〔片371 裁决〕）→code-fix：build 0/0＋docgates 34/34（29s・docgates-439.trx）＋全量 8336/8336 复验（基线不动・7m35s・wi37c-439.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 观察项：无（record 定义群〔UpsertResult/TagEditResult/ActivityDraft/ItemTagAssignment/ForgottenStar/TagItemsOutcome〕doc 与成员成对全绿）。
- 坑：本批无新条。
- 本地已积十个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百二十二、片440：MediaSessionService.cs 深读（用户令「继续，不要我催」）——SMTC 系统媒体封装档全档实读零实锤零修（实际 768 行〔rg 数〕）：线程封送纪律全绿（_ui 大注释＝SMTC 回调在工作线程直刷 UI 抛 RPC_E_WRONG_THREAD 被「点按钮才更新」；全部七公共入口＋manager 两事件＋session 事件走 RunOnUiAsync・TryEnqueue false 不挂调用方〔泛型版返 default!＝bool false 诚实失败〕）；重叠刷新闸门 _refreshing＋_refreshPending do-while 补跑（早先直接丢弃＝「切了歌还显示旧曲目」坑注释在档）；3 秒 MediaReadTimeout＋WaitAsync 防挂起播放器（页签冻结/崩溃残留）卡死闸门・TimeoutException 外层 catch 兜住复位；0x80070015 生命周期瞬态——ReadSnapshotAsync catch 判 COMException＋HResult→InfoThrottled 降级（坑 #1172「关一次播放器两连发 ERROR」实测全天 7 条在档）快照保持旧值・TryGetCurrentSession 兜底助手（片427）・ResolveSession 裸读 GetCurrentSession 全部四调用点都在 try 内（InitializeAsync/ReadSnapshotAsync/SeekCoreAsync/CyclePlaybackModeCoreAsync）；进度语义——LastUpdatedTime 补偿只在 IsPlaying 且 delta∈(0,15s) 内补＋TimelineUpdatedAt 锚定补偿后真实读取时刻（「1 秒两时刻反复横跳」坑注释在档）＋Position 钳到 Duration・EndTime==StartTime 回退 MinSeek~MaxSeek 防「进度条永远 0%」；Seek 绝对刻度 TimelineStartTicks 加回起点＋CanSeek 双条件＋Clamp；三态折叠 MapPlaybackMode（Shuffle 优先・Track/List 都算 Repeat）＋ApplyPlaybackModeAsync 互斥开关先关另一边＋能力检查＋NextMode 委托纯数学档 MusicPlaybackModeMath（可单测）；AttachSession 先换引用再退订/订阅＋ReferenceEquals 短路；Dispose _disposed 防重入＋AttachSession(null)＋manager 退订；纯函数面三颗 public static 便于单测（CreateSessionId \u001F 分隔符／GetSourceDisplayName AUMID 翻人话／DisambiguateSourceDisplayNames 同名补序号）；观察项两条不修（HasTrack 注释「标题为空」vs 实现「标题或艺人任一非空」更宽松＝合理保守／SetPreferredSessionCoreAsync 在 !IsAvailable 仍记手选返 false 占位态留存无害）→docs-only：build 0/0＋docgates 34/34（21s・docgates-440.trx）＋全量 8336/8336 复验（基线不动・7m22s・wi37c-440.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 观察项：无新修（两条观察项见上——均为合理现状不修）。
- 坑：本批无新条。
- 本地已积十一个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百二十三、片441：WindowInterop.cs 深读（用户令「继续，不要我催」）——Win32/DWM 互操作档全档实读零实锤零修（实际 729 行〔rg 数〕）：Win32 常量值全档逐一核验全对（GWL/GWLP・WS_/WS_EX_・SWP_/SW_・DWMWA_/DWMWCP_/DWMSBT_・LWA_ALPHA・GA_ROOT・MONITOR_*・MDT_*・fillMode 全与 Win32 真值一致）；诚实返回族全绿——GetExtendedFrameBounds「任何异常都必须就地吃掉」大注释（SP 拼错导出名真机每次 F1 死在截图失败史）＋DWM 回退 GetWindowRect 再回退 default・SetClickThrough 改完读回确认才返 true（「扩展样式被系统拒绝时不能假装成功」）・MonitorWorkAreaAtCursor 探不到返 null 老实报告・FindMonitorWorkAreaByDevice null・GetScale dpi==0 回退 1.0；GDI 句柄纪律——SetRoundedWindowRegion 成功系统接管自动释放旧区域・失败 DeleteObject 防泄漏＋坑 #1163（半径 0 档显式 DWMWCP_DONOTROUND）注释在档；穿透/呈现坑族——SetClickThrough 关闭只摘 TRANSPARENT 保留 LAYERED（来回改 LAYERED→DWM 重建呈现路径＝「贴图一关穿透就变黑框」）・GetAncestor GA_ROOT 比 HWND（WD-7/WD-8「直接比句柄」坑・XAML 内容住 DesktopChildSiteBridge）；性能注释族——RemoveDefaultWindowFrame 整段走 Win32（OverlappedPresenter.SetBorderAndTitleBar 单次 ≈68ms・22 组件启动 ≈1.5s）・EmptyWorkingSetForCurrentProcess「⛔ 只许一次性调用」纪律（周期裁→软缺页抖动）＋Core 层零 Win32 经注线；多显示器族——MONITORINFOEX CharSet.Unicode＋ByValTStr 32・ListMonitors 用整屏矩形（任务栏压暗注释）・每屏一窗（单窗跨屏选区偏移注释）・GetDpiForMonitor shcore；TrackWindow/ResolveWindow 弱引用＋lock＋Closed 自动摘除＋重复登记先清旧项；观察项三条不修（:36 两条 const 挤一行纯排版数值注释归属全对／TrackWindow 重复登记 Closed handler 累积 Prune 幂等无害／1920×1040 兜底魔法数三处一致回退语义）→docs-only：build 0/0＋docgates 34/34（24s・docgates-441.trx）＋全量 8336/8336 复验（基线不动・8m59s・wi37c-441.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 观察项：无新修（三条观察项见上——均为合理现状不修）。
- 坑：本批无新条。
- 本地已积十二个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百二十四、片442：EverythingQueryQueue.cs 深读（用户令「继续，不要我催」）——Everything 1.4 SDK 适配器档（718 行〔rg 数〕）全档实读抓到 1 颗 doc 结构实锤修：EnsureReadyAsync 上残留旧 summary「启动就绪流程（C′）：SDK DLL → …」与新 doc「启动/开启时的准备流程…」双 summary 并排（内容与新 doc 首句重复・XML 双 <summary> 节・IDE 提示双段混合＝改 doc 时漏删旧行；修＝删残行零行为变化）；深读面全绿：队列纪律 P-52（preemptPrevious 双语义——前台键入取消上一个／后台索引不碰别人在途 token・旧实现共用一颗 _cts 裸赋值「索引半截静默入库」史・Cancel 放锁外・finally ReferenceEquals 清场）；线程纪律（「必须离开调用线程」阻塞 IPC 大注释＋双 ConfigureAwait(false)）；分页纪律 P-42（只认 MaxResults 一律从 0 取・刻意不下发 SetOffset「每翻一页永久跳过一批」）＋最小请求标志集；FetchAsync 恒空（批次 VQ 拆「索引进库」——留空不删注册理由＋四条静默出口史＋「库里文件行只可能来自用户自己登记的」＝CanDeletePermanently 前提交叉锁＋信封回执恒空载荷）；下载信任族 P-145（SDK 验 Authenticode 签名者／Installer・Portable 哈希钉死）＋坑 #1141 全家（三臂删除核销 TryDelete 回执进日志／SDK 臂先松手再验占用＝0x80092003 假阴性／DownloadAtomicAsync .tmp＋Move 防半截包／OpenCachedZip 坏缓存立即作废）＋ResetLoadState 注释自知；坑 #1200 三面全（产生侧提权警告拉起前说实话／附着侧 spawned.HasExited 而 IPC 窗口仍在当场说破／收走侧 unverifiable 计数 ⛔「已停=0·未停=0」低报假象）＋-startup 真机自证注释＋ForgetRunning 粘性作废＋宁漏勿误；诊断埋点（SearchAsync 竞态 Warn＋AvailabilityHint 双键分开说 WI-57/P-187＋EnableAsync 两臂结果都接回坑 #1142＋竞态闸）；观察项三条不修（EnsureEverythingInstalledAsync 生产零调用但形状门④/⑧点名钉住＝契约臂非死码不删〔片438 GetConfig 先例〕／安装器臂非原子直写注释自知哈希兜底／linked CTS finally 不 Dispose 交 GC 注释自知）→code-fix：build 0/0＋docgates 34/34（21s・docgates-442.trx）＋全量 8336/8336 复验（基线不动・9m21s・wi37c-442.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 观察项：无新修（三条观察项见上——契约臂/注释自知均合理现状不修）。
- 坑：本批无新条。
- 本地已积十三个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百二十五、片443：ClipboardWatcher.cs 深读（用户令「继续，不要我催」）——剪贴板采集/裁决/审计三合一档全档实读零实锤零修（实际 702 行〔rg 数〕）：裁决链（ClipboardCapture）顺序纪律全绿——图片「先解像素→门禁→去重→算身份→落库→最后才写文件」（先写文件＝每次回放落新名字旧文件变孤儿 §3-Q6）＋PNG 先解像素防自回声（系统把 PNG 重排 DIB 字节必不同）＋失败原因进日志（「没人知道为什么没记上不是」WarnThrottled）＋WriteImageEntryAsync 共享落库尾段（P-307 抽出・「身份名字写盘只有一份」＝两套口径自回声配方）＋上限具名参数（位置参数＝串位不报错只少留多留）；拖入族 P-306/P-307 三口不走去抖回声只过同一道策略门（「安全闸门集中在策略层・显式路没有绕过它的能力」）＋文件 join("\n") 与 CF_HDROP 同形＋claimedDropNames 带草稿不落库后补写（孤儿窗口理由）；采集窗口（ClipboardWatcher）——独立 HWND_MESSAGE 不挂托盘（「关托盘≠停采集」）＋WndProc 绝不做 IO（脏位/在途合并・finally 补跑）＋_sharedProc 静态保活防野指针＋_current 刻意不用 GWLP_USERDATA（「一条都不记而界面显示已开始记录」最难查失效）＋TryStart 先派发后挂监听防窄缝（WM_CLIPBOARDUPDATE 不重发）＋Stop 先置停用位收臂 Interlocked 摘句柄再销毁（WM_DESTROY 重入结构上不可能）＋OnWindowDestroyed 只摘状态＋1410 类复用＋句柄比对挡旧窗尾讯全程兜异常；ReadLoop 纪律——「落库前再判」双查 _stopped＋上限现读「不该有重启才生效」＋只记标题正文绝不进日志（「日志会把历史变成明文副本的第二份」）＋自动摘抄臂片390 全链（历史记上后才问・SkippedTargetMissing 收臂・事件回执线程池发）＋Dispose 有意不释放 _writeGate（片428 注释自知）；审计（ClipboardAssetAudit）——ScanAsync 唯一事实源＋启动一件不删「静默批量删除换不回来」＋删除只在 CleanAsync 且不接界面名单删前重扫＋TryDelete 名册构造上删不到目录外＋删不动计 Failed 绝不当清理过＋体积删前取＋null 不许当一切正常＋OrdinalIgnoreCase 同口径；观察项一条不修（ReadLoopAsync finally 补跑 _dirty 裸读——x64 acquire 语义安全・弱内存理论漏一次补跑下条通知自愈・档 x64 only）→docs-only：build 0/0＋docgates 34/34（18s・docgates-443.trx）＋全量 8336/8336 复验（基线不动・7m33s・wi37c-443.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 观察项：无新修（一条观察项见上——x64 安全自愈不修）。
- 坑：本批无新条。
- 本地已积十四个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋本片）——push 待用户令。⛔ push（一事一授权・本片）。



## 三百二十六、片444：Annotation.cs 深读（用户令「继续，不要我催」）——截图标注模型档（680 行〔rg 数〕）全档实读抓到 1 颗 doc 文字笔误修：ThicknessNames 注释「给的⛔ 是念完的三句」的「⛔」误占「不」字位（「给的不是…而是…」句式・全仓 ⛔ 表禁令此处读不通；修＝「给的不是念完的三句」零行为变化）；深读面全绿：判据住模型不住界面纪律贯穿全档（GrabAt/DraggedBy「只吃参数纯函数钉住」——EndDrag 清零再 switch 落 default＝缩放字放大到 6.0 真机日志原件在注释/HandleSlopFor/TransformedPoints/AnnotationTools 分组）；坐标系纪律（选区内物理像素・屏幕坐标或 DIP 都不进模型）；画完即定形＋变换只改 Rotation/Scale 两个量（撤销＝弹末尾・快照路径统一）＋InkOrder 判等有意参与（橡皮重影史）；InkRadius 整数除法只认奇数档「不是笔误」＋InkWidth 预览必须问这里要数（X1）＋序号族半径同源（「半径不足 4 整颗不画＝序号凭空消失」批次 WT 史）；文字变换族全绿（Origin 字块中心/ScalePivot 分开「RF-2 别跟着一起动」/WithScalePivotTowards 钉对面＋折基线/位似用量出的比例不用 Scale/OnCorner 框外半角/GrabAt 顺序刻意/ScaleTowards 分母保护/NormalizeAngle 撤销栈不重复）；i18n 键族交键不交词（WI-36/WI-51/WI-65）＋AnnotationColor.Name 现算（#373）＋Problem() 给原因不给 bool；IsTwoPointTool/EndPoint「永远最后采到那一点」（「松手后图形变得非常小」史）；ThicknessFor 工具分档（荧光×4 马赛克×6「留缝是安全问题」/序号 NumberRadii「这一档从来没被读过」史）；Bounds() 文字 GDI 实测＋RotatedBox 斜外接框＋Number 半径同源；Palette 六色 BGRA 字节序逐一核验全对（Windows 标准色・含黑白）；观察项一条不修（:208-211 行注释混 <para>/<see> XML 标签纯文本显示无功能影响）→code-fix：build 0/0＋docgates 34/34（30s・docgates-444.trx）＋全量 8336/8336 复验（基线不动・9m4s・wi37c-444.trx）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx）——本地 commit 待授权 push
- 观察项：无新修（一条观察项见上——行注释 XML 标签无功能影响不修）。
- 坑：本批无新条。
- 本地已积十五个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a）——push 待用户令。⛔ push（一事一授权・本片）。

## 第三百二十七节 · 片445：CaptureOverlayWindow.Selection.cs 深读（docs-only 收口）

- 本片目标：src\StarMark.UI\Views\CaptureOverlayWindow.Selection.cs（669 行〔rg 数〕）——截图标注的选中/拖动/缩放/旋转交互面，CaptureOverlayWindow 族 12 个 partial 档之一（本片只审 Selection.cs）。
- 深读结论：**零实锤零修**（docs-only）。十面全过：①Grab 枚举归模型（using 别名「政策在界面里测试引不到」・原私有 enum 是「拖动一行字变成放大字号」测不到的一半原因）；②TryBeginGrab 命中顺序全绿（旋转把手→四角缩放→框内移动「反过来四角会被移动整锅吃掉」＋打字/钉点不被抢 RD-1 丢字史＋选择工具整场命中 P-288＋把手先于整场＋组员挪整组＋组外单选让位）；③fresh 语义（:102「首次选中的那一按不算」批次 PV「点一下选中再点一下进编辑」）＋:105 _dragOriginal=WithScalePivotTowards(local)「模型算界面不猜」；④RotateHandle 顶边贴上沿（:127 越顶钳 lift）＋「比较在底图像素层做」（多屏副屏上下错位坑「原点在 0 时两种写法恰好同值，只有多屏才露出来」）；⑤拖动底图一次算＋每帧整块复制＋单条重画「每帧重烤全部＝跟不上手」＋DragTo ~60fps 节流＋「松手 EndDrag 的 Rebake 整帧收准漏的几帧不丢」；⑥EndDrag 先取局部再清零（:195・「松手清零 _grab 被算成拖倍数」史）＋result==original 不制造空历史＋点回去进文字编辑（:210 !fresh && Text）；⑦BandDrag 族 P-288（框可越出选区批次 PU＋Overlaps 圈到就是＋0 条丢选中/1 条塌单选/≥2 一组主选最上 :360 hits[^1]）；⑧DrawSelectionHandles 先清再画「叠两层糊成黑方块」＋组不画把手「画在组上点不动＝第二份事实」；⑨DropSelection「历史一变就必须调」＋EditingText 先 EndTextEditing(commit:false)「把这一笔字写进另一条＝最坏的静默改错」＋SelectAtTap「点了一下就走」（「点了没反应」真机反馈）＋DeleteSelected 组＝橡皮口径一步（撤销一按整组回来）；⑩Rebake 重烤非增量「部分成功结构上不可能」＋编辑中先不烤「红白两层重叠」＋渲染尺寸取底图不取选区（「贴图态缓冲比声明短越界」真机报信）＋失败 ShowError「用户没法发现」＋P-80 落盘 :554 NotePinContentChanged；⑪DrawLive 批次 XU 全链（InkWidth 与落笔同一个数＋Miter 尖刺「预览超出抖动范围」＋AsInked 圆角圆头唯一出口 :636 闸门 PreviewStrokesAreRoundJoined＋WinUI 3 枚举名 CS0103 坑注释＋Band 不再 new Polyline「两处各建圆角只被一处记得」）＋DrawPolyLinePreview 已定实线+光标半透明+顶点白点。
- 观察项：无新修（一条观察项见报告 §831——Line 工具预览走 Band 自由笔分支两点线段同形等价・AsInked 保证同口径・不修）。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误；docgates 34/34（23s・docgates-445.trx）；全量 8336/8336（6m55s・wi37c-445.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults non-trx 0）。
- 下一刀：CaptureOverlayWindow 族余 partial 或候选池续清（rg 真序）：ItemCardActions 664/CenteredDialog 648/ItemCardViewModel 620/WidgetAppearanceEditor 612/SearchPageViewModel 604——行数一律 rg 复核后再排序。
- 本地已积十六个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6）——push 待用户令。⛔ push（一事一授权・本片）。

## 第三百二十八节 · 片446：ItemCardActions.cs 深读（docs-only 收口）

- 本片目标：src\StarMark.UI\Helpers\ItemCardActions.cs（664 行〔rg 数〕）——条目卡操作集中档（打开/笔记/标签/隐藏/置顶/复制链接/复制图片/打开位置/贴桌面/上画板/删行/生命周期）。
- 深读结论：**零实锤零修**（docs-only）。十二面全过：①async void 异常保护纪律全裹（类 doc :17 承诺）——**交叉验证定案**：Open(vm) :96/OpenUriAndReport :110 系 async void 无本地 try/catch，安全经 LauncherEx.TryOpenDetailedAsync 全读定案（主体全 try/catch・:114 catch-all 返回 Error・空 uri→NothingToOpen 前置・协议闸门前置于 try＝Try 前缀名实相符不抛），类 doc 实质成立；②虚拟条目 Id=0 登记族六处口径一致（EnsureRecordedAsync「只登记索引绝不碰磁盘」・真实 Id 回填宿主）；③P-40「0 行防线」四颗（置顶/隐藏/笔记/生命周期）＋异常臂动作词按当前状态反推；④回声登记「先登记再写剪贴板顺序不能反」两处一致＋Flush 纪律；⑤OpenLocation 三道宿主判定（L4 防 NTLM 出网/防 explorer 参数注入/盘上真有）＋「在不在盘上」进线程池（片251）＋CopyUri file:// 双候选「不猜、不静默造路径」；⑥好消息不重复报三处（PinManager 通知卡统一说话/窗开起来本身就是回执/数据广播让行自己消失）；⑦失败分问（OverCeiling 与画板没起来两件下一手）；⑧#51 活动流纪律（空保存不记/RemoveTag 不在库里不记/活动流只反映用户操作）；⑨PA-1「判据只有一份」＋PA-3 SetItemTagsAsync 一次做完（十六次库/半成品标签集注释在档）；⑩Open 收口（剪贴板条目收口一处/板收口「搜到了还得点得开」/TouchOpened 埋点排在启动之前 fire-and-forget）；⑪ReportOpenFailure 只有 MissingOnDisk 递出删行（「删行反而是把用户想开的东西弄丢」）＋每次打不开写日志（坑表 #252 更正在档）＋DeleteFileRow「只删行绝不动磁盘」；⑫i18n 全交键＋CenteredDialog dedupeKey 三处＋ItemTagsChanged 事件 doc 与触发点成对。
- 观察项不修（3 条）：①Open(vm)/OpenUriAndReport 安全系于 Try 前缀契约（现状成立・契约注释在档）；②AddTag 本地拼并集 vs EditTags 读回库 FinalTags（TagItemsAsync 不返回 final＝可用最小口径）；③EnsureRecordedAsync 返 0 六处静默 return（缺业务键罕见路径统一口径）。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误；docgates 34/34（21s・docgates-446.trx）；全量 8336/8336（7m27s・wi37c-446.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults non-trx 0）。
- 下一刀：候选池续清（rg 真序）：CenteredDialog 648/ItemCardViewModel 620/WidgetAppearanceEditor 612/SearchPageViewModel 604——行数一律 rg 复核后再排序。
- 本地已积十七个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6）——push 待用户令。⛔ push（一事一授权・本片）。

## 第三百二十九节 · 片447：CenteredDialog.cs 深读（docs-only 收口）

- 本片目标：src\StarMark.UI\Helpers\CenteredDialog.cs（648 行〔rg 数〕）——屏幕中央独立顶层对话框档（Prompt/Confirm/ThreeWay/Message/ShowContent 五工厂＋主题同步＋拖拽）。
- 深读结论：**零实锤零修**（docs-only）。十七面全过：①类 doc 存在理由（ContentDialog 在 200×150 组件窗被裁掉＋硬性要求三件套）；②去重注册表 lock 全裹＋四入口置顶已有窗返回 Cancelled「调用方据此不执行破坏性动作」；③**MountCore 异常收尾防线**（:491-498「dedupe key 在进 MountCore 之前就登记了…装配途中抛异常若不收尾该 key 永久占位⇒之后每次点同一个弹窗都没反应、无日志」）＋Finish 幂等防重（Closed 已挂后异常双路 SafeClose 安全）；④TrackForThemeSync 放最前（「跨弹窗串色」防线）；⑤主题同步双表＋快照逐窗 try/catch「单个失败不影响其余」＋slot 重放 fallback；⑥Esc 根级隧道（点11·段二：PreviewKeyDown「焦点在窗内任意子元素都先到根・子元素含打开的下拉吞不掉」＋三处史注释）；⑦焦点纪律（危险动作先聚焦取消＋ShowContentAsync 降级链 primary ?? cancel ?? content）；⑧置顶-抢焦点-取消置顶序列「拿到输入焦点后再取消置顶，避免它永远压住其它窗口」；⑨MoveAndResize→SetRoundedWindowRegion 顺序「先裁再缩放会让区域与窗口不符」＋DPI 换算；⑩i18n 全链（defaultText「数据不是标签」⛔ LocMessage「换语言那一刻盖掉他正在打的字」/三颗按钮 null「一颗哨兵两义＝迟早贴错」坑表 #387/SetWindowTitle WI-36）；⑪两族默认约定各自 doc 明示；⑫MakeButton accent 双 Paint；⑬Store 单例缓存注释＋null 回退；⑭拖拽右键放行＋IsInputControl 上溯＋PointerCanceled；⑮DispatcherHelper 三层兜；⑯SafeClose；⑰三段式 Grid「内容再大也不会把按钮挤出窗外」。
- 观察项不修（3 条）：①**BuildWindow :438 `LocMessage? message` 死参数**——签名残迹（方法体零读取・5 调用点 4 传 message 1 传 null），但被 DialogWordGateTests :57 TitleOwners 完整签名字面量＋:98 计数断言 `Equal(3, "LocMessage? message")` 字面钉住＝契约锚点——动它须同步改形状门两处口径（片442「形状门钉住＝非死码不删」先例镜像），留待单独开门；②IsInputControl 白名单含 Canvas＝「有自己的指针语义则拖窗让位」设计决策；③Confirm 族 height 对必填 message 判空纯防御＋两族高度常数并存（排版差异）。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误；docgates 34/34（21s・docgates-447.trx）；全量 8336/8336（13m17s・wi37c-447.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults non-trx 0）。
- 下一刀：候选池续清（rg 真序）：ItemCardViewModel 620/WidgetAppearanceEditor 612/SearchPageViewModel 604——行数一律 rg 复核后再排序。
- 本地已积十八个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab）——push 待用户令。⛔ push（一事一授权・本片）。

## 第三百三十节 · 片448：ItemCardViewModel.cs 深读（code-fix 收口）

- 本片目标：src\StarMark.UI\ViewModels\ItemCardViewModel.cs（620 行〔rg 数〕）——单条结果卡片 VM（搜索/文件夹/标签云/活动/隐藏全页面复用）。
- 深读结论：**1 颗行为级实锤修**（code-fix）。**SameDisplayContent（:80-98）漏比 _item.Lifecycle**——自述口径「屏幕上有的颗颗都不能少」，但片371（P-327 ㉚）加的生命周期徽标（HasLifecycleBadge/LifecycleBadgeText・v17）上屏却不在 P-48 对账比较清单 ⇒ 跨卡实例标注生命周期后搜索页整跑判定「没变」复用旧卡＝「刚标了档名、屏上还是旧徽标」陈旧档；链条定案：SearchResultsMinimalDiffGateTests 字段循环先例注释直接点名这一族（片298 Health＋片357 AutoTagged 都是「上屏字段回头补对账」同款——片371 漏第三步）＋ItemRepository.Items.cs 渲染 SELECT 带 i.lifecycle（:43/:190・修之有效）＋相关断言均 Contains（加字段全链不破）；修＝清单补 `&& string.Equals(_item.Lifecycle, other.Lifecycle, StringComparison.Ordinal)`＋形状门数组补 "Lifecycle"＋先例注释（片448 补上清单漏比的这一颗）。
- 十二面全过：①构造时算一次纪律（P-199：_subtitleMessage/_firstSeenStars/_licenseText/IsClipboardImageRow/ClipboardThumb/Activity——「写成 getter 就是历史页一次几百张每格重解 extra_json」）；②判据只有一份（IsImageOf「与仓储轮转分桶同一句」/CanCopyAsImage「菜单两处读同一属性」/CanPinAsImage 可见性与可点性两件事＋「构造算好的位不新增盘查」/CanDeletePermanently 含 source「能删与删得掉必须是同一个判据」）；③动作名归属（PinImageMenuText「菜单项的名字只有一个主人」/DeleteMenuText「两者分开才不会文案写着删历史点的却是文件行」/OpenMenuMessage WI-61d 交键不交字「⛔ 把选好的字交出去语言就被定死」）；④i18n 交键族（四颗按钮字 WI-67「交键＋实参，字由 getter 现取…换语言不重念但念的是当前语言——之前写死中文英文界面一行汉字」＋StaleTip null 语义＋探针分型不念「可能」）；⑤徽标噪音纪律（正常卡零徽标「几百张列表里那才是常态」/同一句话不出两个出处×3/正常态全员挂签＝噪音）；⑥镜像判据族（五颗 star 专属＋三颗放宽「所有真入库行」各自 doc 说清理由＋CanAiSummary「未配照常给入口：点开是还没配好的回执」）；⑦PreviewDedupeKeyOf 静态单源（P-48「两处各写一份尺就会分岔」）；⑧BuildClipboardThumb 成因不混（「extra 读不出名字不许冒充文件没了」＋回退必须 stat＋DecodePixelWidth「4K PNG 按原尺寸解码一张几十 MB」）；⑨IsPinned 构造映射史；⑩RelativeTime 热榜不显「缺省 0 印成 1970」＋SizeText has-value「0 字节也显示 0 B」；⑪SetTrendingState 宿主回填；⑫ApplyLifecycle 写后即时同步。
- 观察项不修（1 条）：SetTrendingState 无幂等短路（SetCollected 有 :346）——热榜宿主整批覆写语义，多余通知无害。
- 验证插曲：build 三度超时（420s/900s/单工程 420s 零输出）——诊断定案＝真编译慢非死锁（前三片 docs-only 增量秒过；本片改 .cs 触发 StarMark.UI 全量重编＋XamlCompile 全冷＋机器偏慢）；杀残留 VBCSCompiler＋清 tmp 后 25 分钟预算 sln build 一次过。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误；docgates 34/34（33s・docgates-448.trx）；全量 8336/8336（6m55s・wi37c-448.trx・基线守恒・新 Lifecycle 断言绿）；擦屁股（build-server shutdown 先行→tmp 0・TestResults non-trx 0）。
- 下一刀：候选池续清（rg 真序）：WidgetAppearanceEditor 612/SearchPageViewModel 604——行数一律 rg 复核后再排序。⚠ 机器偶发偏慢（本片全量 13m17s→6m55s 波动）——build/test 超时预算放宽（build 25 分钟・全量 20 分钟）。
- 本地已积十九个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b）——push 待用户令。⛔ push（一事一授权・片448 已收口）。

## 第三百三十一节 · 片449：WidgetAppearanceEditor.cs 深读（自主续片「jx」）——1 颗 doc 结构实锤修（MakeWindowDraggable 双 summary 残迹）

- **HEAD＝本片 commit**（片449・doc-fix・未 push）；工作区将干净；tmp 0・TestResults 只留 trx 55（docgates-449.trx＋wi37c-449.trx 在列）。
- 审计对象：src\StarMark.UI\Views\WidgetAppearanceEditor.cs（612 行・Views 直下无 xaml.cs 后缀・路径勘正在案）——组件右键「外观…」独立顶层编辑浮层，全档实读收口。
- 档骨架：WidgetAppearanceEditorResult readonly struct（Saved=true 持久化 Override/全 null=清除；false 取消已还原）；ShowAsync 双回调分离——livePreview 四件套重挂＋liveTextPreview 仅文本缩放单独一路（「拖字号滑杆若走 livePreview 组件会顺带重铺背景＝改字号却把背景色改了」；未传回退）。
- 全绿面（要点）：八字段工作副本 null=跟随全局；取消还原；IsDirty 才确认；Esc 带确认取消＋win.Closed 成对退订＋tcs 防重入；恢复全局下标不写死（两处问同一份清单）＋suppressSliderReset 屏蔽滑杆回写；**i18n 三族**＝常驻 LocText/当场算自订阅 RebuildWords/读数 ⛔LocText 现算（判据「同一颗元素是否被别人改写」「是否常驻」全档一致）；ComboBox 数据项+LocOptionTemplate（坑表 #272/#275）；六档材质词不另立（WidgetMaterialWords.SixTiers・坑表 #290）；滑杆量程共用 AppearanceSettingsPolicy（「两扇窗两段互相认不出的范围」）＋文本缩放 ±0.03 吸附；ScrollViewer 直接宿主（StackPanel 无限高度裁切底部按钮旧坑）；主题时序（Apply 必须等 Content 设好——「过早调用正是始终为深色的根因之一」）；760×660+DPI+owner 居中+圆角裁剪顺序+置顶抢焦点取消置顶；EffectiveTheme 跟主窗实际主题；FinishOk AllNull→null 清除。
- **实锤 1 颗（doc 结构・已修）**：MakeWindowDraggable 双 summary 并排——旧「编辑器顶部的可拖拽标题栏」（:530-531・描述已被 :406「不再设单独的拖拽标题栏」替代的旧实现）vs 现行「让整个窗口可拖拽移动（替代单独的拖拽标题栏）」（:532-535）——片442 同款结构病；rg 无形状门钉；修＝删旧残段两行。
- 观察项 4 条不修：①Brush() 不经 Paint 不登记 slots＋TrackForThemeSync 正常取空表（跨弹窗串色仅 CenteredDialog 工厂段异常极端窗口＝该档已知观察面镜像）；②EffectiveTheme 双实现（CenteredDialog 磁盘+Resolve vs 本档主窗实际+磁盘回退・殊途同归）；③MakeWindowDraggable/IsInputControl 与 CenteredDialog 第二份同源实现（自知・收拢是重构非实锤）；④ShowAsync 无 dedupeKey 防重开（双开打架罕见・调用方可防）。
- 验证插曲：两次 Select-String 零输出＝中文本地化输出不带小写 "passed"（「已通过!」），改取尾部即实——非故障。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误（32.53s）；docgates 34/34（14s・docgates-449.trx）；全量 8336/8336（4m22s・wi37c-449.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 55）。
- 下一刀：候选池续清（rg 真序）：SearchPageViewModel 604——行数一律 rg 复核后再排序。
- 本地已积二十个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a）——push 待用户令。⛔ push（一事一授权・片449 已收口）。

## 第三百三十二节 · 片450：SearchPageViewModel.cs 深读（自主续片「jx」）——1 颗行为级实锤修（OnGlobalTagFiltersChanged 清到最后一个标签的浏览态不重搜）

- **HEAD＝本片 commit**（片450・code-fix・未 push）；工作区将干净；tmp 0・TestResults 只留 trx 57（docgates-450.trx＋wi37c-450.trx 在列）。
- 审计对象：src\StarMark.UI\ViewModels\SearchPageViewModel.cs（604 行・rg 复核）——搜索页 VM（对应扩展搜索框+结果列表），全档实读收口。
- 档骨架：RunOnUi 调度纪律（DI 捕获 DispatcherQueue・防 RPC_E_WRONG_THREAD）；搜索三入口——键入 150ms 合并窗口（两条不变式：跑最后一次那句＋被更晚键入顶掉本轮作废）、显式动作 CancelPendingTypingSearch 抢先整跑、加载更多 append。
- 全绿面（要点）：_searchCts 先 Cancel 旧再 new 新＋token 双检；浏览态判定（append 双保险）；filter 构造（语言 file 豁免/生命周期 ⛔file 豁免〔片372〕/空数组 null 化）；追加页预览去重键挡切片边界重复；**P-48 对账复用**（reuse+SameDisplayContent+复用只换 HighlightQuery+同键第二条不复用+三集合 SyncByReference・片212）；SyncByReference 增量对齐；语言聚合仅未过滤时重建+追加页不重建；EmptyHint 五分支（槽递键与实参・WI-67 片9b）；失败清场走 SyncByReference 对齐空表+P-56 带原因下一步；Reset 语言复位（本地）/标签不清（主源在导航栏）/CurrentLifecycle 主源 Main（MainWindow.Search.cs:365-366 下发・Reset 不清＝刻意）；TagFilterChip 非死码（三处 DataTemplate+TagChipDeferralGateTests 钉形状）；DI 单例（App.xaml.cs:294）＝订阅无退订正确；SetFileKinds 片段判等防导航空转；OnItemTagsChanged 仅激活时重搜。
- **实锤 1 颗（行为级・已修）**：OnGlobalTagFiltersChanged `if (Query.Length > 0 || Main.HasGlobalTagFilters)` 只认「有词或有标签」——清到最后一枚标签的浏览态（空关键词）**不重搜**：吸顶条已消失、列表却残留按标签过滤的旧结果直到下次键入；用户在搜索页吸顶 chip 点 ✕ 到最后一枚时亲眼可见「筛选条没了、列表还是过滤后的」；doc 如实记录的是漏的条件非刻意设计；rg 无形状门钉（TagChipDeferralGateTests 只钉 XAML handler 名）；修＝无条件 `_ = SearchAsync()`（有词/有标签行为不变・新增触发仅「清到零」那一拍→浏览腿回全量・幂等）＋doc 更新。
- 观察项 3 条不修：①RemoveItem（唯一调用点 Card_HideRequested 隐藏移除）不更新 HasResults/EmptyHint/CanLoadMore（隐藏最后一条空屏缺「没找到」提示・罕见路径・另有回声反馈）；②LoadBrowseAsync 成功路径用 Clear（浏览腿无 P-48 对账・终态一次性切换闪一次可接受）；③旧 _searchCts Cancel 不 Dispose（GC 可回收・.NET 惯例）。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误（1m13s）；docgates 34/34（16s・docgates-450.trx）；全量 8336/8336（4m35s・wi37c-450.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 57）。
- 下一刀：候选池续清（rg 真序）：AnnotationPainter 331/AnnotationHub 327/AnnotationStage 198（Annotation 族）——行数一律 rg 复核（⚠ 上批 rg 探测 src\StarMark.UI\Painters/Media 目录零命中——续池前先 glob 定真实路径）后再排序。
- 本地已积二十一个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe）——push 待用户令。⛔ push（一事一授权・片450 已收口）。

## 第三百三十三节 · 片451：AnnotationPainter.cs 深读（自主续片「jx」）——2 颗 doc 结构实锤修（DrawNumber 错挂 summary＋Arrow 双 summary）

- **HEAD＝本片 commit**（片451・doc-fix・未 push）；工作区将干净；tmp 0・TestResults 只留 trx 59（docgates-451.trx＋wi37c-451.trx 在列）。
- 审计对象：src\StarMark.Core\Capture\AnnotationPainter.cs（331 行・rg 复核）——把标注画进 BGRA 缓冲的纯托管像素运算档（文字臂交 GDI），全档实读收口。
- 档骨架：四个落点（复制/存图/贴图/识字）吃同一份 BGRA・「渲染路径必须可断言」；**输入缓冲一律不改**（Render 先 Clone——预览反复重烤靠这份不变式）。
- 全绿面（要点）：Render 参数校验＋Clone；Paint 双臂（Problem() 前置「静默跳过等于让用户对着少了字的图猜」・返回 LocMessage? 交 CaptureFailureException 构造内 reason.Render() **当场念定格**＝✅WI-65 片3・P-184 口径 doc 与实现一致已查证）；Transform 一次落地；far=points[^1]（「第二个元素只是按下后第一次移动＝针尖大的框」）；**半透明 painted 掩码**（Pen/Highlighter/PolyLine「每个像素只混合一次」防深浅不匀）；半透明色唯 Highlighter 专用（Annotation.cs:502 查证）＝掩码覆盖正确；MosaicBrush 固定网格对齐（可重复・不错开成噪点）＋touched 防重＋只碰中心落在圆里的格子；Pixelate 平均色（「真打散不是高斯模糊」）；Ellipse 周长采样 Clamp(64,4000)；Radius 单源 InkRadius（批次 XU）；Write/Blend (uint) 双向越界＋alpha=255（「PNG 上多出一个透明洞」）＋精确 /255；HitTest 逆序＋Bounds 唯一说法。
- **实锤 2 颗（doc 结构・已修）**：①DrawNumber 头上挂「矩形轮廓：四条边各一条线段…」＝RectangleOutline 的 doc 串门（本尊裸奔・DrawNumber 自缺 doc）——片439「孤儿 doc 串门＝修」口径；修＝summary 移回本尊＋DrawNumber 补如实 doc（实心圆底不走混合＋白色编号居中＋NumberRadius 单源 WT）。②Arrow 双 summary 并排（两句都活互补但 XML 单 summary 惯例违例・第二段 IDE 提示丢失）——片442/449 双 summary 口径（两句都活也修・合并保全文非删旧）；修＝合并成一句。rg 无形状门字面钉（CaptureOverlayGateTests :815 SourceGate 钉 DrawNumber 方法体・修 doc 无碍）。
- 观察项 1 条不修：Rectangle/Ellipse/Line/Arrow 臂无 painted 掩码（色带 alpha<255 会深浅不匀）——半透明唯一路径＝Highlighter 专用・取色器只出不透明色＝现状不可达。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误（1m12s）；docgates 34/34（14s・docgates-451.trx）；全量 8336/8336（5m43s・wi37c-451.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 59）。
- 下一刀：候选池续清（rg 真序）：AnnotationHub 327（src\StarMark.UI\Services\）→AnnotationStage 198（src\StarMark.Core\Capture\）→Annotation.cs 680——行数一律 rg 复核后再排序。
- 本地已积二十二个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e）——push 待用户令。⛔ push（一事一授权・片451 已收口）。

## 第三百三十四节 · 片452：AnnotationHub.cs 深读（自主续片「jx」）——1 颗 doc 结构实锤修（Apply 双 summary 残段）

- **HEAD＝本片 commit**（片452・doc-fix・未 push）；工作区将干净；tmp 0・TestResults 只留 trx 61（docgates-452.trx＋wi37c-452.trx 在列）。
- 审计对象：src\StarMark.UI\Services\AnnotationHub.cs（327 行・rg 复核）——屏幕标注系统唯一裁判档（架构 §3.1），全档实读收口。
- 档骨架：三条硬规矩（①只有 Raise 改会话态・转移表在 Core；②四件副作用固定顺序——「顺序写反过一次就是一次真机回归」；③每帧只在一处对账）。
- 全绿面（要点）：Raise 非线程序回主线程；Backdrop 分派前置（不进 Move 态表・单源在 Core）；Sheet 期间故意继续注册＋回执（「摘掉就成了哑键」）；背景态闸门拦＋可见原因；_boardBeforeSheet 存/清；Apply 失败回退 Stage=from（Notice 保留 OpenBoardHost 的句）；Apply 四步固定顺序＋Idle 收宿主 Backdrop 复位；ToggleBackdrop 板子没开先开＋开不起来不重复播报；ApplyBackdrop 先落地再补鼠标事件；EnsureIdle 收尾重看状态（真机「用户关画布反手开了一块板子」）；EscapeBoard 两级＋default 无事发生；HotkeyUndoRedo 判据只有一份（InkRouting・「撤错东西比撤不动糟得多」）；AuditFrame 三件事（QuickPressInFlight 豁免〔批次 WO〕＋重排臂节流 2s＋让位臂白板先放下再交「两句都是真的」＋_yieldedTo 只说一次）；ReapplyHotkeys 只重投影不改绑定；Report 三层兜；Notice 交 LocMessage（WI-51・坑表 #276）。
- **实锤 1 颗（doc 结构・已修）**：Apply 双 summary——残段（:120-122）首句与完整版（:123-133）逐字相同＝改 doc 追加新 summary 未删旧（片442/449 同款）；CanvasWiringGateTests :619 SourceGate 钉 Apply 方法体（不含 doc・修无碍）＋:624 行注释引用「一按 F1 就全没了」在完整版 para 保留；修＝删残段三行・完整版独占。
- 观察项 3 条不修：①EnsureIdle 的 CancelActiveSession 同步性依赖（真机复现修过的路径＝信任）；②AuditFrame 重排臂 IsKnown 不记节流（常态无需记录）；③Raise 失败路径 StageChanged 仍广播 from 态（无谓无害）。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误（1m42s）；docgates 34/34（15s・docgates-452.trx）；全量 8336/8336（4m29s・wi37c-452.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 61）。
- 下一刀：候选池续清（rg 真序）：AnnotationStage 198（src\StarMark.Core\Capture\）→Annotation.cs 680——行数一律 rg 复核后再排序。
- 本地已积二十三个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513）——push 待用户令。⛔ push（一事一授权・片452 已收口）。

## 第三百三十五节 · 片453：AnnotationStage.cs 深读（自主续片「jx」）——零实锤零修（docs-only）

- **HEAD＝本片 commit**（片453・docs-only・未 push）；工作区将干净；tmp 0・TestResults 只留 trx 63（docgates-453.trx＋wi37c-453.trx 在列）。
- 审计对象：src\StarMark.Core\Capture\AnnotationStage.cs（198 行・rg 复核）——会话态四态＋事件七事件＋转移函数与读法三合一档，全档实读收口。
- 全绿面（要点）：Move 表五臂纯函数（ToggleBoard 哑键回执/GivePointerBack/TakePointer「Idle 里按它不该凭空开出一块板子」/BeginSheet 幂等/EndSheet「路过第二次的收尾不能把 Board 子态改写成快照」/)=>from 兜底）＋「不合法组合一律返回原态而不是抛」；GlassVisible＝IsBoard（「消重影的那一刀」）；BoardStripVisible（验收用例 1）；QuickDrawReads＝BoardPenetrating only（C2「同一按两家用」）；IsBlockedByBackdrop（方向判据写在 Core・批次 WF-1）；ReasonBlockedByBackdrop 键＋实参（✅WI-36 同口径・批次 WI-51 P-180）；PointerConsequenceOf「同一枚的两面」；BackdropTargetOf「同一条知识的两面」；NeedsFrameAudit＝IsBoard；PickPersistentPen 删除史注释在案＝改判记录；测试覆盖面确认（AnnotationSessionTests 三臂单测等六档以上）。
- **实锤：零颗**。doc 结构全档 XML 干净（无双 summary 无串门・逐枚举值逐方法有 doc）。
- 观察项 1 条不修：NeedsFrameAudit 不含 Sheet 态——Sheet 期间玻璃/工具条双不可见＝无对账对象・设计成立。
- 交叉验证：片452 AnnotationHub 审计面与本档逐条对得上（Raise :90 分派前置＝_=>from 一致；:96 Sheet 回执＝Move 表 Sheet→Sheet 一致；ApplyBackdrop :192；AuditFrame :287 同一枚知识）。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误（1m32s）；docgates 34/34（19s・docgates-453.trx）；全量 8336/8336（6m17s・wi37c-453.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 63）。
- 下一刀：候选池续清（rg 真序）：Annotation.cs 680（src\StarMark.Core\Capture\）——Annotation 族四档收尾后另开新池。
- 本地已积二十四个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef）——push 待用户令。⛔ push（一事一授权・片453 已收口）。

## 第三百三十六节 · 片454：Annotation.cs 深读（自主续片「jx」）——2 颗 doc 实锤修（枚举 doc 谎句＋「直径」行内注释措谎）

- **HEAD＝本片 commit**（片454・doc-fix・未 push）；工作区将干净；tmp 0・TestResults 只留 trx 65（docgates-454.trx＋wi37c-454.trx 在列）。
- 审计对象：src\StarMark.Core\Capture\Annotation.cs（680 行・rg 复核）——标注模型档全档实读收口。**Annotation 族四档收尾**（Painter 331/Hub 327/Stage 198/Annotation 680 全审毕）。
- 档骨架：坐标系「选区内物理像素」＋「画完即定形＋移动/缩放/旋转只改变换量不改点集——撤销走同一条快照路径」＋「逐顶点改形不做」。
- 全绿面（要点）：Order 判等有意（橡皮 HashSet 重影史）＋InkRadius 只认奇数档「改它等于改所有已存贴图的观感」＋InkWidth（批次 X1）＋MinNumberRadius=6（WR→WT「半径不足 4 整颗不画＝凭空消失」）＋Origin/ScalePivot 分离（RF-2）＋**WithScalePivotTowards 基线折叠**（「先拉左边再拉右边连两下就跳，真机撞得到」）＋HandleSlopFor 短边 1/4 可测判据＋OnCorner 文字框外半角（「22px 行字被四角吃掉」）＋GrabAt 顺序（片445 一致）＋**DraggedBy 纯函数**（批次 NF 日志原件「Move font 22→132」）＋TransformedPoints 位似按量出宽高比（「字体宽度对倍数不是完全线性」）＋ThicknessFor 荧光×4/马赛克×6（「涂敏感信息留缝是安全问题」）＋IsTwoPointTool/EndPoint 末点（「松手后图形变得非常小」史）＋Problem 六判据键＋实参（WI-65 片3）＋ToolName 唯一名字表（§3.4）＋ToolNameKey 交键（WI-51・WI-36）＋ToolHint 可空＋ArrowBarbs 翼长随线宽（片451 一致）＋Bounds 文字 GDI 实测+RotatedBox＋Number 半径同源＋Mosaic pad。
- **实锤 2 颗（doc・已修）**：①AnnotationTool 枚举 doc 谎句「顺序就是选择栏里从左到右的顺序」——UI/画布全读 Shapes/Brushes 数组序（ToolBar.cs:95・CanvasInk.cs:79 查证），数组按 Snipaste 对齐（:59）重排后枚举序（Mosaic、Text、Number）与栏序（Text、Number、Mosaic）脱节＝doc 声称不存在的语义；修法判定：行为正确＝doc 谎改 doc（非 WI-82 反例；重排枚举无序列化面收益但风险倒挂）；修＝「条上从左到右的顺序由两张数组的顺序说，枚举本身的声明顺序不承载它」。②ThicknessFor :444 行内注释「序号点的直径」vs :119/:437/:460 三处「半径」＋单位键 anno.unit.radius——行内注释措谎；rg 全仓唯一无钉；修＝直径→半径。
- 观察项 1 条不修：Bounds pad 用 Thickness 恒 ≥ InkWidth＝刷新范围稍保守无碍。
- 坑：本批无新条。
- 验证：build 0 警告 0 错误（3m19s）；docgates 34/34（41s・docgates-454.trx）；全量 8336/8336（8m37s・wi37c-454.trx・基线守恒）；擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 65）。
- 下一刀：Annotation 族四档收口——另开新池（rg 真序复核后排序续池）。
- 本地已积二十五个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d）——push 待用户令。⛔ push（一事一授权・片454）。

## 三百三十七、片455：CaptureOverlayWindow.Pin.cs 深读（自主续片「jx」）——贴图态档全档实读零实锤零修（574 行〔rg 数〕）：贴图全链纪律全绿——拖拽（BeginPinDrag/PinDragTo）＝窗口矩形＋光标物理坐标两份快照每帧重算（「增量累加会抖」MZ 口径）＋全程物理像素（「拖到另一块缩放不同的屏上就越来越偏这一类错误结构上不存在」）＋PinOrigin 收边（「不许整块丢光」）＋_lastApplied 去重挡重复 SetWindowPos＋条子另一扇窗 FollowBarToImage 跟上＋换屏 RefreshScaleIfChanged→RelayoutContent；SetMonitor 贴图态选区恒等于本窗矩形（「留着旧矩形＝笔迹整体平移＋InsideSelection 一路报 false」）；滚轮（Root_PointerWheelChanged）贴图态专属＋**手上未完成一笔时不改**（_stroke/_polyLine/_dragOriginal/_draggingPin/_editingText 五态挡「那些点按旧倍率换算中途改＝正在画的那一笔跑偏只在松手合成后才看得见」）＋Shift+滚轮＝透明度 0.1 步进 Clamp(0.1,1)（Snipaste 同款）＋角标念 NextZoom（「窗不动角标仍要说清现在几倍」）；ResizePinAnchoringTopLeft 钉左上角（PJ「绕中心缩放让整块图跑出屏幕」）＋PinPixelSize→ApplyPinWindowRect→RefreshScaleIfChanged（「收边可能把图推到另一块屏」）→RelayoutContent→NotePinStateChanged 落盘；SyncBadge 复用 SizeChip（「另起一块只会多一处要维护的浮层」）右下（「左上一个角标会把最右那几颗挡住」）＋穿透提示留图上（「这张窗收不到鼠标时用户若不知道 F5 就只剩托盘关掉全部这一条粗路」）＋100% 无穿透＝Collapsed；IsClickThrough/IsHidden 真值住窗上（S4-③「名册只存全体开关会说谎」）；ApplyClickThrough 失败不静默＋穿透收条子（「窗收不到鼠标那条悬停才收起的条子会一直压在画面上」）；Present 原生 ShowWindow 兜（D4「WinUI 的显示调用在 owned 关系上不可靠」）＋条子跟着回来（「只亮回画面＝用户得靠鼠标恰好划过画面才找回按钮」）；HidePin 连条子一起收（「SW_HIDE 不会带着它消失——图没了菜单栏还赖在屏幕上・topmost 谁也盖不住点不掉」）；Root_PointerEntered/Exited 进窗现条＋高亮边框・出窗收——Armed/_editingText/_polyLine/_selected 四态不收（「选了笔、正在打字、折线没收口、已选中要拖——条子半路消失比看不见更烦」）；BeginAdjust/AdjustTo/EndAdjust 改框快照重算＋EndTextEditing(commit:true) 先落笔（「输入框开着挪框字悬在半路最难收拾」）＋批次 PU 活更新＋EndAdjust 节流吞尾帧→Rebake 补；ConfirmSelection 批次 PU 两阶段分界线（「已画的标注不清——跟屏走」）；BeginStroke **落笔排在命中之前**（「先命中再丢弃正在打的那一行〔commit:false＝丢〕……命中先算落笔可能删一条→下标指隔壁→改这一行变成把字写进另一行＝最坏的一种静默改错」双序史训）＋命中用模型 HitTest（「与点一下就选中同一个式子」）＋空白→新行＋非文字 EndTextEditing(commit:true)＋DropSelection（「起新一笔不再指上一条・选择框挡新形状」）＋Mosaic 起点存两遍（「一个点画两遍・两个重合的点正好糊掉笔尖那一格」）；StartMosaicScratch _scratch=Clone(composed)（「每帧只补新走的那段・不再每帧从底图重烤——一次重烤代价 ∝ 选区面积×已有标注条数」真机「打码速度远落后于鼠标」）＋FlushMosaicScratch memcpy 上传＋PaintPreview Mosaic 16ms 节流上传（「少上传一次不会丢东西——下一帧把之前的段一起带上去」）；ExtendStroke 重复点不追加（「鼠标不动也反复回调・重复点让折线点数爆掉」）＋两点工具覆盖不追加（片454 交叉一致「松手后图形变得非常小」）；EndStroke 点数不足→SelectAtTap（「以前静默丢掉〔点了没反应〕现在改成选中脚下那一条」）＋mark.Problem()→ShowError＋_history.Add＋**Mosaic 不自动选中**（「它是同一块区域反复补几笔的面积笔刷・选中后点住就拖会变成移动整条・正对着 RE-2 修好的点一下就糊一格」）；BakeQuarterTurn 90° 离散旋转＝精确像素重排（「自由角度旋转在 WinUI 上必然四角填黑＋区域裁切・真机大面积黑背景・按用户裁决只留四种姿态」）＋先合成标注再转（「旋转带着标注一起走之后是像素的一部分」）＋BeginEditingExisting（换新源）；BakeFlip 同构；SetOpacity＝SetWindowOpacity＋角标现念＋落盘；ShowPinMenu 九项右键菜单＋穿透切换文案（_clickThrough ? uncross : cross）；P-80 持久化出口 Zoom/Opacity/PinContent/ContentWidth/ContentHeight 五只读；ApplyPersistedState **正门恢复不直写字段**（「SetOpacity/ApplyClickThrough/HidePin 连着条子、角标与系统样式・直写等于恢复一张少一套」）＋NaN/Infinity 防御＋Clamp＋末尾 SyncBadge（「SetOpacity 会把角标切到透明度那一行・恢复完该念的是倍率」）＝片454 P-80 口径一致。观察项 1 条不修：SizeChip 常驻角标＋SetOpacity 角标行用 Locale.Fmt/Locale.T 当场念＝换语言不重贴——rg 实查 CaptureOverlayWindow 族 12 partial 零 Locale.Changed 订阅（对比 Boards/BoardWindow/CalcWidget 等常驻窗全订阅）＝截图/贴图整窗族既有 i18n 缺口（截图窗短命可接受・贴图挂屏中途换语言角标/条子停旧语言），非本片单独修量级，留观察待族级统一裁。条子收起归属已闭环：Pointer.cs:166（工具条状态机）＋Pin 侧 Present/悬停/穿透/藏四出入全对→族内自洽。doc 结构全档 XML 干净。→docs-only：build 0/0（3m27s）＋docgates 34/34（35s・docgates-455.trx）＋全量 8336/8336（8m50s・wi37c-455.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 67）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：Pointer 529→Draw 484→ToolBar 464→xaml.cs 414→Pickers 222→Text 178→Actions 176→History 168→Magnifier 159→AutoDetect 96。
- 本地已积二十六个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7）——push 待用户令。⛔ push（一事一授权・片455）。

## 三百三十八、片456：CaptureOverlayWindow.Pointer.cs 深读（自主续片「jx」）——鼠标链/键层级/坐标换算档全档实读零实锤零修（529 行〔rg 数〕）：按下→拖动→放开全链纪律全绿——Root_PointerPressed **六步分发序**（①边角优先于落笔但框内 Move 不抢「拿着笔按在框内＝挪框，笔永远落不上（真机反馈『点击编辑工具后编辑无效，反而把识别出的框又拖了一遍』的真因）」＋①½选择工具显式选择（P-288 学 Excalidraw・框可越出选区〔批次 PU〕・「贴图态点空白也不再移动整张图——想挪图先收起选择工具」）＋②框内未拿笔先抓标注「点住就拖，一次成」・没笔贴图挪图/截图挪框・拿笔落笔＋③贴图态没有「重新框一块」「落点稍偏（圆角外、边缘那一像素）也不能把底图丢掉——那等于把用户已经画好的标注一起清空」＋④拿笔选区外也是落笔（批次 PU 标注越出选区）＋⑤候选点预填＋⑥手动拖框标注留在屏上）✓；BeginToolStroke **笔种按下那一刻钉进 _strokeTool**「中途换工具不许改正在画的这一笔」✓；BeginCandidatePress **预填是必须的**「纯点击可能一个 Moved 事件都没有，松手时 _selection 若还是 null，『确认候选』就永远走不到」＋CapturePointer 拖出窗界继续收事件＋候选框保持可见 ✓；BeginRegionDrag **正在打的那行字先落笔保住；没收口的折线作废**（文字是内容・折线半截是垃圾两别）✓；Root_PointerMoved 分发序＝pin 拖→擦→组拖→band 拖→单条拖→改框→笔画→折线橡皮筋「看不见『下一段会落在哪儿』，点出来的顶点就不是想要的形状」→选区阶段放大镜/自动检测 ✓；UpdateRegionDrag Normalize 逐帧归一化＋夹回本屏「L1 按『每屏各截各的』处理跨屏拖拽」＋**候选毫级抖动不接管**「拖动一旦成型就接管为自定义范围；这也是 Snipaste 的手感」＋确认过选区又拖新框＝ShowFlatWhileDragging「每 16ms 烤一次 4K 整帧会阻塞 UI 线程，真机反馈『拖框明显卡顿』」✓；Root_PointerReleased P-80 拖动落定落盘＋**松开坐标先于最后一次移动到达**「不能用旧预览结算」（:304-306 再跑一次 UpdateRegionDrag）＋小选区分候选/空白两路「『选区太小』的措辞留给真拖了但太窄的情况」＋**贴图与识字放开即答案**「不必再让用户多点一次按钮（Snipaste 的 F3 同理）」✓；OnDoubleTapped **标注阶段双击一律不做全局动作**「『我还没弄完，图没了』」＋折线双击收笔＋贴图双击隐藏＋选区阶段双击复制（没框取本屏）✓；Root_RightTapped 截图右键＝这一屏不截/贴图右键菜单 ✓；Root_KeyDown 层级纪律——_editingText Enter/Esc 兜底（RD-1「焦点没真的落进输入框」）＋**Ctrl+Z/Y 编辑中让 TextBox 原生撤销**「否则历史回滚后编辑中的 index 失效、编辑框与画面错乱」（不设 Handled 放行）＋**Ctrl+S 编辑中先提交再保存**「否则保存结果会缺正在编辑的文字」＋折线 Enter/Esc＋方向键两态分流（未确认＝移/缩选区〔Shift=缩放〕・确认后＝移标注〔Shift=10px〕）＋**Delete/Back 编辑中不放行**「真机反馈『在编辑里按 Backspace，上一次编辑的文字整个没了』……一次按键删掉一整条，比删不干净严重得多」＋**Esc 分级**「一次误按收掉一层，不跳底」（贴图：选中→选择工具→关；截图：笔→选择工具→整场）＋Enter 按当前链交出去＋Ctrl+C/S/Z/Y/Z+Shift ✓；NudgeSelectedMark 判空完备（:95 组臂 Count>1・:110 单条臂 `is not int idx || idx<0 || idx>=_history.Count` 判空＋边界・History.cs:74-114 实读）＋步长按屏幕像素定再换算「贴图缩到 0.2× 时按一下方向键几乎看不见动（Snipaste 的手感是『按一下动一格』）；放大 5× 时反过来会窜格」✓；坐标换算四件——ToPhysical「先乘本屏缩放，再加本屏原点」＋ToLocal **两态原点不同**「批次 PU 起两态的原点不同：截图态＝整帧左上角（标注跟屏走、可以越出选区，选区只是最后裁剪的记号）；贴图态＝贴图左上角，且『显示像素』与『底图像素』差一个 zoom，要除掉——不除就是 2.5× 的贴图『鼠标明明在字上、笔落在字外』」＋`?? physical` 防御（贴图 _selection 理论恒非 null）＋LocalToDip 对称回换＋**SlopInSource**「**容差是手感量，只能按屏幕定**：贴图放大到 5× 时 8 个底图像素＝40 个屏幕像素（在角把手附近随手一点就误判成抓把手），缩到 0.2× 时又只剩 1.6 个屏幕像素（那颗 6 DIP 看得见的小方块机械地抓不到）」＋「截图那条链 _sourceScale 恒为 1 ⇒ 换算结果与常量一字不差，现行为零变化」✓。观察项 1 条不修：**贴图态悬停无光标形状反馈**——Pointer.cs:227 `else if (!_pinned)` 非贴图才调 UpdateHoverCursor＋Draw.cs:194 OverSelectedMark `_pinned` 排除＝贴图态选中标注悬停把手不显示拉伸光标（截图态批次 PV 有），拖拽功能本身在（press 侧 TryBeginGrab）；rg 报告/交接无前录・无真机反馈在案，留观察。doc 结构全档 XML 干净（:469 Windows.UI.Core 撞名行注释有据）。→docs-only：build 0/0（2m41s）＋docgates 34/34（22s・docgates-456.trx）＋全量 8336/8336（7m44s・wi37c-456.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 69）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：Draw 484→ToolBar 464→xaml.cs 414→Pickers 222→Text 178→Actions 176→History 168→Magnifier 159→AutoDetect 96。
- 本地已积二十七个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c）——push 待用户令。⛔ push（一事一授权・片456）。

## 三百三十九、片457：CaptureOverlayWindow.Draw.cs 深读（自主续片「jx」）——落墨/条子窗/序号/橡皮档全档实读零实锤零修零观察项（484 行〔rg 数〕）：折线/进入编辑/压暗分工/条子窗三通知点全链纪律全绿——PlaceVertex「**直线只能一段，而『沿一条边界描一圈』是截图标注最常见的指示**（真机反馈点名缺它）」＋首点 DropSelection（「把手也会被 DrawLive 抹掉」）＋重复点不追加 ✓；FinishPolyLine 顶点不足两个不算一条「那只是一个点，画出来什么也指不了」＋`_selected = _history.Count - 1`「与 EndStroke 同一口径：刚画完的那条立刻可挪/可缩放」✓；BeginEditingExisting 就地编辑贴图第一帧「之后所有编辑动作与截图时**走的是同一批代码**（八种笔、文字、撤销重做、马赛克增量、复制存图识字）」＋**历史在这里清空**「贴图拿的是一份新底图（旋转/翻转烘焙后同理），旧标注已经烤在像素里；截图态确认选区不清历史（标注跟屏走），所以清不清是调用方的事，不放进 EnterEditing」（职责边界・片455 调用交叉一致）✓；EnterEditing **selection 必须落进 _selection**「候选窗口点击把框直接递进来——不落的话 _selection 保持 null，之后每一按都判不出『在选区里』（真机反馈『点击候选无反应、只能一直拖框』就是它）」＋内容层铺满整扇窗「标注跟屏走、可以越出选区，不再按选区裁一小块摆——选区外的压暗改在合成图里烤（XAML 压暗层会盖住越界的标注）」＋选区框常驻（真机史「框选会出现无框的情况」）✓；DrawSelection **压暗层分工**「确认选区且不在拖框时，压暗烤在合成图里，XAML 这四块必须收起（否则叠在烤好的压暗上再暗一遍，还会把越出选区的标注一起盖掉）」＋`dim = !_annotating || IsFrameDragging` ✓；UpdateHoverCursor `_lastCursor` 去重「形状没变就不重建，PointerMoved 每帧都路过这里」✓；ShowFlatWhileDragging/RestoreComposedVisual ReferenceEquals 去重＋「拖动全程零整帧重烤」＋代价自知「越出选区的标注被 XAML 压暗暂时盖住（瞬态）」✓；**条子窗三通知点**——SetBarVisible「收起／展开的**唯一出口**：……一扇量出来是 0 的空窗停在原处，看不见却会把那一块的鼠标吃掉（WinUI 3 的 Border 没有 IsVisibleChanged 可订阅，所以收与展一律走这里，不留第二条路）」＋FollowBarToImage（几何写点：「真机反馈：『菜单栏已和贴图分离，但无法随着贴图位置变化而改变位置』……**两扇窗之间没有自动同步，谁改了谁得叫上它**」＋「刻意不走整条 PositionBar：拖动每一帧都进来，那条会连带 UpdateLayout（拖动期禁整帧重排，PV/WG 的教训）」）＋ReflowBar（内容写点：「真机反馈：『截图贴图的所有菜单功能的二级菜单均会被菜单的高度限制遮挡……』搬进条子窗之后 ActionBar 是 Stretch 的……**永远量不出『我变高了』**——SizeChanged 不响」）✓；AttachBarWindow 幂等「一扇贴图只搬一次」＋「**摘下来而不是再做一条**：条上每颗按钮的 Click 直接握着本窗的标注状态……两层事实迟早分岔，分岔的样子是『条上亮着矩形、画出去的是画笔』」＋Closed+=Shutdown ✓；PinWindowRect「窗口矩形＝**画面的矩形，一格不加**」＋批次 WI 史「为条子加高的那一条没有像素可画，屏幕上就是一块黑（真机反馈：『菜单栏还是和贴图同框，会造成局部黑块』）」✓；ApplyPinWindowRect「**唯一的窗口尺寸写点**（尺寸与位置一起定，避免『先缩小再收边』两步各自收边）」＋实测去重 ✓；PositionBar「尺寸按**量出来的** ActualWidth/Height 算：三行都是代码生成的，按写死的数字摆一旦加个工具就会压住选区或掉到屏外」＋「摆位判据在模型里（批次 WQ）」✓；ToInt/PlaceOnCanvas/PlaceByMargin「几何判据一律吃整数」「Grid 里的浮层元素：靠 Left/Top 对齐 + Margin 定位」✓；ShowError **走 LocText**（✅WI-65 片3「交进来的是一颗『键＋实参』，贴的那一发走 LocText——这一行会一直挂着直到下一次落笔/取消选区才收，换语言那一刻它自己会翻（从前这里 ErrorText.Text = 念完的那句就是把语言钉在报错那一瞬间）」——与片455 SizeChip 观察项形成对照佐证：ErrorChip 已修而 Pin 穿透提示未修＝族内 i18n 缺口判定维持）✓；PlaceNumber **编号取「现存最大号+1」**「撤销/删除最大那颗之后再点，Snipaste 的手感是接着已有的号往下走（画 1,2,3 → 撤销掉 3 → 再点仍是 3），全局计数器会让它跳成 4」＋粗细档史「这里从前写死 2……那一档从来没被任何人读过——点了粗档，序号一个像素都不变（真机反馈，批次 WR）」＋「不写 ThicknessForTool：它读 _strokeTool，而序号这一档的量纲与线宽那一档**不是同一个数**（半径 vs 线宽）」（片454 ThicknessFor(Number,{11,15,22}) 交叉一致）✓；橡皮三件 BeginEraseStroke/EraseTo/EndEraseStroke 擦前先落字＋_eraseRemoved 记账＋Begin/EndErase（整段擦除撤销一步）＋while 循环擦穿叠条＋SlopInSource 容差 ✓。疑点全闭环：贴图态 _flatPreview 残留非 null 被两消费点 `_pinned` 挡＝防御在位；PlaceNumber Problem 静默 return＝ThicknessFor 恒合法 Problem 恒 null 死路。doc 结构全档 XML 干净（16 处 summary 单份完整无残段无串门）。→docs-only：build 0/0（2m35s）＋docgates 34/34（22s・docgates-457.trx）＋全量 8336/8336（7m53s・wi37c-457.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 71）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：ToolBar 464→xaml.cs 414→Pickers 222→Text 178→Actions 176→History 168→Magnifier 159→AutoDetect 96。
- 本地已积二十八个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa）——push 待用户令。⛔ push（一事一授权・片457）。

## 三百四十、片458：CaptureOverlayWindow.ToolBar.cs 深读（自主续片「jx」）——工具条/图标族档全档实读零实锤零修零观察项（464 行〔rg 数〕）：条子生成/换工具唯一入口/光标三态/LocJoin 名字串/图标只看图形分得开全绿——BuildToolBar 两轮真机反馈推形状史「先嫌『带文字的下拉太大』（于是全上图标），再嫌『图形一种占一颗太铺开』（于是图形收进一个选择栏，新增折线也不再撑长条）」＋贴图态不显示「再钉一张」（「这张本来就钉着，多一颗只会让人猜那份去哪了」）＋P-82 识字语言选择器挂右键（「条上没有文字，没有第二个可发现的入口」）＋组只在这条带子上（「能无歧义说清『哪一张』的地方就是这一张自己的条子」✅P-260「从前这句让人『点组』，可那颗按钮只有图形一颗面」）＋穿透说明防 WF-1（「说明写错范围会让人以为只有自己手上这张被点穿」）＋:168 撤销/重做/清空初始禁用（启用点 Selection.cs:550-552 交叉闭环）✓；Separator P-288 建议二「从前它上下顶到条的边（Margin 之外没有高度约束）」✓；IconButton **ToolTip＋UIA 名双走 LocText**（✅WI-65 片3「从前 ToolTipService.SetToolTip(button, 念完的那句) 等于把整条的语言钉在建条那一刻」＋「图标做面＝那颗按钮在 UIA 里没有任何可访问名（真机现读：条上 16 颗在树里全是裸『按钮』）……名字复用上面那一句（不立第二份文案）」）＋悬停说明不写进条子（用户裁决「悬停哪颗整条就变宽、边缘跟着跑（贴图态那颗条子因此跳位置）」）✓；BrushTool_Click 用户裁决（批次 WD-6 推翻 PV）「**再点当前这支笔＝收笔**……画完想立刻挪动它，人在鼠标上，不该逼他去摸键盘。浮层只在『选中那一下』弹：再点这一下是收笔，把颜色/粗细浮层又摆回来等于否认他刚做的选择」✓；BrushTool_RightTapped 右键当前已选中的笔＝换颜色粗细（「点按那条按用户要求让给『取消选中』」）✓；SetTool **所有换工具的入口都必须走这里**「先落笔（正在打的那行字、正在点的折线），否则『换了个工具，刚画的东西凭空消失』」＋拿笔即收选择工具（「两者互斥，同时亮着＝『这一按是画还是选』屏幕上说不清」）＋收笔连浮层一起收（「以前 Esc 之后 Flyout 会『点到外面自己没』」）✓；SetSelectTool 与 SetTool 同一收尾（「收起时把框选中的那组一起丢掉：组的下标随历史作废，DropSelection 是唯一出口」）✓；ApplyCursor「没选工具＝十字箭头（用户要的『进入拖动模式』的可见信号）」＋`_lastCursor = null`（「状态变了：下一次悬停判定必须重算形状」）＋三态 Armed→Cross/selectTool→Arrow/else SizeAll ✓；ShapeTip 贴图态 noneMove vs 截图态 noneResize（「贴图态没有『框』可改：未选笔那一按是移动整张图，说明要按它真正的行为写」）＋**ShapeNameList 走 LocJoin**（「串名字那份连接符也交表（capture.bar.nameJoin）——交的是 LocJoin 而不是 string.Join：那样每颗名字被钉在算出它的那一刻，换语言重贴只翻外层，屏幕上剩『矩形 / Ellipse』那种半中半英（先例＝ocr.how.join，规则 #100）」＋「不在这句里再抄一份名字：加一支图形笔时这句话不会跟着变，就成了假话」）✓；GroupTip「组号与张数都从名册现取，不在界面上留第二份（并组之后 tooltip 立刻跟着变）」＋「组名是用户起的那颗数据 ⇒ 原样交实参；而句尾『贴图组』是表里的词，交键」✓；SyncTools「没选工具时图形那颗不许看起来『被选中』：底色是这条链上唯一的『我在哪一态』信号」＋组说明跟着名册（「留着旧的组号，用户就会以为并组没生效而再点一次，第二次会真的又建一组」）＋**sizes 数字串就地 Join vs 名字 LocJoin**＝i18n 划分正确（数字 {2,4,8} 无语言面）✓；图标族全绿——不用图标字体（「缺字会显示成方块，而遮罩窗一按 Esc 就没了……画出来的图元至少几何是自己算出来的」）＋BarGlyphs 共库（批次 WS「从前两边各写一份……任何一边改数字都不会传给另一边」）＋「**每种工具的差异必须只看图形就分得开**：条上没有文字，图标撞车就等于把两个功能摆成同一个按钮（直线与折线的差别刻意做成『一段 / 两段带顶点』）」＋撤销重做「同一支箭头只差方向（形状不一样就会被看成两个不同的动作）」＋选择 vs 箭头「刻意不同形：那颗是『画一根箭头』，这颗是『我指东西』」＋组 vs 打码 vs 复制（批次 WM 图标口径）＋BrushIcon diameter=3+档位×3（直径口径无混）✓；:95 AnnotationTools.Brushes 消费点＝片454 枚举 doc 谎句修查证锚对上；ThicknessForTool 读 _strokeTool＝片457 PlaceNumber doc「不写 ThicknessForTool」交叉一致 ✓。doc 结构全档 XML 干净（22 处 summary 单份完整无残段无串门・⛔ 惯用行注释语义可解）。→docs-only：build 0/0（4m29s）＋docgates 34/34（57s・docgates-458.trx）＋全量 8336/8336（17m49s・wi37c-458.trx・基线守恒・慢波动在 20 分钟预算内）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 73）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：xaml.cs 414→Pickers 222→Text 178→Actions 176→History 168→Magnifier 159→AutoDetect 96。
- 本地已积二十九个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6）——push 待用户令。⛔ push（一事一授权・片458）。

## 三百四十一、片459：CaptureOverlayWindow.xaml.cs 深读（自主续片「jx」）——主档（字段区/双构造器/InitWindow/Settle）全档实读抓到 1 颗 doc 实锤修（两处落点：xaml.cs :204 XML doc 谎句「『收笔回到改框那一态』统一走 Esc」＋Pickers.cs :54 行注释谎句「『收笔』统一走 Esc，与笔类同一口径」——两处都是批次 WD-6 推翻批次 PV 那版「收笔交给 Esc」后未更新的残句：现状笔类＝再点当前这支笔一次即收笔（WD-6 用户裁决）＋Esc，图形类＝仅 Esc（条上那颗再点弹的是选择浮层不承担收笔・浮层里点当前已选中那颗＝SetTool(同款)＝原样保留〔Pickers.cs :52-57 实读核实〕）；两处口径恰**不**同（「与笔类同一口径」为谎）；行为正确＝doc 谎改 doc 对齐现状；rg 无形状门钉）→doc-fix：类 doc 五段全绿——两态共链（批次 PN）＋框选阶段就能画标注（批次 PU Snipaste 两阶段口径）＋生命周期一次性（D3 裁决「常驻隐藏窗池能省几十毫秒首帧，代价是永远有一批顶层窗口挂在每台显示器上」）＋**每条退出路径都必须把会话收干净**（「漏一条就等于把用户摁在一层吃满屏幕的顶层窗里，只能去任务管理器杀进程」）＋预览＝真像素（「预览显示的就是真的会被交出去的那份像素……『预览看着对、存出来不对』这一整类缺陷结构上就不成立，而撤销/清空也只是拿底图重烤一次，不需要任何反向操作」）✓；字段区纪律全绿——**_sourceScale 初始值 1.0 承重**（「截图那条链不经过贴图构造，没有这个初始值它就是 double 的默认 0，而 ToLocal 拿它做除数、SlopInSource 与字号也按它换算 ⇒ 坐标变成 Infinity/NaN 再截回整数，**截图态一条都画不上**（真机反馈『截图时无法编辑』的真因，PM/PN 两批都只盯着『贴图要不要除』，没问过『截图态它是几』）」）＋_history 归属构造时定死（「合成臂、历史深度、跨面撤销都要问『这是哪一面』」）＋**_selectTool 不是 AnnotationTool**（「那颗枚举归模型，每一项都要产标注，『选择』不产——塞进去等于给模型添一支画不出东西的笔。所以这里是界面自己的开关，与 _tool 互斥」）＋SelectionSlop=8「比把手小：点是打在形状上，不是打在小方块上」＋「角点/把手的容差不在这里——那一条跟着形状尺寸收缩，住在模型里（Annotation.HandleSlopFor），因为它能被断言」＋_adjust 快照重算（「贴图那条抖动教训同一口径」）＋_strokeTool RH-3 同族 ✓；截图构造器纪律全绿——HintText 三档走门（「⛔ 在标记上挂默认那句：这一颗元素的名字随状态变，静态键会在换语言那一刻盖掉真话〔✅WI-2n 同一件事〕」）＋**候选窗口枚举必须发生在上屏之前**（「这一步若抛异常，后面 SetWindowPos 已经把窗口摆上屏、名册里却没有它——留下一块看得见、键盘焦点也没挂上的僵尸遮罩」）＋LayerDirector 登记一次做完（「全机唯一的层序写入点」）＋BuildMonitorBitmap 失败→ShowError＋return 不上屏＋Win32 物理像素摆位（「AppWindow 那套按 DIP 算，多屏混合 DPI 时每屏都会算偏」）✓；贴图构造器纪律全绿——归属＝Pin（「截图时画的那些笔迹已经烤进 pixels 里、不跟过来〔§7〕」）＋_scale 先占位后重量（「真实缩放要等窗口就位、知道自己在哪块屏之后才量得到」）＋WS_EX_TOOLWINDOW（「贴图不进任务栏、不进 Alt+Tab」）＋LayerDirector Pin 角色（「绘制态玻璃要压到它之上〔能在贴图上圈注〕，穿透态又得让到它之下〔贴图可点〕」）＋编辑态收起框选辅件（「否则用户会看到一圈根本不存在的边界，接着去拖它」）＋**Activate 抢焦点**（「贴图要能直接按 Esc 关掉〔Snipaste 同做法〕。不激活的话 Esc 永远收不到，而『只能去托盘关掉全部』在贴图铺满屏幕时是最难受的那种死法」）＋Closed+=Unregister ✓；InitWindow 纪律全绿——TextEditor.PointerPressed Handled（「点进输入框不算『在选区里起一笔』……第二次点击进来就会走 BeginStroke → BeginTextEdit → 把刚打的一行清空〔真机反馈『文字编辑无效』的路径之一〕」）＋TextDeleteButton Handled（「否则这一按会冒到 Root 再落一笔/挪框，删除就变成了『删完又画一条』」）＋ActionBar.SizeChanged→PositionBar 重摆（「否则用户得滚一下轮才把整条菜单『叫出来』」）＋**刻意不调 ThemeManager**（「套主题反而会把窗口的 ActualTheme 拉去影响按钮默认前景，出现『暗底灰字』」）＋Closed 钩子（「名册里忘掉它：留一个已销毁的句柄当锚点，玻璃每次定序都会『锚点不可用』而什么都不做」＋Alt+F4 也按取消回报）✓；Settle/CloseWindow/CancelFromService「一个会话只交一次」_settled 挡＋贴图态不交回 ✓；BuildMonitorBitmap Crop 按 CropOffset（多屏帧内取本屏）＋catch→StarLog.Error＋null ✓。doc 结构余面干净（类 doc 五段完整・字段 doc 无残段无串门）。→doc-fix：build 0/0（4m35s）＋docgates 34/34（1m19s・docgates-459.trx）＋全量 8336/8336（13m50s・wi37c-459.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 75）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：Pickers 222→Text 178→Actions 176→History 168→Magnifier 159→AutoDetect 96。
- 本地已积三十个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99）——push 待用户令。⛔ push（一事一授权・片459）。

## 三百四十二、片460：CaptureOverlayWindow.Pickers.cs 深读（自主续片「jx」）——选择浮层/组栏/识字语言栏档全档实读零实锤零修零观察项（223 行〔rg 数・片459 修后 222→223〕）：图形/颜色/粗细/组/识字语言五浮层纪律全绿——ShowShapePicker WI-65 片3 内插串史（「那句『名字：说明』从前是 C# 里的内插串——冒号抄在代码里〔en 该是半角〕，而两颗词在这里就先念完了。现在整句交键，两颗名字作为实参递进去、贴上去那一刻才取词」）＋当前工具 BarChecked 高亮 ✓；ShowBrushPicker 颜色臂 **正在输入的那行字跟着换色**（「否则『选了颜色，字却没变』要用户自己去猜为什么」`if (_editingText) ApplyEditorAccent();`）＋粗细臂直径递增可视化（diameter=3+档位×3）＋Tip 交键四实参 ✓；ShowGroupPicker **整排按名册生成**（「颗上没有一颗是写死的〔批次 WM 的口径：文字与图标一律来自模型，否则加一组就少一颗〕……并完立刻 HidePicker→SyncTools，条上那颗的说明跟着换成新组号；留着旧组号会让人以为没生效而再点一次，那一次会真的又多建一组」）＋组栏芯片 Locale.T/Locale.Fmt 当场念＝**短命浮层同右键菜单判可接受**（点开才出现・点一下就关・秒级生命周期）✓；ToggleOcrLanguagePicker ✅P-82（「候选全部来自 ScreenOcrReader.AvailableLanguages（这台机器装的 OCR 语言包），第一颗永远是『跟随系统』」＋「读写的是**截图那一格**（CaptureOcrLanguage）——这条工具条只在截图/贴图两族上出现，直认流（CaptureMode.Ocr）根本没有这条条子，它的那一格归托盘子菜单管」＋「机器上一个语言包都没有时右键沉默：没有可选项就没有可弹的东西（那颗『识字』点下去自己会报原因）」＋语言标签「系统给的数据 ⇒ 原样上屏、原样交实参，⛔ 在这里翻译或写死任何一门」＋OrdinalIgnoreCase 判当前）✓；GroupChip 「这里**刻意不画图标**：组号本来就是文字（『组 3』画成图形就没人认得出是第几组），而『图标排上不许写死文字』那条禁令管的是主排按钮——这一栏是点开才出现的选项列表，与浮层里的颜色名同类」＋selected＝BarChecked（✅P-82 语言栏与组栏共用「我在哪一态」信号）✓；ShowPicker **摆在条子自己那一行里，不是 Flyout**（「批次 WI 的真机结论：贴图态条子住一扇 33 像素高的独立小窗，而 WinUI 3 把弹出层钉在宿主窗边界内——Flyout 出来只有半截，图形与颜色等于选不了」＋「条子自己排版能自己长高，但**那扇窗不会自己跟着长**……所以每一处开关选择栏都必须叫 ReflowBar」）＋HidePicker 幂等（`if (!_pickerOpen) return;`）＋SyncTools＋ReflowBar ✓。死参数闭环：:206 `_ = anchor;`（「摆位不再按锚点，整条第二行就是它的位置」）——**PinGroupGateTests.cs:152 字面钉调用点「ShowPicker(anchor, row);」**＝契约锚点不删（片447 口径坐实；CaptureOverlayGateTests:774 前缀钉不受影响）✓。doc 结构全档 XML 干净（四段 summary 单份完整无残段无串门）。→docs-only：build 0/0（1m51s）＋docgates 34/34（18s・docgates-460.trx）＋全量 8336/8336（6m00s・wi37c-460.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 77）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：Text 178→Actions 176→History 168→Magnifier 159→AutoDetect 96。
- 本地已积三十一个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1）——push 待用户令。⛔ push（一事一授权・片460）。

## 三百四十三、片461：CaptureOverlayWindow.Text.cs 深读（自主续片「jx」）——文字标注就地输入档（BeginTextEdit/TakeEditorFocus/ApplyEditorAccent/TextEditor_KeyDown/EndTextEditing）全档实读抓到 1 颗 doc 实锤修（178 行・rg 数）：EndTextEditing summary :135-136「commit=false **只用于**换选区」谎句——**事实 false 有两条路**：Selection.cs:444（换选区）＋**Pointer.cs:377 根层 Esc 兜底**（`EndTextEditing(commit: e.Key == VirtualKey.Enter)`：焦点没落进输入框、键落到遮罩层时 Enter＝提交、**Esc＝丢弃**；Pointer.cs:371-373 注释自知有意〔RD-1「文字编辑无效」兜底〕）；且「Esc 是落笔不是丢弃」普遍陈述需限定**输入框里的** Esc（框内 TextEditor_KeyDown Esc＝commit:true 落笔；根层 Esc＝丢弃）——行为正确两入口各有意＝doc 谎改 doc（片454/459 口径）；rg 查「整屏都要作废/Esc 是落笔/只用于换选区」测试零钉→修：doc 改口「false 的路有两条：换选区（整屏都要作废的那条路），以及根层 Esc 兜底（见 Root_KeyDown：那里 Enter＝提交、Esc＝丢弃这一行，焦点失败的异常态里用户的意图是『算了，不编辑了』）」＋框内 Esc 加限定。全绿面：BeginTextEdit 三件事（摆位/字色描边/焦点真落进去）＋改旧字带原文光标末尾＋位置用当下包围盒（TransformedPoints()[0]——可能被拖过/放大过）＋「让位」长在开框这步（赋值序 _editingText→_editingIndex→_editorColourBgra→Rebake——排除只在下标写进字段后生效；两入口原先只画把手⇒旧字与输入框叠成真机两轮「红白两层」）✓；颜色跟这一条自己的（editing?.EffectiveColorBgra ?? ColourBgra）✓；MaxWidth 跟屏收＋换行只由 Enter（XAML AcceptsReturn :83 实证）⛔ 自动折行（「编辑框折了而 GDI 不折，就是两张图」）✓；Clamp 拉回屏内✓；旋转回编辑跟转同角轴＝字块中心✓；字号两层换算（DrawFontHeight×_sourceScale/_scale——「只除 _scale 的话 2.5× 贴图里输入框的字比烤进去的小 2.5 倍」）✓；TakeEditorFocus 同帧 Focus 返 false→UpdateLayout 补→DispatcherQueue 重试 3 次→真拿不到 ShowError（LocMessage「capture.strip.textNoFocus」三语齐 UiStrings :2199-2201）＋`if (!_editingText) return` 防假警报✓；ApplyEditorAccent 全档唯一「用哪个颜色」出口＋近透明底全靠描边（真机「点击后不应出现黄色矩形」）✓；EndTextEditing 改旧字只动 Text 不动变换（with { Text = text }）＋删空＝删那条✓；existing>=Count 防御（历史被动过宁可不改——自愈：_editingIndex 已 null 下次 Rebake 复活）✓；新写 FontHeight=ThicknessFor(Text,_weightIndex) 与开框同数＋构造第四实参 ThicknessForTool 同值一致（**Text ∈ Brushes** Annotation.cs:63 笔组→新写时 _strokeTool=Text→同数）✓；_selected=Count-1 打完即选中✓；:25-27 using Grab 别名＋史注＝族内统一样式（Actions/AutoDetect/Draw/Magnifier/History 同带；CaptureOverlayGateTests:371 ReadOverlay 拼接断言）非死代码✓。→doc-fix：build 0/0（4m04s）＋docgates 34/34（38s・docgates-461.trx）＋全量 8336/8336（6m08s・wi37c-461.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 79）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：Actions 176→History 168→Magnifier 159→AutoDetect 96。
- 本地已积三十二个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f）——push 待用户令。⛔ push（一事一授权・片461）。

## 三百四十四、片462：CaptureOverlayWindow.Actions.cs 深读（自主续片「jx」）——动作条档（五颗按钮/Commit 五落点/FinalPixels 两态两路/OcrLanguage P-82）全档实读零实锤零修零观察项（176 行・rg 数）：五颗按钮单行转 Commit 五落点（Copy/Save/Pin/Ocr/Board）＋Cancel 贴图 ✕＝Close（与 Esc 同一件事）/截图 Settle(null)＋Through＝ToggleClickThrough ✓；OcrLanguage ✅P-82「按截图/识字分别记住」：直认态读「识字」那格（LoadScreenOcrLanguage）、截图/贴图两族读「截图」那格（LoadCaptureOcrLanguage）——与片460 Pickers.ToggleOcrLanguagePicker 口径互证（「直认流根本没有这条条子，它的那一格归托盘子菜单管」）✓；Commit :84 EndTextEditing(commit:true)（「没按 Enter 就点动作按钮：刚打的那行字要跟着图一起走，而不是被丢掉〔五条落点同一条出口〕」——测试钉 CaptureOverlayGateTests:223 ✓）＋✅P-262 史（「这一发『交出去』从前在没框时直接 Settle(null)——和『取消』落在同一个出口，真机量到的是幕布一声不响地消失〔无提示卡、无档、剪贴板零写、日志零行〕」→现在 CaptureGeometry.CommitRegion(_selection,_detected) 判据：拖好的框优先→点亮着的窗（与指针那途「点一下＝确认候选」同一口径）→都没有才挂角标，那句该说什么归判据那边定 NoRegionProblem「⛔ 让调用方各写一份」CaptureGeometry.cs:97-109 互证）＋认下点亮窗 _selection=selection（「⛔ 只让这一发用局部变量」）＋SelectionProblem 越屏查＋FinalPixels null 原因已报不再往下走＋**先 Settle 再干活**（:107「服务收到结果就会关掉所有遮罩窗〔包括本窗〕，反过来先干活会让用户在裁图期间还被困在暗幕里」）＋category 三元（_pinned ? pin.card.category : capture.card.category——UiStrings :2202-2205「⚠ 贴图那颗在这一批就立好」注互证）＋五落点 switch（Ocr 传 OcrLanguage＋categoryOcr 双键 :2375-2376 齐）✓；贴图态 Commit 不 Settle（:107 if(!_pinned)）＝贴图交出后窗继续贴着（Esc/✕ 才关）有意 ✓；FinalPixels 两态两条路：贴图态底图重烤（AnnotationPainter.Render 尺寸取 _contentWidth「**不取选区的显示尺寸**——贴图 2.5× 时按显示尺寸渲染是放大糊图」）＋截图态合成图裁选区（BitmapTransform.Crop＋CropOffset「天然不含压暗，标注越出选区的部分也在这里被裁掉〔批次 PU〕」）＋兜底 TryCrop 直裁帧（「还没确认选区〔Enter 直提交〕或没有合成图时」）＋失败全报原因不静默（composeFailed :2180/cropFailed :2181 三语齐）✓。→docs-only：build 0/0（3m33s）＋docgates 34/34（37s・docgates-462.trx）＋全量 8336/8336（11m40s・wi37c-462.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 81）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：History 168→Magnifier 159→AutoDetect 96。
- 本地已积三十三个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904）——push 待用户令。⛔ push（一事一授权・片462）。

## 三百四十五、片463：CaptureOverlayWindow.History.cs 深读（自主续片「jx」）——编辑历史档（NudgeRegion/NudgeSelectedMark/Undo/Redo/HotkeyUndoRedo/三按钮）全档实读抓到 1 颗 doc 实锤修（168 行・rg 数）：Undo_Click summary :145-146 落笔时机残句「Enter、点画布别处、切工具、点动作按钮（各自都会调 EndTextEditing），Esc 只丢掉这一行」——**与现行口径两处矛盾**：①框内 Enter＝换行不落笔（Text.cs TextEditor_KeyDown 只吃 Esc，Enter 交 TextBox 插行；Text.cs :123-125「Enter 以前是提交……提交出口现在是：点选区别处、切工具、点动作按钮、或 Esc」）②框内 Esc＝落笔保字不是丢弃——＝Enter 换行批次＋Esc 落笔批次两轮批改后未更新残句（片459「批改推翻后未更新的 doc 残句」口径，同「收笔统一走 Esc」残句同型）；行为正确＝doc 谎改 doc；rg「只丢掉这一行/落笔的时机」测试零钉→修：保前两句 LostFocus 史实，落笔时机句改口「点画布别处、切工具、点动作按钮、输入框里的 Esc（各自都会调 EndTextEditing——输入框里的 Esc 是落笔不是丢弃）；输入框里的 Enter 只换行不落笔（交给 TextBox 自己插行），焦点没进框时的根层 Enter＝提交、Esc＝丢弃那条兜底见 Root_KeyDown」——与片461 修后的 EndTextEditing doc（false 两条路）互应。全绿面：三动作只移历史指针（「状态快照在 InkDoc 里，『清空了又撤销回来』和『撤销两步再重做』不需要任何额外代码，也不会残留半条」）✓；NudgeRegion plain 平移 1px/Shift 缩对应边 1px（Max(1,…) 防塌）＋平移夹回本屏（CaptureGeometry.Intersect ?? next）＋resize 越屏留裁剪护栏拦（SelectionProblem）＋if (_annotating) Rebake()（「压暗烤在合成图里：方向键挪了框就要跟着重烤〔离散按键，不必节流〕」）✓；NudgeSelectedMark 步长 SlopInSource(big ? 10 : 1)（**屏幕**像素定再换算进底图——「贴图缩到 0.2× 时 1 个底图像素只有 0.2 个屏幕像素，按一下方向键几乎看不见动〔Snipaste 的手感是按一下动一格〕；放大 5× 时反过来会窜格」＝片456 SlopInSource「容差是手感量只能按屏幕定」同一口径）＋批量 _selectedMany Count>1 → MovedBy 逐条构造 pairs → **ReplaceMany 一步落定**（「逐条落会拆成 N 步，按住 Shift 挪一组、撤销一按只回来一条就是那半截组」P-288 建议一）✓＋单选 ReplaceAt ✓＋越界防御 ✓；Undo/Redo 栈底/栈顶防御＋DropSelection（「下标随历史移动：旧框指着的是完全另一条标注」）＋Rebake ✓；HotkeyUndoRedo 批次 S2-c3 跨面路由（「前台窗是贴图时这一键归它」）＋if (_editingText) return（「键位本身不撞车〔全局那条是 Ctrl+Alt+Z，输入框撤字是 Ctrl+Z〕，撞的是意图——那一行字还没落定，这时撤销撤到的是它自己〔半成型的文字标注整条消失〕，而用户以为自己撤的是刚才那一笔」）✓；Undo_Click/Redo_Click/Clear_Click 三按钮都先 EndTextEditing(commit: true) 再干活 ✓。→doc-fix：build 0/0（1m29s）＋docgates 34/34（18s・docgates-463.trx）＋全量 8336/8336（5m46s・wi37c-463.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 83）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：Magnifier 159→AutoDetect 96。
- 本地已积三十四个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350）——push 待用户令。⛔ push（一事一授权・片463）。

## 三百四十六、片464：CaptureOverlayWindow.Magnifier.cs 深读（自主续片「jx」）——像素放大镜档（UpdateMagnifier/PositionMagnifier/PaintH/VLine）全档实读零实锤零修零观察项（159 行・rg 数）：MagnifierLens=15×MagnifierZoom=10＝150×150 物理位图＋显示尺寸 size/_scale DIP（:52-53 覆盖 XAML Image 150×150 初值——**物理恒 150**：任何 DPI 下「每源像素＝10 物理像素」都成立）✓；越界源像素置黑（帧外填 0）✓；网格线 for i=0; i<=size; i+=Zoom——i=150 边界被 PaintHLine/PaintVLine 越界防御挡（y>=width 跳过，实际画 0..140 共 15 条）✓；中心十字 center=75 画在**中心源像素正中**（第 7 源像素占 70-79，75＝其正中，非格线——Snipaste 同款）✓；RGB 读数 BGRA 序对（cp+2=R、cp+1=G、cp=B）✓；PositionMagnifier 物理坐标窗内差＋靠近右/下边缘翻到光标左/上方（lensW=162/lensH=196 估算 UI 尺寸——位图物理恒 150＋边框两行文本；gap=18 余量吸收估算误差）＋Math.Max(0,·) 防负＋除 _scale 转 DIP ✓；RGB:/X:/Y: 技术记号非句子（中文界面同款显示 RGB，非自然语言文案）不译 ✓；PaintHLine/PaintVLine static 越界防御 ✓；tests 零「Magnifier」钉（rg 162/196 命中全是 P-196 决策编号）。→docs-only：build 0/0（4m10s）＋docgates 34/34（28s・docgates-464.trx）＋全量 8336/8336（8m40s・wi37c-464.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 85）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：CaptureOverlayWindow 族续片（rg 真序）：AutoDetect 96（族末片）。
- 本地已积三十五个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e）——push 待用户令。⛔ push（一事一授权・片464）。

## 三百四十七、片465：CaptureOverlayWindow.AutoDetect.cs 深读（自主续片「jx」・**族末片**）——窗口自动检测档（UpdateDetected/ClearDetected/ContainsPoint/CollectWindowCandidates）全档实读零实锤零修零观察项（96 行・rg 数）：UpdateDetected 遍历候选（面积升序＝命中优先级）第一命中设 _detected＋**同候选早退**（d == cand return 防重画）＋未命中 ClearDetected ✓；ClearDetected null 幂等 ✓；ContainsPoint static 左闭右开 ✓；CollectWindowCandidates **尽力而为**全 try/catch 兜底（「窗口检测是尽力而为：它只服务于『点一下选窗口』这条捷径，任何失败（枚举失败、DWM 不可用、原生调用抛异常）都只能降级成『没有候选、退回手动拖框』，绝不能让截图会话在构造函数里夭折——**SP 那次一个写错的 P/Invoke 入口名让每次 F1 都直接『截图失败』，就是缺这层兜底**」）＋失败 StarLog.Warn＋空列表退手动拖框 ✓；EnumWindows 回调链：IsWindowVisible 过滤＋GetWindowThreadProcessId **排除自己进程**（「不把我们自己的窗口当候选」——遮罩窗自身）＋GetExtendedFrameBounds＋24×24 微型窗过滤＋与本屏相交才收（收**原 rect** 而非 clipped＝检测如实记录那扇窗的真实矩形；跨屏候选由 Commit→CaptureGeometry.SelectionProblem 越屏拦闭环）✓；**小窗排前**（面积升序 Sort——「小窗叠在大窗上时，点小窗不该被后面的大窗抢先」）✓；调用面互证：_windowCandidates（xaml.cs:119・IReadOnlyList 初值空）/收集点 xaml.cs:256（构造期）/**按住 Ctrl 临时关实现在 Pointer.cs:222**（if (_autoDetect && !IsControlDown()) UpdateDetected(...) else ClearDetected()——与 doc「按住 Ctrl 临时关掉」及 Pointer.cs:105「按住 Ctrl 时 _detected 为 null，退回手动拖框」三处互证）/点一下确认候选 Pointer.cs:106/:142/选区框常驻 Draw.cs:100/:127/CommitRegion(_selection,_detected) Actions.cs:89 ✓；测试钉：PinEditTests:269（CollectWindowCandidates 方法体）+:276（构造器调用）/CaptureNoticeWiringGateTests:174（CommitRegion）✓。**族收口：CaptureOverlayWindow 族 12 partial 全部审毕**（片444 Selection 669→片455 Pin 574→片456 Pointer 529→片457 Draw 484→片458 ToolBar 464→片459 xaml.cs 414→片460 Pickers 223→片461 Text 178→片462 Actions 176→片463 History 168→片464 Magnifier 159→片465 AutoDetect 96）——族审计抓实锤：doc 残句/谎句 3 颗（片459 xaml.cs+Pickers「收笔统一走 Esc」两处落点、片461 Text.cs「commit=false 只用于换选区」、片463 History.cs「Enter 落笔/Esc 只丢掉这一行」——三颗全是**批改推翻后未更新的 doc 残句**同型）＋其余零修；族级观察项 1 条留存（片455 立：族内零 Locale.Changed 订阅＝截图/贴图整窗族 i18n 缺口，留观察待族级统一裁）。→docs-only：build 0/0（2m28s）＋docgates 34/34（25s・docgates-465.trx）＋全量 8336/8336（6m29s・wi37c-465.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 87）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：片466 起出族续深读审计（候选目标待定：rg 勘行数谱余档——UiStrings 4190/BoardWindow 2141/App.xaml.cs 1075 等族外大档）。
- 本地已积三十六个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733）——push 待用户令。⛔ push（一事一授权・片465）。

## 三百四十八、片466：ScreenshotService.cs 深读（自主续片「jx」・出族第一片）——截图会话编排档（Start/Grab/CaptureWithoutCanvas/五落点/TryCrop/CloseSession/Report）全档实读零实锤零修零观察项（421 行・rg 数）：CaptureMode 三成员（Toolbar/Pin/Ocr——Board 落点在 UI 侧 CommitAction 枚举，两枚举分工：这颗管「发起模式」、那颗管「工具条落点」）✓；IsCapturing＝AnnotationHub.IsSheetActive（「**读的是会话态，不是本服务自己那份旗标**〔方案 §3.2〕……两边一分岔就是『界面说在截、屏幕上没有遮罩』或反过来」——与片452 AnnotationHub 互证）✓；Start UI 线程保障（HasThreadAccess false→TryEnqueue 重入，「在别的线程上 new Window 会直接崩，所以这里显式回主线程，而不是『指望调用方在对的线程』」）＋CaptureGate.BlockOf(EnabledBySetting, IsSheetActive) 两条件合判（「接线层不自己拼布尔〔批次 WF-1 定案：方向判据一律下沉 Core，这里只准问一次再按结果分派〕」：Disabled→可见一句话〔「必须给一句可见的话，否则用户只会以为『这个键坏了』」〕/SessionBusy→只记一行〔「再弹一条会把框选的焦点抢走〔抢走就等于取消截图〕」〕）✓；**会话串行且唯一闸门**（「正在截图时再按一次热键不会叠第二层遮罩〔两层暗幕叠加后用户看不出哪一层在收鼠标，只能强杀进程〕。这条闸门必须写在服务里而不是靠『用户不会连按』」）✓；BeginSheet 时序（「冻帧已经拿到手了，这一刻起才改会话态……放在抓帧之前会让『截图带画笔迹』这条设置失效，放在建窗之后则会给用户一帧『玻璃还亮着、遮罩已经上来』的重影」）✓；Grab/CaptureWithoutCanvas **收与还成对 finally**（NoticeCard/CanvasService SetHiddenForCapture 按层数计数，「分开写到调用方，早晚有一条路径〔抓屏抛异常、返回空〕漏掉还，症状是『截一次图画布再也不显示了』」）＋「为什么只能这么抓：屏幕画布是 topmost 分层窗，抓屏抓的是已经合成好的屏幕——笔迹与底下应用早就混成一张图，事后『把笔迹减掉』减不回来」✓；IncludeCanvasInScreenshot/EnabledBySetting **每问现读不缓存**（「『漏一次通知』正是『开关是关的、功能还在跑』这类鬼状态的来源」）✓；OnFinished「实际的复制/存盘由那一扇窗在 Settle 之后直接调用本服务的公开入口——顺序反了会让用户在裁图期间还被困在暗幕里」——与片462 Commit :107 先 Settle 再干活**双向互证**✓；CopyPixelsAsync 同一份 PNG 编码器不写旁路＋**Clipboard.Flush**（「SetContent 默认延迟渲染，窗一关、应用被挂起时内容会丢〔点了『复制』却没东西〕」）＋category 必传无默认（「默认值＝『忘了传也算说过话』，那条卡会把贴图说成截图」）✓；SendPixelsToBoardAsync verdict 三分句（「『这张太大』与『画板压根没起来』⛔ 折成同一句〔用户对着这两副脸要做的下一手不同〕」）＋ClipboardImageStore.EncodePngAsync「仓里唯一交回 byte[] 的那一颗，名字带着出处，用的却是同一颗 GdiScreenCapture 编码器」✓；SavePixelsAsync ✅P-259 (B)（UserDataPaths.ProductsDirectory 根认改道＋Legacy 名册续用「⛔ 把用户已有的档孤儿化」＋ASCII 中性名 "StarMark Screenshots"）＋撞名 (1)(2) 递增不覆盖＋path! 由 index<100 循环保证非空 ✓；TryCrop「裁不动时这里就已经回报过了并返回 null——调用方是『点一下按钮就没了』的事件处理器，异常抛出去等于静默失败（那些调用点没有 await，也没有 catch）」✓；CloseSession 快照→清列表→逐窗关（per-window catch log）→**末位 EndSheet**（「遮罩真的收干净了才恢复会话……恢复里包含『重新注册画布那批键』——它必须晚于这一帧，否则截图收尾那一下还能唤起画布」＋「建窗半路抛异常时这里也要走到」）✓；Report/ReportFor 分层（截图族抬头 capture.card.category 在 Report 取；贴图走 ReportFor 显式传）收在 TrayReporter（贴图共用）✓。→docs-only：build 0/0（1m56s）＋docgates 34/34（25s・docgates-466.trx）＋全量 8336/8336（8m12s・wi37c-466.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 89）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：片467（按调用流续：PinManager 629〔PinPixels→PinManager.Add 下游〕）。
- 本地已积三十七个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c）——push 待用户令。⛔ push（一事一授权・片466）。

## 三百四十九、片467：PinManager.cs 深读（自主续片「jx」）——贴图名册档（组管理/P-80 持久化/前台撤销路由/孤儿 PNG 清理）全档实读零实锤零修零观察项（629 行・rg 数・按调用流续〔PinPixels→PinManager.Add 下游〕）：**状态只有一个真值＝每张贴图自己那扇窗**（AreHidden/ClickThrough 派生现算不存储——「以前这里存着两个『全体』开关，而双击一张贴图确实能只收起那一张——那两个开关于是会说谎〔名册说没隐藏，屏幕上少了一张〕。有了组之后更不能再存一份：组说『已隐藏』而里面那张其实还在屏幕上，是名册与窗体两份账的经典分岔〔批次 WO/WD-7 同一族〕。组只记成员，动作按成员下发，聚合态现算」）✓；贴图窗刻意不进组件体系（D3 裁决：不写 widgets.json、不参与布局与快照）✓；PinGroup Name 现算（批次 WI-46c「⛔ 存进字段——存下来＝在建组那一刻定死，换语言后不动」）✓；Add **先取聚合态再建窗**（「新建的这张默认既可见又收鼠标，会把『全部已收起』这个聚合值打成 false」→wasHidden/wasThrough 跟随全局状态＋穿透失败报 throughMiss）→PersistNew 一拍（P-80「首建登记要在全局状态套用之后、toast 之前——这一拍把『发 Id＋登记＋首行落盘』一次做完」）✓；CloseAll/CloseGroup **快照后逐张关**（两处同一条理由：「Close 会同步走 Closed→Unregister，边遍历边删会跳元素」）＋GroupRoster.Clear()（「名册空了就没有『组』可言；留着会显示成能点却什么都不做的空行」）✓；NewGroup/JoinGroup/LeaveGroup（LimitProblem WI-65 片4 判据交键；JoinGroup Find null→groupGone「菜单是右键那一刻现取的，走到这里时那一组可能已经被关掉了」；Detach 先摘再入）✓；RunGroupCommand 托盘子菜单唯一入口（命令号解码成〔组，动作〕，动作只认 Core 那三个值；解不出组也回执「菜单上的行是快照，点了没反应最难归因」）✓；ApplyThroughTo 数失败（「部分成功是最坏的形状，必须如实说出来」→throughPartial）vs ApplyHiddenTo 无失败计数（隐藏不会被系统拒，穿透会——对称性差异有意）✓；UndoRedoAtFocusedPin「那一张贴图没东西可撤时也算『处理了』（返回 true 就不再回落画布）：注意力在这张图上时，凭空少掉别处的最后一笔比『这一按什么都没做』更糟」＋找不到 Warn 回落画布（「一次『按了没反应』是最难归因的缺陷形状」）✓；P-80 持久化链：双集合 PngWriting/PngPending（「同一张窗同时只允许一趟在写，且『写盘中途又变了』不丢」）＋_restoring 恢复链尾钩早退（「拿刚读出来的值再写回去，白做一趟还可能与随后的删除竞争」）＋_shutdown 关窗不删记录＋WritePinPngFileAsync async void 自收异常（「漏收就是又一次『关不掉也看不见』的闪退」）＋**刻意不用 SavePngAsync**（「它把一切异常吞成一句 false，『没存下来』从此说不出原因」）＋while(true) 追平循环＋**已知残留竞态接受并记录**（「这一趟还在写时窗被关掉，写完落在 File.Delete 之后——留下一份孤儿 PNG，由下一次启动的 PruneOrphanPngs 收走」）✓；ReportPersistFailure「恒报成功是一句谎话——重启后那张不在了，用户无从知道为什么」＋toast 一次其后节流（「弹十二次与弹一次说的是同一句话」）＋元数据侧只日志（「两份档性质不同，像素丢一份还能活，元数据失败时把 toast 弹成瀑布才是新问题」）✓；RestorePersisted **上限满停在原地不删记录**（「今天满着，下次启动未必；删了就把『关掉一张就能回来』变成『再也回不来』」）✓；RestoreOne PNG 三态（缺档 FileNotFoundException 删记录/瞬时读失败保记录下次再试〔WarnThrottled〕/解不开删记录）＋UnionMonitorBounds 粗收边（「窗体链自己会再按所在屏的工作区精收边〔两条判据同一主人 PinOrigin〕」——与片455 Pin.cs PinOrigin 收边/ApplyPersistedState 正门恢复**互证**）✓；PruneOrphanPngs（「清理是收尾的收尾，不该挡住恢复主路径」列目录失败只记一行）✓。→docs-only：build 0/0（1m36s）＋docgates 34/34（22s・docgates-467.trx）＋全量 8336/8336（6m37s・wi37c-467.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 91）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：片468（按调用流续：OcrService 90〔Commit Ocr 落点下游・小档〕）。
- 本地已积三十八个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1）——push 待用户令。⛔ push（一事一授权・片467）。

## 三百五十、片468：OcrService.cs 深读（自主续片「jx」）——识字编排档（CopyTextFromPixelsAsync/TryCopyText）全档实读零实锤零修零观察项（90 行・rg 数・按调用流续〔CommitAction.Ocr 落点下游〕）：三落点汇流（贴图工具条/截图动作条/托盘与可绑热键）——「它们要报的东西完全相同：引擎有没有、按哪种语言认的、认出了多少字、复制成没成。**这四件事少报一件，用户就得自己猜**」✓；预处理与拼回判据在 Core.Ocr.OcrPipeline/OcrText（可单测＋「冒烟探针必须能原样跑到那条链，量出来的才是产品行为而不是探针行为」），「这里只做接像素→交出去→写剪贴板→把结果说清楚」✓；category 必传（「与 ScreenshotService.CopyPixelsAsync 同一颗：那颗词会被拼进卡片抬头＝上屏，带默认值＝『忘了传也算说过话』〔托盘那条入口与遮罩窗那两态说的不是同一族话〕」）＋language ✅P-82 必传透传（「null＝跟随系统，非 null＝用户显式选定的识别语言〔BCP-47〕。显式语言由 OcrPipeline 负责『只认这一门、不自动换语言』，这里只做透传」——与片462 Actions.OcrLanguage／片460 Pickers.ToggleOcrLanguagePicker 两格口径**互证**）✓；失败分支 ocr.body.join 纯胶水位（「『原因』＋『怎么认的』这两段从前在 C# 里用 + 拼 ⇒ 语序被定死在中文那一侧；现在连起来的位置交表里那颗纯胶水位 ocr.body.join〔规则 #100，先例＝rss.statusJoin〕」）＋read.HowParenthesized ✓；**「识别成功但没有文字」与「引擎坏了」分开说**（OcrText.ResultProblem→emptyTitle——「前者让用户换一块有字/更大的区域再试，后者是程序该修的问题」）✓；复制失败必报（「用户下一步就是粘贴」，不能只记日志）✓；成功报 copiedTitle＋copiedBody(read.Chars)＋**机器文本走数据门**（common.rawValue 包 OcrText.Preview——「认出来的那段文字是机器文本 ⇒ 它走数据门；⛔ 把它当『我们的词』塞进表里」）✓；TryCopyText **App.NoteClipboardOwnWrite 登记回声**（「任何往剪贴板写内容的地方都要先登记，否则用户正开着剪贴板历史页，列表会因为我们自己的一次复制而重排。另一层好处是 OCR 结果不会以明文自动进历史——框选到密码框之类的画面时，那不该被静默归档」——两层好处注释自知）✓；Clipboard.Flush（「延迟渲染会在调用方窗口一关时丢掉内容」——与 ScreenshotService.CopyPixelsAsync :269 同口径）✓。→docs-only：build 0/0（3m19s）＋docgates 34/34（39s・docgates-468.trx）＋全量 8336/8336（9m11s・wi37c-468.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 93）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：片469（Commit 下游服务链已毕〔ScreenshotService→PinManager→OcrService〕；下一目标勘定：CaptureGate/PinGrouping/CaptureGeometry 等 Core.Capture 判据档或 HotkeyService 287）。
- 本地已积三十九个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea）——push 待用户令。⛔ push（一事一授权・片468）。

## 三百五十一、片469：PinGrouping.cs＋PinStore.cs 深读（自主续片「jx」）——贴图族两小档并片（组判据/命令号编解码＋P-80 元数据存储）全档实读零实锤零修零观察项（132＋204 行・rg 数・按逻辑内聚续〔片467 PinManager 判据/存储下游〕）：**PinGrouping**——组里「能被机器检的那部分判据」：命名、上限、聚合态、菜单标签方向措辞、托盘命令号编解码 ✓；「这里**没有**组的状态字段——一张贴图『有没有被收起、穿不穿透』只有一个真值，就是它自己那扇窗；组只是『哪几张』的一份名册。一旦在这里存一份 Hidden，就会出现『组说已隐藏、里面那张其实还在屏幕上』（名册与窗体两份账的经典分岔，批次 WO/WD-7 同一族）」——与片467 PinManager 类 doc **同源互证** ✓；标签方向放这里的理由（WF-1 教训：「这个方向如果留在 UI 里，接线时写反是必然风险——布尔参数的含义只写在被调方时，调用点写反既编译得过、也过得了『看起来在测它』的闸门」）✓；MaxGroups=8（「上限是给『看一眼就点到』用的」）＋TagBase=1000（「宿主自带 tag 都在 1..99，永不重叠」）＋TagStride=4（三动作＋余量位留「这组置顶」）✓；Action 枚举「数值进了托盘命令号，**只能追加、不得重排**」✓；LimitProblem（✅WI-65 片4「整句交『键＋实参』而⛔ 当场念完」＋两个名字交键——「抄在这里＝改了那两个名字后这句指着一条不存在的菜单」〔WI-46c／P-178「⛔ 抄用户可改的东西」同一族〕）——与片467 PinManager.NewGroup 调用互证 ✓；TrayParentTitle ✅P-260 史（行名主人只有 pin.group.title 一颗；从前写死 en『Pin groups』＝「句子里指着一条屏幕上不存在的菜单行」）✓；NameOf「**身份是序号，这句话只是念法**」（WI-46c 从前 const NamePrefix 定死→WI-65 片5b「现算的是键而⛔ 词」#393／P-196 一族）——与片467「PinGroup Name 现算 WI-46c ⛔ 存进字段」**互证** ✓；AllIn「空组一律返回 **false**：All() 对空序列返回 true，那会让『关闭这一组』之后残留的空名册在托盘上显示成『显示这一组』——一个没有任何贴图可显示的假出口（三臂单测钉住）」✓；HideLabel/ThroughLabel 只出措辞不做决定＋NextHidden/NextThrough 与标签**必须同向**（「标签说『显示这一组』而实际执行成再隐藏一次，就是『全绿而功能坏』——这条链上已经栽过三次」）✓；TagOf/SerialOf/ActionOf 算术可逆（「名册归 UI 管，这里只保证算术可逆」）＋IsGroupTag 余量位不算（「点错比点不动严重」）——与片467 RunGroupCommand 命令号解码**互证** ✓；ShouldDrop「空组在托盘里是一个只能『关闭』的假目标」——与片467 GroupRoster.Clear() 互证 ✓。**PinStore**——PinRecord 七格（✅P-80：Id/X/Y/Zoom/Opacity/ClickThrough/Hidden）＋「像素本体住在同目录 pin-{Id}.png，这里只记『窗怎么摆、什么状态』」✓；PinStoreData「组不持久化（✅P-80 裁决 D3）：组是运行时的摆法，不是贴图本身的事实」——与片467 D3（不写 widgets.json）同裁决两条款 ✓；PinStore 类 doc＝WidgetStorage 纪律（「缺档→空、坏 JSON→.bak＋空、读盘被瞬时占用→降级位（Save 拒写防蒸发）、无缓存（贴图状态变化频率远低于组件……不值得养一份快照缓存）」）✓；Load 三态自知（缺档→空允许落盘/JsonException→.bak＋空「磁盘上本就无可信数据」/其他→降级位＋空「此时若让随后的 Save 落盘，会用空数据覆盖真实记录——最坏的数据丢失」WarnThrottled）✓；Save 降级态拒写＋tmp→原子 Move＋失败保留旧档＋**返回是否真的落盘**（「调用方据此才能说实话」）——与片467 ReportPersistFailure「恒报成功是谎话」**互证** ✓；Mutate「一次读档→就地改→最多一次落盘」（✅P-80 拍板口径）✓；Normalize **刻意不限量**（P-10 同一教训：「本方法同时被 Load 与 Save 调用，任何一道截断都是『读一次少几条』——上限由名册 live 判据与恢复侧的 break 保证，读路径不替用户做决定」）——与片467 RestorePersisted「上限满停在原地不删记录」**互证** ✓；滤 null/空 Id/重复 Id 保留首个＋坐标 NaN/∞→0＋Zoom ClampZoom（NaN/∞→1 夹 0.2–5）＋Opacity NaN/∞→1 夹 0.1–1（「与 SetOpacity 的下限一致」——片455 Pin.cs 互证）；**量程闭环实查**：CaptureGeometry.cs:30-31 MinPinZoom=0.2/MaxPinZoom=5.0 与注释「夹进 0.2–5」一致 ✓。→docs-only：build 0/0（3m36s）＋docgates 34/34（39s・docgates-469.trx）＋全量 8336/8336（10m40s・wi37c-469.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 95）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：片470（贴图族判据/存储链已毕；下一目标勘定：热键族〔CaptureGate＋HotkeyService 287〕或 CaptureGeometry 368）。
- 本地已积四十个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868）——push 待用户令。⛔ push（一事一授权・片469）。

## 三百五十二、片470：CaptureGate.cs＋HotkeyService.cs 深读（自主续片「jx」）——热键族两档并片（截屏闸门判据＋全局热键服务）全档实读零实锤零修零观察项（77＋287 行・rg 数・按调用流续〔CaptureGate.BlockOf 判据档＋注册服务〕）：**CaptureGate**——CaptureBlock「不是异常：它是『这条链今天按设计不干活』，调用方要把它变成一句可见的话」✓；类 doc＝与 HotkeyGate 同族做法（「判据在 Core〔纯函数、逐臂单测〕，接线层只准调用——在 UI 里现写 mode != Pin || !busy 这类布尔就是本项目定案禁止的写法〔批次 WF-1，两次真机事故〕」）✓；**分工线**（「三条『发起框选』的〔screen.capture/pin/ocr〕与两条『管理已经贴在那里的图』的〔screen.pinhidden/pinthrough〕不是一件事。关掉总开关只收前者；后者继续放行——贴图窗可能还钉在桌面上，而 screen.pinhidden 是『贴图忽然点不动了〔穿透态收不到任何点击〕』唯一的键盘出口。把它一起摘掉＝在最需要出口的时刻把出口拿走」——这条裁量登记 P-112，翻案正确改法自知「关的那一刻先问一句要不要一起收起」）——与片455 Pin.cs 穿透态／片467 PinManager.ClickThrough 口径**互证** ✓；IsSelectionAction（RP 批次 2026-09-29 发起人点名史）✓；RegistersHotkey（「关掉总开关时三条入口**整条不注册**。这与画布那条先例**形状相同、理由不同**……这里三条里两条是**裸功能键**〔F1／F3／F4〕，替一个关掉的功能继续占着它们，等于让所有软件永久失去 Help／截图键——那比『按了没反应』更糟。关掉之后的可见答复不靠留哑键：托盘里那三项整条消失〔没有入口＝不需要解释〕，而设置页那句说明会讲清去哪打开」）——与片465 AutoDetect F1 史**互证** ✓；ShowsTrayItem（「与 RegistersHotkey 同一个判据，两个读者。两处必须同判：只摘键不摘菜单＝『托盘里有截图，点了没反应』；只摘菜单不摘键＝按 F1 静默」）✓；BlockOf「总开关排在会话之前」顺序与 HotkeyGate.ReasonNotRunning 相反**自知有因**（「那条问的是『画布的键此刻按下去会怎样』〔截图压着画布⇒会话优先〕，这里问的是『截图自己能不能发起』。会话进行中而功能已被关掉时，正确回答是『这个功能关着了』，而不是把用户支使去等一次根本没在跑的截图」）——与片466 ScreenshotService「接线层不自己拼布尔」**互证** ✓；ReasonFor null 判放行（「返回空字符串会让『被挡住』与『放行』在界面上长得一样」）＋「措辞给的是**下一步动作**〔去哪打开〕，不是『失败』」✓。**HotkeyService**——DeskBox GlobalHotkeyService 移植简化（**GPL-3.0 派生声明**在类 doc）＋三条 bullet 自知（同手势多动作全执行/冲突不阻止保存 GetConflicts 仅 UI 提示/注册失败→本轮不生效其余照常＋绑定已保存＋每 10 秒自动重试＋「界面只把这件事当**提示**，不当『注册被拒绝』」）✓；RegistrationFailures 属性（P-54 口径：「只写日志＝没说：设置页那一行照样显示着用户刚录的组合、保存也算成功，用户看到的却是『设了但永远不生效』，且没有任何地方解释原因〔失败要看得见、点得动〕」＋「挂起〔录制中〕不清空——录制不改变注册结果」）✓；OccupancyRetrySeconds public const「同一个数不许有两个书写点」✓；RegistrationStateFlushed 事件（「自动重试会把提示悄悄治好，而页面上那行『被占用』若不再刷新，就从『看得见失败』变成『撒谎的旧提示』。可见状态必须跟着事实走」）✓；Suspend（「录入快捷键时必须先挂起：否则用户按下的组合键若命中某个已生效的热键……会当场执行该动作并打断录制」；_hwnd==Zero 时仍置 _suspended）✓；ApplyBindings：挂起期间只记录最新绑定不真正注册（「避免录制中途热键反复挂摘」）＋GetLastWin32Error「必须紧跟着取：SetLastError 只保留『最近一次 Win32 调用』的错误码，隔一次调用就脏了」＋「一轮里只在第一个 1409 上探一次：枚举进程不便宜，而同一轮的所有失败共用同一个答案」＋**日志节流算账**（「占用重试每 10 秒跑一轮〔那是自愈设计，不能停〕，每个周期都记一遍会让一条被别的产品长期占用的组合刷掉整本日志〔一天 ~8600 行〕，真正该被看见的那行反而被埋掉」＋「只在『这次和上次记的不一样』时落一行」＋「带上『哪条动作』：只写组合键的话，用户还得自己回设置页反查这条键是给谁用的」）＋恢复也落一行（「说明占用方退出了」）✓；OtherInstancesOfThisProgram（「这只用于把『1409 是谁占的』说准……我们自己的另一个实例是唯一能确定的常见占用方」「进程名取自 Environment.ProcessPath，不写死；拿不到就交回『其它程序』那句通用措辞，**绝不瞎指**」）✓；StartOccupancyRetry（「只留一个：反复注册失败每次新建一个表＝按失败次数叠加定时源」＋queue null 降级「手动『重试注册』仍然可用」）✓；InvokeAsync（片339 窗内入口：「命令面板的 Ctrl+K 不走系统注册，主窗口的键盘加速键直接调这里。与全局热键走**同一条分派路**：处理器、兜底、异常口径只此一份」）✓；RunActionAsync 三段口径（handler→fallback→未登记告警，「三段口径与全局热键完全一致」）✓；Dispose 成对收尾（StopOccupancyRetry＋逐个 Unregister＋RemoveWindowSubclass＋_procKeepAlive.Remove＋清表）✓；HotkeyRegistrationFailure record（「带上错误码而不是统称『可能被占用』：1409 才是『这条键已被注册』，还有句柄无效/参数非法等可能。已知事实时说模糊话会让用户去关本不相干的程序；真因未知时至少给了能查的编号」）＋Reason 交回「键＋实参」（批次 WI-40-3b：「注册是**自动重试**的，这一句可能在换语言之前几分钟就算好了……取词时刻必须归界面那一拍，否则屏幕上留的就是上一次语言的那句」）✓。→docs-only：build 0/0（3m17s）＋docgates 34/34（33s・docgates-470.trx）＋全量 8336/8336（11m00s・wi37c-470.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 97）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：片471（热键族续：HotkeyActions 380/HotkeyBindings 176/HotkeyErrorText 79/HotkeyGate 68/HotkeyGesture 58/HotkeyKeys 58 余档勘定）。
- 本地已积四十一个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d）——push 待用户令。⛔ push（一事一授权・片470）。

## 三百五十三、片471：HotkeyActions.cs 深读（自主续片「jx」）——快捷键动作目录档（动作标识/前缀族判/分类身份/展示名交键）全档实读抓 1 颗 doc 实锤修（380 行・rg 数・热键族续）：**实锤**（doc 谎改 doc・片454 判例）＝IsScreenAction para :118-121 声称「分类（CategoryOf）与『关掉总开关时整族不注册』（CaptureGate.RegistersHotkey）用的**必须是同一个条件**：两处各判一次前缀」——git 考古定案：IsScreenAction/ScreenPrefix 均 RP 批次（e28e4d5）新增，而**同一批次**落地的 CaptureGate.IsSelectionAction doc 明写「按动作号点名判，不按 screen. 前缀判：前缀里混着两条管理动作，用前缀就等于把它们也当成入口关掉」＝谎句生而就错（同批次两档 doc 自相矛盾，非批改推翻型〔片459/461/463 型〕的第三型：**落地即矛盾**）。行为正确（分工线＝P-112 产品裁量，片470 审毕全绿）。修：ScreenPrefix summary 改「只有分类按它判……总开关闸另按动作号点名，见 CaptureGate.IsSelectionAction」＋IsScreenAction para 改口「只有分类按这个前缀判；『关掉总开关时哪些不注册』是**另一颗判据**……前缀里混着两条贴图组管理，它们是穿透态的键盘出口，刻意不随开关收（P-112 分工线）。将来加一条 screen.xxx：分类自动认到，而要不要随总开关收得在那颗判据里显式点名——不点名＝按『管理已贴上去的图』的待遇继续放行」——新动作加键路径提醒保留且方向改对。**全绿审计面**：动作目录由 WidgetStorage.AllKinds 派生（「新增一种组件即自动出现在可绑定动作里……与托盘子菜单同一口径」）✓；ClipboardSelector（P-63 史：Win+V 系统占用＋RegisterHotKey 表达不了 Win 修饰键＋默认 Ctrl+Alt+V 用户裁决）✓；PaletteToggle（窗内键：「⛔ 不进全局热键注册……焦点在别的应用里时它不该抢键」——与片470 InvokeAsync〔片339〕互证）✓；WidgetsToggleTopmostAll（「前者只改层序〔组件都还在〕，后者改可见性」）✓；ScreenPinToggleHidden/ScreenPinClickThrough（穿透态出口）——与片470 CaptureGate 分工线互证 ✓；ScreenOcr「默认不绑键——它比截图低频，而入口已经有三处」——与片468 OcrService 三落点**互证** ✓；Canvas 族 doc（「§16.5.4 那套裸键〔1–6 换色/E 橡皮/X 清屏〕在这里**刻意不做**：穿透态下画布收不到键盘，裸键要么得偷偷装全局钩子……要么只在绘制态生效〔同一按键两种结果〕，都更糟」）✓；CanvasBoard/CanvasCurtain（「改的是**这块玻璃底下是什么**，不是手上拿哪支笔」＋「两块底互斥〔背景只有一个真值〕」）✓；PaletteRunPrefix 刻意 private（反射闸门 CanvasWiringGateTests 口径）＋PaletteRun 族（片354·P-310「命令键即词表键——热键栏那一行的名字由此**零另立**」）✓；Canvas 定序表（「两处各写一遍，迟早和注册表分岔〔那时症状是『面板上写着 Ctrl+Alt+R，按了没反应』〕」）✓；CategoryOf（片407 面板分家史）＋Category 嵌套类（「把非动作的身份混进那一族＝让闸门去要求『给一个分组名注册热键』，而绕过它的唯一办法是松那把尺」）✓；CategoryTitleKey（坑表 #349/#353＋KindTitleKey「⛔ 在这一栏再造第二个名字出处」＋认不得的身份露「其它」⛔ 替它编一句）✓；All（片354「命令清单唯一出处住 UI 的 CommandPaletteCommands，Core ⛔ 引 UI」）✓；DisplayName/DisplayMessage（WI-39「交『键＋读数』」＋null＝「⛔ 不在这里替它编一句」＋坑表 #331「键逐颗写字面」）＋PaletteRun 分支（「『热键栏露出一颗没人认得的动作』比『编一句』诚实」）＋Layout 分支（layoutGone）＋Widget 分支（「NestedReadingsArePassedUnrendered 守的就是这一条」）✓。→doc-fix：build 0/0（3m29s）＋docgates 34/34（25s・docgates-471.trx）＋全量 8336/8336（9m11s・wi37c-471.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 99）——本地 commit 待授权 push
- 坑：本批无新条（实锤三型新增「落地即矛盾」型＝RP 批次同批两档 doc 自相矛盾・非 #1214 坑位）。
- 下一刀：片472（热键族续：HotkeyBindings 176＋HotkeyErrorText 79＋HotkeyGate 68＋HotkeyGesture 58＋HotkeyKeys 58 五小档并片收官）。
- 本地已积四十二个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c）——push 待用户令。⛔ push（一事一授权・片471）。

## 三百五十四、片472：热键族五小档并片收官（HotkeyBindings 176/HotkeyErrorText 79/HotkeyGate 68/HotkeyGesture 58/HotkeyKeys 58・rg 数）全档实读抓 2 颗 doc 实锤修（均 doc 谎改 doc・片454 判例・行为正确）：**①HotkeyActions.IsCanvasAction/CanvasPrefix**——doc「关掉画布总开关时**整批**不注册，也不在设置页出现」两个半句均与现状矛盾：注册侧 HotkeyGate.ShouldRegister:33 豁免 CanvasToggle（继续注册给「画布关着」回执・「哑键最坏」）；设置页侧（片407 方案 A 后）热键栏全渲染 canvas.* 13 行无 canvasEnabled 滤（SettingsPage.Hotkeys.cs:119-136 实读）。git 考古链：WD-3（c1ce5b5・09-26）写此句时 canvasEnabled **全树不存在**（git grep 零命中）＝超前预告；WD-5（d2f4de3・09-27）总开关落地第一天即豁免 toggle（commit msg 明写「关掉时摘掉九条『只在画布里有用』的，**但 canvas.toggle 留着**：按自己习惯那颗键的人要听见一句『屏幕画布已在设置里关掉』，而不是一条什么也不发生的哑键」＋GetRegisterableHotkeyBindings 滤 `IsCanvasAction && action != CanvasToggle → continue`）；S1（7a446ab）判据下沉豁免随迁。修：CanvasPrefix doc「分类与投影闸都按它判」＋IsCanvasAction doc「总开关关掉时除 CanvasToggle 外整批不注册（toggle 刻意留着——它是『画布关着』那句回执的唯一入口，全摘＝哑键最坏，见 HotkeyGate）；设置页热键栏照常渲染整族（开关只收注册，不收设置页的行）」。**②HotkeyGate:11 历史半句**——「投影是 f(总开关, 会话态)。之前只有第一个自变量：画布总开关关掉时摘掉**整批** canvas.*」与同 doc :16-17「留住 canvas.toggle……**与总开关那条先例同一句法**」（先例＝总开关时期也留 toggle）同 doc 内自相矛盾；史实（WD-5 滤）＝摘九留一。修：「摘掉整批 canvas.* 里除开关以外的（canvas.toggle 从 WD-5 落地第一天起就留着给『画布关着』那句回执）」。**全绿审计面**：HotkeyBindings「默认＋已保存」合并语义（「『用户显式清掉了某动作』与『这个动作从没设过』必须能在数据上分辨开……清掉的 Ctrl+Alt+Space 下次读取必被默认值复活」）＋VK 常量逐颗核对全对（F1-F5/字母 ASCII）＋F5（「Snipaste 把这项放在贴图窗的右键菜单里……〔发起人 2026-09-24 反馈〕」——与片471 双向互证）＋画布批「全部带 Ctrl+Alt」（「裸键在穿透态下必须留给下层应用」）＋Defaults 每次新可写字典＋PaletteToggle 窗内键＋CanvasToggle「不占裸 F6：留给截图那条链」＋识字「刻意**不占默认键**……入口已有三处（同 P-76 的口径）」——与片468/片471 互证＋MergeWithDefaults「空手势也算覆盖」＋「磁盘 JSON 显式 null 当作没设过」＋GetConflicts「仅提示不阻止保存」✓；HotkeyErrorText「未知码必须带上编号……**不编造解释**」＋siblingInstancePids（「而那条键其实一直在另一个实例那儿好好的生效着」——与片470「绝不瞎指」互证）＋坑 #362 取词时机＋P-136 自我纠正史（「缺的是指路那句话，不是那颗按钮」）＋「措辞刻意**不提『重启』**（本项目里『请重启』按缺陷算），也**不许出现『已自动改绑』」＋名字⛔ 改 …Message（闸门串钉）✓；HotkeyGate（修后）「为什么只摘那批、留住开关那一条（哑键最坏）……截图那三条不摘：ScreenshotService 自己有会话唯一闸门」——与片466 互证＋ReasonNotRunning「会话这一臂排在注册判断之前」＋「开关排在会话之后」——与片470 互证＋SuppressedBySheet「新动作自动落进这一批」✓；HotkeyGesture MOD_* 位逐位核对全对＋**刻意可变类**（「System.Text.Json 反序列化 readonly record struct……表现为『只支持单个按键』」坑史自知）＋IsEmpty「清除时写空手势而不是删键」＋GestureKey「NoRepeat **参与**归并」✓；HotkeyKeys 四份抄表史＋ModifierOf VK 码逐颗全对＋「判定与取位必须出自同一张表」＋CodesOf「通用码在前、左右码在后」✓。**热键族 7 档收官**（片470×2＋片471＋片472×5）：实锤 3 颗全修（片471 落地即矛盾型 1＋片472 超前预告未对齐型 2・doc 全绿面纪律极好・实锤集中在前缀/豁免交界的概括失准）。→doc-fix：build 0/0（1m41s）＋docgates 34/34（50s・docgates-472.trx）＋全量 8336/8336（18m42s・wi37c-472.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 101）——本地 commit 待授权 push
- 坑：本批无新条。
- 下一刀：片473（热键族收官；下一目标勘定：CaptureGeometry 368〔Min/MaxPinZoom 量程主人・SelectionProblem・Snipaste 默认键 D3 裁决〕或 Ink 族〔InkDoc 221/InkOrder 31/InkPath 46/InkRouting 22/LayerRules 125〕）。
- 本地已积四十三个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百五十五、片473：CaptureGeometry.cs 深读（自主续片「jx」）——捕获几何判据档（量程/选区判据/贴图原点收边/缩放夹取/文件名合成）全档实读抓 1 颗算错实锤修＋1 观察项（368 行・rg 数・按 Core.Capture 判据族续〔片469 量程闭环互证锚的量程主人〕）：**实锤**＝AngleDegrees :366-368 弧度转度系数 `* 18d / Math.PI` 应为 `* 180d / Math.PI`（差 10 倍）＋doc「逆时针为正」与屏幕坐标（y 向下）实际相反（Atan2(dy,dx) 正值＝视觉顺时针）。git 考古定案：SP 批次（d92d8a8「截图与贴图编辑交互对齐 Snipaste」）落地即错（自由角度旋转用）；PT 批次（fcc05f4）按用户裁决把旋转砍成 90° 四种姿态、删调用方全套（BeginRotate/RotateTo/EndRotate/BakeRotation 等），CaptureGeometry.cs 不在 PT 涉档清单（PT 只动 BitmapTransform/CaptureOverlayWindow.xaml.cs/PinEditTests/PinPlacementTests 四档）＝**孤儿漏删**——全仓零调用零测试零钉。修：系数 180d＋doc 方向如实化（「屏幕坐标 y 向下，正角方向因此是视觉上的顺时针〔数学坐标的镜像〕」）＋doc 记孤儿状态与出处。**观察项**：修正确后保留备将来（判据档「几何判据」本位・零雷），删除留待用户裁决（PT 裁决后无使命调用方）。**全绿审计面**（全档逐函数）：类 doc「全是从『哪一步会算错』倒推出来的纯函数」＋分工线（「捕获本身在 StarMark.Integrations/Capture——那边只负责把像素搬回来、搬不回来就说原因」）；MinSelectionSide=3「小于它说明用户只是点了一下」；MaxPins=12「贴图要常驻像素……4K 全屏一张就是上百 MB」（片467 上限满停互证）；**MinPinZoom=0.2/MaxPinZoom=5.0**（D3「能放大到当便签看、能缩小到不挡地方」——片469 量程闭环互证锚）；ZoomStep=1.1「乘法而不是加法」；Normalize 反向拖动归一化；Intersect「交集不足一个像素时返回 null〔不是空矩形〕——『完全在屏外/只贴到边』与『真有一块可截』必须能分开判」；ToPhysicalPixels AwayFromZero「150% 缩放下截断会让每条边各少一像素」（R-P1-9 非 100% DPI 同族）；SelectionProblem 两问各答各的（「『太小』量选区自己那两条边——真机量到旧写法拿 monitorBounds 去量」「跨屏拖选大半在屏外是正常操作，交得上一块就行」・WI-65 片3 交键・片462 互证）；CommitRegion 三档（拖好的框→点亮窗→null「同一句话两个入口，一个认一个不认」）＋NoRegionProblem ✅P-262（「⛔ 许交回 null、⛔ 许被省掉……真机量到的下落是幕布一声不响地消失——无提示卡、无档、剪贴板零写、日志零行〔2026-10-28 那一跑：CARD-SEEN False／PNG-AFTER 0／TEXTLEN=0〕」・片462 互证）；CropProblem/CropOffset 虚拟桌面原点可负（WI-65 片3 两颗出口交键）；FormatSize；ClampZoom NaN/∞→1.0（片469 互证）；NextZoom 端点不变＋先夹回来；ZoomedLength 至少 1 像素「0 宽的图会让 WinUI 布局直接不渲染」；PinOrigin「缩放钉住左上角」治「过度放大跑出屏幕外」（①塞得下整块留屏内②放不下留 minVisible③退化输入「Math.Clamp 在 min>max 直接抛」不甩窗——片455/467 互证）；BarGap/BarMargin；BarOrigin 批次 WQ「①右缘对齐②优先下方③整条夹回屏内」＋sideHeight 与 barHeight 分开（「点开『图形选择栏』条子长出第二行，用长高之后的高度判上下，会在用户刚把手伸向那一栏的瞬间把整条翻到画面另一侧」）；SelectionEdge「角点先于边、边先于内部」＋SelectionEdgeAt slop 容差；Overlaps P-288「框碰到界框就算圈到，贴边扫过也算」＋「宽或高为 0 的矩形与谁都不重叠」（片456/463 互证）；MoveSelection「按下时的矩形＋总位移直接算，不累加每帧增量〔贴图拖动抖动教训同一口径〕」＋整块不许离开工作区；ResizeSelection 拖哪条边只动那条对面钉住＋最小边长夹住；PinLimitProblem「到上限时的文案要带上怎么办〔关掉不用的那张〕」P-54（片469 互证）；PinCommandProblem「空集上三条指令都是『什么都没发生』，静默返回就等于让用户以为按错了键〔热键回调没有任何别的反馈渠道〕」（片467 互证）；FormatZoom AwayFromZero「截断会让 1.1× 之类的档位每档都少一像素」；PinPixelSize「不必也不该再乘 DPI 缩放，否则 150% 屏上贴图会比原物大一半」；BuildFileName collisionIndex「而不是把时间戳加粗到毫秒——文件名里出现毫秒只是噪声」。→修实锤：build 0/0（5m45s）＋docgates 34/34（1m5s・docgates-473.trx）＋全量 8336/8336（17m24s・wi37c-473.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 103）——坑表 +1（**#1214**：Remove-Item -LiteralPath 带通配＝静默无操作・删通配内容必须 -Path・清理后必核数）
- 下一刀：片474（Ink 族五小档并片：InkDoc 221＋InkOrder 31＋InkPath 46＋InkRouting 22＋LayerRules 125——共 445 行・按逻辑内聚〔墨迹数据/排序/路径/路由/图层规则〕）
- 本地已积四十四个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百五十六、片474：Ink 族五小档并片收官（InkDoc 221/InkOrder 31/InkPath 46/InkRouting 22/LayerRules 125・rg 数）全档实读抓 1 颗 doc 实锤修（doc 谎改 doc・超前预告未对齐型・片472 判例）：**实锤**＝InkDoc :12「画布那几叠笔迹在 S2 **也要归到**同一个类型下（§3.4）」未来时残句——S2 已落地（CanvasService.cs:55 每屏 `required InkDoc Ink`・归属 SurfaceRole.Board・CanvasService.cs:53 明写「渲放宿主只是 InkDoc 的窗口」）；修：「自 S2 起也归在同一个类型下（§3.4：画布每块屏一份 InkDoc，归属 SurfaceRole.Board，渲放宿主只是它的窗口）」。**全绿审计面**：**InkDoc**＝快照模型 vs 反向动作两条理由＋StepsFor 一张表两臂（Board 200/其余 40「把架构统一做成用户能感觉到的能力缩水，就不算统一」）＋LastOrder 空叠 None＋Add 重做栈作废＋Clear 空不入栈（「连点三次清空要撤销三次才回到有标注的状态」）＋ReplaceAt 越界静默（「撤销之后旧下标失效是常态……抛异常等于把一次普通的按键变成崩溃」）＋ReplaceMany 只算一步（P-288「擦一次只撤一次是同一条规矩」・片463 互证）＋ShiftAllBy 刻意不造历史（「改的是取景框不是任何一条标注」）＋橡皮三段配对（EndErase 没擦掉恢复＋Insert 在当前位置前插回旧快照＝一次撤销回到擦除前）＋Undo/Redo 返回 bool（「界面据此灰掉按钮，而不是点了没反应」）＋NextOrder 不复用 LastOrder（「多块屏都撤销过的时候用 LastOrder 会挑中另一块屏——放回去的东西不是用户刚撤掉的那一笔，比什么都不放更糟」）＋Reset；**InkOrder**＝全局序号唯一出处（「双屏真机症状：一次撤销掉两笔、掉的还不是同一时刻画的那两笔」）＋「有闸门钉这一条」**闸门真**（InkModelGateTests :36-51 全仓扫自造时钟只许 InkOrder 一处＋钉 Annotation/CanvasInk 都调 Next()）＋None=long.MinValue 空叠排最后；**InkPath**＝S2-d 第一刀三份合并史（Segment/Walk/CanvasCompositor.Walk「同一条线在截图上连着、在画布上断续，而没有任何测会红」）＋端点也算落点（「圆头笔刷在端点处要留下半圆」）＋步长 1px（「更密只是同一像素多叠几次，更疏会断线」）＋重合只回调一次（「对橡皮那条链多走一次就是多擦一次」）＋AwayFromZero；**InkRouting**＝撤销落哪叠唯一判据下沉（「方向写反症状是『我明明在贴图上画的，一按撤销画布上少了一笔』——两边都是成功撤销只有用户知道撤错了」WF-1 族）＋「判据是哪扇窗在吃键盘，不是桌面上有没有贴图」＋Sheet 不出现的理由（「截图会话期间画布那批热键整批不注册〔HotkeyGate〕，而截图窗自己有窗内 Ctrl+Z/Ctrl+Y」——片472 互证）；**LayerRules**＝四类窗角色（「截图遮罩与贴图都住 CaptureOverlayWindow，角色却不同」——片444~465 互证）＋InkSurface 值类型理由（「归属是这一叠数据的属性，不是它住在哪个对象里」）＋Rank 数字越小越靠上＋Board/Pin 按会话态翻面两臂（「绘制态玻璃必须在贴图之上〔用例 5〕；穿透态必须在贴图之下〔C8〕」——片455 互证）＋ShouldYieldPointer 分界只看进程归属（WD-8「自家条子的内容住在子窗……拿句柄判会把鼠标停在工具条上误判成别人占了那一层」）＋ShouldReorderFor 与让位分判（「那一次按下并没有被两家用，只是根本没到画布」）＋ShouldGlassBeClickThrough 只由会话态决定（2026-09-27 第二臂当天被真机否掉史「样式位是每帧翻的，而光标进条子与按下可以挤在同一帧里」→命中测试当场给 HTTRANSPARENT）＋IsSafeInsertAfter（「Win32 明写 a topmost window repositioned after any non-topmost window is no longer topmost……递错一个就把整块画布拽出 topmost 带〔WD-2 半对造成 WD-7 回归的真因〕」）＋NearestAbove 取最近不取最高（「递最上面那一条会把玻璃塞进工具条与快捷键面板之间，面板就掉到玻璃下面去了」）——doc 引 LayerDirector/IsPointOnChrome **全真**（LayerDirector.cs:26/:261 实查）。**Ink 族五档收官**。→doc-fix：build 0/0（4m40s）＋docgates 34/34（44s・docgates-474.trx）＋全量 8336/8336（15m07s・wi37c-474.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0〔-Path 通配・#1214 口径一次到位〕・TestResults 只留 trx 105）——坑：本片无新条（InkDoc edit 引号未中＝坑 #1213 ④既有口径，不另记）
- 下一刀：片475（Core.Capture 余档勘定：AnnotationStage 198＋EscapeRouter 49〔会话态枚举＋Esc 路由〕，或 Annotation 681/AnnotationPainter 334 大档）
- 本地已积四十五个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百五十七、片475：AnnotationStage 198＋EscapeRouter 49 并片（自主续片「jx」）——会话态枚举＋事件目录＋转移函数＋Esc 分级路由全档实读零实锤零修零观察项（rg 数・S1 判据下沉 7a446ab 与 AnnotationHub 落地 b882b4c 姊妹批次的判据档）：**AnnotationStage**＝四态「整台机器上『此刻谁在吃鼠标』只有这一个答案，由 AnnotationHub 持有」＋「分岔的根源不是漏了某条互斥检查，而是同一件事有三个书写点」＋「贴图不在这里」（独立实例宿主不占全局会话・只通过 SurfaceRole 参与 Z 序）；**SessionEvent**＝事件化「谁改得动会话可机检」＋2026-09-27 用户改判史（PickPersistentPen/PickSpotlightPen 删掉「换工具与能不能画解耦」）＋ToggleWhiteboard/ToggleCurtain 分两颗不是翻一翻＋EndSheet「一个会话只许回调一次」；**AnnotationSessions**＝Move 的 boardBeforeSheet 快照「截完图回不来那一类错误的结构性解法」＋「不合法组合返回原态而不是抛……每个臂都单独测（重复 EndSheet 不许把 Board 吞成 Idle）」**逐臂核全对**＋GlassVisible「Sheet 返回 false 是消重影的那一刀」（片466 抓屏互证）＋BoardStripVisible「截图期间看不到任何悬浮幽灵层」＋QuickDrawReads 只在 BoardPenetrating「那一态收不到鼠标消息才需要自己看按键状态；绘制态再叠一套读态就是同一按两家用〔C2〕」＋IsBlockedByBackdrop 只有 GivePointerBack 被白板拦「一旦穿透用户看见的是白墙、点着的是它后面那些窗」＋ReasonBlockedByBackdrop WI-51（P-180）「键＋实参」非成品句「递成品字＝换语言之后外层换了、句子里那两颗名字还停在旧语言」＋PointerConsequenceOf「与 IsBlockedByBackdrop 是同一枚的两面：上白板那一刻就要把鼠标收回给画布」＋BackdropTargetOf「哪颗键管哪块底与哪块底不许穿透是同一条知识的两面」＋SuppressesCanvasHotkeys＝IsSheet「注册投影与回执文案在 HotkeyGate，这里只回答该不该收权」（片472 互证）＋NeedsFrameAudit「Idle 省掉一次逐屏读样式位」；**EscapeRouter**＝EscapeStep 四步＋「NOACTIVATE 窗根本收不到键盘，于是画布只剩工具条按钮一个出口（批次 WD『退出必须≥3 条路』）」＋Resolve hasWorkInProgress 排最前「勾到一半想停下时若把整块板子一起关掉，那条折线也没画成」＋「只回答全局这一层：贴图自己的 Esc 与截图子态内部三级优先次序都留在各自那条链上」**逐臂核全对**。**疑点闭环不入实锤**：AnnotationStage :11「当前穿透/绘制在 CanvasService……三处各说各话」与 :9「由 AnnotationHub 持有」并排——git 考古：该句出自 S1 判据下沉（7a446ab），AnnotationHub 同族姊妹 commit（b882b4c）落地，:10 框架词「为什么要收成一份」已把时态框死为改造前旧状动机叙述，语义自洽不修。→docs-only：build 0/0（4m10s）＋docgates 34/34（42s・docgates-475.trx）＋全量 8336/8336（8m44s・wi37c-475.trx・基线守恒・前两轮 20m/25m 超时被砍＝机器高负载窗口〔CPU 70%・python 大任务〕・负载回落后 8m44s 正常）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 107・被砍轮次未留半份 trx）——坑：本片无新条
- 下一刀：片476（Core.Capture 余档勘定：Annotation 681〔模型大档・Shapes/Brushes 族主档〕或 AnnotationPainter 334；此后 Core.Capture 只剩 AnnotationHub 327 在 UI Services 侧待勘）
- 本地已积四十六个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百五十八、片476：Annotation.cs 深读（自主续片「jx」）——标注模型主档（11 工具枚举/分组表/record 变换几何/粗细档位/颜色表/Problem 判据/Bounds 命中框）全档实读零实锤零修零观察项（681 行・rg 数・Shapes/Brushes 族主档）：**全绿审计面**：AnnotationTool 11 工具＋「条上顺序由 Shapes/Brushes 两张数组的顺序说……枚举本身的声明顺序不承载它」（片460 互证）；AnnotationGrab 住模型「拖动一行字结果字号变了这种缺陷就是这么漏出去的」；AnnotationColor Bgra 字节序＋Name 现算（#373）；Annotation record「坐标系是选区内的物理像素」＋画完即定形＋变换量「撤销一条变换与撤销一条标注走的是同一条快照路径」（InkDoc 快照模型互证）＋**Order 参与 record 判等有意**（橡皮 HashSet 重影史「两条几何完全相同的标注互相判等……两条一起没了」——InkDoc.ApplyErase 互证）；NumberRadii {11,15,22}；InkRadius 整数除法只认奇数档「{2,4,8} 画出去是 {1,3,7}。这不是笔误」；InkWidth「预览必须问这里要数」（批次 X1）；MinNumberRadius=6（WR 遗留 WT 做掉「半径不足 4 就整颗不画会让序号凭空消失」）＋「必须与命中框同源」；Pivot/Origin（文字＝字块中心 RF-2）/ScalePivot（「缩放不走这里」）；WithScalePivotTowards 文字专属（几何不接线「没有反馈支撑就不动已工作的代码」）＋基线折叠「先拉左边再拉右边连两下就跳」＋局部框角「转过的字，包围盒的角落在字外面的空处」；MinScale=0.2/MaxScale=6；HandleSlop=12＋HandleSlopFor 随短边收缩（「固定 12 像素放在一行字上……每一次拖动都变成缩放」＋可测口径「再夹一道 (短边-1)/2」）；OnCorner 文字只认框外那半个角「把手本来就画在角上、有一半露在框外」；GrabAt 顺序刻意（旋转最优先→缩放→移动）＋日志原件史（[AnnoGrab] Move→[AnnoDrag] Move font 22→132 scale 1.000→6.000）＋DraggedBy 纯函数「None 明确什么都不改，不再与缩放共用兜底分支：兜底哪个都不该像缩放」；ScaleTowards 分母 0 保护；**AngleTowards :327 系数 `* 180d / Math.PI` 正确**（与片473 修的 CaptureGeometry.AngleDegrees 18d 实锤同式不同命——同仓两颗同式函数一对一错）；TransformedPoints 文字单独位似「比例用量出的宽高而不是 Scale 本身——字体宽度对倍数不是完全线性的」＋几何旋转矩阵；DrawFontHeight 夹 6–200；MinThickness=1/MaxThickness=48「上限由最宽的笔刷决定」——**数值闭环实查：Mosaic step×6=8×6=48 恰为上限**；ThicknessSteps {2,4,8}＋ThicknessNames 三键（条数有测试钉着）；ThicknessFor（Number→NumberRadii「这一档从来没被任何人读过」史；Highlighter×4/Mosaic×6/Text{2→16,4→22,8→32}）；ThicknessUnit 五臂（半径/字号/格子/笔刷/线）；DefaultFontHeight=22「标注要比被标注的字更大」；MosaicBlockSize=12；HighlighterAlpha=0x70；Palette 六色**BGR 字节序逐色核对全对**＋「刻意含黑与白」；Opaque「全仓库只有这一处字节→BGRA 拼法」＋WithAlpha＋EffectiveColorBgra；MinPoints（Text/Number 1 其他 2）；IsTwoPointTool＋EndPoint「永远是最后采到的那一点」（「松手后图形变得非常小：预览取最后一点，落笔取第二点」）；Problem 给原因不给 bool＋✅WI-65 片3 LocMessage 逐臂；ToolName/ToolNameKey（WI-51 常驻 ToolTip 重贴）；ToolHint 可空「⛔ 用一句空话冒充有话说」；ArrowBarbs 180°±30° 两翼「预览也要算同一套几何」；Bounds（文字 GDI 实测＋RotatedBox「斜着那一块的外接框」/Number 圆心半径「像素与命中框必须出自同一处」/Mosaic pad）；Corners 顺序；Contains。**i18n 键抽验 19/19 全存在**（anno.problem.×7/anno.unit.×5/anno.thickness.×3/anno.color.×2/anno.tool.polyline/anno.hint.eraser 于 UiStrings 实查）。→docs-only：build 0/0（2m20s）＋docgates 34/34（25s・docgates-476.trx）＋全量 8336/8336（7m22s・wi37c-476.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 109）——坑：本片无新条
- 下一刀：片477（Core.Capture 余档勘定：AnnotationPainter 334〔绘制端主档〕——此后 Core.Capture 12 档只余 AnnotationHub 327〔住 UI Services 侧〕与 AnnotationPainter 待审）
- 本地已积四十七个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百五十九、片477：AnnotationPainter.cs 深读（自主续片「jx」）——绘制端主档（纯托管像素运算/图元绘制/命中测试/马赛克固定网格/混合与混合罩）全档实读零实锤零修零观察项（334 行・rg 数）：**全绿审计面**：类 doc「纯托管像素运算（只有文字那一臂交给 GDI）」＋「四个落点吃同一份 BGRA 缓冲」＋「渲染路径必须可断言——『红色矩形在 (12,12) 那个像素上确实是红的』这种事单测能钉住，而 WinRT 的离屏渲染做不到」＋「输入缓冲一律不改：预览要拿同一份底图反复重烤……所以 Render 先复制」；Render 尺寸校验（badSize/bufferShort 两键 UiStrings :2187-2188 实查存在・三语 Entry）＋Clone＋逐条 Paint；Paint 用 Problem() 抛原因「静默跳过等于让用户对着一张少了字的图猜」＋✅WI-65 片3「这一处**当场念完再交出去**——它是异常消息，出口是日志与崩溃转储，⛔ 挂进语言表（P-184：没有屏幕宿主的话 ⛔ 为了『进表』而进表）」；switch 逐臂（Pen/Highlighter/PolyLine 同臂「顶点处不做斜接而是让圆头叠过去——少一处几何就少一处会算错」＋半透明笔 painted 罩「每个像素只混合一次……荧光笔涂出来一条深浅不匀的带子，等于没做对」；Eraser 无臂＝Problem() 已拦）；HitTest 从后往前「后画的盖在上面，命中的也该是它」；DrawNumber 实心圆不走混合＋「从前按半径大小决定画不画，序号缩到 0.2× 就长成图上没有、列表里还在（批次 WT）」（MinNumberRadius 互证）；RectangleOutline 四条 Segment；EllipseOutline 采样数按周长估「少采会在大椭圆上看见多边形」；Arrow 杆＋两翼（ArrowBarbs 共用・InkWidth 口径）；Segment→InkPath.Each→Disc（步进表唯一出处互证）；MosaicBrush 固定网格对齐两理由「来回涂同一条不会把格子错开成噪点；同一处涂两次结果完全一致（可重复操作是这类工具最基本的正确性）」＋「只碰中心落在笔刷圆里的格子：要么整块被打散、要么原样」＋负侧格 uint 滤除正确性核（向零取整少遍历必滤格＝无行为差）；Pixelate 平均色「真打散不是高斯模糊」＋Opaque 复用；Radius＝InkRadius 唯一出处（批次 XU・InkWidth 互证）；Write uint 越界一次比较＋alpha=255「交出去必须仍是不透明，否则 PNG 上会多出一个透明洞」（片466 互证）；Blend 退化直写＋alpha=0 早退。**疑点闭环不入实锤**：badSize/bufferShort 出口全异常（全仓零 catch・顶层处理器只写 StarLog 不上屏＝无屏幕宿主）却进语言表——链路核：①两键＝P-192 族（3f77739・10-26）交键历史合法存量；②CaptureFailureException 构造 `Exception(reason.Render())`＝**抛出那刻当场取词**（:7387 口径「⛔ 提前念完再冻住＝✅P-184」）；③「无宿主 ⛔ 交表」（:6680/:6704「保持 .Render()」）＝P-19x 后来**增量**口径（新句子不上表・维持现状非强制下表）——链路自洽不修；DrawNumber summary 与行内注释逐字重复＝纯装饰冗余不修。→docs-only：build 0/0（1m35s）＋docgates 34/34（23s・docgates-477.trx）＋全量 8336/8336（6m10s・wi37c-477.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 111）——坑：本片无新条
- 下一刀：片478（Core.Capture 12 档收官：AnnotationHub 327〔住 src\StarMark.UI\Services\・会话态唯一持有者・片466 ScreenshotService.IsCapturing 互证锚的主人〕——审毕则 Core.Capture 全目录收口）
- 本地已积四十八个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片475 a08fa5c＋片476 828ebef＋片477 8522e65）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十、片478：AnnotationHub.cs 深读（自主续片「jx」）——会话态唯一裁判主档（UI Services 侧・Core.Capture 全目录收官片）全档实读零实锤零修零观察项（**324 行・rg 数・交接档旧勘定 327＝误记**）：**全绿审计面**：类 doc「屏幕标注系统的**唯一裁判**（架构方案 §3.1）：整台机器上『此刻谁在吃鼠标』只有这里有一份答案。画布玻璃、截图遮罩、贴图、工具条都不再自己记模式布尔位——它们是这个状态机的**执行者**」＋三宿主特判稳态（R1）＋三条硬规矩（①**只有 Raise 能改会话态**且转移表在 Core〔AnnotationSessions〕②**一次转移四件副作用按固定顺序**：宿主开关→显隐与样式→Z 序归位→热键投影重注册「顺序写反过一次就是一次真机回归（摘键晚于建窗＝截图第一帧仍能唤起画布）」③**每帧只在这一处对账**〔AuditFrame〕三者一致才动窗・动完发事件让状态行改口）；IsSheetActive「不许各自再判一次 _busy」——**ScreenshotService.cs:53 `IsCapturing => AnnotationHub.IsSheetActive` 验真（片466 互证锚确认）**；Notice＝LocMessage（键＋实参）「拼死的字符串等于把语言定死在让位那一瞬间」（WI-51・坑表 #276 族）；Backdrop 会话态住这不住宿主（§3.2「多存一份就必然分岔」）；QuickPressInFlight「**唯一合法的『状态说穿透、窗口不穿透』时刻**」（WO 豁免）；Raise UI 线程回主「在别的线程上 new Window 会直接崩」＋BackdropTargetOf 分派「不塞进 Move 那张按态表——那张表回答的始终是『此刻谁吃鼠标』」＋**Sheet 期间 ToggleBoard 回执**「那条键这时是故意继续注册着的（摘掉就成了哑键）」（片472 互证）＋IsBlockedByBackdrop 拦「『点了没反应』与『功能坏了』在用户眼里是同一件事」（片475 互证）＋Apply false 退回原态「别把状态留在『说有板子却没有板子』」；**Apply 宿主开关口径（WO 真机教训全档最大一颗）**「宿主开／关问的是『这块板子该不该存在』与『它现在在不在』，**不是**『进没进截图态』……Board→Sheet 正好落进『关宿主』那一臂，CloseBoardHost() 里的 Screens.Clear() 把每块屏的笔迹连同宿主一起清掉……真机症状＝『画布上画的东西一按 F1 就全没了』（撤销栈里也没了，撤不回来）」＋Idle 时 Backdrop 复位「留着『白板开着』下一次开板子就是一屏莫名其妙的白」；ToggleBackdrop「板子还没开着时按它＝先开板子再上那块底：讲解的人按『白板』就是要一块白板」＋「点当前那块＝关掉」；ApplyBackdrop 唯一落点「先落地那块底、再补鼠标事件……底先落地就不会留下『底已换、样式还是旧态』的那一帧」（WO 定性互证）；**EnsureIdle 重看状态**「收尾必须重新看一眼状态，不能拿着进门时那份往下走……就是『用户关画布，反手给他开了一块板子』（真机可复现：只按 F1 截一张图，同时在设置里关掉『屏幕画布』）」；EscapeBoard 只接画布「那一侧三级是截图链的成熟资产（§6.2 沿用）」（EscapeRouter 互证）；HotkeyUndoRedo「**注意力在哪块面上就还给它**……『撤错东西』比『撤不动』糟得多，因为它看起来是成功了」（InkRouting・WD-8 互证）；AuditFrame「手上正有一笔时不验层；穿透态『不是我们』是设计本意」＋LayerFixGapMs=2s 节流＋**白板让位先放底**「先关白板再按常态交，两句都是真的」「半透明的幕布不会被拦：压暗着翻下面的 PPT 正是它的主要用法」（LayerRules 用例 5/C8 互证）；ReapplyHotkeys「只重投影、不改绑定」（片472 四入口互证）；Report 三级降级 NoticeCard→主窗提示条→StarLog。→**Core.Capture 全目录 12 档收官**（Annotation 681/AnnotationPainter 334/AnnotationStage 198/AnnotationHub 324/CaptureGeometry 368/EscapeRouter 49/InkDoc 221/InkOrder 31/InkPath 46/InkRouting 22/LayerRules 125〔PinGrouping 132/PinStore 204/Hotkeys 族 7 档亦审毕〕）。docs-only：build 0/0（2m18s）＋docgates 34/34（24s・docgates-478.trx）＋全量 8336/8336（7m58s・wi37c-478.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 113）——坑：本片无新条
- 下一刀：片479（勘定余档：Core.Capture 收官后转 UI Services 或 Integrations 层余档——候选 GdiTextDrawer〔片477 曾引用〕・CanvasService 等；以片479 实读为准）
- 本地已积四十九个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片476 828ebef＋片477 8522e65＋片478 6f903d5）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十一、片479：GdiTextDrawer.cs 深读（自主续片「jx」）——GDI 文字绘制主档（Integrations 层）全档实读抓 1 颗**落地即矛盾型 doc 实锤**修（418 行・rg 数）：**修（doc 谎改 doc・同 doc 内自相矛盾判例）**：LineHeight doc :166「用一段**没有任何降部/上部首字符**的探针量」——而代码 probe=`"Hxg"` 且行内注释自认「大写 + 小写 x + 带降部的 g：CellHeight 本来就含这两者」（doc 与注释同 commit `e8c04e6` 落地即矛盾＝**落地即矛盾型**：探针恰恰**刻意含**上部首（H）与降部（g），doc 那半句生而就错）；修：doc 改口「用一段固定探针量（刻意挑了带上部首与降部的字：单元高本来就把这两者含在内）」如实对齐现状，保留原意图「不拿整段文字去量」。**全绿审计面**：类 doc「为什么用 GDI 而不是 XAML 渲染：**输出要能被实测**……GDI 这条路是同一份像素、同一套字距，探针与单测都能画完直接断言像素」（AnnotationPainter 同理由族・片477 互证）＋「画之前先把目标那一块的原像素搬进临时 DIB，再在上面写字……字底下的背景天然就是对的」；Draw「宁抛不静默」＋多行逐行排「编辑框里看到的换行与松手后画出去的成品是同一件事」（片477 互证）＋相交裁剪「切掉而不是越界写」＋「整段都在画布外：没东西可画，也不算错」＋tile 位置补偿＋GdiFlush「不刷的话读回来可能是旧的位图内存」＋alpha 补回 255「存出去是个洞」（片466/477 互证）＋finally 先反选再删；Measure「**只能量，不能估**：中文与英文差着两三倍」＋**finally 反选纪律（片424 历史锚）**「字体还选在 DC 里时 DeleteObject 拒删……每失败一次漏一支 HFONT（GDI 对象每进程上限 1 万）」；**DrawRotated 两路关键差别**「一旦转起来，字模是个方块而字是斜的，整个方块搬过去就会在字周围留下一片脏斑。所以这里只取『这一像素有多少墨』」＋黑底自己清「CreateDIBSection 不承诺位图内存的初值」＋覆盖率三通道 max＋ink==0「不糊出脏斑」；Sample 双线性「越界的角＝没墨（权重不重新归一，正是『边缘淡出』）」；CreateFont 字体链（雅黑 UI→雅黑→Segoe UI「中英混排是常态」）＋负 lfHeight＋PerMonitorV2 设备像素；**grayscale 抗锯齿理由**「ClearType 是亚像素渲染——同一个笔画在 R/G/B 三个通道上给的是三个不同的值，拿它当 alpha 会转出一排彩边」；AllocTopDown32Header「与 GdiScreenCapture 同一课」；ColorRefOf「红蓝互换只有眼睛看得出来，所以这里有单测钉着」——**验真**：AnnotationPainterTests :488 `px[2] > 128 && px[0] < 128` 位序断言（Text 臂→Draw→ColorRefOf 整链）成立。验证：build 0/0（2m03s）＋docgates 34/34（21s・docgates-479.trx）＋全量 8336/8336（7m03s・wi37c-479.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 115）——坑：本片无新条
- 下一刀：片480（Integrations.Capture 目录续勘：TextGeometry 99＋BitmapTransform 129＋GdiScreenCapture 258 余三档；此后转 Clipboard 或 SystemTray 族勘定）
- 本地已积五十个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十二、片480：TextGeometry.cs＋BitmapTransform.cs＋GdiScreenCapture.cs 三档并片（自主续片「jx」）——Integrations.Capture 目录收官片全档实读抓 1 颗**落地即矛盾型行内注释实锤**修（99＋129＋258 行・rg 数）：**修（GdiScreenCapture EncodePngAsync :168・doc 谎改 doc 族）**：行内注释「调用方拿到 null 就不会再管这个流了」——该 catch 路径实际 `throw`（调用方拿到的是异常不是 null；null 只来自 :155 参数校验、彼时流尚未创建），同 commit `44b9fee` 落地即矛盾（**落地即矛盾型**）；修：「这一抛出去调用方就再也拿不到这个流，没人会替它关」如实对齐控制流。**GdiScreenCapture 全绿面**：CaptureResult「『什么都没截到』与『截到一张全黑的画面』必须不是一回事」＋LocMessage 不念完（✅WI-65 片4・与 AnnotationHub Notice 同族互证）；「刻意不做的事」①独占全屏黑帧「要在界面上说清楚，而不是静默给用户一张黑图」②不用 Windows.Graphics.Capture；Per-Monitor-V2「否则坐标被虚拟化、抓回来的是缩放过的模糊画面」；MaxPixelBufferBytes=512MB「再大就说明坐标被算坏了，宁可不截」；**BitBlt SRCCOPY|CAPTUREBLT**「没有它，『始终置顶』的那类窗口会从截出来的画面里消失」；BITMAPINFOHEADER 头+余量「与批次 MK 同一课」——**与 GdiTextDrawer『与 GdiScreenCapture 同一课』互证闭环**；先摘位图再 GetDIBits「部分驱动上直接返回 0（不带错误码）」＋摘后 oldObject 置零防重复反选；MakeOpaque（PNG 洞族互证）；**偏移常量历史锚**「把 biPlanes 记成偏移 10……『负高度』被读成正的 129872 行，GetDIBits 返回 0 行且**不带错误码**——只有真机跑一次才看得见（错误码为 0 的失败在日志里和成功一样安静）」；SavePngAsync「调用方负责把『存不下』显示出来」；EncodePngAsync「**编码只这一处**：落盘与『复制到剪贴板』各写一遍早晚会写出两种尺寸或两种 alpha 处理」；Crop「越界由 CaptureGeometry.CropProblem 拦」（片473 互证）。**TextGeometry 全绿面**：「两处各写一遍三角函数，就会长成『字转走了、框还横在原地』——真机反馈的『文字显著脱离文字框范围内』」＋顺时针口径（片473 互证）；RotationOf「**90° 的整数倍要钉成精确值**：Math.Cos(90°) 给的是 6.1e-17……『转 90° 再转回 0°』拿不回同一张图（可重复性）」（片477 同族）；SourceOf 反向映射 **R(−θ) 数学验核与正向自洽全对**＋像素中心取样各减 0.5。**BitmapTransform 全绿面**：「**只有 90° 离散旋转与镜像**……用户裁决只留左/右 90° 与水平/垂直翻转四种姿态」（片473 PT 批次**同一用户裁决互证**）；Rotate90/Flip 映射数学核过全对；Crop「夹完不足一个像素时抛出——交一张 0×0 的图等于静默失败」；DimOutside「标注要能越出选区显示，就不能再让 XAML 压暗层叠在上面」＋「选区内本来就不含压暗，交出去的图天然干净」＋keep<=0 早退＝不可达防御分支（唯一调用面 CaptureOverlayWindow.Selection.cs:534 alpha=0x66・不修）。验证：build 0/0（3m31s）＋docgates 34/34（23s・docgates-480.trx）＋全量 8336/8336（8m20s・wi37c-480.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 117）——**Integrations.Capture 目录 4 档收官**——坑：本片无新条
- 下一刀：片481（Integrations 层续勘：Canvas 族三档 BackdropBlend 42/CanvasNative 234/LayeredCanvasWindow 629；此后 Clipboard 族〔ClipboardWatcher 702 最大〕或 SystemTray 族勘定）
- 本地已积五十一个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十三、片481：LayeredCanvasWindow.cs＋CanvasNative.cs＋BackdropBlend.cs 三档并片（自主续片「jx」）——Canvas 分层窗族收官片全档实读抓 2 颗 doc 实锤修（629＋234＋42 行・rg 数）：**修①（LayeredCanvasWindow 类 doc・批改推翻后未更新型〔片459 判例〕）**：「三条只有这类窗才会遇到的事」——下面列举 ①SetCapture ②BeginPaint/EndPaint ③WndProc 委托静态引用 ④WM_NCHITTEST 当场决定＝**四条**；git 考古：初版 `4281413`（批次 WB-2）恰为三条①②③，后加 ④ 计数未跟＝残句；修「三条」→「四条」。**修②（SetVisible・双 summary 残段〔片439/442 判例〕）**：「显示／隐藏这块板子（隐藏后笔迹仍在内存里，回来还在）」旧版残段紧接完整重写版第二 summary 未删（编译器容忍双 summary 无警告・build 抓不到）；修：删残段行。**LayeredCanvasWindow 全绿面**：「纯 Win32 分层窗……Snipaste / Epic Pen / gInk 全部走分层窗，这里不是另辟蹊径而是走那条被验证过的路」＋四条钉在代码上；**BlankPixel=0x01000000「alpha=1 而不是 0」**「分层窗的鼠标命中测试是逐像素看的——alpha=0 的像素永远不算这个窗的……『擦干净』写成 0 的症状是：在擦过的那块地方点不动、也画不上（真机反馈的『选了中国画笔还是画不了』）」＋「所有写『空白』的地方都必须用这个值……漏一处就有一块区域重新变成『点不动』，而且那块正好是用户刚刚画过的地方——最难复现的那种」——**与 BackdropBlend a≤1 哨兵互证闭环**；构造失败自收尸（片424）；开局 PresentAll「分层窗在第一次 UpdateLayeredWindow 之前，系统那边那层是**全 alpha=0**……真机症状（批次 WO）：『有时能画有时不能』。空白像素必须是 alpha=1 并且**真的交上去**，两条缺一不可」；ReleasePointerCapture 静态「**整条线程级的动作**……玻璃被藏起来的那一刻必须叫一次：捕获不会因为窗被隐藏而失效……整场截图卡在暗幕上」（AnnotationHub Apply 互证）；SetClickThrough 补 SWP_FRAMECHANGED「**必须带 SWP_NOZORDER**：顺手把自己提到 topmost 链顶端的话，画布会盖到工具条之上，而工具条是穿透态下唯一还能用鼠标点到的出口」；StyleClickThrough「读的是样式位本身，不是我们自己记的旗标。两者可以分岔……『工具条说绘制中、点下去却画不上』」（AuditFrame 互证闭环）；BackdropArgb「**只活在提交那一步，绝不写进 Pixels**……底白一旦进了缓冲，『取大』就当场失效」（CanvasCompositor 互证）；**Dispose 先拆 DC 再删位图（片424・内存挖掘头名）**「_dib 从建窗起就**选在** _memDc 里，位图还选在 DC 里时 DeleteObject 拒删……整块全屏 DIB section（4K 屏约 33MB）漏到进程退出」；Push「分支在循环外（批次 WG 纪律）」＋亮区行区间切三段成环＋ULW_ALPHA＋兜底老接口；光标双失守「递的是 IDC_* **资源号**而不是句柄……（真机『画布上是横向双向箭头』）」「宁可让它走默认处理，也不要『设了个寂寞还宣称已处理』」；CreateArgbDib biSize 验核（BITMAPINFO header-only 40 字节＝正确）；WM_NCHITTEST「命中测试是『这一按归谁』被决定的那一刻」。**CanvasNative 全绿面**：「只补画布缺的那几件——同一件事在两处各声明一遍是这个仓库反复出坑的地方」＋POINT 复用「抄一次就对不齐一次」；HTTRANSPARENT「按点、当场生效的——不隔一帧」；GetAsyncKeyState「只看最高位」；ULW_ALPHA「0 不是『什么都不做』，而是『不要用混合函数』」（真机『一按画笔整块屏幕像卡死了』）；HWND_TOP「带内提到最前」（真机『工具条被画布压在下面』）；BLENDFUNCTION「顺序写错不会报错、只会让整块板子变成不透明的灰」；UPDATELAYEREDWINDOWINFO 槽位与 winuser.h 逐字验核对齐＋「名字要按槽位起」（真机『一按下笔整块屏幕变成一面墙』）；SetCursor 双参数旧错（真机『看不见鼠标、点不到任何东西』）；WindowFromPoint「批次 WD-7……要认『自己人』只能比进程」；LoWordPoint「都是 signed：多屏负原点时会读出大正数」。**BackdropBlend 全绿面**：「一条式子同时服务两块底……**没有第二个『白板专用』混合式**——两份迟早分岔」＋除以 255 整数近似「**不是**直接 >>8：后者会系统性偏暗（inv=127 时少 1），整块板子像蒙了层灰」——**混合数学验核全对**（预乘 over・a≤1 哨兵「若只认 a==0，整块白板会停在 254」・a==255「一点底都不掺」・四通道同 alpha）；「幕布亮区不走这里……传 0 进来会把空白像素算成 alpha=0——亮区里就『点不动、也画不上』（批次 WO 另一个入口）」。验证：build 0/0（4m53s）＋docgates 34/34（32s・docgates-481.trx）＋全量 8336/8336（11m31s・wi37c-481.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 119）——**Canvas 族三档收官**——坑：本片无新条
- 下一刀：片482（Integrations 层续勘：Clipboard 族七档〔AnsiText 124/ClipboardDropAudit 130/ClipboardDropFileStore 226/ClipboardExcerpt 94/ClipboardImageStore 467/ClipboardNative 182/ClipboardWatcher 702〕待勘，或 SystemTray 族三档〔NativeMethods 257/TrayHost 400/TrayWidgetMenu 35〕；以片482 实读为准）
- 本地已积五十二个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十四、片482：AnsiText.cs＋ClipboardExcerpt.cs＋ClipboardNative.cs＋ClipboardDropAudit.cs＋ClipboardDropFileStore.cs 五小档并片（自主续片「jx」）——Clipboard 族前半全档实读零实锤零修零观察项（124＋94＋182＋130＋226 行・rg 数）：**AnsiText 全绿**（P-35）：MultiByteToWideChar 而非 CodePages「不加依赖，也不会出现『我们内置的码页表与系统实际配置不一致』这种第二种错」；Abstractions 只放纯函数「参数**没有默认值**——留一个『默认＝逐字节宽化』的可选参数，就是给未来的调用方留一条静默退回乱码的路」；**CharSet.Unicode 教训锚**「默认是 Ansi，char[] 按**一个字节一个字符**封送……症状是『路径变成了 8 个空字符』（本批第一次跑就是这样）」；OEM≠ACP 约定（P-18）「CF_TEXT 定义为『当前 OEM 码页』，CF_HDROP 非宽形式是 ANSI——按约定走才不猜」「简体中文 Windows 两者都是 936 ⇒ 没有差别；差别只在 OEM≠ACP 的机器（如英文机 437 vs 1252）」；UTF-16 1200/1201 先接住（「实测返回 0 ⇒ 宽化兜底，症状是『每个字节各变成一个字符』——PowerShell 存出来的 UTF-16 文本文件正好就是这副样子」）；WidenedInstead 兜底不静默「一定留一条 Warn」。**ClipboardExcerpt 全绿**（片390·P-336 余刀）：七臂枚举；「与 Win32 完全解耦……安全闸门集中在这一层与策略层，采集窗口本身没有绕过它的能力」；「闸门口径＝手贴面的自动化，**不是第二套**……跨路重复**绝大多数**仍能撞上」如实承认差异残留；**目标在吗（孤儿防线）**「挂上去就是一行读侧永远查不见的孤儿——无外键是这族表的宽容，不是这条路的许可」（片466/467 互证）；「全跳过臂都不抛（后台管道 ⛔ 崩溃面）」。**ClipboardNative 全绿**：「刻意用裸 Win32 而不是 WinUI 的 Clipboard.GetContent()：后者要求 STA 且要在窗口生命周期内 await，在『提权会话＋后台线程池』这条组合下比 Win32 脆得多（文件选择器上付过学费）」；**CF_BITMAP 刻意不试**「v1 明确放弃并写在这儿……为『少数应用才给的兼容格式』多开一条取像素的路，就多一处只能真机验的错」（✅P-262 同族）；「某个格式超限/解不动时把原因记下来并继续试下一个：同一帧常常同时挂着 DIB 与 PNG」reason ??= 保留首因（F10「超限出声」）；ReadGlobal 不 GlobalFree「不假设句柄归我们所有」＋**超限单独报**「一个 null 同时表示『句柄拿不到』与『这帧太大不要了』，采集侧就没法照 §3-Q1① 给用户一句真话」。**ClipboardDropAudit 全绿**（片292）：「启动那一条**一件不删、一行库也不写**（分叉一甲）：行级缺失标记语义不清（一行三件缺一件，标谁？）；无状态＝天然幂等（§3-Q6 第三类反向免费得到）」；「返回 null＝**没跑成**。调用方不许把 null 当成『一切正常』」；CleanAsync **不接界面传来的名单**「中间一次『同一件再拖』或备份恢复就可能让某个名字重新被历史条目认领——按旧名单删就等于删活文件」（删前重扫）＋「没得清：这不是失败，也不许报『清理完成』」；BytesOf OrdinalIgnoreCase「NTFS 大小写不敏感……两处不同就会算出两种体积」；DeleteAll 体积删前取「『清掉了多少 MB』是用户按下去之后唯一想看的数」。**ClipboardDropFileStore 全绿**（✅P-307 第二刀・乙）：「这一边只做**会失败的那一半**——磁盘满、杀毒锁文件、用户手删目录，每一条都得失败得出原因且绝不把拖放链炸掉」；「**幂等是这里的全部要点**：第二次写同一个名字＝什么都不改、只报名字——否则回放那一刻重写一遍，就把『本机那一份可能正被用户改着』的件悄悄换回拖进来的旧字节」；WriteLock「锁的是临时名，不是最终名……先改名的那条会把**另一条写到一半的字节**当成完整件搬走——锁住的是这个窗口，不是慢，是**混**」；tmp+Move(overwrite:false)「进程半途被杀，盘上只能多一个 *.tmp 残货，不会出现『半个文件顶着正式名字』」；IOException when File.Exists(final) 过滤器「撞名＝同内容已在：按成功」；PlanBackup「刻意只交名字、**不读内容**——报出去的件数与字节都以『真进了包』为准」；TryOpenForPackage「**先开流、后建条目**（zip 的 Create 模式建了就收不回，留下零字节成员等于在包里冒充『这件有』）」；WriteBackFromBackupAsync **白名单第二道**「压缩包里的条目名是外部数据」＋「**已存在的同名文件不覆盖**：本机那件可能正是用户自己放回来的，拿一份旧备份换掉它是净损失」＋「少这一句（CreateDirectory），恢复就变成『条目都回来了、每件都报没能写入』」＋「半件不如没有：别让残货占着名册」。验证：build 0/0（2m05s）＋docgates 34/34（29s・docgates-482.trx）＋全量 8336/8336（9m10s・wi37c-482.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 121）——坑：本片无新条
- 下一刀：片483（Clipboard 族后半收官：ClipboardImageStore 467＋ClipboardWatcher 702 两档〔族内最大〕；此后 SystemTray 族三档或 Ocr/ScreenOcrReader 152）
- 本地已积五十三个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十五、片483：ClipboardImageStore.cs 大档深读（自主续片「jx」）——Clipboard 族图片文件侧全档实读（467 行・rg 数）修 1 颗**落地即矛盾型实锤**（code-fix）：WritePairAsync 缩略图失败分支 :80 `TryDelete(thumbName)`——行内注释「改名没成功就别留下残留」声称清残货，实际删的是 thumbName 本名（final 路径）；而 WriteAtomicAsync 失败残留的半截字节挂在 `TempNameOf(thumbName)`（`name + ".tmp"`，ClipAssets.cs:103）上，**删不到**——同 commit `173082d` 落地时 :88（现 :91）已承诺「先写 *.tmp 再同卷改名：留下的只能是临时件」，:77 却按「final 会残留半张」去删 final 本名＝**同 commit 自相矛盾**（片471/479/480 判例）；行为副作用：final 在＝旧缩略图（主图被手删而缩略图幸存的边缘场景）反被误删，残货 temp 留着等启动对账。修为 `TryDelete(ClipAssets.TempNameOf(thumbName))`（与同库 ClipboardDropFileStore :455 同款先例）＋注释改准确「写失败的半截字节只可能挂在 *.tmp 那个临时名上（final 永远不会是半张），清的是残货，别误删盘上已有的旧缩略图」。考古定案：`git log -S` 唯一初版 173082d 即此形态（非后来改坏）；测试面无运行时钉子（仅 SourceGate 形状门 PngEncodingStillHasExactlyOneHome）。全绿面：「失败必须带得出原因且绝不让采集链抛出去（ClipboardWatcher 的读循环兜着）」/public 理由「『占用』数字只有这一份枚举口径」/「缩略图编码失败时只写主图并返回成功（列表回退解码主图 2a）」/TryReadEntryImage「全仓『为解码而读盘』与『解 PNG』各只有这一处」＋**file:// URI 真机教训**「把 file:// URI 交给 SetBitmap——目标程序粘出来是一串路径，采集侧又把那行路径记成一条新历史」/「q60 没拧上去」两条路编译不过＋「刻意不为一个数字去反射」/「转码救不了超帽，白烧一次 WinRT 只会再多等几秒才说出同一句『太大』」/P-199 口径（日志原话 ⛔ 递上提示卡・批次片117 第二刀）/StreamOf「必须 Flush……症状是『复制成功、粘出来什么都没有』（单测一把就红）」/PlanBackup「只交名字不读内容」＋clipMissing 反向问盘（§3-Q6 第三类）/WriteBackFromBackupAsync 白名单第二道＋「已存在的同名文件不覆盖」＋CreateDirectory 换机恢复理由。验真：remarks「与 GdiScreenCapture 同一做法」＝两档均不加 [SupportedOSPlatform] 特性＋工程 SupportedOSPlatformVersion=10.0.19041 实核 ✓。验证：build 0/0（3m17s）＋docgates 34/34（28s・docgates-483.trx）＋全量 8336/8336（9m42s・wi37c-483.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 123）——坑：本片无新条
- 下一刀：片484（Clipboard 族收官：ClipboardWatcher.cs 702 行〔族内最大〕；疑点随档核：ClipboardWatcher :217 `WritePairAsync(main, thumb ?? main, pngBytes, jpeg)`——thumb 为 null 而 jpeg 非 null 时是否会用缩略图 JPEG 覆盖主图 PNG，需读上下文定案）
- 本地已积五十四个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十六、片484：ClipboardWatcher.cs 族内最大档深读（自主续片「jx」）——**Clipboard 族 7 档收官**：702 行四类共档（ClipboardCapture 裁决落库链路/ClipboardWatcher 采集窗口/ClipboardAssetAudit 启动对账清理/CleanupOutcome）全档实读零实锤零修零观察项。**片483 遗留疑点闭环**：:217 `WritePairAsync(main, thumb ?? main, …)` 的 `?? main` 判定＝**不可达死分支不修**（片480 口径）——行 extra ThumbKey 写侧双保恒非空：BuildImage 必写 `ClipAssets.ThumbNameOf`（初版 6876220 起 `_thumb` 后缀＋不同扩展≠MainName）＋MergeForReplay→Write :158「缺则补 draft 新名」，初版 173082d 即同构；而「旧行缩略图回落到主图名」（PlanBackup :375 注释）定案＝**ImageOf :483-485 读侧回落机制**（`ThumbFileName(item) ?? main`，「UI 拿主图当缩略图只是费点解码，编一个『看着像临时件』的名字反而会误导对账去删它」）——服务 UI 与 PlanBackup seen 去重「别带两遍」，doc 准确互证闭环。全绿面：**ClipboardCapture**「顺序是刻意的：先解像素→门禁→去重→算身份→落库→最后才写文件——先写文件就会每次回放都落一个新名字，旧文件立刻变孤儿（§3-Q6）」/「像素是这条链的唯一通货……『我们写回的图被系统重排成 DIB 再回来』就会字节不同⇒一次自回声」/「『没记上』是可接受的，『没人知道为什么没记上』不是」/P-306 拖入口「不走去抖/回声」「前台排除清单不适用（拖进来是用户亲手指定要记的那一下）」/ImportDroppedFilesAsync「名单带在草稿上而不是落库后再补写……多一处『补写失败＝件在、名字不在』的孤儿窗口」/WriteImageEntryAsync 共享尾段（P-307 第二刀）「身份、名字、写盘只有这一份」＋「上限按具名参数递进去（写成位置参数＝把它交给了文本桶，串了位不会报错、只会少留或多留）」＋「行已经在了、文件没写成：这是 §3-Q6 第一类的另一半来源。不静默」。**ClipboardWatcher**「为什么不挂在托盘窗口上：托盘受『常驻托盘』开关控制……独立窗口让两个开关各管各的」/「WndProc 里绝不做 IO……同一时刻最多一轮在途，期间到达的通知合并成一轮」/**GWLP_USERDATA 教训锚**「lpParam 只会出现在 WM_NCCREATE 的 CREATESTRUCT 里，不会自动落进 GWLP_USERDATA；该原生偏移在 SDK 头文件里有两种并存写法，取错了不会编译报错……只会让 WndProc 永远读到 0 ⇒ 一条都不记，而界面照样显示『已开始记录』——最难查的那种失效」（静态 _current 结构性排除）/TryStart 顺序「先接上派发目标、最后才挂监听。反过来会留一条窄缝（WM_CLIPBOARDUPDATE 不会重发）」/Stop「先把句柄摘走再销毁……摘零后 WM_DESTROY 分支的句柄比对自然失败，重入在结构上不可能发生」/EnsureClassRegistered 1410=ERROR_CLASS_ALREADY_EXISTS 复用/WndProcStatic「原生 WNDPROC 里逃出的异常会直接终结常驻进程（与 TrayHost 同一教训）：全程兜住」＋「句柄比对是为了挡住『旧窗口的尾讯』」/ReadLoopAsync「读一帧要几十毫秒，期间用户可能刚把开关关掉：落库前再判一次」＋「上限在这一刻现读（不是启动时快照一份）」＋**「只记标题……正文绝不进日志——日志会把历史变成明文副本的第二份」**＋自动摘抄臂「『历史没记上的，摘抄也不挂』，一道闸门两本账共用」＋finally 补跑「在途结束时又来过的话补跑一轮，避免『最后一次复制没记上』」/IsRunning「名字刻意不叫 IsAvailable」/Dispose「_writeGate ⛔ 有意不随 Dispose 释放（片428）……闸与进程同寿命」/NoteOwnWrite(pixels)「吃像素不吃文件名：系统会把我们写的 PNG 重排成 CF_DIB 再广播回来，字节必然不同」。**ClipboardAssetAudit**「启动那一条一件都不删——静默批量删除是任何一次『我在帮你清理』都换不回来的一类动作」/「全部只问这一处」/「返回 null＝没跑成。调用方不许把 null 当成『一切正常』」/CleanAsync「不接界面传来的名单」/DeleteAll「体积要在删之前取」/CleanupOutcome「孤儿与临时件分开报：合成一个数，用户分不清『历史残留』与『半件』」。互证：ClipboardExcerpt 四 case（片482）↔ AttachAsync 调用 :507；MainExists 早退 :213 ↔ 片483 WritePairAsync。验证：build 0/0（2m38s）＋docgates 34/34（17s・docgates-484.trx）＋全量 8336/8336（4m41s・wi37c-484.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 125）——坑：本片无新条
- 下一刀：片485（SystemTray 族三档：NativeMethods 257/TrayHost 400/TrayWidgetMenu 35——族收官小片；或 Ocr/ScreenOcrReader 152）
- 本地已积五十五个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十七、片485：SystemTray 族三档并片（自主续片「jx」）——NativeMethods 257＋TrayHost 400＋TrayWidgetMenu 35（692 行）**SystemTray 族收官**，全档实读修 1 颗**「审计漏了在场对象」型实锤**（片448 判例变体・code-fix）：TrayHost.ShowContextMenu「桌面组件」子菜单 :256-266——`sub = CreatePopupMenu()` 之后、挂入父菜单（:266）之前，:259 `IsWidgetEnabled?.Invoke(items[i].Kind)` 是宿主注入的托管回调、会抛；抛点处 sub 尚未挂入父菜单，finally 的 `DestroyMenu(menu)` 收不回它＝HMENU 泄漏窄窗，与 :287-289 doc「菜单句柄只有这一处出口（片425）……**finally 覆盖全部出路**」过强声称冲突。考古定案：`git log -S`＋`merge-base --is-ancestor`——b010498（Widgets 2.0・先）已带 IsWidgetEnabled，dedee36（片425・后）加 finally 时审计动机只点名 CommandProvider（其调用点 :270 在 sub 挂入 :266 之后→finally 真覆盖）；**在场对象被漏审**＝「finally 覆盖全部出路」落地即不实。修＝勾选态与取词前置到 sub 创建之前（`rows` 数组先算 flags+标签，sub 建出来之后的循环纯 Win32）＋注释三行讲理由；Locale.T 验真「缺键不抛返回 ⟨key⟩」（Locale.cs:175-185）。**验证翻车与收口**：首轮全量 1 红（8335/8336）——AsyncEscapeGateTests:119「TrackPopupMenuEx 必须在 try 段里」IndexOf 顺序门被新注释里的「finally」首现位置骗过（SourceGate 假红）→改注释避开判据词→rg 复核首现顺序（TrackPopupMenuEx :284 < finally :289）→**记坑 #1215**（#123「注释计入禁词计数」同族新形态：顺序门 IndexOf 被注释提前；全量收口价值实证——这颗假红只有全量抓得住）。测试面三门预核：AsyncEscapeGate 只钉 `DestroyMenu(menu);` finally 位置（未动）・I18nWiringGate 只扫方法体内中文字符串字面量（注释安全）・PinGroupGate 钉发号唯一（未动）。全绿面：**NativeMethods**——批次 RV 旗标删除理由「Win11 返回 TRUE 而屏幕上什么都不显示……留一个会谎报成功的面板，比没有面板更糟」/:190-191 防误删警告锚「四颗不是托盘在用，是 Canvas/LayeredCanvasWindow 在用——按目录数引用会把它们当死代码删掉（本批就删错过一次）」（片481 消费面验真）/OpenClipboard remarks（与 ClipboardNative OpenTries 互证）/GWL_USERDATA=-21（对照 ClipboardWatcher 卷首教训）/BITMAPINFO :118-132 header-only 40 字节（片481 验核证据）。**TrayHost**——WidgetMenuItems「第二份清单必然漂移（P-62b）」/CommandProvider「用回调而不是属性快照」/TrayCommandItem「只按『渲染顺序+起始号』发号」「父行照样占一个号位」/号段审计（1001-1004/1100-1199+1200/1201/5000+ 互不撞 ✓）/_current 静态派发「第二轮新建的托盘窗口把消息全发给上一轮那个实例（批次 P-32 ①）」/Initialize 半成品收尸（片425）/WndProc「异常……只能落到 AppDomain（IsTerminating=true）或直接 fail-fast ⇒ 托盘右键一次就能把常驻应用带走」/WM_DESTROY「⛔ 再调 DestroyWindow——二次销毁 Win32 直接返回失败」/SetTip「tooltip 是 Win32 资源，进不了附带属性那棵树」/LoadTrayIcon「几何只在生成器一处（批次 VC）」「不许静默（P-53 那一族）」/Dispose「兜的是 Initialize 中途失败、窗口压根没建成那一支」。**TrayWidgetMenu**——「为什么单独成一个类」撞号教训「只有 10 个槽……第 11、12 项就会直接占掉这两个号 ⇒ **点『天气』实际执行的是『全部显示』**」/TrayWidgetItem「TitleKey 交的是键而不是成品串（P-172 同族病；批次 WI-2o）」。验证：build 0/0（首轮 2m56s・改注释后重跑 1m45s）＋docgates 34/34（33s→26s・docgates-485.trx）＋全量首轮 1 红（假红 #1215）→修正后 8336/8336（9m00s・wi37c-485.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・TestResults 只留 trx 127）——坑：**#1215 入档**（顺序门 IndexOf 被注释提前・#123 同族新形态）
- 下一刀：片486（Ocr/ScreenOcrReader 152；或 Integrations 余族：Ai 3 档（AiGateway 104/AiHttp 170/AiProviders 179）/Bookmarks 5 档/Ditto 2 档（DittoDatabaseReader 244/DittoSource 234）/Everything 3 档（EverythingDownloadTrust 177/EverythingInterop 517/EverythingQueryQueue 717）/Feed 1 档（RssClient 180）/GitHub 4 档（GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265））
- 本地已积五十六个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十八、片486：ScreenOcrReader.cs 单档并片（自主续片「jx」）——Integrations.Ocr 族 152 行**单档收官**（docs-only・零实锤零修零观察项）：全档实读。全绿面：类 doc 三块架构声称全验真——①「零新增依赖（引擎在 Windows SDK 里）、完全离线、不发任何网络请求」②职责切分「本文件不做任何『怎么拼成一段话』的判断——那在 StarMark.Core.Ocr.OcrText（可单测）」——**OcrText 存在性验真**（StarMark.Core\Ocr\OcrText.cs・133 行・Core 侧余档）③「引擎语言取用户配置语言并随结果回报——『按哪种认的』是事后判断结果的唯一线索」（:130 随 Success 与 Fail 双路回报 :115/:138 ✓）。**OcrLine 二义名消歧**（:9-11）：「Windows.Media.Ocr 里也有一个 OcrLine……我们的模型才是这个仓库里的正主，所以别名指给它」。**i18n 七键全验真**（UiStrings.cs :2408-2430）：ocr.engine.noLanguagePack/languagesPresent/langJoin/badSize/shortBuffer/tagCreateFailed/incomplete 逐一在场——NoEngineReason「批次片117 起交 LocMessage……交 string 就等于让英文与日文界面念中文」＋「语言列表是系统给的标签＝数据，逐颗走 common.rawValue，连接号交表里的 ocr.engine.langJoin（⛔ 在这里写『、』）」（P-199 族口径 ✓）；catch 块同口径「引擎/WinRT 那句原文是机器文本⇒只有它走 common.rawValue 那道数据门；外面那句『没完成』是我们的话」（:136）。**先验两闸**（:103-106）：badSize 与 shortBuffer 分开报——「交给引擎只会拿到空结果」/「会读到越界数据」。**AlternativeLanguages 白等口径**（:64-79）：「最多两条，多的排在后面 = 白等」——`list.Count >= 2` break ✓。**Write 的所有权纪律**（:142-151）：「刻意不 dispose 这个 DataWriter：DetachBuffer() 之后 writer 已经交出所有权，再 Close/Dispose 就是使用已失效的对象（实测能跑通、也实测不必收尾）」——与片424 流 Dispose 纪律不冲突（所有权已交出・doc 有实测背书）。LastError 通道分离「可用性判断与失败原因必须能分开看」＋RecognizeAsync 成功清空 :129。验证：build 0/0（2m33s）＋docgates 34/34（29s・docgates-486.trx）＋全量 8336/8336（9m05s・wi37c-486.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 129・nontrx 0）——坑：无新增
- 下一刀：片487（Integrations 余族：Ai 3 档（AiGateway 104/AiHttp 170/AiProviders 179）或 Bookmarks 5 档或 Ditto 2 档（DittoDatabaseReader 244/DittoSource 234）或 Everything 3 档（EverythingDownloadTrust 177/EverythingInterop 517/EverythingQueryQueue 717）或 Feed 1 档（RssClient 180）或 GitHub 4 档（GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265）；Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133）
- 本地已积五十七个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百六十九、片487：Ai 族三档并片（自主续片「jx」）——AiGateway 104＋AiHttp 170＋AiProviders 179（453 行）**Ai 族收官**（docs-only・零实锤零修零观察项）：全档实读。全绿面：**AiGateway**——单点闸门口径「『能不能用』只在这里判一次，『用哪个实现』只在这里选一次——扩展项目两处各写一遍 apiKey 非空 结果漏掉 Ollama 免 Key，出现了『本机明明能用，界面说没配置』的故障」／CompleteAsync「配置不成立时直接回原因，一个包都不发：未开启的通道还在偷偷连外部端点，就是『AI 默认关闭』这条边界说过的话不算数」／ProbeAsync「刻意不先过 AiSettings.Problem：用户点它的时候往往正是还没配好的时候，拦住不让人试，等于把唯一的诊断入口锁在诊断对象后面」／「『通了但模型名不对』不算成功」／catch 双闸（用户取消 throw 控制流不吞）＋日志取词时机（P-184 口径）。**AiHttp**——AiTransport 形状分离「『没连上』与『连上了但报错』必须是两种形状」／「超时由每一次调用自己带（本地大模型首次装载可能要一两分钟，而『列一下有哪些模型』要快），所以 HttpClient.Timeout 一律置为无限——把两种时限混在同一个地方，结果一定是其中一种被另一种将就」／MaxReplyBytes 4MB＋ResponseHeadersRead＋限长读「服务方一直喂也不会把内存吃掉」／DefaultUserAgent（片356·P-311 第四刀）「.NET HttpClient 默认不带 UA，Cloudflare 前置的 OpenAI 兼容端点（Bailu 这类）把无名客户端 403/1010 拦在门外——两半都是真的：浏览器形那半过墙（对 Bailu 实测：裸 urllib 403、带这半 200），StarMarkDesktop 那半表明身份」＋EnsureUserAgent「调用方已在头里给了 UA 时不覆盖」／DetailOf「只这一处：两家的四发出口都走它」＋「被截断那一支另判：⛔ 冒充成响应体塞进 Body 让解析器去撞」／RetryAfterOf「只认秒数形态（Delta）……null 落回编排层的固定退避即可（片233·P-297）。原样交秒数，⛔ 在这里夹上限：上限是重试策略的一部分，住 Core.Ai.ClassifyRunner」／SendAsync 三分（用户取消 throw「控制流，不能记成『这个服务连不上』」／TimedOut／Unreachable「端口没人监听/DNS 解析不出来/连接被重置……Message 里有 Win32 编号」）。**AiProviders**——IAiProvider「『AI 没答上来』是这个功能的常态，不是异常——用异常传这种信息会让每个调用点都被迫写 try」／OllamaProvider「桌面应用发请求没有 Origin 头，所以扩展侧那个 OLLAMA_ORIGINS 白名单问题在这里根本不存在」＋ListModelsAsync 三态分离「答了但读不出清单：这既不是『没模型』也不是『连不上』，必须单列，否则会把版本不匹配说成没装」／Read P-298 丙丁双落点「空＋被帽切断：num_predict 被推理整个吃光——与『形状读不出』是两堵不同的墙；丁：真 usage 照带——那批 token 服务已经计费，§20.1 入账时不猜」＋「非空＋被帽切断＝答了一半：正文照常成功（提案不丢）」／OpenAiCompatibleProvider「只认 /chat/completions 与 /models 这两个路径」＋「Bailu（bailu-2.7-free）这类隐藏思考模型把 max_tokens 全花在推理上、正文一个字不剩——旧分型误报 BadResponse，教用户去查一个其实好好的端点」／_ownsHttp 三档同口径「注入来的 HttpClient 是调用方的财产：只有『没人给、自己 new 的』那一颗才随本类释放——与 RssClient._ownsClient／TrendingFetcher._ownsHttp／OpenMeteoClient._ownsHttp 同一口径」／Auth「Key 只进请求头，不进日志、不进 URL（URL 会被各级代理记进访问日志）」／「HttpClient.Timeout 一律置为无限」在 AiProviders :43/:114 Timeout.InfiniteTimeSpan 落地（与 AiHttp 类 doc 互证闭环 ✓）／UA 互证：Apply 先跑 TryAddWithoutValidation 进 UserAgent 集合→EnsureUserAgent 不覆盖 ✓。验证：build 0/0（1m38s）＋docgates 34/34（21s・docgates-487.trx）＋全量 8336/8336（5m45s・wi37c-487.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 131・nontrx 0）——坑：无新增
- 下一刀：片488（Integrations 余族：Bookmarks 5 档或 Ditto 2 档（DittoDatabaseReader 244/DittoSource 234）或 Everything 3 档（EverythingDownloadTrust 177/EverythingInterop 517/EverythingQueryQueue 717）或 Feed 1 档（RssClient 180）或 GitHub 4 档（GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265）；Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133）
- 本地已积五十八个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百七十、片488：Ditto 族两档并片（自主续片「jx」）——DittoDatabaseReader 244＋DittoSource 234（478 行）**Ditto 族收官**（docs-only・零实锤零修零观察项）：全档实读。全绿面：**DittoDatabaseReader**——schema 考古「已对照 Ditto 源码（src/DatabaseUtilities.cpp、src/Clip.cpp）确认 schema」＋Main/Data 两表＋「lDate 为 Unix 秒」／构造宽松（P-28B′ 分工第一分册）「打不开（不存在/损坏/被独占）视作『本机没有可读的 Ditto 库』……⛔ 把装机差异读成同步故障」＋Mode=ReadOnly 只读＋busy_timeout 5000「✅P-28B′：Ditto 正在写库的那一瞬，读侧会撞 SQLITE_BUSY。给 5 秒等锁窗口（与主库 DbConnectionFactory 同一口径）」／ReadRecent「ct 掐在两颗循环的边界上（逐行取回、逐颗补附件），掐中上抛——被取消的一次读若降级成空表……SyncCoordinator 会把它记成 Success=true, PulledCount=0（P-28 点名的正是这一族）」＋「其余读取失败（等锁超时、schema 异变）同样上抛——包成 SourceReadException……⛔ 再吞成空表冒充『读到了零条』」＋SQL NULL 三值逻辑注释「bIsGroup 常为 NULL……bIsGroup IN (0, NULL) 里的 NULL 永不匹配，会漏掉全部 NULL 行，必须显式 OR bIsGroup IS NULL」（教学对比 IN 假想错误形态・实际 SQL 为 OR 形 ✓）／Search「这一颗的逐行取回就是 Ditto 库上的全表 LIKE '%…%' 扫描（无索引可依），而实时搜索逐按键发一次、上一发会被取消……令牌不接进这颗循环时，『取消』只解了调用方的等，那轮扫描仍会在池线程上跑到完：每次键入都留下一条在跑的整表扫描」＋ESCAPE '\\'+EscapeLike 全转义 ✓／FillData「P-18 的另一半：那句 SELECT 没有 ORDER BY ⇒ 谁后到谁赢是**行序**在替我们做决定。两种文本格式各存各的，出了循环再按『宽字符优先』定夺 ⇒ 同一 clip 的读数与行序无关。（同一格式内仍是后到的赢，与改前一致；这里改的是跨格式的裁决，不是新增防御分支。）」（与片482 AnsiText P-18 OEM≠ACP 互证闭环 ✓）＋CF_TEXT「P-18：CF_TEXT 是码页文本，不是 UTF-8（按 Win32 约定是 OEM 码页）」→DecodeSystemOemText（与片482 互证 ✓）＋单条降级分册「✅P-28B′ 的单条分册：这一颗是单条 best-effort——失败时该条降级为 Main 表的原始文本，⛔ 带倒整轮读取。但降级必须留痕：静默吞掉的话，『附件/文件列表怎么不见了』永远归不了因。整读失败上抛、单条降级留痕，与上面两颗分工互补」＋「节流键带 clip 号：一整轮撞上一批坏附件时每条只吵一次，且不同条互不挤占窗口」（三分工自洽：构造宽松／整读上抛／单条降级留痕 ✓）。**DittoSource**——AvailabilityHint「交回键＋实参（批次 WI-57）……路径清单的分隔符取语言中性的『 · 』——它切在事实与事实之间，⛔ 为它再立一颗『分隔符』表行（全仓已有 health.join.list／trending.notice.join 两颗按句子主人各写一份，第三颗只会让『清单怎么连』多出一个人；这一族要不要收成一颗另见账本）」／IsAvailable「问一次就够：IsAvailable 在一次搜索里会被问两遍（Core 侧筛源＋队列查询前），探两遍是白花」／AvailabilityKind「『可用』靠**本机数据文件在场**成立……与『配没配』那族事实无关（片212·P-47）」／EnsureProbed 延迟探测税「探测只做一次，而且**不在构造里做**……候选路径含『枚举进程 + 读别的进程的 MainModule』，而 DI 在主窗构造那一刻就把这五颗源全建出来（P-135）——本机没装 Ditto 时……这笔钱每次启动都付、且永远为空」／CandidateDbPaths P-192 装机实测「**Ditto 没有单一约定路径**：装机版（3.25.113.0・2026-10-31 授权装机实测）把库落在 %APPDATA%\Ditto\Ditto.db（无 DB\ 子目录・名里没有 DB），老文档形是 %APPDATA%\Ditto\DB\DittoDB.db，便携版把库放在 Ditto.exe 旁边……只探一条等于『在我这台机器上能跑』——旧表整张只认 DittoDB.db 那一族，结果装着 Ditto 也永远『不可用』（P-192 结案入口①授权装机量出来的）」／RunningDittoDirectories「整体兜错：读别的进程的 MainModule 在无权限/进程刚退出时会抛……（先收集再返回：C# 不允许在带 catch 的 try 块里 yield return。）」／FetchAsync「『立即同步』由 UI 线程一路 await 到这里，而下面读的是 Ditto 的 SQLite 文件（同步实现，且可能被 Ditto 自身持写锁）——留在调用线程上就是一次点击冻一次。令牌一并交给 Task.Run：已取消的一轮从此⛔ 起。回执走信封（P-58）：本源没有拉取预算，Truncated 恒 false」／SearchAsync「两颗公共出口一副规则（旧写法在这里是『Task 形・同步体』：它把同步读留在调用线程上，今天没冻到 UI 只因为 SearchService 那侧替它包了 Task.Run——⛔ 让一颗公共形状的成败挂在别人的调用点上）」／Map Subtitle 注释「文本行的副标题一颗字都不存：那句『Ditto 剪贴板』的主人住在表里（source.name.ditto・P-187 删掉各源自写的中文常量就是为了这颗），这里存一份就是第二主人，而且存进去的那一刻就冻了语言。文件行照存路径——那是中性事实，⛔ 语言内容（口径同 ✅P-199）」＋Description 注释「正文必须落在 Description：ItemRepository.UpsertOne 落库时用 title+description+notes+tags 重算 search_text（并 CJK 展开），**无条件忽略**来源自带的 SearchText。旧实现把整段正文只塞进 SearchText、文本 clip 的 Description 留 null → 首行(≤140字符)之外的正文永远进不了 FTS 索引，表现为『关键词写在第二行，SQLite 侧搜不到；但 Ditto 实时 LIKE 能搜到』两路径结果不一致」。验证：build 0/0（1m34s）＋docgates 34/34（20s・docgates-488.trx）＋全量 8336/8336（5m39s・wi37c-488.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 133・nontrx 0）——坑：无新增
- 下一刀：片489（Integrations 余族：Bookmarks 5 档或 Everything 3 档（EverythingDownloadTrust 177/EverythingInterop 517/EverythingQueryQueue 717）或 Feed 1 档（RssClient 180）或 GitHub 4 档（GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265）；Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133）
- 本地已积五十九个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477＋片488 edf7cb8）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百七十一、片489：RssClient.cs 单档并片（自主续片「jx」）——Integrations.Feed 族 180 行**单档收官**（docs-only・零实锤零修零观察项）：全档实读。全绿面：RssFetchStatus「304 与失败必须分开：『源说没变化』是好消息，混进失败里会让用户去修一个根本没坏的地址」／RssFetchResult「Error 失败原因，带 HTTP 状态码——『403』与『404』要做的完全是两件事」／类 doc「本类不解析任何东西（那在 Core.Feed.RssParser，可单测），这里只负责『拿得到就说拿到、拿不到就说清是哪一种拿不到』」＋「与 GitHub 那条链同一套纪律：自己 new 的 HttpClient 必须有界（默认 100 秒，代理/门户网络下 TCP 连上但不回包时会把整页 UI 卡住），并且响应体限长——订阅地址是用户输入的，对方返回 2GB 也是可能的」（Timeout 显式 20 秒・与 AiHttp 4MB 上限同款限长纪律）／构造 _ownsClient 同口径（注入的 HttpClient 不替主人表态：UA/Accept 只在自己 new 的那颗上设）＋UA「不少站点没有 UA 直接 403；也不该让源方看到的是 ".NET Core 3.0" 这种没法归因的串」＋Accept 六连／FetchAsync URL 先验（http/https 才收）＋条件请求 If-None-Match/If-Modified-Since＋304 → NotModified 原样回传校验符＋catch 双闸（用户取消 throw「用户按了取消就原样上抛，别记成『源坏了』」）／catch Exception P-216「⛔ 把 ex.Message 递上屏：那串字是 Winsock／系统错误表给的，跟着**系统语言**走，界面换成英文它就一个字都不变——正本现场是『Failed: Fetching this source failed: 由于目标计算机积极拒绝…』。屏幕上只念按异常类型选出的那一句（RssTransportReason），原文进日志」——RssTransportReason 归属验真（Abstractions.Feed\RssTransportReason.cs・93 行・Abstractions 侧余档）StarLog.Warn(Detail(ex))＋Classify(ex) 上屏 ✓／ReadBoundedAsync「预分配大小要在转 int 之前夹住：Content-Length 是个可以谎报很大的头」＋「超了：不继续读，直接判坏源」／Decode P-132「**不能直接用 ReadAsStringAsync**：那会把整份响应无上限读进内存，而上面那条限长就没有意义了。换成 Encoding.UTF8.GetString 也不行——中文订阅源里 encoding="gb2312" 是常见形状，而 UTF-8 解码走的是 replacement fallback，从不抛，只把整源变成怪字（这就是 P-132 当年的症状）」＋「声明有两个来源：贴着正文的 XML 前奏，和外层 HTTP 的 charset。前奏赢——它说的是这份字节流本身，charset 是传输层的说法，而中文源常以『text/xml（不带 charset）＋前奏写 GBK』的形状出现」＋「声明了却认不得：那不是『没声明』，得留一句话，否则下次查『这个源的字为什么不对』又只能从头猜」。i18n 三键验真（UiStrings.cs :2584-2586：rss.fetch.notHttp/status/tooBig）。验证：build 0/0（1m43s）＋docgates 34/34（21s・docgates-489.trx）＋全量 8336/8336（4m24s・wi37c-489.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 135・nontrx 0）——坑：无新增
- 下一刀：片490（Integrations 余族：Bookmarks 5 档或 Everything 3 档（EverythingDownloadTrust 177/EverythingInterop 517/EverythingQueryQueue 717）或 GitHub 4 档（GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265）；Abstractions/Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133・StarMark.Abstractions\Feed\RssTransportReason.cs 93）
- 本地已积六十个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477＋片488 edf7cb8＋片489 17d726c）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百七十二、片490：Bookmarks 族五档并片（自主续片「jx」）——BookmarkItemFactory 52＋BookmarksFileParser 128＋BrowserBookmarksSource 159＋ChromeBookmarksSource 11＋EdgeBookmarksSource 16（366 行）**Bookmarks 族收官**（docs-only・零实锤零修零观察项）：全档实读。全绿面：**BookmarkItemFactory**——归一双轨制「URL 归一化只用于 source_id（去重主键）：把同源不同变体（尾斜杠 / utm 参数 / 默认端口 / GitHub 的 tab= 查询、深层 blob 路径）统一为同一 source_id，避免重复条目分裂标签与笔记（扩展对比方案 P1-5）。但 Uri 保留用户原始 URL——它是 LauncherEx 实际打开的目标，归一串会丢掉 #锚点/GitHub 深链」（去重键归一・打开键保留）＋「用最深层文件夹名作为标签（仅有根级时不打标签）」。**BookmarksFileParser**——Chrome/Edge JSON 结构 doc（roots: bookmark_bar/other/synced・date_added 为 Chrome 自 1601-01-01 起的微秒数（FILETIME））＋FiletimeToUnixEpochSeconds=11_644_473_600（1601→1970 秒差・值正确 ✓）＋ParseSafe「损坏的 JSON 视为空书签集合（不向同步链路抛异常）」＋WalkNode date_added 双形「既可能是字符串（Chrome 常见），也可能是未加引号的数字（部分导出/旧版）。直接 .GetString() 对数字型 JsonElement 会抛 InvalidOperationException——一旦抛出，整个书签树解析中断、上层 catch 吞掉后静默返回空，导致『整份书签一条都导不进来』。这里按 ValueKind 分别安全取值；数字用 TryGetInt64（避免 GetDouble 对 >2^53 微秒丢精度）」＋「根级文件夹（bookmark_bar / other / synced）名称不参与路径，避免带出本地化根名」＋FromChromeTime 先除后减 ✓。**BrowserBookmarksSource**——Sources「Default 之外，浏览器还常把真实配置放在 Profile 1/2/…（多账号机器上极常见）。只读 Default 时，这类机器上『同步成功』却一条书签都没有（同步记录仍是 Success=true，不提示任何异常）。只在目录形状确实是 Chromium 的 …\User Data\Default\Bookmarks 时才去枚举同级 profile（显式传别的路径时不多扫一次盘）；一次运行内 profile 目录视为不变」（lazy 缓存 ✓）＋DiscoverProfiles 坑 #1171「浏览器没装／没跑过＝User Data 整个不在场：这是装机差异不是故障……此前不加判直接 EnumerateDirectories，对着不存在的目录每轮同步都抛一次 DirectoryNotFoundException，把『Chrome 未安装』常年挂成 WARN 噪声（坑 #1171）」＋「顺序稳定，同步幂等」OrderBy Ordinal＋catch「枚举失败（权限/网络盘）不该让书签源整体不可用：Default 那条仍然是好的」／SupportsStaleReconciliation「书签清单**没有拉取预算、每一轮都是完整清单**，所以有资格举手当对账依据（片215·P-5B）：同步协调器据此把『浏览器里已经删掉』的旧行标上失联（标灰），回归时同一轮清位。截断那道副门对书签族恒放行（FetchResult.Truncated 恒 false）」（与 FetchAsync :145 实参 false 互证 ✓）／AvailabilityHint「Chrome 与 Edge **各读各自的用户数据目录**，只用 Edge 的机器上『Chrome 书签 没有这项数据』是正常状态」＋「交回键＋实参（批次 WI-57）……长度上限也只套在路径上——⛔ 拿它切整句，那会把括号和句号切没」＋profilesSuffix 条件嵌套「多条候选时『及同级 Profile 目录』是那一句的一部分，所以它也是语言内容：交嵌进去的那颗键，单条时候直接把路径原样递过去（那是事实，不是话）」／FetchAsync「书签文件常有数 MB……点『立即同步』是从 UI 线程一路 await 下来的 ⇒ 不 offload 就是点一下冻一下。**有意不把 ct 传给 Task.Run**：书签的读与解析不可中断，取消语义由调用方（WaitAsync）承担」（与 DittoSource 取消深插相反决策・各有理由自洽）＋✅P-28B′「契约从『任何情况下都不抛，只返回空』改成『读得到就交数据、在场文件全数读败就抛 SourceReadException』——吞成空表会在汇总里冒充『成功导入零条』……『未配置』（一个文件都不在场）仍交空：那是装机差异，不是故障」＋逐 profile 读「某一个文件损坏/被占用只跳过它，不牵连其余（旧写法一份坏 Bookmarks 会让整台机器的书签一条都不进，且只留一行日志）」「跨 profile 的同一 URL 由 SourceId=归一 URL 天然合并，不会互相覆盖成丢条目」（与 BookmarkItemFactory 归一双轨互证闭环 ✓）＋全数读败「在场的书签文件全数读败（浏览器正写、文件被锁、权限被收）＝这一轮一条书签都没读到。交空表会让『账号上明明有书签』在汇总里念成『成功导入零条』，所以改抛 SourceReadException……（部分失败仍走上面的跳过＋日志：好的 profile 照常交，⛔ 一颗坏文件连累整台机器。）」attempted>0 && failed==attempted ✓／SearchAsync => Empty()（书签搜索走主库 FTS・已全量入库 ✓）。**ChromeBookmarksSource/EdgeBookmarksSource**——模板方法形（SourceId＋BrowserSubPath 两颗抽象钉住差异・Edge 双构造）✓。验证：build 0/0（1m04s）＋docgates 34/34（14s・docgates-490.trx）＋全量 8336/8336（4m00s・wi37c-490.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 137・nontrx 0）——坑：无新增
- 下一刀：片491（Integrations 余族：Everything 3 档（EverythingDownloadTrust 177/EverythingInterop 517/EverythingQueryQueue 717）或 GitHub 4 档（GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265）；Abstractions/Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133・StarMark.Abstractions\Feed\RssTransportReason.cs 93）
- 本地已积六十一个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477＋片488 edf7cb8＋片489 17d726c＋片490 fe2d0f2）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百七十三、片491：HostPrivilege＋EverythingDownloadTrust 两档并片（自主续片「jx」）——HostPrivilege 41＋EverythingDownloadTrust 177（218 行・docs-only・零实锤零修零观察项）：全档实读。全绿面：**HostPrivilege**——「宿主进程的完整性（提权）自检——**全仓单实现位**（片406 从 UI 的 StarMark.UI.Helpers.Privilege 下沉：Integrations 拉起自带 Everything 前也要问『宿主提权了吗』，UI 层的旧入口改为转发到这里）」＋「为什么要问：EverythingQueryQueue 拉起的子进程会**继承本进程的令牌**——本程序提权运行时，拉出的自带 Everything 也是提权的，而之后普通会话收走时读不到提权进程的主模块，按『宁漏勿误』跳过不杀，它就成了收不走的提权常驻（坑 #1200：2026-10 起实发过一只，常驻两个月才被 UAC 提权收尸）。拉起点据此在产生那一刻把后果写进日志，⛔ 等僵尸成了形再让人对着『已停=0 · 未停=0』猜」＋「用 OpenProcessToken + TokenElevation，避免引 System.Security.Principal.Windows 依赖。仓内 OpenProcessToken P/Invoke 只许这一份（护栏测试钉死）」＋IsElevated finally CloseHandle ✓／TokenElevation=20 值正确 ✓。**EverythingDownloadTrust**——P-145 (A)「Everything 三处下载点的『下载点验』……中间任何一环（被劫持的 Wi-Fi 门户、被投毒的镜像、CDN 错件、磁盘半截写入）都可能把一颗『看起来是 Everything』的可执行文件送进 Process.Start——那是一颗以当前用户权限静默运行的任意代码入口」＋路线裁剪「URL 带版本号的两包（安装器 / 便携版 zip）**硬钉 SHA-256**——内容钉死，一字节都不许变；滚动的 SDK zip **验解出 DLL 的 Authenticode**——『内容会滚、签名者不会滚』，判据跟签名者（voidtools）不跟字节」＋「哈希常量是**唯一出处**：升级 Everything 版本＝改 URL 时必须同时改这里（由 EverythingDownloadTrustTests 的形状钉与 EverythingQueryQueue 三处接线共同守住）」＋VerifySha256「安装器那臂的落盘不是原子写（EverythingQueryQueue 直写终件），截断包靠这里兜底：不匹配＝删包重下，绝不带着坏包去 Process.Start」＋TryDelete 坑 #1141「File.Delete 之后用 File.Exists 复核——『调了』≠『成了』（与 #1127『UPDATE 要报 rowcount』同族）。返回**此刻文件是否已不在**……调用方把真实结果写进日志，⛔ 无条件照写『已删』」（与片483 TryDelete 同款判据族）＋IsAuthenticodeTrusted 撤销检查关死「WTD_REVOKE_NONE：开着时每次验签都去抓 CRL/OCSP，离线或网络受限一卡就是分钟级；这里要拦的是『换了一颗文件』，不是『原文件被事后吊销』——后者的窗口由哈希钉（两包）与签名者判据（SDK）共同覆盖到可接受的程度」＋坑（本批实测）「WinVerifyTrust 第三参要的是 WinTrustData（内含 union choice 指到 WinTrustFileInfo），不是 FILE_INFO 本身——直传 FILE_INFO 会按 WINTRUST_DATA 的字段序读串位，错误码随内存布局漂移且照常『成功返回』，三份探针（python／PS／C#）曾同一形状全错。布局一律照抄本机 SDK wintrust.h」＋VERIFY→CLOSE 状态句柄「VERIFY 会在 hWVTStateData 留一份状态句柄；不 CLOSE＝每次验签漏一块原生内存」（pFile 先赋值再 StructureToPtr 序列化 ✓）＋finally DestroyStructure pInfo「收回 StructureToPtr 为字符串编出的原生缓冲」＋IsVoidtoolsSigned「解出的 Everything64.dll 既要有有效 Authenticode（链验过），签名者又得是 voidtools——只验链不验人＝任何一张自签证书都能冒充；只验人不验链＝被吊销/过期的证书也放行」＋TryGetSignerSubject 坑 #1173/#1181「SYSLIB0057 定向压制：X509Certificate.CreateFromSignedFile 在 .NET 9 已过时，接棒的 X509CertificateLoader.LoadCertificateFromSignedFile 当时预约 .NET 10 落地——片258 TFM 已升 net10.0（ref 包 10.0.14）实测成员仍缺席（CS0117 依旧・坑 #1181＝预约 API 以 targeting pack 实测为准），过时工厂未删仍可用 ⇒ 压制保留；成员真落地时换 loader 并拆本压制」＋WinTrustFileInfo/WinTrustData 布局「照抄 wintrust.h……序错＝cbStruct 对不上＝WinVerifyTrust 拒收」「Win8+ 尾部还有 pSignatureSettings 一颗可选指针，靠 cbStruct 区分版本——这里刻意不带，系统按旧布局收」。验证：build 0/0（1m34s）＋docgates 34/34（24s・docgates-491.trx）＋全量 8336/8336（4m21s・wi37c-491.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 139・nontrx 0）——坑：无新增
- 下一刀：片492（Integrations 余族：Everything 2 档（EverythingInterop 517/EverythingQueryQueue 717）或 GitHub 4 档（GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265）；Abstractions/Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133・StarMark.Abstractions\Feed\RssTransportReason.cs 93）
- 本地已积六十二个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477＋片488 edf7cb8＋片489 17d726c＋片490 fe2d0f2＋片491 eb48643）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百七十四、片492：EverythingInterop.cs 单档深读（自主续片「jx」）——517 行（docs-only・零实锤零修零观察项）：全档实读＋**官方文档核数定案**。全绿面：类 doc「Everything SDK 1.4 P/Invoke 封装。通过 WM_COPYDATA 向 Everything 主程序窗口发送查询请求。不依赖第三方 NuGet 包，直接调用 Everything SDK 的 IPC 协议。对应技术文档 §6.3：SDK 一次只能处理一个查询」（与 :233「SDK 为阻塞式 IPC（内部 SendMessageTimeout，线程安全），由 EverythingQueryQueue 串行化调用」互证）／**RequestFlags 数值官方核数**——审读中疑 :27-28 `DateModified=0x40/DateCreated=0x20` 两值与记忆中的 Everything.h 对调＝疑似实锤，凭记忆不定案，webfetch voidtools 官方 SDK 文档（Everything_SetRequestFlags 页）核实：官方 `EVERYTHING_REQUEST_DATE_CREATED=(0x00000020) / EVERYTHING_REQUEST_DATE_MODIFIED=(0x00000040)`——**本档与官方完全一致，疑点解除**（审读者记忆偏差・官方文档为准）；同族 EverythingSortAndSizeTests:36 钉 `DateModifiedDescending=14u` 一并经 Everything_SetSort 页核实：官方 `EVERYTHING_SORT_DATE_MODIFIED_DESCENDING=(14)` ✓（官方两表 DATE_CREATED 均列在 DATE_MODIFIED 前：REQUEST 0x20→0x40・SORT 11/12→13/14・voidtools 排序习惯一致・本仓两处跟着官方走对了）／Everything_SetSort 注释「SDK 侧导出由我们自己随应用分发（1.4.1），故可直接硬绑……刻意**不**用 Everything_SetOffset：分页走『合并后切片』（见 SearchService 与 P-42），每条腿各偏移会让合并侧的二次截断永久跳过未展示过的条目」／**Everything_Startup 探测式**「只在 Everything **1.5** SDK 里存在；**1.4 SDK 无此导出**……若用 [DllImport] 硬绑，会在正常的 1.4 Everything64.dll 上抛 EntryPointNotFoundException，令 SDK 整体加载失败、本地文件搜索恒空（用户 1.4.1.x 实测即此）。故不静态声明，改由 EnsureSdkLoaded 按导出符号『探测式』可选调用」NativeLibrary.TryGetExport＋失败就地卸「半加载的模块必须就地卸掉（片424）：它没登记进 _sdkModule——FreeSdk 永远够不着，不卸的话句柄悬到进程退出；而 ResetLoadState 放行的重试还会再加载第二份」＋catch 同款收尾「TryLoad 成功之后任何一步抛出，句柄同样两头够不着」／ResetLoadState「必须在 SDK 重新下载/安装成功后、再次 EnsureSdkLoaded 之前调用：否则 _sdkLoadError 的短路会让重试恒返回 false，导致自动下载好的 DLL 在本进程内永不被加载（须重启）」／FreeSdk「卸载已加载的 SDK 模块并复位状态，使缓存的 Everything64.dll 文件解除进程内映射、可被删除。供设置页『删除本地搜索引擎』在删文件前调用」／IsRunning P-47 粘性「同一次搜索里 IsAvailable 会被判两次（Core 侧筛源 + 队列侧查询前），两次都是全窗口枚举，且中间无粘性 ⇒ 一次命中一次没命中就表现为『本地文件结果时有时无』。粘性**只往上**：探到 true 后 1 s 内直接返回 true；探到 false 不粘、每次都真判 ⇒ 用户退出 Everything 仍然立刻反映为不可用」／ForgetRunning「窗口被换掉/关掉时（如接管默认实例前关掉别人的 Everything）必须调，否则会把**上一只**窗口的命中当成新实例就绪，导致刚开启就误报『已可用』」／Query「替换原 everything.exe -search GUI 子进程占位实现（该实现每次查询都会把 Everything 主窗口弹到前台，导致用户无法正常使用）」＋sort>0 才下发「0 = 不下发：Everything_Reset 后本是默认排序/首屏，多余调用只会掩盖『到底排了没』」＋QueryW 失败常见原因四连（未调用 Startup（已补）/主程序未运行/权限不一致 UIPI 拦截 WM_COPYDATA/SDK 与主程序版本不匹配）＋零结果诊断埋点（V2）「IPC 调用成功但零结果——用于区分『根本没连上 Everything』与『连上了但索引/权限导致查不到』」／DescribeSdkError EVERYTHING_ERROR_* 1-7 全对 ✓／FindEverythingExecutable 五级定位「缓存 → 运行中窗口反查进程路径 → 注册表 → 常见安装目录 → PATH」（缓存失效条件 File.Exists ✓・PROCESS_QUERY_LIMITED_INFORMATION+finally CloseHandle ✓）／ParseCsvLine 日期双文化「Everything CLI 的日期列跟着它自己的显示格式走（默认＝本机区域，date_format 可配成 ISO）：先按本机文化解（默认形状），解不动再按 InvariantCulture 解（自定义 ISO 形状）」＋失败 Warn「两把尺都解不动：按导入时刻落 CreatedAt/UpdatedAt——但⛔ 无痕，落一行 Warn：『日期错』与『没日期』混进同一列时，这行日志是唯一能分清它们的地方（P-54 数据版）」＋「简易 CSV 解析（不含引号转义字段）」（自知口径）＋SourceId=LocalFileIdentity.SourceIdForPath（与 CSV/拖拽同基元）。验证：build 0/0（0m57s）＋docgates 34/34（13s・docgates-492.trx）＋全量 8336/8336（3m59s・wi37c-492.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 141・nontrx 0）——坑：无新增
- 下一刀：片493（Integrations 余族：EverythingQueryQueue 717 或 GitHub 4 档（GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265）；Abstractions/Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133・StarMark.Abstractions\Feed\RssTransportReason.cs 93）
- 本地已积六十三个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477＋片488 edf7cb8＋片489 17d726c＋片490 fe2d0f2＋片491 eb48643＋片492 34c7e7e）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百七十五、片493：EverythingQueryQueue.cs 深读（自主续片「jx」）——Everything 族末档 717 行·族级收官（code-fix・1 颗行号锚失真实锤修）：片442（2f489bc）已全档深读过本档且其后零改动（git log 该文件尾即 2f489bc），本片定位＝片491/492 邻居档审出事实回流互证收口＋Everything 族四档收官（EverythingInterop 517／EverythingDownloadTrust 177／HostPrivilege 41／EverythingQueryQueue 717）；全文复读一遍复核片442 结论全部成立。互证面全验真：EverythingInterop 接口消费全家（EnsureSdkLoaded :196/:245・Query :80・ResetLoadState :244・FreeSdk :709・IsRunning :141/:449/:453・ForgetRunning :418/:691・FindEverythingExecutable :285/:318・SdkDllPath :200/:270）／三处下载点验接线与片491 哈希钉互证成立（SDK 臂 IsVoidtoolsSigned :232・Installer 臂 VerifySha256+InstallerSha256 :301・Portable 臂 VerifySha256+PortableZipSha256 :550）／坑 #1200 拉起点产生侧日志 :431 验真（HostPrivilege.IsElevated 消费方＝本档 :430・片491 钩子闭环）／i18n 双键在表（source.hint.everythingOff/everythingNotRunning・UiStrings :3922/:3925）／FileIndexOptions 由 UI 层注入验真（App.xaml.cs:181 单例・SettingsPageViewModel.LocalDisk.cs:161 翻位・SearchPageViewModel.cs:130 实读）／观察项三条维持不修（EnsureEverythingInstalledAsync 生产零调用但形状门④/⑧钉住契约臂非死码〔片442 判〕・安装器臂非原子直写注释自知哈希兜底・linked CTS 交 GC 注释自知）。实锤 1 颗修：EnsureSdkReadyAsync 内注释「上面 :154 的首次尝试已把 _sdkLoadError 置位」——:154 当下是 AvailabilityHint 的 LocMessage.Of 行，EnsureSdkLoaded 首次调用实在 :196＝行号锚失真；git log -L 定性：adc20b9 写注释时 :154 曾为真（正是首次 EnsureSdkLoaded），后经 WI-57 等批次上方插行漂移到 :196 锚未随迁＝漂移型行号锚失真（片212 census「换号重指」同族）——修＝文字化去行号「方法开头 EnsureSdkLoaded 的首次尝试」防再漂（717 行不变・同长度文字替换・零行为变化）；坑 #1215 预防通过（EverythingDownloadTrustTests 两处 MethodBody(EnsureSdkReadyAsync) 断言全为 TryDelete/File.Delete/using 块形字面判据，改注释行不触判据词・测试无「:154」字面钉）。验证：build 0/0（56s）＋docgates 34/34（13s・docgates-493.trx）＋全量 8336/8336（4m24s・wi37c-493.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 143・nontrx 0；本轮教训：tmp 含目录时清空命令须带 -Recurse -Force，纯 -Path 通配碰目录在非交互模式被拒）——坑：无新增
- 下一刀：片494（GitHub 4 档：GitHubClient 1008/GitHubOptions 111/GitHubRateLimit 90/GitHubSource 265；Abstractions/Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133・StarMark.Abstractions\Feed\RssTransportReason.cs 93）
- 本地已积六十四个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477＋片488 edf7cb8＋片489 17d726c＋片490 fe2d0f2＋片491 eb48643＋片492 34c7e7e＋片493 5e34110）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百七十六、片494：GitHub 族四档并片深读（自主续片「jx」）——GitHubClient 1008＋GitHubOptions 111＋GitHubRateLimit 90＋GitHubSource 265（1474 行・code-fix・3 颗 doc 残句实锤修＋观察项 1 条不修）：全档实读。全绿面：**GitHubClient**——_ownsHttp（P-23 注入不代收・自建臂 Dispose 收）＋头「缺席才加」幂等（UA/Accept・无条件 ParseAdd 会叠两份）＋_perPage Clamp[1,100]（AZ-3：GitHub 对 >100 静默按 100 返回・翻页停止判定用原始 PageSize 会误判末页）＋ETag P1-4（请求级 IfNoneMatch/304 短路/仅首页持久化）＋P-55（catch 复位检查点：取消的一轮不得推进 ETag）＋P-57/P-58（预算掐断同属「没拉完」走同一复位＋LastFetchTruncated 一轮一清旗入口先收）＋P-6A star+json 信封（请求级 Accept 不动默认头「那颗头全体请求共享」/信封缺 repo 抛不吞「报错比悄悄少一批好」）＋配额咽喉三颗（SendCore/GetCore/PostCore 各动词恰一处喂 RateLimit・「新增请求腿⛔绕开它们直发」）＋写侧不静默（SetStarredAsync 未配 Token 抛 Auth/加星 404 专属文案/取消星 404 视为成功「目标状态已达成」）＋Normalize 安全边界前置（拼 REST 路径的外部串）＋三态探针族（Probe/GetLatestRelease/GetReadme/GetIssue/GetPullMerge/GetGist：404 合法答案与 Unavailable 分开・半截回执守卫族（tag 缺/空体 200/title-state 缺/merged 缺/Id 缺）・坏 JSON JsonException 守卫・ETag 不缓坏形状「缓了它＝坏形状被 304 永远遮住」・404 也采 ETag 记基线）＋GraphQL（camelCase 专用 JsonOpts 与 REST snake_case 分开・404 住 body errors[].type="NOT_FOUND"・isAnswered null＝合法未知 vs Closed 缺＝半截・State 规范形 answered 优先）＋ParseGistUpdatedAtUnix（InvariantCulture+AssumeUniversal・解不动 null 诚实空）；**GitHubOptions**——IsConfigured 判据单点（P-123「客户端 IsConfigured 与源 IsAvailable 都读它」）＋Token 密文落盘（P-30 影子副本「保存这个动作顺手改了别人读数，两边从此分岔」）＋明文档首读透明升级（#231 出声「已修复没有证人的那半截」）＋tmp+Move 原子替换＋环境变量改道（UserDataPaths.Sibling・生产 App.xaml.cs:193 调用互证✓）＋SecretProtector.Unprotect 明文回落互证✓；**GitHubRateLimit**——lock 读写原子＋头缺/坏/负 Remaining 不动旧读数（「把『这拍没读到』写成『配额回满』会让让路引擎瞬间失明」）＋Policy 判据矩阵（null 不设卡/窗口过 Reset 旧读数过期/底仓 MinQuotaFloor=200＝5000 认证窗 4%「留给同步正主的保命钱」）＋Snapshot readonly record struct 值拷贝稳定；**GitHubSource**——P-19 两道时序（整轮跑完才暂存 P-55/载荷 UpsertAsync 后才 CommitCheckpointAsync「顺序反过来就是缺陷本身」）＋P-140 惰性取容器单例（「构造期 new 会推错凭据那颗——填了 Token 点同步 401 只能重启」）＋P-58 同一拍读走旗装信封＋parent 补拉预算 10/轮（「收藏全是 fork 的账号打成几十上百次请求」・超预算/失败静默＝「不知道」）＋MapToItem 单点写 meta（fork 位门/三级取值 override→payload→null/空串归 null/license 透传/PushedAt 缺回 null「⛔借 now 假装新鲜」）＋ParseUnixTime InvariantCulture 锁（th-TH/ar-SA 佛历/希吉来历「四位数年份差 ~540 年」・CultureInvariantNamingTests✓）＋DisposeAsync _ownsClient 门（DI 单例不代收）。实锤 3 颗修（全为「功能落地后未更新的 doc 残句」型・片459 判例）：①GitHubClient 类 doc「只暴露 StarMarkDesktop 需要的接口：分页拉取 starred 列表」——类已长出写星/用户名/探针/fork 上游/release/README/issue/PR/discussion/gist/GraphQL 通道＝概括陈旧（方法 doc 各处早已如实）→修＝概括更新（REST 为主 discussion 走 GraphQL・从 starred 拉取起家逐步长出十腿・配额遥测见 RateLimit）；②GitHubOptions 类 doc「PAT 仅需 public_repo 范围（只读 starred 列表，无写权限）」——SetStarredAsync 写操作落地后「无写权限」成谎（写侧文案自己都要求 public_repo）→修＝「读 starred 列表，加星/取消星等写操作也由它覆盖」；③GitHubSource 类 doc「FetchAsync：全量拉取所有页，写入 DB」——P-19 后 FetchAsync 不写库（同档方法 doc「本方法不写检查点」「旧写法在 FetchAsync 内部就写库」自证矛盾）→修＝「载荷交回协调器统一落库；检查点另见 CommitCheckpointAsync（P-19）」＋顺地理顺 SearchAsync 措辞（「透传给 SearchService.FTS5」→「返回空，由 SearchService 落到本地 FTS5」与方法 doc 一致）。观察项 1 条不修：SetStarredAsync 加星 404 抛 Kind=Forbidden 借格——两个消费方（StarHygiene.cs:150/TrendingItemActions.cs:52）都 catch(Exception) 只读 ex.Message，无任何 Kind 消费者，404 文案经 message 正确传达＝无实害（改 Kind 牵 GitHubErrorKind 枚举语义扩臂，超出 doc 修范围）。验证：build 0/0（55s）＋docgates 34/34（12s・docgates-494.trx）＋全量 8336/8336（3m44s・wi37c-494.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 145・nontrx 0）——坑：无新增
- 下一刀：片495（Abstractions/Core 侧余档：StarMark.Core\Ocr\OcrText.cs 133・StarMark.Abstractions\Feed\RssTransportReason.cs 93；之后 Integrations 全族收官扫尾）
- 本地已积六十五个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477＋片488 edf7cb8＋片489 17d726c＋片490 fe2d0f2＋片491 eb48643＋片492 34c7e7e＋片493 5e34110＋片494 b7e2029）——push 待用户令。⛔ push（一事一授权・本片）。

## 三百七十七、片495：OcrText.cs 133＋RssTransportReason.cs 93 并片深读（自主续片「jx」）——226 行・纯深读片・零实锤零码改：Abstractions/Core 侧余档收官＝深读序列勘定清单全清。全档实读。全绿面：**OcrText**——两条拼法规则来自实测非猜想（①两侧黏字符〔中日韩文字或全角标点〕不加空格・②前一词全角标点收尾不加空格「：R 那颗」）＋引擎行文本不看只拿词表自己拼（实测 Windows.Media.Ocr 30/30 行给中文也逐词加空格「本 场 据」）＋JoinWords null/空词 Trim 防御＋Assemble 空行丢掉＋CountMeaningful「不能用空格分词算词数——中文那样算出来永远是 1 假数字」＋Preview 累加式截断＋高代理尾退一格（P-130 半截 emoji「界面上是个方块」）＋HasMoreThan 与 Preview 同口径数有内容字符（「先前按扫过多少字符算，前导空格会被计入，"　　ab" 带假省略号」历史叙述）＋正好截断不加假省略号＋ResultProblem 键＋实参（✅WI-65 片3b P-194「⛔ 在这里念完」）＋✅P-82 空结果常见原因是框错语言・engine 实际用语言交进句子（OcrService.cs:45 ResultProblem(read.Text, read.Language) 消费闭环✓・:64 Preview 气泡）＋IsGlue 复用 CjkTokenizer.IsCjk（Abstractions\Text\CjkTokenizer.cs:38 实存✓「索引侧同一份定义」）＋全角标点单独补（码点范围三段、。「」・在内・不靠字面字符）＋生产消费 OcrPipeline.cs:77/:78/:89/:90（Assemble＋CountMeaningful）＋测试档 OcrTextTests＋TextTrimTests（#193 累加式形状闸门看不见行为测兜）实存。**RssTransportReason**——五档按异常类型认档（Refused/Tls/Timeout/Unreachable/Other・排前面的更具体：外层 HttpRequestException 套内层 SocketException(拒绝) 赢 Refused「按外层归就成了连不上，用户要做的两件事完全不同」）＋⛔ 读 Message 判据（那串字随系统语言变・判据语言中立）＋MaxChainHops=8 封顶（自指链 InnerException==ex 真出得来・封顶最坏少看几层不封顶永远走不完）＋Best 沿链 rank 比较＋Detail 原文链只进日志（屏幕只念类型选的那句・P-216 坏现场「Failed: Fetching this source failed: 由于目标计算机积极拒绝」正本）＋消费闭环✓：RssClient.cs:120 唯一生产调用＋:110-113 用户取消 catch (OperationCanceledException) when (ct.IsCancellationRequested) throw 先滤——Rank 把取消归 Timeout 档不吞用户取消（到 Classify 的取消必是 HttpClient 真超时）＋五键 rss.fetch.err.* 在 UiStrings.cs✓＋TheTableHasNoRowNothingAsksFor 通用闸门实存（8 个 WordGate 档引用）＋RssTransportWordGateTests 钉行为（Deep(7)→refused・Deep(8)→unreachable・Detail 7 hops 封顶）＋SourceGate 形断言（Classify 唯一调用数）实存。观察项不修：OcrText.Preview maxChars<=0 角落给一字预览——生产唯一调用默认 48・死分支防御式不修（片480/484 判例）。验证：build 0/0（73s）＋docgates 34/34（13s・docgates-495.trx）＋全量 8336/8336（5m28s・wi37c-495.trx・基线守恒）——擦屁股（build-server shutdown 先行→tmp 0・trx 147・nontrx 0）——坑：无新增
- 下一刀：深读序列勘定清单已清空（片409~495 连续八十七片收官）——后续待用户指令：扩围清点（src 侧全档再勘定）／push 本地积压 commit／新任务
- 本地已积六十六个未 push commit（片431 abf1f22＋片432 4900498＋片433 c18a0b4＋片434 83a2473＋片435 03e6cee＋片436 243e61f＋片437 5d77c10＋坑表#1213 276a20e＋片438 0399914＋片439 5c4a36d＋片440 e91e9c0＋片441 95214cd＋片442 2f489bc＋片443 c9912ff＋片444 310b51a＋片445 1ebeee6＋片446 b3c0fd6＋片447 fe780ab＋片448 8addf5b＋片449 b5d771a＋片450 da31cfe＋片451 c11232e＋片452 f18d513＋片453 6f785ef＋片454 a00a87d＋片455 398f2b7＋片456 a12868c＋片457 83967fa＋片458 21f3ea6＋片459 74f4f99＋片460 d687cf1＋片461 da0308f＋片462 22c5904＋片463 1424350＋片464 60a788e＋片465 4702733＋片466 a08964c＋片467 3a3f3c1＋片468 14f9aea＋片469 c343868＋片470 2c3916d＋片471 52cb37c＋片472 a7bd191＋片473 df5e4c8＋片474 43f34ea＋片475 a08fa5c＋片476 828ebef＋片477 8522e65＋片478 6f903d5＋片479 d5ebda0＋片480 5ae31a4＋片481 a83e2b6＋片482 f48923f＋片483 3da2223＋片484 edf50d2＋片485 ca7d672＋片486 8debd00＋片487 a254477＋片488 edf7cb8＋片489 17d726c＋片490 fe2d0f2＋片491 eb48643＋片492 34c7e7e＋片493 5e34110＋片494 b7e2029＋本片）——push 待用户令。⛔ push（一事一授权・本片）。







