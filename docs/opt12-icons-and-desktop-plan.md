# OPT-12 · 图标分包评估与桌面扩展包规划

> 状态：评估与设计定稿（2026-12-16）。两项均为规划，不进入 2.0.0-rc.1；代码侧只保留接缝。

## 1. 图标分包（`Antd.Wpf.Icons`）

### 现状数据（Release 构建）

| 项 | 数值 |
|---|---|
| `Antd.Wpf.Icons.dll` | 1145 KB（net48 与 net8 相同） |
| 图标数量 | 847（outlined / filled / twotone） |
| 单个图标平均 | ≈ 1.35 KB（SVG path 字符串常量） |
| `Antd.Wpf.Controls` 直接引用的静态图标属性 | 9 个（CheckCircle、Close、CloseCircle、ExclamationCircle、Inbox、InfoCircle、Loading、QuestionCircle、Warning） |
| 其它共享 | `Antd.Wpf.Controls` 通过 `ProjectReference` 硬依赖 Icons，所以**所有消费者都已付出 1.1 MB**，目前不存在"按需省体积" |

### 评估

- **不并入 Controls**：合并会把 1.1 MB 静态数据焊进控件包，每次控件发版都会重发、重签名图标数据（图标一年改几次、控件一周改几次），且以后无法拆分。当前体积 387 KB + 1145 KB ≈ 1.5 MB 的单个程序集会拉长 R2R/NGen 编译。
- **值得做的是"可去掉"**：拆为 最小核心包 + 扩展包，让不用图标的宿主能在发布裁剪中省掉 1 MB。
- 代码已经具备接缝（`a3d1e29`）：

```csharp
// 核心包（极简）
AntdIcons.ByName("check-circle");            // 命中内置
AntdIcons.ByName("rocket");                  // 未命中 → 尝试扩展包
AntdIcons.RegisterExternal("rocket", path);  // 扩展包注入
```

`Get()` 在核心字典查不到时会通过 `Type.GetType("Antd.Wpf.Icons.Extended.IconPack, Antd.Wpf.Icons.Extended")`
反射一次后调用 `IconPack.EnsureRegistered()`，无扩展包时返回 null（不抛异常）。

### 建议方案（2.1 候选）

```
Antd.Wpf.Icons          ≈ 40 KB   内置控件真正用到的 9 个 + 常用 30 个（白名单由 gen-icons.js 输出）
Antd.Wpf.Icons.Extended ≈ 1.1 MB  其余全部，静态构造时调用 AntdIcons.RegisterExternal
Antd.Wpf.Controls       只引用 Antd.Wpf.Icons（不引用 Extended）
```

- `tools/icon-gen/gen-icons.js` 增加 `CORE_NAMES` 白名单，生成两份 `Icons*.g.cs`。
- 迁移策略：Extended 包先发布为同版本号（2.x），Controls 包 README 注明 `dotnet add Antd.Wpf.Icons.Extended`；没有扩展包时图标为 null（不抛异常）。
- 风险：生成器改动需重跑 847 个图标的校验断言（现有 `CheckIcons` 检查数量≥800，拆分后 Extended 未安装时该断言需改为分档）。

## 2. `Antd.Wpf.Desktop` 独立包

### 为什么必须独立

`docs/design-desktop-companion.md` 规划的 `FloatingPanel` / `DesktopSprite` / `TrayIcon` 涉及：

- Win32 窗口样式：`WS_EX_TOOLWINDOW`、`WS_EX_NOACTIVATE`、`WS_EX_TRANSPARENT`（点击穿透）
- 托盘：`Shell_NotifyIcon`、`WM_TASKBARCREATED`
- 置顶（`HWND_TOPMOST`）、多屏坐标还原

这些属于**桌面挂件/托盘**能力，不是 antd 控件；并且：

1. 杀毒软件对企业软件里的"置顶 + 全局钩子 + 托盘"更敏感，混入核心 UI 库会扩大审计范围；
2. 依赖 Win32 P/Invoke 的 API 只对 Windows 有意义，核心库已有 `net48`+`net8-windows` 双 TFM 负担；
3. 不做桌面挂件的业务系统不应为此付出任何风险。

### 包结构

```
src/Antd.Wpf.Desktop            ← 新独立 NuGet 包（Antd.Wpf.Desktop）
  引用：Antd.Wpf.Tokens（netstandard2.0）、Antd.Wpf.Theme
  不引用 Antd.Wpf.Controls（避免循环依赖；图标可选用）
公开：
  AntdDesktopOptions            全局开关（AllowAlwaysOnTop 等）
  FloatingPanel                置顶 / 拖动 / 贴边 / 折叠 / 位置记忆
  DesktopSprite                 + BubbleWindow + 状态机（点击/双击/右键）
  TrayIcon                      托盘图标 + 菜单
```

- 目标框架：`net48;net8.0-windows`（与核心一致）。
- 零第三方依赖；P/Invoke 只在 `Internal/Win32/` 内。
- 所有 API 显式 opt-in：没有隐式全局钩子，托盘/置顶只在宿主实例化对象后生效。
- 测试：FlaUI 真实点击（拖拽后落点、托盘菜单退出）放在 `tests/Antd.Wpf.UiTests` 的新 class 里；无桌面 CI 跳过。
- 版本策略：与核心包不同版本号线，`1.0` 起步。

### 里程碑（建议）

| 阶段 | 内容 | 出口 |
|---|---|---|
| D0 | 选项 + 空壳包 + P/Invoke 工具层（窗口样式/屏幕/DPI） | 打包可装，`package-check` 通过 |
| D1 | `FloatingPanel`（置顶/拖动/贴边/折叠/多屏位置记忆） | FlaUI 拖拽断言 |
| D2 | `TrayIcon` + `DesktopSprite` | 托盘菜单/右键气泡断言 |
| D3 | 文档站章节 + 独立发布说明 | 文档同步门禁通过 |

### 结论

2.0.0-rc.1 **不包含**这两项；2.x 版本按业务优先级排期。设计以本文为准，代码接缝（`RegisterExternal`）已就位。
