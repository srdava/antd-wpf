# v2.0 迁移指南（草稿）

> 状态：骨架，随批次推进逐步填写。每条破坏性变更都必须有「旧 → 新」对照与自动化迁移手段。

## 0. 先看结论

| 问题 | 答案 |
|---|---|
| 1.x 能继续用吗 | 能，1.x 分支继续维护 6 个月，只修缺陷不加能力 |
| 必须改代码吗 | 只有用了命名不统一的 API 才需要改；`[Obsolete]` 兼容层会保留一整个大版本 |
| 有自动迁移吗 | 有，`tools/codemod` 按规则批量替换（批次 2 交付） |
| 主题配置会变吗 | 会，`ThemeManager` 保留，新增 `ThemeScope` 做子树覆盖 |

## 1. 属性与事件归一（批次 2）

目标语义：**输入类控件统一 `Value` + `ValueChanged`**。

| 控件 | 1.x | 2.0 | 自动化 |
|---|---|---|---|
| Input | `Text` | `Value`（`Text` 保留 `[Obsolete]`） | codemod |
| InputNumber | `Value` | 不变 | — |
| Select | `SelectedItem` / `SelectedItems` | `Value`（多选为 `Values`） | codemod |
| DatePicker | `SelectedDate` / `RangeStart` `RangeEnd` | `Value`（区间为 `RangeValue`） | codemod |
| TimePicker | `SelectedTime` | `Value` | codemod |
| Slider | `Value` | 不变 | — |

事件：

| 1.x | 2.0 |
|---|---|
| `SelectedDateChanged` / `SelectionChanged` / `SearchTextChanged` | `ValueChanged` |
| `Ok` + `Canceled` + `Closed` | `Opened` / `Closed` / `Confirmed` / `Canceled`（语义收敛） |

## 2. 基类变更（批次 1）

| 控件 | 1.x 基类 | 2.0 基类 | 影响 |
|---|---|---|---|
| Select | `ComboBox` | `SelectBase : Control` | 依赖 `ComboBox` 特有成员（`Text`、`IsEditable`）的代码会断 |
| DatePicker / TimePicker / Cascader | 各自 `Control` | `PickerBase` | 公开 API 不变，内部结构变化 |
| Tooltip / Popover / Dropdown / Popconfirm | `OverlayBase` | 不变，内部收敛 | 公开 API 不变 |

## 3. 样式拆分（批次 2）

`Themes/Generic.xaml` 拆为每控件一个字典，主字典只做 `MergedDictionaries`。

- 影响：直接引用 `pack://.../Themes/Generic.xaml` 的项目**不受影响**（路径不变）
- 影响：通过 `x:Key` 引用内部样式（以 `Antd.` 开头的资源键）属于未公开契约，可能变动

## 4. 桌面组件（批次 4）

新命名空间 `Antd.Wpf.Controls.Desktop`，与 antd 组件体系分开：

- `FloatingPanel` / `DesktopSprite` / `TrayIcon` / `AntdDesktopOptions`
- 默认 `AllowAlwaysOnTop = true`，企业环境可整体关闭
- 不含第三人称素材，示例使用几何占位图

## 5. 已废弃清单

| API | 废弃版本 | 移除版本 | 替代 |
|---|---|---|---|
| `Input.Text` | 2.0 | 3.0 | `Value` |
| `Select.SelectedItem` | 2.0 | 3.0 | `Value` |
| `DatePicker.SelectedDate` | 2.0 | 3.0 | `Value` |
| `Modal.Ok`（`ModalButtonEventArgs`） | 2.0 | 3.0 | `Confirmed` |

## 6. 逐版本注意事项

_（批次 1–5 推进时补充：每批发布后在对应 preview 版本下记录新增与变更。）_
