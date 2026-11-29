namespace Snow.Caching;

/// <summary>
/// 工作单元内的缓存条目: 记录待写入的值或待删除标记, 工作单元完成时才真正落缓存
/// </summary>
/// <typeparam name="TValue">缓存项类型</typeparam>
[Serializable]
public class UnitOfWorkCacheItem<TValue>
    where TValue : class
{
    /// <summary>
    /// 是否已标记删除
    /// </summary>
    public bool IsRemoved { get; set; }

    /// <summary>
    /// 缓存值
    /// </summary>
    public TValue? Value { get; set; }

    /// <summary>
    /// 构造器
    /// </summary>
    public UnitOfWorkCacheItem()
    {
    }

    /// <summary>
    /// 构造器
    /// </summary>
    public UnitOfWorkCacheItem(TValue value)
    {
        Value = value;
    }

    /// <summary>
    /// 构造器
    /// </summary>
    public UnitOfWorkCacheItem(TValue value, bool isRemoved)
    {
        Value = value;
        IsRemoved = isRemoved;
    }

    /// <summary>
    /// 设置值并清除删除标记
    /// </summary>
    public UnitOfWorkCacheItem<TValue> SetValue(TValue value)
    {
        Value = value;
        IsRemoved = false;

        return this;
    }

    /// <summary>
    /// 标记删除
    /// </summary>
    public UnitOfWorkCacheItem<TValue> RemoveValue()
    {
        Value = null;
        IsRemoved = true;

        return this;
    }
}
