# Antd.Wpf 2.0.0

> 状态：`2.0.0` 正式版（2026-12-16）。2.0 的破坏性变更真实存在（`Select` 脱离 `ComboBox`），但 `docs/v2-plan.md` 全量规划尚未完成；本版按 `docs/optimization-plan.md` 的 2.0 范围收口（底座解耦 + 高频需求 + 健壮性），剩余 v2 规划顺延到后续版本。


2.0 的主题是**把关键控件从 WPF 内置控件上解耦**，代价是少量破坏性变更。

## 破坏性变更

### 1. `Select` 不再继承 `ComboBox`

`SelectBase` 现在继承 `SelectCore : Control`。影响面：

| 之前可以写 | 现在 |
|---|---|
| `(ComboBox)select` | 不可用，请直接用 `Select` |
| `select.SelectionBoxItem` | 改用 `select.DisplayItem` |
| `select.ItemsPanel` | 不可用；下拉由内部 `ListBox` 渲染 |
| `select.Items.Filter` | 改用 `select.Items.SetFilter(predicate)` |
| `select.Items.Count`（过滤后期望变少） | `Items.Count` 永远是源条数，可见条数用 `select.VisibleCount` |
| `ItemContainerStyle` 目标类型 `ComboBoxItem` | 下拉列表用 `Antd.Select.ListItem`（`ListBoxItem`） |

**不变**：`SelectedItem` / `SelectedIndex` / `SelectedValue` 用法、`Items.Add`、`IsDropDownOpen`、`DisplayMemberPath`、`ItemTemplate` 全部保留同名 API。

`SelectedIndex` 现在按**当前可见项**解析（与 ComboBox 在过滤状态下的行为一致）。

### 2. `Table` 分页语义

`PageSize > 0` 时通过视图过滤器切页，并且：

- 分页**跟随排序**（2.0 修复：此前排序后页码与内容错位）；
- 源集合变少时 `PageIndex` 会自动夹回有效范围；
- `Table` 不渲染页脚，请用 `Pagination` 双向绑定 `PageIndex`。

### 3. `DatePicker.Mode` 新增 `Month`

新增能力，但注意：月模式下 `SelectedDate` 落在当月 **1 号**。

## 新增能力

| 组件 / 模块 | 内容 |
|---|---|
| `Select` | 自有选中模型、自有键盘导航（↑↓/Home/End/Enter/Esc/首字母）、`ExpandCollapse` 无障碍模式 |
| `Table` | `IsEditable` + `CellEditCommitted`、`PageSize` / `PageIndex`、`PageCount` / `TotalCount` |
| `Tree` | 异步加载：`LoadChildren` + `HasUnloadedChildren`，占位节点保持展开器可见 |
| `Tabs` | 可关闭：`Closable`、`TabClosing`（可取消）、`TabClosed` |
| `Pagination` | `ShowSizeChanger`、`ShowQuickJumper` |
| `Menu` | 折叠态：`Collapsed` + `MenuNode.Icon`，收起为 64px 图标栏 |
| `ThemeScope` | 子树主题：`Mode="Dark"` / `"Light"` / `"System"` |
| `SystemTheme` | 读取 Windows 应用深浅色 |
| `HighContrastTheme` | token → 系统色显式映射，`Apply(Application)` 并入资源 |
| `AntdApp` | 提示落点上下文：`Owner` / `Use(window)`，解析顺序为 显式 → 激活窗口 → MainWindow |
| 键盘与无障碍 | Dropdown 可 Tab 聚焦、Enter/空格打开、方向键高亮、Enter 选中、Esc 关闭；Modal 关闭后焦点回到触发元素；FormItem 不再占用 Tab 位 |

## 已知限制（请在选型时确认）

1. **ThemeScope 已打通双通道**：XAML 的 `{DynamicResource Antd.*}` 与控件 C# 状态色（`ThemeScope.ResolveSnapshot(this)`）共用同一份作用域快照，子作用域可嵌套。
2. **高对比度与系统深浅色自动同步需显式启用**：`HighContrastTheme.EnableAutoSync(Application)` 与 `SystemTheme.WatchAppMode(Action<bool>)` 均返回 `IDisposable`，宿主退出时需 `Dispose()`；库不会隐式挂接静态系统事件。
3. **Table 分页是过滤而非按页取数**：十万行以上建议由宿主分页查询后赋值 `ItemsSource`。
4. **Table 排序比较器**已缓存属性访问链并预取排序键（10,000 行排序+切页约 16–25 ms（本机 22.3 ms））；仍非零分配。
5. **DatePicker 仅支持日 / 月**，周 / 季 / 年视图未实现。
6. **Select 远程搜索竞态**：提供 `SearchVersion` + `TryApplyRemoteResults(version, items)`，宿主异步回填结果时据此丢弃过期响应（未使用该 API 的宿主不受保护）。

## 验证基线

```
SmokeTests     599 断言 · net48 + net8 双通过
FeedbackTests   76 断言
UiTests         45 项真实交互（点击 / 双击 / 键盘）
TokenParity    536 token × 8 组配置逐值相等
```
