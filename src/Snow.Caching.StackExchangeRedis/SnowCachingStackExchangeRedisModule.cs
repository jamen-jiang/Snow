using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Snow.Modularity;
using BclDistributedCache = Microsoft.Extensions.Caching.Distributed.IDistributedCache;

namespace Snow.Caching.StackExchangeRedis;

/// <summary>
/// Redis 缓存后端模块: 用 Redis 承载 BCL 的字节缓存, 覆盖 <see cref="SnowCachingModule"/> 登记的进程内兜底
/// <para>是否启用由模块图决定: 启动模块写了 <c>[DependsOn(typeof(SnowCachingStackExchangeRedisModule))]</c> 就启用,
/// 不写则本模块的 <see cref="ConfigureServices"/> 根本不会执行, 缓存保持进程内实现。没有配置开关。</para>
/// <para>连接串来自标准 <c>RedisCacheOptions</c>(与 ABP 一致): 宿主在 <c>PreConfigureServices</c> 里
/// <c>Configure&lt;RedisCacheOptions&gt;(context.Configuration.GetSection("Redis"))</c> 或
/// <c>Configure&lt;RedisCacheOptions&gt;(options =&gt; options.Configuration = "...")</c> 给出。</para>
/// <para>连不上时不会阻断启动: 底层 <c>SnowRedisCache</c> 建连时强制 <c>abortConnect=false</c>, 首次访问再重试。</para>
/// </summary>
[DependsOn(typeof(SnowCachingModule))]
public sealed class SnowCachingStackExchangeRedisModule : SnowModule
{
    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.Services.AddStackExchangeRedisCache(_ => { });

        // SnowCachingModule 已登记进程内 MemoryDistributedCache, 这里替换为支持多键批量的 Redis 实现
        context.Services.Replace(ServiceDescriptor.Singleton<BclDistributedCache, SnowRedisCache>());
    }
}
