### 路由管理规范
- `src/app/app.routes.ts` 用 `provideRouter`，域内 `<domain>.routes.ts` 经 `loadChildren` / `loadComponent` 懒加载，页面组件不进首屏包。
- 守卫用 `CanActivateFn` / `CanMatchFn` / `CanDeactivateFn`，权限与菜单可见性在守卫和路由 `data` 声明，页面不重复判断。
- 语义路径用小写 kebab-case，跳转用 `routerLink` / `Router.navigateByUrl`，取参用 `withComponentInputBinding()` 绑定 `input()` 或读 `ActivatedRoute`。
- 离开确认、保活（`RouteReuseStrategy`）等全局策略集中注册并注明触发条件。存量 ≤ 18 沿用 `RouterModule.forRoot` / `forChild` 和既有守卫，不批量迁移。
