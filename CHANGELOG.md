# 更新记录

由 `tools/changelog` 从 conventional commits 生成，手工改动会在下一次生成时被覆盖。

## 2.0.0 — 2026-12-04

### 新增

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

- **table**: PageIndex 越界时夹回有效范围（源集合增删与页容量变化都触发）
- **table**: 分页跟随排序（按排序结果切窗口，过滤器改为集合成员判断）
- **overlay**: 角/侧方位初始落点按族计算，修正贴边测试的假失败

### 重构

- **select**: 脱离 ComboBox —— 自有 SelectCore 基类、选中模型、视图与 ExpandCollapse Peer
- **select**: 模板改用自有 DisplayItem，去掉 SelectionBoxItem 依赖（1a）
- **select**: 抽出 SelectBase 引擎基类（v2 批次 1 第一步）

### 测试

- **table**: 多列排序下的分页窗口断言（主键分组 + 次键降序）

### 文档

- 标签可关闭加入能力表
- 树异步加载标记为已支持
- 分页能力表更新
- v2.0 全量规划（六批次 + preview 节奏 + DoD）
- 桌面精灵与悬浮窗组件设计稿 v0.1

### 其它

- chore(tools): API 基线取最新程序集，避免陈旧 Release 掩盖变更
- chore(v2): 批次 0 —— API 基线门禁、强名称签名、changelog、DpObserver、迁移与贡献文档

## 1.2.0 — 2026-11-30

### 文档

- v2.0 全量规划（六批次 + preview 节奏 + DoD）
- 桌面精灵与悬浮窗组件设计稿 v0.1

