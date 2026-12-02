using System.Reflection;
using Snow.DynamicProxy;

namespace Snow.Uow;

/// <summary>
/// 工作单元判定工具(对应 ABP 的 <c>UnitOfWorkHelper</c>): 决定一个类型/方法要不要开工作单元, 以及用哪个特性
/// </summary>
public static class UnitOfWorkHelper
{
    /// <summary>
    /// 判断实现类型是否需要挂工作单元拦截器: 类上有特性、任一方法上有特性, 或实现了 <see cref="IUnitOfWorkEnabled"/>
    /// </summary>
    /// <param name="implementationType">实现类型</param>
    /// <returns>需要拦截时返回 <see langword="true"/></returns>
    public static bool IsUnitOfWorkType(TypeInfo implementationType)
    {
        ArgumentNullException.ThrowIfNull(implementationType);

        if (HasUnitOfWorkAttribute(implementationType))
        {
            return true;
        }

        if (implementationType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Any(HasUnitOfWorkAttribute))
        {
            return true;
        }

        // 接口兜底: 特性常常标在接口(或接口方法)上, 实现类型自己一个特性也没有
        if (implementationType.ImplementedInterfaces
            .Where(contract => contract.IsVisible)
            .Any(contract => HasUnitOfWorkAttribute(contract) || contract.GetMethods().Any(HasUnitOfWorkAttribute)))
        {
            return true;
        }

        return typeof(IUnitOfWorkEnabled).GetTypeInfo().IsAssignableFrom(implementationType);
    }

    /// <summary>
    /// 判断这次调用要不要开工作单元, 并取出生效的特性
    /// <para>顺序: 方法上的特性 → 声明类型上的特性 → 实现的可见接口上的同名同参方法/接口特性 → <see cref="IUnitOfWorkEnabled"/>。</para>
    /// <para>命中特性但标了 <see cref="UnitOfWorkAttribute.IsDisabled"/> 时返回 <see langword="false"/>, 特性仍然返回出来。</para>
    /// </summary>
    /// <param name="method">被拦截的方法</param>
    /// <param name="unitOfWorkAttribute">生效的特性; 由标记接口触发时为 <c>null</c></param>
    /// <returns>需要开工作单元时返回 <see langword="true"/></returns>
    public static bool IsUnitOfWorkMethod(MethodInfo method, out UnitOfWorkAttribute? unitOfWorkAttribute)
    {
        ArgumentNullException.ThrowIfNull(method);

        UnitOfWorkAttribute? attribute = GetUnitOfWorkAttributeOrNull(method);
        if (attribute is not null)
        {
            unitOfWorkAttribute = attribute;
            return !attribute.IsDisabled;
        }

        // 标记接口: 没有特性也开, 但不带任何选项(隔离级别/超时全走全局默认)
        if (method.DeclaringType is { } declaringType && typeof(IUnitOfWorkEnabled).IsAssignableFrom(declaringType))
        {
            unitOfWorkAttribute = null;
            return true;
        }

        unitOfWorkAttribute = null;
        return false;
    }

    /// <summary>
    /// 取方法上生效的 <see cref="UnitOfWorkAttribute"/>: 方法 → 声明类型 → 可见接口上的同名同参方法/接口
    /// <para>接口兜底是 Snow 相对 ABP 多出来的一层: 拦截器拿到的是实现方法, 标在接口上的特性只有靠它才能命中。</para>
    /// </summary>
    /// <param name="method">被拦截的方法</param>
    /// <returns>特性; 没有时返回 <c>null</c></returns>
    public static UnitOfWorkAttribute? GetUnitOfWorkAttributeOrNull(MethodInfo method)
    {
        ArgumentNullException.ThrowIfNull(method);

        return method.GetCustomAttribute<UnitOfWorkAttribute>(true)
            ?? method.DeclaringType?.GetCustomAttribute<UnitOfWorkAttribute>(true)
            ?? FindOnInterfaces(method);
    }

    /// <summary>
    /// 注解是否存在
    /// </summary>
    /// <param name="memberInfo">类型或方法</param>
    /// <returns>存在时返回 <see langword="true"/></returns>
    private static bool HasUnitOfWorkAttribute(MemberInfo memberInfo)
    {
        return memberInfo.IsDefined(typeof(UnitOfWorkAttribute), true);
    }

    /// <summary>
    /// 在实现类型实现的可见接口上找同名同参的方法或接口本身的特性
    /// </summary>
    /// <param name="method">实现方法</param>
    /// <returns>特性; 没有时返回 <c>null</c></returns>
    private static UnitOfWorkAttribute? FindOnInterfaces(MethodInfo method)
    {
        Type? declaringType = method.DeclaringType;
        if (declaringType is null)
        {
            return null;
        }

        int parameterCount = method.GetParameters().Length;

        foreach (Type contract in declaringType.GetInterfaces())
        {
            if (!contract.IsVisible)
            {
                continue;
            }

            foreach (MethodInfo contractMethod in contract.GetMethods())
            {
                if (contractMethod.Name != method.Name || contractMethod.GetParameters().Length != parameterCount)
                {
                    continue;
                }

                return contractMethod.GetCustomAttribute<UnitOfWorkAttribute>(true)
                    ?? contract.GetCustomAttribute<UnitOfWorkAttribute>(true);
            }
        }

        return null;
    }
}
