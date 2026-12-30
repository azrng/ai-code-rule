### 目标架构
- 默认每处仅一份 x86_64（amd64）`Dockerfile`。仅用户明确要求 arm64 或已有 `Dockerfile.arm64v8` 时维护双份。
- 两份仅允许同源基础镜像 tag 不同（x86_64 默认、arm64 对应 tag），builder 和 runtime 的 `FROM` 同步替换。其余逐行一致，含依赖、构建参数与运行配置，改任一份必须同步另一份。
- 只验证本机架构。无 Docker 时只生成并说明未验证。
