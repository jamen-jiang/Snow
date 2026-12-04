namespace Snow.Uow;

/// <summary>
/// 能取到工作单元管理器的组件(对应 ABP 的 <c>IUnitOfWorkManagerAccessor</c>)。
/// <para>仓储基类实现它, 上层就不必再往构造器里塞一个 <see cref="IUnitOfWorkManager"/>。</para>
/// </summary>
public interface IUnitOfWorkManagerAccessor
{
    /// <summary>
    /// 工作单元管理器
    /// </summary>
    IUnitOfWorkManager UnitOfWorkManager { get; }
}
