using System.Text.Json;
using MinGo.CertManager.Core.Services;

namespace MinGo.CertManager.Web.Middleware;

/// <summary>
/// API认证中间件
/// 支持两种凭据：Authorization: ApiKey &lt;key&gt;（API Key）与 Authorization: Bearer &lt;pat&gt;（PAT）
/// </summary>
public class ApiKeyAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private const string AuthorizationHeaderName = "Authorization";
    private const string ApiKeyScheme = "ApiKey";
    private const string BearerScheme = "Bearer";
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="next">下一个中间件</param>
    /// <param name="serviceProvider">服务提供者</param>
    public ApiKeyAuthenticationMiddleware(RequestDelegate next, IServiceProvider serviceProvider)
    {
        _next = next;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// 从 Authorization 头中按 scheme 提取凭据
    /// </summary>
    private static string? ExtractCredential(string? authorizationHeader, string scheme)
    {
        if (string.IsNullOrEmpty(authorizationHeader))
            return null;

        var prefix = scheme + " ";
        if (!authorizationHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        return authorizationHeader[prefix.Length..].Trim();
    }

    /// <summary>
    /// 中间件执行方法
    /// </summary>
    /// <param name="context">HTTP上下文</param>
    /// <returns>任务</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        // 只对外部API路由进行认证：按 segment 精确匹配 /api/external/{action}
        // 使用 segment 数量校验避免 /api/external2 等路径误匹配
        if (context.Request.Path.StartsWithSegments("/api/external", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                // 1. 从 Authorization 头提取凭据（两种 scheme 严格隔离，互不混认）
                var authHeader = context.Request.Headers[AuthorizationHeaderName].FirstOrDefault();
                var pat = ExtractCredential(authHeader, BearerScheme);

                using var scope = _serviceProvider.CreateScope();

                if (!string.IsNullOrEmpty(pat))
                {
                    // 2a. Bearer → 仅校验 PAT
                    var patService = scope.ServiceProvider.GetRequiredService<IPatService>();
                    var isPatValid = await patService.ValidatePatAsync(pat);
                    if (!isPatValid)
                    {
                        await ReturnErrorAsync(context, "AUTH_INVALID_PAT", "无效的访问令牌（PAT）");
                        return;
                    }
                }
                else
                {
                    // 2b. ApiKey → 仅校验 API Key（既有路径）
                    var apiKey = ExtractCredential(authHeader, ApiKeyScheme);
                    if (string.IsNullOrEmpty(apiKey))
                    {
                        await ReturnErrorAsync(context, "AUTH_MISSING_API_KEY", "缺少认证凭据，请使用 Authorization: ApiKey <key> 或 Authorization: Bearer <pat> 格式");
                        return;
                    }

                    var apiKeyService = scope.ServiceProvider.GetRequiredService<IApiKeyService>();
                    var isValid = await apiKeyService.ValidateApiKeyAsync(apiKey);
                    if (!isValid)
                    {
                        await ReturnErrorAsync(context, "AUTH_INVALID_API_KEY", "无效的API Key");
                        return;
                    }
                }

                // TODO: 实现以下功能
                // 4. IP白名单校验
                // 5. 时间戳和Nonce防重放
                // 6. 签名验证
                // 7. 限流

                // 认证通过，继续处理请求
                await _next(context);
            }
            catch (Exception ex)
            {
                await ReturnErrorAsync(context, "AUTH_ERROR", ex.Message);
                return;
            }
        }
        else
        {
            // 非API路由，直接通过
            await _next(context);
        }
    }

    /// <summary>
    /// 返回错误信息
    /// </summary>
    /// <param name="context">HTTP上下文</param>
    /// <param name="code">错误码</param>
    /// <param name="message">错误消息</param>
    /// <returns>任务</returns>
    private async Task ReturnErrorAsync(HttpContext context, string code, string message)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";

        var errorResponse = new
        {
            code = code,
            message = message,
            request_id = Guid.NewGuid().ToString()
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse));
    }
}