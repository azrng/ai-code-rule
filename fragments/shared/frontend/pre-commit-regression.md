### 提交前最小回归
<!-- include: shared/common/regression-baseline.md -->
- 改 TypeScript 源码，提交前必须通过现有类型检查（如 `tsc --noEmit`、`vue-tsc` 或包含类型检查的 `npm run build`，以仓库脚本为准），微调也不例外。类型检查不能替代 smoke test。
- 改页面、路由、表单或交互，至少对受影响页面或组件做一次 smoke test 或交互验证。涉及共享组件、布局或状态流转，优先验证影响最大的页面，不能只看局部。
- 修改少于 10 行且不影响逻辑时（如文案、颜色、间距微调），可不补自动化测试。仍须确认关键状态、布局和核心交互未回退。
