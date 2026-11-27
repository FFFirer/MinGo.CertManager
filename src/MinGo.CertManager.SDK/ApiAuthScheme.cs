namespace MinGo.CertManager.SDK;

/// <summary>
/// API 认证方式
/// </summary>
public enum ApiAuthScheme
{
    /// <summary>
    /// API Key（Authorization: ApiKey &lt;key&gt;）
    /// </summary>
    ApiKey,

    /// <summary>
    /// 个人访问令牌（Authorization: Bearer &lt;pat&gt;）
    /// </summary>
    Bearer
}