# 更新记录

由 `tools/changelog` 从 conventional commits 生成，手工改动会在下一次生成时被覆盖。

## 2.0.0 — 2026-12-16

### 新增

- **bench**: tools/bench 基准产出 docs/benchmarks.md；Select 远程搜索 SearchVersion 竞态防护（OPT-09）
- **theme**: ThemeScope 双通道——可继承 Snapshot + ThemeLink 监听，控件状态色跟随子树主题（OPT-05）
- **overlay**: 收口剩余 4 个下拉族控件（AutoComplete/Mentions/TreeSelect/Cascader）+ PopupShadow 翻转感知（OPT-04）
- **overlay**: TimePicker 与 ColorPicker 接入贴边翻转（CP2/A3 第 4 步）
- **overlay**: Select 与 DatePicker 接入贴边翻转（CP2/A3 第 2-3 步）
- **overlay**: DropdownOverlay 统一限高与贴边翻转 + 浮层收敛审计（CP2/A3 第一步）
- **core**: DpObserver 属性观察器 + 贡献指南与迁移对照表（CP1: A7/E9b）
- **icons**: 外部图标包接缝（RegisterExternal + 按名回退），为 core/extended 分包做准备
- **menu**: 折叠态（图标栏），补齐第五项最后一块
- **feedback**: AntdApp 上下文解析提示落点窗口（多窗口）
- **theme**: 高对比度 token 映射（显式表，可并入应用资源）
- **tabs**: 可关闭标签（TabClosing 可取消、TabClosed 上报）
- **tree**: 异步加载子节点（占位节点保展开器，IsLoaded 不再与 HasChildren 混同）
- **pagination**: 每页条数选择与快速跳转
- **table**: 单元格编辑开关与事件、按页过滤（PageSize/PageIndex）
- **datepicker**: 月选择模式（12 格月网格），v2 批次 1 第 3 项第一步
- **theme**: ThemeScope 子树主题与系统深浅色读取
- **select**: 下拉列表键盘导航（上下/回车/Esc/Home-End/首字母跳转）
- **select**: 下拉改由自有列表渲染（分组/过滤/分页同一视图），v2 批次 1
- **tooltip**: 进入/离开延迟与贴边箭头
- **overlay**: 补齐 antd 12 个方位（侧边端点对齐）
- **overlay**: 浮层支持四个角方位，开层实测对齐
- **select**: 搜索节流与下拉分页页脚（v2 批次 1）

### 修复

- **select**: 去掉静态值变更订阅泄漏（ItemsSource/IsDropDownOpen）+ 基准口径修正与刷新（G2/G3）
- **table**: 排序比较器全序/空值、嵌套路径、IEnumerable、RowFilter 叠加、排序键预取（OPT-06）
- **overlay**: 统一高 DPI 浮层坐标（ScreenMetrics）+ api-baseline 过滤编译器生成类 + 清理 DpObserver 重复与警告 (OPT-01/02/03)
- **table**: PageIndex 越界时夹回有效范围（源集合增删与页容量变化都触发）
- **table**: 分页跟随排序（按排序结果切窗口，过滤器改为集合成员判断）
- **overlay**: 角/侧方位初始落点按族计算，修正贴边测试的假失败

### 重构

- **theme**: Generic.xaml 按域拆 7 个字典 + SmokeTests 拆 partial 套件并支持 --filter（OPT-07）
- **select**: 脱离 ComboBox —— 自有 SelectCore 基类、选中模型、视图与 ExpandCollapse Peer
- **select**: 模板改用自有 DisplayItem，去掉 SelectionBoxItem 依赖（1a）
- **select**: 抽出 SelectBase 引擎基类（v2 批次 1 第一步）

### 测试

- **ui**: 补齐 OPT-10 三条 FlaUI 路径（贴边翻转点击 / Tree 异步展开 / 纯键盘 Form+Modal+Dropdown）并修复键盘链路
- **table**: 多列排序下的分页窗口断言（主键分组 + 次键降序）

### 文档

- **release**: 版本定界 2.0.0-rc.1 与文档体系同步（README/progress/v2-plan/v2-migration/release notes）（OPT-08）
- 标签可关闭加入能力表
- 树异步加载标记为已支持
- 分页能力表更新
- v2.0 全量规划（六批次 + preview 节奏 + DoD）
- 桌面精灵与悬浮窗组件设计稿 v0.1

### 其它

- ci+feat: CI 打包与消费者校验、UiTests 扩到 14 检查（表格排序/分页）、SystemTheme/HighContrast 自动监听、图标与桌面包规划（OPT-10/11/12）
- chore(api): 接受 DpObserver 基线
- release(2.0.0): 版本号、发布说明、迁移指南与变更日志
- chore(tools): API 基线取最新程序集，避免陈旧 Release 掩盖变更
- chore(v2): 批次 0 —— API 基线门禁、强名称签名、changelog、DpObserver、迁移与贡献文档

## 1.2.0 — 2026-11-30

### 文档

- v2.0 全量规划（六批次 + preview 节奏 + DoD）
- 桌面精灵与悬浮窗组件设计稿 v0.1

