### 默认端口
| 服务 | 端口 |
| --- | --- |
| 前端（React，开发服务器） | 3000 |
| 后端（.NET） | 8080 |
| 数据库（PostgreSQL） | 5432 |
| 缓存（Redis，启用时） | 6379 |

- 数据库连接串通过环境变量注入（如 `ConnectionStrings__Default`），不得硬编码
