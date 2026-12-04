  default_ports:
    frontend: 3000 # React + Vite 开发服务器端口（仅本地开发，生产不单独部署前端）
    backend: 8080 # ASP.NET Core / 容器内端口（生产同进程供静态与 API）
    database_pg: 5432 # PostgreSQL（可选）/ 容器内端口
    database_sqlite: "无端口（默认，文件卷挂载持久化）"
  api_base_url:
    env_var: "VITE_API_BASE_URL"
    default: "http://localhost:8080"
    rule: "开发环境前端 API 请求统一读取此环境变量，禁止在代码中硬编码后端地址；生产构建后由后端同进程同端口供静态与 API，前端请求走同源相对路径"
  port_conflict_policy: "宿主机端口冲突时，优先调整 docker-compose.yml 中的宿主机映射端口，容器内端口保持不变，并同步更新 .env.example 和前端配置"
