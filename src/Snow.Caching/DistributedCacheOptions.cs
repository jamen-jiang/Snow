using System;
using System.Collections.Generic;
using Microsoft.Extensions.Caching.Distributed;

namespace Snow.Caching;

/// <summary>
/// 分布式缓存全局配置。
/// </summary>
public class DistributedCacheOptions
{
    /// <summary>
    /// 是否隐藏分布式缓存异常, 默认 true。
    /// </summary>
    public bool HideErrors { get; set; } = true;

    /// <summary>
    /// 缓存键前缀。
    /// </summary>
    public string KeyPrefix { get; set; }

    /// <summary>
    /// 全局缓存条目选项。
    /// </summary>
    public DistributedCacheEntryOptions GlobalCacheEntryOptions { get; set; }

    /// <summary>
    /// 所有缓存配置器集合(入参为缓存名)。
    /// </summary>
    public List<Func<string, DistributedCacheEntryOptions?>> CacheConfigurators { get; set; }

    /// <summary>
    /// 构造器。
    /// </summary>
    public DistributedCacheOptions()
    {
        CacheConfigurators = new List<Func<string, DistributedCacheEntryOptions?>>();
        GlobalCacheEntryOptions = new DistributedCacheEntryOptions();
        KeyPrefix = "";
    }

    /// <summary>
    /// 为指定缓存项类型定制条目选项。
    /// </summary>
    /// <typeparam name="TCacheItem">缓存项类型</typeparam>
    /// <param name="options">条目选项</param>
    public void ConfigureCache<TCacheItem>(DistributedCacheEntryOptions? options)
    {
        ConfigureCache(typeof(TCacheItem), options);
    }

    /// <summary>
    /// 为指定缓存项类型定制条目选项。
    /// </summary>
    /// <param name="cacheItemType">缓存项类型</param>
    /// <param name="options">条目选项</param>
    public void ConfigureCache(Type cacheItemType, DistributedCacheEntryOptions? options)
    {
        ConfigureCache(CacheNameAttribute.GetCacheName(cacheItemType), options);
    }

    /// <summary>
    /// 为指定缓存名定制条目选项。
    /// </summary>
    /// <param name="cacheName">缓存名</param>
    /// <param name="options">条目选项</param>
    public void ConfigureCache(string cacheName, DistributedCacheEntryOptions? options)
    {
        CacheConfigurators.Add(name => cacheName != name ? null : options);
    }
}
