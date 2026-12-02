using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using Snow.Domain.Entities;
using Snow.EntityFrameworkCore;
using Snow.Exceptions;

namespace Snow.Domain.Repositories.EntityFrameworkCore;

/// <summary>
/// EF Core 仓储实现(对齐 ABP 的 <c>EfCoreRepository</c>):
/// <para>上下文按服务作用域共享, 写操作默认不保存, <c>autoSave</c> 为 true 时立即提交。</para>
/// </summary>
/// <typeparam name="TDbContext">上下文类型</typeparam>
/// <typeparam name="TEntity">实体类型</typeparam>
public class EfCoreRepository<TDbContext, TEntity> :
    IRepository<TEntity>,
    IEfCoreRepository<TEntity>
    where TDbContext : ISnowDbContext
    where TEntity : class, IEntity
{
    private readonly IDbContextProvider<TDbContext> _dbContextProvider;

    /// <inheritdoc />
    /// <remarks>setter 是 protected: 只读仓储由登记方用反射置为 false(对齐 ABP 的 <c>BasicRepositoryBase</c>)。</remarks>
    public bool? IsChangeTrackingEnabled { get; protected set; }

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="dbContextProvider">上下文提供器</param>
    public EfCoreRepository(IDbContextProvider<TDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider ?? throw new ArgumentNullException(nameof(dbContextProvider));
    }

    /// <summary>
    /// 取当前作用域的上下文
    /// </summary>
    /// <returns>上下文实例</returns>
    protected virtual Task<TDbContext> GetDbContextAsync()
    {
        return _dbContextProvider.GetDbContextAsync();
    }

    /// <inheritdoc />
    async Task<DbContext> IEfCoreRepository<TEntity>.GetDbContextAsync()
    {
        return (await GetDbContextAsync()).DbContext;
    }

    /// <summary>
    /// 取实体集合
    /// </summary>
    /// <returns>实体集合</returns>
    protected virtual async Task<DbSet<TEntity>> GetDbSetAsync()
    {
        return (await GetDbContextAsync()).DbContext.Set<TEntity>();
    }

    /// <inheritdoc />
    async Task<DbSet<TEntity>> IEfCoreRepository<TEntity>.GetDbSetAsync()
    {
        return await GetDbSetAsync();
    }

    /// <inheritdoc />
    public virtual async Task<TEntity?> FindAsync(long id, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        // 不走 DbSet.FindAsync: 它命中已跟踪的实例就直接返回, 只读仓储绕不过跟踪
        IQueryable<TEntity> query = includeDetails
            ? await WithDetailsAsync()
            : await GetQueryableAsync();

        return await query.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<TEntity> GetAsync(long id, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        return await FindAsync(id, includeDetails, cancellationToken)
               ?? throw new EntityNotFoundException(typeof(TEntity), id);
    }

    /// <inheritdoc />
    public virtual async Task<List<TEntity>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        IQueryable<TEntity> query = includeDetails
            ? await WithDetailsAsync()
            : await GetQueryableAsync();

        return await query.ToListAsync(cancellationToken);
    }

    /// <summary>
    /// 加载详情用的查询(对齐 ABP 的 <c>WithDetailsAsync</c>)
    /// <para>默认不加载任何导航属性, 与"不加载详情"等价; 需要加载的实体由子类重写本方法自行 <c>Include</c>,
    /// 这样导航属性的取舍留在具体仓储里, 基类不猜。</para>
    /// </summary>
    /// <returns>查询对象</returns>
    public virtual async Task<IQueryable<TEntity>> WithDetailsAsync()
    {
        return await GetQueryableAsync();
    }

    /// <summary>
    /// 按属性选择器加载详情(对齐 ABP 的 <c>WithDetailsAsync(params Expression[])</c>)
    /// </summary>
    /// <param name="propertySelectors">导航属性选择器</param>
    /// <returns>查询对象</returns>
    public virtual async Task<IQueryable<TEntity>> WithDetailsAsync(params Expression<Func<TEntity, object>>[] propertySelectors)
    {
        return IncludeDetails(await GetQueryableAsync(), propertySelectors);
    }

    /// <summary>
    /// 把导航属性选择器挂到查询上(对齐 ABP 的 <c>IncludeDetails</c>)
    /// </summary>
    /// <param name="query">查询对象</param>
    /// <param name="propertySelectors">导航属性选择器</param>
    /// <returns>挂好 Include 的查询对象</returns>
    protected virtual IQueryable<TEntity> IncludeDetails(
        IQueryable<TEntity> query,
        Expression<Func<TEntity, object>>[] propertySelectors)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(propertySelectors);

        foreach (Expression<Func<TEntity, object>> propertySelector in propertySelectors)
        {
            query = query.Include(propertySelector);
        }

        return query;
    }

    /// <inheritdoc />
    public virtual async Task<long> GetCountAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).LongCountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<IQueryable<TEntity>> GetQueryableAsync()
    {
        IQueryable<TEntity> queryable = (await GetDbSetAsync()).AsQueryable();

        return await ShouldTrackingEntityChangeAsync() ? queryable : queryable.AsNoTracking();
    }

    /// <summary>
    /// 查询是否跟踪实体变化(对齐 ABP 的三级判定):
    /// <para>仓储实例级设定优先(只读仓储登记时置为 false), 其次是调用链级开关, 都没有就跟踪。</para>
    /// </summary>
    /// <returns>true 表示跟踪</returns>
    protected virtual async Task<bool> ShouldTrackingEntityChangeAsync()
    {
        if (IsChangeTrackingEnabled.HasValue)
        {
            return IsChangeTrackingEnabled.Value;
        }

        IEntityChangeTrackingProvider? provider = ((await GetDbContextAsync()).DbContext) is SnowDbContext snowDbContext
            ? snowDbContext.ServiceProvider?.GetService<IEntityChangeTrackingProvider>()
            : null;

        return provider?.Enabled ?? true;
    }

    /// <inheritdoc />
    public virtual async Task<TEntity> InsertAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        DbContext dbContext = (await GetDbContextAsync()).DbContext;
        EntityEntry<TEntity> entry = await dbContext.Set<TEntity>().AddAsync(entity, cancellationToken);

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return entry.Entity;
    }

    /// <inheritdoc />
    public virtual async Task InsertManyAsync(IEnumerable<TEntity> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);

        TEntity[] entityArray = entities.ToArray();
        if (entityArray.Length == 0)
        {
            return;
        }

        DbContext dbContext = (await GetDbContextAsync()).DbContext;
        await dbContext.Set<TEntity>().AddRangeAsync(entityArray, cancellationToken);

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public virtual async Task<TEntity> UpdateAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        DbContext dbContext = (await GetDbContextAsync()).DbContext;
        EntityEntry<TEntity> entry = dbContext.Set<TEntity>().Update(entity);

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return entry.Entity;
    }

    /// <inheritdoc />
    public virtual async Task UpdateManyAsync(IEnumerable<TEntity> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);

        TEntity[] entityArray = entities.ToArray();
        if (entityArray.Length == 0)
        {
            return;
        }

        DbContext dbContext = (await GetDbContextAsync()).DbContext;
        dbContext.Set<TEntity>().UpdateRange(entityArray);

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public virtual async Task DeleteAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        DbContext dbContext = (await GetDbContextAsync()).DbContext;
        dbContext.Set<TEntity>().Remove(entity);

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public virtual async Task DeleteAsync(long id, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        TEntity entity = await GetAsync(id, true, cancellationToken);

        await DeleteAsync(entity, autoSave, cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task DeleteManyAsync(IEnumerable<TEntity> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);

        TEntity[] entityArray = entities.ToArray();
        if (entityArray.Length == 0)
        {
            return;
        }

        DbContext dbContext = (await GetDbContextAsync()).DbContext;
        dbContext.Set<TEntity>().RemoveRange(entityArray);

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public virtual async Task DeleteManyAsync(IEnumerable<long> ids, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        long[] idArray = ids.ToArray();
        if (idArray.Length == 0)
        {
            return;
        }

        DbSet<TEntity> dbSet = await GetDbSetAsync();
        List<TEntity> entities = await dbSet.Where(entity => idArray.Contains(entity.Id)).ToListAsync(cancellationToken);

        await DeleteManyAsync(entities, autoSave, cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetDbContextAsync()).DbContext.SaveChangesAsync(cancellationToken);
    }
}
