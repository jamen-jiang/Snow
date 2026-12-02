namespace Snow.Uow;

/// <summary>
/// 工作单元扩展(对应 ABP 的 <c>UnitOfWorkExtensions</c>): 预留判定与工作单元级共享项
/// </summary>
public static class UnitOfWorkExtensions
{
    /// <summary>
    /// 判断这个工作单元是不是为指定名字预留的
    /// </summary>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="reservationName">预留名</param>
    /// <returns>命中时返回 <see langword="true"/></returns>
    public static bool IsReservedFor(this IUnitOfWork unitOfWork, string reservationName)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(reservationName);

        return unitOfWork.IsReserved && unitOfWork.ReservationName == reservationName;
    }

    /// <summary>
    /// 按名字取工作单元级共享项
    /// </summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="key">键</param>
    /// <returns>找到返回该值, 否则返回默认值</returns>
    public static T? GetItemOrDefault<T>(this IUnitOfWork unitOfWork, string key)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(key);

        return unitOfWork.Items.TryGetValue(key, out object? value) && value is T typedValue ? typedValue : default;
    }

    /// <summary>
    /// 按名字取或写入工作单元级共享项
    /// </summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="key">键</param>
    /// <param name="factory">没有时用来创建值的工厂</param>
    /// <returns>已有或新建的值</returns>
    public static T GetOrAddItem<T>(this IUnitOfWork unitOfWork, string key, Func<T> factory)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(factory);

        if (unitOfWork.Items.TryGetValue(key, out object? value) && value is T typedValue)
        {
            return typedValue;
        }

        T created = factory();
        unitOfWork.Items[key] = created!;

        return created;
    }
}
