using Microsoft.EntityFrameworkCore;
using MinGo.CertManager.Core.Entities;
using MinGo.CertManager.Infrastructure.Data;

namespace MinGo.CertManager.Infrastructure.Repositories;

/// <summary>
/// 个人访问令牌（PAT）仓库实现
/// </summary>
public class PatRepository : IPatRepository
{
    private readonly ApplicationDbContext _context;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="context">数据库上下文</param>
    public PatRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// 创建PAT
    /// </summary>
    /// <param name="pat">PAT实体</param>
    /// <returns>创建的PAT</returns>
    public async Task<PersonalAccessToken> CreateAsync(PersonalAccessToken pat)
    {
        _context.PersonalAccessTokens.Add(pat);
        await _context.SaveChangesAsync();
        return pat;
    }

    /// <summary>
    /// 根据ID获取PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>PAT实体</returns>
    public async Task<PersonalAccessToken?> GetByIdAsync(long id)
    {
        return await _context.PersonalAccessTokens.FindAsync(id);
    }

    /// <summary>
    /// 根据令牌哈希获取PAT
    /// </summary>
    /// <param name="tokenHash">令牌哈希值</param>
    /// <returns>PAT实体</returns>
    public async Task<PersonalAccessToken?> GetByTokenHashAsync(string tokenHash)
    {
        return await _context.PersonalAccessTokens.FirstOrDefaultAsync(p => p.TokenHash == tokenHash);
    }

    /// <summary>
    /// 获取所有PAT
    /// </summary>
    /// <returns>PAT列表</returns>
    public async Task<List<PersonalAccessToken>> GetAllAsync()
    {
        return await _context.PersonalAccessTokens.ToListAsync();
    }

    /// <summary>
    /// 更新PAT
    /// </summary>
    /// <param name="pat">PAT实体</param>
    /// <returns>更新后的PAT</returns>
    public async Task<PersonalAccessToken> UpdateAsync(PersonalAccessToken pat)
    {
        pat.UpdatedAt = DateTime.UtcNow;
        _context.PersonalAccessTokens.Update(pat);
        await _context.SaveChangesAsync();
        return pat;
    }

    /// <summary>
    /// 删除PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否删除成功</returns>
    public async Task<bool> DeleteAsync(long id)
    {
        var pat = await _context.PersonalAccessTokens.FindAsync(id);
        if (pat == null)
        {
            return false;
        }

        _context.PersonalAccessTokens.Remove(pat);
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// 更新PAT的最后使用时间
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否更新成功</returns>
    public async Task<bool> UpdateLastUsedAsync(long id)
    {
        var pat = await _context.PersonalAccessTokens.FindAsync(id);
        if (pat == null)
        {
            return false;
        }

        pat.LastUsedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }
}