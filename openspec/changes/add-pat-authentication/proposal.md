## Why

外部 API(`/api/external/*`)目前只有一种认证方式:`Authorization: ApiKey <key>`。`ApiKey` 是 Key+Secret 双凭据形状,其中 Secret 预留给 HMAC 签名——该能力从未落地,实际认证只依赖 Key 本身。GitHub / Gitea / Cloudflare 式的 PAT(Personal Access Token)是另一种业界标准形状:单 token、`Bearer` 传输、签发后只显一次、哈希存储、可禁用可过期。

需要增加 PAT 签发与认证,使其成为访问外部 API 的第二种认证方式,与既有 API Key 认证并存。

explore 阶段已收敛,选定**路线 B:独立 `PersonalAccessTokens` 表**,不混装进 `ApiKeys` 表。

## What Changes

- 新增 `PersonalAccessToken` 实体与 `PersonalAccessTokens` 表(一次 EF 迁移)
- 新增 PAT 服务:签发 `mgp_` + 40 hex 令牌(20 字节 CSPRNG),数据库仅存 SHA-256 哈希,明文只显一次
- 认证中间件按 `Authorization` scheme 分流:`ApiKey <key>` 走既有路径(行为与错误码不变);`Bearer <pat>` 走 PAT 校验,校验失败返回新错误码 `AUTH_INVALID_PAT`
- 「API Key 管理」页新增 PAT 区块:签发(描述 + 可选过期时间)、列表(掩码/状态/过期/最后使用)、禁用/启用/删除
- SDK `ApiClient` 支持 Bearer 模式(新增构造重载,既有签名不变)
- 单元测试:签发格式与哈希存储、过期/禁用失效、scheme 严格隔离、SDK Bearer 头

**不做**:PAT 绑定用户、权限细分(Scope)、IP 白名单与限流、HMAC Secret 落地

## Capabilities

### New Capabilities

- `pat-auth`: PAT 签发与 Bearer 认证机制,与既有 API Key 认证并存于 `/api/external/*`

### Modified Capabilities

（无 —— `api-key-auth` 已归档,其场景与错误码在本次变更中保持不变,仅中间件实现层增加 scheme 分流)

## Impact

- **Core**:新增 `PersonalAccessToken` 实体、`IPatService` 契约与 `PatInfo` 模型
- **Infrastructure**:`ApplicationDbContext` 新增 `PersonalAccessTokens` DbSet;EF 迁移;新增 `IPatRepository` / `PatRepository`
- **Application**:新增 `PatService`(签发/校验/列表/禁用/启用/删除)
- **Web**:`ApiKeyAuthenticationMiddleware` 增加 Bearer 分流;`ApiKeys.razor` 增加 PAT 区块;`Program.cs` DI 注册
- **SDK**:`ApiClient` 增加 Bearer 认证模式(构造重载)
- **测试**:`PatService` 单元测试、中间件 scheme 分流测试、SDK Bearer 头测试
