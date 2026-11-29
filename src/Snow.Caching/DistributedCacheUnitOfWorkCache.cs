namespace Snow.Caching;

/// <summary>
/// 工作单元级缓存容器: 一个工作单元里所有强类型缓存的 UoW 字典都挂在这里
/// <para>Snow 的 IUnitOfWork 没有 ABP 的 Items 字典, 用 GetOrAddApi 存放本对象达到同样效果。</para>
/// </summary>
internal sealed class DistributedCacheUnitOfWorkCache
{
    /// <summary>
    /// 缓存名 -&gt; Dictionary&lt;TCacheKey, UnitOfWorkCacheItem&lt;TCacheItem&gt;&gt;
    /// </summary>
    internal Dictionary<string, object> Caches { get; } = [];
}
