### 多架构镜像（arm64）
- 仓库每处 `Dockerfile` 配兄弟文件 `Dockerfile.arm64v8`：两份除架构差异行外逐行一致，差异仅基础镜像 tag（x86_64 默认 tag 与同源仓库 arm64 tag），builder 与 runtime 阶段的 `FROM` 同步替换
- 修改任一份 `Dockerfile` 时必须同步修改另一份（含依赖、构建参数与运行配置），禁止只改一份
- 构建验证只执行本机架构对应的一份；本机无 Docker 时只生成不验证，并向用户说明
