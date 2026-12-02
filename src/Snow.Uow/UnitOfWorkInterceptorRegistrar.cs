using System.Reflection;
using Snow.DependencyInjection;
using Snow.DynamicProxy;

namespace Snow.Uow;

/// <summary>
/// 工作单元拦截器登记器(对应 ABP 的 <c>UnitOfWorkInterceptorRegistrar</c>):
/// 约定注册时判断实现类型要不要挂 <see cref="UnitOfWorkInterceptor"/>
/// </summary>
public static class UnitOfWorkInterceptorRegistrar
{
    /// <summary>
    /// 约定注册回调: 命中就登记拦截器
    /// </summary>
    /// <param name="context">登记上下文</param>
    public static void RegisterIfNeeded(IOnServiceRegistredContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (ShouldIntercept(context.ImplementationType))
        {
            context.Interceptors.TryAdd<UnitOfWorkInterceptor>();
        }
    }

    /// <summary>
    /// 判断实现类型是否需要工作单元拦截器
    /// </summary>
    /// <param name="type">实现类型</param>
    /// <returns>需要时返回 <see langword="true"/></returns>
    private static bool ShouldIntercept(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return !SnowDynamicProxyIgnoreTypes.Contains(type) && UnitOfWorkHelper.IsUnitOfWorkType(type.GetTypeInfo());
    }
}
