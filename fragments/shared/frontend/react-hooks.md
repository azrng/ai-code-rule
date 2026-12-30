### React Hooks 规范
- 只用函数组件 + Hooks，禁用 class。状态用 `useState`，复杂状态用 `useReducer`，计算用 `useMemo`，回调缓存用 `useCallback`。
- 副作用用 `useEffect`，返回函数负责清理。复用逻辑封装为 `hooks/` 下的 `useXxx`。
