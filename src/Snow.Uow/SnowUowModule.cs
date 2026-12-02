using Microsoft.Extensions.DependencyInjection;
using Snow.Modularity;

namespace Snow.Uow;

/// <summary>
/// 工作单元模块: 服务由 <see cref="UnitOfWorkAccessor"/> 与 <see cref="SnowUnitOfWorkManager"/>
/// 上的生命周期注解登记, 本模块负责挂上 <see cref="UnitOfWorkInterceptor"/> 的登记器
/// </summary>
public sealed class SnowUowModule : SnowModule
{
    /// <inheritdoc />
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 对齐 ABP: 登记动作必须早于约定注册, 否则拦截器挂不上去
        context.Services.OnRegistered(UnitOfWorkInterceptorRegistrar.RegisterIfNeeded);
    }

    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 全局默认选项: 宿主可以继续 Configure<UnitOfWorkDefaultOptions> 覆盖
        context.Services.Configure<UnitOfWorkDefaultOptions>(_ => { });
    }
}
