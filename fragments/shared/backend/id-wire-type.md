### 雪花 id 线上类型
- 主键为雪花 `long` 时，响应的主键、外键及关联 id（含 `long?`）一律传 JSON 字符串，禁止裸数字或让前端修复精度。DTO 保留原类型，入参兼容字符串与数字。
- 属性转换器须匹配 MVC 实际序列化器。System.Text.Json 用 `Azrng.Core.Json` 的 `LongToStringConverter`，`AddNewtonsoftJson` 用 `Azrng.Core.NewtonsoftJson` 的 `JsonConverterLong` 或 `LongToStringConverter`。也可全局配置 long→string（见 onion-architecture「JSON 序列化」或包 README），项目内只用一种方式。
