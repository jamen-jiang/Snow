using Microsoft.Extensions.DependencyInjection;
using Snow.Json;
using Snow.Modularity;
using Snow.Uow;

namespace Snow.Caching;

/// <summary>
/// 分布式缓存模块: 注册默认进程内缓存(宿主接 Redis 时自动被替换)、键规范化/序列化与强类型缓存门面
/// <para>对齐 Volo.Abp.Caching 的非 Hybrid 部分。</para>
/// </summary>
[DependsOn(typeof(SnowJsonModule), typeof(SnowUowModule))]
public sealed class SnowCachingModule : SnowModule
{
    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 对齐 ABP: 缓存拦截器由登记器按 [Cacheable] / [CacheEvict] 挂上去
        context.Services.OnRegistered(SnowCachingInterceptorRegistrar.RegisterIfNeeded);

        // 进程内兜底: 宿主已注册 IDistributedCache(如 Redis)时 TryAdd 不会覆盖
        context.Services.AddMemoryCache();
        context.Services.AddDistributedMemoryCache();

        context.Services.AddSingleton(typeof(IDistributedCache<>), typeof(DistributedCache<>));
        context.Services.AddSingleton(typeof(IDistributedCache<,>), typeof(DistributedCache<,>));

        // 默认滑动过期 20 分钟(对齐 AbpCachingModule)
        Configure<DistributedCacheOptions>(cacheOptions =>
        {
            cacheOptions.GlobalCacheEntryOptions.SlidingExpiration = TimeSpan.FromMinutes(20);
        });

        if (context.Services.GetSingletonInstanceOrNull<ISnowHostEnvironment>()?.IsDevelopment() == true)
        {
            Configure<DistributedCacheOptions>(options =>
            {
                options.HideErrors = false;
            });
        }
    }
}
