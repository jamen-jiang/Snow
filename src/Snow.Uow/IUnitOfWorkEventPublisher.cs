namespace Snow.Uow;

/// <summary>
/// 工作单元事件派发器(对应 ABP 的 <c>IUnitOfWorkEventPublisher</c>)。
/// </summary>
public interface IUnitOfWorkEventPublisher
{
    /// <summary>
    /// 派发本地事件
    /// </summary>
    /// <param name="localEvents">已按 EventOrder 排序的事件</param>
    /// <returns>异步任务</returns>
    Task PublishLocalEventsAsync(IEnumerable<UnitOfWorkEventRecord> localEvents);

    /// <summary>
    /// 派发分布式事件
    /// </summary>
    /// <param name="distributedEvents">已按 EventOrder 排序的事件</param>
    /// <returns>异步任务</returns>
    Task PublishDistributedEventsAsync(IEnumerable<UnitOfWorkEventRecord> distributedEvents);
}
