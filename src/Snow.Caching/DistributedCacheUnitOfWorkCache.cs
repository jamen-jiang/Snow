namespace Snow.Caching;

/// <summary>
/// 工作单元级缓存容器: 一个工作单元里所有强类型缓存的 UoW 字典都挂在这里
/// <para>挂在 IUnitOfWork.Items 字典上, 一个工作单元里所有强类型缓存共用一个容器。</para>
/// </summary>
internal sealed class DistributedCacheUnitOfWorkCache
{
    /// <summary>
    /// 缓存名 -&gt; Dictionary&lt;TCacheKey, UnitOfWorkCacheItem&lt;TCacheItem&gt;&gt;
    /// </summary>
    internal Dictionary<string, object> Caches { get; } = [];
}
