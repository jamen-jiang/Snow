namespace Snow.Uow;

/// <summary>
/// 环境工作单元(对应 ABP 的 <c>IAmbientUnitOfWork</c>): 在访问器之上增加"过滤后的当前工作单元"。
/// </summary>
public interface IAmbientUnitOfWork : IUnitOfWorkAccessor
{
    /// <summary>
    /// 取当前可用的工作单元: 跳过预留、已释放、已提交的工作单元。
    /// </summary>
    /// <returns>当前工作单元; 没有时返回 <c>null</c></returns>
    IUnitOfWork? GetCurrentByChecking();
}
