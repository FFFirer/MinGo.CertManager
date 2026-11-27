## 1. 数据模型与迁移

- [x] 1.1 新增 `PersonalAccessToken` 实体（Core/Entities，字段：Id / TokenHash / Description / Status / ExpiresAt / CreatedAt / UpdatedAt / LastUsedAt）
- [x] 1.2 `ApplicationDbContext` 注册 `PersonalAccessTokens` DbSet
- [x] 1.3 生成 EF 迁移并确认脚本仅新增一张表

## 2. 仓储与服务

- [x] 2.1 新增 `IPatRepository` / `PatRepository`（创建 / 按 TokenHash 查询 / 列表 / 按 ID 查询 / 更新 / 删除 / 更新最后使用时间）
- [x] 2.2 新增 `IPatService` / `PatService`：`CreatePatAsync`（`mgp_` + 40 hex、只存哈希）、`ValidatePatAsync`（存在 / 启用 / 未过期 + 更新 LastUsedAt）、`GetAllPatsAsync`（掩码）、`DisablePatAsync` / `EnablePatAsync` / `DeletePatAsync`
- [x] 2.3 `Program.cs` 注册 PAT 仓储与服务

## 3. 认证中间件

- [x] 3.1 `ApiKeyAuthenticationMiddleware` 按 scheme 分流：`Bearer` → PAT 校验；`ApiKey` → 既有路径（行为不变）
- [x] 3.2 PAT 校验失败返回 401 + `AUTH_INVALID_PAT`；缺失头沿用 `AUTH_MISSING_API_KEY`（错误消息文案通用化）

## 4. 管理页面

- [x] 4.1 `ApiKeys.razor` 新增「签发 PAT」表单（描述 + 可选过期时间），签发后明文仅展示一次
- [x] 4.2 新增 PAT 列表区块（描述 / 掩码 / 状态 / 过期 / 最后使用；禁用 / 启用 / 删除）；页面标题与描述调整

## 5. SDK

- [x] 5.1 `ApiClient` 新增认证模式与构造重载（Bearer），既有构造签名保持不变
- [x] 5.2 SDK 测试：Bearer 头发送、ApiKey 模式回归

## 6. 测试与验证

- [x] 6.1 `PatService` 单元测试：签发格式、哈希存储、过期 / 禁用失效、掩码
- [x] 6.2 中间件 scheme 分流测试（有效 PAT / 无效 PAT / 凭据混认 401）
- [x] 6.3 全量构建与测试通过；手测签发 → Bearer 调用 → 禁用 / 删除后 401
