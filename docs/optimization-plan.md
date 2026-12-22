# Antd.Wpf 优化方案与实施路线图

> **当前计划**　2.0.0 已发布。后续修复、双框架回归和发布验收见 [2.0.1 稳定性优化方案](optimization-plan-2.0.1.md)。下文保留发布前的技术设计和原始排期。

> 状态：评审稿 v1.0（2026-12-16）
> 基线提交：`a1fb24c`（CP2/A3 第 4 步，版本号 `2.0.0` 未发布）
> 适用范围：`Antd.Wpf.Tokens` / `Theme` / `Icons` / `Controls` 及配套测试与工具链

---

## 0. 背景与优化目标

截至基线 `a1fb24c`，项目已完成 M0–M6 一代基线（69/71 组件、847 图标、536 Token 全量对拍、1.0–1.2 NuGet 发布），并推进了约 25%–30% 的 v2.0 规划内容（`SelectCore` 脱离 `ComboBox`、Table 编辑/分页、Tree 异步加载、Tabs 可关闭、Menu 折叠态、`ThemeScope`、`HighContrastTheme`、`DropdownOverlay` 4/8 迁移）。

结合静态代码审计与本地全量实测（双 TFM 构建、557 项 SmokeTests、76 项 FeedbackTests、28 项 Integration 自检、API 基线与高 DPI 弹层坐标探针），本优化方案围绕三个阶段目标展开：

1. **止血（P0）**：修复已实测复现的高 DPI 浮层坐标缺陷、`Select` 贴边翻转失效 Bug，以及导致 CI 变红的 `api-baseline` 误报。
2. **收敛（P1）**：补齐半成品架构（`ThemeScope` 状态色断层、`Table` 排序缺陷与性能）、拆分单体巨文件（`Generic.xaml` / `SmokeTests`），并完成 CP2 下拉浮层统一。
3. **定界（P1–P2）**：收敛 `2.0.0` 与 `v2-plan.md` 的口径分裂，对齐文档、补齐性能基准与包校验 CI 门禁，将桌面扩展层独立规划为可选包。

### 硬约束（所有优化项必须遵守）

- 维持**零第三方依赖**，核心库保持 `net48` + `net8.0-windows` 双 TFM 编译，语法上限 **C# 7.3**。
- `Antd.Wpf.Tokens` 保持 `netstandard2.0` 纯计算，严禁引入 WPF 引用。
- `TreatWarningsAsErrors=true` 全核心库 0 警告；`TokenParity` 536/536 全等；`SmokeTests` / `FeedbackTests` / `Integration` 双 TFM 全绿。

---

## 1. 优化总览矩阵

| 编号 | 优先级 | 优化项 | 核心问题 / 收益 | 涉及范围 | 预估工期 |
|---|---|---|---|---|---|
| **OPT-01** | **P0** | 浮层高 DPI 坐标统一与 `Select` 贴边翻转修复 | 修复 125%+ DPI 弹层错位/重叠，修复 `Select` 向上翻转被覆盖失效 | `DropdownOverlay`、`SelectBase`、`Overlays`、`SmokeTests` | 1.5 天 |
| **OPT-02** | **P0** | `tools/api-baseline` 过滤 WPF 编译器生成类 | 消除 `GeneratedInternalTypeHelper` 9 次提交反复抖动，恢复 CI 绿灯 | `tools/api-baseline`、`docs/api/baseline.txt`、`ci.yml` | 0.5 天 |
| **OPT-03** | **P0** | 清理 `DpObserver` 重复实现与残余编译警告 | 消除双份同义代码与零调用状态，实现全方案 0 警告 | `DpObserver.cs`、`Internal/DpObserver.cs`、`Gallery` | 0.5 天 |
| **OPT-04** | **P1** | CP2/A3 剩余 4 个下拉族控件收敛收口 | 统一全部 8 个下拉族控件的限高与贴边翻转行为 | `AutoComplete`、`Mentions`、`TreeSelect`、`Cascader` | 1.5 天 |
| **OPT-05** | **P1** | 打通 `ThemeScope` C# 状态色子树继承 | 消除子树暗色主题中按钮/Tag 等状态色仍走全局快照的断层 | `ThemeManager`、`ThemeScope`、`ThemeLink`、控件层 | 3 天 |
| **OPT-06** | **P1** | `Table` 排序比较器修复与大表性能/分页加固 | 修复空值排序违反传递性风险、消除 `O(N log N)` 反射开销、兼容 `IEnumerable` | `Table.cs`、`SmokeTests` | 1.5 天 |
| **OPT-07** | **P1** | 拆分巨型单文件：`Generic.xaml` 与 `SmokeTests` | 4,441 行 XAML 与 5,382 行测试模块化，支持按模块快跑断言 | `Themes/`、`tests/Antd.Wpf.SmokeTests/` | 3 天 |
| **OPT-08** | **P1** | 版本定界（2.0.0 务实收口）与文档全面同步 | 解决版本号与规划脱节、README/progress/migration 过期与自相矛盾 | `Directory.Build.props`、`README*`、`docs/*.md` | 1 天 |
| **OPT-09** | **P2** | 性能基准工具与 `Select` 远程搜索竞态防护 | 固化大表/切主题/启动基线指标，杜绝慢请求覆写新结果 | `tools/bench`、`SelectBase.cs` | 2 天 |
| **OPT-10** | **P2** | CI 门禁补强与 FlaUI 交互回归扩编 | 将 `package-check` 纳入 CI，UiTests 覆盖从 8 条扩至 12+ 条 | `.github/workflows/ci.yml`、`Antd.Wpf.UiTests` | 2 天 |
| **OPT-11** | **P2** | `SystemTheme` / `HighContrastTheme` 自动监听能力 | 为高对比度与系统深浅色提供可选自动响应（防静态事件泄漏） | `Antd.Wpf.Theme`、`ThemeScope.cs` | 1 天 |
| **OPT-12** | **P2** | 图标分包评估与 `Antd.Wpf.Desktop` 独立包规划 | 控制核心包体积，隔离 Win32 桌面精灵/托盘能力避免污染核心库 | `Antd.Wpf.Icons`、新包规划 | 设计评审 |

---

## 2. P0 · 立即止血项（必须先于新功能）

### OPT-01：修复浮层高 DPI 坐标系混用与 `Select` 贴边翻转失效

#### 现状与实测根因

在 125% DPI 环境下使用真实窗口实测 `Select` 贴边翻转，暴露出两类系统性缺陷：

1. **`Select` 翻转后被自身对齐逻辑推回下方**：
   - `SelectBase.OnDropDownOpened()` 调用 `DropdownOverlay.SyncPlacement` 将 `Popup.Placement` 设为 `PlacementMode.Top`、`VerticalOffset = -4`。
   - 紧接着 `OnPopupOpenedAlign` 异步执行 `AlignPopupToField()`（`src/Antd.Wpf.Controls/SelectBase.cs:376-402`），无条件计算 `dy = panelOrigin.Y - (fieldOrigin.Y + ActualHeight)` 并补偿 `_popup.VerticalOffset`，强行把面板拉回输入框**下方**。
   - 实测值（输入框贴近工作区底部）：`Placement=Top` 但 `VerticalOffset=+225.0`，输入框底边 `793px`，面板实际落在 `804px–1034px`（仍在下方且冲出屏幕）。
   - `SmokeTests`（`Program.cs:5252-5255`）仅校验 `popup.Placement == PlacementMode.Top`，未校验面板真实屏幕坐标，形成了假通过。

2. **三处浮层代码统一混用了“设备物理像素”与“WPF DIP”**：
   - `DropdownOverlay.SyncPlacement()`（`DropdownOverlay.cs:49-59`）：`anchor.PointToScreen(...)` 返回物理像素，却直接与 DIP 单位的 `SystemParameters.WorkArea`、`anchor.ActualHeight`、`panelHeight` 做减法；同时 `SystemParameters.WorkArea` 仅反映主显示器，多屏副屏必然误判。
   - `SelectBase.AlignPopupToField()`（`SelectBase.cs:383-393`）：将物理像素差 `dx` / `dy` 直接减去 DIP 单位的 `HorizontalOffset` / `VerticalOffset`，在 125% DPI 正常向下展开时导致面板向上重叠输入框 4px。
   - `OverlayBase.AlignCorner()`（`Overlays.cs:368-417`）：`origin.X + panel.ActualWidth - (target.X + ActualWidth)` 同样混算物理像素与 DIP，是高 DPI 下角方位需要多轮迭代（`_cornerPass <= 5`）甚至残余错位的根本原因。

#### 优化方案

1. **新增内部工具类 `src/Antd.Wpf.Controls/Internal/ScreenMetrics.cs`**：
   - `Point ToDipScreen(Visual visual, Point relativePoint)`：先调 `visual.PointToScreen(relativePoint)`，再通过 `PresentationSource.FromVisual(visual).CompositionTarget.TransformFromDevice` 转换为 DIP 坐标（无源时降级返回原值）。
   - `Rect GetMonitorWorkAreaDip(Visual visual, Point screenPx)`：通过极简 P/Invoke（`user32.dll`：`MonitorFromPoint` + `GetMonitorInfo`，零第三方依赖）获取锚点所在显示器的真实 `rcWork`，经 `TransformFromDevice` 转为 DIP；调用失败时回退 `SystemParameters.WorkArea`。
2. **改造 `DropdownOverlay.SyncPlacement`**：
   - 统一在 DIP 坐标系下计算 `spaceBelow` / `spaceAbove`，支持多显示器工作区判断。
   - 明确返回值与 `Popup.Placement` / `VerticalOffset` 语义；若面板高于上下双向空间，自动夹紧 `child.MaxHeight = Math.Max(120, maxAvailableSpace - 8)` 防止底部裁切。
3. **改造 `SelectBase.AlignPopupToField`**：
   - 坐标统一走 `ScreenMetrics.ToDipScreen`。
   - 根据 `_popup.Placement == PlacementMode.Top` 分支计算目标纵坐标：
     - 向下：`targetTop = fieldTop + ActualHeight + targetGap`；
     - 向上：`targetTop = fieldTop - panel.ActualHeight - targetGap`（需扣除阴影槽的实际可视底边）。
4. **改造 `OverlayBase.AlignCorner`**：
   - 全部改用 `ScreenMetrics.ToDipScreen`，统一 DIP 计算 `dx` / `dy`，消除 125%/150%/200% DPI 下的过冲震荡。

#### 验收标准

- `SmokeTests` 新增**真实屏幕几何断言**：贴底翻转后必须满足 `panelBottomDip <= fieldTopDip + 1.0` 且 `panelTopDip >= workArea.Top - 1.0`；正常向下时 `panelTopDip >= fieldBottomDip - 1.0`（无重叠）。
- 在 100% 与 125%/150% DPI 下，Select / DatePicker / TimePicker / ColorPicker 及 OverlayBase 12 方位实测全部通过且无重叠。

---

### OPT-02：修复 `tools/api-baseline` 误采编译器生成类

#### 现状与根因

- `docs/api/baseline.txt:2733` 记录了 `T:XamlGeneratedNamespace.GeneratedInternalTypeHelper`。
- 该类由 WPF XAML 编译器在特定构建条件下自动生成（在 Debug/Release 间不一致），已在 9 次提交中反复进出 `baseline.txt`。
- `tools/api-baseline/Program.cs:136-154` 的 `FindAssembly` 按最新时间戳在 `Release`/`Debug` 间自动择优，未过滤编译器生成类型；当前在纯 Release 构建（即 GitHub Actions CI 环境）中 `--check` 直接返回退出码 1（`FAIL`）。

#### 优化方案

1. 在 `tools/api-baseline/Program.cs` 的 `Collect()` 遍历导出类型时增加过滤：
   - 跳过 `string.Equals(type.Namespace, "XamlGeneratedNamespace", StringComparison.Ordinal)`；
   - 跳过带有 `System.Runtime.CompilerServices.CompilerGeneratedAttribute` 的类型。
2. 为命令行增加可选参数 `--config Release|Debug`（CI 显式传 `--config Release`，本地默认仍取最新编译产物并打印所读 DLL 路径，消除静默误读）。
3. 重新生成并提交干净的 `docs/api/baseline.txt`，本地分别执行 Debug 与 Release 的 `--check` 确认均输出 `unchanged`。

#### 验收标准

- `dotnet build Antd.Wpf.sln -c Release` 后执行 `dotnet run --project tools/api-baseline -c Release -- --check` 返回 0，Debug 下同样返回 0。

---

### OPT-03：清理 `DpObserver` 重复实现与残余警告

#### 现状与根因

- 仓库内存在两份几乎完全相同的实现：
  - `src/Antd.Wpf.Controls/DpObserver.cs`：`public static class DpObserver`（方法 `Watch`，已计入公开 API 基线）。
  - `src/Antd.Wpf.Controls/Internal/DpObserver.cs`：`internal static class DpObserver`（方法 `Observe`）。
- 两者目前在 `src/` 下均**零调用**，造成命名歧义与维护负担。
- `demo/Antd.Wpf.Gallery/MainWindow.xaml.cs:3` 存在重复 `using System;`，在双 TFM 构建中产生 2 条 `CS0105` 警告。

#### 优化方案

1. 删除 `src/Antd.Wpf.Controls/Internal/DpObserver.cs`，统一使用公开的 `Antd.Wpf.Controls.DpObserver.Watch`。
2. 在 OPT-05（`ThemeLink` 监听子树主题）与 OPT-04（下拉控件状态监听）中率先落地使用，验证设计实用性。
3. 移除 `demo/Antd.Wpf.Gallery/MainWindow.xaml.cs` 重复 `using`，将全解决方案编译警告清零。

#### 验收标准

- 全仓仅保留一处 `DpObserver`；`dotnet build Antd.Wpf.sln` 输出 `0 个警告、0 个错误`。

---

## 3. P1 · 架构收敛与核心短板补齐

### OPT-04：完成 CP2/A3 下拉族浮层统一收敛

#### 现状

按 `docs/cp2-overlay-audit.md` 的 A 档清单（8 个下拉族控件）：
- 已接入：`Select`、`DatePicker`、`TimePicker`、`ColorPicker`（4/8，其中 `Select` 需经 OPT-01 修正）。
- 待接入：`AutoComplete`、`Mentions`、`TreeSelect`、`Cascader`（4/8）。

#### 优化方案

1. 在 OPT-01 完成后，按 `AutoComplete → Mentions → TreeSelect → Cascader` 顺序逐个接入 `DropdownOverlay.Attach` + `DropdownOverlay.SyncPlacement`。
   - 特别注意：`Mentions` 的 `PlacementTarget` 是内部 `_editor`（光标附着场景需核对锚点与垂直偏移），不可盲套控件自身宽高。
2. 检查 8 个下拉控件模板的 `Popup` 阴影留白、圆角与最大高度是否与 `DropdownOverlay` 一致，清除各控件中重复的 `StaysOpen`/`AllowsTransparency`/`MaxHeight` 零散赋值。
3. 在 `SmokeTests` 中为剩余 4 个控件补齐**真实屏幕坐标翻转断言**，同步更新 `docs/cp2-overlay-audit.md` 标记 8/8 收口。

#### 验收标准

- A 档 8 个下拉控件全部经 `DropdownOverlay` 驱动，双 TFM 真实坐标断言全绿。

---

### OPT-05：打通 `ThemeScope` 的 C# 状态色子树继承

#### 现状与根因

- 当前 `ThemeScope` 仅在自身 `Resources` 上发布 `ThemeManager.ResourcesFor(config)`，只影响 XAML 中的 `{DynamicResource Antd.*}`。
- 控件库采用“XAML 静态结构 + C# `UpdateVisualState()` 算状态色”的双通道架构，全库共有 **86 处**直接读取全局静态 `ThemeManager.Current.Snapshot`（覆盖 `Button`、`Tag`、`Layout`、`Typography`、`Collapse`、`Timeline`、`SelectBase`、`Toggles`、`Progress`、`Form` 等）。
- 结果：在亮色窗口内嵌 `<antd:ThemeScope Mode="Dark">` 时，容器背景变暗，但按钮 hover/pressed、Tag、高亮态仍取亮色快照，**实际不可用于生产级局部换肤**。

#### 优化方案（纯 WPF 原生属性继承，零破坏性变更）

1. **优化 `Antd.Wpf.Theme.ThemeManager`**：
   - 新增 `public static ThemeSnapshot CreateSnapshot(ThemeConfig config)` 与 `public static ResourceDictionary BuildResources(ThemeSnapshot snapshot)`；`ResourcesFor(config)` 内部改为两者串联，避免 `ThemeScope` 为同一配置重复跑两次 `TokenBuilder.Build`。
2. **在 `ThemeScope` 增加继承型附加属性**：
   ```csharp
   public static readonly DependencyProperty SnapshotProperty = DependencyProperty.RegisterAttached(
       "Snapshot", typeof(ThemeSnapshot), typeof(ThemeScope),
       new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

   public static ThemeSnapshot ResolveSnapshot(DependencyObject element)
   {
       ThemeSnapshot scoped = element == null ? null : (ThemeSnapshot)element.GetValue(SnapshotProperty);
       return scoped ?? ThemeManager.Current.Snapshot;
   }
   ```
   - `ThemeScope.Rebuild()` 当 `Mode == Inherit` 时 `ClearValue(SnapshotProperty)` 并清空 `Resources`；否则构建一次 `snapshot`，同时设置 `SetValue(SnapshotProperty, snapshot)` 与 `Resources = ThemeManager.BuildResources(snapshot)`。
3. **升级 `Internal/ThemeLink.cs`**：
   - 在 `Loaded` 时，除订阅 `ThemeManager.Current.ThemeChanged` 外，通过 `DpObserver.Watch(element, ThemeScope.SnapshotProperty, onThemeChanged)` 监听所属子树主题变化；在 `Unloaded` 时统一 `Dispose()`，确保零内存泄漏。
4. **分两批替换 86 处全局读取**：
   - 第一批（高频交互控件）：`Button`、`Tag`、`Input`、`SelectBase`、`Toggles`、`Alert`、`Badge`、`Feedback`、`Toasts`。
   - 第二批（容器与数据展示控件）：`Layout`、`Typography`、`Collapse`、`Timeline`、`Steps`、`Progress`、`Descriptions`、`Form`、`Breadcrumb` 等其余控件。
   - 注意：`Popup` 弹层虽然在独立视觉树，但逻辑树仍挂在宿主控件下，继承型 `DependencyProperty` 沿逻辑树传递，可自然穿透到 `Select`/`DatePicker`/`Popover` 等弹层内部（需专门写断言验证）。

#### 验收标准

- 在亮色主窗口内嵌套 `<antd:ThemeScope Mode="Dark">`，校验其中 `Button`（含 hover/pressed）、`Tag`、`Switch`、`Select`（含弹出列表）的 C# 计算画刷全部取自暗色快照；动态切换 `ThemeScope.Mode` 从 `Dark → Light → Inherit` 时视觉即时刷新且 `Unloaded` 后无订阅残留。
- 更新 `docs/progress.md` 与 `docs/release-notes-2.0.0.md`，移除“ThemeScope 不影响 C# 状态色”的已知限制。

---

### OPT-06：修复 `Table` 排序比较器缺陷与大表性能/分页加固

#### 现状与根因

审计 `src/Antd.Wpf.Controls/Table.cs:165-225` 发现四处隐患：

1. **空值比较破坏严格弱序**：
   ```csharp
   var comparable = a as IComparable;
   int result = comparable != null ? comparable.CompareTo(b) : 0;
   ```
   当 `a == null` 且 `b != null` 时返回 `0`，而 `Compare(b, a)` 返回 `> 0`，违反反对称与传递性；在含空值的多行排序中，`List<object>.Sort`（IntroSort）可能产生错乱顺序，甚至在 .NET 上抛出 `ArgumentException`。
2. **反射无缓存且不支持嵌套路径**：`Read(item, path)` 在每次比较调用 `item.GetType().GetProperty(path)`，1,000 行排序执行约 10,000+ 次反射查找；列绑定路径如 `Owner.Name` 直接返回 `null`。
3. **强转 `IList` 限制数据源类型**：`var source = ItemsSource as IList; if (source == null) return;` 导致绑定 `IEnumerable`（如 LINQ 过滤结果）时分页静默失效。
4. **覆盖宿主 `view.Filter`**：分页通过覆盖 `view.Filter` 实现，若宿主已通过 `CollectionView.Filter` 做搜索筛选，开启分页会清掉宿主过滤条件。

#### 优化方案

1. **修正比较器语义**：
   - 明确空值规则：`a == null && b == null` 返回 `0`；`a == null` 返回 `-1`；`b == null` 返回 `1`；两侧非空且同为 `IComparable` 时安全比较，类型不兼容时回退 `StringComparer.Ordinal.Compare(a.ToString(), b.ToString())`。
2. **缓存属性访问器 + 支持嵌套路径**：
   - 维护静态并发/锁保护缓存 `Dictionary<Tuple<Type, string>, PropertyInfo[]>`（按 `.` 切分路径并逐级解析），单次读取仅做数组遍历 `GetValue`，完全兼容 `net48` / C# 7.3；必要时进一步用 `Delegate.CreateDelegate` 或 `Expression` 编译强类型 getter。
3. **放宽 `ItemsSource` 支持**：
   - 改为遍历 `ItemsSource as IEnumerable`（优先判断 `ICollection` 预分配容量）。
4. **保护宿主过滤条件**：
   - 引入显式 `Predicate<object> RowFilter` 属性（或在保存原 filter 时注意不循环包装），让搜索筛选与分页窗口可叠加生效。

#### 验收标准

- 新增 `SmokeTests` 断言：含 `null` 值的列升序/降序排序稳定不抛异常；嵌套属性 `Group.Name` 排序后分页窗口正确；`Enumerable.Range(...).Select(...)` 非 `IList` 数据源分页生效。
- 10,000 行排序 + 切页耗时在开发机 `< 50ms`（写入基准记录）。

---

### OPT-07：拆分单体巨文件（`Generic.xaml` 与 `SmokeTests`）

#### 现状与根因

- `src/Antd.Wpf.Controls/Themes/Generic.xaml` 已达 **4,441 行 / 285 KB**，包含全部 69 个控件模板与公共资源；历史上已发生两次因大文件范围编辑导致的模板事故（见 `docs/cp2-overlay-audit.md` 与 `.workbuddy/memory/2026-11-30-f.md`）。
- `tests/Antd.Wpf.SmokeTests/Program.cs` 已达 **5,382 行 / 244 KB**，单文件堆积 557 项断言，改动单控件必须整包等待全部 557 项（双 TFM 约 1.5 分钟），且难以定位。

#### 优化方案

1. **`Generic.xaml` 分阶段模块化拆分（100% 路径兼容）**：
   - 新建 `src/Antd.Wpf.Controls/Themes/Shared.xaml`（公共转换器、阴影 Effect、`Antd.FocusVisual`、基础样式）。
   - 按组件域先拆为 5–6 个独立字典（或按高复杂控件独立成文件）：
     - `Themes/Common.xaml`（Button / Input / Icon / Divider / Tag / Badge / Avatar / Empty / Spin / Typography / Layout / Grid / Space）
     - `Themes/Inputs.xaml`（InputNumber / Checkbox / Radio / Switch / Rate / Slider / AutoComplete / Mentions / Form / Upload / Transfer）
     - `Themes/SelectAndPickers.xaml`（Select / Calendar / DatePicker / TimePicker / ColorPicker / TreeSelect / Cascader）
     - `Themes/DataDisplay.xaml`（Table / Tree / Tabs / Collapse / Card / List / Descriptions / Timeline / Steps / Pagination / Menu / Breadcrumb / Anchor / Carousel / Image / QRCode / Statistic / Segmented / Masonry）
     - `Themes/OverlaysAndFeedback.xaml`（Tooltip / Popover / Dropdown / Popconfirm / Alert / Result / Modal / Drawer / Message / Notification / Progress / Skeleton / Tour / FloatButton / Watermark / BorderBeam / Splitter / Affix）
   - `Themes/Generic.xaml` 退化为纯入口清单（`<ResourceDictionary.MergedDictionaries>`），外部 `pack://.../Themes/Generic.xaml` 引用完全不受影响。
   - **安全迁移纪律**：每次只迁出 1 组字典 → 双 TFM 编译 → 全量跑 557 项断言 + 对比启动解析耗时，严禁一次性脚本全局切分。
2. **`SmokeTests` 拆分与局部过滤**：
   - 将 `Program.cs` 拆为入口调度 `Program.cs` + `TestHost.cs`（`Check`/`Pump`/`DoEvents`）+ `Suites/*.cs`（按模块分文件）。
   - 增加 CLI 参数 `--filter <name>`（如 `--filter select`、`--filter overlay`），本地迭代时 3 秒内验证单模块，提交前再跑全量。

#### 验收标准

- `Generic.xaml` 主文件 `< 80` 行，每个子字典 `< 1,000` 行；`SmokeTests` 单文件 `< 800` 行；拆分前后冷启动 XAML 首次加载时间无退化（差值 `< 10%`），所有断言双 TFM 零失败。

---

### OPT-08：版本策略收口与文档体系同步

#### 现状与根因

- `src/Directory.Build.props` 已升至 `2.0.0`，但 git tag 停在 `v1.2.0`，且 `2.0.0` 版本号写入后又继续在 `master` 上以 CP1/CP2 方式追加公开 API。
- `docs/v2-plan.md` 规划了 50 项（含全量 `Value/ValueChanged` API 归一与桌面精灵），与 `docs/release-notes-2.0.0.md` 实际交付范围存在严重口径冲突。
- 文档漂移清单：
  - `README.md:115`（及 `README.en.md`）仍把已实现的 Table 编辑/分页、DatePicker 月视图、Tree 异步加载、高对比度列为“尚未实现”；底部发布记录仍停在 `1.0.0`。
  - `docs/progress.md` 顶部仍标 `2026-11-19`、SmokeTests 计数停在 `264`（实际 557）、能力表中 `Tabs` 重复出现两行（L135 与 L139）、M6 章节仍残留“发布前仍需”旧句。
  - `docs/v2-migration.md` 仍在草稿态，列举的 `Input.Value`/`tools/codemod` 与当前代码实际 API 不一致。

#### 优化方案

建议采取**务实版本分层策略**，消除“一口吃成 50 项”的延期风险：

| 版本线 | 定位与范围 | 说明 |
|---|---|---|
| **`2.0.0`（立即收口发布）** | 底座解耦 + 高频刚需能力：OPT-01~06、OPT-08、SelectCore、Table 编辑/分页、Tree 异步、Tabs 可关闭、Menu 折叠、`ThemeScope` 完整双通道、高对比度、`AntdApp`、`DropdownOverlay` 8/8 | 唯一破坏性变更仅限 `Select` 脱离 `ComboBox`，升级成本可控 |
| **`2.1.0`（工程化与体验）** | OPT-07（`Generic.xaml` 与测试拆分）、OPT-09（性能基准与竞态防护）、OPT-10（CI 强化与 FlaUI 12 路径）、OPT-11（系统主题自动监听）+ 批次 3 精选高频能力（Input addon/多行/字数、Form `INotifyDataErrorInfo`、Slider 双值、Dropdown 子菜单） | 纯增量无破坏性变更 |
| **`2.2.0`（完备度补齐）** | `PickerBase` 与 DatePicker 周/季/年视图、ColorPicker 透明/吸管、Upload `HttpUploader`、List 分页虚拟化、Space.Compact / Badge.Ribbon / Card.Meta / Countdown | 按实际业务反馈动态排序 |
| **`Antd.Wpf.Desktop 1.0`** | 独立 NuGet 包承载 `FloatingPanel` / `DesktopSprite` / `TrayIcon` / 表格导出 / 快捷键总线 | 与核心 UI 控件解耦（见 OPT-12） |
| **`3.0.0`（按需决策）** | 若用户强烈反馈再评估全量 `Value/ValueChanged` API 归一 + `tools/codemod`；否则正式从 v2 规划中移出 | 避免为未验证的命名洁癖引入大面积破坏性迁移 |

同步动作：
- 更新 `README.md`、`README.en.md`、`docs/progress.md`、`docs/v2-plan.md`、`docs/v2-migration.md`、`docs/release-notes-2.0.0.md`。
- `2.0.0` 正式发版前曾临时标为 `2.0.0-rc.1`；现已切换为 `2.0.0`，发版前版本号与文档不得再回退为预发布标识。

#### 验收标准

- 所有核心文档对“已实现 / 尚未实现 / 破坏性变更 / 测试条数”的描述 100% 一致；`tools/docs-gen` 与 `tools/changelog` 输出无未提交漂移。

---

## 4. P2 · 性能基线、质量门禁与长期演进

### OPT-09：性能基准工具与 `Select` 远程搜索竞态防护

1. **新增 `tools/bench`（零第三方依赖计时程序）**：
   - 覆盖 4 项硬指标并输出 Markdown 基线表到 `docs/benchmarks.md`：
     - 冷启动：`Generic.xaml` 首次解析 + 首窗口显示（目标 `< 300ms`）；
     - 主题切换：100 控件页面 Light↔Dark 全量切换（目标 `< 120ms`）；
     - `Table`：1,000 / 10,000 行排序 + 分页切换（目标 1,000 行 `< 15ms`，10,000 行 `< 80ms`）；
     - `Select`：1,000 项本地过滤与下拉展开（目标 `< 50ms`）。
2. **`Select` 远程搜索竞态保护**：
   - 在 `SelectBase` 中维护递增 `int _searchVersion`（或 `CancellationTokenSource`）；触发搜索节流时递增版本号，当外部异步回填结果或回调发生时，忽略过期版本，避免“先发慢请求覆盖后发快请求”。
   - 补齐 `SmokeTests` 异步乱序返回断言（慢请求 120ms vs 快请求 20ms，验证最终视图只保留后者）。

---

### OPT-10：CI 门禁补强与 FlaUI 交互回归扩编

1. **补强 `.github/workflows/ci.yml`**：
   - 新增打包与消费者还原校验步骤：`dotnet pack` 四个库到临时目录，运行 `tools/package-check` 验证依赖链、TFM、强签名与 README 打包均无异常。
   - 固化 `api-baseline --config Release --check`（衔接 OPT-02）。
2. **扩编 `tests/Antd.Wpf.UiTests`（FlaUI 真实点击）**：
   - 在现有 8 条路径基础上新增至少 4 条高价值路径：
     1. 贴底 `Select` / `DatePicker` 展开后点击向上翻转列表项；
     2. `Table` 点击列头排序 + `Pagination` 切页 + 双击编辑单元格；
     3. `Tree` 点击展开触发异步 `LoadChildren` 并选中新节点；
     4. 纯键盘（Tab / 方向键 / Enter / Esc）走完 `Form` + `Modal` + `Dropdown`。
3. **补齐无头 CI 盲区**：评估接入自托管 Windows 桌面 Runner（或发布前强制脚本 `tools/pre-release.ps1` 一键串行跑完 Release 构建 + TokenParity + api-baseline + docs-gen + SmokeTests 双 TFM + FeedbackTests + Integration + UiTests + package-check）。

---

### OPT-11：`SystemTheme` 与 `HighContrastTheme` 自动监听能力

- 为 `SystemTheme` 提供 `WatchAppMode(Action<bool>)`（返回 `IDisposable`，基于 `Microsoft.Win32.SystemEvents.UserPreferenceChanged`，过滤 `UserPreferenceCategory.General` 并防抖重读注册表）。
- 为 `HighContrastTheme` 提供 `EnableAutoSync(Application app)`（监听 `SystemParameters.StaticPropertyChanged` 的 `HighContrast` 属性变化，自动 `Apply` / `Remove` 显式映射表）。
- 均采用**显式调用 + `IDisposable` 释放**模式，避免在库初始化时隐式挂接静态系统事件导致内存泄漏。

---

### OPT-12：图标分包与 `Antd.Wpf.Desktop` 独立包架构

1. **图标分包（延续 `a3d1e29` 接缝）**：
   - 当前 `Icons.g.cs` 达 672 KB（847 个图标），实际 `Antd.Wpf.Controls` 内置仅引用 ~40 个常用图标。
   - 后续可将 `Antd.Wpf.Icons` 拆为最小核心包（内置控件所需图标，`< 40 KB`）+ 全量扩展包 `Antd.Wpf.Icons.Extended`（启动时调 `AntdIcons.RegisterExternal` 注入），减小业务安装体积。
2. **桌面扩展层独立化**：
   - `docs/design-desktop-companion.md` 规划的 `FloatingPanel` / `DesktopSprite` / `TrayIcon` 涉及 Win32 窗口样式（`WS_EX_TOOLWINDOW`、`WS_EX_NOACTIVATE`、`Shell_NotifyIcon`）及杀毒软件敏感行为（置顶、穿透）。
   - 建议独立为 `src/Antd.Wpf.Desktop`（可选依赖 `Antd.Wpf.Theme` / `Controls`），不并入 `Antd.Wpf.Controls`，确保不需要桌面精灵的常规业务系统零额外风险。

---

## 5. 四周可执行实施排期

| 周期 | 目标里程碑 | 包含优化项 | 出口判定（Gate） |
|---|---|---|---|
| **Week 1** | **止血 + CP2 收口** | OPT-01、OPT-02、OPT-03、OPT-04 | 高 DPI 真实坐标测试全绿；CI `api-baseline` 转绿；全方案 0 警告；8/8 下拉控件收口 |
| **Week 2** | **`2.0.0` 正式发布** | OPT-05、OPT-06、OPT-08 | `ThemeScope` C# 状态色双通道打通；Table 空值排序与缓存修复；文档全量对齐；打出 `v2.0.0` 四个 NuGet 包并通过 `package-check` |
| **Week 3** | **工程化减负** | OPT-07 | `Generic.xaml` 按域拆完且冷启动无退化；`SmokeTests` 模块化并支持 `--filter` |
| **Week 4** | **`2.1.0` 质量基线** | OPT-09、OPT-10、OPT-11、OPT-12（评审定稿） | 产出 `docs/benchmarks.md` 量化基线；CI 接入 `package-check`；FlaUI 扩至 12 路径；一键发版验收脚本落地 |

---

## 6. 统一验收清单（DoD）

每一项优化合并到 `master` 前必须同时满足：

1. `dotnet build Antd.Wpf.sln -c Release` 双 TFM（`net48` + `net8.0-windows`）**0 错误、0 警告**；
2. `TokenParity`（net8 + net48）、`SmokeTests`（net8 + net48）、`FeedbackTests`、`Integration --selftest` 全绿；
3. `tools/api-baseline --config Release --check` 通过（若有新增公开 API，需单独评审后接受基线）；
4. `tools/docs-gen` 运行后 `git diff -- docs/` 干净，且手工维护文档（`progress.md` / `cp2-overlay-audit.md` / `README.md`）同步更新；
5. Bug 修复项必须附带**能复现原故障的回归断言**（例如 OPT-01 必须断言面板真实屏幕坐标，而非仅断言 `Popup.Placement` 枚举）。
