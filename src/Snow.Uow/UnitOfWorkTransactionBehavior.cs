namespace Snow.Uow;

/// <summary>
/// 没有显式声明是否开启事务时的取舍方式(对应 ABP 的 <c>UnitOfWorkTransactionBehavior</c>)
/// </summary>
public enum UnitOfWorkTransactionBehavior
{
    /// <summary>
    /// 自动: 由 <see cref="IUnitOfWorkTransactionBehaviourProvider"/> 决定, 它不给答案时按方法名推断
    /// </summary>
    Auto = 0,

    /// <summary>
    /// 一律开启事务
    /// </summary>
    Enabled = 1,

    /// <summary>
    /// 一律不开事务
    /// </summary>
    Disabled = 2,
}
