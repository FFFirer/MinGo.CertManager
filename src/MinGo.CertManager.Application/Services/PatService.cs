using System.Security.Cryptography;
using System.Text;
using MinGo.CertManager.Core.Entities;
using MinGo.CertManager.Core.Services;
using MinGo.CertManager.Infrastructure.Repositories;

namespace MinGo.CertManager.Application.Services;

/// <summary>
/// 个人访问令牌（PAT）服务实现
/// </summary>
public class PatService : IPatService
{
    private const string TokenPrefix = "mgp_";
    private readonly IPatRepository _patRepository;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="patRepository">PAT仓库</param>
    public PatService(IPatRepository patRepository)
    {
        _patRepository = patRepository;
    }

    /// <summary>
    /// 签发PAT
    /// </summary>
    /// <param name="description">描述</param>
    /// <param name="expiresAt">过期时间</param>
    /// <returns>PAT明文和ID</returns>
    public async Task<(string Token, long Id)> CreatePatAsync(string description, DateTime? expiresAt = null)
    {
        // 40 位十六进制 = 20 字节随机数，160 bit 熵
        var token = TokenPrefix + RandomNumberGenerator.GetHexString(40, lowercase: true);

        // 仅存储哈希值，不存储明文
        var pat = new PersonalAccessToken
        {
            TokenHash = ComputeHash(token),
            Description = description,
            Status = 1, // 1=正常
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var created = await _patRepository.CreateAsync(pat);
        return (token, created.Id);
    }

    /// <summary>
    /// 验证PAT（存在、启用且未过期）
    /// </summary>
    /// <param name="token">PAT明文</param>
    /// <returns>验证结果</returns>
    public async Task<bool> ValidatePatAsync(string token)
    {
        var pat = await _patRepository.GetByTokenHashAsync(ComputeHash(token));
        if (pat == null)
        {
            return false;
        }

        if (pat.Status != 1)
        {
            return false;
        }

        if (pat.ExpiresAt.HasValue && pat.ExpiresAt.Value < DateTime.UtcNow)
        {
            return false;
        }

        await _patRepository.UpdateLastUsedAsync(pat.Id);
        return true;
    }

    /// <summary>
    /// 获取所有PAT
    /// </summary>
    /// <returns>PAT列表</returns>
    public async Task<List<PatInfo>> GetAllPatsAsync()
    {
        var pats = await _patRepository.GetAllAsync();
        return pats.Select(pat => new PatInfo
        {
            Id = pat.Id,
            TokenMask = MaskToken(pat.TokenHash),
            Description = pat.Description,
            Status = pat.Status,
            CreatedAt = pat.CreatedAt,
            ExpiresAt = pat.ExpiresAt,
            LastUsedAt = pat.LastUsedAt
        }).ToList();
    }

    /// <summary>
    /// 删除PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否删除成功</returns>
    public async Task<bool> DeletePatAsync(long id)
    {
        return await _patRepository.DeleteAsync(id);
    }

    /// <summary>
    /// 禁用PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否禁用成功</returns>
    public async Task<bool> DisablePatAsync(long id)
    {
        var pat = await _patRepository.GetByIdAsync(id);
        if (pat == null)
        {
            return false;
        }

        pat.Status = 0; // 0=禁用
        await _patRepository.UpdateAsync(pat);
        return true;
    }

    /// <summary>
    /// 启用PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否启用成功</returns>
    public async Task<bool> EnablePatAsync(long id)
    {
        var pat = await _patRepository.GetByIdAsync(id);
        if (pat == null)
        {
            return false;
        }

        pat.Status = 1; // 1=正常
        await _patRepository.UpdateAsync(pat);
        return true;
    }

    /// <summary>
    /// 计算SHA-256哈希值
    /// </summary>
    /// <param name="input">输入字符串</param>
    /// <returns>哈希值</returns>
    private static string ComputeHash(string input)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
    }

    /// <summary>
    /// 掩码令牌
    /// </summary>
    /// <param name="tokenHash">令牌哈希值</param>
    /// <returns>掩码后的令牌</returns>
    private static string MaskToken(string tokenHash)
    {
        return tokenHash.Length >= 8 ? $"****{tokenHash[^8..]}" : "****";
    }
}