### 路由管理规范
- `src/router/routes.tsx` 集中配置语义路径。按栈版本用 React Router `createBrowserRouter` + `RouterProvider`（6.4 起），锁定版本不支持则沿用旧写法，不为此升级。
- 守卫用 `loader` 或 `ProtectedRoute` 包裹，跳转用 `useNavigate()`，取参用 `useParams()`、`useSearchParams()`。
