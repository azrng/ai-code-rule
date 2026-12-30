### 状态与变更检测规范
- 局部用 `signal`，派生一律 `computed`，仅副作用用 `effect`。共享用按域分文件的 `providedIn: 'root'` 信号服务 Store，持有 signal / computed，对外 `asReadonly()`，只经 Store 方法修改。
- 异步结果写 signal，销毁时用 `takeUntilDestroyed` / `DestroyRef` 中止未完成请求。zone.js 下非 Angular 渲染的第三方库在 `NgZone.runOutsideAngular` 挂载并接收高频事件，回写一律用 signal。
- 存量 ≤ 18（zone.js）模板优先 `| async`。手动订阅必须 `takeUntil(this.destroy$)` 且 `ngOnDestroy` 中 `next()` + `complete()`，不得遗留订阅。共享用根服务 + `shareReplay(1)` 或 `BehaviorSubject`，新组件优先 `ChangeDetectionStrategy.OnPush`。
