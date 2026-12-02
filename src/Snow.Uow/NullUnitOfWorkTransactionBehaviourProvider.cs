using Snow.DependencyInjection;

namespace Snow.Uow;

/// <summary>
/// 默认实现(对应 ABP 的 <c>NullUnitOfWorkTransactionBehaviourProvider</c>): 永远不表态,
/// 于是 Auto 落到"方法名以 Get 开头就不开事务"的推断上
/// </summary>
[SingletonService]
public sealed class NullUnitOfWorkTransactionBehaviourProvider : IUnitOfWorkTransactionBehaviourProvider
{
    /// <inheritdoc />
    public bool? IsTransactional => null;
}
