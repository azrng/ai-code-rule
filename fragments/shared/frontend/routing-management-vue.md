### 路由管理规范
- `src/router/routes.ts` 集中配置并按业务命名，守卫统一放 `src/router/index.ts`。
- 跳转用 `router.push` / `router.replace`，取参用 `useRoute().params` / `useRoute().query`。
