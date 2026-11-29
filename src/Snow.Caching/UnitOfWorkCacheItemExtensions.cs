namespace Snow.Caching;

/// <summary>
/// <see cref="UnitOfWorkCacheItem{TValue}"/> 扩展
/// </summary>
public static class UnitOfWorkCacheItemExtensions
{
    /// <summary>
    /// 未被删除时返回缓存值, 否则返回 null
    /// </summary>
    public static TValue? GetUnRemovedValueOrNull<TValue>(this UnitOfWorkCacheItem<TValue>? item)
        where TValue : class
    {
        return item is not null && !item.IsRemoved ? item.Value : null;
    }
}
