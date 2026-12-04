using System.Data;

namespace Snow.Uow;

/// <summary>
/// 工作单元管理器扩展(对应 ABP 的 <c>UnitOfWorkManagerExtensions</c>)。
/// </summary>
public static class UnitOfWorkManagerExtensions
{
    /// <summary>
    /// 用简单参数开启工作单元
    /// </summary>
    /// <param name="unitOfWorkManager">工作单元管理器</param>
    /// <param name="requiresNew">是否强制新建</param>
    /// <param name="isTransactional">是否开启事务</param>
    /// <param name="isolationLevel">隔离级别</param>
    /// <param name="timeout">命令超时(毫秒)</param>
    /// <returns>工作单元</returns>
    public static IUnitOfWork Begin(this IUnitOfWorkManager unitOfWorkManager,
        bool requiresNew = false,
        bool isTransactional = false,
        IsolationLevel? isolationLevel = null,
        int? timeout = null)
    {
        Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));

        return unitOfWorkManager.Begin(new UnitOfWorkOptions
        {
            IsTransactional = isTransactional,
            IsolationLevel = isolationLevel,
            Timeout = timeout,
        }, requiresNew);
    }

    /// <summary>
    /// 认领预留工作单元
    /// </summary>
    /// <param name="unitOfWorkManager">工作单元管理器</param>
    /// <param name="reservationName">预留名</param>
    public static void BeginReserved(this IUnitOfWorkManager unitOfWorkManager, string reservationName)
    {
        Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
        Check.NotNull(reservationName, nameof(reservationName));

        unitOfWorkManager.BeginReserved(reservationName, new UnitOfWorkOptions());
    }

    /// <summary>
    /// 尝试认领预留工作单元
    /// </summary>
    /// <param name="unitOfWorkManager">工作单元管理器</param>
    /// <param name="reservationName">预留名</param>
    public static void TryBeginReserved(this IUnitOfWorkManager unitOfWorkManager, string reservationName)
    {
        Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
        Check.NotNull(reservationName, nameof(reservationName));

        unitOfWorkManager.TryBeginReserved(reservationName, new UnitOfWorkOptions());
    }
}
