using System.Collections.Concurrent;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Snow;

/// <summary>
/// 对象操作辅助方法(对应 ABP 的 <c>Volo.Abp.ObjectHelper</c>)
/// </summary>
public static class ObjectHelper
{
    // 按对象类型本身缓存(不同类型可能同名, 例如不同生成器的代理类型), 且是弱引用, 可回收类型仍能卸载
    private static readonly ConditionalWeakTable<Type, ConcurrentDictionary<string, PropertyInfo?>> CachedObjectProperties = new();

    /// <summary>
    /// 尝试给属性赋值, 属性不存在或没有 setter 时静默跳过
    /// </summary>
    /// <typeparam name="TObject">对象类型</typeparam>
    /// <typeparam name="TValue">属性类型</typeparam>
    /// <param name="obj">目标对象</param>
    /// <param name="propertySelector">属性选择器</param>
    /// <param name="valueFactory">值工厂</param>
    /// <param name="ignoreAttributeTypes">带这些特性的属性跳过</param>
    public static void TrySetProperty<TObject, TValue>(
        TObject obj,
        Expression<Func<TObject, TValue>> propertySelector,
        Func<TValue> valueFactory,
        params Type[] ignoreAttributeTypes)
    {
        TrySetProperty(obj, propertySelector, _ => valueFactory(), ignoreAttributeTypes);
    }

    /// <summary>
    /// 尝试给属性赋值, 属性不存在或没有 setter 时静默跳过
    /// </summary>
    /// <typeparam name="TObject">对象类型</typeparam>
    /// <typeparam name="TValue">属性类型</typeparam>
    /// <param name="obj">目标对象</param>
    /// <param name="propertySelector">属性选择器</param>
    /// <param name="valueFactory">按对象生成值的工厂</param>
    /// <param name="ignoreAttributeTypes">带这些特性的属性跳过</param>
    public static void TrySetProperty<TObject, TValue>(
        TObject obj,
        Expression<Func<TObject, TValue>> propertySelector,
        Func<TObject, TValue> valueFactory,
        params Type[]? ignoreAttributeTypes)
    {
        if (obj == null)
        {
            return;
        }

        string cacheKey = $"{propertySelector}-{(ignoreAttributeTypes != null ? "-" + string.Join("-", ignoreAttributeTypes.Select(x => x.FullName)) : "")}";

        PropertyInfo? property = CachedObjectProperties
            .GetValue(obj.GetType(), _ => new ConcurrentDictionary<string, PropertyInfo?>())
            .GetOrAdd(cacheKey, _ => PropertyFactory());

        property?.SetValue(obj, valueFactory(obj));
        return;

        PropertyInfo? PropertyFactory()
        {
            MemberExpression? memberExpression;
            switch (propertySelector.Body.NodeType)
            {
                case ExpressionType.Convert:
                    memberExpression = ((UnaryExpression)propertySelector.Body).Operand as MemberExpression;
                    break;
                case ExpressionType.MemberAccess:
                    memberExpression = propertySelector.Body as MemberExpression;
                    break;
                default:
                    return null;
            }

            if (memberExpression == null)
            {
                return null;
            }

            PropertyInfo? propertyInfo = obj.GetType()
                .GetProperties()
                .FirstOrDefault(x => x.Name == memberExpression.Member.Name);

            if (propertyInfo == null)
            {
                return null;
            }

            // 私有/受保护的 setter 也认, 这正是只读仓储登记时能置值的原因
            if (propertyInfo.GetSetMethod(true) == null)
            {
                return null;
            }

            if (ignoreAttributeTypes != null && ignoreAttributeTypes.Any(ignoreAttributeType => propertyInfo.IsDefined(ignoreAttributeType, true)))
            {
                return null;
            }

            return propertyInfo;
        }
    }
}