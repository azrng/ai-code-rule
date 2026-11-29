# RULE-20261129-TESTFRAG 测试片段收敛批（待启动）

由 RULE-20261129-FEEDBACK2 批（3.28.0）遗留项整备而来，原档案随批次轮换删除，内容吸收于此：

1. dotnet-layered / dotnet-core-single 内嵌「### 后端测试」节 → include `shared/backend/backend-testing.md`：分层措辞泛化（Service / Application / AppService 按架构命名）、layered 独有「HTTP 冒烟敏感字面量」条并入 shared、数据访问 / Repository 措辞统一，顺带补齐两组合 smoke 条款缺口。
2. 测试框架声明行 8 处 → 抽单行 shared 片段；顺带解决 backend-testing.md 首条与 stack 行在同时 include 的组合产物内重复出现两次的问题。
3. frontend 4 测试片段（testing / test-guidance / frontend-testing-minimal / frontend-testing-desktop）重叠度先查再定。
4. dotnetConsole / dotnetWorker 内嵌测试节留 Tier 2 对应家族批次（非 Web 语义，不直接复用 web 版）。
