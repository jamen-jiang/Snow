using Snow.DependencyInjection;

namespace Snow.Uow;

/// <summary>
/// 基于 <see cref="AsyncLocal{T}"/> 的环境工作单元(对应 ABP 的 <c>AmbientUnitOfWork</c>)。
/// <para>一个类同时实现 <see cref="IAmbientUnitOfWork"/> 与 <see cref="IUnitOfWorkAccessor"/>, 两者共用同一个异步本地槽。</para>
/// </summary>
[ExposeServices(typeof(IAmbientUnitOfWork), typeof(IUnitOfWorkAccessor))]
[SingletonService]
public class AmbientUnitOfWork : IAmbientUnitOfWork, IUnitOfWorkAccessor
{
    private readonly AsyncLocal<IUnitOfWork?> _currentUow = new();

    /// <inheritdoc />
    public IUnitOfWork? UnitOfWork => _currentUow.Value;

    /// <inheritdoc />
    public void SetUnitOfWork(IUnitOfWork? unitOfWork)
    {
        _currentUow.Value = unitOfWork;
    }

    /// <inheritdoc />
    public IUnitOfWork? GetCurrentByChecking()
    {
        IUnitOfWork? unitOfWork = UnitOfWork;

        while (unitOfWork != null && (unitOfWork.IsReserved || unitOfWork.IsDisposed || unitOfWork.IsCompleted))
        {
            unitOfWork = unitOfWork.Outer;
        }

        return unitOfWork;
    }
}
