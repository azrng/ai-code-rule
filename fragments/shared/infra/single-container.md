## 单容器装配规则
- 开发环境通过环境变量设置 API 基址（默认 `VITE_API_BASE_URL`），变量名和取值遵循 `design-system.yaml` 的 `api_base_url`，不得硬编码。 <!-- if-feature: design-system -->
- 开发环境通过项目环境变量设置 API 基址（默认 `VITE_API_BASE_URL`）。 <!-- unless-feature: design-system -->
- 每个目标架构只保留一份仓库级多阶段 `Dockerfile`。在 builder 构建前端，产物复制进后端运行镜像，不建独立前端镜像。
- 静态资源与 API 同进程共用后端唯一端口，监听、`EXPOSE` 和 Compose 映射一致。取 `design-system.yaml` 的 `default_ports.backend`，旧版兼容同组 `backend_container`，勿用 `backend_dev`。两键冲突或与实际监听不符时，核对启动配置、Dockerfile 和部署映射，确认后再统一，禁止用模板默认值覆盖。 <!-- if-feature: design-system -->
- 静态资源与 API 同进程共用后端唯一端口，监听、`EXPOSE` 和 Compose 映射一致。按部署配置或上表基线取值。 <!-- unless-feature: design-system -->
- 生产用同源相对路径，构建时不注入绝对 API 地址。前端确需基址时按 `design-system.yaml` 的 `api_base_url` 配置。 <!-- if-feature: design-system -->
- 生产用同源相对路径，构建时不注入绝对 API 地址。 <!-- unless-feature: design-system -->
- 前端构建期变量须在镜像构建时传入，运行时变量不能改写已构建产物。未注入开发变量时，请求层使用空基址。
