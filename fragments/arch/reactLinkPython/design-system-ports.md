  default_ports:
    frontend: 3000 # React 开发服务器 / 容器内端口
    backend: 8000 # FastAPI（uvicorn）/ 容器内端口
    database: 5432 # PostgreSQL / 容器内端口
  api_base_url:
    env_var: "VITE_API_BASE_URL"
    default: "http://localhost:8000"
    rule: "前端所有 API 请求统一读取此环境变量，禁止在代码中硬编码后端地址"
  port_conflict_policy: "宿主机端口冲突时，优先调整 docker-compose.yml 中的宿主机映射端口，容器内端口保持不变，并同步更新 .env.example 和前端配置"
