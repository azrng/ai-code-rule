  default_ports:
    frontend: 3000 # React + Vite 开发服务器 / 本地开发端口
    backend: 8080 # ASP.NET Core 监听端口
    database_pg: 5432 # PostgreSQL（可选）端口
    database_sqlite: "无端口（默认，文件持久化）"
  api_base_url:
    env_var: "VITE_API_BASE_URL"
    default: "http://localhost:8080"
    rule: "前端所有 API 请求统一读取此环境变量，禁止在代码中硬编码后端地址"
  port_conflict_policy: "端口冲突时优先调整后端监听端口或前端开发服务器端口，并同步更新 .env.example 和前端配置"
