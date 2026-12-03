using Microsoft.Extensions.DependencyInjection;
using Snow.DependencyInjection;
using Snow.Exceptions;

namespace Snow.Uow;

/// <summary>
/// 默认工作单元管理器(对应 ABP 的 <c>UnitOfWorkManager</c>)
/// <para>单例: 每开一个新工作单元就从 <see cref="IServiceScopeFactory"/> 建一个独立 DI 作用域,
/// 工作单元及其作用域内的 Scoped 服务随作用域一起销毁。</para>
/// </summary>
[SingletonService]
public sealed class UnitOfWorkManager : IUnitOfWorkManager
{
    private readonly IUnitOfWorkAccessor _accessor;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="accessor">环境工作单元访问器</param>
    /// <param name="serviceScopeFactory">作用域工厂</param>
    public UnitOfWorkManager(IUnitOfWorkAccessor accessor, IServiceScopeFactory serviceScopeFactory)
    {
        _accessor = accessor ?? throw new ArgumentNullException(nameof(accessor));
        _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
    }

    /// <inheritdoc />
    public IUnitOfWork? Current
    {
        get
        {
            // 对齐 ABP 的 GetCurrentByChecking: 预留中/已提交/已释放的工作单元对外不可见,
            // 否则预留的那个会被当成外层, 后续 Begin 会错误地挂到它下面。
            IUnitOfWork? unitOfWork = _accessor.Current;

            while (unitOfWork is not null && (unitOfWork.IsReserved || unitOfWork.IsCompleted || unitOfWork.IsDisposed))
            {
                unitOfWork = unitOfWork.Outer;
            }

            return unitOfWork;
        }
    }

    /// <inheritdoc />
    public IUnitOfWork Begin(UnitOfWorkOptions options, bool requiresNew = false)
    {
        ArgumentNullException.ThrowIfNull(options);

        // 用过滤后的 Current: 预留中的、已提交的、已释放的都不算外层,
        // 否则新开的工作单元会挂到永远不提交的父上(子对象的 CompleteAsync 是空实现, 写入就没人刷库)
        if (!requiresNew && Current is { } current)
        {
            // 已有外层工作单元: 返回子对象, 提交权留在最外层(对应 ABP 的 ChildUnitOfWork)
            return new ChildUnitOfWork(current);
        }

        IUnitOfWork unitOfWork = CreateNewUnitOfWork();
        unitOfWork.Initialize(options);

        return unitOfWork;
    }

    /// <inheritdoc />
    public IUnitOfWork Reserve(string reservationName, bool requiresNew = false)
    {
        ArgumentNullException.ThrowIfNull(reservationName);

        if (!requiresNew && _accessor.Current is { } current && current.IsReservedFor(reservationName))
        {
            // 同名预留已经存在: 再要一个也只是它的子对象, 不会真的开出第二层
            return new ChildUnitOfWork(current);
        }

        IUnitOfWork unitOfWork = CreateNewUnitOfWork();
        unitOfWork.Reserve(reservationName);

        return unitOfWork;
    }

    /// <inheritdoc />
    public void BeginReserved(string reservationName, UnitOfWorkOptions options)
    {
        if (!TryBeginReserved(reservationName, options))
        {
            throw new SnowException("找不到名为 " + reservationName + " 的预留工作单元。");
        }
    }

    /// <inheritdoc />
    public bool TryBeginReserved(string reservationName, UnitOfWorkOptions options)
    {
        ArgumentNullException.ThrowIfNull(reservationName);
        ArgumentNullException.ThrowIfNull(options);

        // 从内往外找: 只有同名的、还活着的那一个才能被认领
        IUnitOfWork? unitOfWork = _accessor.Current;

        while (unitOfWork is not null &&
               (!unitOfWork.IsReservedFor(reservationName) || unitOfWork.IsCompleted || unitOfWork.IsDisposed))
        {
            unitOfWork = unitOfWork.Outer;
        }

        if (unitOfWork is null)
        {
            return false;
        }

        unitOfWork.Initialize(options);

        return true;
    }

    /// <summary>
    /// 新建一个工作单元: 独立 DI 作用域 + 环境登记 + 释放时销毁作用域
    /// </summary>
    /// <returns>尚未初始化的工作单元</returns>
    private IUnitOfWork CreateNewUnitOfWork()
    {
        IServiceScope scope = _serviceScopeFactory.CreateScope();

        try
        {
            IUnitOfWork? outer = _accessor.Current;

            IUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            unitOfWork.SetOuter(outer);

            _accessor.SetUnitOfWork(unitOfWork);

            unitOfWork.Disposed += (_, _) =>
            {
                _accessor.SetUnitOfWork(outer);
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
