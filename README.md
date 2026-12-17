# Antd.Wpf

> Ant Design 规范的 WPF 实现 · 同时支持 **.NET Framework 4.8** 与 **.NET 8** · 零第三方依赖
>
> 中文 | [English](README.en.md)
>
> **GitHub（主仓库）** · https://github.com/srdava/antd-wpf ｜ **Gitee（镜像）** · https://gitee.com/davva/antd.-wpf.-tokens
>
> Issue 与 PR 走 GitHub；Gitee 是同步镜像，仅供国内访问（1.0.0 的发行版附件目前也在 Gitee Releases）。

[![CI](https://github.com/srdava/antd-wpf/actions/workflows/ci.yml/badge.svg)](https://github.com/srdava/antd-wpf/actions/workflows/ci.yml)

[使用手册](docs/manual.zh.md) · [组件文档站](docs/site/index.html) · [迁移指南](docs/migration.md) · [能力边界](docs/progress.md) · [项目简介](docs/intro.md)

---

## 它是什么

把 antd 的**设计 token 计算原样搬到 C#**，让 WPF 控件从同一份 token 取色取值。换主题不是改样式表，而是替换一份不可变快照（`ThemeSnapshot`），画刷全部来自冻结缓存。

| 项 | 取值 |
|---|---|
| 支持框架 | `net48`、`net8.0-windows` |
| 组件 | 计划 71 项中完成 **70 项**（含 `PasswordInput`，分级成熟度矩阵见下） |
| 设计 token | **536 个**，与 antd `theme.getDesignToken()` 逐值对拍 × 10 组配置 |
| 图标 | **847 个**（outlined / filled / twotone），懒加载 + 缓存 |
| 断言 | 组件 666 + 反馈层 76 + 真实页面 28 + FlaUI 45，net48 与 net8 双跑 |
| 无障碍 | 93 个可构造控件 100% 有 AutomationPeer，统一焦点环，键盘可达 |

## 截图

以下截图全部由 `tools/shots` 用真实控件与 `Gallery` 窗口离屏渲染生成，随代码同步更新：

### 2.0 核心组件总览（浅色 / 深色 + `ThemeScope` 子树孤岛）

![核心组件（浅色）](docs/assets/readme-components.png)

![核心组件（深色）](docs/assets/readme-components-dark.png)

### 2.0 组件图册 Gallery（左侧搜索 · Tier 1/2/3 成熟度分级 · 单卡聚焦 · 多主题切换）

| 浅色主题（Light） | 深色主题（Dark） |
|---|---|
| ![Gallery 浅色](docs/assets/gallery-light.png) | ![Gallery 深色](docs/assets/gallery-dark.png) |

### 真实业务页面（表格 + 表单校验 + 弹窗 + 主题切换，来自 `demo/Antd.Wpf.Integration`）

![真实页面](docs/assets/integration-light.png)

## 安装

```bash
dotnet add package Antd.Wpf.Controls --version 2.0.0
```

`Antd.Wpf.Controls` 会自动带上 `Antd.Wpf.Theme` / `Antd.Wpf.Icons` / `Antd.Wpf.Tokens`。

```xml
<!-- App.xaml -->
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceDictionary Source="pack://application:,,,/Antd.Wpf.Controls;component/Themes/Framework.xaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

```csharp
// App.xaml.cs
ThemeManager.Current.Attach(Application.Current.Resources);
ThemeManager.Current.Apply(ThemeConfig.CreateDefault());

AntdLocale.UseCulture("zh-CN");   // 可选：中文文案
AntdMotion.UseSystemDefault();    // 可选：跟随系统减动效
```

```xml
<Window xmlns:antd="clr-namespace:Antd.Wpf.Controls;assembly=Antd.Wpf.Controls">
    <StackPanel>
        <antd:Button Content="主要按钮" Variant="Primary" />
        <antd:Input Width="260" Placeholder="搜索" AllowClear="True" MaxLength="20" ShowCount="True" />
        <antd:PasswordInput Width="260" Placeholder="请输入密码" AllowClear="True" />
        <antd:Select Width="260" Filterable="True" IsMultiple="True" MaxTagCount="3" />
    </StackPanel>
</Window>
```

## 手册与文档

| 文档 | 内容 |
|---|---|
| **[使用手册（中文）](docs/manual.zh.md)** | 框架用法 + **75 个组件逐个的用法与全部参数表**（参数表由程序集反射生成，不会过期） |
| **[Handbook (English)](docs/manual.en.md)** | 英文手册，与中文版一一对应 |
| [组件文档站](docs/site/index.html) | 单文件 HTML，75 个组件的属性表与能力边界 |
| [迁移指南](docs/migration.md) | 从 antd / AntDesign.WPF / 0.x 迁过来，含 7 个常见坑 |
| [能力边界](docs/progress.md) | 每个组件"做了什么、还缺什么"——**接入前必看** |
| [项目简介](docs/intro.md) | 定位、特性、不适合谁 |
| [视觉对齐记录](docs/visual-parity.md) | 与 antd 官方渲染的尺寸/配色实测对比 |

## 主题

```csharp
ThemeManager.Current.ApplyLight();
ThemeManager.Current.ApplyDark();
ThemeManager.Current.UpdateSeed(s => s.ColorPrimary = AntdColor.Parse("#00b96b"));
ThemeManager.Current.Apply(ThemeConfig.Create(null, ThemeAlgorithm.Dark | ThemeAlgorithm.Compact));
```

XAML 里统一用 `{DynamicResource Antd.colorPrimary}` 这类 token 名；`StaticResource` 不会跟随切换。

## 已实现的关键能力

| 能力 | 说明 |
|---|---|
| **Input / PasswordInput** | 单行输入（清除、前后缀、`AddonBefore`/`AddonAfter`、`ShowCount` 字数统计）与独立 `PasswordInput`（双向 `Password`、明密文切换） |
| **Select** | 脱离 `ComboBox`，单选/多选（下拉勾选对号、`+N` 折叠）、`SelectedValue`/`SelectedValuePath`、`ObservableCollection` 实时同步、防抖远程搜索、虚拟化 |
| **DatePicker** | 单日期、月视图、双月区间、禁用日期（`DisabledDate`） |
| **Table** | 固定列（`FrozenColumnCount`）、展开行、树形行（`TreeChildrenPath`）、单元格编辑、排序联动分页 |
| **Form** | 同步/异步校验、跨嵌套布局（`Grid`/`Row`/`Col`）收集，实时监听 WPF `Validation.ErrorEvent`（`INotifyDataErrorInfo` / `IDataErrorInfo` / `ValidationRule`） |
| **Modal / Drawer / 反馈** | 声明式 + 命令式 `Modal.Confirm / Info / Warning / Error`、`Drawer`、`Message`、`Notification`、`Popconfirm` |
| **主题与性能** | 536 token 引擎、`ThemeScope` 双通道子树主题、`ThemeSetter` 保护外部 XAML/Style 覆写、`SharedResourceDictionary` + `ThemeManager` 字典缓存 |
| **无障碍与本地化** | 100% AutomationPeer、焦点环、键盘可达、`AntdLocale` 中英切换、`AntdMotion` 系统减动效 |

## 组件成熟度分级（2.0.0）

本库按生产可用程度将组件显式分为三档，选型时请以此为准（完整能力边界见 [能力边界](docs/progress.md)）：

| 分级 | 定位 | 包含组件 | 保障基线 |
|---|---|---|---|
| **Tier 1 · 生产核心** | 已完成架构加固（`ThemeSetter` 覆写保护、弱事件防泄漏、MVVM 契约）与专项回归，可直接用于团队核心业务页面 | `Button`、`Input`、`PasswordInput`、`InputNumber`、`Select`、`Checkbox`、`Radio`、`Switch`、`DatePicker`、`TimePicker`、`Form` / `FormItem`、`Table`、`Pagination`、`Tree`、`Tabs`、`Menu`、`Dropdown`、`Modal`、`Drawer`、`Message`、`Notification`、`Popconfirm`、`Card`、`Tag`、`Alert`、`Spin`、`ThemeScope` | 双 TFM（`net48`/`net8`）全绿、`SmokeTests` 666 + `FeedbackTests` 76 + FlaUI 45 + 样式覆写/GC 泄漏回归 |
| **Tier 2 · 标准展示与容器** | 外观与常用交互完整，适合常规中后台展示与布局 | `Layout`/`Sider`/`Header`/`Footer`/`Content`、`Row`/`Col`、`Space`、`Flex`、`Divider`、`Typography`（`Text`/`Title`/`Paragraph`/`Link`）、`Icon`、`Badge`、`Avatar`、`Breadcrumb`、`Steps`、`Collapse`、`List`、`Descriptions`、`Empty`、`Result`、`Skeleton`、`Progress`、`Statistic`、`Timeline`、`Tooltip`、`Popover`、`Segmented`、`Slider`、`Rate`、`AutoComplete`、`Cascader`、`TreeSelect`、`Transfer`、`Upload` | Token 视觉对齐、无障碍 Peer、基础行为冒烟覆盖 |
| **Tier 3 · 实验性 / 基础可用** | 覆盖基础场景，部分高阶特性（如复杂手势、图片缩放旋转、富文本提及、完整色板）尚未对齐 Web antd | `Calendar`、`ColorPicker`、`Mentions`、`Carousel`、`Image`、`Anchor`、`Tour`、`QRCode`、`Masonry`、`Watermark`、`BorderBeam`、`FloatButton`、`Affix`、`BackTop` | 基础渲染与主路径冒烟，后续小版本按需演进 |

**2.0 已收口的能力**：Select 脱离 ComboBox（完整 MVVM、多选勾选对号、防抖远程搜索、无障碍）、`ThemeSetter` 样式覆写保护、`SharedResourceDictionary` + `ThemeManager` 缓存、`PasswordInput`、`Input` 字数统计与前后置 Addon、`FormItem` 实时 `INotifyDataErrorInfo` 同步与嵌套布局校验、Table 编辑/分页/弱事件加固、DatePicker 月视图、Tree 异步加载、Tabs 可关闭（含 `ItemsSource` 绑定）、Menu 折叠与水平浮层修复、ThemeScope 双通道、高对比度映射、AntdApp 落点上下文、浮层贴边翻转。**尚未实现**：DatePicker 周/季/年视图、RTL、twotone 双色、桌面扩展层。

## 开发

```bash
dotnet build Antd.Wpf.sln                                  # 双目标全量构建

# 断言（不依赖任何测试框架）
dotnet run --project tests/Antd.Wpf.TokenParity -f net8.0
dotnet run --project tests/Antd.Wpf.SmokeTests -f net8.0-windows -- --shot artifacts
dotnet run --project tests/Antd.Wpf.FeedbackTests -f net8.0-windows
dotnet run --project demo/Antd.Wpf.Integration -f net8.0-windows -- --selftest

# 生成文档站与中英文手册
dotnet run --project tools/docs-gen

# 重新渲染 README 截图
dotnet run --project tools/shots

# 公开 API 基线 / 更新记录
dotnet run --project tools/api-baseline -- --check
dotnet run --project tools/changelog

# 打包并验证包能被真实项目安装
dotnet pack src/Antd.Wpf.Controls -c Release -o artifacts/packages
dotnet run --project tools/package-check
```

## 项目结构

```
src/Antd.Wpf.Tokens     netstandard2.0   纯计算：Seed → Map → Alias，无 WPF 依赖
src/Antd.Wpf.Theme      net48;net8        ThemeManager / ThemeSnapshot / 画刷缓存 / XAML 扩展
src/Antd.Wpf.Icons      net48;net8        847 个图标的懒加载 Geometry
src/Antd.Wpf.Controls   net48;net8        75 个组件（含 PasswordInput / ThemeScope）+ SharedResourceDictionary
demo/Gallery                              2.0 组件图册（左侧检索 + Tier 1/2/3 分级筛选 + 深浅/紧凑主题）
demo/Integration                          真实页面接入示例（28 项自检）
tests/                                    三个零依赖断言程序
tools/token-sync                          Node：从 antd 导出 golden token 对拍
tools/icon-gen                            Node：从 @ant-design/icons-svg 生成 Geometry
tools/docs-gen                            net8：反射程序集生成文档站与中英文手册
tools/shots                               net8：用真实控件渲染 README 截图
tools/api-baseline                        net8：公开 API 快照与 CI 门禁
tools/changelog                           net8：conventional commits → CHANGELOG.md
tools/package-check                       消费者工程：验证发布的包能装能用
```

## 发布

```bash
dotnet pack src/Antd.Wpf.Controls -c Release -o artifacts/packages   # 其余三个包同理
dotnet nuget push "artifacts/packages/*.nupkg" -k $env:NUGET_API_KEY -s https://api.nuget.org/v3/index.json
```

最新版本为 `2.0.0`（本地全量门禁与双 TFM 消费者校验已通过，待推 nuget.org；1.0.0–1.2.0 已发布）。2.0 变更见 [2.0.0 发布说明](docs/release-notes-2.0.0.md)；1.0.0 发布记录：[Controls](https://www.nuget.org/packages/Antd.Wpf.Controls) · [Theme](https://www.nuget.org/packages/Antd.Wpf.Theme) · [Icons](https://www.nuget.org/packages/Antd.Wpf.Icons) · [Tokens](https://www.nuget.org/packages/Antd.Wpf.Tokens)；
发行版附件（含 SHA-256）见 [Gitee Releases](https://gitee.com/davva/antd.-wpf.-tokens/releases/tag/v1.0.0)。

## 许可证

[MIT](LICENSE)。包内以 `<license type="expression">MIT</license>` 声明。
