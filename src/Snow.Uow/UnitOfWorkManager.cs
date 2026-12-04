using Microsoft.Extensions.DependencyInjection;
using Snow.DependencyInjection;
using Snow.Exceptions;

namespace Snow.Uow;

/// <summary>
/// 默认工作单元管理器(对应 ABP 的 <c>UnitOfWorkManager</c>)。
/// <para>单例: 每开一个新工作单元就从 <see cref="IServiceScopeFactory"/> 建一个独立 DI 作用域。</para>
/// </summary>
[SingletonService]
public class UnitOfWorkManager : IUnitOfWorkManager
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IAmbientUnitOfWork _ambientUnitOfWork;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="ambientUnitOfWork">环境工作单元</param>
    /// <param name="serviceScopeFactory">作用域工厂</param>
    public UnitOfWorkManager(IAmbientUnitOfWork ambientUnitOfWork, IServiceScopeFactory serviceScopeFactory)
    {
        _ambientUnitOfWork = ambientUnitOfWork;
        _serviceScopeFactory = serviceScopeFactory;
    }

    /// <inheritdoc />
    public IUnitOfWork? Current => _ambientUnitOfWork.GetCurrentByChecking();

    /// <inheritdoc />
    public virtual IUnitOfWork Begin(UnitOfWorkOptions options, bool requiresNew = false)
    {
        Check.NotNull(options, nameof(options));

        IUnitOfWork? current = Current;
        if (current != null && !requiresNew)
        {
            return new ChildUnitOfWork(current);
        }

        IUnitOfWork unitOfWork = CreateNewUnitOfWork();
        unitOfWork.Initialize(options);

        return unitOfWork;
    }

    /// <inheritdoc />
    public virtual IUnitOfWork Reserve(string reservationName, bool requiresNew = false)
    {
        Check.NotNull(reservationName, nameof(reservationName));

        if (!requiresNew &&
            _ambientUnitOfWork.UnitOfWork != null &&
            _ambientUnitOfWork.UnitOfWork.IsReservedFor(reservationName))
        {
            return new ChildUnitOfWork(_ambientUnitOfWork.UnitOfWork);
        }

        IUnitOfWork unitOfWork = CreateNewUnitOfWork();
        unitOfWork.Reserve(reservationName);

        return unitOfWork;
    }

    /// <inheritdoc />
    public virtual void BeginReserved(string reservationName, UnitOfWorkOptions options)
    {
        if (!TryBeginReserved(reservationName, options))
        {
            throw new SnowException("Could not find a reserved unit of work with reservation name: " + reservationName);
        }
    }

    /// <inheritdoc />
    public virtual bool TryBeginReserved(string reservationName, UnitOfWorkOptions options)
    {
        Check.NotNull(reservationName, nameof(reservationName));

        IUnitOfWork? unitOfWork = _ambientUnitOfWork.UnitOfWork;

        while (unitOfWork != null &&
               (!unitOfWork.IsReservedFor(reservationName) || unitOfWork.IsCompleted || unitOfWork.IsDisposed))
        {
            unitOfWork = unitOfWork.Outer;
        }

        if (unitOfWork == null)
        {
            return false;
        }

        unitOfWork.Initialize(options);

        return true;
    }

    private IUnitOfWork CreateNewUnitOfWork()
    {
        IServiceScope scope = _serviceScopeFactory.CreateScope();

        try
        {
            IUnitOfWork? outerUow = _ambientUnitOfWork.UnitOfWork;
            IUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            unitOfWork.SetOuter(outerUow);
            _ambientUnitOfWork.SetUnitOfWork(unitOfWork);

            unitOfWork.Disposed += (_, _) =>
            {
                _ambientUnitOfWork.SetUnitOfWork(outerUow);
                scope.Dispose();
            };

            return unitOfWork;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }
}
