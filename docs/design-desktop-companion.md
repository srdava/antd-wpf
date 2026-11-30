# 桌面扩展组件设计：精灵（DesktopSprite）与悬浮窗（FloatingPanel）

> 状态：设计稿 v0.1（2026-11-30）· 未实现
> 归属：`Antd.Wpf.Controls.Desktop` 命名空间，**不属于 antd 组件体系**（antd 是 Web 组件库，没有桌面窗口概念）

## 1. 为什么要做

antd 覆盖的是"窗口内部的界面"。桌面端还有一类界面是**窗口本身**：悬浮在桌面上的助手、常驻的小工具条、跟随鼠标的提示气泡。这部分在 Web 端没有对应物，但在 WPF 里有明确需求：

| 场景 | 形态 | 典型诉求 |
|---|---|---|
| 桌面助手 / 看板 | 一个不规则的透明角色，坐在桌面角落 | 点击有反应、能拖动、说话时冒气泡、不抢焦点 |
| 常驻小工具 | 悬浮窗（时钟、下载进度、快捷操作条） | 置顶、贴边、折叠、记住位置 |
| 监控大屏的浮层 | 半透明 HUD | 可穿透点击、跟随主窗口 |

这三类现在每个项目都要重写一遍窗口逻辑，而且**坑高度重复**（透明窗口性能、置顶抢焦点、多屏还原位置）。抽成组件是这个库最自然的扩展方向。

## 2. 组件清单

| 组件 | 类型 | 作用 | 阶段 |
|---|---|---|---|
| `FloatingPanel` | `Window` 派生 | 通用悬浮窗：置顶、拖动、贴边、折叠、位置记忆 | P0 |
| `DesktopSprite` | `Window` 派生 | 精灵：透明无边框、拖拽、点击/双击/右键、状态机 | P1 |
| `BubbleWindow` | 内部 `Window` | 精灵气泡，跟随精灵、自动翻转到上方/下方 | P1 |
| `SpriteState` | 枚举 | `Idle / Walk / Talk / Sleep / Drag` | P1 |
| `TrayIcon` | P/Invoke 封装 | 托盘图标 + 菜单（退出入口，避免用户关不掉精灵） | P2 |
| `AntdDesktopOptions` | 静态配置 | 全局开关：允许置顶、允许穿透、默认动画帧率 | P0 |

**明确不做**：Lottie/AE 动画解析（引入第三方依赖，破坏零依赖定位）、跨平台、语音/对话能力（属于业务，不是组件）。

## 3. 关键 WPF 约束与对策

这几条决定了实现方式，先定死再写代码：

| 约束 | 影响 | 对策 |
|---|---|---|
| `AllowsTransparency=True` 会把窗口变成分层窗口（软件渲染） | 内容重、动画多时 CPU 高 | **只有精灵用它**（图形简单）；悬浮窗用 `WindowChrome` + Win11 圆角 |
| `Topmost` 窗口获得焦点时会抢走输入焦点 | 打字被打断 | `ShowActivated=False` + `WS_EX_NOACTIVATE` |
| 需要"看得见但点不到"（穿透） | 遮住别人又不想挡操作 | `WS_EX_TRANSPARENT \| WS_EX_LAYERED`，运行时切换 |
| 多显示器 + 不同 DPI | 位置还原后跑到屏幕外、尺寸错乱 | 存 **DIP + 显示器设备名**，还原时按当前 DPI 重算并 clamp 到工作区 |
| 用户关不掉精灵（没有标题栏） | 变成"流氓软件" | P0 就提供托盘菜单与快捷键；`Escape` 隐藏 |
| Win11 圆角/阴影 | 视觉突兀 | `DwmSetWindowAttribute(DWMWA_WINDOW_CORNER_PREFERENCE)`，失败则回退自绘 |

## 4. API 草案

### 4.1 FloatingPanel（P0）

```xml
<antd:FloatingPanel Title="下载进度"
                    IsPinned="True"
                    SnapToEdge="True"
                    RememberPosition="True"
                    Width="280" Height="120">
    <antd:Progress Percent="{Binding Percent}" />
</antd:FloatingPanel>
```

```csharp
var panel = new FloatingPanel { IsPinned = true, SnapToEdge = true };
panel.ShowNear(ScreenAnchor.BottomRight, offset: new Thickness(24));
panel.ToggleCollapsed();     // 折叠成 32×32 的小球
panel.IsClickThrough = true; // 运行时可切换穿透
```

属性：`IsPinned`（置顶）、`IsClickThrough`、`SnapToEdge`、`RememberPosition`、`IsCollapsed`、`CollapsedSize`、`DragHandle`（可拖动区域，默认整个标题栏）、`ShowShadow`、`CornerRadius`。

事件：`Moved`、`PinnedChanged`、`CollapsedChanged`。

### 4.2 DesktopSprite（P1）

```xml
<antd:DesktopSprite Source="pack://application:,,,/MyApp;component/Sprites/cat.png"
                    FrameWidth="128" FrameHeight="128"
                    FramesPerState="Idle:4,Walk:6,Talk:2"
                    Scale="1.0"
                    ShowBubble="True"
                    BubbleText="{Binding Hint}" />
```

```csharp
sprite.State = SpriteState.Talk;
sprite.Clicked += (s, e) => sprite.Say("在的，需要什么？", TimeSpan.FromSeconds(3));
sprite.Moved += (s, e) => settings.Save(sprite.PositionInDips);
```

- 帧资源：**PNG 精灵图集（sprite sheet）**，用 `CroppedBitmap` 切片，一次性冻结进内存（避免每帧 new BitmapSource）
- 动画：`ObjectAnimationUsingKeyFrames` 切 `Image.Source`，默认 **12 fps**（桌面宠物不需要 60fps，省电）
- 交互：按下/抬起位移 < 4 DIP 视为点击；拖动时暂停动画并切到 `Drag` 状态
- 气泡：独立窗口，`IsHitTestVisible=False`，按精灵在屏幕上下半区自动翻转

## 5. 状态机

```
Idle ──click──> Talk ──超时──> Idle
  │                │
  ├──drag──> Drag ─┴──release──> Idle
  └──闲置 5min──> Sleep ──click──> Idle
```

规则：
- 任何状态下都可拖动（`Drag` 优先）
- `Talk` 期间忽略随机动作，避免"边说话边走动"
- 随机动作（Idle 变体）由 `DispatcherTimer` 以 **1–2 秒粒度**轮询，不用高频计时器

## 6. 位置与多屏

```
保存：{ MonitorDeviceName, XInDips, YInDips, Width, Height }
还原：找到同名显示器 → 转回像素 → clamp 到工作区（排除任务栏）→ 找不到则落到主屏右下角
```

DPI 变化监听：`HwndSource.AddHook` 处理 `WM_DPICHANGED`，`WM_DISPLAYCHANGE` 时重新 clamp。

## 7. 无障碍与"可退出"

| 项 | 要求 |
|---|---|
| 精灵是装饰性元素 | `AutomationProperties.SetIsOffscreenBehavior(IsOffscreenBehavior.Onscreen)` 但**不进 Tab 序列**（`Focusable=False`） |
| 内容等价物 | 气泡文字同时写入托盘提示；纯图形信息（如"下载完成"）必须有文字版 |
| 退出入口 | 托盘右键菜单 + `Escape` 隐藏 + 主窗口设置里可关闭，三者必居其二 |
| 企业策略 | `AntdDesktopOptions.AllowAlwaysOnTop = false` 时降级为普通窗口，避免被安全软件判定为"霸屏" |

## 8. 性能预算

| 指标 | 目标 |
|---|---|
| 精灵空闲 CPU | < 0.5%（1 核占比） |
| 动画时 CPU | < 3% |
| 内存（128×128 图集 12 帧） | < 8 MB |
| 悬浮窗启动 | < 80 ms（不含业务内容） |

## 9. 分阶段实施

| 阶段 | 内容 | 验收 |
|---|---|---|
| **P0** | `FloatingPanel`（置顶、拖动、贴边、折叠、位置记忆）+ `AntdDesktopOptions` | 几何与状态断言；FlaUI 真实拖拽后位置正确；多屏还原不越界 |
| **P1** | `DesktopSprite` + `BubbleWindow`（静态帧、拖拽、点击、气泡） | 点击/双击/右键事件；气泡跟随不遮挡点击 |
| **P2** | 帧动画 + 状态机 + `TrayIcon` + 多屏/DPI 还原 | 12fps 动画内存稳定；拔插显示器后位置正确 |
| **P3** | 点击穿透、边缘吸附动画、多精灵实例 | 穿透时下层窗口可正常点击 |

## 10. 风险

| 风险 | 说明 | 缓解 |
|---|---|---|
| 分层窗口性能 | 透明窗口走软件渲染，内容一多就卡 | 精灵只画一个 `Image`；复杂内容放悬浮窗（硬件渲染） |
| 精灵素材版权 | 用户自带的角色图可能无授权 | 组件只提供加载能力，示例素材用占位几何图形 |
| 被安全软件拦截 | 置顶 + 无边框 + 透明是"可疑特征" | 提供关闭置顶的开关；不隐藏进程、不注入 |
| 多屏 DPI 抖动 | 拖到不同 DPI 屏时尺寸跳变 | 只在 `WM_DPICHANGED` 时重算，不做每帧校正 |

## 11. 测试策略（复用现有设施）

- **SmokeTests**：`FloatingPanel` 的 DP 默认值、折叠后尺寸、贴边坐标计算（纯函数化 `ComputeSnap`）
- **UiTests（FlaUI）**：真实拖拽 → 断言窗口位置落在目标边缘；点击精灵 → 断言 `Clicked` 触发
- **截图基线**：精灵与气泡的渲染快照，防止改动破坏外观

## 12. 待确认

| 项 | 需要的信息 |
|---|---|
| 是否需要在**登录前/锁屏**显示 | 涉及 `Winlogon` 桌面，权限模型不同 |
| 是否需要**随主窗口最小化到托盘**联动 | 需要 `TrayIcon` 提前到 P1 |
| 精灵素材格式 | PNG 图集 vs WebP vs SVG；WPF 对 WebP 支持需额外解码器 |
| 目标客户是否允许常驻置顶窗口 | 决定 `AllowAlwaysOnTop` 默认值 |
