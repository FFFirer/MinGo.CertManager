using MinGo.CertManager.Core.Entities;

namespace MinGo.CertManager.Infrastructure.Repositories;

/// <summary>
/// 个人访问令牌（PAT）仓库接口
/// </summary>
public interface IPatRepository
{
    /// <summary>
    /// 创建PAT
    /// </summary>
    /// <param name="pat">PAT实体</param>
    /// <returns>创建的PAT</returns>
    Task<PersonalAccessToken> CreateAsync(PersonalAccessToken pat);

    /// <summary>
    /// 根据ID获取PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>PAT实体</returns>
    Task<PersonalAccessToken?> GetByIdAsync(long id);

    /// <summary>
    /// 根据令牌哈希获取PAT
    /// </summary>
    /// <param name="tokenHash">令牌哈希值</param>
    /// <returns>PAT实体</returns>
    Task<PersonalAccessToken?> GetByTokenHashAsync(string tokenHash);

    /// <summary>
    /// 获取所有PAT
    /// </summary>
    /// <returns>PAT列表</returns>
    Task<List<PersonalAccessToken>> GetAllAsync();

    /// <summary>
    /// 更新PAT
    /// </summary>
    /// <param name="pat">PAT实体</param>
    /// <returns>更新后的PAT</returns>
    Task<PersonalAccessToken> UpdateAsync(PersonalAccessToken pat);

    /// <summary>
    /// 删除PAT
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否删除成功</returns>
    Task<bool> DeleteAsync(long id);

    /// <summary>
    /// 更新PAT的最后使用时间
    /// </summary>
    /// <param name="id">PAT ID</param>
    /// <returns>是否更新成功</returns>
    Task<bool> UpdateLastUsedAsync(long id);
}