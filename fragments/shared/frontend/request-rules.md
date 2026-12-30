### 请求规则
- 请求统一封装在 `src/api/`，按 `getXxx`、`createXxx`、`updateXxx`、`deleteXxx` 命名。禁止组件直调后端，业务常量不散落页面。
- 统一配置 Axios 实例，拦截器处理 token 与错误。
