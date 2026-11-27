## ADDED Requirements

### Requirement: PAT 签发

管理员 SHALL 能够在管理页面签发 PAT,系统仅存储其哈希值。

- PAT 格式 SHALL 为 `mgp_` 前缀 + 40 位十六进制字符
- PAT 明文 SHALL 仅在签发时展示一次
- 数据库 SHALL 仅存储 SHA-256 哈希,明文不写入日志或任何持久化存储
- PAT SHALL 支持可选过期时间,未设置时长期有效

#### Scenario: 签发 PAT

- **WHEN** 管理员在管理页面提交描述与可选过期时间
- **THEN** 系统生成 `mgp_` 前缀的 PAT 并展示一次
- **AND** 数据库仅保存其 SHA-256 哈希
- **AND** 页面列表仅显示掩码

### Requirement: PAT 认证

系统 SHALL 接受 `Authorization: Bearer <pat>` 作为 `/api/external/*` 路径的认证方式,并与既有 API Key 认证并存。

- Bearer 凭据 SHALL 仅与 PAT 表匹配,不与 API Key 表互通
- PAT 不存在、已禁用或已过期时 SHALL 返回 HTTP 401 与错误码 `AUTH_INVALID_PAT`
- 缺少 Authorization 头时 SHALL 沿用既有错误码 `AUTH_MISSING_API_KEY`

#### Scenario: 携带有效 PAT 的请求

- **WHEN** 请求到达 `/api/external/*` 且 `Authorization` 头为 `Bearer <valid_pat>`
- **THEN** 中间件通过认证
- **AND** 请求继续处理

#### Scenario: 无效或已禁用的 PAT

- **WHEN** `Authorization` 头为 `Bearer`,但 PAT 不存在、已禁用或已过期
- **THEN** 中间件返回 HTTP 401
- **AND** 返回 JSON 错误码 `AUTH_INVALID_PAT`

#### Scenario: 凭据类型互不混认

- **WHEN** 请求以 `Bearer` 携带 API Key 值,或以 `ApiKey` scheme 携带 PAT 值
- **THEN** 中间件返回 HTTP 401,认证不通过

### Requirement: PAT 生命周期管理

管理员 SHALL 能够查看、禁用、启用与删除已签发的 PAT。

- 列表 SHALL 显示描述、掩码、状态、过期时间与最后使用时间,不显示明文
- 禁用或过期的 PAT SHALL 立即失效
- 删除后 PAT SHALL 不可恢复,对应令牌立即失效

#### Scenario: 禁用 PAT 后立即失效

- **WHEN** 管理员禁用某个 PAT
- **THEN** 该 PAT 的后续请求 SHALL 返回 HTTP 401 与错误码 `AUTH_INVALID_PAT`

#### Scenario: 过期 PAT 失效

- **WHEN** PAT 已过其过期时间
- **THEN** 该 PAT 的请求 SHALL 返回 HTTP 401 与错误码 `AUTH_INVALID_PAT`

### Requirement: SDK Bearer 支持

SDK SHALL 支持以 `Authorization: Bearer <pat>` 调用外部 API,同时保持既有 `ApiKey` 模式不变。

#### Scenario: Bearer 模式发送请求

- **WHEN** 调用方以 Bearer 模式构造 SDK 客户端
- **THEN** SDK 对每个请求 SHALL 添加 `Authorization: Bearer <pat>` 头

#### Scenario: ApiKey 模式行为不变

- **WHEN** 调用方使用既有构造方式
- **THEN** SDK SHALL 继续发送 `Authorization: ApiKey <key>` 头
