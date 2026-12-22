# Antd.Wpf V2.0 上线方案与项目评估

> **历史评估**　以下结论和命令针对 2.0.0 发布前的候选包。正式版已经发布，请按 [2.0.1 稳定性优化方案](optimization-plan-2.0.1.md) 处理已发布版本的问题，勿重复发布 2.0.0。

**建议暂缓公开发布，当前仅开展内部验证。** 2026-12-17 核查时，[源码版本](../src/Directory.Build.props#L5)已为 `2.0.0`，[发行说明](release-notes-2.0.0.md#L3)已标为正式版，但四个包在 nuget.org 的版本索引均止于 `1.2.0`，GitHub 主仓库和 Gitee 镜像均未查到 `v2*` 标签。本文评估的是本地候选版本。现有代码能构建、打包、安装，但已复现重复上传、无效表单值通过、共享视图受影响等问题。先修复并验证，再决定发布日期。

本次基线为 `56268a0` 加评审开始时的工作区改动。73 个跟踪文件有修改，另有 4 个尚未跟踪的源码文件（`PasswordInput.cs`、`ItemPropertyAccessor.cs`、`ThemeSetter.cs`、`SharedResourceDictionary.cs`）。实测包的 `repository.commit` 仍写着 `56268a0`。直接给该提交打标签无法还原这些二进制内容，**本轮包仅作验证，正式发布需从干净提交重建**。

[发布范围](release-notes-2.0.0.md) · [1.x 迁移指南](v2-migration.md) · [能力边界](progress.md) · [CI 配置](../.github/workflows/ci.yml) · [后续规划](v2-plan.md)

## 1. 产品判断和首发边界

这套库适合已有 .NET Framework 4.8 客户端、需要统一主题和兼顾现代 WPF 的团队。Tokens 独立于 WPF，Theme 将快照和画刷交给 XAML 与 C#，控件复用 DataGrid 等原生能力。对照 antd 6.6.8 的数值基线、真实业务示例、独立包消费者是主要优势。最需要补的是同一页面上控件之间的影响，以及数据在编辑、刷新、并发时能否保持一致。

- 发行 `Antd.Wpf.Tokens`（`netstandard2.0`）、`Antd.Wpf.Theme`、`Antd.Wpf.Icons`、`Antd.Wpf.Controls`（后三个为 `net48` 和 `net8.0-windows`）。对外主入口为 Controls，四包统一版本。交付对应符号包、迁移指南、中英文手册、组件站、变更记录和校验清单。
- 首发突出 Select 独立选择模型、Table 编辑和分页、表单校验、日期区间和月视图、Tree 异步加载、局部主题与键盘操作。上传传输由宿主提供。桌面扩展、全局属性改名、RTL、日期周季年视图和图标分包留在后续版本。组件目录数不代表与 Web 版全部行为等价。
- [微软支持周期](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)和[官方版本索引](https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/releases-index.json)列明 .NET 8 已于 2026-11-10 结束支持。保留现有程序集供兼容，建议新客户端以 .NET 10 LTS 为首选验证宿主。增加 `net10.0-windows` 消费者和业务页验证后再声明该宿主受支持。当前没有专用 net10 资产。

## 2. 本轮验证记录

Windows 本地 Release，SDK 11.0.101。本轮未验证远端 CI 的运行结果。以下结果对应上面的工作区，正式发版必须在最终提交复跑。

| 检查 | 实测结果 | 能说明什么 |
|---|---|---|
| 解决方案构建 | 0 警告、0 错误 | 两个 WPF 目标均能生成 |
| TokenParity | net48、net8.0 各 10 组 × 536/536 | 与已存的 antd 6.6.8 基准相符，缺失项已记作失败 |
| SmokeTests / FeedbackTests / Integration | net48、net8.0-windows 每端分别 666 / 76 / 28 项，均 0 失败 | 覆盖常规控件、反馈层和示例业务流程。Integration 自己用 Skip/Take 分页，不能证明 Table 内部分页行为 |
| API / 文档 | 当前工作区基线 2,810 条，结果 `unchanged`。隔离重生成 75 项中英文手册及站点，忽略换行后三份一致 | 基线工具不记录继承链，也没有读取 net48 程序集 |
| 本地包 | 4 个 nupkg 和 4 个 snupkg。隔离还原，4 个安装包的 SHA-256 分别与候选一致。net48、net8.0-windows 均 `VERIFY: PASS`，识别 847 个图标 | 新建 net10.0-windows 消费者也通过基本加载并使用相同 net8 控件 DLL。未做完整 net10 交互回归 |
| FlaUI | 仅 net8.0-windows，显式指定 Release UiHost。选择、确认框、排序分页、贴边弹层、异步树通过。键盘段失焦，出现 3 个失败后停止 | 未完成 45 项。当前证据不足以认定控件的 Tab 顺序有错。托管 CI 跳过桌面套件 |
| 人工验收 | 未执行跨屏多 DPI、讲述人、真实下游迁移和长时间运行 | 必须保留为待办，不能以 AutomationPeer 存在或冒烟通过代替 |

上次评审的外部数值约束、Form 横排、Upload 扩展名筛选、Compact 明暗切换均已有实现和回归断言，见 [CheckReviewFixes](../tests/Antd.Wpf.SmokeTests/Suites/ThemeAndCore.cs#L509)。[Token 对拍](../tests/Antd.Wpf.TokenParity/Program.cs#L62)也已将缺失计入失败。

### 性能实测

用本次本地包中的 DLL 运行 [bench](../tools/bench/Program.cs) 五个独立进程。单位为毫秒，目标取自仓库。结果仅适用于本机和该工具的计时范围。

| 路径 | 目标 | 中位数 | 最小–最大 |
|---|---:|---:|---:|
| 解析 Generic.xaml 加首次显示窗口 | < 300 | 454.1 | 431.7–509.9 |
| 100 个按钮，单次明暗切换 | < 120 | 34.2 | 26.3–37.5 |
| Table 千行，排序条件已设，切页 | < 15 | 3.2 | 1.7–4.9 |
| Table 万行，同上 | < 80 | 19.4 | 18.3–28.5 |
| Select 千项，已展开并预热后过滤 | < 50 | 22.0 | 17.7–30.7 |

首窗 5 次均超目标。计时在 Application 和主题初始化之后开始，Select 也已打开下拉，不能用这些数字承诺整个客户端启动时间或首次展开耗时。工具超标仍返回 0。建议在代表性设备上同条件各跑 1.2.0 宿主和候选宿主，记录首屏可交互时间。若仍超预算，先优化或由产品负责人记录可接受的超额、适用设备和修复期限，公开说明限制。

## 3. 发布阻断项与验收

以下为本次建议的放行标准。前五项使用本次包的 net48 消费者程序集和合成数据复现，上传仅调用模拟回调。第六项核对了默认模板和内存中的字段。修复后都要在两个正式目标增加行为回归。

| 优先级 / 责任人 | 触发条件和影响 | 修复与验收 |
|---|---|---|
| P0 · 上传维护者 | [Upload.StartUpload](../src/Antd.Wpf.Controls/Upload.cs#L185) 每次创建新的并发限制。设并发 1，挂起 A，B 排队，再次启动，释放 A，模拟传输回调顺序为 `A,B,B`。真实传输可能重复写入 | 同一实例统一调度，排队即登记。重复启动和追加文件都要验证峰值不超 1、A/B 各调用一次、取消或移除的待传文件不会启动 |
| P0 · 录入维护者 | [InputNumber](../src/Antd.Wpf.Controls/InputNumber.cs#L183) 原值 5，文本替换为 `abc`，Value 仍为 5，[必填校验](../src/Antd.Wpf.Controls/Form.cs#L601)返回 true，保存可提交旧值 | 允许临时输入负号等中间态，但提交时非法或非有限值必须报错，或明确恢复有效显示后才允许提交。覆盖粘贴、失焦、回车、空白、超范围和双向绑定 |
| P0 · 选择器维护者 | [SelectCore](../src/Antd.Wpf.Controls/SelectCore.cs#L77) 本地集合选中 beta，再移除 beta。索引变为 -1，SelectedItem 和 SelectedValue 仍为 beta，[FormItem](../src/Antd.Wpf.Controls/Form.cs#L610) 仍判必填有效 | 区分本地删除、临时过滤和远程换页。删除时清理失效选择，或按稳定键重绑到新实例。验收单选、多选、清空集合、筛选恢复和乱序回填 |
| P0 · 表格维护者 | [Table.ApplyPaging](../src/Antd.Wpf.Controls/Table.cs#L179) 改写共享默认视图。30 行每页 10，第 3 页筛至 2 行，仍显示第 3/3 页、0 行，共源 ListBox 也变成 0 行 | 分页使用独立视图，按筛选后的行数重算有效页并通知分页器。保留原始总数的既有约定。收窄筛选后看到第 1 页的 2 行，共源列表仍有 30 行。覆盖排序、换页大小、撤销筛选和切换数据源 |
| P1 · 主题维护者 | [ThemeScope.Rebuild](../src/Antd.Wpf.Controls/ThemeScope.cs#L88) 整体替换 Resources。添加宿主资源后切到 Dark，原键消失 | 只替换作用域自己合并的字典。亮、暗、继承和系统模式往返后，本地键与其他合并字典仍可解析且优先级正确 |
| P1 · 密码控件维护者 | [PasswordInput](../src/Antd.Wpf.Controls/PasswordInput.cs#L326) 在遮罩模式也把合成口令完整复制给折叠的 [TextBox](../src/Antd.Wpf.Controls/Themes/Common.xaml#L351)。确认存在额外明文副本，未证实外部读取 | 只在显示时填充明文编辑器，隐藏和清空时清理文本及撤销历史。核查自动化密码语义及显示按钮的可访问名称。手册说明双向 Password 为托管字符串 |
| 发布验证 · QA | [UiTests](../tests/Antd.Wpf.UiTests/Program.cs#L405) 的焦点断言失败后仍会向前台发键，默认还会寻找 Debug 宿主 | 限定专用交互桌面，输入前校验前台进程及预期目标，失焦立即终止输入，弹窗按宿主进程查找。显式指定 Release 宿主，全程 45 项零失败，不接受 SKIP |

同时校准对外口径。[README](../README.md) 的 70/71、[进度表](progress.md#L19) 的 69/71、手册 75 项和包简介 69 项应解释计数维度。明确区分历史测试和当次验收，发布前安装说明指向可获取的版本。更新 CHANGELOG 时核对实际差异，[生成器](../tools/changelog/Program.cs#L93)会跳过已有版本标题。

## 4. 业务项目从 1.2.0 升级

用仓库的 [API 工具](../tools/api-baseline/Program.cs)比较本地 1.2.0 发行包与当前版本，声明记录从 2,582 条变为 2,810 条（+261 / −33）。33 条旧声明都能在 SelectBase 或 SelectCore 找到同签名条目。1.2.0 的 Select 直接继承 ComboBox，新版的继承链为 `Select → SelectBase → SelectCore → Control`。既有插件、预编译 XAML、基于旧版的自定义模板仍需重新编译和加载验证。

先保留可直接重装的 1.2.0 业务客户端、对应代码和依赖锁定记录。选择一个含筛选、编辑、弹层和上传的真实客户端作为试点，业务团队记录升级前关键路径成功率与启动时间。对旧版项目在根目录用 ripgrep 扫描引用和样式，逐个核对命中项。

```powershell
rg -n -g '*.cs' -g '*.xaml' -g '*.csproj' -g '*.props' 'Antd\.Wpf\.|SelectionBoxItem|ComboBoxItem|\(ComboBox\)|Items\.(Filter|Count)|ItemsPanel|TextSearch\.TextPath|Selector\.SelectionChanged|StaticResource\s+Antd\.|GetDefaultView|ThemeManager\.Current\.Snapshot' .
```

| 迁移项 | 需要改动或验证的行为 |
|---|---|
| 包与资源 | 四包统一解析至 2.0.0，清理旧版直接 DLL 引用。入口合并 `Themes/Framework.xaml` 并调用 `ThemeManager.Current.Attach`。仅需要运行时换色的资源使用 DynamicResource |
| Select | 移除 ComboBox 强转和专用 ItemsPanel，容器样式目标改为 ListBoxItem。SelectionBoxItem 改 DisplayItem，SelectionBoxItemTemplate 改 DisplayTemplate。Items.Filter 改 Items.SetFilter，过滤后条数用 VisibleCount。核对原先依赖父级路由事件的处理器，优先直接监听控件 SelectionChanged |
| 选择值与远程搜索 | 业务持久化用稳定 ID，SelectedIndex 按可见项解释。发起查询时保存 SearchVersion，返回时调用 TryApplyRemoteResults。覆盖先绑定值后加载选项、删除、临时隐藏和过期响应 |
| 表格与日期 | 用 RowFilter 组合本地筛选和分页，校验分页器总数及正反排序下操作的记录 ID。大表由宿主服务端分页，控件 PageSize 设为 0。月视图的 SelectedDate 为当月 1 日 |
| 主题和可访问性 | 自定义控件通过 ThemeScope.ResolveSnapshot 读取局部状态色。验证亮暗嵌套、高对比度和减动效。启用系统主题监听后释放订阅。多窗口提示用 AntdApp.Current.Use(window) 限定宿主 |
| 实际环境 | 核查 net48 宿主 DPI 清单，跨屏贴边打开八类下拉。覆盖中英文、日期格式、远程桌面和项目实际嵌入的 WebView2 或 WindowsFormsHost。讲述人配合键盘走完表单、选择、弹窗确认、焦点恢复和菜单 |

## 5. 最终候选的放行步骤

### 5.1 冻结源码和复跑

维护者先在分支上审查并纳入全部实际依赖，补齐第 3 节回归与文档。合入主仓后从**同一个干净提交**执行以下命令。使用 Windows、.NET Framework 4.8 开发包和所需 .NET 桌面运行时，在仓库根目录运行。以下分段执行，任一命令失败即停。记录提交 SHA、Windows 版本、SDK、运行时、DPI、每项断言数与日志。

```powershell
git status --porcelain
git rev-parse HEAD
dotnet build Antd.Wpf.sln -c Release --nologo
dotnet run --project tests/Antd.Wpf.TokenParity -c Release -f net8.0 --no-build
dotnet run --project tests/Antd.Wpf.TokenParity -c Release -f net48 --no-build
dotnet run --project tools/api-baseline -c Release --no-build -- --check --config Release
dotnet run --project tools/docs-gen -c Release --no-build
git diff --exit-code -- docs/
```

首条命令应无输出。核对构建为 0 警告、0 错误，Token 对拍两端全通过，API 日志为 `unchanged`，因为仅新增成员时工具也会返回 0。核对生成文档没有新增未跟踪文件。另在专用 Windows 交互会话串行运行以下程序，原有断言不应无解释地减少。

```powershell
foreach ($tfm in 'net48','net8.0-windows') {
    dotnet run --project tests/Antd.Wpf.SmokeTests -c Release -f $tfm --no-build
    if ($LASTEXITCODE -ne 0) { throw "SmokeTests $tfm" }
    dotnet run --project tests/Antd.Wpf.FeedbackTests -c Release -f $tfm --no-build
    if ($LASTEXITCODE -ne 0) { throw "FeedbackTests $tfm" }
    dotnet run --project demo/Antd.Wpf.Integration -c Release -f $tfm --no-build -- --selftest
    if ($LASTEXITCODE -ne 0) { throw "Integration $tfm" }
}
```

仅在已加失焦保护的专用测试桌面上跑 FlaUI。工具不传路径时会寻找 Debug 版，必须显式给 Release 宿主。

```powershell
$releaseHost = (Resolve-Path 'tests/Antd.Wpf.UiHost/bin/Release/net8.0-windows/Antd.Wpf.UiHost.exe').Path
dotnet run --project tests/Antd.Wpf.UiTests -c Release --no-build -- $releaseHost
```

QA 在 100%、125%、150% 缩放和混合 DPI 双屏上，验证 Select、DatePicker、TimePicker、ColorPicker、AutoComplete、Mentions、TreeSelect、Cascader 均可贴边翻转并实际选中。用讲述人完成第 4 节路径。另在临时检出目录运行 `dotnet run --project tools/bench -c Release`，每轮保存报告，该工具会覆写 `docs/benchmarks.md`。记录超标项及处置决定。

### 5.2 打包及隔离消费

在完成第 5.1 节构建的同一检出目录中打包，开始前确保 `artifacts/packages` 尚不存在。工具默认从此目录和 nuget.org 还原，专用缓存与逐包哈希能排除旧的同版本包。SDK 还原的微软引用包来自正常配置源。已有用户包缓存无需删除。

```powershell
$libs = 'Tokens','Theme','Icons','Controls'
$feed = Join-Path (Get-Location).Path 'artifacts/packages'
if (Test-Path -LiteralPath $feed) { throw '请使用新的检出目录，避免混入历史产物' }
foreach ($lib in $libs) {
    dotnet pack "src/Antd.Wpf.$lib" -c Release --no-build -o $feed --nologo
    if ($LASTEXITCODE -ne 0) { throw "pack $lib" }
    if (!(Test-Path -LiteralPath "$feed/Antd.Wpf.$lib.2.0.0.snupkg")) { throw "symbols $lib" }
}
$cache = Join-Path (Get-Location).Path ('artifacts/cache-' + [guid]::NewGuid())
dotnet restore tools/package-check --packages $cache --force --no-http-cache
if ($LASTEXITCODE -ne 0) { throw 'restore failed' }
foreach ($lib in $libs) {
    $file = "Antd.Wpf.$lib.2.0.0.nupkg"
    $installed = "$cache/antd.wpf.$lib/2.0.0/$file"
    if (!(Test-Path -LiteralPath $installed)) { throw "missing $file" }
    if ((Get-FileHash -LiteralPath "$feed/$file").Hash -ne (Get-FileHash -LiteralPath $installed).Hash) {
        throw "mismatch $file"
    }
}
dotnet build tools/package-check -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw 'consumer build failed' }
foreach ($tfm in 'net48','net8.0-windows') {
    dotnet run --project tools/package-check -c Release -f $tfm --no-build
    if ($LASTEXITCODE -ne 0) { throw "consumer $tfm" }
}
Get-ChildItem -LiteralPath $feed -File | Get-FileHash -Algorithm SHA256
```

逐包核对 nuspec 的版本、依赖、repository.commit 与最终 SHA，两个消费者都要输出 `VERIFY: PASS`。将 4 包、4 符号包、哈希清单及日志归档。另用实际下游应用安装同批包，验证旧插件、资源模板、窗口生命周期和第 3 节行为。源码变更后重新走完整流程，不能用旧报告为新包放行。

## 6. 发布节奏与灰度

以下以公开发布日为 T，周期、负责人和阈值均为建议。修复完成时间决定 T，任一阶段未达标就顺延。nuget.org 一旦公开，外部开发者就能安装。分批升级适用于自己能控制的业务客户端。

| 阶段 | 负责人 | 动作与放行条件 |
|---|---|---|
| 冻结前 | 组件负责人、QA | 暂停加功能。先为第 3 节四个 P0 建失败用例，再修复并补两项 P1。给交互测试加失焦保护。同步文档和版本说明 |
| T−3 个工作日或更早 | 发布负责人、QA | 锁定合并后的提交，核对该 SHA 的远端 CI 和第 5 节结果。双端新增用例全过、桌面 45/45、DPI 和讲述人验收通过，性能达标或有书面例外。封存同批发行文件 |
| T−2 至 T−1 | 业务负责人、QA | 通过隔离源安装封存的 `2.0.0`，至少试用两个完整工作日。覆盖真实 net48 和现代宿主，执行查询、改值、保存后重读、上传核对、反复开关窗口及一个工作日的持续运行。在测试环境实演回退 |
| T 当日 | 发布负责人、业务负责人 | P0/P1 未结数为 0，试点无错写或重复写入，回退可用，核对发布权限、签收记录和版本空闲后发布。任何一项缺失均暂停 |
| T 后 | 客户端运维、业务负责人 | 公网安装通过后分批升级，每批独立签收。全量后再连续观察至少 48 小时并复盘 |

### 6.1 发布四个包

1. 发布前再次查询 GitHub 与 Gitee 的 `refs/tags/v2.0.0` 和四个包的 [NuGet 版本索引](https://api.nuget.org/v3-flatcontainer/antd.wpf.controls/index.json)（按包名小写替换 `antd.wpf.controls`）。确认目标提交在主分支上，发布账户能推送四个包和符号。版本或标签冲突时先核实归属。
2. 对签收的 SHA 创建附注标签 `v2.0.0`，只推送该标签至 GitHub，同步 Gitee 并核对双方标签指向同一提交。用封存时记录的 SHA-256 检查本地发行文件，之后不再重编译。
3. 用受保护的发布环境和短期凭据，通过 `dotnet nuget push` 逐个指定文件和 nuget.org 源。依次发布 `Antd.Wpf.Tokens.2.0.0.nupkg`、`Antd.Wpf.Theme.2.0.0.nupkg`、`Antd.Wpf.Icons.2.0.0.nupkg`、`Antd.Wpf.Controls.2.0.0.nupkg`。等 Tokens 可还原再发 Theme，前三个依赖都能还原再发 Controls。逐个检查同目录的 `.snupkg` 是否已推送并通过符号验证。不要通配整个目录或跳过重复错误。
4. 部分成功时暂停后续步骤。核实服务器接受记录和索引延迟，核对已发布内容，仅补发同批次缺少的包或符号。已占用的包版本不能覆盖。内容不符时执行第 7 节的事故流程。
5. 在没有本地包源的干净 Windows 验证环境中运行下列检查。核对 `tools/package-check/obj/project.assets.json` 两个目标的 Antd.Wpf 依赖均精确解析到四个指定版本。检查 NuGet 仓库签名、包内 DLL 哈希及提交号。仓库加签可能改变外层 nupkg 哈希。

```powershell
$fresh = Join-Path (Get-Location).Path ('artifacts/public-' + [guid]::NewGuid())
dotnet restore tools/package-check --packages $fresh --force --no-http-cache -p:RestoreSources=https://api.nuget.org/v3/index.json
if ($LASTEXITCODE -ne 0) { throw 'public restore failed' }
$assets = Get-Content -Raw -LiteralPath 'tools/package-check/obj/project.assets.json' | ConvertFrom-Json
foreach ($target in $assets.targets.PSObject.Properties) {
    foreach ($lib in 'Tokens','Theme','Icons','Controls') {
        if ($target.Value.PSObject.Properties.Name -notcontains "Antd.Wpf.$lib/2.0.0") {
            throw "unexpected package in $($target.Name) for $lib"
        }
    }
}
dotnet build tools/package-check -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw 'public consumer build failed' }
foreach ($tfm in 'net48','net8.0-windows') {
    dotnet run --project tools/package-check -c Release -f $tfm --no-build
    if ($LASTEXITCODE -ne 0) { throw "public consumer $tfm" }
}
```

两个目标均输出 `VERIFY: PASS` 后，发布 GitHub Release 并同步 Gitee。附上版本、支持范围、Select 迁移示例、已知限制、发行附件校验清单与问题反馈入口。更新 README 和进度表的公开发布状态。

### 6.2 业务客户端分批升级

- 建议按部门或设备分组，以 **5% → 25% → 100%** 累计放量。前两批各观察至少 24 小时，建议每批至少覆盖 100 次启动和各 30 次关键保存、上传操作。低频业务延长观察或安排有记录的场景验收。
- 对照上一稳定版同业务、同设备类型、同工作时段的基线。按版本统计崩溃会话占比、保存和上传失败率、重复请求、保存后回读不一致和用户反馈。使用已有监控或人工对账，不记录表单内容、文件内容及口令。
- 每批放量前由业务负责人复核。若崩溃会话占比上升 ≥ 0.5 个百分点，或任一关键操作失败率上升 ≥ 1 个百分点，暂停扩量并定位。样本不足时不要仅凭百分比放行。确认错写、重复入库、敏感信息暴露、启动失败或主流程不可用，立即停止分发并回退，无需等待观察期结束。

## 7. 回滚与签收

### 业务客户端回退

运维冻结更新，涉及错写时业务方先暂停受影响操作。恢复上一稳定版的完整安装包、插件和匹配配置。需重建时同时恢复原代码、XAML 和依赖锁定记录（本方案示例为 `1.2.0`）。单独降低四个包的版本可能使已迁移的 Select 代码无法编译。重新验收登录、列表、表单、上传和弹窗。按业务流水号核查灰度期间的记录，确认已有结果后再处理失败项，避免盲目重试。

### 公共组件库处置

维护者通知受影响团队，公告影响版本、临时规避办法和上一可用版本。按影响范围在 nuget.org 取消列出问题版本，保留原标签及审计记录。取消列出无法召回已安装的包，也不能阻止精确版本还原。修复时采用新版本（如 `2.0.1`），同步调整包版本、消费项目和验证命令，重新走回归、打包、试点和公网验证。

### 签收记录（每个候选单独填写）

| 负责人 | 必留证据 | 签收人及时间 |
|---|---|---|
| 研发 | 最终 SHA、缺陷关闭记录、双端回归、API 和文档差异 | 待填 |
| QA | CI 链接、交互桌面报告、DPI、讲述人、性能与例外记录 | 待填 |
| 业务与运维 | 试点版本和样本、核账结果、旧安装包位置、回滚演练耗时 | 待填 |
| 发布 | 标签、四包与符号摘要、源端状态、在线安装日志、各批次决策 | 待填 |

后续优先安排 `2.0.x` 稳定性修复。`2.1` 评估现代 .NET 验证矩阵和[图标分包](opt12-icons-and-desktop-plan.md)，`2.2` 评估日期视图与大列表。桌面扩展独立规划，统一属性命名等破坏性改动留到 `3.0` 评估。详见[优化计划](optimization-plan.md)。
