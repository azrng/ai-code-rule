- Redis 仅在项目实际启用 `Common.Cache.Redis` 时才纳入 Compose 编排，并同样补充健康检查或启动等待策略。
- 前端 API 基址通过环境变量配置（基线变量 `VITE_API_BASE_URL`，指向后端服务），变量名与取值以 `design-system.yaml` `api_base_url` 为准，不允许硬编码 <!-- if-feature: design-system -->
- VITE_API_BASE_URL 由项目环境变量配置并指向后端服务，禁止硬编码 API 地址。 <!-- unless-feature: design-system -->
<!-- include: shared/infra/ports-source-of-truth.md -->

---

## Docker 规则

<!-- include: shared/infra/general-requirements.md -->

<!-- include: shared/infra/docker-delivery-web.md -->

<!-- include: shared/infra/docker-multi-arch.md -->

---

<!-- include: shared/infra/pre-commit-regression.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->
