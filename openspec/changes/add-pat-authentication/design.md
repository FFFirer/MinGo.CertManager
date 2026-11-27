## Context

外部 API(`/api/external/*`)认证现状:`ApiKeyAuthenticationMiddleware` 仅接受 `Authorization: ApiKey <key>`,对 `ApiKeys` 表做 SHA-256 哈希比对 + Status/ExpiresAt 校验。`ApiKey` 实体为 Key+Secret 双凭据形状,其中 Secret 用于「预留的 HMAC 签名」——该能力从未实现(中间件内 TODO 逾一年),Secret 只在签发时展示一次、之后不再参与任何校验。

`ApiKeys.razor`(Admin)负责签发与管理;SDK `ApiClient` 仅支持 `ApiKey` scheme。

explore 阶段结论:PAT 与 ApiKey 是两种凭据形状(GitHub `ghp_` / Gitea token / Cloudflare API Token 均为单 token + Bearer + 只显一次 + 哈希存储),应两种 scheme 并存且严格隔离。方案经收敛,选定**路线 B:独立 `PersonalAccessTokens` 表**。

## Goals / Non-Goals

**Goals:**

- 管理员可在「API Key 管理」页签发 PAT(描述 + 可选过期时间),token 只显一次
- 数据库仅存 token 哈希(SHA-256),明文不落库、不落日志
- `Authorization: Bearer <pat>` 可作为 `/api/external/*` 的认证方式,与 `ApiKey` scheme 并存且互不混认
- PAT 支持禁用 / 启用 / 删除,支持过期,操作即时生效
- SDK 支持以 Bearer 方式调用外部 API

**Non-Goals:**

- 不绑定用户(PAT 与 ApiKey 同为 Admin 统一签发的系统级凭据)
- 不做 Scope / 权限细分(与 ApiKey 同等权限:全部外部 API)
- 不做 IP 白名单与限流(ApiKey 的对应字段同样未在中间件落地,不扩大差距)
- 不落地 HMAC 签名、不改 ApiKey 既有行为与错误码

## Decisions

### 决策 1:独立 `PersonalAccessTokens` 表(路线 B)

新建实体 `PersonalAccessToken`(Id / TokenHash / Description / Status / ExpiresAt / CreatedAt / UpdatedAt / LastUsedAt),不复用 `ApiKeys` 表。

**为什么:** 复用表需要「Secret 为空 = PAT」的隐式约定或「Type 列 + 一张表两种凭据」的混合结构;两类凭据生命周期一致但语义不同,后续 PAT 若扩展 UserId/Scope 不应污染 ApiKey 表。代价是新增一套与 ApiKey 同构的 CRUD(约 +6 文件 +1 迁移),explore 阶段已向用户列明并确认接受。

### 决策 2:令牌格式 `mgp_` + 40 hex

`mgp_` 前缀 + 40 位小写十六进制(20 字节 CSPRNG,即 .NET `RandomNumberGenerator.GetHexString(20)`,160 bit 熵),对齐 GitHub `ghp_` / Gitea 40-hex 形状。前缀使 token 可识别来源,并与 `ak_live_` 明显区分。

### 决策 3:只存 SHA-256 哈希,签发只显一次

与 ApiKey 相同策略:签发后仅存 `TokenHash`,明文仅在签发响应中展示一次。列表展示掩码 `****{last8}`,错误响应与日志不回显 token。

### 决策 4:scheme 严格隔离

中间件按 `Authorization` scheme 分流:

```
ApiKey <key>  → ApiKeys 表校验            (既有路径,行为/错误码不变)
Bearer <pat>  → PersonalAccessTokens 表校验 (新增)
缺失/其它 scheme → 401 AUTH_MISSING_API_KEY (沿用既有错误码,零 breaking)
```

Bearer 校验失败(不存在/禁用/过期)→ 401 `AUTH_INVALID_PAT`。Bearer 携带 ApiKey 值不会通过(PAT 表查不到),反之亦然——两种凭据互不通用。

**替代方案:** 两个 scheme 共用同一哈希查找(不限制类型)→ 看似更省,但凭据来源混认、无法区分,放弃。

### 决策 5:PAT 无 Secret、无额外安全字段

PAT 行不设 Secret 字段。IP 白名单 / 限流不在本次范围(ApiKey 的对应字段也未在中间件落地)。有效期可选,为空表示永不过期,与 ApiKey 表单一致。

### 决策 6:UI 复用「API Key 管理」页,新增 PAT 区块

不新建页面与导航入口。`ApiKeys.razor` 增加「签发 PAT」表单(描述 + 可选过期时间)与 PAT 列表区块(描述 / 掩码 / 状态 / 过期时间 / 最后使用;操作:禁用 / 启用 / 删除)。页面标题调整为「API 凭据管理」,路由 `/api-keys` 不变。

### 决策 7:SDK 构造重载,不改既有签名

`ApiClient` 新增认证模式参数重载:`ApiClient(HttpClient, string credential, ApiAuthScheme scheme)`;既有 `ApiClient(HttpClient, string apiKey)` 保留并映射为 ApiKey 模式,现有调用与测试零改动。

## Risks / Trade-offs

- [PAT 表与 ApiKey 表同构、CRUD 重复] → 接受;换来类型显式、互不污染(决策 1)
- [Bearer 与 ApiKey 权限完全相同,易被误认为 PAT 更弱] → 页面文案与规格明确「与 API Key 同等权限」
- [明文 token 泄露风险] → 仅签发时展示一次 + 只存哈希 + 错误消息不回显
- [缺失 Authorization 头时错误码仍为 AUTH_MISSING_API_KEY] → 沿用既有码避免破坏归档规格场景;仅将消息文案通用化(同时提示两种凭据格式)

## Migration Plan

一次 EF 迁移(新增 `PersonalAccessTokens` 表,无数据迁移):

1. 新增实体 / DbSet / 迁移
2. 新增 Repository / Service + DI 注册
3. 中间件 scheme 分流
4. UI PAT 区块
5. SDK Bearer 模式 + 单元测试
6. 回滚 = 移除实体与迁移,对既有数据零影响

## Open Questions

- 无阻塞项。
