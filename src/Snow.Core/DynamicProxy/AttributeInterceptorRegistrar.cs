using System.Reflection;
using Snow.DependencyInjection;

namespace Snow.DynamicProxy;

/// <summary>
/// 按"特性存在与否"决定挂哪个拦截器的通用登记器(对应 ABP 里每个能力包各写一个 Registrar 的做法)。
/// <para>ABP 的 <c>UnitOfWorkInterceptorRegistrar</c> / 各能力包的 Registrar 结构完全一样: 忽略清单 → 类上特性 → 自身方法 → 可见接口方法。
/// Snow 把它收敛成一处泛型实现, 于是新增一个 AOP 能力不再需要新建 Registrar 类, 只要在能力包模块里写一行
/// <c>context.Services.OnRegistered&lt;TAttribute, TInterceptor&gt;()</c>。</para>
/// </summary>
public static class AttributeInterceptorRegistrar
{
    /// <summary>
    /// 按需登记: 实现类型(或它的方法/接口)带 <typeparamref name="TAttribute"/> 就把 <typeparamref name="TInterceptor"/> 挂上去
    /// </summary>
    /// <typeparam name="TAttribute">触发拦截的特性类型</typeparam>
    /// <typeparam name="TInterceptor">要挂上的拦截器类型</typeparam>
    /// <param name="context">服务登记上下文</param>
    public static void RegisterIfNeeded<TAttribute, TInterceptor>(IOnServiceRegistredContext context)
        where TAttribute : Attribute
        where TInterceptor : class, ISnowInterceptor
    {
        ArgumentNullException.ThrowIfNull(context);

        if (ShouldIntercept<TAttribute>(context.ImplementationType))
        {
            context.Interceptors.TryAdd<TInterceptor>();
        }
    }

    /// <summary>
    /// 判断实现类型是否需要挂拦截器(忽略清单里的类型直接跳过)
    /// </summary>
    /// <typeparam name="TAttribute">触发拦截的特性类型</typeparam>
    /// <param name="type">实现类型</param>
    /// <returns>需要拦截时返回 <see langword="true"/></returns>
    public static bool ShouldIntercept<TAttribute>(Type type)
        where TAttribute : Attribute
    {
        ArgumentNullException.ThrowIfNull(type);

        if (SnowDynamicProxyIgnoreTypes.Contains(type))
        {
            return false;
        }

        return type.GetCustomAttribute<TAttribute>(true) is not null || HasMethodAttribute<TAttribute>(type);
    }

    /// <summary>
    /// 判断类型自身或它实现的可见接口上是否有方法标了 <typeparamref name="TAttribute"/>
    /// <para>拦截器拿到的是实现方法, 所以标在接口方法上的特性必须靠这一层兜底才能命中。</para>
    /// </summary>
    /// <typeparam name="TAttribute">触发拦截的特性类型</typeparam>
    /// <param name="type">实现类型</param>
    /// <returns>有方法级特性时返回 <see langword="true"/></returns>
    private static bool HasMethodAttribute<TAttribute>(Type type)
        where TAttribute : Attribute
    {
        foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (method.IsDefined(typeof(TAttribute), true))
            {
                return true;
            }
        }

        foreach (Type contract in type.GetInterfaces())
        {
            if (!contract.IsVisible)
            {
                continue;
            }

            foreach (MethodInfo method in contract.GetMethods())
            {
                if (method.IsDefined(typeof(TAttribute), true))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
