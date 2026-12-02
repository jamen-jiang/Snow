namespace Snow.Uow;

/// <summary>
/// 事务取舍提供者(对应 ABP 的 <c>IUnitOfWorkTransactionBehaviourProvider</c>):
/// 在 <see cref="UnitOfWorkTransactionBehavior.Auto"/> 下决定一次调用是否开事务
/// </summary>
public interface IUnitOfWorkTransactionBehaviourProvider
{
    /// <summary>
    /// 是否开启事务; 为 <c>null</c> 表示"我不决定", 交给方法名推断
    /// </summary>
    bool? IsTransactional { get; }
}
