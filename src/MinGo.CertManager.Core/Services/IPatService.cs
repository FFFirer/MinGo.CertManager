namespace MinGo.CertManager.Core.Services;

/// <summary>
/// 个人访问令牌（PAT）服务接口
/// </summary>
public interface IPatService
{
    /// <summary>
    /// 签发PAT
    /// </summary>
    /// <param name="description">描述</param>
    /// <param name="expiresAt">过期时间</param>
    /// <returns>PAT明文和ID</returns>
    Task<(string Token, long Id)> CreatePatAsync(string description, DateTime? expiresAt = null);

    /// <summary>
    /// 验证PAT（存在、启用且未过期）
    /// </summary>
    /// <param name="token">PAT明文</param>
    /// <returns>验证结果</returns>
    Task<bool> ValidatePatAsync(string token);

    /// <summary>
    /// 获取所有PAT
    /// </summary>
    /// <returns>PAT列表</returns>
    Task<List<PatInfo>> GetAllPatsAsync();

    /// <summary>
    /// 删除PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否删除成功</returns>
    Task<bool> DeletePatAsync(long id);

    /// <summary>
    /// 禁用PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否禁用成功</returns>
    Task<bool> DisablePatAsync(long id);

    /// <summary>
    /// 启用PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否启用成功</returns>
    Task<bool> EnablePatAsync(long id);
}

/// <summary>
/// PAT信息
/// </summary>
public class PatInfo
{
    /// <summary>
    /// ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 令牌掩码（仅显示后8位）
    /// </summary>
    public string TokenMask { get; set; } = string.Empty;

    /// <summary>
    /// 描述
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 过期时间
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// 最后使用时间
    /// </summary>
    public DateTime? LastUsedAt { get; set; }
}