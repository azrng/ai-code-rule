### 组件与模板规范
- 新组件一律 standalone，按需导入指令、组件和管道。用 `inject()`、`input()` / `output()` / `model()`，禁止改写输入对象。
- 模板只展示与转发事件。列表须带 `track` / `trackBy`，派生数据预存字段，禁止绑定返回新对象或数组的 getter / 方法给列表。
- 父子优先用输入和输出，仅无法表达的命令式调用用 `@ViewChild`。复用走组合（子组件、内容投影、服务、无 DOM 纯函数），禁止组件类继承组件类。
- 默认类型化 Reactive Forms，同表单不混用 `ngModel`，提交按钮 loading 且禁用。
- 存量 ≤ 18 沿用域内 NgModule 或 `standalone: true` + `imports`、`*ngIf` / `*ngFor`、`@Input()` / `@Output()`、构造器注入和变更检测策略。可变数据配 `OnPush` 时变更后 `markForCheck()`。
