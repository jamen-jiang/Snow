using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;

namespace Snow.Caching;

/// <summary>
/// 强类型分布式缓存(键为字符串), 对齐 Volo.Abp.Caching 的 IDistributedCache&lt;TCacheItem&gt;
/// </summary>
/// <typeparam name="TCacheItem">缓存项类型</typeparam>
public interface IDistributedCache<TCacheItem> : IDistributedCache<TCacheItem, string>
    where TCacheItem : class
{
    /// <summary>
    /// 内部双泛型实现
    /// </summary>
    IDistributedCache<TCacheItem, string> InternalCache { get; }
}

/// <summary>
/// 强类型分布式缓存(可指定键类型), 对齐 Volo.Abp.Caching 的 IDistributedCache&lt;TCacheItem, TCacheKey&gt;
/// </summary>
/// <typeparam name="TCacheItem">缓存项类型</typeparam>
/// <typeparam name="TCacheKey">缓存键类型</typeparam>
public interface IDistributedCache<TCacheItem, TCacheKey>
    where TCacheItem : class
{
    /// <summary>
    /// 读取单个缓存项, 不存在返回 null
    /// </summary>
    TCacheItem? Get(TCacheKey key, bool? hideErrors = null, bool considerUow = false);

    /// <summary>
    /// 批量读取, 返回顺序与键顺序一致, 未命中的值为 null
    /// </summary>
    KeyValuePair<TCacheKey, TCacheItem?>[] GetMany(IEnumerable<TCacheKey> keys, bool? hideErrors = null, bool considerUow = false);

    /// <summary>
    /// 批量读取(异步)
    /// </summary>
    Task<KeyValuePair<TCacheKey, TCacheItem?>[]> GetManyAsync(IEnumerable<TCacheKey> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default);

    /// <summary>
    /// 读取单个缓存项(异步), 不存在返回 null
    /// </summary>
    Task<TCacheItem?> GetAsync(TCacheKey key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default);

    /// <summary>
    /// 命中则返回, 否则用工厂生成并写入缓存
    /// </summary>
    TCacheItem? GetOrAdd(TCacheKey key, Func<TCacheItem> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false);

    /// <summary>
    /// 命中则返回, 否则用工厂生成并写入缓存(异步)
    /// </summary>
    Task<TCacheItem?> GetOrAddAsync(TCacheKey key, Func<Task<TCacheItem>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default);

    /// <summary>
    /// 批量命中则返回, 缺失项用工厂生成并写入缓存
    /// </summary>
    KeyValuePair<TCacheKey, TCacheItem?>[] GetOrAddMany(IEnumerable<TCacheKey> keys, Func<IEnumerable<TCacheKey>, List<KeyValuePair<TCacheKey, TCacheItem>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false);

    /// <summary>
    /// 批量命中则返回, 缺失项用工厂生成并写入缓存(异步)
    /// </summary>
    Task<KeyValuePair<TCacheKey, TCacheItem?>[]> GetOrAddManyAsync(IEnumerable<TCacheKey> keys, Func<IEnumerable<TCacheKey>, Task<List<KeyValuePair<TCacheKey, TCacheItem>>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default);

    /// <summary>
    /// 写入单个缓存项
    /// </summary>
    void Set(TCacheKey key, TCacheItem value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false);

    /// <summary>
    /// 写入单个缓存项(异步)
    /// </summary>
    Task SetAsync(TCacheKey key, TCacheItem value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default);

    /// <summary>
    /// 批量写入
    /// </summary>
    void SetMany(IEnumerable<KeyValuePair<TCacheKey, TCacheItem>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false);

    /// <summary>
    /// 批量写入(异步)
    /// </summary>
    Task SetManyAsync(IEnumerable<KeyValuePair<TCacheKey, TCacheItem>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default);

    /// <summary>
    /// 刷新单个缓存项的滑动过期时间
    /// </summary>
    void Refresh(TCacheKey key, bool? hideErrors = null);

    /// <summary>
    /// 刷新单个缓存项的滑动过期时间(异步)
    /// </summary>
    Task RefreshAsync(TCacheKey key, bool? hideErrors = null, CancellationToken token = default);

    /// <summary>
    /// 批量刷新滑动过期时间
    /// </summary>
    void RefreshMany(IEnumerable<TCacheKey> keys, bool? hideErrors = null);

    /// <summary>
    /// 批量刷新滑动过期时间(异步)
    /// </summary>
    Task RefreshManyAsync(IEnumerable<TCacheKey> keys, bool? hideErrors = null, CancellationToken token = default);

    /// <summary>
    /// 删除单个缓存项
    /// </summary>
    void Remove(TCacheKey key, bool? hideErrors = null, bool considerUow = false);

    /// <summary>
    /// 删除单个缓存项(异步)
    /// </summary>
    Task RemoveAsync(TCacheKey key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default);

    /// <summary>
    /// 批量删除
    /// </summary>
    void RemoveMany(IEnumerable<TCacheKey> keys, bool? hideErrors = null, bool considerUow = false);

    /// <summary>
    /// 批量删除(异步)
    /// </summary>
    Task RemoveManyAsync(IEnumerable<TCacheKey> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default);
}
