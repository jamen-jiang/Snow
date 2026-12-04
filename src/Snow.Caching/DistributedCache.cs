using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Snow.Exceptions;
using Snow.Uow;
using BclDistributedCache = Microsoft.Extensions.Caching.Distributed.IDistributedCache;

namespace Snow.Caching;

/// <summary>
/// 强类型分布式缓存(键为字符串): 全部转发给双泛型实现
/// </summary>
/// <typeparam name="TCacheItem">缓存项类型</typeparam>
public class DistributedCache<TCacheItem> : IDistributedCache<TCacheItem>
    where TCacheItem : class
{
    /// <inheritdoc />
    public IDistributedCache<TCacheItem, string> InternalCache { get; }

    /// <summary>
    /// 构造器
    /// </summary>
    public DistributedCache(IDistributedCache<TCacheItem, string> internalCache)
    {
        ArgumentNullException.ThrowIfNull(internalCache);

        InternalCache = internalCache;
    }

    /// <inheritdoc />
    public TCacheItem? Get(string key, bool? hideErrors = null, bool considerUow = false)
        => InternalCache.Get(key, hideErrors, considerUow);

    /// <inheritdoc />
    public KeyValuePair<string, TCacheItem?>[] GetMany(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false)
        => InternalCache.GetMany(keys, hideErrors, considerUow);

    /// <inheritdoc />
    public Task<KeyValuePair<string, TCacheItem?>[]> GetManyAsync(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        => InternalCache.GetManyAsync(keys, hideErrors, considerUow, token);

    /// <inheritdoc />
    public Task<TCacheItem?> GetAsync(string key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        => InternalCache.GetAsync(key, hideErrors, considerUow, token);

    /// <inheritdoc />
    public TCacheItem? GetOrAdd(string key, Func<TCacheItem> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false)
        => InternalCache.GetOrAdd(key, factory, optionsFactory, hideErrors, considerUow);

    /// <inheritdoc />
    public Task<TCacheItem?> GetOrAddAsync(string key, Func<Task<TCacheItem>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        => InternalCache.GetOrAddAsync(key, factory, optionsFactory, hideErrors, considerUow, token);

    /// <inheritdoc />
    public KeyValuePair<string, TCacheItem?>[] GetOrAddMany(IEnumerable<string> keys, Func<IEnumerable<string>, List<KeyValuePair<string, TCacheItem>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false)
        => InternalCache.GetOrAddMany(keys, factory, optionsFactory, hideErrors, considerUow);

    /// <inheritdoc />
    public Task<KeyValuePair<string, TCacheItem?>[]> GetOrAddManyAsync(IEnumerable<string> keys, Func<IEnumerable<string>, Task<List<KeyValuePair<string, TCacheItem>>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        => InternalCache.GetOrAddManyAsync(keys, factory, optionsFactory, hideErrors, considerUow, token);

    /// <inheritdoc />
    public void Set(string key, TCacheItem value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false)
        => InternalCache.Set(key, value, options, hideErrors, considerUow);

    /// <inheritdoc />
    public Task SetAsync(string key, TCacheItem value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        => InternalCache.SetAsync(key, value, options, hideErrors, considerUow, token);

    /// <inheritdoc />
    public void SetMany(IEnumerable<KeyValuePair<string, TCacheItem>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false)
        => InternalCache.SetMany(items, options, hideErrors, considerUow);

    /// <inheritdoc />
    public Task SetManyAsync(IEnumerable<KeyValuePair<string, TCacheItem>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        => InternalCache.SetManyAsync(items, options, hideErrors, considerUow, token);

    /// <inheritdoc />
    public void Refresh(string key, bool? hideErrors = null) => InternalCache.Refresh(key, hideErrors);

    /// <inheritdoc />
    public Task RefreshAsync(string key, bool? hideErrors = null, CancellationToken token = default)
        => InternalCache.RefreshAsync(key, hideErrors, token);

    /// <inheritdoc />
    public void RefreshMany(IEnumerable<string> keys, bool? hideErrors = null) => InternalCache.RefreshMany(keys, hideErrors);

    /// <inheritdoc />
    public Task RefreshManyAsync(IEnumerable<string> keys, bool? hideErrors = null, CancellationToken token = default)
        => InternalCache.RefreshManyAsync(keys, hideErrors, token);

    /// <inheritdoc />
    public void Remove(string key, bool? hideErrors = null, bool considerUow = false) => InternalCache.Remove(key, hideErrors, considerUow);

    /// <inheritdoc />
    public Task RemoveAsync(string key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        => InternalCache.RemoveAsync(key, hideErrors, considerUow, token);

    /// <inheritdoc />
    public void RemoveMany(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false) => InternalCache.RemoveMany(keys, hideErrors, considerUow);

    /// <inheritdoc />
    public Task RemoveManyAsync(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        => InternalCache.RemoveManyAsync(keys, hideErrors, considerUow, token);
}

/// <summary>
/// 强类型分布式缓存(可指定键类型): 键规范化、序列化、防击穿互斥、异常隔离与默认条目策略
/// <para>语义对齐 Volo.Abp.Caching 的 DistributedCache&lt;TCacheItem, TCacheKey&gt;, 去掉多租户与 Hybrid。</para>
/// </summary>
/// <typeparam name="TCacheItem">缓存项类型</typeparam>
/// <typeparam name="TCacheKey">缓存键类型</typeparam>
public class DistributedCache<TCacheItem, TCacheKey> : IDistributedCache<TCacheItem, TCacheKey>
    where TCacheItem : class
    where TCacheKey : notnull
{
    /// <summary>
    /// 工作单元缓存桶名称
    /// </summary>
    public const string UowCacheName = "SnowDistributedCache";

    /// <summary>
    /// 日志
    /// </summary>
    public ILogger<DistributedCache<TCacheItem, TCacheKey>> Logger { get; set; }

    /// <summary>
    /// 逻辑缓存名(由 <see cref="CacheNameAttribute"/> 或类型名推导)
    /// </summary>
    protected string CacheName { get; set; } = default!;

    /// <summary>
    /// 底层字节缓存(内存或 Redis)
    /// </summary>
    protected BclDistributedCache Cache { get; }

    /// <summary>
    /// 缓存值序列化器
    /// </summary>
    protected IDistributedCacheSerializer Serializer { get; }

    /// <summary>
    /// 缓存键规范化器
    /// </summary>
    protected IDistributedCacheKeyNormalizer KeyNormalizer { get; }

    /// <summary>
    /// 工作单元管理器
    /// </summary>
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    /// <summary>
    /// GetOrAdd 的进程内互斥, 避免同一实例内的缓存击穿
    /// </summary>
    protected SemaphoreSlim SyncSemaphore { get; }

    /// <summary>
    /// 默认缓存条目选项
    /// </summary>
    protected DistributedCacheEntryOptions DefaultCacheOptions = default!;

    private readonly DistributedCacheOptions _distributedCacheOption;

    /// <summary>
    /// 构造器
    /// </summary>
    public DistributedCache(
        IOptions<DistributedCacheOptions> distributedCacheOption,
        BclDistributedCache cache,
        IDistributedCacheSerializer serializer,
        IDistributedCacheKeyNormalizer keyNormalizer,
        IUnitOfWorkManager unitOfWorkManager)
    {
        ArgumentNullException.ThrowIfNull(distributedCacheOption);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentNullException.ThrowIfNull(keyNormalizer);
        ArgumentNullException.ThrowIfNull(unitOfWorkManager);

        _distributedCacheOption = distributedCacheOption.Value;
        Cache = cache;
        Logger = NullLogger<DistributedCache<TCacheItem, TCacheKey>>.Instance;
        Serializer = serializer;
        KeyNormalizer = keyNormalizer;
        UnitOfWorkManager = unitOfWorkManager;

        SyncSemaphore = new SemaphoreSlim(1, 1);

        SetDefaultOptions();
    }

    /// <summary>
    /// 键规范化
    /// </summary>
    protected virtual string NormalizeKey(TCacheKey key)
    {
        return KeyNormalizer.NormalizeKey(
            new DistributedCacheKeyNormalizeArgs(
                key.ToString()!,
                CacheName,
                false
            )
        );
    }

    /// <summary>
    /// 取默认条目选项: 先问按缓存名定制的配置器, 都没命中则用全局默认
    /// </summary>
    protected virtual DistributedCacheEntryOptions GetDefaultCacheEntryOptions()
    {
        foreach (Func<string, DistributedCacheEntryOptions?> configure in _distributedCacheOption.CacheConfigurators)
        {
            DistributedCacheEntryOptions? options = configure.Invoke(CacheName);
            if (options is not null)
            {
                return options;
            }
        }

        return _distributedCacheOption.GlobalCacheEntryOptions;
    }

    /// <summary>
    /// 初始化缓存名与默认条目选项
    /// </summary>
    protected virtual void SetDefaultOptions()
    {
        CacheName = CacheNameAttribute.GetCacheName(typeof(TCacheItem));
        DefaultCacheOptions = GetDefaultCacheEntryOptions();
    }

    /// <inheritdoc />
    public virtual TCacheItem? Get(
        TCacheKey key,
        bool? hideErrors = null,
        bool considerUow = false)
    {
        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        if (ShouldConsiderUow(considerUow))
        {
            TCacheItem? value = GetUnitOfWorkCache().GetOrDefault(key)?.GetUnRemovedValueOrNull();
            if (value is not null)
            {
                return value;
            }
        }

        byte[]? cachedBytes;

        try
        {
            cachedBytes = Cache.Get(NormalizeKey(key));
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                HandleException(ex);
                return null;
            }

            throw;
        }

        return ToCacheItem(cachedBytes);
    }

    /// <inheritdoc />
    public virtual KeyValuePair<TCacheKey, TCacheItem?>[] GetMany(
        IEnumerable<TCacheKey> keys,
        bool? hideErrors = null,
        bool considerUow = false)
    {
        ArgumentNullException.ThrowIfNull(keys);

        TCacheKey[] keyArray = keys.ToArray();

        ICacheSupportsMultipleItems? cacheSupportsMultipleItems = Cache as ICacheSupportsMultipleItems;
        if (cacheSupportsMultipleItems is null)
        {
            return GetManyFallback(keyArray, hideErrors, considerUow);
        }

        List<TCacheKey> notCachedKeys = [];
        List<KeyValuePair<TCacheKey, TCacheItem?>> cachedValues = [];
        if (ShouldConsiderUow(considerUow))
        {
            Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();
            foreach (TCacheKey key in keyArray)
            {
                TCacheItem? value = uowCache.GetOrDefault(key)?.GetUnRemovedValueOrNull();
                if (value is not null)
                {
                    cachedValues.Add(new KeyValuePair<TCacheKey, TCacheItem?>(key, value));
                }
            }

            notCachedKeys = keyArray.Except(cachedValues.Select(x => x.Key)).ToList();
            if (notCachedKeys.Count == 0)
            {
                return cachedValues.ToArray();
            }
        }

        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;
        byte[]?[] cachedBytes;

        TCacheKey[] readKeys = notCachedKeys.Count > 0 ? notCachedKeys.ToArray() : keyArray;
        try
        {
            cachedBytes = cacheSupportsMultipleItems.GetMany(readKeys.Select(NormalizeKey));
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                HandleException(ex);
                return ToCacheItemsWithDefaultValues(keyArray);
            }

            throw;
        }

        return cachedValues.Concat(ToCacheItems(cachedBytes, readKeys)).ToArray();
    }

    /// <summary>
    /// 底层不支持批量时逐个读取
    /// </summary>
    protected virtual KeyValuePair<TCacheKey, TCacheItem?>[] GetManyFallback(
        TCacheKey[] keys,
        bool? hideErrors = null,
        bool considerUow = false)
    {
        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        try
        {
            return keys
                .Select(key => new KeyValuePair<TCacheKey, TCacheItem?>(
                        key,
                        Get(key, false, considerUow)
                    )
                ).ToArray();
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                HandleException(ex);
                return ToCacheItemsWithDefaultValues(keys);
            }

            throw;
        }
    }

    /// <inheritdoc />
    public virtual async Task<KeyValuePair<TCacheKey, TCacheItem?>[]> GetManyAsync(
        IEnumerable<TCacheKey> keys,
        bool? hideErrors = null,
        bool considerUow = false,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(keys);

        TCacheKey[] keyArray = keys.ToArray();

        ICacheSupportsMultipleItems? cacheSupportsMultipleItems = Cache as ICacheSupportsMultipleItems;
        if (cacheSupportsMultipleItems is null)
        {
            return await GetManyFallbackAsync(keyArray, hideErrors, considerUow, token).ConfigureAwait(false);
        }

        List<TCacheKey> notCachedKeys = [];
        List<KeyValuePair<TCacheKey, TCacheItem?>> cachedValues = [];
        if (ShouldConsiderUow(considerUow))
        {
            Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();
            foreach (TCacheKey key in keyArray)
            {
                TCacheItem? value = uowCache.GetOrDefault(key)?.GetUnRemovedValueOrNull();
                if (value is not null)
                {
                    cachedValues.Add(new KeyValuePair<TCacheKey, TCacheItem?>(key, value));
                }
            }

            notCachedKeys = keyArray.Except(cachedValues.Select(x => x.Key)).ToList();
            if (notCachedKeys.Count == 0)
            {
                return cachedValues.ToArray();
            }
        }

        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;
        byte[]?[] cachedBytes;

        TCacheKey[] readKeys = notCachedKeys.Count > 0 ? notCachedKeys.ToArray() : keyArray;

        try
        {
            cachedBytes = await cacheSupportsMultipleItems.GetManyAsync(readKeys.Select(NormalizeKey), token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                await HandleExceptionAsync(ex).ConfigureAwait(false);
                return ToCacheItemsWithDefaultValues(keyArray);
            }

            throw;
        }

        return cachedValues.Concat(ToCacheItems(cachedBytes, readKeys)).ToArray();
    }

    /// <summary>
    /// 底层不支持批量时逐个读取(异步)
    /// </summary>
    protected virtual async Task<KeyValuePair<TCacheKey, TCacheItem?>[]> GetManyFallbackAsync(
        TCacheKey[] keys,
        bool? hideErrors = null,
        bool considerUow = false,
        CancellationToken token = default)
    {
        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        try
        {
            List<KeyValuePair<TCacheKey, TCacheItem?>> result = [];

            foreach (TCacheKey key in keys)
            {
                result.Add(new KeyValuePair<TCacheKey, TCacheItem?>(
                    key,
                    await GetAsync(key, false, considerUow, token).ConfigureAwait(false)));
            }

            return result.ToArray();
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                await HandleExceptionAsync(ex).ConfigureAwait(false);
                return ToCacheItemsWithDefaultValues(keys);
            }

            throw;
        }
    }

    /// <inheritdoc />
    public virtual async Task<TCacheItem?> GetAsync(
        TCacheKey key,
        bool? hideErrors = null,
        bool considerUow = false,
        CancellationToken token = default)
    {
        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        if (ShouldConsiderUow(considerUow))
        {
            TCacheItem? value = GetUnitOfWorkCache().GetOrDefault(key)?.GetUnRemovedValueOrNull();
            if (value is not null)
            {
                return value;
            }
        }

        byte[]? cachedBytes;

        try
        {
            cachedBytes = await Cache.GetAsync(NormalizeKey(key), token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                await HandleExceptionAsync(ex).ConfigureAwait(false);
                return null;
            }

            throw;
        }

        return cachedBytes is null ? null : Serializer.Deserialize<TCacheItem>(cachedBytes);
    }

    /// <inheritdoc />
    public virtual TCacheItem? GetOrAdd(
        TCacheKey key,
        Func<TCacheItem> factory,
        Func<DistributedCacheEntryOptions>? optionsFactory = null,
        bool? hideErrors = null,
        bool considerUow = false)
    {
        ArgumentNullException.ThrowIfNull(factory);

        TCacheItem? value = Get(key, hideErrors, considerUow);
        if (value is not null)
        {
            return value;
        }

        SyncSemaphore.Wait();

        try
        {
            value = Get(key, hideErrors, considerUow);
            if (value is not null)
            {
                return value;
            }

            value = factory();

            if (ShouldConsiderUow(considerUow))
            {
                Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();
                if (uowCache.TryGetValue(key, out UnitOfWorkCacheItem<TCacheItem>? item))
                {
                    item.SetValue(value);
                }
                else
                {
                    uowCache.Add(key, new UnitOfWorkCacheItem<TCacheItem>(value));
                }
            }

            Set(key, value, optionsFactory?.Invoke(), hideErrors, considerUow);
        }
        finally
        {
            SyncSemaphore.Release();
        }

        return value;
    }

    /// <inheritdoc />
    public virtual async Task<TCacheItem?> GetOrAddAsync(
        TCacheKey key,
        Func<Task<TCacheItem>> factory,
        Func<DistributedCacheEntryOptions>? optionsFactory = null,
        bool? hideErrors = null,
        bool considerUow = false,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(factory);

        TCacheItem? value = await GetAsync(key, hideErrors, considerUow, token).ConfigureAwait(false);
        if (value is not null)
        {
            return value;
        }

        await SyncSemaphore.WaitAsync(token).ConfigureAwait(false);

        try
        {
            value = await GetAsync(key, hideErrors, considerUow, token).ConfigureAwait(false);
            if (value is not null)
            {
                return value;
            }

            value = await factory().ConfigureAwait(false);

            if (ShouldConsiderUow(considerUow))
            {
                Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();
                if (uowCache.TryGetValue(key, out UnitOfWorkCacheItem<TCacheItem>? item))
                {
                    item.SetValue(value);
                }
                else
                {
                    uowCache.Add(key, new UnitOfWorkCacheItem<TCacheItem>(value));
                }
            }

            await SetAsync(key, value, optionsFactory?.Invoke(), hideErrors, considerUow, token).ConfigureAwait(false);
        }
        finally
        {
            SyncSemaphore.Release();
        }

        return value;
    }

    /// <inheritdoc />
    public virtual KeyValuePair<TCacheKey, TCacheItem?>[] GetOrAddMany(
        IEnumerable<TCacheKey> keys,
        Func<IEnumerable<TCacheKey>, List<KeyValuePair<TCacheKey, TCacheItem>>> factory,
        Func<DistributedCacheEntryOptions>? optionsFactory = null,
        bool? hideErrors = null,
        bool considerUow = false)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(factory);

        TCacheKey[] keyArray = keys.ToArray();
        KeyValuePair<TCacheKey, TCacheItem?>[] result = GetMany(keyArray, hideErrors, considerUow);

        Dictionary<TCacheKey, TCacheItem?> resultMap = result
            .Where(x => x.Value is not null)
            .ToDictionary(x => x.Key, x => x.Value);

        if (resultMap.Count == keyArray.Length)
        {
            return keyArray
                .Select(key => new KeyValuePair<TCacheKey, TCacheItem?>(key, resultMap[key]))
                .ToArray();
        }

        List<TCacheKey> missingKeys = keyArray.Where(key => !resultMap.ContainsKey(key)).ToList();
        KeyValuePair<TCacheKey, TCacheItem>[] missingValues = factory.Invoke(missingKeys).ToArray();

        SetMany(missingValues, optionsFactory?.Invoke(), hideErrors, considerUow);

        foreach (KeyValuePair<TCacheKey, TCacheItem> pair in missingValues)
        {
            resultMap[pair.Key] = pair.Value;
        }

        return keyArray
            .Select(key => new KeyValuePair<TCacheKey, TCacheItem?>(key, resultMap.GetOrDefault(key)))
            .ToArray();
    }

    /// <inheritdoc />
    public virtual async Task<KeyValuePair<TCacheKey, TCacheItem?>[]> GetOrAddManyAsync(
        IEnumerable<TCacheKey> keys,
        Func<IEnumerable<TCacheKey>, Task<List<KeyValuePair<TCacheKey, TCacheItem>>>> factory,
        Func<DistributedCacheEntryOptions>? optionsFactory = null,
        bool? hideErrors = null,
        bool considerUow = false,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(factory);

        TCacheKey[] keyArray = keys.ToArray();
        KeyValuePair<TCacheKey, TCacheItem?>[] result = await GetManyAsync(keyArray, hideErrors, considerUow, token).ConfigureAwait(false);

        Dictionary<TCacheKey, TCacheItem?> resultMap = result
            .Where(x => x.Value is not null)
            .ToDictionary(x => x.Key, x => x.Value);

        if (resultMap.Count == keyArray.Length)
        {
            return keyArray
                .Select(key => new KeyValuePair<TCacheKey, TCacheItem?>(key, resultMap[key]))
                .ToArray();
        }

        List<TCacheKey> missingKeys = keyArray.Where(key => !resultMap.ContainsKey(key)).ToList();
        KeyValuePair<TCacheKey, TCacheItem>[] missingValues = (await factory.Invoke(missingKeys).ConfigureAwait(false)).ToArray();

        await SetManyAsync(missingValues, optionsFactory?.Invoke(), hideErrors, considerUow, token).ConfigureAwait(false);

        foreach (KeyValuePair<TCacheKey, TCacheItem> pair in missingValues)
        {
            resultMap[pair.Key] = pair.Value;
        }

        return keyArray
            .Select(key => new KeyValuePair<TCacheKey, TCacheItem?>(key, resultMap.GetOrDefault(key)))
            .ToArray();
    }

    /// <inheritdoc />
    public virtual void Set(
        TCacheKey key,
        TCacheItem value,
        DistributedCacheEntryOptions? options = null,
        bool? hideErrors = null,
        bool considerUow = false)
    {
        void SetRealCache()
        {
            hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

            try
            {
                Cache.Set(
                    NormalizeKey(key),
                    Serializer.Serialize(value),
                    options ?? DefaultCacheOptions
                );
            }
            catch (Exception ex)
            {
                if (hideErrors == true)
                {
                    HandleException(ex);
                    return;
                }

                throw;
            }
        }

        if (ShouldConsiderUow(considerUow))
        {
            Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();
            if (uowCache.TryGetValue(key, out _))
            {
                uowCache[key].SetValue(value);
            }
            else
            {
                uowCache.Add(key, new UnitOfWorkCacheItem<TCacheItem>(value));
            }

            UnitOfWorkManager.Current?.OnCompleted(() =>
            {
                SetRealCache();
                return Task.CompletedTask;
            });
        }
        else
        {
            SetRealCache();
        }
    }

    /// <inheritdoc />
    public virtual async Task SetAsync(
        TCacheKey key,
        TCacheItem value,
        DistributedCacheEntryOptions? options = null,
        bool? hideErrors = null,
        bool considerUow = false,
        CancellationToken token = default)
    {
        async Task SetRealCache()
        {
            hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

            try
            {
                await Cache.SetAsync(
                    NormalizeKey(key),
                    Serializer.Serialize(value),
                    options ?? DefaultCacheOptions,
                    token
                ).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (hideErrors == true)
                {
                    await HandleExceptionAsync(ex).ConfigureAwait(false);
                    return;
                }

                throw;
            }
        }

        if (ShouldConsiderUow(considerUow))
        {
            Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();
            if (uowCache.TryGetValue(key, out _))
            {
                uowCache[key].SetValue(value);
            }
            else
            {
                uowCache.Add(key, new UnitOfWorkCacheItem<TCacheItem>(value));
            }

            UnitOfWorkManager.Current?.OnCompleted(SetRealCache);
        }
        else
        {
            await SetRealCache().ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public virtual void SetMany(
        IEnumerable<KeyValuePair<TCacheKey, TCacheItem>> items,
        DistributedCacheEntryOptions? options = null,
        bool? hideErrors = null,
        bool considerUow = false)
    {
        ArgumentNullException.ThrowIfNull(items);

        KeyValuePair<TCacheKey, TCacheItem>[] itemsArray = items.ToArray();

        ICacheSupportsMultipleItems? cacheSupportsMultipleItems = Cache as ICacheSupportsMultipleItems;
        if (cacheSupportsMultipleItems is null)
        {
            SetManyFallback(itemsArray, options, hideErrors, considerUow);

            return;
        }

        void SetRealCache()
        {
            hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

            try
            {
                cacheSupportsMultipleItems.SetMany(
                    ToRawCacheItems(itemsArray),
                    options ?? DefaultCacheOptions
                );
            }
            catch (Exception ex)
            {
                if (hideErrors == true)
                {
                    HandleException(ex);
                    return;
                }

                throw;
            }
        }

        if (ShouldConsiderUow(considerUow))
        {
            Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();

            foreach (KeyValuePair<TCacheKey, TCacheItem> pair in itemsArray)
            {
                if (uowCache.TryGetValue(pair.Key, out _))
                {
                    uowCache[pair.Key].SetValue(pair.Value);
                }
                else
                {
                    uowCache.Add(pair.Key, new UnitOfWorkCacheItem<TCacheItem>(pair.Value));
                }
            }

            UnitOfWorkManager.Current?.OnCompleted(() =>
            {
                SetRealCache();
                return Task.CompletedTask;
            });
        }
        else
        {
            SetRealCache();
        }
    }

    /// <summary>
    /// 底层不支持批量时逐个写入
    /// </summary>
    protected virtual void SetManyFallback(
        KeyValuePair<TCacheKey, TCacheItem>[] items,
        DistributedCacheEntryOptions? options = null,
        bool? hideErrors = null,
        bool considerUow = false)
    {
        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        try
        {
            foreach (KeyValuePair<TCacheKey, TCacheItem> item in items)
            {
                Set(item.Key, item.Value, options, false, considerUow);
            }
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                HandleException(ex);
                return;
            }

            throw;
        }
    }

    /// <inheritdoc />
    public virtual async Task SetManyAsync(
        IEnumerable<KeyValuePair<TCacheKey, TCacheItem>> items,
        DistributedCacheEntryOptions? options = null,
        bool? hideErrors = null,
        bool considerUow = false,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        KeyValuePair<TCacheKey, TCacheItem>[] itemsArray = items.ToArray();

        ICacheSupportsMultipleItems? cacheSupportsMultipleItems = Cache as ICacheSupportsMultipleItems;
        if (cacheSupportsMultipleItems is null)
        {
            await SetManyFallbackAsync(itemsArray, options, hideErrors, considerUow, token).ConfigureAwait(false);

            return;
        }

        async Task SetRealCache()
        {
            hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

            try
            {
                await cacheSupportsMultipleItems.SetManyAsync(
                    ToRawCacheItems(itemsArray),
                    options ?? DefaultCacheOptions,
                    token
                ).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (hideErrors == true)
                {
                    await HandleExceptionAsync(ex).ConfigureAwait(false);
                    return;
                }

                throw;
            }
        }

        if (ShouldConsiderUow(considerUow))
        {
            Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();

            foreach (KeyValuePair<TCacheKey, TCacheItem> pair in itemsArray)
            {
                if (uowCache.TryGetValue(pair.Key, out _))
                {
                    uowCache[pair.Key].SetValue(pair.Value);
                }
                else
                {
                    uowCache.Add(pair.Key, new UnitOfWorkCacheItem<TCacheItem>(pair.Value));
                }
            }

            UnitOfWorkManager.Current?.OnCompleted(SetRealCache);
        }
        else
        {
            await SetRealCache().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// 底层不支持批量时逐个写入(异步)
    /// </summary>
    protected virtual async Task SetManyFallbackAsync(
        KeyValuePair<TCacheKey, TCacheItem>[] items,
        DistributedCacheEntryOptions? options = null,
        bool? hideErrors = null,
        bool considerUow = false,
        CancellationToken token = default)
    {
        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        try
        {
            foreach (KeyValuePair<TCacheKey, TCacheItem> item in items)
            {
                await SetAsync(item.Key, item.Value, options, false, considerUow, token).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                await HandleExceptionAsync(ex).ConfigureAwait(false);
                return;
            }

            throw;
        }
    }

    /// <inheritdoc />
    public virtual void Refresh(TCacheKey key, bool? hideErrors = null)
    {
        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        try
        {
            Cache.Refresh(NormalizeKey(key));
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                HandleException(ex);
                return;
            }

            throw;
        }
    }

    /// <inheritdoc />
    public virtual async Task RefreshAsync(TCacheKey key, bool? hideErrors = null, CancellationToken token = default)
    {
        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        try
        {
            await Cache.RefreshAsync(NormalizeKey(key), token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                await HandleExceptionAsync(ex).ConfigureAwait(false);
                return;
            }

            throw;
        }
    }

    /// <inheritdoc />
    public virtual void RefreshMany(IEnumerable<TCacheKey> keys, bool? hideErrors = null)
    {
        ArgumentNullException.ThrowIfNull(keys);

        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        try
        {
            if (Cache is ICacheSupportsMultipleItems cacheSupportsMultipleItems)
            {
                cacheSupportsMultipleItems.RefreshMany(keys.Select(NormalizeKey));
            }
            else
            {
                foreach (TCacheKey key in keys)
                {
                    Cache.Refresh(NormalizeKey(key));
                }
            }
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                HandleException(ex);
                return;
            }

            throw;
        }
    }

    /// <inheritdoc />
    public virtual async Task RefreshManyAsync(IEnumerable<TCacheKey> keys, bool? hideErrors = null, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(keys);

        hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

        try
        {
            if (Cache is ICacheSupportsMultipleItems cacheSupportsMultipleItems)
            {
                await cacheSupportsMultipleItems.RefreshManyAsync(keys.Select(NormalizeKey), token).ConfigureAwait(false);
            }
            else
            {
                foreach (TCacheKey key in keys)
                {
                    await Cache.RefreshAsync(NormalizeKey(key), token).ConfigureAwait(false);
                }
            }
        }
        catch (Exception ex)
        {
            if (hideErrors == true)
            {
                await HandleExceptionAsync(ex).ConfigureAwait(false);
                return;
            }

            throw;
        }
    }

    /// <inheritdoc />
    public virtual void Remove(TCacheKey key, bool? hideErrors = null, bool considerUow = false)
    {
        void RemoveRealCache()
        {
            hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

            try
            {
                Cache.Remove(NormalizeKey(key));
            }
            catch (Exception ex)
            {
                if (hideErrors == true)
                {
                    HandleException(ex);
                    return;
                }

                throw;
            }
        }

        if (ShouldConsiderUow(considerUow))
        {
            Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();
            if (uowCache.TryGetValue(key, out _))
            {
                uowCache[key].RemoveValue();
            }

            UnitOfWorkManager.Current?.OnCompleted(() =>
            {
                RemoveRealCache();
                return Task.CompletedTask;
            });
        }
        else
        {
            RemoveRealCache();
        }
    }

    /// <inheritdoc />
    public virtual async Task RemoveAsync(TCacheKey key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
    {
        async Task RemoveRealCache()
        {
            hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

            try
            {
                await Cache.RemoveAsync(NormalizeKey(key), token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (hideErrors == true)
                {
                    await HandleExceptionAsync(ex).ConfigureAwait(false);
                    return;
                }

                throw;
            }
        }

        if (ShouldConsiderUow(considerUow))
        {
            Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();
            if (uowCache.TryGetValue(key, out _))
            {
                uowCache[key].RemoveValue();
            }

            UnitOfWorkManager.Current?.OnCompleted(RemoveRealCache);
        }
        else
        {
            await RemoveRealCache().ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public virtual void RemoveMany(IEnumerable<TCacheKey> keys, bool? hideErrors = null, bool considerUow = false)
    {
        ArgumentNullException.ThrowIfNull(keys);

        TCacheKey[] keyArray = keys.ToArray();

        if (Cache is ICacheSupportsMultipleItems cacheSupportsMultipleItems)
        {
            void RemoveRealCache()
            {
                hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

                try
                {
                    cacheSupportsMultipleItems.RemoveMany(keyArray.Select(NormalizeKey));
                }
                catch (Exception ex)
                {
                    if (hideErrors == true)
                    {
                        HandleException(ex);
                        return;
                    }

                    throw;
                }
            }

            if (ShouldConsiderUow(considerUow))
            {
                Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();

                foreach (TCacheKey key in keyArray)
                {
                    if (uowCache.TryGetValue(key, out _))
                    {
                        uowCache[key].RemoveValue();
                    }
                }

                UnitOfWorkManager.Current?.OnCompleted(() =>
                {
                    RemoveRealCache();
                    return Task.CompletedTask;
                });
            }
            else
            {
                RemoveRealCache();
            }
        }
        else
        {
            foreach (TCacheKey key in keyArray)
            {
                Remove(key, hideErrors, considerUow);
            }
        }
    }

    /// <inheritdoc />
    public virtual async Task RemoveManyAsync(IEnumerable<TCacheKey> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(keys);

        TCacheKey[] keyArray = keys.ToArray();

        if (Cache is ICacheSupportsMultipleItems cacheSupportsMultipleItems)
        {
            async Task RemoveRealCache()
            {
                hideErrors = hideErrors ?? _distributedCacheOption.HideErrors;

                try
                {
                    await cacheSupportsMultipleItems.RemoveManyAsync(keyArray.Select(NormalizeKey), token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    if (hideErrors == true)
                    {
                        await HandleExceptionAsync(ex).ConfigureAwait(false);
                        return;
                    }

                    throw;
                }
            }

            if (ShouldConsiderUow(considerUow))
            {
                Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> uowCache = GetUnitOfWorkCache();

                foreach (TCacheKey key in keyArray)
                {
                    if (uowCache.TryGetValue(key, out _))
                    {
                        uowCache[key].RemoveValue();
                    }
                }

                UnitOfWorkManager.Current?.OnCompleted(RemoveRealCache);
            }
            else
            {
                await RemoveRealCache().ConfigureAwait(false);
            }
        }
        else
        {
            foreach (TCacheKey key in keyArray)
            {
                await RemoveAsync(key, hideErrors, considerUow, token).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// 异常处置: 缓存故障不应影响主流程
    /// </summary>
    protected virtual void HandleException(Exception ex)
    {
        Logger.LogException(ex, LogLevel.Warning);
    }

    /// <summary>
    /// 异常处置(异步)
    /// </summary>
    protected virtual Task HandleExceptionAsync(Exception ex)
    {
        Logger.LogException(ex, LogLevel.Warning);

        return Task.CompletedTask;
    }

    /// <summary>
    /// 原始字节转缓存项
    /// </summary>
    protected virtual KeyValuePair<TCacheKey, TCacheItem?>[] ToCacheItems(byte[]?[] itemBytes, TCacheKey[] itemKeys)
    {
        if (itemBytes.Length != itemKeys.Length)
        {
            throw new SnowException("缓存字节数组数量必须与键数量一致");
        }

        List<KeyValuePair<TCacheKey, TCacheItem?>> result = [];

        for (int i = 0; i < itemKeys.Length; i++)
        {
            result.Add(new KeyValuePair<TCacheKey, TCacheItem?>(itemKeys[i], ToCacheItem(itemBytes[i])));
        }

        return result.ToArray();
    }

    /// <summary>
    /// 原始字节转缓存项
    /// </summary>
    protected virtual TCacheItem? ToCacheItem(byte[]? bytes)
    {
        return bytes is null ? null : Serializer.Deserialize<TCacheItem>(bytes);
    }

    /// <summary>
    /// 缓存项转底层原始键值
    /// </summary>
    protected virtual KeyValuePair<string, byte[]>[] ToRawCacheItems(KeyValuePair<TCacheKey, TCacheItem>[] items)
    {
        return items
            .Select(i => new KeyValuePair<string, byte[]>(
                    NormalizeKey(i.Key),
                    Serializer.Serialize(i.Value)
                )
            ).ToArray();
    }

    private static KeyValuePair<TCacheKey, TCacheItem?>[] ToCacheItemsWithDefaultValues(TCacheKey[] keys)
    {
        return keys
            .Select(key => new KeyValuePair<TCacheKey, TCacheItem?>(key, default))
            .ToArray();
    }

    /// <summary>
    /// 是否使用工作单元缓存
    /// </summary>
    protected virtual bool ShouldConsiderUow(bool considerUow)
    {
        return considerUow && UnitOfWorkManager.Current is not null;
    }

    /// <summary>
    /// 当前缓存名在工作单元里的桶键
    /// </summary>
    protected virtual string GetUnitOfWorkCacheKey()
    {
        return UowCacheName + CacheName;
    }

    /// <summary>
    /// 取当前工作单元的缓存字典
    /// </summary>
    protected virtual Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> GetUnitOfWorkCache()
    {
        IUnitOfWork uow = UnitOfWorkManager.Current ?? throw new SnowException("There is no active UOW.");

        DistributedCacheUnitOfWorkCache store = uow.GetOrAddItem("_SnowDistributedCache", _ => new DistributedCacheUnitOfWorkCache());
        string cacheKey = GetUnitOfWorkCacheKey();

        if (store.Caches.TryGetValue(cacheKey, out object? cache))
        {
            return (Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>>)cache;
        }

        Dictionary<TCacheKey, UnitOfWorkCacheItem<TCacheItem>> unitOfWorkCache = [];
        store.Caches[cacheKey] = unitOfWorkCache;

        return unitOfWorkCache;
    }
}
