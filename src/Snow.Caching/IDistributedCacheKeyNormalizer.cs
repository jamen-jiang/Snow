namespace Snow.Caching;

/// <summary>
/// 缓存键规范化器
/// </summary>
public interface IDistributedCacheKeyNormalizer
{
    /// <summary>
    /// 把业务键规范化为底层存储键
    /// </summary>
    string NormalizeKey(DistributedCacheKeyNormalizeArgs args);
}
