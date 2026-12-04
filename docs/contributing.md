# 贡献指南

这份文档只写"踩过的坑"和硬规则，不重复通用 WPF 教程。

## 1. 技术基线（改动前必读）

| 约束 | 原因 |
|---|---|
| TFM：`Tokens` = `netstandard2.0`；`Theme`/`Icons`/`Controls` = `net48;net8.0-windows` | net48 是差异化优势，不能丢 |
| 语言版本统一 **C# 7.3** | net48 的上限；禁 `record`、`init`、可空引用、文件作用域命名空间 |
| 零第三方依赖 | 除 `Microsoft.NET.Test.Sdk` 类工具，运行时不引任何包 |

## 2. 颜色与尺寸只能来自 token

```xml
<Setter Property="Foreground" Value="{DynamicResource Antd.colorText}" />   <!-- 对 -->
<Setter Property="Foreground" Value="#333333" />                             <!-- 错 -->
```

- XAML 用 `{DynamicResource Antd.*}`，`StaticResource` 不跟随主题切换
- 代码里用 `ThemeManager.Current.Snapshot.Brush("colorText")`（冻结缓存，别每次 new Brush）
- 控件状态色在 C# 计算后解析成 token 名，**不写多状态触发器**

## 3. 跨控件状态：观察属性，不订阅事件

```csharp
using (DpObserver.Observe(select, Select.IsDropDownOpenProperty, OnOpenChanged)) { ... }
```

**为什么**：这个库有三次缺陷都源于听事件——

- `ComboBox.DropDownClosed` 在代码关闭时不触发
- `Calendar.SelectedDateChanged` 只在用户点击时触发
- `TextBox.TextChanged` 早于绑定更新

统一改用 `Internal/DpObserver`，它包了 `DependencyPropertyDescriptor`，并且**必须 Dispose**。

## 4. 四舍五入

所有 JS 公式的取整用 `AntdMath.RoundJs`（`Math.Floor(x + 0.5)`）。C# 的 `Math.Round` 是银行家舍入，会差一档，token 对拍会红。

## 5. 弹层

- 下拉类（Select/DatePicker/Tooltip/Popover/Dropdown/Popconfirm）：模板内 `Popup` + `PopupAnchor` + `Internal/PopupShadow`
- 全屏对话框（Modal/Drawer）：`Popup` 锚定到所属 `Window`，`Placement=Relative`，尺寸取 `Window.Content.ActualSize`
- **自定义弹层别忘了 `PART_Toggle` 之类的可点区域**：`ComboBox` 的下拉是靠模板里的 `ToggleButton` 触发的，删掉就点不开（1.0.0 的真实缺陷）

## 6. 模板陷阱

| 陷阱 | 现象 | 处理 |
|---|---|---|
| 模板子元素写本地 `Visibility` | 触发器压不动 | 用 `TemplateBinding` 或触发器 |
| `DataTrigger` 绑 `TemplatedParent` 的 bool | 不可靠 | 改用 `<Trigger Property="X" Value="False">` |
| `Setter.Value` 里写 `TemplateBinding` | 不支持 | 尺寸/对齐写代码 |
| 分组下拉 + `VirtualizingStackPanel` | 组头不生成 | 视觉树断言用 `GroupItem` 计数 |

## 7. 测试要求（DoD）

每项改动必须满足：

1. 双 TFM 编译，无新警告
2. 至少 3 条断言，其中 1 条覆盖失败路径
3. 交互相关（点击/拖拽/键盘）要有 **UiTests** 真实输入断言
4. `docs/progress.md` 对应行更新
5. 手册的参数表由 `tools/docs-gen` 重生成，不手写
6. 公开 API 变化后重跑 `tools/api-baseline`，删除或改签名会让 CI 红

## 8. 提交信息

`feat(scope): 说明` / `fix(scope): 说明` / `test(scope): …` / `docs: …`。
`tools/changelog` 依赖这些前缀分组，写错会归到「其它」。

## 9. 常用命令

```bash
dotnet build Antd.Wpf.sln
dotnet run --project tests/Antd.Wpf.SmokeTests    -f net8.0-windows -- --shot artifacts
dotnet run --project tests/Antd.Wpf.FeedbackTests -f net8.0-windows
dotnet run --project tests/Antd.Wpf.UiTests        # FlaUI 真实点击，需交互桌面
dotnet run --project tools/docs-gen                # 文档站 + 中英手册
dotnet run --project tools/api-baseline -- --check # 公开 API 基线
dotnet run --project tools/changelog               # 更新 CHANGELOG.md
```

## 跨控件只观察属性，不订阅事件

需要"跟着另一个控件的某个状态变"时，用 `DpObserver.Watch`，不要订阅子控件的 `Changed` 事件。

```csharp
// 好：属性变化，模板换了也还在
var watch = DpObserver.Watch(child, RangeBase.ValueProperty, UpdateThumb);

// 差：事件订阅会随模板替换失效，还容易漏 unsubscribe
child.ValueChanged += OnValueChanged;
```

原因有两条：事件订阅绑定在具体实例上，模板重建后会指向已丢弃的元素；而属性观察在值变化时触发，
与视觉树无关。`DpObserver.Dispose()` 一定要调，通常在 `OnApplyTemplate` 开头释放上一次的订阅。

适用于：宿主与模板子元素之间、控件与其数据对象之间。控件内部的自身状态变化仍用 `UpdateVisualState()`。