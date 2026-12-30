- Redis 仅在项目实际启用 `Common.Cache.Redis` 时才纳入 Compose 编排，并同样补充健康检查或启动等待策略。
<!-- include: shared/infra/ports-source-of-truth.md -->
- 容器部署还须交叉核对 Dockerfile `EXPOSE` 和 Compose / chart 的实际映射。

---

<!-- include: shared/infra/single-container.md -->

---

<!-- include: shared/skeletons/web-dotnet/infra-docker.md -->
