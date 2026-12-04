namespace Snow.Uow;

/// <summary>
/// 环境工作单元访问器(对应 ABP 的 <c>IUnitOfWorkAccessor</c>)。
/// </summary>
public interface IUnitOfWorkAccessor
{
    /// <summary>
    /// 当前工作单元
    /// </summary>
    IUnitOfWork? UnitOfWork { get; }

    /// <summary>
    /// 设置当前工作单元
    /// </summary>
    /// <param name="unitOfWork">工作单元</param>
    void SetUnitOfWork(IUnitOfWork? unitOfWork);
}
