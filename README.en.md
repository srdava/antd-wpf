# Antd.Wpf

> Ant Design for WPF · runs on **.NET Framework 4.8** and **.NET 8** · zero third-party dependencies
>
> [中文](README.md) | English
>
> **GitHub (primary)** · https://github.com/srdava/antd-wpf ｜ **Gitee (mirror)** · https://gitee.com/davva/antd.-wpf.-tokens
>
> Issues and pull requests live on GitHub; Gitee is a synced mirror for mainland China (the 1.0.0 release assets currently sit in Gitee Releases).

[![CI](https://github.com/srdava/antd-wpf/actions/workflows/ci.yml/badge.svg)](https://github.com/srdava/antd-wpf/actions/workflows/ci.yml)

[Handbook](docs/manual.en.md) · [Component site](docs/site/index.html) · [Migration](docs/migration.md) · [Capability notes](docs/progress.md) · [Overview](docs/intro.md)

---

## What it is

Ant Design's **token computation ported to C#**, so WPF controls read colours and metrics from the same source of truth. Switching a theme replaces one immutable `ThemeSnapshot`; every brush comes from a frozen cache.

| Item | Value |
|---|---|
| Frameworks | `net48`, `net8.0-windows` |
| Components | **70 of 71** planned (including `PasswordInput` — see the maturity tiers below) |
| Design tokens | **536**, value-compared against antd's `theme.getDesignToken()` across 10 configurations |
| Icons | **847** (outlined / filled / two-tone), lazily parsed and cached |
| Assertions | 666 component + 76 feedback + 28 real-page + 45 FlaUI checks, on both TFMs |
| Accessibility | AutomationPeer on all 93 constructible controls, shared focus ring, keyboard paths |

## Screenshots

All screenshots below are rendered directly from the live controls and Gallery window by `tools/shots`, so they stay in sync with the code:

### 2.0 Core Components (Light / Dark + `ThemeScope` Islands)

![Core components (Light)](docs/assets/readme-components.png)

![Core components (Dark)](docs/assets/readme-components-dark.png)

### 2.0 Component Gallery (Search · Tier 1/2/3 Maturity Filter · Focus Mode · Theme Switcher)

| Light Theme | Dark Theme |
|---|---|
| ![Gallery Light](docs/assets/gallery-light.png) | ![Gallery Dark](docs/assets/gallery-dark.png) |

### Real Application Page (Table + Form Validation + Dialog + Theme Switch, from `demo/Antd.Wpf.Integration`)

![Real page](docs/assets/integration-light.png)

## Install

```bash
dotnet add package Antd.Wpf.Controls --version 2.0.0
```

`Antd.Wpf.Controls` brings `Antd.Wpf.Theme` / `Antd.Wpf.Icons` / `Antd.Wpf.Tokens` along.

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

AntdLocale.UseCulture("zh-CN");   // optional: Chinese strings
AntdMotion.UseSystemDefault();    // optional: follow the OS motion setting
```

```xml
<Window xmlns:antd="clr-namespace:Antd.Wpf.Controls;assembly=Antd.Wpf.Controls">
    <StackPanel>
        <antd:Button Content="Primary" Variant="Primary" />
        <antd:Input Width="260" Placeholder="Search" AllowClear="True" MaxLength="20" ShowCount="True" />
        <antd:PasswordInput Width="260" Placeholder="Password" AllowClear="True" />
        <antd:Select Width="260" Filterable="True" IsMultiple="True" MaxTagCount="3" />
    </StackPanel>
</Window>
```

## Documentation

| Document | Contents |
|---|---|
| **[Handbook (English)](docs/manual.en.md)** | Framework usage plus **per-component usage and full property tables for 75 components** (tables are reflected from the assembly, so they cannot go stale) |
| [使用手册（中文）](docs/manual.zh.md) | Chinese mirror of the handbook |
| [Component site](docs/site/index.html) | Single-file HTML with property tables and capability notes |
| [Migration guide](docs/migration.md) | Coming from antd / AntDesign.WPF / 0.x, plus seven pitfalls |
| [Capability notes](docs/progress.md) | Per-component "done / not done" — **read before adopting** |
| [Overview](docs/intro.md) | Positioning, strengths, who should not use it |
| [Visual parity](docs/visual-parity.md) | Measured size/colour comparison with antd's own rendering |

## Theming

```csharp
ThemeManager.Current.ApplyLight();
ThemeManager.Current.ApplyDark();
ThemeManager.Current.UpdateSeed(s => s.ColorPrimary = AntdColor.Parse("#00b96b"));
ThemeManager.Current.Apply(ThemeConfig.Create(null, ThemeAlgorithm.Dark | ThemeAlgorithm.Compact));
```

Reference tokens in XAML (`{DynamicResource Antd.colorPrimary}`); `StaticResource` will not follow a switch.

## Highlights

| Area | What works |
|---|---|
| **Input / PasswordInput** | Single-line input (clear, prefix/suffix, `AddonBefore`/`AddonAfter`, `ShowCount`) plus first-class `PasswordInput` (two-way `Password`, reveal eye button) |
| **Select** | Decoupled from `ComboBox`: single/multiple with option checkmarks & `+N` tag folding, `SelectedValue`/`SelectedValuePath`, live `ObservableCollection` sync, debounced remote search, virtualisation |
| **DatePicker** | Single date, month view, two-month range, `DisabledDate` rules |
| **Table** | Frozen columns, expandable rows, tree rows (`TreeChildrenPath`), editable cells, sort-aware paging |
| **Form** | Sync/async validation, recursive nested layout collection (`Grid`/`Row`/`Col`), live WPF `Validation.ErrorEvent` (`INotifyDataErrorInfo` / `IDataErrorInfo` / `ValidationRule`) sync |
| **Modal / Drawer / Feedback** | Declarative and imperative `Modal.Confirm / Info / Warning / Error`, `Drawer`, `Message`, `Notification`, `Popconfirm` |
| **Theming & Performance** | 536-token engine, dual-channel `ThemeScope`, `ThemeSetter` preserving consumer XAML/Style overrides, `SharedResourceDictionary` + `ThemeManager` caching |
| **Accessibility & Localisation** | 100% AutomationPeer coverage, focus ring, keyboard paths, `AntdLocale` (zh/en), `AntdMotion` reduced motion |

## Component Maturity Tiers (2.0.0)

Controls are explicitly classified into three maturity tiers so adopters know what is battle-tested for core business screens (full details in [capability notes](docs/progress.md)):

| Tier | Positioning | Included Controls | Verification Baseline |
|---|---|---|---|
| **Tier 1 · Production Core** | Hardened for style-override preservation (`ThemeSetter`), weak-event GC safety, MVVM contracts, and desktop interaction regressions | `Button`, `Input`, `PasswordInput`, `InputNumber`, `Select`, `Checkbox`, `Radio`, `Switch`, `DatePicker`, `TimePicker`, `Form` / `FormItem`, `Table`, `Pagination`, `Tree`, `Tabs`, `Menu`, `Dropdown`, `Modal`, `Drawer`, `Message`, `Notification`, `Popconfirm`, `Card`, `Tag`, `Alert`, `Spin`, `ThemeScope` | Dual-TFM (`net48`/`net8`) green, 666 SmokeTests + 76 FeedbackTests + 45 FlaUI tests + override/GC-leak regressions |
| **Tier 2 · Standard Display & Layout** | Solid visuals and standard interactions for everyday enterprise screens | `Layout`/`Sider`/`Header`/`Footer`/`Content`, `Row`/`Col`, `Space`, `Flex`, `Divider`, `Typography` (`Text`/`Title`/`Paragraph`/`Link`), `Icon`, `Badge`, `Avatar`, `Breadcrumb`, `Steps`, `Collapse`, `List`, `Descriptions`, `Empty`, `Result`, `Skeleton`, `Progress`, `Statistic`, `Timeline`, `Tooltip`, `Popover`, `Segmented`, `Slider`, `Rate`, `AutoComplete`, `Cascader`, `TreeSelect`, `Transfer`, `Upload` | Token visual alignment, AutomationPeer, smoke coverage |
| **Tier 3 · Experimental / Basic** | Covers common cases; advanced Web antd capabilities (gestures, image zoom/rotate, rich mentions, full colour panels) are not yet complete | `Calendar`, `ColorPicker`, `Mentions`, `Carousel`, `Image`, `Anchor`, `Tour`, `QRCode`, `Masonry`, `Watermark`, `BorderBeam`, `FloatButton`, `Affix`, `BackTop` | Basic rendering and happy-path smoke tests |

**Delivered in 2.0**: Select decoupled from ComboBox (full MVVM, multi-select checkmarks, debounced remote search, automation peer), `ThemeSetter` style override protection, `SharedResourceDictionary` + `ThemeManager` caching, `PasswordInput`, `Input` `ShowCount` + `AddonBefore`/`AddonAfter`, `FormItem` live `INotifyDataErrorInfo` validation + nested layout support, Table editing/paging/weak-event hardening, DatePicker month view, async Tree loading, closable Tabs (including `ItemsSource`), collapsed & horizontal Menu fixes, dual-channel ThemeScope, high-contrast mapping, AntdApp owner context, and edge flipping. **Not implemented yet**: week/quarter/year DatePicker views, RTL, two-tone icons, and the desktop companion layer.

## Development

```bash
dotnet build Antd.Wpf.sln                                  # both target frameworks

# Assertions (no test framework involved)
dotnet run --project tests/Antd.Wpf.TokenParity -f net8.0
dotnet run --project tests/Antd.Wpf.SmokeTests -f net8.0-windows -- --shot artifacts
dotnet run --project tests/Antd.Wpf.FeedbackTests -f net8.0-windows
dotnet run --project demo/Antd.Wpf.Integration -f net8.0-windows -- --selftest

# Regenerate the component site and both handbooks
dotnet run --project tools/docs-gen

# Re-render the README screenshots
dotnet run --project tools/shots

# Public API baseline / changelog
dotnet run --project tools/api-baseline -- --check
dotnet run --project tools/changelog

# Pack and prove the nupkg installs in a real project
dotnet pack src/Antd.Wpf.Controls -c Release -o artifacts/packages
dotnet run --project tools/package-check
```

## Layout

```
src/Antd.Wpf.Tokens     netstandard2.0   Seed → Map → Alias, no WPF dependency
src/Antd.Wpf.Theme      net48;net8       ThemeManager / ThemeSnapshot / brush cache / XAML helpers
src/Antd.Wpf.Icons      net48;net8       847 icons as lazily parsed Geometry
src/Antd.Wpf.Controls   net48;net8       69 components + Generic.xaml
demo/Gallery                             Visual catalogue of every control
demo/Integration                         Real page with 28 self-checks
tests/                                   Three assertion programs, zero dependencies
tools/token-sync                         Node: exports golden tokens from antd
tools/icon-gen                           Node: builds Geometry from @ant-design/icons-svg
tools/docs-gen                           net8: reflects the assembly into docs and handbooks
tools/shots                              net8: renders the README screenshots from live controls
tools/api-baseline                       net8: public API snapshot and CI gate
tools/changelog                          net8: conventional commits to CHANGELOG.md
tools/package-check                      Consumer project: proves the published packages work
```

## Publishing

```bash
dotnet pack src/Antd.Wpf.Controls -c Release -o artifacts/packages   # same for the other three
dotnet nuget push "artifacts/packages/*.nupkg" -k $env:NUGET_API_KEY -s https://api.nuget.org/v3/index.json
```

Latest version is `2.0.0` (local gates and both-TFM consumer checks passed; not pushed to nuget.org yet; 1.0.0–1.2.0 are published). See the [2.0.0 release notes](docs/release-notes-2.0.0.md); The 1.0.0 release is live on nuget.org ([Controls](https://www.nuget.org/packages/Antd.Wpf.Controls) · [Theme](https://www.nuget.org/packages/Antd.Wpf.Theme) · [Icons](https://www.nuget.org/packages/Antd.Wpf.Icons) · [Tokens](https://www.nuget.org/packages/Antd.Wpf.Tokens)); release assets with SHA-256 are on [Gitee Releases](https://gitee.com/davva/antd.-wpf.-tokens/releases/tag/v1.0.0).

## License

[MIT](LICENSE). Declared in the package as `<license type="expression">MIT</license>`.
