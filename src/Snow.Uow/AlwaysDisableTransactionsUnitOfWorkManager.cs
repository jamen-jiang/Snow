using System.Data;
using Snow.DependencyInjection;

namespace Snow.Uow;

/// <summary>
/// 强制关闭事务的工作单元管理器(对应 ABP 的 <c>AlwaysDisableTransactionsUnitOfWorkManager</c>)。
/// </summary>
[DisableConventionalRegistration]
public class AlwaysDisableTransactionsUnitOfWorkManager : IUnitOfWorkManager
{
    private readonly UnitOfWorkManager _unitOfWorkManager;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="unitOfWorkManager">底层管理器</param>
    public AlwaysDisableTransactionsUnitOfWorkManager(UnitOfWorkManager unitOfWorkManager)
    {
        _unitOfWorkManager = unitOfWorkManager;
    }

    /// <inheritdoc />
    public IUnitOfWork? Current => _unitOfWorkManager.Current;

    /// <inheritdoc />
    public IUnitOfWork Begin(UnitOfWorkOptions options, bool requiresNew = false)
    {
        options.IsTransactional = false;

        return _unitOfWorkManager.Begin(options, requiresNew);
    }

    /// <inheritdoc />
    public IUnitOfWork Reserve(string reservationName, bool requiresNew = false)
    {
        return _unitOfWorkManager.Reserve(reservationName, requiresNew);
    }

    /// <inheritdoc />
    public void BeginReserved(string reservationName, UnitOfWorkOptions options)
    {
        options.IsTransactional = false;
        _unitOfWorkManager.BeginReserved(reservationName, options);
    }

    /// <inheritdoc />
    public bool TryBeginReserved(string reservationName, UnitOfWorkOptions options)
    {
        options.IsTransactional = false;

        return _unitOfWorkManager.TryBeginReserved(reservationName, options);
    }
}
