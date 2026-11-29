namespace Snow.Caching;

/// <summary>
/// 缓存值序列化器
/// </summary>
public interface IDistributedCacheSerializer
{
    /// <summary>
    /// 序列化
    /// </summary>
    byte[] Serialize<T>(T obj);

    /// <summary>
    /// 反序列化
    /// </summary>
    T Deserialize<T>(byte[] bytes);
}
