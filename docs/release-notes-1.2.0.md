# Antd.Wpf 1.2.0

补齐 1.x 的交互能力缺口，并首次引入**真实点击**自动化。全部为新增 API，无破坏性变更。

## 弹层

- **统一阴影与定位**：`DatePicker` / `TimePicker` / `Cascader` / `Mentions` / `TreeSelect` 的弹层现在都带
  16px 阴影与 4px 间距，并且**边缘与字段对齐**。
  实现抽成 `PopupShadow`：开层后实测偏差、折算进 `Popup` 偏移、最多 3 轮收敛——因为阴影边界每帧重算，
  补偿量不是线性的，猜不出来。

## 表单

- **`FormItem.ContextValidator`**：跨字段规则，签名 `(content, context) => string`，
  `context` 取自 `Form.ValidationContext`。确认密码、结束时间晚于开始时间这类规则可以直接写。
- **`Input.IsMultiline`**：多行输入，自动开启回车换行、自动换行、`MinLines=3`，高度不再被 30px 卡死。

## 日期

- **`DatePicker.MinDate` / `MaxDate`**：与 `DisabledDate` **组合**成同一条规则（不是互相覆盖）。
- **`DatePicker.ShowShortcuts`**：弹层左侧出现「今天 / 近 7 天 / 近 30 天」，区间模式下三项都有，
  点击即设值并收起。

## 选择

- **`Select.GroupMemberPath`**：按属性分组下拉选项（antd 的 OptGroup），分组头使用 token 次级色；
  搜索、多选、选中在分组状态下都正常。

## 反馈

- **`Modal.ConfirmAsync(title, content, Func<Task> onOk)`**：确认按钮进入加载态，任务完成才关闭；
  任务失败保持打开。
- **`Popconfirm.ConfirmAction`** + 只读 `IsConfirming`：同样的语义，确认中不关闭。
- **`Message.Show(key, content, …)`**：同 key 复用同一行、改写文案并重置倒计时（“上传中 0% → 60%”）。
- **Toast hover 暂停**：鼠标移入停止倒计时，移出继续。

## 测试

| 套件 | 数量 | 说明 |
|---|---|---|
| SmokeTests（net48 / net8） | **430 / 430** | 结构、布局、几何、状态 |
| FeedbackTests | 76 | 反馈层 |
| **UiTests（新增）** | 8 | FlaUI 真实鼠标点击 |

UiTests 是本版最重要的基础设施：它启动宿主 exe、把窗口前置（`SetForegroundWindow` + 轮询前台句柄）、
再发真实点击。**1.1.0 的「Select 点不开」就是这类断言该抓到的**，此前三个套件全绿却漏了三年。

> 注意：UI 自动化依赖前台焦点，连续跑多个 UI 套件时可能被抢焦点，建议单独运行。

## 升级

```bash
dotnet add package Antd.Wpf.Controls --version 1.2.0
```

## 仍未实现

Table 可编辑单元格与分页器、DatePicker 周/月/季/年视图、Select 远程分页、Tree 异步加载、RTL、
Windows 高对比度、twotone 双色。详见 `docs/progress.md`。
