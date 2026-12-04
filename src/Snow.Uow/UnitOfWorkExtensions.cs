namespace Snow.Uow;

/// <summary>
/// 工作单元扩展(对应 ABP 的 <c>UnitOfWorkExtensions</c>)。
/// </summary>
public static class UnitOfWorkExtensions
{
    private const string ActiveChildUnitOfWorkCountItemKey = "_SnowActiveChildUnitOfWorkCount";

    /// <summary>
    /// 判断这个工作单元是不是为指定名字预留的
    /// </summary>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="reservationName">预留名</param>
    /// <returns>命中时返回 true</returns>
    public static bool IsReservedFor(this IUnitOfWork unitOfWork, string reservationName)
    {
        Check.NotNull(unitOfWork, nameof(unitOfWork));

        return unitOfWork.IsReserved && unitOfWork.ReservationName == reservationName;
    }

    /// <summary>
    /// 是否存在仍在使用的子工作单元作用域
    /// </summary>
    /// <param name="unitOfWork">工作单元</param>
    /// <returns>存在时返回 true</returns>
    public static bool HasActiveChildUnitOfWorks(this IUnitOfWork unitOfWork)
    {
        Check.NotNull(unitOfWork, nameof(unitOfWork));

        return unitOfWork.Items.GetOrDefault(ActiveChildUnitOfWorkCountItemKey) is int count && count > 0;
    }

    internal static void IncrementActiveChildUnitOfWorkCount(this IUnitOfWork unitOfWork)
    {
        int count = (unitOfWork.Items.GetOrDefault(ActiveChildUnitOfWorkCountItemKey) as int?).GetValueOrDefault();
        unitOfWork.Items[ActiveChildUnitOfWorkCountItemKey] = count + 1;
    }

    internal static void DecrementActiveChildUnitOfWorkCount(this IUnitOfWork unitOfWork)
    {
        int count = (unitOfWork.Items.GetOrDefault(ActiveChildUnitOfWorkCountItemKey) as int?).GetValueOrDefault();
        unitOfWork.Items[ActiveChildUnitOfWorkCountItemKey] = Math.Max(0, count - 1);
    }

    /// <summary>
    /// 写入工作单元级共享项
    /// </summary>
    /// <typeparam name="TValue">值类型</typeparam>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="key">键</param>
    /// <param name="value">值</param>
    public static void AddItem<TValue>(this IUnitOfWork unitOfWork, string key, TValue value) where TValue : class
    {
        Check.NotNull(unitOfWork, nameof(unitOfWork));
        unitOfWork.Items[key] = value;
    }

    /// <summary>
    /// 按名字取工作单元级共享项
    /// </summary>
    /// <typeparam name="TValue">值类型</typeparam>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="key">键</param>
    /// <returns>找到返回该值, 否则返回 null</returns>
    public static TValue? GetItemOrDefault<TValue>(this IUnitOfWork unitOfWork, string key) where TValue : class
    {
        Check.NotNull(unitOfWork, nameof(unitOfWork));

        return unitOfWork.Items.TryGetValue(key, out object? value) ? value.As<TValue>() : null;
    }

    /// <summary>
    /// 按名字取或写入工作单元级共享项
    /// </summary>
    /// <typeparam name="TValue">值类型</typeparam>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="key">键</param>
    /// <param name="factory">没有时用来创建值的工厂</param>
    /// <returns>已有或新建的值</returns>
    public static TValue GetOrAddItem<TValue>(this IUnitOfWork unitOfWork, string key, Func<string, TValue> factory) where TValue : class
    {
        Check.NotNull(unitOfWork, nameof(unitOfWork));

        object value = unitOfWork.Items.GetOrAdd(key, _ => (object)factory(key));

        return value.As<TValue>();
    }

    /// <summary>
    /// 删除工作单元级共享项
    /// </summary>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="key">键</param>
    public static void RemoveItem(this IUnitOfWork unitOfWork, string key)
    {
        Check.NotNull(unitOfWork, nameof(unitOfWork));
        unitOfWork.Items.Remove(key);
    }
}
