### 数据库迁移规则
- 接入数据库即在骨架阶段装配 `Azrng.SqlMigration`、脚本目录与自动迁移入口，即使暂无实体或业务 SQL 也不得延后。不使用 EF Core Code-First Migrations。
- 分层模板用 `Service/MigrationSql/` 和 `Service.csproj`，其余按项目目录结构。
<!-- include: shared/backend/sql-migration.md -->
- 存量脚本暂不能迁出时，必须用 `StaticFileOptions` 收窄静态根排除脚本，或在无前端资源时移除 `UseDefaultFiles` / `UseStaticFiles`。
- 默认按迁移名设置迁移锁，仅用户明确单实例且不扩副本可省。已有 Redis 用 `AddRedisLockProvider(连接串)`（`Azrng.DistributeLock.Redis`），否则用 `AddDbLockProvider(同库连接串)`（`Azrng.DistributeLock.PostgreSql` 自动建锁表）。
- `SqlMigrationOption.LockProvider` 中 `ILockProvider.LockAsync` 返回 null 必须 `?? throw`，禁止无锁继续。并发启动显式延长等待以便排队，锁有效期须覆盖长脚本。
