# 迁移指南

面向三类读者：从 antd（React）迁过来的团队、从社区 `AntDesign.WPF` 迁过来的项目、以及第一次接入这个库的人。

---

## 0. 先确认它适合你

| 你的情况 | 结论 |
|---|---|
| WPF 项目，需要 antd 的视觉与交互，且要跑 net48 | 适合 |
| 需要 antd 的**全部**能力（Table 树形行、Form 跨字段联动、Select 分组） | 暂不适合，见 `docs/progress.md` 能力边界 |
| 需要 Vue/React 那套受控组件心智 | 需要调整：这里是 WPF 双向绑定 |
| 需要第三方依赖为零 | 适合，本库不引用任何 NuGet 包 |

---

## 1. 从 antd（React）迁过来

### 1.1 组件对照

| antd | Antd.Wpf | 说明 |
|---|---|---|
| `<Button type="primary" />` | `<antd:Button Variant="Primary" />` | `type` → `Variant`（Default/Primary/Dashed/Text/Link） |
| `<Input placeholder />` | `<antd:Input Placeholder />` | 属性首字母大写 |
| `<InputNumber min max />` | `<antd:InputNumber Minimum Maximum />` | 外部赋值也会收敛到区间 |
| `<Select options />` | `<antd:Select ItemsSource />` | WPF 的 ItemsSource，不是 options 数组 |
| `<Form layout="horizontal" labelCol>` | `<antd:Form Layout="Horizontal" LabelWidth="120" />` | 标签列宽是固定像素 |
| `<Table columns />` | `<antd:Table.Columns>` + `DataGridColumn` | 底层是 DataGrid，排序/列宽/虚拟化保留 |
| `<Modal open />` | `<antd:Modal IsOpen />` | 关闭有 200ms 退场动画，`IsOpen` 立即为 false |
| `message.success()` | `Message.Success("...")` | 需要 `Message.Owner = window` |
| `notification.open()` | `Notification.Info(title, body)` | 同上 |

### 1.2 心智差异

| antd | WPF |
|---|---|
| 受控组件（value + onChange） | 依赖属性，默认双向绑定；`{Binding X, Mode=TwoWay}` 可省略 |
| 样式通过 `style`/`className` | 通过依赖属性 + token；不支持 CSS 类名 |
| `ConfigProvider theme={{token}}` | `ThemeManager.Current.Apply(ThemeConfig.Create(seed => ...))` |
| `ConfigProvider locale` | `AntdLocale.UseCulture("zh-CN")` |
| 组件内部动画由 CSS 控制 | `AntdMotion.Enabled`，默认跟随系统"显示动画" |

### 1.3 主题：token 是同一个源头

```csharp
// 只换主色
ThemeManager.Current.UpdateSeed(seed => seed.ColorPrimary = AntdColor.Parse("#00b96b"));

// 深色 + 紧凑
ThemeManager.Current.Apply(ThemeConfig.Create(null, ThemeAlgorithm.Dark | ThemeAlgorithm.Compact));

// 只切明暗，保留紧凑（1.0 修复：旧实现会把 Compact 抹掉）
ThemeManager.Current.ApplyDark();
```

XAML 里统一用 `{DynamicResource Antd.colorPrimary}` 这类 token 名，**不要**写死颜色。

---

## 2. 从社区 `AntDesign.WPF` 迁过来

| 项 | AntDesign.WPF | Antd.Wpf |
|---|---|---|
| 命名空间 | `AntDesign` / `AntDesign.Controls` | `Antd.Wpf.Controls`（程序集 `Antd.Wpf.Controls`） |
| 目标框架 | 仅 net8 | net48 + net8-windows |
| 主题切换 | `Application.Current.SwitchTheme()` | `ThemeManager.Current.Apply/ApplyDark/ToggleDark` |
| 图标 | `{antd:AntdIcon Kind=...}` 几百个枚举 | `AntdIcons.ByName("rocket")` 或 `{x:Static icons:AntdIcons.Rocket}` |
| 依赖 | 引用了若干第三方包 | 零依赖 |

两者可以并存于同一解决方案（命名空间不同），但**不要**同时合并两套 `Generic.xaml`。

---

## 3. 从 0.x 到 1.0

1.0 是第一个公开发布版本，没有对外承诺过 0.x API。1.0 冻结的约定：

- 命名空间 `Antd.Wpf.*` 不再改名；
- 依赖属性名与 antd 的属性名对应（首字母大写）；
- token 名与 antd 的 CSS 变量名对应（`colorPrimary`、`paddingLG`…）；
- `ThemeSnapshot` 一旦发布即不可变。

---

## 4. 常见坑（都是踩过的）

| 现象 | 原因 | 处理 |
|---|---|---|
| 输入框文字上下被裁 | WPF 把 `TextBox.Padding` 复制到内容宿主，边框又吃一次 | 1.0 已修；自定义输入类控件请照抄 `HostHeight` 的做法 |
| 弹窗里控件高度不对 | 弹层在独立 Popup，父级 `FontSize` 不继承 | 在弹层根上显式设置字号或主题资源 |
| 切主题后某些颜色没变 | 用了 `StaticResource` | 换成 `DynamicResource Antd.*` |
| 下拉面板没有阴影 | Select/DatePicker 自带 Popup，尚未加阴影槽 | 已知差异，见 `docs/visual-parity.md` |
| 数据绑定不生效 | 直接 `Value = x` 覆盖了绑定 | 用 `SetCurrentValue` 语义的控件属性，或在 VM 上改 |
| 键盘 Tab 看不到焦点 | 自定义模板关掉了 `FocusVisualStyle` | 1.0 已统一补焦点环；自写模板请引用 `Antd.FocusVisual` |
| 表格行点不动按钮 | `Table.IsReadOnly = true` | 模板列里的按钮仍可点；需要编辑请显式设 `IsReadOnly=false` |

---

## 5. 接入清单

- [ ] 引 `Antd.Wpf.Controls`（会带上 Theme / Tokens / Icons）
- [ ] `App.xaml` 合并 `Themes/Framework.xaml`
- [ ] 启动时 `ThemeManager.Current.Attach(Application.Current.Resources)` + `Apply(...)`
- [ ] 需要中文：`AntdLocale.UseCulture("zh-CN")`
- [ ] 需要减动效：`AntdMotion.UseSystemDefault()`（默认行为）
- [ ] 检查 `docs/progress.md` 的能力边界是否覆盖你的场景
- [ ] 跑一遍 `tests/Antd.Wpf.SmokeTests`（或对照自己的 UI 走查）

## 1.2.x → 2.0.0

### Select 换成自有基类

```csharp
// 1.2.x
var item = ((ComboBox)select).SelectionBoxItem;
select.Items.Filter = o => o.ToString().Contains("a");

// 2.0
var item = select.DisplayItem;
select.Items.SetFilter(o => o.ToString().Contains("a"));
var visible = select.VisibleCount;   // Items.Count 是源条数
```

下拉的项容器样式从 `ComboBoxItem` 改为 `ListBoxItem`（`Antd.Select.ListItem`）。

### Table 分页

`PageSize > 0` 时页脚需宿主自备：`<antd:Pagination Total="{Binding TotalCount}" Current="{Binding PageIndex, Mode=TwoWay}" ... />`。
分页现在跟随排序，且 `PageIndex` 越界会自动夹回。

### 新增可选能力（无需迁移）

`DatePicker.Mode="Month"`、`Tree.LoadChildren`、`TabsItem.Closable`、`Menu.Collapsed`、
`Pagination.ShowSizeChanger/ShowQuickJumper`、`ThemeScope`、`HighContrastTheme`、`AntdApp`。

完整说明见 `docs/release-notes-2.0.0.md`。
## 附：Select 逐 API 对照表

| 1.2.x | 2.0 | 备注 |
|---|---|---|
| `select.SelectionBoxItem` | `select.DisplayItem` | 只读，选中变化时更新；多选时为 null |
| `select.SelectionBoxItemTemplate` | `select.DisplayTemplate` | |
| `select.Items.Filter = p` | `select.Items.SetFilter(p)` | 过滤作用在视图上 |
| `select.Items.Count`（期望过滤后变小） | `select.VisibleCount` | `Items.Count` 始终是源条数 |
| `select.ItemsPanel` | — | 下拉由内部 `ListBox` 渲染，面板不可替换 |
| `(ComboBox)select` | — | 不再继承 `ComboBox`，请直接使用 `Select` |
| `ItemContainerStyle` 目标 `ComboBoxItem` | 目标 `ListBoxItem`（`Antd.Select.ListItem`） | 否则运行时抛异常 |
| `select.IsDropDownOpen` | 同名保留 | 语义不变 |
| `select.SelectedItem` / `SelectedIndex` | 同名保留 | `SelectedIndex` 现在按可见项解析 |
| `select.SelectedValue` / `SelectedValuePath` | 同名保留 | |
| `select.TextSearch.TextPath` | `select.DisplayMemberPath` | |

### Table 分页对照

| 1.2.x | 2.0 |
|---|---|
| 无分页 | `PageSize` / `PageIndex` / `PageCount` / `TotalCount`，配 `Pagination` 使用 |
| 排序后页码与内容错位 | 已修复：分页窗口按排序结果计算 |
| 删除行后表格空白 | 已修复：`PageIndex` 越界自动夹回 |