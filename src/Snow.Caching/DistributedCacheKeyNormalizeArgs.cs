namespace Snow.Caching;

/// <summary>
/// 缓存键规范化参数
/// </summary>
public class DistributedCacheKeyNormalizeArgs
{
    /// <summary>
    /// 业务键
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// 缓存名
    /// </summary>
    public string CacheName { get; }

    /// <summary>
    /// 是否忽略多租户(为对齐 ABP 保留; Snow 已移除多租户, 该值当前不影响结果)
    /// </summary>
    public bool IgnoreMultiTenancy { get; }

    /// <summary>
    /// 构造器
    /// </summary>
    public DistributedCacheKeyNormalizeArgs(string key, string cacheName, bool ignoreMultiTenancy)
    {
        Key = key;
        CacheName = cacheName;
        IgnoreMultiTenancy = ignoreMultiTenancy;
    }
}
