# CP2 · A3 浮层收敛：现状审计

> 目的：在动 `Generic.xaml` 之前先列清单。此前两次模板事故都是"范围替换没有边界"，这张表就是边界。

## 1. 已经走 OverlayBase 的控件（4 个）

`Tooltip` / `Popover` / `Dropdown` / `Popconfirm` 继承 `OverlayBase : ContentControl`，
共享 `Placement`、`IsOpen`、阴影留白（`ShadowGutter`）、悬停/点击开合。

它们模板里的 `<Popup>` 就是 `OverlayBase` 的实现细节，**不需要改**。

## 2. 手写 `<Popup>` 的 17 处

| 行号 | 控件 | 归类 | 锚定方式 | 关闭方式 |
|---|---|---|---|---|
| 1295 | Select | A 下拉族 | PopupAnchor（自身） | IsDropDownOpen |
| 1505 | AutoComplete | A | PopupAnchor | IsDropDownOpen |
| 1748 | DatePicker | A | PopupAnchor | IsDropDownOpen |
| 2160 | TimePicker | A | PopupAnchor | IsDropDownOpen |
| 2271 | Mentions | A | PopupAnchor | IsDropDownOpen |
| 2646 | ColorPicker | A | PopupAnchor | IsDropDownOpen |
| 2935 | TreeSelect | A | PopupAnchor | IsDropDownOpen |
| 3027 | Cascader | A | PopupAnchor | IsDropDownOpen |
| 3383 | Tooltip | B（已走基类） | — | 悬停 |
| 3423 | Popover | B | — | 点击/悬停 |
| 3495 | Dropdown | B | — | 点击 |
| 4702 | Popconfirm | B | — | 点击 |
| 4047 | Image 预览 | B | 自身 | 点击遮罩 |
| 4159 | Anchor | B | 自身 | 点击 |
| 4317 | Tour | B | 目标元素 | 显式关闭 |
| 4527 | Modal | C 全屏层 | **Window** | 遮罩/按钮 |
| 4614 | Drawer | C 全屏层 | **Window** | 遮罩/按钮 |

## 3. 三档处理策略

### A 档：8 个下拉族 —— 收敛收益最大

共同点：`PopupAnchor` 锚自身、`IsDropDownOpen` 驱动、`MaxDropDownHeight` 限高、`StaysOpen=False`。

**抽 `DropdownOverlay` 静态辅助**（不是新控件）：

```csharp
DropdownOverlay.Attach(popup, ownerElement, maxHeightProvider);
DropdownOverlay.SyncPlacement(popup, AntdPlacement.BottomLeft);   // 贴边翻转
```

收益：贴边翻转、限高、阴影留白三处逻辑目前 8 份复制，收敛后只剩 1 份。
风险：**每个控件的模板都要改**，必须逐个改 + 逐个跑断言，不能批量替换。

### B 档：5 个浮层内容 —— 只做一致性，不做重写

Image/Anchor/Tour 的语义各不相同（预览遮罩 / 锚点跳转 / 引导聚光），
硬统一会引入过度抽象。只统一阴影与进出场。

### C 档：Modal / Drawer —— 明确不并入

它们锚定 **Window** 而非元素，尺寸取 `Window.Content.ActualSize`，
且承担焦点陷阱与滚动锁定。与下拉族共用一套只会互相污染。

## 4. 执行顺序（A 档）
进度：DropdownOverlay ✅ · Select ✅ · DatePicker ✅ · TimePicker ✅ · ColorPicker ✅ · AutoComplete ✅ · Mentions ✅ · TreeSelect ✅ · Cascader ✅ —— A 档 8/8 收口（OPT-04 完成）

```
1. DropdownOverlay（纯辅助，无模板改动）  → 断言：挂载后 Popup 的限高/偏移正确
2. Select 迁移（已完成自有 ListBox，最熟）→ 断言全绿再继续
3. DatePicker → TimePicker → ColorPicker
4. AutoComplete → Mentions → TreeSelect → Cascader
5. 每迁移一个，跑 547 条断言 + 截图对比
```

## 5. 停止条件

任何一个控件迁移后断言不全绿，**立刻回退该控件**，不带着红灯继续下一个。
