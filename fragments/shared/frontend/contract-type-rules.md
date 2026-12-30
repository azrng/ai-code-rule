### 契约类型建模
- 可能超过 JS 安全整数上限（2^53-1）的 `long`、雪花 id 等一律传字符串，前端用 `string`，禁用 `number`、`Number()` 和 `parseInt`。契约未写明时先按 `string` 建模并请提供方补充字符串序列化约定。
