---
name: analyzing-dotnet-performance
description: "审查 C# 和 .NET 的性能热点，定位异步阻塞、内存分配、LINQ、字符串、正则、序列化和 I/O 开销。适用于热点或明确的性能审查请求。"
license: MIT
---

# .NET 性能审查

1. 明确目标框架、工作负载和指标，例如特定接口 P95 或单次分配字节数。优先看已有采样、调用次数、跟踪和慢请求。只有源码时标明推断，先列出可证伪的假设。
2. 沿请求或任务调用链排查阻塞和重复工作，按信号选读下表。项目有结构索引时用它定位调用关系。参考中的 Shell 搜索仅用于文本线索，命中数量不能证明运行频率或性能收益。
3. 区分内存中的 IEnumerable 和数据库 IQueryable。后者先看生成 SQL 和往返次数，可配合 optimizing-ef-core-queries。不要为减少 LINQ 调用把过滤移到客户端。
4. 按实际影响排序。每个发现给出位置、输入规模、触发条件、证据、最小修改及风险。保留取消、异常、文化区域、序列化契约和 UI 线程语义。未证实的倍数、没有热点证据的 sealed 建议不列为缺陷。
5. 对照修改前后相同配置和数据，先验证结果等价，再在 Release 下预热、多次采样，记录耗时分布、分配和异常。未执行时给验证步骤，分开报告已测结果与预期。

| 信号 | 按需查阅 |
|---|---|
| 死锁、线程池饥饿或数量级退化 | [高影响问题](references/critical-patterns.md) |
| Task、ValueTask、同步等待 | [异步](references/async-patterns.md) |
| 热循环、缓冲区、字符串 | [内存](references/memory-and-strings.md) |
| 集合查找、枚举、重复物化 | [集合](references/collections-and-linq.md) |
| 正则构造与匹配 | [正则](references/regex-patterns.md) |
| JSON、网络和流 | [I/O](references/io-and-serialization.md) |
| 已证实的虚调用成本 | [类型结构](references/structural-patterns.md) |
