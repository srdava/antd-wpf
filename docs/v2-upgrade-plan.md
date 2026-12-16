# Antd.Wpf V2 升级与上线执行计划（Plan）

> 状态：可执行计划 v1.0（2026-12-16）
> 基线提交：`39395ed`（当前版本号 `2.0.0-rc.1`）
> 关联文档：[v2-plan.md](v2-plan.md) · [optimization-plan.md](optimization-plan.md) · [v2-migration.md](v2-migration.md) · [release-notes-2.0.0.md](release-notes-2.0.0.md)

本计划分为三部分：
- **第一部分（库维护者）**：从当前 `2.0.0-rc.1` 收口并正式发布 **`2.0.0` GA** 的完整操作清单、阻塞修复、门禁命令与回滚预案。
- **第二部分（业务接入方）**：现有使用 `1.x` 的 WPF 项目平滑升级至 **`2.0.0`** 的影响面扫描、改造步骤、核查清单与回滚方案。
- **第三部分（V2 后续演进）**：`2.0.0` 上线后的 `2.1 / 2.2 / Antd.Wpf.Desktop / 3.0` 承接节奏。

---

## 第一部分：库自身升级上线计划（`2.0.0-rc.1` → `2.0.0` GA）

### 阶段 1 · 发版前阻塞项清理（预计 0.5 天）

以下 4 项为基于 `HEAD = 39395ed` 实测检出的必做项，**未清零前不得打 `v2.0.0` tag**：

| 序号 | 项 | 现状 / 根因 | 具体修改动作 | 验收方式 |
|---|---|---|---|---|
| **G1** | **修复 CI 文档同步红灯** | `Table.RowFilter`（OPT-06）未同步到生成文档，实测 `tools/docs-gen` 会改写 3 个文件，CI `Documentation is in sync` 当前必挂 | 运行 `dotnet run --project tools/docs-gen -c Release`，提交更新后的 `docs/manual.zh.md`、`docs/manual.en.md`、`docs/site/index.html` | `git diff --exit-code -- docs/` 返回 0 |
| **G2** | **修复 `SelectBase` 潜在内存泄漏** | `src/Antd.Wpf.Controls/SelectBase.cs:991-995` 使用 `DependencyPropertyDescriptor.AddValueChanged(this, ...)` 监听 `ItemsSourceProperty` 且从未 `RemoveValueChanged`，静态表强引用导致动态销毁的 `Select` 及数据源无法 GC | 改用 `DpObserver.Watch`（在 `Unloaded` 释放、`Loaded` 恢复）或直接重写 `ItemsSourceProperty` 的 `PropertyChangedCallback`；在 `SelectAndDropdowns.cs` 新增 `WeakReference` 回收断言 | `SmokeTests --filter select` 双 TFM 通过，GC 后弱引用 `IsAlive == false` |
| **G3** | **修正性能基准口径与注释** | `tools/bench/Program.cs:196-208` 每轮切 Dark+Light 共 2 次却除以 `rounds`（虚高 2 倍）；`docs/benchmarks.md` 底部误写 Table 含 3 次切页 | 将分母改为 `rounds * 2`、同步底部说明文字；重新运行 `dotnet run --project tools/bench -c Release` 刷新 `docs/benchmarks.md` | 100 控件单次主题切换 `< 120 ms`（实测 ~78 ms）标注 `PASS` |
| **G4** | **发版文档与变更日志对齐** | `CHANGELOG.md` 停在 `2026-12-04`（缺近 9 个 OPT 提交）；`docs/release-notes-2.0.0.md:58` 仍写高对比度不支持自动监听（`402ebbb` 已加 `EnableAutoSync`） | 1. 修正 `release-notes-2.0.0.md` 标题为 `2.0.0`、更新高对比度描述并核对测试计数；<br>2. 运行 `dotnet run --project tools/changelog -c Release` 更新 `CHANGELOG.md`；<br>3. 更新 `README.md` / `README.en.md` 发布记录与 2.0 链接 | 所有文档对 2.0 能力、限制、版本号描述 100% 一致 |

---

### 阶段 2 · 切换正式版本号与全量本地门禁验收（预计 0.5 天）

#### 2.1 版本号切换
1. 修改 `src/Directory.Build.props`：`<Version>2.0.0-rc.1</Version>` → `<Version>2.0.0</Version>`。
2. 修改 `tools/package-check/package-check.csproj`：`Version="2.0.0-rc.1"` → `Version="2.0.0"`。
3. 提交发版筹备 commit：`release(2.0.0): 正式版号、发布说明与文档门禁收口`。

#### 2.2 自动化门禁流水线（全部必须绿灯）

在 Windows 桌面会话下按序执行（PowerShell 5.1）：

```powershell
# 1. 全解决方案双 TFM Release 构建（要求：0 错误、0 警告）
dotnet build Antd.Wpf.sln -c Release --nologo

# 2. 纯计算 Token 逐值对拍（net8 + net48，要求：536/536 × 全部配置 PASS）
dotnet run --project tests/Antd.Wpf.TokenParity -c Release -f net8.0 --no-build
dotnet run --project tests/Antd.Wpf.TokenParity -c Release -f net48 --no-build

# 3. 公开 API 基线校验（要求：unchanged）
dotnet run --project tools/api-baseline -c Release --no-build -- --config Release --check

# 4. 生成文档一致性校验（要求：git diff 无变化）
dotnet run --project tools/docs-gen -c Release --no-build
git diff --exit-code -- docs/

# 5. 双 TFM UI 冒烟断言（要求：598+ 项 0 失败）
dotnet run --project tests/Antd.Wpf.SmokeTests -c Release -f net8.0-windows --no-build
dotnet run --project tests/Antd.Wpf.SmokeTests -c Release -f net48 --no-build

# 6. 反馈层断言（要求：76 项 0 失败）
dotnet run --project tests/Antd.Wpf.FeedbackTests -c Release -f net8.0-windows --no-build

# 7. 真实业务页面集成自检（要求：28 项 0 失败）
dotnet run --project demo/Antd.Wpf.Integration -c Release -f net8.0-windows --no-build -- --selftest

# 8. FlaUI 真实键鼠交互回归（要求：先确保 UiHost 已最新构建，45 项 0 失败）
dotnet run --project tests/Antd.Wpf.UiTests -c Release -f net8.0-windows --no-build

# 9. 打包四个 NuGet 包（含 snupkg）+ 消费者双目标还原校验
Remove-Item artifacts/packages/*.2.0.0.* -ErrorAction SilentlyContinue
dotnet pack src/Antd.Wpf.Tokens   -c Release -o artifacts/packages --nologo
dotnet pack src/Antd.Wpf.Theme    -c Release -o artifacts/packages --nologo
dotnet pack src/Antd.Wpf.Icons    -c Release -o artifacts/packages --nologo
dotnet pack src/Antd.Wpf.Controls -c Release -o artifacts/packages --nologo
dotnet run --project tools/package-check -c Release -f net8.0-windows
dotnet run --project tools/package-check -c Release -f net48
```

#### 2.3 发版前人工终验（不可省略）

- [ ] **多 DPI 视觉走查（100% / 125% / 150%）**：启动 `demo/Antd.Wpf.Gallery` 与 `demo/Antd.Wpf.Integration`，将窗口拖至屏幕底部与副屏，确认 8 个下拉族控件（Select / DatePicker / TimePicker / ColorPicker / AutoComplete / Mentions / TreeSelect / Cascader）向上翻转无重叠、无裁切。
- [ ] **ThemeScope 子树核查**：在亮色窗体中切暗色 `ThemeScope`，目视核查 Button hover/pressed、Tag、Select 下拉面板均跟随暗色。
- [ ] **Windows 讲述人（Narrator）走查**：纯键盘 Tab + Enter/Space + 方向键 + Esc 走完 `Form` → `Select` 展开选中 → `Modal` 打开与关闭焦点归位 → `Dropdown` 菜单选择。

---

### 阶段 3 · 推送发布、线上验证与回滚预案

#### 3.1 推送顺序（严格按依赖自底向上）

```powershell
# 1. 推送双远端与正式 Tag
git tag -a v2.0.0 -m "Release 2.0.0"
git push origin master --tags
git push gitee master --tags

# 2. 按依赖顺序推送 NuGet（Tokens → Theme → Icons → Controls）
$key = $env:NUGET_API_KEY
$src = "https://api.nuget.org/v3/index.json"
dotnet nuget push "artifacts/packages/Antd.Wpf.Tokens.2.0.0.nupkg"   -k $key -s $src
dotnet nuget push "artifacts/packages/Antd.Wpf.Theme.2.0.0.nupkg"    -k $key -s $src
dotnet nuget push "artifacts/packages/Antd.Wpf.Icons.2.0.0.nupkg"    -k $key -s $src
dotnet nuget push "artifacts/packages/Antd.Wpf.Controls.2.0.0.nupkg" -k $key -s $src

# 3. 计算发行包 SHA-256 供 GitHub / Gitee Release 附件核验
Get-FileHash artifacts/packages/*.2.0.0.nupkg -Algorithm SHA256 | Format-Table Hash,Path -AutoSize
```

#### 3.2 线上闭环验收（NuGet 索引生效后 ~15 分钟）

```powershell
# 清空本地 Antd.Wpf 包缓存，强制仅从 nuget.org 还原并运行消费者校验
Remove-Item "$env:USERPROFILE\.nuget\packages\antd.wpf.*" -Recurse -Force -ErrorAction SilentlyContinue
dotnet run --project tools/package-check -c Release -f net8.0-windows -p:RestoreSources=https://api.nuget.org/v3/index.json
dotnet run --project tools/package-check -c Release -f net48          -p:RestoreSources=https://api.nuget.org/v3/index.json
```

期望输出：`VERIFY: PASS`。

#### 3.3 发版回滚与维护策略

- **NuGet 不可覆盖原则**：若 2.0.0 索引后暴露 P0 缺陷，立即在 nuget.org **Unlist** 四个 `2.0.0` 包并在 24 小时内发布 `2.0.1` 补丁，不删 tag。
- **1.x 长期维护线**：从 `v1.2.0` 切出 `release/1.2` 维护分支（保留 6 个月，只修严重缺陷不加新能力），保障暂不升级的存量业务。

---

## 第二部分：下游业务项目从 `1.x` 升级到 `2.0.0` 实施计划

> 适用对象：已接入 `Antd.Wpf.Controls 1.0.x / 1.1.x / 1.2.x` 的生产 WPF 项目。
> 破坏性变更范围已收敛，绝大多数项目可在 **0.5–2 人日**内完成升级。

### Step 1 · 升级前影响面静态扫描

在业务项目根目录运行以下 PowerShell 扫描脚本，摸清待改动点数量与所在文件：

```powershell
$patterns = @(
    'SelectionBoxItem',
    'SelectionBoxItemTemplate',
    'ComboBoxItem',
    '\(ComboBox\)',
    '\.Items\.Filter',
    '\.Items\.Count',
    'ItemsPanel',
    'TextSearch\.TextPath',
    'ThemeManager\.Current\.Snapshot',
    'StaticResource\s+Antd\.',
    'CollectionViewSource\.GetDefaultView'
)
$regex = $patterns -join '|'
Get-ChildItem -Recurse -Include *.cs,*.xaml |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
    Select-String -Pattern $regex |
    Format-Table Filename,LineNumber,Line -AutoSize
```

### Step 2 · 依赖升级与破坏性改造

建议新建独立分支 `chore/upgrade-antd-wpf-v2`，按以下 4 步逐项修改：

1. **升级 NuGet 引用**：
   - 将 `Antd.Wpf.Controls`（以及显式引用的 `Tokens`/`Theme`/`Icons`）统一升至 `2.0.0`；确认四包版本号严格一致。
2. **迁移 `Select` 破坏性变更（核心必改项）**：
   - `(ComboBox)select` → 直接使用 `Select` / `SelectBase`。
   - `select.SelectionBoxItem` / `SelectionBoxItemTemplate` → `select.DisplayItem` / `select.DisplayTemplate`。
   - `select.Items.Filter = predicate` → `select.Items.SetFilter(predicate)`。
   - 依赖 `select.Items.Count` 获取过滤后数量 → 改用 `select.VisibleCount`（`Items.Count` 现恒为源条数）。
   - `ItemContainerStyle` 目标 `ComboBoxItem` → 改为 `ListBoxItem`（或基于 `Antd.Select.ListItem` 扩展），否则运行时抛样式类型不匹配异常。
   - `select.TextSearch.TextPath` → 优先改用 `select.DisplayMemberPath`。
   - 若使用了自定义 `ItemsPanel`，需移除（2.0 下拉固定由内置虚拟化 `ListBox` 渲染）。
3. **适配 `Table` 分页与过滤语义**：
   - 若同时启用了 `PageSize > 0` 与自定义筛选，**不要直接写 `CollectionView.Filter`**（会被内部分页覆盖），统一改为设置 `Table.RowFilter`。
   - 分页场景需由宿主绑定 `<antd:Pagination Total="{Binding TotalCount}" Current="{Binding PageIndex, Mode=TwoWay}" />`；超过 5 万行数据时保持 `PageSize="0"` 走服务端分页。
4. **按需启用 2.0 新增能力（非破坏性，增量收益）**：
   - **自定义控件兼容子树主题**：将自写控件 C# 代码里的 `ThemeManager.Current.Snapshot` 替换为 `ThemeScope.ResolveSnapshot(this)`；`ThemeScope` 仅放页面/区块容器，**禁止放入 `ItemTemplate` / `CellTemplate`**。
   - **远程搜索防乱序**：在异步查询前记录 `int ver = select.SearchVersion;`，回填时调用 `select.TryApplyRemoteResults(ver, items)` 自动丢弃过期响应。
   - **多窗口提示落点**：在子窗体或对话框触发 `Message`/`Notification` 时包一层 `using (AntdApp.Current.Use(this))`。
   - **系统深浅色与高对比度自动同步**：
     - 调用 `SystemTheme.WatchAppMode(isDark => Dispatcher.BeginInvoke(...))` 时**务必切回 UI 线程**并在应用退出时 `Dispose()`；
     - 调用 `HighContrastTheme.EnableAutoSync(Application.Current)` 后保留句柄并在退出时 `Dispose()`。

### Step 3 · 业务项目生产专项核查清单

| 检查项 | 核查内容 | 处理方式 |
|---|---|---|
| **资源挂载** | `App.xaml` 是否合并 `Themes/Framework.xaml` 并调用 `ThemeManager.Current.Attach` | 补齐挂载；全项目 `{StaticResource Antd.*}` 替换为 `{DynamicResource Antd.*}` |
| **net48 高 DPI** | `app.manifest` 是否开启 `PerMonitorV2` | 必须启用，否则高 DPI 下浮层贴边翻转与清晰度失真 |
| **Airspace 遮挡** | 主窗口是否内嵌 `WebView2` / `WindowsFormsHost` | `Modal`/`Drawer` 底层是 `Popup`，存在 Win32 句柄穿透；涉及叠加的对话框改用独立 `Window` |
| **RDP / 低配机性能** | 远程桌面或老旧集显环境下动画/阴影是否掉帧 | 启动时设 `AntdMotion.Enabled = false` 全局减动效 |
| **大数据容器** | `List` / `Tree` / `Timeline` / `Masonry` 是否一次塞入 > 500 条 | 树形大数据改用 `Tree.LoadChildren` 异步懒加载；超长列表改用分页或原生虚拟化控件 |
| **中英切换双轨** | 日期格式是否随中英切换变化 | 同时切换 `AntdLocale.UseCulture(...)` 与 `CultureInfo.CurrentCulture` / `FrameworkElement.Language` |
| **包体积评估** | `Antd.Wpf.Icons.dll`（1.15 MB）是否影响单文件发布预算 | 2.0 仍为必带依赖；若超预算，关注 2.1 的 `Icons` 核心/扩展分包 |

### Step 4 · 业务回归验证与回滚

- **重点回归路径**：所有包含 `Select`（单选/多选/分组/搜索）、`Table`（排序/分页/行内编辑）、`DatePicker`、`Modal`/`Drawer`、`ThemeScope` 的高频业务页；分别在 100% 和 125%/150% DPI 下测一遍贴底弹窗与下拉。
- **快速回滚**：若灰度测试中发现阻塞业务的问题，直接将 `.csproj` 中 `Antd.Wpf.*` 版本号回退到 `1.2.0` 并丢弃升级分支即可，零数据结构/配置文件污染。

---

## 第三部分：V2 上线后的持续演进路线

`2.0.0` GA 只是 v2 系列的起点，原 `docs/v2-plan.md` 中顺延的需求按低风险增量分期交付：

| 版本 | 主题 | 核心交付项 | 预计周期 |
|---|---|---|---|
| **`2.0.1`**（按需） | GA 稳定化 | 响应 2.0.0 首批社区/内部业务反馈的缺陷修复；补齐 `SelectBase.DescribeItem` 反射缓存（让 1k 项过滤进入 `< 50 ms`） | 上线后 1–2 周 |
| **`2.1.0`** | 业务高频补齐 + 体积治理 | 图标 `Core`（~40 KB）/`Extended`（1.1 MB）分包落地（[opt12](opt12-icons-and-desktop-plan.md)）；Input 多行/前后缀/字数统计；Form `INotifyDataErrorInfo`；Slider 双值/刻度/竖向；Dropdown 子菜单；`ThemeScope` 相同配置共享字典缓存 | 3–4 周 |
| **`2.2.0`** | 复杂组件完备度 | `PickerBase` 与 DatePicker 周/季/年视图；ColorPicker 透明度/历史色；Upload `HttpUploader`；List 分页与虚拟滚动；Space.Compact / Badge.Ribbon / Card.Meta / Countdown；视觉 golden image 回归 | 4–5 周 |
| **`Antd.Wpf.Desktop 1.0`** | 桌面扩展独立包 | 独立 NuGet 包承载 `AntdDesktopOptions`、`FloatingPanel`、`DesktopSprite`、`TrayIcon`、表格 CSV 导出与快捷键总线（与核心 UI 隔离） | 3 周（可与 2.2 并行） |
| **`3.0.0`**（待定） | 破坏性治理（按需） | 视用户反馈决定是否推进 `Value`/`ValueChanged` 全量 API 归一 + `tools/codemod`、RTL 与 twotone 双 Geometry 渲染 | 视社区反馈立项 |
