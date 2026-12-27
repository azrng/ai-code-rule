---
name: supabase-postgres-best-practices
description: "排查 PostgreSQL 慢查询、执行计划、索引、连接池、锁等待、膨胀与并发问题，评审表结构或迁移。"
license: MIT
---

# Supabase Postgres Best Practices

先确认数据库版本、实际提供方和项目的迁移、命名与权限约定。普通 PostgreSQL 不套用 Supabase 的 auth、角色、连接池地址或扩展配置。示例数字仅作说明，索引建议需结合基数、读写比例和现有索引。

慢查询先收集脱敏 SQL、参数分布和已有计划，按需参考 [计划](references/monitor-explain-analyze.md)、[统计](references/monitor-pg-stat-statements.md) 和 [复合索引](references/query-composite-indexes.md)。优先普通 EXPLAIN。ANALYZE 会执行语句，写操作、有副作用的函数和高成本查询应在可控隔离环境验证。不要直接执行示例 DDL、授权或运维命令。给出方案时列验证指标、写入成本与回滚路径。


Comprehensive performance optimization guide for Postgres, maintained by Supabase. Contains rules across 8 categories, prioritized by impact to guide automated query optimization and schema design.

## When to Apply

Reference these guidelines when:
- Writing SQL queries or designing schemas
- Implementing indexes or query optimization
- Reviewing database performance issues
- Configuring connection pooling or scaling
- Optimizing for Postgres-specific features
- Working with Row-Level Security (RLS)

## Rule Categories by Priority

| Priority | Category | Impact | Prefix |
|----------|----------|--------|--------|
| 1 | Query Performance | CRITICAL | `query-` |
| 2 | Connection Management | CRITICAL | `conn-` |
| 3 | Security & RLS | CRITICAL | `security-` |
| 4 | Schema Design | HIGH | `schema-` |
| 5 | Concurrency & Locking | MEDIUM-HIGH | `lock-` |
| 6 | Data Access Patterns | MEDIUM | `data-` |
| 7 | Monitoring & Diagnostics | LOW-MEDIUM | `monitor-` |
| 8 | Advanced Features | LOW | `advanced-` |

## How to Use

Read individual rule files for detailed explanations and SQL examples:

```
references/query-missing-indexes.md
references/query-partial-indexes.md
references/_sections.md
```

Each rule file contains:
- Brief explanation of why it matters
- Incorrect SQL example with explanation
- Correct SQL example with explanation
- Optional EXPLAIN output or metrics
- Additional context and references
- Supabase-specific notes (when applicable)

## References

- https://www.postgresql.org/docs/current/
- https://supabase.com/docs
- https://wiki.postgresql.org/wiki/Performance_Optimization
- https://supabase.com/docs/guides/database/overview
- https://supabase.com/docs/guides/auth/row-level-security
