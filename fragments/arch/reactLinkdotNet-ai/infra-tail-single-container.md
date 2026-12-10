## 单容器装配规则

- 仓库只保留一份多阶段 `Dockerfile`：builder 阶段构建前端，产物复制进后端运行镜像，不维护前端独立镜像
- 容器内单端口（后端监听端口）同时服务静态资源与 API，`EXPOSE` 与 Compose 映射只保留该端口；端口取值以 `design-system.yaml` `default_ports.backend` 为准（基线值见「默认端口」表），应用监听、`EXPOSE` 与映射三处一致 <!-- if-feature: design-system -->
- 容器内单端口同时服务静态资源与 API。应用监听、Dockerfile EXPOSE 与 Compose 映射三处一致，端口按现有部署配置或上表基线确定。 <!-- unless-feature: design-system -->
- 镜像构建阶段不注入绝对 API 地址（生产请求走同源相对路径）；项目请求层确需基址配置时，配置方式与取值以 `design-system.yaml` `api_base_url` 为准——构建期变量在镜像构建阶段传入，运行时环境变量改变不了已构建的前端产物 <!-- if-feature: design-system -->
- 生产请求走同源相对路径。前端确需构建期变量时，在镜像构建阶段注入，运行时变量不会改变已构建的前端产物。 <!-- unless-feature: design-system -->

---

## Docker 规则

<!-- include: shared/infra/general-requirements.md -->
- 部署链路要可追踪
- SQLite 默认场景下，数据文件通过卷挂载持久化，避免写进容器可写层

<!-- include: shared/infra/docker-delivery-web.md -->
- 模型对接配置的新增或修改同样触发上述容器化验证；验证清单额外包括：模型调用链路是否可达（密钥已注入，非真实业务调用可通过健康检查 / 日志确认配置加载）

<!-- include: shared/infra/docker-multi-arch.md -->

<!-- include: shared/infra/pre-commit-regression.md -->

<!-- include: shared/no-test-fallback.md -->

---
