namespace Snow.Uow;

/// <summary>
/// 工作单元失败事件参数(对应 ABP 的 <c>UnitOfWorkFailedEventArgs</c>)。
/// </summary>
public class UnitOfWorkFailedEventArgs : UnitOfWorkEventArgs
{
    /// <summary>
    /// 导致失败的异常; 只在 CompleteAsync 中发生异常时才有值。
    /// </summary>
    public Exception? Exception { get; }

    /// <summary>
    /// 是否被手动回滚
    /// </summary>
    public bool IsRolledback { get; }

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="unitOfWork">工作单元</param>
    /// <param name="exception">异常</param>
    /// <param name="isRolledback">是否手动回滚</param>
    public UnitOfWorkFailedEventArgs(IUnitOfWork unitOfWork, Exception? exception, bool isRolledback)
        : base(unitOfWork)
    {
        Exception = exception;
        IsRolledback = isRolledback;
    }
}
