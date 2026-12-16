# v2.0 迁移指南

> 状态：与 `2.0.0-rc.1` 实际交付对齐（2026-12-16）。2.0 的破坏性变更**仅限 Select 脱离 ComboBox**（以及少量已文档化的语义差异）。原计划里的 `Value`/`ValueChanged` 全局改名**不在 2.0 范围内**，顺延到 3.0 评估，因此没有 `tools/codemod` 迁移脚本。

## 必须改的

### 1. Select 不再继承 ComboBox

| 1.x | 2.0 |
|---|---|
| `select.SelectionBoxItem` | `select.DisplayItem` |
| `select.Items.Filter = p` | `select.Items.SetFilter(p)` |
| `select.Items.Count`（过滤后） | `select.VisibleCount`（`Items.Count` 始终是源条数） |
| `select.ItemsPanel` | 不可用（下拉由内部 ListBox 渲染） |
| `(ComboBox)select` | 直接用 `Select`（`SelectBase : SelectCore : Control`） |
| `ItemContainerStyle` 目标 `ComboBoxItem` | 目标 `ListBoxItem`（`Antd.Select.ListItem`） |

不变的 API：`SelectedItem` / `SelectedIndex` / `SelectedValue` / `IsDropDownOpen` / `Items.Add` / `ItemTemplate` / `DisplayMemberPath`。

详见 `docs/migration.md` 的逐 API 对照表。

### 2. Table 分页语义

`PageSize`/`PageIndex` 分页改为按**排序结果**切窗口，且 `PageIndex` 超出范围会自动夹回；`RowFilter` 与分页可叠加。宿主自定义 `CollectionView.Filter` 的代码应改用 `RowFilter`。

### 3. 主题作用域

`ThemeScope` 现在同时发布可继承的快照：C# 状态色请用 `ThemeScope.ResolveSnapshot(this)` 而非 `ThemeManager.Current.Snapshot`。旧的全局读取仍可工作，但不会跟随子树作用域。

## 未发生的变化

- 输入类控件的属性名（`Text` / `Value` / `SelectedDate` …）**未改名**（原计划批次 0 的 A4 未执行）。
- 桌面组件（FloatingPanel / DesktopSprite / TrayIcon）**不在 2.0**，规划为独立包 `Antd.Wpf.Desktop`。