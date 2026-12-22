# Antd.Wpf 2.0.1

> 状态：`2.0.1` 稳定性补丁版（2026-12-22）。零破坏性变更、零公开 API 移除、保持 `net48` + `net8.0-windows` 双目标与 C# 7.3 基线，可直接平滑替换 `2.0.0`。

本版本按 [docs/optimization-plan-2.0.1.md](optimization-plan-2.0.1.md) 修复 7 个控件模块的 9 项可复现缺陷（7 项 P0 + 2 项 P1），同时完成桌面测试焦点保护、Gallery Tier 1 对齐，以及单源封存发布流水线整改。

## 修复清单（01–09）

| 编号 | 级别 | 模块 | 修复内容 |
|---|---|---|---|
| **01** | P0 | `Upload` | 实例级共享 `SemaphoreSlim` 与 `_queued` 去重；重复调用 `StartUpload()` 或 `AutoUpload` 追加文件均严格遵守 `MaxConcurrent`，不再重复触发回调 |
| **02** | P0 | `Upload` | 文件入队即登记 `CancellationTokenSource`，启动传输前后二次确认仍在队列且未取消；`RemoveFile` / `Clear` / `CancelAll` 均阻止等待中文件被发送 |
| **03** | P0 | `InputNumber` / `FormItem` | 跟踪非法文本状态 `HasInvalidText` 并清空过期 `Value`；输入 `abc` 等非数字文本时同步与异步校验均拦截并报错，修正为合法数字后自动恢复 |
| **04** | P0 | `InputNumber` / `FormItem` | 在文本解析与 `ValueProperty` 强制回调中统一拒绝 `NaN` 与 `±Infinity`（覆盖粘贴、直接赋值与上下限夹紧） |
| **05** | P0 | `SelectCore` / `SelectBase` | 本地集合删除/清空时同步清除失效的 `SelectedItem`/`SelectedValue` 与多选 `SelectedItems`；同 `SelectedValuePath` 键替换时自动重绑新实例；远程换页（`FilterLocally=false`）保持已有选择 |
| **06** | P0 | `FormItem` | `Validate()`、`ValidateAsync()` 与 `ClearError()` 共用 `_validationToken`；过期异步结果不再覆盖新错误或误改 `IsValidating` |
| **07** | P0 | `Table` | 通过 `CoerceItemsSource` 在控件自有隔离视图上执行 `RowFilter` 与分页，不再修改 `CollectionViewSource.GetDefaultView(ItemsSource)`；按过滤结果重算 `PageCount` 并自动夹紧 `PageIndex`，同时保留 `TotalCount` 为原始行数 |
| **08** | P1 | `ThemeScope` | 仅管理并原位替换主题自建的合并字典，不再覆盖 `Resources` 本体；切换 `Dark` / `Light` / `Inherit` / `System` 完整保留宿主本地键与合并顺序 |
| **09** | P1 | `PasswordInput` | 遮罩态不向折叠的普通 `TextBox` 写入明文；初始遮罩、重新隐藏或清空时擦除普通编辑器文本并重置 Undo 栈 |

## 工程与发布管道加固

- **单源封存与跨渠道一致性校验**（`tools/verify-release.ps1` + `.github/workflows/release.yml` + `.github/workflows/ci.yml`）：
  - 消费工程 `tools/package-check` 支持 `-p:AntdVersion` 精确锁定 `[$(AntdVersion)]` 与独立缓存 + `<packageSourceMapping>` 隔离；
  - 从同一干净提交单次构建 4 套 `.nupkg` / `.snupkg`，输出包级 `SHA256SUMS.txt` 与全部 7 个 DLL 的 `DLL-SHA256SUMS.txt` 并核对 `.nuspec` 提交号；
  - 正式发布改为先建 Draft Release → 缺密钥即中止 → 顺序推 NuGet（冲突时比对 DLL 哈希而非盲目跳过）→ 全新缓存仅从 nuget.org 做签名与双 TFM `VERIFY: PASS` 复核 → 校验 Draft 附件一致后再公开 Release。
- **桌面交互测试保护**（`tests/Antd.Wpf.UiTests`）：键入与热键前校验前台进程 PID 与目标焦点元素，失焦立即终止输入；默认优先匹配同配置（Release）宿主。
- **Gallery 分级对齐**：`TimePicker` 所在卡片对齐为 `Tier 1`，与 `README.md` 保持一致。

## 验证基线（2.0.1）

```text
Release Build   net48 + net8.0-windows · 0 警告 / 0 错误
TokenParity     536 token × 10 组配置 · net48 + net8.0 双通过
API Baseline    2,810 公开成员（较 2.0.0 为 +0 / -0，完全兼容）
SmokeTests      689 断言（含 01–09 全部 23 项新回归）· net48 + net8 双通过
FeedbackTests    76 断言 · net48 + net8 双通过
Integration      28 项真实页面自检 · net48 + net8 双通过
FlaUI UiTests    45 项真实桌面交互（Release 宿主 + 焦点保护）全通过
Package Check   隔离新缓存双 TFM 还原 + 7/7 DLL SHA-256 核对 + VERIFY: PASS
```
