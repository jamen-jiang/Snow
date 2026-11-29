using Microsoft.Extensions.Options;
using Snow.DependencyInjection;

namespace Snow.Caching;

/// <summary>
/// 默认缓存键规范化器: c:{缓存名},k:{全局键前缀}{业务键}
/// <para>对齐 ABP 的 DistributedCacheKeyNormalizer, 去掉多租户前缀。</para>
/// </summary>
[TransientService]
public class DistributedCacheKeyNormalizer : IDistributedCacheKeyNormalizer
{
    /// <summary>
    /// 分布式缓存配置
    /// </summary>
    protected DistributedCacheOptions DistributedCacheOptions { get; }

    /// <summary>
    /// 构造器
    /// </summary>
    public DistributedCacheKeyNormalizer(IOptions<DistributedCacheOptions> distributedCacheOptions)
    {
        ArgumentNullException.ThrowIfNull(distributedCacheOptions);

        DistributedCacheOptions = distributedCacheOptions.Value;
    }

    /// <inheritdoc />
    public virtual string NormalizeKey(DistributedCacheKeyNormalizeArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        return $"c:{args.CacheName},k:{DistributedCacheOptions.KeyPrefix}{args.Key}";
    }
}
