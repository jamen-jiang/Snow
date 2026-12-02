using Microsoft.EntityFrameworkCore;
using Snow.Domain.Entities;
using Snow.Domain.Repositories;

namespace Snow.Domain.Repositories.EntityFrameworkCore;

/// <summary>
/// EF Core 仓储契约(对齐 ABP 的 <c>IEfCoreRepository</c>):
/// <para>把底层 <see cref="DbContext"/> 与 <see cref="DbSet{TEntity}"/> 交出去, 给抽象仓储覆盖不到的
/// EF 独有能力(原生 SQL、<c>ExecuteUpdateAsync</c>、<c>AsSplitQuery</c> 等)留一个出口。
/// 要用它就得引用本包, "这里绑死了 EF" 在项目文件里看得见。</para>
/// <para>只保留异步版本; ABP 里那两个已过时的同步属性 <c>DbContext</c> / <c>DbSet</c> 不再带入。</para>
/// </summary>
/// <typeparam name="TEntity">实体类型</typeparam>
public interface IEfCoreRepository<TEntity> : IRepository<TEntity>
    where TEntity : class, IEntity
{
    /// <summary>
    /// 取底层 EF Core 上下文
    /// </summary>
    /// <returns>上下文实例</returns>
    Task<DbContext> GetDbContextAsync();

    /// <summary>
    /// 取实体集合
    /// </summary>
    /// <returns>实体集合</returns>
    Task<DbSet<TEntity>> GetDbSetAsync();
}
