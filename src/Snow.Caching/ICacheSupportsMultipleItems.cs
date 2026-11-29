using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;

namespace Snow.Caching;

/// <summary>
/// 底层缓存若支持批量原语则实现本接口, 强类型缓存会自动优先走批量接口(对齐 ABP)
/// </summary>
public interface ICacheSupportsMultipleItems
{
    /// <summary>
    /// 批量读取原始字节
    /// </summary>
    byte[]?[] GetMany(IEnumerable<string> keys);

    /// <summary>
    /// 批量读取原始字节(异步)
    /// </summary>
    Task<byte[]?[]> GetManyAsync(IEnumerable<string> keys, CancellationToken token = default);

    /// <summary>
    /// 批量写入原始字节
    /// </summary>
    void SetMany(IEnumerable<KeyValuePair<string, byte[]>> items, DistributedCacheEntryOptions options);

    /// <summary>
    /// 批量写入原始字节(异步)
    /// </summary>
    Task SetManyAsync(IEnumerable<KeyValuePair<string, byte[]>> items, DistributedCacheEntryOptions options, CancellationToken token = default);

    /// <summary>
    /// 批量刷新
    /// </summary>
    void RefreshMany(IEnumerable<string> keys);

    /// <summary>
    /// 批量刷新(异步)
    /// </summary>
    Task RefreshManyAsync(IEnumerable<string> keys, CancellationToken token = default);

    /// <summary>
    /// 批量删除
    /// </summary>
    void RemoveMany(IEnumerable<string> keys);

    /// <summary>
    /// 批量删除(异步)
    /// </summary>
    Task RemoveManyAsync(IEnumerable<string> keys, CancellationToken token = default);
}
