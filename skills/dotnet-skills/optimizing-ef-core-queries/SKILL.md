---
name: optimizing-ef-core-queries
description: "分析 EF Core 查询性能与正确性，排查 N+1、过早物化、分页遗漏、跟踪开销、批量写入和事务边界。仅适用于 EF Core 查询链。"
license: MIT
---

# Optimizing EF Core Queries

先沿实际调用链找到查询构造、执行和提交的位置。遇到 Common.EFCore 时，按项目规则和已安装版本核对仓储、工作单元、过滤器及迁移约定，可参考 azrng-efcore。下文 DbContext 示例仅说明查询语义，不绕过项目分层、租户隔离和软删除。分析 PostgreSQL 执行计划可另选 supabase-postgres-best-practices。


Diagnose and fix slow or incorrect application data access built on EF Core. In a source-only review, trace the code without executing it and separate proven code behavior from runtime assumptions. When SQL, logs, or plans are available, use them to confirm the bottleneck. Prefer changes that reduce round-trips, duplicated rows, scans, or per-call translation cost over micro-optimizations.

## When to Use

- EF Core queries are slow or emit far more SQL statements than expected
- The same query repeats once per row (N+1 / lazy loading)
- Multiple collection `Include`s blow up or duplicate rows
- Deep pages slow down as `Skip` grows, or bulk updates load rows just to modify them
- A filtered/sorted query scans **even though the column is indexed**, or a filtered/sorted column has no supporting index
- A hot, frequently-executed query pays EF Core's LINQ-translation cost on every call

## When Not to Use

- **The code uses Dapper or raw ADO.NET, not EF Core.** Answer the SQL/indexing/query-plan question directly; do not introduce a `DbContext` or recommend `AsNoTracking`, `Include`, `AsSplitQuery`, or other EF Core APIs.

## Source review workflow

1. Find the EF boundary: `DbContext`, `DbSet`, repository implementation, unit of work, query helper, or model-building code. Follow the implementation rather than assuming what an interface method does.
2. Trace each query to execution or enumeration. Check whether operators bind to `Queryable` or `Enumerable`, including inside helpers; an `IEnumerable` can remain a deferred database sequence.
3. Count database operations and actual transaction boundaries along the calling path, including immediate writes and repeated enumeration. Also track which operations share the same `DbContext` instance
4. For every execution path, independently inspect predicates, expression construction, projection contents, result bounds, ordering, Includes, tracking, SQL parameterization, and model-building code.
5. Preserve the contract: result membership and order, random-page access, generated keys, retries, transaction and partial-failure behavior, concurrency handling, and domain/interceptor side effects.
6. Report prioritized findings with locations, the affected call path, concrete impact, and a safe remedy. Briefly identify sound counterparts and state what was not validated. Do not equate source reasoning with measured plans or speedups.

For a source-only request, recommend runtime validation as a next step.

For raw SQL, prefer EF Core's interpolated overloads (`FromSql` / `FromSqlInterpolated` and `ExecuteSql[Async]`) so values are sent as parameters.

## Gate source-only findings on evidence

When the user requests a source-only review, distinguish a demonstrated defect from an optimization that still needs workload or deployment evidence:

- A load-mutate loop followed by one `SaveChanges[Async]` is not `SaveChanges` in a loop. Do not call it a per-row round-trip defect; suggest a bulk API only when the operation is demonstrably large and bypassing tracking semantics is safe.
- Missing `HasIndex` calls in one supplied file do not prove that the deployed database lacks indexes. Use relevant model-building code, migrations, or a query plan as evidence. Do not pad a source review with generic conditional index advice when that evidence is absent.
- Missing `AsNoTracking` is actionable only on proven read-only entity results. Scalar-only projections have nothing to track, but an entity inside a DTO/record is still tracked by default.
- If every reviewed pattern is sound, say that no actionable changes are needed rather than manufacturing a finding.

## Capture SQL and query counts

Use supplied logs and plans first. For an executable investigation, enable command logging to verify query shape and count before and after a change:

```csharp
optionsBuilder.LogTo(Console.WriteLine, LogLevel.Information);
// or set "Microsoft.EntityFrameworkCore.Database.Command": "Information" in appsettings.json
```

Tag a query with `.TagWith("...")` to find it in the log. Count how many statements a slow operation runs, and how many rows each returns, before and after each change.

## Fixes

- [物化边界和可用索引的过滤条件](references/query-shape.md)
- [编译查询、参数化和动态表达式](references/query-plan.md)
- [跟踪、N+1 和关联数据膨胀](references/tracking.md)
- [稳定分页与索引](references/paging.md)
- [批量写入、跟踪状态和上下文并发](references/writes.md)

## Common Pitfalls

| Pitfall | Fix |
|---------|-----|
| Function-wrapped predicate incompatible with an ordinary index | Use a range or an existing indexed normalized/computed value |
| Fixing query composition but ignoring workload index coverage | Match the actual equality/range/order prefix, including convention-created indexes |
| Compiling a query that runs only occasionally | Compile only genuinely hot, high-frequency query shapes |
| Confusing EF translation reuse with database plan reuse | Inspect SQL parameter/literal choices and justify overrides with workload evidence |
| DTO contains entities but is assumed untracked | Inspect the materialized graph, not the outer return type |
| Bulk write followed by tracked arithmetic on stale values | Unify writes and preserve concurrency/atomicity; do not just add a transaction |
| Repeated enumeration of a repository's deferred `IEnumerable` | Compose database aggregates before crossing to local operators |

## References

- [Efficient querying — EF Core](https://learn.microsoft.com/ef/core/performance/efficient-querying)
- [Compiled queries — EF Core](https://learn.microsoft.com/ef/core/performance/advanced-performance-topics#compiled-queries)
- [Force or prevent query parameterization — EF Core 9](https://learn.microsoft.com/ef/core/what-is-new/ef-core-9.0/whatsnew#force-or-prevent-query-parameterization)
- [Parameterization overrides inside compiled queries — EF Core 9](https://learn.microsoft.com/ef/core/what-is-new/ef-core-9.0/breaking-changes)
- [Efficient updating (ExecuteUpdate/ExecuteDelete) — EF Core](https://learn.microsoft.com/ef/core/performance/efficient-updating)
- [Single vs. split queries](https://learn.microsoft.com/ef/core/querying/single-split-queries)
- [Pagination](https://learn.microsoft.com/ef/core/querying/pagination)
- [Indexes](https://learn.microsoft.com/ef/core/modeling/indexes)
