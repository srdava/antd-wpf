# 基准记录（tools/bench）

> 由 `dotnet run --project tools/bench -c Release` 生成，2026-12-16 16:24。
> 数值为本机单次运行（含现有机器负载），用于发现回退，不是绝对性能承诺。

| 指标 | 目标 | 实测 | 结论 |
|---|---|---|---|
| 冷启动（主题字典解析 + 首窗口） | < 300 ms (parse + first window) | 1108 ms | over target |
| 主题切换（100 控件 Light↔Dark） | < 120 ms per switch (100 controls) | 33.3 ms | PASS |
| Table 1,000 行排序+切页 | < 15 ms (1000 rows sort + page) | 1.9 ms | PASS |
| Table 10,000 行排序+切页 | < 80 ms (10000 rows sort + page) | 22.3 ms | PASS |
| Select 1,000 项本地过滤+展开 | < 50 ms (1000 items filter + expand) | 40.6 ms | PASS |

说明：Table 一项含一次排序+切页（`PageIndex` 1→2 触发重排并切窗口）；主题切换一项为单次切换平均（每轮 Dark+Light 记 2 次）。
