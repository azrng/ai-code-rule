### Zustand 状态管理规范
- 在 `src/stores/` 按业务域用 `create` 定义 `use[Domain]Store`。用 set 配合 immer 中间件做不可变更新，异步在 store actions 或组件中用 async/await。
