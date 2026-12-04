namespace Snow.Uow;

/// <summary>
/// 工作单元事件参数(对应 ABP 的 <c>UnitOfWorkEventArgs</c>)。
/// </summary>
public class UnitOfWorkEventArgs : EventArgs
{
    /// <summary>
    /// 事件关联的工作单元
    /// </summary>
    public IUnitOfWork UnitOfWork { get; }

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="unitOfWork">工作单元</param>
    public UnitOfWorkEventArgs(IUnitOfWork unitOfWork)
    {
        UnitOfWork = Check.NotNull(unitOfWork, nameof(unitOfWork));
    }
}
